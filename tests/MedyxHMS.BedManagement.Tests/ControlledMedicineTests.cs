using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Implementations;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Register of controlled medicines: two people, running balance, doses, counts, differences. The medicine is invented.</summary>
public class ControlledMedicineTests
{
    private static Task<ClinicalException> Refused(Func<Task> work) => Assert.ThrowsAnyAsync<ClinicalException>(work);
    private static SecondPersonInput By(string who = "nurse2", string password = "right") => new() { SecondUser = who, SecondPassword = password };

    /// <summary>A pharmacy with 100 tablets and a ward register with 20.</summary>
    private static async Task<(ClinicalSafetyTests.World W, ControlledRegister Pharmacy, ControlledRegister Ward)> WorldAsync()
    {
        var w = new ClinicalSafetyTests.World("Pharmacist");
        w.Db.Wards.Add(new Ward { Id = 5, Name = "Ward A" });
        w.Db.Beds.Add(new Bed { Id = 1, WardId = 5, BedNumber = "1" });
        w.Db.IPDAdmissions.Add(new IPDAdmission { Id = 1, PatientId = 1, BedId = 1, DoctorId = 1, Status = "Admitted", AdmissionDate = DateTime.Now.AddDays(-2) });
        w.Db.Medicines.First().StockQuantity = 97;
        w.Db.Medicines.First().UnitPrice = 2;
        await w.Db.SaveChangesAsync();
        await w.Controlled.MarkAsync(1, "tablet", "Class X", 100, By());
        await w.Controlled.AddPlaceAsync(5, null, "Every shift");
        await w.Controlled.MoveAsync(w.Db.ControlledRegisters.Single().Id, w.Db.ControlledPlaces.Single(p => p.WardId == 5).Id, 20, null, By());
        return (w, w.Db.ControlledRegisters.Single(r => r.ControlledPlace.IsPharmacy), w.Db.ControlledRegisters.Single(r => !r.ControlledPlace.IsPharmacy));
    }

    private static int Stock(ClinicalSafetyTests.World w) => w.Db.Medicines.Single(m => m.Id == 1).StockQuantity;
    private static ControlledEntry Last(ClinicalSafetyTests.World w, ControlledRegister r) => w.Db.ControlledEntries.Where(e => e.ControlledRegisterId == r.Id).OrderByDescending(e => e.EntryNumber).First();
    private static ChartDoseRequest Dose(MedicationOrder o, int? register, decimal? taken = 1, string? second = "nurse2") => new()
    { OrderId = o.Id, Outcome = "Given", ManualCheck = true, RegisterId = register, TakenQuantity = taken, SecondUser = second, SecondPassword = "right" };

    // ── Marking ──
    [Fact]
    public async Task Marking_StartsTheRegisterWithTheCount_AndTheStockFollows()
    {
        var (w, pharmacy, ward) = await WorldAsync();
        Assert.Equal((80m, 20m, 80), (pharmacy.Balance, ward.Balance, Stock(w)));
        var first = w.Db.ControlledEntries.Single(e => e.ControlledRegisterId == pharmacy.Id && e.EntryNumber == 1);
        Assert.Equal((ControlledEntry.FirstCount, 100m, "nurse2"), (first.Kind, first.BalanceAfter, first.SecondPerson));
        Assert.Contains("said 97", first.Details);
        Assert.Contains("already", (await Refused(() => w.Controlled.MarkAsync(1, "tablet", null, 1, By()))).Message);
    }

    [Fact]
    public async Task Marking_NeedsASupervisor_ACount_AndAPharmacist()
    {
        var w = new ClinicalSafetyTests.World("Nurse");
        await Refused(() => w.Controlled.MarkAsync(1, "tablet", null, 5, By("pharmacist2")));
        w.Act("Admin");
        Assert.Contains("pharmacist", (await Refused(() => w.Controlled.MarkAsync(1, "tablet", null, 5, By("nurse2")))).Message);
        await Refused(() => w.Controlled.MarkAsync(1, "tablet", null, null, By("pharmacist2")));
        await Refused(() => w.Controlled.MarkAsync(1, "", null, 5, By("pharmacist2")));
        await Refused(() => w.Controlled.MarkAsync(1, "tablet", null, 5.5m, By("pharmacist2")));
        await Refused(() => w.Controlled.MarkAsync(1, "tablet", null, 5, By("pharmacist2", "wrong")));
        Assert.Empty(w.Db.ControlledMedicines);
        await w.Controlled.MarkAsync(1, "tablet", null, 0, By("pharmacist2"));
        Assert.Single(w.Db.ControlledRegisters);
    }

