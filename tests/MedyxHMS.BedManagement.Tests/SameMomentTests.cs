using System.Reflection;
using MedyxHMS.Controllers;
using MedyxHMS.Data;
using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.Services.Interfaces;
using MedyxHMS.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Forms sent twice, records changed by two people, and the public booking form. The waiting itself needs SQL Server: concurrency.js.</summary>
public class SameMomentTests
{
    private static ApplicationDbContext NewDb() => new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static ActionExecutingContext Request(ApplicationDbContext db, string method, string? id, params (string, string)[] form)
    {
        var http = new DefaultHttpContext { RequestServices = new ServiceCollection().AddSingleton(db).AddSingleton(ClinicalSafetyTests.Silent.Of<IUrlHelperFactory>()).BuildServiceProvider() };
        http.Request.Method = method;
        http.Request.Path = "/Patient/Edit/" + id;
        http.Request.Headers.Accept = "application/json";
        if (method == "POST")
        {
            http.Request.ContentType = "application/x-www-form-urlencoded";
            http.Request.Form = new FormCollection(form.ToDictionary(f => f.Item1, f => new StringValues(f.Item2)));
        }
        var route = new RouteData();
        if (id != null) route.Values["id"] = id;
        return new ActionExecutingContext(new ActionContext(http, route, new ActionDescriptor()), new List<IFilterMetadata>(), new Dictionary<string, object?>(), new object());
    }

    private static async Task<(IActionResult? Result, bool Ran)> RunAsync(IAsyncActionFilter filter, ActionExecutingContext context, IActionResult? answer = null)
    {
        var ran = false;
        await filter.OnActionExecutionAsync(context, () => { ran = true; return Task.FromResult(new ActionExecutedContext(context, new List<IFilterMetadata>(), new object()) { Result = answer }); });
        return (context.Result, ran);
    }

    [Fact]
    public async Task The_same_form_sent_again_leads_to_the_first_result_and_is_not_saved_twice()
    {
        await using var db = NewDb();
        (string, string)[] form = { ("__RequestVerificationToken", Guid.NewGuid().ToString()), ("Name", "Synthetic") };
        Assert.True((await RunAsync(new SendOnce(), Request(db, "POST", null, form), new RedirectResult("/Patient/Details/7"))).Ran);

        var again = await RunAsync(new SendOnce(), Request(db, "POST", null, form));
        Assert.False(again.Ran);
        Assert.Equal("/Patient/Details/7", Assert.IsType<RedirectResult>(again.Result).Url);

        // Other entries on the same page are a new form.
        form[1] = ("Name", "Somebody else");
        Assert.True((await RunAsync(new SendOnce(), Request(db, "POST", null, form))).Ran);
    }

    [Fact]
    public async Task A_form_that_was_not_saved_can_be_sent_again()
    {
        await using var db = NewDb();
        (string, string)[] form = { ("__RequestVerificationToken", Guid.NewGuid().ToString()) };
        Assert.True((await RunAsync(new SendOnce(), Request(db, "POST", null, form), new ViewResult())).Ran);
        Assert.True((await RunAsync(new SendOnce(), Request(db, "POST", null, form), new ViewResult())).Ran);
    }

    [Fact]
    public async Task A_record_changed_by_somebody_else_is_not_overwritten()
    {
        await using var db = NewDb();
        db.Patients.Add(new Patient { Id = 5, FirstName = "Synthetic", LastName = "Person", Allergies = "" });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var filter = new OpenedVersionAttribute(typeof(Patient));

        var page = Request(db, "GET", "5");
        Assert.True((await RunAsync(filter, page)).Ran);
        var opened = (string)page.HttpContext.Items[OpenedVersionAttribute.Field]!;
        Assert.True((await RunAsync(filter, Request(db, "POST", "5", (OpenedVersionAttribute.Field, opened)))).Ran);

        (await db.Patients.FindAsync(5))!.Allergies = "Penicillin";
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var late = await RunAsync(filter, Request(db, "POST", "5", (OpenedVersionAttribute.Field, opened)));
        Assert.False(late.Ran);
        Assert.Equal(409, Assert.IsType<ObjectResult>(late.Result).StatusCode);
    }

    [Fact]
    public void Every_edit_page_of_a_record_is_protected_on_both_sides()
    {
        var pages = typeof(PatientController).Assembly.GetTypes().Where(t => typeof(Controller).IsAssignableFrom(t))
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(m => m.GetCustomAttribute<OpenedVersionAttribute>() != null).GroupBy(m => m.DeclaringType!.Name + "." + m.Name).ToList();
        Assert.True(pages.Count >= 20, pages.Count + " pages");
        Assert.All(pages, p => Assert.Equal(2, p.Count()));
    }

    private sealed class MemorySession : ISession
    {
        private readonly Dictionary<string, byte[]> _values = new();
        public bool IsAvailable => true;
        public string Id => "test";
        public IEnumerable<string> Keys => _values.Keys;
        public void Clear() => _values.Clear();
        public Task CommitAsync(CancellationToken token = default) => Task.CompletedTask;
        public Task LoadAsync(CancellationToken token = default) => Task.CompletedTask;
        public void Remove(string key) => _values.Remove(key);
        public void Set(string key, byte[] value) => _values[key] = value;
        public bool TryGetValue(string key, out byte[] value) => _values.TryGetValue(key, out value!);
    }

    [Fact]
    public async Task A_booking_from_the_website_is_saved_once_and_only_with_the_right_answer()
    {
        await using var db = NewDb();
        db.Doctors.Add(new Doctor { Id = 1, FirstName = "Test", LastName = "Doctor", IsActive = true });
        await db.SaveChangesAsync();
        var session = new MemorySession();

        async Task<IActionResult> Book(int offset, int days = 5, string website = "")
        {
            var http = new DefaultHttpContext { Session = session };
            var site = new SiteController(db, ClinicalSafetyTests.Silent.Of<ISettingService>(), NullLogger<SiteController>.Instance) { ControllerContext = new ControllerContext { HttpContext = http }, TempData = new TempDataDictionary(http, ClinicalSafetyTests.Silent.Of<ITempDataProvider>()) };
            var asked = Assert.IsType<PublicBookingViewModel>(Assert.IsType<ViewResult>(await site.BookAppointment()).Model);
            var sum = asked.CaptchaQuestion.Split(' ', '?').Where(p => int.TryParse(p, out _)).Sum(int.Parse);
            return await site.BookAppointment(new PublicBookingViewModel { PatientName = "Synthetic Person", Phone = "03001112222", Email = "synthetic@example.com", Gender = "Female", Age = "40", DoctorId = 1, PreferredDate = DateTime.Today.AddDays(days), PreferredTimeStr = "10:00", Symptoms = "Synthetic", CaptchaAnswer = (sum + offset).ToString(), Website = website });
        }

        Assert.IsType<ViewResult>(await Book(1));
        Assert.IsType<ViewResult>(await Book(0, days: -1));
        Assert.IsType<RedirectToActionResult>(await Book(0, website: "robot"));
        Assert.Empty(db.PublicAppointmentRequests);

        Assert.IsType<RedirectToActionResult>(await Book(0));
        Assert.IsType<ViewResult>(await Book(0));
        var saved = Assert.Single(db.PublicAppointmentRequests);
        Assert.Equal("Pending", saved.Status);
        Assert.NotNull(await db.Patients.FindAsync(saved.PatientId));
    }
}
