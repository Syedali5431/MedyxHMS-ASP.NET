using MedyxHMS.Services.Localization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedyxHMS.Controllers.Clinical
{
    /// <summary>Languages of the interface: offer, choice of each person, approval of the clinical words.</summary>
    [Authorize(Roles = "SuperAdmin,Admin,Doctor")]
    public class LanguagesController : ClinicalController
    {
        private readonly LanguageService _languages;
        public LanguagesController(LanguageService languages) => _languages = languages;

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewBag.Offer = await _languages.OfferAsync();
            return View(await _languages.ApprovalsAsync());
        }

        [HttpGet]
        public async Task<IActionResult> Words(string id)
        {
            var language = InterfaceTexts.Languages.Skip(1).FirstOrDefault(l => l.Code == id);
            if (language == null) return NotFound();
            ViewBag.Approval = (await _languages.ApprovalsAsync())[id];
            return View(language);
        }

        [HttpPost]
        public Task<IActionResult> Save(string[]? enabled, string standard) => Do(() => _languages.SaveOfferAsync(enabled, standard), "The languages were saved.");

        [HttpPost]
        public Task<IActionResult> Approve(string id, string fingerprint, bool speaks, string? note) => Do(() => _languages.ApproveAsync(id, fingerprint, speaks, note), "The clinical words are approved and now shown.", "/Languages");

        [HttpPost]
        public Task<IActionResult> Withdraw(string id) => Do(() => _languages.WithdrawAsync(id), "The approval was withdrawn. The clinical words are shown in English again.", "/Languages");
    }

    /// <summary>The language list at the top of every page. Also works before the sign-in.</summary>
    [AllowAnonymous]
    public class LanguageController : ClinicalController
    {
        private readonly LanguageService _languages;
        public LanguageController(LanguageService languages) => _languages = languages;

        [HttpPost]
        public async Task<IActionResult> Choose(string language, string? returnUrl)
        {
            var target = Url.IsLocalUrl(returnUrl) ? returnUrl! : "/";
            try { await _languages.ChooseAsync(HttpContext, language ?? ""); }
            catch (MedyxHMS.Services.Clinical.ClinicalException problem) { TempData["ErrorMessage"] = problem.Message; }
            return LocalRedirect(target);
        }
    }
}
