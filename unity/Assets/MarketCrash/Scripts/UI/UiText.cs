using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace MarketCrash.UI
{
    /// <summary>Text helpers for strings that come from the server.</summary>
    public static class UiText
    {
        private const int MinutesPerDay = 24 * 60;
        private const int MinutesInDays = 2 * MinutesPerDay;

        private static readonly Regex Emoji = new Regex(@"[\uD800-\uDFFF\u2600-\u27BF\uFE0F\u200D]");

        /// <summary>Removes emoji, which the default runtime font cannot draw.</summary>
        public static string Plain(string text) => Emoji.Replace(text ?? "", "").Replace("  ", " ").Trim();

        public static string Initial(string name) =>
            string.IsNullOrEmpty(name) ? "?" : StringInfo.GetNextTextElement(name).ToUpperInvariant();

        public static string Signed(int value) => value > 0 ? $"+{value}" : value.ToString();

        /// <summary>How far a value is above or below the usual one.</summary>
        public static int PercentChange(int value, int usual) => (int)System.Math.Round(100.0 * (value - usual) / usual);

        public static string Plural(int count, string noun) => count == 1 ? $"1 {noun}" : $"{count} {noun}s";

        /// <summary>Short time, such as "45 s", "12 min", "1 h 5 min" or "4 days".</summary>
        public static string Duration(int seconds)
        {
            if (seconds < 60) return $"{seconds} s";
            var minutes = (seconds + 59) / 60;
            if (minutes < 60) return $"{minutes} min";
            if (minutes >= MinutesInDays) return $"{minutes / MinutesPerDay} days";
            return minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60} h {minutes % 60} min";
        }

        /// <param name="until">Server time in ms, like now.</param>
        public static string TimeLeft(long until, long now) => Duration((int)System.Math.Max(0, (until - now + 999) / 1000));

        /// <summary>First letter in upper case.</summary>
        public static string Title(string text) => Initial(text) + text.Substring(1);

        public static string JoinOr(IReadOnlyCollection<string> parts, string fallback) =>
            parts.Count > 0 ? string.Join(", ", parts) : fallback;
    }
}
