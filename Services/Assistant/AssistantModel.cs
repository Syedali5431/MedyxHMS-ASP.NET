using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

// Purpose: Talks to the language model. Default: a free open-weight model run by Ollama on the hospital's own server.
// An external provider is used only when an administrator of the server has configured it (section "OpenAI").
// Without any model the assistant still answers, with the help text itself.
namespace MedyxHMS.Services.Assistant
{
    public sealed record ChatTurn(string Role, string Content);

    public interface IAssistantModel
    {
        /// <summary>The model runs on this server or in the hospital's own network.</summary>
        bool IsLocal { get; }
        string Name { get; }
        /// <summary>The answer of the model, or null when no model can answer now.</summary>
        Task<string?> CompleteAsync(IReadOnlyList<ChatTurn> turns, string? model, double temperature, int maxTokens, CancellationToken cancellation = default, int? seconds = null);
        /// <summary>Installed models, or null when the model server does not answer.</summary>
        Task<IReadOnlyList<string>?> ListAsync(CancellationToken cancellation = default);
    }

    public sealed class AssistantModel : IAssistantModel
    {
        public const string DefaultModel = "qwen2.5:7b";
        private readonly IHttpClientFactory _clients;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AssistantModel> _logger;
        // After a failure the model is left alone for a minute, so that nobody waits for a server that is down.
        private long _retryAt;
        // One graphics card answers a few questions at a time. Who would wait too long gets the help text at once.
        private SemaphoreSlim? _places;
        private SemaphoreSlim Places => LazyInitializer.EnsureInitialized(ref _places, () => new SemaphoreSlim(Math.Clamp(_configuration.GetValue("Assistant:ParallelRequests", 2), 1, 32)));

        public AssistantModel(IHttpClientFactory clients, IConfiguration configuration, ILogger<AssistantModel> logger)
        {
            _clients = clients;
            _configuration = configuration;
            _logger = logger;
        }

        private bool UsesExternal => _configuration.GetValue("OpenAI:Enabled", false) && !string.IsNullOrWhiteSpace(_configuration["OpenAI:ApiKey"]);
        private bool UsesOllama => !UsesExternal && _configuration.GetValue("Assistant:Enabled", true);
        private string BaseUrl => (UsesExternal ? _configuration["OpenAI:BaseUrl"] ?? "https://api.openai.com" : _configuration["Assistant:BaseUrl"] ?? "http://127.0.0.1:11434").TrimEnd('/');
        private TimeSpan Timeout => TimeSpan.FromSeconds(Math.Clamp(_configuration.GetValue("Assistant:TimeoutSeconds", 60), 5, 300));

        public bool IsLocal => Uri.TryCreate(BaseUrl, UriKind.Absolute, out var uri) && IsOwnNetwork(uri);
        public string Name => UsesExternal ? _configuration["OpenAI:Model"] ?? "gpt-4o-mini" : UsesOllama ? _configuration["Assistant:Model"] ?? DefaultModel : "";

        public static bool IsOwnNetwork(Uri uri)
        {
            if (uri.IsLoopback) return true;
            if (!IPAddress.TryParse(uri.Host, out var ip) || ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork) return false;
            var b = ip.GetAddressBytes();
            return b[0] == 10 || (b[0] == 172 && b[1] is >= 16 and <= 31) || (b[0] == 192 && b[1] == 168);
        }

        public async Task<string?> CompleteAsync(IReadOnlyList<ChatTurn> turns, string? model, double temperature, int maxTokens, CancellationToken cancellation = default, int? seconds = null)
        {
            if ((!UsesExternal && !UsesOllama) || Environment.TickCount64 < Interlocked.Read(ref _retryAt)) return null;
            var places = Places;
            if (!await places.WaitAsync(TimeSpan.FromSeconds(Math.Clamp(_configuration.GetValue("Assistant:QueueSeconds", 10), 0, 120)), cancellation))
            {
                _logger.LogInformation("All places at the assistant's model are taken. The help text is shown instead.");
                return null;
            }
            var messages = turns.Select(t => new { role = t.Role, content = t.Content }).ToArray();
            try
            {
                using var client = _clients.CreateClient();
                client.Timeout = seconds is { } limit ? TimeSpan.FromSeconds(limit) : Timeout;
                if (UsesExternal)
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _configuration["OpenAI:ApiKey"]);
                    using var reply = await client.PostAsJsonAsync(BaseUrl + "/v1/chat/completions", new { model = Name, messages, temperature, max_tokens = maxTokens }, cancellation);
                    reply.EnsureSuccessStatusCode();
                    using var json = JsonDocument.Parse(await reply.Content.ReadAsStringAsync(cancellation));
                    return Clean(json.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString());
                }
                using var response = await client.PostAsJsonAsync(BaseUrl + "/api/chat", new
                {
                    model = string.IsNullOrWhiteSpace(model) ? Name : model, messages, stream = false, keep_alive = "15m",
                    options = new { temperature, num_predict = maxTokens, num_ctx = Math.Clamp(_configuration.GetValue("Assistant:ContextTokens", 6144), 2048, 131072), seed = 7 }
                }, cancellation);
                response.EnsureSuccessStatusCode();
                using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellation));
                // An answer that was cut off in the middle is not shown.
                if (body.RootElement.TryGetProperty("done_reason", out var reason) && reason.GetString() == "length") return null;
                return Clean(body.RootElement.GetProperty("message").GetProperty("content").GetString());
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException)
            {
                if (cancellation.IsCancellationRequested) throw new OperationCanceledException(cancellation);
                Interlocked.Exchange(ref _retryAt, Environment.TickCount64 + 60_000);
                _logger.LogWarning("The assistant's model did not answer ({Reason}). The help text is shown instead.", ex.Message);
                return null;
            }
            finally
            {
                places.Release();
            }
        }

        private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

        public async Task<IReadOnlyList<string>?> ListAsync(CancellationToken cancellation = default)
        {
            if (!UsesOllama) return UsesExternal ? new[] { Name } : null;
            try
            {
                using var client = _clients.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(3);
                using var json = JsonDocument.Parse(await client.GetStringAsync(BaseUrl + "/api/tags", cancellation));
                Interlocked.Exchange(ref _retryAt, 0);
                return json.RootElement.GetProperty("models").EnumerateArray().Select(m => m.GetProperty("name").GetString() ?? "").Where(n => n.Length > 0).OrderBy(n => n).ToList();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException)
            {
                return null;
            }
        }
    }
}
