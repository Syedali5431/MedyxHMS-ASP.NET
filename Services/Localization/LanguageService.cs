using System.Globalization;
using System.Security.Claims;
using System.Text;
using MedyxHMS.Data;
using MedyxHMS.Models;
using MedyxHMS.Services.Clinical;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.ComponentModel.DataAnnotations;

namespace MedyxHMS.Services.Localization
{
    /// <summary>Which languages the hospital offers, what each person chose and which clinical translations a doctor approved.</summary>
    public class LanguageService
    {
        public const string Cookie = "medyx.language", EnabledKey = "Languages:Enabled", DefaultKey = "Languages:Default";
        private const string OfferCache = "languages:offer";
        private readonly ClinicalStore _store;
        private readonly IMemoryCache _cache;
        private ApplicationDbContext Db => _store.Db;

        public LanguageService(ClinicalStore store, IMemoryCache cache) { _store = store; _cache = cache; }

        public sealed record Offer(string[] Enabled, string Default);

        public async Task<Offer> OfferAsync() => (await _cache.GetOrCreateAsync(OfferCache, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1);
            var chosen = (await _store.SettingAsync(EnabledKey, "en")).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            var enabled = InterfaceTexts.Languages.Select(l => l.Code).Where(c => c == "en" || chosen.Contains(c)).ToArray();
            var standard = await _store.SettingAsync(DefaultKey, "en");
            InterfaceTexts.SetApproved((await ApprovalsAsync()).Where(a => a.Value != null).Select(a => a.Key));
            return new Offer(enabled, enabled.Contains(standard) ? standard : "en");
        }))!;

        /// <summary>The choice of the person, then the one of this browser, then the one of the hospital.</summary>
        public async Task<string> ForAsync(HttpContext http)
        {
            var offer = await OfferAsync();
            if (offer.Enabled.Length == 1) return "en";
            string? choice = null;
            if (http.User.FindFirstValue(ClaimTypes.NameIdentifier) is { Length: > 0 } id)
                choice = await _cache.GetOrCreateAsync("language:" + id, async entry =>
                {
                    entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
                    return await Db.UserLanguages.AsNoTracking().Where(u => u.UserId == id).Select(u => u.Language).FirstOrDefaultAsync();
                });
            choice ??= http.Request.Cookies[Cookie];
            return offer.Enabled.Contains(choice) ? choice! : offer.Default;
        }

        public async Task ChooseAsync(HttpContext http, string code)
        {
            if (!(await OfferAsync()).Enabled.Contains(code)) throw new ClinicalException("This language is not offered here.");
            http.Response.Cookies.Append(Cookie, code, new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax, Secure = http.Request.IsHttps, IsEssential = true, MaxAge = TimeSpan.FromDays(365) });
            if (http.User.FindFirstValue(ClaimTypes.NameIdentifier) is not { Length: > 0 } id) return;
            var row = await Db.UserLanguages.FirstOrDefaultAsync(u => u.UserId == id);
            if (row == null) Db.UserLanguages.Add(row = new UserLanguage { UserId = id });
            row.Language = code;
            row.ChangedAt = DateTime.Now;
            await Db.SaveChangesAsync();
            _cache.Remove("language:" + id);
        }

        public async Task SaveOfferAsync(IEnumerable<string>? enabled, string standard)
        {
            if (!_store.User.IsManager) throw new ClinicalException("Only an administrator can choose the languages.");
            var codes = InterfaceTexts.Languages.Select(l => l.Code).Where(c => c == "en" || enabled?.Contains(c) == true).ToArray();
            if (!codes.Contains(standard)) throw new ClinicalException("Choose the standard language from the languages you offer.");
            await SetAsync(EnabledKey, string.Join(",", codes));
            await SetAsync(DefaultKey, standard);
            await Db.SaveChangesAsync();
            await _store.AuditAsync("Languages", "Setting", EnabledKey, $"Languages offered: {string.Join(", ", codes)}; standard: {standard}");
            _cache.Remove(OfferCache);
        }

        /// <summary>The valid approval of each language. An approval of older words does not count.</summary>
        public async Task<Dictionary<string, TranslationApproval?>> ApprovalsAsync()
        {
            var rows = await Db.TranslationApprovals.AsNoTracking().Where(a => a.WithdrawnAt == null).OrderByDescending(a => a.Id).ToListAsync();
            return InterfaceTexts.Languages.Skip(1).ToDictionary(l => l.Code, l => rows.FirstOrDefault(a => a.Language == l.Code && a.Fingerprint == InterfaceTexts.ClinicalFingerprint(l.Code)));
        }

        public async Task ApproveAsync(string code, string fingerprint, bool speaks, string? note)
        {
            _store.User.RequireDoctor("approve clinical translations");
            if (code == "en" || InterfaceTexts.Languages.All(l => l.Code != code)) throw new ClinicalException("This language does not exist.");
            if (!speaks) throw new ClinicalException("Confirm that you read the language well and have checked every word.");
            if (fingerprint != InterfaceTexts.ClinicalFingerprint(code)) throw new ClinicalException("The translations have changed. Read them again before you approve them.");
            if ((await ApprovalsAsync())[code] != null) throw new ClinicalException("These translations are already approved.");
            var row = new TranslationApproval { Language = code, Fingerprint = fingerprint, ApprovedById = _store.User.Id, ApprovedByName = _store.User.Name, ApprovedAt = DateTime.Now, Note = (note ?? "").Trim() };
            Db.TranslationApprovals.Add(row);
            await Db.SaveChangesAsync();
            await _store.AuditAsync("ApproveTranslation", nameof(TranslationApproval), row.Id, $"Clinical words approved: {InterfaceTexts.Language(code).EnglishName}");
            _cache.Remove(OfferCache);
        }

        public async Task WithdrawAsync(string code)
        {
            if (!_store.User.IsDoctor && !_store.User.IsManager) throw new ClinicalException("Only a doctor or an administrator can withdraw an approval.");
            var rows = await Db.TranslationApprovals.Where(a => a.Language == code && a.WithdrawnAt == null).ToListAsync();
            if (rows.Count == 0) throw new ClinicalException("There is no approval to withdraw.");
            foreach (var row in rows) { row.WithdrawnAt = DateTime.Now; row.WithdrawnByName = _store.User.Name; }
            await Db.SaveChangesAsync();
            await _store.AuditAsync("WithdrawTranslation", nameof(TranslationApproval), rows[0].Id, $"Approval withdrawn: {InterfaceTexts.Language(code).EnglishName}");
            _cache.Remove(OfferCache);
        }

        private async Task SetAsync(string key, string value)
        {
            var row = await Db.Settings.FirstOrDefaultAsync(s => s.Key == key);
            if (row == null) Db.Settings.Add(row = new Setting { Key = key, Type = "string", Category = "Languages", Description = "Languages of the interface.", IsSystem = true, CreatedDate = DateTime.Now });
            row.Value = value;
            row.ModifiedBy = _store.User.Name;
        }
    }

    /// <summary>Tells ASP.NET Core the language of the reader. Dates, numbers and money keep the format of the hospital.</summary>
    public class ChosenLanguageProvider : RequestCultureProvider
    {
        public override async Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext http) =>
            new("en-US", await http.RequestServices.GetRequiredService<LanguageService>().ForAsync(http));
    }

    /// <summary>Puts the translations into the pages of readers who chose another language. English pages pass untouched.</summary>
    public class TranslatePages : IAsyncResultFilter
    {
        public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
        {
            var language = InterfaceTexts.Current.Code;
            if (language == "en" || context.Result is not (ViewResult or PartialViewResult or ViewComponentResult)) { await next(); return; }
            var response = context.HttpContext.Response;
            var original = response.Body;
            using var page = new MemoryStream();
            response.Body = page;
            ResultExecutedContext done;
            try { done = await next(); }
            finally { response.Body = original; }
            // After an error nothing is sent, so that the error page can take over.
            if (page.Length == 0 || (done.Exception != null && !done.ExceptionHandled)) return;
            var bytes = page.ToArray();
            if (response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true)
                bytes = Encoding.UTF8.GetBytes(PageTranslator.Translate(Encoding.UTF8.GetString(bytes), language));
            if (response.ContentLength != null) response.ContentLength = bytes.Length;
            await response.Body.WriteAsync(bytes);
        }
    }

    /// <summary>Gives the standard validation messages a text of their own, so that they can be translated.</summary>
    public class TranslatableMessages : IValidationMetadataProvider
    {
        public void CreateValidationMetadata(ValidationMetadataProviderContext context)
        {
            foreach (var rule in context.ValidationMetadata.ValidatorMetadata.OfType<ValidationAttribute>())
            {
                if (rule.ErrorMessage != null || rule.ErrorMessageResourceName != null) continue;
                var text = rule switch
                {
                    RequiredAttribute => "The {0} field is required.",
                    StringLengthAttribute { MinimumLength: 0 } or MaxLengthAttribute => "The field {0} must be a string with a maximum length of {1}.",
                    RangeAttribute { MinimumIsExclusive: false, MaximumIsExclusive: false } => "The field {0} must be between {1} and {2}.",
                    EmailAddressAttribute => "The {0} field is not a valid e-mail address.",
                    PhoneAttribute => "The {0} field is not a valid phone number.",
                    _ => null
                };
                // Even an empty text would count as "set" and break the message of the rule.
                if (text != null) rule.ErrorMessage = text;
            }
        }
    }
}
