using MedyxHMS.Data;
using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Implementations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MedyxHMS.Controllers
{
    // Staff only: the patient-portal role must not reach this staff area (it exposes other patients' data).
    [Authorize(Roles = AppRoles.Staff)]
    public class MessagingController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MessagingController(ApplicationDbContext context)
        {
            _context = context;
        }

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        /// <summary>Display names ("First Last (username)") for the senders / recipients of the given messages.</summary>
        private async Task<Dictionary<string, string>> UserNamesAsync(IEnumerable<InternalMessage> messages)
        {
            var ids = messages.SelectMany(m => new[] { m.SenderId, m.RecipientId, m.ParentMessage?.SenderId })
                .Where(id => !string.IsNullOrEmpty(id)).Distinct().ToList();
            var users = await _context.Users.Where(u => ids.Contains(u.Id))
                .Select(u => new { u.Id, u.FirstName, u.LastName, u.UserName }).ToListAsync();
            return users.ToDictionary(u => u.Id, u =>
            {
                var name = $"{u.FirstName} {u.LastName}".Trim();
                return string.IsNullOrEmpty(name) ? u.UserName ?? u.Id : $"{name} ({u.UserName})";
            });
        }

        private async Task ShowColleaguesAsync()
        {
            var uid = CurrentUserId;
            ViewBag.Staff = await StaffMessages.Colleagues(_context).Where(u => u.Id != uid).OrderBy(u => u.UserName).Select(u => new { u.Id, u.UserName, u.Email }).ToListAsync();
        }

        private void CheckText(InternalMessage model)
        {
            ModelState.Remove(nameof(model.RecipientId));
            ModelState.Remove(nameof(model.Subject));
            ModelState.Remove(nameof(model.Body));
            if ((model.Subject?.Trim().Length ?? 0) is 0 or > 200) ModelState.AddModelError(nameof(model.Subject), "Enter a subject of at most 200 characters.");
            if ((model.Body?.Trim().Length ?? 0) is 0 or > 4000) ModelState.AddModelError(nameof(model.Body), "Write a message of at most 4000 characters.");
        }

        // ── Inbox ─────────────────────────────────────────────────

        public async Task<IActionResult> Index()
        {
            var uid = CurrentUserId;
            var messages = await StaffMessages.Inbox(_context, uid).AsNoTracking()
                .OrderByDescending(m => m.SentAt)
                .ToListAsync();
            // For an announcement the mark of this person counts, not the one of the message.
            var unread = (await StaffMessages.Unread(_context, uid).Select(m => m.Id).ToListAsync()).ToHashSet();
            foreach (var m in messages) m.IsRead = !unread.Contains(m.Id);
            ViewBag.UserNames = await UserNamesAsync(messages);
            return View(messages);
        }

        // ── Sent ──────────────────────────────────────────────────

        public async Task<IActionResult> Sent()
        {
            var uid = CurrentUserId;
            var messages = await _context.InternalMessages
                .Where(m => m.SenderId == uid && !m.IsDeletedBySender)
                .OrderByDescending(m => m.SentAt)
                .ToListAsync();
            ViewBag.UserNames = await UserNamesAsync(messages);
            return View(messages);
        }

        // ── Compose ───────────────────────────────────────────────

        public async Task<IActionResult> Compose(int? replyToId = null)
        {
            await ShowColleaguesAsync();
            InternalMessage model = new() { SentAt = DateTime.Now };

            if (replyToId.HasValue)
            {
                var uid = CurrentUserId;
                var parent = await StaffMessages.For(_context, uid).AsNoTracking().FirstOrDefaultAsync(m => m.Id == replyToId);
                if (parent == null) return NotFound();
                model.ParentMessageId = parent.Id;
                if (parent.SenderId != uid) model.RecipientId = parent.SenderId;
                model.Subject = parent.Subject.StartsWith("Re: ", StringComparison.OrdinalIgnoreCase)
                    ? parent.Subject
                    : "Re: " + parent.Subject;
            }

            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Compose([Bind("RecipientId,Subject,Body,ParentMessageId")] InternalMessage model)
        {
            var uid = CurrentUserId;
            CheckText(model);
            if (string.IsNullOrEmpty(model.RecipientId) || model.RecipientId == uid || !await StaffMessages.Colleagues(_context).AnyAsync(u => u.Id == model.RecipientId))
                ModelState.AddModelError(nameof(model.RecipientId), "Choose a colleague.");
            // The page of the message shows the one it answers, so it must be one this person may read.
            if (model.ParentMessageId != null && !await StaffMessages.For(_context, uid).AnyAsync(m => m.Id == model.ParentMessageId)) return NotFound();
            if (!ModelState.IsValid)
            {
                await ShowColleaguesAsync();
                return View(model);
            }

            _context.InternalMessages.Add(new InternalMessage { SenderId = uid, RecipientId = model.RecipientId, Subject = model.Subject.Trim(), Body = model.Body.Trim(), ParentMessageId = model.ParentMessageId, SentAt = DateTime.Now });
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Message sent.";
            return RedirectToAction(nameof(Sent));
        }

        // ── Read ──────────────────────────────────────────────────

        public async Task<IActionResult> Read(int id)
        {
            var uid = CurrentUserId;
            var msg = await _context.InternalMessages
                .Include(m => m.ParentMessage)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (msg == null) return NotFound();

            // Only sender and recipient may read
            if (msg.SenderId != uid && msg.RecipientId != uid && !msg.IsBroadcast)
                return Forbid();

            await StaffMessages.MarkReadAsync(_context, msg, uid);
            // Replies saved before this rule may point to a message of other people.
            if (msg.ParentMessage is { } parent && parent.SenderId != uid && parent.RecipientId != uid && !parent.IsBroadcast) ViewBag.HideParent = true;

            ViewBag.UserNames = await UserNamesAsync(new[] { msg });
            return View(msg);
        }

        // ── Delete ────────────────────────────────────────────────

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string folder)
        {
            var uid = CurrentUserId;
            var msg = await _context.InternalMessages.FindAsync(id);
            if (msg == null || !await StaffMessages.DeleteAsync(_context, msg, uid)) return NotFound();

            TempData["SuccessMessage"] = "Message deleted.";
            return RedirectToAction(folder == "sent" ? nameof(Sent) : nameof(Index));
        }

        // ── Broadcast (Admin/SuperAdmin) ───────────────────────────

        [Authorize(Roles = "Admin,SuperAdmin")]
        public IActionResult Broadcast()
        {
            return View(new InternalMessage { IsBroadcast = true, SentAt = DateTime.Now });
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> Broadcast([Bind("Subject,Body")] InternalMessage model)
        {
            CheckText(model);
            if (!ModelState.IsValid) return View(model);

            _context.InternalMessages.Add(new InternalMessage { SenderId = CurrentUserId, RecipientId = string.Empty, IsBroadcast = true, Subject = model.Subject.Trim(), Body = model.Body.Trim(), SentAt = DateTime.Now });
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Broadcast sent to all staff.";
            return RedirectToAction(nameof(Sent));
        }

        // ── Unread count (AJAX) ───────────────────────────────────

        [HttpGet]
        public async Task<IActionResult> UnreadCount()
        {
            var uid = CurrentUserId;
            var count = await StaffMessages.Unread(_context, uid).CountAsync();
            return Json(new { count });
        }
    }
}
