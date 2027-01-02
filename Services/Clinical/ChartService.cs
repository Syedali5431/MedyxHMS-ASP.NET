using System.Globalization;
using System.Text.Json;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: The longitudinal chart of a patient: safety information, history, observations, versioned notes and forms,
// consent, and confidential charts with emergency ("break-glass") access.
namespace MedyxHMS.Services.Clinical
{
    public sealed class PatientChart
    {
        public Patient Patient { get; init; } = null!;
        public PatientRestriction? Restriction { get; init; }
        public EmergencyAccessGrant? Grant { get; init; }
        public List<PatientAllergy> Allergies { get; init; } = new();
        /// <summary>Verification of the allergies by their id.</summary>
        public Dictionary<int, PatientAllergyReview> AllergyReviews { get; init; } = new();
        public List<PatientAllergyEvent> AllergyEvents { get; init; } = new();
        public List<PatientProblem> Problems { get; init; } = new();
        public List<PatientHistoryEntry> History { get; init; } = new();
        public List<Immunization> Immunizations { get; init; } = new();
        public List<VitalSign> Vitals { get; init; } = new();
        public List<ClinicalNote> Notes { get; init; } = new();
        public List<ClinicalFormEntry> Forms { get; init; } = new();
        public List<PatientConsent> Consents { get; init; } = new();
        public List<MedicationOrder> Medications { get; init; } = new();
        public List<HomeMedicine> HomeMedicines { get; init; } = new();
        public List<Prescription> Prescriptions { get; init; } = new();
        public List<ClinicalOrder> Orders { get; init; } = new();
        public List<LabResult> LabResults { get; init; } = new();
        public List<RadiologyResult> RadiologyResults { get; init; } = new();
        public List<Referral> Referrals { get; init; } = new();
        public List<DischargeSummary> DischargeSummaries { get; init; } = new();
        public List<ClinicalAlert> OpenAlerts { get; init; } = new();
        public List<EncounterLine> Encounters { get; init; } = new();
    }

    public sealed record EncounterLine(string Type, int Id, DateTime Start, DateTime? End, string Title, string Doctor, string Status, string Url);

    public class ChartService
    {
        private readonly ClinicalStore _store;
        private readonly DecisionSupportService _support;
        private readonly Data.ApplicationDbContext _db;
        private ClinicalUser User => _store.User;

        public ChartService(ClinicalStore store, DecisionSupportService support)
        {
            _store = store;
            _support = support;
            _db = store.Db;
        }

        // ── Access ───────────────────────────────────────────────
        /// <summary>A record of a hospital stay or an emergency visit names one, and it is one of this patient. Otherwise a medicine could be ordered where no ward sees it.</summary>
        public async Task RequireEncounterAsync(int patientId, string encounterType, int? encounterId)
        {
            var fits = encounterType switch
            {
                EncounterTypes.Ipd => await _db.IPDAdmissions.AnyAsync(a => a.Id == encounterId && a.PatientId == patientId),
                EncounterTypes.Emergency => await _db.EmergencyVisits.AnyAsync(e => e.Id == encounterId && e.PatientId == patientId),
                EncounterTypes.Opd => encounterId == null || await _db.OPDVisits.AnyAsync(o => o.Id == encounterId && o.PatientId == patientId),
                _ => true
            };
            if (!fits) throw new ClinicalException("The stay or visit does not belong to this patient. Open the page again from the patient's stay or chart.");
        }

        /// <summary>Throws when the chart is confidential and the user neither treats the patient nor holds emergency access.</summary>
        public async Task RequireAccessAsync(int patientId)
        {
            if (!await _db.Patients.AnyAsync(p => p.Id == patientId)) throw new ClinicalException("The patient was not found.");
            // A page of a closed record may still be open somewhere: nothing more is written to it.
            var newer = await _db.PatientMerges.Where(m => m.RemovedPatientId == patientId && m.UndoneAt == null).Select(m => m.KeptPatient.PatientId).FirstOrDefaultAsync();
            if (newer != null) throw new ClinicalException($"This record was merged into {newer}. Open that patient.");
            if (!await _db.PatientRestrictions.AnyAsync(r => r.PatientId == patientId && r.IsActive)) return;
            if (await ActiveGrantAsync(patientId) != null || await IsTreatingAsync(patientId)) return;
            throw new ChartRestrictedException(patientId);
        }

        private Task<EmergencyAccessGrant?> ActiveGrantAsync(int patientId)
        {
            var userId = User.Id;
            var now = DateTime.Now;
            return _db.EmergencyAccessGrants.Where(g => g.PatientId == patientId && g.UserId == userId && g.ExpiresAt > now)
                .OrderByDescending(g => g.ExpiresAt).FirstOrDefaultAsync();
        }

