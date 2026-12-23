using System.Net;
using System.Text;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Implementations;
using MedyxHMS.Services.Integration;
using MedyxHMS.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static MedyxHMS.BedManagement.Tests.ClinicalSafetyTests;

// Purpose: Messages of laboratory analysers and the connection to the PACS. The equipment is simulated, all data invented.
namespace MedyxHMS.BedManagement.Tests
{
    public class DiagnosticIntegrationTests
    {
        private const string Hl7 = "MSH|^~\\&|SIM|LAB|MEDYX||20260304103000||ORU^R01^ORU_R01|{0}|P|2.5.1\rPID|1||{1}^^^MEDYX||Synthetic^One\rOBR|1|ORDER|{2}|PANEL|||20260304102000\rOBX|1|NM|{3}^Test^L||{4}|{5}|4-6|{6}|||{7}\r";
        private static string Message(string control = "1", string patient = "P-TEST-1", string sample = "S1", string code = "GLU", string value = "5.4", string unit = "mmol/L", string flag = "N", string status = "F") =>
            string.Format(Hl7, control, patient, sample, code, value, unit, flag, status);

        private sealed class Laboratory
        {
            public readonly World World = new("LabTechnician");
            public LabDeviceService Service = null!;
            public Laboratory()
            {
                var db = World.Db;
                db.LabTests.AddRange(new LabTest { Id = 1, TestName = "Synthetic glucose", TestCode = "G", Unit = "mmol/L", IsActive = true }, new LabTest { Id = 2, TestName = "Other test", TestCode = "O", IsActive = true });
                db.LabDevices.Add(new LabDevice { Id = 1, HospitalId = 1, Name = "Simulator" });
                db.LabDeviceTests.Add(new LabDeviceTest { LabDeviceId = 1, DeviceCode = "GLU", LabTestId = 1, Unit = "mmol/L" });
                Sample("S1");
                As("LabTechnician");
            }
            public Laboratory As(string role)
            {
                var store = new ClinicalStore(World.Db, new Person(role), Silent.Of<IAuditService>(), Silent.Of<ISystemNotificationService>());
                Service = new LabDeviceService(store, new LabService(World.Db, new LabTraceabilityService(World.Db, new HttpContextAccessor())));
                return this;
            }
            public LabResult Sample(string number, int hospital = 1, string sample = "Received", string status = "Ordered", int test = 1)
            {
                var result = new LabResult { HospitalId = hospital, PatientId = 1, LabTestId = test, AccessionNumber = number, OrderNumber = "O-" + number, OrderDate = DateTime.Now, SampleStatus = sample, Status = status };
                World.Db.LabResults.Add(result);
                World.Db.SaveChanges();
                return result;
            }
            public Task<StoredMessage> Send(string text) => Service.ReceiveAsync(1, text, "Test");
            public LabResult Result(string number = "S1") => World.Db.LabResults.AsNoTracking().Single(r => r.AccessionNumber == number);
            public LabDeviceResult Line => World.Db.LabDeviceResults.AsNoTracking().OrderByDescending(r => r.Id).First();
        }

        // ── Formats ──
        [Fact]
        public void Hl7_IsRead_WithEscapes_Repeats_AndSampleFields()
        {
            var text = "MSH|^~\\&|A|B|C|D|20260304||OUL^R22|77|P|2.5.1\rPID|1|OLD|P1^^^X~P2\rSPM|1|SPEC&X^Y\rOBR|1|PLACER^1|FILLER^2|X|||20260304101500\rOBX|1|ST|C\\T\\D^n||a\\S\\b\\F\\c|10\\S\\9/L^x|||||F";
            var spm = new Hl7Format().Read(text, "SPM-2");
            var r = Assert.Single(spm.Readings);
            Assert.Equal(("77", "SPEC", "C&D", "a^b|c", "10^9/L"), (spm.ControlId, r.SampleId, r.Code, r.Value, r.Unit));
            Assert.Equal(new[] { "P1", "P2", "OLD" }, r.PatientNumbers);
            Assert.Equal(new DateTime(2026, 3, 4, 10, 15, 0), r.MeasuredAt);
            Assert.Equal("PLACER", new Hl7Format().Read(text, "OBR-2").Readings[0].SampleId);
            Assert.Equal("FILLER", new Hl7Format().Read(text.Replace("\r", "\r\n"), "OBR-3").Readings[0].SampleId);
        }

