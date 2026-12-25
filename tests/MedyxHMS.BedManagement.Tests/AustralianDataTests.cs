using System.Text.Json;
using ClosedXML.Excel;
using Hl7.Fhir.Model;
using Hl7.Fhir.Serialization;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Implementations;
using MedyxHMS.Services.Integration;
using MedyxHMS.Services.Interfaces;
using MedyxHMS.Services.Privacy;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Task = System.Threading.Tasks.Task;
using Patient = MedyxHMS.Models.Patient;
using Person = MedyxHMS.BedManagement.Tests.ClinicalSafetyTests.Person;
using Silent = MedyxHMS.BedManagement.Tests.ClinicalSafetyTests.Silent;
using JsonObject = System.Text.Json.Nodes.JsonObject;

// Purpose: Australian identifiers and background details: check digits, saving, who receives them, and their form in FHIR.
// All numbers are published examples or made up here with a correct check digit. None was looked up for a person.
namespace MedyxHMS.BedManagement.Tests
{
    // Both groups unpack the HL7 definitions into the same temporary folder, so they must not run at the same time.
    [Collection("HL7 definitions")]
    public class AustralianDataTests
    {
        private static readonly string Ihi = Health("800360", "123456789"), OtherIhi = Health("800360", "987654321"), HpiI = Health("800361", "111122223"), HpiO = Health("800362", "444455556");
        private const string Medicare = "2123456701", Abn = "51824753556";
        private readonly HospitalContext _scope = new();
        private readonly ApplicationDbContext _db;
        private readonly NationalDataService _service;

        /// <summary>The Luhn rule written a second time, so that a mistake in the program is not repeated here.</summary>
        private static string Health(string prefix, string body) => Enumerable.Range(0, 10).Select(c => prefix + body + c)
            .Single(n => n.Select((ch, i) => i % 2 == 0 ? new[] { 0, 2, 4, 6, 8, 1, 3, 5, 7, 9 }[ch - '0'] : ch - '0').Sum() % 10 == 0);

        public AustralianDataTests()
        {
            _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, _scope);
            _db.Hospitals.AddRange(new Hospital { Id = 1, Code = "H1", Name = "Hospital One" }, new Hospital { Id = 2, Code = "H2", Name = "Hospital Two" });
            _db.Doctors.AddRange(new Doctor { Id = 1, FirstName = "Test", LastName = "Doctor", LicenseNumber = "L1" }, new Doctor { Id = 2, FirstName = "Second", LastName = "Doctor", LicenseNumber = "L2" });
            foreach (var id in new[] { 1, 2 })
            {
                _db.Patients.Add(new Patient { Id = id, PatientId = "P-" + id, FirstName = "Synthetic", LastName = "Person", Gender = "Other", DateOfBirth = new DateTime(1980, 1, id) });
                _db.OPDVisits.Add(new OPDVisit { HospitalId = id, PatientId = id, DoctorId = 1, VisitDate = DateTime.Today });
            }
            _db.SaveChanges();
            _service = new NationalDataService(new ClinicalStore(_db, new Person("Receptionist"), Silent.Of<IAuditService>(), Silent.Of<ISystemNotificationService>()));
        }

        private static PatientNationalDetail Full() => new()
        {
            Ihi = Ihi, MedicareNumber = Medicare + "1", MedicareValidTo = new DateTime(2028, 5, 17), DvaNumber = "nbur9080", DvaCard = "DVG", IndigenousStatus = "3",
            SexAtBirth = "female", GenderIdentity = "nonbinary", Pronouns = "they"
        };

        private FhirService Fhir(bool national) { _scope.FilterEnabled = true; _scope.ActiveHospitalId = 1; return new FhirService(_db) { National = national }; }

