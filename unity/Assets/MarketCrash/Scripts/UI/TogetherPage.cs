using System.Threading.Tasks;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>One page of the village panel. For a page named "talk" these are the elements talk-page and talk-page-button.</summary>
    public abstract class TogetherPage
    {
        private readonly Label error;

        protected TogetherPage(VisualElement panel, string name)
        {
            Name = name;
            Root = panel.Q($"{name}-page");
            Opener = panel.Q<Button>($"{name}-page-button");
            error = panel.Q<Label>("together-error");
        }

        public string Name { get; }
        public Button Opener { get; }

        protected VisualElement Root { get; }

        protected static PartyClient Client => PartyClient.Instance;
        protected static VillageSnapshot Village => Client.Village;
        protected static bool IsAlone => Village.Farms.Count < 2;

        /// <summary>Redraws from the newest snapshot. Only called while the page is open.</summary>
        public abstract void Refresh();

        public void SetOpen(bool open)
        {
            Root.EnableInClassList("hidden", !open);
            Opener.EnableInClassList("button--quiet", !open);
        }

        /// <summary>Runs an action and shows what went wrong.</summary>
        protected void Run(Task action) => UiActions.Run(action, error);
    }
}
