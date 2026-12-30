using System.Collections.Generic;
using System.Linq;
using MarketCrash.Net;

namespace MarketCrash.UI
{
    /// <summary>Works out what a player wants to be reminded of while the game is closed.</summary>
    public static class ReminderPlan
    {
        public const int Most = 8;

        private const long MinuteMs = 60_000;
        private const int MarketMinutes = 15;
        private const long TogetherMs = 10 * MinuteMs;

        public readonly struct Reminder
        {
            /// <summary>Server time in ms.</summary>
            public readonly long At;
            public readonly string Text;

            public Reminder(long at, string text)
            {
                At = at;
                Text = text;
            }
        }

        /// <summary>The next market, and each crop that is still growing. Crops that ripen close together share one.</summary>
        public static List<Reminder> For(VillageSnapshot village, long now)
        {
            var reminders = CropReminders(village, now);
            var market = village.MarketDay.OpensAt - MarketMinutes * MinuteMs;
            if (market > now) reminders.Add(new Reminder(market, $"The market opens in {MarketMinutes} minutes."));
            return reminders.OrderBy(reminder => reminder.At).Take(Most).ToList();
        }

        private static List<Reminder> CropReminders(VillageSnapshot village, long now)
        {
            var ripening = village.Mine.Plots.Where(plot => plot != null && !plot.IsRipe(now))
                .GroupBy(plot => plot.Crop)
                .Select(plots => (crop: village.CropOf(plots.Key), at: plots.Max(plot => plot.ReadyAt)))
                .OrderBy(ripe => ripe.at);
            var groups = new List<(List<VillageCrop> crops, long at)>();
            foreach (var (crop, at) in ripening)
            {
                if (groups.Count == 0 || at - groups[^1].at > TogetherMs) groups.Add((new List<VillageCrop> { crop }, at));
                else
                {
                    groups[^1].crops.Add(crop);
                    groups[^1] = (groups[^1].crops, at);
                }
            }
            return groups.Select(group => new Reminder(group.at, Ripe(group.crops))).ToList();
        }

        private static string Ripe(IReadOnlyList<VillageCrop> crops)
        {
            var names = crops.Select(crop => crop.Many).ToList();
            var list = names.Count == 1 ? names[0] : $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}";
            return $"Your {list} {(names.Count > 1 || list.EndsWith("s") ? "are" : "is")} ripe.";
        }
    }
}
