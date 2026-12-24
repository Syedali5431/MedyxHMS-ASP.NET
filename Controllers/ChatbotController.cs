using System.Globalization;
using System.Security.Claims;
using MedyxHMS.Services.Assistant;
using MedyxHMS.Services.Interfaces;
using MedyxHMS.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

// Purpose: The help assistant for staff, patients and visitors. The window on every page (_Assistant.cshtml) and the
// full page use the same JSON actions. Signed-in people agree to the terms first.
namespace MedyxHMS.Controllers
{
    public class ChatbotController : Controller
    {
        private readonly IChatbotService _chatbot;
        private readonly IChatbotConsentService _consent;
        private readonly IAssistantModel _model;

        public ChatbotController(IChatbotService chatbot, IChatbotConsentService consent, IAssistantModel model)
        {
            _chatbot = chatbot;
            _consent = consent;
            _model = model;
        }

        private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
        private bool IsSignedIn => User.Identity?.IsAuthenticated == true;

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index(string? sessionId = null) =>
            await _chatbot.IsChatbotEnabledForUserAsync(User) ? View(new ChatbotPageViewModel { SessionId = sessionId }) : Forbid();

        /// <summary>What the window needs when it is opened: terms if they were not accepted yet, languages and first questions.</summary>
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> State(string? path = null)
        {
            if (!await _chatbot.IsChatbotEnabledForUserAsync(User)) return StatusCode(403, new { error = "The assistant is turned off for your role." });
            var settings = await _chatbot.GetAdminSettingsAsync();
            var consentNeeded = IsSignedIn && !await _consent.HasActiveConsentAsync(UserId);
            var codes = settings.EnableMultilingual ? settings.SupportedLanguagesCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) : new[] { "en" };
            return Json(new
            {
                signedIn = IsSignedIn,
                consentNeeded,
                terms = consentNeeded ? await _consent.GetConsentTermsAsync(_consent.CurrentVersion) : null,
                external = !_model.IsLocal,
                canEscalate = settings.EnableEscalation,
                defaultLanguage = settings.EnableMultilingual ? (MedyxHMS.Services.Localization.InterfaceTexts.Current.Code is var reader && reader != "en" ? reader : settings.DefaultLanguage) : "en",
                languages = codes.Distinct().Select(c => new { code = c, name = LanguageName(c) }),
                suggestions = consentNeeded ? Array.Empty<string>() : await _chatbot.SuggestAsync(User, path)
            });
        }

        private static string LanguageName(string code)
        {
            try { return CultureInfo.GetCultureInfo(code).NativeName; }
            catch (CultureNotFoundException) { return code; }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AllowAnonymous]
        public async Task<IActionResult> AskJson([FromForm] ChatbotAskRequestViewModel vm)
        {
            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(vm.Prompt)) return BadRequest(new { error = "Please enter a question of at most 1000 characters." });
            if (!await _chatbot.IsChatbotEnabledForUserAsync(User)) return StatusCode(403, new { error = "The assistant is turned off for your role." });
            if (IsSignedIn && !await _consent.HasActiveConsentAsync(UserId)) return StatusCode(403, new { error = "Please agree to the terms first.", requiresConsent = true });

            var page = new PageContext
            {
                Path = vm.PagePath ?? "", Target = Short(vm.PageTarget, 80),
                Problems = vm.PageProblems.Take(12).Select(p => Short(p, 200)).Where(p => p.Length > 0).ToList()
            };
            var response = await _chatbot.AskAsync(User, vm.Prompt.Trim(), vm.SessionId, vm.LanguageCode, page);
            return Json(new
            {
                sessionId = response.SessionId,
                messageId = response.MessageId,
                answer = response.Answer,
                kind = response.Reason,
                isBlocked = response.IsBlocked,
                escalationSuggested = response.EscalationSuggested,
                detectedCategory = response.DetectedCategory,
                confidenceScore = response.ConfidenceScore,
                answeredBy = response.ProviderModel,
                suggestions = response.Suggestions,
                sources = response.Sources.Select(s => new { sourceType = s.SourceType, sourceName = s.SourceName, sourcePath = s.SourcePath })
            });
        }

        private static string Short(string? text, int max) => string.IsNullOrWhiteSpace(text) ? "" : text.Length <= max ? text.Trim() : text[..max].Trim();

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> History(string sessionId)
        {
            var messages = await _chatbot.GetSessionMessagesAsync(sessionId, User, 40);
            return Json(new { messages = messages.Select(m => new { user = m.SenderType == "User", content = m.Content }) });
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Sessions()
        {
            var sessions = await _chatbot.GetRecentSessionsAsync(User, 12);
            return Json(new
            {
                sessions = sessions.Select(s => new
                {
                    id = s.Id,
                    started = s.StartedAtUtc.ToLocalTime().ToString("dd MMM HH:mm", CultureInfo.InvariantCulture),
                    title = Short(s.Messages.FirstOrDefault()?.Content, 60)
                })
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> AcceptConsent([FromForm] ChatbotConsentAcceptViewModel vm)
        {
            if (!vm.ConsentedToAiProcessing || !vm.ConsentedToDataRetention || (!_model.IsLocal && !vm.ConsentedToThirdPartyProcessing))
                return BadRequest(new { error = "Please agree to all points to use the assistant." });
            await _consent.AcceptConsentAsync(UserId, true, true, vm.ConsentedToThirdPartyProcessing, _consent.CurrentVersion, HttpContext.Connection.RemoteIpAddress?.ToString(), Short(Request.Headers.UserAgent, 500));
            return Json(new { success = true });
        }

        /// <summary>Deletes the person's own conversations and withdraws the consent.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> Forget()
        {
            var deleted = await _chatbot.DeleteOwnSessionsAsync(User);
            await _consent.RevokeConsentAsync(UserId, "Deleted by the person in the assistant");
            return Json(new { success = true, deleted });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> SubmitFeedback([FromForm] ChatbotFeedbackRequestViewModel vm)
        {
            if (!ModelState.IsValid) return BadRequest(new { error = "This rating could not be saved." });
            return await _chatbot.SubmitFeedbackAsync(User, vm.SessionId, vm.MessageId, vm.FeedbackType, vm.Comment) ? Json(new { success = true }) : StatusCode(403, new { error = "This rating could not be saved." });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> Escalate([FromForm] ChatbotEscalationRequestViewModel vm)
        {
            if (!ModelState.IsValid) return BadRequest(new { error = "Please describe what you need in at most 1000 characters." });
            var escalation = await _chatbot.EscalateAsync(User, vm.SessionId, vm.MessageId, vm.Reason, vm.EscalationType);
            return escalation == null
                ? StatusCode(403, new { error = "The request could not be sent." })
                : Json(new { success = true, escalationId = escalation.Id, status = escalation.Status, targetContact = escalation.TargetContact });
        }
    }
}