        /// <summary>The doctor of an open admission, emergency visit or specialist case, or a nurse assigned to the patient.</summary>
        private async Task<bool> IsTreatingAsync(int patientId)
        {
            var email = User.Email;
            var userId = User.Id;
            var since = DateTime.Today.AddDays(-1);
            if (userId.Length > 0 && await _db.NurseAssignments.AnyAsync(n => n.IPDAdmission.PatientId == patientId && n.IPDAdmission.Status == "Admitted" && n.NurseUserId == userId && n.ShiftDate >= since))
                return true;
            // Whoever marked the chart confidential keeps access to it.
            if (await _db.PatientRestrictions.AnyAsync(r => r.PatientId == patientId && r.IsActive && r.SetBy == User.Name)) return true;
            if (email.Length == 0) return false;
            return await _db.IPDAdmissions.AnyAsync(a => a.PatientId == patientId && a.Status == "Admitted" && a.Doctor.Email == email)
                || await _db.EmergencyVisits.AnyAsync(v => v.PatientId == patientId && v.DispositionAt == null && v.Doctor!.Email == email)
                || await _db.SpecialtyCases.AnyAsync(c => c.PatientId == patientId && c.Status == "Active" && c.Doctor!.Email == email);
        }

        public async Task GrantEmergencyAccessAsync(int patientId, string? reason)
        {
            User.RequireClinician();
            var text = ClinicalStore.Required(reason, "A reason", 500);
            if (text.Length < 10) throw new ClinicalException("Describe the reason in a few words (at least 10 characters).");
            var minutes = Math.Clamp(await _store.IntSettingAsync("Clinical:EmergencyAccessMinutes", 60), 5, 720);
            var grant = new EmergencyAccessGrant { PatientId = patientId, UserId = User.Id, UserName = User.Name, Reason = text, ExpiresAt = DateTime.Now.AddMinutes(minutes) };
            _db.EmergencyAccessGrants.Add(grant);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("EMERGENCY_ACCESS", "Patient", patientId, $"Emergency access for {minutes} minutes. Reason: {text}");
            await _store.NotifyRolesAsync("Emergency access to a confidential chart", $"{User.Name} opened a confidential chart. Please review the reason.",
                "Security", "EmergencyAccess", grant.Id, "SuperAdmin", "Admin");
        }

        public async Task ReviewEmergencyAccessAsync(int grantId, string? notes)
        {
            if (!User.IsManager) throw new ClinicalException("Only an administrator can review emergency access.");
            var grant = await _db.EmergencyAccessGrants.FindAsync(grantId) ?? throw new ClinicalException("The record was not found.");
            if (grant.UserId == User.Id) throw new ClinicalException("Another administrator must review your own emergency access.");
            if (grant.ReviewedAt != null) throw new ClinicalException("This access has already been reviewed.");
            grant.ReviewNotes = ClinicalStore.Required(notes, "A review note", 500);
            grant.ReviewedAt = DateTime.Now;
            grant.ReviewedBy = User.Name;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("REVIEW", "EmergencyAccess", grantId, grant.ReviewNotes);
        }

        public async Task SetRestrictionAsync(int patientId, bool restrict, string? reason)
        {
            if (!User.IsDoctor && !User.IsManager) throw new ClinicalException("Only a doctor or an administrator can change this.");
            var current = await _db.PatientRestrictions.FirstOrDefaultAsync(r => r.PatientId == patientId && r.IsActive);
            if (restrict)
            {
                if (current != null) throw new ClinicalException("This chart is already confidential.");
                _db.PatientRestrictions.Add(new PatientRestriction { PatientId = patientId, Reason = ClinicalStore.Required(reason, "A reason", 500), SetBy = User.Name });
            }
            else
            {
                if (current == null) throw new ClinicalException("This chart is not marked confidential.");
                await RequireAccessAsync(patientId);
                current.IsActive = false;
                current.RemovedBy = User.Name;
                current.RemovedAt = DateTime.Now;
            }
            await _db.SaveChangesAsync();
            await _store.AuditAsync(restrict ? "RESTRICT" : "UNRESTRICT", "Patient", patientId, ClinicalStore.Cut(reason, 500));
        }

