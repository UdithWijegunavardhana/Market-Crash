using System;
using System.Collections.Generic;
using System.Linq;
using MarketCrash.Audio;
using MarketCrash.Games.Farming;
using MarketCrash.Net;
using MarketCrash.UI;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>
    /// Turns each RoomSnapshot into a scene: who stands where, what grows, where the camera looks and what
    /// time of day it is. Like the UI, it only shows state and never changes it. VillageDirector takes over while
    /// the long-term village is open.
    /// </summary>
    public class WorldDirector : MonoBehaviour
    {
        private const float YoungGrowth = 0.45f;
        private const float RipeGrowth = 1f;
        private const float OwnFarmSeconds = 4f;
        private const float MaxTourSeconds = 2.4f;
        private const float TourMarginSeconds = 3f;
        private const float HomeOrbitDegrees = 4f;
        private const long SpeechMs = 6000;

        [SerializeField] private Village village;
        [SerializeField] private CameraRig rig;
        [SerializeField] private Daylight daylight;
        [SerializeField] private NameTags tags;
        [SerializeField] private GameScreen gameScreen;
        [SerializeField] private CropCatalog catalog;
        [SerializeField] private CameraRig.Shot homeShot;
        [SerializeField] private CameraRig.Shot squareShot;
        [SerializeField] private CameraRig.Shot winnerShot;
        [Tooltip("Relative to a farm: its forward axis points to the square.")]
        [SerializeField] private CameraRig.Shot farmShot;

        private PartyClient client;
        private IReadOnlyList<string> myField = new List<string>();
        private float harvestStarted;
        private int harvestSeq = -1;
        private bool showsResults;

        private IEnumerable<string> CropIds => catalog.Entries.Select(entry => entry.cropId).Where(id => id != Planting.Covered);

        public void Configure(Village worldVillage, CameraRig cameraRig, Daylight light, NameTags nameTags, GameScreen game,
            CropCatalog crops, CameraRig.Shot home, CameraRig.Shot square, CameraRig.Shot winner, CameraRig.Shot farm)
        {
            village = worldVillage;
            rig = cameraRig;
            daylight = light;
            tags = nameTags;
            gameScreen = game;
            catalog = crops;
            homeShot = home;
            squareShot = square;
            winnerShot = winner;
            farmShot = farm;
        }

        private void Start()
        {
            client = PartyClient.Instance;
            client.StateChanged += Render;
            client.VillageChanged += OnVillageChanged;
            gameScreen.PlanChanged += ShowPlan;
            Render(client.Room);
        }

        private void OnDestroy()
        {
            if (client != null)
            {
                client.StateChanged -= Render;
                client.VillageChanged -= OnVillageChanged;
            }
            if (gameScreen != null) gameScreen.PlanChanged -= ShowPlan;
        }

        private void OnVillageChanged(VillageSnapshot _) => Render(client.Room);

        private void Render(RoomSnapshot room)
        {
            if (room == null && client.Village != null) return;
            if (room?.Status != "finished") showsResults = false;
            var gone = village.SetPlayers(room?.Players ?? new List<PlayerSummary>(), room?.You);
            foreach (var id in gone) tags.Remove(id);

            var view = room?.GameAs<FarmingView>();
            if (room == null) ShowHome();
            else if (room.Status == "finished") ShowResults(room);
            else if (view == null) ShowLobby(room);
            else if (view.Stage == Stages.Talk) ShowTalk(room, view);
            else if (view.Stage == Stages.Plant) ShowPlanting(room, view);
            else ShowHarvest(room, view);
        }

        private void Update()
        {
            if (gameScreen.TryGetFreeArea(out var area)) rig.FreeArea = area;
            if (client.Room == null && client.Village != null) return;
            if (client.Room == null) rig.Frame(Orbit(homeShot, Time.time * HomeOrbitDegrees));
            else if (harvestSeq >= 0) rig.Frame(village.Farms[TourStop()].ToWorld(farmShot));
        }

        private void ShowHome()
        {
            harvestSeq = -1;
            daylight.Set(daylight.Morning);
            var crops = CropIds.ToList();
            for (var i = 0; i < village.Farms.Count; i++)
            {
                village.Farms[i].SetOwned(9);
                village.Farms[i].Show(crops, new Dictionary<string, int>
                {
                    [crops[i % crops.Count]] = 5,
                    [crops[(i + 2) % crops.Count]] = 4,
                }, RipeGrowth);
            }
        }

        private void ShowLobby(RoomSnapshot room)
        {
            Gather(player => player.Ready || player.IsHost ? Farmer.Mood.Idle : Farmer.Mood.Sulk);
            daylight.Set(daylight.Morning);
            ClearFields(_ => FarmStart.Plots);
            foreach (var resident in village.Residents)
            {
                var player = resident.Player;
                var ready = player.IsHost || player.Ready;
                Tag(resident, player.IsHost ? "Host" : ready ? "Ready" : "Not ready", ready ? "status--ready" : "status--waiting");
            }
        }

        private void ShowTalk(RoomSnapshot room, FarmingView view)
        {
            Gather(_ => Farmer.Mood.Idle);
            daylight.Set(daylight.Morning);
            ClearFields(resident => PlotsOf(view, resident));
            foreach (var resident in village.Residents) Tag(resident, speech: LastWords(room, resident.Player.Id));
        }

        private void ShowPlanting(RoomSnapshot room, FarmingView view)
        {
            harvestSeq = -1;
            daylight.Set(daylight.Noon);
            for (var i = village.Residents.Count; i < village.Farms.Count; i++) village.Farms[i].SetOwned(0);
            foreach (var resident in village.Residents)
            {
                var submitted = resident.Player.Submitted;
                resident.Farm.SetOwned(PlotsOf(view, resident));
                if (resident.Index > 0) resident.Farm.Clear();
                resident.Farmer.GoTo(resident.Farm.FarmerPosition, resident.Farm.Facing, submitted ? Farmer.Mood.Idle : Farmer.Mood.Work);
                Tag(resident, submitted ? "Locked in" : "");
            }
            rig.Frame(village.Farms[0].ToWorld(farmShot));
        }

        private void ShowPlan(IReadOnlyList<string> field)
        {
            if (field.Count(id => id != null) > myField.Count(id => id != null)) SoundPlayer.Play(Sound.Plant);
            myField = field.ToList();
            if (village.Residents.Count > 0) village.Farms[0].Show(myField, YoungGrowth, ripple: false);
        }

        /// <summary>Your crops stay in the plots you chose, as long as that layout is what the server harvested.</summary>
        private bool IsMyLayout(IReadOnlyDictionary<string, int> harvested) =>
            CropIds.All(id => myField.Count(planted => planted == id) == (harvested.TryGetValue(id, out var count) ? count : 0));

        private void ShowHarvest(RoomSnapshot room, FarmingView view)
        {
            var report = view.History.FirstOrDefault();
            if (report == null) return;
            if (harvestSeq != room.Phase.Seq)
            {
                harvestSeq = room.Phase.Seq;
                harvestStarted = Time.time;
                SoundPlayer.Play(Sound.Bell);
                if (report.Farmers.Any(farmer => farmer.PlayerId == room.You && farmer.Profit > 0)) SoundPlayer.Play(Sound.Coins);
            }
            daylight.Set(daylight.Sunset);
            foreach (var resident in village.Residents)
            {
                var harvest = report.Farmers.FirstOrDefault(f => f.PlayerId == resident.Player.Id);
                if (harvest == null) continue;
                var won = harvest.Profit > 0;
                resident.Farm.SetOwned(PlotsOf(view, resident) - harvest.LandBought);
                if (resident.Index == 0 && IsMyLayout(harvest.Plant)) resident.Farm.Show(myField, RipeGrowth);
                else resident.Farm.Show(CropIds, harvest.Plant, RipeGrowth);
                resident.Farmer.GoTo(resident.Farm.FarmerPosition, resident.Farm.Facing, won ? Farmer.Mood.Cheer : Farmer.Mood.Sulk);
                Tag(resident, $"{UiText.Signed(harvest.Profit)} coins", won ? "status--ready" : "status--bad");
            }
        }

        private void ShowResults(RoomSnapshot room)
        {
            harvestSeq = -1;
            if (!showsResults) SoundPlayer.Play(room.Result?.Winners.Contains(room.You) == true ? Sound.LevelUp : Sound.Confirm);
            showsResults = true;
            daylight.Set(daylight.Sunset);
            var scores = room.Result?.Ranking ?? new List<RankEntry>();
            var winnerId = scores.FirstOrDefault()?.PlayerId;
            var behind = 0;
            foreach (var resident in village.Residents)
            {
                var id = resident.Player.Id;
                var won = room.Result != null && room.Result.Winners.Contains(id);
                var spot = id == winnerId ? village.WinnerPosition : village.SquareSpot(village.Residents.Count - 1 - behind++);
                resident.Farmer.GoTo(spot, village.SquareFacing, won ? Farmer.Mood.Cheer : Farmer.Mood.Idle);
                Tag(resident, won ? "Winner" : "");
            }
            rig.Frame(winnerShot);
        }

        private void Gather(Func<PlayerSummary, Farmer.Mood> moodOf)
        {
            harvestSeq = -1;
            foreach (var resident in village.Residents)
                resident.Farmer.GoTo(village.SquareSpot(resident.Index), village.SquareFacing, moodOf(resident.Player));
            rig.Frame(squareShot);
        }

        private void ClearFields(Func<Village.Resident, int> plotsOf)
        {
            for (var i = 0; i < village.Farms.Count; i++)
            {
                village.Farms[i].Clear();
                village.Farms[i].SetOwned(i < village.Residents.Count ? plotsOf(village.Residents[i]) : 0);
            }
        }

        private void Tag(Village.Resident resident, string note = "", string tone = "status--ready", string speech = "") =>
            tags.Set(resident.Player.Id, resident.Farmer, UiText.Plain(resident.Player.Name), note, tone, speech);

        private static int PlotsOf(FarmingView view, Village.Resident resident) =>
            view.Standings.FirstOrDefault(s => s.PlayerId == resident.Player.Id)?.Plots ?? 0;

        /// <summary>Only the latest speaker gets a bubble, so bubbles never cover each other.</summary>
        private static string LastWords(RoomSnapshot room, string playerId)
        {
            var last = room.Chat.LastOrDefault(m => !m.System);
            return last?.PlayerId == playerId && room.ServerTime - last.At < SpeechMs ? UiText.Plain(last.Text) : "";
        }

        /// <summary>Your farm first, then a visit to every other farm, then home again before the season ends.</summary>
        private int TourStop()
        {
            var others = village.Residents.Count - 1;
            var elapsed = Time.time - harvestStarted - OwnFarmSeconds;
            if (elapsed < 0f || others < 1) return 0;
            var left = elapsed + client.PhaseSecondsLeft - TourMarginSeconds;
            var stop = Mathf.FloorToInt(elapsed / Mathf.Clamp(left / others, 0.5f, MaxTourSeconds));
            return stop < others ? stop + 1 : 0;
        }

        private static CameraRig.Shot Orbit(CameraRig.Shot shot, float degrees)
        {
            shot.direction = Quaternion.Euler(0f, degrees, 0f) * shot.direction;
            return shot;
        }
    }
}
