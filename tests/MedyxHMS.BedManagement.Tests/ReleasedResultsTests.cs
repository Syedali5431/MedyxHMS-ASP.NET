using MedyxHMS.Models;
using MedyxHMS.Services.Privacy;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Which results a patient may see (portal, copy of the data and mobile app).</summary>
public class ReleasedResultsTests
{
    [Theory]
    [InlineData("Completed", true, false, true)]
    [InlineData("Completed", false, false, false)]
    [InlineData("Completed", false, true, true)]
    [InlineData("In Progress", false, true, false)]
    [InlineData("In Progress", true, false, false)]
    [InlineData("Ordered", false, true, false)]
    [InlineData("Cancelled", true, true, false)]
    public void A_laboratory_result_is_released_by_the_signature(string status, bool signed, bool unsignedToo, bool released) =>
        Assert.Equal(released, ReleasedResults.IsReleased(new LabResult { Status = status, SignedOffAt = signed ? DateTime.Now : null }, unsignedToo));

    [Theory]
    [InlineData("Completed", true, true, true)]
    [InlineData("Completed", true, false, false)]
    [InlineData("Completed", false, false, true)]
    [InlineData("In Progress", true, true, false)]
    public void An_imaging_report_is_released_by_the_radiologist(string status, bool study, bool authorised, bool released) =>
        Assert.Equal(released, ReleasedResults.IsReleased(new RadiologyResult { Status = status }, study, authorised));
}
