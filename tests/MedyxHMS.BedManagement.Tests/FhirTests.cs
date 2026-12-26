using System.Text.Json;
using Hl7.Fhir.Model;
using Hl7.Fhir.Serialization;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Implementations;
using MedyxHMS.Services.Integration;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Task = System.Threading.Tasks.Task;
using ImagingStudy = MedyxHMS.Models.ImagingStudy;
using MedicationAdministration = MedyxHMS.Models.MedicationAdministration;

// Purpose: The FHIR interface: valid resources, the boundary between hospitals, confidential charts, searches and access.
// All people are synthetic.
namespace MedyxHMS.BedManagement.Tests
{
    // Both groups unpack the HL7 definitions into the same temporary folder, so they must not run at the same time.
    [Collection("HL7 definitions")]
    public class FhirTests
    {
        private static readonly JsonSerializerOptions Strict = new JsonSerializerOptions().ForFhir(ModelInfo.ModelInspector);
        private static readonly DateTime When = new(2026, 3, 4, 10, 30, 0, DateTimeKind.Local);
        private readonly HospitalContext _scope = new();
        private readonly ApplicationDbContext _db;
        private readonly FhirService _fhir;

        public FhirTests()
        {
            _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, _scope);
            _db.Hospitals.AddRange(new Hospital { Id = 1, Code = "H1", Name = "Hospital One" }, new Hospital { Id = 2, Code = "H2", Name = "Hospital Two" });
            _db.Doctors.Add(new Doctor { Id = 1, FirstName = "Test", LastName = "Doctor", Specialization = "General", LicenseNumber = "L1", IsActive = true });
            foreach (var (id, last) in new[] { (1, "Alpha"), (2, "Beta"), (3, "Gamma"), (4, "Delta") })
                _db.Patients.Add(new MedyxHMS.Models.Patient { Id = id, PatientId = "P-" + id, FirstName = "Synthetic", LastName = last, Gender = "Female", DateOfBirth = new DateTime(1980, id, 1), Phone = "0", Email = id + "@test.local", Address = "1 Test Street", City = "Test", Allergies = id == 1 ? "Testwool" : "", IsActive = true });
            // 1 and 4 belong to hospital one (4 is confidential), 2 to hospital two, 3 to none.
            foreach (var (patient, hospital) in new[] { (1, 1), (4, 1), (2, 2) })
                _db.Appointments.Add(new MedyxHMS.Models.Appointment { PatientId = patient, HospitalId = hospital, DoctorId = 1, AppointmentDate = When.Date, AppointmentTime = When.TimeOfDay, Status = "Scheduled", AppointmentType = "Consultation", Symptoms = "Test" });
            _db.PatientRestrictions.Add(new PatientRestriction { PatientId = 4, Reason = "Test", IsActive = true });
            _db.DoctorShifts.Add(new DoctorShift { DoctorId = 1, DayOfWeek = (int)When.DayOfWeek, StartTime = TimeSpan.FromHours(9), EndTime = TimeSpan.FromHours(12), SlotDurationMinutes = 20 });
            _db.OPDVisits.Add(new OPDVisit { Id = 1, HospitalId = 1, PatientId = 1, DoctorId = 1, VisitDate = When, Symptoms = "Test" });
            _db.OPDVisits.Add(new OPDVisit { Id = 2, HospitalId = 2, PatientId = 1, DoctorId = 1, VisitDate = When, Symptoms = "Other hospital" });
            _db.IPDAdmissions.Add(new IPDAdmission { Id = 1, HospitalId = 1, PatientId = 1, DoctorId = 1, AdmissionDate = When, Status = "Admitted", Diagnosis = "Test" });
            _db.EmergencyVisits.Add(new EmergencyVisit { Id = 1, HospitalId = 1, PatientId = 1, ArrivedAt = When, PresentingComplaint = "Test" });
            _db.VitalSigns.Add(new VitalSign { Id = 1, PatientId = 1, EncounterType = EncounterTypes.Ipd, EncounterId = 1, RecordedAt = When, Temperature = 37.2m, Pulse = 70, RespiratoryRate = 14, SystolicBp = 120, DiastolicBp = 80, OxygenSaturation = 98, WeightKg = 70, HeightCm = 170, PainScore = 2, BloodGlucose = 5.5m, RecordedBy = "Test nurse" });
            _db.VitalSigns.Add(new VitalSign { Id = 2, PatientId = 1, RecordedAt = When, Pulse = 700, IsStruckOut = true });
            _db.LabTests.Add(new LabTest { Id = 1, TestName = "Synthetic test", TestCode = "SYN" });
            _db.LabResults.Add(new LabResult { Id = 1, HospitalId = 1, PatientId = 1, LabTestId = 1, OrderNumber = "L-1", OrderDate = When, ResultDate = When, ResultValue = "5.4", Unit = "mmol/L", NormalRange = "4-6", Interpretation = "Normal", Status = "Completed", SignedOffAt = When, SignedOffBy = "Test pathologist" });
            _db.LabResults.Add(new LabResult { Id = 2, HospitalId = 1, PatientId = 1, LabTestId = 1, OrderNumber = "L-2", OrderDate = When, ResultDate = When.AddDays(1), ResultValue = "< 5", Status = "Completed" });
            _db.LabResults.Add(new LabResult { Id = 3, HospitalId = 1, PatientId = 1, LabTestId = 1, OrderNumber = "L-3", OrderDate = When, ResultValue = "99", Status = "In Progress" });
            _db.RadiologyTests.Add(new RadiologyTest { Id = 1, TestName = "Synthetic image" });
            foreach (var id in new[] { 1, 2 }) _db.RadiologyResults.Add(new RadiologyResult { Id = id, HospitalId = 1, PatientId = 1, RadiologyTestId = 1, OrderNumber = "R-" + id, OrderDate = When, Findings = "Test findings", Impression = "Test" });
            _db.ImagingStudies.Add(new ImagingStudy { HospitalId = 1, RadiologyResultId = 1, StudyInstanceUid = "1.2.3", AuthorisedAt = When, AuthorisedBy = "Test radiologist" });
            _db.ImagingStudies.Add(new ImagingStudy { HospitalId = 1, RadiologyResultId = 2 });
            _db.PatientProblems.Add(new PatientProblem { Id = 1, PatientId = 1, Description = "Synthetic problem", Code = "X1", CodeSystem = "ICD-10", OnsetDate = When, Notes = "Test" });
            _db.PatientProblems.Add(new PatientProblem { Id = 2, PatientId = 1, Description = "Wrong", Status = "Entered in error" });
            _db.PatientAllergies.Add(new PatientAllergy { Id = 1, PatientId = 1, Substance = "Synthetol", Reaction = "Rash", Severity = "Severe" });
            _db.Medicines.Add(new Medicine { Id = 1, Name = "Testamycin 250", GenericName = "testamycin", HospitalId = 1, IsActive = true });
            _db.MedicineLinks.Add(new MedicineLink { MedicineId = 1, CodeSystem = "SNOMED CT-AU", Code = "123" });
            _db.MedicationOrders.Add(new MedicationOrder { Id = 1, HospitalId = 1, PatientId = 1, MedicineId = 1, MedicineName = "Testamycin 250", Dose = "1 tablet", Route = "Oral", Frequency = "Twice daily", ScheduleTimes = "08:00,20:00", StartAt = When, OrderedAt = When, PrescriberName = "Test doctor", Status = MedicationOrder.Active });
            _db.MedicationAdministrations.Add(new MedicationAdministration { Id = 1, MedicationOrderId = 1, AdministeredAt = When, Outcome = "Given", DoseGiven = "1 tablet", NurseName = "Test nurse" });
            _db.MedicationAdministrations.Add(new MedicationAdministration { Id = 2, MedicationOrderId = 1, AdministeredAt = When, Outcome = "Refused", Reason = "Test", NurseName = "Test nurse" });
            _db.ClinicalOrders.Add(new ClinicalOrder { Id = 1, HospitalId = 1, PatientId = 1, OrderNumber = "O-1", OrderType = ClinicalOrder.Laboratory, Description = "Synthetic test", ClinicalReason = "Test", Status = ClinicalOrder.Authorised, OrderedAt = When, OrderedBy = "Test doctor" });
            _db.OTSchedules.Add(new OTSchedule { Id = 1, HospitalId = 1, PatientId = 1, ProcedureName = "Synthetic procedure", SurgeonName = "Test Doctor", SurgeonDoctorId = 1, OperationTheatreNumber = "1", Notes = "", ScheduledDate = When, StartedAt = When, CompletedAt = When.AddHours(1), Status = "Completed" });
            foreach (var (id, status) in new[] { (1, DischargeSummary.StatusCompleted), (2, DischargeSummary.StatusDraft) })
                _db.DischargeSummaries.Add(new DischargeSummary { Id = id, HospitalId = 1, IPDAdmissionId = 1, PatientId = 1, AdmissionDate = When, DischargeDate = When, FinalDiagnosis = "Test", Status = status });
            _db.SaveChanges();
            _scope.FilterEnabled = true;
            _scope.ActiveHospitalId = 1;
            _fhir = new FhirService(_db);
        }

