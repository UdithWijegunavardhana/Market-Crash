using System.Linq;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>What the village builds together, with the crates that are still missing.</summary>
    public class GoalPage : TogetherPage
    {
        private readonly Label title;
        private readonly Label reward;
        private readonly Label helpers;
        private readonly VisualElement wants;

        public GoalPage(VisualElement panel) : base(panel, "goal", PageGroup.Town, Sight.Goal)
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
            foreach (var want in goal.Wants) wants.Add(WantRow(want.Crop, Village.CropOf(want.Crop).Name, want.Got, want.Crates, crates => Client.HelpVillage(want.Crop, crates)));
            helpers.EnableInClassList("hidden", goal.Helpers.Count == 0);
            helpers.text = $"Helped: {string.Join(", ", goal.Helpers.OrderByDescending(helper => helper.Value).Select(helper => $"{UiText.Plain(Village.NameOf(helper.Key))} {helper.Value}"))}";
        }
    }
}
