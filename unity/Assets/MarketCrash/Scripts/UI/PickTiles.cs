using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>A row of tiles to pick from, such as seeds. One is always picked.</summary>
    public class PickTiles
    {
        private readonly Dictionary<string, VisualElement> tiles = new Dictionary<string, VisualElement>();
        private readonly VisualElement row;
        private readonly string colorPrefix;
        private readonly Action picked;

        /// <param name="colorPrefix">With an id behind it, the class that colors a tile's token.</param>
        /// <param name="picked">Called after the player picks another tile.</param>
        public PickTiles(VisualElement row, string colorPrefix, Action picked)
        {
            this.row = row;
            this.colorPrefix = colorPrefix;
            this.picked = picked;
        }

        public string PickedId { get; private set; }

        /// <summary>Rebuilds the row, keeping the picked tile if it is still there.</summary>
        public void Build(IEnumerable<(string id, string name, string caption)> options)
        {
            row.Clear();
            tiles.Clear();
            foreach (var (id, name, caption) in options)
            {
                var tile = UiElements.Box("tile");
                tile.Add(UiElements.Token(name, colorPrefix + id));
                tile.Add(UiElements.Text(name, "tile-title"));
                tile.Add(UiElements.Text(caption, "tile-caption"));
                tile.Add(UiElements.Text("", "tile-count", "hidden"));
                tile.RegisterCallback<ClickEvent>(_ =>
                {
                    Pick(id);
                    picked();
                });
                tiles[id] = tile;
                row.Add(tile);
            }
            Pick(PickedId != null && tiles.ContainsKey(PickedId) ? PickedId : tiles.Keys.First());
        }

        /// <summary>Colors a tile's caption as good or bad news.</summary>
        public void ToneCaption(string id, bool good) =>
            tiles[id].Q<Label>(className: "tile-caption").AddToClassList(good ? "tile-caption--good" : "tile-caption--bad");

        /// <summary>Badge on a tile. Zero hides it.</summary>
        public void SetCount(string id, int count)
        {
            var badge = tiles[id].Q<Label>(className: "tile-count");
            badge.text = count.ToString();
            badge.EnableInClassList("hidden", count == 0);
        }

        private void Pick(string id)
        {
            PickedId = id;
            foreach (var tile in tiles) tile.Value.EnableInClassList("tile--picked", tile.Key == id);
        }
    }
}