        // ── Reading ──────────────────────────────────────────────
        /// <summary>The whole chart across every hospital of the group: a clinician must not miss care given elsewhere.</summary>
        public async Task<PatientChart> GetAsync(int patientId)
        {
            await RequireAccessAsync(patientId);
            var opd = await _db.OPDVisits.IgnoreQueryFilters().AsNoTracking().Include(v => v.Doctor).Where(v => v.PatientId == patientId).ToListAsync();
            var ipd = await _db.IPDAdmissions.IgnoreQueryFilters().AsNoTracking().Include(a => a.Doctor).Where(a => a.PatientId == patientId).ToListAsync();
            var emergency = await _db.EmergencyVisits.IgnoreQueryFilters().AsNoTracking().Include(v => v.Doctor).Where(v => v.PatientId == patientId).ToListAsync();
            var cases = await _db.SpecialtyCases.IgnoreQueryFilters().AsNoTracking().Include(c => c.Doctor).Where(c => c.PatientId == patientId).ToListAsync();

            var encounters = opd.Select(v => new EncounterLine("OPD visit", v.Id, v.VisitDate, v.VisitDate, First(v.Diagnosis, v.Symptoms), v.Doctor?.Name ?? "", "Completed", $"/OPD/Details/{v.Id}"))
                .Concat(ipd.Select(a => new EncounterLine("Admission", a.Id, a.AdmissionDate, a.DischargeDate, First(a.Diagnosis, a.AdmissionType), a.Doctor?.Name ?? "", a.Status, $"/IPD/Details/{a.Id}")))
                .Concat(emergency.Select(v => new EncounterLine("Emergency visit", v.Id, v.ArrivedAt, v.DispositionAt, First(v.Diagnosis, v.PresentingComplaint), v.Doctor?.Name ?? "", v.Status, $"/Emergency/Details/{v.Id}")))
                .Concat(cases.Select(c => new EncounterLine(SpecialtyCatalog.Find(c.Specialty)?.Name ?? c.Specialty, c.Id, c.OpenedOn, c.ClosedOn, c.Reason, c.Doctor?.Name ?? "", c.Status, $"/Specialty/Case/{c.Id}")))
                .OrderByDescending(e => e.Start).ToList();

            await _store.AuditAsync("VIEW", "PatientChart", patientId, "Chart opened");
            return new PatientChart
            {
                Patient = await _db.Patients.AsNoTracking().FirstAsync(p => p.Id == patientId),
                Restriction = await _db.PatientRestrictions.AsNoTracking().FirstOrDefaultAsync(r => r.PatientId == patientId && r.IsActive),
                Grant = await ActiveGrantAsync(patientId),
                Allergies = await _db.PatientAllergies.AsNoTracking().Where(a => a.PatientId == patientId).OrderBy(a => a.Status).ThenBy(a => a.Substance).ToListAsync(),
                AllergyReviews = await _db.PatientAllergyReviews.AsNoTracking().Where(r => r.PatientId == patientId).ToDictionaryAsync(r => r.PatientAllergyId),
                AllergyEvents = await _db.PatientAllergyEvents.AsNoTracking().Where(e => e.PatientAllergy.PatientId == patientId).OrderByDescending(e => e.Id).Take(200).ToListAsync(),
                Problems = await _db.PatientProblems.AsNoTracking().Where(a => a.PatientId == patientId).OrderBy(a => a.Status).ThenByDescending(a => a.RecordedAt).ToListAsync(),
                History = await _db.PatientHistoryEntries.AsNoTracking().Where(a => a.PatientId == patientId).OrderByDescending(a => a.RecordedAt).ToListAsync(),
                Immunizations = await _db.Immunizations.AsNoTracking().Where(a => a.PatientId == patientId).OrderByDescending(a => a.GivenOn).ToListAsync(),
                Vitals = await _db.VitalSigns.AsNoTracking().Where(a => a.PatientId == patientId).OrderByDescending(a => a.RecordedAt).Take(100).ToListAsync(),
                Notes = await _db.ClinicalNotes.AsNoTracking().Where(a => a.PatientId == patientId && a.IsCurrent).OrderByDescending(a => a.WrittenAt).Take(100).ToListAsync(),
                Forms = await _db.ClinicalFormEntries.AsNoTracking().Where(a => a.PatientId == patientId && a.IsCurrent).OrderByDescending(a => a.WrittenAt).Take(100).ToListAsync(),
                Consents = await _db.PatientConsents.AsNoTracking().Where(a => a.PatientId == patientId).OrderByDescending(a => a.RecordedAt).ToListAsync(),
                Medications = await _db.MedicationOrders.IgnoreQueryFilters().AsNoTracking().Where(a => a.PatientId == patientId).OrderByDescending(a => a.OrderedAt).ToListAsync(),
                HomeMedicines = await _db.HomeMedicines.AsNoTracking().Where(h => h.PatientId == patientId && (h.Status == HomeMedicine.Taken || h.Status == HomeMedicine.Paused)).OrderBy(h => h.MedicineName).ToListAsync(),
                Prescriptions = await _db.Prescriptions.IgnoreQueryFilters().AsNoTracking().Include(p => p.Medicine).Include(p => p.PharmacyBill)
                    .Where(p => p.PharmacyBill.PatientId == patientId).OrderByDescending(p => p.Id).Take(50).ToListAsync(),
                Orders = await _db.ClinicalOrders.IgnoreQueryFilters().AsNoTracking().Where(a => a.PatientId == patientId).OrderByDescending(a => a.OrderedAt).Take(100).ToListAsync(),
                LabResults = await _db.LabResults.IgnoreQueryFilters().AsNoTracking().Include(r => r.LabTest).Where(a => a.PatientId == patientId).OrderByDescending(a => a.OrderDate).Take(100).ToListAsync(),
                RadiologyResults = await _db.RadiologyResults.IgnoreQueryFilters().AsNoTracking().Include(r => r.RadiologyTest).Where(a => a.PatientId == patientId).OrderByDescending(a => a.OrderDate).Take(100).ToListAsync(),
                Referrals = await _db.Referrals.IgnoreQueryFilters().AsNoTracking().Where(a => a.PatientId == patientId).OrderByDescending(a => a.Id).ToListAsync(),
                DischargeSummaries = await _db.DischargeSummaries.IgnoreQueryFilters().AsNoTracking().Where(a => a.PatientId == patientId).OrderByDescending(a => a.Id).ToListAsync(),
                OpenAlerts = await _db.ClinicalAlerts.IgnoreQueryFilters().AsNoTracking().Where(a => a.PatientId == patientId && a.Status == ClinicalAlert.Open).OrderByDescending(a => a.RaisedAt).ToListAsync(),
                Encounters = encounters
            };
        }

