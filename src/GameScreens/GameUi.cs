using System;
using System.Collections.Generic;
using Core.UI;
using NineKingsAccess.Screens;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NineKingsAccess.GameScreens
{
    /// <summary>Finding, reading and pressing the game's own uGUI controls, and the nodes over them.</summary>
    public static class GameUi
    {
        // ---- finding panels ----

        /// <summary>A sub-panel of a game UI controller (MainMenuUI, GameplayUI, KingSelection…), or
        /// null before the controller exists.</summary>
        public static TPanel Sub<TUI, TPanel>(TUI ui) where TUI : UIController<TUI> where TPanel : UISubController<TUI>
        {
            if (ui == null || ui.m_SubControllers == null) return null;
#if IL2CPP
            // IL2CPP builds a generic method only for the type arguments the game itself uses, so the
            // game's GetSubController<T> does not exist for most panels. This is its lookup.
            foreach (var sub in ui.m_SubControllers)
            {
                var panel = sub.As<TPanel>();
                if (panel != null) return panel;
            }
            return null;
#else
            return ui.GetSubController<TPanel>();
#endif
        }

        /// <summary>A main menu sub-panel, or null before the menu exists.</summary>
        public static TPanel MainMenuSub<TPanel>() where TPanel : UISubController<MainMenuUI.MainMenuUI>
            => Sub<MainMenuUI.MainMenuUI, TPanel>(MainMenuUI.MainMenuUI.instance);

        /// <summary>A number that changes whenever a scene starts or finishes loading, or unloads. A
        /// scene loading in the background is listed before its objects exist, so finishing counts.</summary>
        public static int LoadedScenesKey()
        {
            int key = 17;
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                key = key * 31 + scene.handle * 2 + (scene.isLoaded ? 1 : 0);
            }
            return key;
        }

        /// <summary>The first live object of a type in the loaded scenes, looked up again only when the
        /// set of loaded scenes changes (not every frame).</summary>
        public sealed class SceneLookup<T> where T : UnityEngine.Object
        {
            private int _key = int.MinValue;
            private T _found;

            public T Get()
            {
                int key = LoadedScenesKey();
                if (key != _key || (_found == null && !ReferenceEquals(_found, null)))
                {
                    _key = key;
                    _found = UnityEngine.Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
                }
                return _found != null ? _found : null;
            }
        }

        /// <summary>The components of a type under a root, shown ones only, in hierarchy order. The full
        /// set (shown or not) is searched again only when the root changes, its number of children
        /// changes (the game spawned or removed some) or one of them is destroyed, not every frame.
        /// <paramref name="keep"/> drops components for good when they are found (a text inside a
        /// button).</summary>
        public sealed class ChildrenLookup<T> where T : Component
        {
            private readonly Func<T, bool> _keep;
            private Component _root;
            private int _children = -1;
            private readonly List<T> _all = new List<T>();
            private readonly List<T> _shown = new List<T>();

            public ChildrenLookup(Func<T, bool> keep = null) { _keep = keep; }

            /// <summary>The shown ones now. The list is reused: read it before the next call.</summary>
            public List<T> Shown(Component root)
            {
                _shown.Clear();
                if (root == null) return _shown;
                if (root != _root || root.transform.childCount != _children || _all.Exists(c => c == null))
                {
                    _root = root;
                    _children = root.transform.childCount;
                    _all.Clear();
                    foreach (var c in root.GetComponentsInChildren<T>(true))
                        if (_keep == null || _keep(c)) _all.Add(c);
                }
                foreach (var c in _all)
                    if (c.gameObject.activeInHierarchy) _shown.Add(c);
                return _shown;
            }
        }

        /// <summary>The component while it is on screen (active in the hierarchy), else null.</summary>
        public static T Shown<T>(T component) where T : Component
            => component != null && component.gameObject.activeInHierarchy ? component : null;

        // ---- reading and pressing ----

        /// <summary>A text's on-screen words, rich text removed; null for no text.</summary>
        public static string Text(TMP_Text text) => text != null ? TextUtil.StripRichText(text.text) : null;

        /// <summary>The text shown on a button: its first TextMeshPro child, rich text removed.</summary>
        public static string Label(Button button)
            => button != null ? Text(button.GetComponentInChildren<TMP_Text>(true)) : null;

        /// <summary>Press a button the way a keyboard submit does (Button.OnSubmit), so the game's own
        /// listeners, sounds and transitions run.</summary>
        public static void Press(Button button)
        {
            if (button == null || !button.IsActive() || !button.IsInteractable()) return;
            var system = EventSystem.current;
            if (system != null)
                ExecuteEvents.Execute(button.gameObject, new BaseEventData(system), ExecuteEvents.submitHandler);
            else
                button.onClick.Invoke();
        }

        /// <summary>Submit a selectable the way a keyboard submit does (its ISubmitHandler), after
        /// selecting it, for game widgets that are not buttons (a carousel, a card preview).</summary>
        public static void Submit(GameObject target)
        {
            if (target == null || !target.activeInHierarchy) return;
            var system = EventSystem.current;
            if (system == null) return;
            Highlight(target);
            ExecuteEvents.Execute(target, new BaseEventData(system), ExecuteEvents.submitHandler);
        }

        /// <summary>The game's own highlight: select the widget the way the game does, so its visual
        /// cursor (and anything the game shows on selection) follows the mod's focus.</summary>
        public static void Highlight(GameObject target)
        {
            if (target != null && target.activeInHierarchy) Core.Game.SelectedObject = target;
        }

        /// <summary>An id for a live game object, stable while the object lives. Things the game destroys
        /// and rebuilds while the player is on them (a hand of cards dealt again) need an id built from
        /// the game's own identity instead (as achievements use the achievement id).</summary>
        public static ControlId Id(UnityEngine.Object obj, string prefix)
            => ControlId.Referenced(obj, prefix + ":" + obj.GetInstanceID());

        // ---- nodes over the game's widgets ----

        /// <summary>A node over a live game button. <paramref name="label"/> defaults to the button's
        /// text; <paramref name="tooltip"/> is read after it; <paramref name="activate"/> defaults to
        /// pressing the button.</summary>
        public static NodeVtable ButtonNode(Button button, Func<string> label = null, Func<bool> enabled = null,
            Func<string> tooltip = null, NodeAnnouncement position = null, Action activate = null)
        {
            var node = GraphNodes.Button(label ?? (() => Label(button)), activate ?? (() => Press(button)), enabled, position);
            node.OnFocus = () => Highlight(button.gameObject);
            if (tooltip != null) node.With(GraphNodes.TooltipPart(tooltip));
            return node;
        }

        /// <summary>A game thing in a list (a card, an achievement): its name, then its state, its
        /// description and its position. Enter runs <paramref name="activate"/> and Space opens
        /// <paramref name="details"/> (Enter does the same when there is nothing to activate). Focus
        /// runs <paramref name="highlight"/>, the game's own selection of it.</summary>
        public static NodeVtable ItemNode(Func<string> label, Action highlight, Action activate = null,
            Action details = null, Func<string> state = null, Func<string> tooltip = null,
            Func<bool> enabled = null, NodeAnnouncement position = null, Func<string> look = null)
        {
            var node = GraphNodes.Text(label, details);
            node.Look = look;
            node.OnActivate = activate ?? details;
            node.OnFocus = highlight;
            if (state != null) node.With(new NodeAnnouncement(state, live: true, kind: AnnouncementKinds.Value));
            if (enabled != null) node.With(GraphNodes.DisabledPart(enabled));
            if (tooltip != null) node.With(GraphNodes.TooltipPart(tooltip));
            if (position != null) node.With(position);
            return node;
        }

        /// <summary>A node over a live game slider: Left/Right step it (one unit for whole-number sliders,
        /// a tenth of the range otherwise) through the slider's own value, so its listeners apply it. The
        /// value read is the slider's own value label where it has one (the frame rate's "60"), else its
        /// number.</summary>
        public static NodeVtable SliderNode(Slider slider, Func<string> label, NodeAnnouncement position = null)
        {
            Func<string> value;
            if (slider.As<UserInterface.GFrameSlider>() is UserInterface.GFrameSlider frames && frames.m_FpsLabel != null)
                value = () => Text(frames.m_FpsLabel)?.Trim('[', ']');
            else
                value = () => slider.value.ToString(slider.wholeNumbers ? "0" : "0.##");
            var anns = new List<NodeAnnouncement>
            {
                GraphNodes.LabelPart(label),
                new NodeAnnouncement(value, live: true, kind: AnnouncementKinds.Value),
                GraphNodes.DisabledPart(() => slider.IsInteractable()),
            };
            if (position != null) anns.Add(position);
            return new NodeVtable
            {
                ControlType = ControlTypes.Slider,
                Announcements = anns,
                StateText = value,
                OnFocus = () => Highlight(slider.gameObject),
                OnAdjust = (sign, large) =>
                {
                    if (!slider.IsInteractable()) return;
                    float step = slider.wholeNumbers ? 1f : (slider.maxValue - slider.minValue) / 10f;
                    slider.value = Mathf.Clamp(slider.value + sign * step, slider.minValue, slider.maxValue);
                },
            };
        }

        /// <summary>A node over a live game toggle: Enter flips it through isOn, so its listeners apply it.</summary>
        public static NodeVtable ToggleNode(Toggle toggle, Func<string> label, NodeAnnouncement position = null)
        {
            var node = GraphNodes.Toggle(label, () => toggle.isOn, () => toggle.isOn = !toggle.isOn,
                () => toggle.IsInteractable(), position);
            node.OnFocus = () => Highlight(toggle.gameObject);
            return node;
        }

        /// <summary>A node over a live game dropdown: Enter opens the option list; picking sets the
        /// dropdown's value, so its listeners apply it.</summary>
        public static NodeVtable DropdownNode(TMP_Dropdown dropdown, Func<string> label, NodeAnnouncement position = null)
        {
            var node = GraphNodes.Dropdown(label,
                () => dropdown.value >= 0 && dropdown.value < dropdown.options.Count
                    ? TextUtil.StripRichText(dropdown.options[dropdown.value].text) : null,
                () =>
                {
                    var options = new List<string>(dropdown.options.Count);
                    foreach (var o in dropdown.options) options.Add(TextUtil.StripRichText(o.text));
                    ChoiceSubmenuScreen.Open(label(), options, dropdown.value, i => dropdown.value = i);
                },
                () => dropdown.IsInteractable(), position: position);
            node.OnFocus = () => Highlight(dropdown.gameObject);
            return node;
        }
    }
}
