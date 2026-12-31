using System.Security.Claims;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Assistant;
using MedyxHMS.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

// Purpose: One question to the assistant from start to end: switches and limits, safety, what the person may see,
// the answer (AssistantBrain, optionally worded by the local model), and the record of the conversation.
namespace MedyxHMS.Services.Implementations
{
    public class ChatbotService : IChatbotService
    {
        private readonly ApplicationDbContext _context;
        private readonly ISettingService _settingService;
        private readonly IChatbotModerationService _moderationService;
        private readonly IChatbotPiiRedactionService _piiRedactionService;
        private readonly AssistantBrain _brain;
        private readonly IAssistantModel _model;
        private readonly INavAccessService _nav;
        private readonly IModuleService _modules;
        private readonly IChatbotKnowledgeService _knowledgeService;
        private readonly IAuditService _auditService;
        private readonly ILogger<ChatbotService> _logger;

        public ChatbotService(
            ApplicationDbContext context,
            ISettingService settingService,
            IChatbotModerationService moderationService,
            IChatbotPiiRedactionService piiRedactionService,
            AssistantBrain brain,
            IAssistantModel model,
            INavAccessService nav,
            IModuleService modules,
            IChatbotKnowledgeService knowledgeService,
            IAuditService auditService,
            ILogger<ChatbotService> logger)
        {
            _context = context;
            _settingService = settingService;
            _moderationService = moderationService;
            _piiRedactionService = piiRedactionService;
            _brain = brain;
            _model = model;
            _nav = nav;
            _modules = modules;
            _knowledgeService = knowledgeService;
            _auditService = auditService;
            _logger = logger;
        }

        public async Task<ChatbotAskResponse> AskAsync(ClaimsPrincipal user, string message, string? sessionId = null, string? languageCode = null, PageContext? page = null)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!await IsChatbotEnabledForUserAsync(user))
            {
                await LogUsageAuditAsync(userId, "CHATBOT_DISABLED_REQUEST", sessionId ?? string.Empty, $"MessageLength={message?.Length ?? 0}");
                return new ChatbotAskResponse
                {
                    SessionId = sessionId ?? string.Empty,
                    Answer = "The chatbot is currently disabled for your role. Please contact support.",
                    IsBlocked = true,
                    Reason = "ChatbotDisabled",
                    ProviderModel = "ConfigurationGuard"
                };
            }

            var moderation = _moderationService.Evaluate(message);
            var role = ResolveRole(user);
            var session = await GetOrCreateSessionAsync(sessionId, userId, role);
            session.PreferredLanguage = await GetBoolSettingAsync("ChatbotEnableMultilingual", false) ? NormalizeLanguage(languageCode) : "en";
            // Numbers, emails and phone numbers are taken out before the question is stored or given to the model.
            if (await GetBoolSettingAsync("ChatbotEnablePiiRedaction", true)) message = _piiRedactionService.RedactEventDetails(message, "Question", "Standard");
            await _context.SaveChangesAsync();

            var (isRateLimited, usageCount, usageLimit) = await CheckHourlyUsageLimitAsync(userId);
            if (isRateLimited)
            {
                const string rateLimitMessage = "You have reached the hourly chatbot usage limit. Please try again after one hour or contact support for urgent assistance.";
                await AddMessageAsync(session.Id, "Assistant", rateLimitMessage, "RateLimited", 0, "Safety");
                await AddEventAsync(session.Id, null, "RateLimitExceeded", "Warning", $"UserId={userId}; HourlyCount={usageCount}; Limit={usageLimit}");
                await LogUsageAuditAsync(userId, "CHATBOT_RATE_LIMITED", session.Id, $"HourlyCount={usageCount}; Limit={usageLimit}");

                return new ChatbotAskResponse
                {
                    SessionId = session.Id,
                    Answer = rateLimitMessage,
                    IsBlocked = true,
                    EscalationSuggested = false,
                    ConfidenceScore = 0.10m,
                    Reason = "RateLimitExceeded",
                    ProviderModel = "RateLimiter",
                    DetectedCategory = "Safety",
                    DetectedLanguage = session.PreferredLanguage
                };
            }

