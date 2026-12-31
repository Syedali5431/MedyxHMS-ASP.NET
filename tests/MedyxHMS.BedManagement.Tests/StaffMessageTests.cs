using MedyxHMS.Data;
using MedyxHMS.Extensions;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;
using Xunit;

// Purpose: Messages between staff (V71 to V73) and dates at the edge of the calendar (V74). All people are synthetic.
namespace MedyxHMS.BedManagement.Tests;

public class StaffMessageTests
{
    private readonly ApplicationDbContext _db = new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private InternalMessage Add(string from, string to, bool all = false)
    {
        var m = new InternalMessage { SenderId = from, RecipientId = to, Subject = "Synthetic", Body = "Synthetic", IsBroadcast = all };
        _db.Add(m);
        _db.SaveChanges();
        return m;
    }

    [Fact]
    public async Task An_announcement_is_read_and_deleted_by_each_person_alone()
    {
        var m = Add("boss", "", all: true);
        Assert.Equal(0, await StaffMessages.Unread(_db, "boss").CountAsync());
        await StaffMessages.MarkReadAsync(_db, m, "ann");
        await StaffMessages.MarkReadAsync(_db, m, "ann");
        Assert.Equal(0, await StaffMessages.Unread(_db, "ann").CountAsync());
        Assert.Equal(1, await StaffMessages.Unread(_db, "bob").CountAsync());
        Assert.True(await StaffMessages.DeleteAsync(_db, m, "ann"));
        Assert.Empty(await StaffMessages.Inbox(_db, "ann").ToListAsync());
        Assert.Single(await StaffMessages.Inbox(_db, "bob").ToListAsync());
        Assert.Single(await _db.InternalMessageStates.ToListAsync());
    }

    [Fact]
    public async Task A_message_to_one_person_belongs_to_the_two_of_them()
    {
        var m = Add("ann", "bob");
        Assert.Empty(await StaffMessages.For(_db, "eve").ToListAsync());
        Assert.False(await StaffMessages.DeleteAsync(_db, m, "eve"));
        await StaffMessages.MarkReadAsync(_db, m, "ann");
        Assert.False(m.IsRead); // the sender opening it does not count
        await StaffMessages.MarkReadAsync(_db, m, "bob");
        Assert.True(m.IsRead);
        Assert.True(await StaffMessages.DeleteAsync(_db, m, "bob"));
        Assert.False(m.IsDeletedBySender);
    }

    [Theory]
    [InlineData("1799-12-31", true, false)]
    [InlineData("1800-01-01", false, true)]
    [InlineData("2199-12-31", false, true)]
    [InlineData("9999-12-31", true, false)]
    [InlineData("0001-01-01", true, true)]   // a form sends this back for a date nobody has entered
    [InlineData("0001-01-01", false, false)] // as a filter in an address it is a mistake
    public void Dates_at_the_edge_of_the_calendar_are_refused(string date, bool ofRecord, bool allowed) =>
        Assert.Equal(allowed, PlainInputBinderProvider.IsPlausible(DateTime.Parse(date, System.Globalization.CultureInfo.InvariantCulture), ofRecord));
}
