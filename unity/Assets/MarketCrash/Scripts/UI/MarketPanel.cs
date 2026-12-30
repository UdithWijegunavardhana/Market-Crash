using System;
using System.Linq;
using System.Threading.Tasks;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Drops down under the market chip: what the town buys there, and a guess at what most crates will come of.</summary>
    public class MarketPanel
    {
        private readonly Label news;
        private readonly Label note;
        private readonly VisualElement guessing;
        private readonly Button button;
        private readonly Chooser crops;

        /// <param name="guessed">Sends the guess for a crop.</param>
        public MarketPanel(VisualElement chip, VisualElement panel, Action opened, Func<string, Task> guessed)
        {
            news = panel.Q<Label>("market-news");
            note = panel.Q<Label>("guess-note");
            guessing = panel.Q("guess-row");
            button = panel.Q<Button>("guess-button");
            crops = new Chooser(ShowButton);
            guessing.Insert(0, crops);
            guessing.RegisterCallback<ClickEvent>(click => click.StopPropagation());
            button.clicked += () => UiActions.Run(guessed(crops.PickedId), panel.Q<Label>("guess-error"));
            Panel = new ChipPanel(chip, panel, opened);
        }

        public ChipPanel Panel { get; }

        private static VillageSnapshot Village => PartyClient.Instance.Village;

        public void Refresh()
        {
            var day = Village.MarketDay;
            news.text = NewsOf(day);
            var isAlone = Village.Farms.Count < 2;
            guessing.EnableInClassList("hidden", isAlone);
            note.EnableInClassList("hidden", isAlone);
            if (isAlone) return;
            var mine = Village.Own.Guess;
            note.text = mine == null
                ? $"What will most crates be? A right guess brings {day.GuessPrize} coins."
                : $"Your guess: {Village.CropOf(mine).Many}. You can change it until the market opens.";
            crops.Show(Village.Crops.Select(crop => new Chooser.Option(crop.Id, crop.Name, crop.Id)).ToList());
            ShowButton();
        }

        private static string NewsOf(MarketDay day)
        {
            var rule = $"{UiText.Title(Village.CropOf(day.Wanted).Many)} sell for the usual price up to {day.Demand * 2} crates, any other crop up to {day.Demand}. With twice as many, only a quarter of the price is left. Fewer than that, and it soars.";
            var special = day.Special == null ? "" : $"{day.Special.Name}! {day.Special.Text} ";
            var next = day.NextSpecial == null ? "" : $" In {UiText.TimeLeft(day.NextSpecial.OpensAt, PartyClient.Instance.ServerNowMs)}: {day.NextSpecial.Name.ToLowerInvariant()}. {day.NextSpecial.Text}";
            return $"{special}{rule}{next}";
        }

        private void ShowButton()
        {
            var isMine = crops.PickedId == Village.Own.Guess;
            button.text = isMine ? "Guessed" : "Guess";
            button.SetEnabled(!isMine);
        }
    }
}
