using System.Security.Claims;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Security;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Single sign-on: what is taken from the identity provider and what is not. The sign-in itself is tested in tests/browser/sso.js.</summary>
public class SsoTests
{
    private static ClaimsPrincipal Token(params (string Type, string Value)[] claims) => new(new ClaimsIdentity(claims.Select(c => new Claim(c.Type, c.Value)), "test"));

    [Theory]
    [InlineData("https://login.example/tenant", true)]
    [InlineData("http://127.0.0.1:5698", true)]
    [InlineData("http://login.example", false)]
    [InlineData("https://name:word@login.example", false)]
    [InlineData("https://login.example/?a=b", false)]
    [InlineData("ftp://login.example", false)]
    [InlineData("login.example", false)]
    [InlineData(null, false)]
    public void Only_a_secure_provider_address_is_accepted(string? address, bool ok) => Assert.Equal(ok, SsoService.IsSafeAuthority(address));

    [Theory]
    [InlineData("IT = Admin")]
    [InlineData("IT = SuperAdmin")]
    [InlineData("IT = Patient")]
    [InlineData("IT = Unknown")]
    [InlineData("IT")]
    [InlineData("= Doctor")]
    public void A_group_can_never_give_an_administrator_role(string line) => Assert.Throws<ClinicalException>(() => SsoService.ParseRoleMap(line));

    [Fact]
    public void A_group_proposes_a_role_and_without_a_group_it_is_staff()
    {
        var settings = SsoService.Read(new Dictionary<string, string> { ["Sso:RoleMap"] = "Ward = A = Nurse\nMedical = doctor" });
        SsoPerson Person(params string[] groups) => new("k", "", "", "", "", groups);
        Assert.Equal("Nurse", SsoService.ProposedRole(settings, Person("ward = a")));
        Assert.Equal("Doctor", SsoService.ProposedRole(settings, Person("x", "Medical")));
        Assert.Equal("Staff", SsoService.ProposedRole(settings, Person("Admin")));
    }

    [Fact]
    public void An_account_is_named_by_issuer_and_subject_not_by_the_e_mail()
    {
        var a = SsoService.PersonOf(Token(("iss", "https://one"), ("sub", "1"), ("email", "same@example.test")), "groups")!;
        Assert.Equal(a.Key, SsoService.PersonOf(Token(("iss", "https://one"), ("sub", "1"), ("email", "new@example.test")), "groups")!.Key);
        Assert.NotEqual(a.Key, SsoService.PersonOf(Token(("iss", "https://two"), ("sub", "1"), ("email", "same@example.test")), "groups")!.Key);
        Assert.NotEqual(a.Key, SsoService.PersonOf(Token(("iss", "https://one"), ("sub", "2"), ("email", "same@example.test")), "groups")!.Key);
    }

    [Fact]
    public void Without_a_subject_there_is_no_person()
    {
        Assert.Null(SsoService.PersonOf(null, "groups"));
        Assert.Null(SsoService.PersonOf(Token(("iss", "https://one"), ("email", "a@example.test")), "groups"));
    }

    [Fact]
    public void It_is_off_until_everything_needed_is_entered()
    {
        Assert.False(SsoService.Read(new Dictionary<string, string>()).IsReady);
        Assert.False(SsoService.Read(new Dictionary<string, string> { ["Sso:Enabled"] = "true", ["Sso:Authority"] = "https://one" }).IsReady);
        Assert.True(SsoService.Read(new Dictionary<string, string> { ["Sso:Enabled"] = "true", ["Sso:Authority"] = "https://one", ["Sso:ClientId"] = "x" }).IsReady);
    }

    [Fact]
    public void The_client_secret_is_stored_encrypted() => Assert.True(SecretProtector.IsSecretSetting("Sso:ClientSecret"));
}