        [Theory]
        [InlineData("")]
        [InlineData("hello")]
        [InlineData("MSH|^~\\&|")]
        [InlineData("MSH|^~\\&|A|B|C|D|20260304||ADT^A01|1|P|2.5\rPID|1")]
        [InlineData("MSH|^~\\&|A|B|C|D|20260304||ORU^R01||P|2.5\rOBX|1|NM|A||1")]
        [InlineData("MSH|^~\\&|A|B|C|D|20260304||ORU^R01|1|P|2.5\rOBR|1||S1")]
        public void Hl7_ThatIsBroken_IsRefused(string text) => Assert.Throws<AnalyserFormatException>(() => new Hl7Format().Read(text, "OBR-3"));

        [Fact]
        public void Acknowledgement_NamesTheMessage_AndCannotBeUsedToInjectSegments()
        {
            var ack = Hl7Format.Acknowledge(Message("CTRL9"), "AE", "bad|text\rPID|1");
            Assert.Contains("\rMSA|AE|CTRL9|badtextPID1\r", ack);
            Assert.Contains("|ACK|", ack);
            Assert.Equal(2, ack.Split('\r', StringSplitOptions.RemoveEmptyEntries).Length);
            Assert.Contains("MSA|AR|", Hl7Format.Acknowledge("nonsense", "AR"));
        }

        private const string Astm = "H|\\^&|||Sim|||||||P|1|20260304\rP|1|P-TEST-1\rO|1|S1||^^^GLU\rR|1|^^^GLU|5.4|mmol/L|4-6|N||F||op|20260304101000|20260304101500\rL|1|N\r";
        private static string Frame(int number, string text) { var body = number + text + '\u0003'; return '\u0002' + body + (body.Sum(c => c) % 256).ToString("X2") + "\r\n"; }

        [Fact]
        public void Astm_IsRead_WithAndWithoutFrames_AndAWrongChecksumIsRefused()
        {
            var framed = string.Concat(Astm.Split('\r', StringSplitOptions.RemoveEmptyEntries).Select((r, i) => Frame((i + 1) % 8, r + "\r")));
            foreach (var text in new[] { Astm, framed })
            {
                var r = Assert.Single(new AstmFormat().Read(text, "").Readings);
                Assert.Equal(("S1", "GLU", "5.4", "mmol/L", "N", "F"), (r.SampleId, r.Code, r.Value, r.Unit, r.Flag, r.DeviceStatus));
                Assert.Equal(new DateTime(2026, 3, 4, 10, 15, 0), r.MeasuredAt);
            }
            Assert.Throws<AnalyserFormatException>(() => new AstmFormat().Read(framed.Replace("5.4", "9.4"), ""));
            Assert.Throws<AnalyserFormatException>(() => new AstmFormat().Read(framed[..^6], ""));
            Assert.Throws<AnalyserFormatException>(() => new AstmFormat().Read(Astm.Replace("L|1|N\r", ""), ""));
        }

        [Fact]
        public void Csv_IsRead_AndShortLinesAreRefused()
        {
            var read = new CsvFormat().Read("sample,code,value,unit,flag\r\nS1,GLU,\"5.4\",mmol/L,H\r\n\r\nS2,GLU,6", "");
            Assert.Equal(new[] { "S1", "S2" }, read.Readings.Select(r => r.SampleId));
            Assert.Equal("5.4", read.Readings[0].Value);
            Assert.Throws<AnalyserFormatException>(() => new CsvFormat().Read("S1,GLU", ""));
            Assert.Throws<AnalyserFormatException>(() => new CsvFormat().Read("", ""));
        }

        // ── Entering ──
        [Fact]
        public async Task GoodResult_IsEntered_ButNeverCompleted()
        {
            var lab = new Laboratory();
            Assert.Equal(LabDeviceMessage.Processed, (await lab.Send(Message(flag: "HH"))).Status);
            var r = lab.Result();
            Assert.Equal(("5.4", "In Progress", "Critical high", "Simulator"), (r.ResultValue, r.Status, r.Interpretation, r.PerformedBy));
            Assert.Null(r.SignedOffAt);
            Assert.Equal("", r.VerifiedBy);
        }

        [Fact]
        public async Task SameMessageAgain_IsCounted_NotEnteredTwice()
        {
            var lab = new Laboratory();
            await lab.Send(Message());
            var again = await lab.Send(Message());
            Assert.True(again.Repeated);
            Assert.Equal(1, lab.World.Db.LabDeviceMessages.Single().Repeats);
            Assert.Single(lab.World.Db.LabDeviceResults);
        }

