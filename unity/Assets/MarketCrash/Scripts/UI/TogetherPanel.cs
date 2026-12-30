using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Everything the farmers of a village do together: talk, trade, a common goal, the ranking and invites.</summary>
    public class TogetherPanel
    {
        private readonly VisualElement panel;
        private readonly Label error;
        private readonly TogetherPage[] pages;
        private readonly GoalPage goal;
        private readonly TalkPage talk;
        private readonly InvitePage invite;

        private TogetherPage open;

        public TogetherPanel(VisualElement panel)
        {
            this.panel = panel;
            error = panel.Q<Label>("together-error");
            talk = new TalkPage(panel);
            goal = new GoalPage(panel);
            invite = new InvitePage(panel);
            pages = new TogetherPage[] { talk, new TradePage(panel), goal, new RankingPage(panel), invite };
            foreach (var page in pages) page.Opener.clicked += () => Show(page);
            panel.Q<Button>("together-close-button").clicked += Close;
        }

        public bool IsOpen => !panel.ClassListContains("hidden");

        /// <summary>Whether the goal is on show, so the camera can go there.</summary>
        public bool IsAtGoal => IsOpen && open == goal;

        public VisualElement Element => panel;

        public void Open(VillageSnapshot village)
        {
            panel.RemoveFromClassList("hidden");
            Show(open ?? (village.Farms.Count > 1 ? talk : village.MarketOnly ? (TogetherPage)invite : goal));
        }

        public void Close() => panel.AddToClassList("hidden");

        /// <summary>Forgets the page, for when the player goes to another village.</summary>
        public void Reset()
        {
            Close();
            open = null;
            invite.Reset();
        }

        /// <summary>Redraws after news from the server.</summary>
        public void Refresh()
        {
            if (IsOpen) open.Refresh();
        }

        private void Show(TogetherPage page)
        {
            open = page;
            UiActions.SetError(error, "");
            foreach (var other in pages) other.SetOpen(other == page);
            page.Refresh();
        }
    }
}
