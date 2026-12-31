using System.Net;
using System.Security.Cryptography;
using System.Text;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

// Purpose: Takes the messages of laboratory analysers into a queue and enters their results. A result is never completed or
// signed here: a person checks it. When anything does not fit (sample, patient, test, unit, control), nothing is entered.
namespace MedyxHMS.Services.Integration
{
    public sealed record StoredMessage(int Id, string Status, string Problem, bool Repeated);

    public class LabDeviceService
    {
        public const int MaxAttempts = 6;
        /// <summary>One message at a time, so that a retry by hand and the background work never enter a result twice.</summary>
        private static readonly SemaphoreSlim Turn = new(1, 1);

        private readonly ApplicationDbContext _db;
        private readonly ClinicalStore _store;
        private readonly ILabService _lab;

        public LabDeviceService(ClinicalStore store, ILabService lab)
        {
            _store = store;
            _db = store.Db;
            _lab = lab;
        }

        // ── Receiving ────────────────────────────────────────────
        /// <summary>Stores a message and enters what fits. A message that arrived before is counted, not entered again.</summary>
        public async Task<StoredMessage> ReceiveAsync(int deviceId, string content, string source)
        {
            if (content.Length > AnalyserFormats.MaxLength) throw new ClinicalException("The message is too long.");
            var device = await _db.LabDevices.FirstOrDefaultAsync(d => d.Id == deviceId && d.IsActive) ?? throw new ClinicalException("The analyser was not found or is switched off.");
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content.Trim())));
            await Turn.WaitAsync();
            try
            {
                var known = await _db.LabDeviceMessages.FirstOrDefaultAsync(m => m.LabDeviceId == deviceId && m.ContentHash == hash);
                if (known != null)
                {
                    known.Repeats++;
                    known.LastRepeatAt = DateTime.Now;
                    await _db.SaveChangesAsync();
                    return new(known.Id, known.Status, known.Problem, true);
                }
                var message = new LabDeviceMessage { LabDeviceId = deviceId, HospitalId = device.HospitalId, Source = source, ContentHash = hash, Content = content };
                try
                {
                    var read = AnalyserFormats.Get(device.Format).Read(content, device.SampleField);
                    message.ControlId = read.ControlId;
                    message.Results = read.Readings.Select((r, i) => new LabDeviceResult
                    {
                        Position = i + 1, SampleId = ClinicalStore.Cut(r.SampleId, 60), DeviceCode = ClinicalStore.Cut(r.Code, 60), Value = ClinicalStore.Cut(r.Value, 500), Unit = ClinicalStore.Cut(r.Unit, 40), Flag = ClinicalStore.Cut(r.Flag, 20),
                        MeasuredAt = r.MeasuredAt, DeviceStatus = ClinicalStore.Cut(r.DeviceStatus, 10), PatientNumbers = ClinicalStore.Cut(string.Join(' ', r.PatientNumbers), 200)
                    }).ToList();
                }
                catch (AnalyserFormatException ex)
                {
                    message.Status = LabDeviceMessage.Failed;
                    message.Problem = ClinicalStore.Cut(ex.Message, 500);
                }
                device.LastMessageAt = DateTime.Now;
                _db.LabDeviceMessages.Add(message);
                await _db.SaveChangesAsync();
                if (message.Results.Count > 0) await EnterAsync(message, device);
                else await ReportAsync(message, device);
                return new(message.Id, message.Status, message.Problem, false);
            }
            finally { Turn.Release(); }
        }

        // ── Entering results ─────────────────────────────────────
        private async Task EnterAsync(LabDeviceMessage message, LabDevice device)
        {
            message.Attempts++;
            var map = await _db.LabDeviceTests.AsNoTracking().Where(t => t.LabDeviceId == device.Id).ToListAsync();
            foreach (var line in message.Results.Where(r => r.Status != LabDeviceResult.Imported).OrderBy(r => r.Position))
            {
                var (status, reason, resultId) = await EnterOneAsync(line, device, map);
                line.Status = status;
                line.Reason = ClinicalStore.Cut(reason, 300);
                line.LabResultId = resultId ?? line.LabResultId;
                await _db.SaveChangesAsync();
            }
            var waiting = message.Results.Count(r => r.Status == LabDeviceResult.Waiting);
            var refused = message.Results.Count(r => r.Status == LabDeviceResult.Refused);
            message.NextAttemptAt = null;
            if (waiting > 0 && message.Attempts < MaxAttempts)
            {
                message.Status = LabDeviceMessage.Waiting;
                message.NextAttemptAt = DateTime.Now.AddMinutes(2 * Math.Pow(2, message.Attempts));
            }
            else message.Status = waiting + refused > 0 ? LabDeviceMessage.Failed : LabDeviceMessage.Processed;
            message.Problem = waiting + refused == 0 ? "" : $"{refused} refused, {waiting} waiting, {message.Results.Count - refused - waiting} entered.";
            await _db.SaveChangesAsync();
            await ReportAsync(message, device);
        }

        private async Task ReportAsync(LabDeviceMessage message, LabDevice device)
        {
            await _store.AuditAsync("IMPORT", "LabDeviceMessage", message.Id, $"{device.Name}: {message.Status}. {message.Problem}");
            if (message.Status != LabDeviceMessage.Failed) return;
            device.LastProblemAt = DateTime.Now;
            device.LastProblem = ClinicalStore.Cut(message.Problem, 300);
            await _db.SaveChangesAsync();
            await _store.NotifyRolesAsync("Analyser message needs attention", $"{device.Name}: {message.Problem}", "Laboratory", "LabDeviceMessage", message.Id, "LabTechnician");
        }

        private async Task<(string Status, string Reason, int? ResultId)> EnterOneAsync(LabDeviceResult line, LabDevice device, List<LabDeviceTest> map)
        {
            static (string, string, int?) No(string why) => (LabDeviceResult.Refused, why, null);
            static (string, string, int?) Later(string why) => (LabDeviceResult.Waiting, why, null);

            if (line.SampleId.Length == 0) return No("The sample number is missing.");
            if (line.Value.Length == 0) return No("The analyser sent no value.");
            if (line.DeviceStatus is not ("" or "F" or "P")) return No($"The analyser marked this result \"{line.DeviceStatus}\" (corrected, deleted or not obtained). Enter it by hand.");
            var test = map.FirstOrDefault(t => string.Equals(t.DeviceCode, line.DeviceCode, StringComparison.OrdinalIgnoreCase));
            if (test == null) return No($"The code \"{line.DeviceCode}\" is not linked to a test.");
            if (!SameUnit(line.Unit, test.Unit)) return No($"The unit is \"{line.Unit}\", expected \"{test.Unit}\".");
            // Without the filter, so that a sample of another hospital is recognised as such and not entered.
            var result = await _db.LabResults.IgnoreQueryFilters().Include(r => r.Patient).FirstOrDefaultAsync(r => r.AccessionNumber == line.SampleId);
            if (result == null || result.HospitalId != device.HospitalId) return Later("No sample with this number in this hospital.");
            if (result.LabTestId != test.LabTestId) return No("This sample was ordered for a different test.");
            var numbers = line.PatientNumbers.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (numbers.Length > 0 && !numbers.Contains(result.Patient.PatientId, StringComparer.OrdinalIgnoreCase)) return No("The patient number of the analyser belongs to somebody else than the sample. Check the sample now.");
            if (result.SignedOffAt != null || result.Status is "Completed" or "Cancelled") return No($"The result is already {result.Status.ToLowerInvariant()}.");
            if (result.SampleStatus == "Rejected") return No("The sample was rejected.");
            if (await _db.CultureReports.IgnoreQueryFilters().AnyAsync(c => c.LabResultId == result.Id)) return No("This sample has a culture. Enter it on the page of the culture.");
            if (result.SampleStatus != "Received") return Later($"The sample is not received (it is {result.SampleStatus.ToLowerInvariant()}).");
            if (!string.IsNullOrWhiteSpace(result.ResultValue)) return result.ResultValue == line.Value ? (LabDeviceResult.Imported, "This value was already there.", result.Id) : No("The sample already has a different value. Decide by hand which one counts.");
            var control = await _db.LabQcRuns.IgnoreQueryFilters().Where(q => q.LabTestId == result.LabTestId && q.HospitalId == device.HospitalId).OrderByDescending(q => q.RunAt).Select(q => q.Outcome).FirstOrDefaultAsync();
            if (control == "Rejected") return Later("The last quality control of this test was rejected. Repeat the control first.");
            var saved = await _lab.UpdateLabResultAsync(new LabResult
            {
                Id = result.Id, ResultValue = line.Value, Unit = line.Unit, Interpretation = Meaning(line.Flag) ?? result.Interpretation, Status = "In Progress", Notes = result.Notes, PerformedBy = ClinicalStore.Cut(device.Name, 100)
            });
            return saved == null ? Later("The result could not be opened.") : (LabDeviceResult.Imported, "Entered. A person must check and complete it.", result.Id);
        }

        /// <summary>Units are compared without blanks and case-sensitively otherwise: "mg" and "Mg" are not the same.</summary>
        private static bool SameUnit(string a, string b) => a.Replace(" ", "") == b.Replace(" ", "");

        /// <summary>HL7 table 0078, also used by ASTM. An unknown flag is left to the person who checks.</summary>
        private static string? Meaning(string flag) => flag.ToUpperInvariant() switch
        {
            "N" => "Normal", "H" => "High", "L" => "Low", "HH" => "Critical high", "LL" => "Critical low", "A" => "Abnormal", "AA" => "Critical", _ => null
        };

        // ── Retry ────────────────────────────────────────────────
        public async Task<int> RetryDueAsync()
        {
            var due = await _db.LabDeviceMessages.Where(m => m.Status == LabDeviceMessage.Waiting && m.NextAttemptAt <= DateTime.Now).OrderBy(m => m.ReceivedAt).Select(m => m.Id).Take(50).ToListAsync();
            foreach (var id in due) await RunAgainAsync(id, false);
            return due.Count;
        }

        private async Task<LabDeviceMessage> RunAgainAsync(int id, bool byHand)
        {
            await Turn.WaitAsync();
            try
            {
                var message = await _db.LabDeviceMessages.Include(m => m.LabDevice).Include(m => m.Results).FirstOrDefaultAsync(m => m.Id == id) ?? throw new ClinicalException("The message was not found.");
                await _db.Entry(message).ReloadAsync();
                if (message.Status is LabDeviceMessage.Processed or LabDeviceMessage.Dismissed) { if (byHand) throw new ClinicalException($"This message is already {message.Status.ToLowerInvariant()}."); return message; }
                if (message.Results.Count == 0) throw new ClinicalException("This message could not be read. Trying again does not help: send it again from the analyser or dismiss it.");
                if (byHand) message.Attempts = 0;
                await EnterAsync(message, message.LabDevice);
                return message;
            }
            finally { Turn.Release(); }
        }

        public async Task<LabDeviceMessage> RetryAsync(int id)
        {
            RequireLaboratory();
            return await RunAgainAsync(id, true);
        }

        public async Task DismissAsync(int id, string? reason)
        {
            RequireLaboratory();
            var why = ClinicalStore.Required(reason, "Reason", 300);
            var message = await _db.LabDeviceMessages.FirstOrDefaultAsync(m => m.Id == id) ?? throw new ClinicalException("The message was not found.");
            if (message.Status is LabDeviceMessage.Processed or LabDeviceMessage.Dismissed) throw new ClinicalException($"This message is already {message.Status.ToLowerInvariant()}.");
            message.Status = LabDeviceMessage.Dismissed;
            message.NextAttemptAt = null;
            message.HandledBy = _store.User.Name;
            message.HandledAt = DateTime.Now;
            message.Problem = ClinicalStore.Cut($"{message.Problem} Dismissed: {why}", 500);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("DISMISS", "LabDeviceMessage", id, why);
        }

        // ── Set-up ───────────────────────────────────────────────
        private void RequireLaboratory()
        {
            if (!_store.User.IsInRole("LabTechnician") && !_store.User.IsInRole("Pathologist") && !_store.User.IsManager) throw new ClinicalException("Only laboratory staff can do this.");
        }

        private void RequireManager()
        {
            if (!_store.User.IsManager) throw new ClinicalException("Only an administrator can set up an analyser.");
        }

        public async Task<int> SaveDeviceAsync(LabDevice input)
        {
            RequireManager();
            var device = input.Id == 0 ? new LabDevice() : await _db.LabDevices.FirstOrDefaultAsync(d => d.Id == input.Id) ?? throw new ClinicalException("The analyser was not found.");
            device.Name = ClinicalStore.Required(input.Name, "Name", 100);
            device.Manufacturer = ClinicalStore.Cut(input.Manufacturer, 100);
            device.SerialNumber = ClinicalStore.Cut(input.SerialNumber, 100);
            device.Format = ClinicalStore.OneOf(input.Format, "Format", AnalyserFormats.All.Select(f => f.Name).ToArray());
            device.Connection = ClinicalStore.OneOf(input.Connection, "Connection", LabDevice.Connections);
            device.SampleField = ClinicalStore.OneOf(input.SampleField, "Sample field", Hl7Format.SampleFields);
            device.IsActive = input.IsActive;
            (device.Address, device.Port) = ("", null);
            if (device.Connection == LabDevice.Network)
            {
                if (device.Format != "HL7") throw new ClinicalException("A network connection is available for HL7 only. Use a folder for the other formats.");
                if (!IPAddress.TryParse(input.Address?.Trim(), out var address)) throw new ClinicalException("Enter the IP address of the analyser.");
                if (input.Port is not (>= 1024 and <= 65535)) throw new ClinicalException("Enter a port from 1024 to 65535.");
                if (await _db.LabDevices.IgnoreQueryFilters().AnyAsync(d => d.Id != device.Id && d.Port == input.Port)) throw new ClinicalException("Another analyser uses this port.");
                (device.Address, device.Port) = (address.ToString(), input.Port);
            }
            if (device.Id == 0) _db.LabDevices.Add(device);
            await _db.SaveChangesAsync();
            await _store.AuditAsync(input.Id == 0 ? "CREATE" : "UPDATE", "LabDevice", device.Id, $"{device.Name}, {device.Format}, {device.Connection} {device.Address} {device.Port}, {(device.IsActive ? "on" : "off")}");
            return device.Id;
        }

        public async Task LinkTestAsync(int deviceId, string? code, int testId, string? unit)
        {
            if (!_store.User.IsInRole("Pathologist") && !_store.User.IsManager) throw new ClinicalException("Only a pathologist or an administrator can link a code to a test.");
            var device = await _db.LabDevices.FirstOrDefaultAsync(d => d.Id == deviceId) ?? throw new ClinicalException("The analyser was not found.");
            var test = await _db.LabTests.AsNoTracking().FirstOrDefaultAsync(t => t.Id == testId && t.IsActive) ?? throw new ClinicalException("Choose a test.");
            var name = ClinicalStore.Required(code, "Code", 60);
            if (await _db.LabDeviceTests.AnyAsync(t => t.LabDeviceId == deviceId && t.DeviceCode == name)) throw new ClinicalException("This code is already linked. Remove the old link first.");
            var expected = ClinicalStore.Cut(unit, 40);
            if (expected.Length > 0 && !string.IsNullOrWhiteSpace(test.Unit) && !SameUnit(expected, test.Unit)) throw new ClinicalException($"{test.TestName} is reported in {test.Unit}. Set the analyser to that unit: values are not converted.");
            _db.LabDeviceTests.Add(new LabDeviceTest { LabDeviceId = deviceId, DeviceCode = name, LabTestId = testId, Unit = expected.Length > 0 ? expected : test.Unit ?? "", ConfirmedBy = _store.User.Name });
            await _db.SaveChangesAsync();
            await _store.AuditAsync("LINK", "LabDevice", deviceId, $"{device.Name}: {name} = {test.TestName} ({expected})");
        }

        public async Task UnlinkTestAsync(int id)
        {
            if (!_store.User.IsInRole("Pathologist") && !_store.User.IsManager) throw new ClinicalException("Only a pathologist or an administrator can change links.");
            var link = await _db.LabDeviceTests.Include(t => t.LabDevice).FirstOrDefaultAsync(t => t.Id == id) ?? throw new ClinicalException("The link was not found.");
            _db.LabDeviceTests.Remove(link);
            await _db.SaveChangesAsync();
            await _store.AuditAsync("UNLINK", "LabDevice", link.LabDeviceId, $"{link.LabDevice.Name}: {link.DeviceCode}");
        }
    }
}
