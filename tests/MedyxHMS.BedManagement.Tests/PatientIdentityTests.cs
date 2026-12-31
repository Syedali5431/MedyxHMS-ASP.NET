using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>One person, one record: similar people are found, and a merge loses nothing and can be taken back.</summary>
public class PatientIdentityTests
{
    private readonly ApplicationDbContext _db = new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private static readonly DateTime Born = new(1980, 3, 14);

    private PatientIdentityService As(string role = "Admin")
    {
        _db.ChangeTracker.Clear();
        var store = new ClinicalStore(_db, new ClinicalSafetyTests.Person(role), ClinicalSafetyTests.Silent.Of<IAuditService>(), ClinicalSafetyTests.Silent.Of<ISystemNotificationService>());
        return new PatientIdentityService(store, new DecisionSupportService(store));
    }

    private Patient Add(string first, string last, DateTime? born = null, string phone = "", string email = "", Action<Patient>? more = null)
    {
        var p = new Patient { PatientId = "P" + (_db.Patients.Count() + 1), FirstName = first, LastName = last, DateOfBirth = born ?? Born, Phone = phone, Email = email, Gender = "Female", IsActive = true };
        more?.Invoke(p);
        _db.Patients.Add(p); _db.SaveChanges();
        return p;
    }

    private static async Task Refused(string part, Func<Task> work) => Assert.Contains(part, (await Assert.ThrowsAsync<ClinicalException>(work)).Message);
    private Patient Now(int id) => _db.Patients.AsNoTracking().Single(p => p.Id == id);

    // ── Comparison ──
    [Theory]
    [InlineData("Maria", "Lopez", "1980-03-14", "", "Same name and birth date")]
    [InlineData("MARÍA", "López", "1980-03-14", "", "Same name and birth date")]          // accents and capital letters
    [InlineData("Lopez", "Maria", "1980-03-14", "", "Same name and birth date")]          // names exchanged
    [InlineData("Maria", "Lopes", "1980-03-14", "", "Similar name, same birth date")]     // typing error
    [InlineData("Mar", "Lopez", "1980-03-14", "", "Similar name, same birth date")]       // short form
    [InlineData("Maria", "Lopez", "1980-04-13", "", null)]                                // two parts of the date differ
    [InlineData("Maria", "Lopez", "1980-03-15", "", "Same name, one digit of the birth date differs")]
    [InlineData("Maria", "Lopez", "1984-03-14", "", "Same name, one digit of the birth date differs")]
    [InlineData("Maria", "Lopez", "1979-03-14", "", null)]                                // another year is no typing error
    [InlineData("Maria", "Lopez", "1955-07-01", "+61 412 345 678", "Same name and phone, other birth date")]
    [InlineData("Ana", "Lopez", "1980-03-14", "0412 345 678", "Same birth date and phone, other name")] // twins
    [InlineData("Pedro", "Lopez", "1955-07-01", "0412 345 678", null)]                    // a family shares a phone
    [InlineData("Maria", "Lopez", "1955-07-01", "", null)]                                // a common name alone says nothing
    [InlineData("John", "Miller", "1980-03-14", "", null)]                                // a birthday alone says nothing
    public void Compare_FindsThePersonAndNotTheFamily(string first, string last, string born, string phone, string? why)
    {
        var known = new PatientKey(1, "P1", "Maria", "Lopez", Born, "", "0412345678", "");
        var match = PatientMatch.Compare(known, new PatientKey(2, "P2", first, last, DateTime.Parse(born), "", phone, ""));
        if (why == null) Assert.Null(match); else Assert.StartsWith(why, match!.Value.Why);
    }

    [Theory]
    [InlineData("0000000000")]
    [InlineData("123")]
    [InlineData("n/a")]
    public void NoRealPhone_ConnectsNobody(string phone) => Assert.Equal("", PatientMatch.Phone(phone));

    /// <summary>V81: a booking on the website went to the record of whoever in the family had the same phone.</summary>
    [Theory]
    [InlineData("Pedro", "Lopez", 2)]
    [InlineData("maria", "lopez", 1)]
    [InlineData("Pedr", "Lopez", 2)]
    [InlineData("Luisa", "Lopez", null)]
    public void BookingFromTheWebsite_GoesToThePersonAndNotToTheFamily(string first, string last, int? id) =>
        Assert.Equal(id, PatientMatch.Named(new[] { new Patient { Id = 1, FirstName = "Maria", LastName = "Lopez" }, new Patient { Id = 2, FirstName = "Pedro", LastName = "Lopez" } }, first, last)?.Id);

