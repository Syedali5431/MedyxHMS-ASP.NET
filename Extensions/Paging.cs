using MedyxHMS.Data;
using MedyxHMS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: Long lists are cut into pages by the database, and forms offer the newest patients plus a search,
// so that a page stays as fast with 40,000 patients as with 40.
namespace MedyxHMS.Extensions
{
    /// <summary>One page of a list. Shown under the table by Views/Shared/_Pager.cshtml.</summary>
    public sealed record PageInfo(int Page, int Size, int Total)
    {
        public int Pages => Math.Max(1, (Total + Size - 1) / Size);

        /// <summary>First, last and the pages around the current one; 0 stands for a gap.</summary>
        public IEnumerable<int> Links()
        {
            var last = 0;
            for (var p = 1; p <= Pages; p++)
            {
                if (p != 1 && p != Pages && Math.Abs(p - Page) > 2) continue;
                if (last != 0 && p - last > 1) yield return 0;
                yield return last = p;
            }
        }
    }

    public static class Paging
    {
        public const int MaxSize = 200;

        public static async Task<(List<T> Rows, PageInfo Info)> PageAsync<T>(this IQueryable<T> query, int page, int size)
        {
            size = size < 1 ? 10 : Math.Min(size, MaxSize);
            var total = await query.CountAsync();
            var info = new PageInfo(1, size, total);
            info = info with { Page = Math.Clamp(page, 1, info.Pages) };
            return (await query.Skip((info.Page - 1) * size).Take(size).ToListAsync(), info);
        }
    }

    public static class PatientChoices
    {
        public const int Newest = 100;

        /// <summary>The patients a form offers: the newest ones, and always the one that is already chosen. Others are found with the search box above the list.</summary>
        public static async Task<List<Patient>> PatientChoicesAsync(this HttpContext http)
        {
            var db = http.RequestServices.GetRequiredService<ApplicationDbContext>();
            var list = await db.Patients.AsNoTracking().Where(p => p.IsActive).OrderByDescending(p => p.Id).Take(Newest).ToListAsync();
            var chosen = http.Request.Query.Concat(http.Request.HasFormContentType ? http.Request.Form : Enumerable.Empty<KeyValuePair<string, Microsoft.Extensions.Primitives.StringValues>>())
                .Where(f => f.Key.EndsWith("patientId", StringComparison.OrdinalIgnoreCase)).Select(f => int.TryParse(f.Value, out var id) ? id : 0).Where(id => id > 0 && list.All(p => p.Id != id)).Distinct().Take(5).ToList();
            if (chosen.Count > 0) list.AddRange(await db.Patients.AsNoTracking().Where(p => chosen.Contains(p.Id)).ToListAsync());
            return list.OrderBy(p => p.FirstName).ThenBy(p => p.LastName).ToList();
        }
    }
}

namespace MedyxHMS.Controllers
{
    /// <summary>Finds patients for the lists in forms. Only for staff; the hospital filter of the database applies.</summary>
    [Authorize]
    public class PatientLookupController : Controller
    {
        private readonly ApplicationDbContext _db;
        public PatientLookupController(ApplicationDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> Find(string? q)
        {
            if (!User.Claims.Any(c => c.Type == System.Security.Claims.ClaimTypes.Role && c.Value != "Patient")) return Forbid();
            var words = (q ?? string.Empty).Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(4).ToList();
            if (words.Sum(w => w.Length) < 2) return Json(Array.Empty<object>());
            var found = _db.Patients.AsNoTracking().Where(p => p.IsActive);
            foreach (var word in words) found = found.Where(p => p.FirstName.Contains(word) || p.LastName.Contains(word) || p.PatientId.Contains(word) || p.Phone.Contains(word));
            return Json(await found.OrderBy(p => p.FirstName).ThenBy(p => p.LastName).Take(30).Select(p => new { id = p.Id, text = p.FirstName + " " + p.LastName + " - " + p.PatientId }).ToListAsync());
        }
    }
}
