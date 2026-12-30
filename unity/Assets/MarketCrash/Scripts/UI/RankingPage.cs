using System;
using System.Collections.Generic;
using System.Linq;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Who earns most at the markets, this week and this season, and what happened on the last market days.</summary>
    public class RankingPage : TogetherPage
    {
        private readonly Label note;
        private readonly VisualElement list;
        private readonly Button seasonButton;
        private readonly Dictionary<Button, Action> views;

        private Button shown;

        public RankingPage(VisualElement panel) : base(panel, "ranking")
        {
            note = Root.Q<Label>("ranking-note");
            list = Root.Q("ranking-rows");
            var weekButton = Root.Q<Button>("ranking-week-button");
            seasonButton = Root.Q<Button>("ranking-season-button");
            views = new Dictionary<Button, Action>
            {
                [weekButton] = ShowWeek,
                [seasonButton] = ShowSeason,
                [Root.Q<Button>("ranking-stories-button")] = ShowStories,
            };
            foreach (var button in views.Keys)
                button.clicked += () =>
                {
                    shown = button;
                    Refresh();
                };
            shown = weekButton;
        }

        public override void Refresh()
        {
            seasonButton.text = Village.Season.Name;
            foreach (var button in views.Keys) button.EnableInClassList("button--quiet", button != shown);
            list.Clear();
            views[shown]();
        }

        /// <summary>How the last week against another village ended.</summary>
        public static string ResultOf(Contest contest)
        {
            var last = contest.Last;
            var score = $"{last.Ours} to {last.Theirs} coins a farm";
            return last.Ours > last.Theirs ? $"You won with {score}: {contest.Prize} coins for every farm!" : last.Ours < last.Theirs ? $"They won with {last.Theirs} to {last.Ours} coins a farm." : $"Nobody won: {score}.";
        }

        private void ShowWeek()
        {
            note.text = $"Coins from market days. The best farm gets a trophy in {TimeUntil(Village.Ranking.EndsAt)}.{Last("week", Village.Ranking.Champion)}";
            if (Village.Contest != null) list.Add(ContestRow(Village.Contest));
            ShowFarms(farm => farm.WeekEarned);
        }

        private void ShowSeason()
        {
            var season = Village.Season;
            var crops = string.Join(", ", season.Crops.Select(id => Village.CropOf(id).Many));
            note.text = $"In season, growing faster: {crops}. The best farm gets {season.Prize} coins in {TimeUntil(season.EndsAt)}.{Last("season", season.Champion)}";
            ShowFarms(farm => farm.SeasonEarned);
        }

        private void ShowStories()
        {
            note.text = Village.Stories.Count == 0 ? "No carts have come to the market yet." : "What happened on the last market days.";
            foreach (var story in Village.Stories)
            {
                var row = UiElements.Box("list-row");
                var ago = UiText.Duration((int)Math.Max(0, (Client.ServerNowMs - story.At) / 1000));
                row.Add(UiElements.TitleAndCaption($"{ago} ago", UiText.Plain(string.Join(" ", story.Lines))));
                row.AddToClassList("story-row");
                list.Add(row);
            }
        }

        private void ShowFarms(Func<VillageFarm, int> earned)
        {
            foreach (var farm in Village.Farms.OrderByDescending(earned)) list.Add(Row(farm, earned(farm)));
        }

        private static string TimeUntil(long end) => UiText.TimeLeft(end, Client.ServerNowMs);

        private static string Last(string what, Champion champion) =>
            champion == null ? "" : $" Last {what}: {UiText.Plain(Village.NameOf(champion.Farm))} with {champion.Earned} coins.";

        private static VisualElement ContestRow(Contest contest)
        {
            var row = UiElements.Box("list-row", "story-row");
            row.Add(UiElements.Icon("friends"));
            var caption = contest.Rival == null ? "No other village to play against yet." : $"Coins a farm. {contest.Prize} coins for every farm of the winners.";
            if (contest.Last != null) caption += $" Last week against {contest.Last.Rival}: {ResultOf(contest)}";
            row.Add(UiElements.TitleAndCaption(contest.Rival == null ? Village.Name : $"{Village.Name} against {contest.Rival}", caption));
            if (contest.Rival != null) row.Add(UiElements.Text($"{contest.Ours} : {contest.Theirs}", "row-number"));
            return row;
        }

        private static VisualElement Row(VillageFarm farm, int earned)
        {
            var row = UiElements.Box("list-row");
            row.EnableInClassList("list-row--first", farm.Id == Village.You);
            row.Add(UiElements.Avatar(UiText.Plain(farm.Name), Village.Farms.IndexOf(farm)));
            row.Add(UiElements.TitleAndCaption(UiText.Plain(farm.Name), farm.Title == null ? WinsOf(farm) : $"{farm.Title}. {WinsOf(farm)}"));
            if (farm.Trophies + farm.Crowns > 0) row.Add(UiElements.Icon("trophy"));
            row.Add(UiElements.Text(earned.ToString(), "row-number"));
            return row;
        }

        private static string WinsOf(VillageFarm farm)
        {
            var wins = new[] { (count: farm.Crowns, noun: "season"), (count: farm.Trophies, noun: "week") }.Where(win => win.count > 0).Select(win => UiText.Plural(win.count, win.noun)).ToList();
            return wins.Count == 0 ? "No trophy yet" : $"Won {string.Join(" and ", wins)}";
        }
    }
}