        // ── Numbers ──
        [Fact]
        public void HealthNumbers_NeedPrefixLengthAndCheckDigit()
        {
            Assert.True(AustralianNumbers.IsIhi(Ihi) && AustralianNumbers.IsHpiI(HpiI) && AustralianNumbers.IsHpiO(HpiO));
            // Every other last digit is wrong, and so is every mistake in one digit.
            foreach (var d in "0123456789".Where(d => d != Ihi[^1])) Assert.False(AustralianNumbers.IsIhi(Ihi[..^1] + d));
            for (var i = 6; i < 16; i++) Assert.False(AustralianNumbers.IsIhi(Ihi[..i] + (Ihi[i] == '9' ? '0' : (char)(Ihi[i] + 1)) + Ihi[(i + 1)..]));
            Assert.False(AustralianNumbers.IsIhi(HpiI) || AustralianNumbers.IsHpiI(HpiO) || AustralianNumbers.IsHpiO(Ihi) || AustralianNumbers.IsIhi(Ihi + "0") || AustralianNumbers.IsIhi(Ihi[..15]) || AustralianNumbers.IsIhi(""));
        }

        [Theory]
        [InlineData(Medicare, true)]
        [InlineData(Medicare + "1", true)]
        [InlineData(Medicare + "0", false)]  // no person 0 on a card
        [InlineData("2123456711", false)]    // wrong check digit
        [InlineData("2123456700", false)]    // no issue 0
        [InlineData("1123456701", false)]    // starts with 2 to 6
        [InlineData("212345670", false)]
        [InlineData("21234567x1", false)]
        [InlineData("", false)]
        public void MedicareNumbers(string number, bool valid) => Assert.Equal(valid, AustralianNumbers.IsMedicare(number));

        [Theory]
        [InlineData("NBUR9080", true)]
        [InlineData("QX901000B", true)]
        [InlineData("V1", true)]
        [InlineData("ABUR9080", false)]
        [InlineData("NBUR908012", false)]
        [InlineData("NBUR", false)]
        [InlineData("NBUR9080\n", false)]
        public void DvaNumbers(string number, bool valid) => Assert.Equal(valid, AustralianNumbers.IsDva(number));

        [Theory]
        [InlineData(Abn, true)]
        [InlineData("51824753557", false)]
        [InlineData("5182475355", false)]
        [InlineData("00000000000", false)]
        public void BusinessNumbers(string number, bool valid) => Assert.Equal(valid, AustralianNumbers.IsAbn(number));

        // ── Saving ──
        [Fact]
        public async Task Saving_CleansTheNumbers_AndKeepsOneRow()
        {
            var typed = Full();
            typed.Ihi = $"{Ihi[..4]} {Ihi[4..8]}-{Ihi[8..12]} {Ihi[12..]}";
            Assert.Empty(await _service.SavePatientAsync(1, typed));
            Assert.Empty(await _service.SavePatientAsync(1, typed));
            var row = await _db.PatientNationalDetails.SingleAsync();
            Assert.Equal((Ihi, "NBUR9080", new DateTime(2028, 5, 1), "Test Receptionist"), (row.Ihi, row.DvaNumber, row.MedicareValidTo, row.UpdatedBy));
            Assert.Empty(await _service.SavePatientAsync(1, new PatientNationalDetail()));
            row = await _db.PatientNationalDetails.SingleAsync();
            Assert.Equal(("", "", null, ""), (row.Ihi, row.MedicareNumber, row.MedicareValidTo, row.IndigenousStatus));
        }

        [Fact]
        public async Task WrongValues_AreRefused_AndNothingIsSaved()
        {
            var bad = await _service.SavePatientAsync(1, new PatientNationalDetail { Ihi = "123", MedicareNumber = "123", DvaNumber = "123", IndigenousStatus = "7", SexAtBirth = "x", GenderIdentity = "x", Pronouns = "x" });
            Assert.Equal(new[] { "DvaNumber", "GenderIdentity", "Ihi", "IndigenousStatus", "MedicareNumber", "Pronouns", "SexAtBirth" }, bad.Keys.Order());
            Assert.Contains("PronounsText", (await _service.SavePatientAsync(1, new PatientNationalDetail { Pronouns = "other", PronounsText = new string('x', 101) })).Keys);
            Assert.Contains("MedicareValidTo", (await _service.SavePatientAsync(1, new PatientNationalDetail { MedicareNumber = Medicare }, unreadableMonth: true)).Keys);
            Assert.Empty(_db.PatientNationalDetails);
        }

