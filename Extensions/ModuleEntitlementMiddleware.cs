using System.Security.Claims;
using MedyxHMS.Services.Interfaces;

// Purpose: Contains application code for ModuleEntitlementMiddleware and its related runtime behavior.
namespace MedyxHMS.Extensions
{
    // Maps route prefixes to module keys and enforces module-level access.
    public class ModuleEntitlementMiddleware
    {
        private static readonly (string Prefix, string ModuleKey)[] PathToModuleMap =
        {
            ("/Dashboard", "Dashboard"),
            ("/Patient", "Patient"),
            ("/Appointment", "Appointment"),
            ("/WaitingList", "Appointment"),
            ("/OPD", "OPD"),
            ("/IPD", "IPD"),
            ("/Discharge", "IPD"),
            ("/Billing", "Billing"),
            ("/Ledger", "Billing"),
            ("/Prescription", "Prescription"),
            ("/Pharmacy", "Prescription"),
            ("/ControlledMedicines", "Prescription"),
            ("/Lab", "Lab"),
            ("/Radiology", "Radiology"),
            ("/BloodBank", "BloodBank"),
            ("/OperationTheatre", "OperationTheatre"),
            ("/FrontOffice", "FrontOffice"),
            ("/Attendance", "Attendance"),
            ("/Leave", "Leave"),
            ("/Payroll", "Payroll"),
            ("/Certificate", "Certificate"),
            ("/Referral", "Referral"),
            ("/Report", "Report"),
            ("/PatientPortal", "PatientPortal"),
            ("/PatientMessages", "PatientPortal"),
            ("/PortalAccess", "PatientPortal"),
            ("/api/mobile/v1/patient", "PatientPortal"),
            ("/api/mobile/v1/staff/appointments", "Appointment"),
            ("/api/mobile/v1/staff/patients", "Patient"),
            ("/api/mobile/v1/staff/tasks", "Nursing"),
            ("/api/mobile/v1/staff/assignments", "Nursing"),
            ("/api/mobile/v1/staff/shifts", "Roster"),
            ("/api/mobile/v1/staff/messages", "Messaging"),
            ("/api/mobile/v1/staff/colleagues", "Messaging"),
            ("/PatientPortal/VideoVisits", "LiveConsultation"),
            ("/Ambulance", "Ambulance"),
            ("/BirthDeath", "BirthDeath"),
            ("/Tpa", "TPA"),
            ("/Messaging", "Messaging"),
            ("/Inventory", "Inventory"),
            ("/DownloadCenter", "DownloadCenter"),
            ("/LiveConsultation", "LiveConsultation"),
            ("/Chatbot", "Chatbot"),
            ("/ChatbotAdmin", "Chatbot"),
            ("/Cms", "CMS"),
            ("/License", "License"),
            ("/BedManagement", "BedManagement"),
            ("/PatientRecords", "Patient"),
            ("/PatientLookup", "Patient"),
            ("/DuplicatePatients", "Patient"),
            ("/NationalData", "Patient"),
            ("/QualityDocuments", "Quality"),
            ("/ClinicalChart", "ClinicalChart"),
            ("/ConnectedApps", "ClinicalChart"),
            ("/Growth", "ClinicalChart"),
            ("/CareDecisions", "ClinicalChart"),
            ("/DoseLimits", "ClinicalChart"),
            ("/Diet", "Nursing"),
            ("/Drafts", "ClinicalChart"),
            ("/Orders", "ClinicalChart"),
            ("/OrderSets", "ClinicalChart"),
            ("/Results", "ClinicalChart"),
            ("/DecisionSupport", "ClinicalChart"),
            ("/MedicineReference", "ClinicalChart"),
            ("/MedicineReconciliation", "ClinicalChart"),
            ("/Emergency", "Emergency"),
            ("/Nursing", "Nursing"),
            ("/Emar", "Nursing"),
            ("/EarlyWarning", "Nursing"),
            ("/Roster", "Roster"),
            ("/Procurement", "Procurement"),
            ("/Specialty", "Specialty"),
            ("/Quality", "Quality"),
            ("/InfectionControl", "Quality"),
            ("/LabQuality", "Lab"),
            ("/Microbiology", "Lab"),
            ("/LabDevices", "Lab"),
            ("/Imaging", "Radiology"),
            ("/BedFlow", "BedManagement"),
            ("/TheatreRecords", "OperationTheatre"),
            ("/Claims", "TPA"),
        };

