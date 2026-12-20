using MedyxHMS.Models;

// Purpose: Definitions of the structured clinical forms and of the specialist services that use them.
// The forms record what the clinician found and did. They contain no scoring, dosing or treatment rules; a hospital
// that needs a validated scale records the score it obtained with its own approved tool.
namespace MedyxHMS.Services.Clinical
{
    public enum FieldType { Text, LongText, Number, Select, YesNo, Date, DateTime }

    /// <param name="Key">Name used in the stored JSON; never rename one that is in use.</param>
    public sealed record FormField(string Key, string Label, FieldType Type, bool Required = false, string[]? Options = null,
        decimal? Min = null, decimal? Max = null);

    /// <param name="Roles">Roles that may complete the form (managers always may).</param>
    public sealed record FormDefinition(string Key, string Title, string Purpose, string[] Roles, FormField[] Fields);

    public sealed record SpecialtyDefinition(string Key, string Name, string Icon, string Description, string[] FormKeys);

    public static class ClinicalFormCatalog
    {
        private static readonly string[] Doctors = { "Doctor" };
        private static readonly string[] Nurses = { "Nurse" };
        private static readonly string[] Clinical = { "Doctor", "Nurse" };
        private static readonly string[] Therapy = { "Doctor", "Nurse", "Staff" };

        private static FormField T(string key, string label, bool required = false) => new(key, label, FieldType.Text, required);
        private static FormField L(string key, string label, bool required = false) => new(key, label, FieldType.LongText, required);
        private static FormField N(string key, string label, decimal min, decimal max, bool required = false) => new(key, label, FieldType.Number, required, null, min, max);
        private static FormField S(string key, string label, bool required, params string[] options) => new(key, label, FieldType.Select, required, options);
        private static FormField Y(string key, string label, bool required = true) => new(key, label, FieldType.YesNo, required);
        private static FormField D(string key, string label, bool required = false) => new(key, label, FieldType.Date, required);
        private static FormField DT(string key, string label, bool required = false) => new(key, label, FieldType.DateTime, required);

