using System.Security.Cryptography;
using System.Text;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Follow-up of completed laboratory and imaging results: every result is reviewed by a doctor, critical ones are
// notified at once and escalated until somebody answers. Also closes the orders whose result has arrived.
namespace MedyxHMS.Services.Clinical
{
    public class ResultReviewService
    {
        private readonly ClinicalStore _store;
        private readonly ChartService _chart;
        private readonly DecisionSupportService _support;
        private readonly Data.ApplicationDbContext _db;

        public ResultReviewService(ClinicalStore store, ChartService chart, DecisionSupportService support)
        {
            _store = store;
            _chart = chart;
            _support = support;
            _db = store.Db;
        }

        private static string Hash(params string?[] parts) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\u001f', parts))));

        /// <summary>Places new and changed results in the review list. Safe to run at any time and by several servers.</summary>
        /// <returns>The number of results added or opened again.</returns>
        public async Task<int> SyncAsync()
        {
            var from = DateTime.Now.AddDays(-Math.Clamp(await _store.IntSettingAsync("Clinical:ResultReviewDays", 30), 1, 365));
            var count = 0;
            var kidneyTest = await _store.IntSettingAsync(DecisionSupportService.KidneyTest, 0);
            var newKidney = new HashSet<int>();

            var labs = await _db.LabResults.AsNoTracking().Where(r => r.Status == "Completed" && (r.ResultDate ?? r.OrderDate) >= from).ToListAsync();
            var labIds = labs.Select(r => (int?)r.Id).ToList();
            var labReviews = await _db.ResultReviews.Where(r => labIds.Contains(r.LabResultId)).ToDictionaryAsync(r => r.LabResultId!.Value);
            foreach (var result in labs)
            {
                var hash = Hash(result.ResultValue, result.Unit, result.Interpretation);
                labReviews.TryGetValue(result.Id, out var review);
                if (review?.ContentHash == hash) continue;
                var (critical, reason) = await _support.CheckLabResultAsync(result);
                if (result.LabTestId == kidneyTest) newKidney.Add(result.PatientId);
                count += await SaveAsync(review, new ResultReview { LabResultId = result.Id, PatientId = result.PatientId, HospitalId = result.HospitalId, ContentHash = hash, IsCritical = critical, CriticalReason = reason });
            }

            foreach (var patient in newKidney) await _support.RecheckDosesAsync(patient);

            var images = await _db.RadiologyResults.AsNoTracking().Where(r => r.Status == "Completed" && (r.ResultDate ?? r.OrderDate) >= from).ToListAsync();
            var imageIds = images.Select(r => (int?)r.Id).ToList();
            var imageReviews = await _db.ResultReviews.Where(r => imageIds.Contains(r.RadiologyResultId)).ToDictionaryAsync(r => r.RadiologyResultId!.Value);
            foreach (var result in images)
            {
                var hash = Hash(result.Findings, result.Impression);
                imageReviews.TryGetValue(result.Id, out var review);
                if (review?.ContentHash == hash) continue;
                count += await SaveAsync(review, new ResultReview { RadiologyResultId = result.Id, PatientId = result.PatientId, HospitalId = result.HospitalId, ContentHash = hash });
            }

            await CloseOrdersAsync();
            return count;
        }

        private async Task<int> SaveAsync(ResultReview? existing, ResultReview fresh)
        {
            var review = existing ?? fresh;
            if (existing == null)
            {
                _db.ResultReviews.Add(fresh);
            }
            else
            {
                // The result was corrected after it was reviewed: it must be looked at again.
                existing.ContentHash = fresh.ContentHash;
                existing.IsCritical = fresh.IsCritical;
                existing.CriticalReason = fresh.CriticalReason;
                existing.Status = ResultReview.AwaitingReview;
                existing.ActionTaken = ClinicalStore.Cut("Result changed after review. Earlier note: " + existing.ActionTaken, 1000);
                existing.AcknowledgedAt = null;
                existing.AcknowledgedBy = "";
                existing.EscalationLevel = 0;
                existing.EscalatedAt = null;
                existing.NotifiedAt = null;
            }
            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Another request added the same review at the same moment.
                _db.ChangeTracker.Clear();
                return 0;
            }
            if (review.IsCritical)
            {
                await _store.NotifyCareTeamAsync(review.PatientId, "Critical result", "A critical result needs to be reviewed now. Open Results Inbox to read it.", "Clinical", "ResultReview", review.Id);
                review.NotifiedAt = DateTime.Now;
                await _db.SaveChangesAsync();
            }
            return 1;
        }

