using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Implementations;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Xunit;
using World = MedyxHMS.BedManagement.Tests.ClinicalSafetyTests.World;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Order of the waiting list, offers of free times, and SMS that go only to patients who agreed.</summary>
public class WaitingListTests
{
    public sealed class Phone : ISmsNotificationProvider
    {
        public List<(string To, string Text)> Sent { get; } = new();
        public int Tried { get; private set; }
        public string Works { get; set; } = "yes";
        public Task<bool> SendAsync(string toPhone, string message)
        {
            Tried++;
            if (Works == "broken") throw new HttpRequestException("No line");
            if (Works == "no") return Task.FromResult(false);
            Sent.Add((toPhone, message));
            return Task.FromResult(true);
        }
    }

    private static readonly DateTime Slot = DateTime.Today.AddDays(10).AddHours(9);
    private static Task<ClinicalException> Refused(Func<Task> work) => Assert.ThrowsAnyAsync<ClinicalException>(work);

    /// <summary>Department 1 with the doctors 1 and 2, department 2 with the doctor 3, patients 1 to 4.</summary>
    private static async Task<World> DeskAsync()
    {
        var w = new World("Receptionist");
        w.Db.Departments.AddRange(new Department { Id = 1, Name = "Testology", IsActive = true }, new Department { Id = 2, Name = "Otherology", IsActive = true });
        w.Db.Doctors.AddRange(new Doctor { Id = 1, FirstName = "Ann", LastName = "Test", DepartmentId = 1, IsActive = true }, new Doctor { Id = 2, FirstName = "Bob", LastName = "Test", DepartmentId = 1, IsActive = true }, new Doctor { Id = 3, FirstName = "Cy", LastName = "Test", DepartmentId = 2, IsActive = true });
        for (var i = 2; i <= 4; i++) w.Db.Patients.Add(new Patient { Id = i, PatientId = "P-TEST-" + i, FirstName = "Synthetic", LastName = "No" + i, Email = i + "@test.local", Phone = "0400 000 00" + i, Gender = "Other", IsActive = true, UserId = i == 2 ? "u2" : null });
        await w.Db.SaveChangesAsync();
        return w;
    }

    private static WaitingListInput Input(int patient, string urgency = "Routine", int? doctor = null, DateTime? seeBy = null, bool shortNotice = false, int department = 1) =>
        new() { PatientId = patient, DepartmentId = department, DoctorId = doctor, Urgency = urgency, SeeBy = seeBy, Reason = "Test reason", ShortNotice = shortNotice };

    private static async Task<int> AddAsync(World w, WaitingListInput input, int daysAgo = 0)
    {
        var entry = await w.Waiting.AddAsync(input);
        entry.AddedAt = DateTime.Now.AddDays(-daysAgo);
        await w.Db.SaveChangesAsync();
        return entry.Id;
    }

    private static WaitingListEntry Entry(World w, int id) => w.Db.WaitingListEntries.AsNoTracking().Include(e => e.Offers).Include(e => e.Events).Single(e => e.Id == id);
    private static async Task<int> OfferAsync(World w, int entry, DateTime? at = null, int doctor = 1, string? why = null, DateTime? until = null)
    {
        await w.Waiting.OfferAsync(entry, doctor, at ?? Slot, until, why);
        return w.Db.WaitingListOffers.Max(o => o.Id);
    }

    // ── The list ──
    [Fact]
    public async Task Order_IsUrgencyThenPassedDayThenLongestWait()
    {
        var w = await DeskAsync();
        var longWait = await AddAsync(w, Input(1), 30);
        var urgent = await AddAsync(w, Input(2, "Urgent"), 1);
        var late = await AddAsync(w, Input(3, seeBy: DateTime.Today.AddDays(1)), 5);
        var routine = await AddAsync(w, Input(4), 2);
        (await w.Db.WaitingListEntries.FindAsync(late))!.SeeBy = DateTime.Today.AddDays(-1);
        await w.Db.SaveChangesAsync();
        Assert.Equal(new[] { urgent, late, longWait, routine }, (await w.Waiting.CandidatesAsync(1, Slot)).Select(c => c.Entry.Id));
        Assert.True(Entry(w, late).IsLate);
        Assert.Equal(30, Entry(w, longWait).DaysWaited);
    }

