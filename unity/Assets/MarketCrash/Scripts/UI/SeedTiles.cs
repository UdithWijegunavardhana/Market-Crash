using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>A row of seeds to pick from. One is always picked.</summary>
    public class SeedTiles
    {
        private readonly Dictionary<string, VisualElement> tiles = new Dictionary<string, VisualElement>();
        private readonly VisualElement row;
        private readonly Action picked;

        /// <param name="picked">Called after the player picks another seed.</param>
        public SeedTiles(VisualElement row, Action picked)
        {
            this.row = row;
            this.picked = picked;
        }

        public string PickedId { get; private set; }

        /// <summary>Rebuilds the row, keeping the picked seed if it is still there.</summary>
        public void Build(IEnumerable<(string id, string name, string caption)> seeds)
        {
            row.Clear();
            tiles.Clear();
            foreach (var (id, name, caption) in seeds)
            {
                var tile = UiElements.Box("tile");
                tile.Add(UiElements.CropToken(id, name));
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

        /// <summary>Colors a seed's caption as good or bad news.</summary>
        public void ToneCaption(string id, bool good) =>
            tiles[id].Q<Label>(className: "tile-caption").AddToClassList(good ? "tile-caption--good" : "tile-caption--bad");

        /// <summary>Badge on a seed. Zero hides it.</summary>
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