            // The safety rules are written for English, so they also check the translation.
            var search = message;
            if (session.PreferredLanguage != "en" && !moderation.IsBlocked && await ToEnglishAsync(message) is { Length: > 0 } translated)
            {
                search = translated;
                moderation = _moderationService.Evaluate(translated);
            }

            var question = await AddMessageAsync(session.Id, "User", message, moderation.IsBlocked ? "Blocked" : "Allowed", 0, "General");

            if (moderation.IsBlocked)
            {
                await AddMessageAsync(session.Id, "Assistant", moderation.SafeResponse, "SafeFallback", 0, "Safety");
                await AddEventAsync(session.Id, null, "ModerationBlocked", "Warning", moderation.Reason);
                await LogUsageAuditAsync(userId, "CHATBOT_PROMPT_BLOCKED", session.Id, moderation.Reason);
                return new ChatbotAskResponse
                {
                    SessionId = session.Id,
                    Answer = moderation.SafeResponse,
                    IsBlocked = true,
                    EscalationSuggested = moderation.NeedsEmergencyEscalation,
                    ConfidenceScore = 0.10m,
                    Reason = moderation.Reason,
                    ProviderModel = "SafetyGuardrails",
                    DetectedCategory = "Safety",
                    DetectedLanguage = session.PreferredLanguage
                };
            }

            var person = Person(user, role);
            var previous = await _context.ChatMessages.AsNoTracking()
                .Where(m => m.SessionId == session.Id && m.SenderType == "User" && m.ModerationStatus == "Allowed")
                .OrderByDescending(m => m.Id).Skip(1).Select(m => m.Content).FirstOrDefaultAsync();
            var plan = await _brain.PlanAsync(search, previous, person, page, (double)await GetDecimalSettingAsync("ChatbotUnresolvedThreshold", 0.45m));

            var answeredBy = "Help text";
            if (plan.Choices.Count > 0)
            {
                var reply = await _model.CompleteAsync(new[] { new ChatTurn("system", AssistantBrain.ChoicePrompt(plan)), new ChatTurn("user", "Question: " + search) }, await ChosenModelAsync(), 0, 40, seconds: 20);
                if (AssistantBrain.Chosen(plan, reply) != null) answeredBy = "Help text, found by " + _model.Name;
                plan = AssistantBrain.Decide(plan, reply);
            }
            var answer = plan.Answer;
            if (plan.Kind == "Unknown" && await _knowledgeService.FindPublicAsync(search) is { } news)
            {
                answer = news.Answer;
                plan = new AssistantPlan { Kind = "Website", Confidence = 0.6m, Answer = news.Answer, Sections = { new HelpSection(news.Title, "", news.Url, "") } };
            }
            else if (session.PreferredLanguage != "en")
            {
                var inLanguage = await _model.CompleteAsync(new[] { new ChatTurn("system", AssistantBrain.TranslationPrompt(session.PreferredLanguage)), new ChatTurn("user", AssistantBrain.HideNames(plan.Answer)) }, await ChosenModelAsync(), 0, 700);
                if (AssistantBrain.FinishTranslation(inLanguage, plan.Answer) is { } finished) { answer = finished; answeredBy = _model.Name; }
                else answer = "(Only available in English.)\n\n" + plan.Answer;
            }
            else if (plan.UseModel)
            {
                var worded = await AskModelAsync(plan, person, AssistantBrain.LooksLikeFollowUp(message) && previous != null ? $"(My question before: {previous})\n{message}" : message);
                if (worded != null) { answer = worded; answeredBy = _model.Name; }
            }
            if (person.IsPatient && await _knowledgeService.OwnSummaryAsync(userId, search) is { } own)
            {
                answer = plan.Unanswered ? own : own + "\n\n" + answer;
                if (plan.Unanswered) plan = new AssistantPlan { Kind = "OwnData", Confidence = 1, Answer = own };
            }