    [Fact]
    public async Task Adding_RefusesWrongEntriesAndLeavesNothingBehind()
    {
        var w = await DeskAsync();
        w.Db.DeathRecords.Add(new DeathRecord { PatientId = 4 });
        await w.Db.SaveChangesAsync();
        await AddAsync(w, Input(1));
        await Refused(() => w.Waiting.AddAsync(Input(1)));                                             // twice
        await Refused(() => w.Waiting.AddAsync(Input(2, doctor: 3)));                                  // doctor of another department
        await Refused(() => w.Waiting.AddAsync(Input(2, department: 9)));
        await Refused(() => w.Waiting.AddAsync(Input(99)));
        await Refused(() => w.Waiting.AddAsync(Input(4)));                                             // has died
        await Refused(() => w.Waiting.AddAsync(Input(2, "Category 1")));                               // no invented classes
        await Refused(() => w.Waiting.AddAsync(Input(2, seeBy: DateTime.Today.AddDays(-1))));
        var noReason = Input(2); noReason.Reason = " ";
        await Refused(() => w.Waiting.AddAsync(noReason));
        await w.Db.SaveChangesAsync();
        Assert.Equal(1, await w.Db.WaitingListEntries.CountAsync());
        await AddAsync(w, Input(1, doctor: 2)); // the same patient may wait for one doctor as well
    }

    [Fact]
    public async Task Urgency_ChangesOnlyWithAReasonAndNotOverTheWorkOfAnotherPerson()
    {
        var w = await DeskAsync();
        var id = await AddAsync(w, Input(1));
        var seen = Entry(w, id).ChangedAt.Ticks;
        await Refused(() => w.Waiting.ChangeAsync(id, seen, Input(1, "Urgent")));
        var input = Input(1, "Urgent"); input.Why = "Doctor called";
        await w.Waiting.ChangeAsync(id, seen, input);
        Assert.Equal("Urgent", Entry(w, id).Urgency);
        Assert.Contains(Entry(w, id).Events, e => e.Text.Contains("Routine → Urgent") && e.Text.Contains("Doctor called"));
        await Refused(() => w.Waiting.ChangeAsync(id, seen, input));
    }

    [Fact]
    public async Task Removed_ComesBackWithTheOldDate()
    {
        var w = await DeskAsync();
        var id = await AddAsync(w, Input(1), 40);
        var offer = await OfferAsync(w, id);
        await Refused(() => w.Waiting.RemoveAsync(id, ""));
        await w.Waiting.RemoveAsync(id, "Moved away");
        Assert.Equal(WaitingListOffer.Withdrawn, w.Db.WaitingListOffers.Single(o => o.Id == offer).Status);
        Assert.Empty(await w.Waiting.CandidatesAsync(1, Slot));
        await w.Waiting.ReturnAsync(id, "Mistake");
        Assert.Equal(40, Entry(w, id).DaysWaited);
        await Refused(() => w.Waiting.ReturnAsync(id, "Again"));
    }

    // ── Who is next ──
    [Fact]
    public async Task Next_FitsTheDoctorTheNoticeAndTheDiary()
    {
        var w = await DeskAsync();
        var otherDoctor = await AddAsync(w, Input(1, "Urgent", doctor: 2), 9);
        var noShortNotice = await AddAsync(w, Input(2, "Urgent"), 9);
        var fits = await AddAsync(w, Input(3, shortNotice: true), 1);
        var busy = await AddAsync(w, Input(4, "Urgent", shortNotice: true), 9);
        var tomorrow = DateTime.Today.AddDays(1).AddHours(9);
        w.Db.Appointments.Add(new Appointment { PatientId = 4, DoctorId = 3, AppointmentDate = tomorrow, AppointmentTime = tomorrow.TimeOfDay, Status = "Scheduled" });
        await w.Db.SaveChangesAsync();
        var list = await w.Waiting.CandidatesAsync(1, tomorrow);
        Assert.DoesNotContain(list, c => c.Entry.Id == otherDoctor);
        Assert.Equal((fits, ""), (list[0].Entry.Id, list[0].Obstacle));
        Assert.Contains("short notice", list.Single(c => c.Entry.Id == noShortNotice).Obstacle);
        await Refused(() => w.Waiting.OfferAsync(busy, 1, tomorrow, null, "Wanted"));
        // Later there is time enough, and the urgent patients come first.
        Assert.Equal(noShortNotice, (await w.Waiting.CandidatesAsync(1, Slot))[0].Entry.Id);
    }

