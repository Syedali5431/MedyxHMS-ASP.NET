using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using Microsoft.EntityFrameworkCore;
using Xunit;
using World = MedyxHMS.BedManagement.Tests.ClinicalSafetyTests.World;

namespace MedyxHMS.BedManagement.Tests;

// Purpose: The LMS arithmetic against values published by the CDC, the approval of references and the rules of measurements.
public class GrowthTests
{
    private static async Task<ClinicalException> Refused(Func<Task> work) => await Assert.ThrowsAnyAsync<ClinicalException>(work);
    private static GrowthTables Cdc => GrowthTables.Of(GrowthTables.Text(GrowthTables.Cdc()));

    /// <summary>The row 9.5 of the CDC stands for the whole tenth month; its example of 58 % belongs to this age.</summary>
    private static World NineAndAHalf() => Child(9.5);

    private static World Child(double months, string sex = "Male", string role = "Doctor")
    {
        var w = new World(role);
        var p = w.Db.Patients.Single();
        p.DateOfBirth = DateTime.Today.AddDays(-Math.Round(months * GrowthTables.MonthDays));
        p.Gender = sex;
        w.Db.SaveChanges();
        return w;
    }

    private static async Task<World> Approved(World w, int from = 0, int until = 240)
    {
        await w.Growth.LoadCdcAsync(from, until);
        await w.Act("Doctor", "doctor2").Growth.DecideAsync(w.Db.GrowthReferences.OrderBy(r => r.Id).Last().Id, true, "Medical board");
        return w.Act("Doctor");
    }

    // The example the CDC publishes: a boy of 9 months with 9.7 kg.
    [Fact]
    public void TheExampleOfTheCdc_GivesItsPublishedResult()
    {
        var p = new LmsPoint(9, -0.1600954, 9.476500305, 0.11218624);
        Assert.Equal(0.207, p.Z(9.7), 3);
        Assert.Equal(58, GrowthTables.Percentile(p.Z(9.7)), 0);
        Assert.Equal(7.90, p.Value(-1.645), 2);
    }

    // The percentile columns of the CDC files, counted independently by the CDC, must come out of L, M and S.
    [Theory]
    [InlineData("wtageinf", "Weight", 24)]
    [InlineData("wtage", "Weight", 999)]
    [InlineData("lenageinf", "Length", 999)]
    [InlineData("statage", "Height", 999)]
    [InlineData("hcageinf", "Head", 999)]
    [InlineData("bmiagerev", "BMI", 999)]
    public void EveryRowOfTheFiles_GivesThePublishedPercentiles(string file, string measure, double before)
    {
        using var reader = new StreamReader(typeof(GrowthTables).Assembly.GetManifestResourceStream($"MedyxHMS.Resources.Growth.{file}.csv")!);
        var heads = reader.ReadLine()!.TrimStart('\uFEFF').Split(',').Select(h => h.Trim()).ToList();
        var checkedRows = 0;
        while (reader.ReadLine() is { } line)
        {
            var f = line.Split(',');
            if (!double.TryParse(f[1], System.Globalization.CultureInfo.InvariantCulture, out var age) || age >= before) continue;
            var p = Cdc.At(measure, f[0].Trim() == "1" ? 'M' : 'F', age);
            Assert.NotNull(p);
            foreach (var (percent, z) in GrowthTables.Lines)
                Assert.InRange(p!.Value(z) - double.Parse(f[heads.IndexOf("P" + percent)], System.Globalization.CultureInfo.InvariantCulture), -0.0005, 0.0005);
            checkedRows++;
        }
        Assert.True(checkedRows > 40, $"{file}: {checkedRows} rows");
    }

    [Fact]
    public void Tables_AreNotContinuedBeyondTheirEnds_AndInterpolateBetweenRows()
    {
        Assert.Null(Cdc.At(GrowthTables.Head, 'M', 36.1));
        Assert.Null(Cdc.At(GrowthTables.Bmi, 'F', 23.9));
        Assert.Null(Cdc.At(GrowthTables.Weight, 'M', -0.1));
        double low = Cdc.At(GrowthTables.Weight, 'M', 8.5)!.M, high = Cdc.At(GrowthTables.Weight, 'M', 9.5)!.M;
        Assert.Equal((low + high) / 2, Cdc.At(GrowthTables.Weight, 'M', 9)!.M, 6);
    }

    [Theory]
    [InlineData(-3)] [InlineData(-1.2)] [InlineData(0)] [InlineData(0.5)] [InlineData(2.9)]
    public void ValueAndDistance_AreOpposites(double z)
    {
        foreach (var p in new[] { new LmsPoint(1, -1.7, 16, 0.08), new LmsPoint(1, 0, 16, 0.08), new LmsPoint(1, 1.2, 50, 0.04) }) Assert.Equal(z, p.Z(p.Value(z)), 9);
    }

