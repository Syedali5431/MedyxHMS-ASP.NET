using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;

// Purpose: Turns records of MedyxHMS into FHIR R4 (4.0.1) resources. Only what is recorded is sent: nothing is guessed,
// and a value without a known code is sent as text. See docs/integrations/FHIR_RESOURCE_MAPPING.md.
namespace MedyxHMS.Services.Integration
{
    /// <summary>A resource with what the search needs to know about it.</summary>
    public sealed record FhirEntry(JsonObject Resource, DateTime Date, string Status = "", string Category = "")
    {
        public string Id => (string)Resource["id"]!;
    }

    public static class FhirMapper
    {
        private const string Loinc = "http://loinc.org", Ucum = "http://unitsofmeasure.org", Hl7 = "http://terminology.hl7.org/CodeSystem/";

        // ── Building blocks ──
        /// <summary>Drops empty texts, objects and lists: FHIR allows none of them.</summary>
        private static JsonObject Obj(params (string Name, JsonNode? Value)[] parts)
        {
            var o = new JsonObject();
            foreach (var (name, value) in parts)
                if (value is not null && !(value is JsonArray { Count: 0 }) && !(value is JsonObject { Count: 0 }) && !(value is JsonValue v && v.TryGetValue<string>(out var s) && string.IsNullOrWhiteSpace(s)))
                    o[name] = value;
            return o;
        }

        private static JsonArray Arr(params JsonNode?[] items) => new(items.Where(i => i is not null && i is not JsonObject { Count: 0 }).ToArray());
        public static string Time(DateTime t) => new DateTimeOffset(DateTime.SpecifyKind(t, DateTimeKind.Local)).ToString("yyyy-MM-ddTHH:mm:sszzz");
        private static JsonNode? Time(DateTime? t) => t.HasValue ? Time(t.Value) : null;
        private static string Day(DateTime t) => t.ToString("yyyy-MM-dd");
        private static JsonObject Ref(string type, object id, string? display = null) => Obj(("reference", $"{type}/{id}"), ("display", display));
        private static JsonObject? Name(string? display) => string.IsNullOrWhiteSpace(display) ? null : Obj(("display", display));
        private static JsonObject Coding(string system, string code, string? display = null) => Obj(("system", system), ("code", code), ("display", display));
        private static JsonObject Concept(string? text, params JsonObject?[] codings) => Obj(("coding", Arr(codings)), ("text", text));
        private static JsonObject Identifier(string kind, string? value) => string.IsNullOrWhiteSpace(value) ? new JsonObject() : Obj(("system", "urn:medyxhms:" + kind), ("value", value));
        private static JsonObject Period(DateTime? from, DateTime? to) => Obj(("start", Time(from)), ("end", Time(to)));
        private static JsonArray? Note(string? text) => string.IsNullOrWhiteSpace(text) ? null : Arr(Obj(("text", text.Trim())));
        private static JsonObject New(string type, object id, params (string, JsonNode?)[] parts) => Obj(new (string, JsonNode?)[] { ("resourceType", type), ("id", id.ToString()) }.Concat(parts).ToArray());

        /// <summary>The address of a code system people name in words; null when it is not one of the well-known ones.</summary>
        public static string? SystemUri(string? name)
        {
            var n = Regex.Replace(name ?? "", @"[^a-zA-Z0-9]", "").ToUpperInvariant();
            return n switch
            {
                "SNOMED" or "SNOMEDCT" or "SNOMEDCTAU" => "http://snomed.info/sct",
                "ICD10" => "http://hl7.org/fhir/sid/icd-10",
                "ICD10AM" => "http://hl7.org/fhir/sid/icd-10-am",
                "ICD10CM" => "http://hl7.org/fhir/sid/icd-10-cm",
                "LOINC" => Loinc,
                "RXNORM" => "http://www.nlm.nih.gov/research/umls/rxnorm",
                _ => null
            };
        }

