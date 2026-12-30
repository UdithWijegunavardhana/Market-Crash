using System.Threading.Tasks;
using MarketCrash.Audio;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Shared helpers for screens that send an action and show the server's refusal, if any.</summary>
    public static class UiActions
    {
        /// <summary>Awaits a PartyClient action. A refusal (ActionException) is shown in errorLabel instead of thrown.</summary>
        public static async void Run(Task action, Label errorLabel = null)
        {
            SetError(errorLabel, "");
            try
            {
                await action;
            }
            catch (ActionException e)
            {
                SetError(errorLabel, e.Message);
                SoundPlayer.Play(Sound.Refuse);
            }
        }

        public static void SetError(Label errorLabel, string message)
        {
            if (errorLabel == null) return;
            errorLabel.text = message ?? "";
            errorLabel.EnableInClassList("hidden", string.IsNullOrEmpty(message));
        }
    }
}
