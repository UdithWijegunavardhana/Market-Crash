using System;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>A small panel that drops down under a chip. Tapping the chip opens and closes it, tapping the panel closes it.</summary>
    public class ChipPanel
    {
        private readonly VisualElement panel;

        public ChipPanel(VisualElement chip, VisualElement panel, Action opened)
        {
            this.panel = panel;
            chip.RegisterCallback<ClickEvent>(_ =>
            {
                var open = IsOpen;
                opened();
                panel.EnableInClassList("hidden", open);
            });
            panel.RegisterCallback<ClickEvent>(_ => Close());
        }

        private bool IsOpen => !panel.ClassListContains("hidden");

        public void Close() => panel.AddToClassList("hidden");
    }
}
