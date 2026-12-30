// The long-term village half of PartyClient: the farm key on this device, and the farm actions.
using System;
using System.Threading.Tasks;
using UnityEngine;

namespace MarketCrash.Net
{
    public partial class PartyClient
    {
        private const string PrefFarmKey = "party.farmKey:";
        private const string LostKeySuffix = ":lost";

        private bool wantsVillage;

        /// <summary>Fired on the main thread with every new snapshot, and with null when the village closes.</summary>
        public event Action<VillageSnapshot> VillageChanged;

        /// <summary>The open village, or null.</summary>
        public VillageSnapshot Village { get; private set; }

        /// <summary>Whether this device holds the key to a farm on the current server.</summary>
        public bool HasFarm => PlayerPrefs.HasKey(FarmKeyPref);

        private string FarmKeyPref => PrefFarmKey + serverUrl;

        public Task FoundVillage(string playerName) => Settle(VillageEvents.Found, new { name = playerName });

        public Task JoinVillage(string code, string playerName) =>
            Settle(VillageEvents.Join, new { code = code.Trim().ToUpperInvariant(), name = playerName });

        public async Task OpenVillage()
        {
            wantsVillage = true;
            try
            {
                Remember(await Call<AccountInfo>(VillageEvents.Open, new { key = PlayerPrefs.GetString(FarmKeyPref) }));
            }
            catch (ActionException e) when (e.Code == "not_found")
            {
                SetFarmKeyAside();
                CloseVillage();
                throw;
            }
        }

        public void CloseVillage()
        {
            wantsVillage = false;
            if (IsConnected) _ = Call<object>(VillageEvents.Close, new { });
            Village = null;
            VillageChanged?.Invoke(null);
        }

        public Task PlantPlot(int plot, string crop) => Call<object>(VillageEvents.Plant, new { plot, crop });
        public Task HarvestPlots(int[] plots) => Call<object>(VillageEvents.Harvest, new { plots });
        public Task BuyLand() => Call<object>(VillageEvents.BuyLand, new { });
        public Task Upgrade(string what) => Call<object>(VillageEvents.Upgrade, new { what });
        public Task BuyAnimal(string kind) => Call<object>(VillageEvents.BuyAnimal, new { kind });
        public Task SellAnimal(string kind) => Call<object>(VillageEvents.SellAnimal, new { kind });
        public Task Sell(string crop, int crates) => Call<object>(VillageEvents.Sell, new { crop, crates });
        /// <summary>Puts crates on the cart for the next market day. They stay there.</summary>
        public Task LoadCart(string crop, int crates) => Call<object>(VillageEvents.LoadCart, new { crop, crates });
        public Task Deliver(int order) => Call<object>(VillageEvents.Deliver, new { order });
        public Task Decline(int order) => Call<object>(VillageEvents.Decline, new { order });
        /// <summary>Sells everything your animals have ready.</summary>
        public Task CollectProducts() => Call<object>(VillageEvents.Collect, new { });

        private async Task Settle(string eventName, object payload)
        {
            if (HasFarm) throw new ActionException("You already have a farm on this server");
            wantsVillage = true;
            try
            {
                var farm = await Call<FarmKey>(eventName, payload);
                KeepFarmKey(farm.Key);
                Remember(new AccountInfo());
            }
            catch (ActionException)
            {
                CloseVillage();
                throw;
            }
        }

        private void KeepFarmKey(string key)
        {
            PlayerPrefs.SetString(FarmKeyPref, key);
            PlayerPrefs.Save();
        }

        /// <summary>Keeps an unknown key under another name, in case the server lost its data only for now.</summary>
        private void SetFarmKeyAside()
        {
            PlayerPrefs.SetString(FarmKeyPref + LostKeySuffix, PlayerPrefs.GetString(FarmKeyPref));
            PlayerPrefs.DeleteKey(FarmKeyPref);
            PlayerPrefs.Save();
        }

        private void ListenToVillage(SocketIOUnity current) =>
            current.OnUnityThread(VillageEvents.State, response =>
            {
                if (socket != current || !wantsVillage) return;
                Village = response.GetValue<VillageSnapshot>();
                ClockOffsetMs = Village.ServerTime - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                VillageChanged?.Invoke(Village);
            });

        private async Task ReopenVillage()
        {
            if (!wantsVillage || !HasFarm) return;
            try
            {
                await OpenVillage();
            }
            catch (ActionException e)
            {
                Debug.LogWarning($"[PartyClient] Could not reopen the farm: {e.Message}");
            }
        }
    }
}
