using System.Security.Claims;

// Purpose: What stays available when a licence lapses. Patients must be cared for whatever the state of a contract, so
// the people who treat them keep the pages they need. Everything else stays closed until the licence is renewed.
namespace MedyxHMS.Extensions
{
    public static class LicenseContinuity
    {
        public const string Notice = "The hospital's licence has expired. Pages needed for patient care stay open. Administration, finance, reports and settings are closed until the licence is renewed.";

        /// <summary>Roles that treat patients, or admit and register them on arrival.</summary>
        private static readonly string[] CareRoles = { "Doctor", "Nurse", "Pharmacist", "LabTechnician", "Pathologist", "Radiologist", "Receptionist" };

        private static readonly string[] CarePaths =
        {
            "/ClinicalChart", "/CareDecisions", "/DoseLimits", "/Diet", "/Growth", "/PatientRecords", "/Patient", "/PatientLookup", "/Emergency", "/OPD", "/IPD", "/Discharge", "/Nursing", "/Emar", "/MedicineReconciliation", "/EarlyWarning",
            "/Orders", "/OrderSets", "/Results", "/DecisionSupport", "/Prescription", "/ControlledMedicines", "/Lab", "/LabQuality", "/Microbiology", "/LabDevices", "/Radiology", "/Imaging", "/BloodBank",
            "/OperationTheatre", "/TheatreRecords", "/BedManagement", "/BedFlow", "/Specialty", "/InfectionControl", "/Appointment", "/WaitingList", "/PatientMessages", "/PortalAccess", "/Ambulance"
        };

        /// <summary>Pages every signed-in person needs to work safely: notifications, the password, signing out.</summary>
        private static readonly string[] CommonPaths =
        {
            "/Notifications", "/Account/Logout", "/Account/ChangePassword", "/Account/ForceChangePassword", "/Account/VerifyMFA", "/Account/AccessDenied",
            "/Account/Login", "/License/Expired", "/License/FeatureLocked", "/Home/Error", "/Hospital/Switch", "/SystemManagement/ThemeStylesheet"
        };

        public static bool IsCareRole(string? role) => CareRoles.Contains(role, StringComparer.OrdinalIgnoreCase);
        public static bool IsCareUser(ClaimsPrincipal user) => CareRoles.Any(user.IsInRole);
        public static bool IsCarePath(string path) => Matches(CarePaths, path);

        public static bool Allows(ClaimsPrincipal user, string path) => IsCareUser(user) && (IsCarePath(path) || Matches(CommonPaths, path));

        private static bool Matches(string[] prefixes, string path) =>
            prefixes.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase) && (path.Length == p.Length || path[p.Length] == '/'));
    }
}
