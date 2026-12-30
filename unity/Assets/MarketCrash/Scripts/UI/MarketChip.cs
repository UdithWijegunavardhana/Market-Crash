using System;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>When the next market day is, what the town wants there, and how full your cart is.</summary>
    public class MarketChip
    {
        private readonly VisualElement root;
        private readonly Label timeLabel;
        private readonly Label cartLabel;
        private readonly VisualElement wantedIcon;

        public MarketChip(VisualElement root, Action tapped)
        {
            this.root = root;
            timeLabel = root.Q<Label>("market-time");
            cartLabel = root.Q<Label>("market-cart");
            wantedIcon = root.Q("market-wanted");
            root.RegisterCallback<ClickEvent>(_ => tapped());
        }

        /// <param name="withCart">Whether to tell how full your cart is. Off at a neighbour's farm, where it would look like theirs.</param>
        public void Show(VillageSnapshot village, long now, bool withCart)
        {
            root.EnableInClassList("hidden", village.MarketDay.Wanted == null);
            if (village.MarketDay.Wanted == null) return;
            timeLabel.text = $"Market {UiText.TimeLeft(village.MarketDay.OpensAt, now)}";
            UiElements.SetIcon(wantedIcon, village.MarketDay.Wanted);
            cartLabel.text = withCart && village.Own.Loaded > 0 ? $"x2   Cart {village.Own.Loaded}/{village.MarketDay.CartRoom}" : "x2";
        }
    }
}
