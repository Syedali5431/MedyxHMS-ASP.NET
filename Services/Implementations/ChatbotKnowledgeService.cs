using System.Net;
using System.Text.RegularExpressions;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Assistant;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

// Purpose: What the assistant may use besides the help text: pages and notices the hospital has published on its own
// website, and for a patient the number of their own appointments and open bills. No other record is read.
namespace MedyxHMS.Services.Implementations
{
    public class ChatbotKnowledgeService : IChatbotKnowledgeService
    {
        private static readonly Regex OwnAppointments = new(@"\b(my|next)\b.{0,25}\bappointments?\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex OwnBills = new(@"\bmy\b.{0,25}\b(bills?|invoices?|balance|payments?)\b|\b(do i owe|owe you)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private readonly ApplicationDbContext _context;

        public ChatbotKnowledgeService(ApplicationDbContext context) => _context = context;

        public async Task<PublicInformation?> FindPublicAsync(string question)
        {
            var words = HelpIndex.Terms(question).Distinct().ToList();
            if (words.Count == 0) return null;
            var now = DateTime.Now;
            var pages = await _context.CmsPages.AsNoTracking().Where(p => p.Status == "Published")
                .OrderByDescending(p => p.UpdatedAt ?? p.CreatedAt).Take(60).Select(p => new { p.Title, Url = "/site/page/" + p.Slug, Text = p.Content ?? p.MetaDescription }).ToListAsync();
            var notices = await _context.CmsNotices.AsNoTracking().Where(n => n.IsActive && (n.PublishedAt == null || n.PublishedAt <= now))
                .OrderByDescending(n => n.PublishedAt ?? n.CreatedAt).Take(60).Select(n => new { n.Title, Url = "/site/notice/" + n.Slug, Text = n.Summary ?? n.Content }).ToListAsync();
            var best = pages.Concat(notices)
                .Select(x => (x.Title, x.Url, Text: Plain(x.Text), InTitle: HelpIndex.Terms(x.Title).ToHashSet()))
                .Select(x => { var all = HelpIndex.Terms(x.Text).Concat(x.InTitle).ToHashSet(); return (x.Title, x.Url, x.Text, Titled: words.Count(x.InTitle.Contains), Found: words.Count(all.Contains)); })
                // Most of the question must be there, and part of it in the title: otherwise it is another subject.
                .Where(x => x.Titled > 0 && x.Found >= Math.Ceiling(words.Count * 0.6) && x.Text.Length > 0)
                .OrderByDescending(x => x.Found).ThenByDescending(x => x.Titled).FirstOrDefault();
            if (best.Title == null) return null;
            var text = best.Text.Length <= 420 ? best.Text : best.Text[..Math.Max(300, best.Text.LastIndexOf(' ', 420))] + " …";
            return new PublicInformation(best.Title, best.Url, $"From the hospital's website, **{best.Title.Replace("*", "")}**:\n\n{text}");
        }

        public async Task<string?> OwnSummaryAsync(string? userId, string question)
        {
            if (string.IsNullOrEmpty(userId)) return null;
            var appointments = OwnAppointments.IsMatch(question);
            var bills = OwnBills.IsMatch(question);
            if (!appointments && !bills) return null;
            var patientId = await _context.Patients.AsNoTracking().Where(p => p.UserId == userId).Select(p => (int?)p.Id).FirstOrDefaultAsync();
            if (patientId == null) return null;

            var lines = new List<string>();
            if (appointments)
            {
                var today = DateTime.Now.Date;
                var next = await _context.Appointments.AsNoTracking().Where(a => a.PatientId == patientId && a.AppointmentDate >= today && a.Status != "Cancelled")
                    .OrderBy(a => a.AppointmentDate).Select(a => a.AppointmentDate).ToListAsync();
                lines.Add(next.Count == 0 ? "You have no coming appointment." : $"You have {next.Count} coming appointment{(next.Count == 1 ? "" : "s")}. The next one is on **{next[0]:dd MMM yyyy}**.");
            }
            if (bills)
            {
                var open = await _context.Bills.AsNoTracking().Where(b => b.PatientId == patientId && b.PendingAmount > 0 && b.Status != "Cancelled").Select(b => b.PendingAmount).ToListAsync();
                lines.Add(open.Count == 0 ? "You have no open bill." : $"You have {open.Count} open bill{(open.Count == 1 ? "" : "s")}, together **{open.Sum():N2}**.");
            }
            return string.Join('\n', lines);
        }

        /// <summary>Website pages are stored as HTML: only their text is used.</summary>
        private static string Plain(string? html) => string.IsNullOrWhiteSpace(html) ? ""
            : Regex.Replace(WebUtility.HtmlDecode(Regex.Replace(Regex.Replace(html, @"<(script|style)\b.*?</\1>", " ", RegexOptions.Singleline | RegexOptions.IgnoreCase), "<[^>]+>", " ")), @"\s+", " ").Trim();
    }
}
