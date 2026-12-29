using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace MarketCrash.UI
{
    /// <summary>Text helpers for strings that come from the server.</summary>
    public static class UiText
    {
        private static readonly Regex Emoji = new Regex(@"[\uD800-\uDFFF\u2600-\u27BF\uFE0F\u200D]");

        /// <summary>Removes emoji, which the default runtime font cannot draw.</summary>
        public static string Plain(string text) => Emoji.Replace(text ?? "", "").Replace("  ", " ").Trim();

        public static string Initial(string name) =>
            string.IsNullOrEmpty(name) ? "?" : StringInfo.GetNextTextElement(name).ToUpperInvariant();

        public static string Signed(int value) => value > 0 ? $"+{value}" : value.ToString();

        public static string Plural(int count, string noun) => count == 1 ? $"1 {noun}" : $"{count} {noun}s";

        public static string JoinOr(IReadOnlyCollection<string> parts, string fallback) =>
            parts.Count > 0 ? string.Join(", ", parts) : fallback;
    }
}
