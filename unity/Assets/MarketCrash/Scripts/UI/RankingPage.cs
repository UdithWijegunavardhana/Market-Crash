using System.Linq;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Who earned most on this week's market days, and who won before.</summary>
    public class RankingPage : TogetherPage
    {
        private readonly Label note;
        private readonly VisualElement list;

        public RankingPage(VisualElement panel) : base(panel, "ranking")
        {
            note = Root.Q<Label>("ranking-note");
            list = Root.Q("ranking-rows");
        }

        public override void Refresh()
        {
            var ranking = Village.Ranking;
            var champion = ranking.Champion;
            var last = champion == null ? "" : $" Last week: {UiText.Plain(Village.NameOf(champion.Farm))} with {champion.Earned} coins.";
            note.text = $"Coins from market days. The best farm gets a trophy in {UiText.TimeLeft(ranking.EndsAt, Client.ServerNowMs)}.{last}";
            list.Clear();
            foreach (var farm in Village.Farms.OrderByDescending(farm => farm.WeekEarned)) list.Add(Row(farm));
        }

        private static VisualElement Row(VillageFarm farm)
        {
            var row = UiElements.Box("list-row");
            row.EnableInClassList("list-row--first", farm.Id == Village.You);
            row.Add(UiElements.Avatar(UiText.Plain(farm.Name), Village.Farms.IndexOf(farm)));
            row.Add(UiElements.TitleAndCaption(UiText.Plain(farm.Name), farm.Trophies == 0 ? "No trophy yet" : $"Won {UiText.Plural(farm.Trophies, "week")}"));
            if (farm.Trophies > 0) row.Add(UiElements.Icon("trophy"));
            row.Add(UiElements.Text(farm.WeekEarned.ToString(), "row-number"));
            return row;
        }
    }
}