        [Theory]
        [InlineData("patient", "belongs to somebody else")]
        [InlineData("code", "not linked")]
        [InlineData("unit", "expected")]
        [InlineData("status", "Enter it by hand")]
        [InlineData("value", "no value")]
        [InlineData("sample", "sample number is missing")]
        [InlineData("test", "different test")]
        [InlineData("done", "already completed")]
        [InlineData("rejected", "was rejected")]
        [InlineData("other", "already has a different value")]
        public async Task WhatDoesNotFit_IsRefused_AndNothingIsEntered(string fault, string reason)
        {
            var lab = new Laboratory();
            lab.Sample("T2", test: 2);
            lab.Sample("DONE", status: "Completed");
            lab.Sample("REJ", sample: "Rejected");
            lab.Sample("OLD").ResultValue = "9";
            lab.World.Db.SaveChanges();
            var before = lab.World.Db.LabResults.AsNoTracking().Select(r => r.ResultValue).ToList();
            var sent = await lab.Send(fault switch
            {
                "patient" => Message(patient: "P-OTHER"), "code" => Message(code: "NA"), "unit" => Message(unit: "mg/dL"), "status" => Message(status: "C"), "value" => Message(value: ""), "sample" => Message(sample: ""),
                "test" => Message(sample: "T2"), "done" => Message(sample: "DONE"), "rejected" => Message(sample: "REJ"), _ => Message(sample: "OLD")
            });
            Assert.Equal(LabDeviceMessage.Failed, sent.Status);
            Assert.Contains(reason, lab.Line.Reason);
            Assert.Equal(before, lab.World.Db.LabResults.AsNoTracking().Select(r => r.ResultValue).ToList());
            Assert.NotEmpty(lab.World.Db.LabDevices.Single().LastProblem);
        }

        [Fact]
        public async Task SampleOfAnotherHospital_IsNotEntered()
        {
            var lab = new Laboratory();
            lab.Sample("H2", hospital: 2);
            Assert.Equal(LabDeviceMessage.Waiting, (await lab.Send(Message(sample: "H2"))).Status);
            Assert.Equal("", lab.Result("H2").ResultValue);
        }

        [Fact]
        public async Task SampleNotReceivedYet_IsTriedAgainLater_AndGivenUpAfterSixTimes()
        {
            var lab = new Laboratory();
            var sample = lab.Sample("LATE", sample: "Collected");
            var sent = await lab.Send(Message(sample: "LATE"));
            Assert.Equal(LabDeviceMessage.Waiting, sent.Status);
            Assert.Equal(0, await lab.Service.RetryDueAsync());
            void Due() { lab.World.Db.LabDeviceMessages.Single().NextAttemptAt = DateTime.Now.AddMinutes(-1); lab.World.Db.SaveChanges(); }
            for (var i = 0; i < 5; i++) { Due(); Assert.Equal(1, await lab.Service.RetryDueAsync()); }
            Assert.Equal(LabDeviceMessage.Failed, lab.World.Db.LabDeviceMessages.Single().Status);
            sample.SampleStatus = "Received";
            lab.World.Db.SaveChanges();
            Assert.Equal(LabDeviceMessage.Processed, (await lab.Service.RetryAsync(sent.Id)).Status);
            Assert.Equal("5.4", lab.Result("LATE").ResultValue);
            await Assert.ThrowsAsync<ClinicalException>(() => lab.Service.RetryAsync(sent.Id));
        }

        [Fact]
        public async Task RejectedControl_HoldsTheResultBack()
        {
            var lab = new Laboratory();
            lab.World.Db.LabQcRuns.Add(new LabQcRun { HospitalId = 1, LabTestId = 1, Outcome = "Rejected", RunAt = DateTime.Now });
            lab.World.Db.SaveChanges();
            Assert.Equal(LabDeviceMessage.Waiting, (await lab.Send(Message())).Status);
            Assert.Equal("", lab.Result().ResultValue);
        }

        [Fact]
        public async Task UnreadableMessage_IsKept_CannotBeRetried_AndIsDismissedWithAReason()
        {
            var lab = new Laboratory();
            var sent = await lab.Send("garbage");
            Assert.Equal(LabDeviceMessage.Failed, sent.Status);
            await Assert.ThrowsAsync<ClinicalException>(() => lab.Service.RetryAsync(sent.Id));
            await Assert.ThrowsAsync<ClinicalException>(() => lab.Service.DismissAsync(sent.Id, " "));
            await lab.Service.DismissAsync(sent.Id, "Test");
            Assert.Equal("garbage", lab.World.Db.LabDeviceMessages.Single().Content);
            Assert.Equal(LabDeviceMessage.Dismissed, lab.World.Db.LabDeviceMessages.Single().Status);
        }