    [Fact]
    public async Task PassingOverAPatient_NeedsAReason()
    {
        var w = await DeskAsync();
        await AddAsync(w, Input(1, "Urgent"), 3);
        var second = await AddAsync(w, Input(2), 3);
        Assert.Contains("before this patient", (await Refused(() => w.Waiting.OfferAsync(second, 1, Slot, null, null))).Message);
        await OfferAsync(w, second, why: "First one did not answer the phone");
        Assert.Equal("First one did not answer the phone", w.Db.WaitingListOffers.Single().PassedOverReason);
    }

    // ── Offers ──
    [Fact]
    public async Task OfferedTime_IsKeptAndCanBeBookedByNobodyElse()
    {
        var w = await DeskAsync();
        var id = await AddAsync(w, Input(1));
        await AddAsync(w, Input(2));
        var offer = await OfferAsync(w, id);
        Assert.NotNull(await AppointmentSlots.WhyTakenAsync(w.Db, 1, Slot, Slot.TimeOfDay));
        Assert.Null(await AppointmentSlots.WhyTakenAsync(w.Db, 2, Slot, Slot.TimeOfDay));
        Assert.Null(await AppointmentSlots.WhyTakenAsync(w.Db, 1, Slot, Slot.TimeOfDay, null, offer));
        await Refused(() => w.Waiting.OfferAsync(2, 1, Slot, null, null));
        w.Db.WaitingListOffers.Single().AnswerBy = DateTime.Now.AddMinutes(-1);
        await w.Db.SaveChangesAsync();
        Assert.Null(await AppointmentSlots.WhyTakenAsync(w.Db, 1, Slot, Slot.TimeOfDay)); // free as soon as the answer is due, not only when the worker has run
    }

    [Fact]
    public async Task Accepted_BecomesAnAppointmentOnce()
    {
        var w = await DeskAsync();
        var id = await AddAsync(w, Input(1, "Urgent"));
        var offer = await OfferAsync(w, id);
        var made = await w.Waiting.AnswerAsync(offer, true, "By phone");
        Assert.Equal((1, 1, Slot, Slot.TimeOfDay, "Scheduled", "High"), (made!.PatientId, made.DoctorId, made.AppointmentDate, made.AppointmentTime, made.Status, made.Priority));
        Assert.Equal((WaitingListEntry.Booked, (int?)made.Id), (Entry(w, id).Status, Entry(w, id).AppointmentId));
        await Refused(() => w.Waiting.AnswerAsync(offer, true, null));
        Assert.Equal(1, await w.Db.Appointments.CountAsync());
        Assert.Contains("Cancel it first", (await Refused(() => w.Waiting.ReturnAsync(id, "Wrong"))).Message);
        made.Status = "Cancelled";
        await w.Db.SaveChangesAsync();
        await w.Waiting.ReturnAsync(id, "The hospital cancelled");
        Assert.Equal(WaitingListEntry.Waiting, Entry(w, id).Status);
    }

    [Fact]
    public async Task Declined_KeepsThePlaceAndIsNotAskedAgainForThatTime()
    {
        var w = await DeskAsync();
        var first = await AddAsync(w, Input(1), 9);
        var second = await AddAsync(w, Input(2), 1);
        await w.Waiting.AnswerAsync(await OfferAsync(w, first), false, "At work");
        Assert.Equal(WaitingListEntry.Waiting, Entry(w, first).Status);
        Assert.Equal(second, (await w.Waiting.CandidatesAsync(1, Slot))[0].Entry.Id);
        Assert.Equal(first, (await w.Waiting.CandidatesAsync(1, Slot.AddHours(1)))[0].Entry.Id);
        Assert.Equal(0, await w.Db.Appointments.CountAsync());
    }

