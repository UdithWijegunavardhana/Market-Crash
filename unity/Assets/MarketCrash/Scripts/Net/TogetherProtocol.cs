// C# mirror of what farmers in one village share: rumours, talk, the ranking, goals and offers. The source of truth is
// packages/village/src/protocol.ts.
using System.Collections.Generic;

namespace MarketCrash.Net
{
    /// <summary>What people say about the carts.</summary>
    public class Rumour
    {
        public const string Lots = "lots";
        public const string Quiet = "quiet";

        /// <summary>lots, some, or quiet when nobody has packed a cart.</summary>
        public string Kind { get; set; }
        /// <summary>Null when quiet.</summary>
        public string Crop { get; set; }
    }

    public class ReadyLine
    {
        public const string CropPlace = "{crop}";

        public string Id { get; set; }
        /// <summary>Has CropPlace where a crop goes.</summary>
        public string Text { get; set; }

        public bool NeedsCrop => Text.Contains(CropPlace);

        public string About(VillageCrop crop) => Text.Replace(CropPlace, crop.Many);
    }

    public class Message
    {
        public int Id { get; set; }
        /// <summary>Who said it.</summary>
        public string Farm { get; set; }
        public string Text { get; set; }
        public long At { get; set; }
    }

    public class Ranking
    {
        /// <summary>When the week ends.</summary>
        public long EndsAt { get; set; }
        /// <summary>Who won the last week, or null.</summary>
        public Champion Champion { get; set; }
    }

    public class Champion
    {
        public string Farm { get; set; }
        public int Earned { get; set; }
    }

    /// <summary>What the village builds or celebrates together.</summary>
    public class Goal
    {
        public string Project { get; set; }
        public string Name { get; set; }
        /// <summary>How many were reached before.</summary>
        public int Number { get; set; }
        public List<GoalItem> Wants { get; set; } = new List<GoalItem>();
        /// <summary>Crates by farm.</summary>
        public Dictionary<string, int> Helpers { get; set; } = new Dictionary<string, int>();
        /// <summary>For every farm, when all crates are there.</summary>
        public int Pays { get; set; }
        public int Xp { get; set; }
    }

    public class GoalItem
    {
        public string Crop { get; set; }
        public int Crates { get; set; }
        public int Got { get; set; }

        public int Missing => Crates - Got;
    }

    /// <summary>Crates that one farmer offers another.</summary>
    public class Offer
    {
        public int Id { get; set; }
        public string From { get; set; }
        public string To { get; set; }
        public string Crop { get; set; }
        public int Crates { get; set; }
        /// <summary>For all of them. 0 is a gift.</summary>
        public int Price { get; set; }
    }
}
