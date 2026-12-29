using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Implementations;
using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>No bag of the wrong group, without its tests or past its date reaches a patient.</summary>
public class BloodSafetyTests
{
    private readonly ApplicationDbContext _db = new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private int _bag;

    public BloodSafetyTests()
    {
        foreach (var id in new[] { 1, 2 })
            _db.Patients.Add(new Patient { Id = id, PatientId = $"P-{id}", FirstName = "Synthetic", LastName = $"{id}", Email = $"{id}@test.local", Phone = "0", Gender = "Other", IsActive = true });
        foreach (var role in new[] { "Doctor", "Nurse", "LabTechnician" })
        {
            _db.Set<IdentityRole>().Add(new IdentityRole(role) { Id = role });
            _db.Users.Add(new ApplicationUser { Id = "user-" + role, UserName = role, IsActive = true });
            _db.UserRoles.Add(new IdentityUserRole<string> { UserId = "user-" + role, RoleId = role });
        }
        _db.SaveChanges();
    }

    private BloodSafetyService As(string role)
    {
        var store = new ClinicalStore(_db, new ClinicalSafetyTests.Person(role), ClinicalSafetyTests.Silent.Of<IAuditService>(), ClinicalSafetyTests.Silent.Of<ISystemNotificationService>());
        return new BloodSafetyService(store, new ChartService(store, new DecisionSupportService(store)));
    }

    private Task<BloodUnit> Bag(string group, string component = BloodUnit.RedCells, int days = 10) =>
        As("LabTechnician").AddUnitAsync(new BloodUnit { BagNumber = "B" + ++_bag, BloodGroup = group, Component = component, ExpiresOn = DateTime.Today.AddDays(days) }, false);

    private async Task Group(string group, int patient = 1)
    {
        var test = await As("LabTechnician").AddGroupTestAsync(patient, "S1", group, "Negative");
        Assert.True(await As("Pathologist").ConfirmGroupTestAsync(test.Id, group));
    }

    private Task<BloodCrossMatch> Match(BloodUnit bag, int patient = 1, string result = "Compatible") => As("LabTechnician").CrossMatchAsync(patient, bag.Id, "S1", DateTime.Now, result);
    private Task<List<BloodTransfusion>> Issue(BloodUnit bag, string role = "Nurse", bool emergency = false, string? reason = null, int patient = 1) => As(role).IssueAsync(patient, new[] { bag.Id }, "Ward", null, emergency, reason);
    private static async Task Refused(string part, Func<Task> work) => Assert.Contains(part, (await Assert.ThrowsAsync<ClinicalException>(work)).Message);
    private BloodInventory Stock(string group) => _db.BloodInventories.Single(b => b.BloodGroup == group);

    // Rows: the patient. Text: the groups of the bags that suit.
    [Theory]
    [InlineData(BloodUnit.RedCells, "O-", "O-")]
    [InlineData(BloodUnit.RedCells, "O+", "O- O+")]
    [InlineData(BloodUnit.RedCells, "A-", "O- A-")]
    [InlineData(BloodUnit.RedCells, "A+", "O- O+ A- A+")]
    [InlineData(BloodUnit.RedCells, "B-", "O- B-")]
    [InlineData(BloodUnit.RedCells, "B+", "O- O+ B- B+")]
    [InlineData(BloodUnit.RedCells, "AB-", "O- A- B- AB-")]
    [InlineData(BloodUnit.RedCells, "AB+", "O- O+ A- A+ B- B+ AB- AB+")]
    [InlineData(BloodUnit.RedCells, null, "O-")]
    [InlineData(BloodUnit.WholeBlood, "A+", "A- A+")]
    [InlineData(BloodUnit.WholeBlood, "AB-", "AB-")]
    [InlineData(BloodUnit.WholeBlood, null, "")]
    [InlineData(BloodUnit.Plasma, "O-", "O- O+ A- A+ B- B+ AB- AB+")]
    [InlineData(BloodUnit.Plasma, "A+", "A- A+ AB- AB+")]
    [InlineData(BloodUnit.Plasma, "B-", "B- B+ AB- AB+")]
    [InlineData(BloodUnit.Plasma, "AB+", "AB- AB+")]
    [InlineData(BloodUnit.Plasma, null, "AB- AB+")]
    [InlineData(BloodUnit.Platelets, "A-", "A- AB-")]
    [InlineData(BloodUnit.Platelets, null, "AB-")]
    [InlineData("Unknown", "AB+", "")]
    public void OnlyFittingGroups_Suit(string component, string? patient, string suits) =>
        Assert.Equal(suits, string.Join(" ", BloodRules.Groups.Where(g => BloodRules.Suits(component, g, patient))));