        private async Task<FhirPage> Find(string type, params (string, string)[] query) => (await _fhir.SearchAsync(type, query.ToDictionary(q => q.Item1, q => q.Item2))).Page;
        private static string IdOf(System.Text.Json.Nodes.JsonObject o) => (string)o["id"]!;
        private static async Task<FhirException> Refused(int status, Func<Task> work) { var ex = await Assert.ThrowsAsync<FhirException>(work); Assert.Equal(status, ex.Status); return ex; }

        /// <summary>The model of HL7 for .NET refuses unknown elements, wrong codes, wrong formats and missing required parts.</summary>
        [Fact]
        public async Task EveryResourceType_IsValidR4_AndCanBeReadById()
        {
            foreach (var type in FhirService.Supported.Keys)
            {
                var page = await Find(type, type switch { "Patient" => ("name", "Alpha"), "Practitioner" or "Organization" => ("_count", "50"), _ => ("patient", "1") });
                Assert.True(page.Total > 0, type + " was empty");
                foreach (var item in page.Items)
                {
                    var parsed = JsonSerializer.Deserialize<Resource>(item.ToJsonString(), Strict)!;
                    Assert.Equal(type, parsed.TypeName);
                    var problems = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
                    Assert.True(Hl7.Fhir.Validation.DotNetAttributeValidation.TryValidate(parsed, problems, true), type + ": " + string.Join("; ", problems.Select(p => p.ErrorMessage)));
                    Assert.Equal(item.ToJsonString(), (await _fhir.ReadAsync(type, IdOf(item))).Resource.ToJsonString());
                }
            }
        }

