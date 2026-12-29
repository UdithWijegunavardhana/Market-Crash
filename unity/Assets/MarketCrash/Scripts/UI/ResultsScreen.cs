using System.Linq;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Final ranking after the last season, with a rematch for the host.</summary>
    public class ResultsScreen : RoomScreen
    {
        private Label winnerLabel;
        private Label summaryLabel;
        private Label hintLabel;
        private ScrollView rankingList;
        private Button rematchButton;

        protected override string ScreenName => "results";

        protected override bool ShouldShow(RoomSnapshot room) => room?.Status == "finished";

        protected override void Bind()
        {
            winnerLabel = Root.Q<Label>("winner-label");
            summaryLabel = Root.Q<Label>("summary-label");
            hintLabel = Root.Q<Label>("hint-label");
            rankingList = Root.Q<ScrollView>("ranking-list");
            rematchButton = Root.Q<Button>("rematch-button");

            rematchButton.clicked += () => Run(Client.Rematch());
            Root.Q<Button>("leave-button").clicked += () => Run(Client.LeaveRoom());
        }

        protected override void Render(RoomSnapshot room)
        {
            rematchButton.EnableInClassList("hidden", !room.IsHost);
            hintLabel.EnableInClassList("hidden", room.IsHost);
            if (room.Result == null) return;

            var winners = room.Result.Winners;
            var names = string.Join(" and ", winners.Select(id => NameOf(room, id)));
            winnerLabel.text = winners.Contains(room.You) && winners.Count == 1 ? "You win!"
                : winners.Count == 1 ? $"{names} wins!"
                : $"{names} tie!";
            summaryLabel.text = room.Result.Summary;

            rankingList.Clear();
            foreach (var entry in room.Result.Ranking) rankingList.Add(BuildRow(entry, room));
        }

        private static VisualElement BuildRow(RankEntry entry, RoomSnapshot room)
        {
            var place = 1 + room.Result.Ranking.Count(other => other.Score > entry.Score);
            var playerName = NameOf(room, entry.PlayerId);
            var row = UiElements.Box("list-row");
            row.EnableInClassList("list-row--first", place == 1);
            row.Add(UiElements.Text(place.ToString(), "avatar"));
            row.Add(UiElements.Text(entry.PlayerId == room.You ? $"{playerName} (you)" : playerName, "row-text", "row-title"));
            row.Add(UiElements.Text(entry.Score.ToString("0"), "row-number"));
            return row;
        }

        private static string NameOf(RoomSnapshot room, string playerId) =>
            UiText.Plain(room.Players.FirstOrDefault(p => p.Id == playerId)?.Name);
    }
}
