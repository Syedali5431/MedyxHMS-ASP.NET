using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MedyxHMS.Mobile.Core;

/// <summary>Where the key of this device is kept: the secure storage of the phone. Nothing else is written to the phone.</summary>
public interface IKeyStore
{
    Task<string?> GetAsync(string name);
    Task SetAsync(string name, string value);
    void Remove(string name);
}

/// <summary>A refusal of the server or a missing connection, with a text for the person.</summary>
public sealed class MedyxException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public sealed class MedyxClient
{
    private const string KeyName = "device-key", ServerName = "server";
    private readonly HttpClient _http;
    private readonly IKeyStore _keys;
    private readonly SemaphoreSlim _one = new(1, 1);
    private string? _access;
    private DateTime _accessEnds;

    public MedyxClient(HttpMessageHandler handler, IKeyStore keys)
    {
        _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20) };
        _keys = keys;
    }

    public string? Server { get; private set; }
    /// <summary>The server has ended the session; the app shows the sign-in page.</summary>
    public event Action? Ended;

    /// <summary>The address typed by the person as https address. Plain http is accepted for this device only (tests).</summary>
    public static string? CleanServer(string? typed)
    {
        var text = typed?.Trim().TrimEnd('/') ?? "";
        if (text.Length == 0) return null;
        if (!text.Contains("://")) text = (text.StartsWith("localhost") ? "http://" : "https://") + text;
        if (!Uri.TryCreate(text, UriKind.Absolute, out var u) || u.UserInfo.Length > 0 || u.Host.Length == 0) return null;
        return u.Scheme == "https" || (u.Scheme == "http" && u.Host == "localhost") ? u.GetLeftPart(UriPartial.Authority) : null;
    }

    public async Task<bool> ResumeAsync()
    {
        Server = CleanServer(await _keys.GetAsync(ServerName));
        return Server != null && await _keys.GetAsync(KeyName) is { Length: > 0 };
    }

    public async Task SignInAsync(string? server, string? user, string? password, string? code, string device, string platform)
    {
        Server = CleanServer(server) ?? throw new MedyxException("server", "Enter the address of the hospital, for example medyx.example.org.");
        if (string.IsNullOrWhiteSpace(user) || string.IsNullOrEmpty(password)) throw new MedyxException("invalid", "Enter your user name and password.");
        var body = new JsonObject { ["user"] = user.Trim(), ["password"] = password, ["code"] = string.IsNullOrWhiteSpace(code) ? null : code.Trim(), ["device"] = device, ["platform"] = platform };
        await KeepAsync(await SendAsync(HttpMethod.Post, "sign-in", body, null));
        await _keys.SetAsync(ServerName, Server);
    }

    private async Task KeepAsync(JsonElement answer)
    {
        await _keys.SetAsync(KeyName, answer.Text("refreshToken"));
        _access = answer.Text("accessToken");
        _accessEnds = DateTime.UtcNow.AddSeconds(answer.Number("expiresIn") - 30);
    }

    /// <summary>Forgets the session on the phone in any case, and ends it at the server when it can be reached.</summary>
    public async Task SignOutAsync()
    {
        try { await SendAsync(HttpMethod.Post, "sign-out", null, await TokenAsync()); }
        catch (MedyxException) { }
        Forget();
    }

    private void Forget()
    {
        _access = null;
        _keys.Remove(KeyName);
    }

    private async Task<string> TokenAsync()
    {
        if (_access != null && DateTime.UtcNow < _accessEnds) return _access;
        // The key works once, so two pages loading together must not both use it.
        await _one.WaitAsync();
        try
        {
            if (_access != null && DateTime.UtcNow < _accessEnds) return _access;
            var key = await _keys.GetAsync(KeyName);
            if (string.IsNullOrEmpty(key)) throw End();
            try { await KeepAsync(await SendAsync(HttpMethod.Post, "refresh", new JsonObject { ["refreshToken"] = key }, null)); }
            catch (MedyxException e) when (e.Code is "ended" or "unauthorized") { throw End(); }
            return _access!;
        }
        finally { _one.Release(); }
    }

    private MedyxException End()
    {
        Forget();
        Ended?.Invoke();
        return new MedyxException("ended", "Please sign in again.");
    }

    public Task<JsonElement> GetAsync(string path) => CallAsync(HttpMethod.Get, path, null);
    public Task<JsonElement> PostAsync(string path, JsonObject? body = null) => CallAsync(HttpMethod.Post, path, body);

    private async Task<JsonElement> CallAsync(HttpMethod method, string path, JsonObject? body)
    {
        try { return await SendAsync(method, path, body, await TokenAsync()); }
        catch (MedyxException e) when (e.Code == "unauthorized")
        {
            // Refused in the middle of its life: signed out elsewhere, or the server was restarted. One new try decides. Nothing was done yet.
            _access = null;
            try { return await SendAsync(method, path, body, await TokenAsync()); }
            catch (MedyxException again) when (again.Code == "unauthorized") { throw End(); }
        }
    }

    private async Task<JsonElement> SendAsync(HttpMethod method, string path, JsonObject? body, string? token)
    {
        using var request = new HttpRequestMessage(method, $"{Server}/api/mobile/v1/{path}");
        if (token != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (method == HttpMethod.Post) request.Content = new StringContent((body ?? new JsonObject()).ToJsonString(), Encoding.UTF8, "application/json");
        string text;
        HttpStatusCode status;
        try
        {
            using var response = await _http.SendAsync(request);
            status = response.StatusCode;
            text = await response.Content.ReadAsStringAsync();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException) { throw new MedyxException("offline", "The hospital cannot be reached. Check your connection."); }

        JsonElement answer = default;
        try { if (text.Length > 0) { using var document = JsonDocument.Parse(text); answer = document.RootElement.Clone(); } }
        catch (JsonException) { /* not from the app interface, handled below */ }
        if ((int)status is >= 200 and < 300) return answer;
        var code = answer.Text("error");
        var message = answer.Text("message");
        throw status switch
        {
            _ when code.Length > 0 && message.Length > 0 => new MedyxException(code, message),
            HttpStatusCode.Unauthorized => new MedyxException("unauthorized", "Please sign in again."),
            HttpStatusCode.Forbidden => new MedyxException("forbidden", code.Length > 0 ? code : "You have no right to open this, or the hospital has switched it off."),
            HttpStatusCode.TooManyRequests => new MedyxException("busy", "Too many requests. Please wait a minute."),
            HttpStatusCode.NotFound => new MedyxException("server", "This address is not a MedyxHMS server with the mobile app."),
            _ => new MedyxException("server", "The hospital's system has a problem. Please try again later.")
        };
    }
}

/// <summary>Reads values without failing on missing ones.</summary>
public static class Json
{
    private static JsonElement? Find(this JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind != JsonValueKind.Null ? v : null;
    public static string Text(this JsonElement e, string name) => e.Find(name) is { } v ? v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : v.ToString() : "";
    public static double Number(this JsonElement e, string name) => e.Find(name) is { ValueKind: JsonValueKind.Number } v ? v.GetDouble() : 0;
    public static bool Yes(this JsonElement e, string name) => e.Find(name) is { ValueKind: JsonValueKind.True };
    public static JsonElement? Child(this JsonElement e, string name) => e.Find(name);
    public static IEnumerable<JsonElement> List(this JsonElement e, string? name = null)
    {
        var list = name == null ? e : e.Find(name) ?? default;
        return list.ValueKind == JsonValueKind.Array ? list.EnumerateArray() : Enumerable.Empty<JsonElement>();
    }
    public static string Date(this JsonElement e, string name, string format = "d MMM yyyy") => DateTime.TryParse(e.Text(name), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeLocal, out var d) ? d.ToString(format, System.Globalization.CultureInfo.InvariantCulture) : "";
}
