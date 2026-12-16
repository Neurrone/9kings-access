using System;
using System.Collections.Generic;
using Core.UI;
using I2.Loc;
using MainMenuUI;
using MultiplayerHubInterface;
using NineKingsAccess.Screens;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens.Multiplayer
{
    /// <summary>
    /// Multiplayer outside a run: the main menu's Multiplayer panel while it connects (or can't), and
    /// the multiplayer hub scene (MultiplayerHubUI): its welcome, profile and backup-code pages, the
    /// main hub, rankings, missions, the season's cards and decrees, king customization and the perks
    /// before a game. Shared pieces for those screens sit here too.
    /// </summary>
    public static class MultiplayerScreens
    {
        public static void Register()
        {
            // The main menu's Multiplayer panel: connecting, then (when it fails) a message and Continue.
            ScreenManager.Register(new MessageScreen<MainMenuUI_RankedMode_ConnectingScreen>("mp.ranked.connecting",
                () => RankedMode()?.m_ConnectingScreen, p => p.m_TitleText, p => null));
            ScreenManager.Register(new MessageScreen<MainMenuUI_RankedMode_NotConnectedScreen>("mp.ranked.not_connected",
                () => RankedMode()?.m_NotConnectedScreen, p => p.m_TitleText, p => p.m_ContinueButton));
            ScreenManager.Register(new MessageScreen<MainMenuUI_RankedMode_ServerProblemsScreen>("mp.ranked.server_problems",
                () => RankedMode()?.m_ServerProblemsScreen, p => p.m_TitleText, p => p.m_ContinueButton));

            // The hub.
            ScreenManager.Register(new TextPanelScreen<MultiplayerHubUI_WelcomeScreen>("mp.welcome",
                Sub<MultiplayerHubUI_WelcomeScreen>, p => null, p => p.m_Title));
            ScreenManager.Register(new HubCreateAccountScreen());
            ScreenManager.Register(new HubLoginScreen());
            ScreenManager.Register(new HubBackupCodeScreen());
            ScreenManager.Register(new TextPanelScreen<MultiplayerHubUI_NewAccountAreYouSure>("mp.new_account",
                Sub<MultiplayerHubUI_NewAccountAreYouSure>, p => p.m_BackButton, p => p.m_TitleText));
            ScreenManager.Register(new HubMainScreen());
            ScreenManager.Register(new HubLeaderboardScreen());
            ScreenManager.Register(new HubMissionScreen());
            ScreenManager.Register(new HubSeasonCardsScreen());
            ScreenManager.Register(new HubCustomizationScreen());
            ScreenManager.Register(new HubPerksScreen());
            ScreenManager.Register(new MessageScreen<MainMenuUI_RankedMode_NotConnectedScreen>("mp.error.not_connected",
                () => Sub<MultiplayerHubUI_ErrorScreen>()?.m_NotConnectedScreen, p => p.m_TitleText, p => p.m_ContinueButton));
            ScreenManager.Register(new MessageScreen<MainMenuUI_RankedMode_ServerProblemsScreen>("mp.error.server_problems",
                () => Sub<MultiplayerHubUI_ErrorScreen>()?.m_ServerProblemsScreen, p => p.m_TitleText, p => p.m_ContinueButton));
            ScreenManager.Register(new HubLoadingScreen());
        }

        private static MainMenuUI_RankedMode RankedMode() => GameUi.MainMenuSub<MainMenuUI_RankedMode>();

        private static readonly GameUi.SceneLookup<MultiplayerHubUI> _hub = new GameUi.SceneLookup<MultiplayerHubUI>();

        /// <summary>The hub's controller while its scene is up, else null.</summary>
        internal static MultiplayerHubUI Hub()
        {
            var hub = _hub.Get();
            return hub != null && hub.isActiveAndEnabled ? hub : null;
        }

        /// <summary>A hub page (shown or not), or null outside the hub.</summary>
        internal static T Sub<T>() where T : UISubController<MultiplayerHubUI>
            => GameUi.Sub<MultiplayerHubUI, T>(Hub());

        /// <summary>The hub's "gold", which it shows as a number by a medal and spends on king items;
        /// its own tutorial calls them medals.</summary>
        internal static NodeVtable MedalsNode(TMP_Text text)
            => GraphNodes.Text(() => Loc.T("mp.medals"))
                .With(new NodeAnnouncement(() => GameUi.Text(text), live: true, kind: AnnouncementKinds.Value));

        /// <summary>A value the game steps with a pair of arrow buttons (the king shown, a customization
        /// part): Left and Right press the game's own arrows.</summary>
        internal static NodeVtable Stepper(Func<string> label, Func<string> value, Button left, Button right,
            Func<string> tooltip = null)
        {
            var anns = new List<NodeAnnouncement>
            {
                GraphNodes.LabelPart(label),
                new NodeAnnouncement(value, live: true, kind: AnnouncementKinds.Value),
            };
            if (tooltip != null) anns.Add(GraphNodes.TooltipPart(tooltip));
            return new NodeVtable
            {
                ControlType = ControlTypes.Slider,
                Announcements = anns,
                StateText = value,
                OnFocus = () => GameUi.Highlight(right.gameObject),
                OnAdjust = (sign, large) => GameUi.Press(sign < 0 ? left : right),
            };
        }

        /// <summary>A game text field (the nickname, the backup code): its label and what it shows (a
        /// hidden code shows as the game's dots). Enter selects the field's holder as the game's submit
        /// does and edits the field through the mod's text entry; Enter again ends the edit, and the
        /// game's own submit puts its selection back on the holder.</summary>
        internal static NodeVtable TextField(Func<string> label, TMP_InputField field, Selectable holder)
        {
            Func<string> value = () =>
            {
                var shown = field.textComponent != null ? GameUi.Text(field.textComponent) : field.text;
                return string.IsNullOrEmpty(field.text) ? Loc.T("text.blank") : shown;
            };
            return new NodeVtable
            {
                ControlType = ControlTypes.Text,
                Announcements = new List<NodeAnnouncement>
                {
                    GraphNodes.LabelPart(label),
                    new NodeAnnouncement(value, live: true, kind: AnnouncementKinds.Value),
                },
                OnFocus = () => GameUi.Highlight(holder != null ? holder.gameObject : field.gameObject),
                OnActivate = () =>
                {
                    if (!field.IsInteractable()) return;
                    GameUi.Highlight(field.gameObject);
                    TextEntry.Begin(field, label());
                },
            };
        }

        /// <summary>A button that shows only an icon: named by its own text when it has one, else by the
        /// game term given.</summary>
        internal static NodeVtable IconButton(Button button, string term, Func<bool> enabled = null)
            => GameUi.ButtonNode(button, () =>
            {
                var own = GameUi.Label(button);
                return string.IsNullOrWhiteSpace(own) ? LocalizationManager.GetTermTranslation(term) : own;
            }, enabled);

        /// <summary>Speaks a game message (an error under a field) when it appears or its words change.</summary>
        internal sealed class TextWatch
        {
            private string _last;

            public void Reset() => _last = null;

            public void Tick(TMP_Text text)
            {
                var now = GameUi.Shown(text) != null ? GameUi.Text(text) : null;
                if (now == _last) return;
                _last = now;
                if (!string.IsNullOrWhiteSpace(now)) Tts.Speak(now);
            }
        }
    }

    /// <summary>
    /// A panel that is a message and at most one button (the Multiplayer panel's "Connecting", "There
    /// is a problem with your internet connection" and server problem pages, which the hub reuses for
    /// its errors). Named by the message; the button is its only stop. The game has no back key here.
    /// </summary>
    public sealed class MessageScreen<TPanel> : PanelScreen<TPanel> where TPanel : Component
    {
        private readonly string _key;
        private readonly Func<TPanel> _find;
        private readonly Func<TPanel, TMP_Text> _message;
        private readonly Func<TPanel, Button> _button;

        public MessageScreen(string key, Func<TPanel> find, Func<TPanel, TMP_Text> message, Func<TPanel, Button> button)
        {
            _key = key;
            _find = find;
            _message = message;
            _button = button;
        }

        public override string Key => _key;
        protected override TPanel Find() => _find();

        public override string ScreenName
        {
            get
            {
                var panel = Panel();
                return panel != null ? GameUi.Text(_message(panel)) : null;
            }
        }

        public override void Build(GraphBuilder b)
        {
            var panel = Panel();
            if (panel == null) return;
            var button = GameUi.Shown(_button(panel));
            if (button == null) return;
            b.BeginStop("buttons");
            b.AddItem(ControlId.Structural(_key + ":message"), GraphNodes.Text(() => GameUi.Text(_message(Panel()))));
            b.AddItem(GameUi.Id(button, _key), GameUi.ButtonNode(button));
            b.SetStart(GameUi.Id(button, _key));
        }
    }

    /// <summary>The hub's loading overlay ("Loading..."), shown over a page while the game talks to its
    /// server. Nothing to do on it; the page under it comes back when it goes.</summary>
    public sealed class HubLoadingScreen : PanelScreen<MultiplayerSystems.MultiplayerHubUI_LoadingScreen>
    {
        public override string Key => "mp.loading";
        public override int Layer => Layers.Modal;
        protected override MultiplayerSystems.MultiplayerHubUI_LoadingScreen Find()
            => MultiplayerScreens.Sub<MultiplayerSystems.MultiplayerHubUI_LoadingScreen>();

        public override string ScreenName
        {
            get
            {
                var panel = Panel();
                return panel != null ? GameUi.Text(panel.text) : null;
            }
        }
    }
}
