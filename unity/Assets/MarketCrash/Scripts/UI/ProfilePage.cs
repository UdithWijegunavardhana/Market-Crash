using System.Linq;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>What you have earned: badges, which one you show as your title, and which hat you wear.</summary>
    public class ProfilePage : TogetherPage
    {
        private readonly Label note;
        private readonly VisualElement badges;
        private readonly Chooser hats;
        private readonly Button wearButton;

        public ProfilePage(VisualElement panel) : base(panel, "profile", PageGroup.You)
        {
            note = Root.Q<Label>("profile-note");
            badges = Root.Q("profile-badges");
            wearButton = Root.Q<Button>("profile-wear-button");
            hats = new Chooser(ShowHat);
            Root.Q("profile-hat").Insert(1, hats);
            wearButton.clicked += () => Run(Client.Wear(Village.Own.Title, hats.PickedId));
        }

        private static string HatOnHead => Village.Mine.Hat ?? HatOffer.Straw;

        public override void Refresh()
        {
            var missing = Village.Own.NextLevelXp - Village.Own.Xp;
            note.text = missing > 0 ? $"Level {Village.Mine.Level}. {missing} more experience to the next one." : "You are a master farmer. There is nothing left to learn.";
            hats.Show(Village.Hats.Where(hat => Village.Own.Hats.Contains(hat.Id)).Select(hat => new Chooser.Option(hat.Id, hat.Name)).ToList());
            ShowHat();
            badges.Clear();
            foreach (var badge in Village.Own.Badges.OrderByDescending(badge => badge.IsEarned).ThenByDescending(badge => (float)badge.Done / badge.Needs)) badges.Add(Row(badge));
        }

        private void ShowHat()
        {
            var isOn = hats.PickedId == HatOnHead;
            wearButton.text = isOn ? "On" : "Wear";
            wearButton.SetEnabled(!isOn);
        }

        private VisualElement Row(Badge badge)
        {
            var row = UiElements.Box("list-row", "story-row");
            row.Add(UiElements.Icon(badge.IsEarned ? "trophy" : "star"));
            var hat = badge.Hat == null ? "" : $" Opens the {Village.Hats.First(offer => offer.Id == badge.Hat).Name.ToLowerInvariant()}.";
            if (!badge.IsEarned)
            {
                row.Add(UiElements.Progress(badge.Name, $"{badge.How}: {badge.Done} of {badge.Needs}.{hat}", badge.Done, badge.Needs));
                return row;
            }
            row.Add(UiElements.TitleAndCaption(badge.Name, badge.How));
            var isShown = Village.Own.Title == badge.Id;
            row.Add(UiElements.SmallButton(isShown ? "Hide" : "Show", isShown ? "button--quiet" : "button--go", () => Run(Client.Wear(isShown ? null : badge.Id, HatOnHead))));
            return row;
        }
    }
}