        public static readonly IReadOnlyList<FormDefinition> All = new[]
        {
            // ── Nursing ──
            new FormDefinition("nursing-admission", "Nursing admission assessment", "First full nursing assessment after the patient reaches the ward.", Nurses, new[]
            {
                L("reason", "Reason for admission in the patient's words", true),
                S("mobility", "Mobility", true, "Independent", "Needs aid", "Needs one person", "Needs two people", "Bed bound"),
                S("personalCare", "Washing and dressing", true, "Independent", "Needs some help", "Needs full help"),
                S("eating", "Eating and drinking", true, "Normal diet", "Needs help", "Modified diet", "Nil by mouth"),
                S("continence", "Continence", true, "Continent", "Sometimes incontinent", "Incontinent", "Catheter / stoma"),
                S("communication", "Communication", false, "No difficulty", "Hearing difficulty", "Sight difficulty", "Speech difficulty", "Interpreter needed"),
                L("skin", "Skin condition on arrival", true),
                T("fallsTool", "Falls risk: tool used and score"), T("pressureTool", "Pressure injury risk: tool used and score"),
                L("belongings", "Valuables and belongings"), L("dischargeNeeds", "Expected needs at discharge"),
            }),
            new FormDefinition("nursing-daily", "Daily nursing assessment", "Head-to-toe review during a shift.", Nurses, new[]
            {
                S("general", "General condition", true, "Improved", "Unchanged", "Worse"),
                L("breathing", "Breathing"), L("circulation", "Circulation"), L("skin", "Skin and pressure areas"),
                L("nutrition", "Nutrition and fluids"), L("elimination", "Elimination"), L("pain", "Pain and comfort"),
                L("lines", "Lines, drains and devices"), L("concerns", "Concerns to pass on"),
            }),
            new FormDefinition("wound-care", "Wound care record", "Wound assessment and dressing change.", Clinical, new[]
            {
                T("location", "Where on the body", true),
                S("type", "Type of wound", true, "Surgical", "Pressure injury", "Ulcer", "Burn", "Trauma", "Other"),
                N("length", "Length (cm)", 0, 200), N("width", "Width (cm)", 0, 200), N("depth", "Depth (cm)", 0, 50),
                L("appearance", "Appearance of wound bed and edges", true),
                S("exudate", "Exudate", true, "None", "Light", "Moderate", "Heavy"),
                Y("infectionSigns", "Signs of infection seen"), T("dressing", "Dressing used", true),
                D("nextChange", "Next dressing change"), L("notes", "Notes"),
            }),

            // ── Operation theatre ──
            new FormDefinition("ot-preop", "Pre-operative assessment", "Completed before the patient goes to theatre.", Clinical, new[]
            {
                L("history", "Relevant history", true), L("medicines", "Current medicines (including blood thinners)", true),
                L("allergies", "Allergies confirmed with the patient", true), L("examination", "Examination findings"),
                L("investigations", "Investigations reviewed"), T("asaGrade", "ASA grade given by the anaesthetist"),
                DT("fastingFrom", "Fasting since"), Y("consentSigned", "Signed consent in the record"),
                Y("siteMarked", "Operation site marked"),
                S("fitness", "Outcome", true, "Fit to proceed", "Needs further review", "Not fit to proceed"), L("plan", "Plan and notes"),
            }),
            new FormDefinition("ot-checklist", "Surgical safety checklist", "Sign in, time out and sign out, confirmed aloud by the team.", Clinical, new[]
            {
                Y("inIdentity", "SIGN IN – identity, site, procedure and consent confirmed"), Y("inSite", "SIGN IN – site marked or not applicable"),
                Y("inEquipment", "SIGN IN – anaesthesia equipment and medicines checked"), Y("inAllergy", "SIGN IN – allergies known to the team"),
                Y("inAirway", "SIGN IN – airway risk considered"), Y("inBlood", "SIGN IN – blood loss risk considered"),
                Y("outTeam", "TIME OUT – team members introduced by name and role"), Y("outConfirm", "TIME OUT – patient, site and procedure confirmed"),
                Y("outAntibiotic", "TIME OUT – antibiotic prophylaxis considered"), Y("outCritical", "TIME OUT – critical steps and concerns discussed"),
                Y("outImaging", "TIME OUT – essential imaging displayed or not applicable"),
                Y("offProcedure", "SIGN OUT – procedure recorded"), Y("offCounts", "SIGN OUT – instrument, sponge and needle counts correct"),
                Y("offSpecimen", "SIGN OUT – specimens labelled or none"), Y("offRecovery", "SIGN OUT – recovery concerns discussed"),
                L("notes", "Any item answered No: what was done"),
            }),
            new FormDefinition("ot-anaesthesia", "Anaesthesia record", "Anaesthetic given and events during the operation.", Doctors, new[]
            {
                S("type", "Type of anaesthesia", true, "General", "Spinal", "Epidural", "Regional block", "Local", "Sedation"),
                T("anaesthetist", "Anaesthetist", true), DT("startedAt", "Started", true), DT("endedAt", "Ended"),
                L("agents", "Medicines given, with doses and times", true), L("airway", "Airway management"),
                L("monitoring", "Monitoring and readings"), L("fluids", "Fluids and blood products"), L("events", "Events and problems"),
            }),
            new FormDefinition("ot-procedure", "Surgical procedure record", "Operation note written by the surgeon.", Doctors, new[]
            {
                T("procedure", "Procedure performed", true), T("surgeon", "Surgeon", true), DT("incisionAt", "Incision"), DT("closureAt", "Closure"),
                L("findings", "Findings", true), L("details", "What was done", true), N("bloodLoss", "Estimated blood loss (ml)", 0, 20000),
                L("implants", "Implants (type, size, lot number)"), L("specimens", "Specimens sent"), L("complications", "Complications"),
                L("postopPlan", "Instructions after the operation", true),
            }),
            new FormDefinition("ot-recovery", "Recovery room record", "From arrival in recovery to return to the ward.", Clinical, new[]
            {
                DT("arrivedAt", "Arrived in recovery", true), S("consciousness", "Consciousness on arrival", true, "Awake", "Responds to voice", "Not yet responding"),
                L("airway", "Airway and oxygen", true), N("pain", "Pain (0-10)", 0, 10), Y("nausea", "Nausea or vomiting", false),
                L("woundDrains", "Wound and drains"), L("treatment", "Treatment given in recovery"),
                DT("leftAt", "Left recovery"), T("handedTo", "Handed over to"), L("notes", "Notes"),
            }),

            // ── Specialist services ──
            new FormDefinition("onc-diagnosis", "Cancer diagnosis and staging", "Diagnosis, staging and the team's decision.", Doctors, new[]
            {
                T("site", "Primary site", true), T("histology", "Histology"), D("diagnosedOn", "Date of diagnosis"),
                T("stage", "Stage (state the system used)", true), T("performance", "Performance status (state the scale used)"),
                D("boardDate", "Multidisciplinary meeting date"), L("decision", "Meeting decision"), L("notes", "Notes"),
            }),
            new FormDefinition("onc-session", "Oncology treatment session", "What was given and how it was tolerated. Regimens are prescribed outside this form.", Clinical, new[]
            {
                T("treatment", "Treatment / protocol name", true), T("cycle", "Cycle and day", true), DT("startedAt", "Started", true), DT("endedAt", "Finished"),
                Y("checksDone", "Identity, prescription and blood results checked by two staff"), T("secondChecker", "Second checker", true),
                L("given", "Treatment given", true), L("reactions", "Reactions and what was done"), L("plan", "Plan until next session"),
            }),
            new FormDefinition("mat-booking", "Maternity booking", "First antenatal visit.", Clinical, new[]
            {
                N("gravida", "Number of pregnancies", 0, 30, true), N("para", "Number of births", 0, 30, true),
                D("lastPeriod", "First day of last period"), D("dueDate", "Estimated due date"), L("obstetricHistory", "Previous pregnancies and births", true),
                L("medicalHistory", "Medical history affecting the pregnancy"), L("concerns", "Concerns and birth wishes"),
            }),
            new FormDefinition("mat-antenatal", "Antenatal visit", "Routine check during pregnancy.", Clinical, new[]
            {
                T("gestation", "Weeks of pregnancy", true), T("bloodPressure", "Blood pressure", true), T("urine", "Urine test"),
                N("fundalHeight", "Fundal height (cm)", 0, 60), N("fetalHeart", "Fetal heart rate (/min)", 0, 250), Y("movements", "Baby movements felt", false),
                T("presentation", "Presentation"), L("concerns", "Concerns"), L("plan", "Plan", true),
            }),
            new FormDefinition("mat-delivery", "Labour and delivery record", "Birth summary. Register the birth in Birth / Death Records.", Clinical, new[]
            {
                DT("labourOnset", "Labour started"), DT("bornAt", "Baby born at", true), S("mode", "Type of birth", true, "Vaginal", "Assisted vaginal", "Planned caesarean", "Emergency caesarean"),
                N("birthWeight", "Birth weight (kg)", 0, 10), T("apgar", "Apgar scores (1, 5 and 10 minutes)"), S("outcome", "Outcome", true, "Live birth", "Stillbirth"),
                N("bloodLoss", "Estimated blood loss (ml)", 0, 20000), L("complications", "Complications"), L("plan", "Care plan for mother and baby", true),
            }),
            new FormDefinition("mh-assessment", "Mental health assessment", "Confidential assessment. Consider marking the chart confidential.", Doctors, new[]
            {
                L("presenting", "Presenting concern", true), L("history", "Mental health history"), L("mentalState", "Mental state examination", true),
                S("riskSelf", "Risk to self (clinician's judgement)", true, "None identified", "Low", "Medium", "High"),
                S("riskOthers", "Risk to others (clinician's judgement)", true, "None identified", "Low", "Medium", "High"),
                L("safetyPlan", "Safety plan", true), S("legalStatus", "Legal status", false, "Voluntary", "Involuntary", "Not applicable"), L("plan", "Care plan", true),
            }),
            new FormDefinition("mh-session", "Mental health session", "Therapy or review session.", Clinical, new[]
            {
                S("type", "Type", true, "Individual", "Group", "Family", "Medication review"), L("summary", "Session summary", true),
                S("riskChange", "Change in risk", true, "No change", "Lower", "Higher"), L("plan", "Plan and next steps", true),
            }),
            new FormDefinition("chronic-review", "Chronic disease review", "Regular review of a long-term condition.", Clinical, new[]
            {
                T("condition", "Condition", true), S("control", "Control (clinician's judgement)", true, "Well controlled", "Partly controlled", "Poorly controlled"),
                L("measurements", "Key measurements and results"), L("medicines", "Taking medicines as prescribed?"), L("lifestyle", "Diet, activity, smoking"),
                L("complications", "Complications checked"), L("goals", "Goals agreed with the patient", true), D("nextReview", "Next review"),
            }),
            new FormDefinition("card-assessment", "Cardiology assessment", "Cardiac history, examination and tests.", Doctors, new[]
            {
                L("symptoms", "Symptoms", true), L("riskFactors", "Risk factors"), L("examination", "Examination", true),
                L("ecg", "ECG findings"), L("echo", "Echocardiogram findings"), N("ejectionFraction", "Ejection fraction (%)", 0, 100), L("plan", "Plan", true),
            }),
            new FormDefinition("card-procedure", "Cardiac procedure record", "Angiogram, stent, pacemaker or other procedure.", Doctors, new[]
            {
                T("procedure", "Procedure", true), T("access", "Access site"), L("findings", "Findings", true), L("devices", "Devices (type, size, lot number)"),
                L("complications", "Complications"), L("plan", "Plan after the procedure", true),
            }),
            new FormDefinition("dialysis-session", "Dialysis session", "One dialysis treatment.", Clinical, new[]
            {
                S("type", "Type", true, "Haemodialysis", "Peritoneal dialysis"), T("machine", "Machine / station"), T("access", "Vascular or peritoneal access", true),
                DT("startedAt", "Started", true), DT("endedAt", "Ended"), N("weightBefore", "Weight before (kg)", 0, 400, true), N("weightAfter", "Weight after (kg)", 0, 400),
                T("bpBefore", "Blood pressure before", true), T("bpAfter", "Blood pressure after"), N("fluidRemoved", "Fluid removed (ml)", 0, 20000),
                L("prescription", "Dialysis prescription followed", true), L("events", "Events during treatment"), L("accessCondition", "Condition of access site after treatment"),
            }),
            new FormDefinition("rehab-plan", "Rehabilitation plan", "Goals agreed by the team and the patient.", Therapy, new[]
            {
                L("baseline", "What the patient can do now", true), L("goals", "Goals", true), T("frequency", "Sessions per week", true),
                L("team", "Team members"), L("equipment", "Equipment needed"), D("reviewOn", "Review date"),
            }),
            new FormDefinition("physio-session", "Physiotherapy session", "Treatment given and response.", Therapy, new[]
            {
                N("painBefore", "Pain before (0-10)", 0, 10), N("painAfter", "Pain after (0-10)", 0, 10), L("treatment", "Treatment given", true),
                L("response", "Response", true), L("homeExercises", "Home exercises"), L("plan", "Plan for next session"),
            }),
            new FormDefinition("outpatient-review", "Specialist outpatient review", "Findings and advice of the visiting or resident specialist.", Doctors, new[]
            {
                T("service", "Specialist service", true), L("reason", "Reason for referral", true), L("findings", "Findings", true), L("advice", "Advice and plan", true), D("nextReview", "Next review"),
            }),
        };