        [Fact]
        public async Task ANumber_BelongsToOnePersonOnly()
        {
            Assert.Empty(await _service.SavePatientAsync(1, Full()));
            Assert.Contains("Ihi", (await _service.SavePatientAsync(2, new PatientNationalDetail { Ihi = Ihi })).Keys);
            Assert.Empty(await _service.SavePatientAsync(2, new PatientNationalDetail { Ihi = OtherIhi }));
            await _service.SaveDoctorAsync(1, HpiI);
            await Assert.ThrowsAsync<ClinicalException>(() => _service.SaveDoctorAsync(2, HpiI));
            await Assert.ThrowsAsync<ClinicalException>(() => _service.SaveDoctorAsync(2, Ihi));
            await Assert.ThrowsAsync<ClinicalException>(() => _service.SaveHospitalAsync(1, HpiI, Abn));
            await Assert.ThrowsAsync<ClinicalException>(() => _service.SaveHospitalAsync(1, HpiO, "1"));
        }

        [Fact]
        public async Task ThePatientsCopyOfTheRecord_HoldsTheseDetails()
        {
            await _service.SavePatientAsync(1, Full());
            using var book = new XLWorkbook(new MemoryStream(await new PatientDataService(_db).CopyOfRecordAsync(1, everything: false)));
            Assert.Contains(Ihi, book.Worksheet("Australian details").CellsUsed().Select(c => c.GetString()));
        }

        // ── FHIR ──
        private async Task FillAsync()
        {
            Assert.Empty(await _service.SavePatientAsync(1, Full()));
            await _service.SaveDoctorAsync(1, HpiI);
            await _service.SaveHospitalAsync(1, HpiO, Abn);
        }

        [Fact]
        public async Task AClientWithoutTheRight_ReceivesNothingOfIt()
        {
            await FillAsync();
            var fhir = Fhir(false);
            foreach (var type in FhirService.Shared)
            {
                var text = (await fhir.ReadAsync(type, "1")).Resource.ToJsonString();
                foreach (var secret in new[] { Ihi, Medicare, "NBUR9080", HpiI, HpiO, Abn, "extension", "electronichealth" }) Assert.DoesNotContain(secret, text);
            }
            foreach (var (type, system, number) in new[] { ("Patient", FhirMapper.IhiSystem, Ihi), ("Practitioner", FhirMapper.HpiISystem, HpiI), ("Organization", FhirMapper.HpiOSystem, HpiO) })
                Assert.Equal(403, (await Assert.ThrowsAsync<FhirException>(() => fhir.SearchAsync(type, new Dictionary<string, string> { ["identifier"] = system + "|" + number }))).Status);
        }

        [Fact]
        public async Task Searches_FindTheNumber_InTheHospitalOfTheClientOnly()
        {
            await FillAsync();
            await _service.SavePatientAsync(2, new PatientNationalDetail { Ihi = OtherIhi });
            var fhir = Fhir(true);
            async Task<int> Count(string type, string identifier) => (await fhir.SearchAsync(type, new Dictionary<string, string> { ["identifier"] = identifier })).Page.Total;
            Assert.Equal(1, await Count("Patient", FhirMapper.IhiSystem + "|" + Ihi));
            Assert.Equal(1, await Count("Patient", FhirMapper.MedicareSystem + "|" + Medicare + "1"));
            Assert.Equal(1, await Count("Patient", FhirMapper.DvaSystem + "|NBUR9080"));
            Assert.Equal(1, await Count("Practitioner", FhirMapper.HpiISystem + "|" + HpiI));
            Assert.Equal(1, await Count("Organization", FhirMapper.HpiOSystem + "|" + HpiO));
            Assert.Equal(1, await Count("Organization", FhirMapper.AbnSystem + "|" + Abn));
            Assert.Equal(1, await Count("Patient", "P-1"));
            Assert.Equal(0, await Count("Patient", FhirMapper.IhiSystem + "|" + OtherIhi));   // a patient of hospital two
            Assert.Equal(0, await Count("Patient", FhirMapper.MedicareSystem + "|P-1"));
            Assert.Equal(0, await Count("Patient", FhirMapper.IhiSystem + "|"));              // never all patients without a number
            Assert.Equal(0, await Count("Practitioner", FhirMapper.HpiISystem + "|"));
        }

