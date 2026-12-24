using System.Security.Claims;

// Purpose: Who looks after the records of other staff (leave, attendance, salary). Everybody else sees the own ones only.
namespace MedyxHMS.Extensions
{
    public static class StaffRights
    {
        public static bool ManagesStaff(this ClaimsPrincipal user) => user.IsInRole("Admin") || user.IsInRole("SuperAdmin");
    }
}