        private static string First(params string?[] values) => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) ?? "";

        // ── Allergies, problems, history, immunisations ──────────
        /// <summary>"Penicillin " and "penicillin." are the same substance.</summary>
        public static string SubstanceKey(string substance) => System.Text.RegularExpressions.Regex.Replace(substance.ToLowerInvariant(), @"[^\p{L}\p{N}]+", " ").Trim();

        /// <summary>Allergies recorded before the verification existed count as unverified; nothing is marked as verified without a person.</summary>
        public static async Task AddFirstAllergyReviewsAsync(Data.ApplicationDbContext db)
        {
            var old = await db.PatientAllergies.AsNoTracking().Where(a => !db.PatientAllergyReviews.Any(r => r.PatientAllergyId == a.Id)).OrderBy(a => a.Id).ToListAsync();
            if (old.Count == 0) return;
            var used = (await db.PatientAllergyReviews.Where(r => r.IsActive).Select(r => new { r.PatientId, r.SubstanceKey }).ToListAsync()).Select(r => (r.PatientId, r.SubstanceKey)).ToHashSet();
            foreach (var a in old)
            {
                var active = a.Status == "Active";
                var key = SubstanceKey(a.Substance);
                if (active && !used.Add((a.PatientId, key))) key += " #" + a.Id;
                db.PatientAllergyReviews.Add(new PatientAllergyReview { PatientAllergyId = a.Id, PatientId = a.PatientId, SubstanceKey = key, IsActive = active });
            }
            await db.SaveChangesAsync();
        }

        private void RecordAllergy(PatientAllergy allergy, string action, string details) =>
            _db.PatientAllergyEvents.Add(new PatientAllergyEvent { PatientAllergy = allergy, Action = action, Details = ClinicalStore.Cut(details, 1000), UserName = User.Name });

        /// <param name="fromRegistration">The clinician takes over an entry of the registration form; it stays unverified.</param>
        public async Task AddAllergyAsync(int patientId, string? substance, string? type, string? reaction, string? severity, string? responsible = null, bool fromRegistration = false)
        {
            User.RequireClinician();
            await RequireAccessAsync(patientId);
            var name = ClinicalStore.Required(substance, "Substance", 200);
            var key = SubstanceKey(name);
            if (key.Length < 2) throw new ClinicalException("Enter the name of the substance.");
            var already = $"An active allergy to {name} is already recorded.";
            if (await _db.PatientAllergyReviews.AnyAsync(r => r.PatientId == patientId && r.IsActive && r.SubstanceKey == key)
                || await _db.PatientAllergies.AnyAsync(a => a.PatientId == patientId && a.Status == "Active" && a.Substance == name)) throw new ClinicalException(already);
            var allergy = new PatientAllergy
            {
                PatientId = patientId,
                Substance = name,
                AllergyType = ClinicalStore.OneOf(type, "Type", "Medication", "Food", "Environment", "Other"),
                Reaction = ClinicalStore.Cut(reaction, 300),
                Severity = ClinicalStore.OneOf(severity, "Severity", "Mild", "Moderate", "Severe", "Unknown"),
                RecordedBy = User.Name
            };
            _db.PatientAllergies.Add(allergy);
            _db.PatientAllergyReviews.Add(new PatientAllergyReview { PatientAllergy = allergy, PatientId = patientId, SubstanceKey = key, ResponsibleClinician = string.IsNullOrWhiteSpace(responsible) ? User.Name : ClinicalStore.Cut(responsible, 256) });
            RecordAllergy(allergy, "Recorded", $"{name}, {allergy.Severity}{(allergy.Reaction == "" ? "" : ", " + allergy.Reaction)}{(fromRegistration ? ". Taken over from the registration form" : "")}");
            await SaveAllergyAsync(already);
            await _store.AuditAsync("CREATE", "PatientAllergy", allergy.Id, $"Patient {patientId}: {name} ({allergy.Severity})");
            // A newly known allergy may concern a medicine the patient already receives.
            await _support.RecheckActiveMedicinesAsync(patientId);
        }

