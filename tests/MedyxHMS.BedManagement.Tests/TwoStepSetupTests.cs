using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Implementations;
using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

// Purpose: Setting up two-step sign-in (V67, V68), and every record that belongs to one hospital is filtered by hospital.
namespace MedyxHMS.BedManagement.Tests;

public class TwoStepSetupTests
{
    private readonly ApplicationDbContext _db;
    private readonly MFAService _mfa;
    private readonly ApplicationUser _user = new() { UserName = "nurse@test.local", Email = "nurse@test.local", FirstName = "Synthetic", LastName = "Nurse", IsActive = true };

    public TwoStepSetupTests()
    {
        var services = new ServiceCollection();
        var name = Guid.NewGuid().ToString();
        services.AddLogging();
        services.AddScoped<IHospitalContext, HospitalContext>();
        services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(name));
        services.AddIdentityCore<ApplicationUser>().AddRoles<IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>();
        var provider = services.BuildServiceProvider().CreateScope().ServiceProvider;
        _db = provider.GetRequiredService<ApplicationDbContext>();
        var users = provider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.True(users.CreateAsync(_user).Result.Succeeded);
        _mfa = new MFAService(users, ClinicalSafetyTests.Silent.Of<IAuditService>(), new MemoryCache(new MemoryCacheOptions()));
    }

    [Fact]
    public async Task A_second_look_at_the_page_keeps_the_key_and_a_new_sign_in_gets_another()
    {
        var first = await _mfa.BeginSetupAsync(_user.Id, _user.Email!);
        Assert.Equal(first, await _mfa.BeginSetupAsync(_user.Id, _user.Email!, keepPending: true));
        Assert.NotEqual(first, await _mfa.BeginSetupAsync(_user.Id, _user.Email!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("abcdef")]
    public async Task A_missing_or_wrong_code_is_refused_without_an_error(string? code)
    {
        await _mfa.BeginSetupAsync(_user.Id, _user.Email!);
        Assert.False(await _mfa.CompleteSetupAsync(_user.Id, code!));
        _user.MFAEnabled = true;
        _user.MFASecretKey = _user.MFATempSecret;
        Assert.False(await _mfa.ValidateLoginMfaAsync(_user.Id, code!));
    }

    [Fact]
    public void Every_record_below_a_record_of_one_hospital_is_filtered_too()
    {
        var open = _db.Model.GetEntityTypes().Where(e => e.GetQueryFilter() == null)
            .SelectMany(e => e.GetForeignKeys().Where(k => k.PrincipalEntityType.GetQueryFilter() != null).Select(k => $"{e.ClrType.Name} -> {k.PrincipalEntityType.ClrType.Name}{(k.IsRequired ? "" : " (optional)")}"))
            .Distinct().OrderBy(x => x).ToList();
        Assert.Equal(Array.Empty<string>(), open);
    }
}
