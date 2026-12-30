using System;
using System.Linq;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>A friend's invite on the home screen. Shows one at a time: answering it brings up the next.</summary>
    public class InviteCard
    {
        private readonly VisualElement card;
        private readonly Label title;
        private readonly Label farmers;

        private Invite invite;

        /// <param name="join">Accepts the invite with this code.</param>
        /// <param name="decline">Turns it down.</param>
        public InviteCard(VisualElement card, Action<string> join, Action<string> decline)
        {
            this.card = card;
            title = card.Q<Label>("invite-title");
            farmers = card.Q<Label>("invite-farmers");
            card.Q<Button>("invite-join-button").clicked += () => join(invite.Code);
            card.Q<Button>("invite-decline-button").clicked += () => decline(invite.Code);
        }

        /// <param name="player">Null when signed out.</param>
        public void Show(PlayerSnapshot player)
        {
            invite = player?.Invites.FirstOrDefault();
            card.EnableInClassList("hidden", invite == null);
            if (invite == null) return;
            title.text = $"{invite.From} invites you";
            farmers.text = $"Village of {UiText.Plain(string.Join(", ", invite.Farmers))}";
        }
    }
}
