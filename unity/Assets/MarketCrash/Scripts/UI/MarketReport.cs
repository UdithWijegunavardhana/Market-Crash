using System;
using System.Collections.Generic;
using System.Linq;
using MarketCrash.Audio;
using MarketCrash.Net;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>
    /// What happened on the last market day. First the carts come one by one and every price is called, then it tells your
    /// earnings, the story of the day, the prices, and who brought what. It opens by itself once on each device, for every market day that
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
        private (int called, bool isCrowning) shownStep;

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
            shownStep = default;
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
                PlayStep();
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

        /// <summary>What the carts have brought so far, and the prices that have been called.</summary>
        private void ShowComing(VillageSnapshot village)
        {
            ShowDetails(false);
            detailsButton.AddToClassList("hidden");
            doneButton.text = "Skip";
            earnedLabel.text = Reveal.IsCrowning ? "Best of the day" : Reveal.NewestPrice == null ? "Market day" : MarketVerdict.Of(Reveal.NewestPrice).Word;
            newsLabel.text = NewsNow(village);
            prices.Clear();
            var here = Open.Farms.Where(farm => Reveal.HasUnloaded(farm.Id)).ToList();
            foreach (var sale in Open.Crops)
            {
                var crates = here.Sum(farm => farm.Cart.TryGetValue(sale.Crop, out var count) ? count : 0);
                if (crates == 0) continue;
                var tile = Reveal.IsCalled(sale) ? UiElements.PriceTile(sale.Crop, sale.Price, sale.UsualPrice) : SecretTile(sale.Crop, crates);
                tile.EnableInClassList("tile--picked", sale == Reveal.NewestPrice && !Reveal.IsCrowning);
                prices.Add(tile);
                if (sale == Reveal.NewestPrice) prices.schedule.Execute(() => prices.ScrollTo(tile));
            }
        }

        private string NewsNow(VillageSnapshot village)
        {
            if (Reveal.IsCrowning) return Open.Best is CartSale best ? $"{UiText.Plain(best.Name)} earned {best.Earned} coins with {LoadOf(best, village)}." : "";
            if (Reveal.NewestPrice is CropSale sale) return $"{UiText.Plural(sale.Crates, "crate")} of {village.CropOf(sale.Crop).Many}: {UiText.Plural(sale.Price, "coin")} each, usually {sale.UsualPrice}.";
            if (Reveal.IsCounting) return "All carts are here. What is too much, and what is rare?";
            if (Reveal.Coming != null) return $"{NameOf(Reveal.Coming.Farm)} is coming. With what?";
            return Reveal.Newest != null ? $"{NameOf(Reveal.Newest.Farm)} brings {LoadOf(SaleOf(Reveal.Newest.Farm), village)}." : "The market opens. Here come the carts!";
        }

        private void PlayStep()
        {
            var step = (Reveal.Called, Reveal.IsCrowning);
            if (step == shownStep) return;
            shownStep = step;
            SoundPlayer.Play(Reveal.IsCrowning ? Sound.Bell : MarketVerdict.Of(Reveal.NewestPrice).Sound);
        }

        /// <summary>A crop whose price nobody knows yet.</summary>
        private static VisualElement SecretTile(string crop, int crates)
        {
            var tile = UiElements.Box("tile");
            tile.Add(UiElements.Icon(crop));
            tile.Add(UiElements.Text("?", "tile-number"));
            tile.Add(UiElements.Text(UiText.Plural(crates, "crate"), "tile-change", "status--waiting"));
            return tile;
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
            var verdict = MarketVerdict.Of(sale);
            var row = UiElements.Box("list-row");
            row.Add(UiElements.Icon(sale.Crop));
            row.Add(UiElements.TitleAndCaption(name, $"{UiText.Plural(sale.Crates, "crate")} came. {verdict.Word}"));
            row.Add(UiElements.Text($"{UiText.Signed(verdict.Change)}%", "status", UiElements.ToneOf(verdict.Change)));
            row.Add(UiElements.Text(sale.Price.ToString(), "row-number"));
            return row;
        }

        private static VisualElement BuildFarmRow(CartSale farm, VillageSnapshot village)
        {
            var row = UiElements.Box("list-row");
            var caption = farm.Cart.Count == 0 ? "Stayed at home" : LoadOf(farm, village);
            if (farm.Fixed != null) caption += $". The shopkeeper paid {farm.Fixed.Pays} for {farm.Fixed.Crates} {village.CropOf(farm.Fixed.Crop).Many}.";
            row.Add(UiElements.TitleAndCaption(UiText.Plain(farm.Name), caption));
            row.Add(UiElements.Text(UiText.Signed(farm.Earned), "row-number", UiElements.ToneOf(farm.Earned)));
            return row;
        }
    }
}
