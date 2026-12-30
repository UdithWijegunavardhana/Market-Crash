using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>A row of tiles to pick from, such as seeds. One is always picked.</summary>
    public class PickTiles
    {
        public enum Tone
        {
            Plain,
            Good,
            Bad,
        }

        public struct Tile
        {
            public string Id;
            public string Name;
            public string Caption;
            public Tone CaptionTone;
            /// <summary>Badge in the corner. Zero hides it.</summary>
            public int Count;
            public bool Locked;
            /// <summary>Null for the one icon that is named like the id.</summary>
            public IReadOnlyList<string> Icons;

            public IReadOnlyList<string> Pictures => Icons ?? new[] { Id };
        }

        private readonly Dictionary<string, VisualElement> tiles = new Dictionary<string, VisualElement>();
        private readonly VisualElement row;
        private readonly Action picked;
        private string layout;

        /// <param name="picked">Called after the player picks another tile.</param>
        public PickTiles(VisualElement row, Action picked)
        {
            this.row = row;
            this.picked = picked;
            if (row is ScrollView strip) DragScroll.Attach(strip);
        }

        public string PickedId { get; private set; }

        /// <summary>
        /// Shows these tiles, keeping the picked one if it is still there. Elements are only rebuilt when other tiles
        /// appear, so it is cheap to call often and never swallows a tap.
        /// </summary>
        public void Show(IReadOnlyList<Tile> options)
        {
            var newLayout = string.Join(";", options.Select(option => $"{option.Id}:{string.Join(",", option.Pictures)}"));
            if (layout != newLayout) Build(options);
            layout = newLayout;
            foreach (var option in options) Fill(tiles[option.Id], option);
            Mark(PickedId != null && tiles.ContainsKey(PickedId) ? PickedId : options.FirstOrDefault().Id);
        }

        private void Build(IReadOnlyList<Tile> options)
        {
            row.Clear();
            tiles.Clear();
            foreach (var option in options)
            {
                var id = option.Id;
                var tile = UiElements.Box("tile");
                var icons = UiElements.Box("tile-icons");
                foreach (var icon in option.Pictures) icons.Add(UiElements.Icon(icon));
                tile.Add(icons);
                tile.Add(UiElements.Text(option.Name, "tile-title"));
                tile.Add(UiElements.Text("", "tile-caption"));
                tile.Add(UiElements.Text("", "tile-count", "hidden"));
                tile.RegisterCallback<ClickEvent>(_ =>
                {
                    Mark(id);
                    picked();
                });
                tiles[id] = tile;
                row.Add(tile);
            }
        }

        private static void Fill(VisualElement tile, Tile option)
        {
            tile.EnableInClassList("tile--locked", option.Locked);
            tile.Q<Label>(className: "tile-title").text = option.Name;
            var caption = tile.Q<Label>(className: "tile-caption");
            caption.text = option.Caption;
            caption.EnableInClassList("tile-caption--good", option.CaptionTone == Tone.Good);
            caption.EnableInClassList("tile-caption--bad", option.CaptionTone == Tone.Bad);
            UiElements.SetBadge(tile.Q<Label>(className: "tile-count"), option.Count);
        }

        private void Mark(string id)
        {
            PickedId = id;
            foreach (var tile in tiles) tile.Value.EnableInClassList("tile--picked", tile.Key == id);
        }
    }
}
