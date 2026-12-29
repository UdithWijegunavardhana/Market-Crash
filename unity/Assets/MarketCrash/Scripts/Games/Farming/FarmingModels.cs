// C# mirror of FarmingView (packages/farming/src/index.ts) and the types in packages/farming/src/rules.ts.
// The server sends these as RoomSnapshot.Game while gameId == "farming". See docs/protocol.md.
using System.Collections.Generic;

namespace MarketCrash.Games.Farming
{
    public static class Crops
    {
        public const string Beans = "beans";
        public const string Carrot = "carrot";
        public const string Rice = "rice";
        public const string Tomato = "tomato";
        public const string Chili = "chili";
        public const string Pumpkin = "pumpkin";
    }

    public static class Stages
    {
        public const string Talk = "talk";
        public const string Plant = "plant";
        public const string Harvest = "harvest";
        public const string End = "end";
    }

    public class FarmingConfig
    {
        public int Seasons { get; set; } = 10;
        public int TalkSeconds { get; set; } = 20;
        public int PlantSeconds { get; set; } = 40;
        public int HarvestSeconds { get; set; } = 15;
    }

    /// <summary>Sent with game:move during the "plant" stage.</summary>
    public class PlantMove
    {
        /// <summary>Plots per crop id, for example { "carrot": 2, "rice": 1 }.</summary>
        public Dictionary<string, int> Plant { get; set; } = new Dictionary<string, int>();
        /// <summary>Extra plots to buy now. They are ready next season.</summary>
        public int BuyLand { get; set; }
    }

    public class FarmingView
    {
        public int Season { get; set; }
        public int Seasons { get; set; }
        public string Stage { get; set; }
        public List<CropDef> Crops { get; set; } = new List<CropDef>();
        public MarketEvent Forecast { get; set; }
        public List<Standing> Standings { get; set; } = new List<Standing>();
        /// <summary>Most recent harvest first.</summary>
        public List<HarvestReport> History { get; set; } = new List<HarvestReport>();
        /// <summary>Null for spectators.</summary>
        public FarmerSelf Me { get; set; }
    }

    public class CropDef
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Emoji { get; set; }
        public int SeedCost { get; set; }
        public int BasePrice { get; set; }
    }

    public class MarketEvent
    {
        /// <summary>festival, export, drought, pests, bumper, calm or storm.</summary>
        public string Kind { get; set; }
        /// <summary>Null when the event affects every crop.</summary>
        public string Crop { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public double? PriceFactor { get; set; }
        public double? YieldFactor { get; set; }
    }

    public class Standing
    {
        public string PlayerId { get; set; }
        public string Name { get; set; }
        public int Money { get; set; }
        public int Plots { get; set; }
        public int NetWorth { get; set; }
    }

    public class FarmerSelf
    {
        public int Money { get; set; }
        public int Plots { get; set; }
        /// <summary>Price of the next plot.</summary>
        public int LandPrice { get; set; }
        public int MaxPlots { get; set; }
        /// <summary>What each plot counts for in net worth.</summary>
        public int LandValue { get; set; }
    }

    public class HarvestReport
    {
        public int Season { get; set; }
        /// <summary>Final sale price per plot, by crop id.</summary>
        public Dictionary<string, int> Prices { get; set; } = new Dictionary<string, int>();
        /// <summary>Plots planted per crop across the whole village.</summary>
        public Dictionary<string, int> Supply { get; set; } = new Dictionary<string, int>();
        public MarketEvent Forecast { get; set; }
        public MarketEvent Surprise { get; set; }
        public List<FarmerHarvest> Farmers { get; set; } = new List<FarmerHarvest>();
    }

    public class FarmerHarvest
    {
        public string PlayerId { get; set; }
        public Dictionary<string, int> Plant { get; set; } = new Dictionary<string, int>();
        public int LandBought { get; set; }
        public int SeedCost { get; set; }
        public int LandCost { get; set; }
        public int Revenue { get; set; }
        public int Profit { get; set; }
        public int Grant { get; set; }
    }
}
