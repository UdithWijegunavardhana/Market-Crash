using System.Linq;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>The field that belongs to everyone. Who plants and waters more gets more of the harvest.</summary>
    public class FieldPage : TogetherPage
    {
        private readonly Label title;
        private readonly Label note;
        private readonly Label shares;
        private readonly VisualElement cropRow;
        private readonly Chooser crops;
        private readonly Button plantButton;
        private readonly Button waterButton;
        private readonly Button harvestButton;

        public FieldPage(VisualElement panel) : base(panel, "field", PageGroup.Town, Sight.Field)
        {
            title = Root.Q<Label>("field-title");
            note = Root.Q<Label>("field-note");
            shares = Root.Q<Label>("field-shares");
            cropRow = Root.Q("field-crop");
            plantButton = Root.Q<Button>("field-plant-button");
            waterButton = Root.Q<Button>("field-water-button");
            harvestButton = Root.Q<Button>("field-harvest-button");
            crops = new Chooser(ShowPlanting);
            cropRow.Add(crops);
            plantButton.clicked += () => Run(Client.PlantRow(CropToPlant));
            waterButton.clicked += () => Run(Client.WaterField());
            harvestButton.clicked += () => Run(Client.HarvestField());
        }

        private static SharedField Field => Village.Field;

        private string CropToPlant => Field.Crop ?? crops.PickedId;

        public override void Refresh()
        {
            var now = Client.ServerNowMs;
            var isRipe = Field?.IsRipe(now) == true;
            var isGrowing = Field?.Crop != null && !isRipe;
            var canPlant = Field != null && Field.Yours > 0 && (Field.Crop == null || isGrowing && now <= Field.SowingEndsAt);
            cropRow.EnableInClassList("hidden", Field == null || Field.Crop != null);
            plantButton.EnableInClassList("hidden", !canPlant);
            waterButton.EnableInClassList("hidden", !isGrowing);
            harvestButton.EnableInClassList("hidden", !isRipe);
            shares.EnableInClassList("hidden", Field == null || Field.Shares.Count == 0);
            if (Field == null)
            {
                title.text = "The village field";
                note.text = "It needs a neighbour. Invite a friend, and grow something big together.";
                return;
            }
            title.text = Field.Crop == null ? "The village field is empty" : $"{Village.CropOf(Field.Crop).Name}: {(isRipe ? "ripe!" : $"ready in {UiText.TimeLeft(Field.ReadyAt, now)}")}";
            note.text = NoteFor(isRipe, canPlant, now);
            shares.text = $"Harvest so far: {string.Join(", ", Field.Shares.OrderByDescending(share => share.Value).Select(share => $"{UiText.Plain(Village.NameOf(share.Key))} {share.Value}"))}";
            waterButton.text = Field.Watered ? "Watered until the next market" : "Water";
            waterButton.SetEnabled(!Field.Watered);
            crops.Show(OptionsOf(KnownToAll()));
            ShowPlanting();
        }

        private static string NoteFor(bool isRipe, bool canPlant, long now)
        {
            if (isRipe) return "Anyone can bring it in. Every farmer gets their share straight to the store.";
            if (Field.Crop == null) return "Whoever plants the first row picks the crop. The harvest is split by who planted and watered.";
            var rows = $"{Field.Rows} of {Field.MostRows} rows are planted.";
            return canPlant ? $"{rows} More can go in for {UiText.TimeLeft(Field.SowingEndsAt, now)}." : $"{rows} Watering makes it ripen sooner, and your share bigger.";
        }

        private void ShowPlanting()
        {
            var crop = Village.CropOf(CropToPlant);
            plantButton.text = $"Plant a row for {UiText.Plural(crop.SeedCost, "coin")}";
        }
    }
}
