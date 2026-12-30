// The long-term village half of PartyClient: the farm keys on this device, and the farm actions.
using System;
using System.Threading.Tasks;
using UnityEngine;

namespace MarketCrash.Net
{
    public partial class PartyClient
    {
        private const string PrefFarmKey = "party.farmKey:";
        private const string PrefFriendsCode = "party.friendsCode:";
        private const string LostKeySuffix = ":lost";

        private bool wantsVillage;
        /// <summary>Where the key of the open farm is kept.</summary>
        private string openKeyPref;

        /// <summary>Fired on the main thread with every new snapshot, and with null when the village closes.</summary>
        public event Action<VillageSnapshot> VillageChanged;

        /// <summary>The open village, or null.</summary>
        public VillageSnapshot Village { get; private set; }

        /// <summary>Whether this device holds the key to your own farm on the current server.</summary>
        public bool HasFarm => PlayerPrefs.HasKey(FarmKeyPref);

        /// <summary>Code of the friends' village you were in last. Empty while there is none.</summary>
        public string FriendsCode => PlayerPrefs.GetString(PrefFriendsCode + serverUrl, "");

        private string FarmKeyPref => PrefFarmKey + serverUrl;

        public async Task FoundVillage(string playerName)
        {
            if (HasFarm) throw new ActionException("You already have a farm on this server");
            var farm = await Settle(VillageEvents.Found, new { name = playerName });
            KeepKey(FarmKeyPref, farm.Key);
            Remember(new AccountInfo());
        }

        public Task OpenVillage() => Open(FarmKeyPref);

        /// <summary>Makes a village to play with friends in. Your own farm stays as it is.</summary>
        public async Task FoundFriendsVillage(string playerName) =>
            KeepFriendsKey(await Settle(VillageEvents.Found, new { name = playerName, friends = true }));

        /// <summary>Goes to your farm in a friend's village, or starts one there.</summary>
        public async Task JoinVillage(string code, string playerName)
        {
            code = code.Trim().ToUpperInvariant();
            if (PlayerPrefs.HasKey(FriendsKeyPref(code))) await OpenFriendsVillage(code);
            else KeepFriendsKey(await Settle(VillageEvents.Join, new { code, name = playerName }));
        }

        public async Task OpenFriendsVillage(string code)
        {
            await Open(FriendsKeyPref(code));
            RememberFriends(code);
        }

        private async Task Open(string keyPref)
        {
            wantsVillage = true;
            openKeyPref = keyPref;
            try
            {
                var account = await Call<AccountInfo>(VillageEvents.Open, new { key = PlayerPrefs.GetString(keyPref) });
                if (keyPref == FarmKeyPref) Remember(account);
            }
            catch (ActionException e) when (e.Code == "not_found")
            {
                SetKeyAside(keyPref);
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

        private async Task<FarmKey> Settle(string eventName, object payload)
        {
            wantsVillage = true;
            try
            {
                return await Call<FarmKey>(eventName, payload);
            }
            catch (ActionException)
            {
                CloseVillage();
                throw;
            }
        }

        private string FriendsKeyPref(string code) => $"{FarmKeyPref}:{code}";

        private void KeepKey(string keyPref, string key)
        {
            openKeyPref = keyPref;
            PlayerPrefs.SetString(keyPref, key);
            PlayerPrefs.Save();
        }

        private void KeepFriendsKey(FarmKey farm)
        {
            KeepKey(FriendsKeyPref(farm.Code), farm.Key);
            RememberFriends(farm.Code);
        }

        private void RememberFriends(string code)
        {
            PlayerPrefs.SetString(PrefFriendsCode + serverUrl, code);
            PlayerPrefs.Save();
        }

        /// <summary>Keeps an unknown key under another name, in case the server lost its data only for now.</summary>
        private void SetKeyAside(string keyPref)
        {
            PlayerPrefs.SetString(keyPref + LostKeySuffix, PlayerPrefs.GetString(keyPref));
            PlayerPrefs.DeleteKey(keyPref);
            if (keyPref == FriendsKeyPref(FriendsCode)) PlayerPrefs.DeleteKey(PrefFriendsCode + serverUrl);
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
            if (!wantsVillage || openKeyPref == null || !PlayerPrefs.HasKey(openKeyPref)) return;
            try
            {
                await Open(openKeyPref);
            }
            catch (ActionException e)
            {
                Debug.LogWarning($"[PartyClient] Could not reopen the farm: {e.Message}");
            }
        }
    }
}