    [Fact]
    public async Task Unanswered_EndsAndTheTimeIsFreeAgain()
    {
        var w = await DeskAsync();
        var id = await AddAsync(w, Input(1));
        var offer = await OfferAsync(w, id);
        Assert.Equal(0, await w.Waiting.ExpireAsync());
        w.Db.WaitingListOffers.Single().AnswerBy = DateTime.Now.AddMinutes(-1);
        await w.Db.SaveChangesAsync();
        Assert.Contains("has ended", (await Refused(() => w.Waiting.AnswerAsync(offer, true, null))).Message);
        Assert.Equal(1, await w.Waiting.ExpireAsync());
        Assert.Equal((WaitingListEntry.Waiting, WaitingListOffer.Expired), (Entry(w, id).Status, Entry(w, id).Offers.Single().Status));
    }

    [Fact]
    public async Task Portal_AnswersOnlyTheOwnOffer()
    {
        var w = await DeskAsync();
        var id = await AddAsync(w, Input(2));
        var offer = await OfferAsync(w, id);
        await Refused(() => w.Waiting.AnswerAsync(offer, true, null, patientId: 3));
        Assert.Empty(await w.Waiting.OfPatientAsync(3));
        Assert.Equal(offer, (await w.Waiting.OfPatientAsync(2)).Single().Offers.Single().Id);
        await w.Waiting.AnswerAsync(offer, true, null, patientId: 2);
        Assert.Equal("Patient (portal)", Entry(w, id).Offers.Single().AnsweredBy);
    }

    [Fact]
    public async Task Offer_RefusesWrongTimes()
    {
        var w = await DeskAsync();
        var id = await AddAsync(w, Input(1, shortNotice: true));
        await Refused(() => w.Waiting.OfferAsync(id, 1, DateTime.Now.AddHours(-1), null, null));
        await Refused(() => w.Waiting.OfferAsync(id, 1, DateTime.Now.AddYears(2), null, null));
        await Refused(() => w.Waiting.OfferAsync(id, 1, Slot, Slot.AddHours(1), null));
        await Refused(() => w.Waiting.OfferAsync(id, 1, Slot, DateTime.Now.AddMinutes(-5), null));
        await Refused(() => w.Waiting.OfferAsync(id, 3, Slot, null, null));
        Assert.Empty(w.Db.WaitingListOffers);
        var now = DateTime.Today.AddHours(10);
        Assert.Equal(now.AddHours(24), WaitingListService.UsualAnswerBy(now.AddDays(5), now));
        Assert.Equal(now.AddHours(3), WaitingListService.UsualAnswerBy(now.AddHours(5), now));
        Assert.Equal(now.AddHours(1), WaitingListService.UsualAnswerBy(now.AddHours(1), now));
    }

    [Fact]
    public async Task FreeTimes_AreCancelledOnesThatNobodyTook()
    {
        var w = await DeskAsync();
        Appointment At(int hour, string status, int patient = 2) => new() { PatientId = patient, DoctorId = 1, AppointmentDate = Slot.Date, AppointmentTime = TimeSpan.FromHours(hour), Status = status };
        w.Db.Appointments.AddRange(At(9, "Cancelled"), At(9, "Cancelled", 3), At(10, "Cancelled"), At(10, "Scheduled", 3), At(11, "Scheduled"));
        w.Db.Appointments.Add(new Appointment { PatientId = 2, DoctorId = 1, AppointmentDate = DateTime.Today.AddDays(-1), AppointmentTime = TimeSpan.FromHours(9), Status = "Cancelled" });
        await w.Db.SaveChangesAsync();
        var id = await AddAsync(w, Input(1));
        Assert.Equal((Slot, 1), (await w.Waiting.FreeTimesAsync()).Select(f => (f.StartsAt, f.Waiting)).Single());
        await OfferAsync(w, id);
        Assert.Empty(await w.Waiting.FreeTimesAsync());
    }

