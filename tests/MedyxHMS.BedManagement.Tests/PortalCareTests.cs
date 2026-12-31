using System.Reflection;
using System.Security.Claims;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Privacy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using Xunit;
using World = MedyxHMS.BedManagement.Tests.ClinicalSafetyTests.World;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Messages between patients and the hospital, and what parents and carers may open in the portal.</summary>
public class PortalCareTests
{
    private const string Grown = "acc-1", Mum = "acc-2", Dad = "acc-4";
    private static Task<ClinicalException> Refused(Func<Task> work) => Assert.ThrowsAnyAsync<ClinicalException>(work);

    /// <summary>Patient 1: adult with account. 2: mother. 3: child of 8 without account. 4: father. 5: adult without account.</summary>
    private static async Task<World> HouseAsync(string role = "Admin")
    {
        var w = new World(role);
        var one = await w.Db.Patients.SingleAsync(p => p.Id == 1);
        (one.UserId, one.DateOfBirth) = (Grown, DateTime.Today.AddYears(-40));
        Patient New(int id, int years, string? account) => new() { Id = id, PatientId = "P-TEST-" + id, FirstName = "Synthetic", LastName = "No" + id, Email = id + "@test.local", Phone = "0", Gender = "Other", IsActive = true, UserId = account!, DateOfBirth = DateTime.Today.AddYears(-years) };
        w.Db.Patients.AddRange(New(2, 38, Mum), New(3, 8, null), New(4, 39, Dad), New(5, 70, null));
        foreach (var id in new[] { Grown, Mum, Dad }) w.Db.Users.Add(new ApplicationUser { Id = id, UserName = id, FirstName = "Test", LastName = id, EmployeeId = id, IsActive = true });
        await w.Db.SaveChangesAsync();
        return w;
    }

    private static PortalAccessInput Input(int patient, int carer, string basis = PortalAccess.Parent, DateTime? until = null) =>
        new() { PatientId = patient, CarerPatientId = carer, Basis = basis, Evidence = "Synthetic birth certificate", Checked = true, Until = until, MayAppointments = true, MayMessages = true };

    // ── Access of parents and carers ──
    [Fact]
    public async Task A_parent_gets_access_until_the_child_reaches_the_age_limit()
    {
        var w = await HouseAsync();
        var access = await w.Access.GrantAsync(Input(3, 2));
        Assert.Equal(DateTime.Today.AddYears(6), access.EndsAt);
        Assert.Equal(3, Assert.Single(await w.Access.OfCarerAsync(Mum)).PatientId);
        Assert.Empty(await w.Access.OfCarerAsync(Dad));
        Assert.Empty(await w.Access.OfCarerAsync(""));
        // A later day than the birthday is not possible.
        Assert.Equal(DateTime.Today.AddYears(6), (await w.Access.GrantAsync(Input(3, 4, until: DateTime.Today.AddYears(20)))).EndsAt);
    }

    [Fact]
    public async Task The_age_limit_counts_at_every_request_and_not_only_on_the_day_of_the_grant()
    {
        var w = await HouseAsync();
        await w.Access.GrantAsync(Input(3, 2));
        await w.Access.SaveRulesAsync(8, 12, 48, "000");
        Assert.Empty(await w.Access.OfCarerAsync(Mum));
        await w.Access.SaveRulesAsync(9, 12, 48, "000");
        Assert.Single(await w.Access.OfCarerAsync(Mum));
        // The date of birth was corrected: the child is older than thought.
        (await w.Db.Patients.SingleAsync(p => p.Id == 3)).DateOfBirth = DateTime.Today.AddYears(-9);
        await w.Db.SaveChangesAsync();
        Assert.Empty(await w.Access.OfCarerAsync(Mum));
    }