        private async Task SaveAllergyAsync(string clash)
        {
            try { await _db.SaveChangesAsync(); }
            catch (DbUpdateException)
            {
                // Two people recorded the same substance at the same moment: the unique index keeps the first one.
                _db.ChangeTracker.Clear();
                throw new ClinicalException(clash);
            }
        }

        private async Task<(PatientAllergy, PatientAllergyReview)> AllergyAsync(int id)
        {
            var allergy = await _db.PatientAllergies.FindAsync(id) ?? throw new ClinicalException("The allergy was not found.");
            await RequireAccessAsync(allergy.PatientId);
            var review = await _db.PatientAllergyReviews.FirstOrDefaultAsync(r => r.PatientAllergyId == id);
            if (review == null) _db.PatientAllergyReviews.Add(review = new PatientAllergyReview { PatientAllergyId = id, PatientId = allergy.PatientId, SubstanceKey = SubstanceKey(allergy.Substance), IsActive = allergy.Status == "Active" });
            return (allergy, review);
        }

        public async Task SetAllergyStatusAsync(int id, string? status, string? reason)
        {
            User.RequireClinician();
            var (allergy, review) = await AllergyAsync(id);
            var before = allergy.Status;
            allergy.Status = ClinicalStore.OneOf(status, "Status", "Active", "Inactive", "Entered in error");
            allergy.StatusReason = ClinicalStore.Required(reason, "A reason", 500);
            allergy.UpdatedBy = User.Name;
            allergy.UpdatedAt = DateTime.Now;
            review.IsActive = allergy.Status == "Active";
            RecordAllergy(allergy, "Status", $"{before} to {allergy.Status}: {allergy.StatusReason}");
            await SaveAllergyAsync($"An active allergy to {allergy.Substance} is already recorded.");
            await _store.AuditAsync("UPDATE", "PatientAllergy", id, $"{allergy.Status}: {allergy.StatusReason}");
            if (review.IsActive) await _support.RecheckActiveMedicinesAsync(allergy.PatientId);
        }

