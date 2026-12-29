using System;
using System.Collections.Generic;
using System.Linq;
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
        private const float SproutGrowth = 0.02f;
        private const int GrowthSteps = 40;
        private const int MorningHour = 6;
        private const int NoonHour = 11;
        private const int SunsetHour = 17;
        private const int NightHour = 19;
        private const int FollowClock = -1;

        [SerializeField] private Village village;
        [SerializeField] private CameraRig rig;
        [SerializeField] private Daylight daylight;
        [SerializeField] private Weather weather;
        [SerializeField] private NameTags tags;
        [SerializeField] private VillageScreen screen;
        [Tooltip("Relative to a farm: its forward axis points to the square.")]
        [SerializeField] private CameraRig.Shot farmShot;
        [SerializeField] private NightLights nightLights;
        [SerializeField] private WildLife wildLife;
        [Tooltip("To try out a time of day: 0 to 23. -1 follows the clock.")]
        [SerializeField] private int fixedHour = FollowClock;

        private PartyClient client;
        private float nextRefresh;
        private readonly Dictionary<string, string[]> lastCrops = new Dictionary<string, string[]>();
        private readonly Dictionary<string, float> backAt = new Dictionary<string, float>();

        private bool IsOpen => client.Room == null && client.Village != null;

        public void Configure(Village worldVillage, CameraRig cameraRig, Daylight light, Weather sky, NameTags nameTags, VillageScreen villageScreen, CameraRig.Shot farm, NightLights lanterns, WildLife smallLife)
        {
            village = worldVillage;
            rig = cameraRig;
            daylight = light;
            weather = sky;
            tags = nameTags;
            screen = villageScreen;
            farmShot = farm;
            nightLights = lanterns;
            wildLife = smallLife;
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
            rig.Frame(village.Farms[screen.Visiting].ToWorld(farmShot));
            if (Time.time < nextRefresh) return;
            nextRefresh = Time.time + RefreshSeconds;
            ShowNow();
        }

        private void Render()
        {
            if (!IsOpen)
            {
                weather.Show(null, Vector3.zero);
                nightLights.Show(false, Vector3.zero);
                wildLife.Show(false, Vector3.zero);
                foreach (var farm in village.Farms) farm.Estate.ShowPlain();
                return;
            }
            var state = client.Village;
            var gone = village.SetPlayers(state.Farms.Select(farm => new PlayerSummary { Id = farm.Id, Name = farm.Name }).ToList(), state.You);
            foreach (var id in gone) tags.Remove(id);
            for (var i = village.Residents.Count; i < village.Farms.Count; i++)
            {
                village.Farms[i].SetOwned(0);
                village.Farms[i].Clear();
                village.Farms[i].Estate.ShowPlain();
            }

            var farms = state.MineFirst;
            foreach (var id in gone) lastCrops.Remove(id);
            foreach (var resident in village.Residents)
            {
                var farm = farms[resident.Index];
                resident.Farm.SetOwned(farm.Plots.Count);
                SendToWork(resident, farm);
                tags.Set(farm.Id, resident.Farmer, UiText.Plain(farm.Name), farm.Online ? "" : "Away", "status--waiting");
            }
            ShowNow();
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
                backAt[farm.Id] = Time.time + WorkSeconds;
                resident.Farmer.GoTo(resident.Farm.BesidePlot(plot), resident.Farm.Facing, Farmer.Mood.Work);
            }
        }

        private static void Rest(Village.Resident resident) =>
            resident.Farmer.GoTo(resident.Farm.FarmerPosition, resident.Farm.Facing, Farmer.Mood.Idle);

        private void ShowNow()
        {
            var now = client.ServerNowMs;
            var place = village.Farms[screen.Visiting].transform.position;
            var hour = fixedHour == FollowClock ? DateTime.Now.Hour : fixedHour;
            var sky = client.Village.WeatherFrom(now).FirstOrDefault()?.Kind;
            weather.Show(sky, place);
            wildLife.Show(!IsNight(hour) && !Weather.IsWet(sky), place);
            daylight.Set(weather.Under(MoodAt(hour)));
            nightLights.Show(IsNight(hour), place);
            var farms = client.Village.MineFirst;
            foreach (var resident in village.Residents)
            {
                var farm = farms[resident.Index];
                if (!backAt.TryGetValue(farm.Id, out var back) || Time.time >= back) Rest(resident);
                resident.Farm.Show(farm.Plots.Select(planting => (planting?.Crop, GrowthOf(planting, now))).ToList());
                resident.Farm.Estate.Show(farm.Estate.House, farm.Estate.Barn, farm.Estate.Tools, farm.Estate.Animals.Select(animal => (animal.Kind, animal.IsReady(now))).ToList());
            }
        }

        private Daylight.Mood MoodAt(int hour) =>
            IsNight(hour) ? daylight.Night : hour < NoonHour ? daylight.Morning : hour < SunsetHour ? daylight.Noon : daylight.Sunset;

        private static bool IsNight(int hour) => hour < MorningHour || hour >= NightHour;

        /// <summary>Plants grow in visible steps, from a sprout to full size only when ripe.</summary>
        private static float GrowthOf(Planting planting, long now) =>
            planting == null ? 0f : Mathf.Lerp(SproutGrowth, 1f, Mathf.Floor(planting.Progress(now) * GrowthSteps) / GrowthSteps);
    }
}