    [Fact]
    public async Task WithoutTestedGroup_NothingIsIssued_AndTheRegisteredGroupDoesNotCount()
    {
        (await _db.Patients.FindAsync(1))!.BloodGroup = "O-"; await _db.SaveChangesAsync();
        var bag = await Bag("O-");
        await Refused("not tested and confirmed", () => Issue(bag));
        await Refused("not tested and confirmed", () => Match(bag));
        Assert.Empty(_db.BloodIssues); Assert.Empty(_db.Bills);
    }

    [Fact]
    public async Task WrongGroup_IsRefused_AlsoInAnEmergency()
    {
        await Group("O+"); var bag = await Bag("A+");
        await Refused("does not suit", () => Match(bag));
        await Refused("does not suit a patient of group O+", () => Issue(bag));
        await Refused("does not suit a patient of group O+", () => Issue(bag, "Doctor", true, "Bleeding"));
        Assert.Equal(1, Stock("A+").UnitsAvailable);
    }

    [Fact]
    public async Task RedCells_NeedACrossMatch_PlasmaDoesNot()
    {
        await Group("A+"); var bag = await Bag("A+");
        await Refused("no valid cross-match", () => Issue(bag));
        await Match(bag);
        Assert.Equal((1, 1), (Stock("A+").UnitsAvailable, Stock("A+").UnitsReserved));
        await Refused("kept for another patient", () => Issue(bag, patient: 2));
        await Issue(bag);
        Assert.Equal((0, 0), (Stock("A+").UnitsAvailable, Stock("A+").UnitsReserved));
        Assert.Equal("Compatible", _db.BloodIssues.Single().CrossMatchStatus);
        Assert.Equal(1500m, _db.Bills.Single().TotalAmount);
        await Refused("Issued", () => Issue(bag));
        await Issue(await Bag("AB+", BloodUnit.Plasma));
    }

    [Fact]
    public async Task IncompatibleBag_IsNeverGiven()
    {
        await Group("O-"); var bag = await Bag("O-");
        await Match(bag, result: "Incompatible");
        await Refused("found incompatible", () => Issue(bag));
        await Refused("found incompatible", () => Issue(bag, "Doctor", true, "Bleeding"));
    }

    [Fact]
    public async Task OldCrossMatch_NoLongerCounts_AndTheBagIsFreeAgain()
    {
        await Group("A+"); var bag = await Bag("A+");
        var match = await Match(bag);
        match.ValidUntil = DateTime.Now.AddMinutes(-1); await _db.SaveChangesAsync();
        await Refused("no valid cross-match", () => Issue(bag));
        Assert.Equal(BloodUnit.Available, bag.Status); Assert.Equal(0, Stock("A+").UnitsReserved);
        await Refused("too old", () => As("LabTechnician").CrossMatchAsync(1, bag.Id, "S1", DateTime.Now.AddHours(-73), "Compatible"));
    }

    [Fact]
    public async Task ExpiredBag_IsRefusedEverywhere()
    {
        await Refused("expired", () => Bag("A+", days: -1));
        await Group("A+"); var bag = await Bag("A+"); await Match(bag);
        bag.ExpiresOn = DateTime.Today.AddDays(-1); await _db.SaveChangesAsync();
        await Refused("expired", () => Issue(bag));
        await Refused("expired", () => Issue(bag, "Doctor", true, "Bleeding"));
        bag.ExpiresOn = DateTime.Today; await _db.SaveChangesAsync();
        Assert.Single(await Issue(bag));
    }

