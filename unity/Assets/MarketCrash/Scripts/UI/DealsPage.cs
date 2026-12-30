using System.Collections.Generic;
using System.Linq;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>
    /// Secret deals about the next market: "I bring carrots, you bring no beans". Only the two farmers know, until the
    /// carts are open and everybody sees who kept their word.
    /// </summary>
    public class DealsPage : TogetherPage
    {
        private readonly VisualElement list;
        private readonly VisualElement maker;
        private readonly Label note;
        private readonly Button askButton;
        private readonly Chooser neighbours;
        private readonly VowPicker gives;
        private readonly VowPicker wants;

        public DealsPage(VisualElement panel) : base(panel, "deals")
        {
            list = Root.Q("deals-list");
            maker = Root.Q("deals-maker");
            note = Root.Q<Label>("deals-note");
            askButton = Root.Q<Button>("deal-button");
            neighbours = new Chooser(ShowAsk);
            Root.Q("deals-to").Add(neighbours);
            gives = new VowPicker(Root.Q("deals-give"), "I", false, ShowAsk);
            wants = new VowPicker(Root.Q("deals-want"), "You", true, ShowAsk);
            askButton.clicked += () => Run(Client.ProposeDeal(neighbours.PickedId, gives.Picked, wants.Picked));
        }

        /// <summary>Such as "bring no potatoes".</summary>
        public static string TextOf(Vow vow, VillageSnapshot village) => $"bring {(vow.Kind == Vow.Avoid ? "no " : "")}{village.CropOf(vow.Crop).Many}";

        public override void Refresh()
        {
            list.Clear();
            foreach (var deal in Village.Own.Deals.OrderBy(deal => deal.From == Village.You).ThenBy(deal => deal.Agreed)) list.Add(Row(deal));
            foreach (var vow in LastVows()) list.Add(DoneRow(vow));
            var free = Village.Farms.Where(farm => farm.Id != Village.You && Village.Own.Deals.All(deal => deal.From != farm.Id && deal.To != farm.Id)).ToList();
            maker.EnableInClassList("hidden", free.Count == 0);
            if (free.Count == 0)
            {
                note.text = IsAlone ? "Nobody else lives here yet. Invite a friend first." : "You have a deal with everyone until the market opens.";
                return;
            }
            neighbours.Show(free.Select(farm => new Chooser.Option(farm.Id, UiText.Plain(farm.Name))).ToList());
            gives.Show(OptionsOf(Village.Crops.Where(crop => crop.Level <= Village.Mine.Level)));
            ShowAsk();
        }

        /// <summary>Only while they are fresh news, which is until somebody makes the next deal.</summary>
        private static IEnumerable<DoneVow> LastVows() =>
            Village.DealsDone == null || Village.Own.Deals.Count > 0 ? Enumerable.Empty<DoneVow>() : Village.DealsDone.Vows;

        private void ShowAsk()
        {
            var other = Village.Farms.Find(farm => farm.Id == neighbours.PickedId);
            wants.Show(OptionsOf(Village.Crops.Where(crop => crop.Level <= other.Level)));
            var name = UiText.Plain(other.Name);
            note.text = $"{WordOf(other, name)} Bringing a crop means {Village.MarketDay.DealCrates} crates or more. Nobody else sees the deal before the market.";
            askButton.text = $"Ask {name}";
        }

        /// <summary>How far the promises of a farmer can be trusted.</summary>
        private static string WordOf(VillageFarm farm, string name) =>
            farm.Kept + farm.Broken == 0 ? $"{name} has not promised anything yet."
            : farm.Broken == 0 ? $"{name} kept all {UiText.Plural(farm.Kept, "promise")}."
            : $"{name} kept {UiText.Plural(farm.Kept, "promise")} and broke {farm.Broken}.";

        private VisualElement Row(Deal deal)
        {
            var mine = deal.From == Village.You;
            var other = UiText.Plain(Village.NameOf(mine ? deal.To : deal.From));
            var row = UiElements.Box("list-row", "story-row");
            row.Add(UiElements.Icon("deal"));
            row.Add(UiElements.TitleAndCaption($"You {TextOf(mine ? deal.Gives : deal.Wants, Village)}", $"{other}: {TextOf(mine ? deal.Wants : deal.Gives, Village)}"));
            if (deal.Agreed) row.Add(UiElements.Text("Deal!", "status", "status--ready"));
            else if (mine) row.Add(UiElements.SmallButton("Take back", "button--quiet", () => Run(Client.TakeBackDeal(deal.Id))));
            else
            {
                row.Add(UiElements.SmallButton("Promise", "button--go", () => Run(Client.AnswerDeal(deal.Id, true))));
                row.Add(UiElements.SmallButton("No", "button--stop", () => Run(Client.AnswerDeal(deal.Id, false))));
            }
            return row;
        }

        private static VisualElement DoneRow(DoneVow vow)
        {
            var row = UiElements.Box("list-row", "story-row");
            row.Add(UiElements.Icon(vow.Crop));
            row.Add(UiElements.TitleAndCaption($"{UiText.Plain(Village.NameOf(vow.Farm))}: {TextOf(vow, Village)}", $"Promised to {UiText.Plain(Village.NameOf(vow.To))} for the last market"));
            row.Add(UiElements.Text(vow.Kept ? "Kept" : "Broken", "status", vow.Kept ? "status--ready" : "status--bad"));
            return row;
        }
    }
}