    // ── References ──
    [Fact]
    public async Task AReference_CountsOnlyAfterAnotherDoctorApprovedIt()
    {
        var w = NineAndAHalf();
        await w.Growth.AddAsync(new GrowthInput { PatientId = 1, MeasuredOn = DateTime.Today, WeightKg = 9.7m });
        await w.Growth.LoadCdcAsync(0, 240);
        Assert.Null((await w.Growth.PageAsync(1)).Rows.Single().Values.Single().Z);
        Assert.Contains("different doctor", (await Refused(() => w.Growth.DecideAsync(1, true, "Board"))).Message);
        await Refused(() => w.Act("Nurse").Growth.DecideAsync(1, true, "Board"));
        await Refused(() => w.Act("Doctor", "doctor2").Growth.DecideAsync(1, true, " "));
        await w.Growth.DecideAsync(1, true, "Medical board, 1 January");
        var value = (await w.Growth.PageAsync(1)).Rows.Single().Values.Single();
        Assert.Equal("58", value.Place);
        await w.Growth.EndAsync(1, "New edition");
        Assert.Null((await w.Growth.PageAsync(1)).Rows.Single().Values.Single().Z);
    }

    [Fact]
    public async Task TwoReferences_ForTheSameAge_AreRefused()
    {
        var w = await Approved(Child(9), 24, 240);
        await w.Growth.LoadCdcAsync(0, 36);
        Assert.Contains("same ages", (await Refused(() => w.Act("Doctor", "doctor2").Growth.DecideAsync(2, true, "Board"))).Message);
        await w.Growth.DecideAsync(2, false, "Wrong ages");
        await w.Growth.LoadCdcAsync(0, 24);
        await w.Act("Doctor").Growth.DecideAsync(3, true, "Board");
        Assert.Equal(2, await GrowthService.InUse(w.Db.GrowthReferences).CountAsync());
    }

    [Theory]
    [InlineData("Weight,M,0,0.1,3.5", "Line 1")]
    [InlineData("Measure,Sex,AgeMonths,L,M,S\nWeight,M,0,1,3.5,0.1\nWeight,M,1,1,x,0.1", "Line 3")]
    [InlineData("Weight,M,0,1,3.5,0.1\nWeight,M,1,1,4.5,0.1", "one sex")]
    [InlineData("Weight,M,0,1,3.5,0.1\nWeight,M,12,1,9,0.1\nWeight,F,0,1,3.5,0.1\nWeight,F,1,1,9,0.1", "gap")]
    [InlineData("Weight,M,0,1,3.5,0.1\nWeight,M,0,1,9,0.1", "twice")]
    [InlineData("Weight,M,0,1,3500,0.1", "cannot be right")]
    [InlineData("Shoe,M,0,1,3.5,0.1", "measure")]
    [InlineData("", "no values")]
    public void ATableWithFaults_IsRefusedWithTheReason(string text, string part) => Assert.Contains(part, Assert.ThrowsAny<ClinicalException>(() => GrowthTables.Read(text)).Message);

    [Fact]
    public async Task ATableOfTheHospital_IsUsedLikeTheOther()
    {
        var w = Child(1);
        await w.Growth.ImportAsync("Own", "Synthetic", "Test only", 0, 3, "Measure;Sex;AgeMonths;L;M;S\r\nWeight;M;0;1;4;0.1\r\nWeight;M;3;1;4;0.1\r\nWeight;F;0;1;4;0.1\r\nWeight;F;3;1;4;0.1\r\n");
        await w.Act("Doctor", "doctor2").Growth.DecideAsync(1, true, "Board");
        await w.Growth.AddAsync(new GrowthInput { PatientId = 1, MeasuredOn = DateTime.Today, WeightKg = 4.4m });
        Assert.Equal(1, (await w.Growth.PageAsync(1)).Rows.Single().Values.Single().Z!.Value, 6);
    }

    // ── Measurements ──
    [Fact]
    public async Task ImpossibleValues_AreRefused()
    {
        var w = Child(9);
        GrowthInput Input(decimal? kg = null, decimal? cm = null, decimal? head = null, int days = 0) => new() { PatientId = 1, MeasuredOn = DateTime.Today.AddDays(days), WeightKg = kg, LengthCm = cm, Position = "Lying", HeadCm = head };
        await Refused(() => w.Growth.AddAsync(Input()));
        await Refused(() => w.Growth.AddAsync(Input(9700)));
        await Refused(() => w.Growth.AddAsync(Input(cm: 7)));
        await Refused(() => w.Growth.AddAsync(Input(head: 100)));
        await Refused(() => w.Growth.AddAsync(Input(9, days: 1)));
        await Refused(() => w.Growth.AddAsync(Input(9, days: -400)));
        await Refused(() => w.Act("Receptionist").Growth.AddAsync(Input(9)));
        Assert.Empty(w.Db.GrowthMeasurements);
    }