    [Fact]
    public void DayAndMonthExchanged_IsSeen() => Assert.True(PatientMatch.NearDate(new DateTime(1980, 3, 4), new DateTime(1980, 4, 3)));

    [Fact]
    public async Task AtRegistration_TheRecordIsFound_ClosedOnesAreNot()
    {
        var maria = Add("Maria", "Lopez", phone: "0412 345 678");
        Add("Maria", "Lopez", more: p => p.IsActive = false);
        Add("Pedro", "Garcia", new DateTime(1990, 1, 1));
        var found = await As("Receptionist").FindAsync("maria", "lopez", Born, "+61412345678", "");
        Assert.Equal(maria.Id, Assert.Single(found).Patient.Id);
        Assert.Empty(await As("Receptionist").FindAsync("Someone", "Else", new DateTime(2001, 2, 3), "0499 111 222", "x@test.local"));
    }

    [Fact]
    public async Task List_ShowsEachPairOnce_AndNotAfterTheDecision()
    {
        var a = Add("Maria", "Lopez", phone: "0412345678", email: "m@test.local"); var b = Add("Maria", "Lopez", phone: "0412345678", email: "m@test.local");
        var pair = Assert.Single(await As().PairsAsync());
        Assert.Equal((a.Id, b.Id, PatientMatch.Strong), (pair.First.Id, pair.Second.Id, pair.Strength));
        await Refused("A reason", () => As().NotSameAsync(b.Id, a.Id, " "));
        await As().NotSameAsync(b.Id, a.Id, "Mother and daughter"); await As().NotSameAsync(a.Id, b.Id, "Again");
        Assert.Empty(await As().PairsAsync());
        Assert.Single(_db.NotSamePatients);
    }

    /// <summary>The quick look by letters must not hide a pair that the exact comparison would find.</summary>
    [Theory]
    [InlineData("Maria", "Lopez", "Mariya", "Lopes")]
    [InlineData("Jo", "Fitzwilliam", "Josephine", "Fitzwilliam")]
    [InlineData("Zoë", "Müller", "Muller", "Zoe")]
    [InlineData("Анна", "Петрова", "Анна", "Петрова")]
    public async Task List_FindsWhatTheComparisonFinds(string firstA, string lastA, string firstB, string lastB)
    {
        Add(firstA, lastA); Add(firstB, lastB); Add("Other", "Person");
        Assert.Single(await As().PairsAsync());
    }

    // ── Merge ──
    [Fact]
    public async Task OnlyAnAdministrator_WithReasonAndComparison()
    {
        var a = Add("Maria", "Lopez"); var b = Add("Maria", "Lopez");
        foreach (var role in new[] { "Doctor", "Nurse", "Receptionist" }) await Refused("Only an administrator", () => As(role).MergeAsync(a.Id, b.Id, "Same", true));
        await Refused("compared both", () => As().MergeAsync(a.Id, b.Id, "Same", false));
        await Refused("A reason", () => As().MergeAsync(a.Id, b.Id, "", true));
        await Refused("two different", () => As().MergeAsync(a.Id, a.Id, "Same", true));
        Assert.True(Now(b.Id).IsActive); Assert.Empty(_db.PatientMerges);
    }

