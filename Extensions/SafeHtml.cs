using Ganss.Xss;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

// Purpose: Shows text of the public website with its formatting, but without scripts, event handlers or forms,
// so the account of a website editor cannot be used to attack visitors or administrators.
namespace MedyxHMS.Extensions
{
    public static class SafeHtmlExtensions
    {
        private static readonly HtmlSanitizer Sanitizer = Create();

        private static HtmlSanitizer Create()
        {
            var s = new HtmlSanitizer();
            s.AllowedAttributes.Add("class");
            foreach (var tag in new[] { "form", "input", "button", "select", "textarea", "option" }) s.AllowedTags.Remove(tag);
            s.AllowedSchemes.Add("mailto");
            s.AllowedSchemes.Add("tel");
            return s;
        }

        public static string Clean(string? html) => string.IsNullOrEmpty(html) ? string.Empty : Sanitizer.Sanitize(html);

        public static IHtmlContent SafeHtml(this IHtmlHelper _, string? html) => new HtmlString(Clean(html));
    }
}
