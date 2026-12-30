using System;
using System.Collections.Generic;
using System.Linq;
using MarketCrash.Net;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>
    /// What happened on the last market day. First the carts come one by one, then it tells your earnings, the story of
    /// the day, the prices, and who brought what. It opens by itself once on each device, for every market day that
    /// anybody came to.
    /// </summary>
    public class MarketReport
    {
        private const int LinesInShort = 2;
        private const string PrefSeen = "party.marketSeen:";

        private readonly VisualElement root;
        private readonly Label earnedLabel;
        private readonly Label newsLabel;
        private readonly ScrollView prices;
        private readonly ScrollView list;
        private readonly Button detailsButton;
        private readonly Button doneButton;
        private readonly Action sold;
        private int shownDay;

        /// <param name="sold">Called when the last cart is sold and the earnings may be shown.</param>
        public MarketReport(VisualElement root, Action sold, Action closed)
        {
            this.root = root;
            this.sold = sold;
            earnedLabel = root.Q<Label>("earned-label");
            newsLabel = root.Q<Label>("news-label");
            prices = root.Q<ScrollView>("report-prices");
            list = root.Q<ScrollView>("report-list");
            detailsButton = root.Q<Button>("report-details");
            DragScroll.Attach(prices);
            detailsButton.clicked += () => ShowDetails(list.ClassListContains("hidden"));
            doneButton = root.Q<Button>("report-done");
            doneButton.clicked += () =>
            {
                if (!Reveal.IsOver)
                {
                    Reveal.Skip();
                    return;
                }
                Close();
                closed();
            };
        }

        /// <summary>The market day on show, or null.</summary>
        public MarketDayReport Open { get; private set; }

        /// <summary>How far the carts of that day are, or null.</summary>
        public MarketReveal Reveal { get; private set; }

        public bool IsRevealing => Reveal != null && !Reveal.IsOver;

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
            Reveal = new MarketReveal(last);
            ShowComing(village);
            root.RemoveFromClassList("hidden");
            return true;
        }

        /// <summary>Goes on with the carts. Call it every frame.</summary>
        public void Advance(VillageSnapshot village)
        {
            if (!IsRevealing || !Reveal.Advance()) return;
            if (!Reveal.IsOver)
            {
                ShowComing(village);
                return;
            }
            Fill(village);
            sold();
        }

        public void Close()
        {
            Open = null;
            Reveal = null;
            root.AddToClassList("hidden");
        }

        /// <summary>The prices as they stand after the carts that are here.</summary>
        private void ShowComing(VillageSnapshot village)
        {
            ShowDetails(false);
            detailsButton.AddToClassList("hidden");
            doneButton.text = "Skip";
            earnedLabel.text = "Market day";
            newsLabel.text = Reveal.Coming != null ? $"{NameOf(Reveal.Coming.Farm)} is coming. With what?"
                : Reveal.Newest != null ? $"{NameOf(Reveal.Newest.Farm)} brings {LoadOf(SaleOf(Reveal.Newest.Farm), village)}."
                : "The market opens. Here come the carts!";
            prices.Clear();
            if (Reveal.Newest == null) return;
            foreach (var sale in Open.Crops.Where(sale => Reveal.Newest.Prices.ContainsKey(sale.Crop)))
                prices.Add(UiElements.PriceTile(sale.Crop, Reveal.Newest.Prices[sale.Crop], sale.UsualPrice));
        }

        private void Fill(VillageSnapshot village)
        {
            var mine = SaleOf(village.You);
            var story = StoryOf(village, mine);
            detailsButton.RemoveFromClassList("hidden");
            doneButton.text = "Done";
            earnedLabel.text = mine.Cart.Count == 0 ? "Market day" : $"{UiText.Signed(mine.Earned)} coins";
            newsLabel.text = string.Join(" ", story.Take(LinesInShort));
            ShowDetails(false);
            prices.Clear();
            list.Clear();
            foreach (var line in story.Skip(LinesInShort)) list.Add(UiElements.Text(line, "muted", "story-line"));
            foreach (var sale in Open.Crops)
            {
                prices.Add(UiElements.PriceTile(sale.Crop, sale.Price, sale.UsualPrice));
                list.Add(BuildCropRow(sale, village.CropOf(sale.Crop).Name));
            }
            list.Add(UiElements.Text("Who brought what", "section-heading"));
            foreach (var farm in Open.Farms.OrderByDescending(farm => farm.Earned)) list.Add(BuildFarmRow(farm, village));
        }

        /// <summary>Your own guess comes first, then what the village tells about the day.</summary>
        private static List<string> StoryOf(VillageSnapshot village, CartSale mine)
        {
            var lines = village.Stories.Take(1).SelectMany(story => story.Lines).Select(UiText.Plain).ToList();
            if (mine.Guessed != null)
                lines.Insert(0, mine.Guessed.Right ? $"You guessed right: +{village.MarketDay.GuessPrize} coins!" : $"You guessed {village.CropOf(mine.Guessed.Crop).Many}. Not this time.");
            return lines;
        }

        private CartSale SaleOf(string farmId) => Open.Farms.First(farm => farm.Id == farmId);

        private string NameOf(string farmId) => UiText.Plain(SaleOf(farmId).Name);

        private static string LoadOf(CartSale farm, VillageSnapshot village) =>
            string.Join(", ", farm.Cart.Select(item => $"{item.Value} {village.CropOf(item.Key).Many}"));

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
            var row = UiElements.Box("list-row");
            row.Add(UiElements.TitleAndCaption(UiText.Plain(farm.Name), farm.Cart.Count == 0 ? "Stayed at home" : LoadOf(farm, village)));
            row.Add(UiElements.Text(UiText.Signed(farm.Earned), "row-number", UiElements.ToneOf(farm.Earned)));
            return row;
        }
    }
}