    // ── Movements ──
    [Fact]
    public async Task Moving_WritesBothRegisters_AndNeverBelowZero()
    {
        var (w, pharmacy, ward) = await WorldAsync();
        Assert.Equal((ControlledEntry.Sent, 20m, 80m), (Last(w, pharmacy).Kind, Last(w, pharmacy).QuantityOut, Last(w, pharmacy).BalanceAfter));
        Assert.Equal((ControlledEntry.Received, 20m, 20m), (Last(w, ward).Kind, Last(w, ward).QuantityIn, Last(w, ward).BalanceAfter));
        Assert.Contains("shows 80", (await Refused(() => w.Controlled.MoveAsync(pharmacy.Id, ward.ControlledPlaceId, 81, null, By()))).Message);
        Assert.Contains("another place", (await Refused(() => w.Controlled.MoveAsync(pharmacy.Id, pharmacy.ControlledPlaceId, 1, null, By()))).Message);
        w.Act("Nurse");
        Assert.Contains("pharmacist", (await Refused(() => w.Controlled.MoveAsync(ward.Id, pharmacy.ControlledPlaceId, 5, null, By("doctor2")))).Message);
        await w.Controlled.MoveAsync(ward.Id, pharmacy.ControlledPlaceId, 5, null, By("pharmacist2"));
        Assert.Equal((85m, 15m, 85), (pharmacy.Balance, ward.Balance, Stock(w)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1.5)]
    [InlineData(100001)]
    public async Task WrongQuantities_AreRefused(double quantity)
    {
        var (w, pharmacy, _) = await WorldAsync();
        await Refused(() => w.Controlled.ReceiveAsync(pharmacy.Id, (decimal)quantity, "Supplier", "1", By()));
        await Refused(() => w.Controlled.DiscardAsync(pharmacy.Id, (decimal)quantity, "Broken", By()));
        Assert.Equal(80, pharmacy.Balance);
    }

    [Fact]
    public async Task Deliveries_GoToThePharmacy_WithADocument()
    {
        var (w, pharmacy, ward) = await WorldAsync();
        await Refused(() => w.Controlled.ReceiveAsync(ward.Id, 10, "Supplier", "1", By()));
        await Refused(() => w.Controlled.ReceiveAsync(pharmacy.Id, 10, "Supplier", "", By()));
        await w.Controlled.ReceiveAsync(pharmacy.Id, 10, "Supplier", "DN-1", By());
        Assert.Equal((90m, 90), (pharmacy.Balance, Stock(w)));
    }

    [Fact]
    public async Task OnlyKeepersWrite()
    {
        var (w, pharmacy, _) = await WorldAsync();
        w.Act("Admin");
        await Refused(() => w.Controlled.DiscardAsync(pharmacy.Id, 1, "Broken", By("pharmacist2")));
        await Refused(() => w.Controlled.ReceiveAsync(pharmacy.Id, 1, "S", "1", By("pharmacist2")));
    }

    [Fact]
    public async Task Correction_IsANewEntry_AndTheWrongOneStays()
    {
        var (w, _, ward) = await WorldAsync();
        await w.Act("Nurse").Controlled.DiscardAsync(ward.Id, 2.5m, "Broken", By());
        await Refused(() => w.Controlled.CorrectAsync(ward.Id, 2, 1, "Typing mistake", By("doctor2")));
        await Refused(() => w.Controlled.CorrectAsync(ward.Id, 9, 1, "Typing mistake", By("pharmacist2")));
        await Refused(() => w.Controlled.CorrectAsync(ward.Id, 2, 0, "Typing mistake", By("pharmacist2")));
        await Refused(() => w.Controlled.CorrectAsync(ward.Id, 2, -18, "Typing mistake", By("pharmacist2")));
        await w.Controlled.CorrectAsync(ward.Id, 2, 0.5m, "Two were broken", By("pharmacist2"));
        Assert.Equal((18m, 2, 2.5m), (ward.Balance, Last(w, ward).CorrectsEntry, w.Db.ControlledEntries.Single(e => e.ControlledRegisterId == ward.Id && e.EntryNumber == 2).QuantityOut));
    }

    // ── To patients ──
    [Fact]
    public async Task DoseWithoutChart_NeedsPatientAndPrescriber()
    {
        var (w, pharmacy, ward) = await WorldAsync();
        await Refused(() => w.Controlled.GiveAsync(ward.Id, 1, 1, 0, "Dr A", null, By()));
        w.Act("Nurse");
        await Refused(() => w.Controlled.GiveAsync(ward.Id, 77, 1, 0, "Dr A", null, By()));
        await Refused(() => w.Controlled.GiveAsync(ward.Id, 1, 1, 0, "", null, By()));
        await Refused(() => w.Controlled.GiveAsync(ward.Id, 1, 1, 1, "Dr A", null, By()));
        await Refused(() => w.Controlled.GiveAsync(pharmacy.Id, 1, 1, 0, "Dr A", null, By("pharmacist2")));
        await w.Controlled.GiveAsync(ward.Id, 1, 1, 0.25m, "Dr A", null, By());
        Assert.Equal((19m, 0.25m, 1), (ward.Balance, Last(w, ward).QuantityDiscarded, Last(w, ward).PatientId));
    }

    [Fact]
    public async Task GivingOut_WritesTheRegisterAndTheBill_Once()
    {
        var (w, pharmacy, ward) = await WorldAsync();
        await Refused(() => w.Controlled.DispenseAsync(ward.Id, 1, 5, "1", "Daily", 5, "Dr A", By()));
        await w.Controlled.DispenseAsync(pharmacy.Id, 1, 10, "1 tablet", "Daily", 10, "Dr A", By());
        var line = w.Db.Prescriptions.Single();
        Assert.Equal((70m, 70, 10, 20m), (pharmacy.Balance, Stock(w), line.Quantity, w.Db.PharmacyBills.Single().TotalAmount));
        Assert.Contains(w.Db.PharmacyBills.Single().BillNumber, Last(w, pharmacy).Details);
    }

    [Fact]
    public async Task ThePharmacyPage_CannotTakeOrReturnControlledStock()
    {
        var (w, pharmacy, _) = await WorldAsync();
        await w.Controlled.DispenseAsync(pharmacy.Id, 1, 10, "1 tablet", "Daily", 10, "Dr A", By());
        var service = new PrescriptionService(w.Db);
        var line = w.Db.Prescriptions.Single();
        Assert.Contains("controlled medicine", (await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreatePrescriptionAsync(new Prescription { MedicineId = 1, Quantity = 1, PharmacyBillId = line.PharmacyBillId }))).Message);
        Assert.False(await service.UpdateMedicineStockAsync(1, 1));
        Assert.True(await service.DeletePrescriptionAsync(line.Id));
        Assert.Equal((70, 0m), (Stock(w), w.Db.PharmacyBills.Single().TotalAmount));
    }

