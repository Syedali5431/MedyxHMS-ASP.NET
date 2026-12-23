using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using MedyxHMS.Data;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: Listens for analysers on the network (HL7 v2 over MLLP), empties their folders and repeats waiting messages.
// MLLP has no encryption and no sign-in, so a port accepts one address only and belongs in a separate laboratory network.
namespace MedyxHMS.Services.Integration
{
    public class LabDeviceListener : BackgroundService
    {
        private const byte Start = 0x0b, End = 0x1c, Return = 0x0d;
        private static readonly TimeSpan Silence = TimeSpan.FromMinutes(10);

        /// <summary>What the pages show for a network device: listening, or why not.</summary>
        public static readonly ConcurrentDictionary<int, string> State = new();

        private sealed record Open(int DeviceId, string Address, int Port, TcpListener Listener, CancellationTokenSource Stop);
        private readonly Dictionary<int, Open> _open = new();
        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<LabDeviceListener> _logger;
        private readonly string _root;

        public LabDeviceListener(IServiceScopeFactory scopes, ILogger<LabDeviceListener> logger, IWebHostEnvironment environment, IConfiguration configuration)
        {
            _scopes = scopes;
            _logger = logger;
            _root = Root(environment, configuration);
        }

        public static string Root(IWebHostEnvironment environment, IConfiguration configuration) =>
            configuration["LabDevices:Folder"] is { Length: > 0 } folder ? folder : Path.Combine(environment.ContentRootPath, "App_Data", "analysers");

        protected override async Task ExecuteAsync(CancellationToken stop)
        {
            await Task.Yield();
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
            do
            {
                try
                {
                    List<LabDevice> devices;
                    using (var scope = _scopes.CreateScope())
                        devices = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().LabDevices.AsNoTracking().Where(d => d.IsActive).ToListAsync(stop);
                    Listen(devices.Where(d => d.Connection == LabDevice.Network && d.Port != null).ToList(), stop);
                    foreach (var device in devices.Where(d => d.Connection == LabDevice.Folder)) await EmptyFolderAsync(device);
                    using var work = _scopes.CreateScope();
                    await work.ServiceProvider.GetRequiredService<LabDeviceService>().RetryDueAsync();
                }
                catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogError(ex, "Laboratory analysers: the check failed"); }
            }
            while (await timer.WaitForNextTickAsync(stop));
        }

        // ── Network ──────────────────────────────────────────────
        private void Listen(List<LabDevice> wanted, CancellationToken stop)
        {
            foreach (var old in _open.Values.Where(o => !wanted.Any(d => d.Id == o.DeviceId && d.Port == o.Port && d.Address == o.Address)).ToList())
            {
                old.Stop.Cancel();
                old.Listener.Stop();
                _open.Remove(old.DeviceId);
                State.TryRemove(old.DeviceId, out _);
            }
            foreach (var device in wanted.Where(d => !_open.ContainsKey(d.Id)))
            {
                try
                {
                    var listener = new TcpListener(IPAddress.IPv6Any, device.Port!.Value);
                    listener.Server.DualMode = true;
                    listener.Start(5);
                    var open = new Open(device.Id, device.Address, device.Port.Value, listener, CancellationTokenSource.CreateLinkedTokenSource(stop));
                    _open[device.Id] = open;
                    State[device.Id] = "Listening";
                    _ = AcceptAsync(open);
                }
                catch (SocketException ex)
                {
                    State[device.Id] = "The port cannot be opened";
                    _logger.LogWarning("Analyser {Device}: port {Port} cannot be opened: {Error}", device.Id, device.Port, ex.SocketErrorCode);
                }
            }
        }

