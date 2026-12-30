using System;
using System.Linq;
using System.Threading.Tasks;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>What the village builds together, and what the town has ordered, with the crates that are still missing.</summary>
    public class GoalPage : TogetherPage
    {
        private readonly Label title;
        private readonly Label reward;
        private readonly Label helpers;
        private readonly VisualElement wants;
        private readonly Label townNote;
        private readonly VisualElement townWants;

        public GoalPage(VisualElement panel) : base(panel, "goal")
        {
            title = Root.Q<Label>("goal-title");
            reward = Root.Q<Label>("goal-reward");
            helpers = Root.Q<Label>("goal-helpers");
            wants = Root.Q("goal-wants");
            townNote = Root.Q<Label>("town-note");
            townWants = Root.Q("town-wants");
        }

        public override void Refresh()
        {
            var goal = Village.Goal;
            title.text = goal.Name;
            reward.text = $"When all crates are here, every farm gets {goal.Pays} coins and {goal.Xp} experience.";
            wants.Clear();
            foreach (var want in goal.Wants) wants.Add(Row(want.Crop, want.Got, want.Crates, crates => Client.HelpVillage(want.Crop, crates)));
            helpers.EnableInClassList("hidden", goal.Helpers.Count == 0);
            helpers.text = $"Helped: {string.Join(", ", goal.Helpers.OrderByDescending(helper => helper.Value).Select(helper => $"{UiText.Plain(Village.NameOf(helper.Key))} {helper.Value}"))}";
            ShowTown(Village.TownOrder);
        }

        private void ShowTown(TownOrder order)
        {
            var yours = order.Mine > 0 ? $" You brought {order.Mine}." : "";
            var left = UiText.TimeLeft(order.EndsAt, Client.ServerNowMs);
            townNote.text = order.IsDone
                ? $"The town has everything it asked for.{yours} The next order comes in {left}."
                : $"{order.Pays} coins a crate, and {order.Bonus} more for each if all come within {left}.{yours} Nobody sees who brings how much.";
            townWants.Clear();
            townWants.Add(Row(order.Crop, order.Got, order.Crates, Client.SupplyTown));
        }

        /// <param name="bring">Brings a number of crates.</param>
        private VisualElement Row(string crop, int got, int crates, Func<int, Task> bring)
        {
            var row = UiElements.Box("list-row");
            row.Add(UiElements.Icon(crop));
            var text = UiElements.TitleAndCaption(Village.CropOf(crop).Name, $"{got} of {crates} crates");
            var track = UiElements.Box("level-track", "goal-track");
            var bar = UiElements.Box("level-bar");
            bar.style.width = Length.Percent(100f * got / crates);
            track.Add(bar);
            text.Add(track);
            row.Add(text);
            var missing = crates - got;
            if (missing == 0) row.Add(UiElements.Text("Done", "status", "status--ready"));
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
