using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MedyxHMS.BedManagement.Tests;

/// <summary>Leave and attendance. All records are synthetic.</summary>
public class LeaveRulesTests
{
    private static async Task<ApplicationDbContext> DbAsync()
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Staff.Add(new Staff { Id = "s1", FirstName = "Synthetic", LastName = "Staff" });
        db.LeaveTypes.Add(new LeaveType { Id = 1, Name = "Annual", DefaultDaysPerYear = 20, IsActive = true });
        await db.SaveChangesAsync();
        return db;
    }

    private static readonly DateTime Monday = new(DateTime.Today.Year + 1, 3, 4);
    private static LeaveRequest Ask(int from, int to, string reason = "Holiday", string staff = "s1") => new() { StaffId = staff, LeaveTypeId = 1, StartDate = Monday.AddDays(from), EndDate = Monday.AddDays(to), Reason = reason };

    [Fact]
    public async Task The_same_days_cannot_be_asked_for_twice()
    {
        await using var db = await DbAsync();
        var leave = new LeaveService(db);
        Task Refused(LeaveRequest r) => Assert.ThrowsAsync<InvalidOperationException>(() => leave.CreateLeaveRequestAsync(r));
        var first = await leave.CreateLeaveRequestAsync(Ask(0, 4));
        Assert.Equal(5, first.TotalDays);
        await Refused(Ask(0, 4));
        await Refused(Ask(4, 6));
        await leave.CreateLeaveRequestAsync(Ask(5, 6));
        // A refused request makes its days free again.
        await leave.UpdateLeaveRequestStatusAsync(first.Id, "Rejected", "boss");
        await leave.CreateLeaveRequestAsync(Ask(1, 2));
    }

    [Fact]
    public async Task A_request_is_decided_once_and_days_are_taken_once()
    {
        await using var db = await DbAsync();
        var leave = new LeaveService(db);
        var request = await leave.CreateLeaveRequestAsync(Ask(0, 4));
        await leave.UpdateLeaveRequestStatusAsync(request.Id, "Approved", "boss");
        await leave.UpdateLeaveRequestStatusAsync(request.Id, "Approved", "boss");
        Assert.Equal(15, db.LeaveBalances.Single().RemainingDays);
        await Assert.ThrowsAsync<InvalidOperationException>(() => leave.UpdateLeaveRequestStatusAsync(request.Id, "Rejected", "boss"));
        var other = await leave.CreateLeaveRequestAsync(Ask(10, 11));
        await leave.UpdateLeaveRequestStatusAsync(other.Id, "Rejected", "boss");
        await Assert.ThrowsAsync<InvalidOperationException>(() => leave.UpdateLeaveRequestStatusAsync(other.Id, "Approved", "boss"));
        Assert.Equal(15, db.LeaveBalances.Single().RemainingDays);
    }

    [Fact]
    public async Task Impossible_requests_are_refused()
    {
        await using var db = await DbAsync();
        var leave = new LeaveService(db);
        var bad = new[] { Ask(4, 0), Ask(0, 30), Ask(0, 1, ""), Ask(0, 1, new string('x', 1001)), Ask(0, 1, staff: "nobody"), Ask(290, 310), Ask(0, 1500) };
        foreach (var r in bad) await Assert.ThrowsAsync<InvalidOperationException>(() => leave.CreateLeaveRequestAsync(r));
        Assert.Empty(db.LeaveRequests);
    }

    [Fact]
    public async Task Attendance_needs_a_known_status_and_times_in_order()
    {
        await using var db = await DbAsync();
        var attendance = new AttendanceService(db);
        StaffAttendance Day(string status = "Present", int from = 8, int to = 16, string staff = "s1") => new() { StaffId = staff, AttendanceDate = Monday, Status = status, CheckInTime = Monday.AddHours(from), CheckOutTime = Monday.AddHours(to), Notes = "" };
        foreach (var bad in new[] { Day("Anything"), Day(from: 16, to: 8), Day(staff: "nobody") }) await Assert.ThrowsAsync<InvalidOperationException>(() => attendance.MarkAttendanceAsync(bad));
        await attendance.MarkAttendanceAsync(Day());
        await attendance.MarkAttendanceAsync(Day("HalfDay", 8, 12));
        Assert.Equal("HalfDay", db.StaffAttendances.Single().Status);
    }
}
