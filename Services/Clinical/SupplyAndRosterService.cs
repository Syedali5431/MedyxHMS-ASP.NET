using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Purchase requests and orders, stock transfers between hospitals, and the staff roster.
namespace MedyxHMS.Services.Clinical
{
    public sealed class OrderLineInput
    {
        public int? InventoryItemId { get; set; }
        public string? Description { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitCost { get; set; }
    }

    public class SupplyService
    {
        private readonly ClinicalStore _store;
        private readonly Data.ApplicationDbContext _db;
        private ClinicalUser User => _store.User;

        public SupplyService(ClinicalStore store)
        {
            _store = store;
            _db = store.Db;
        }

        private void RequireManager()
        {
            if (!User.IsManager && !User.IsInRole("Accountant")) throw new ClinicalException("Only an administrator or accountant can do this.");
        }

        private async Task<List<(int? ItemId, string Description, decimal Quantity, decimal UnitCost)>> ReadLinesAsync(IEnumerable<OrderLineInput>? input)
        {
            var lines = new List<(int?, string, decimal, decimal)>();
            foreach (var line in input ?? Enumerable.Empty<OrderLineInput>())
            {
                if (line.InventoryItemId == null && string.IsNullOrWhiteSpace(line.Description)) continue;
                var description = line.Description?.Trim() ?? "";
                if (line.InventoryItemId.HasValue)
                {
                    var name = await _db.InventoryItems.Where(i => i.Id == line.InventoryItemId && i.IsActive).Select(i => i.Name).FirstOrDefaultAsync() ?? throw new ClinicalException("A stock item was not found.");
                    if (description.Length == 0) description = name;
                }
                if (line.Quantity <= 0 || line.Quantity > 1_000_000) throw new ClinicalException($"Enter a quantity above zero for {description}.");
                if (line.UnitCost < 0) throw new ClinicalException($"The unit cost of {description} cannot be negative.");
                lines.Add((line.InventoryItemId, ClinicalStore.Cut(description, 200), line.Quantity, line.UnitCost));
            }
            if (lines.Count == 0) throw new ClinicalException("Add at least one item.");
            return lines;
        }

        public async Task<int> RequestAsync(string? department, DateTime neededBy, string? reason, IEnumerable<OrderLineInput>? items)
        {
            if (neededBy.Date < DateTime.Today) throw new ClinicalException("The date needed is in the past.");
            var request = new PurchaseRequest
            {
                Department = ClinicalStore.Required(department, "Department", 100), NeededBy = neededBy, Reason = ClinicalStore.Required(reason, "Reason", 1000), RequestedBy = User.Name, RequestedByUserId = User.Id,
                Items = (await ReadLinesAsync(items)).Select(l => new PurchaseRequestItem { InventoryItemId = l.ItemId, Description = l.Description, Quantity = l.Quantity }).ToList()
            };
            await _store.AddNumberedAsync(request, "PR", (r, n) => r.RequestNumber = n, r => r.Id);
            await _store.AuditAsync("CREATE", "PurchaseRequest", request.Id, request.RequestNumber);
            return request.Id;
        }

        public async Task DecideAsync(int id, bool approve, string? note)
        {
            RequireManager();
            var request = await _db.PurchaseRequests.FirstOrDefaultAsync(r => r.Id == id) ?? throw new ClinicalException("The request was not found.");
            if (request.Status != "Submitted") throw new ClinicalException("This request has already been decided.");
            if (request.RequestedByUserId == User.Id) throw new ClinicalException("Somebody else must decide about your own request.");
            request.DecisionNote = approve ? ClinicalStore.Cut(note, 500) : ClinicalStore.Required(note, "A reason", 500);
            request.Status = approve ? "Approved" : "Rejected";
            request.DecidedBy = User.Name;
            request.DecidedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            await _store.AuditAsync(approve ? "APPROVE" : "REJECT", "PurchaseRequest", id, request.DecisionNote);
            await _store.NotifyUserAsync(request.RequestedByUserId, $"Purchase request {request.Status.ToLowerInvariant()}", $"{request.RequestNumber} was {request.Status.ToLowerInvariant()}.", "Procurement", "PurchaseRequest", id);
        }

