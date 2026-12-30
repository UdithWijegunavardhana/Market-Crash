using System.Linq;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Ready-made lines to say to the village, about the crop that is picked. They need not be true.</summary>
    public class TalkPage : TogetherPage
    {
        private const int ShownMessages = 4;

        private readonly VisualElement messages;
        private readonly VisualElement lines;
        private readonly Label note;
        private readonly Chooser crops;

        public TalkPage(VisualElement panel) : base(panel, "talk")
        {
            messages = Root.Q("talk-messages");
            lines = Root.Q("talk-lines");
            note = Root.Q<Label>("talk-note");
            crops = new Chooser(ShowLines);
            Root.Q("talk-crop").Add(crops);
        }

        public override void Refresh()
        {
            var said = Village.Messages.Skip(Village.Messages.Count - ShownMessages).ToList();
            messages.Clear();
            foreach (var message in said) messages.Add(Row(message));
            note.EnableInClassList("hidden", said.Count > 0);
            note.text = IsAlone ? "Nobody else lives here yet. Invite a friend first." : "Say something. It does not have to be true.";
            crops.Show(Village.Crops.Select(crop => new Chooser.Option(crop.Id, crop.Name, crop.Id)).ToList());
            ShowLines();
        }

        private void ShowLines()
        {
            lines.Clear();
            var crop = Village.CropOf(crops.PickedId);
            foreach (var line in Village.Lines)
            {
                var button = UiElements.SmallButton(line.About(crop), line.NeedsCrop ? "button--sky" : "button--go", () => Run(Client.Say(line.Id, line.NeedsCrop ? crop.Id : null)));
                button.SetEnabled(!IsAlone);
                lines.Add(button);
            }
        }

        private static VisualElement Row(Message message)
        {
            var row = UiElements.Box("row");
            row.Add(UiElements.Text($"{UiText.Plain(Village.NameOf(message.Farm))}:", "talk-name"));
            row.Add(UiElements.Text(UiText.Plain(message.Text), "talk-text"));
            return row;
        }
    }
}