    // ── SMS ──
    private static async Task SwitchOnAsync(World w, string live = "true")
    {
        foreach (var (key, value) in new[] { ("EnableSMSNotifications", "true"), (PatientSmsService.Switch, "true"), ("Notification:Sms:Provider", "Twilio"), ("Notification:Sms:Twilio:EnableLiveSend", live), (PatientSmsService.CountryCode, "+61"), ("PublicSitePhone", "02 0000 0000") })
            w.Db.Settings.Add(new Setting { Key = key, Value = value, Category = "Hospital" });
        await w.Db.SaveChangesAsync();
    }

    private static readonly DateTime Noon = DateTime.Today.AddHours(12);
    private static async Task<Appointment> TomorrowAsync(World w, int patient = 2, string status = "Scheduled")
    {
        var a = new Appointment { PatientId = patient, DoctorId = 1, AppointmentDate = DateTime.Today.AddDays(1), AppointmentTime = new TimeSpan(9, 30, 0), Status = status, Symptoms = "Secret reason" };
        w.Db.Appointments.Add(a);
        await w.Db.SaveChangesAsync();
        return a;
    }

    [Theory]
    [InlineData("0400 000 001", "+61", "+61400000001")]
    [InlineData("(02) 5550-1234", "61", "+61255501234")]
    [InlineData("+44 7700 900123", "+61", "+447700900123")]
    [InlineData("0061 400 000 001", "", "+61400000001")]
    [InlineData("0400 000 001", "", null)]
    [InlineData("400000001", "+61", null)]
    [InlineData("ask the daughter", "+61", null)]
    [InlineData("0", "+61", null)]
    [InlineData(null, "+61", null)]
    public void PhoneNumbers_AreNeverGuessed(string? phone, string? country, string? expected) => Assert.Equal(expected, PatientSmsService.International(phone, country));

    [Fact]
    public async Task Reminder_GoesOnceAndHoldsNoDoctorAndNoReason()
    {
        var w = await DeskAsync();
        await SwitchOnAsync(w);
        await TomorrowAsync(w);
        Assert.Equal(0, await w.Sms.RemindAsync(Noon)); // never asked
        await w.Sms.SaveChoiceAsync(2, true, "Told the staff", "A");
        Assert.Equal(1, await w.Sms.RemindAsync(Noon));
        Assert.Equal(0, await w.Sms.RemindAsync(Noon.AddMinutes(2)));
        var (to, text) = Assert.Single(w.Phone.Sent);
        Assert.Equal("+61400000002", to);
        Assert.Contains("09:30", text);
        Assert.Contains("02 0000 0000", text);
        foreach (var word in new[] { "Ann", "Testology", "Secret", "Synthetic", "{{" }) Assert.DoesNotContain(word, text);
    }

    [Fact]
    public async Task Reminder_StopsWithTheChoiceAndStartsAgain()
    {
        var w = await DeskAsync();
        await SwitchOnAsync(w);
        var a = await TomorrowAsync(w);
        await w.Sms.SaveChoiceAsync(2, true, "Told the staff", "A");
        await w.Sms.SaveChoiceAsync(2, false, "Patient portal", "P");
        Assert.False(await w.Sms.SaveChoiceAsync(2, false, "Patient portal", "P"));
        Assert.Equal(0, await w.Sms.RemindAsync(Noon));
        await w.Sms.SaveChoiceAsync(2, true, "Told the staff", "A");
        Assert.Equal(3, await w.Db.PatientSmsChoices.CountAsync()); // every answer is kept
        Assert.Equal(1, await w.Sms.RemindAsync(Noon));
        a.AppointmentTime = new TimeSpan(14, 0, 0); // moved: reminded again
        await w.Db.SaveChangesAsync();
        Assert.Equal(1, await w.Sms.RemindAsync(Noon));
    }

