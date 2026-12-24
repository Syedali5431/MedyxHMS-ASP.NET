using System.Security.Claims;
using MedyxHMS.Services.Mobile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedyxHMS.Controllers
{
    /// <summary>Everybody can see on the website which phones are signed in with the own account, and sign out a lost one.</summary>
    [Authorize]
    public class MyDevicesController : Controller
    {
        private readonly MobileAccess _access;
        public MyDevicesController(MobileAccess access) => _access = access;
        private string Me => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewBag.Enabled = await _access.IsEnabledAsync();
            return View(await _access.DevicesAsync(Me));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int id)
        {
            if (await _access.SignOutDeviceAsync(id, Me, Me)) TempData["SuccessMessage"] = "The device was signed out.";
            else TempData["ErrorMessage"] = "The device was not found.";
            return RedirectToAction(nameof(Index));
        }
    }
}
