namespace MedyxHMS.Extensions;

public static class ExcelText
{
    /// <summary>
    /// ClosedXML takes an apostrophe at the start of a text for the sign "this is text", as Excel does, and leaves it out.
    /// A second one in front keeps a name such as 't Hooft as it is.
    /// </summary>
    public static string? KeepApostrophe(this string? text) => text != null && text.StartsWith('\'') ? "'" + text : text;
}
