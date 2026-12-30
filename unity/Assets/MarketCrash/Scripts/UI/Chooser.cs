using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>One of several things, with arrows to the one before and after. Goes round at the ends.</summary>
    public class Chooser : VisualElement
    {
        public readonly struct Option
        {
            public readonly string Id;
            public readonly string Name;
            /// <summary>An icon-- class, or null for no picture.</summary>
            public readonly string Icon;

            public Option(string id, string name, string icon = null)
            {
                Id = id;
                Name = name;
                Icon = icon;
            }
        }

        private readonly Action picked;
        private readonly Button previous;
        private readonly Button next;
        private readonly VisualElement icon = UiElements.Box("icon");
        private readonly Label label = UiElements.Text("", "chooser-label");

        private IReadOnlyList<Option> options = Array.Empty<Option>();
        private int index;

        /// <param name="picked">Called after the player goes to another one.</param>
        public Chooser(Action picked)
        {
            this.picked = picked;
            AddToClassList("chooser");
            previous = Arrow("back", -1);
            next = Arrow("next", 1);
            Add(previous);
            Add(icon);
            Add(label);
            Add(next);
        }

        /// <summary>Null while there is nothing to choose from.</summary>
        public string PickedId => options.Count > 0 ? options[index].Id : null;

        /// <summary>Shows these options and stays at the same one if it is still there.</summary>
        public void Show(IReadOnlyList<Option> choices)
        {
            var before = PickedId;
            options = choices;
            index = 0;
            for (var i = 0; i < options.Count; i++) if (options[i].Id == before) index = i;
            Draw();
        }

        private void Step(int by)
        {
            index = (index + by + options.Count) % options.Count;
            Draw();
            picked();
        }

        private void Draw()
        {
            previous.SetEnabled(options.Count > 1);
            next.SetEnabled(options.Count > 1);
            if (options.Count == 0) return;
            label.text = options[index].Name;
            icon.EnableInClassList("hidden", options[index].Icon == null);
            if (options[index].Icon != null) UiElements.SetIcon(icon, options[index].Icon);
        }

        private Button Arrow(string picture, int by)
        {
            var button = new Button(() => Step(by));
            foreach (var style in new[] { "button", "button--round", "visit-button" }) button.AddToClassList(style);
            button.Add(UiElements.Icon(picture));
            return button;
        }
    }
}
