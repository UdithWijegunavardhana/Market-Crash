using System;
using System.Collections.Generic;
using System.Linq;
using MarketCrash.Games.Farming;
using MarketCrash.Net;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>
    /// A running game: a slim status bar and forecast on top, and one small panel per stage below, so the
    /// farm stays in view.
    /// </summary>
    public class GameScreen : RoomScreen
    {
        private const int UrgentSeconds = 5;
        private const float MinFreeArea = 0.1f;

        private Label phaseLabel;
        private Label timerLabel;
        private Label statsLabel;
        private Label forecastLabel;
        private VisualElement header;
        private VisualElement sheet;
        private VisualElement forecastCard;
        private VisualElement talkRoot;
        private VisualElement plantRoot;
        private VisualElement harvestRoot;
        private Button skipButton;
        private TalkPanel talkPanel;
        private PlantPanel plantPanel;
        private HarvestPanel harvestPanel;

        /// <summary>The plan on screen changed, sent or not. Carries the crop id in each plot you own, or null.</summary>
        public event Action<IReadOnlyList<string>> PlanChanged;

        protected override string ScreenName => "game";

        protected override bool ShouldShow(RoomSnapshot room) => room?.Status == "playing";

        protected override void Bind()
        {
            phaseLabel = Root.Q<Label>("phase-label");
            timerLabel = Root.Q<Label>("timer-label");
            statsLabel = Root.Q<Label>("stats-label");
            header = Root.Q(className: "header");
            sheet = Root.Q(className: "sheet");
            forecastCard = Root.Q("forecast-card");
            forecastLabel = Root.Q<Label>("forecast-label");
            talkRoot = Root.Q("talk-panel");
            plantRoot = Root.Q("plant-panel");
            harvestRoot = Root.Q("harvest-panel");
            skipButton = Root.Q<Button>("skip-button");

            talkPanel = new TalkPanel(talkRoot, text => Run(Client.SendChat(text)));
            plantPanel = new PlantPanel(plantRoot, move => Run(Client.SendMove(move)), plan => PlanChanged?.Invoke(plan));
            harvestPanel = new HarvestPanel(harvestRoot);

            skipButton.clicked += () => Run(Client.SkipPhase());
            Root.Q<Button>("leave-button").clicked += () => Run(Client.LeaveRoom());
        }

        /// <summary>
        /// The part of the screen between the panels: top and bottom edge, as fractions from the top.
        /// False while the screen is hidden or not laid out yet.
        /// </summary>
        public bool TryGetFreeArea(out Vector2 area)
        {
            area = default;
            if (!IsShown) return false;
            var top = forecastCard.ClassListContains("hidden") ? header : forecastCard;
            area = new Vector2(top.worldBound.yMax, sheet.worldBound.yMin) / Root.panel.visualTree.layout.height;
            return area.y - area.x > MinFreeArea;
        }

        /// <summary>One of your plots was tapped in the 3D world. Ignored outside the plant stage.</summary>
        public void TapPlot(int plot)
        {
            if (IsShown && Client.Room.GameAs<FarmingView>()?.Stage == Stages.Plant) plantPanel.TapPlot(plot);
        }

        protected override void Render(RoomSnapshot room)
        {
            var view = room.GameAs<FarmingView>();
            if (view == null || room.Phase == null) return;

            RenderHeader(room, view);

            talkRoot.EnableInClassList("hidden", view.Stage != Stages.Talk);
            plantRoot.EnableInClassList("hidden", view.Stage != Stages.Plant);
            harvestRoot.EnableInClassList("hidden", view.Stage != Stages.Harvest);
            if (view.Stage == Stages.Talk) talkPanel.Render(room, view);
            if (view.Stage == Stages.Plant) plantPanel.Render(room.Phase, view);
            if (view.Stage == Stages.Harvest) harvestPanel.Render(room, view);
        }

        private void RenderHeader(RoomSnapshot room, FarmingView view)
        {
            phaseLabel.text = room.Phase.Label;
            statsLabel.text = StatsOf(room, view);

            forecastCard.EnableInClassList("hidden", view.Stage == Stages.Harvest);
            forecastLabel.text = $"<b>{UiText.Plain(view.Forecast?.Title)}</b>: {UiText.Plain(view.Forecast?.Description)}";
            skipButton.EnableInClassList("hidden", !room.IsHost);
        }

        private static string StatsOf(RoomSnapshot room, FarmingView view)
        {
            var stats = new List<string>();
            if (view.Me != null)
            {
                stats.Add($"{view.Me.Money} coins");
                stats.Add($"{view.Me.Plots}/{view.Me.MaxPlots} plots");
                stats.Add($"rank {view.Standings.FindIndex(s => s.PlayerId == room.You) + 1}/{view.Standings.Count}");
            }
            if (view.Stage == Stages.Plant) stats.Add($"{room.Players.Count(p => p.Submitted)}/{room.Players.Count} ready");
            return string.Join(" | ", stats);
        }

        private void Update()
        {
            if (!IsShown) return;
            var hasDeadline = Client.Room?.Phase?.Deadline != null;
            var seconds = Mathf.CeilToInt(Client.PhaseSecondsLeft);
            timerLabel.text = hasDeadline ? seconds.ToString() : "";
            timerLabel.EnableInClassList("status--bad", hasDeadline && seconds <= UrgentSeconds);
        }
    }
}
