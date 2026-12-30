using System.Linq;
using MarketCrash.Net;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>The festival at the end of each season: bring food until the square is decorated, and vote for the best farm.</summary>
    public class FairPage : TogetherPage
    {
        private const int Bring = 4;

        private readonly Label title;
        private readonly Label note;
        private readonly VisualElement food;
        private readonly VisualElement bringing;
        private readonly VisualElement voting;
        private readonly Chooser crops;
        private readonly Chooser farms;
        private readonly Button bringButton;
        private readonly Button voteButton;

        public FairPage(VisualElement panel) : base(panel, "fair", PageGroup.Town, Sight.Square)
        {
            title = Root.Q<Label>("fair-title");
            note = Root.Q<Label>("fair-note");
            food = Root.Q("fair-food");
            bringing = Root.Q("fair-bringing");
            voting = Root.Q("fair-voting");
            bringButton = Root.Q<Button>("fair-bring-button");
            voteButton = Root.Q<Button>("fair-vote-button");
            crops = new Chooser(ShowBringing);
            farms = new Chooser(ShowVote);
            bringing.Insert(0, crops);
            voting.Insert(0, farms);
            bringButton.clicked += () => Run(Client.BringFood(crops.PickedId, CratesToBring));
            voteButton.clicked += () => Run(Client.VoteFor(farms.PickedId));
        }

        private static Festival Festival => Village.Festival;

        private int CratesToBring => Mathf.Min(Bring, Village.Own.CratesOf(crops.PickedId), Festival.Wants - Festival.Got);

        public override void Refresh()
        {
            var isOn = Festival?.IsOn == true;
            var needsFood = isOn && Festival.Got < Festival.Wants;
            var hasFood = needsFood && Village.Own.Stored > 0;
            food.Clear();
            bringing.EnableInClassList("hidden", !hasFood);
            voting.EnableInClassList("hidden", !isOn);
            title.text = $"{Village.Season.Name} festival";
            note.text = NoteFor(isOn);
            if (!isOn) return;
            var row = UiElements.Box("list-row");
            row.Add(UiElements.Icon("basket"));
            row.Add(UiElements.Progress("Food for everyone", $"{Festival.Got} of {Festival.Wants} crates. The square gets more beautiful with each part.", Festival.Got, Festival.Wants));
            food.Add(row);
            if (hasFood)
            {
                crops.Show(OptionsOf(Village.Crops.Where(crop => Village.Own.CratesOf(crop.Id) > 0)));
                ShowBringing();
            }
            farms.Show(Village.Farms.Where(farm => farm.Id != Village.You).Select(farm => new Chooser.Option(farm.Id, UiText.Plain(farm.Name))).ToList());
            ShowVote();
        }

        private static string NoteFor(bool isOn)
        {
            if (Festival == null) return "A festival needs guests. Invite a friend first.";
            var now = Client.ServerNowMs;
            var last = Festival.Last == null ? "" : $" Best farm last time: {string.Join(" and ", Festival.Last.Winners.Select(id => UiText.Plain(Village.NameOf(id))))}.";
            return isOn
                ? $"It lasts {UiText.TimeLeft(Festival.EndsAt, now)} more. Visit the farms and vote for the best one: it wins {Festival.Prize} coins. With enough food, everyone gets {Festival.FeastPrize}."
                : $"It begins in {UiText.TimeLeft(Festival.StartsAt, now)}. Keep some crops for it, and make your farm look good.{last}";
        }

        private void ShowBringing() => bringButton.text = $"Bring {CratesToBring}";

        private void ShowVote()
        {
            var isMine = farms.PickedId == Festival.Vote;
            voteButton.text = isMine ? "Voted" : "Vote";
            voteButton.SetEnabled(!isMine);
        }
    }
}
