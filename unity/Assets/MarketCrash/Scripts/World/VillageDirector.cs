using System;
using System.Collections.Generic;
using System.Linq;
using MarketCrash.Audio;
using MarketCrash.Net;
using MarketCrash.UI;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>
    /// Shows the long-term village while it is open: every farm with its crops as grown as they are right now.
    /// WorldDirector does the same for matches, and takes over while the player is in one.
    /// </summary>
    public class VillageDirector : MonoBehaviour
    {
        private const float RefreshSeconds = 1f;
        private const float WorkSeconds = 5f;
        private const long SpeechMs = 8000;
        private const float SproutGrowth = 0.02f;
        private const int MorningHour = 6;
        private const int NoonHour = 11;
        private const int SunsetHour = 17;
        private const int NightHour = 19;
        private const int FollowClock = -1;
        private const string Winter = "winter";

        [SerializeField] private Village village;
        [SerializeField] private CameraRig rig;
        [SerializeField] private Daylight daylight;
        [SerializeField] private Weather weather;
        [SerializeField] private NameTags tags;
        [SerializeField] private VillageScreen screen;
        [Tooltip("Relative to a farm: its forward axis points to the square.")]
        [SerializeField] private CameraRig.Shot farmShot;
        [SerializeField] private CameraRig.Shot marketShot;
        [SerializeField] private MarketGoods goods;
        [SerializeField] private MarketCarts carts;
        [SerializeField] private Projects projects;
        [SerializeField] private TownLife town;
        [SerializeField] private Seasons seasons;
        [SerializeField] private NightLights nightLights;
        [SerializeField] private WildLife wildLife;
        [SerializeField] private Soundscape soundscape;
        [Tooltip("To try out a time of day: 0 to 23. -1 follows the clock.")]
        [SerializeField] private int fixedHour = FollowClock;

        private PartyClient client;
        private float nextRefresh;
        private MarketDayReport shownMarket;
        private Sight shownSight;
        private (int entered, int unloaded, int called, bool isCrowning, bool isOver) shownStep;
        private readonly AnimalCalls animalCalls = new AnimalCalls();
        private readonly Dictionary<string, string[]> lastCrops = new Dictionary<string, string[]>();
        private readonly Dictionary<string, float> backAt = new Dictionary<string, float>();

        private bool IsOpen => client.Room == null && client.Village != null;

        public void Configure(Village worldVillage, CameraRig cameraRig, Daylight light, Weather sky, NameTags nameTags, VillageScreen villageScreen, CameraRig.Shot farm, CameraRig.Shot market, MarketGoods marketGoods, MarketCarts marketCarts, Projects villageProjects, TownLife townLife, Seasons fourSeasons, NightLights lanterns, WildLife smallLife, Soundscape sounds)
        {
            village = worldVillage;
            rig = cameraRig;
            daylight = light;
            weather = sky;
            tags = nameTags;
            screen = villageScreen;
            farmShot = farm;
            marketShot = market;
            goods = marketGoods;
            carts = marketCarts;
            projects = villageProjects;
            town = townLife;
            seasons = fourSeasons;
            nightLights = lanterns;
            wildLife = smallLife;
            soundscape = sounds;
        }

        private void Start()
        {
            client = PartyClient.Instance;
            client.VillageChanged += OnVillageChanged;
            client.StateChanged += OnRoomChanged;
        }

        private void OnDestroy()
        {
            if (client == null) return;
            client.VillageChanged -= OnVillageChanged;
            client.StateChanged -= OnRoomChanged;
        }

        private void OnVillageChanged(VillageSnapshot _) => Render();

        private void OnRoomChanged(RoomSnapshot _) => Render();

        private void Update()
        {
            if (!IsOpen) return;
            if (screen.TryGetFreeArea(out var area)) rig.FreeArea = area;
            rig.Frame(ShotNow());
            if (screen.AtMarket != shownMarket) Render();
            else if (shownMarket != null) FollowMarket();
            if (screen.Looking != shownSight) nextRefresh = 0f;
            if (Time.time < nextRefresh) return;
            nextRefresh = Time.time + RefreshSeconds;
            shownSight = screen.Looking;
            ShowNow();
        }

        private CameraRig.Shot ShotNow()
        {
            if (screen.AtMarket != null) return marketShot;
            if (screen.Looking == Sight.Goal && projects.TryGetShot(screen.GoalOnShow, out var site)) return site;
            if (town.TryGetShot(screen.Looking, out var place)) return place;
            return village.Farms[screen.Visiting].ToWorld(farmShot);
        }

        private void Render()
        {
            if (!IsOpen)
            {
                weather.Show(null, Vector3.zero);
                nightLights.Show(false, Vector3.zero);
                wildLife.Show(false, Vector3.zero);
                soundscape.Show(false, weather.Rain, weather.WindNow);
                goods.Show(null);
                carts.Clear();
                shownMarket = null;
                projects.Hide();
                town.Hide();
                seasons.Hide();
                foreach (var farm in village.Farms)
                {
                    farm.Estate.ShowPlain();
                    farm.ShowTrophy(false);
                }
                return;
            }
            var state = client.Village;
            if (shownMarket != screen.AtMarket) shownStep = default;
            shownMarket = screen.AtMarket;
            projects.Show(state.Goal.Number);
            var gone = village.SetPlayers(state.Farms.Select(farm => new PlayerSummary { Id = farm.Id, Name = farm.Name }).ToList(), state.You);
            foreach (var id in gone) tags.Remove(id);
            for (var i = village.Residents.Count; i < village.Farms.Count; i++)
            {
                village.Farms[i].SetOwned(0);
                village.Farms[i].Clear();
                village.Farms[i].Estate.ShowPlain();
                village.Farms[i].ShowTrophy(false);
            }

            var farms = state.MineFirst;
            foreach (var id in gone) lastCrops.Remove(id);
            foreach (var resident in village.Residents)
            {
                var farm = farms[resident.Index];
                resident.Farm.SetOwned(farm.Plots.Count);
                resident.Farm.ShowTrophy(farm.Trophies + farm.Crowns > 0);
                SendToWork(resident, farm);
            }
            if (shownMarket == null)
            {
                goods.Show(null);
                carts.Clear();
            }
            else FollowMarket();
            ShowNow();
        }

        /// <summary>Lets carts that are due come down the road, and piles up what they brought.</summary>
        private void FollowMarket()
        {
            var reveal = screen.Reveal;
            var step = (reveal.Entered, reveal.Unloaded, reveal.Called, reveal.IsCrowning, reveal.IsOver);
            if (step == shownStep) return;
            goods.Show(shownMarket, shownMarket.Farms.Where(farm => reveal.HasUnloaded(farm.Id)).Select(farm => farm.Id).ToList());
            if (!reveal.IsOver)
                foreach (var arrival in shownMarket.Arrivals.Take(reveal.Entered).Skip(shownStep.entered))
                    BringCart(arrival.Farm);
            shownStep = step;
            ShowNow();
        }

        private void BringCart(string farmId)
        {
            var resident = village.Residents.FirstOrDefault(candidate => candidate.Player.Id == farmId);
            if (resident == null) return;
            var load = SaleOf(farmId).Cart.OrderByDescending(item => item.Value).Select(item => goods.CrateOf(item.Key));
            carts.Bring(resident.Farmer, load, shownMarket.Arrivals.FindIndex(arrival => arrival.Farm == farmId));
        }

        /// <summary>Sends the farmer to the plot that was just planted or harvested, and stirs up soil or leaves there.</summary>
        private void SendToWork(Village.Resident resident, VillageFarm farm)
        {
            var crops = farm.Plots.Select(planting => planting == null ? null : planting.Crop + planting.Picked).ToArray();
            var known = lastCrops.TryGetValue(farm.Id, out var before);
            lastCrops[farm.Id] = crops;
            if (!known) return;
            for (var plot = 0; plot < Math.Min(crops.Length, before.Length); plot++)
            {
                if (crops[plot] == before[plot]) continue;
                if (before[plot] == null) wildLife.PuffSoil(resident.Farm.PlotPosition(plot));
                else wildLife.PuffLeaves(resident.Farm.PlotPosition(plot));
                if (resident.Index == screen.Visiting) SoundPlayer.Play(before[plot] == null ? Sound.Plant : Sound.Harvest);
                backAt[farm.Id] = Time.time + WorkSeconds;
                resident.Farmer.GoTo(resident.Farm.BesidePlot(plot), resident.Farm.Facing, Farmer.Mood.Work);
            }
        }

        private void Tag(Village.Resident resident, VillageFarm farm)
        {
            var sale = SaleOf(farm.Id);
            var speech = SpeechOf(farm.Id);
            if (sale != null) tags.Set(farm.Id, resident.Farmer, UiText.Plain(farm.Name), IsPaid(sale) ? $"{UiText.Signed(sale.Earned)} coins" : "", speech: speech);
            else tags.Set(farm.Id, resident.Farmer, UiText.Plain(farm.Name), farm.Online ? "" : "Away", "status--waiting", speech, farm.Title);
        }

        /// <summary>What a farmer has just said, or nothing.</summary>
        private string SpeechOf(string farmId) =>
            client.Village.Messages.LastOrDefault(message => message.Farm == farmId && message.At > client.ServerNowMs - SpeechMs) is Message said ? UiText.Plain(said.Text) : "";

        /// <summary>What a farmer sold on the market day on show, or null for who stayed at home or is not here yet.</summary>
        private CartSale SaleOf(string farmId) =>
            shownMarket == null || !screen.Reveal.HasEntered(farmId) ? null : shownMarket.Farms.FirstOrDefault(sale => sale.Id == farmId && sale.Cart.Count > 0);

        private void Rest(Village.Resident resident)
        {
            var sale = SaleOf(resident.Player.Id);
            if (sale == null) resident.Farmer.GoTo(resident.Farm.FarmerPosition, resident.Farm.Facing, Farmer.Mood.Idle);
            else resident.Farmer.GoTo(village.SquareSpot(resident.Index), village.SquareFacing, MoodAt(sale));
        }

        /// <summary>The best farmer is told what the day brought before the others.</summary>
        private bool IsPaid(CartSale sale) => screen.Reveal.IsOver || screen.Reveal.IsCrowning && sale == shownMarket.Best;

        /// <summary>Farmers cheer or despair when the price of something they brought is called.</summary>
        private Farmer.Mood MoodAt(CartSale sale)
        {
            var reveal = screen.Reveal;
            if (reveal.IsOver || reveal.IsCrowning) return sale.Earned == shownMarket.Best.Earned ? Farmer.Mood.Cheer : Farmer.Mood.Idle;
            if (reveal.NewestPrice == null || !sale.Cart.ContainsKey(reveal.NewestPrice.Crop)) return Farmer.Mood.Idle;
            return MarketVerdict.Of(reveal.NewestPrice).Kind switch
            {
                MarketVerdict.Kinds.Crash => Farmer.Mood.Sulk,
                MarketVerdict.Kinds.Good => Farmer.Mood.Cheer,
                MarketVerdict.Kinds.Boom => Farmer.Mood.Cheer,
                _ => Farmer.Mood.Idle,
            };
        }

        private void ShowNow()
        {
            var now = client.ServerNowMs;
            var place = PlaceOnShow();
            var hour = fixedHour == FollowClock ? DateTime.Now.Hour : fixedHour;
            var sky = client.Village.WeatherFrom(now).FirstOrDefault()?.Kind;
            var isWinter = client.Village.Season.Id == Winter;
            weather.Show(sky, place, isWinter);
            seasons.Show(client.Village.Season.Id, place);
            town.Show(client.Village, screen.Looking, shownMarket, screen.Reveal, now);
            wildLife.Show(!IsNight(hour) && !isWinter && !Weather.IsWet(sky), place);
            daylight.Set(weather.Under(MoodAt(hour)));
            nightLights.Show(IsNight(hour), place, isWinter);
            soundscape.Show(IsNight(hour), weather.Rain, weather.WindNow);
            animalCalls.Listen(village.Farms[screen.Visiting].Estate.Herd);
            var farms = client.Village.MineFirst;
            foreach (var resident in village.Residents)
            {
                var farm = farms[resident.Index];
                if (shownMarket != null || !backAt.TryGetValue(farm.Id, out var back) || Time.time >= back) Rest(resident);
                Tag(resident, farm);
                resident.Farmer.Wear(farm.Hat);
                resident.Farm.Show(farm.Plots.Select(planting => (planting?.Crop, GrowthOf(planting, now), planting?.Giant == true)).ToList());
                resident.Farm.Estate.Show(farm.Estate.House, farm.Estate.Barn, farm.Estate.Tools, farm.Estate.Animals.Select(animal => (animal.Kind, animal.IsReady(now))).ToList());
            }
        }

        private Vector3 PlaceOnShow()
        {
            if (shownMarket != null) return marketShot.focus;
            var isInTown = town.TryGetShot(screen.Looking, out var shot) || screen.Looking == Sight.Goal && projects.TryGetShot(screen.GoalOnShow, out shot);
            return isInTown ? Vector3.ProjectOnPlane(shot.focus, Vector3.up) : village.Farms[screen.Visiting].transform.position;
        }

        private Daylight.Mood MoodAt(int hour) =>
            IsNight(hour) ? daylight.Night : hour < NoonHour ? daylight.Morning : hour < SunsetHour ? daylight.Noon : daylight.Sunset;

        private static bool IsNight(int hour) => hour < MorningHour || hour >= NightHour;

        private static float GrowthOf(Planting planting, long now) =>
            planting == null ? 0f : Mathf.Lerp(SproutGrowth, 1f, PlantGrowth.InSteps(planting.Progress(now)));
    }
}
