// C# mirror of what happens around the market besides selling: deals, looks at carts, the shopkeeper, the shared field,
// festivals, the merchant and what farmers have earned. The source of truth is packages/village/src/protocol.ts.
using System.Collections.Generic;

namespace MarketCrash.Net
{
    /// <summary>What a farmer promises to do at the next market.</summary>
    public class Vow
    {
        public const string Bring = "bring";
        public const string Avoid = "avoid";

        /// <summary>bring or avoid.</summary>
        public string Kind { get; set; }
        public string Crop { get; set; }
    }

    /// <summary>Two farmers promise each other something. Nobody else knows until the market opens.</summary>
    public class Deal
    {
        public int Id { get; set; }
        public string From { get; set; }
        public string To { get; set; }
        /// <summary>What the one who asked promises.</summary>
        public Vow Gives { get; set; }
        public Vow Wants { get; set; }
        public bool Agreed { get; set; }
    }

    public class DealsDone
    {
        /// <summary>When that market opened.</summary>
        public long At { get; set; }
        public List<DoneVow> Vows { get; set; } = new List<DoneVow>();
    }

    public class DoneVow : Vow
    {
        public string Farm { get; set; }
        public string To { get; set; }
        public bool Kept { get; set; }
    }

    /// <summary>One true thing about the cart of a neighbour, as it was when you looked.</summary>
    public class CartHint
    {
        public const string Some = "some";
        public const string Empty = "empty";

        public string Farm { get; set; }
        /// <summary>some, none or empty.</summary>
        public string Kind { get; set; }
        /// <summary>Null when the cart is empty.</summary>
        public string Crop { get; set; }
    }

    /// <summary>Your talk with the shopkeeper before the next market.</summary>
    public class Haggle
    {
        public const string Open = "open";
        public const string Agreed = "agreed";

        public string Crop { get; set; }
        public int Crates { get; set; }
        /// <summary>What he pays for all of them.</summary>
        public int Offer { get; set; }
        /// <summary>How often you asked for more.</summary>
        public int Asked { get; set; }
        /// <summary>open, agreed, or gone when he lost his patience.</summary>
        public string State { get; set; }
        /// <summary>What the crates bring on an ordinary day.</summary>
        public int Usual { get; set; }
    }

    /// <summary>Crates that were sold to the shopkeeper before the market.</summary>
    public class FixedSale
    {
        public string Crop { get; set; }
        public int Crates { get; set; }
        public int Pays { get; set; }
    }

    /// <summary>A market with a rule of its own.</summary>
    public class SpecialDay
    {
        public string Kind { get; set; }
        public string Name { get; set; }
        public string Text { get; set; }
        /// <summary>Only for the next one.</summary>
        public long OpensAt { get; set; }
    }

    public class ColdStore
    {
        /// <summary>Crates that fit in.</summary>
        public int Room { get; set; }
        /// <summary>Coins for each crate and day.</summary>
        public int Rent { get; set; }
    }

    /// <summary>Farm ids of who has a job this week.</summary>
    public class Jobs
    {
        public string Mayor { get; set; }
        public string Watcher { get; set; }
    }

    /// <summary>One crop that the whole village grows together.</summary>
    public class SharedField
    {
        /// <summary>Null while nothing grows there.</summary>
        public string Crop { get; set; }
        public long PlantedAt { get; set; }
        public long ReadyAt { get; set; }
        /// <summary>Until when rows can be added.</summary>
        public long SowingEndsAt { get; set; }
        public int Rows { get; set; }
        public int MostRows { get; set; }
        /// <summary>Rows you may still plant.</summary>
        public int Yours { get; set; }
        /// <summary>Whether you watered it since the last market.</summary>
        public bool Watered { get; set; }
        /// <summary>Crates by farm, as it stands.</summary>
        public Dictionary<string, int> Shares { get; set; } = new Dictionary<string, int>();

        public bool IsRipe(long now) => Crop != null && now >= ReadyAt;

        public float Progress(long now) => Crop == null ? 0f : IsRipe(now) ? 1f : System.Math.Max(0f, (float)(now - PlantedAt) / (ReadyAt - PlantedAt));
    }

    /// <summary>The last days of a season, when the village decorates the square and votes for the best farm.</summary>
    public class Festival
    {
        public long StartsAt { get; set; }
        public long EndsAt { get; set; }
        public bool IsOn { get; set; }
        /// <summary>Crates of food.</summary>
        public int Got { get; set; }
        public int Wants { get; set; }
        /// <summary>How far the square is decorated, from 0 to Stages.</summary>
        public int Stage { get; set; }
        public int Stages { get; set; }
        /// <summary>Farm id you voted for, or null.</summary>
        public string Vote { get; set; }
        /// <summary>Coins for the best farm.</summary>
        public int Prize { get; set; }
        /// <summary>Coins for everyone when there is enough food.</summary>
        public int FeastPrize { get; set; }
        /// <summary>Who won the last one, or null.</summary>
        public FestivalResult Last { get; set; }
    }

    public class FestivalResult
    {
        public List<string> Winners { get; set; } = new List<string>();
        public int Votes { get; set; }
    }

    /// <summary>What the travelling merchant has with him.</summary>
    public class Merchant
    {
        public long LeavesAt { get; set; }
        public string Crop { get; set; }
        /// <summary>For one packet.</summary>
        public int Price { get; set; }
        public int Seeds { get; set; }
        /// <summary>How many times more crates a giant plant gives.</summary>
        public int Times { get; set; }
        /// <summary>Packets that are left.</summary>
        public int Left { get; set; }
        /// <summary>Whether you have yours.</summary>
        public bool Bought { get; set; }
    }

    /// <summary>Something a farmer can earn. Each one is a title too.</summary>
    public class Badge
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string How { get; set; }
        public int Needs { get; set; }
        public int Done { get; set; }
        /// <summary>Id of the hat it opens, or null.</summary>
        public string Hat { get; set; }

        public bool IsEarned => Done >= Needs;
    }

    public class HatOffer
    {
        public const string Straw = "straw";

        public string Id { get; set; }
        public string Name { get; set; }
    }
}