        private static JsonObject? CodeOf(string? system, string? code) => SystemUri(system) is { } uri && !string.IsNullOrWhiteSpace(code) ? Coding(uri, code.Trim()) : null;

        // ── People and places ──
        private const string HiService = "http://ns.electronichealth.net.au/id/hi/", NumberTypes = "http://terminology.hl7.org/CodeSystem/v2-0203", NumberTypesAu = "http://terminology.hl7.org.au/CodeSystem/v2-0203";
        public const string IhiSystem = HiService + "ihi/1.0", HpiISystem = HiService + "hpii/1.0", HpiOSystem = HiService + "hpio/1.0", AbnSystem = "http://hl7.org.au/id/abn",
            MedicareSystem = "http://ns.electronichealth.net.au/id/medicare-number", DvaSystem = "http://ns.electronichealth.net.au/id/dva";

        /// <summary>A national number with the type and address that AU Base prescribes.</summary>
        private static JsonObject? National(string system, string? value, JsonObject type, string text, JsonObject? period = null) => string.IsNullOrEmpty(value) ? null
            : Obj(("type", Concept(text, type)), ("system", system), ("value", value), ("period", period));

        /// <summary>The official code, or only the person's own words. Nothing when it was not recorded.</summary>
        private static JsonObject? National(IReadOnlyList<NationalCode> list, string key, string own = "") => AustralianCodes.Find(list, key) is not { } c ? null
            : Concept(own.Length > 0 ? own : c.Text, c.System.Length > 0 ? Coding(c.System, c.Code, c.Display) : null);

        private static JsonObject? About(string name, JsonObject? value, params JsonObject[] more) => value == null ? null
            : Obj(("extension", Arr(new JsonNode?[] { Obj(("url", "value"), ("valueCodeableConcept", value)) }.Concat(more).ToArray())), ("url", "http://hl7.org/fhir/StructureDefinition/" + name));

        private static JsonArray? Background(PatientNationalDetail? n) => n == null ? null : Arr(
            AustralianCodes.Find(AustralianCodes.IndigenousStatus, n.IndigenousStatus) is { } s ? Obj(("url", "http://hl7.org.au/fhir/StructureDefinition/indigenous-status"), ("valueCoding", Coding(s.System, s.Code, s.Display))) : null,
            About("individual-genderIdentity", National(AustralianCodes.GenderIdentity, n.GenderIdentity, n.GenderIdentityText)),
            About("individual-pronouns", National(AustralianCodes.Pronouns, n.Pronouns, n.PronounsText)),
            About("individual-recordedSexOrGender", National(AustralianCodes.SexAtBirth, n.SexAtBirth), Obj(("url", "type"), ("valueCodeableConcept", Concept("Sex assigned at birth", Coding(Loinc, "76689-9", "Sex assigned at birth"))))));

        public static FhirEntry Patient(Patient p, PatientNationalDetail? n = null) => new(New("Patient", p.Id,
            ("extension", Background(n)),
            ("identifier", Arr(Identifier("patient-number", p.PatientId), National(IhiSystem, n?.Ihi, Coding(NumberTypes, "NI"), "IHI"),
                National(MedicareSystem, n?.MedicareNumber, Coding(NumberTypes, "MC"), "Medicare Number", n?.MedicareValidTo is { } until ? Obj(("end", until.ToString("yyyy-MM"))) : null),
                AustralianCodes.Find(AustralianCodes.DvaCards, n?.DvaCard) is { } card ? National(DvaSystem, n!.DvaNumber, Coding(card.System, card.Code, card.Display), card.Text) : null)), ("active", p.IsActive),
            ("name", Arr(Obj(("use", "official"), ("family", p.LastName), ("given", string.IsNullOrWhiteSpace(p.FirstName) ? null : Arr(p.FirstName)), ("text", $"{p.FirstName} {p.LastName}".Trim())))),
            ("telecom", Arr(string.IsNullOrWhiteSpace(p.Phone) ? null : Obj(("system", "phone"), ("value", p.Phone)), string.IsNullOrWhiteSpace(p.Email) ? null : Obj(("system", "email"), ("value", p.Email)))),
            ("gender", (p.Gender ?? "").ToLowerInvariant() switch { "male" => "male", "female" => "female", "other" => "other", _ => "unknown" }),
            ("birthDate", p.DateOfBirth.Year > 1850 ? Day(p.DateOfBirth) : null),
            ("address", Arr(Obj(("line", string.IsNullOrWhiteSpace(p.Address) ? null : Arr(p.Address)), ("city", p.City), ("state", p.State), ("postalCode", p.PostalCode), ("country", p.Country))))), p.CreatedDate);

