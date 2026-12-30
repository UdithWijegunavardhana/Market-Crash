using System;
using System.Linq;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Extra room for crates that wait for a better market. It costs a little every day.</summary>
    public class ColdStorePart
    {
        private const int Load = 4;

        private readonly Label note;
        private readonly VisualElement row;
        private readonly Button inButton;
        private readonly Button backButton;
        private readonly Chooser crops;

        /// <param name="move">Moves crates of a crop to the cold store, or back.</param>
        public ColdStorePart(VisualElement panel, Action<string, int, bool> move)
        {
            note = panel.Q<Label>("cold-note");
            row = panel.Q("cold-row");
            inButton = row.Q<Button>("cold-in-button");
            backButton = row.Q<Button>("cold-back-button");
            crops = new Chooser(ShowButtons);
            row.Insert(0, crops);
            row.RegisterCallback<ClickEvent>(click => click.StopPropagation());
            inButton.clicked += () => move(crops.PickedId, CratesIn, false);
            backButton.clicked += () => move(crops.PickedId, CratesBack, true);
        }

        private static VillageSnapshot Village => PartyClient.Instance.Village;

        private static OwnFarm Own => Village.Own;

        private int CratesIn => Math.Min(Load, Math.Min(Own.CratesOf(crops.PickedId), Village.ColdStore.Room - Own.Cooled));

        private int CratesBack => Math.Min(Load, Math.Min(Own.ColdCratesOf(crops.PickedId), Own.StoreRoom - Own.Stored));

        public void Show(VillageSnapshot village)
        {
            var inside = village.Crops.Where(crop => Own.ColdCratesOf(crop.Id) > 0).Select(crop => $"{Own.ColdCratesOf(crop.Id)} {crop.Many}").ToList();
            var rent = UiText.Plural(village.ColdStore.Rent, "coin");
            note.text = inside.Count == 0
                ? $"Cold store: empty. Keep up to {village.ColdStore.Room} crates there for a better market, for {rent} a crate and day."
                : $"Cold store {Own.Cooled}/{village.ColdStore.Room}: {string.Join(", ", inside)}. It costs {Own.Cooled * village.ColdStore.Rent} coins a day.";
            crops.Show(village.Crops.Where(crop => Own.CratesOf(crop.Id) + Own.ColdCratesOf(crop.Id) > 0).Select(crop => new Chooser.Option(crop.Id, crop.Name, crop.Id)).ToList());
            row.EnableInClassList("hidden", crops.PickedId == null);
            if (crops.PickedId != null) ShowButtons();
        }

        private void ShowButtons()
        {
            inButton.text = $"Cool {CratesIn}";
            inButton.SetEnabled(CratesIn > 0);
            backButton.text = $"Back {CratesBack}";
            backButton.SetEnabled(CratesBack > 0);
        }
    }
}