        public async Task<int> OrderAsync(int vendorId, int? requestId, DateTime expected, string? notes, IEnumerable<OrderLineInput>? items)
        {
            RequireManager();
            if (!await _db.Vendors.AnyAsync(v => v.Id == vendorId && v.IsActive)) throw new ClinicalException("Choose a vendor.");
            if (expected.Date < DateTime.Today) throw new ClinicalException("The delivery date is in the past.");
            PurchaseRequest? request = null;
            if (requestId.HasValue)
            {
                request = await _db.PurchaseRequests.FirstOrDefaultAsync(r => r.Id == requestId) ?? throw new ClinicalException("The request was not found.");
                if (request.Status != "Approved") throw new ClinicalException("Only an approved request can be ordered.");
            }
            var lines = await ReadLinesAsync(items);
            var order = new PurchaseOrder
            {
                VendorId = vendorId, PurchaseRequestId = requestId, HospitalId = request?.HospitalId, ExpectedDate = expected, Notes = ClinicalStore.Cut(notes, 1000), CreatedBy = User.Name,
                TotalAmount = lines.Sum(l => Math.Round(l.Quantity * l.UnitCost, 2)),
                Items = lines.Select(l => new PurchaseOrderItem { InventoryItemId = l.ItemId, Description = l.Description, Quantity = l.Quantity, UnitCost = l.UnitCost }).ToList()
            };
            await _store.InTransactionAsync(async () =>
            {
                await _store.AddNumberedAsync(order, "PO", (o, n) => o.OrderNumber = n, o => o.Id);
                if (request != null) request.Status = "Ordered";
                await _db.SaveChangesAsync();
            });
            await _store.AuditAsync("CREATE", "PurchaseOrder", order.Id, $"{order.OrderNumber}, {order.TotalAmount}");
            return order.Id;
        }

        /// <summary>
        /// The goods and the invoice have arrived: creates a draft purchase bill with the same lines. Stock is added when that
        /// bill is approved and received, so goods are counted once only.
        /// </summary>
        public async Task<int> CreateBillAsync(int orderId, string? invoiceNumber)
        {
            RequireManager();
            var order = await _db.PurchaseOrders.Include(o => o.Items).Include(o => o.Vendor).FirstOrDefaultAsync(o => o.Id == orderId) ?? throw new ClinicalException("The order was not found.");
            if (order.Status != "Open") throw new ClinicalException($"This order is {order.Status.ToLowerInvariant()}.");
            var invoice = ClinicalStore.Required(invoiceNumber, "The vendor's invoice number", 60);
            if (await _db.PurchaseBills.IgnoreQueryFilters().AnyAsync(b => b.VendorId == order.VendorId && b.VendorInvoiceNumber == invoice && b.Status != "Cancelled")) throw new ClinicalException("This invoice of the vendor is already recorded.");
            var bill = new PurchaseBill
            {
                VendorId = order.VendorId, HospitalId = order.HospitalId, VendorInvoiceNumber = invoice, InvoiceDate = DateTime.Today, DueDate = DateTime.Today.AddDays(order.Vendor.PaymentTermsDays),
                SubTotal = order.TotalAmount, TotalAmount = order.TotalAmount, Notes = $"Purchase order {order.OrderNumber}", CreatedBy = User.Name, CreatedByUserId = User.Id,
                Items = order.Items.Select(i => new PurchaseBillItem { InventoryItemId = i.InventoryItemId, Description = i.Description, Quantity = i.Quantity, UnitCost = i.UnitCost, LineTotal = Math.Round(i.Quantity * i.UnitCost, 2) }).ToList()
            };
            await _store.InTransactionAsync(async () =>
            {
                await _store.AddNumberedAsync(bill, "PB", (b, n) => b.BillNumber = n, b => b.Id);
                order.PurchaseBillId = bill.Id;
                order.Status = "Billed";
                await _db.SaveChangesAsync();
            });
            await _store.AuditAsync("BILL", "PurchaseOrder", orderId, $"{order.OrderNumber} to {bill.BillNumber}");
            return bill.Id;
        }

        public async Task CancelOrderAsync(int id, string? reason)
        {
            RequireManager();
            var order = await _db.PurchaseOrders.Include(o => o.PurchaseRequest).FirstOrDefaultAsync(o => o.Id == id) ?? throw new ClinicalException("The order was not found.");
            if (order.Status != "Open") throw new ClinicalException($"This order is {order.Status.ToLowerInvariant()}.");
            var text = ClinicalStore.Required(reason, "A reason", 500);
            order.Status = "Cancelled";
            order.Notes = ClinicalStore.Cut($"Cancelled: {text}. {order.Notes}", 1000);
            if (order.PurchaseRequest != null) order.PurchaseRequest.Status = "Approved"; // may be ordered again
            await _db.SaveChangesAsync();
            await _store.AuditAsync("CANCEL", "PurchaseOrder", id, text);
        }

