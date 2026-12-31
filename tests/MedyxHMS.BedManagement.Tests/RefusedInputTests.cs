using MedyxHMS.Extensions;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

public class RefusedInputTests
{
    [Theory]
    [InlineData(2628, "too long")]
    [InlineData(8152, "too long")]
    [InlineData(2627, "already an entry")]
    [InlineData(547, "does not exist")]
    [InlineData(8115, "too large")]
    [InlineData(242, "date")]
    public void A_refusal_of_the_database_is_explained(int number, string part) => Assert.Contains(part, RefusedInput.Reason(number, "INSERT"));

    [Theory]
    [InlineData(1205)] // deadlock
    [InlineData(-2)] // time-out
    [InlineData(208)] // no such table
    public void A_fault_of_the_system_is_not_blamed_on_the_input(int number) => Assert.Null(RefusedInput.Reason(number, ""));

    [Fact]
    public void The_cause_is_found_inside_and_other_errors_stay_errors()
    {
        Assert.Contains("too large", RefusedInput.Reason(new Exception("outside", new OverflowException())));
        Assert.Null(RefusedInput.Reason(new NullReferenceException()));
        Assert.DoesNotContain("inside detail", new Exception("inside detail").ForUser());
    }

    /// <summary>V85: a limit written in whole numbers stopped with an error instead of refusing a huge decimal value.</summary>
    [Fact]
    public void HugeObservations_AreRefusedWithoutAnError()
    {
        var v = new MedyxHMS.Models.VitalSign { Temperature = decimal.MaxValue, BloodGlucose = decimal.MaxValue, WeightKg = decimal.MaxValue, HeightCm = decimal.MinValue };
        var found = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        Assert.False(System.ComponentModel.DataAnnotations.Validator.TryValidateObject(v, new(v), found, true));
        Assert.Equal(4, found.Count);
    }
}
