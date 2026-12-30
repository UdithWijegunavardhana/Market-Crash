using System;
using System.Collections.Generic;
using System.Linq;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>The weather now. Tapping it opens a rough forecast for the coming parts of the day.</summary>
    public class WeatherChip
    {
        private readonly VisualElement root;
        private readonly VisualElement icon;
        private readonly Label nowLabel;
        private readonly VisualElement forecast;
        private string shown;

        public WeatherChip(VisualElement root, VisualElement forecast, Action opened)
        {
            this.root = root;
            this.forecast = forecast;
            nowLabel = root.Q<Label>("weather-label");
            icon = root.Q("weather-icon");
            Panel = new ChipPanel(root, forecast, opened);
        }

        public ChipPanel Panel { get; }

        /// <param name="ahead">The current spell and the ones after it.</param>
        /// <param name="now">Server time in ms.</param>
        public void Show(IReadOnlyList<WeatherSpell> ahead, long now)
        {
            root.EnableInClassList("hidden", ahead.Count == 0);
            if (ahead.Count == 0)
            {
                Panel.Close();
                return;
            }
            nowLabel.text = UiText.Title(WeatherText.NameOf(ahead[0].Kind));
            UiElements.SetIcon(icon, WeatherText.IconOf(ahead[0].Kind));
            ShowForecast(Forecast.From(ahead, now, DateTime.Now));
        }

        private void ShowForecast(IReadOnlyList<Forecast.Part> parts)
        {
            var text = string.Join("|", parts.Select(part => $"{part.Name} {part.Words}"));
            if (text == shown) return;
            shown = text;
            forecast.Clear();
            foreach (var part in parts) forecast.Add(BuildCard(part));
        }

        private static VisualElement BuildCard(Forecast.Part part)
        {
            var card = UiElements.Box("chip-card");
            card.Add(UiElements.Text(part.Name, "chip-card-caption"));
            card.Add(UiElements.Icon(WeatherText.IconOf(part.Kind)));
            card.Add(UiElements.Text(part.Words, "chip-card-text"));
            return card;
        }
    }
}
