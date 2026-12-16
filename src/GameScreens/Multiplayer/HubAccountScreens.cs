using I2.Loc;
using MultiplayerHubInterface;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using TMPro;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.Multiplayer
{
    /// <summary>
    /// Creating a profile (MultiplayerHubUI_CreateAccountScreen), named by its title ("Royal Royale").
    /// The stop holds the nickname field, Create Profile, "Use backup code instead" and Back, in the
    /// game's order; the game's error under the field ("This nickname is already in use.") is spoken
    /// when it appears. Escape presses Back, which returns to the main menu, as the game's back does.
    /// </summary>
    public sealed class HubCreateAccountScreen : PanelScreen<MultiplayerHubUI_CreateAccountScreen>
    {
        private const string P = "mp.create";
        private readonly MultiplayerScreens.TextWatch _error = new MultiplayerScreens.TextWatch();

        public override string Key => "mp.create_account";
        public override int Layer => NineKingsAccess.Screens.Layers.Base;
        protected override MultiplayerHubUI_CreateAccountScreen Find() => MultiplayerScreens.Sub<MultiplayerHubUI_CreateAccountScreen>();
        protected override Button BackButton(MultiplayerHubUI_CreateAccountScreen panel) => panel.m_BackButton;

        public override string ScreenName => Panel() is var p && p != null ? GameUi.Text(p.m_TitleText) : null;

        public override void OnPush() => _error.Reset();

        public override void OnUpdate()
        {
            var panel = Panel();
            if (panel != null) _error.Tick(panel.m_ErrorText);
        }

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null) return;
            b.BeginStop("form");
            b.AddItem(GameUi.Id(panel.m_UsernameInputField, P), MultiplayerScreens.TextField(
                () => GameUi.Text(panel.m_UsernameText), panel.m_UsernameInputField, panel.m_NicknameInputFieldHolder));
            if (GameUi.Shown(panel.m_ErrorText) != null)
                b.AddItem(ControlId.Structural(P + ":error"), GraphNodes.Text(() => GameUi.Text(panel.m_ErrorText)));
            b.AddItem(GameUi.Id(panel.m_CreateAccountButton, P), GameUi.ButtonNode(panel.m_CreateAccountButton,
                enabled: () => panel.m_CreateAccountButton.IsInteractable()));
            b.AddItem(GameUi.Id(panel.m_UseBackupCodeInsteadButton, P), GameUi.ButtonNode(panel.m_UseBackupCodeInsteadButton));
            b.AddItem(GameUi.Id(panel.m_BackButton, P), GameUi.ButtonNode(panel.m_BackButton));
        }
    }

    /// <summary>
    /// Logging in with a backup code (MultiplayerHubUI_BackupCodeLoginScreen), named by its title. The
    /// stop holds the code field, the button that shows or hides the code (a toggle, on while the
    /// code shows), Login, "Create profile instead" and Back; the game's "Invalid backup code." is
    /// spoken when it appears. Escape presses Back, which, as in the game, goes to creating a profile.
    /// </summary>
    public sealed class HubLoginScreen : PanelScreen<MultiplayerHubUI_BackupCodeLoginScreen>
    {
        private const string P = "mp.login";
        private readonly MultiplayerScreens.TextWatch _error = new MultiplayerScreens.TextWatch();

        public override string Key => "mp.login";
        public override int Layer => NineKingsAccess.Screens.Layers.Base;
        protected override MultiplayerHubUI_BackupCodeLoginScreen Find() => MultiplayerScreens.Sub<MultiplayerHubUI_BackupCodeLoginScreen>();
        protected override Button BackButton(MultiplayerHubUI_BackupCodeLoginScreen panel) => panel.m_BackButton;

        public override string ScreenName => Panel() is var p && p != null ? GameUi.Text(p.m_TitleText) : null;

        public override void OnPush() => _error.Reset();

        public override void OnUpdate()
        {
            var panel = Panel();
            if (panel != null) _error.Tick(panel.m_ErrorText);
        }

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null) return;
            b.BeginStop("form");
            b.AddItem(GameUi.Id(panel.m_BackupCodeInputField, P), MultiplayerScreens.TextField(
                () => GameUi.Text(panel.m_BackupCodeText), panel.m_BackupCodeInputField, panel.m_BackupCodeInputFieldHolder));
            b.AddItem(GameUi.Id(panel.m_ShowBackupCodeButton, P), ShowCodeNode(panel.m_ShowBackupCodeButton, panel.m_BackupCodeInputField));
            if (GameUi.Shown(panel.m_ErrorText) != null)
                b.AddItem(ControlId.Structural(P + ":error"), GraphNodes.Text(() => GameUi.Text(panel.m_ErrorText)));
            b.AddItem(GameUi.Id(panel.m_LoginButton, P), GameUi.ButtonNode(panel.m_LoginButton,
                enabled: () => panel.m_LoginButton.IsInteractable()));
            b.AddItem(GameUi.Id(panel.m_CreateAccountInsteadButton, P), GameUi.ButtonNode(panel.m_CreateAccountInsteadButton));
            b.AddItem(GameUi.Id(panel.m_BackButton, P), GameUi.ButtonNode(panel.m_BackButton));
        }

        /// <summary>The eye beside a code field: on while the code shows in letters, off while the game
        /// hides it behind dots. It has no words of its own.</summary>
        internal static NodeVtable ShowCodeNode(Button button, TMP_InputField field)
        {
            var node = GraphNodes.Toggle(() => Loc.T("mp.show_code"),
                () => field.contentType != TMP_InputField.ContentType.Password,
                () => GameUi.Press(button));
            node.OnFocus = () => GameUi.Highlight(button.gameObject);
            return node;
        }
    }

    /// <summary>
    /// The profile's backup code (MultiplayerHubUI_BackupCodePopup), opened from the hub, named by its
    /// title ("Backup Code"). The stop holds the game's warning not to share it, the code (hidden behind
    /// dots until shown), the toggle that shows it, Back and New Profile. Escape presses Back, as the
    /// game's back does.
    /// </summary>
    public sealed class HubBackupCodeScreen : PanelScreen<MultiplayerHubUI_BackupCodePopup>
    {
        private const string P = "mp.backup";

        public override string Key => "mp.backup_code";
        protected override MultiplayerHubUI_BackupCodePopup Find() => MultiplayerScreens.Sub<MultiplayerHubUI_BackupCodePopup>();
        protected override Button BackButton(MultiplayerHubUI_BackupCodePopup panel) => panel.m_CloseButton;

        public override string ScreenName => Panel() is var p && p != null ? GameUi.Text(p.m_BackupCodeTitleText) : null;

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null) return;
            b.BeginStop("code");
            b.AddItem(ControlId.Structural(P + ":warning"), GraphNodes.Text(() => GameUi.Text(panel.m_BackupCodeWarningText)));
            var field = panel.m_BackupCodeInputField;
            b.AddItem(GameUi.Id(field, P), GraphNodes.Text(() => GameUi.Text(panel.m_BackupCodeTitleText))
                .With(new NodeAnnouncement(() => field.textComponent != null ? GameUi.Text(field.textComponent) : null,
                    live: true, kind: AnnouncementKinds.Value)));
            b.AddItem(GameUi.Id(panel.m_ShowBackupCodeButton, P), HubLoginScreen.ShowCodeNode(panel.m_ShowBackupCodeButton, field));
            b.AddItem(GameUi.Id(panel.m_CloseButton, P), GameUi.ButtonNode(panel.m_CloseButton));
            b.AddItem(GameUi.Id(panel.m_NewAccountButton, P), GameUi.ButtonNode(panel.m_NewAccountButton));
            b.SetStart(GameUi.Id(panel.m_CloseButton, P));
        }
    }
}
