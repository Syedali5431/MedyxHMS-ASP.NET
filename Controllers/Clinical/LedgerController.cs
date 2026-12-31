using ClosedXML.Excel;
using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

// Purpose: Pages of the ledger. The rules live in LedgerService. Postings wait for each other, so that every number is given once.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = LedgerService.Users)]
    [OneAtATime(OneAtATimeAttribute.Ledger)]
    public class LedgerController : ClinicalController
    {
        private readonly LedgerService _ledger;
        public LedgerController(LedgerService ledger) => _ledger = ledger;

        // Without a hospital or without books every page leads to the first one, which says what to do.
        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var action = context.RouteData.Values["action"]?.ToString();
            if (HttpMethods.IsGet(Request.Method) && !string.Equals(action, nameof(Index), StringComparison.OrdinalIgnoreCase) && (_ledger.HospitalId == null || await _ledger.BookAsync() == null))
            {
                context.Result = RedirectToAction(nameof(Index));
                return;
            }
            await base.OnActionExecutionAsync(context, next);
        }

        private Task<List<LedgerAccount>> AccountsAsync() { var id = _ledger.HospitalId; return Db.LedgerAccounts.AsNoTracking().Where(a => a.HospitalId == id).OrderBy(a => a.Code).ToListAsync(); }

        [HttpGet]
        public async Task<IActionResult> Index(DateTime? from, DateTime? until)
        {
            if (_ledger.HospitalId == null) return View("Start", false);
            if (await _ledger.BookAsync() == null) return View("Start", true);
            if (from?.Date > (until ?? DateTime.Today).Date) { ViewBag.Problem = "The first day is after the last day."; from = null; }
            return View(await _ledger.OverviewAsync(from, until));
        }

        [HttpPost]
        public Task<IActionResult> Open(DateTime? startsOn) => Do(() => _ledger.OpenAsync(startsOn), "The books are open. Post the bills and payments now.", "/Ledger");

        [HttpPost]
        public async Task<IActionResult> Collect()
        {
            var (posted, left) = await _ledger.CollectAsync();
            TempData["SuccessMessage"] = posted == 0 ? "Everything is already posted." : $"{posted} {(posted == 1 ? "document" : "documents")} posted." + (left > 0 ? $" {left} are left: press the button again." : "");
            return LocalRedirect("/Ledger");
        }

        [HttpPost]
        public Task<IActionResult> Close(DateTime? until) => Do(() => _ledger.CloseAsync(until), "The days are closed. Nothing more is posted on them.", "/Ledger");

        [HttpPost, Authorize(Roles = "SuperAdmin,Admin")]
        public Task<IActionResult> Reopen(DateTime? until, string? reason) => Do(() => _ledger.ReopenAsync(until, reason), "The days are open again.", "/Ledger");

        [HttpGet]
        public async Task<IActionResult> Account(int id, DateTime? from, DateTime? until) => View(await _ledger.StatementAsync(id, from, until));

        [HttpGet]
        public async Task<IActionResult> Entries(string? source, DateTime? from, DateTime? until, int page = 1)
        {
            var hospital = _ledger.HospitalId;
            var query = Db.LedgerEntries.AsNoTracking().Include(e => e.Lines).ThenInclude(l => l.LedgerAccount).Where(e => e.HospitalId == hospital);
            if (!string.IsNullOrWhiteSpace(source)) query = query.Where(e => e.Source == source);
            if (from is { } f) query = query.Where(e => e.EntryDate >= f.Date);
            if (until is { } u) query = query.Where(e => e.EntryDate <= u.Date);
            const int size = 50;
            var (rows, info) = await query.OrderByDescending(e => e.Number).AsSplitQuery().PageAsync(page, size);
            ViewBag.Info = info;
            ViewBag.Source = source;
            ViewBag.From = from;
            ViewBag.Until = until;
            return View(rows);
        }

        [HttpGet]
        public async Task<IActionResult> Entry(int id)
        {
            var hospital = _ledger.HospitalId;
            var entry = await Db.LedgerEntries.AsNoTracking().Include(e => e.Lines).ThenInclude(l => l.LedgerAccount).FirstOrDefaultAsync(e => e.Id == id && e.HospitalId == hospital);
            if (entry == null) return NotFound();
            ViewBag.ReversedBy = await Db.LedgerEntries.AsNoTracking().FirstOrDefaultAsync(e => e.HospitalId == hospital && e.Source == LedgerEntry.Reversal && e.SourceId == id);
            return View(entry);
        }

        private async Task<IActionResult> FormAsync(DateTime? on, string? text, List<LedgerLineInput>? lines, string? problem = null)
        {
            ViewBag.On = on ?? DateTime.Today;
            ViewBag.Text = text;
            ViewBag.Lines = lines ?? new List<LedgerLineInput>();
            ViewBag.Problem = problem;
            return View("Create", (await AccountsAsync()).Where(a => a.IsActive).ToList());
        }

        [HttpGet]
        public Task<IActionResult> Create() => FormAsync(null, null, null);

        [HttpPost]
        public async Task<IActionResult> Create(DateTime? on, string? text, List<LedgerLineInput> lines)
        {
            if (!ModelState.IsValid) return await FormAsync(on, text, lines, "One of the amounts is not a number or the day is not valid.");
            string number;
            try { number = await _ledger.PostAsync(on, text, lines); }
            catch (ClinicalException problem) { return await FormAsync(on, text, lines, problem.Message); }
            TempData["SuccessMessage"] = $"Posted as {number}.";
            return LocalRedirect("/Ledger/Entries");
        }

        [HttpPost]
        public async Task<IActionResult> Reverse(int id, string? reason)
        {
            var number = await _ledger.ReverseAsync(id, reason);
            TempData["SuccessMessage"] = $"Reversed with {number}.";
            return LocalRedirect($"/Ledger/Entry/{id}");
        }

        [HttpGet]
        public async Task<IActionResult> Accounts() => View(await AccountsAsync());

        [HttpPost]
        public Task<IActionResult> SaveAccount(int? id, string? code, string? name, string? kind, bool active) => Do(() => _ledger.SaveAccountAsync(id, code, name, kind, active), "Account saved.", "/Ledger/Accounts");

        [HttpGet]
        public async Task<IActionResult> Export(DateTime? from, DateTime? until)
        {
            var view = await _ledger.OverviewAsync(from, until);
            using var book = new XLWorkbook();
            var sheet = book.AddWorksheet("Balance");
            sheet.Cell(1, 1).Value = $"Balance {view.From:yyyy-MM-dd} to {view.Until:yyyy-MM-dd}";
            var heads = new[] { "Account", "Name", "Kind", "Before (debit less credit)", "Debit", "Credit", "At the end (debit less credit)" };
            for (var i = 0; i < heads.Length; i++) sheet.Cell(3, i + 1).Value = heads[i];
            var line = 4;
            foreach (var a in view.Accounts)
            {
                sheet.Cell(line, 1).Value = a.Account.Code; sheet.Cell(line, 2).Value = a.Account.Name.KeepApostrophe(); sheet.Cell(line, 3).Value = a.Account.Kind;
                sheet.Cell(line, 4).Value = a.Before; sheet.Cell(line, 5).Value = a.Debit; sheet.Cell(line, 6).Value = a.Credit; sheet.Cell(line, 7).Value = a.After;
                line++;
            }
            sheet.Cell(line, 2).Value = "Sum";
            for (var column = 4; column <= 7; column++) sheet.Cell(line, column).Value = view.Accounts.Sum(a => column switch { 4 => a.Before, 5 => a.Debit, 6 => a.Credit, _ => a.After });
            sheet.Range(4, 4, line, 7).Style.NumberFormat.Format = "#,##0.00";
            sheet.Row(1).Style.Font.Bold = sheet.Row(3).Style.Font.Bold = sheet.Row(line).Style.Font.Bold = true;

            var hospital = _ledger.HospitalId;
            var rows = await Db.LedgerLines.AsNoTracking().Where(l => l.LedgerEntry.HospitalId == hospital && l.LedgerEntry.EntryDate >= view.From && l.LedgerEntry.EntryDate <= view.Until).OrderBy(l => l.LedgerEntry.Number).ThenBy(l => l.Id)
                .Select(l => new { l.LedgerEntry.Number, l.LedgerEntry.EntryDate, l.LedgerEntry.Text, l.LedgerEntry.Source, l.LedgerAccount.Code, l.LedgerAccount.Name, l.Debit, l.Credit }).Take(100_001).ToListAsync();
            if (rows.Count > 100_000) throw new ClinicalException("There are more than 100000 lines in these days. Choose fewer days.");
            var detail = book.AddWorksheet("Postings");
            heads = new[] { "Number", "Day", "Text", "From", "Account", "Name", "Debit", "Credit" };
            for (var i = 0; i < heads.Length; i++) detail.Cell(1, i + 1).Value = heads[i];
            detail.Row(1).Style.Font.Bold = true;
            detail.Cell(2, 1).InsertData(rows.Select(r => new object[] { $"J-{r.Number:D6}", r.EntryDate, r.Text.KeepApostrophe()!, r.Source, r.Code, r.Name.KeepApostrophe()!, r.Debit, r.Credit }));
            detail.Column(2).Style.DateFormat.Format = "yyyy-mm-dd";
            detail.Columns(7, 8).Style.NumberFormat.Format = "#,##0.00";
            sheet.Columns().AdjustToContents(3, 60);
            detail.Columns().AdjustToContents(1, 60);
            using var stream = new MemoryStream();
            book.SaveAs(stream);
            await HttpContext.RequestServices.GetRequiredService<ClinicalStore>().AuditAsync("EXPORT", "Ledger", view.Book.Id, $"{view.From:yyyy-MM-dd} to {view.Until:yyyy-MM-dd}, {rows.Count} lines");
            return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"ledger-{view.From:yyyyMMdd}-{view.Until:yyyyMMdd}.xlsx");
        }
    }
}
