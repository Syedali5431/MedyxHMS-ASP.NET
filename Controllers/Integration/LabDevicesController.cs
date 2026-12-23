using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using MedyxHMS.Services.Integration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Purpose: Pages of the laboratory analysers: devices, codes, received messages and what needs attention.
namespace MedyxHMS.Controllers.Integration
{
    [Authorize(Roles = "SuperAdmin,Admin,LabTechnician,Pathologist")]
    public class LabDevicesController : ClinicalController
    {
        private readonly LabDeviceService _devices;
        public LabDevicesController(LabDeviceService devices) => _devices = devices;

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var since = DateTime.Now.AddDays(-1);
            ViewBag.Open = await Db.LabDeviceMessages.Where(m => m.Status == LabDeviceMessage.Failed || m.Status == LabDeviceMessage.Waiting).GroupBy(m => m.LabDeviceId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
            ViewBag.Today = await Db.LabDeviceMessages.Where(m => m.ReceivedAt >= since).GroupBy(m => m.LabDeviceId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
            return View(await Db.LabDevices.AsNoTracking().OrderByDescending(d => d.IsActive).ThenBy(d => d.Name).ToListAsync());
        }

        [HttpGet]
        public async Task<IActionResult> Device(int id)
        {
            var device = await Db.LabDevices.AsNoTracking().Include(d => d.Tests).ThenInclude(t => t.LabTest).FirstOrDefaultAsync(d => d.Id == id);
            if (device == null) return NotFound();
            ViewBag.Tests = await Db.LabTests.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.TestName).ToListAsync();
            return View(device);
        }

        [HttpPost, Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> Save([Bind("Id,Name,Manufacturer,SerialNumber,Format,Connection,SampleField,Address,Port,IsActive")] LabDevice device)
        {
            var id = await _devices.SaveDeviceAsync(device);
            TempData["SuccessMessage"] = "The analyser was saved.";
            return RedirectToAction(nameof(Device), new { id });
        }

        [HttpPost, Authorize(Roles = "SuperAdmin,Admin,Pathologist")]
        public Task<IActionResult> LinkTest(int deviceId, string? code, int testId, string? unit) => Do(() => _devices.LinkTestAsync(deviceId, code, testId, unit), "The code was linked.");

        [HttpPost, Authorize(Roles = "SuperAdmin,Admin,Pathologist")]
        public Task<IActionResult> UnlinkTest(int id) => Do(() => _devices.UnlinkTestAsync(id), "The link was removed.");

        [HttpGet]
        public async Task<IActionResult> Messages(int? deviceId, string show = "open")
        {
            var query = Db.LabDeviceMessages.AsNoTracking().Include(m => m.LabDevice).Include(m => m.Results).Where(m => deviceId == null || m.LabDeviceId == deviceId);
            if (show != "all") query = query.Where(m => m.Status == LabDeviceMessage.Failed || m.Status == LabDeviceMessage.Waiting);
            (ViewBag.Show, ViewBag.DeviceId) = (show == "all" ? "all" : "open", deviceId);
            ViewBag.Devices = await Db.LabDevices.AsNoTracking().OrderBy(d => d.Name).ToListAsync();
            return View(await query.OrderByDescending(m => m.ReceivedAt).Take(200).ToListAsync());
        }

        [HttpGet]
        public async Task<IActionResult> Message(int id)
        {
            var message = await Db.LabDeviceMessages.AsNoTracking().Include(m => m.LabDevice).Include(m => m.Results).FirstOrDefaultAsync(m => m.Id == id);
            return message == null ? NotFound() : View(message);
        }

        [HttpPost, RequestSizeLimit(400_000)]
        public async Task<IActionResult> Upload(int deviceId, IFormFile? file)
        {
            if (file == null || file.Length == 0) throw new ClinicalException("Choose a file of the analyser.");
            if (file.Length > AnalyserFormats.MaxLength) throw new ClinicalException("The file is larger than 256 KB.");
            if (!await Db.LabDevices.AnyAsync(d => d.Id == deviceId)) throw new ClinicalException("Choose an analyser.");
            using var content = new MemoryStream();
            await file.CopyToAsync(content);
            var stored = await _devices.ReceiveAsync(deviceId, LabDeviceListener.Decode(content.ToArray()), LabDevice.Upload);
            TempData[stored.Status == LabDeviceMessage.Processed ? "SuccessMessage" : "WarningMessage"] = stored.Repeated ? "This file was already received. Nothing was entered twice." : stored.Status == LabDeviceMessage.Processed ? "All results were entered. Check and complete them." : stored.Problem;
            return RedirectToAction(nameof(Message), new { id = stored.Id });
        }

        [HttpPost]
        public async Task<IActionResult> Retry(int id)
        {
            var message = await _devices.RetryAsync(id);
            TempData[message.Status == LabDeviceMessage.Processed ? "SuccessMessage" : "WarningMessage"] = message.Status == LabDeviceMessage.Processed ? "All results were entered. Check and complete them." : message.Problem;
            return Back();
        }

        [HttpPost]
        public Task<IActionResult> Dismiss(int id, string? reason) => Do(() => _devices.DismissAsync(id, reason), "The message was dismissed.");
    }
}
