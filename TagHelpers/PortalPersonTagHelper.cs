using MedyxHMS.Services.Clinical;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

// Purpose: Every form of the portal says whose record was open when the page was shown. See PortalPartAttribute.
namespace MedyxHMS.TagHelpers
{
    [HtmlTargetElement("form")]
    public class PortalPersonTagHelper : TagHelper
    {
        [HtmlAttributeNotBound, ViewContext]
        public ViewContext ViewContext { get; set; } = null!;

        public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
        {
            if (ViewContext.RouteData.Values["area"]?.ToString() != "PatientPortal" || !ViewContext.HttpContext.User.IsInRole("Patient")) return;
            if (context.AllAttributes["method"]?.Value?.ToString()?.Equals("get", StringComparison.OrdinalIgnoreCase) == true) return;
            var person = ViewContext.HttpContext.RequestServices.GetRequiredService<PortalPerson>();
            if ((await person.PeopleAsync()).Count == 0) return;
            output.PostContent.AppendHtml($"<input type=\"hidden\" name=\"{PortalPartAttribute.Field}\" value=\"{await person.PatientIdAsync()}\" />");
        }
    }
}