        /// <summary>New knowledge about the reaction. The substance itself is not changed: that would be another allergy.</summary>
        public async Task UpdateAllergyAsync(int id, string? reaction, string? severity)
        {
            User.RequireClinician();
            var (allergy, review) = await AllergyAsync(id);
            if (allergy.Status != "Active") throw new ClinicalException("Only an active allergy can be changed.");
            var before = $"{allergy.Severity}, {(allergy.Reaction == "" ? "no reaction recorded" : allergy.Reaction)}";
            allergy.Reaction = ClinicalStore.Cut(reaction, 300);
            allergy.Severity = ClinicalStore.OneOf(severity, "Severity", "Mild", "Moderate", "Severe", "Unknown");
            allergy.UpdatedBy = User.Name;
            allergy.UpdatedAt = DateTime.Now;
            // What was verified has changed, so it must be verified again.
            review.VerificationStatus = PatientAllergyReview.Unverified;
            review.VerifiedBy = ""; review.VerifiedAt = null; review.Basis = "";
            RecordAllergy(allergy, "Changed", $"Before: {before}. Now: {allergy.Severity}, {allergy.Reaction}");
            await _db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "PatientAllergy", id, $"Before: {before}. Now: {allergy.Severity}, {allergy.Reaction}");
        }

        public async Task VerifyAllergyAsync(int id, string? status, string? basis)
        {
            if (!User.IsDoctor && !User.IsInRole("Pharmacist")) throw new ClinicalException("Only a doctor or a pharmacist can verify an allergy.");
            var (allergy, review) = await AllergyAsync(id);
            if (allergy.Status != "Active") throw new ClinicalException("Only an active allergy can be verified.");
            review.VerificationStatus = ClinicalStore.OneOf(status, "Verification", PatientAllergyReview.Verified, PatientAllergyReview.Refuted);
            review.Basis = ClinicalStore.Required(basis, "What the verification is based on", 500);
            review.VerifiedBy = User.Name;
            review.VerifiedAt = DateTime.Now;
            RecordAllergy(allergy, review.VerificationStatus, review.Basis);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("VERIFY", "PatientAllergy", id, $"{review.VerificationStatus}: {review.Basis}");
        }

        public async Task AddProblemAsync(int patientId, string? description, string? code, string? codeSystem, DateTime? onset, string? notes)
        {
            User.RequireDoctor("add a problem or diagnosis");
            await RequireAccessAsync(patientId);
            if (onset > DateTime.Today) throw new ClinicalException("The onset date cannot be in the future.");
            var problem = new PatientProblem
            {
                PatientId = patientId,
                Description = ClinicalStore.Required(description, "Description", 300),
                Code = ClinicalStore.Cut(code, 30),
                CodeSystem = ClinicalStore.Cut(codeSystem, 30),
                OnsetDate = onset,
                Notes = ClinicalStore.Cut(notes, 1000),
                RecordedBy = User.Name
            };
            _db.PatientProblems.Add(problem);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "PatientProblem", problem.Id, $"Patient {patientId}: {problem.Description}");
        }

        public async Task SetProblemStatusAsync(int id, string? status)
        {
            User.RequireDoctor("change the problem list");
            var problem = await _db.PatientProblems.FindAsync(id) ?? throw new ClinicalException("The problem was not found.");
            await RequireAccessAsync(problem.PatientId);
            problem.Status = ClinicalStore.OneOf(status, "Status", "Active", "Resolved", "Entered in error");
            problem.ResolvedDate = problem.Status == "Resolved" ? DateTime.Today : null;
            problem.UpdatedBy = User.Name;
            problem.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "PatientProblem", id, problem.Status);
        }

        public async Task AddHistoryAsync(int patientId, string? category, string? description, string? when)
        {
            User.RequireClinician();
            await RequireAccessAsync(patientId);
            var entry = new PatientHistoryEntry
            {
                PatientId = patientId,
                Category = ClinicalStore.OneOf(category, "Category", PatientHistoryEntry.Categories),
                Description = ClinicalStore.Required(description, "Description", 1000),
                WhenText = ClinicalStore.Cut(when, 60),
                RecordedBy = User.Name
            };
            _db.PatientHistoryEntries.Add(entry);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "PatientHistory", entry.Id, $"Patient {patientId}: {entry.Category}");
        }

        public async Task AddImmunizationAsync(int patientId, string? vaccine, string? dose, DateTime givenOn, string? batch, string? site, DateTime? nextDue)
        {
            User.RequireClinician();
            await RequireAccessAsync(patientId);
            if (givenOn.Date > DateTime.Today || givenOn.Year < 1900) throw new ClinicalException("Enter a valid date given, not in the future.");
            if (nextDue <= givenOn) throw new ClinicalException("The next dose must be after the date given.");
            var entry = new Immunization
            {
                PatientId = patientId,
                Vaccine = ClinicalStore.Required(vaccine, "Vaccine", 150),
                DoseNumber = ClinicalStore.Cut(dose, 30),
                GivenOn = givenOn,
                BatchNumber = ClinicalStore.Cut(batch, 60),
                Site = ClinicalStore.Cut(site, 60),
                NextDueOn = nextDue,
                RecordedBy = User.Name
            };
            _db.Immunizations.Add(entry);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "Immunization", entry.Id, $"Patient {patientId}: {entry.Vaccine}");
        }

        /// <summary>Marks a history line or immunisation as entered in error; it stays visible, struck through.</summary>
        public async Task MarkInErrorAsync(string kind, int id)
        {
            User.RequireClinician();
            if (kind == "history")
            {
                var entry = await _db.PatientHistoryEntries.FindAsync(id) ?? throw new ClinicalException("The entry was not found.");
                await RequireAccessAsync(entry.PatientId);
                entry.IsEnteredInError = true;
            }
            else
            {
                var entry = await _db.Immunizations.FindAsync(id) ?? throw new ClinicalException("The entry was not found.");
                await RequireAccessAsync(entry.PatientId);
                entry.IsEnteredInError = true;
            }
            await _db.SaveChangesAsync();
            await _store.AuditAsync("ENTERED_IN_ERROR", kind == "history" ? "PatientHistory" : "Immunization", id, "");
        }

        // ── Vital signs ──────────────────────────────────────────
        /// <returns>The number of alerts raised by the hospital's validated limits.</returns>
        public async Task<int> AddVitalsAsync(VitalSign v)
        {
            User.RequireClinician();
            await RequireAccessAsync(v.PatientId);
            if (!v.HasAnyValue) throw new ClinicalException("Enter at least one measurement.");
            if (v.RecordedAt > DateTime.Now.AddMinutes(5)) throw new ClinicalException("The time taken cannot be in the future.");
            if (v.SystolicBp.HasValue != v.DiastolicBp.HasValue) throw new ClinicalException("Enter both blood pressure values.");
            if (v.SystolicBp < v.DiastolicBp) throw new ClinicalException("The systolic pressure must be higher than the diastolic pressure.");
            v.EncounterType = ClinicalStore.OneOf(v.EncounterType, "Encounter", EncounterTypes.All);
            await RequireEncounterAsync(v.PatientId, v.EncounterType, v.EncounterId);
            v.Id = 0;
            v.Patient = null!;
            v.RecordedBy = User.Name;
            v.IsStruckOut = false;
            v.StrikeOutReason = "";
            _db.VitalSigns.Add(v);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "VitalSign", v.Id, $"Patient {v.PatientId}");
            await new EarlyWarningService(_store, _support).ScoreAsync(v);
            var alerts = await _support.CheckVitalsAsync(v);
            return v.WeightKg == null ? alerts : alerts + await _support.RecheckDosesAsync(v.PatientId);
        }

        public async Task StrikeOutVitalsAsync(int id, string? reason)
        {
            User.RequireClinician();
            var v = await _db.VitalSigns.FindAsync(id) ?? throw new ClinicalException("The observation was not found.");
            await RequireAccessAsync(v.PatientId);
            v.StrikeOutReason = ClinicalStore.Required(reason, "A reason", 300);
            v.IsStruckOut = true;
            await _db.SaveChangesAsync();
            await _store.AuditAsync("STRIKE_OUT", "VitalSign", id, v.StrikeOutReason);
            await new EarlyWarningService(_store, _support).OnStruckOutAsync(v);
        }

        // ── Notes ────────────────────────────────────────────────
        public async Task<int> AddNoteAsync(int patientId, string? encounterType, int? encounterId, string? noteType, string? title, string? body)
        {
            User.RequireClinician();
            await RequireAccessAsync(patientId);
            encounterType = ClinicalStore.OneOf(encounterType, "Encounter", EncounterTypes.All);
            await RequireEncounterAsync(patientId, encounterType, encounterId);
            var note = new ClinicalNote
            {
                PatientId = patientId,
                EncounterType = encounterType,
                EncounterId = encounterId,
                NoteType = ClinicalStore.OneOf(noteType, "Note type", ClinicalNote.NoteTypes),
                Title = ClinicalStore.Required(title, "Title", 200),
                Body = ClinicalStore.Required(body, "The note", 20000),
                AuthorUserId = User.Id,
                AuthorName = User.Name,
                AuthorRole = User.ClinicalRole
            };
            _db.ClinicalNotes.Add(note);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "ClinicalNote", note.Id, $"Patient {patientId}: {note.NoteType}");
            return note.Id;
        }

        /// <summary>Writes a new version; the earlier text stays readable in the history.</summary>
        public async Task<int> AmendNoteAsync(int id, string? title, string? body, string? reason)
        {
            User.RequireClinician();
            var old = await _db.ClinicalNotes.FindAsync(id) ?? throw new ClinicalException("The note was not found.");
            await RequireAccessAsync(old.PatientId);
            if (!old.IsCurrent) throw new ClinicalException("A newer version of this note exists. Open the latest version to amend it.");
            if (old.AuthorUserId != User.Id) throw new ClinicalException("Only the author can amend a note. Write a new note instead.");
            var note = new ClinicalNote
            {
                PatientId = old.PatientId,
                EncounterType = old.EncounterType,
                EncounterId = old.EncounterId,
                NoteType = old.NoteType,
                Title = ClinicalStore.Required(title, "Title", 200),
                Body = ClinicalStore.Required(body, "The note", 20000),
                AmendReason = ClinicalStore.Required(reason, "A reason for the change", 300),
                RootNoteId = old.RootNoteId ?? old.Id,
                Version = old.Version + 1,
                AuthorUserId = User.Id,
                AuthorName = User.Name,
                AuthorRole = User.ClinicalRole
            };
            old.IsCurrent = false;
            _db.ClinicalNotes.Add(note);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("AMEND", "ClinicalNote", note.Id, $"Version {note.Version}: {note.AmendReason}");
            return note.Id;
        }

        /// <summary>All versions, newest first.</summary>
        public async Task<List<ClinicalNote>> NoteVersionsAsync(int id)
        {
            var note = await _db.ClinicalNotes.AsNoTracking().FirstOrDefaultAsync(n => n.Id == id) ?? throw new ClinicalException("The note was not found.");
            await RequireAccessAsync(note.PatientId);
            var root = note.RootNoteId ?? note.Id;
            return await _db.ClinicalNotes.AsNoTracking().Include(n => n.Patient).Where(n => n.Id == root || n.RootNoteId == root).OrderByDescending(n => n.Version).ToListAsync();
        }

        // ── Structured forms ─────────────────────────────────────
        public bool CanComplete(FormDefinition form) => form.Roles.Any(User.IsInRole);

        public async Task<int> SaveFormAsync(string formKey, int patientId, string? encounterType, int? encounterId, int? otScheduleId, int? amendId, string? reason, IReadOnlyDictionary<string, string?> answers)
        {
            var form = ClinicalFormCatalog.Find(formKey) ?? throw new ClinicalException("The form does not exist.");
            if (!CanComplete(form)) throw new ClinicalException($"This form is completed by: {string.Join(", ", form.Roles)}.");
            await RequireAccessAsync(patientId);
            encounterType = ClinicalStore.OneOf(encounterType, "Encounter", EncounterTypes.All);
            if (!amendId.HasValue) await RequireEncounterAsync(patientId, encounterType, encounterId); // a correction keeps the stay of the first version
            var entry = new ClinicalFormEntry
            {
                FormKey = form.Key,
                PatientId = patientId,
                EncounterType = encounterType,
                EncounterId = encounterId,
                OTScheduleId = otScheduleId,
                DataJson = JsonSerializer.Serialize(Validate(form, answers)),
                AuthorUserId = User.Id,
                AuthorName = User.Name
            };
            if (amendId.HasValue)
            {
                var old = await _db.ClinicalFormEntries.FindAsync(amendId.Value) ?? throw new ClinicalException("The form was not found.");
                if (old.PatientId != patientId || old.FormKey != formKey) throw new ClinicalException("The form does not belong to this patient.");
                if (!old.IsCurrent) throw new ClinicalException("A newer version of this form exists. Open the latest version to change it.");
                entry.AmendReason = ClinicalStore.Required(reason, "A reason for the change", 300);
                entry.EncounterType = old.EncounterType;
                entry.EncounterId = old.EncounterId;
                entry.OTScheduleId = old.OTScheduleId;
                entry.RootEntryId = old.RootEntryId ?? old.Id;
                entry.Version = old.Version + 1;
                old.IsCurrent = false;
            }
            _db.ClinicalFormEntries.Add(entry);
            await _db.SaveChangesAsync();
            await _store.AuditAsync(amendId.HasValue ? "AMEND" : "CREATE", "ClinicalForm", entry.Id, $"{form.Title}, patient {patientId}, version {entry.Version}");
            return entry.Id;
        }

        /// <summary>Checks every answer against the form definition; unknown fields are ignored.</summary>
        public static Dictionary<string, string> Validate(FormDefinition form, IReadOnlyDictionary<string, string?> answers)
        {
            var clean = new Dictionary<string, string>();
            foreach (var field in form.Fields)
            {
                var value = answers.TryGetValue(field.Key, out var raw) ? raw?.Trim() ?? "" : "";
                if (value.Length == 0)
                {
                    if (field.Required) throw new ClinicalException($"\"{field.Label}\" is needed.");
                    continue;
                }
                switch (field.Type)
                {
                    case FieldType.Number:
                        if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number) || number < field.Min || number > field.Max)
                            throw new ClinicalException($"\"{field.Label}\" must be a number from {field.Min} to {field.Max}.");
                        break;
                    case FieldType.YesNo:
                        value = ClinicalStore.OneOf(value, field.Label, "Yes", "No");
                        break;
                    case FieldType.Select:
                        value = ClinicalStore.OneOf(value, field.Label, field.Options!);
                        break;
                    case FieldType.Date:
                    case FieldType.DateTime:
                        if (!DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                            throw new ClinicalException($"\"{field.Label}\" is not a valid date.");
                        break;
                    default:
                        if (value.Length > (field.Type == FieldType.Text ? 300 : 5000)) throw new ClinicalException($"\"{field.Label}\" is too long.");
                        break;
                }
                clean[field.Key] = value;
            }
            return clean;
        }

        public static Dictionary<string, string> Answers(ClinicalFormEntry entry)
        {
            try { return JsonSerializer.Deserialize<Dictionary<string, string>>(entry.DataJson) ?? new(); }
            catch (JsonException) { return new(); }
        }

        public async Task<List<ClinicalFormEntry>> FormVersionsAsync(int id)
        {
            var entry = await _db.ClinicalFormEntries.AsNoTracking().FirstOrDefaultAsync(n => n.Id == id) ?? throw new ClinicalException("The form was not found.");
            await RequireAccessAsync(entry.PatientId);
            var root = entry.RootEntryId ?? entry.Id;
            return await _db.ClinicalFormEntries.AsNoTracking().Include(n => n.Patient).Where(n => n.Id == root || n.RootEntryId == root).OrderByDescending(n => n.Version).ToListAsync();
        }

        // ── Consent ──────────────────────────────────────────────
        public async Task AddConsentAsync(int patientId, string? type, string? decision, string? givenBy, string? details, DateTime? validUntil)
        {
            User.RequireClinician();
            await RequireAccessAsync(patientId);
            if (validUntil < DateTime.Today) throw new ClinicalException("The end date cannot be in the past.");
            var consent = new PatientConsent
            {
                PatientId = patientId,
                ConsentType = ClinicalStore.OneOf(type, "Consent for", PatientConsent.Types),
                Decision = ClinicalStore.OneOf(decision, "Decision", "Given", "Refused", "Withdrawn"),
                GivenBy = ClinicalStore.Cut(givenBy, 150),
                Details = ClinicalStore.Cut(details, 1000),
                ValidUntil = validUntil,
                RecordedBy = User.Name
            };
            _db.PatientConsents.Add(consent);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CREATE", "PatientConsent", consent.Id, $"Patient {patientId}: {consent.ConsentType} {consent.Decision}");
        }
    }
}
