using System;
using System.Collections.Generic;
using System.Linq;
using MarketCrash.Net;

namespace MarketCrash.UI
{
    /// <summary>Turns the exact weather ahead into a rough forecast: a few parts of the day, each with its likely weather.</summary>
    public static class Forecast
    {
        public const int Parts = 4;

        private const float LikelyShare = 0.6f;
        private const int UsualWeight = 1;
        private const int HarshWeight = 2;
        private const int HoursPerName = 3;

        private static readonly string[] Names = { "Midnight", "Dawn", "Morning", "Late morning", "Afternoon", "Late afternoon", "Evening", "Night" };

        public readonly struct Part
        {
            public Part(string name, string kind, bool likely)
            {
                Name = name;
                Kind = kind;
                Likely = likely;
            }

            /// <summary>Part of the day, such as "Evening".</summary>
            public string Name { get; }
            public string Kind { get; }
            public bool Likely { get; }
            public string Words => Likely ? $"{UiText.Title(WeatherText.NameOf(Kind))} likely" : $"Maybe {WeatherText.NameOf(Kind)}";
        }

        /// <param name="ahead">The current spell and the ones after it, at least one.</param>
        /// <param name="now">Server time in ms.</param>
        /// <param name="clock">The player's own time of day, which names the parts.</param>
        public static List<Part> From(IReadOnlyList<WeatherSpell> ahead, long now, DateTime clock)
        {
            var length = Math.Max(1, (ahead[ahead.Count - 1].Until - now) / Parts);
            var firstName = clock.AddMilliseconds(length / 2).Hour / HoursPerName;
            return Enumerable.Range(0, Parts)
                .Select(index => Summarize(ahead, now + index * length, length, Names[(firstName + index) % Names.Length]))
                .ToList();
        }

        /// <summary>The kind that fills most of the time. Storms and heat count double, because they can hurt crops.</summary>
        private static Part Summarize(IReadOnlyList<WeatherSpell> ahead, long from, long length, string name)
        {
            var main = ahead
                .GroupBy(spell => spell.Kind, spell => Math.Max(0, Math.Min(spell.Until, from + length) - Math.Max(spell.From, from)))
                .Select(kind => (Kind: kind.Key, Time: kind.Sum()))
                .OrderByDescending(kind => kind.Time * WeightOf(kind.Kind))
                .First();
            return new Part(name, main.Kind, main.Time >= length * LikelyShare);
        }

        private static int WeightOf(string kind) => kind == "storm" || kind == "heat" ? HarshWeight : UsualWeight;
    }
}
