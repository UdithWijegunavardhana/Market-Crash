// The account half of PartyClient: signing in, friends and invites.
using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace MarketCrash.Net
{
    public partial class PartyClient
    {
        private const string PrefToken = "party.accountToken:";

        /// <summary>Fired on the main thread with every new snapshot, and with null after signing out.</summary>
        public event Action<PlayerSnapshot> PlayerChanged;

        /// <summary>The signed-in player, or null.</summary>
        public PlayerSnapshot Player { get; private set; }

        /// <summary>Connected, and the server knows who you are if you are signed in on this device.</summary>
        public bool IsReady => IsConnected && identified;

        /// <summary>An account holds one farm of your own. A second one made on this device stays here, for when you sign out.</summary>
        public bool HasFarmLeftBehind => Player != null && PlayerPrefs.HasKey(FarmKeyPref);

        private bool identified;

        private string TokenPref => PrefToken + serverUrl;

        /// <summary>Makes an account and moves the farms of this device into it.</summary>
        /// <returns>The recovery code, which is never sent again.</returns>
        public Task<string> SignUp(string login, string password) => StartSession(AccountEvents.SignUp, new { login, password, keys = DeviceKeys() });

        /// <summary>Farms of this device move into the account too, unless it already has its own farm.</summary>
        /// <returns>Null, as the recovery code stays the same.</returns>
        public Task<string> SignIn(string login, string password) => StartSession(AccountEvents.SignIn, new { login, password, keys = DeviceKeys() });

        /// <summary>Sets a new password for who forgot the old one, and signs out all other devices.</summary>
        /// <returns>A new recovery code. The old one is used up.</returns>
        public Task<string> Recover(string login, string code, string password) => StartSession(AccountEvents.Recover, new { login, code, password, keys = DeviceKeys() });

        /// <summary>Replaces the recovery code.</summary>
        public Task<string> NewRecoveryCode(string password) => Call<string>(AccountEvents.NewCode, new { password });

        /// <summary>Signs out all other devices.</summary>
        public Task ChangePassword(string old, string password) => Call<object>(AccountEvents.Password, new { old, password });

        public Task SignOut() => Call<object>(AccountEvents.SignOut, new { });

        public Task AskFriend(string login) => Call<object>(FriendEvents.Ask, new { login });
        public Task AnswerFriend(string login, bool accept) => Call<object>(FriendEvents.Answer, new { login, accept });
        public Task RemoveFriend(string login) => Call<object>(FriendEvents.Remove, new { login });
        /// <summary>Ends a friendship, and refuses all requests from that player. They are not told.</summary>
        public Task Block(string login) => Call<object>(FriendEvents.Block, new { login });
        public Task Unblock(string login) => Call<object>(FriendEvents.Unblock, new { login });
        /// <summary>Invites a friend to the open village.</summary>
        public Task InviteFriend(string login) => Call<object>(FriendEvents.Invite, new { login });
        public Task DeclineInvite(string code) => Call<object>(FriendEvents.AnswerInvite, new { code, accept = false });
        /// <summary>Starts a farm in the village of an invite.</summary>
        public Task AcceptInvite(string code, string playerName) => SettleWithFriends(FriendEvents.AnswerInvite, new { code, accept = true, name = playerName });

        private async Task<string> StartSession(string eventName, object payload)
        {
            var session = await Call<Session>(eventName, payload);
            PlayerPrefs.SetString(TokenPref, session.Token);
            DropKeys(session.Claimed);
            PlayerPrefs.Save();
            PlayerChanged?.Invoke(Player);
            return session.RecoveryCode;
        }

        private void ListenToAccount(SocketIOUnity current) =>
            current.OnUnityThread(AccountEvents.State, response =>
            {
                if (socket != current) return;
                Player = response.GetValue<PlayerSnapshot>();
                if (Player == null) ForgetSession();
                PlayerChanged?.Invoke(Player);
            });

        private void ForgetSession()
        {
            PlayerPrefs.DeleteKey(TokenPref);
            PlayerPrefs.Save();
            CloseVillage();
        }

        /// <summary>After every connect: signs in again, and goes back to the farm that was open.</summary>
        private async Task Return()
        {
            if (!await Identify()) return;
            identified = true;
            PlayerChanged?.Invoke(Player);
            await ReopenVillage();
        }

        /// <returns>False when the connection was lost again.</returns>
        private async Task<bool> Identify()
        {
            while (PlayerPrefs.HasKey(TokenPref))
            {
                try
                {
                    await Call<object>(AccountEvents.Resume, new { token = PlayerPrefs.GetString(TokenPref) });
                    return true;
                }
                catch (ActionException e) when (e.Code == "not_allowed")
                {
                    Player = null;
                    ForgetSession();
                }
                catch (ActionException e)
                {
                    Debug.LogWarning($"[PartyClient] Could not sign in again: {e.Message}");
                    if (e.Code != "timeout") return false;
                }
            }
            return IsConnected;
        }
    }
}
