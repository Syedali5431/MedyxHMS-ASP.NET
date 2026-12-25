using MedyxHMS.DTOs;
using MedyxHMS.Services.Security;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>An unattended page does not keep a sign-in alive, and an administrator can set a password without knowing the old one.</summary>
public class SignInRuleTests
{
    [Theory]
    [InlineData("/Notifications/UnreadCount", null, true)]
    [InlineData("/notifications/unreadcount", null, true)]
    [InlineData("/Notifications/UnreadCount", "1", false)]
    [InlineData("/Patient", null, false)]
    public void OnlyTheQuestionForNewNoticesIsAutomatic(string path, string? active, bool automatic)
    {
        var request = new DefaultHttpContext().Request;
        request.Path = path;
        if (active != null) request.Headers["X-User-Active"] = active;
        Assert.Equal(automatic, SessionRevocation.IsAutomatic(request));
    }

    [Fact]
    public void ThePasswordFormOfAnAdministratorNeedsNoCurrentPassword()
    {
        var form = new StaffPasswordChangeDto { StaffId = "1", NewPassword = "Synthetic-1234", ConfirmPassword = "Synthetic-1234" };
        Assert.True(Validator.TryValidateObject(form, new ValidationContext(form), new List<ValidationResult>(), true));
        form.ConfirmPassword = "Synthetic-9999";
        Assert.False(Validator.TryValidateObject(form, new ValidationContext(form), new List<ValidationResult>(), true));
    }
}

public class ExcelTextTests
{
    [Theory]
    [InlineData("'t Hooft")]
    [InlineData("O'Brien")]
    [InlineData("=1+1")]
    public void ANameIsTheSameInTheExcelFile(string name)
    {
        using var book = new ClosedXML.Excel.XLWorkbook();
        var cell = book.AddWorksheet("Synthetic").Cell(1, 1);
        cell.Value = MedyxHMS.Extensions.ExcelText.KeepApostrophe(name);
        using var file = new MemoryStream();
        book.SaveAs(file);
        using var read = new ClosedXML.Excel.XLWorkbook(file);
        Assert.Equal(name, read.Worksheet(1).Cell(1, 1).GetText());
        Assert.False(read.Worksheet(1).Cell(1, 1).HasFormula);
    }
}

public class PdfFileTests
{
    [Theory]
    [InlineData(6018, 10, 1)]
    [InlineData(10, 6018, 1)]
    [InlineData(10, 10, 40)]
    public void NoTextIsTooLongForAPdfFile(int title, int value, int columns)
    {
        var words = new Func<int, string>(n => string.Concat(Enumerable.Repeat("Synthetic ", n / 10 + 1))[..n]);
        var file = new MedyxHMS.Services.Implementations.ExportService().BuildPdfTable(new string('x', title),
            Enumerable.Range(0, columns).Select(_ => words(title)).ToList(),
            new List<IReadOnlyList<string>> { Enumerable.Range(0, columns).Select(_ => words(value)).ToList() });
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(file, 0, 4));
    }
}
