using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

// Purpose: Claim files for insurers and their answers. The layout is set up per insurer; a direct connection to an insurer
// is added as an IClaimFormat (and a transport) written from that insurer's documentation.
namespace MedyxHMS.Services.Integration
{
    public interface IClaimFormat
    {
        string Name { get; }
        string Extension { get; }
        string Write(string batchNumber, IReadOnlyList<string> columns, IReadOnlyList<IReadOnlyList<string>> rows, ClaimProfile profile);
    }

    public sealed class CsvClaims : IClaimFormat
    {
        public string Name => "CSV";
        public string Extension => "csv";
        public string Write(string batchNumber, IReadOnlyList<string> columns, IReadOnlyList<IReadOnlyList<string>> rows, ClaimProfile profile)
        {
            // Text that a spreadsheet would run as a formula is written as text.
            string Cell(string v)
            {
                if (v.Length > 0 && "=+-@\t".Contains(v[0]) && !decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out _)) v = "'" + v;
                return v.Contains(profile.Separator) || v.Contains('"') || v.Contains('\n') || v.Contains('\r') ? $"\"{v.Replace("\"", "\"\"")}\"" : v;
            }
            var text = new StringBuilder();
            foreach (var row in rows.Prepend(columns)) text.Append(string.Join(profile.Separator, row.Select(Cell))).Append("\r\n");
            return text.ToString();
        }
    }

    public sealed class XmlClaims : IClaimFormat
    {
        public string Name => "XML";
        public string Extension => "xml";
        public string Write(string batchNumber, IReadOnlyList<string> columns, IReadOnlyList<IReadOnlyList<string>> rows, ClaimProfile profile) =>
            new XDeclaration("1.0", "utf-8", null) + "\n" + new XElement("Claims", new XAttribute("batch", batchNumber),
                rows.Select(r => new XElement("Claim", columns.Select((c, i) => new XElement(System.Xml.XmlConvert.EncodeLocalName(c), r[i])))));
    }

    public class ClaimExchangeService
    {
        public static readonly IClaimFormat[] Formats = { new CsvClaims(), new XmlClaims() };

        public static readonly string[] Fields =
        {
            "ClaimNumber", "ClaimDate", "ClaimedAmount", "PolicyNumber", "InsurancePlan", "PolicyHolder", "PatientNumber", "FirstName", "LastName", "DateOfBirth", "Gender",
            "BillNumber", "BillDate", "BillType", "BillTotal", "HospitalName", "InsurerCode", "Remarks"
        };
        public static readonly string[] AnswerFields = { "ClaimNumber", "Status", "Amount", "Reason", "Reference" };
        public static readonly string[] AnswerStatuses = { "Under review", "Approved", "Rejected", "Settled" };

        public const string FirstLayout = "Claim No = ClaimNumber*\nClaim Date = ClaimDate*\nMember No = PolicyNumber*\nFirst Name = FirstName*\nLast Name = LastName*\nDate of Birth = DateOfBirth*\nInvoice No = BillNumber*\nInvoice Date = BillDate*\nAmount = ClaimedAmount*";
        public const string FirstAnswerLayout = "Claim No = ClaimNumber\nStatus = Status\nAmount = Amount\nReason = Reason\nReference = Reference";
        public const string FirstWords = "Received = Under review\nApproved = Approved\nRejected = Rejected\nPaid = Settled";

        private readonly ApplicationDbContext _db;
        private readonly ClinicalStore _store;
        private readonly OperationsService _operations;
        private readonly IBillingService _billing;

        public ClaimExchangeService(ClinicalStore store, OperationsService operations, IBillingService billing)
        {
            _store = store;
            _db = store.Db;
            _operations = operations;
            _billing = billing;
        }

        // ── Layout of an insurer ─────────────────────────────────
        /// <summary>Lines of "left = right". The same left side twice is an error.</summary>
        public static List<(string Left, string Right)> Pairs(string? text, string what, IEnumerable<string> allowed, bool star = false)
        {
            var result = new List<(string, string)>();
            foreach (var line in (text ?? "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0))
            {
                var at = line.LastIndexOf('=');
                var (left, right) = at < 1 ? ("", "") : (line[..at].Trim(), line[(at + 1)..].Trim());
                var name = star ? right.TrimEnd('*') : right;
                var known = allowed.FirstOrDefault(a => a.Equals(name, StringComparison.OrdinalIgnoreCase));
                if (left.Length == 0 || known == null) throw new ClinicalException($"{what}: this line cannot be used: {ClinicalStore.Cut(line, 80)}");
                if (result.Any(r => r.Item1.Equals(left, StringComparison.OrdinalIgnoreCase))) throw new ClinicalException($"{what}: {left} is there twice.");
                result.Add((left, known + (star && right.EndsWith('*') ? "*" : "")));
            }
            return result;
        }

        public async Task SaveProfileAsync(ClaimProfile input)
        {
            if (!await _db.TpaProviders.AnyAsync(p => p.Id == input.TpaProviderId)) throw new ClinicalException("The insurer was not found.");
            var layout = Pairs(input.Layout, "Columns of the claim file", Fields, star: true);
            if (layout.All(l => l.Right.TrimEnd('*') != "ClaimNumber") || layout.All(l => l.Right.TrimEnd('*') != "ClaimedAmount")) throw new ClinicalException("The claim file needs at least ClaimNumber and ClaimedAmount.");
            var answer = Pairs(input.ResponseLayout, "Columns of the answer", AnswerFields);
            if (answer.All(l => l.Right != "ClaimNumber") || answer.All(l => l.Right != "Status")) throw new ClinicalException("The answer needs at least ClaimNumber and Status.");
            Pairs(input.StatusWords, "Words for a status", AnswerStatuses);
            var separator = input.Separator is "," or ";" or "|" or "\t" ? input.Separator : throw new ClinicalException("Choose a separator.");
            var date = ClinicalStore.Required(input.DateFormat, "Date format", 30);
            try { if (DateTime.ParseExact(new DateTime(2026, 11, 23).ToString(date, CultureInfo.InvariantCulture), date, CultureInfo.InvariantCulture).Day != 23) throw new FormatException(); }
            catch (FormatException) { throw new ClinicalException("The date format must contain day, month and year, for example yyyy-MM-dd."); }
            var profile = await _db.ClaimProfiles.FirstOrDefaultAsync(p => p.TpaProviderId == input.TpaProviderId);
            if (profile == null) _db.ClaimProfiles.Add(profile = new ClaimProfile { TpaProviderId = input.TpaProviderId });
            (profile.Format, profile.Separator, profile.DateFormat) = (ClinicalStore.OneOf(input.Format, "Format", Formats.Select(f => f.Name).ToArray()), separator, date);
            (profile.Layout, profile.ResponseLayout, profile.StatusWords) = (ClinicalStore.Cut(input.Layout, 4000), ClinicalStore.Cut(input.ResponseLayout, 1000), ClinicalStore.Cut(input.StatusWords, 1000));
            (profile.ChangedBy, profile.ChangedAt) = (_store.User.Name, DateTime.Now);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("UPDATE", "ClaimProfile", profile.Id, $"Insurer {profile.TpaProviderId}, {profile.Format}");
        }

        // ── Claims that can be sent ──────────────────────────────
        private IQueryable<TpaClaim> Claims => _db.TpaClaims.Include(c => c.TpaProvider).Include(c => c.Patient).ThenInclude(p => p.Insurances).Include(c => c.Bill).ThenInclude(b => b!.Hospital);

        public async Task<List<TpaClaim>> ReadyAsync(int providerId)
        {
            var waiting = await _db.ClaimBatchLines.Where(l => l.ClaimBatch.Status == "Created").Select(l => l.TpaClaimId).ToListAsync();
            return await Claims.AsNoTracking().Where(c => c.TpaProviderId == providerId && (c.Status == "Pending" || c.Status == "Rejected") && !waiting.Contains(c.Id)).OrderBy(c => c.ClaimDate).Take(500).ToListAsync();
        }

        private static PatientInsurance? Policy(TpaClaim c)
        {
            var day = (c.Bill?.BillDate ?? c.ClaimDate).Date;
            var valid = c.Patient.Insurances.Where(i => i.PolicyNumber != "" && (i.ValidFrom == null || i.ValidFrom.Value.Date <= day) && (i.ValidTo == null || i.ValidTo.Value.Date >= day)).ToList();
            bool Is(PatientInsurance i, string name) => name.Length > 0 && i.ProviderName.Trim().Equals(name.Trim(), StringComparison.OrdinalIgnoreCase);
            return valid.FirstOrDefault(i => Is(i, c.TpaProvider.Name) || Is(i, c.TpaProvider.TpaNetwork));
        }

        public static string Value(TpaClaim c, string field, string dateFormat)
        {
            string Day(DateTime? d) => d?.ToString(dateFormat, CultureInfo.InvariantCulture) ?? "";
            string Money(decimal? m) => m?.ToString("0.00", CultureInfo.InvariantCulture) ?? "";
            return (field switch
            {
                "ClaimNumber" => c.ClaimNumber, "ClaimDate" => Day(c.ClaimDate), "ClaimedAmount" => Money(c.ClaimedAmount), "PolicyNumber" => Policy(c)?.PolicyNumber, "InsurancePlan" => Policy(c)?.InsurancePlan, "PolicyHolder" => Policy(c)?.HolderName,
                "PatientNumber" => c.Patient.PatientId, "FirstName" => c.Patient.FirstName, "LastName" => c.Patient.LastName, "DateOfBirth" => c.Patient.DateOfBirth.Year < 1880 ? "" : Day(c.Patient.DateOfBirth), "Gender" => c.Patient.Gender,
                "BillNumber" => c.Bill?.BillNumber, "BillDate" => Day(c.Bill?.BillDate), "BillType" => c.Bill?.BillType, "BillTotal" => Money(c.Bill?.TotalAmount), "HospitalName" => c.Bill?.Hospital?.Name, "InsurerCode" => c.TpaProvider.Code, "Remarks" => c.Remarks,
                _ => ""
            } ?? "").Trim();
        }

        /// <summary>What an insurer would send a claim back for. Empty: it can go.</summary>
        public async Task<List<string>> ProblemsAsync(TpaClaim c, ClaimProfile profile)
        {
            var problems = Pairs(profile.Layout, "Columns", Fields, star: true).Where(l => l.Right.EndsWith('*') && Value(c, l.Right.TrimEnd('*'), profile.DateFormat).Length == 0).Select(l => $"{l.Left} is missing").ToList();
            if (c.ClaimedAmount <= 0) problems.Add("the amount is zero");
            if (c.ClaimDate.Date > DateTime.Today) problems.Add("the claim date is in the future");
            if (c.Bill == null) problems.Add("no bill is linked");
            else
            {
                if (c.Bill.PatientId != c.PatientId) problems.Add("the bill belongs to another patient");
                if (c.ClaimedAmount > c.Bill.TotalAmount) problems.Add("more is claimed than the bill total");
                if (c.Bill.Status == "Cancelled") problems.Add("the bill was cancelled");
                var others = await _db.TpaClaims.IgnoreQueryFilters().Where(o => o.BillId == c.BillId && o.Id != c.Id && o.Status != "Cancelled" && o.Status != "Rejected").SumAsync(o => (decimal?)o.ClaimedAmount) ?? 0;
                if (others > 0 && others + c.ClaimedAmount > c.Bill.TotalAmount) problems.Add("the bill is already claimed in another claim");
            }
            return problems;
        }

        // ── Files ────────────────────────────────────────────────
        public async Task<int> CreateBatchAsync(int providerId, int[]? claimIds, Dictionary<int, string?>? corrections)
        {
            var profile = await _db.ClaimProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.TpaProviderId == providerId) ?? throw new ClinicalException("Set up the file layout of this insurer first.");
            var chosen = (claimIds ?? Array.Empty<int>()).ToHashSet();
            var claims = (await ReadyAsync(providerId)).Where(c => chosen.Contains(c.Id)).ToList();
            if (claims.Count == 0 || claims.Count != chosen.Count) throw new ClinicalException("Choose claims from the list. A claim that is already in a file is not listed.");
            var lines = new List<ClaimBatchLine>();
            foreach (var c in claims)
            {
                if (await ProblemsAsync(c, profile) is { Count: > 0 } problems) throw new ClinicalException($"Claim {c.ClaimNumber}: {string.Join(", ", problems)}.");
                var correction = ClinicalStore.Cut(corrections?.GetValueOrDefault(c.Id), 500);
                if (c.Status == "Rejected" && correction.Length == 0) throw new ClinicalException($"Claim {c.ClaimNumber} was rejected. Write what was corrected.");
                lines.Add(new ClaimBatchLine { TpaClaimId = c.Id, Correction = correction });
            }
            if (claims.Select(c => c.Bill!.HospitalId).Distinct().Count() > 1) throw new ClinicalException("One file can hold claims of one hospital only.");
            var format = Formats.First(f => f.Name == profile.Format);
            var layout = Pairs(profile.Layout, "Columns", Fields, star: true);
            var batch = new ClaimBatch { TpaProviderId = providerId, HospitalId = claims[0].HospitalId, Format = format.Name, TotalAmount = claims.Sum(c => c.ClaimedAmount), CreatedBy = _store.User.Name, Lines = lines };
            await _store.InTransactionAsync(async () =>
            {
                await _store.AddNumberedAsync(batch, "CLB", (b, n) => b.BatchNumber = n, b => b.Id);
                batch.Content = format.Write(batch.BatchNumber, layout.Select(l => l.Left).ToList(), claims.Select(c => (IReadOnlyList<string>)layout.Select(l => Value(c, l.Right.TrimEnd('*'), profile.DateFormat)).ToList()).ToList(), profile);
                await _db.SaveChangesAsync();
            });
            await _store.AuditAsync("CREATE", "ClaimBatch", batch.Id, $"{batch.BatchNumber}, {claims.Count} claims, {batch.TotalAmount:0.00}");
            return batch.Id;
        }

        private async Task<ClaimBatch> BatchAsync(int id) => await _db.ClaimBatches.Include(b => b.Lines).ThenInclude(l => l.TpaClaim).FirstOrDefaultAsync(b => b.Id == id) ?? throw new ClinicalException("The file was not found.");

        /// <summary>What a person reports about the file: sent, received by the insurer, refused as a whole, or withdrawn before sending.</summary>
        public async Task MoveBatchAsync(int id, string? step, string? note)
        {
            var batch = await BatchAsync(id);
            var next = (batch.Status, step) switch
            {
                ("Created", "Sent" or "Withdrawn") => step!, ("Sent", "Acknowledged" or "Refused") => step!,
                _ => throw new ClinicalException($"A file that is {batch.Status.ToLowerInvariant()} cannot become {ClinicalStore.Cut(step, 20).ToLowerInvariant()}.")
            };
            if (next is "Refused" or "Withdrawn") batch.Note = ClinicalStore.Required(note, "Reason", 500);
            if (next == "Acknowledged") batch.InsurerReference = ClinicalStore.Required(note, "Number of the insurer", 150);
            await _store.InTransactionAsync(async () =>
            {
                foreach (var line in batch.Lines.Where(l => next == "Sent" ? l.TpaClaim.Status is "Pending" or "Rejected" : next == "Refused" && l.TpaClaim.Status is "Submitted" or "Under review"))
                    await _operations.MoveClaimAsync(line.TpaClaimId, next == "Sent" ? "Submitted" : "Rejected", null, next == "Sent" ? $"File {batch.BatchNumber}. {line.Correction}" : $"File {batch.BatchNumber} refused: {batch.Note}");
                batch.Status = next;
                if (next == "Sent") batch.SentAt = DateTime.Now; else if (next != "Withdrawn") batch.AnsweredAt = DateTime.Now;
                await _db.SaveChangesAsync();
            });
            await _store.AuditAsync(next.ToUpperInvariant(), "ClaimBatch", id, $"{batch.BatchNumber}. {note}");
        }

        // ── Answers ──────────────────────────────────────────────
        /// <summary>A CSV file with quotes, as a list of rows.</summary>
        public static List<string[]> ReadCsv(string text, char separator)
        {
            var (rows, row, cell, quoted) = (new List<string[]>(), new List<string>(), new StringBuilder(), false);
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (quoted) { if (c != '"') cell.Append(c); else if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; } else quoted = false; }
                else if (c == '"') quoted = true;
                else if (c == separator) { row.Add(cell.ToString().Trim()); cell.Clear(); }
                else if (c == '\n') { row.Add(cell.ToString().Trim()); cell.Clear(); if (row.Any(v => v.Length > 0)) rows.Add(row.ToArray()); row.Clear(); }
                else if (c is not '\r' and not '\uFEFF') cell.Append(c);
            }
            if (quoted) throw new ClinicalException("The file is not complete: a quotation mark is not closed.");
            row.Add(cell.ToString().Trim());
            if (row.Any(v => v.Length > 0)) rows.Add(row.ToArray());
            return rows;
        }

        public async Task<ClaimResponse> ImportAsync(int providerId, string fileName, string text)
        {
            var profile = await _db.ClaimProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.TpaProviderId == providerId) ?? throw new ClinicalException("Set up the file layout of this insurer first.");
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
            if (await _db.ClaimResponses.AnyAsync(r => r.TpaProviderId == providerId && r.ContentHash == hash)) throw new ClinicalException("This file was imported before.");
            var rows = ReadCsv(text, profile.Separator[0]);
            if (rows.Count < 2) throw new ClinicalException("The file has no lines.");
            if (rows.Count > 5000) throw new ClinicalException("The file has too many lines.");
            var columns = Pairs(profile.ResponseLayout, "Columns of the answer", AnswerFields).ToDictionary(l => l.Right, l => Array.FindIndex(rows[0], h => h.Equals(l.Left, StringComparison.OrdinalIgnoreCase)));
            if (columns["ClaimNumber"] < 0 || columns["Status"] < 0) throw new ClinicalException("The first line of the file does not have the column names that are set up for this insurer.");
            var words = Pairs(profile.StatusWords, "Words for a status", AnswerStatuses);
            var problems = new List<string>();
            var applied = 0;
            foreach (var row in rows.Skip(1))
            {
                string Cell(string field) => columns.GetValueOrDefault(field, -1) is >= 0 and var i && i < row.Length ? row[i] : "";
                var number = Cell("ClaimNumber");
                try
                {
                    var status = words.FirstOrDefault(w => w.Left.Equals(Cell("Status"), StringComparison.OrdinalIgnoreCase)).Right ?? throw new ClinicalException($"the status \"{ClinicalStore.Cut(Cell("Status"), 40)}\" is not set up");
                    var claim = number.Length == 0 ? null : await _db.TpaClaims.AsNoTracking().FirstOrDefaultAsync(c => c.ClaimNumber == number && c.TpaProviderId == providerId);
                    if (claim == null) throw new ClinicalException("no such claim for this insurer");
                    decimal? amount = null;
                    if (Cell("Amount").Length > 0) amount = decimal.TryParse(Cell("Amount"), NumberStyles.Number, CultureInfo.InvariantCulture, out var a) ? a : throw new ClinicalException("the amount cannot be read");
                    if (claim.Status == status && (status is not ("Approved" or "Settled") || amount == (status == "Approved" ? claim.ApprovedAmount : claim.SettledAmount))) { applied++; continue; }
                    var details = string.Join(". ", new[] { Cell("Reason"), Cell("Reference") is { Length: > 0 } reference ? "Reference " + reference : "", "Answer file " + fileName }.Where(t => t.Length > 0));
                    if (status == "Rejected" && Cell("Reason").Length == 0) details = "No reason given. " + details;
                    // Insurers often pay without an approval of its own.
                    if (status == "Settled" && claim.Status is "Submitted" or "Under review") await _operations.MoveClaimAsync(claim.Id, "Approved", amount, details);
                    await _operations.MoveClaimAsync(claim.Id, status, amount, details);
                    applied++;
                }
                catch (ClinicalException ex) { problems.Add($"{(number.Length == 0 ? "Line without a claim number" : ClinicalStore.Cut(number, 60))}: {ex.Message}"); }
            }
            var response = new ClaimResponse { TpaProviderId = providerId, FileName = ClinicalStore.Cut(fileName, 200), ContentHash = hash, Lines = rows.Count - 1, Applied = applied, Problems = string.Join("\n", problems), ImportedBy = _store.User.Name };
            _db.ClaimResponses.Add(response);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("IMPORT", "ClaimResponse", response.Id, $"{response.FileName}: {applied} of {response.Lines} lines");
            return response;
        }

        // ── Money ────────────────────────────────────────────────
        public static string PaymentNumber(TpaClaim claim) => "CLAIM-" + claim.ClaimNumber;

        /// <summary>Puts the money of a settled claim on the bill, once.</summary>
        public async Task RecordOnBillAsync(int claimId)
        {
            var claim = await _db.TpaClaims.AsNoTracking().Include(c => c.Bill).FirstOrDefaultAsync(c => c.Id == claimId) ?? throw new ClinicalException("The claim was not found.");
            if (claim.Status != "Settled" || claim.SettledAmount is not > 0) throw new ClinicalException("Only a settled claim can be put on the bill.");
            if (claim.Bill == null) throw new ClinicalException("No bill is linked to this claim.");
            var number = PaymentNumber(claim);
            if (await _db.Payments.IgnoreQueryFilters().AnyAsync(p => p.TransactionId == number)) throw new ClinicalException("This settlement is on the bill already.");
            if (claim.SettledAmount > claim.Bill.PendingAmount) throw new ClinicalException($"The bill has only {claim.Bill.PendingAmount:N2} open. Check whether the payment was recorded by hand.");
            if (!await _billing.ProcessPaymentAsync(new Payment { BillId = claim.Bill.Id, Amount = claim.SettledAmount.Value, PaymentMethod = "Insurance", TransactionId = number, PaymentGateway = "", Status = "Completed", Notes = $"Settlement of claim {claim.ClaimNumber}", ProcessedBy = _store.User.Name })) throw new ClinicalException("The payment could not be recorded.");
            await _store.AuditAsync("BOOK", "TpaClaim", claimId, $"{number}, {claim.SettledAmount:0.00}");
        }

        /// <summary>Claims with open questions about money.</summary>
        public async Task<List<(TpaClaim Claim, string Question)>> OpenQuestionsAsync()
        {
            var limit = DateTime.Today.AddDays(-30);
            var claims = await _db.TpaClaims.AsNoTracking().Include(c => c.TpaProvider).Include(c => c.Patient).Where(c => c.Status == "Settled" || c.Status == "Submitted" || c.Status == "Under review" || c.Status == "Approved").OrderBy(c => c.ClaimDate).Take(2000).ToListAsync();
            var booked = (await _db.Payments.AsNoTracking().Where(p => p.TransactionId.StartsWith("CLAIM-")).Select(p => p.TransactionId).ToListAsync()).ToHashSet();
            var result = new List<(TpaClaim, string)>();
            foreach (var c in claims)
            {
                if (c.Status == "Settled" && c.BillId != null && !booked.Contains(PaymentNumber(c))) result.Add((c, "Settled, not on the bill"));
                if (c.Status == "Settled" && c.SettledAmount < c.ApprovedAmount) result.Add((c, $"Paid {c.ApprovedAmount - c.SettledAmount:N2} less than approved"));
                if (c.Status is not "Settled" && c.ClaimDate < limit) result.Add((c, $"{c.Status} for {(DateTime.Today - c.ClaimDate.Date).Days} days"));
            }
            return result;
        }
    }
}
