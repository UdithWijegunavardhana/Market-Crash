// C# mirror of packages/village/src/account.ts and friends.ts: players with their farms, friends and invites.
using System.Collections.Generic;
using System.Linq;

namespace MarketCrash.Net
{
    public static class AccountEvents
    {
        public const string SignUp = "account:signUp";
        public const string SignIn = "account:signIn";
        public const string Resume = "account:resume";
        public const string Password = "account:password";
        public const string Recover = "account:recover";
        public const string NewCode = "account:newCode";
        public const string SignOut = "account:signOut";
        /// <summary>Server to client. Null when this device was signed out.</summary>
        public const string State = "account:state";
    }

    public static class FriendEvents
    {
        public const string Ask = "friends:ask";
        public const string Answer = "friends:answer";
        public const string Remove = "friends:remove";
        public const string Block = "friends:block";
        public const string Unblock = "friends:unblock";
        public const string Invite = "friends:invite";
        public const string AnswerInvite = "friends:answerInvite";
    }

    public class Session
    {
        public string Login { get; set; }
        /// <summary>Signs this device in again.</summary>
        public string Token { get; set; }
        /// <summary>Farm keys from this device whose farms now belong to the account.</summary>
        public List<string> Claimed { get; set; } = new List<string>();
        /// <summary>Opens the account when the password is forgotten. Null unless it is new.</summary>
        public string RecoveryCode { get; set; }
    }

    public class PlayerSnapshot
    {
        public string Login { get; set; }
        public List<PlayerFarm> Farms { get; set; } = new List<PlayerFarm>();
        public List<Friend> Friends { get; set; } = new List<Friend>();
        public List<Invite> Invites { get; set; } = new List<Invite>();
        /// <summary>Logins of players who cannot ask or invite you.</summary>
        public List<string> Blocked { get; set; } = new List<string>();
        /// <summary>False for accounts from before there were recovery codes.</summary>
        public bool HasRecoveryCode { get; set; }

        /// <summary>The farm outside of friends' villages, or null.</summary>
        public PlayerFarm OwnFarm => Farms.FirstOrDefault(farm => !farm.Friends);

        public List<PlayerFarm> FriendsFarms => Farms.Where(farm => farm.Friends).ToList();

        /// <summary>Friend requests and invites that wait for an answer.</summary>
        public int Waiting => Invites.Count + Friends.Count(friend => friend.Status == Friend.Asks);
    }

    public class PlayerFarm
    {
        public string FarmId { get; set; }
        /// <summary>Code of its village.</summary>
        public string Code { get; set; }
        public bool Friends { get; set; }
        public List<string> Farmers { get; set; } = new List<string>();
    }

    public class Friend
    {
        public const string Agreed = "friend";
        public const string Asked = "asked";
        public const string Asks = "asks";

        public string Login { get; set; }
        public bool Online { get; set; }
        /// <summary>friend: both agreed. asked: you asked them. asks: they asked you.</summary>
        public string Status { get; set; }
    }

    public class Invite
    {
        public string Code { get; set; }
        /// <summary>Login of the friend who sent it.</summary>
        public string From { get; set; }
        public List<string> Farmers { get; set; } = new List<string>();
    }
}