    /// <summary>Also a module that is added next year: one record of every kind that names a patient goes along and comes back.</summary>
    [Fact]
    public async Task EveryKindOfRecord_IsMoved_AndComesBack()
    {
        var a = Add("Maria", "Lopez"); var b = Add("Maria", "Lopez");
        var links = PatientIdentityService.LinksOf(_db.Model).ToList();
        Assert.True(links.Count >= 50, $"{links.Count} kinds");
        // Every column with "PatientId" in its name is either moved or treated apart.
        var missed = _db.Model.GetEntityTypes().Where(e => e.ClrType != typeof(Patient) && !PatientIdentityService.TreatedApart.Contains(e.ClrType) && e.GetViewName() == null)
            .SelectMany(e => e.GetProperties().Where(p => p.Name.Contains("PatientId") && p.ClrType != typeof(string)).Select(p => (e, p)))
            .Where(x => !links.Any(l => l.Entity == x.e && l.Column == x.p)).Select(x => $"{x.e.ClrType.Name}.{x.p.Name}").ToList();
        Assert.Empty(missed);
        Assert.All(links, l => Assert.Contains(Assert.Single(l.Entity.FindPrimaryKey()!.Properties).ClrType, new[] { typeof(int), typeof(long) }));

        foreach (var (entity, column) in links)
        {
            var row = Activator.CreateInstance(entity.ClrType)!;
            foreach (var p in entity.GetProperties().Where(p => !p.IsNullable && p.PropertyInfo?.CanWrite == true && p.PropertyInfo.GetValue(row) == null))
                p.PropertyInfo!.SetValue(row, p.ClrType == typeof(string) ? "x" : p.ClrType == typeof(byte[]) ? Array.Empty<byte>() : Activator.CreateInstance(p.ClrType));
            column.PropertyInfo!.SetValue(row, b.Id);
            if (row is BloodTransfusion bag) bag.Status = BloodTransfusion.Completed; // blood on its way forbids a merge
            _db.Add(row);
        }
        await _db.SaveChangesAsync();
        var merge = await As().MergeAsync(a.Id, b.Id, "Same person", true);
        Assert.Equal(0, await As().LateCountAsync(b.Id));
        Assert.True(merge.MovedCount >= links.Count);
        Assert.False(Now(b.Id).IsActive);
        Assert.Equal(a.Id, await PatientIdentityService.KeptIdAsync(_db, b.Id));

        await As().UndoAsync(merge.Id, "Two people after all");
        var stayed = (await As().PreviewAsync(a.Id, b.Id)).Counts.Where(c => c.Kept > 0).Select(c => c.Title).ToList();
        Assert.True(stayed.All(t => t == "Bed event"), string.Join(", ", stayed)); // the history of the bed keeps that its patient changed
        Assert.True(await As().LateCountAsync(b.Id) >= links.Count);
        Assert.True(Now(b.Id).IsActive);
        Assert.Empty(await As().PairsAsync());
        await Refused("taken back already", () => As().UndoAsync(merge.Id, "Again"));
    }

    [Fact]
    public async Task EmptyFields_AreFilled_AllergiesJoined_AndUndoRestoresThem()
    {
        var a = Add("Maria", "Lopez", more: p => { p.City = "Perth"; p.Allergies = "None"; p.MedicalHistory = "Asthma"; });
        var b = Add("Maria", "Lopez", phone: "0412345678", more: p => { p.Address = "1 Test St"; p.City = "Sydney"; p.Allergies = "Penicillin"; p.MedicalHistory = "Diabetes"; p.BloodGroup = "A+"; p.LastVisitDate = DateTime.Today; });
        var merge = await As().MergeAsync(a.Id, b.Id, "Same person", true);
        var kept = Now(a.Id);
        Assert.Equal(("0412345678", "Penicillin", "Asthma\nDiabetes", "A+"), (kept.Phone, kept.Allergies, kept.MedicalHistory, kept.BloodGroup));
        Assert.Equal(("", "Perth"), (kept.Address, kept.City)); // no mix of two addresses
        Assert.Equal(DateTime.Today, kept.LastVisitDate);
        (await _db.Patients.SingleAsync(p => p.Id == a.Id)).Phone = "0499999999"; await _db.SaveChangesAsync(); // corrected by hand since then
        await As().UndoAsync(merge.Id, "Two people");
        kept = Now(a.Id);
        Assert.Equal(("0499999999", "None", "Asthma", ""), (kept.Phone, kept.Allergies, kept.MedicalHistory, kept.BloodGroup));
    }

    [Fact]
    public async Task SameAllergyInBoth_StaysTwice_WithoutBreakingTheRule()
    {
        var a = Add("Maria", "Lopez"); var b = Add("Maria", "Lopez");
        foreach (var p in new[] { a, b })
        {
            var allergy = new PatientAllergy { PatientId = p.Id, Substance = "Penicillin", Severity = "Severe" };
            _db.Add(new PatientAllergyReview { PatientAllergy = allergy, PatientId = p.Id, SubstanceKey = "penicillin" });
        }
        await _db.SaveChangesAsync();
        await As().MergeAsync(a.Id, b.Id, "Same person", true);
        var keys = _db.PatientAllergyReviews.AsNoTracking().Where(r => r.PatientId == a.Id && r.IsActive).Select(r => r.SubstanceKey).ToList();
        Assert.Equal(2, keys.Distinct().Count());
        Assert.Equal(2, _db.PatientAllergies.Count(x => x.PatientId == a.Id && x.Status == "Active"));
    }