    [Fact]
    public async Task What_a_grant_needs()
    {
        var w = await HouseAsync();
        async Task No(string part, PortalAccessInput input) => Assert.Contains(part, (await Refused(() => w.Access.GrantAsync(input))).Message);
        PortalAccessInput With(PortalAccessInput i, Action<PortalAccessInput> change) { change(i); return i; }
        await No("same person", Input(2, 2));
        await No("no active portal account", Input(3, 5));
        await No("is 14 or older", Input(1, 2));
        await No("younger than 14", Input(3, 2, PortalAccess.Agreement, DateTime.Today.AddDays(10)));
        await No("last day", Input(1, 2, PortalAccess.Agreement));
        await No("12 months at most", Input(1, 2, PortalAccess.Agreement, DateTime.Today.AddMonths(13)));
        await No("in the past", Input(1, 2, PortalAccess.Agreement, DateTime.Today.AddDays(-2)));
        await No("Basis", Input(3, 2, "Friend"));
        await No("What was checked", With(Input(3, 2), i => i.Evidence = " "));
        await No("Confirm", With(Input(3, 2), i => i.Checked = false));
        await No("at least one part", With(Input(3, 2), i => i.MayAppointments = i.MayMessages = false));
        (await w.Db.Patients.SingleAsync(p => p.Id == 4)).DateOfBirth = DateTime.Today.AddYears(-17);
        await w.Db.SaveChangesAsync();
        await No("at least 18", Input(3, 4));
        await w.Access.GrantAsync(Input(3, 2));
        await No("has access already", Input(3, 2));
        await Refused(() => w.Act("Receptionist").Access.GrantAsync(Input(1, 2, PortalAccess.Agreement, DateTime.Today.AddDays(5))));
        Assert.Equal(1, await w.Db.PortalAccesses.CountAsync());
    }

    [Fact]
    public async Task A_confidential_chart_pauses_the_access_and_stops_new_ones()
    {
        var w = await HouseAsync();
        await w.Access.GrantAsync(Input(3, 2));
        var secret = new PatientRestriction { PatientId = 3, Reason = "Synthetic" };
        w.Db.PatientRestrictions.Add(secret);
        await w.Db.SaveChangesAsync();
        Assert.Empty(await w.Access.OfCarerAsync(Mum));
        Assert.Contains("confidential", (await Refused(() => w.Access.GrantAsync(Input(3, 4)))).Message);
        secret.IsActive = false;
        await w.Db.SaveChangesAsync();
        Assert.Single(await w.Access.OfCarerAsync(Mum));
    }

    [Fact]
    public async Task Access_ends_with_the_period_the_closed_record_and_the_death_record()
    {
        var w = await HouseAsync();
        var access = await w.Access.GrantAsync(Input(5, 2, PortalAccess.Order, DateTime.Today));
        Assert.Single(await w.Access.OfCarerAsync(Mum));
        access.EndsAt = DateTime.Now.AddMinutes(-1);
        await w.Db.SaveChangesAsync();
        Assert.Empty(await w.Access.OfCarerAsync(Mum));
        access.EndsAt = DateTime.Now.AddDays(1);
        var patient = await w.Db.Patients.SingleAsync(p => p.Id == 5);
        patient.IsActive = false;
        await w.Db.SaveChangesAsync();
        Assert.Empty(await w.Access.OfCarerAsync(Mum));
        patient.IsActive = true;
        w.Db.DeathRecords.Add(new DeathRecord { PatientId = 5 });
        await w.Db.SaveChangesAsync();
        Assert.Empty(await w.Access.OfCarerAsync(Mum));
    }