    // ── Doses of the medication chart ──
    [Fact]
    public async Task ChartedDose_WritesTheRegister_WithTheSecondPerson()
    {
        var (w, _, ward) = await WorldAsync();
        var order = w.Order(prn: true);
        w.Act("Nurse");
        await w.Doses.ChartAsync(Dose(order, ward.Id));
        var (entry, given) = (Last(w, ward), w.Db.MedicationAdministrations.Single());
        Assert.Equal((19m, given.Id, 1), (ward.Balance, entry.MedicationAdministrationId, entry.PatientId));
        Assert.Equal(("nurse2", "nurse2"), (entry.SecondPerson, given.WitnessName));
    }

    [Fact]
    public async Task ChartedDose_IsRefused_WithoutRegisterPersonOrStock()
    {
        var (w, pharmacy, ward) = await WorldAsync();
        var order = w.Order(prn: true);
        w.Act("Nurse");
        Assert.Contains("Choose the register", (await Refused(() => w.Doses.ChartAsync(Dose(order, null)))).Message);
        await Refused(() => w.Doses.ChartAsync(Dose(order, ward.Id, second: null)));
        await Refused(() => w.Doses.ChartAsync(Dose(order, ward.Id, taken: null)));
        await Refused(() => w.Doses.ChartAsync(Dose(order, pharmacy.Id)));
        await Refused(() => w.Doses.ChartAsync(Dose(order, 0)));
        Assert.Empty(w.Db.MedicationAdministrations);
        Assert.Equal(20, ward.Balance);
    }