        public static FhirEntry Practitioner(Doctor d, DoctorNationalNumber? n = null) => new(New("Practitioner", d.Id,
            ("identifier", Arr(Identifier("licence-number", d.LicenseNumber), National(HpiISystem, n?.HpiI, Coding(NumberTypes, "NPI"), "HPI-I"))), ("active", d.IsActive),
            ("name", Arr(Obj(("family", d.LastName), ("given", string.IsNullOrWhiteSpace(d.FirstName) ? null : Arr(d.FirstName)), ("text", d.Name)))),
            ("qualification", string.IsNullOrWhiteSpace(d.Specialization) ? null : Arr(Obj(("code", Concept(d.Specialization)))))), d.CreatedDate);

        public static FhirEntry Organization(Hospital h, HospitalNationalNumber? n = null) => new(New("Organization", h.Id,
            ("identifier", Arr(Identifier("hospital-code", h.Code), National(HpiOSystem, n?.HpiO, Coding(NumberTypesAu, "NOI"), "HPI-O"), National(AbnSystem, n?.Abn, Coding(NumberTypes, "XX"), "ABN"))), ("active", h.IsActive), ("name", h.Name),
            ("telecom", Arr(string.IsNullOrWhiteSpace(h.Phone) ? null : Obj(("system", "phone"), ("value", h.Phone)))),
            ("address", Arr(Obj(("text", h.Address), ("city", h.City))))), h.CreatedDate);

        // ── Visits ──
        private static FhirEntry Encounter(string id, string status, string cls, string clsName, int patientId, int? hospitalId, int? doctorId, string? doctor, DateTime from, DateTime? to, string? reason) => new(New("Encounter", id,
            ("status", status), ("class", Coding(Hl7 + "v3-ActCode", cls, clsName)), ("subject", Ref("Patient", patientId)),
            ("participant", doctorId is null or 0 ? null : Arr(Obj(("individual", Ref("Practitioner", doctorId, doctor))))),
            ("period", Period(from, to)), ("reasonCode", string.IsNullOrWhiteSpace(reason) ? null : Arr(Concept(reason))),
            ("serviceProvider", hospitalId.HasValue ? Ref("Organization", hospitalId) : null)), from, status);

        public static FhirEntry Encounter(OPDVisit v) => Encounter($"opd-{v.Id}", "finished", "AMB", "ambulatory", v.PatientId, v.HospitalId, v.DoctorId, v.Doctor?.Name, v.VisitDate, null, v.Symptoms);
        public static FhirEntry Encounter(IPDAdmission a) => Encounter($"ipd-{a.Id}", a.Status == "Admitted" ? "in-progress" : "finished", "IMP", "inpatient encounter", a.PatientId, a.HospitalId, a.DoctorId, a.Doctor?.Name, a.AdmissionDate, a.DischargeDate, a.Diagnosis);
        public static FhirEntry Encounter(EmergencyVisit v) => Encounter($"ed-{v.Id}",
            v.Status switch { EmergencyVisit.AwaitingTriage => "arrived", EmergencyVisit.Waiting => "triaged", EmergencyVisit.InTreatment or EmergencyVisit.Observation => "in-progress", EmergencyVisit.LeftBeforeTreatment => "cancelled", _ => "finished" },
            "EMER", "emergency", v.PatientId, v.HospitalId, v.DoctorId, v.Doctor?.Name, v.ArrivedAt, v.DispositionAt, v.PresentingComplaint);

