using MedyxHMS.Data;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

// Purpose: One rule for all pages that book: is this doctor free at this time?
namespace MedyxHMS.Services.Clinical
{
    public static class AppointmentSlots
    {
        /// <summary>Why the time cannot be booked, or null when it is free. Checked in all hospitals of the group: a doctor cannot
        /// be at two places. A time offered to a patient of the waiting list is kept until the answer is due.</summary>
        public static async Task<string?> WhyTakenAsync(ApplicationDbContext db, int doctorId, DateTime date, TimeSpan time, int? exceptAppointment = null, int? exceptOffer = null)
        {
            DateTime day = date.Date, nextDay = day.AddDays(1), at = day + time, now = DateTime.Now;
            if (await db.Appointments.IgnoreQueryFilters().AnyAsync(a => a.DoctorId == doctorId && a.AppointmentDate >= day && a.AppointmentDate < nextDay && a.AppointmentTime == time
                && a.Status != "Cancelled" && (exceptAppointment == null || a.Id != exceptAppointment)))
                return "This doctor already has an appointment at the selected time.";
            if (await db.WaitingListOffers.IgnoreQueryFilters().AnyAsync(o => o.DoctorId == doctorId && o.StartsAt == at && o.Status == WaitingListOffer.Open && o.AnswerBy > now && (exceptOffer == null || o.Id != exceptOffer)))
                return "This time is offered to a patient of the waiting list at the moment.";
            return null;
        }
    }
}
