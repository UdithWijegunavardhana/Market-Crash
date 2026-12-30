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

    /// <summary>Four weeks in which some crops grow faster, with a ranking of their own.</summary>
    public class Season
    {
        /// <summary>spring, summer, autumn or winter.</summary>
        public string Id { get; set; }
        public string Name { get; set; }
        public long EndsAt { get; set; }
        public List<string> Crops { get; set; } = new List<string>();
        /// <summary>Coins for the best farm.</summary>
        public int Prize { get; set; }
        /// <summary>Who won the last season, or null.</summary>
        public Champion Champion { get; set; }
    }

    /// <summary>This week against another village, in average coins of a farm.</summary>
    public class Contest : ContestScore
    {
        /// <summary>For every farm of the village that wins.</summary>
        public int Prize { get; set; }
        /// <summary>How the last one ended, or null.</summary>
        public ContestScore Last { get; set; }
    }

    public class ContestScore
    {
        /// <summary>Name of the other village. Null while there is none.</summary>
        public string Rival { get; set; }
        public int Ours { get; set; }
        public int Theirs { get; set; }
    }

    /// <summary>One crop that the town needs a lot of.</summary>
    public class TownOrder
    {
        public string Crop { get; set; }
        public int Crates { get; set; }
        public int Got { get; set; }
        /// <summary>What you brought.</summary>
        public int Mine { get; set; }
        /// <summary>For each crate, at once.</summary>
        public int Pays { get; set; }
        /// <summary>More for each crate, if all of them come in time.</summary>
        public int Bonus { get; set; }
        public long EndsAt { get; set; }

        public bool IsDone => Got >= Crates;
    }

    public class MarketStory
    {
        public long At { get; set; }
        public List<string> Lines { get; set; } = new List<string>();
    }
}
