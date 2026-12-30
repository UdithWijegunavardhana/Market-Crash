using System;
using System.Collections.Generic;
using System.Linq;
using MarketCrash.Games.Farming;
using MarketCrash.Audio;
using MarketCrash.Net;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>
    /// A running game: your coins, land and rank with the forecast on top, and one small panel per stage below, so the
    /// farm stays in view.
    /// </summary>
    public class GameScreen : RoomScreen
    {
        private const int UrgentSeconds = 5;

        private Label phaseLabel;
        private Label timerLabel;
        private Label coinsLabel;
        private Label plotsLabel;
        private Label rankLabel;
        private Label forecastLabel;
        private VisualElement banner;
        private VisualElement sheet;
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
            coinsLabel = Root.Q<Label>("coins-label");
            plotsLabel = Root.Q<Label>("plots-label");
            rankLabel = Root.Q<Label>("rank-label");
            banner = Root.Q("banner");
            sheet = Root.Q(className: "sheet");
            forecastLabel = Root.Q<Label>("forecast-label");
            talkRoot = Root.Q("talk-panel");
            plantRoot = Root.Q("plant-panel");
            harvestRoot = Root.Q("harvest-panel");
            skipButton = Root.Q<Button>("skip-button");

            talkPanel = new TalkPanel(talkRoot, text => Run(Client.SendChat(text)));
            plantPanel = new PlantPanel(plantRoot, LockIn, plan => PlanChanged?.Invoke(plan));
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
            return IsShown && UiElements.TryGetGap(banner, sheet, out area);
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
            phaseLabel.text = view.Stage == Stages.Plant ? $"{room.Phase.Label} ({room.Players.Count(p => p.Submitted)}/{room.Players.Count} ready)" : room.Phase.Label;
            RenderStats(room, view);

            forecastLabel.EnableInClassList("hidden", view.Stage == Stages.Harvest);
            forecastLabel.text = $"<b>{UiText.Plain(view.Forecast?.Title)}</b>: {UiText.Plain(view.Forecast?.Description)}";
            skipButton.EnableInClassList("hidden", !room.IsHost);
        }

        private void RenderStats(RoomSnapshot room, FarmingView view)
        {
            foreach (var label in new[] { coinsLabel, plotsLabel, rankLabel }) label.parent.EnableInClassList("hidden", view.Me == null);
            if (view.Me == null) return;
            coinsLabel.text = view.Me.Money.ToString();
            plotsLabel.text = $"{view.Me.Plots}/{view.Me.MaxPlots}";
            rankLabel.text = $"{view.Standings.FindIndex(s => s.PlayerId == room.You) + 1}/{view.Standings.Count}";
        }

        private void Update()
        {
            if (!IsShown) return;
            var hasDeadline = Client.Room?.Phase?.Deadline != null;
            var seconds = Mathf.CeilToInt(Client.PhaseSecondsLeft);
            timerLabel.parent.EnableInClassList("hidden", !hasDeadline);
            timerLabel.text = hasDeadline ? seconds.ToString() : "";
            timerLabel.EnableInClassList("status--bad", hasDeadline && seconds <= UrgentSeconds);
        }

        private void LockIn(PlantMove move)
        {
            SoundPlayer.Play(Sound.Confirm);
            Run(Client.SendMove(move));
        }
    }
}
