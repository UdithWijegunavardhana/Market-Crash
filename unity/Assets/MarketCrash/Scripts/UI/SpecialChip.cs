using System;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>A market with a rule of its own: the next one, or one that is announced a day ahead.</summary>
    public class SpecialChip
    {
        private readonly VisualElement root;
        private readonly Label label;

        public SpecialChip(VisualElement root, Action tapped)
        {
            this.root = root;
            label = root.Q<Label>("special-label");
            root.RegisterCallback<ClickEvent>(_ => tapped());
        }

        public void Show(VillageSnapshot village, bool isVisible, long now)
        {
            var day = village.MarketDay;
            root.EnableInClassList("hidden", !isVisible || day.Special == null && day.NextSpecial == null);
            label.text = day.Special != null ? $"{day.Special.Name}!" : day.NextSpecial != null ? $"{day.NextSpecial.Name} in {UiText.TimeLeft(day.NextSpecial.OpensAt, now)}" : "";
        }

        /// <summary>What it means, in full sentences.</summary>
        public static string Tell(VillageSnapshot village, long now)
        {
            var day = village.MarketDay;
            return day.Special != null ? $"The next market: {day.Special.Name.ToLowerInvariant()}. {day.Special.Text}"
                : $"The market in {UiText.TimeLeft(day.NextSpecial.OpensAt, now)}: {day.NextSpecial.Name.ToLowerInvariant()}. {day.NextSpecial.Text}";
        }
    }
}
