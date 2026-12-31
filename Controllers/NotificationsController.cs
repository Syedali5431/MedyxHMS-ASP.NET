using MedyxHMS.Data;
using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

// Purpose: Contains application code for NotificationsController and its related runtime behavior.
namespace MedyxHMS.Controllers
{
    [Authorize]
    public class NotificationsController : Controller
    {
        private readonly ISystemNotificationService _notificationService;

        private readonly ApplicationDbContext _context;

        public NotificationsController(ISystemNotificationService notificationService, ApplicationDbContext context)
        {
            _context = context;
            _notificationService = notificationService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return RedirectToAction("Login", "Account");

            var notifications = await _notificationService.GetUserNotificationsAsync(userId);
            // An appointment that was deleted meanwhile has no page any more.
            var asked = notifications.Where(n => n.RelatedEntityType == "Appointment").Select(n => int.TryParse(n.RelatedEntityId, out var id) ? id : 0).Distinct().ToList();
            var there = await _context.Appointments.Where(a => asked.Contains(a.Id)).Select(a => a.Id).ToListAsync();
            ViewBag.Gone = asked.Except(there).Select(id => id.ToString()).ToHashSet();
            return View(notifications);
        }

        /// <summary>The page a notification is about, or null when it has none.</summary>
        public static string? LinkFor(Models.SystemNotification n, bool isPatient)
        {
            var id = n.RelatedEntityId;
            if (string.IsNullOrEmpty(id) || !id.All(char.IsLetterOrDigit)) return null;
            if (isPatient) return n.RelatedEntityType switch
            {
                "Appointment" => "/PatientPortal/Appointments/Details/" + id,
                "PatientConversation" => "/PatientPortal/Messages/Conversation/" + id,
                "PortalAccess" => "/PatientPortal/People",
                _ => null
            };
            return n.RelatedEntityType switch
            {
                "ClinicalOrder" => "/Orders/Details/" + id,
                "PatientConversation" => "/PatientMessages/Conversation/" + id,
                "ResultReview" => "/Results",
                "ClinicalAlert" when n.PatientId != null => "/ClinicalChart/Chart/" + n.PatientId,
                "EmergencyAccess" => "/ClinicalChart/AccessReview",
                "EmergencyVisit" => "/Emergency/Details/" + id,
                "PurchaseRequest" => "/Procurement",
                "DatabaseBackup" => "/SecuritySettings/Backups",
                "Appointment" => "/Appointment/Details/" + id,
                "LabResult" => "/Lab/ResultDetails/" + id,
                "RadiologyResult" => "/Radiology/ResultDetails/" + id,
                _ => null
            };
        }

        [HttpGet]
        public async Task<IActionResult> UnreadCount()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Json(new { count = 0 });

            var count = await _notificationService.GetUnreadCountAsync(userId);
            return Json(new { count });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkRead(long id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            var success = await _notificationService.MarkAsReadAsync(id, userId);
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { success });

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllRead()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            await _notificationService.MarkAllAsReadAsync(userId);
            TempData["SuccessMessage"] = "All notifications marked as read.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(long id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Forbid();

            await _notificationService.DeleteAsync(id, userId);
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { success = true });

            TempData["SuccessMessage"] = "Notification deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}
