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

    /// <summary>V90: the claims of an insurer could be sent along with the insurer, and claims of another hospital were changed.</summary>
    [Fact]
    public void NoRecordBringsAListOfOtherRecords()
    {
        var records = typeof(MedyxHMS.Data.ApplicationDbContext).GetProperties().Where(p => p.PropertyType.IsGenericType).Select(p => p.PropertyType.GetGenericArguments()[0]).ToHashSet();
        var lists = records.SelectMany(r => r.GetProperties().Where(p => p.PropertyType.IsGenericType && records.Contains(p.PropertyType.GetGenericArguments()[0])).Select(p => (Record: r, Property: p))).ToList();
        Assert.True(lists.Count > 30);
        Assert.All(lists, l => Assert.False(PostedRecordRules.IsBindable(l.Record, l.Property.Name, l.Property.PropertyType), l.Record.Name + "." + l.Property.Name));
        Assert.False(PostedRecordRules.IsBindable(typeof(TpaProvider), "Claims", typeof(ICollection<TpaClaim>)));
        Assert.True(PostedRecordRules.IsBindable(typeof(BillViewModel), "LineItems", typeof(List<MedyxHMS.DTOs.BillItemCreateDto>)));
    }

    [Fact]
    public void LinkedRecordsAreNotPostedButFieldsAre()
    {
        Assert.False(PostedRecordRules.IsBindable(typeof(LabResult), "Patient", typeof(Patient)));
        Assert.True(PostedRecordRules.IsBindable(typeof(LabResult), "PatientId", typeof(int)));
        Assert.True(PostedRecordRules.IsBindable(typeof(LabResult), "ResultValue", typeof(string)));
        Assert.True(PostedRecordRules.IsBindable(typeof(BillViewModel), "HospitalId", typeof(int?)));
    }
}
