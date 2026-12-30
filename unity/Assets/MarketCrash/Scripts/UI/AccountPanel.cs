using System.Threading.Tasks;
using MarketCrash.Net;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>
    /// Make an account, sign in, or get back in with the recovery code. When signed in: change the password, get a new
    /// code, or sign out.
    /// </summary>
    public class AccountPanel
    {
        private enum Way
        {
            SignUp,
            SignIn,
            Recover,
        }

        private const string KeepCode = "Write this code down now. Only with it can you get back in when you forget your password.";

        private readonly VisualElement panel;
        private readonly Label title;
        private readonly Label note;
        private readonly Label error;
        private readonly TextField loginField;
        private readonly TextField recoveryField;
        private readonly TextField oldPasswordField;
        private readonly TextField passwordField;
        private readonly Button saveButton;
        private readonly Button otherButton;
        private readonly Button recoveryButton;
        private readonly VisualElement codeRow;
        private readonly Label codeLabel;
        private readonly Button copyButton;

        private PartyClient client;
        private Way way;

        public AccountPanel(VisualElement root)
        {
            panel = root.Q("account");
            title = panel.Q<Label>("account-title");
            note = panel.Q<Label>("account-note");
            error = panel.Q<Label>("account-error");
            loginField = panel.Q<TextField>("login-field");
            recoveryField = panel.Q<TextField>("recovery-field");
            oldPasswordField = panel.Q<TextField>("old-password-field");
            passwordField = panel.Q<TextField>("password-field");
            saveButton = panel.Q<Button>("account-save-button");
            otherButton = panel.Q<Button>("account-other-button");
            recoveryButton = panel.Q<Button>("recovery-button");
            codeRow = panel.Q("recovery-row");
            codeLabel = panel.Q<Label>("recovery-code");
            copyButton = panel.Q<Button>("copy-recovery-button");
            saveButton.clicked += () => UiActions.Run(Save(), error);
            otherButton.clicked += UseOther;
            recoveryButton.clicked += UseRecovery;
            copyButton.clicked += CopyCode;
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

        /// <param name="code">A new recovery code to show. This is the only time the player sees it.</param>
        private void Refresh(string news = null, string code = null)
        {
            recoveryField.value = "";
            oldPasswordField.value = "";
            passwordField.value = "";
            loginField.EnableInClassList("hidden", IsSignedIn);
            recoveryField.EnableInClassList("hidden", IsSignedIn || way != Way.Recover);
            oldPasswordField.EnableInClassList("hidden", !IsSignedIn);
            passwordField.label = IsSignedIn || way == Way.Recover ? "New password" : "Password";
            title.text = IsSignedIn ? client.Player.Login : way switch { Way.SignIn => "Sign in", Way.Recover => "Forgot password", _ => "Create an account" };
            note.text = news ?? NoteFor();
            saveButton.text = IsSignedIn ? "Change" : way switch { Way.SignIn => "Sign in", Way.Recover => "Save", _ => "Create" };
            otherButton.text = IsSignedIn ? "Sign out" : way == Way.SignUp ? "I have one" : "I'm new here";
            otherButton.EnableInClassList("button--stop", IsSignedIn);
            recoveryButton.EnableInClassList("hidden", !IsSignedIn && way == Way.SignUp);
            recoveryButton.text = IsSignedIn ? "New recovery code" : way == Way.Recover ? "I know my password" : "Forgot password?";
            codeRow.EnableInClassList("hidden", code == null);
            codeLabel.text = code ?? "";
            copyButton.text = "Copy";
        }

        private string NoteFor()
        {
            if (IsSignedIn)
                return client.Player.HasRecoveryCode
                    ? "A new password signs out your other devices."
                    : "You have no recovery code yet. Type your password and tap New recovery code, in case you ever forget it.";
            return way switch
            {
                Way.SignIn => "All your farms are waiting for you.",
                Way.Recover => "Type the recovery code you got with your account, and choose a new password.",
                _ => "Keep your farms on every device and play with friends.",
            };
        }

        private async Task Save()
        {
            if (IsSignedIn)
            {
                await client.ChangePassword(oldPasswordField.value, passwordField.value);
                Refresh("Your password is changed.");
                return;
            }
            var code = await (way switch
            {
                Way.SignIn => client.SignIn(loginField.value, passwordField.value),
                Way.Recover => client.Recover(loginField.value, recoveryField.value, passwordField.value),
                _ => client.SignUp(loginField.value, passwordField.value),
            });
            var news = client.HasFarmLeftBehind
                ? "You are signed in. Your account has its own farm already, so the one made on this device stays here. Sign out to play it."
                : "You are signed in. Your farms are safe, and friends can find you by this login.";
            Refresh(code == null ? news : $"{news} {KeepCode}", code);
        }

        private void UseOther()
        {
            if (IsSignedIn)
            {
                UiActions.Run(SignOut(), error);
                return;
            }
            Go(way == Way.SignUp ? Way.SignIn : Way.SignUp);
        }

        private void UseRecovery()
        {
            if (IsSignedIn) UiActions.Run(RenewCode(), error);
            else Go(way == Way.Recover ? Way.SignIn : Way.Recover);
        }

        private void Go(Way next)
        {
            way = next;
            UiActions.SetError(error, "");
            Refresh();
        }

        private async Task RenewCode()
        {
            if (oldPasswordField.value.Length == 0)
            {
                UiActions.SetError(error, "Type your password in \"Password now\" first");
                return;
            }
            var code = await client.NewRecoveryCode(oldPasswordField.value);
            Refresh($"The code from before no longer works. {KeepCode}", code);
        }

        private void CopyCode()
        {
            GUIUtility.systemCopyBuffer = codeLabel.text;
            copyButton.text = "Copied";
        }

        private async Task SignOut()
        {
            await client.SignOut();
            way = Way.SignIn;
            Refresh("You are signed out on this device. Your farms are safe.");
        }
    }
}
