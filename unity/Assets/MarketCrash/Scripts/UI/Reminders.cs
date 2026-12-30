using MarketCrash.Net;
using UnityEngine;
#if UNITY_IOS || UNITY_ANDROID
using System;
using Unity.Notifications;
#endif

namespace MarketCrash.UI
{
    /// <summary>
    /// Lets the phone remind the player of ripe crops and the market while the game is closed. The phone does this by
    /// itself, without the server. Reminders for a farm are set when the player leaves it, and taken back on return.
    /// </summary>
    public class Reminders : MonoBehaviour
    {
        private const string PrefOff = "party.remindersOff";
        private const string PrefAsked = "party.remindersAsked";
        private const string Channel = "farm";
        private const string Title = "Market Crash";
        private const int CodeLetters = 26;

        private PartyClient client;
        private VillageSnapshot last;

        /// <summary>Only phones have reminders.</summary>
        public static bool Supported => Application.isMobilePlatform;

        public static bool On
        {
            get => PlayerPrefs.GetInt(PrefOff, 0) == 0;
            set
            {
                PlayerPrefs.SetInt(PrefOff, value ? 0 : 1);
                PlayerPrefs.Save();
                if (value) AskOnce();
                else CancelAll();
            }
        }

        private void Start()
        {
            client = PartyClient.Instance;
            if (!Supported || client == null) return;
            Prepare();
            client.VillageChanged += OnVillageChanged;
        }

        private void OnDestroy()
        {
            if (client != null) client.VillageChanged -= OnVillageChanged;
        }

        private void OnApplicationPause(bool paused)
        {
            if (!Supported || last == null) return;
            if (paused) Set(last);
            else Cancel(last.Code);
        }

        private void OnVillageChanged(VillageSnapshot village)
        {
            if (village == null)
            {
                if (last != null) Set(last);
                last = null;
                return;
            }
            if (last?.Code != village.Code) Cancel(village.Code);
            last = village;
            if (On && village.Mine.Plots.Exists(plot => plot != null)) AskOnce();
        }

        private void Set(VillageSnapshot village)
        {
            Cancel(village.Code);
            if (!On) return;
            var now = client.ServerNowMs;
            var plan = ReminderPlan.For(village, now);
            for (var i = 0; i < plan.Count; i++) Schedule(FirstId(village.Code) + i, plan[i].Text, (plan[i].At - now) / 1000.0);
        }

        private static void Cancel(string code)
        {
            for (var i = 0; i < ReminderPlan.Most; i++) CancelOne(FirstId(code) + i);
        }

        /// <summary>A range of ids for each village, so farms do not take each other's reminders back.</summary>
        private static int FirstId(string code)
        {
            var number = 0;
            foreach (var letter in code) number = number * CodeLetters + (letter - 'A');
            return number * ReminderPlan.Most;
        }

        /// <summary>The phone asks the player only once, so this waits until something grows and the question makes sense.</summary>
        private static void AskOnce()
        {
            if (!Supported || PlayerPrefs.HasKey(PrefAsked)) return;
            PlayerPrefs.SetInt(PrefAsked, 1);
            PlayerPrefs.Save();
            RequestPermission();
        }

#if UNITY_IOS || UNITY_ANDROID
        private static void Prepare()
        {
            var options = NotificationCenterArgs.Default;
            options.AndroidChannelId = Channel;
            options.AndroidChannelName = "Farm";
            options.AndroidChannelDescription = "Ripe crops and market days";
            NotificationCenter.Initialize(options);
        }

        private static void RequestPermission() => NotificationCenter.RequestPermission();

        private static void Schedule(int id, string text, double seconds) => NotificationCenter.ScheduleNotification(
            new Notification { Identifier = id, Title = Title, Text = text }, new NotificationDateTimeSchedule(DateTime.Now.AddSeconds(seconds)));

        private static void CancelOne(int id) => NotificationCenter.CancelScheduledNotification(id);

        private static void CancelAll() => NotificationCenter.CancelAllScheduledNotifications();
#else
        private static void Prepare() { }
        private static void RequestPermission() { }
        private static void Schedule(int id, string text, double seconds) { }
        private static void CancelOne(int id) { }
        private static void CancelAll() { }
#endif
    }
}
