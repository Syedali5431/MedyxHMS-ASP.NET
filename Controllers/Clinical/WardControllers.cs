using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Implementations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: Pages of the emergency department, ward nursing, staff roster, procurement and specialist services.
namespace MedyxHMS.Controllers
{
    [Authorize(Roles = ClinicalRoles.Emergency)]
    [MedyxHMS.Extensions.OneAtATime(MedyxHMS.Extensions.OneAtATimeAttribute.Beds)]
    public class EmergencyController : ClinicalController
    {
        private readonly EmergencyService _emergency;
        private readonly ChartService _chart;
        private readonly TriageScaleService _scale;
        public EmergencyController(EmergencyService emergency, ChartService chart, TriageScaleService scale)
        {
            _emergency = emergency;
            _scale = scale;
            _chart = chart;
        }

        private Task<List<EmergencyVisit>> OpenVisitsAsync() => Db.EmergencyVisits.AsNoTracking().Include(v => v.Patient).Include(v => v.TriageCategory).Include(v => v.Doctor).Include(v => v.Bed)
            .Where(v => v.DispositionAt == null).OrderBy(v => v.TriageCategory == null ? 0 : v.TriageCategory.Level).ThenBy(v => v.ArrivedAt).ToListAsync();

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewBag.ClosedToday = await Db.EmergencyVisits.CountAsync(v => v.DispositionAt >= DateTime.Today);
            return View(await OpenVisitsAsync());
        }

        /// <summary>The board without the page around it; the dashboard loads it again every 20 seconds.</summary>
        [HttpGet]
        public async Task<IActionResult> Board() => PartialView("_Board", await OpenVisitsAsync());