    [Fact]
    public async Task EmergencyRelease_NeedsADoctorAndAReason_AndUniversalBlood()
    {
        var universal = await Bag("O-"); var other = await Bag("O+");
        await Refused("Only a doctor", () => Issue(universal, "Nurse", true, "Bleeding"));
        await Refused("is needed", () => Issue(universal, "Doctor", true, " "));
        await Refused("does not suit every patient", () => Issue(other, "Doctor", true, "Bleeding"));
        var given = (await Issue(universal, "Doctor", true, "Bleeding")).Single();
        Assert.True(given.EmergencyRelease); Assert.Equal("Emergency release", _db.BloodIssues.Single().CrossMatchStatus);
    }

    [Fact]
    public async Task BloodGroup_NeedsASecondPerson_AndTheSameResult()
    {
        var test = await As("LabTechnician").AddGroupTestAsync(1, "S1", "A+", "Negative");
        await Refused("second person", () => As("LabTechnician").ConfirmGroupTestAsync(test.Id, "A+"));
        await Refused("Only the laboratory", () => As("Nurse").ConfirmGroupTestAsync(test.Id, "A+"));
        Assert.False(await As("Pathologist").ConfirmGroupTestAsync(test.Id, "B+"));
        Assert.Null(await As("Nurse").ConfirmedGroupAsync(1));
        // Even a new, agreeing test does not clear the doubt until the pathologist has settled the old one.
        await Group("A+"); var bag = await Bag("A+");
        await Refused("differ", () => Match(bag));
        await Refused("Only a pathologist", () => As("LabTechnician").WithdrawGroupTestAsync(test.Id, "Mixed up"));
        await As("Pathologist").WithdrawGroupTestAsync(test.Id, "Mixed up");
        await Match(bag);
        Assert.Equal("A+", (await _db.Patients.FindAsync(1))!.BloodGroup);
    }

    [Fact]
    public async Task ResultUnlikeTheEarlierGroup_PutsTheGroupInDoubt()
    {
        await Group("A+"); var bag = await Bag("A+"); await Match(bag);
        var test = await As("LabTechnician").AddGroupTestAsync(1, "S2", "B+", "Negative");
        Assert.False(await As("Pathologist").ConfirmGroupTestAsync(test.Id, "B+"));
        await Refused("differ", () => Issue(bag));
        Assert.Equal("A+", (await _db.Patients.FindAsync(1))!.BloodGroup);
    }

    [Fact]
    public async Task WithdrawnGroup_FreesTheKeptBags()
    {
        await Group("A+"); var bag = await Bag("A+"); await Match(bag);
        await As("Pathologist").WithdrawGroupTestAsync(_db.BloodGroupTests.Single().Id, "Wrong sample");
        Assert.Equal(BloodUnit.Available, bag.Status);
        await Refused("not tested and confirmed", () => Issue(bag));
    }

    [Fact]
    public async Task Start_ComparesPatientBagAndSecondPerson()
    {
        await Group("A+"); var bag = await Bag("A+"); await Match(bag); var t = (await Issue(bag)).Single();
        await Refused("patient number", () => As("Nurse").StartAsync(t.Id, "P-2", bag.BagNumber, "user-Doctor"));
        await Refused("bag number", () => As("Nurse").StartAsync(t.Id, "P-1", "B99", "user-Doctor"));
        await Refused("second doctor or nurse", () => As("Nurse").StartAsync(t.Id, "P-1", bag.BagNumber, "user-Nurse"));
        await Refused("second doctor or nurse", () => As("Nurse").StartAsync(t.Id, "P-1", bag.BagNumber, "user-LabTechnician"));
        await Refused("Only a doctor or a nurse", () => As("LabTechnician").StartAsync(t.Id, "P-1", bag.BagNumber, "user-Doctor"));
        await As("Nurse").StartAsync(t.Id, " p-1 ", bag.BagNumber.ToLowerInvariant(), "user-Doctor");
        Assert.Equal((BloodTransfusion.Running, "Doctor"), (t.Status, t.CheckedBy));
        await Refused("was not started can", () => As("LabTechnician").ReturnAsync(t.Id, true, "Not needed"));
        await As("Nurse").EndAsync(t.Id, 280, false, null);
        Assert.Equal((BloodTransfusion.Completed, BloodUnit.Transfused), (t.Status, bag.Status));
    }