    [Theory]
    [InlineData("testamycin forte", true)]
    [InlineData("Othermycin", false)]
    public async Task TypedOrders_AreRecognisedByName(string name, bool controlled)
    {
        var (w, _, ward) = await WorldAsync();
        var order = w.Order(name, prn: true);
        w.Act("Nurse");
        var request = Dose(order, null);
        if (controlled) await Refused(() => w.Doses.ChartAsync(request)); else await w.Doses.ChartAsync(request);
        Assert.Equal(20, ward.Balance);
    }

    [Fact]
    public async Task ARefusedDose_NeedsNoRegister()
    {
        var (w, _, ward) = await WorldAsync();
        var order = w.Order(prn: true);
        await w.Act("Nurse").Doses.ChartAsync(new() { OrderId = order.Id, Outcome = "Refused", Reason = "Patient said no" });
        Assert.Equal(20, ward.Balance);
    }

    [Fact]
    public async Task NobodyToSign_NeedsAReason_AndACheckBySomebodyElse()
    {
        var (w, _, ward) = await WorldAsync();
        var order = w.Order(prn: true);
        w.Act("Nurse");
        var request = Dose(order, ward.Id, second: null);
        request.NoSecondPerson = true;
        await Refused(() => w.Doses.ChartAsync(request));
        request.NoSecondReason = "Alone at night";
        await w.Doses.ChartAsync(request);
        var entry = Last(w, ward);
        Assert.Equal(("", "Alone at night"), (entry.SecondPerson, entry.NoSecondReason));
        await Refused(() => w.Controlled.CheckEntryAsync(entry.Id, "Seen"));
        w.Act("Pharmacist");
        await Refused(() => w.Controlled.CheckEntryAsync(entry.Id, ""));
        await w.Controlled.CheckEntryAsync(entry.Id, "Asked the nurse");
        await Refused(() => w.Controlled.CheckEntryAsync(entry.Id, "Again"));
    }

    [Fact]
    public async Task OwnSupply_LeavesTheRegisterAlone()
    {
        var (w, _, ward) = await WorldAsync();
        var order = w.Order(prn: true);
        w.Act("Nurse");
        var request = Dose(order, 0);
        request.Reason = "Own supply of the patient";
        await w.Doses.ChartAsync(request);
        Assert.Equal(20, ward.Balance);
        Assert.Equal("nurse2", w.Db.MedicationAdministrations.Single().WitnessName);
    }

    // ── Counts ──
    private static Dictionary<int, decimal?> Is(ControlledRegister r, decimal? n) => new() { [r.Id] = n };

    [Fact]
    public async Task ACountThatAgrees_ClosesTheShift()
    {
        var (w, _, ward) = await WorldAsync();
        await w.Act("Nurse").Controlled.CountAsync(ward.ControlledPlaceId, Is(ward, 20), null, By());
        Assert.Equal(ControlledCountLine.Agrees, w.Db.ControlledCountLines.Single().Status);
        Assert.NotNull(w.Db.ControlledPlaces.Single(p => p.WardId == 5).LastCountAt);
        await Refused(() => w.Controlled.CountAsync(ward.ControlledPlaceId, new Dictionary<int, decimal?>(), null, By()));
        await Refused(() => w.Controlled.CountAsync(ward.ControlledPlaceId, Is(ward, -1), null, By()));
        await Refused(() => w.Controlled.CountAsync(ward.ControlledPlaceId, Is(ward, 20), null, By("nobody")));
    }

