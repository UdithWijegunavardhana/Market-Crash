// The login half of PartyClient: one farm on several devices.
using System.Threading.Tasks;
using UnityEngine;

namespace MarketCrash.Net
{
    public partial class PartyClient
    {
        private const string PrefLogin = "party.login:";

        /// <summary>The login of the farm on this device. Empty while it has none.</summary>
        public string Login => PlayerPrefs.GetString(PrefLogin + serverUrl, "");

        /// <summary>Gives your farm a login, or its login a new password. The server only does this for an open farm.</summary>
        public async Task ProtectFarm(string login, string password)
        {
            await Call<AccountInfo>(VillageEvents.Open, new { key = PlayerPrefs.GetString(FarmKeyPref) });
            try
            {
                Remember(await Call<AccountInfo>(AccountEvents.Protect, new { login, password }));
            }
            finally
            {
                CloseVillage();
            }
        }

        /// <summary>Opens the farm of a login, and keeps a key to it on this device.</summary>
        public async Task SignIn(string login, string password)
        {
            if (HasFarm) throw new ActionException("This device already has a farm. Sign out of it first.");
            wantsVillage = true;
            try
            {
                var farm = await Call<SignedInFarm>(AccountEvents.SignIn, new { login, password });
                KeepKey(FarmKeyPref, farm.Key);
                Remember(new AccountInfo { Login = farm.Login });
            }
            catch (ActionException)
            {
                CloseVillage();
                throw;
            }
        }

        /// <summary>Forgets the farm on this device. Its login still opens it.</summary>
        public async Task SignOut()
        {
            await Call<AccountInfo>(VillageEvents.Open, new { key = PlayerPrefs.GetString(FarmKeyPref) });
            await Call<object>(AccountEvents.SignOut, new { });
            PlayerPrefs.DeleteKey(FarmKeyPref);
            Remember(new AccountInfo());
            CloseVillage();
        }

        private void Remember(AccountInfo account)
        {
            PlayerPrefs.SetString(PrefLogin + serverUrl, account?.Login ?? "");
            PlayerPrefs.Save();
        }
    }
}