        // ── Rights and set-up ──
        [Fact]
        public async Task Roles_AreChecked()
        {
            var lab = new Laboratory();
            await Assert.ThrowsAsync<ClinicalException>(() => lab.Service.SaveDeviceAsync(new LabDevice { Name = "X" }));
            await Assert.ThrowsAsync<ClinicalException>(() => lab.Service.LinkTestAsync(1, "X", 1, null));
            await Assert.ThrowsAsync<ClinicalException>(() => lab.Service.UnlinkTestAsync(1));
            await Assert.ThrowsAsync<ClinicalException>(() => lab.As("Nurse").Service.DismissAsync(1, "x"));
            await lab.As("Pathologist").Service.LinkTestAsync(1, "GLU2", 1, "");
            Assert.Equal("mmol/L", lab.World.Db.LabDeviceTests.Single(t => t.DeviceCode == "GLU2").Unit);
        }

        [Fact]
        public async Task Setup_RefusesUnsafeOrUnclearValues()
        {
            var lab = new Laboratory().As("Admin");
            LabDevice Net(string address, int? port, string format = "HL7") => new() { Name = "N", Connection = "Network", Format = format, Address = address, Port = port };
            foreach (var bad in new[] { Net("", 5000), Net("lab-pc", 5000), Net("10.0.0.5", 80), Net("10.0.0.5", null), Net("10.0.0.5", 5000, "ASTM"), new LabDevice { Name = "", Format = "HL7" }, new LabDevice { Name = "x", Format = "XYZ" } })
                await Assert.ThrowsAsync<ClinicalException>(() => lab.Service.SaveDeviceAsync(bad));
            await lab.Service.SaveDeviceAsync(Net("10.0.0.5", 5000));
            await Assert.ThrowsAsync<ClinicalException>(() => lab.Service.SaveDeviceAsync(Net("10.0.0.6", 5000)));
            await Assert.ThrowsAsync<ClinicalException>(() => lab.Service.LinkTestAsync(1, "GLU", 1, ""));
            await Assert.ThrowsAsync<ClinicalException>(() => lab.Service.LinkTestAsync(1, "NEW", 1, "mg/dL"));
            lab.World.Db.LabDevices.First().IsActive = false;
            lab.World.Db.SaveChanges();
            await Assert.ThrowsAsync<ClinicalException>(() => lab.Send(Message()));
        }

        // ── PACS ──
        private sealed class Archive : HttpMessageHandler, IHttpClientFactory
        {
            public readonly List<HttpRequestMessage> Asked = new();
            public Func<string, (HttpStatusCode, byte[], string)> Answer = _ => (HttpStatusCode.OK, "[]"u8.ToArray(), "application/dicom+json");
            public HttpClient CreateClient(string name) => new(this, false);
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
            {
                Asked.Add(request);
                var (status, content, type) = Answer(request.RequestUri!.PathAndQuery);
                return Task.FromResult(new HttpResponseMessage(status) { Content = new ByteArrayContent(content) { Headers = { ContentType = new(type) } } });
            }
        }

        private static (PacsService Pacs, Archive Archive, World World) Pacs(string signIn = "None", string address = "https://pacs.test/dicom-web/", string enabled = "true")
        {
            var world = new World("Radiologist");
            foreach (var (k, v) in new[] { ("Pacs:Enabled", enabled), ("Pacs:DicomWebUrl", address), ("Pacs:SignIn", signIn), ("Pacs:Username", "user"), ("Pacs:Password", "synthetic") })
                world.Db.Settings.Add(new Setting { Key = k, Value = v, Category = "Imaging", Description = "" });
            world.Db.SaveChanges();
            var archive = new Archive();
            return (new PacsService(new ClinicalStore(world.Db, new Person("Radiologist"), Silent.Of<IAuditService>(), Silent.Of<ISystemNotificationService>()), archive), archive, world);
        }

        private static byte[] Studies(params (string Uid, string Patient)[] studies) =>
            Encoding.UTF8.GetBytes("[" + string.Join(",", studies.Select(s => $"{{\"0020000D\":{{\"vr\":\"UI\",\"Value\":[\"{s.Uid}\"]}},\"00100020\":{{\"vr\":\"LO\",\"Value\":[\"{s.Patient}\"]}}}}")) + "]");

