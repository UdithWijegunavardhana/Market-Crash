using System;
using System.Collections.Generic;
using System.Linq;
using MarketCrash.Net;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>
    /// What happened on the last market day: your earnings, the prices, and who brought what. It opens by itself once on
    /// each device, for every market day that anybody came to.
    /// </summary>
    public class MarketReport
    {
        private const string PrefSeen = "party.marketSeen:";

        private readonly VisualElement root;
        private readonly Label earnedLabel;
        private readonly Label newsLabel;
        private readonly ScrollView prices;
        private readonly ScrollView list;
        private readonly Button detailsButton;
        private int shownDay;

        public MarketReport(VisualElement root, Action closed)
        {
            this.root = root;
            earnedLabel = root.Q<Label>("earned-label");
            newsLabel = root.Q<Label>("news-label");
            prices = root.Q<ScrollView>("report-prices");
            list = root.Q<ScrollView>("report-list");
            detailsButton = root.Q<Button>("report-details");
            DragScroll.Attach(prices);
            detailsButton.clicked += () => ShowDetails(list.ClassListContains("hidden"));
            root.Q<Button>("report-done").clicked += () =>
            {
                Close();
                closed();
            };
        }

        /// <summary>The market day on show, or null.</summary>
        public MarketDayReport Open { get; private set; }

        /// <summary>Opens the report if it is news to this device.</summary>
        /// <returns>Whether it has just opened.</returns>
        public bool ShowNews(VillageSnapshot village)
        {
            var last = village.MarketDay.Last;
            var wasThere = last?.Farms.Any(farm => farm.Id == village.You) == true;
            if (!wasThere || last.Day <= PlayerPrefs.GetInt(PrefSeen + village.You, -1)) return false;
            if (Open != null && last.Day == shownDay) return false;
            PlayerPrefs.SetInt(PrefSeen + village.You, last.Day);
            PlayerPrefs.Save();
            Open = last;
            shownDay = last.Day;
            Fill(village);
            ShowDetails(false);
            root.RemoveFromClassList("hidden");
            return true;
        }

        public void Close()
        {
            Open = null;
            root.AddToClassList("hidden");
        }

        private void Fill(VillageSnapshot village)
        {
            var mine = Open.Farms.First(farm => farm.Id == village.You);
            earnedLabel.text = mine.Cart.Count == 0 ? "Market day" : $"{UiText.Signed(mine.Earned)} coins";
            newsLabel.text = NewsOf(village);
            prices.Clear();
            list.Clear();
            foreach (var sale in Open.Crops)
            {
                prices.Add(UiElements.PriceTile(sale.Crop, sale.Price, sale.UsualPrice));
                list.Add(BuildCropRow(sale, village.CropOf(sale.Crop).Name));
            }
            list.Add(UiElements.Text("Who brought what", "section-heading"));
            foreach (var farm in Open.Farms.OrderByDescending(farm => farm.Earned)) list.Add(BuildFarmRow(farm, village));
        }

        private string NewsOf(VillageSnapshot village)
        {
            var worst = Open.Crops.OrderBy(sale => UiText.PercentChange(sale.Price, sale.UsualPrice)).First();
            var best = Open.Crops.OrderBy(sale => UiText.PercentChange(sale.Price, sale.UsualPrice)).Last();
            if (worst.Price < worst.UsualPrice) return $"{village.CropOf(worst.Crop).Name} crashed: {UiText.Plural(worst.Crates, "crate")} came.";
            if (best.Price > best.UsualPrice) return $"{village.CropOf(best.Crop).Name} was rare: only {UiText.Plural(best.Crates, "crate")} came.";
            return "Everything sold at its usual price.";
        }

        private void ShowDetails(bool show)
        {
            detailsButton.text = show ? "Hide" : "Details";
            list.EnableInClassList("hidden", !show);
            prices.EnableInClassList("hidden", show);
        }

        private static VisualElement BuildCropRow(CropSale sale, string name)
        {
            var change = UiText.PercentChange(sale.Price, sale.UsualPrice);
            var row = UiElements.Box("list-row");
            row.Add(UiElements.Icon(sale.Crop));
            row.Add(UiElements.TitleAndCaption(name, $"{UiText.Plural(sale.Crates, "crate")} came"));
            row.Add(UiElements.Text($"{UiText.Signed(change)}%", "status", UiElements.ToneOf(change)));
            row.Add(UiElements.Text(sale.Price.ToString(), "row-number"));
            return row;
        }

        private static VisualElement BuildFarmRow(CartSale farm, VillageSnapshot village)
        {
            var load = farm.Cart.Select(item => $"{item.Value} {village.CropOf(item.Key).Name.ToLowerInvariant()}").ToList();
            var row = UiElements.Box("list-row");
            row.Add(UiElements.TitleAndCaption(UiText.Plain(farm.Name), UiText.JoinOr(load, "Stayed at home")));
            row.Add(UiElements.Text(UiText.Signed(farm.Earned), "row-number", UiElements.ToneOf(farm.Earned)));
            return row;
        }
    }
}
