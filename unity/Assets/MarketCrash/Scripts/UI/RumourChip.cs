using System;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>What people say about the carts, shortly before the market opens.</summary>
    public class RumourChip
    {
        private readonly VisualElement root;
        private readonly VisualElement icon;
        private readonly Label label;

        public RumourChip(VisualElement root, Action tapped)
        {
            this.root = root;
            icon = root.Q("rumour-icon");
            label = root.Q<Label>("rumour-label");
            root.RegisterCallback<ClickEvent>(_ => tapped());
        }

        public void Show(VillageSnapshot village)
        {
            var rumour = village.MarketDay.Rumour;
            root.EnableInClassList("hidden", rumour == null);
            if (rumour == null) return;
            UiElements.SetIcon(icon, rumour.Crop ?? "basket");
            label.text = rumour.Kind == Rumour.Quiet ? "Empty carts?" : rumour.Kind == Rumour.Lots ? $"Lots of {village.CropOf(rumour.Crop).Many}?" : $"Some {village.CropOf(rumour.Crop).Many}?";
        }

        /// <summary>The rumour in a full sentence.</summary>
        public static string Tell(VillageSnapshot village)
        {
            var rumour = village.MarketDay.Rumour;
            if (rumour.Kind == Rumour.Quiet) return "Rumour: nobody has packed a cart yet.";
            var many = village.CropOf(rumour.Crop).Many;
            return $"Rumour: someone is bringing {(rumour.Kind == Rumour.Lots ? $"a lot of {many}" : many)}. Rumours are sometimes wrong.";
        }
    }
}