        /// <summary>Moves stock to the matching item (same code) of another hospital; the item is created there when missing.</summary>
        public async Task TransferAsync(int fromItemId, int toHospitalId, decimal quantity, string? reason)
        {
            RequireManager();
            var text = ClinicalStore.Required(reason, "A reason", 500);
            var source = await _db.InventoryItems.FirstOrDefaultAsync(i => i.Id == fromItemId && i.IsActive) ?? throw new ClinicalException("Choose the stock item.");
            if (source.HospitalId == null) throw new ClinicalException("This item has no hospital.");
            if (source.HospitalId == toHospitalId) throw new ClinicalException("Choose another hospital.");
            var target = await _db.Hospitals.FirstOrDefaultAsync(h => h.Id == toHospitalId && h.IsActive) ?? throw new ClinicalException("Choose the receiving hospital.");
            if (quantity <= 0 || quantity > source.CurrentStock) throw new ClinicalException($"Enter a quantity from 0.01 to {source.CurrentStock:0.##}.");
            await _store.InTransactionAsync(async () =>
            {
                // The stock is taken in one database statement, so two transfers can never use the same goods.
                if (_db.Database.IsRelational())
                {
                    var taken = await _db.InventoryItems.Where(i => i.Id == source.Id && i.CurrentStock >= quantity).ExecuteUpdateAsync(u => u.SetProperty(i => i.CurrentStock, i => i.CurrentStock - quantity));
                    if (taken == 0) throw new ClinicalException("The stock has changed. Check the quantity and try again.");
                    await _db.Entry(source).ReloadAsync();
                }
                else source.CurrentStock -= quantity;

                var item = await _db.InventoryItems.IgnoreQueryFilters().FirstOrDefaultAsync(i => i.HospitalId == toHospitalId && i.ItemCode == source.ItemCode);
                if (item == null)
                {
                    _db.InventoryItems.Add(item = new InventoryItem
                    {
                        HospitalId = toHospitalId, ItemCode = source.ItemCode, Name = source.Name, Category = source.Category, Unit = source.Unit, MinimumStock = source.MinimumStock, ReorderLevel = source.ReorderLevel,
                        UnitCost = source.UnitCost, Supplier = source.Supplier, VendorId = source.VendorId, StorageLocation = ""
                    });
                    await _db.SaveChangesAsync();
                }
                item.CurrentStock += quantity;
                var transfer = new StockTransfer { FromHospitalId = source.HospitalId.Value, ToHospitalId = toHospitalId, FromItemId = source.Id, ToItemId = item.Id, ItemName = source.Name, Quantity = quantity, Reason = text, CreatedBy = User.Name };
                await _store.AddNumberedAsync(transfer, "ST", (t, n) => t.TransferNumber = n, t => t.Id);
                _db.InventoryTransactions.AddRange(
                    new InventoryTransaction { InventoryItemId = source.Id, TransactionType = "OUT", Quantity = quantity, UnitCost = source.UnitCost, ReferenceNumber = transfer.TransferNumber, Remarks = $"Transfer to {target.Name}", PerformedByUserId = User.Id },
                    new InventoryTransaction { InventoryItemId = item.Id, TransactionType = "IN", Quantity = quantity, UnitCost = source.UnitCost, ReferenceNumber = transfer.TransferNumber, Remarks = "Transfer received", PerformedByUserId = User.Id });
                await _db.SaveChangesAsync();
                await _store.AuditAsync("TRANSFER", "InventoryItem", source.Id, $"{transfer.TransferNumber}: {quantity} to {target.Name}");
            });
        }
    }

    public class RosterService
    {
        private readonly ClinicalStore _store;
        private readonly Data.ApplicationDbContext _db;

        public RosterService(ClinicalStore store)
        {
            _store = store;
            _db = store.Db;
        }

        private void RequireManager()
        {
            if (!_store.User.IsManager) throw new ClinicalException("Only an administrator can change the roster.");
        }

        public static (DateTime From, DateTime To) Period(RosterShift shift, DateTime date) =>
            (date.Date + shift.StartTime, date.Date + shift.EndTime + (shift.CrossesMidnight ? TimeSpan.FromDays(1) : TimeSpan.Zero));

