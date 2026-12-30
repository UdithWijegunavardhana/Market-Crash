using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Where the camera looks while a page is open.</summary>
    public enum Sight
    {
        Farm,
        Goal,
        Shop,
        Field,
        Merchant,
        Square,
    }

    /// <summary>Which button opens a page. The pages of one group share a row of tabs.</summary>
    public enum PageGroup
    {
        People,
        Town,
        You,
    }

    /// <summary>One page of the village panel. For a page named "talk" these are the elements talk-page and talk-page-button.</summary>
    public abstract class TogetherPage
    {
        private readonly Label error;

        protected TogetherPage(VisualElement panel, string name, PageGroup group = PageGroup.People, Sight sight = Sight.Farm)
        {
            Name = name;
            Group = group;
            Sight = sight;
            Root = panel.Q($"{name}-page");
            Opener = panel.Q<Button>($"{name}-page-button");
            error = panel.Q<Label>("together-error");
        }

        public string Name { get; }
        public PageGroup Group { get; }
        public Sight Sight { get; }
        public Button Opener { get; }

        /// <summary>Whether there is anything behind the tab now.</summary>
        public virtual bool IsOffered => true;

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

        protected static List<Chooser.Option> OptionsOf(IEnumerable<VillageCrop> crops) => crops.Select(crop => new Chooser.Option(crop.Id, crop.Name, crop.Id)).ToList();

        /// <summary>Crops that every farmer in the village can grow.</summary>
        protected static IEnumerable<VillageCrop> KnownToAll()
        {
            var level = Village.Farms.Min(farm => farm.Level);
            return Village.Crops.Where(crop => crop.Level <= level);
        }

        /// <summary>A crop with how many crates are there, how many are wanted, and a button to bring some.</summary>
        /// <param name="bring">Brings a number of crates.</param>
        protected VisualElement WantRow(string crop, string title, int got, int wants, Func<int, Task> bring)
        {
            var row = UiElements.Box("list-row");
            row.Add(UiElements.Icon(crop));
            row.Add(UiElements.Progress(title, $"{got} of {wants} crates", got, wants));
            var missing = wants - got;
            if (missing <= 0) row.Add(UiElements.Text("Done", "status", "status--ready"));
            else row.Add(BringButton(Math.Min(missing, Village.Own.CratesOf(crop)), bring));
            return row;
        }

        private Button BringButton(int crates, Func<int, Task> bring)
        {
            var button = UiElements.SmallButton(crates == 0 ? "None in store" : $"Bring {crates}", "button--go", () => Run(bring(crates)));
            button.SetEnabled(crates > 0);
            return button;
        }
    }
}