        private static readonly Dictionary<string, FormDefinition> ByKey = All.ToDictionary(f => f.Key);

        public static readonly string[] NursingForms = { "nursing-admission", "nursing-daily", "wound-care" };
        public static readonly string[] TheatreForms = { "ot-preop", "ot-checklist", "ot-anaesthesia", "ot-procedure", "ot-recovery" };

        public static FormDefinition? Find(string? key) => key != null && ByKey.TryGetValue(key, out var f) ? f : null;
    }

    public static class SpecialtyCatalog
    {
        public static readonly IReadOnlyList<SpecialtyDefinition> All = new[]
        {
            new SpecialtyDefinition("oncology", "Oncology", "fa-ribbon", "Cancer diagnosis, staging and treatment sessions.", new[] { "onc-diagnosis", "onc-session" }),
            new SpecialtyDefinition("maternity", "Maternity and obstetrics", "fa-person-pregnant", "Booking, antenatal visits and delivery.", new[] { "mat-booking", "mat-antenatal", "mat-delivery" }),
            new SpecialtyDefinition("mental-health", "Mental health", "fa-brain", "Assessments, risk review and sessions.", new[] { "mh-assessment", "mh-session" }),
            new SpecialtyDefinition("chronic-disease", "Chronic disease", "fa-notes-medical", "Long-term condition reviews and goals.", new[] { "chronic-review" }),
            new SpecialtyDefinition("cardiology", "Cardiology", "fa-heart-pulse", "Cardiac assessments and procedures.", new[] { "card-assessment", "card-procedure" }),
            new SpecialtyDefinition("dialysis", "Dialysis", "fa-droplet", "Dialysis treatment sessions.", new[] { "dialysis-session" }),
            new SpecialtyDefinition("rehabilitation", "Rehabilitation", "fa-person-walking", "Rehabilitation plans and progress.", new[] { "rehab-plan", "physio-session" }),
            new SpecialtyDefinition("physiotherapy", "Physiotherapy", "fa-dumbbell", "Physiotherapy treatment sessions.", new[] { "physio-session" }),
            new SpecialtyDefinition("specialist-opd", "Specialist outpatients", "fa-user-doctor", "Reviews by visiting and resident specialists.", new[] { "outpatient-review" }),
        };

        public static SpecialtyDefinition? Find(string? key) => All.FirstOrDefault(s => s.Key == key);
    }
}