    [Fact]
    public async Task The_staff_end_every_access_the_patient_only_the_one_that_rests_on_agreement()
    {
        var w = await HouseAsync();
        var agreed = (await w.Access.GrantAsync(Input(1, 2, PortalAccess.Agreement, DateTime.Today.AddDays(30)))).Id;
        var ordered = (await w.Access.GrantAsync(Input(1, 4, PortalAccess.Order, DateTime.Today.AddDays(30)))).Id;
        Assert.Equal(2, (await w.Access.OfPatientAccountAsync(Grown)).Count);
        Assert.Empty(await w.Access.OfPatientAccountAsync(Mum));
        await Refused(() => w.Access.EndAsync(agreed, null, Mum));
        await Refused(() => w.Access.EndAsync(ordered, null, Grown));
        await w.Access.EndAsync(agreed, null, Grown);
        Assert.Empty(await w.Access.OfCarerAsync(Mum));
        await Refused(() => w.Access.EndAsync(ordered, " "));
        await w.Act("Nurse").Access.EndAsync(ordered, "Synthetic reason");
        await Refused(() => w.Access.EndAsync(ordered, "Again"));
        Assert.Equal("Test Nurse", (await w.Db.PortalAccesses.SingleAsync(a => a.Id == ordered)).EndedBy);
    }

    // ── Whose record is open ──
    private sealed class Memory : ISession
    {
        private readonly Dictionary<string, byte[]> _values = new();
        public bool IsAvailable => true;
        public string Id => "test";
        public IEnumerable<string> Keys => _values.Keys;
        public void Clear() => _values.Clear();
        public Task CommitAsync(CancellationToken c = default) => Task.CompletedTask;
        public Task LoadAsync(CancellationToken c = default) => Task.CompletedTask;
        public void Remove(string key) => _values.Remove(key);
        public void Set(string key, byte[] value) => _values[key] = value;
        public bool TryGetValue(string key, out byte[] value) => _values.TryGetValue(key, out value!);
    }

