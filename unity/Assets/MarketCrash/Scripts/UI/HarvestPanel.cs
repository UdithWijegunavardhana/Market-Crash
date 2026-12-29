using System;
using System.Collections.Generic;
using System.Linq;
using MarketCrash.Games.Farming;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Harvest stage: your profit and what every crop sold for. Details adds who planted what.</summary>
    public class HarvestPanel
    {
        private readonly Label profitLabel;
        private readonly Label surpriseLabel;
        private readonly VisualElement prices;
        private readonly ScrollView list;
        private readonly Button detailsButton;
        private bool showsDetails;

        public HarvestPanel(VisualElement root)
        {
            profitLabel = root.Q<Label>("profit-label");
            surpriseLabel = root.Q<Label>("surprise-label");
            prices = root.Q("price-list");
            list = root.Q<ScrollView>("harvest-list");
            detailsButton = root.Q<Button>("details-button");
            detailsButton.clicked += () => ShowDetails(!showsDetails);
            ShowDetails(false);
        }

        private void ShowDetails(bool show)
        {
            showsDetails = show;
            detailsButton.text = show ? "Hide" : "Details";
            list.EnableInClassList("hidden", !show);
            prices.EnableInClassList("hidden", show);
        }

        public void Render(RoomSnapshot room, FarmingView view)
        {
            var report = view.History.FirstOrDefault();
            if (report == null) return;

            var mine = report.Farmers.FirstOrDefault(f => f.PlayerId == room.You);
            var profit = mine?.Profit ?? 0;
            profitLabel.text = mine == null ? "Harvest" : $"{UiText.Signed(profit)} coins";
            profitLabel.EnableInClassList("status--ready", profit > 0);
            profitLabel.EnableInClassList("status--bad", profit < 0);

            surpriseLabel.EnableInClassList("hidden", report.Surprise == null);
            surpriseLabel.text = UiText.Plain(report.Surprise?.Description);

            prices.Clear();
            foreach (var crop in view.Crops) prices.Add(BuildPriceTile(crop, report));

            list.Clear();
            list.Add(UiElements.Text("Market prices", "section-heading"));
            foreach (var crop in view.Crops) list.Add(BuildPriceRow(crop, report, mine));
            list.Add(UiElements.Text("Who planted what", "section-heading"));
            foreach (var farmer in report.Farmers.OrderByDescending(f => f.Profit))
                list.Add(BuildFarmerRow(farmer, room, view.Crops));
        }

        private static VisualElement BuildPriceTile(CropDef crop, HarvestReport report)
        {
            var price = report.Prices[crop.Id];
            var change = ChangeOf(crop, price);
            var tile = UiElements.Box("tile");
            tile.Add(UiElements.CropToken(crop));
            tile.Add(UiElements.Text(price.ToString(), "tile-number"));
            tile.Add(UiElements.Text($"{UiText.Signed(change)}%", "tile-change", ToneOf(change)));
            return tile;
        }

        /// <summary>Percent above or below the usual price.</summary>
        private static int ChangeOf(CropDef crop, int price) =>
            (int)Math.Round(100.0 * (price - crop.BasePrice) / crop.BasePrice);

        private static VisualElement BuildPriceRow(CropDef crop, HarvestReport report, FarmerHarvest mine)
        {
            var price = report.Prices[crop.Id];
            var change = ChangeOf(crop, price);
            var planted = $"{UiText.Plural(report.Supply[crop.Id], "plot")} in the village";
            if (mine != null && mine.Plant.TryGetValue(crop.Id, out var own) && own > 0) planted += $", {own} yours";

            var row = UiElements.Box("list-row");
            row.Add(UiElements.CropToken(crop));
            row.Add(UiElements.TitleAndCaption(crop.Name, planted));
            row.Add(UiElements.Text($"{UiText.Signed(change)}%", "status", ToneOf(change)));
            row.Add(UiElements.Text(price.ToString(), "row-number"));
            return row;
        }

        private static VisualElement BuildFarmerRow(FarmerHarvest farmer, RoomSnapshot room, List<CropDef> crops)
        {
            var player = room.Players.FirstOrDefault(p => p.Id == farmer.PlayerId);
            var planted = crops
                .Where(c => farmer.Plant.TryGetValue(c.Id, out var count) && count > 0)
                .Select(c => $"{farmer.Plant[c.Id]} {c.Name}")
                .ToList();
            if (farmer.LandBought > 0) planted.Add($"bought {UiText.Plural(farmer.LandBought, "plot")}");

            var row = UiElements.Box("list-row");
            row.Add(UiElements.TitleAndCaption(UiText.Plain(player?.Name), UiText.JoinOr(planted, "Planted nothing")));
            row.Add(UiElements.Text(UiText.Signed(farmer.Profit), "row-number", ToneOf(farmer.Profit)));
            return row;
        }

        private static string ToneOf(int change) =>
            change > 0 ? "status--ready" : change < 0 ? "status--bad" : "status--waiting";
    }
}