            var confidence = plan.Confidence;
            var check = _moderationService.EvaluateOutput(answer, 1, Math.Max(confidence, 0.40m));
            if (check.IsBlocked)
            {
                await AddEventAsync(session.Id, null, "OutputModerationBlocked", "Warning", check.Reason);
                // The checked help text is safe: it takes the place of what the model wrote.
                answer = answeredBy.StartsWith("Help text") ? check.SafeResponse : plan.Answer;
                answeredBy = "Help text";
            }

            var category = plan.Sections.Select(s => s.Module).FirstOrDefault(m => m.Length > 0) ?? plan.Kind;
            if (category.Length > 30) category = category[..30].TrimEnd(); // the column is short
            question.Category = category;
            var stored = await AddMessageAsync(session.Id, "Assistant", answer, "Allowed", EstimateTokenCount(answer), category);
            if (plan.Unanswered)
            {
                session.IsUnresolved = true;
                await _context.SaveChangesAsync();
                await AddEventAsync(session.Id, stored.Id, "UnansweredQuestion", "Warning", message);
            }
            await LogUsageAuditAsync(userId, "CHATBOT_RESPONSE_SERVED", session.Id, $"Kind={plan.Kind}; Category={category}; Confidence={confidence:0.00}; HourlyCount={usageCount}; HourlyLimit={usageLimit}; AnsweredBy={answeredBy}");

