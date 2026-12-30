using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Builders for the small elements that lists create at runtime.</summary>
    public static class UiElements
    {
        private const string ConfirmText = "Sure?";
        private const float MinGap = 0.1f;
        private const int Ribbons = 8;

        public static Label Text(string text, params string[] classes) => WithClasses(new Label(text), classes);

        public static VisualElement Box(params string[] classes) => WithClasses(new VisualElement(), classes);

        /// <summary>Picture of a crop, shop item, kind of weather or symbol. The ids are the icon-- classes in Icons.uss.</summary>
        public static VisualElement Icon(string id)
        {
            var icon = Box("icon", IconClass(id));
            icon.pickingMode = PickingMode.Ignore;
            return icon;
        }

        /// <summary>Changes the picture of an icon element.</summary>
        public static void SetIcon(VisualElement icon, string id)
        {
            if (icon.ClassListContains(IconClass(id))) return;
            icon.ClearClassList();
            icon.AddToClassList("icon");
            icon.AddToClassList(IconClass(id));
        }

        /// <summary>A number in the corner of something. Zero hides it.</summary>
        public static void SetBadge(Label badge, int count)
        {
            badge.text = count.ToString();
            badge.EnableInClassList("hidden", count == 0);
        }

        /// <summary>Disc with a player's initial, in the color of that farmer's hat ribbon.</summary>
        /// <param name="seat">Place in the room, which also decides the ribbon.</param>
        public static Label Avatar(string playerName, int seat) => Text(UiText.Initial(playerName), "avatar", $"avatar--{seat}");

        /// <summary>
        /// The space between two panels: top and bottom edge, as fractions of the screen from the top.
        /// False when it is too small to use, or not laid out yet.
        /// </summary>
        public static bool TryGetGap(VisualElement above, VisualElement below, out Vector2 gap)
        {
            gap = new Vector2(above.worldBound.yMax, below.worldBound.yMin) / above.panel.visualTree.layout.height;
            return gap.y - gap.x > MinGap;
        }

        /// <summary>What a crop sold for, and how far that is from its usual price.</summary>
        public static VisualElement PriceTile(string cropId, int price, int usualPrice)
        {
            var change = UiText.PercentChange(price, usualPrice);
            var tile = Box("tile");
            tile.Add(Icon(cropId));
            tile.Add(Text(price.ToString(), "tile-number"));
            tile.Add(Text($"{UiText.Signed(change)}%", "tile-change", ToneOf(change)));
            return tile;
        }

        /// <summary>Green for a gain, red for a loss.</summary>
        public static string ToneOf(int change) => change > 0 ? "status--ready" : change < 0 ? "status--bad" : "status--waiting";

        /// <summary>A title over a smaller caption, filling the free width of a list row.</summary>
        public static VisualElement TitleAndCaption(string title, string caption)
        {
            var box = Box("row-text");
            box.Add(Text(title, "row-title"));
            box.Add(Text(caption, "row-caption"));
            return box;
        }

        /// <summary>A title and caption over a bar that fills up.</summary>
        public static VisualElement Progress(string title, string caption, int got, int wants)
        {
            var text = TitleAndCaption(title, caption);
            var track = Box("level-track", "goal-track");
            var bar = Box("level-bar");
            bar.style.width = Length.Percent(100f * got / wants);
            track.Add(bar);
            text.Add(track);
            return text;
        }

        /// <summary>A small button for a list row.</summary>
        public static Button SmallButton(string text, string style, Action clicked) =>
            WithClasses(new Button(clicked) { text = text }, new[] { "button", "button--small", "row-button", style });

        /// <summary>A small button for what cannot be undone. It asks once more before it does it.</summary>
        public static Button ConfirmButton(string text, Action confirmed)
        {
            Button button = null;
            button = SmallButton(text, "button--quiet", () =>
            {
                if (button.text == ConfirmText)
                {
                    confirmed();
                    return;
                }
                button.text = ConfirmText;
                button.AddToClassList("button--stop");
            });
            return button;
        }

        /// <summary>List row of another player: initial, login, a caption, and what you can do.</summary>
        public static VisualElement PersonRow(string login, string caption, bool online, params Button[] buttons)
        {
            var row = Box("list-row");
            row.Add(Avatar(login, login.Sum(letter => letter) % Ribbons));
            var text = TitleAndCaption(login, caption);
            text.Q(className: "row-caption").EnableInClassList("status--ready", online);
            row.Add(text);
            foreach (var button in buttons) row.Add(button);
            return row;
        }

        private static string IconClass(string id) => $"icon--{id}";

        private static T WithClasses<T>(T element, string[] classes) where T : VisualElement
        {
            foreach (var name in classes) element.AddToClassList(name);
            return element;
        }
    }
}