        private static JsonObject? EncounterRef(string type, int? id) => id is not > 0 ? null : type switch
        {
            EncounterTypes.Opd => Ref("Encounter", $"opd-{id}"), EncounterTypes.Ipd => Ref("Encounter", $"ipd-{id}"), EncounterTypes.Emergency => Ref("Encounter", $"ed-{id}"), _ => null
        };

        /// <param name="minutes">Slot length of the doctor's schedule. FHIR needs an end; without a slot the end equals the start and a comment says so.</param>
        public static FhirEntry Appointment(Appointment a, int? minutes)
        {
            var status = a.Status switch { "Completed" => "fulfilled", "Cancelled" => "cancelled", "Pending" => "proposed", "No Show" or "No-Show" or "NoShow" => "noshow", _ => "booked" };
            var start = a.AppointmentDate.Date + a.AppointmentTime;
            return new(New("Appointment", a.Id, ("status", status), ("appointmentType", string.IsNullOrWhiteSpace(a.AppointmentType) ? null : Concept(a.AppointmentType)),
                ("reasonCode", string.IsNullOrWhiteSpace(a.Symptoms) ? null : Arr(Concept(a.Symptoms))), ("start", Time(start)), ("end", Time(start.AddMinutes(minutes ?? 0))), ("comment", minutes == null ? "The length was not recorded." : null),
                ("participant", Arr(Obj(("actor", Ref("Patient", a.PatientId)), ("status", status == "proposed" ? "needs-action" : "accepted")), Obj(("actor", Ref("Practitioner", a.DoctorId, a.Doctor?.Name)), ("status", status == "proposed" ? "needs-action" : "accepted"))))), start, status);
        }

        // ── Observations ──
        // The codes AU Core 2.0.0 prescribes beside LOINC (package hl7.fhir.au.core, profiles au-core-bloodpressure to au-core-resprate).
        private const string SnomedCt = "http://snomed.info/sct";
        private static readonly Dictionary<string, string> SnomedOf = new()
        {
            ["85354-9"] = "75367002", ["8480-6"] = "271649006", ["8462-4"] = "271650006", ["8302-2"] = "50373000", ["8310-5"] = "386725007", ["29463-7"] = "27113001", ["8867-4"] = "364075005", ["9279-1"] = "86290005"
        };

