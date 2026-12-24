using MedyxHMS.Extensions;
using MedyxHMS.Models;
using MedyxHMS.ViewModels;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

public class PostedRecordRulesTests
{
    [Fact]
    public void NoHospitalRecordTakesItsHospitalFromAForm()
    {
        var records = typeof(MedyxHMS.Data.ApplicationDbContext).GetProperties().Where(p => p.PropertyType.IsGenericType).Select(p => p.PropertyType.GetGenericArguments()[0]).Where(t => typeof(IHospitalScoped).IsAssignableFrom(t)).ToList();
        Assert.True(records.Count > 20);
        Assert.All(records, t => Assert.False(PostedRecordRules.IsBindable(t, "HospitalId", typeof(int?)), t.Name));
    }

    [Theory]
    [InlineData("SignedOffAt")]
    [InlineData("SignedOffBy")]
    [InlineData("SignatureHash")]
    [InlineData("ReceivedAt")]
    public void ASignatureIsNeverPosted(string name) => Assert.False(PostedRecordRules.IsBindable(typeof(LabResult), name, typeof(string)));

    [Fact]
    public void LinkedRecordsAreNotPostedButFieldsAre()
    {
        Assert.False(PostedRecordRules.IsBindable(typeof(LabResult), "Patient", typeof(Patient)));
        Assert.True(PostedRecordRules.IsBindable(typeof(LabResult), "PatientId", typeof(int)));
        Assert.True(PostedRecordRules.IsBindable(typeof(LabResult), "ResultValue", typeof(string)));
        Assert.True(PostedRecordRules.IsBindable(typeof(BillViewModel), "HospitalId", typeof(int?)));
    }
}