            return new ChatbotAskResponse
            {
                SessionId = session.Id,
                MessageId = stored.Id,
                Answer = answer,
                EscalationSuggested = plan.Unanswered && userId != null && await GetBoolSettingAsync("ChatbotEnableEscalation", true),
                ConfidenceScore = confidence,
                Reason = plan.Kind,
                Sources = plan.Sections.Select(s => new ChatKnowledgeSource { SourceType = s.Body.Length > 0 ? "Help" : "Page", SourceName = s.Title, SourcePath = s.IsGeneral ? "" : s.OpenUrl }).DistinctBy(s => s.SourceName).ToList(),
                Suggestions = (await _brain.SuggestAsync(person, page?.Path, plan.Sections, 3)).ToList(),
                ProviderModel = answeredBy,
                DetectedCategory = category,
                DetectedLanguage = session.PreferredLanguage
            };
        }

        public async Task<IReadOnlyList<string>> SuggestAsync(ClaimsPrincipal user, string? path) => await _brain.SuggestAsync(Person(user, ResolveRole(user)), path);

        /// <summary>The person with the same access rules as the menu: role, permissions and module switches.</summary>
        private AssistantPerson Person(ClaimsPrincipal user, string role)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            return new AssistantPerson
            {
                IsSignedIn = user.Identity?.IsAuthenticated == true,
                IsPatient = role == "Patient",
                Role = user.Identity?.IsAuthenticated == true ? role : "Guest",
                Access = async url =>
                {
                    var path = url.Split('?')[0];
                    if (!await _nav.CanAccessAsync(path)) return new PageAccess(false, "role", _nav.RolesFor(path));
                    if (Extensions.ModuleEntitlementMiddleware.TryResolveModuleKey(path, out var module) && !await _modules.IsModuleEnabledForUserAsync(module, userId, role == "SuperAdmin")) return new PageAccess(false, "module");
                    return new PageAccess(true);
                }
            };
        }

        private async Task<string?> AskModelAsync(AssistantPlan plan, AssistantPerson person, string message)
        {
            var started = DateTime.UtcNow;
            var answer = await _model.CompleteAsync(
                new[] { new ChatTurn("system", AssistantBrain.Prompt(plan, person)), new ChatTurn("user", message) },
                await ChosenModelAsync(), (double)await GetDecimalSettingAsync("ChatbotTemperature", 0.2m), await GetIntSettingAsync("ChatbotMaxTokens", 350));
            if (answer == null) return null;
            if (AssistantBrain.IsGrounded(answer, plan)) return answer;
            _logger.LogInformation("The model's wording was not used: it named something that is not in the help text ({Seconds:0.0} s).", (DateTime.UtcNow - started).TotalSeconds);
            return null;
        }

        /// <summary>The help text is in English, so a question in another language is translated to find it.</summary>
        private async Task<string?> ToEnglishAsync(string message) => await _model.CompleteAsync(
            new[] { new ChatTurn("system", "Translate the user's message into English. Do not answer it. Reply with the translation only."), new ChatTurn("user", message) }, await ChosenModelAsync(), 0, 120);

        /// <summary>The model chosen on the settings page, or null for the one of the configuration.</summary>
        private async Task<string?> ChosenModelAsync()
        {
            var name = await GetStringSettingAsync("ChatbotModel", "");
            return name.Length == 0 || name.StartsWith("gpt-", StringComparison.OrdinalIgnoreCase) ? null : name;
        }

        public async Task<IReadOnlyList<ChatSession>> GetRecentSessionsAsync(ClaimsPrincipal user, int take = 10)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Array.Empty<ChatSession>();
            return await _context.ChatSessions.AsNoTracking().Where(s => s.UserId == userId && s.Messages.Any(m => m.SenderType == "User"))
                .Include(s => s.Messages.Where(m => m.SenderType == "User").OrderBy(m => m.Id).Take(1)).OrderByDescending(s => s.StartedAtUtc).Take(take).ToListAsync();
        }

        /// <summary>Deletes the person's own conversations.</summary>
        public async Task<int> DeleteOwnSessionsAsync(ClaimsPrincipal user)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return 0;
            var ids = await _context.ChatSessions.Where(s => s.UserId == userId).Select(s => s.Id).ToListAsync();
            // A question passed on to a person stays until it is dealt with.
            var open = await _context.ChatEscalations.Where(e => ids.Contains(e.SessionId) && e.Status == "Pending").Select(e => e.SessionId).ToListAsync();
            ids = ids.Except(open).ToList();
            await _context.ChatFeedback.Where(x => ids.Contains(x.SessionId)).ExecuteDeleteAsync();
            await _context.ChatEscalations.Where(x => ids.Contains(x.SessionId)).ExecuteDeleteAsync();
            await _context.ChatbotEventLogs.Where(x => x.SessionId != null && ids.Contains(x.SessionId)).ExecuteDeleteAsync();
            await _context.ChatMessages.Where(x => ids.Contains(x.SessionId)).ExecuteDeleteAsync();
            await _context.ChatSessions.Where(x => ids.Contains(x.Id)).ExecuteDeleteAsync();
            await LogUsageAuditAsync(userId, "CHATBOT_HISTORY_DELETED", "", $"Conversations={ids.Count}");
            return ids.Count;
        }

        /// <summary>Questions the help text had no answer for, most recent first. They show which topics to write next.</summary>
        public async Task<IReadOnlyList<ChatbotEventLog>> GetUnansweredAsync(int days = 30, int take = 50)
        {
            var from = DateTime.UtcNow.AddDays(-Math.Clamp(days, 1, 3650));
            return await _context.ChatbotEventLogs.AsNoTracking().Where(e => e.EventType == "UnansweredQuestion" && e.CreatedAtUtc >= from).OrderByDescending(e => e.Id).Take(take).ToListAsync();
        }

        public async Task<IReadOnlyList<ChatMessage>> GetSessionMessagesAsync(string sessionId, ClaimsPrincipal user, int take = 30)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(sessionId))
                return Array.Empty<ChatMessage>();

            var ownsSession = await _context.ChatSessions.AnyAsync(s => s.Id == sessionId && s.UserId == userId);
            if (!ownsSession)
                return Array.Empty<ChatMessage>();

            return await _context.ChatMessages
                .AsNoTracking()
                .Where(m => m.SessionId == sessionId)
                .OrderByDescending(m => m.CreatedAtUtc)
                .Take(take)
                .OrderBy(m => m.CreatedAtUtc)
                .ToListAsync();
        }

        public async Task<bool> SubmitFeedbackAsync(ClaimsPrincipal user, string sessionId, long? messageId, string feedbackType, string? comment = null)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(sessionId))
            {
                return false;
            }

            var ownsSession = await _context.ChatSessions.AnyAsync(s => s.Id == sessionId && s.UserId == userId);
            if (!ownsSession)
            {
                return false;
            }

            var normalizedType = string.Equals(feedbackType, "Helpful", StringComparison.OrdinalIgnoreCase)
                ? "Helpful"
                : "NotHelpful";

            _context.ChatFeedback.Add(new ChatFeedback
            {
                SessionId = sessionId,
                MessageId = messageId,
                FeedbackType = normalizedType,
                Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
                CreatedAtUtc = DateTime.UtcNow
            });

            if (string.Equals(normalizedType, "NotHelpful", StringComparison.OrdinalIgnoreCase))
            {
                var session = await _context.ChatSessions.FirstOrDefaultAsync(s => s.Id == sessionId);
                if (session != null)
                {
                    session.IsUnresolved = true;
                }

                await AddEventAsync(sessionId, messageId, "NegativeFeedback", "Warning", "User marked response as not helpful.");
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> IsChatbotEnabledForUserAsync(ClaimsPrincipal user)
        {
            var featureToggles = await _settingService.GetFeatureTogglesAsync();
            var global = featureToggles.ChatbotEnabled;
            if (!global) return false;

            if (user.Identity?.IsAuthenticated != true)
            {
                return true;
            }

            if (user.IsInRole("Patient")) return await GetBoolSettingAsync("ChatbotEnabledForPatients", true);
            if (user.IsInRole("Admin") || user.IsInRole("SuperAdmin")) return await GetBoolSettingAsync("ChatbotEnabledForAdmins", true);
            return await GetBoolSettingAsync("ChatbotEnabledForStaff", true);
        }

        public async Task<ChatEscalation?> EscalateAsync(ClaimsPrincipal user, string sessionId, long? messageId, string reason, string escalationType = "Support")
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(sessionId))
            {
                return null;
            }

            var session = await _context.ChatSessions.FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId);
            if (session == null)
            {
                return null;
            }

            var support = await _context.Settings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == "ChatbotSupportContact");
            var escalation = new ChatEscalation
            {
                SessionId = sessionId,
                MessageId = messageId,
                UserId = userId,
                EscalationType = string.IsNullOrWhiteSpace(escalationType) ? "Support" : escalationType,
                Reason = reason,
                Status = "Pending",
                TargetContact = support?.Value ?? "support@hospital.com",
                CreatedAtUtc = DateTime.UtcNow
            };

            session.IsEscalated = true;
            _context.ChatEscalations.Add(escalation);
            await _context.SaveChangesAsync();
            await AddEventAsync(sessionId, messageId, "EscalationCreated", "Info", reason);
            return escalation;
        }

        public async Task<IReadOnlyList<ChatEscalation>> GetEscalationsAsync(string status = "Pending", int take = 100)
        {
            var query = _context.ChatEscalations.AsNoTracking();
            if (!string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(e => e.Status == status);
            }

            return await query
                .OrderByDescending(e => e.CreatedAtUtc)
                .Take(take)
                .ToListAsync();
        }

        public async Task<bool> ResolveEscalationAsync(long escalationId, string targetContact, string resolverUserId)
        {
            var escalation = await _context.ChatEscalations.FirstOrDefaultAsync(e => e.Id == escalationId);
            if (escalation == null)
            {
                return false;
            }

            escalation.Status = "Resolved";
            escalation.TargetContact = targetContact;
            escalation.ResolvedByUserId = resolverUserId;
            escalation.ResolvedAtUtc = DateTime.UtcNow;

            var session = await _context.ChatSessions.FirstOrDefaultAsync(s => s.Id == escalation.SessionId);
            if (session != null)
            {
                session.IsEscalated = true;
                session.IsUnresolved = false;
            }

            await _context.SaveChangesAsync();
            await AddEventAsync(escalation.SessionId, escalation.MessageId, "EscalationResolved", "Info", $"Target={targetContact}");
            return true;
        }

        public async Task<ChatbotAnalyticsSnapshot> GetAnalyticsAsync(int days = 30)
        {
            var from = DateTime.UtcNow.AddDays(-Math.Clamp(days, 1, 3650));

            var sessions = await _context.ChatSessions.AsNoTracking()
                .Where(s => s.StartedAtUtc >= from)
                .ToListAsync();

            var sessionIds = sessions.Select(s => s.Id).ToList();

            var messages = await _context.ChatMessages.AsNoTracking()
                .Where(m => sessionIds.Contains(m.SessionId))
                .ToListAsync();

            var escalations = await _context.ChatEscalations.AsNoTracking()
                .Where(e => e.CreatedAtUtc >= from)
                .ToListAsync();

            var unresolved = sessions.Count(s => s.IsUnresolved);
            var categoryCounts = messages
                .Where(m => !string.Equals(m.SenderType, "Assistant", StringComparison.OrdinalIgnoreCase))
                .GroupBy(m => string.IsNullOrWhiteSpace(m.Category) ? "General" : m.Category)
                .ToDictionary(g => g.Key, g => g.Count());

            var totalSessions = sessions.Count;
            return new ChatbotAnalyticsSnapshot
            {
                TotalSessions = totalSessions,
                TotalMessages = messages.Count,
                TotalEscalations = escalations.Count,
                UnresolvedSessions = unresolved,
                EscalationRate = totalSessions == 0 ? 0 : (decimal)escalations.Count / totalSessions,
                UnresolvedRate = totalSessions == 0 ? 0 : (decimal)unresolved / totalSessions,
                CategoryCounts = categoryCounts
            };
        }

        public async Task<ChatbotAdminSettings> GetAdminSettingsAsync()
        {
            var settings = await _context.Settings.AsNoTracking()
                .Where(s => s.Category == "Chatbot")
                .ToDictionaryAsync(s => s.Key, s => s.Value);

            return new ChatbotAdminSettings
            {
                Enabled = ParseBool(settings, "ChatbotEnabled", true),
                EnableEscalation = ParseBool(settings, "ChatbotEnableEscalation", true),
                EnableMultilingual = ParseBool(settings, "ChatbotEnableMultilingual", false),
                EnabledForPatients = ParseBool(settings, "ChatbotEnabledForPatients", true),
                EnabledForStaff = ParseBool(settings, "ChatbotEnabledForStaff", true),
                EnabledForAdmins = ParseBool(settings, "ChatbotEnabledForAdmins", true),
                Model = settings.GetValueOrDefault("ChatbotModel", ""),
                Temperature = ParseDecimal(settings, "ChatbotTemperature", 0.2m),
                MaxTokens = ParseInt(settings, "ChatbotMaxTokens", 350),
                UnresolvedThreshold = ParseDecimal(settings, "ChatbotUnresolvedThreshold", 0.45m),
                HourlyUsageLimit = ParseInt(settings, "ChatbotHourlyUsageLimit", 100),
                SupportedLanguagesCsv = settings.GetValueOrDefault("ChatbotSupportedLanguages", "en"),
                DefaultLanguage = settings.GetValueOrDefault("ChatbotDefaultLanguage", "en"),
                RetentionDays = ParseInt(settings, "ChatbotRetentionDays", 90),
                EventLogRetentionDays = ParseInt(settings, "ChatbotEventLogRetentionDays", 30),
                EnablePiiRedaction = ParseBool(settings, "ChatbotEnablePiiRedaction", true),
                RedactionLevel = settings.GetValueOrDefault("ChatbotRedactionLevel", "Standard"),
                DeleteUnconsentedData = ParseBool(settings, "ChatbotDeleteUnconsentedData", true)
            };
        }

        public async Task<bool> UpdateAdminSettingsAsync(ChatbotAdminSettings settings, string modifiedByUserId)
        {
            var values = new Dictionary<string, string>
            {
                ["ChatbotEnabled"] = settings.Enabled.ToString().ToLowerInvariant(),
                ["ChatbotEnableEscalation"] = settings.EnableEscalation.ToString().ToLowerInvariant(),
                ["ChatbotEnableMultilingual"] = settings.EnableMultilingual.ToString().ToLowerInvariant(),
                ["ChatbotEnabledForPatients"] = settings.EnabledForPatients.ToString().ToLowerInvariant(),
                ["ChatbotEnabledForStaff"] = settings.EnabledForStaff.ToString().ToLowerInvariant(),
                ["ChatbotEnabledForAdmins"] = settings.EnabledForAdmins.ToString().ToLowerInvariant(),
                ["ChatbotModel"] = settings.Model,
                ["ChatbotTemperature"] = settings.Temperature.ToString("0.##"),
                ["ChatbotMaxTokens"] = settings.MaxTokens.ToString(),
                ["ChatbotUnresolvedThreshold"] = settings.UnresolvedThreshold.ToString("0.##"),
                ["ChatbotHourlyUsageLimit"] = settings.HourlyUsageLimit.ToString(),
                ["ChatbotSupportedLanguages"] = settings.SupportedLanguagesCsv,
                ["ChatbotDefaultLanguage"] = settings.DefaultLanguage,
                ["ChatbotRetentionDays"] = settings.RetentionDays.ToString(),
                ["ChatbotEventLogRetentionDays"] = settings.EventLogRetentionDays.ToString(),
                ["ChatbotEnablePiiRedaction"] = settings.EnablePiiRedaction.ToString().ToLowerInvariant(),
                ["ChatbotRedactionLevel"] = settings.RedactionLevel,
                ["ChatbotDeleteUnconsentedData"] = settings.DeleteUnconsentedData.ToString().ToLowerInvariant()
            };

            foreach (var entry in values)
            {
                var setting = await _context.Settings.FirstOrDefaultAsync(s => s.Key == entry.Key);
                if (setting == null)
                {
                    _context.Settings.Add(new Setting
                    {
                        Key = entry.Key,
                        Value = entry.Value,
                        Type = "string",
                        Category = "Chatbot",
                        Description = "Chatbot configuration setting",
                        IsSystem = true,
                        CreatedDate = DateTime.Now,
                        ModifiedBy = modifiedByUserId
                    });
                }
                else
                {
                    setting.Value = entry.Value;
                    setting.ModifiedDate = DateTime.Now;
                    setting.ModifiedBy = modifiedByUserId;
                }
            }

            await _context.SaveChangesAsync();
            await AddEventAsync(null, null, "AdminSettingsUpdated", "Info", $"Updated by {modifiedByUserId}");
            return true;
        }

        private async Task<ChatSession> GetOrCreateSessionAsync(string? sessionId, string? userId, string role)
        {
            // A visitor without an account has only the random number of the conversation.
            if (!string.IsNullOrWhiteSpace(sessionId))
            {
                var existing = await _context.ChatSessions
                    .FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId && s.Status == "Active");
                if (existing != null)
                    return existing;
            }

            var session = new ChatSession
            {
                Id = Guid.NewGuid().ToString("N"),
                UserId = userId,
                UserRole = role,
                Status = "Active",
                Channel = "Web",
                StartedAtUtc = DateTime.UtcNow,
                PreferredLanguage = "en"
            };
            _context.ChatSessions.Add(session);
            await _context.SaveChangesAsync();
            return session;
        }

        private async Task<ChatMessage> AddMessageAsync(string sessionId, string senderType, string content, string moderationStatus, int tokenCount, string category)
        {
            var added = new ChatMessage
            {
                SessionId = sessionId,
                SenderType = senderType,
                Content = content,
                ModerationStatus = moderationStatus,
                TokenCount = tokenCount,
                Category = category,
                CreatedAtUtc = DateTime.UtcNow
            };
            _context.ChatMessages.Add(added);
            await _context.SaveChangesAsync();
            return added;
        }

        private async Task AddEventAsync(string? sessionId, long? messageId, string eventType, string severity, string details)
        {
            var piiRedactionEnabled = await GetBoolSettingAsync("ChatbotEnablePiiRedaction", true);
            var redactionLevel = await GetStringSettingAsync("ChatbotRedactionLevel", "Standard");

            var sanitizedDetails = piiRedactionEnabled
                ? _piiRedactionService.RedactEventDetails(details, eventType, redactionLevel)
                : details;

            _context.ChatbotEventLogs.Add(new ChatbotEventLog
            {
                SessionId = sessionId,
                MessageId = messageId,
                EventType = eventType,
                Severity = severity,
                Details = sanitizedDetails,
                CreatedAtUtc = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();
        }

        private static int EstimateTokenCount(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0;
            return Math.Max(1, text.Length / 4);
        }

        private static string ResolveRole(ClaimsPrincipal user)
        {
            if (user.IsInRole("SuperAdmin")) return "SuperAdmin";
            if (user.IsInRole("Admin")) return "Admin";
            if (user.IsInRole("Doctor")) return "Doctor";
            if (user.IsInRole("Nurse")) return "Nurse";
            foreach (var role in new[] { "Pharmacist", "Pathologist", "LabTechnician", "Radiologist", "Accountant", "Receptionist", "Patient" })
                if (user.IsInRole(role)) return role;
            return "Staff";
        }

        private static string NormalizeLanguage(string? languageCode)
        {
            if (string.IsNullOrWhiteSpace(languageCode)) return "en";
            var lang = languageCode.Trim().ToLowerInvariant();
            return lang.Length > 5 ? "en" : lang;
        }

        private async Task<bool> GetBoolSettingAsync(string key, bool fallback)
        {
            var setting = await _context.Settings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == key);
            if (setting == null) return fallback;
            return bool.TryParse(setting.Value, out var parsed) ? parsed : fallback;
        }

        private async Task<decimal> GetDecimalSettingAsync(string key, decimal fallback)
        {
            var setting = await _context.Settings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == key);
            if (setting == null) return fallback;
            return decimal.TryParse(setting.Value, out var parsed) ? parsed : fallback;
        }

        private async Task<int> GetIntSettingAsync(string key, int fallback)
        {
            var setting = await _context.Settings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == key);
            if (setting == null) return fallback;
            return int.TryParse(setting.Value, out var parsed) ? parsed : fallback;
        }

        private async Task<string> GetStringSettingAsync(string key, string fallback)
        {
            var setting = await _context.Settings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == key);
            if (setting == null) return fallback;

            var value = setting.Value?.Trim();
            return string.IsNullOrWhiteSpace(value) ? fallback : value;
        }

        private async Task<(bool IsRateLimited, int UsageCount, int UsageLimit)> CheckHourlyUsageLimitAsync(string? userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return (false, 0, 0);
            }

            var usageLimit = await GetIntSettingAsync("ChatbotHourlyUsageLimit", 100);
            if (usageLimit <= 0)
            {
                return (false, 0, usageLimit);
            }

            var windowStartUtc = DateTime.UtcNow.AddHours(-1);

            var usageCount = await _context.ChatMessages
                .AsNoTracking()
                .Join(
                    _context.ChatSessions.AsNoTracking(),
                    m => m.SessionId,
                    s => s.Id,
                    (m, s) => new { Message = m, Session = s })
                .Where(x => x.Session.UserId == userId
                    && x.Message.SenderType == "User"
                    && x.Message.CreatedAtUtc >= windowStartUtc)
                .CountAsync();

            return (usageCount >= usageLimit, usageCount, usageLimit);
        }

        private static bool ParseBool(IReadOnlyDictionary<string, string> values, string key, bool fallback)
        {
            return values.TryGetValue(key, out var value) && bool.TryParse(value, out var parsed) ? parsed : fallback;
        }

        private static int ParseInt(IReadOnlyDictionary<string, string> values, string key, int fallback)
        {
            return values.TryGetValue(key, out var value) && int.TryParse(value, out var parsed) ? parsed : fallback;
        }

        private static decimal ParseDecimal(IReadOnlyDictionary<string, string> values, string key, decimal fallback)
        {
            return values.TryGetValue(key, out var value) && decimal.TryParse(value, out var parsed) ? parsed : fallback;
        }

        private async Task LogUsageAuditAsync(string? userId, string action, string sessionId, string details)
        {
            try
            {
                await _auditService.LogActivityAsync(userId, action, "ChatSession", string.IsNullOrWhiteSpace(sessionId) ? "N/A" : sessionId, null, details);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to write chatbot usage audit action {Action}", action);
            }
        }
    }
}