        /// <param name="snomed">Also send the SNOMED CT codes: only for clients with that right.</param>
        public static IEnumerable<FhirEntry> Observations(VitalSign v, bool snomed = false)
        {
            JsonObject? Second(string? loinc) => snomed && loinc != null && SnomedOf.TryGetValue(loinc, out var code) ? Coding(SnomedCt, code) : null;
            FhirEntry One(string key, string name, string? loinc, decimal? value, string unit, string ucum, JsonArray? parts = null) => new(New("Observation", $"vital-{v.Id}-{key}",
                ("status", "final"), ("category", Arr(Concept(null, Coding(Hl7 + "observation-category", "vital-signs", "Vital Signs")))),
                ("code", Concept(name, loinc == null ? null : Coding(Loinc, loinc), Second(loinc))), ("subject", Ref("Patient", v.PatientId)), ("encounter", EncounterRef(v.EncounterType, v.EncounterId)),
                ("effectiveDateTime", Time(v.RecordedAt)), ("performer", Arr(Name(v.RecordedBy))), ("valueQuantity", value == null ? null : Quantity(value.Value, unit, ucum)), ("component", parts)), v.RecordedAt, "final", "vital-signs");
            if (v.Temperature.HasValue) yield return One("temperature", "Body temperature", "8310-5", v.Temperature, "°C", "Cel");
            if (v.Pulse.HasValue) yield return One("pulse", "Heart rate", "8867-4", v.Pulse, "beats/minute", "/min");
            if (v.RespiratoryRate.HasValue) yield return One("respiration", "Respiratory rate", "9279-1", v.RespiratoryRate, "breaths/minute", "/min");
            if (v.OxygenSaturation.HasValue) yield return One("oxygen", v.OnOxygen ? "Oxygen saturation (on oxygen)" : "Oxygen saturation", "2708-6", v.OxygenSaturation, "%", "%");
            if (v.WeightKg.HasValue) yield return One("weight", "Body weight", "29463-7", v.WeightKg, "kg", "kg");
            if (v.HeightCm.HasValue) yield return One("height", "Body height", "8302-2", v.HeightCm, "cm", "cm");
            if (v.BloodGlucose.HasValue) yield return One("glucose", "Blood glucose", null, v.BloodGlucose, "mmol/L", "mmol/L");
            if (v.PainScore.HasValue) yield return One("pain", "Pain score 0-10", "72514-3", v.PainScore, "score", "{score}");
            if (v.SystolicBp.HasValue || v.DiastolicBp.HasValue)
                yield return One("bp", "Blood pressure", "85354-9", null, "", "", Arr(
                    v.SystolicBp.HasValue ? Obj(("code", Concept("Systolic blood pressure", Coding(Loinc, "8480-6"), Second("8480-6"))), ("valueQuantity", Quantity(v.SystolicBp.Value, "mmHg", "mm[Hg]"))) : null,
                    v.DiastolicBp.HasValue ? Obj(("code", Concept("Diastolic blood pressure", Coding(Loinc, "8462-4"), Second("8462-4"))), ("valueQuantity", Quantity(v.DiastolicBp.Value, "mmHg", "mm[Hg]"))) : null));
        }

        /// <summary>
        /// "500 mg" as number and unit. FHIR allows a dosage only with a quantity. Anything that could be read in two ways
        /// ("1,000 mg", "1-2 tablets") is not guessed: it is sent as a note in the words of the nurse.
        /// </summary>
        public static (decimal Value, string Unit)? Dose(string? text) =>
            System.Text.RegularExpressions.Regex.Match(text?.Trim() ?? "", @"^(\d{1,7}(?:\.\d{1,4})?)\s*([\p{L}µ%][\p{L}µ%/ ]{0,40})$") is { Success: true } m
                ? (decimal.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), m.Groups[2].Value.Trim()) : null;

        private static JsonObject Quantity(decimal value, string unit, string? ucum) => ucum == null ? Obj(("value", value), ("unit", unit)) : Obj(("value", value), ("unit", unit), ("system", Ucum), ("code", ucum));

        /// <summary>Not signed by a pathologist: preliminary.</summary>
        private static string LabStatus(LabResult r) => r.SignedOffAt.HasValue ? "final" : "preliminary";

        public static FhirEntry Observation(LabResult r)
        {
            var date = r.ResultDate ?? r.OrderDate;
            // A plain number becomes a quantity; anything else ("< 5", "positive") stays the text the laboratory wrote.
            var plain = decimal.TryParse(r.ResultValue, System.Globalization.NumberStyles.AllowDecimalPoint | System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out var number);
            return new(New("Observation", $"lab-{r.Id}", ("status", LabStatus(r)), ("category", Arr(Concept(null, Coding(Hl7 + "observation-category", "laboratory", "Laboratory")))),
                ("code", Concept(r.LabTest?.TestName, string.IsNullOrWhiteSpace(r.LabTest?.TestCode) ? null : Coding("urn:medyxhms:lab-test", r.LabTest!.TestCode))), ("subject", Ref("Patient", r.PatientId)),
                ("effectiveDateTime", Time(r.CollectedAt ?? date)), ("issued", Time(date)), ("performer", Arr(Name(r.VerifiedBy))),
                ("valueQuantity", plain ? Quantity(number, r.Unit, null) : null), ("valueString", plain ? null : $"{r.ResultValue} {r.Unit}".Trim()),
                ("interpretation", string.IsNullOrWhiteSpace(r.Interpretation) ? null : Arr(Concept(r.Interpretation))),
                ("referenceRange", string.IsNullOrWhiteSpace(r.NormalRange) ? null : Arr(Obj(("text", r.NormalRange))))), date, LabStatus(r), "laboratory");
        }

