using System;
using System.Threading.Tasks;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>What the tabs of the farm can ask of the screen around them.</summary>
    public interface IVillageDesk
    {
        /// <summary>Runs an action and shows what went wrong, or else the message.</summary>
        void Act(Task action, string message = null);

        /// <summary>Clears the last message and redraws.</summary>
        void Refresh();
    }

    /// <summary>
    /// One tab of the farm's panel: a button to open it, a row of tiles, buttons that act on the picked tile, and a line
    /// about it. For a tab named "seed" these are the elements seed-tab, seed-list and seed-row.
    /// </summary>
    public abstract class VillageTab
    {
        private readonly Button opener;
        private readonly VisualElement list;
        private readonly VisualElement buttons;

        protected VillageTab(VisualElement root, string name, IVillageDesk desk, Action<VillageTab> opened)
        {
            Desk = desk;
            opener = root.Q<Button>($"{name}-tab");
            list = root.Q($"{name}-list");
            buttons = root.Q($"{name}-row");
            Tiles = new PickTiles(list, desk.Refresh);
            opener.clicked += () => opened(this);
        }

        /// <summary>One line about the picked tile.</summary>
        public string Hint { get; protected set; } = "";

        protected IVillageDesk Desk { get; }
        protected PickTiles Tiles { get; }

        protected static PartyClient Client => PartyClient.Instance;
        protected static VillageSnapshot Village => Client.Village;
        protected static OwnFarm Own => Village.Own;

        /// <summary>Redraws from the newest snapshot and the clock. Called often.</summary>
        public abstract void Refresh();

        public void SetOpen(bool open)
        {
            opener.EnableInClassList("tab--open", open);
            list.EnableInClassList("hidden", !open);
            buttons.EnableInClassList("hidden", !open);
        }
    }
}
