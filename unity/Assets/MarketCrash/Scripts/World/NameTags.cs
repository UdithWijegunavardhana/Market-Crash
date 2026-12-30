using System.Collections.Generic;
using MarketCrash.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.World
{
    /// <summary>Names, short notes and speech floating over the farmers, drawn behind the screens' panels.</summary>
    public class NameTags : MonoBehaviour
    {
        private const float EdgeSpace = 12f;

        private class Tag
        {
            public VisualElement Box;
            public Label Name;
            public Label Title;
            public Label Note;
            public Label Speech;
            public Farmer Farmer;
        }

        private readonly Dictionary<string, Tag> tags = new Dictionary<string, Tag>();

        [SerializeField] private UIDocument document;
        [SerializeField] private CameraRig rig;

        public void Configure(UIDocument uiDocument, CameraRig cameraRig)
        {
            document = uiDocument;
            rig = cameraRig;
        }

        /// <param name="title">What the farmer is known for.</param>
        /// <param name="tone">A status-- class from Common.uss.</param>
        public void Set(string playerId, Farmer farmer, string playerName, string note = "", string tone = "status--ready", string speech = "", string title = "")
        {
            if (!tags.TryGetValue(playerId, out var tag)) tags[playerId] = tag = Build();
            tag.Farmer = farmer;
            tag.Name.text = playerName;
            SetLine(tag.Title, title);
            SetLine(tag.Note, note);
            if (speech != "" && speech != tag.Speech.text) tag.Box.BringToFront();
            SetLine(tag.Speech, speech);
            foreach (var other in new[] { "status--ready", "status--bad", "status--waiting" })
                tag.Note.EnableInClassList(other, other == tone);
        }

        public void Remove(string playerId)
        {
            if (!tags.TryGetValue(playerId, out var tag)) return;
            tag.Box.RemoveFromHierarchy();
            tags.Remove(playerId);
        }

        private Tag Build()
        {
            var tag = new Tag
            {
                Box = UiElements.Box("tag"),
                Name = UiElements.Text("", "tag-name"),
                Title = UiElements.Text("", "tag-title"),
                Note = UiElements.Text("", "tag-note"),
                Speech = UiElements.Text("", "tag-speech"),
            };
            tag.Box.Add(tag.Speech);
            var plate = UiElements.Box("tag-plate");
            plate.Add(tag.Name);
            plate.Add(tag.Title);
            plate.Add(tag.Note);
            tag.Box.Add(plate);
            tag.Box.pickingMode = PickingMode.Ignore;
            document.rootVisualElement.Q("tags").Add(tag.Box);
            return tag;
        }

        private static void SetLine(Label label, string text)
        {
            label.text = text;
            label.EnableInClassList("hidden", string.IsNullOrEmpty(text));
        }

        private void LateUpdate()
        {
            foreach (var tag in tags.Values)
            {
                var world = tag.Farmer.TagPosition;
                var visible = tag.Farmer.isActiveAndEnabled && rig.View.WorldToViewportPoint(world).z > 0f;
                tag.Box.EnableInClassList("hidden", !visible);
                if (!visible) continue;
                var point = RuntimePanelUtils.CameraTransformWorldToPanel(tag.Box.panel, world, rig.View);
                tag.Box.style.left = KeepInside(point.x, tag.Box);
                tag.Box.style.top = point.y;
            }
        }

        /// <summary>Moves a tag away from the edge of the screen as long as its farmer is in view.</summary>
        private static float KeepInside(float x, VisualElement box)
        {
            var half = box.layout.width / 2f + EdgeSpace;
            var width = box.parent.layout.width;
            var fits = half * 2f < width;
            return fits && x >= 0f && x <= width ? Mathf.Clamp(x, half, width - half) : x;
        }
    }
}
