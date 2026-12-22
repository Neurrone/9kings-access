using System.Collections.Generic;
using Cards;
using Core;
using Core.Kingdoms;
using GameplayInterface;
using I2.Loc;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// A run's main view (GameplayUI over the kingdom). Each part is a stop while the game shows it:
    /// the battle (<see cref="Battle"/>) while one is on; the kingdom, a grid of all its plots,
    /// each read as its card, level and unit count, or empty, or locked (the game hides those outside
    /// expansion mode; they are here so the arrows can cross them); the cards in hand with the Pit after them; the year timeline with the next enemy king's
    /// reroll at its top (<see cref="Hud"/>); the gold and lives with the decrees in play after them. The speed
    /// controls are keys (<see cref="Hud.PressSpeed"/>), and H, P, G, S and T jump to the hand, the Pit,
    /// the grid, the status and the timeline (<see cref="Jump"/>).
    ///
    /// The kingdom grid uses the game's own plot coordinates, which run along the edges of the diamond
    /// drawn on screen: columns go from its left corner towards its bottom corner, rows from its left
    /// corner towards its top corner, so 1, 1 is the left corner. The full kingdom is 5 by 5 and the
    /// coordinates count over all of it, so a plot keeps its coordinates as plots are unlocked; the
    /// first nine plots are columns and rows 2 to 4.
    ///
    /// Enter on a card picks it up (CardDrag) and moves to the kingdom, on the plot last visited (kept
    /// by the mod; the first plot the card can go on before any); Enter on a plot puts it there,
    /// through the game's own drop, and Enter on the Pit throws it in. A plot the card can't go on says
    /// so, and the card stays held.
    /// Escape puts a held card back. Focus on a plot puts the game's cursor on it, so the game shows
    /// what hovering it shows.
    /// </summary>
    public sealed class KingdomScreen : NineKingsAccess.Screens.Screen
    {
        private const string P = "kingdom";
        private const int ReleaseWaitFrames = 10;

        private KingdomArea _placing;   // the plot the held card is being put on (released once hovered)
        private bool _placingPit;       // the held card is being thrown in the Pit (released once hovered)
        private bool _cancelling;       // the held card is being put back (released once off the plots)
        private int _waitFrames;
        private static KingdomArea _lastPlot; // the shown plot last focused, where picking up a card lands
        private static ControlId _lastCard;   // the hand card last focused, where H lands (not on the Pit after it)

        // Lives and gold as last spoken; gold is spoken once it has held still for a moment.
        private const float GoldQuiet = 0.2f;
        private int _hp = -1;
        private long _goldSpoken = -1, _goldSeen = -1;
        private float _goldAt = -1f;

        public override string Key => "game.kingdom";

        private static readonly System.Collections.Generic.IReadOnlyList<NineKingsAccess.Input.InputCategory> Categories =
            new[] { NineKingsAccess.Input.InputCategory.Battle, NineKingsAccess.Input.InputCategory.Kingdom, NineKingsAccess.Input.InputCategory.UI };
        private static readonly System.Collections.Generic.IReadOnlyList<NineKingsAccess.Input.InputCategory> UiOnly =
            new[] { NineKingsAccess.Input.InputCategory.UI };
        // While the game's pause layer is up (the pause menu and its pages, the compendium, the missions,
        // the perks), the battle and speed keys and the jumps to this screen's stops would act on the run
        // behind it, so they are off.
        public override System.Collections.Generic.IReadOnlyList<NineKingsAccess.Input.InputCategory> InputCategories
            => PauseLayerUp() ? UiOnly : Categories;

        // GameplayUI_PauseMenu.IsActive, which the game uses for the same layer.
        private static bool PauseLayerUp()
        {
            if (Core.GameplayUI_PauseMenu.PauseMenuOnScreen) return true;
            if (GameplayUI.Instance == null) return false;
            var compendium = GameplayUI.Compendium;
            if (compendium != null && compendium.IsActive()) return true;
            var missions = GameplayUI.MissionScreen;
            if (missions != null && missions.IsActive()) return true;
            var perks = GameplayUI.PerkShowcase;
            return perks != null && perks.IsActive();
        }

        public override bool IsActive() => UiRoot() != null;

        private static GameplayUI UiRoot()
        {
            var ui = GameplayUI.Instance;
            if (ui == null || !ui.isActiveAndEnabled || Wave.Data == null || KingdomAreaManager.areas == null) return null;
            if (RunStart.YearShowcaseScreen.Showing()) return null;
            return ui;
        }

        public override void OnPop()
        {
            if (CardDrag.Holding) CardDrag.Release();
            Battle.Reset();
            Construction.Reset();
            Warnings.Reset();
            MultiplayerFaces.Reset();
            PlacementReport.Reset();
            PlotTexts.Reset();
            YearEffects.Reset();
            _hp = -1;
            _goldSpoken = _goldSeen = -1;
            _goldAt = -1f;
            _placing = null;
            _placingPit = false;
            _cancelling = false;
            _lastCard = null;
        }

        public override void Build(GraphBuilder b)
        {
            if (UiRoot() == null) return;
            OfferView.Build(b);
            Battle.Build(b);
            BuildKingdom(b);
            BuildHand(b);
            Construction.BuildTower(b);
            Hud.BuildTimeline(b);
            MultiplayerFaces.Build(b);
            BuildStatus(b);
        }

        // ---- hand ----

        // The stops the kingdom's hotkeys jump to.
        internal static readonly object HandStop = "hand";
        internal static readonly object GridStop = "kingdom";
        internal static readonly object StatusStop = "status";

        // The cards in hand, then the Pit they can be thrown in.
        private void BuildHand(GraphBuilder b)
        {
            var hand = GameplayUI.HandCards;
            bool cardsShown = hand != null && hand.IsActive() && hand.CardsCount > 0;
            if (!cardsShown && Hud.Pit() == null) return;
            b.BeginStop(HandStop);
            if (cardsShown) BuildCards(b, hand);
            Hud.BuildPit(b, OnPit);
        }

        private void BuildCards(GraphBuilder b, GameplayUI_HandCards hand)
        {
            b.PushContext(Loc.T("game.hand"));
            var cards = hand.Cards;
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                if (card == null || card.Card == null) continue;
                b.AddItem(GameUi.Id(card, P), GameUi.ItemNode(() => card.Card.ItemName,
                    highlight: () => { _lastCard = GameUi.Id(card, P); GameUi.Highlight(card.gameObject); },
                    // While an offer is hidden to show the kingdom, the hand is shown but can't be played.
                    activate: () => { if (OfferView.Viewing) CardReader.OpenCard(card.Card, card.Popup); else PickUp(card); },
                    details: () => CardReader.OpenCard(card.Card, card.Popup),
                    state: () => LocalizationManager.GetTermTranslation(card.Card.GetTypeLocalizationKey()),
                    tooltip: () => TextUtil.StripRichText(card.Card.GetDescription()),
                    position: GraphNodes.Position(i + 1, cards.Count),
                    look: () => NineKingsAccess.Looks.Looks.Card(card.Card)));
            }
            b.PopContext();
        }

        private void PickUp(HandCard card)
        {
            var name = card.Card.ItemName;
            var cardSo = card.Card;
            if (!CardDrag.PickUp(card))
            {
                Tts.Speak(Loc.T("drag.cant_pick_up"), interrupt: true);
                return;
            }
            Tts.Speak(Loc.T("drag.picked_up", new { item = name }), interrupt: true);
            // Back to the plot last visited, else the first one the card can go on.
            var land = _lastPlot != null && ShownAreas().Contains(_lastPlot) ? _lastPlot : FirstPlaceable(cardSo) ?? AreaAt(0, 0);
            if (land != null) NineKingsAccess.UI.Navigation.FocusNode(PlotId(land));
        }

        // ---- kingdom ----

        internal const int GridOffset = 3; // game coordinates run -2 to 2; spoken ones 1 to 5

        private static bool Shown(KingdomArea area)
            => area != null && (area.Unlocked || area.HasPlaced || Construction.ShowsLocked(area));

        // A locked plot the game is not showing: in the grid only so the arrows can cross it, since a
        // plot can be bought that touches the rest of the kingdom at a corner.
        private static bool OnlyCrossed(KingdomArea area) => !Shown(area);

        private static ControlId PlotId(KingdomArea area)
        {
            var g = area.GetGridPosition();
            return ControlId.Structural(P + ":plot:" + g.x + ":" + g.y);
        }

        private static KingdomArea AreaAt(int x, int y)
        {
            foreach (var area in KingdomAreaManager.areas)
            {
                if (area == null) continue;
                var g = area.GetGridPosition();
                if (g.x == x && g.y == y) return Shown(area) ? area : null;
            }
            return null;
        }

        // In reading order: top row first, left to right.
        private static List<KingdomArea> ShownAreas()
        {
            var list = new List<KingdomArea>();
            foreach (var area in KingdomAreaManager.areas)
                if (Shown(area)) list.Add(area);
            list.Sort((a, c) =>
            {
                var ga = a.GetGridPosition();
                var gc = c.GetGridPosition();
                return ga.y != gc.y ? gc.y.CompareTo(ga.y) : ga.x.CompareTo(gc.x);
            });
            return list;
        }

        private static KingdomArea FirstPlaceable(Core.Itens.CardSo card)
        {
            foreach (var area in ShownAreas())
                if (area.CanPlace(card)) return area;
            return null;
        }

        private void BuildKingdom(GraphBuilder b)
        {
            var areas = ShownAreas();
            if (areas.Count == 0) return;
            b.BeginStop(GridStop);
            GraphNodes.GridContext(b, Loc.T("game.kingdom"));
            var byPos = new Dictionary<UnityEngine.Vector2Int, KingdomArea>();
            foreach (var area in areas)
            {
                var g = area.GetGridPosition();
                byPos[g] = area;
                b.AddNode(PlotId(area), PlotNode(area, g));
            }
            // After the shown plots, so the grid is still entered on one of those.
            foreach (var area in KingdomAreaManager.areas)
            {
                if (area == null || !OnlyCrossed(area)) continue;
                var g = area.GetGridPosition();
                byPos[g] = area;
                b.AddNode(PlotId(area), PlotNode(area, g));
            }
            // Each arrow goes to the nearest plot that way along the row or column.
            foreach (var pair in byPos)
            {
                var area = pair.Value;
                var g = pair.Key;
                Link(b, byPos, area, g, 0, 1, GraphDir.Up);
                Link(b, byPos, area, g, 0, -1, GraphDir.Down);
                Link(b, byPos, area, g, -1, 0, GraphDir.Left);
                Link(b, byPos, area, g, 1, 0, GraphDir.Right);
            }
            b.PopContext();
        }

        private static void Link(GraphBuilder b, Dictionary<UnityEngine.Vector2Int, KingdomArea> byPos,
            KingdomArea from, UnityEngine.Vector2Int g, int dx, int dy, GraphDir dir)
        {
            for (int step = 1; step <= 4; step++)
            {
                KingdomArea to;
                if (byPos.TryGetValue(new UnityEngine.Vector2Int(g.x + dx * step, g.y + dy * step), out to))
                {
                    b.Connect(PlotId(from), dir, PlotId(to));
                    return;
                }
            }
        }

        private NodeVtable PlotNode(KingdomArea area, UnityEngine.Vector2Int g)
        {
            return GameUi.ItemNode(
                () => (Construction.ShowsLocked(area) || OnlyCrossed(area)) && area.Placed == null ? Construction.LockedLabel()
                    : area.Placed != null ? area.Placed.ItemName : Loc.T("game.plot_empty"),
                highlight: () => { if (Shown(area)) _lastPlot = area; CardDrag.PointAt(area); },
                activate: () => OnPlot(area),
                details: () => PlotStats.Open(area),
                state: () => PlacementReport.Holds(area) ? PlacementReport.FrozenState : PlotState(area),
                position: GraphNodes.GridPosition(g.x + GridOffset, g.y + GridOffset),
                look: () => area.Placed != null ? NineKingsAccess.Looks.Looks.Placed(area.Placed) : Ground())
                // Not live: the game hides and shows the number as a battle ends, which is no news.
                .With(new NodeAnnouncement(() => DamageDealt(area), kind: AnnouncementKinds.Value));
        }

        // The damage the plot dealt in the last battle, the number the game shows over it.
        private static string DamageDealt(KingdomArea area)
            => area.m_DamageTxt != null && area.m_DamageTxt.gameObject.activeInHierarchy && !string.IsNullOrWhiteSpace(area.m_DamageTxt.text)
                ? Loc.T("plot.damage", new { value = GameUi.Text(area.m_DamageTxt) }) : null;

        /// <summary>As a battle ends: put focus back on the plot last visited, or the first one, without
        /// reading it, since the loot or the next view is about to be said.</summary>
        internal static void ReturnToGridQuietly()
        {
            var areas = ShownAreas();
            if (areas.Count == 0) return;
            var land = _lastPlot != null && areas.Contains(_lastPlot) ? _lastPlot : areas[0];
            NineKingsAccess.UI.Navigation.FocusNode(PlotId(land), announce: false);
        }

        private static string Ground() => NineKingsAccess.Looks.Looks.Kingdom(Wave.PlayerKing?.Scriptable);

        public override string Scene => Ground();

        // The card's level and unit count, as the plot's popup shows them, and while a card is held, whether it can go here.
        private static string PlotState(KingdomArea area)
        {
            var view = CardDrag.View();
            bool holding = view != null && view.IsDragging;
            if (OnlyCrossed(area)) return holding ? Loc.T("drag.cant_place") : null;
            if (Construction.ShowsLocked(area) && area.Placed == null) return Construction.LockedState(area);
            var parts = new List<string>();
            if (area.Placed != null)
                parts.Add(LocalizationManager.GetTermTranslation("KingSelection_KingLevel")
                    .Replace("{VAR1}", area.Placed.TooltipLevel.ToString()));
            long units = PlotStats.Units(area);
            if (units >= 0) parts.Add(Plural.T("count.units", units, new { count = units }));
            if (holding && !area.CanPlace(view.SelectedCard))
                parts.Add(Loc.T("drag.cant_place"));
            var blessing = BlessingPlots.OnPlot(area);
            if (blessing != null) parts.Add(blessing);
            return parts.Count > 0 ? string.Join(", ", parts) : null;
        }

        private void OnPlot(KingdomArea area)
        {
            var view = CardDrag.View();
            if (view == null || !view.IsDragging)
            {
                if (Construction.ShowsLocked(area) && area.Placed == null) Construction.Buy(area);
                else if (area.Placed != null) PlotStats.Open(area);
                return;
            }
            if (OnlyCrossed(area) || !area.CanPlace(view.SelectedCard))
            {
                Tts.Speak(Loc.T("drag.cant_place"), interrupt: true);
                return;
            }
            CardDrag.PointAt(area);
            _placing = area;
            _placingPit = false;
            _cancelling = false;
            _waitFrames = 0;
        }

        // Throwing the held card in the Pit, as dropping it there does.
        private void OnPit()
        {
            var pit = Hud.Pit();
            var view = CardDrag.View();
            if (pit == null || view == null || !view.IsDragging) return;
            if (!pit.CanPlace())
            {
                Tts.Speak(Loc.T("drag.cant_place"), interrupt: true);
                return;
            }
            CardDrag.PointAt(Hud.PitCenter(pit));
            _placing = null;
            _placingPit = true;
            _cancelling = false;
            _waitFrames = 0;
        }

        // ---- gold and lives ----

        // Gold and lives, then the decrees in play.
        private static void BuildStatus(GraphBuilder b)
        {
            b.BeginStop(StatusStop);
            b.AddItem(ControlId.Structural(P + ":gold"), GraphNodes.Text(
                () => LocalizationManager.GetTermTranslation("UI_Custom_Conditions_Gold"))
                .With(new NodeAnnouncement(() => Wave.Data.Currency.ToString(), live: true, kind: AnnouncementKinds.Value),
                    GraphNodes.TooltipPart(StatusExtras.CurrencyAlert)));
            var life = PlayerLife.Instance;
            if (life != null)
                b.AddItem(ControlId.Structural(P + ":lives"), new NodeVtable
                {
                    Announcements = new List<NodeAnnouncement>
                    {
                        new NodeAnnouncement(() => LivesText(life), live: true),
                        new NodeAnnouncement(() => StatusExtras.ExtraLives(life), live: true, kind: AnnouncementKinds.Value),
                    },
                });
            Hud.BuildPolicies(b);
        }

        /// <summary>A hotkey's jump to one of the kingdom's stops, or word that it isn't shown.</summary>
        internal static void Jump(object stop, string nameKey)
        {
            if (!NineKingsAccess.UI.Navigation.JumpToStop(stop)) NotShown(Loc.T(nameKey));
        }

        private static void NotShown(string name) => Tts.Speak(Loc.T("nav.not_shown", new { name }), interrupt: true);

        // H: the card last visited, else the first one. The Pit shares the hand's stop, so the stop's own
        // memory would land there after P.
        internal static void JumpToHand()
        {
            if (NineKingsAccess.UI.Navigation.JumpToNode(_lastCard)) return;
            var hand = GameplayUI.HandCards;
            if (hand != null && hand.IsActive())
                foreach (var card in hand.Cards)
                    if (card != null && NineKingsAccess.UI.Navigation.JumpToNode(GameUi.Id(card, P))) return;
            Jump(HandStop, "game.hand");
        }

        // P: the Pit.
        internal static void JumpToPit()
        {
            var pit = Hud.Pit();
            if (pit == null || !NineKingsAccess.UI.Navigation.JumpToNode(Hud.PitId(pit)))
                NotShown(LocalizationManager.GetTermTranslation("UI_Pit"));
        }

        // The game's own words for its lives, as hovering them shows.
        private static string LivesText(PlayerLife life)
        {
            var text = LocalizationManager.GetTermTranslation("Lives_Hover").Replace("{VAR1}", life.HealthPoints.ToString());
            var king = Wave.PlayerKing?.Scriptable;
            if (king != null) text = king.ProcessStringProperties(text);
            return TextUtil.StripRichText(text);
        }

        // Lives in the game's words when they change; gold as the change and the new total.
        private void TickStatus()
        {
            var life = PlayerLife.Instance;
            if (life != null)
            {
                if (_hp >= 0 && life.HealthPoints != _hp) Tts.Speak(LivesText(life));
                _hp = life.HealthPoints;
            }
            long gold = Wave.Data.Currency;
            if (_goldSpoken < 0) { _goldSpoken = _goldSeen = gold; return; }
            if (gold != _goldSeen)
            {
                _goldSeen = gold;
                _goldAt = UnityEngine.Time.unscaledTime + GoldQuiet;
            }
            else if (_goldAt >= 0f && UnityEngine.Time.unscaledTime >= _goldAt)
            {
                _goldAt = -1f;
                if (gold != _goldSpoken)
                {
                    long delta = gold - _goldSpoken;
                    Tts.Speak(Loc.T("game.gold_changed", new
                    {
                        delta = (delta > 0 ? "+" : "") + delta,
                        gold = LocalizationManager.GetTermTranslation("UI_Custom_Conditions_Gold"),
                        value = gold,
                    }));
                    _goldSpoken = gold;
                }
            }
        }

        // ---- dropping ----

        public override void OnUpdate()
        {
            if (UiRoot() == null) return;
            Battle.Tick();
            Hud.Tick();
            TickStatus();
            Construction.Tick();
            Warnings.Tick();
            MultiplayerFaces.Tick();
            PlotTexts.Tick();
            PlacementReport.Tick();
            YearEffects.Tick();

            // The game ended the drag by itself (a battle began, the card was used up).
            if (CardDrag.Holding && !CardDrag.Dragging)
            {
                CardDrag.Release();
                _placing = null;
                _placingPit = false;
                _cancelling = false;
            }

            if ((_placing != null || _placingPit) && CardDrag.Holding)
            {
                // Let go once the game has the plot (or the Pit) under its cursor; if it never does, put
                // the card back.
                var pit = Hud.Pit();
                bool hovered = _placingPit ? pit != null && pit._goingToPlace : _placing._goingToPlace;
                if (hovered)
                {
                    var name = CardDrag.View().SelectedCard?.ItemName;
                    var said = _placingPit
                        ? Loc.T("drag.placed_in", new { item = name, target = GameUi.Text(pit.m_DiscardCardsPopupTitle) })
                        : Loc.T("drag.placed", new { item = name });
                    if (!_placingPit) PlacementReport.Begin(_placing, PlotState(_placing));
                    CardDrag.Release();
                    _placing = null;
                    _placingPit = false;
                    Tts.Speak(said, interrupt: true);
                }
                else if (++_waitFrames > ReleaseWaitFrames)
                {
                    _placing = null;
                    _placingPit = false;
                    StartCancel(Loc.T("drag.cant_place"));
                }
            }
            else if (_cancelling && CardDrag.Holding)
            {
                if (!AnyGoingToPlace() || ++_waitFrames > ReleaseWaitFrames)
                {
                    CardDrag.Release();
                    _cancelling = false;
                }
            }
        }

        private static bool AnyGoingToPlace()
        {
            foreach (var area in KingdomAreaManager.areas)
                if (area != null && area._goingToPlace) return true;
            return ThePit.Instance != null && ThePit.Instance._goingToPlace;
        }

        private void StartCancel(string message)
        {
            CardDrag.PointAway();
            _cancelling = true;
            _waitFrames = 0;
            Tts.Speak(message, interrupt: true);
        }

        public override bool OnBack()
        {
            if (CardDrag.Holding)
            {
                _placing = null;
                _placingPit = false;
                StartCancel(Loc.T("drag.put_back"));
                return true;
            }
            if (OfferView.Back()) return true;
            if (MultiplayerFaces.OnBack()) return true;
            // The game's pause key (GameplayUI_PauseMenu.Update): Show refuses whenever the game can't pause.
            var pause = GameUi.Sub<GameplayUI, Core.GameplayUI_PauseMenu>(GameplayUI.Instance);
            if (pause == null || Core.GameplayUI_PauseMenu.PauseMenuOnScreen) return false;
            pause.SwitchVisibility();
            return Core.GameplayUI_PauseMenu.PauseMenuOnScreen;
        }
    }
}
