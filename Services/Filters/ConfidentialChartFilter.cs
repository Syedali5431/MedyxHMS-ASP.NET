using MedyxHMS.Data;
using MedyxHMS.Services.Clinical;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

// Purpose: A confidential chart stays confidential on the pages that existed before the chart did: the patient's
// details and documents, outpatient visits, ward stays, discharge reports and test results.
namespace MedyxHMS.Services.Filters
{
    public class ConfidentialChartFilter : IAsyncActionFilter
    {
        private readonly ApplicationDbContext _db;
        private readonly ChartService _chart;

        public ConfidentialChartFilter(ApplicationDbContext db, ChartService chart)
        {
            _db = db;
            _chart = chart;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            // The patient portal has its own controllers and shows a patient their own record only.
            if (context.HttpContext.User.Identity?.IsAuthenticated == true && !context.HttpContext.User.IsInRole("Patient")
                && context.HttpContext.Request.Path.Value?.StartsWith("/PatientPortal", StringComparison.OrdinalIgnoreCase) != true
                && await PatientOfAsync(context) is int patientId
                && await _db.PatientRestrictions.AnyAsync(r => r.PatientId == patientId && r.IsActive))
            {
                try
                {
                    await _chart.RequireAccessAsync(patientId);
                }
                catch (ChartRestrictedException)
                {
                    context.Result = new RedirectToActionResult("EmergencyAccess", "ClinicalChart", new { id = patientId });
                    return;
                }
            }
            await next();
        }

        private async Task<int?> PatientOfAsync(ActionExecutingContext context)
        {
            var controller = context.RouteData.Values["controller"]?.ToString() ?? "";
            var action = context.RouteData.Values["action"]?.ToString() ?? "";
            int? Argument(string name) => context.ActionArguments.TryGetValue(name, out var value) && value is int number ? number : null;

            switch (controller, action)
            {
                case ("Patient", "Details" or "Edit"):
                case ("NationalData", "Patient"):
                case ("PatientRecords", "Index" or "Upload"):
                    return Argument("id");
                case ("PatientRecords", _) when Argument("documentId") is int document:
                    return await _db.PatientDocuments.Where(d => d.Id == document).Select(d => (int?)d.PatientId).FirstOrDefaultAsync();
                case ("OPD", "GetPatientDetails"):
                case ("IPD", "GetPatientMedicalHistory"):
                    return Argument("patientId");
                case ("OPD", "Details" or "Edit" or "ThermalSlip") when Argument("id") is int visit:
                    return await _db.OPDVisits.Where(v => v.Id == visit).Select(v => (int?)v.PatientId).FirstOrDefaultAsync();
                case ("IPD", "Details" or "Edit") when Argument("id") is int stay:
                    return await _db.IPDAdmissions.Where(a => a.Id == stay).Select(a => (int?)a.PatientId).FirstOrDefaultAsync();
                case ("Discharge", "Patient" or "ForAdmission") when Argument("admissionId") is int admission:
                    return await _db.IPDAdmissions.Where(a => a.Id == admission).Select(a => (int?)a.PatientId).FirstOrDefaultAsync();
                case ("Discharge", "Details" or "Edit" or "Download") when Argument("id") is int report:
                    return await _db.DischargeSummaries.Where(r => r.Id == report).Select(r => (int?)r.PatientId).FirstOrDefaultAsync();
                case ("Lab", "ResultDetails") when context.HttpContext.User.IsInRole("Doctor") || context.HttpContext.User.IsInRole("Nurse"):
                    return Argument("id") is int lab ? await _db.LabResults.Where(r => r.Id == lab).Select(r => (int?)r.PatientId).FirstOrDefaultAsync() : null;
                case ("Radiology", "ResultDetails") when context.HttpContext.User.IsInRole("Doctor") || context.HttpContext.User.IsInRole("Nurse"):
                    return Argument("id") is int image ? await _db.RadiologyResults.Where(r => r.Id == image).Select(r => (int?)r.PatientId).FirstOrDefaultAsync() : null;
                default:
                    return null;
            }
        }
    }
}