    private static (DefaultHttpContext Http, PortalPerson Person) Request(World w, string account, ISession session)
    {
        var http = new DefaultHttpContext { Session = session, User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, account) }, "test")) };
        var person = new PortalPerson(new HttpContextAccessor { HttpContext = http }, w.Db, w.Access);
        http.RequestServices = new ServiceCollection().AddSingleton(person).AddSingleton(w.Access).BuildServiceProvider();
        return (http, person);
    }

    /// <summary>True when the page itself runs.</summary>
    private static async Task<bool> PassesAsync(DefaultHttpContext http, PortalPartAttribute part, string? postedFor = null)
    {
        if (postedFor != null)
        {
            http.Request.Method = "POST";
            http.Request.ContentType = "application/x-www-form-urlencoded";
            http.Request.Form = new FormCollection(new Dictionary<string, StringValues> { [PortalPartAttribute.Field] = postedFor });
        }
        else http.Request.Method = "GET";
        var ran = false;
        var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor()), new List<IFilterMetadata>(), new Dictionary<string, object?>(), new object());
        await part.OnActionExecutionAsync(context, () => { ran = true; return Task.FromResult(new ActionExecutedContext(context, new List<IFilterMetadata>(), new object())); });
        Assert.Equal(ran, context.Result == null);
        return ran;
    }

    [Fact]
    public async Task The_open_person_only_opens_the_parts_the_hospital_has_opened()
    {
        var w = await HouseAsync();
        var access = await w.Access.GrantAsync(Input(3, 2));
        var session = new Memory();
        var (_, first) = Request(w, Mum, session);
        Assert.Equal(2, await first.PatientIdAsync());
        Assert.False(await first.OpenAsync(access.Id + 1));
        Assert.True(await first.OpenAsync(access.Id));

        Assert.Equal(3, await Request(w, Mum, session).Person.PatientIdAsync());
        Assert.True(await PassesAsync(Request(w, Mum, session).Http, new(PortalAccess.Appointments)));
        Assert.True(await PassesAsync(Request(w, Mum, session).Http, new(PortalAccess.Messages)));
        Assert.False(await PassesAsync(Request(w, Mum, session).Http, new(PortalAccess.Records)));
        Assert.False(await PassesAsync(Request(w, Mum, session).Http, new(PortalAccess.Bills)));
        // Settings, password and profile stay with the own account.
        Assert.False(await PassesAsync(Request(w, Mum, session).Http, new()));
        // Another person who signs in with the same browser starts with the own record.
        Assert.Equal(4, await Request(w, Dad, session).Person.PatientIdAsync());
    }

    [Fact]
    public async Task An_access_that_ends_while_it_is_open_never_falls_back_to_the_own_record_unseen()
    {
        var w = await HouseAsync();
        var access = await w.Access.GrantAsync(Input(3, 2));
        var session = new Memory();
        await Request(w, Mum, session).Person.OpenAsync(access.Id);
        await w.Access.EndAsync(access.Id, "Synthetic");
        var (http, person) = Request(w, Mum, session);
        Assert.Null(await person.PatientIdAsync());
        Assert.False(await PassesAsync(http, new(PortalAccess.Appointments), "3"));
        Assert.Equal(2, await Request(w, Mum, session).Person.PatientIdAsync());
    }

    [Fact]
    public async Task What_was_written_for_one_person_is_not_saved_for_another()
    {
        var w = await HouseAsync();
        var access = await w.Access.GrantAsync(Input(3, 2));
        var session = new Memory();
        // Two windows: the form still shows the child, but the own record is open again.
        Assert.False(await PassesAsync(Request(w, Mum, session).Http, new(PortalAccess.Appointments), "3"));
        Assert.False(await PassesAsync(Request(w, Mum, session).Http, new(PortalAccess.Appointments), ""));
        Assert.True(await PassesAsync(Request(w, Mum, session).Http, new(PortalAccess.Appointments), "2"));
        await Request(w, Mum, session).Person.OpenAsync(access.Id);
        Assert.False(await PassesAsync(Request(w, Mum, session).Http, new(PortalAccess.Appointments), "2"));
        Assert.True(await PassesAsync(Request(w, Mum, session).Http, new(PortalAccess.Appointments), "3"));
        // People without anybody to care for are not asked.
        Assert.True(await PassesAsync(Request(w, Dad, new Memory()).Http, new(PortalAccess.Appointments), ""));
    }

    [Fact]
    public void Every_page_of_the_portal_says_which_part_it_belongs_to()
    {
        var open = new[] { "AccountController", "PeopleController" };
        var pages = typeof(MedyxHMS.Controllers.PatientPortal.DashboardController).Assembly.GetTypes().Where(t => typeof(ControllerBase).IsAssignableFrom(t) && t.GetCustomAttribute<AreaAttribute>()?.RouteValue == "PatientPortal").ToList();
        Assert.True(pages.Count >= 11);
        Assert.All(pages.Where(p => !open.Contains(p.Name)), p => { Assert.NotNull(p.GetCustomAttribute<PortalPartAttribute>()); Assert.Equal("Patient", p.GetCustomAttribute<AuthorizeAttribute>()!.Roles); });
        foreach (var own in new[] { "SettingsController", "DashboardController" }) Assert.Null(pages.Single(p => p.Name == own).GetCustomAttribute<PortalPartAttribute>()!.Part);
    }

    // ── Messages ──
    private static Task<PatientConversation> Ask(World w, string topic = "My health", string user = Grown, int patient = 1, PortalAccess? carer = null) => w.Letters.AskAsync(user, patient, carer, null, topic, "Synthetic subject", "Synthetic question", true);
    private static PatientConversation Talk(World w, int id) => w.Db.PatientConversations.AsNoTracking().Include(c => c.Messages).Single(c => c.Id == id);
    private static int Seen(World w, int id) => Talk(w, id).Messages.Max(m => m.Id);

    [Fact]
    public async Task A_question_is_answered_and_both_sides_see_what_was_read()
    {
        var w = await HouseAsync();
        var id = (await Ask(w)).Id;
        Assert.NotNull(Talk(w, id).WaitingSince);
        await w.Act("Nurse").Letters.OpenAsync(id);
        Assert.Equal("Test Nurse", Talk(w, id).Messages.Single().ReadBy);
        await w.Letters.AnswerAsync(id, Seen(w, id), "Synthetic answer");
        var talk = Talk(w, id);
        Assert.Equal((PatientConversation.Answered, null, "Test Nurse"), (talk.Status, talk.WaitingSince, talk.TakenBy));
        var shown = (await w.Letters.OwnOneAsync(Grown, 1, id))!.Messages;
        Assert.Equal(2, shown.Count);
        // The patient sees the name of the person, never the name for the sign-in.
        Assert.Equal("Hospital staff", shown.Last().SenderName);
        w.Db.Users.Add(new ApplicationUser { Id = "user-Doctor", UserName = "Test Doctor", FirstName = "Ann", LastName = "Synthetic", EmployeeId = "D1" });
        await w.Db.SaveChangesAsync();
        await w.Act("Doctor").Letters.AnswerAsync(id, 99, "Second answer");
        Assert.Equal("Ann Synthetic", Talk(w, id).Messages.Last().SenderName);
        Assert.NotNull(Talk(w, id).Messages.OrderBy(m => m.Id).First(m => m.Kind == PatientMessage.FromStaff).ReadAt);
        await w.Letters.WriteAsync(Grown, 1, id, "One more question");
        Assert.Equal(PatientConversation.Open, Talk(w, id).Status);
    }

    [Fact]
    public async Task Only_a_message_that_is_no_emergency_is_sent()
    {
        var w = await HouseAsync();
        Assert.Contains("emergency", (await Refused(() => w.Letters.AskAsync(Grown, 1, null, null, "My health", "A", "B", false))).Message);
        await Refused(() => w.Letters.AskAsync(Grown, 1, null, null, "Weather", "A", "B", true));
        await Refused(() => w.Letters.AskAsync(Grown, 1, null, null, "My health", " ", "B", true));
        await Refused(() => w.Letters.AskAsync(Grown, 1, null, null, "My health", "A", new string('x', 4001), true));
        Assert.Equal(0, await w.Db.PatientConversations.CountAsync());
        for (var i = 0; i < PatientMessageService.MostOpen; i++) await Ask(w);
        Assert.Contains("waiting", (await Refused(() => Ask(w))).Message);
        await Ask(w, user: Dad, patient: 4);
    }

    [Fact]
    public async Task Clinical_subjects_are_answered_by_clinical_staff_only()
    {
        var w = await HouseAsync();
        var health = (await Ask(w)).Id;
        var desk = (await Ask(w, "Appointments")).Id;
        w.Act("Receptionist");
        Assert.Equal(desk, Assert.Single((await w.Letters.ListAsync(null, null, null)).Rows).Id);
        Assert.Equal(1, await w.Letters.WaitingAsync());
        await Refused(() => w.Letters.OpenAsync(health));
        await Refused(() => w.Letters.AnswerAsync(health, 99, "No"));
        await Refused(() => w.Letters.StartAsync(1, Grown, "Test results", "A", "B"));
        w.Act("Admin");
        await w.Letters.OpenAsync(health);
        // An administrator who looks has not read it for the hospital.
        Assert.Null(Talk(w, health).Messages.Single().ReadAt);
        await Refused(() => w.Letters.AnswerAsync(health, 99, "No"));
        await Refused(() => w.Letters.PassOnAsync(health, "Bills", null));
        await w.Letters.AnswerAsync(desk, 99, "Yes");
        Assert.Empty((await w.Act("Accountant").Letters.ListAsync("all", null, null)).Rows);
    }

    [Fact]
    public async Task A_question_about_health_at_the_desk_is_passed_on_and_keeps_its_waiting_time()
    {
        var w = await HouseAsync();
        var id = (await Ask(w, "Appointments")).Id;
        var since = Talk(w, id).WaitingSince;
        w.Act("Receptionist");
        await w.Letters.TakeAsync(id, true);
        await Refused(() => w.Letters.PassOnAsync(id, "Appointments", null));
        await w.Letters.PassOnAsync(id, "My health", "About pain");
        var talk = Talk(w, id);
        Assert.Equal(("My health", "", PatientConversation.Open, since), (talk.Topic, talk.TakenBy, talk.Status, talk.WaitingSince));
        await Refused(() => w.Letters.OpenAsync(id));
        await w.Act("Doctor").Letters.OpenAsync(id);
    }

    [Fact]
    public async Task Notes_never_reach_the_patient_and_an_answer_needs_the_newest_message()
    {
        var w = await HouseAsync();
        var id = (await Ask(w)).Id;
        w.Act("Nurse");
        var seen = Seen(w, id);
        await w.Letters.NoteAsync(id, "Synthetic secret note");
        Assert.Contains("newer", (await Refused(() => w.Letters.AnswerAsync(id, seen, "Answer"))).Message);
        await Refused(() => w.Letters.CloseAsync(id, seen, "Called"));
        w.Db.ChangeTracker.Clear();
        Assert.DoesNotContain((await w.Letters.OwnOneAsync(Grown, 1, id))!.Messages, m => m.Kind == PatientMessage.Note);
        var copy = await new PatientDataService(w.Db).CopyOfRecordAsync(1, everything: false);
        Assert.DoesNotContain("secret note", Cells(copy));
        Assert.Contains("Synthetic question", Cells(copy));
        Assert.Contains("secret note", Cells(await new PatientDataService(w.Db).CopyOfRecordAsync(1, everything: true)));
    }

    private static string Cells(byte[] file)
    {
        using var book = new ClosedXML.Excel.XLWorkbook(new MemoryStream(file));
        return string.Join("|", book.Worksheets.SelectMany(s => s.CellsUsed()).Select(c => c.GetString()));
    }

    [Fact]
    public async Task Nobody_reads_the_conversation_of_somebody_else()
    {
        var w = await HouseAsync();
        var mum = await w.Access.GrantAsync(Input(3, 2));
        await w.Access.GrantAsync(Input(3, 4));
        var child = (await Ask(w, user: Mum, patient: 3, carer: mum)).Id;
        Assert.NotNull(await w.Letters.OwnOneAsync(Mum, 3, child));
        // Not with the own record open, not by the other parent, not without an account.
        Assert.Null(await w.Letters.OwnOneAsync(Mum, 2, child));
        Assert.Null(await w.Letters.OwnOneAsync(Dad, 3, child));
        Assert.Null(await w.Letters.OwnOneAsync("", 3, child));
        await Refused(() => w.Letters.WriteAsync(Dad, 3, child, "Not mine"));
        Assert.Empty(await w.Letters.OwnListAsync(Dad, 3));
        // The copy the child downloads one day has nothing of what the mother wrote.
        Assert.DoesNotContain("Synthetic question", Cells(await new PatientDataService(w.Db).CopyOfRecordAsync(3, everything: false)));
    }

    [Fact]
    public async Task No_answer_goes_to_a_carer_whose_access_has_ended()
    {
        var w = await HouseAsync();
        var mum = await w.Access.GrantAsync(Input(3, 2));
        var id = (await Ask(w, user: Mum, patient: 3, carer: mum)).Id;
        Assert.Equal((true, "Synthetic No2"), (Talk(w, id).WithCarer, Talk(w, id).WithName));
        await w.Access.EndAsync(mum.Id, "Synthetic");
        Assert.Contains("has ended", (await Refused(() => w.Act("Doctor").Letters.AnswerAsync(id, 99, "Result"))).Message);
        await Refused(() => w.Letters.StartAsync(3, Mum, "My health", "A", "B"));
        w.Db.ChangeTracker.Clear();
        await w.Letters.CloseAsync(id, 99, "Spoke with the father");
        Assert.Equal(PatientConversation.Closed, Talk(w, id).Status);
    }

    [Fact]
    public async Task The_hospital_writes_first_only_to_people_with_an_account()
    {
        var w = await HouseAsync();
        await w.Access.GrantAsync(Input(3, 2));
        w.Act("Nurse");
        Assert.Equal((Mum, "Synthetic No2", true), Assert.Single(await w.Letters.ReachableAsync(3)));
        Assert.Empty(await w.Letters.ReachableAsync(5));
        var id = await w.Letters.StartAsync(1, Grown, "Test results", "Your results", "Please call us.");
        Assert.Equal((PatientConversation.Answered, false), (Talk(w, id).Status, Talk(w, id).WithCarer));
        await Refused(() => w.Letters.StartAsync(1, Mum, "Test results", "Your results", "Please call us."));
        (await w.Db.Users.SingleAsync(u => u.Id == Grown)).IsActive = false;
        await w.Db.SaveChangesAsync();
        Assert.Empty(await w.Letters.ReachableAsync(1));
        await Refused(() => w.Letters.AnswerAsync(id, 99, "More"));
    }

    [Fact]
    public async Task Finishing_a_question_without_an_answer_needs_a_reason()
    {
        var w = await HouseAsync();
        var id = (await Ask(w)).Id;
        w.Act("Nurse");
        await Refused(() => w.Letters.CloseAsync(id, 99, ""));
        await w.Letters.CloseAsync(id, 99, "Spoke on the phone");
        Assert.Contains("finished", (await Refused(() => w.Letters.WriteAsync(Grown, 1, id, "Still there?"))).Message);
        await Refused(() => w.Letters.AnswerAsync(id, 99, "Late"));
        await w.Letters.ReopenAsync(id);
        await w.Letters.WriteAsync(Grown, 1, id, "Still there?");
        Assert.Equal(PatientConversation.Open, Talk(w, id).Status);
    }

    [Fact]
    public async Task A_question_that_waits_too_long_is_reported_once()
    {
        var w = await HouseAsync();
        var id = (await Ask(w)).Id;
        Assert.Equal(0, await w.Letters.OverdueAsync(DateTime.Now.AddHours(47)));
        Assert.Equal(1, await w.Letters.OverdueAsync(DateTime.Now.AddHours(49)));
        Assert.Equal(0, await w.Letters.OverdueAsync(DateTime.Now.AddHours(60)));
        // More words do not make the wait shorter; an answer starts a new one.
        await w.Letters.WriteAsync(Grown, 1, id, "Hello?");
        Assert.Equal(0, await w.Letters.OverdueAsync(DateTime.Now.AddHours(60)));
        await w.Act("Doctor").Letters.AnswerAsync(id, 99, "Answer");
        await w.Letters.WriteAsync(Grown, 1, id, "Thank you, but");
        Assert.Equal(1, await w.Letters.OverdueAsync(DateTime.Now.AddHours(49)));
    }

    [Fact]
    public async Task Messages_of_a_confidential_chart_open_for_the_people_who_treat_the_patient()
    {
        var w = await HouseAsync();
        var id = (await Ask(w, "Appointments")).Id;
        w.Db.PatientRestrictions.Add(new PatientRestriction { PatientId = 1, Reason = "Synthetic" });
        await w.Db.SaveChangesAsync();
        await Assert.ThrowsAsync<ChartRestrictedException>(() => w.Act("Nurse").Letters.OpenAsync(id));
        w.Act("Receptionist");
        Assert.IsNotType<ChartRestrictedException>(await Refused(() => w.Letters.OpenAsync(id)));
        Assert.Contains(1, (await w.Letters.ListAsync(null, null, null)).Confidential);
        await Refused(() => w.Letters.StartAsync(1, Grown, "Appointments", "A", "B"));
    }

    [Theory]
    [InlineData(0, 12, 48, "000")]
    [InlineData(19, 12, 48, "000")]
    [InlineData(14, 0, 48, "000")]
    [InlineData(14, 12, 0, "000")]
    [InlineData(14, 12, 48, "")]
    [InlineData(14, 12, 48, "call me")]
    public async Task Rules_outside_the_limits_are_refused(int age, int months, int hours, string number)
    {
        var w = await HouseAsync();
        await Refused(() => w.Access.SaveRulesAsync(age, months, hours, number));
        Assert.Equal(PortalAccessService.UsualAge, await w.Access.AgeLimitAsync());
        await Refused(() => w.Act("Nurse").Access.SaveRulesAsync(14, 12, 48, "000"));
    }
}