        private async Task AcceptAsync(Open open)
        {
            var allowed = IPAddress.Parse(open.Address).MapToIPv6();
            while (!open.Stop.IsCancellationRequested)
            {
                try
                {
                    var client = await open.Listener.AcceptTcpClientAsync(open.Stop.Token);
                    var from = ((IPEndPoint)client.Client.RemoteEndPoint!).Address;
                    if (!from.MapToIPv6().Equals(allowed) && !(IPAddress.IsLoopback(from) && IPAddress.IsLoopback(IPAddress.Parse(open.Address))))
                    {
                        _logger.LogWarning("Analyser {Device}: connection from {Address} refused", open.DeviceId, from);
                        client.Dispose();
                        continue;
                    }
                    _ = TalkAsync(open, client);
                }
                catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException) { return; }
                catch (SocketException ex) { if (open.Stop.IsCancellationRequested) return; _logger.LogWarning("Analyser {Device}: {Error}", open.DeviceId, ex.SocketErrorCode); await Task.Delay(1000); }
            }
        }

        /// <summary>One connection: messages between 0x0B and 0x1C 0x0D, each answered. A message cut off half-way is not stored and not answered, so the analyser sends it again.</summary>
        private async Task TalkAsync(Open open, TcpClient client)
        {
            using var _ = client;
            try
            {
                var stream = client.GetStream();
                var buffer = new byte[8192];
                var message = new List<byte>();
                var inside = false;
                while (!open.Stop.IsCancellationRequested)
                {
                    using var limit = CancellationTokenSource.CreateLinkedTokenSource(open.Stop.Token);
                    limit.CancelAfter(Silence);
                    var count = await stream.ReadAsync(buffer, limit.Token);
                    if (count == 0) return;
                    for (var i = 0; i < count; i++)
                    {
                        var b = buffer[i];
                        if (b == Start) { inside = true; message.Clear(); }
                        else if (b == End && inside)
                        {
                            inside = false;
                            var answer = await AnswerAsync(open.DeviceId, Decode(message.ToArray()));
                            await stream.WriteAsync(new[] { Start }.Concat(Encoding.ASCII.GetBytes(answer)).Append(End).Append(Return).ToArray(), open.Stop.Token);
                        }
                        else if (inside)
                        {
                            message.Add(b);
                            if (message.Count > AnalyserFormats.MaxLength) { _logger.LogWarning("Analyser {Device}: a message was too long", open.DeviceId); return; }
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is OperationCanceledException or IOException or SocketException or ObjectDisposedException) { }
            catch (Exception ex) { _logger.LogError(ex, "Analyser {Device}: the connection failed", open.DeviceId); }
        }

        private async Task<string> AnswerAsync(int deviceId, string text)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var stored = await scope.ServiceProvider.GetRequiredService<LabDeviceService>().ReceiveAsync(deviceId, text, LabDevice.Network);
                // Stored means accepted. Results that did not fit are for the laboratory to solve, not for the analyser to repeat.
                var unread = stored.Status == LabDeviceMessage.Failed && !stored.Problem.Contains("refused,");
                return Hl7Format.Acknowledge(text, unread ? "AE" : "AA", unread ? stored.Problem : "");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Analyser {Device}: a message could not be stored", deviceId);
                return Hl7Format.Acknowledge(text, "AR", "Not stored. Send again later.");
            }
        }

        /// <summary>UTF-8, or Latin-1 for older analysers.</summary>
        public static string Decode(byte[] bytes)
        {
            try { return new UTF8Encoding(false, true).GetString(bytes); }
            catch (DecoderFallbackException) { return Encoding.Latin1.GetString(bytes); }
        }

        // ── Folder ───────────────────────────────────────────────
        /// <summary>Takes finished files from App_Data/analysers/{id}/in and moves them to "done". Files there are deleted after 30 days.</summary>
        private async Task EmptyFolderAsync(LabDevice device)
        {
            var incoming = Directory.CreateDirectory(Path.Combine(_root, device.Id.ToString(), "in"));
            var done = Directory.CreateDirectory(Path.Combine(_root, device.Id.ToString(), "done"));
            State[device.Id] = "Watching the folder";
            foreach (var file in incoming.GetFiles().Where(f => f.LastWriteTimeUtc < DateTime.UtcNow.AddSeconds(-5)).OrderBy(f => f.LastWriteTimeUtc).Take(100))
            {
                try
                {
                    if (file.Length is > 0 and <= AnalyserFormats.MaxLength)
                    {
                        using var scope = _scopes.CreateScope();
                        await scope.ServiceProvider.GetRequiredService<LabDeviceService>().ReceiveAsync(device.Id, Decode(await File.ReadAllBytesAsync(file.FullName)), LabDevice.Folder);
                    }
                    else _logger.LogWarning("Analyser {Device}: a file was empty or too large", device.Id);
                    file.MoveTo(Path.Combine(done.FullName, $"{DateTime.Now:yyyyMMddHHmmssfff}-{file.Name}"));
                }
                catch (IOException) { /* still being written: next time */ }
            }
            foreach (var old in done.GetFiles().Where(f => f.LastWriteTimeUtc < DateTime.UtcNow.AddDays(-30))) old.Delete();
        }
    }
}
