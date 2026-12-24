using MedyxHMS.Extensions;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace MedyxHMS.TagHelpers
{
    /// <summary>Marks the scripts of our own pages with the number of this answer. The browser runs no other script.</summary>
    [HtmlTargetElement("script")]
    public class ScriptNonceTagHelper : TagHelper
    {
        [ViewContext, HtmlAttributeNotBound]
        public ViewContext ViewContext { get; set; } = null!;

        public override void Process(TagHelperContext context, TagHelperOutput output) =>
            output.Attributes.SetAttribute("nonce", ViewContext.HttpContext.ScriptNonce());
    }
}
