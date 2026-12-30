using System.Collections.Generic;
using System.Linq;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>
    /// Everything the farmers of a village share, in three groups of pages: what they do with each other, the places of
    /// the village, and what you have earned.
    /// </summary>
    public class TogetherPanel
    {
        private readonly VisualElement panel;
        private readonly Label error;
        private readonly TogetherPage[] pages;
        private readonly TalkPage talk;
        private readonly InvitePage invite;
        private readonly Dictionary<PageGroup, TogetherPage> lastOpen = new Dictionary<PageGroup, TogetherPage>();

        private TogetherPage open;

        public TogetherPanel(VisualElement panel)
        {
            this.panel = panel;
            error = panel.Q<Label>("together-error");
            talk = new TalkPage(panel);
            invite = new InvitePage(panel);
            pages = new TogetherPage[]
            {
                talk, new DealsPage(panel), new TradePage(panel), new RankingPage(panel), invite,
                new ShopPage(panel), new GoalPage(panel), new TownPage(panel), new FieldPage(panel), new FairPage(panel), new MerchantPage(panel),
                new ProfilePage(panel),
            };
            foreach (var page in pages) page.Opener.clicked += () => Show(page);
            panel.Q<Button>("together-close-button").clicked += Close;
        }

        public bool IsOpen => !panel.ClassListContains("hidden");

        /// <summary>What the open page is about, so the camera can go there.</summary>
        public Sight Sight => IsOpen && open.IsOffered ? open.Sight : Sight.Farm;

        public VisualElement Element => panel;

        /// <summary>Opens the page of this group that was open last.</summary>
        public void Open(PageGroup group, VillageSnapshot village)
        {
            panel.RemoveFromClassList("hidden");
            var known = lastOpen.TryGetValue(group, out var last) && last.IsOffered;
            Show(known ? last : group == PageGroup.People && village.Farms.Count < 2 ? invite : pages.First(page => page.Group == group));
        }

        public bool IsOpenAt(PageGroup group) => IsOpen && open.Group == group;

        public void Close() => panel.AddToClassList("hidden");

        /// <summary>Forgets the pages, for when the player goes to another village.</summary>
        public void Reset()
        {
            Close();
            lastOpen.Clear();
            invite.Reset();
        }

        /// <summary>Redraws after news from the server.</summary>
        public void Refresh()
        {
            if (!IsOpen) return;
            ShowTabs();
            open.Refresh();
        }

        private void Show(TogetherPage page)
        {
            open = page;
            lastOpen[page.Group] = page;
            UiActions.SetError(error, "");
            foreach (var other in pages) other.SetOpen(other == page);
            ShowTabs();
            page.Refresh();
        }

        private void ShowTabs()
        {
            foreach (var page in pages) page.Opener.EnableInClassList("hidden", page.Group != open.Group || !page.IsOffered && page != open);
        }
    }
}
