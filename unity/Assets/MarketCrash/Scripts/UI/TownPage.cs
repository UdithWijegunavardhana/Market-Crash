using System.Linq;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>What the town has ordered, and who is mayor and weather watcher this week. The mayor picks what the town wants.</summary>
    public class TownPage : TogetherPage
    {
        private readonly Label note;
        private readonly VisualElement wants;
        private readonly VisualElement jobs;
        private readonly VisualElement choosing;
        private readonly Button chooseButton;
        private readonly Chooser crops;

        public TownPage(VisualElement panel) : base(panel, "town", PageGroup.Town, Sight.Square)
        {
            note = Root.Q<Label>("town-note");
            wants = Root.Q("town-wants");
            jobs = Root.Q("town-jobs");
            choosing = Root.Q("mayor-choosing");
            chooseButton = Root.Q<Button>("mayor-button");
            crops = new Chooser(ShowChoice);
            choosing.Insert(0, crops);
            chooseButton.clicked += () => Run(Client.ChooseWanted(crops.PickedId));
        }

        public override void Refresh()
        {
            var order = Village.TownOrder;
            var yours = order.Mine > 0 ? $" You brought {order.Mine}." : "";
            var left = UiText.TimeLeft(order.EndsAt, Client.ServerNowMs);
            note.text = order.IsDone
                ? $"The town has everything it asked for.{yours} The next order comes in {left}."
                : $"{order.Pays} coins a crate, and {order.Bonus} more for each if all come within {left}.{yours} Nobody sees who brings how much.";
            wants.Clear();
            wants.Add(WantRow(order.Crop, Village.CropOf(order.Crop).Name, order.Got, order.Crates, Client.SupplyTown));
            ShowJobs();
        }

        private void ShowJobs()
        {
            jobs.Clear();
            var isMayor = Village.Jobs?.Mayor == Village.You;
            choosing.EnableInClassList("hidden", !isMayor);
            if (Village.Jobs == null)
            {
                jobs.Add(UiElements.Text("With a neighbour, the village has a mayor and a weather watcher.", "muted", "together-note"));
                return;
            }
            jobs.Add(JobRow("shop", "Mayor", Village.Jobs.Mayor, isMayor ? MayorNote() : "Picks what the town wants, and knows it one market before you"));
            jobs.Add(JobRow("cloudy", "Weather watcher", Village.Jobs.Watcher, "Sees the weather twice as far ahead. You can ask, but is it true?"));
            if (!isMayor) return;
            crops.Show(OptionsOf(KnownToAll().Where(crop => crop.Id != Village.MarketDay.Wanted)));
            ShowChoice();
        }

        private static string MayorNote() => Village.Own.NextWanted == null
            ? "Pick what the town wants at the market after the next one. Nobody else knows yet."
            : $"The town will want {Village.CropOf(Village.Own.NextWanted).Many} at the market after the next one. Only you know.";

        private void ShowChoice()
        {
            var isPicked = crops.PickedId == Village.Own.NextWanted;
            chooseButton.text = isPicked ? "Picked" : "Pick";
            chooseButton.SetEnabled(!isPicked);
        }

        private static VisualElement JobRow(string icon, string job, string farmId, string caption)
        {
            var row = UiElements.Box("list-row", "story-row");
            row.Add(UiElements.Icon(icon));
            row.Add(UiElements.TitleAndCaption($"{job}: {(farmId == Village.You ? "you" : UiText.Plain(Village.NameOf(farmId)))}", caption));
            return row;
        }
    }
}
