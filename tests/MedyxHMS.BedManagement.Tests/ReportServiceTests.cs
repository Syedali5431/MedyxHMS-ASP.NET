using MedyxHMS.Data;
using MedyxHMS.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

public class ReportServiceTests
{
    /// <summary>Earlier versions answered with invented payments and visits when a period was empty.</summary>
    [Fact]
    public async Task An_empty_period_has_no_figures()
    {
        await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var cache = new CacheService(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())), NullLogger<CacheService>.Instance);
        var reports = new ReportService(db, cache, NullLogger<ReportService>.Instance, new HospitalContext());
        var (from, to) = (new DateTime(2026, 1, 1), new DateTime(2026, 1, 31));

        var day = await reports.GenerateDailyTransactionReportAsync(from);
        Assert.Equal((0m, 0m, 0), (day.TotalTransactions, day.TotalRefunds, day.TransactionCount));
        Assert.Empty(day.TransactionData);
        Assert.Empty((await reports.GenerateAllTransactionReportAsync(from, to)).TransactionData);
        Assert.Equal(0, (await reports.GenerateAppointmentReportAsync(from, to)).TotalAppointments);
        Assert.Equal(0, (await reports.GenerateOPDReportAsync(from, to)).TotalVisits);
        var stays = await reports.GenerateIPDReportAsync(from, to);
        Assert.Equal((0, 0d), (stays.TotalAdmissions, stays.AverageLengthOfStay));
    }
}