        public static FhirEntry Report(LabResult r)
        {
            var date = r.ResultDate ?? r.OrderDate;
            return new(New("DiagnosticReport", $"lab-{r.Id}", ("identifier", Arr(Identifier("lab-order", r.OrderNumber))), ("status", LabStatus(r)),
                ("category", Arr(Concept("Laboratory", Coding(Hl7 + "v2-0074", "LAB", "Laboratory")))), ("code", Concept(r.LabTest?.TestName)), ("subject", Ref("Patient", r.PatientId)),
                ("effectiveDateTime", Time(r.CollectedAt ?? date)), ("issued", Time(date)), ("performer", Arr(Name(r.SignedOffBy))), ("result", Arr(Ref("Observation", $"lab-{r.Id}")))), date, LabStatus(r), "LAB");
        }

        /// <param name="study">Only authorised reports are sent.</param>
        public static FhirEntry Report(RadiologyResult r, ImagingStudy study)
        {
            var date = study.AuthorisedAt ?? r.ResultDate ?? r.OrderDate;
            return new(New("DiagnosticReport", $"imaging-{r.Id}", ("identifier", Arr(Identifier("imaging-order", r.OrderNumber), string.IsNullOrWhiteSpace(study.StudyInstanceUid) ? null : Obj(("system", "urn:dicom:uid"), ("value", "urn:oid:" + study.StudyInstanceUid)))),
                ("status", "final"), ("category", Arr(Concept("Radiology", Coding(Hl7 + "v2-0074", "RAD", "Radiology")))), ("code", Concept(r.RadiologyTest?.TestName)), ("subject", Ref("Patient", r.PatientId)),
                ("effectiveDateTime", Time(r.ResultDate ?? r.OrderDate)), ("issued", Time(date)), ("performer", Arr(Name(study.AuthorisedBy))),
                ("conclusion", string.Join("\n\n", new[] { r.Findings, r.Impression }.Where(t => !string.IsNullOrWhiteSpace(t))))), date, "final", "RAD");
        }

        // ── Chart ──
        public static FhirEntry Condition(PatientProblem p) => new(New("Condition", p.Id,
            ("clinicalStatus", Concept(null, Coding(Hl7 + "condition-clinical", p.Status == "Resolved" ? "resolved" : "active"))),
            ("category", Arr(Concept(null, Coding(Hl7 + "condition-category", "problem-list-item", "Problem List Item")))),
            ("code", Concept(p.Description, CodeOf(p.CodeSystem, p.Code))), ("subject", Ref("Patient", p.PatientId)), ("onsetDateTime", p.OnsetDate.HasValue ? Day(p.OnsetDate.Value) : null),
            ("abatementDateTime", p.ResolvedDate.HasValue ? Day(p.ResolvedDate.Value) : null), ("recordedDate", Time(p.RecordedAt)), ("note", Note(p.Notes))), p.RecordedAt, p.Status == "Resolved" ? "resolved" : "active");

