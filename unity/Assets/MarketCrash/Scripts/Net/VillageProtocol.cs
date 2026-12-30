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
        public const string Sell = "village:sell";
        public const string LoadCart = "village:loadCart";
        public const string Deliver = "village:deliver";
        public const string Decline = "village:decline";
        public const string Say = "village:say";
        public const string Help = "village:help";
        public const string Offer = "village:offer";
        public const string AnswerOffer = "village:answerOffer";
        public const string TakeBackOffer = "village:takeBackOffer";
        public const string Guess = "village:guess";
        public const string Water = "village:water";
        public const string Supply = "village:supply";
        public const string ProposeDeal = "village:proposeDeal";
        public const string AnswerDeal = "village:answerDeal";
        public const string TakeBackDeal = "village:takeBackDeal";
        public const string Spy = "village:spy";
        public const string Haggle = "village:haggle";
        public const string AskPrice = "village:askPrice";
        public const string Cool = "village:cool";
        public const string ChooseWanted = "village:chooseWanted";
        public const string PlantRow = "village:plantRow";
        public const string WaterField = "village:waterField";
        public const string HarvestField = "village:harvestField";
        public const string BringFood = "village:bringFood";
        public const string Vote = "village:vote";
        public const string BuySeeds = "village:buySeeds";
        public const string Wear = "village:wear";
        public const string Remove = "village:remove";
        /// <summary>Server to client. Null when the founder has sent you away.</summary>
        public const string State = "village:state";
    }

    /// <summary>Without an account, the key is the only way back to the farm. With one it is null.</summary>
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
        /// <summary>What other villages know it by.</summary>
        public string Name { get; set; }
        /// <summary>The farm of who made the village, and may send others away.</summary>
        public string Founder { get; set; }
        public string You { get; set; }
        public int MaxPlots { get; set; }
        /// <summary>Whether crops are only sold on market days and to customers, as in a village made to play with friends.</summary>
        public bool MarketOnly { get; set; }
        /// <summary>The weather now and in the next hours, as of ServerTime.</summary>
        public List<WeatherSpell> Weather { get; set; } = new List<WeatherSpell>();
        public List<VillageCrop> Crops { get; set; } = new List<VillageCrop>();
        public VillageShop Shop { get; set; } = new VillageShop();
        public MarketDay MarketDay { get; set; } = new MarketDay();
        /// <summary>What only you may know about your farm.</summary>
        public OwnFarm Own { get; set; } = new OwnFarm();
        public List<VillageFarm> Farms { get; set; } = new List<VillageFarm>();
        /// <summary>Everything a farmer can say.</summary>
        public List<ReadyLine> Lines { get; set; } = new List<ReadyLine>();
        /// <summary>What was said last, oldest first.</summary>
        public List<Message> Messages { get; set; } = new List<Message>();
        public Ranking Ranking { get; set; } = new Ranking();
        public Goal Goal { get; set; } = new Goal();
        public Season Season { get; set; } = new Season();
        /// <summary>Null for a village that cannot take part.</summary>
        public Contest Contest { get; set; }
        public TownOrder TownOrder { get; set; } = new TownOrder();
        /// <summary>Of the last market days, newest first.</summary>
        public List<MarketStory> Stories { get; set; } = new List<MarketStory>();
        /// <summary>How the deals of the last market with any ended, or null.</summary>
        public DealsDone DealsDone { get; set; }
        public ColdStore ColdStore { get; set; } = new ColdStore();
        /// <summary>Every hat there is.</summary>
        public List<HatOffer> Hats { get; set; } = new List<HatOffer>();
        /// <summary>Null for somebody alone, like the field and the festival.</summary>
        public Jobs Jobs { get; set; }
        public SharedField Field { get; set; }
        public Festival Festival { get; set; }
        /// <summary>Null unless he is here now.</summary>
        public Merchant Merchant { get; set; }

        /// <summary>The spell going on now, then the ones after it.</summary>
        public List<WeatherSpell> WeatherFrom(long now) => Weather.Where(spell => spell.Until > now).ToList();

        /// <summary>The crop that makes the soil better for the next one.</summary>
        public const string SoilFeeder = "beans";

        public VillageCrop CropOf(string id) => Crops.First(crop => crop.Id == id);

        /// <summary>What an animal makes, such as "Eggs".</summary>
        public string ProductOf(Animal animal)
        {
            var product = Shop.Animals.First(offer => offer.Kind == animal.Kind).Product;
            return char.ToUpperInvariant(product[0]) + product.Substring(1);
        }

        public VillageFarm Mine => Farms.First(farm => farm.Id == You);

        public bool IsFounder => You == Founder;

        public string NameOf(string farmId) => Farms.First(farm => farm.Id == farmId).Name;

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
        /// <summary>Such as "carrots", for the middle of a sentence.</summary>
        public string Many { get; set; }
        /// <summary>Farmer level that may plant it.</summary>
        public int Level { get; set; }
        public int SeedCost { get; set; }
        /// <summary>For your next crate, with the bonus of your house.</summary>
        public int Price { get; set; }
        /// <summary>The same on an ordinary day.</summary>
        public int UsualPrice { get; set; }
        /// <summary>For all crates in your store, sold at once.</summary>
        public int StoreWorth { get; set; }
        /// <summary>Per harvest on fresh soil.</summary>
        public int Crates { get; set; }
        /// <summary>How often one planting can be harvested.</summary>
        public int Pickings { get; set; } = 1;
        /// <summary>From one harvest to the next, in ordinary weather with your tools.</summary>
        public int RegrowMinutes { get; set; }
        /// <summary>From seed to harvest in ordinary weather, with your tools.</summary>
        public int GrowMinutes { get; set; }
        /// <summary>The same for a seed planted now, in the weather to come.</summary>
        public int GrowMinutesNow { get; set; }
        /// <summary>Growing speed by kind of weather, 1 is ordinary.</summary>
        public Dictionary<string, float> Growth { get; set; } = new Dictionary<string, float>();
    }

    public class OwnFarm
    {
        public int Coins { get; set; }
        public int Xp { get; set; }
        /// <summary>Experience at which your level began.</summary>
        public int LevelXp { get; set; }
        public int NextLevelXp { get; set; }
        /// <summary>Crates by crop.</summary>
        public Dictionary<string, int> Store { get; set; } = new Dictionary<string, int>();
        /// <summary>Crates that fit in all.</summary>
        public int StoreRoom { get; set; }
        /// <summary>Crates on the cart for the next market day.</summary>
        public Dictionary<string, int> Cart { get; set; } = new Dictionary<string, int>();
        /// <summary>The crop you think most crates will come of, or null.</summary>
        public string Guess { get; set; }
        /// <summary>Seeds that still cost you half.</summary>
        public int StarterSeeds { get; set; }
        /// <summary>What each plot grew last, null for nothing yet.</summary>
        public List<string> Soil { get; set; } = new List<string>();
        public List<Order> Orders { get; set; } = new List<Order>();
        /// <summary>Offers to you and from you.</summary>
        public List<Offer> Offers { get; set; } = new List<Offer>();

        /// <summary>Deals with you that are open or agreed.</summary>
        public List<Deal> Deals { get; set; } = new List<Deal>();
        /// <summary>What you found out about carts since the last market.</summary>
        public List<CartHint> Hints { get; set; } = new List<CartHint>();
        /// <summary>How often somebody looked at your cart since the last market.</summary>
        public int SpiedOn { get; set; }
        /// <summary>Your talk with the shopkeeper, or null.</summary>
        public Haggle Haggle { get; set; }
        /// <summary>Crates in the cold store.</summary>
        public Dictionary<string, int> Cold { get; set; } = new Dictionary<string, int>();
        /// <summary>Seeds from the merchant, by crop.</summary>
        public Dictionary<string, int> GiantSeeds { get; set; } = new Dictionary<string, int>();
        /// <summary>What you as the mayor picked for the market after the next one, or null.</summary>
        public string NextWanted { get; set; }
        public List<Badge> Badges { get; set; } = new List<Badge>();
        /// <summary>Id of the badge you show, or null.</summary>
        public string Title { get; set; }
        /// <summary>Ids of the hats you may wear.</summary>
        public List<string> Hats { get; set; } = new List<string>();

        public int Cooled => Cold.Values.Sum();

        public int ColdCratesOf(string cropId) => Cold.TryGetValue(cropId, out var crates) ? crates : 0;

        public int GiantSeedsOf(string cropId) => GiantSeeds.TryGetValue(cropId, out var seeds) ? seeds : 0;

        public int Stored => Store.Values.Sum();

        public int Loaded => Cart.Values.Sum();

        /// <summary>How far you are through your level, from 0 to 1.</summary>
        public float LevelProgress => NextLevelXp > LevelXp ? System.Math.Min(1f, (float)(Xp - LevelXp) / (NextLevelXp - LevelXp)) : 1f;

        public int CratesOf(string cropId) => Store.TryGetValue(cropId, out var crates) ? crates : 0;

        public bool CanFill(Order order, long now) => order.IsOpen(now) && order.Wants.All(want => CratesOf(want.Crop) >= want.Crates);
    }

    /// <summary>The next market day, when the carts of all farms are sold together.</summary>
    public class MarketDay
    {
        public long OpensAt { get; set; }
        /// <summary>The crop that the town buys twice as much of.</summary>
        public string Wanted { get; set; }
        /// <summary>Crates of any other crop that sell at the usual price, all carts together.</summary>
        public int Demand { get; set; }
        public int CartRoom { get; set; }
        /// <summary>From half an hour before the market opens, otherwise null. Sometimes wrong.</summary>
        public Rumour Rumour { get; set; }
        /// <summary>The last one that anybody came to, or null.</summary>
        public MarketDayReport Last { get; set; }
        /// <summary>Coins for a right guess.</summary>
        public int GuessPrize { get; set; }
        /// <summary>What is different this time, or null.</summary>
        public SpecialDay Special { get; set; }
        /// <summary>The next special market, from a day before it, or null.</summary>
        public SpecialDay NextSpecial { get; set; }
        /// <summary>Crates that count as bringing a crop, for a deal.</summary>
        public int DealCrates { get; set; }
        /// <summary>Coins for a look at a cart.</summary>
        public int SpyPrice { get; set; }
    }

    public class MarketDayReport
    {
        /// <summary>Counts up from market to market.</summary>
        public int Day { get; set; }
        public string Wanted { get; set; }
        /// <summary>Only crops that somebody brought.</summary>
        public List<CropSale> Crops { get; set; } = new List<CropSale>();
        public List<CartSale> Farms { get; set; } = new List<CartSale>();
        /// <summary>The carts in the order they came, the best sale last. Empty on old reports.</summary>
        public List<CartArrival> Arrivals { get; set; } = new List<CartArrival>();

        /// <summary>Who earned most, or null when nobody sold anything.</summary>
        public CartSale Best => Farms.Where(farm => farm.Cart.Count > 0).OrderByDescending(farm => farm.Earned).FirstOrDefault();
    }

    public class CropSale
    {
        public string Crop { get; set; }
        /// <summary>From all carts together.</summary>
        public int Crates { get; set; }
        public int Price { get; set; }
        public int UsualPrice { get; set; }
    }

    public class CartArrival
    {
        public string Farm { get; set; }
    }

    public class MarketGuess
    {
        public string Crop { get; set; }
        public bool Right { get; set; }
    }

    public class CartSale
    {
        /// <summary>The farm.</summary>
        public string Id { get; set; }
        public string Name { get; set; }
        public Dictionary<string, int> Cart { get; set; } = new Dictionary<string, int>();
        public int Earned { get; set; }
        /// <summary>Null for who did not guess.</summary>
        public MarketGuess Guessed { get; set; }
        /// <summary>What the shopkeeper had promised to buy, or null.</summary>
        public FixedSale Fixed { get; set; }
    }

    /// <summary>A customer who wants crops from your store.</summary>
    public class Order
    {
        public int Id { get; set; }
        public string Customer { get; set; }
        public List<OrderItem> Wants { get; set; } = new List<OrderItem>();
        public int Pays { get; set; }
        public int Xp { get; set; }
        /// <summary>When the customer comes by.</summary>
        public long From { get; set; }

        public bool IsOpen(long now) => now >= From;
    }

    public class OrderItem
    {
        public string Crop { get; set; }
        public int Crates { get; set; }
    }

    public class VillageFarm
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public bool Online { get; set; }
        public int Level { get; set; } = 1;
        /// <summary>Whether there is anything on the cart for the next market day.</summary>
        public bool Coming { get; set; }
        /// <summary>Coins from the market days of this week.</summary>
        public int WeekEarned { get; set; }
        /// <summary>Weeks in which this farm earned most.</summary>
        public int Trophies { get; set; }
        /// <summary>Coins from the market days of this season.</summary>
        public int SeasonEarned { get; set; }
        /// <summary>Seasons in which this farm earned most.</summary>
        public int Crowns { get; set; }
        /// <summary>What the farmer chose to show, or null.</summary>
        public string Title { get; set; }
        /// <summary>Id of the hat, or null for the straw hat.</summary>
        public string Hat { get; set; }
        /// <summary>Names of the badges.</summary>
        public List<string> Badges { get; set; } = new List<string>();
        /// <summary>Promises of secret deals.</summary>
        public int Kept { get; set; }
        public int Broken { get; set; }
        /// <summary>Whether you watered there since the last market.</summary>
        public bool Watered { get; set; }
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
        /// <summary>Stands for a neighbour's crop, which is secret.</summary>
        public const string Covered = "covered";

        private const float RegrowsFrom = 0.6f;

        public string Crop { get; set; }
        /// <summary>When it was planted, or last harvested.</summary>
        public long PlantedAt { get; set; }
        public long ReadyAt { get; set; }
        public int Crates { get; set; } = 4;
        /// <summary>How often it has been harvested already.</summary>
        public int Picked { get; set; }
        /// <summary>From a seed of the merchant.</summary>
        public bool Giant { get; set; }

        public bool IsCovered => Crop == Covered;

        public bool IsRipe(long now) => !IsCovered && now >= ReadyAt;

        /// <summary>From 0 when planted to 1 when ripe. A plant that bears again only grows new fruit.</summary>
        public float Progress(long now)
        {
            if (IsRipe(now)) return 1f;
            var start = Picked > 0 ? RegrowsFrom : 0f;
            var passed = IsCovered ? 0f : System.Math.Max(0f, (float)(now - PlantedAt) / (ReadyAt - PlantedAt));
            return start + (1f - start) * passed;
        }
    }
}
