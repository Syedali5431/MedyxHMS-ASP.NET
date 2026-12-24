using System.Net;
using System.Text.Json;
using MedyxHMS.Mobile.Core;
using Xunit;

namespace MedyxHMS.MobileApi.Tests;

/// <summary>The part of the phone app that talks to the hospital, against a server played by the test.</summary>
public class MobileClientTests
{
    private sealed class Keys : IKeyStore
    {
        public readonly Dictionary<string, string> Kept = new();
        public Task<string?> GetAsync(string name) => Task.FromResult(Kept.GetValueOrDefault(name));
        public Task SetAsync(string name, string value) { Kept[name] = value; return Task.CompletedTask; }
        public void Remove(string name) => Kept.Remove(name);
    }

    private sealed class Server : HttpMessageHandler
    {
        public int Refreshes, Issued;
        public bool RefuseRefresh, Offline;
        public readonly HashSet<string> Valid = new();
        public readonly List<string> Seen = new();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
        {
            await Task.Delay(5, stop);
            if (Offline) throw new HttpRequestException("no route");
            var path = request.RequestUri!.AbsolutePath["/api/mobile/v1/".Length..];
            lock (Seen) Seen.Add($"{request.Method} {request.RequestUri}");
            HttpResponseMessage Say(HttpStatusCode code, string json) => new(code) { Content = new StringContent(json) };
            string Tokens() { var n = Interlocked.Increment(ref Issued); lock (Valid) Valid.Add("a" + n); return $$"""{"accessToken":"a{{n}}","expiresIn":900,"refreshToken":"r{{n}}"}"""; }
            if (path == "sign-in") return (await request.Content!.ReadAsStringAsync(stop)).Contains("\"right\"") ? Say(HttpStatusCode.OK, Tokens()) : Say(HttpStatusCode.Unauthorized, """{"error":"invalid","message":"The user name or the password is wrong."}""");
            if (path == "refresh") { Interlocked.Increment(ref Refreshes); return RefuseRefresh ? Say(HttpStatusCode.Unauthorized, """{"error":"ended","message":"Please sign in again."}""") : Say(HttpStatusCode.OK, Tokens()); }
            lock (Valid) if (!Valid.Contains(request.Headers.Authorization?.Parameter ?? "")) return Say(HttpStatusCode.Unauthorized, "Authorization header required");
            return path switch { "sign-out" => new(HttpStatusCode.NoContent), "broken" => Say(HttpStatusCode.InternalServerError, "<html>stack trace</html>"), "locked" => Say(HttpStatusCode.Forbidden, ""), _ => Say(HttpStatusCode.OK, """{"name":"Synthetic"}""") };
        }
    }

    private static async Task<(MedyxClient Client, Server Server, Keys Keys)> SignedInAsync()
    {
        var (server, keys) = (new Server(), new Keys());
        var client = new MedyxClient(server, keys);
        await client.SignInAsync("medyx.example", "user", "right", null, "Phone", "Android");
        return (client, server, keys);
    }

    [Theory]
    [InlineData("medyx.example/", "https://medyx.example")]
    [InlineData(" https://medyx.example:8443/Account/Login ", "https://medyx.example:8443")]
    [InlineData("localhost:5602", "http://localhost:5602")]
    [InlineData("http://medyx.example", null)]
    [InlineData("http://localhost.evil.example", null)]
    [InlineData("https://a:b@medyx.example", null)]
    [InlineData("ftp://medyx.example", null)]
    [InlineData("", null)]
    public void Only_a_secure_address_is_used(string typed, string? address) => Assert.Equal(address, MedyxClient.CleanServer(typed));

    [Fact]
    public async Task Only_the_key_of_the_device_and_the_address_are_kept_on_the_phone()
    {
        var (_, _, keys) = await SignedInAsync();
        Assert.Equal(new[] { "device-key", "server" }, keys.Kept.Keys.Order());
        Assert.DoesNotContain(keys.Kept.Values, v => v is "right" or "a1");
    }

    [Fact]
    public async Task A_wrong_password_gives_the_text_of_the_server_and_keeps_nothing()
    {
        var keys = new Keys();
        var problem = await Assert.ThrowsAsync<MedyxException>(() => new MedyxClient(new Server(), keys).SignInAsync("medyx.example", "user", "no", null, "", ""));
        Assert.Equal("invalid", problem.Code);
        Assert.Empty(keys.Kept);
    }

    [Fact]
    public async Task Several_pages_at_once_use_the_key_only_once()
    {
        var (_, server, keys) = await SignedInAsync();
        var later = new MedyxClient(server, keys); // the app was started again: no access token in memory
        Assert.True(await later.ResumeAsync());
        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => later.GetAsync("me")));
        Assert.Equal(1, server.Refreshes);
        Assert.Equal("r2", keys.Kept["device-key"]);
    }

    [Fact]
    public async Task A_token_refused_on_the_way_is_replaced_once()
    {
        var (client, server, _) = await SignedInAsync();
        server.Valid.Clear();
        Assert.Equal("Synthetic", (await client.GetAsync("me")).Text("name"));
        Assert.Equal(1, server.Refreshes);
    }

    [Fact]
    public async Task When_the_hospital_ends_the_session_the_key_is_forgotten()
    {
        var (client, server, keys) = await SignedInAsync();
        var ended = 0;
        client.Ended += () => ended++;
        server.Valid.Clear();
        server.RefuseRefresh = true;
        Assert.Equal("ended", (await Assert.ThrowsAsync<MedyxException>(() => client.GetAsync("me"))).Code);
        Assert.Equal(1, ended);
        Assert.False(keys.Kept.ContainsKey("device-key"));
    }

    [Fact]
    public async Task Without_a_connection_signing_out_still_forgets_the_key_and_loading_keeps_it()
    {
        var (client, server, keys) = await SignedInAsync();
        server.Offline = true;
        Assert.Equal("offline", (await Assert.ThrowsAsync<MedyxException>(() => client.GetAsync("me"))).Code);
        Assert.True(keys.Kept.ContainsKey("device-key"));
        await client.SignOutAsync();
        Assert.False(keys.Kept.ContainsKey("device-key"));
    }

    [Theory]
    [InlineData("broken", "server")]
    [InlineData("locked", "forbidden")]
    public async Task Problems_are_shown_without_technical_details(string path, string code)
    {
        var (client, _, _) = await SignedInAsync();
        var problem = await Assert.ThrowsAsync<MedyxException>(() => client.GetAsync(path));
        Assert.Equal(code, problem.Code);
        Assert.DoesNotContain("<", problem.Message);
    }

    [Fact]
    public void A_missing_allergy_list_is_never_shown_as_no_allergies()
    {
        var parts = Lines.Bedside(JsonDocument.Parse("""{"name":"Synthetic Person","allergies":[]}""").RootElement);
        Assert.Contains(parts, p => p.Title == "Allergies" && p.Text.StartsWith("None recorded"));
    }

    [Fact]
    public void An_unreleased_result_is_drawn_without_a_value()
    {
        var line = Lines.Result(JsonDocument.Parse("""{"id":"lab-1","test":"Glucose","value":"","state":"Not released yet","date":"2026-12-24T10:00:00"}""").RootElement);
        Assert.Equal("Not released yet", line.Badge);
        Assert.False(line.Warn);
        Assert.Equal("24 Dec 2026", line.Detail);
    }
}
