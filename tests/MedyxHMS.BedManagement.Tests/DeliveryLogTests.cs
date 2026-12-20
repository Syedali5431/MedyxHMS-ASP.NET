using MedyxHMS.Data;
using MedyxHMS.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

public class DeliveryLogTests
{
    [Fact]
    public async Task APasswordLinkIsNotKeptInTheLog()
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await new NotificationDeliveryAuditService(db).LogAsync("Email", "SMTP", "a@test.local", "Reset", "Open https://x/Reset?token=SECRET%2B1&email=a%40test.local now", "Sent");
        Assert.Equal("Open https://x/Reset?token=[removed]&email=a%40test.local now", (await db.NotificationDeliveryLogs.SingleAsync()).MessageBody);
    }
}