    [Fact]
    public async Task ADifference_DoesNotChangeTheRegister_AndIsSettledBySomebodyElse()
    {
        var (w, _, ward) = await WorldAsync();
        await w.Act("Nurse").Controlled.CountAsync(ward.ControlledPlaceId, Is(ward, 18), null, By());
        Assert.Equal(20, ward.Balance);
        var line = w.Db.ControlledCountLines.Single();
        Assert.Equal((ControlledCountLine.Open, -2m), (line.Status, line.Difference));
        await Refused(() => w.Controlled.SettleAsync(line.Id, 18, "Lost", By("pharmacist2")));
        // A forgotten dose is written down later; one unit stays missing.
        await w.Controlled.GiveAsync(ward.Id, 1, 1, 0, "Dr A", "Late entry", By());
        w.Act("Pharmacist");
        await Refused(() => w.Controlled.SettleAsync(line.Id, 18, "", By()));
        await w.Controlled.SettleAsync(line.Id, 18, "One dose was forgotten, one tablet was lost.", By());
        Assert.Equal((18m, ControlledEntry.Correction, 1m, ControlledCountLine.Closed), (ward.Balance, Last(w, ward).Kind, Last(w, ward).QuantityOut, line.Status));
        await Refused(() => w.Controlled.SettleAsync(line.Id, 18, "Again", By()));
    }

    [Fact]
    public async Task SettlingWithARightRegister_WritesNoEntry()
    {
        var (w, _, ward) = await WorldAsync();
        await w.Act("Nurse").Controlled.CountAsync(ward.ControlledPlaceId, Is(ward, 21), null, By());
        var entries = ward.LastEntry;
        await w.Act("Admin").Controlled.SettleAsync(w.Db.ControlledCountLines.Single().Id, 20, "Counted wrongly.", By());
        Assert.Equal(entries, ward.LastEntry);
        Assert.Contains("not changed", w.Db.ControlledCountLines.Single().Explanation);
    }

    [Fact]
    public async Task WhoCounted_CannotSettle()
    {
        var (w, pharmacy, _) = await WorldAsync();
        await w.Controlled.CountAsync(pharmacy.ControlledPlaceId, Is(pharmacy, 79), null, By());
        var line = w.Db.ControlledCountLines.Single();
        Assert.Contains("did not take part", (await Refused(() => w.Controlled.SettleAsync(line.Id, 79, "Lost", By("pharmacist2")))).Message);
        w.Act("Admin");
        await Refused(() => w.Controlled.SettleAsync(line.Id, 79, "Lost", By("nurse2")));
        await w.Controlled.SettleAsync(line.Id, 79, "Lost", By("pharmacist2"));
        Assert.Equal(79, Stock(w));
    }

    [Fact]
    public async Task TheSameDifference_IsOneMatter()
    {
        var (w, _, ward) = await WorldAsync();
        w.Act("Nurse");
        for (var i = 0; i < 3; i++) await w.Controlled.CountAsync(ward.ControlledPlaceId, Is(ward, 19), null, By());
        Assert.Equal(1, w.Db.ControlledCountLines.Count(l => l.Status == ControlledCountLine.Open));
        // The tablet turns up: the matter still needs its explanation.
        await w.Controlled.CountAsync(ward.ControlledPlaceId, Is(ward, 20), null, By());
        Assert.Equal(1, w.Db.ControlledCountLines.Count(l => l.Status == ControlledCountLine.Open));
    }

    // ── When a count is due ──
    private static readonly RosterShift[] Shifts =
    {
        new() { Name = "Morning", StartTime = new(7, 0, 0), EndTime = new(15, 0, 0) }, new() { Name = "Evening", StartTime = new(15, 0, 0), EndTime = new(23, 0, 0) }, new() { Name = "Night", StartTime = new(23, 0, 0), EndTime = new(7, 0, 0) }
    };

