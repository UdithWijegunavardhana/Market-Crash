// The long-term village half of PartyClient: the farm keys on this device, and the farm actions.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace MarketCrash.Net
{
    public partial class PartyClient
    {
        private const string PrefFarmKey = "party.farmKey:";
        private const string PrefFriendsCodes = "party.friendsCode:";
        private const string PrefLastVillage = "party.lastVillage:";
        private const string LostKeySuffix = ":lost";
        private const char CodeSeparator = ',';

        private bool wantsVillage;
        /// <summary>What opens the current farm again after a lost connection: its key, or its id for a signed-in player.</summary>
        private object openWith;

        /// <summary>Fired on the main thread with every new snapshot, and with null when the village closes.</summary>
        public event Action<VillageSnapshot> VillageChanged;

        /// <summary>Fired on the main thread when the founder of the open village has sent you away.</summary>
        public event Action SentAway;

        /// <summary>The open village, or null.</summary>
        public VillageSnapshot Village { get; private set; }

        /// <summary>Whether you have your own farm on the current server.</summary>
        public bool HasFarm => Player != null ? Player.OwnFarm != null : PlayerPrefs.HasKey(FarmKeyPref);

        /// <summary>Code of the friends' village you were in last. Empty while there is none.</summary>
        public string FriendsCode
        {
            get
            {
                if (Player == null) return DeviceCodes().FirstOrDefault() ?? "";
                var last = PlayerPrefs.GetString(PrefLastVillage + serverUrl, "");
                var farms = Player.FriendsFarms;
                return farms.Any(farm => farm.Code == last) ? last : farms.FirstOrDefault()?.Code ?? "";
            }
        }

        private string FarmKeyPref => PrefFarmKey + serverUrl;

        public async Task FoundVillage(string playerName)
        {
            if (HasFarm) throw new ActionException("You already have a farm on this server");
            var farm = await Settle(VillageEvents.Found, new { name = playerName });
            if (farm.Key != null) PlayerPrefs.SetString(FarmKeyPref, farm.Key);
            PlayerPrefs.Save();
        }

        public Task OpenVillage() => Player != null ? OpenFarm(Player.OwnFarm.FarmId) : OpenWithKey(FarmKeyPref);

        /// <summary>Makes a village to play with friends in. Your own farm stays as it is.</summary>
        public Task FoundFriendsVillage(string playerName) =>
            SettleWithFriends(VillageEvents.Found, new { name = playerName, friends = true });

        /// <summary>Goes to your farm in a friend's village, or starts one there.</summary>
        public Task JoinVillage(string code, string playerName)
        {
            code = code.Trim().ToUpperInvariant();
            return Player == null && PlayerPrefs.HasKey(FriendsKeyPref(code))
                ? OpenFriendsVillage(code)
                : SettleWithFriends(VillageEvents.Join, new { code, name = playerName });
        }

        public async Task OpenFriendsVillage(string code)
        {
            var farm = Player?.Farms.Find(known => known.Code == code);
            await (farm != null ? OpenFarm(farm.FarmId) : OpenWithKey(FriendsKeyPref(code)));
            RememberFriends(code);
        }

        private async Task OpenFarm(string farmId)
        {
            wantsVillage = true;
            openWith = new { farmId };
            await Call<object>(VillageEvents.Open, openWith);
        }

        private async Task OpenWithKey(string keyPref)
        {
            wantsVillage = true;
            openWith = new { key = PlayerPrefs.GetString(keyPref) };
            try
            {
                await Call<object>(VillageEvents.Open, openWith);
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
            openWith = null;
            if (IsConnected) _ = Call<object>(VillageEvents.Close, new { });
            Village = null;
            VillageChanged?.Invoke(null);
        }

        public Task PlantPlot(int plot, string crop, bool giant = false) => Call<object>(VillageEvents.Plant, new { plot, crop, giant });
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
        /// <param name="crop">Only for lines that need one.</param>
        public Task Say(string line, string crop = null) => Call<object>(VillageEvents.Say, new { line, crop });
        /// <summary>Brings crates to the goal of the village.</summary>
        public Task HelpVillage(string crop, int crates) => Call<object>(VillageEvents.Help, new { crop, crates });
        /// <param name="price">For all crates together. 0 is a gift.</param>
        public Task MakeOffer(string to, string crop, int crates, int price) => Call<object>(VillageEvents.Offer, new { to, crop, crates, price });
        public Task AnswerOffer(int offer, bool accept) => Call<object>(VillageEvents.AnswerOffer, new { offer, accept });
        public Task TakeBackOffer(int offer) => Call<object>(VillageEvents.TakeBackOffer, new { offer });
        /// <summary>Which crop you think most crates will come of. It can be changed until the market opens.</summary>
        public Task GuessMarket(string crop) => Call<object>(VillageEvents.Guess, new { crop });
        /// <summary>Lets the slowest plant of a neighbour ripen sooner.</summary>
        public Task WaterFor(string farm) => Call<object>(VillageEvents.Water, new { farm });
        /// <summary>Brings crates to the order of the town.</summary>
        public Task SupplyTown(int crates) => Call<object>(VillageEvents.Supply, new { crates });
        /// <summary>Asks a neighbour for a secret deal about the next market.</summary>
        public Task ProposeDeal(string to, Vow gives, Vow wants) => Call<object>(VillageEvents.ProposeDeal, new { to, gives = new { kind = gives.Kind, crop = gives.Crop }, wants = new { kind = wants.Kind, crop = wants.Crop } });
        public Task AnswerDeal(int deal, bool accept) => Call<object>(VillageEvents.AnswerDeal, new { deal, accept });
        public Task TakeBackDeal(int deal) => Call<object>(VillageEvents.TakeBackDeal, new { deal });
        /// <summary>Pays for a look at the cart of a neighbour.</summary>
        public Task SpyOn(string farm) => Call<object>(VillageEvents.Spy, new { farm });
        /// <summary>Shows a crop from your cart to the shopkeeper, who names a first price.</summary>
        public Task StartHaggle(string crop) => Call<object>(VillageEvents.Haggle, new { crop });
        /// <param name="price">For all the crates he looks at.</param>
        public Task AskPrice(int price) => Call<object>(VillageEvents.AskPrice, new { price });
        /// <param name="back">From the cold store to your own, instead of the other way.</param>
        public Task Cool(string crop, int crates, bool back) => Call<object>(VillageEvents.Cool, new { crop, crates, back });
        /// <summary>Picks what the town wants at the market after the next one. Only for the mayor.</summary>
        public Task ChooseWanted(string crop) => Call<object>(VillageEvents.ChooseWanted, new { crop });
        public Task PlantRow(string crop) => Call<object>(VillageEvents.PlantRow, new { crop });
        public Task WaterField() => Call<object>(VillageEvents.WaterField, new { });
        public Task HarvestField() => Call<object>(VillageEvents.HarvestField, new { });
        /// <summary>Brings food to the festival.</summary>
        public Task BringFood(string crop, int crates) => Call<object>(VillageEvents.BringFood, new { crop, crates });
        public Task VoteFor(string farm) => Call<object>(VillageEvents.Vote, new { farm });
        /// <summary>Buys a packet of giant seeds from the merchant.</summary>
        public Task BuySeeds() => Call<object>(VillageEvents.BuySeeds, new { });
        /// <param name="title">Id of a badge, or null.</param>
        /// <param name="hat">Id of a hat, or null for the straw hat.</param>
        public Task Wear(string title, string hat) => Call<object>(VillageEvents.Wear, new { title, hat });
        /// <summary>Sends a neighbour away for good, with the farm. Only for the founder.</summary>
        public Task RemoveNeighbour(string farm) => Call<object>(VillageEvents.Remove, new { farm });
        /// <summary>Sells everything your animals have ready.</summary>
        public Task CollectProducts() => Call<object>(VillageEvents.Collect, new { });

        private async Task<FarmKey> Settle(string eventName, object payload)
        {
            wantsVillage = true;
            try
            {
                var farm = await Call<FarmKey>(eventName, payload);
                openWith = farm.Key != null ? new { key = farm.Key } : (object)new { farmId = farm.FarmId };
                return farm;
            }
            catch (ActionException)
            {
                CloseVillage();
                throw;
            }
        }

        private async Task SettleWithFriends(string eventName, object payload)
        {
            var farm = await Settle(eventName, payload);
            if (farm.Key != null) PlayerPrefs.SetString(FriendsKeyPref(farm.Code), farm.Key);
            RememberFriends(farm.Code);
        }

        private string FriendsKeyPref(string code) => $"{FarmKeyPref}:{code}";

        /// <summary>Friends' villages that this device has a key to, the last one first.</summary>
        private string[] DeviceCodes() =>
            PlayerPrefs.GetString(PrefFriendsCodes + serverUrl, "").Split(new[] { CodeSeparator }, StringSplitOptions.RemoveEmptyEntries);

        private void KeepDeviceCodes(IEnumerable<string> codes) =>
            PlayerPrefs.SetString(PrefFriendsCodes + serverUrl, string.Join(CodeSeparator.ToString(), codes));

        private void RememberFriends(string code)
        {
            if (Player != null) PlayerPrefs.SetString(PrefLastVillage + serverUrl, code);
            else KeepDeviceCodes(new[] { code }.Concat(DeviceCodes().Where(other => other != code)));
            PlayerPrefs.Save();
        }

        /// <summary>Your own farm comes first, so it is the one an account takes.</summary>
        private string[] DeviceKeys() =>
            new[] { FarmKeyPref }.Concat(DeviceCodes().Select(FriendsKeyPref)).Where(PlayerPrefs.HasKey).Select(pref => PlayerPrefs.GetString(pref)).ToArray();

        private void DropKeys(ICollection<string> keys)
        {
            if (keys.Contains(PlayerPrefs.GetString(FarmKeyPref))) PlayerPrefs.DeleteKey(FarmKeyPref);
            var gone = DeviceCodes().Where(code => keys.Contains(PlayerPrefs.GetString(FriendsKeyPref(code)))).ToList();
            foreach (var code in gone) PlayerPrefs.DeleteKey(FriendsKeyPref(code));
            KeepDeviceCodes(DeviceCodes().Except(gone));
        }

        /// <summary>Keeps an unknown key under another name, in case the server lost its data only for now.</summary>
        private void SetKeyAside(string keyPref)
        {
            PlayerPrefs.SetString(keyPref + LostKeySuffix, PlayerPrefs.GetString(keyPref));
            PlayerPrefs.DeleteKey(keyPref);
            KeepDeviceCodes(DeviceCodes().Where(code => FriendsKeyPref(code) != keyPref));
            PlayerPrefs.Save();
        }

        private void ListenToVillage(SocketIOUnity current) =>
            current.OnUnityThread(VillageEvents.State, response =>
            {
                if (socket != current || !wantsVillage) return;
                var village = response.GetValue<VillageSnapshot>();
                if (village == null)
                {
                    CloseVillage();
                    SentAway?.Invoke();
                    return;
                }
                Village = village;
                ClockOffsetMs = Village.ServerTime - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                VillageChanged?.Invoke(Village);
            });

        private async Task ReopenVillage()
        {
            if (!wantsVillage || openWith == null) return;
            try
            {
                await Call<object>(VillageEvents.Open, openWith);
            }
            catch (ActionException e)
            {
                Debug.LogWarning($"[PartyClient] Could not reopen the farm: {e.Message}");
            }
        }
    }
}
