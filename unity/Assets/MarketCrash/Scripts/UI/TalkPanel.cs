using System;
using MarketCrash.Games.Farming;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Talk stage: the standings, and the chat where players bluff about what they will plant.</summary>
    public class TalkPanel
    {
        private readonly VisualElement standings;
        private readonly ScrollView chatList;
        private readonly TextField chatField;
        private readonly Action<string> send;
        private int lastMessageId;

        public TalkPanel(VisualElement root, Action<string> send)
        {
            this.send = send;
            standings = root.Q("standings");
            chatList = root.Q<ScrollView>("chat-list");
            chatField = root.Q<TextField>("chat-field");
            root.Q<Button>("send-button").clicked += Send;
        }

        public void Render(RoomSnapshot room, FarmingView view)
        {
            standings.Clear();
            foreach (var farmer in view.Standings)
            {
                var chip = UiElements.Text($"{UiText.Plain(farmer.Name)} {farmer.NetWorth}", "chip");
                chip.EnableInClassList("chip--mine", farmer.PlayerId == room.You);
                standings.Add(chip);
            }

            chatList.Clear();
            foreach (var message in room.Chat) chatList.Add(BuildMessage(message, room.You));
            ScrollToNewest(room);
        }

        private static VisualElement BuildMessage(ChatMessage message, string you)
        {
            var text = UiText.Plain(message.Text);
            if (message.System) return UiElements.Text(text, "chat-system");

            var bubble = UiElements.Box("chat-bubble");
            bubble.EnableInClassList("chat-bubble--mine", message.PlayerId == you);
            bubble.Add(UiElements.Text(UiText.Plain(message.Name), "chat-name"));
            bubble.Add(UiElements.Text(text, "chat-text"));
            return bubble;
        }

        private void ScrollToNewest(RoomSnapshot room)
        {
            if (room.Chat.Count == 0) return;
            var newestId = room.Chat[room.Chat.Count - 1].Id;
            if (newestId == lastMessageId) return;
            lastMessageId = newestId;
            var newest = chatList[chatList.childCount - 1];
            chatList.schedule.Execute(() =>
            {
                if (newest.parent != null) chatList.ScrollTo(newest);
            });
        }

        private void Send()
        {
            var text = chatField.value.Trim();
            if (text.Length == 0) return;
            chatField.value = "";
            send(text);
        }
    }
}
