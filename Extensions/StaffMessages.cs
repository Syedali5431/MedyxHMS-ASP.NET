using MedyxHMS.Data;
using MedyxHMS.Models;
using Microsoft.EntityFrameworkCore;

namespace MedyxHMS.Extensions
{
    /// <summary>Who sees which message between staff: the website and the phone app ask here. An announcement goes to everybody,
    /// so reading and deleting it is noted for each person (InternalMessageState); a message to one person carries its own marks.</summary>
    public static class StaffMessages
    {
        /// <summary>Messages this person may read.</summary>
        public static IQueryable<InternalMessage> For(ApplicationDbContext db, string userId) =>
            db.InternalMessages.Where(m => m.SenderId == userId || m.RecipientId == userId || m.IsBroadcast);

        public static IQueryable<InternalMessage> Inbox(ApplicationDbContext db, string userId) =>
            db.InternalMessages.Where(m => (m.RecipientId == userId || m.IsBroadcast) && !m.IsDeletedByRecipient
                && !db.InternalMessageStates.Any(s => s.InternalMessageId == m.Id && s.UserId == userId && s.IsDeleted));

        public static IQueryable<InternalMessage> Unread(ApplicationDbContext db, string userId) =>
            Inbox(db, userId).Where(m => m.IsBroadcast ? m.SenderId != userId && !db.InternalMessageStates.Any(s => s.InternalMessageId == m.Id && s.UserId == userId && s.ReadAt != null) : !m.IsRead);

        /// <summary>The people a message can be sent to: active staff, not patients.</summary>
        public static IQueryable<ApplicationUser> Colleagues(ApplicationDbContext db) =>
            db.Users.AsNoTracking().Where(u => u.IsActive && db.UserRoles.Any(x => x.UserId == u.Id && db.Set<Microsoft.AspNetCore.Identity.IdentityRole>().Any(r => r.Id == x.RoleId && r.Name != "Patient")));

        public static async Task MarkReadAsync(ApplicationDbContext db, InternalMessage message, string userId)
        {
            if (message.IsBroadcast)
            {
                if (message.SenderId == userId) return;
                var state = await StateAsync(db, message.Id, userId);
                if (state.ReadAt != null) return;
                state.ReadAt = DateTime.Now;
            }
            else
            {
                if (message.RecipientId != userId || message.IsRead) return;
                message.IsRead = true;
                message.ReadAt = DateTime.Now;
            }
            await SaveStateAsync(db);
        }

        /// <summary>False when the message is not this person's to delete.</summary>
        public static async Task<bool> DeleteAsync(ApplicationDbContext db, InternalMessage message, string userId)
        {
            if (message.SenderId != userId && message.RecipientId != userId && !message.IsBroadcast) return false;
            if (message.SenderId == userId) message.IsDeletedBySender = true;
            if (message.IsBroadcast) (await StateAsync(db, message.Id, userId)).IsDeleted = true;
            else if (message.RecipientId == userId) message.IsDeletedByRecipient = true;
            await SaveStateAsync(db);
            return true;
        }

        private static async Task<InternalMessageState> StateAsync(ApplicationDbContext db, int messageId, string userId)
        {
            var state = await db.InternalMessageStates.FirstOrDefaultAsync(s => s.InternalMessageId == messageId && s.UserId == userId);
            if (state == null) db.InternalMessageStates.Add(state = new InternalMessageState { InternalMessageId = messageId, UserId = userId });
            return state;
        }

        // The same person on two devices at the same moment: the other one has already noted it.
        private static async Task SaveStateAsync(ApplicationDbContext db)
        {
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 }) { db.ChangeTracker.Clear(); }
        }
    }
}