    [Theory]
    [InlineData("night")]
    [InlineData("late evening")]
    [InlineData("cancelled")]
    [InlineData("inactive")]
    [InlineData("died")]
    [InlineData("reminders off in the portal")]
    [InlineData("no live sending")]
    [InlineData("number")]
    [InlineData("switched off")]
    public async Task Reminder_IsNotSentWhen(string what)
    {
        var w = await DeskAsync();
        if (what != "switched off") await SwitchOnAsync(w, what == "no live sending" ? "false" : "true");
        await w.Sms.SaveChoiceAsync(2, true, "Told the staff", "A");
        await TomorrowAsync(w, status: what == "cancelled" ? "Cancelled" : "Scheduled");
        var patient = (await w.Db.Patients.FindAsync(2))!;
        if (what == "inactive") patient.IsActive = false;
        if (what == "number") patient.Phone = "12";
        if (what == "died") w.Db.DeathRecords.Add(new DeathRecord { PatientId = 2 });
        if (what.StartsWith("reminders off")) w.Db.PatientPreferences.Add(new PatientPreference { UserId = "u2", AppointmentReminders = false });
        await w.Db.SaveChangesAsync();
        Assert.Equal(0, await w.Sms.RemindAsync(what == "night" ? DateTime.Today.AddHours(3) : what == "late evening" ? DateTime.Today.AddHours(20) : Noon));
        Assert.Equal(0, w.Phone.Tried);
    }

    [Theory]
    [InlineData("no")]
    [InlineData("broken")]
    public async Task FailedSms_IsTriedThreeTimesOnly(string line)
    {
        var w = await DeskAsync();
        await SwitchOnAsync(w);
        await w.Sms.SaveChoiceAsync(2, true, "Told the staff", "A");
        await TomorrowAsync(w);
        w.Phone.Works = line;
        for (var i = 0; i < 5; i++) Assert.Equal(0, await w.Sms.RemindAsync(Noon));
        Assert.Equal(3, w.Phone.Tried);
        Assert.Equal(AppointmentSms.Failed, w.Db.AppointmentSms.Single().Status);
    }

    [Fact]
    public async Task Offer_IsToldBySmsOrTheDeskIsAskedToCall()
    {
        var w = await DeskAsync();
        var id = await AddAsync(w, Input(3));
        Assert.Contains("Please call: 0400 000 003", await w.Waiting.OfferAsync(id, 1, Slot, null, null));
        Assert.Equal("", w.Db.WaitingListOffers.Single().ToldBy);
        await SwitchOnAsync(w);
        await w.Sms.SaveChoiceAsync(2, true, "Told the staff", "A");
        var second = await AddAsync(w, Input(2));
        Assert.Contains("told by SMS", await w.Waiting.OfferAsync(second, 2, Slot, null, null));
        Assert.Equal("portal, SMS", w.Db.WaitingListOffers.Single(o => o.WaitingListEntryId == second).ToldBy);
        var text = Assert.Single(w.Phone.Sent).Text;
        Assert.DoesNotContain("Bob", text);
        Assert.DoesNotContain("{{", text);
    }

    // V89: the format of the time threw an exception, so nobody was told that the request was confirmed.
    [Fact]
    public async Task ConfirmedPublicBooking_IsToldBySms()
    {
        var w = await DeskAsync();
        foreach (var (key, value) in new[] { ("EnableSMSNotifications", "true"), ("Notification:Templates:AppointmentConfirmed:SmsBody", "Booked {{Time}}") }) w.Db.Settings.Add(new Setting { Key = key, Value = value, Category = "Hospital" });
        await w.Db.SaveChangesAsync();
        var service = new PublicBookingNotificationService(new SettingService(w.Db), ClinicalSafetyTests.Silent.Of<IEmailNotificationProvider>(), w.Phone, Microsoft.Extensions.Logging.Abstractions.NullLogger<PublicBookingNotificationService>.Instance);
        await service.NotifyAppointmentConfirmedAsync(new PublicAppointmentRequest { PatientName = "Synthetic One", Phone = "+61400000001", PreferredDate = Slot.Date, PreferredTime = new TimeSpan(9, 5, 0) }, "Dr. Test");
        Assert.Contains("09:05", Assert.Single(w.Phone.Sent).Text);
    }
}
