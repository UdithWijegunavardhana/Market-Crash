using MarketCrash.Net;

namespace MarketCrash.UI
{
    /// <summary>What the shopkeeper on the square says, on his page and in the 3D world.</summary>
    public static class ShopTalk
    {
        /// <summary>To the farmer who stands before him.</summary>
        public static string ToYou(VillageSnapshot village)
        {
            var haggle = village.Own.Haggle;
            if (haggle == null) return village.Own.Loaded == 0 ? "Come back with something on your cart, and I make you a price." : "Show me what you have. I may take it before the market opens.";
            var load = LoadOf(haggle, village);
            if (haggle.State == Haggle.Agreed) return $"Deal! {haggle.Offer} coins for your {load}, whatever happens at the market.";
            if (haggle.State != Haggle.Open) return "Enough! You ask too much. Try your luck at the market.";
            return haggle.Asked == 0 ? $"{haggle.Offer} coins for {load}. What do you say?" : $"Too much! {haggle.Offer} coins, and I am being nice.";
        }

        /// <summary>To everyone on the square, while the market is on. Empty while carts are coming.</summary>
        public static string ToAll(VillageSnapshot village, MarketDayReport report, MarketReveal reveal)
        {
            if (reveal.IsOver) return "";
            if (reveal.IsCrowning) return report.Best is CartSale best ? $"{UiText.Plain(best.Name)} sold best today!" : "";
            if (!(reveal.NewestPrice is CropSale sale)) return reveal.Entered == 0 ? "The market is open!" : reveal.IsCounting ? "Let me see what we have..." : "";
            var many = village.CropOf(sale.Crop).Many;
            var coins = UiText.Plural(sale.Price, "coin");
            return MarketVerdict.Of(sale).Kind switch
            {
                MarketVerdict.Kinds.Crash => $"{sale.Crates} crates of {many}! Nobody wants that many. {coins}!",
                MarketVerdict.Kinds.Low => $"Plenty of {many} today. Only {coins}.",
                MarketVerdict.Kinds.Good => $"I like these {many}. {coins}!",
                MarketVerdict.Kinds.Boom => $"Only {UiText.Plural(sale.Crates, "crate")} of {many}! Everybody wants them. {coins}!",
                _ => $"{UiText.Title(many)} go for {coins}.",
            };
        }

        public static string LoadOf(Haggle haggle, VillageSnapshot village) => $"{haggle.Crates} {village.CropOf(haggle.Crop).Many}";
    }
}