        [HttpGet]
        public IActionResult Register(int? patientId)
        {
            ViewBag.PatientId = patientId;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(int patientId, string? arrivalMode, string? complaint, string? accompaniedBy)
        {
            var visit = await _emergency.RegisterAsync(patientId, arrivalMode, complaint, accompaniedBy);
            TempData["SuccessMessage"] = $"Emergency visit {visit.VisitNumber} registered. Next step: triage.";
            return RedirectToAction(nameof(Details), new { id = visit.Id });
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var visit = await Db.EmergencyVisits.AsNoTracking().Include(v => v.Patient).Include(v => v.TriageCategory).Include(v => v.Doctor).Include(v => v.Bed).ThenInclude(b => b!.Ward).FirstOrDefaultAsync(v => v.Id == id);
            if (visit == null) return NotFound();
            await _chart.RequireAccessAsync(visit.PatientId);
            ViewBag.Categories = await Db.TriageCategories.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.Level).ToListAsync();
            ViewBag.Doctors = await DoctorsAsync();
            ViewBag.Beds = await FreeBedsAsync();
            // Reception registers and tracks visits; clinical content is for clinical staff.
            var clinical = ClinicalRoles.ChartReaders.Split(',').Any(User.IsInRole);
            ViewBag.Clinical = clinical;
            ViewBag.Vitals = clinical ? await Db.VitalSigns.AsNoTracking().Where(v => v.PatientId == visit.PatientId && v.EncounterType == EncounterTypes.Emergency && v.EncounterId == id).OrderByDescending(v => v.RecordedAt).ToListAsync() : new List<VitalSign>();
            ViewBag.Notes = clinical ? await Db.ClinicalNotes.AsNoTracking().Where(n => n.PatientId == visit.PatientId && n.EncounterType == EncounterTypes.Emergency && n.EncounterId == id && n.IsCurrent).OrderByDescending(n => n.WrittenAt).ToListAsync() : new List<ClinicalNote>();
            ViewBag.Orders = clinical ? await Db.ClinicalOrders.AsNoTracking().Where(o => o.EncounterType == EncounterTypes.Emergency && o.EncounterId == id).OrderByDescending(o => o.OrderedAt).ToListAsync() : new List<ClinicalOrder>();
            ViewBag.Earlier = await Db.EmergencyVisits.AsNoTracking().Where(v => v.PatientId == visit.PatientId && v.Id != id).OrderByDescending(v => v.ArrivedAt).Take(10).ToListAsync();
            return View(visit);
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> Triage(int id, int categoryId, string? notes) => Do(() => _emergency.TriageAsync(id, categoryId, notes), "Triage saved.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> StartTreatment(int id, int doctorId) => Do(() => _emergency.StartTreatmentAsync(id, doctorId), "Treatment started.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> Observe(int id, bool observe) => Do(() => _emergency.SetObservationAsync(id, observe), "Status updated.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> AssignBed(int id, int bedId) => Do(() => _emergency.AssignBedAsync(id, bedId), "Bed assigned.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> Discharge(int id, string? diagnosis, string? notes) => Do(() => _emergency.DischargeAsync(id, diagnosis, notes), "Patient discharged from the emergency department.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> Transfer(int id, string? diagnosis, string? destination, string? notes) => Do(() => _emergency.TransferAsync(id, diagnosis, destination, notes), "Patient transferred.");

        [HttpPost]
        public Task<IActionResult> Left(int id, string? notes) => Do(() => _emergency.LeftAsync(id, notes), "Recorded as left before treatment.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public async Task<IActionResult> Admit(int id, int doctorId, int bedId, string? diagnosis, string? notes)
        {
            var admissionId = await _emergency.AdmitAsync(id, doctorId, bedId, diagnosis, notes);
            TempData["SuccessMessage"] = "Patient admitted to the ward.";
            return RedirectToAction("Patient", "Nursing", new { id = admissionId });
        }

        [HttpGet, Authorize(Roles = AppRoles.Managers + "," + ClinicalRoles.Doctor)]
        public async Task<IActionResult> Categories() => View(await Db.TriageScaleVersions.AsNoTracking().OrderBy(v => v.VersionNumber).ToListAsync());

        [HttpPost, Authorize(Roles = AppRoles.Managers + "," + ClinicalRoles.Doctor)]
        public Task<IActionResult> ProposeScale(List<TriageLevel> levels, string? source, string? reason) => Do(() => _scale.ProposeAsync(levels, source, reason), "The draft was saved. A second doctor must approve it.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> ApproveScale(int id, string? authority, DateTime? reviewOn, string? note) => Do(() => _scale.ApproveAsync(id, authority, reviewOn, note), "The triage scale is approved and in use.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> RejectScale(int id, string? note) => Do(() => _scale.RejectAsync(id, note), "The draft was rejected.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Doctor)]
        public Task<IActionResult> RollBackScale(int id, string? reason) => Do(() => _scale.RollBackAsync(id, reason), "The earlier triage scale is in use again.");

        [HttpGet, Authorize(Roles = ClinicalRoles.Ward)]
        public async Task<IActionResult> Report(DateTime? from, DateTime? to)
        {
            // Without dates the report shows every visit.
            var start = (from ?? DateRange.First).Date;
            var end = (to ?? DateRange.Last).Date;
            ViewBag.From = from;
            ViewBag.To = to;
            return View(await Db.EmergencyVisits.AsNoTracking().Include(v => v.Patient).Include(v => v.TriageCategory).Where(v => v.ArrivedAt >= start && v.ArrivedAt < end.AddDays(1)).OrderByDescending(v => v.ArrivedAt).ToListAsync());
        }
    }

    [Authorize(Roles = ClinicalRoles.Ward)]
    public class NursingController : ClinicalController
    {
        private readonly NursingService _nursing;
        private readonly ChartService _chart;
        private readonly EarlyWarningService _warning;
        public NursingController(NursingService nursing, ChartService chart, EarlyWarningService warning)
        {
            _warning = warning;
            _nursing = nursing;
            _chart = chart;
        }

        [HttpGet]
        public async Task<IActionResult> Index(bool mine = false, int? wardId = null)
        {
            ViewBag.Shift = await _nursing.CurrentShiftAsync();
            ViewBag.Wards = await Db.Wards.AsNoTracking().Where(w => w.IsActive).OrderBy(w => w.Name).ToListAsync();
            ViewBag.Mine = mine;
            ViewBag.WardId = wardId;
            ViewBag.Nurses = await _nursing.NursesAsync();
            ViewBag.Shifts = await Db.RosterShifts.AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.StartTime).ToListAsync();
            var list = await _nursing.WorklistAsync(mine, wardId);
            ViewBag.Scores = await _warning.LatestAsync(list.Select(w => w.Admission.PatientId).ToHashSet());
            return View(list);
        }

        [HttpGet]
        public async Task<IActionResult> Patient(int id)
        {
            var admission = await Db.IPDAdmissions.AsNoTracking().Include(a => a.Patient).Include(a => a.Doctor).Include(a => a.Bed).ThenInclude(b => b.Ward).FirstOrDefaultAsync(a => a.Id == id);
            if (admission == null) return NotFound();
            await _chart.RequireAccessAsync(admission.PatientId);
            ViewBag.Tasks = await Db.CareTasks.AsNoTracking().Where(t => t.EncounterType == EncounterTypes.Ipd && t.EncounterId == id).OrderBy(t => t.Status == CareTask.Pending ? 0 : 1).ThenBy(t => t.DueAt).Take(60).ToListAsync();
            ViewBag.Plans = await Db.NursingCarePlans.AsNoTracking().Where(p => p.IPDAdmissionId == id).OrderBy(p => p.Status == "Active" ? 0 : 1).ThenByDescending(p => p.CreatedDate).ToListAsync();
            ViewBag.Fluids = await Db.FluidRecords.AsNoTracking().Where(f => f.IPDAdmissionId == id).OrderByDescending(f => f.RecordedAt).Take(100).ToListAsync();
            ViewBag.Handovers = await Db.ShiftHandovers.AsNoTracking().Where(h => h.IPDAdmissionId == id).OrderByDescending(h => h.CreatedAt).Take(30).ToListAsync();
            ViewBag.Vitals = await Db.VitalSigns.AsNoTracking().Where(v => v.PatientId == admission.PatientId && v.RecordedAt >= admission.AdmissionDate.AddDays(-1)).OrderByDescending(v => v.RecordedAt).Take(40).ToListAsync();
            ViewBag.Notes = await Db.ClinicalNotes.AsNoTracking().Where(n => n.PatientId == admission.PatientId && n.EncounterType == EncounterTypes.Ipd && n.EncounterId == id && n.IsCurrent).OrderByDescending(n => n.WrittenAt).Take(30).ToListAsync();
            ViewBag.Forms = await Db.ClinicalFormEntries.AsNoTracking().Where(f => f.PatientId == admission.PatientId && f.EncounterType == EncounterTypes.Ipd && f.EncounterId == id && f.IsCurrent).OrderByDescending(f => f.WrittenAt).ToListAsync();
            return View(admission);
        }

        [HttpPost]
        public Task<IActionResult> Assign(int admissionId, string? nurseUserId, DateTime shiftDate, string? shiftName) => Do(() => _nursing.AssignNurseAsync(admissionId, nurseUserId, shiftDate, shiftName), "Nurse assigned.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> AddTask(int admissionId, string? title, DateTime dueAt, string? priority) => Do(() => _nursing.AddTaskAsync(admissionId, title, dueAt, priority), "Task added.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> FinishTask(int id, bool done, string? outcome) => Do(() => _nursing.FinishTaskAsync(id, done, outcome), done ? "Task done." : "Task cancelled.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> AddPlan(int admissionId, string? problem, string? goal, string? interventions, DateTime? review) => Do(() => _nursing.AddPlanAsync(admissionId, problem, goal, interventions, review), "Care plan added.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> EvaluatePlan(int id, string? status, string? evaluation, DateTime? review) => Do(() => _nursing.EvaluatePlanAsync(id, status, evaluation, review), "Evaluation saved.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> AddFluid(int admissionId, string? direction, string? fluidType, int volumeMl, DateTime recordedAt, string? notes) => Do(() => _nursing.AddFluidAsync(admissionId, direction, fluidType, volumeMl, recordedAt, notes), "Fluid record saved.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> StrikeFluid(int id) => Do(() => _nursing.StrikeOutFluidAsync(id), "Entry struck out.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> AddHandover(ShiftHandover handover) => Do(() => _nursing.AddHandoverAsync(handover), "Handover written. The nurse taking over must accept it.");

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> AcceptHandover(int id) => Do(() => _nursing.AcceptHandoverAsync(id), "Handover accepted.");
    }

    [Authorize(Roles = AppRoles.Staff)]
    public class RosterController : ClinicalController
    {
        private readonly RosterService _roster;
        public RosterController(RosterService roster) => _roster = roster;

        [HttpGet]
        public async Task<IActionResult> Index(DateTime? week, string? department)
        {
            var day = (week ?? DateTime.Today).Date;
            var monday = day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
            var query = Db.RosterEntries.AsNoTracking().Include(e => e.RosterShift).Where(e => e.ShiftDate >= monday && e.ShiftDate < monday.AddDays(7));
            ViewBag.Departments = await Db.RosterEntries.Select(e => e.Department).Where(d => d != "").Distinct().OrderBy(d => d).ToListAsync();
            if (!string.IsNullOrEmpty(department)) query = query.Where(e => e.Department == department);
            ViewBag.Monday = monday;
            ViewBag.Department = department;
            ViewBag.Shifts = await Db.RosterShifts.AsNoTracking().OrderBy(s => s.StartTime).ToListAsync();
            ViewBag.Staff = Me.IsManager ? await Db.Staff.AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.FirstName).ToListAsync() : new List<Staff>();
            return View(await query.OrderBy(e => e.StaffName).ToListAsync());
        }

        [HttpGet]
        public async Task<IActionResult> Mine()
        {
            var id = Me.Id;
            return View(await Db.RosterEntries.IgnoreQueryFilters().AsNoTracking().Include(e => e.RosterShift).Where(e => e.StaffId == id && e.ShiftDate >= DateTime.Today.AddDays(-7)).OrderBy(e => e.ShiftDate).Take(90).ToListAsync());
        }

        [HttpPost, Authorize(Roles = AppRoles.Managers)]
        public async Task<IActionResult> Plan(string? staffId, int shiftId, DateTime from, DateTime to, string? department)
        {
            var (added, skipped) = await _roster.PlanAsync(staffId, shiftId, from, to, department);
            if (added > 0) TempData["SuccessMessage"] = $"{added} shift(s) planned.";
            if (skipped.Count > 0) TempData["WarningMessage"] = "Not planned – " + string.Join("; ", skipped.Take(10)) + (skipped.Count > 10 ? $" and {skipped.Count - 10} more" : "") + ".";
            return Back();
        }

        [HttpPost, Authorize(Roles = AppRoles.Managers)]
        public Task<IActionResult> Remove(int id) => Do(() => _roster.RemoveAsync(id), "Shift removed.");

        [HttpPost, Authorize(Roles = AppRoles.Managers)]
        public Task<IActionResult> SaveShift(int id, string? name, TimeSpan startTime, TimeSpan endTime, bool isActive) => Do(() => _roster.SaveShiftAsync(id, name, startTime, endTime, isActive), "Shift saved.");
    }

    [Authorize(Roles = AppRoles.Staff)]
    [MedyxHMS.Extensions.OneAtATime(MedyxHMS.Extensions.OneAtATimeAttribute.Stock)]
    public class ProcurementController : ClinicalController
    {
        private const string Buyers = "SuperAdmin,Admin,Accountant";
        private readonly SupplyService _supply;
        public ProcurementController(SupplyService supply) => _supply = supply;

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var buyer = Me.IsManager || User.IsInRole("Accountant");
            var id = Me.Id;
            ViewBag.Buyer = buyer;
            ViewBag.Items = await Db.InventoryItems.AsNoTracking().Where(i => i.IsActive).OrderBy(i => i.Name).ToListAsync();
            ViewBag.Orders = buyer ? await Db.PurchaseOrders.AsNoTracking().Include(o => o.Vendor).Include(o => o.PurchaseBill).OrderByDescending(o => o.CreatedAt).Take(100).ToListAsync() : new List<PurchaseOrder>();
            return View(await Db.PurchaseRequests.AsNoTracking().Include(r => r.Items).Where(r => buyer || r.RequestedByUserId == id).OrderBy(r => r.Status == "Submitted" ? 0 : r.Status == "Approved" ? 1 : 2).ThenByDescending(r => r.CreatedAt).Take(200).ToListAsync());
        }

        [HttpPost]
        public Task<IActionResult> RequestItems(string? department, DateTime neededBy, string? reason, List<OrderLineInput> items) => Do(() => _supply.RequestAsync(department, neededBy, reason, items), "Purchase request sent for approval.");

        [HttpPost, Authorize(Roles = Buyers)]
        public Task<IActionResult> Decide(int id, bool approve, string? note) => Do(() => _supply.DecideAsync(id, approve, note), approve ? "Request approved." : "Request rejected.");

        [HttpGet, Authorize(Roles = Buyers)]
        public async Task<IActionResult> Order(int? requestId)
        {
            ViewBag.Vendors = await Db.Vendors.AsNoTracking().Where(v => v.IsActive).OrderBy(v => v.Name).ToListAsync();
            ViewBag.Items = await Db.InventoryItems.AsNoTracking().Where(i => i.IsActive).OrderBy(i => i.Name).ToListAsync();
            return View(requestId == null ? null : await Db.PurchaseRequests.AsNoTracking().Include(r => r.Items).ThenInclude(i => i.InventoryItem).FirstOrDefaultAsync(r => r.Id == requestId && r.Status == "Approved"));
        }

        [HttpPost, Authorize(Roles = Buyers)]
        public async Task<IActionResult> Order(int vendorId, int? requestId, DateTime expected, string? notes, List<OrderLineInput> items)
        {
            var id = await _supply.OrderAsync(vendorId, requestId, expected, notes, items);
            TempData["SuccessMessage"] = "Purchase order created.";
            return RedirectToAction(nameof(OrderDetails), new { id });
        }

        [HttpGet, Authorize(Roles = Buyers)]
        public async Task<IActionResult> OrderDetails(int id)
        {
            var order = await Db.PurchaseOrders.AsNoTracking().Include(o => o.Vendor).Include(o => o.Items).Include(o => o.PurchaseRequest).Include(o => o.PurchaseBill).Include(o => o.Hospital).FirstOrDefaultAsync(o => o.Id == id);
            return order == null ? NotFound() : View(order);
        }

        [HttpPost, Authorize(Roles = Buyers)]
        public async Task<IActionResult> Bill(int id, string? invoiceNumber)
        {
            var billId = await _supply.CreateBillAsync(id, invoiceNumber);
            TempData["SuccessMessage"] = "A draft purchase bill was created. Check it, then submit it for approval.";
            return RedirectToAction("Details", "PurchaseBills", new { id = billId });
        }

        [HttpPost, Authorize(Roles = Buyers)]
        public Task<IActionResult> CancelOrder(int id, string? reason) => Do(() => _supply.CancelOrderAsync(id, reason), "Purchase order cancelled.");

        [HttpGet, Authorize(Roles = Buyers)]
        public async Task<IActionResult> Transfers()
        {
            ViewBag.Items = await Db.InventoryItems.AsNoTracking().Include(i => i.Hospital).Where(i => i.IsActive && i.CurrentStock > 0).OrderBy(i => i.Name).ToListAsync();
            ViewBag.Hospitals = await Db.Hospitals.AsNoTracking().Where(h => h.IsActive).OrderBy(h => h.Name).ToListAsync();
            return View(await Db.StockTransfers.AsNoTracking().OrderByDescending(t => t.CreatedAt).Take(200).ToListAsync());
        }

        [HttpPost, Authorize(Roles = Buyers)]
        public Task<IActionResult> Transfer(int fromItemId, int toHospitalId, decimal quantity, string? reason) => Do(() => _supply.TransferAsync(fromItemId, toHospitalId, quantity, reason), "Stock transferred.");

        /// <summary>Medicines and received batches that expire soon.</summary>
        [HttpGet]
        public async Task<IActionResult> Expiry(int days = 90)
        {
            days = Math.Clamp(days, 1, 730);
            var until = DateTime.Today.AddDays(days);
            ViewBag.Days = days;
            ViewBag.Batches = await Db.PurchaseBillItems.AsNoTracking().Include(i => i.PurchaseBill).ThenInclude(b => b.Vendor).Include(i => i.InventoryItem).Where(i => i.ExpiryDate != null && i.ExpiryDate <= until && i.PurchaseBill.Status == "Received").OrderBy(i => i.ExpiryDate).Take(300).ToListAsync();
            return View(await Db.Medicines.AsNoTracking().Where(m => m.IsActive && m.StockQuantity > 0 && m.ExpiryDate <= until).OrderBy(m => m.ExpiryDate).Take(300).ToListAsync());
        }
    }

    [Authorize(Roles = ClinicalRoles.Ward + ",Staff")]
    public class SpecialtyController : ClinicalController
    {
        private readonly OperationsService _operations;
        private readonly ChartService _chart;
        public SpecialtyController(OperationsService operations, ChartService chart)
        {
            _operations = operations;
            _chart = chart;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? service)
        {
            ViewBag.Counts = await Db.SpecialtyCases.Where(c => c.Status == "Active").GroupBy(c => c.Specialty).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
            var definition = SpecialtyCatalog.Find(service);
            ViewBag.Service = definition;
            ViewBag.Doctors = await DoctorsAsync();
            return View(definition == null ? new List<SpecialtyCase>() : await Db.SpecialtyCases.AsNoTracking().Include(c => c.Patient).Include(c => c.Doctor).Where(c => c.Specialty == definition.Key).OrderBy(c => c.Status).ThenBy(c => c.NextReviewOn ?? DateTime.MaxValue).Take(300).ToListAsync());
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public async Task<IActionResult> Open(string? specialty, int patientId, int? doctorId, string? reason, DateTime? nextReview)
        {
            var id = await _operations.OpenCaseAsync(specialty, patientId, doctorId, reason, nextReview);
            TempData["SuccessMessage"] = "Case opened.";
            return RedirectToAction(nameof(Case), new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Case(int id)
        {
            var item = await Db.SpecialtyCases.AsNoTracking().Include(c => c.Patient).Include(c => c.Doctor).FirstOrDefaultAsync(c => c.Id == id);
            if (item == null) return NotFound();
            await _chart.RequireAccessAsync(item.PatientId);
            ViewBag.Forms = await Db.ClinicalFormEntries.AsNoTracking().Where(f => f.EncounterType == EncounterTypes.Specialty && f.EncounterId == id && f.IsCurrent).OrderByDescending(f => f.WrittenAt).ToListAsync();
            ViewBag.Notes = await Db.ClinicalNotes.AsNoTracking().Where(n => n.EncounterType == EncounterTypes.Specialty && n.EncounterId == id && n.IsCurrent).OrderByDescending(n => n.WrittenAt).ToListAsync();
            ViewBag.Orders = await Db.ClinicalOrders.AsNoTracking().Where(o => o.EncounterType == EncounterTypes.Specialty && o.EncounterId == id).OrderByDescending(o => o.OrderedAt).ToListAsync();
            ViewBag.Bills = await Db.Bills.AsNoTracking().Where(b => b.PatientId == item.PatientId && b.Notes == "Specialist case " + item.CaseNumber).OrderByDescending(b => b.BillDate).ToListAsync();
            ViewBag.Appointments = await Db.Appointments.AsNoTracking().Include(a => a.Doctor).Where(a => a.PatientId == item.PatientId && a.AppointmentDate >= DateTime.Today).OrderBy(a => a.AppointmentDate).Take(10).ToListAsync();
            return View(item);
        }

        [HttpPost, Authorize(Roles = ClinicalRoles.Clinicians)]
        public Task<IActionResult> Update(int id, DateTime? nextReview, bool close, string? summary) => Do(() => _operations.UpdateCaseAsync(id, nextReview, close, summary), close ? "Case closed." : "Next review saved.");

        [HttpPost]
        public Task<IActionResult> Charge(int id, string? description, decimal amount) => Do(() => _operations.ChargeCaseAsync(id, description, amount), "Charge added to the patient's bills.");
    }
}