    [Fact]
    public async Task GroupInDoubtAfterTheIssue_StopsTheStart()
    {
        await Group("A+"); var bag = await Bag("A+"); await Match(bag); var t = (await Issue(bag)).Single();
        await As("Pathologist").WithdrawGroupTestAsync(_db.BloodGroupTests.Single().Id, "Wrong sample");
        await Refused("STOP", () => As("Nurse").StartAsync(t.Id, "P-1", bag.BagNumber, "user-Doctor"));
    }

    [Fact]
    public async Task ReturnedBag_IsUsedAgainOnlyWhenKeptCool()
    {
        await Group("A+"); var bag = await Bag("A+");
        await Match(bag); var first = (await Issue(bag)).Single();
        await As("LabTechnician").ReturnAsync(first.Id, true, "Operation cancelled");
        Assert.Equal((BloodUnit.Available, 1), (bag.Status, Stock("A+").UnitsAvailable));
        await Refused("no valid cross-match", () => Issue(bag));
        await Match(bag); var second = (await Issue(bag)).Single();
        await As("LabTechnician").ReturnAsync(second.Id, false, "Left on the ward");
        Assert.Equal((BloodUnit.Discarded, 0), (bag.Status, Stock("A+").UnitsAvailable));
    }

    [Fact]
    public async Task Reaction_StopsTheTransfusion_AndHoldsFurtherBlood()
    {
        await Group("A+"); var bag = await Bag("A+"); await Match(bag); var t = (await Issue(bag)).Single();
        await Refused("not started", () => As("Nurse").ReportReactionAsync(t.Id, "Mild", "Fever", "Stopped", DateTime.Now, 50));
        await As("Nurse").StartAsync(t.Id, "P-1", bag.BagNumber, "user-Doctor");
        var next = await Bag("A+"); await Match(next);
        var reaction = await As("Nurse").ReportReactionAsync(t.Id, "Severe", "Fever", "Stopped, doctor called", DateTime.Now, 50);
        Assert.Equal((BloodTransfusion.Stopped, 50), (t.Status, t.VolumeGivenMl));
        await Refused("not investigated", () => Issue(next));
        await Refused("Only a doctor or a pathologist", () => As("Nurse").CloseReactionAsync(reaction.Id, "Harmless"));
        await As("Doctor").CloseReactionAsync(reaction.Id, "No haemolysis");
        await Issue(next);
    }

    [Fact]
    public async Task CountedStock_AndBags_StayTogether()
    {
        _db.BloodInventories.Add(new BloodInventory { BloodGroup = "A+", UnitsAvailable = 2 }); await _db.SaveChangesAsync();
        var counted = new BloodUnit { BagNumber = "C1", BloodGroup = "A+", ExpiresOn = DateTime.Today.AddDays(5) };
        await As("Staff").AddUnitAsync(counted, true);
        Assert.Equal(2, Stock("A+").UnitsAvailable);
        await Refused("in the list already", () => As("Staff").AddUnitAsync(counted, true));
        counted.BagNumber = "C2"; await As("Staff").AddUnitAsync(counted, true);
        counted.BagNumber = "C3"; await Refused("has its bag already", () => As("Staff").AddUnitAsync(counted, true));
        await Assert.ThrowsAsync<ArgumentException>(() => new BloodBankService(_db).UpsertInventoryAsync("A+", 1, 5));
        await Refused("Only the blood bank", () => As("Nurse").DiscardUnitAsync(_db.BloodUnits.First().Id, "Damaged"));
        await As("Staff").DiscardUnitAsync(_db.BloodUnits.First().Id, "Damaged");
        Assert.Equal(1, Stock("A+").UnitsAvailable);
    }
}
