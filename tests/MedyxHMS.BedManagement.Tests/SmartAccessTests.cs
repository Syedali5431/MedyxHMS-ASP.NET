using System.Security.Cryptography;
using System.Text;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Implementations;
using MedyxHMS.Services.Integration;
using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

// Purpose: Sign-in of people from other apps: who may ask, what is given, and when it ends. All people are synthetic.
namespace MedyxHMS.BedManagement.Tests;

public class SmartAccessTests
{
    private const string Fhir = "https://hospital.example/fhir", Return = "https://app.example/callback", Verifier = "synthetic-verifier-0123456789-0123456789-abcdef";
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IDataProtectionProvider _keys = new EphemeralDataProtectionProvider();
    private readonly SmartAccess _smart;
    private readonly ApplicationUser _nurse;
    private readonly string _secret;
    private readonly FhirClient _client;
    private readonly FhirApp _app;

    public SmartAccessTests()
    {
        var services = new ServiceCollection();
        var name = Guid.NewGuid().ToString();
        services.AddLogging();
        services.AddScoped<IHospitalContext, HospitalContext>();
        services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(name));
        services.AddIdentityCore<ApplicationUser>().AddRoles<IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>();
        var provider = services.BuildServiceProvider().CreateScope().ServiceProvider;
        _db = provider.GetRequiredService<ApplicationDbContext>();
        _users = provider.GetRequiredService<UserManager<ApplicationUser>>();
        _db.Hospitals.AddRange(new Hospital { Id = 1, Code = "H1", Name = "One", IsActive = true, IsDefault = true }, new Hospital { Id = 2, Code = "H2", Name = "Two", IsActive = true });
        _db.Set<IdentityRole>().AddRange(new IdentityRole("Nurse") { NormalizedName = "NURSE" }, new IdentityRole("Accountant") { NormalizedName = "ACCOUNTANT" });
        _db.SaveChanges();
        _nurse = new ApplicationUser { UserName = "nurse@test.local", Email = "nurse@test.local", FirstName = "Synthetic", LastName = "Nurse", IsActive = true };
        Assert.True(_users.CreateAsync(_nurse).Result.Succeeded);
        Assert.True(_users.AddToRoleAsync(_nurse, "Nurse").Result.Succeeded);
        (var id, _secret) = FhirAccess.NewCredentials();
        _client = new FhirClient { Name = "App", Purpose = "Test", ClientId = id, SecretHash = FhirAccess.Hash(_secret), HospitalId = 1, Resources = "Patient Observation", ExpiresAt = DateTime.Now.AddDays(1) };
        _app = SmartAccess.Register(false, Return, "");
        _app.FhirClient = _client;
        _db.Add(_app);
        _db.SaveChanges();
        _smart = new SmartAccess(_db, _users, ClinicalSafetyTests.Silent.Of<IAuditService>(), _keys);
    }

    private static string Challenge(string verifier) => Convert.ToBase64String(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    private SmartRequest Ask() => new("code", _client.ClientId, Return, "launch/patient patient/*.rs", "abc", Fhir, null, Challenge(Verifier), "S256");
    private async Task<string> CodeAsync(int patient = 7) { var q = Ask(); return await _smart.AllowAsync(await _smart.CheckAsync(q, Fhir, _nurse.Id), q, patient, _nurse); }
    private async Task<string> TokenAsync() => (await _smart.ExchangeAsync(_client.ClientId, _secret, await CodeAsync(), Return, Verifier)).Token;
    private static async Task RefusedAsync(string error, Func<Task> work) => Assert.Equal(error, (await Assert.ThrowsAsync<SmartException>(work)).Error);

    [Fact]
    public async Task A_permission_opens_one_patient_with_the_rights_of_the_app()
    {
        var session = await _smart.SessionOfAsync(await TokenAsync());
        Assert.Equal(7, session!.PatientId);
        Assert.Equal(_nurse.Id, session.UserId);
        Assert.Equal("launch/patient patient/Patient.rs patient/Observation.rs", session.Scopes);
        Assert.True(session.ExpiresAt <= DateTime.Now + SmartAccess.SessionLife);
        Assert.DoesNotContain(session.CodeHash, _secret);
    }

    [Fact]
    public async Task Without_a_proven_return_address_nobody_is_sent_anywhere()
    {
        await RefusedAsync("", () => _smart.CheckAsync(Ask() with { Client_id = "medyx-unknown" }, Fhir, _nurse.Id));
        foreach (var address in new[] { null, "", Return + "/", Return + "?a=1", "https://app.example/Callback", "https://app.example.evil.example/callback", "http://app.example/callback" })
            await RefusedAsync("", () => _smart.CheckAsync(Ask() with { Redirect_uri = address }, Fhir, _nurse.Id));
        _client.IsActive = false;
        _db.SaveChanges();
        await RefusedAsync("", () => _smart.CheckAsync(Ask(), Fhir, _nurse.Id));
    }

    [Fact]
    public async Task Incomplete_requests_are_refused_with_the_names_of_the_standard()
    {
        await RefusedAsync("invalid_request", () => _smart.CheckAsync(Ask() with { State = null }, Fhir, _nurse.Id));
        await RefusedAsync("unsupported_response_type", () => _smart.CheckAsync(Ask() with { Response_type = "token" }, Fhir, _nurse.Id));
        await RefusedAsync("invalid_request", () => _smart.CheckAsync(Ask() with { Code_challenge = null }, Fhir, _nurse.Id));
        await RefusedAsync("invalid_request", () => _smart.CheckAsync(Ask() with { Code_challenge_method = "plain" }, Fhir, _nurse.Id));
        await RefusedAsync("invalid_request", () => _smart.CheckAsync(Ask() with { Aud = "https://other.example/fhir" }, Fhir, _nurse.Id));
        await RefusedAsync("invalid_scope", () => _smart.CheckAsync(Ask() with { Scope = "user/*.rs system/*.read openid patient/Condition.rs patient/Patient.write" }, Fhir, _nurse.Id));
    }

    [Theory]
    [InlineData("patient/Observation.read", "patient/Observation.read")]
    [InlineData("patient/Observation.*", "patient/Observation.read")]
    [InlineData("patient/Observation.cruds", "patient/Observation.rs")]
    [InlineData("patient/Observation.s", "patient/Observation.s")]
    [InlineData("patient/Observation.cud", "")]
    [InlineData("patient/Observation.write", "")]
    [InlineData("patient/Observation.", "")]
    [InlineData("patient/Condition.rs", "")]
    [InlineData("patient/National.rs", "")]
    [InlineData("patient/Observation.rs?category=laboratory", "")]
    [InlineData("user/Observation.rs", "")]
    [InlineData("offline_access openid fhirUser", "")]
    public void Scopes_are_never_wider_than_asked_for_or_allowed(string asked, string given) => Assert.Equal(given, string.Join(' ', SmartAccess.Grant(asked, _client)));

    [Fact]
    public void Reading_and_searching_are_different_rights()
    {
        Assert.True(SmartAccess.Allows("launch patient/Patient.r", "Patient", 'r'));
        Assert.False(SmartAccess.Allows("launch patient/Patient.r", "Patient", 's'));
        Assert.True(SmartAccess.Allows("patient/Patient.read", "Patient", 's'));
        Assert.False(SmartAccess.Allows("patient/PatientX.rs", "Patient", 'r'));
        Assert.False(SmartAccess.Allows("launch/patient", "Patient", 'r'));
    }

    [Fact]
    public async Task A_code_used_twice_ends_the_first_token_too()
    {
        var code = await CodeAsync();
        var token = (await _smart.ExchangeAsync(_client.ClientId, _secret, code, Return, Verifier)).Token;
        Assert.NotNull(await _smart.SessionOfAsync(token));
        await RefusedAsync("invalid_grant", () => _smart.ExchangeAsync(_client.ClientId, _secret, code, Return, Verifier));
        Assert.Null(await _smart.SessionOfAsync(token));
    }

    [Theory]
    [InlineData("verifier")]
    [InlineData("address")]
    [InlineData("late")]
    public async Task A_wrong_or_late_exchange_burns_the_code(string what)
    {
        var code = await CodeAsync();
        if (what == "late") { _db.FhirAppSessions.Single().CodeExpiresAt = DateTime.Now.AddSeconds(-1); _db.SaveChanges(); }
        await RefusedAsync("invalid_grant", () => _smart.ExchangeAsync(_client.ClientId, _secret, code, what == "address" ? Return + "2" : Return, what == "verifier" ? Verifier + "x" : Verifier));
        await RefusedAsync("invalid_grant", () => _smart.ExchangeAsync(_client.ClientId, _secret, code, Return, Verifier));
        Assert.NotNull(_db.FhirAppSessions.Single().EndedAt);
    }

    [Fact]
    public async Task The_secret_is_checked_before_the_code_and_a_browser_app_has_none()
    {
        var code = await CodeAsync();
        await RefusedAsync("invalid_client", () => _smart.ExchangeAsync(_client.ClientId, null, code, Return, Verifier));
        await RefusedAsync("invalid_client", () => _smart.ExchangeAsync("medyx-unknown", _secret, code, Return, Verifier));
        _app.IsPublic = true;
        _db.SaveChanges();
        Assert.NotEmpty((await _smart.ExchangeAsync(_client.ClientId, null, code, Return, Verifier)).Token);
    }

    [Fact]
    public async Task A_code_of_another_app_is_worthless()
    {
        var (id, secret) = FhirAccess.NewCredentials();
        var other = SmartAccess.Register(false, Return, "");
        other.FhirClient = new FhirClient { Name = "Other", Purpose = "Test", ClientId = id, SecretHash = FhirAccess.Hash(secret), HospitalId = 1, Resources = "Patient", ExpiresAt = DateTime.Now.AddDays(1) };
        _db.Add(other);
        _db.SaveChanges();
        var code = await CodeAsync();
        await RefusedAsync("invalid_grant", () => _smart.ExchangeAsync(id, secret, code, Return, Verifier));
        Assert.NotEmpty((await _smart.ExchangeAsync(_client.ClientId, _secret, code, Return, Verifier)).Token);
    }

    [Theory]
    [InlineData("password")]
    [InlineData("inactive")]
    [InlineData("role")]
    [InlineData("hospital")]
    [InlineData("app")]
    [InlineData("time")]
    [InlineData("ended")]
    public async Task Access_ends_at_once_when_the_reason_for_it_is_gone(string change)
    {
        var token = await TokenAsync();
        Assert.NotNull(await _smart.SessionOfAsync(token));
        switch (change)
        {
            case "password": await _users.UpdateSecurityStampAsync(_nurse); break;
            case "inactive": _nurse.IsActive = false; _db.SaveChanges(); break;
            case "role": await _users.RemoveFromRoleAsync(_nurse, "Nurse"); await _users.AddToRoleAsync(_nurse, "Accountant"); break;
            case "hospital": _db.UserHospitalAccesses.Add(new UserHospitalAccess { UserId = _nurse.Id, HospitalId = 2 }); _db.SaveChanges(); break;
            case "app": _client.IsActive = false; _db.SaveChanges(); break;
            case "time": _db.FhirAppSessions.Single().ExpiresAt = DateTime.Now.AddSeconds(-1); _db.SaveChanges(); break;
            default:
                Assert.False(await _smart.EndOwnAsync(_db.FhirAppSessions.Single().Id, "somebody else"));
                Assert.True(await _smart.EndOwnAsync(_db.FhirAppSessions.Single().Id, _nurse.Id));
                break;
        }
        Assert.Null(await _smart.SessionOfAsync(token));
    }

    [Fact]
    public async Task Tokens_of_people_and_of_programs_are_not_interchangeable()
    {
        var access = new FhirAccess(_db, _keys);
        Assert.Null(await access.SignInAsync(_client.ClientId, _secret));
        Assert.Null(await access.ClientOfAsync(await TokenAsync()));
        Assert.Null(await _smart.SessionOfAsync(_smart.NewLaunch(_client.Id, 7, _nurse.Id)));
        Assert.Null(await _smart.SessionOfAsync("1"));
    }

    [Fact]
    public async Task A_launch_from_the_chart_is_for_one_person_and_one_app()
    {
        var launch = _smart.NewLaunch(_client.Id, 9, _nurse.Id);
        Assert.Equal(9, (await _smart.CheckAsync(Ask() with { Launch = launch }, Fhir, _nurse.Id)).PatientId);
        await RefusedAsync("invalid_request", () => _smart.CheckAsync(Ask() with { Launch = launch }, Fhir, "somebody else"));
        await RefusedAsync("invalid_request", () => _smart.CheckAsync(Ask() with { Launch = _smart.NewLaunch(_client.Id + 1, 9, _nurse.Id) }, Fhir, _nurse.Id));
        await RefusedAsync("invalid_request", () => _smart.CheckAsync(Ask() with { Launch = "9" }, Fhir, _nurse.Id));
    }

    [Fact]
    public async Task Only_registered_places_may_call_from_a_browser()
    {
        Assert.True(await _smart.IsOriginOfAppAsync("https://app.example"));
        foreach (var origin in new[] { "https://app.exampl", "http://app.example", "https://evil.example", "null", "https" }) Assert.False(await _smart.IsOriginOfAppAsync(origin));
    }

    [Theory]
    [InlineData("https://app.example/cb", true)]
    [InlineData("http://localhost:8080/cb", true)]
    [InlineData("http://127.0.0.1:8080/cb", true)]
    [InlineData("http://app.example/cb", false)]
    [InlineData("http://localhost.evil.example/cb", false)]
    [InlineData("https://user:x@app.example/cb", false)]
    [InlineData("https://app.example/cb#x", false)]
    [InlineData("https://*.example/cb", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("/cb", false)]
    public void Only_safe_addresses_are_registered(string address, bool safe)
    {
        Assert.Equal(safe, SmartAccess.IsSafeAddress(address));
        if (!safe) { Assert.Throws<ClinicalException>(() => SmartAccess.Register(true, address, "")); Assert.Throws<ClinicalException>(() => SmartAccess.Register(true, Return, address)); }
    }

    [Fact]
    public void The_example_of_RFC_7636_is_right() => Assert.True(SmartAccess.Matches("dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk", "E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM"));
}
