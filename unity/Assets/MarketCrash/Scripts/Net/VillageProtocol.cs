// C# mirror of packages/village/src/protocol.ts: the long-term village, where farms are saved and crops grow in
// real time. See docs/protocol.md.
using System.Collections.Generic;
using System.Linq;

namespace MarketCrash.Net
{
    public static class VillageEvents
    {
        public const string Found = "village:found";
        public const string Join = "village:join";
        public const string Open = "village:open";
        public const string Close = "village:close";
        public const string Plant = "village:plant";
        public const string Harvest = "village:harvest";
        public const string BuyLand = "village:buyLand";
        /// <summary>Server to client.</summary>
        public const string State = "village:state";
    }

    /// <summary>The key is the only way back to the farm.</summary>
    public class FarmKey
    {
        public string Code { get; set; }
        public string FarmId { get; set; }
        public string Key { get; set; }
    }

    public class VillageSnapshot
    {
        public long ServerTime { get; set; }
        public string Code { get; set; }
        public string You { get; set; }
        public int MaxPlots { get; set; }
        public List<VillageCrop> Crops { get; set; } = new List<VillageCrop>();
        public List<VillageFarm> Farms { get; set; } = new List<VillageFarm>();

        public VillageFarm Mine => Farms.First(farm => farm.Id == You);

        /// <summary>Your farm, then the neighbours in the order they settled.</summary>
        public List<VillageFarm> MineFirst => Farms.OrderBy(farm => farm.Id == You ? 0 : 1).ToList();
    }

    public class VillageCrop
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public int SeedCost { get; set; }
        public int Price { get; set; }
        public int GrowMinutes { get; set; }
    }

    public class VillageFarm
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public bool Online { get; set; }
        public int Coins { get; set; }
        /// <summary>One entry per owned plot, null when nothing is planted.</summary>
        public List<Planting> Plots { get; set; } = new List<Planting>();
        /// <summary>Price of the next plot, or null when the farm is full size.</summary>
        public int? LandPrice { get; set; }
    }

    public class Planting
    {
        public string Crop { get; set; }
        public long PlantedAt { get; set; }
        public long ReadyAt { get; set; }

        public bool IsRipe(long now) => now >= ReadyAt;

        /// <summary>From 0 when planted to 1 when ripe.</summary>
        public float Progress(long now) =>
            IsRipe(now) ? 1f : System.Math.Max(0f, (float)(now - PlantedAt) / (ReadyAt - PlantedAt));
    }
}