    [Fact]
    public async Task MedicineOfOneRecord_AndAllergyOfTheOther_RaiseAnAlert()
    {
        var a = Add("Maria", "Lopez"); var b = Add("Maria", "Lopez", more: p => p.Allergies = "Penicillin");
        _db.MedicationOrders.Add(new MedicationOrder { PatientId = a.Id, MedicineName = "Penicillin V 500 mg", GenericName = "penicillin", Status = MedicationOrder.Active }); await _db.SaveChangesAsync();
        await As().MergeAsync(a.Id, b.Id, "Same person", true);
        Assert.Contains(_db.ClinicalAlerts.AsNoTracking().ToList(), x => x.PatientId == a.Id && x.AlertType == "Allergy");
    }

    // ── What forbids a merge ──
    [Fact]
    public async Task DifferentTestedBloodGroups_AreTwoPeople()
    {
        var a = Add("Maria", "Lopez"); var b = Add("Maria", "Lopez");
        _db.BloodGroupTests.AddRange(new BloodGroupTest { PatientId = a.Id, BloodGroup = "A+", Status = BloodGroupTest.Confirmed, ConfirmedAt = DateTime.Now }, new BloodGroupTest { PatientId = b.Id, BloodGroup = "O-", Status = BloodGroupTest.Confirmed, ConfirmedAt = DateTime.Now });
        await _db.SaveChangesAsync();
        await Refused("different blood groups", () => As().MergeAsync(a.Id, b.Id, "Same", true));
        Assert.True(Now(b.Id).IsActive);
    }

    [Fact]
    public async Task OpenStays_OpenEmergencyVisits_IssuedBlood_AndOtherIdentifiers_ForbidIt()
    {
        var a = Add("Maria", "Lopez"); var b = Add("Maria", "Lopez");
        IPDAdmission Stay(int p) => new() { PatientId = p, Status = "Admitted" };
        async Task Blocked(string part, params object[] rows)
        {
            _db.AddRange(rows); await _db.SaveChangesAsync();
            await Refused(part, () => As().MergeAsync(a.Id, b.Id, "Same", true));
            _db.RemoveRange(rows); await _db.SaveChangesAsync();
        }
        await Blocked("open hospital stay", Stay(a.Id), Stay(b.Id));
        await Blocked("open emergency visit", new EmergencyVisit { PatientId = a.Id, VisitNumber = "E1" }, new EmergencyVisit { PatientId = b.Id, VisitNumber = "E2" });
        await Blocked("bag of blood is issued", new BloodTransfusion { PatientId = b.Id, BloodUnitId = 1, Status = BloodTransfusion.Issued });
        await Blocked("healthcare identifiers", new PatientNationalDetail { PatientId = a.Id, Ihi = "1" }, new PatientNationalDetail { PatientId = b.Id, Ihi = "2" });
        await As().MergeAsync(a.Id, b.Id, "Same", true);
    }

    [Fact]
    public async Task NationalDetails_GoAlong_AndComeBack()
    {
        var a = Add("Maria", "Lopez"); var b = Add("Maria", "Lopez");
        _db.PatientNationalDetails.AddRange(new PatientNationalDetail { PatientId = a.Id, Pronouns = "mine" }, new PatientNationalDetail { PatientId = b.Id, Ihi = "800360", MedicareNumber = "2", Pronouns = "other" }); await _db.SaveChangesAsync();
        var merge = await As().MergeAsync(a.Id, b.Id, "Same", true);
        PatientNationalDetail Of(int id) => _db.PatientNationalDetails.AsNoTracking().Single(n => n.PatientId == id);
        Assert.Equal(("800360", "2", "mine"), (Of(a.Id).Ihi, Of(a.Id).MedicareNumber, Of(a.Id).Pronouns)); Assert.Equal("", Of(b.Id).Ihi);
        await As().UndoAsync(merge.Id, "Two people");
        Assert.Equal(("", ""), (Of(a.Id).Ihi, Of(a.Id).MedicareNumber)); Assert.Equal("800360", Of(b.Id).Ihi);
    }

