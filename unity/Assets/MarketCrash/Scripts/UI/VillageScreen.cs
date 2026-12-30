using System.Threading.Tasks;
using MarketCrash.Net;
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
        private WeatherChip weather;
        private CoinFlight coinFlight;
        private SeedTab seeds;
        private OrdersTab orders;
        private VillageTab[] tabs;
        private VillageTab open;
        private float nextRefresh;
        private string message;
        private float messageUntil;
        private int shownLevel = NoLevel;
        private int shownCoins = int.MaxValue;

        /// <summary>Which farm is on show: 0 is yours, then the neighbours as in VillageSnapshot.MineFirst.</summary>
        public int Visiting { get; private set; }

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
            weather = new WeatherChip(Root.Q("weather-chip"));
            coinFlight = new CoinFlight(Root, coinsPill);
            seeds = new SeedTab(Root, this, Open);
            orders = new OrdersTab(Root, this, Open);
            tabs = new VillageTab[] { seeds, new MarketTab(Root, this, Open), orders, new ShopTab(Root, this, Open) };
            Show(seeds);

            Root.Q("level-pill").RegisterCallback<ClickEvent>(_ => TellLevel());
            Root.Q<Button>("previous-button").clicked += () => Visit(-1);
            Root.Q<Button>("next-button").clicked += () => Visit(1);
            Root.Q<Button>("copy-button").clicked += CopyCode;
            Root.Q<Button>("home-button").clicked += Leave;
        }

        /// <summary>The part of the screen between the panels, or false while hidden.</summary>
        public bool TryGetFreeArea(out Vector2 area)
        {
            area = default;
            return IsShown && UiElements.TryGetGap(chips, sheet, out area);
        }

        /// <summary>One of your plots was tapped in the 3D world.</summary>
        public void TapPlot(int plot)
        {
            if (!IsShown || Visiting != 0) return;
            var plots = Village.Mine.Plots;
            if (plot >= plots.Count) Say("You don't own this plot yet. The shop sells land.");
            else if (plots[plot] == null) PlantOrPickSeed(plot);
            else if (plots[plot].IsRipe(Client.ServerNowMs)) seeds.Harvest(plot);
            else Say($"{Village.CropOf(plots[plot].Crop).Name} is ready in {UiText.TimeLeft(plots[plot].ReadyAt, Client.ServerNowMs)}");
        }

        /// <summary>One of your animals was tapped in the 3D world.</summary>
        public void TapAnimal(int index)
        {
            if (!IsShown || Visiting != 0 || index >= Village.Mine.Estate.Animals.Count) return;
            var animal = Village.Mine.Estate.Animals[index];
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
            var level = Village.Mine.Level;
            if (shownLevel != NoLevel && level > shownLevel) Say(LevelNews(level));
            shownLevel = level;
            if (Village.Own.Coins > shownCoins && Visiting == 0) coinFlight.Launch(sheet, Village.Own.Coins - shownCoins);
            shownCoins = Village.Own.Coins;
            Refresh();
        }

        private void Update()
        {
            if (!IsShown || Time.time < nextRefresh) return;
            nextRefresh = Time.time + RefreshSeconds;
            Refresh();
        }

        private void Refresh()
        {
            var farm = Village.MineFirst[Visiting];
            var isMine = Visiting == 0;
            coinsPill.EnableInClassList("hidden", !isMine);
            levelTrack.EnableInClassList("hidden", !isMine);
            coinsLabel.text = Village.Own.Coins.ToString();
            plotsLabel.text = $"{farm.Plots.Count}/{Village.MaxPlots}";
            levelLabel.text = farm.Level.ToString();
            levelBar.style.width = Length.Percent(Village.Own.LevelProgress * 100f);
            weather.Show(Village.WeatherFrom(Client.ServerNowMs), Client.ServerNowMs);
            visitRow.EnableInClassList("hidden", Village.Farms.Count < 2);
            visitLabel.text = isMine ? "Your farm" : $"{UiText.Plain(farm.Name)}'s farm";
            ownTools.EnableInClassList("hidden", !isMine);
            open.Refresh();
            orders.RefreshBadge();
            hintLabel.text = message != null && Time.time < messageUntil ? message : isMine ? open.Hint : $"{UiText.Plain(farm.Name)} keeps the crops covered. Watch the prices!";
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

        private void TellLevel()
        {
            if (Visiting != 0) return;
            var missing = Village.Own.NextLevelXp - Village.Own.Xp;
            Say(missing > 0 ? $"Level {Village.Mine.Level}. {missing} more experience to the next one." : "You are a master farmer. There is nothing left to learn.");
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
            Client.CloseVillage();
        }

        private void Visit(int step)
        {
            Visiting = (Visiting + step + Village.Farms.Count) % Village.Farms.Count;
            Say(null);
        }

        private void CopyCode()
        {
            GUIUtility.systemCopyBuffer = Village.Code;
            Say($"Copied your village code {Village.Code}. Friends can join with it.");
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
