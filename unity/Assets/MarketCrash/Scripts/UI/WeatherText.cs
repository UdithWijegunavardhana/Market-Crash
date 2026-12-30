using MarketCrash.Net;

namespace MarketCrash.UI
{
    /// <summary>Names of the weather. In winter, rain falls as snow, and heat is only mild.</summary>
    public static class WeatherText
    {
        private const string Winter = "winter";

        public static bool IsWinter => PartyClient.Instance.Village?.Season.Id == Winter;

        /// <param name="kind">As sent by the server.</param>
        public static string NameOf(string kind) => !IsWinter ? kind : kind == "rain" ? "snow" : kind == "storm" ? "snowstorm" : kind == "heat" ? "mild" : kind;

        /// <summary>An icon-- class.</summary>
        public static string IconOf(string kind) => IsWinter && (kind == "rain" || kind == "storm") ? "snow" : kind;
    }
}
