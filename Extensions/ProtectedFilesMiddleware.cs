using System.Security.Claims;
using MedyxHMS.Data;
using MedyxHMS.Services.Clinical;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

// Purpose: Radiology images and download files lie in the web folder, where every file is public. Images are given only
// to staff who may see the patient and to the patient; download files only through the Download Center.
namespace MedyxHMS.Extensions
{
    public sealed class ProtectedFilesMiddleware
    {
        private const string Images = "/uploads/radiology-images", Downloads = "/uploads/downloads";
        private static readonly string[] ImageRoles = { "SuperAdmin", "Admin", "Staff", "Doctor", "Nurse", "Radiologist" };
        private readonly RequestDelegate _next;

        public ProtectedFilesMiddleware(RequestDelegate next) => _next = next;

        public async Task InvokeAsync(HttpContext context)
        {
            var path = context.Request.Path;
            var image = path.StartsWithSegments(Images, StringComparison.OrdinalIgnoreCase);
            if (path.StartsWithSegments(Downloads, StringComparison.OrdinalIgnoreCase) || (image && !await MayOpenAsync(context, path.Value!)))
            {
                // "Not found" also for existing files, so that nothing is learned from trying.
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }
            if (image) context.Response.Headers.CacheControl = "private, no-store";
            await _next(context);
        }

        private static async Task<bool> MayOpenAsync(HttpContext context, string path)
        {
            // Files are served before the normal sign-in step of a request, so the cookie is read here.
            var user = (await context.AuthenticateAsync(IdentityConstants.ApplicationScheme)).Principal;
            if (user?.Identity?.IsAuthenticated != true) return false;
            context.User = user;

            var db = context.RequestServices.GetRequiredService<ApplicationDbContext>();
            var stored = path.TrimStart('/');
            var owner = await db.RadiologyResults.IgnoreQueryFilters().AsNoTracking().Where(r => r.ImagePath == stored || r.ImagePath == "/" + stored)
                .Select(r => new { r.PatientId, r.Patient.UserId }).FirstOrDefaultAsync();
            if (owner == null) return false;
            if (user.IsInRole("Patient")) return owner.UserId == user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!ImageRoles.Any(user.IsInRole)) return false;
            if (!await db.PatientRestrictions.AnyAsync(r => r.PatientId == owner.PatientId && r.IsActive)) return true;
            try
            {
                await context.RequestServices.GetRequiredService<ChartService>().RequireAccessAsync(owner.PatientId);
                return true;
            }
            catch (ChartRestrictedException) { return false; }
        }
    }
}