        /// <summary>
        /// Signed licences list the modules known when they were issued. A module added later is covered by the licensed module
        /// it extends, until the vendor's licence tool lists it by its own name.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> LicensedThrough = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["ClinicalChart"] = "Patient",
            ["Emergency"] = "IPD",
            ["Nursing"] = "IPD",
            ["BedManagement"] = "IPD",
            ["Roster"] = "Attendance",
            ["Procurement"] = "Inventory",
            ["Specialty"] = "OPD",
            ["Quality"] = "Dashboard",
        };

        private readonly RequestDelegate _next;

        public ModuleEntitlementMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, IModuleService moduleService, ILicenseService licenseService)
        {
            if (context.User.Identity?.IsAuthenticated != true || context.User.IsInRole("SuperAdmin"))
            {
                // SuperAdmin bypasses module gating by design.
                await _next(context);
                return;
            }

            var path = context.Request.Path.Value ?? string.Empty;
            if (IsExemptPath(path) || !TryResolveModuleKey(path, out var moduleKey))
            {
                await _next(context);
                return;
            }

            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                await _next(context);
                return;
            }

            var moduleEnabledForUser = await moduleService.IsModuleEnabledForUserAsync(moduleKey, userId, isSuperAdmin: false);
            if (!moduleEnabledForUser)
            {
                // Admin toggle disabled this module for the current user.
                context.Response.Redirect($"/License/FeatureLocked?moduleKey={Uri.EscapeDataString(moduleKey)}&reason=admin");
                return;
            }

            var licensed = await licenseService.IsModuleLicensedForCurrentLicenseAsync(moduleKey)
                || (LicensedThrough.TryGetValue(moduleKey, out var parent) && await licenseService.IsModuleLicensedForCurrentLicenseAsync(parent));
            // After expiry, care pages of modules the hospital had licensed stay open for care staff.
            if (!licensed && LicenseContinuity.IsCareUser(context.User) && LicenseContinuity.IsCarePath(path))
            {
                licensed = await licenseService.IsModuleCoveredIgnoringExpiryAsync(moduleKey)
                    || (LicensedThrough.TryGetValue(moduleKey, out var basis) && await licenseService.IsModuleCoveredIgnoringExpiryAsync(basis));
            }
            if (!licensed)
            {
                // Module exists, but current license does not include it.
                context.Response.Redirect($"/License/FeatureLocked?moduleKey={Uri.EscapeDataString(moduleKey)}&reason=license");
                return;
            }

            await _next(context);
        }

        /// <summary>The module of a path. The longest match wins, so /PatientPortal is never mistaken for /Patient.</summary>
        public static bool TryResolveModuleKey(string path, out string moduleKey)
        {
            var match = PathToModuleMap
                .Where(m => path.StartsWith(m.Prefix, StringComparison.OrdinalIgnoreCase) && (path.Length == m.Prefix.Length || path[m.Prefix.Length] == '/'))
                .OrderByDescending(m => m.Prefix.Length)
                .FirstOrDefault();
            moduleKey = match.ModuleKey ?? string.Empty;
            return match.ModuleKey != null;
        }

        private static bool IsExemptPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return true;

            return path.StartsWith("/License/FeatureLocked", StringComparison.OrdinalIgnoreCase)
                   || path.StartsWith("/License/Expired", StringComparison.OrdinalIgnoreCase)
                   || path.StartsWith("/Account/Logout", StringComparison.OrdinalIgnoreCase)
                   || path.StartsWith("/Home/Error", StringComparison.OrdinalIgnoreCase)
                   || path.StartsWith("/css", StringComparison.OrdinalIgnoreCase)
                   || path.StartsWith("/js", StringComparison.OrdinalIgnoreCase)
                   || path.StartsWith("/lib", StringComparison.OrdinalIgnoreCase)
                   || path.StartsWith("/images", StringComparison.OrdinalIgnoreCase)
                   || path.StartsWith("/favicon", StringComparison.OrdinalIgnoreCase);
        }
    }
}