        [Fact]
        public async Task Study_IsFoundByOrderNumber_ForTheSamePatientOnly()
        {
            var (pacs, archive, _) = Pacs();
            archive.Answer = _ => (HttpStatusCode.OK, Studies(("1.2.3", "P-TEST-1")), "application/dicom+json");
            Assert.Equal("1.2.3", await pacs.FindAsync("R 1&x", "p-test-1"));
            Assert.Contains("AccessionNumber=R%201%26x", archive.Asked[0].RequestUri!.AbsoluteUri);
            Assert.Contains("different patient", (await Assert.ThrowsAsync<ClinicalException>(() => pacs.FindAsync("R1", "P-2"))).Message);
            archive.Answer = _ => (HttpStatusCode.OK, Studies(("1.2.3", "")), "application/dicom+json");
            await Assert.ThrowsAsync<ClinicalException>(() => pacs.CheckAsync("1.2.3", "P-TEST-1"));
            archive.Answer = _ => (HttpStatusCode.OK, Studies(("1.2.3", "P-TEST-1"), ("1.2.4", "P-TEST-1")), "application/dicom+json");
            Assert.Contains("more than one", (await Assert.ThrowsAsync<ClinicalException>(() => pacs.FindAsync("R1", "P-TEST-1"))).Message);
        }

        [Theory]
        [InlineData(204, "", "no study")]
        [InlineData(401, "", "refused the sign-in")]
        [InlineData(500, "secret detail", "did not answer")]
        [InlineData(302, "", "did not answer")]
        [InlineData(200, "<html>", "unexpected")]
        [InlineData(200, "{}", "unexpected")]
        public async Task Pacs_Problems_GiveClearMessages(int status, string body, string message)
        {
            var (pacs, archive, _) = Pacs();
            archive.Answer = _ => ((HttpStatusCode)status, Encoding.UTF8.GetBytes(body), "text/html");
            Assert.Contains(message, (await Assert.ThrowsAsync<ClinicalException>(() => pacs.FindAsync("R1", "P-TEST-1"))).Message);
        }

        [Fact]
        public async Task Pacs_SignIn_IsSentOverHttpsOnly()
        {
            var (basic, archive, _) = Pacs("Basic");
            await basic.TestAsync();
            Assert.Equal("Basic", archive.Asked[0].Headers.Authorization!.Scheme);
            var (bearer, second, _) = Pacs("Bearer");
            await bearer.TestAsync();
            Assert.Equal("synthetic", second.Asked[0].Headers.Authorization!.Parameter);
            var (open, third, _) = Pacs("Basic", "http://pacs.test/dicom-web");
            await Assert.ThrowsAsync<ClinicalException>(open.TestAsync);
            Assert.Empty(third.Asked);
            var (off, fourth, _) = Pacs(enabled: "false");
            await Assert.ThrowsAsync<ClinicalException>(off.TestAsync);
            Assert.Empty(fourth.Asked);
            Assert.True(MedyxHMS.Services.Security.SecretProtector.IsSecretSetting("Pacs:Password"));
        }

        [Fact]
        public async Task Preview_AcceptsPicturesOnly()
        {
            var (pacs, archive, _) = Pacs();
            var instance = Encoding.UTF8.GetBytes("[{\"00080018\":{\"vr\":\"UI\",\"Value\":[\"1.2.9\"]}}]");
            var picture = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 };
            archive.Answer = path => path.Contains("/rendered") ? (HttpStatusCode.OK, picture, "text/html") : (HttpStatusCode.OK, instance, "application/dicom+json");
            Assert.Equal("image/jpeg", (await pacs.PreviewAsync("1.2.3", "1.2.4"))!.Value.Type);
            picture = "<script>"u8.ToArray();
            Assert.Null(await pacs.PreviewAsync("1.2.3", "1.2.4"));
            picture = new byte[5_000_001];
            await Assert.ThrowsAsync<ClinicalException>(() => pacs.PreviewAsync("1.2.3", "1.2.4"));
        }

        [Theory]
        [InlineData("1.2.840.1", true)]
        [InlineData("1", false)]
        [InlineData("1.2/../x", false)]
        [InlineData("1.2.\n", false)]
        [InlineData(null, false)]
        public void StudyIdentifiers_AreChecked(string? uid, bool good) => Assert.Equal(good, PacsService.IsUid(uid));
    }
}
