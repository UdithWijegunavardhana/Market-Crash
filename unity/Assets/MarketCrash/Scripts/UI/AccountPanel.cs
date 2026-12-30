using System.Threading.Tasks;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Make an account or sign in. When signed in: change the password, or sign out.</summary>
    public class AccountPanel
    {
        private readonly VisualElement panel;
        private readonly Label title;
        private readonly Label note;
        private readonly Label error;
        private readonly TextField loginField;
        private readonly TextField oldPasswordField;
        private readonly TextField passwordField;
        private readonly Button saveButton;
        private readonly Button otherButton;

        private PartyClient client;
        private bool hasAccount;

        public AccountPanel(VisualElement root)
        {
            panel = root.Q("account");
            title = panel.Q<Label>("account-title");
            note = panel.Q<Label>("account-note");
            error = panel.Q<Label>("account-error");
            loginField = panel.Q<TextField>("login-field");
            oldPasswordField = panel.Q<TextField>("old-password-field");
            passwordField = panel.Q<TextField>("password-field");
            saveButton = panel.Q<Button>("account-save-button");
            otherButton = panel.Q<Button>("account-other-button");
            saveButton.clicked += () => UiActions.Run(Save(), error);
            otherButton.clicked += UseOther;
            panel.Q<Button>("account-close-button").clicked += Close;
        }

        private bool IsSignedIn => client.Player != null;

        public void Open(PartyClient partyClient)
        {
            client = partyClient;
            panel.RemoveFromClassList("hidden");
            UiActions.SetError(error, "");
            Refresh();
        }

        public void Close() => panel.AddToClassList("hidden");

        private void Refresh(string news = null)
        {
            oldPasswordField.value = "";
            passwordField.value = "";
            loginField.EnableInClassList("hidden", IsSignedIn);
            oldPasswordField.EnableInClassList("hidden", !IsSignedIn);
            passwordField.label = IsSignedIn ? "New password" : "Password";
            title.text = IsSignedIn ? client.Player.Login : hasAccount ? "Sign in" : "Create an account";
            note.text = news ?? (IsSignedIn ? "A new password signs out your other devices."
                : hasAccount ? "All your farms are waiting for you."
                : "Keep your farms on every device and play with friends. Write the password down: nobody can recover it.");
            saveButton.text = IsSignedIn ? "Change" : hasAccount ? "Sign in" : "Create";
            otherButton.text = IsSignedIn ? "Sign out" : hasAccount ? "I'm new here" : "I have one";
            otherButton.EnableInClassList("button--stop", IsSignedIn);
        }

        private async Task Save()
        {
            if (IsSignedIn)
            {
                await client.ChangePassword(oldPasswordField.value, passwordField.value);
                Refresh("Your password is changed.");
                return;
            }
            await (hasAccount ? client.SignIn(loginField.value, passwordField.value) : client.SignUp(loginField.value, passwordField.value));
            Refresh(client.HasFarmLeftBehind
                ? "You are signed in. Your account has its own farm already, so the one made on this device stays here. Sign out to play it."
                : "You are signed in. Your farms are safe, and friends can find you by this login.");
        }

        private void UseOther()
        {
            if (IsSignedIn)
            {
                UiActions.Run(SignOut(), error);
                return;
            }
            hasAccount = !hasAccount;
            UiActions.SetError(error, "");
            Refresh();
        }

        private async Task SignOut()
        {
            await client.SignOut();
            hasAccount = true;
            Refresh("You are signed out on this device. Your farms are safe.");
        }
    }
}