        private static readonly Lazy<Firely.Fhir.Validation.Validator> Profiles = new(() =>
        {
            var definitions = new Hl7.Fhir.Specification.Source.CachedResolver(Hl7.Fhir.Specification.Source.ZipSource.CreateValidationSource());
            return new(definitions, new Hl7.Fhir.Specification.Terminology.LocalTerminologyService(definitions));
        });

        /// <summary>
        /// The profile validator of Firely against the published R4 definitions: cardinality, invariants, references and
        /// required code sets, the vital signs profiles included. Code systems that HL7 does not publish cannot be checked here.
        /// </summary>
        [Theory, InlineData(false), InlineData(true)]
        public async Task EveryResource_PassesTheOfficialR4Definitions(bool snomed)
        {
            _fhir.Snomed = snomed;
            var report = new List<string>();
            var counted = 0;
            foreach (var type in FhirService.Supported.Keys)
                foreach (var item in (await Find(type, type switch { "Patient" => ("name", "Alpha"), "Practitioner" or "Organization" => ("_count", "50"), _ => ("patient", "1") })).Items)
                {
                    var resource = JsonSerializer.Deserialize<Resource>(item.ToJsonString(), Strict)!;
                    counted++;
                    foreach (var issue in Profiles.Value.Validate(resource).Issue)
                        report.Add($"{issue.Severity}|{type}/{resource.Id}|{issue.Code}|{string.Join(",", issue.Expression)}|{issue.Details?.Text ?? issue.Diagnostics}");
                }
            if (Environment.GetEnvironmentVariable("MEDYX_FHIR_REPORT") is { Length: > 0 } file) await File.WriteAllLinesAsync(file, report.Prepend($"{counted} resources of {FhirService.Supported.Count} types"));
            Assert.True(counted >= FhirService.Supported.Count);
            Assert.DoesNotContain(report, r => r.StartsWith("Error") || r.StartsWith("Fatal"));
        }

