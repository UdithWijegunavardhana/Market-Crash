using System;
using System.Collections.Generic;
using System.Linq;
using MarketCrash.Net;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>The weather now and next in one line. Tapping it opens and closes the forecast.</summary>
    public class WeatherChip
    {
        private readonly VisualElement root;
        private readonly VisualElement icon;
        private readonly Label nowLabel;
        private readonly VisualElement forecast;
        private long shownUntil;

        public WeatherChip(VisualElement root)
        {
            this.root = root;
            nowLabel = root.Q<Label>("weather-label");
            icon = root.Q("weather-icon");
            forecast = root.Q("forecast");
            root.RegisterCallback<ClickEvent>(_ => forecast.ToggleInClassList("hidden"));
        }

        /// <param name="ahead">The current spell and the ones after it.</param>
        /// <param name="now">Server time in ms.</param>
        public void Show(IReadOnlyList<WeatherSpell> ahead, long now)
        {
            root.EnableInClassList("hidden", ahead.Count == 0);
            if (ahead.Count == 0) return;
            var left = UiText.Duration(Mathf.Max(0, Mathf.CeilToInt((ahead[0].Until - now) / 1000f)));
            nowLabel.text = ahead.Count == 1 ? UiText.Title(ahead[0].Kind) : $"{UiText.Title(ahead[0].Kind)} {left}, then {ahead[1].Kind}";
            UiElements.SetIcon(icon, ahead[0].Kind);
            if (ahead[0].Until == shownUntil) return;
            shownUntil = ahead[0].Until;
            forecast.Clear();
            foreach (var spell in ahead.Skip(1)) forecast.Add(BuildRow(spell, now));
        }

        private static VisualElement BuildRow(WeatherSpell spell, long now)
        {
            var row = UiElements.Box("row", "weather-row");
            row.Add(UiElements.Icon(spell.Kind));
            row.Add(UiElements.Text($"{ClockTime(spell.From - now)}  {UiText.Title(spell.Kind)}", "weather-text"));
            return row;
        }

        private static string ClockTime(long msFromNow) => DateTime.Now.AddMilliseconds(msFromNow).ToString("HH:mm");
    }
}