        public static FhirEntry Allergy(PatientAllergy a, PatientAllergyReview? review) => new(New("AllergyIntolerance", a.Id,
            ("clinicalStatus", Concept(null, Coding(Hl7 + "allergyintolerance-clinical", a.Status == "Active" ? "active" : "inactive"))),
            ("verificationStatus", Concept(null, Coding(Hl7 + "allergyintolerance-verification", review?.VerificationStatus switch { PatientAllergyReview.Verified => "confirmed", PatientAllergyReview.Refuted => "refuted", _ => "unconfirmed" }))),
            ("category", a.AllergyType switch { "Medication" => Arr("medication"), "Food" => Arr("food"), "Environment" => Arr("environment"), _ => null }),
            ("code", Concept(a.Substance)), ("patient", Ref("Patient", a.PatientId)), ("recordedDate", Time(a.RecordedAt)), ("recorder", Name(a.RecordedBy)),
            ("reaction", string.IsNullOrWhiteSpace(a.Reaction) ? null : Arr(Obj(("manifestation", Arr(Concept(a.Reaction))), ("severity", a.Severity switch { "Mild" => "mild", "Moderate" => "moderate", "Severe" => "severe", _ => null })))),
            ("note", string.IsNullOrWhiteSpace(a.Reaction) && a.Severity != "Unknown" ? Note("Severity: " + a.Severity) : null)), a.RecordedAt, a.Status == "Active" ? "active" : "inactive");

        /// <summary>Free text of the registration form: a receiver must not believe that no allergy is known.</summary>
        public static FhirEntry AllergyText(Patient p, string text, int number) => new(New("AllergyIntolerance", $"text-{p.Id}-{number}",
            ("clinicalStatus", Concept(null, Coding(Hl7 + "allergyintolerance-clinical", "active"))), ("verificationStatus", Concept(null, Coding(Hl7 + "allergyintolerance-verification", "unconfirmed"))),
            ("code", Concept(text)), ("patient", Ref("Patient", p.Id)), ("note", Note("Free text from the registration form."))), p.CreatedDate, "active");

        private static JsonObject MedicineConcept(MedicationOrder o, MedicineLink? link) => Concept(o.MedicineName, link == null ? null : CodeOf(link.CodeSystem, link.Code));

        public static FhirEntry MedicationRequest(MedicationOrder o, MedicineLink? link)
        {
            var status = o.Status switch { MedicationOrder.Pending => "draft", MedicationOrder.Active => "active", MedicationOrder.Stopped => "stopped", _ => "completed" };
            return new(New("MedicationRequest", o.Id, ("status", status), ("statusReason", string.IsNullOrWhiteSpace(o.StopReason) ? null : Concept(o.StopReason)), ("intent", "order"),
                ("medicationCodeableConcept", MedicineConcept(o, link)), ("subject", Ref("Patient", o.PatientId)), ("encounter", EncounterRef(o.EncounterType, o.EncounterId)), ("authoredOn", Time(o.OrderedAt)), ("requester", Name(o.PrescriberName)),
                ("dosageInstruction", Arr(Obj(("text", $"{o.Dose}, {o.Route}, {o.Frequency}{(o.ScheduleTimes == "" ? "" : " at " + o.ScheduleTimes)}{(o.Instructions == "" ? "" : ". " + o.Instructions)}"), ("asNeededBoolean", o.IsPrn), ("route", Concept(o.Route)),
                    ("timing", Obj(("repeat", Obj(("boundsPeriod", Period(o.StartAt, o.EndAt)))))))))), o.OrderedAt, status);
        }

        public static FhirEntry Administration(MedicationAdministration a, MedicationOrder o, MedicineLink? link)
        {
            var status = a.Outcome == "Given" ? "completed" : "not-done";
            var dose = Dose(a.DoseGiven);
            return new(New("MedicationAdministration", a.Id, ("status", status), ("statusReason", status == "completed" ? null : Arr(Concept($"{a.Outcome}: {a.Reason}".TrimEnd(':', ' ')))), ("medicationCodeableConcept", MedicineConcept(o, link)),
                ("subject", Ref("Patient", o.PatientId)), ("context", EncounterRef(o.EncounterType, o.EncounterId)), ("effectiveDateTime", Time(a.AdministeredAt)), ("performer", string.IsNullOrWhiteSpace(a.NurseName) ? null : Arr(Obj(("actor", Name(a.NurseName))))),
                ("request", Ref("MedicationRequest", o.Id)), ("note", status == "completed" ? Note(string.Join(". ", new[] { dose == null ? $"Dose given: {a.DoseGiven}, route: {o.Route}" : "", a.Reason }.Where(t => !string.IsNullOrWhiteSpace(t)))) : null),
                ("dosage", status == "completed" && dose is { } d ? Obj(("text", a.DoseGiven), ("route", Concept(o.Route)), ("dose", Quantity(d.Value, d.Unit, null))) : null)), a.AdministeredAt, status);
        }

