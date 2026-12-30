using System.Linq;
using System.Threading.Tasks;
using MarketCrash.Audio;
using MarketCrash.Net;
using MarketCrash.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>
    /// Your saved farm. Tap a bare plot to plant and a ripe one to harvest, sell on the market or to customers, spend
    /// your coins in the shop, and look at the neighbours' farms. Crops grow in real time, also while the app is closed.
    /// </summary>
    public class VillageScreen : RoomScreen, IVillageDesk
    {
        private const float RefreshSeconds = 0.5f;
        private const float MessageSeconds = 4f;
        private const float CelebrateSeconds = 6f;
        private const int NoLevel = 0;

        private Label coinsLabel;
        private Label plotsLabel;
        private Label levelLabel;
        private Label visitLabel;
        private Label hintLabel;
        private VisualElement coinsPill;
        private VisualElement levelTrack;
        private VisualElement levelBar;
        private VisualElement chips;
        private VisualElement visitRow;
        private VisualElement sheet;
        private VisualElement ownTools;
        private VisualElement neighbourTools;
        private Button waterButton;
        private Button spyButton;
        private WeatherChip weather;
        private StoreChip store;
        private RumourChip rumour;
        private SpecialChip special;
        private TogetherPanel together;
        private Label offersBadge;
        private Label villageBadge;
        private MarketChip marketChip;
        private MarketPanel marketPanel;
        private MarketReport report;
        private MarketTab market;
        private CoinFlight coinFlight;
        private SeedTab seeds;
        private OrdersTab orders;
        private VillageTab[] tabs;
        private VillageTab open;
        private float nextRefresh;
        private string message;
        private float messageUntil;
        private readonly VillageNews news = new VillageNews();
        private int reachedGoal;
        private float celebrateUntil;
        private int shownLevel = NoLevel;
        private int shownCoins = int.MaxValue;
        private int shownAssets = int.MaxValue;

        /// <summary>Which farm is on show: 0 is yours, then the neighbours as in VillageSnapshot.MineFirst.</summary>
        public int Visiting { get; private set; }

        /// <summary>The market day on show, or null while you are at the farms.</summary>
        public MarketDayReport AtMarket => report?.Open;

        /// <summary>How far the carts of that market day are, or null.</summary>
        public MarketReveal Reveal => report?.Reveal;

        /// <summary>What the player looks at: the farm, or what the open page is about. A goal that was just reached comes first.</summary>
        public Sight Looking => AtMarket != null || !IsShown ? Sight.Farm : IsCelebrating ? Sight.Goal : together.Sight;

        /// <summary>Number of the village goal on show: the one the farmers work on, or for a moment the one they just reached.</summary>
        public int GoalOnShow => IsCelebrating ? reachedGoal : Village.Goal.Number;

        private bool IsCelebrating => Time.time < celebrateUntil;

        protected override string ScreenName => "village";

        private VillageSnapshot Village => Client.Village;

        protected override bool ShouldShow(RoomSnapshot room) => room == null && Village != null;

        protected override void Bind()
        {
            chips = Root.Q("chips");
            sheet = Root.Q(className: "sheet");
            coinsPill = Root.Q("coins-pill");
            coinsLabel = Root.Q<Label>("coins-label");
            plotsLabel = Root.Q<Label>("plots-label");
            levelLabel = Root.Q<Label>("level-label");
            levelTrack = Root.Q("level-track");
            levelBar = Root.Q("level-bar");
            visitRow = Root.Q("visit-row");
            visitLabel = Root.Q<Label>("visit-label");
            hintLabel = Root.Q<Label>("hint-label");
            ownTools = Root.Q("own-tools");
            neighbourTools = Root.Q("neighbour-tools");
            waterButton = Root.Q<Button>("water-button");
            waterButton.clicked += () => Act(Client.WaterFor(Village.MineFirst[Visiting].Id), "You watered the plant that needs longest. It ripens sooner now.");
            spyButton = Root.Q<Button>("spy-button");
            spyButton.clicked += () => Act(Client.SpyOn(Village.MineFirst[Visiting].Id));
            weather = new WeatherChip(Root.Q("weather-chip"), Root.Q("forecast"), CloseChipPanels);
            store = new StoreChip(Root.Q("store-chip"), Root.Q("store-panel"), CloseChipPanels, (crop, crates, back) => Act(Client.Cool(crop, crates, back)));
            rumour = new RumourChip(Root.Q("rumour-chip"), () => Say(RumourChip.Tell(Village)));
            special = new SpecialChip(Root.Q("special-chip"), () => Say(SpecialChip.Tell(Village, Client.ServerNowMs)));
            together = new TogetherPanel(Root.Q("together"));
            offersBadge = Root.Q<Label>("offers-badge");
            villageBadge = Root.Q<Label>("village-badge");
            marketChip = new MarketChip(Root.Q("market-chip"));
            marketPanel = new MarketPanel(Root.Q("market-chip"), Root.Q("market-panel"), CloseChipPanels, crop => Client.GuessMarket(crop));
            report = new MarketReport(Root.Q("market-report"), OnSold, Refresh);
            coinFlight = new CoinFlight(Root, coinsPill);
            seeds = new SeedTab(Root, this, Open);
            orders = new OrdersTab(Root, this, Open);
            market = new MarketTab(Root, this, Open);
            tabs = new VillageTab[] { seeds, market, orders, new ShopTab(Root, this, Open) };
            Show(seeds);

            Root.Q("level-pill").RegisterCallback<ClickEvent>(_ => Toggle(PageGroup.You));
            Root.Q<Button>("previous-button").clicked += () => Visit(-1);
            Root.Q<Button>("next-button").clicked += () => Visit(1);
            Root.Q<Button>("together-button").clicked += () => Toggle(PageGroup.People);
            Root.Q<Button>("village-button").clicked += () => Toggle(PageGroup.Town);
            Root.Q<Button>("home-button").clicked += Leave;
        }

        protected override void OnClientReady() => Client.PlayerChanged += OnPlayerChanged;

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (Client != null) Client.PlayerChanged -= OnPlayerChanged;
        }

        private void OnPlayerChanged(PlayerSnapshot _) => together.Refresh();

        /// <summary>The part of the screen between the panels, or false while hidden.</summary>
        public bool TryGetFreeArea(out Vector2 area)
        {
            area = default;
            return IsShown && UiElements.TryGetGap(together.IsOpen ? together.Element : chips, sheet, out area);
        }

        /// <summary>One of your plots was tapped in the 3D world.</summary>
        public void TapPlot(int plot)
        {
            if (!IsShown || Visiting != 0 || AtMarket != null) return;
            var plots = Village.Mine.Plots;
            if (plot >= plots.Count) Say("You don't own this plot yet. The shop sells land.");
            else if (plots[plot] == null) PlantOrPickSeed(plot);
            else if (plots[plot].IsRipe(Client.ServerNowMs)) seeds.Harvest(plot);
            else Say($"{Village.CropOf(plots[plot].Crop).Name} is ready in {UiText.TimeLeft(plots[plot].ReadyAt, Client.ServerNowMs)}");
        }

        /// <summary>One of your animals was tapped in the 3D world.</summary>
        public void TapAnimal(int index)
        {
            if (!IsShown || Visiting != 0 || AtMarket != null || index >= Village.Mine.Estate.Animals.Count) return;
            var animal = Village.Mine.Estate.Animals[index];
            AnimalCalls.Answer(animal.Kind);
            if (animal.IsReady(Client.ServerNowMs)) Act(Client.CollectProducts());
            else Say($"{Village.ProductOf(animal)} in {UiText.TimeLeft(animal.ReadyAt, Client.ServerNowMs)}");
        }

        public void Act(Task action, string done = null)
        {
            Say(null);
            Run(done == null ? action : ActThenSay(action, done));
        }

        void IVillageDesk.Refresh() => Say(null);

        protected override void Render(RoomSnapshot room)
        {
            Visiting = Mathf.Min(Visiting, Village.Farms.Count - 1);
            if (report.ShowNews(Village)) OnMarketOpened();
            var level = Village.Mine.Level;
            if (shownLevel != NoLevel && level > shownLevel)
            {
                Say(LevelNews(level));
                SoundPlayer.Play(Sound.LevelUp);
            }
            if (shownLevel == NoLevel && Village.MarketOnly && Village.Farms.Count == 1) Say($"This is a village for friends. Tap the blue button to invite them.");
            shownLevel = level;
            TellNews();
            together.Refresh();
            if (!report.IsRevealing) CountCoins();
            var assets = AssetsOf(Village.Mine);
            if (assets > shownAssets) SoundPlayer.Play(Sound.Build);
            shownAssets = assets;
            Refresh();
        }

        private static int AssetsOf(VillageFarm farm) => farm.Plots.Count + farm.Estate.House + farm.Estate.Barn + farm.Estate.Tools + farm.Estate.Animals.Count;

        /// <summary>The coins of the day would tell how it ends, so they only arrive with the last cart.</summary>
        private void OnMarketOpened()
        {
            SoundPlayer.Play(Sound.Bell);
            CloseChipPanels();
            if (shownCoins == int.MaxValue) shownCoins = Village.Own.Coins - report.Open.Farms.First(farm => farm.Id == Village.You).Earned;
        }

        private void OnSold()
        {
            CountCoins();
            Refresh();
        }

        private void CountCoins()
        {
            if (Village.Own.Coins > shownCoins && Visiting == 0)
            {
                coinFlight.Launch(sheet, Village.Own.Coins - shownCoins);
                SoundPlayer.Play(Sound.Coins);
            }
            shownCoins = Village.Own.Coins;
        }

        private void Update()
        {
            if (!IsShown) return;
            report.Advance(Village);
            if (Time.time < nextRefresh) return;
            nextRefresh = Time.time + RefreshSeconds;
            Refresh();
        }

        private void Refresh()
        {
            var farm = Village.MineFirst[Visiting];
            var isMine = Visiting == 0;
            coinsPill.EnableInClassList("hidden", !isMine);
            levelTrack.EnableInClassList("hidden", !isMine);
            coinsLabel.text = (report.IsRevealing ? shownCoins : Village.Own.Coins).ToString();
            plotsLabel.text = $"{farm.Plots.Count}/{Village.MaxPlots}";
            levelLabel.text = farm.Level.ToString();
            levelBar.style.width = Length.Percent(Village.Own.LevelProgress * 100f);
            UiElements.SetBadge(offersBadge, Village.Own.Offers.Count(offer => offer.To == Village.You) + Village.Own.Deals.Count(deal => deal.To == Village.You && !deal.Agreed));
            UiElements.SetBadge(villageBadge, ThingsToDo());
            rumour.Show(Village);
            special.Show(Village, AtMarket == null, Client.ServerNowMs);
            weather.Show(Village.WeatherFrom(Client.ServerNowMs), Client.ServerNowMs);
            store.Show(Village, isMine && AtMarket == null);
            marketChip.Show(Village, Client.ServerNowMs, isMine);
            marketPanel.Refresh();
            visitRow.EnableInClassList("hidden", Village.Farms.Count < 2 || AtMarket != null);
            hintLabel.EnableInClassList("hidden", AtMarket != null);
            visitLabel.text = isMine ? "Your farm" : $"{UiText.Plain(farm.Name)}'s farm";
            ownTools.EnableInClassList("hidden", !isMine || AtMarket != null);
            neighbourTools.EnableInClassList("hidden", isMine || AtMarket != null);
            waterButton.text = farm.Watered ? "Watered" : "Water a plant";
            waterButton.SetEnabled(!farm.Watered);
            var hint = HintOn(farm);
            spyButton.text = hint == null ? $"Peek at the cart ({Village.MarketDay.SpyPrice})" : "Peeked";
            spyButton.SetEnabled(hint == null);
            open.Refresh();
            orders.RefreshBadge();
            hintLabel.text = message != null && Time.time < messageUntil ? message : isMine ? open.Hint : NeighbourHint(farm);
        }

        /// <summary>What waits at the places of the village: a ripe field, the merchant, a vote.</summary>
        private int ThingsToDo() => new[]
        {
            Village.Field?.IsRipe(Client.ServerNowMs) == true,
            Village.Merchant is Merchant stall && !stall.Bought && stall.Left > 0,
            Village.Festival is Festival festival && festival.IsOn && festival.Vote == null,
        }.Count(isWaiting => isWaiting);

        private CartHint HintOn(VillageFarm farm) => Village.Own.Hints.Find(hint => hint.Farm == farm.Id);

        private string NeighbourHint(VillageFarm farm)
        {
            var name = UiText.Plain(farm.Name);
            if (HintOn(farm) is CartHint hint)
                return hint.Kind == CartHint.Empty ? $"You peeked: {name}'s cart was still empty." : $"You peeked: {name}'s cart had {(hint.Kind == CartHint.Some ? "" : "no ")}{Village.CropOf(hint.Crop).Many}.";
            return farm.Coming ? $"{name} has packed a cart for the market. With what?" : $"{name} keeps the crops covered. Watch the prices!";
        }

        private void CloseChipPanels()
        {
            weather.Panel.Close();
            store.Panel.Close();
            marketPanel.Panel.Close();
            together.Close();
        }

        /// <summary>A bare plot only gets a seed that the player can see is picked.</summary>
        private void PlantOrPickSeed(int plot)
        {
            if (open == seeds) seeds.Plant(plot);
            else Open(seeds);
        }

        private void Open(VillageTab tab)
        {
            Show(tab);
            Say(null);
        }

        private void Show(VillageTab tab)
        {
            open = tab;
            foreach (var other in tabs) other.SetOpen(other == tab);
        }

        private string LevelNews(int level)
        {
            var opened = Village.Crops.Find(crop => crop.Level == level);
            return opened == null ? $"You reached level {level}!" : $"You reached level {level}! You can grow {opened.Name.ToLowerInvariant()} now.";
        }

        private void Leave()
        {
            shownLevel = NoLevel;
            shownCoins = int.MaxValue;
            shownAssets = int.MaxValue;
            report.Close();
            CloseChipPanels();
            together.Reset();
            news.Forget();
            celebrateUntil = 0f;
            Client.CloseVillage();
        }

        private void Visit(int step)
        {
            Visiting = (Visiting + step + Village.Farms.Count) % Village.Farms.Count;
            Say(null);
        }

        private void Toggle(PageGroup group)
        {
            var wasOpen = together.IsOpenAt(group);
            CloseChipPanels();
            if (!wasOpen) together.Open(group, Village);
        }

        private void TellNews()
        {
            var text = news.Next(Village);
            if (text == null) return;
            Say(text);
            if (!(news.ReachedGoal is int goal)) return;
            reachedGoal = goal;
            celebrateUntil = Time.time + CelebrateSeconds;
            SoundPlayer.Play(Sound.LevelUp);
        }

        private async Task ActThenSay(Task action, string done)
        {
            var levelBefore = shownLevel;
            await action;
            if (IsShown && shownLevel == levelBefore) Say(done);
        }

        private void Say(string text)
        {
            message = text;
            messageUntil = Time.time + MessageSeconds;
            ShowError("");
            Refresh();
        }
    }
}
