using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Integration;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

public class ClaimExchangeTests
{
    private static readonly ClaimProfile Comma = new() { Separator = "," };

    [Fact]
    public void CsvIsQuotedAndReadBack()
    {
        var text = new CsvClaims().Write("B1", new[] { "No", "Name" }, new[] { new[] { "1", "Ann \"A\", B\nC" }, new[] { "2", "" } }, Comma);
        var rows = ClaimExchangeService.ReadCsv(text, ',');
        Assert.Equal(new[] { "1", "Ann \"A\", B\nC" }, rows[1]);
        Assert.Equal(new[] { "2", "" }, rows[2]);
    }

    [Theory]
    [InlineData("=1+1", "'=1+1")]
    [InlineData("@SUM(A1)", "'@SUM(A1)")]
    [InlineData("-12.50", "-12.50")]
    public void NoFormulaReachesASpreadsheet(string value, string written) => Assert.Contains(written + "\r\n", new CsvClaims().Write("B1", new[] { "A" }, new[] { new[] { value } }, Comma));

    [Fact]
    public void XmlIsEncoded()
    {
        var text = new XmlClaims().Write("B1", new[] { "Claim No" }, new[] { new[] { "<x>&" } }, Comma);
        Assert.Equal("<x>&", System.Xml.Linq.XDocument.Parse(text).Root!.Element("Claim")!.Elements().Single().Value);
    }

    [Fact]
    public void ACutFileIsRefused() => Assert.Throws<ClinicalException>(() => ClaimExchangeService.ReadCsv("a,b\n1,\"open", ','));

    [Theory]
    [InlineData("No = Unknown")]
    [InlineData("ClaimNumber")]
    [InlineData("No = ClaimNumber\nno = ClaimDate")]
    public void AWrongLayoutIsRefused(string layout) => Assert.Throws<ClinicalException>(() => ClaimExchangeService.Pairs(layout, "Columns", ClaimExchangeService.Fields, true));

    [Fact]
    public void TheLayoutKeepsTheRequiredMark() => Assert.Equal(("Claim No", "ClaimNumber*"), ClaimExchangeService.Pairs("Claim No = claimnumber*", "Columns", ClaimExchangeService.Fields, true).Single());
}