        private async Task CloseOrdersAsync()
        {
            var open = await _db.ClinicalOrders.Include(o => o.Events).Include(o => o.LabResult).Include(o => o.RadiologyResult)
                .Where(o => (o.Status == ClinicalOrder.Authorised || o.Status == ClinicalOrder.InProgress) && (o.LabResultId != null || o.RadiologyResultId != null)).ToListAsync();
            foreach (var order in open)
            {
                var status = order.LabResult?.Status ?? order.RadiologyResult?.Status;
                var next = status switch
                {
                    "Completed" => ClinicalOrder.Completed,
                    "Cancelled" => ClinicalOrder.Cancelled,
                    "In Progress" => ClinicalOrder.InProgress,
                    _ => order.LabResult?.CollectedAt != null ? ClinicalOrder.InProgress : order.Status
                };
                if (next == order.Status) continue;
                order.Status = next;
                if (next == ClinicalOrder.Completed) order.CompletedAt = DateTime.Now;
                if (next == ClinicalOrder.Cancelled) order.CancelReason = "Cancelled by the department.";
                order.Events.Add(new ClinicalOrderEvent { Status = next, Details = "Updated from the department's record.", UserName = "System" });
            }
            await _db.SaveChangesAsync();
        }

        /// <summary>Reminds again about critical results nobody answered; from the second reminder the administrators are told too.</summary>
        public async Task<int> EscalateAsync()
        {
            var minutes = Math.Max(1, await _store.IntSettingAsync("Clinical:CriticalResultEscalationMinutes", 30));
            var limit = DateTime.Now.AddMinutes(-minutes);
            var waiting = await _db.ResultReviews.Where(r => r.IsCritical && r.Status == ResultReview.AwaitingReview && r.NotifiedAt != null && (r.EscalatedAt ?? r.NotifiedAt) <= limit).ToListAsync();
            foreach (var review in waiting)
            {
                review.EscalationLevel++;
                review.EscalatedAt = DateTime.Now;
                await _db.SaveChangesAsync();
                await _store.NotifyCareTeamAsync(review.PatientId, $"Critical result not answered (reminder {review.EscalationLevel})", "A critical result is still waiting for review. Open Results Inbox now.", "Clinical", "ResultReview", review.Id, includeManagers: review.EscalationLevel >= 2);
                await _store.AuditAsync("ESCALATE", "ResultReview", review.Id, $"Level {review.EscalationLevel}");
            }
            return waiting.Count;
        }

        public async Task AcknowledgeAsync(int id, string? action)
        {
            _store.User.RequireDoctor("review a result");
            var review = await _db.ResultReviews.FirstOrDefaultAsync(r => r.Id == id) ?? throw new ClinicalException("The result was not found.");
            await _chart.RequireAccessAsync(review.PatientId);
            if (review.Status == ResultReview.Acknowledged) throw new ClinicalException($"This result was already reviewed by {review.AcknowledgedBy}.");
            review.ActionTaken = review.IsCritical ? ClinicalStore.Required(action, "The action you took", 1000) : ClinicalStore.Cut(action, 1000);
            review.Status = ResultReview.Acknowledged;
            review.AcknowledgedBy = _store.User.Name;
            review.AcknowledgedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("ACKNOWLEDGE", "ResultReview", id, review.ActionTaken);
        }
    }
}