        /// <returns>Why the person cannot work the shift, or null when they can.</returns>
        public async Task<string?> ConflictAsync(string staffId, DateTime date, RosterShift shift)
        {
            var (from, to) = Period(shift, date);
            var leave = await _db.LeaveRequests.AnyAsync(l => l.StaffId == staffId && l.Status == "Approved" && l.StartDate < to && l.EndDate >= from.Date);
            if (leave) return "on approved leave";
            var near = await _db.RosterEntries.IgnoreQueryFilters().Include(e => e.RosterShift).Where(e => e.StaffId == staffId && e.ShiftDate >= date.Date.AddDays(-1) && e.ShiftDate <= date.Date.AddDays(1)).ToListAsync();
            var clash = near.FirstOrDefault(e => { var p = Period(e.RosterShift, e.ShiftDate); return p.From < to && from < p.To; });
            return clash == null ? null : $"already on the {clash.RosterShift.Name} shift of {clash.ShiftDate:d MMM}";
        }

        /// <summary>Plans one person for one shift on each day of a period. Days with a conflict are skipped and reported.</summary>
        public async Task<(int Added, List<string> Skipped)> PlanAsync(string? staffId, int shiftId, DateTime from, DateTime to, string? department)
        {
            RequireManager();
            var staff = await _db.Staff.FirstOrDefaultAsync(s => s.Id == staffId && s.IsActive) ?? throw new ClinicalException("Choose a staff member.");
            var shift = await _db.RosterShifts.FirstOrDefaultAsync(s => s.Id == shiftId && s.IsActive) ?? throw new ClinicalException("Choose a shift.");
            if (to < from) throw new ClinicalException("The last day is before the first day.");
            if ((to - from).TotalDays > 62) throw new ClinicalException("Plan at most two months at a time.");
            var added = 0;
            var skipped = new List<string>();
            for (var day = from.Date; day <= to.Date; day = day.AddDays(1))
            {
                var conflict = await ConflictAsync(staff.Id, day, shift);
                if (conflict != null) { skipped.Add($"{day:d MMM}: {conflict}"); continue; }
                _db.RosterEntries.Add(new RosterEntry { StaffId = staff.Id, StaffName = $"{staff.FirstName} {staff.LastName}".Trim(), ShiftDate = day, RosterShiftId = shift.Id, Department = ClinicalStore.Cut(string.IsNullOrWhiteSpace(department) ? staff.Department : department, 100), CreatedBy = _store.User.Name });
                await _db.SaveChangesAsync();
                added++;
            }
            await _store.AuditAsync("PLAN", "Roster", staff.Id, $"{shift.Name}, {from:yyyy-MM-dd} to {to:yyyy-MM-dd}: {added} added, {skipped.Count} skipped");
            if (added > 0) await _store.NotifyUserAsync(staff.Id, "Roster updated", $"You have been planned for {added} {shift.Name} shift(s) from {from:d MMM yyyy}.", "Roster", "Roster", shift.Id);
            return (added, skipped);
        }

        public async Task RemoveAsync(int id)
        {
            RequireManager();
            var entry = await _db.RosterEntries.Include(e => e.RosterShift).FirstOrDefaultAsync(e => e.Id == id) ?? throw new ClinicalException("The entry was not found.");
            _db.RosterEntries.Remove(entry);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("REMOVE", "Roster", id, $"{entry.StaffName}, {entry.RosterShift.Name} {entry.ShiftDate:yyyy-MM-dd}");
            await _store.NotifyUserAsync(entry.StaffId, "Roster changed", $"Your {entry.RosterShift.Name} shift on {entry.ShiftDate:d MMM yyyy} was removed.", "Roster", "Roster", id);
        }

        public async Task SaveShiftAsync(int id, string? name, TimeSpan start, TimeSpan end, bool active)
        {
            RequireManager();
            if (start == end) throw new ClinicalException("The start and end must differ.");
            var shift = id == 0 ? new RosterShift() : await _db.RosterShifts.FindAsync(id) ?? throw new ClinicalException("The shift was not found.");
            var text = ClinicalStore.Required(name, "Name", 50);
            if (await _db.RosterShifts.AnyAsync(s => s.Name == text && s.Id != id)) throw new ClinicalException("A shift with this name exists.");
            shift.Name = text;
            shift.StartTime = start;
            shift.EndTime = end;
            shift.IsActive = active;
            if (id == 0) _db.RosterShifts.Add(shift);
            await _db.SaveChangesAsync();
            await _store.AuditAsync(id == 0 ? "CREATE" : "UPDATE", "RosterShift", shift.Id, shift.Display);
        }
    }
}
