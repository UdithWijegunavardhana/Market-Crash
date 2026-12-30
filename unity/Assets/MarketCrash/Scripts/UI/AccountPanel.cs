using System;
using System.Threading.Tasks;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Gives your farm a login, or opens a farm you already have on another device.</summary>
    public class AccountPanel
    {
        private readonly VisualElement panel;
        private readonly Label title;
        private readonly Label note;
        private readonly TextField loginField;
        private readonly TextField passwordField;
        private readonly Button saveButton;
        private readonly Button signOutButton;

        private PartyClient client;

        /// <param name="run">Runs an action and shows the server's refusal, if any.</param>
        public AccountPanel(VisualElement root, Action<Task> run)
        {
            panel = root.Q("account");
            title = panel.Q<Label>("account-title");
            note = panel.Q<Label>("account-note");
            loginField = panel.Q<TextField>("login-field");
            passwordField = panel.Q<TextField>("password-field");
            saveButton = panel.Q<Button>("account-save-button");
            signOutButton = panel.Q<Button>("sign-out-button");
            saveButton.clicked += () => run(Save());
            signOutButton.clicked += () => run(SignOut());
            panel.Q<Button>("account-close-button").clicked += Close;
        }

        public void Toggle(PartyClient partyClient)
        {
            client = partyClient;
            panel.ToggleInClassList("hidden");
            passwordField.value = "";
            loginField.value = client.Login;
            Refresh();
        }

        public void Close() => panel.AddToClassList("hidden");

        private void Refresh(string news = null)
        {
            var hasLogin = client.HasFarm && client.Login.Length > 0;
            title.text = hasLogin ? "Your login" : client.HasFarm ? "Save your farm" : "Sign in to your farm";
            note.text = news ?? (hasLogin ? "A new password signs out your other devices."
                : client.HasFarm ? "With a login you can open this farm on any device. Write the password down: nobody can recover it."
                : "Use the login you made on your other device.");
            saveButton.text = hasLogin ? "Change password" : client.HasFarm ? "Save" : "Sign in";
            loginField.SetEnabled(!hasLogin);
            signOutButton.EnableInClassList("hidden", !hasLogin);
        }

        private async Task Save()
        {
            var password = passwordField.value;
            if (!client.HasFarm)
            {
                await client.SignIn(loginField.value, password);
                Close();
                return;
            }
            var hadLogin = client.Login.Length > 0;
            await client.ProtectFarm(loginField.value, password);
            passwordField.value = "";
            loginField.value = client.Login;
            Refresh(hadLogin ? "Your password is changed." : $"Saved! Sign in as {client.Login} on your other devices.");
        }

        private async Task SignOut()
        {
            await client.SignOut();
            loginField.value = "";
            Refresh("You are signed out on this device. Your farm is safe.");
        }
    }
}
