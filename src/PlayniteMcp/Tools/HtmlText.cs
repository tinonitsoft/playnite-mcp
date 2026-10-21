using System.Net;
using System.Text.RegularExpressions;

namespace PlayniteMcp.Tools
{
    /// <summary>Converts Playnite's HTML descriptions to compact plain text.</summary>
    public static class HtmlText
    {
        private static readonly Regex dropElements = new Regex(@"<(script|style)[^>]*>.*?</\1>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex lineBreaks = new Regex(@"<\s*(br|/p|/div|/h[1-6]|/li|/tr)\s*/?>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex listItems = new Regex(@"<\s*li[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex tags = new Regex(@"<[^>]+>", RegexOptions.Compiled);
        private static readonly Regex spaces = new Regex(@"[ \t\f\v]+", RegexOptions.Compiled);
        private static readonly Regex blankLines = new Regex(@"\s*\n\s*(\n\s*)+", RegexOptions.Compiled);

        public static string ToPlainText(string html)
        {
            if (string.IsNullOrWhiteSpace(html))
            {
                return null;
            }

            var text = dropElements.Replace(html, "");
            text = lineBreaks.Replace(text, "\n");
            text = listItems.Replace(text, "- ");
            text = tags.Replace(text, "");
            text = WebUtility.HtmlDecode(text).Replace("\r", "").Replace(' ', ' ');
            text = spaces.Replace(text, " ");
            text = blankLines.Replace(text, "\n\n");
            return text.Trim();
        }

        public static string Truncate(string text, int maxChars)
        {
            if (text == null || text.Length <= maxChars)
            {
                return text;
            }

            return text.Substring(0, maxChars).TrimEnd() + "…";
        }
    }
}
