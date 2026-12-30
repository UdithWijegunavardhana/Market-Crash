using System;
using System.Linq;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>What the village builds together, and how many crates it still needs.</summary>
    public class GoalPage : TogetherPage
    {
        private readonly Label title;
        private readonly Label reward;
        private readonly Label helpers;
        private readonly VisualElement wants;

        public GoalPage(VisualElement panel) : base(panel, "goal")
        {
            title = Root.Q<Label>("goal-title");
            reward = Root.Q<Label>("goal-reward");
            helpers = Root.Q<Label>("goal-helpers");
            wants = Root.Q("goal-wants");
        }

        public override void Refresh()
        {
            var goal = Village.Goal;
            title.text = goal.Name;
            reward.text = $"When all crates are here, every farm gets {goal.Pays} coins and {goal.Xp} experience.";
            wants.Clear();
            foreach (var want in goal.Wants) wants.Add(Row(want));
            helpers.EnableInClassList("hidden", goal.Helpers.Count == 0);
            helpers.text = $"Helped: {string.Join(", ", goal.Helpers.OrderByDescending(helper => helper.Value).Select(helper => $"{UiText.Plain(Village.NameOf(helper.Key))} {helper.Value}"))}";
        }

        private VisualElement Row(GoalItem want)
        {
            var row = UiElements.Box("list-row");
            row.Add(UiElements.Icon(want.Crop));
            var text = UiElements.TitleAndCaption(Village.CropOf(want.Crop).Name, $"{want.Got} of {want.Crates} crates");
            var track = UiElements.Box("level-track", "goal-track");
            var bar = UiElements.Box("level-bar");
            bar.style.width = Length.Percent(100f * want.Got / want.Crates);
            track.Add(bar);
            text.Add(track);
            row.Add(text);
            var crates = Math.Min(want.Missing, Village.Own.CratesOf(want.Crop));
            if (want.Missing == 0) row.Add(UiElements.Text("Done", "status", "status--ready"));
            else row.Add(BringButton(want.Crop, crates));
            return row;
        }

        private Button BringButton(string crop, int crates)
        {
            var button = UiElements.SmallButton(crates == 0 ? "None in store" : $"Bring {crates}", "button--go", () => Run(Client.HelpVillage(crop, crates)));
            button.SetEnabled(crates > 0);
            return button;
        }
    }
}