    [Theory]
    [InlineData("Every shift", "2026-03-04 16:00", "2026-03-04 15:00")]
    [InlineData("Every shift", "2026-03-05 02:00", "2026-03-04 23:00")]
    [InlineData("Every day", "2026-03-05 02:00", "2026-03-05 00:00")]
    [InlineData("Every week", "2026-03-05 02:00", "2026-03-02 00:00")]
    [InlineData("Every week", "2026-03-08 23:00", "2026-03-02 00:00")]
    public void Period_Begins(string rhythm, string now, string start) => Assert.Equal(DateTime.Parse(start), ControlledMedicineService.PeriodStart(rhythm, Shifts, DateTime.Parse(now)));

    [Theory]
    [InlineData("14:10", "16:30", 60, "Counted")]
    [InlineData("13:50", "15:30", 60, "Due")]
    [InlineData("13:50", "16:30", 60, "Late")]
    [InlineData("13:50", "16:30", 0, "Due")]
    public void State_OfAPlace(string counted, string now, int grace, string state)
    {
        var day = new DateTime(2026, 3, 4);
        Assert.Equal(state, ControlledMedicineService.State(new ControlledPlace { LastCountAt = day + TimeSpan.Parse(counted) }, day.AddHours(15), day + TimeSpan.Parse(now), grace));
    }

    [Fact]
    public async Task AMissingCount_IsReportedOnce()
    {
        var (w, _, ward) = await WorldAsync();
        var place = w.Db.ControlledPlaces.Single(p => p.WardId == 5);
        w.Db.ControlledPlaces.Single(p => p.IsPharmacy).CountEvery = "Every week";
        place.CountEvery = "Every week";
        place.LastCountAt = DateTime.Now.AddDays(-20);
        w.Db.Settings.Add(new Setting { Key = "Clinical:ControlledCountMinutes", Value = "1", Type = "int", Category = "Clinical", Description = "" });
        await w.Db.SaveChangesAsync();
        // In the first minute of a week nothing is late yet.
        if (DateTime.Now > ControlledMedicineService.PeriodStart("Every week", Shifts, DateTime.Now).AddMinutes(1))
        {
            Assert.Equal(1, await w.Controlled.RemindAsync());
            Assert.Equal(0, await w.Controlled.RemindAsync());
        }
        await w.Controlled.CountAsync(place.Id, Is(ward, 20), null, By());
        Assert.Equal("Counted", (await w.Controlled.PlacesAsync()).Single(p => p.Place.Id == place.Id).State);
    }

    // ── The end ──
    [Fact]
    public async Task Ending_NeedsEmptyWards_AndFreesTheStock()
    {
        var (w, pharmacy, ward) = await WorldAsync();
        var id = w.Db.ControlledMedicines.Single().Id;
        Assert.Contains("still holds", (await Refused(() => w.Controlled.EndAsync(id, "Law changed", By()))).Message);
        await Refused(() => w.Controlled.ChangePlaceAsync(ward.ControlledPlaceId, "Every day", false));
        await w.Controlled.MoveAsync(ward.Id, pharmacy.ControlledPlaceId, 20, null, By());
        await w.Controlled.EndAsync(id, "Law changed", By());
        await Refused(() => w.Controlled.DiscardAsync(pharmacy.Id, 1, "Broken", By()));
        Assert.True(await new PrescriptionService(w.Db).UpdateMedicineStockAsync(1, 1));
        await w.Controlled.MarkAsync(1, "tablet", null, 99, By());
        Assert.Equal(3, w.Db.ControlledRegisters.Count());
    }

    [Fact]
    public async Task Places_AreNamedOnce()
    {
        var (w, _, _) = await WorldAsync();
        await w.Controlled.AddPlaceAsync(null, "Theatre", "Every day");
        await Refused(() => w.Controlled.AddPlaceAsync(null, "Theatre", "Every day"));
        await Refused(() => w.Controlled.AddPlaceAsync(null, "pharmacy", "Every day"));
        await Refused(() => w.Controlled.AddPlaceAsync(null, "", "Every day"));
        await Refused(() => w.Controlled.AddPlaceAsync(5, null, "Every day"));
        await Refused(() => w.Controlled.AddPlaceAsync(null, "Other", "Sometimes"));
        await Refused(() => w.Act("Nurse").Controlled.AddPlaceAsync(null, "Other", "Every day"));
    }
}
