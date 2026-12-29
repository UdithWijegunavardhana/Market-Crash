using System.Collections.Generic;
using MarketCrash.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.World
{
    /// <summary>Names, short notes and speech floating over the farmers, drawn behind the screens' panels.</summary>
    public class NameTags : MonoBehaviour
    {
        private class Tag
        {
            public VisualElement Box;
            public Label Name;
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

        /// <param name="tone">A status-- class from Common.uss.</param>
        public void Set(string playerId, Farmer farmer, string playerName, string note = "", string tone = "status--ready", string speech = "")
        {
            if (!tags.TryGetValue(playerId, out var tag)) tags[playerId] = tag = Build();
            tag.Farmer = farmer;
            tag.Name.text = playerName;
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
                Note = UiElements.Text("", "tag-note"),
                Speech = UiElements.Text("", "tag-speech"),
            };
            tag.Box.Add(tag.Speech);
            var plate = UiElements.Box("tag-plate");
            plate.Add(tag.Name);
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
                tag.Box.style.left = point.x;
                tag.Box.style.top = point.y;
            }
        }
    }
}