        [Fact]
        public async Task TheResources_FollowAuBase_AndStayValidR4()
        {
            await FillAsync();
            var fhir = Fhir(true);
            var definitions = new Hl7.Fhir.Specification.Source.CachedResolver(Hl7.Fhir.Specification.Source.ZipSource.CreateValidationSource());
            var validator = new Firely.Fhir.Validation.Validator(definitions, new Hl7.Fhir.Specification.Terminology.LocalTerminologyService(definitions));
            var read = new Dictionary<string, JsonObject>();
            foreach (var type in FhirService.Shared)
            {
                read[type] = (await fhir.ReadAsync(type, "1")).Resource;
                var typed = JsonSerializer.Deserialize<Resource>(read[type].ToJsonString(), new JsonSerializerOptions().ForFhir(ModelInfo.ModelInspector))!;
                // The extensions are defined outside R4, so the R4 definitions cannot resolve them. Nothing else may be reported.
                var problems = validator.Validate(typed).Issue.Where(i => i.Severity is OperationOutcome.IssueSeverity.Error or OperationOutcome.IssueSeverity.Fatal)
                    .Select(i => i.Details?.Text ?? i.Diagnostics).Where(t => !t.Contains("StructureDefinition/individual-") && !t.Contains("StructureDefinition/indigenous-status")).ToList();
                Assert.True(problems.Count == 0, type + ": " + string.Join("; ", problems));
            }

            (string Type, string Value, string? End) Number(string resource, string system)
            {
                var i = read[resource]["identifier"]!.AsArray().Single(x => (string)x!["system"]! == system)!;
                var coding = i["type"]!["coding"]![0]!;
                return ($"{coding["system"]}|{coding["code"]}", (string)i["value"]!, (string?)i["period"]?["end"]);
            }
            const string hl7 = "http://terminology.hl7.org/CodeSystem/v2-0203|", au = "http://terminology.hl7.org.au/CodeSystem/v2-0203|";
            Assert.Equal((hl7 + "NI", Ihi, null), Number("Patient", "http://ns.electronichealth.net.au/id/hi/ihi/1.0"));
            Assert.Equal((hl7 + "MC", Medicare + "1", "2028-05"), Number("Patient", "http://ns.electronichealth.net.au/id/medicare-number"));
            Assert.Equal((au + "DVG", "NBUR9080", null), Number("Patient", "http://ns.electronichealth.net.au/id/dva"));
            Assert.Equal((hl7 + "NPI", HpiI, null), Number("Practitioner", "http://ns.electronichealth.net.au/id/hi/hpii/1.0"));
            Assert.Equal((au + "NOI", HpiO, null), Number("Organization", "http://ns.electronichealth.net.au/id/hi/hpio/1.0"));
            Assert.Equal(Abn, Number("Organization", "http://hl7.org.au/id/abn").Value);

            var extensions = read["Patient"]["extension"]!.AsArray().ToDictionary(e => (string)e!["url"]!, e => e!);
            Assert.Equal("https://healthterminologies.gov.au/fhir/CodeSystem/australian-indigenous-status-1|3",
                extensions["http://hl7.org.au/fhir/StructureDefinition/indigenous-status"]["valueCoding"] is { } s ? $"{s["system"]}|{s["code"]}" : null);
            string Code(string name) => (string)extensions["http://hl7.org/fhir/StructureDefinition/" + name]["extension"]![0]!["valueCodeableConcept"]!["coding"]![0]!["code"]!;
            Assert.Equal(("33791000087105", "LA29520-6", "248152002"), (Code("individual-genderIdentity"), Code("individual-pronouns"), Code("individual-recordedSexOrGender")));
        }

        [Fact]
        public async Task OwnWords_AreSentAsText_AndMissingAnswersAreNotSent()
        {
            await _service.SavePatientAsync(1, new PatientNationalDetail { GenderIdentity = "other", GenderIdentityText = "Sistergirl", Pronouns = "declined" });
            var text = (await Fhir(true).ReadAsync("Patient", "1")).Resource["extension"]!.AsArray();
            Assert.Equal(2, text.Count);
            var identity = text[0]!["extension"]![0]!["valueCodeableConcept"]!;
            Assert.Equal("Sistergirl", (string)identity["text"]!);
            Assert.Null(identity["coding"]);
            Assert.Equal("asked-declined", (string)text[1]!["extension"]![0]!["valueCodeableConcept"]!["coding"]![0]!["code"]!);
        }
    }
}
