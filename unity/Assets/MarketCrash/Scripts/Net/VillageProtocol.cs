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
        public const string Upgrade = "village:upgrade";
        public const string BuyAnimal = "village:buyAnimal";
        public const string SellAnimal = "village:sellAnimal";
        public const string Collect = "village:collect";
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
        /// <summary>The weather now and in the next hours, as of ServerTime.</summary>
        public List<WeatherSpell> Weather { get; set; } = new List<WeatherSpell>();
        public List<VillageCrop> Crops { get; set; } = new List<VillageCrop>();
        public VillageShop Shop { get; set; } = new VillageShop();
        public List<VillageFarm> Farms { get; set; } = new List<VillageFarm>();

        /// <summary>The spell going on now, then the ones after it.</summary>
        public List<WeatherSpell> WeatherFrom(long now) => Weather.Where(spell => spell.Until > now).ToList();

        public VillageFarm Mine => Farms.First(farm => farm.Id == You);

        /// <summary>Your farm, then the neighbours in the order they settled.</summary>
        public List<VillageFarm> MineFirst => Farms.OrderBy(farm => farm.Id == You ? 0 : 1).ToList();
    }

    public class WeatherSpell
    {
        /// <summary>sunny, cloudy, rain, storm or heat.</summary>
        public string Kind { get; set; }
        public long From { get; set; }
        public long Until { get; set; }
    }

    public class VillageCrop
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public int SeedCost { get; set; }
        /// <summary>With the bonus of your house.</summary>
        public int Price { get; set; }
        /// <summary>From seed to harvest in ordinary weather, with your tools.</summary>
        public int GrowMinutes { get; set; }
        /// <summary>The same for a seed planted now, in the weather to come.</summary>
        public int GrowMinutesNow { get; set; }
        /// <summary>Growing speed by kind of weather, 1 is ordinary.</summary>
        public Dictionary<string, float> Growth { get; set; } = new Dictionary<string, float>();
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
        public Estate Estate { get; set; } = new Estate();
    }

    /// <summary>What a farmer has built and bought. Level 0 is nothing built.</summary>
    public class Estate
    {
        public int House { get; set; } = 1;
        public int Tools { get; set; }
        public int Barn { get; set; }
        public List<Animal> Animals { get; set; } = new List<Animal>();

        /// <param name="upgradeId">An UpgradeOffer.Id.</param>
        public int LevelOf(string upgradeId) => upgradeId switch { "house" => House, "tools" => Tools, "barn" => Barn, _ => 0 };

        public int CountOf(string animalKind) => Animals.Count(animal => animal.Kind == animalKind);
    }

    public class Animal
    {
        public string Kind { get; set; }
        public long Since { get; set; }
        public long ReadyAt { get; set; }

        public bool IsReady(long now) => now >= ReadyAt;
    }

    public class VillageShop
    {
        public List<UpgradeOffer> Upgrades { get; set; } = new List<UpgradeOffer>();
        public List<AnimalOffer> Animals { get; set; } = new List<AnimalOffer>();
    }

    public class UpgradeOffer
    {
        public string Id { get; set; }
        public string Name { get; set; }
        /// <summary>In the order they are bought.</summary>
        public List<UpgradeLevel> Levels { get; set; } = new List<UpgradeLevel>();
    }

    public class UpgradeLevel
    {
        public string Name { get; set; }
        public int Price { get; set; }
        public string Perk { get; set; }
    }

    public class AnimalOffer
    {
        public string Kind { get; set; }
        public string Name { get; set; }
        public int Price { get; set; }
        /// <summary>What you get when you sell one.</summary>
        public int Refund { get; set; }
        public string Product { get; set; }
        public int ProductPrice { get; set; }
        /// <summary>Time to make one product.</summary>
        public int Minutes { get; set; }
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
