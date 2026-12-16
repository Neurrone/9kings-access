using Cards;
using Core.Kingdoms;
using GameplayInterface;
using UnityEngine;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// Drags a hand card the way a gamepad does. The game drags only while its interact button is
    /// held (GameplayUI_HoverCardView drops the card the frame the button is up), and a card lands on
    /// whatever plot the cursor is over when it is let go. So: picking up calls the card's own gamepad
    /// pick-up (HandCard.ControllerInteract) and holds the controller interact button; moving to a plot
    /// puts the cursor on it, so the game's own hover marks it (highlight, effect outlines, the stats
    /// preview, and the "going to place" flag); letting go releases the button, and the game places the
    /// card through its own drop (KingdomArea.PlaceEvent), with every rule and effect of a real drop.
    /// </summary>
    internal static class CardDrag
    {
        /// <summary>The mod is holding the game's controller interact button.</summary>
        public static bool Holding { get; private set; }

        public static GameplayUI_HoverCardView View()
            => GameplayUI.Instance != null ? GameplayUI.HoverCardView : null;

        /// <summary>The game is dragging a card (the mod's or the mouse's).</summary>
        public static bool Dragging
        {
            get
            {
                var view = View();
                return view != null && view.IsDragging;
            }
        }

        /// <summary>Pick a hand card up. False when the game refuses (a battle is on, the year is about
        /// to begin, the card can't be dragged).</summary>
        public static bool PickUp(HandCard card)
        {
            if (card == null || Dragging) return false;
            GameUi.Highlight(card.gameObject); // the gamepad pick-up acts on the selected card only
            card.ControllerInteract();
            if (!Dragging) return false;
            Hold(true);
            return true;
        }

        /// <summary>Put the cursor on a plot, so the game hovers it.</summary>
        public static void PointAt(KingdomArea area)
        {
            if (area != null) PointAt(area.sectionBounds.center);
        }

        /// <summary>Put the cursor on a point in the world.</summary>
        public static void PointAt(Vector3 world)
        {
            var camera = Camera.main;
            if (camera == null) return;
            Core.Cursor.Position = camera.WorldToScreenPoint(world);
        }

        /// <summary>Put the cursor where no plot is (the bottom edge, over the hand), so letting go puts
        /// the card back.</summary>
        public static void PointAway()
        {
            Core.Cursor.Position = new Vector2(Screen.width / 2f, 1f);
        }

        /// <summary>Let go of the interact button: the game drops the card where the cursor is.</summary>
        public static void Release() => Hold(false);

        // Holding sets the button as down without a press, since the drag is already started; letting go
        // clears it and the game's next input tick sees it come up.
        private static void Hold(bool on)
        {
            var button = Core.Input.ControllerInteract;
            if (button == null) return;
            button.m_Performing = on;
            if (on) button.IsPressing = true;
            Holding = on;
        }
    }
}