        /// <summary>AU Core 2.0.0 demands these pairs. Without the right only the LOINC code is sent. The HL7 validator is run by tests/browser/au-core.js.</summary>
        [Fact]
        public async Task VitalSigns_CarrySnomedCodes_OnlyWithTheRight()
        {
            async Task<string> Codes() => string.Join(" ", (await Find("Observation", ("patient", "1"), ("category", "vital-signs"))).Items.Select(i => JsonSerializer.Deserialize<Observation>(i.ToJsonString(), Strict)!)
                .SelectMany(o => o.Component.Select(c => c.Code).Prepend(o.Code)).Where(c => c.Coding.Any(x => x.System == "http://snomed.info/sct"))
                .Select(c => $"{c.Coding.Single(x => x.System == "http://loinc.org").Code}={c.Coding.Single(x => x.System == "http://snomed.info/sct").Code}").Order());
            Assert.Equal("", await Codes());
            _fhir.Snomed = true;
            Assert.Equal("29463-7=27113001 8302-2=50373000 8310-5=386725007 8462-4=271650006 8480-6=271649006 85354-9=75367002 8867-4=364075005 9279-1=86290005", await Codes());
        }

        [Theory]
        [InlineData("500 mg", "500", "mg")]
        [InlineData("2.5mL", "2.5", "mL")]
        [InlineData("1 tablet", "1", "tablet")]
        [InlineData("1,000 mg", null, null)]
        [InlineData("1-2 tablets", null, null)]
        [InlineData("half a tablet", null, null)]
        [InlineData("10", null, null)]
        [InlineData("", null, null)]
        public void ADose_IsNeverGuessed(string text, string? value, string? unit) =>
            Assert.Equal(value == null ? null : (decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture), unit!), FhirMapper.Dose(text));

        [Fact]
        public void TheValidator_FindsABrokenVitalSign()
        {
            // Proof that the check above can fail: a heart rate needs its unit, its code and its patient.
            var broken = new Observation { Id = "x", Status = ObservationStatus.Final, Meta = new() { Profile = new[] { "http://hl7.org/fhir/StructureDefinition/heartrate" } }, Code = new("http://loinc.org", "8867-4"), Value = new FhirString("fast") };
            Assert.False(Profiles.Value.Validate(broken).Success);
        }

        // ── Who is visible ──
        [Fact]
        public async Task Patients_OfOtherHospitals_WithoutRecords_OrConfidential_AreNotFound()
        {
            Assert.Equal(new[] { "1" }, (await Find("Patient", ("name", "Synthetic"))).Items.Select(IdOf));
            foreach (var id in new[] { "2", "3", "4", "999" }) await Refused(404, () => _fhir.ReadAsync("Patient", id));
            _scope.ActiveHospitalId = 2;
            Assert.Equal(new[] { "1", "2" }, (await Find("Patient", ("name", "Synthetic"))).Items.Select(IdOf));
        }

        [Fact]
        public async Task Records_OfAnotherHospital_AreNotGiven()
        {
            await Refused(404, () => _fhir.ReadAsync("Encounter", "opd-2"));
            Assert.DoesNotContain("opd-2", (await Find("Encounter", ("patient", "1"))).Items.Select(IdOf));
            Assert.Equal(0, (await Find("Encounter", ("_id", "opd-2"))).Total);
            Assert.Equal(0, (await Find("Appointment", ("patient", "2"))).Total);
            Assert.Equal(0, (await Find("Appointment", ("patient", "4"))).Total);
            _scope.ActiveHospitalId = 2;
            foreach (var type in new[] { "MedicationRequest", "MedicationAdministration", "ServiceRequest", "Procedure", "DiagnosticReport", "DocumentReference" }) Assert.Equal(0, (await Find(type, ("patient", "1"))).Total);
        }

        // ── What is sent ──
        [Fact]
        public async Task OnlyFinishedAndCorrectEntries_AreSent()
        {
            var seen = (await Find("Observation", ("patient", "1"), ("_count", "100"))).Items.Select(IdOf).ToList();
            Assert.DoesNotContain(seen, i => i.StartsWith("vital-2") || i == "lab-3");
            Assert.Equal(new[] { "imaging-1", "lab-1", "lab-2" }, (await Find("DiagnosticReport", ("patient", "1"))).Items.Select(IdOf).Order());
            Assert.Equal(new[] { "1" }, (await Find("Condition", ("patient", "1"))).Items.Select(IdOf));
            Assert.Equal(new[] { "1" }, (await Find("DocumentReference", ("patient", "1"))).Items.Select(IdOf));
        }

        [Fact]
        public async Task LabResult_WithoutSignature_IsPreliminary_AndTextStaysText()
        {
            var signed = (await _fhir.ReadAsync("Observation", "lab-1")).Resource;
            Assert.Equal("final", (string)signed["status"]!);
            Assert.Equal(5.4m, (decimal)signed["valueQuantity"]!["value"]!);
            var open = (await _fhir.ReadAsync("Observation", "lab-2")).Resource;
            Assert.Equal("preliminary", (string)open["status"]!);
            Assert.Equal("< 5", (string)open["valueString"]!);
        }

        [Fact]
        public async Task Allergies_IncludeUnverifiedFreeText_AsUnconfirmed()
        {
            var all = (await Find("AllergyIntolerance", ("patient", "1"))).Items;
            Assert.Equal(2, all.Count);
            Assert.All(all, a => Assert.Equal("unconfirmed", (string)a["verificationStatus"]!["coding"]![0]!["code"]!));
            Assert.Contains(all, a => (string)a["code"]!["text"]! == "Testwool");
        }

        [Fact]
        public async Task Codes_AreSentOnlyForKnownCodeSystems()
        {
            Assert.Equal("http://snomed.info/sct", (string)(await _fhir.ReadAsync("MedicationRequest", "1")).Resource["medicationCodeableConcept"]!["coding"]![0]!["system"]!);
            _db.MedicineLinks.Single().CodeSystem = "Something else";
            _db.SaveChanges();
            Assert.Null((await _fhir.ReadAsync("MedicationRequest", "1")).Resource["medicationCodeableConcept"]!["coding"]);
        }

        [Fact]
        public async Task Appointment_UsesTheSlotOfTheSchedule_AndNeverInventsALength()
        {
            var a = (await Find("Appointment", ("patient", "1"))).Items.Single();
            Assert.Equal(20, (DateTimeOffset.Parse((string)a["end"]!) - DateTimeOffset.Parse((string)a["start"]!)).TotalMinutes);
            _db.DoctorShifts.RemoveRange(_db.DoctorShifts);
            _db.SaveChanges();
            a = (await Find("Appointment", ("patient", "1"))).Items.Single();
            Assert.Equal((string)a["start"]!, (string)a["end"]!);
            Assert.Contains("not recorded", (string)a["comment"]!);
        }

        // ── Searching ──
        [Fact]
        public async Task Pages_CoverEverythingOnce()
        {
            var all = (await Find("Observation", ("patient", "1"), ("_count", "100"))).Items.Select(IdOf).ToList();
            var pages = new List<string>();
            for (var offset = 0; offset < all.Count; offset += 3) pages.AddRange((await Find("Observation", ("patient", "1"), ("_count", "3"), ("_offset", offset.ToString()))).Items.Select(IdOf));
            Assert.Equal(all, pages);
            Assert.Equal(100, (await Find("Observation", ("patient", "1"), ("_count", "5000"))).Count);
            var none = await Find("Observation", ("patient", "1"), ("_count", "0"));
            Assert.Empty(none.Items);
            Assert.Equal(all.Count, none.Total);
        }

        [Fact]
        public async Task Filters_Work()
        {
            Assert.Equal(2, (await Find("Observation", ("patient", "Patient/1"), ("category", "laboratory"))).Total);
            Assert.Equal(1, (await Find("Observation", ("patient", "1"), ("category", "laboratory"), ("status", "final"))).Total);
            Assert.Equal(1, (await Find("Observation", ("patient", "1"), ("category", "laboratory"), ("date", "gt2026-03-04"))).Total);
            Assert.Equal(1, (await Find("Observation", ("patient", "1"), ("category", "laboratory"), ("date", "ge2026-03-04&lt2026-03-05"))).Total);
            Assert.Equal(1, (await Find("Patient", ("birthdate", "1980-01-01"), ("gender", "female"))).Total);
            Assert.Equal(0, (await Find("Patient", ("identifier", "P-2"))).Total);
        }

        [Theory]
        [InlineData("Observation", "status", "final")]
        [InlineData("Patient", "gender", "female")]
        [InlineData("Patient", "name", "a")]
        [InlineData("Patient", "phone", "0")]
        [InlineData("Observation", "patient", "1 OR 1=1")]
        [InlineData("Observation", "patient:exact", "1")]
        [InlineData("Patient", "birthdate", "yesterday")]
        [InlineData("Patient", "birthdate", "xx1980")]
        [InlineData("Practitioner", "_count", "-1")]
        public async Task UnclearSearches_AreRefused(string type, string key, string value) => await Refused(400, () => Find(type, (key, value)));

        [Theory]
        [InlineData("Observation", "lab-abc")]
        [InlineData("Observation", "opd-1")]
        [InlineData("Observation", "vital-1-nothing")]
        [InlineData("Encounter", "1")]
        [InlineData("Patient", "-1")]
        [InlineData("Patient", "99999999999999")]
        public async Task UnknownIds_AreNotFound(string type, string id) => await Refused(404, () => _fhir.ReadAsync(type, id));

        // ── Clients ──
        [Fact]
        public async Task Client_NeedsTheRightSecret_AndLosesAccessAtOnce()
        {
            var (id, secret) = FhirAccess.NewCredentials();
            Assert.Equal(64, secret.Length);
            var client = new FhirClient { Name = "Test", Purpose = "Test", ClientId = id, SecretHash = FhirAccess.Hash(secret), HospitalId = 1, Resources = "Patient", ExpiresAt = DateTime.Now.AddDays(1) };
            _db.FhirClients.Add(client);
            _db.SaveChanges();
            var access = new FhirAccess(_db, new EphemeralDataProtectionProvider());
            Assert.Null(await access.SignInAsync(id, secret + "0"));
            Assert.Null(await access.SignInAsync(id, null));
            Assert.Null(await access.SignInAsync("medyx-unknown", secret));
            Assert.Null(await access.SignInAsync(null, null));
            var token = (await access.SignInAsync(id, secret))!.Value.Token;
            Assert.DoesNotContain(secret, token);
            Assert.Equal(client.Id, (await access.ClientOfAsync(token))!.Id);
            Assert.Null(await access.ClientOfAsync(token + "x"));
            Assert.Null(await access.ClientOfAsync(secret));
            Assert.Null(await new FhirAccess(_db, new EphemeralDataProtectionProvider()).ClientOfAsync(token));
            Assert.True(client.Allows("Patient"));
            Assert.False(client.Allows("Pat"));
            client.ExpiresAt = DateTime.Now.AddMinutes(-1);
            _db.SaveChanges();
            Assert.Null(await access.ClientOfAsync(token));
            client.ExpiresAt = DateTime.Now.AddDays(1);
            client.IsActive = false;
            _db.SaveChanges();
            Assert.Null(await access.ClientOfAsync(token));
            Assert.Null(await access.SignInAsync(id, secret));
        }
    }
}