    // ── Portal accounts and apps ──
    [Fact]
    public async Task PortalAccount_MovesOrIsSwitchedOff_AndAppsLoseTheirAccess()
    {
        foreach (var id in new[] { "u1", "u2" }) _db.Users.Add(new ApplicationUser { Id = id, UserName = id, IsActive = true, SecurityStamp = "old" });
        var a = Add("Maria", "Lopez"); var b = Add("Maria", "Lopez", more: p => p.UserId = "u1"); var c = Add("Maria", "Lopez", more: p => p.UserId = "u2");
        _db.FhirAppSessions.Add(new FhirAppSession { PatientId = b.Id, UserId = "d", CodeHash = "h", ExpiresAt = DateTime.Now.AddHours(1) }); await _db.SaveChangesAsync();
        await As().MergeAsync(a.Id, b.Id, "Same", true);
        Assert.Equal("u1", Now(a.Id).UserId); Assert.True(string.IsNullOrEmpty(Now(b.Id).UserId));
        Assert.NotNull(_db.FhirAppSessions.AsNoTracking().Single().EndedAt);
        var second = await As().MergeAsync(a.Id, c.Id, "Same", true);
        var off = _db.Users.AsNoTracking().Single(u => u.Id == "u2");
        Assert.False(off.IsActive); Assert.NotEqual("old", off.SecurityStamp); Assert.Equal("u1", Now(a.Id).UserId);
        await As().UndoAsync(second.Id, "Two people");
        Assert.True(_db.Users.AsNoTracking().Single(u => u.Id == "u2").IsActive);
    }

    // ── Chains and late records ──
    [Fact]
    public async Task OldNumbers_LeadToTheNewestRecord_AndGoBackInOrder()
    {
        var a = Add("Maria", "Lopez"); var b = Add("Maria", "Lopez"); var c = Add("Maria", "Lopez");
        _db.Appointments.Add(new Appointment { PatientId = a.Id, Status = "Completed" }); await _db.SaveChangesAsync();
        var first = await As().MergeAsync(b.Id, a.Id, "Same", true); var second = await As().MergeAsync(c.Id, b.Id, "Same", true);
        Assert.Equal(c.Id, await PatientIdentityService.KeptIdAsync(_db, a.Id));
        Assert.Equal(c.Id, _db.Appointments.AsNoTracking().Single().PatientId);
        await Refused("not active", () => As().MergeAsync(b.Id, c.Id, "Back", true));
        await Refused("Take that merge back first", () => As().UndoAsync(first.Id, "Wrong"));
        await As().UndoAsync(second.Id, "Wrong");
        Assert.Equal(b.Id, await PatientIdentityService.KeptIdAsync(_db, a.Id));
        Assert.Equal(b.Id, _db.Appointments.AsNoTracking().Single().PatientId);
        await As().UndoAsync(first.Id, "Wrong");
        Assert.Equal(a.Id, _db.Appointments.AsNoTracking().Single().PatientId);
    }

    [Fact]
    public async Task RecordsAfterTheMerge_LateOnesAreMoved_NewOnesStayOnUndo()
    {
        var a = Add("Maria", "Lopez"); var b = Add("Maria", "Lopez");
        var merge = await As().MergeAsync(a.Id, b.Id, "Same", true);
        _db.Appointments.AddRange(new Appointment { PatientId = b.Id, Notes = "late" }, new Appointment { PatientId = a.Id, Notes = "new" }); await _db.SaveChangesAsync();
        Assert.Equal(1, await As().LateCountAsync(b.Id));
        Assert.Equal(1, await As().MoveLateAsync(merge.Id));
        Assert.Equal(0, await As().LateCountAsync(b.Id));
        await As().UndoAsync(merge.Id, "Two people");
        Assert.Equal(b.Id, _db.Appointments.AsNoTracking().Single(x => x.Notes == "late").PatientId);
        Assert.Equal(a.Id, _db.Appointments.AsNoTracking().Single(x => x.Notes == "new").PatientId);
    }

    [Fact]
    public async Task ClosedRecord_CannotBeWrittenToInTheChart()
    {
        var a = Add("Maria", "Lopez"); var b = Add("Maria", "Lopez");
        await As().MergeAsync(a.Id, b.Id, "Same", true);
        _db.ChangeTracker.Clear();
        var store = new ClinicalStore(_db, new ClinicalSafetyTests.Person("Doctor"), ClinicalSafetyTests.Silent.Of<IAuditService>(), ClinicalSafetyTests.Silent.Of<ISystemNotificationService>());
        await Refused("merged into P1", () => new ChartService(store, new DecisionSupportService(store)).AddAllergyAsync(b.Id, "Latex", "Other", "", "Mild"));
    }
}
