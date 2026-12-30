using System;
using System.Collections.Generic;
using System.Linq;
using MarketCrash.Net;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>How full your store is. Tapping it shows the crates inside, what they sell for now, your cart, and the cold store.</summary>
    public class StoreChip
    {
        private const float NearlyFull = 0.8f;

        private readonly VisualElement root;
        private readonly Label label;
        private readonly VisualElement bar;
        private readonly VisualElement crates;
        private readonly Label summary;
        private readonly ColdStorePart cold;
        private string shown;

        /// <param name="cool">Moves crates of a crop to the cold store, or back.</param>
        public StoreChip(VisualElement root, VisualElement panel, Action opened, Action<string, int, bool> cool)
        {
            this.root = root;
            label = root.Q<Label>("store-label");
            bar = root.Q("store-bar");
            crates = panel.Q("store-crates");
            summary = panel.Q<Label>("store-summary");
            cold = new ColdStorePart(panel, cool);
            Panel = new ChipPanel(root, panel, opened);
        }

        public ChipPanel Panel { get; }

        /// <param name="visible">Off at a neighbour's farm and at the market, where it would look like theirs.</param>
        public void Show(VillageSnapshot village, bool visible)
        {
            root.EnableInClassList("hidden", !visible);
            if (!visible)
            {
                Panel.Close();
                return;
            }
            var own = village.Own;
            var full = own.StoreRoom > 0 ? Mathf.Clamp01((float)own.Stored / own.StoreRoom) : 0f;
            label.text = $"{own.Stored}/{own.StoreRoom}";
            bar.style.width = Length.Percent(full * 100f);
            bar.EnableInClassList("level-bar--high", full >= NearlyFull && full < 1f);
            bar.EnableInClassList("level-bar--full", full >= 1f);
            var inside = village.Crops.Where(crop => own.CratesOf(crop.Id) > 0).ToList();
            summary.text = Summary(village, inside.Sum(crop => WorthOf(village, crop)));
            ShowCrates(village, inside);
            cold.Show(village);
        }

        /// <summary>What all crates of a crop sell for now, or usually do where only the market day sets a price.</summary>
        private static int WorthOf(VillageSnapshot village, VillageCrop crop) =>
            village.MarketOnly ? crop.UsualPrice * village.Own.CratesOf(crop.Id) : crop.StoreWorth;

        private static string Summary(VillageSnapshot village, int worth)
        {
            var own = village.Own;
            var store = own.Stored == 0 ? "Your store is empty. Harvest to fill it."
                : village.MarketOnly ? $"Usually worth {worth} coins. The market decides." : $"Sells for {worth} coins now.";
            return own.Loaded == 0 ? store : $"{store} On the cart: {own.Loaded} of {village.MarketDay.CartRoom}.";
        }

        private void ShowCrates(VillageSnapshot village, IReadOnlyList<VillageCrop> inside)
        {
            var own = village.Own;
            var text = string.Join("|", inside.Select(crop => $"{crop.Id} {own.CratesOf(crop.Id)} {WorthOf(village, crop)}"));
            if (text == shown) return;
            shown = text;
            crates.Clear();
            foreach (var crop in inside) crates.Add(BuildCard(crop, own.CratesOf(crop.Id), WorthOf(village, crop)));
        }

        private static VisualElement BuildCard(VillageCrop crop, int count, int worth)
        {
            var card = UiElements.Box("chip-card");
            card.Add(UiElements.Icon(crop.Id));
            card.Add(UiElements.Text(UiText.Plural(count, "crate"), "chip-card-text"));
            card.Add(UiElements.Text(UiText.Plural(worth, "coin"), "chip-card-caption"));
            return card;
        }
    }
}