        public static FhirEntry ServiceRequest(ClinicalOrder o)
        {
            var status = o.Status switch { ClinicalOrder.AwaitingAuthorisation => "draft", ClinicalOrder.Completed => "completed", ClinicalOrder.Cancelled or ClinicalOrder.Rejected => "revoked", _ => "active" };
            return new(New("ServiceRequest", o.Id, ("identifier", Arr(Identifier("order", o.OrderNumber))), ("status", status), ("intent", "order"), ("category", Arr(Concept(o.OrderType))),
                ("priority", o.Priority.ToUpperInvariant() switch { "STAT" => "stat", "URGENT" => "urgent", _ => "routine" }), ("code", Concept(o.Description)), ("subject", Ref("Patient", o.PatientId)), ("encounter", EncounterRef(o.EncounterType, o.EncounterId)),
                ("authoredOn", Time(o.OrderedAt)), ("requester", Name(o.OrderedBy)), ("reasonCode", string.IsNullOrWhiteSpace(o.ClinicalReason) ? null : Arr(Concept(o.ClinicalReason)))), o.OrderedAt, status);
        }

        public static FhirEntry Procedure(OTSchedule s)
        {
            var status = s.Status switch { "Completed" => "completed", "Cancelled" => "not-done", "In Progress" => "in-progress", _ => "preparation" };
            return new(New("Procedure", s.Id, ("status", status), ("statusReason", string.IsNullOrWhiteSpace(s.CancelReason) ? null : Concept(s.CancelReason)), ("code", Concept(s.ProcedureName)), ("subject", Ref("Patient", s.PatientId)),
                ("performedPeriod", s.StartedAt.HasValue ? Period(s.StartedAt, s.CompletedAt) : null), ("performer", string.IsNullOrWhiteSpace(s.SurgeonName) ? null : Arr(Obj(("actor", s.SurgeonDoctorId.HasValue ? Ref("Practitioner", s.SurgeonDoctorId, s.SurgeonName) : Name(s.SurgeonName)))))), s.ScheduledDate, status);
        }

        public static FhirEntry Document(DischargeSummary d)
        {
            var text = new StringBuilder("DISCHARGE SUMMARY\n");
            foreach (var (title, body) in new[] { ("Admitted", Day(d.AdmissionDate)), ("Discharged", Day(d.DischargeDate)), ("Condition", d.ConditionAtDischarge), ("Reason for admission", d.ReasonForAdmission), ("Final diagnosis", d.FinalDiagnosis), ("Course", d.HospitalCourse), ("Procedures", d.ProceduresPerformed), ("Investigations", d.InvestigationsSummary) })
                if (!string.IsNullOrWhiteSpace(body)) text.Append('\n').Append(title).Append(": ").Append(body.Trim()).Append('\n');
            return new(New("DocumentReference", d.Id, ("status", "current"), ("docStatus", "final"), ("type", Concept("Discharge summary", Coding(Loinc, "18842-5", "Discharge summary"))), ("subject", Ref("Patient", d.PatientId)), ("date", Time(d.DischargeDate)),
                ("content", Arr(Obj(("attachment", Obj(("contentType", "text/plain; charset=utf-8"), ("title", "Discharge summary"), ("data", Convert.ToBase64String(Encoding.UTF8.GetBytes(text.ToString())))))))),
                ("context", Obj(("encounter", Arr(Ref("Encounter", $"ipd-{d.IPDAdmissionId}")))))), d.DischargeDate, "current");
        }
    }
}