    [Fact]
    public async Task StruckOutValues_StayInTheTable_ButNotInTheChart()
    {
        var w = await Approved(Child(9));
        await w.Growth.AddAsync(new GrowthInput { PatientId = 1, MeasuredOn = DateTime.Today, WeightKg = 97m });
        Assert.True((await w.Growth.PageAsync(1)).Rows.Single().Values.Single().Unlikely);
        await Refused(() => w.Growth.StrikeOutAsync(1, ""));
        await w.Growth.StrikeOutAsync(1, "Point forgotten");
        var page = await w.Growth.PageAsync(1);
        Assert.True(page.Rows.Single().StruckOut);
        Assert.Empty(page.Charts);
        await Refused(() => w.Growth.StrikeOutAsync(1, "again"));
    }

    [Fact]
    public async Task AChildBornEarly_IsComparedWithTheCorrectedAge_UntilTheSetAge()
    {
        var w = await Approved(Child(9));
        await w.Growth.AddAsync(new GrowthInput { PatientId = 1, MeasuredOn = DateTime.Today, WeightKg = 9.7m });
        var before = (await w.Growth.PageAsync(1)).Rows.Single();
        await w.Growth.SetGestationAsync(1, 28, 0);
        var row = (await w.Growth.PageAsync(1)).Rows.Single();
        Assert.Equal(84 / GrowthTables.MonthDays, row.AgeMonths - row.UsedAge, 6);
        Assert.True(row.Values.Single().Z > before.Values.Single().Z);
        Assert.Equal(25, GrowthService.UsedAge(25, new GestationRecord { Weeks = 28 }, 24));
        Assert.Equal(5, GrowthService.UsedAge(5, new GestationRecord { Weeks = 37 }, 24));
        await Refused(() => w.Growth.SetGestationAsync(1, 12, 0));
    }

    [Fact]
    public async Task BeforeTheDueDay_NothingIsCompared()
    {
        var w = await Approved(Child(1));
        await w.Growth.SetGestationAsync(1, 28, 0);
        await w.Growth.AddAsync(new GrowthInput { PatientId = 1, MeasuredOn = DateTime.Today, WeightKg = 1.8m });
        Assert.Null((await w.Growth.PageAsync(1)).Rows.Single().Values.Single().Z);
    }

    [Fact]
    public async Task WithoutARecordedSex_ThereAreValuesButNoPercentiles()
    {
        var w = await Approved(Child(9, "Other"));
        await w.Growth.AddAsync(new GrowthInput { PatientId = 1, MeasuredOn = DateTime.Today, WeightKg = 9.7m });
        var page = await w.Growth.PageAsync(1);
        Assert.Null(page.Sex);
        Assert.Null(page.Rows.Single().Values.Single().Z);
        w.Db.PatientNationalDetails.Add(new PatientNationalDetail { PatientId = 1, SexAtBirth = "female" });
        await w.Db.SaveChangesAsync();
        Assert.Equal('F', (await w.Growth.PageAsync(1)).Sex);
    }

    [Fact]
    public async Task LyingAndStanding_UseTheirOwnTables_AndBmiNeedsAStandingHeight()
    {
        var w = await Approved(Child(30));
        await w.Growth.AddAsync(new GrowthInput { PatientId = 1, MeasuredOn = DateTime.Today, WeightKg = 13.5m, LengthCm = 92, Position = "Lying" });
        await w.Growth.AddAsync(new GrowthInput { PatientId = 1, MeasuredOn = DateTime.Today, WeightKg = 13.5m, LengthCm = 92, Position = "Standing" });
        var rows = (await w.Growth.PageAsync(1)).Rows;
        Assert.Equal(2, rows[1].Values.Count);
        Assert.NotNull(rows[1].Of(GrowthTables.Length)!.Z);
        Assert.Equal(15.95, rows[0].Of(GrowthTables.Bmi)!.Value, 2);
        Assert.NotEqual(rows[0].Of(GrowthTables.Height)!.Z, rows[1].Of(GrowthTables.Length)!.Z);
    }

    [Fact]
    public async Task VitalSigns_AreInTheSameTable()
    {
        var w = await Approved(NineAndAHalf());
        w.Db.VitalSigns.Add(new VitalSign { PatientId = 1, WeightKg = 9.7m, RecordedAt = DateTime.Now, RecordedBy = "Nurse" });
        w.Db.VitalSigns.Add(new VitalSign { PatientId = 1, WeightKg = 90m, RecordedAt = DateTime.Now, IsStruckOut = true });
        w.Db.VitalSigns.Add(new VitalSign { PatientId = 1, Pulse = 90, RecordedAt = DateTime.Now });
        await w.Db.SaveChangesAsync();
        var row = Assert.Single((await w.Growth.PageAsync(1)).Rows);
        Assert.Equal(("Vital signs", "58"), (row.From, row.Values.Single().Place));
    }

    [Fact]
    public void ABodyMassIndexAboveThe97th_GetsNoExactNumber()
    {
        Assert.Equal("above 97th", new GrowthValue(GrowthTables.Bmi, 40, 2.5).Place);
        Assert.Equal("99.4", new GrowthValue(GrowthTables.Weight, 40, 2.5).Place);
        Assert.Equal("", new GrowthValue(GrowthTables.Weight, 40, null).Place);
    }
}
