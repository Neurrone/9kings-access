using System;
using System.Collections.Generic;
using NineKingsAccess.Input;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.UI
{
    /// <summary>
    /// The graph-based navigator: runs every screen on the key-graph core (<see cref="KeyGraph"/> over
    /// the graph the screen's Build declares). Announcements are pull-based: the graph is rebuilt per
    /// operation and per frame, focus is reconciled by identity, and a focus change is announced
    /// exactly once no matter what caused it (input, a screen moving focus, a content rebuild, or the
    /// game rebuilding a panel).
    /// </summary>
    public sealed partial class GraphNavigator : Navigator
    {
        // One GraphState per LIVE screen (focus cursor, per-stop memory, tree expansion): a screen
        // covered by another (a tooltip reader, a dropdown submenu, any higher layer) keeps its state
        // and restores exactly where you were when focus returns; a POPPED screen's state is dropped
        // (ScreenClosed), so reopening starts fresh — matching the old retained-tree lifecycle.
        private readonly Dictionary<Screens.Screen, GraphState> _states =
            new Dictionary<Screens.Screen, GraphState>();
        private GraphState _state = new GraphState();
        private KeyGraph _graph;

        // The differ's memory: the node identity (and its render node, for context diffing) last spoken.
        private ControlId _lastSpokenKey;
        private GraphNode _lastSpokenNode;

        // A focus request whose target isn't in the render yet (lazy content): applied by EnsureFocus.
        private ControlId _pendingFocus;
        private bool _pendingAnnounce;


        /// <summary>Focus = a focused NODE.</summary>
        public override bool HasFocus => _graph?.CurrentNode != null;

        public override void Attach(Screens.Screen screen)
        {
            bool same = ReferenceEquals(screen, Screen);
            Screen = screen;
            if (!same)
            {
                // Swap to this screen's own state (creating it on first attach). The differ memory
                // resets so the (possibly restored) landing announces itself on return.
                if (screen != null)
                {
                    if (!_states.TryGetValue(screen, out _state))
                    {
                        _state = new GraphState();
                        _states[screen] = _state;
                    }
                }
                else
                {
                    _state = new GraphState();
                }
                _lastSpokenKey = null;
                _lastSpokenNode = null;
                _highlightKey = null;
                _pendingFocus = null;
                _pendingStop = null;
                _liveKey = null;
            }
            _graph = screen != null ? new KeyGraph(() => BuildRender(screen), _state) : null;
        }

        public override void ScreenClosed(Screens.Screen screen)
        {
            if (screen != null) _states.Remove(screen);
        }

        public override void FocusNode(ControlId id, bool announce = true)
        {
            if (id == null) return;
            _pendingFocus = id;
            _pendingAnnounce = announce;
        }

        // Idle-rebuild throttle (see EnsureFocus): full immediate-mode rebuilds only every Nth frame.
        private int _lastIdleRender = int.MinValue;
        private const int IdleRenderEvery = 6; // ~100ms at 60fps

        // A pending land-on-stop request (applied by EnsureFocus once the stop has nodes, like
        // _pendingFocus): resolves to the stop's FIRST node at apply time, so it works when the
        // caller can't know the node keys (a wizard page whose content varies per step).
        private object _pendingStop;

        public override void FocusStop(object stopKey)
        {
            _pendingStop = stopKey;
        }

        public override object FocusedStopKey => _graph?.CurrentNode?.StopKey;

        public override bool JumpToStop(object stopKey)
        {
            if (_graph?.Current == null || KeyGraph.StopLanding(_graph.Current, _graph.State, stopKey) == null) return false;
            return LandOnStop(stopKey);
        }

        public override bool JumpToNode(ControlId id)
        {
            var node = id != null ? _graph?.Current?.NodeAt(id) : null;
            if (node == null) return false;
            Land(node);
            return true;
        }

        private static string LookAt(string key)
            => NineKingsAccess.Looks.LookBook.Get(key) ?? Loc.T("look.none");

        // The Tab-stops holding a grid, in Tab order.
        private List<object> GridStops()
        {
            var grids = new List<object>();
            var render = _graph?.Current;
            if (render == null) return grids;
            foreach (var node in render.Order)
            {
                if (node.StopKey == null || grids.Contains(node.StopKey)) continue;
                for (var p = node.Parent; p != null; p = p.Parent)
                    if (p.IsGrid) { grids.Add(node.StopKey); break; }
            }
            return grids;
        }

        public override bool JumpToGrid()
        {
            var grids = GridStops();
            if (grids.Count == 0) return false;
            int at = grids.IndexOf(FocusedStopKey);
            return JumpToStop(grids[(at + 1) % grids.Count]);
        }

        /// <summary>The live render + focused node id (DEBUG inspection — the /gui dump).</summary>
        internal GraphRender CurrentRender => _graph?.Current;
        internal ControlId FocusedNodeId => _graph?.CurrentNode?.Id;

        // Screens declare fresh from live game state on every render (immediate mode).
        private GraphRender BuildRender(Screens.Screen screen)
        {
            var b = new GraphBuilder(_state.Expanded); // groups consult the persistent expansion set
            screen.Build(b);
            return b.Build();
        }

        public override void Blur()
        {
            _state.CurKey = null;
            _lastSpokenKey = null;
            _lastSpokenNode = null;
            _highlightKey = null;
            _pendingFocus = null;
            _liveKey = null;
        }

        /// <summary>The per-frame pull: rebuild + reconcile, establish initial focus when content appears,
        /// apply pending focus requests, and announce any focus-identity change exactly once. This single
        /// path replaces the initial-focus debt, the per-callsite announce decisions, and the stranded-
        /// panel special case of the old navigator.</summary>
        public override void EnsureFocus()
        {
            if (Screen == null || _graph == null) return;

            // Throttle the IDLE rebuild: every input path rerenders on its own before acting, so this
            // per-frame pull only needs to catch content appearing, external focus drift, and live-state
            // flips — none of which need 60Hz. A full screen.Build each frame burned ~6ms + Boehm GC
            // churn on big item tables. On throttled frames
            // still watch the focused node's live parts against the cached render (closures read live
            // game state, so value flips are caught at full rate; only structure lags ~100ms).
            bool mustRender = _state.CurKey == null || _pendingFocus != null || _pendingStop != null;
            if (!mustRender && UnityEngine.Time.frameCount - _lastIdleRender < IdleRenderEvery)
            {
                var cached = _graph.CurrentNode;
                if (cached != null) { Highlight(cached); WatchLive(cached); }
                return;
            }
            _lastIdleRender = UnityEngine.Time.frameCount;

            if (_state.CurKey == null && _pendingFocus == null)
            {
                // Unfocused screens (exploration) stay unfocused until Tab seats a cursor.
                if (Screen.StartUnfocused) return;
                if (!_graph.Rerender()) return; // no content yet — Reconcile will seat the start node once there is
                // Declared initial landing (a wizard's page content): seat the stop's landing node
                // (remembered → selected member → first), BEFORE the differ announces below.
                var stop = Screen.InitialFocusStop;
                if (stop != null)
                {
                    var land = KeyGraph.StopLanding(_graph.Current, _graph.State, stop);
                    if (land != null) _graph.Focus(land.Id);
                }
            }
            else
            {
                if (!_graph.Rerender()) return; // nothing focusable this frame — retry
                if (_pendingFocus != null)
                {
                    // One retry frame for a target focused mid-build; a target that still isn't in the
                    // render was removed — drop the request rather than re-seating every frame.
                    if (_graph.Current.Nodes.ContainsKey(_pendingFocus))
                    {
                        _graph.Focus(_pendingFocus);
                        if (!_pendingAnnounce) { _lastSpokenKey = _pendingFocus; _lastSpokenNode = _graph.CurrentNode; }
                    }
                    _pendingFocus = null;
                }
                if (_pendingStop != null)
                {
                    var land = KeyGraph.StopLanding(_graph.Current, _graph.State, _pendingStop);
                    if (land != null) _graph.Focus(land.Id);
                    _pendingStop = null; // announce rides the normal differ below
                }
            }

            var node = _graph.CurrentNode;
            if (node == null) return;
            Highlight(node);

            if (_lastSpokenKey == null || !_lastSpokenKey.Equals(node.Id))
            {
                // Queued (not interrupting): landings follow the screen name / preceding feedback.
                if (FocusMode.Active) Speak(ComposeMove(_lastSpokenNode, node, entry: _lastSpokenNode == null));
                _lastSpokenKey = node.Id;
                _lastSpokenNode = node;
            }

            WatchLive(node);
        }

        // ---- live announcements: watch the FOCUSED node's Live parts and speak a part when its value
        // changes (an async toggle settling, the game flipping a state) — state feedback in the
        // architecture instead of per-element watcher machinery. Baselines silently whenever focus lands
        // on a new identity (the focus announcement already spoke the initial state).
        private ControlId _liveKey;
        private readonly List<string> _liveValues = new List<string>();

        public override void RebaselineLive() => _liveKey = null;

        private void WatchLive(GraphNode node)
        {
            var anns = GraphAnnouncer.EffectiveAnnouncements(node); // type-merged + settings-filtered
            if (anns.Count == 0) return;
            bool baseline = _liveKey == null || !_liveKey.Equals(node.Id) || _liveValues.Count != anns.Count;
            if (baseline) { _liveKey = node.Id; _liveValues.Clear(); }

            for (int i = 0; i < anns.Count; i++)
            {
                if (anns[i] == null || !anns[i].Live)
                {
                    if (baseline) _liveValues.Add(null);
                    continue;
                }
                string v = null;
                try { v = anns[i].Text?.Invoke(); } catch { }
                if (baseline) { _liveValues.Add(v); continue; }
                if (!string.Equals(_liveValues[i], v))
                {
                    _liveValues[i] = v;
                    if (!string.IsNullOrEmpty(v) && FocusMode.Active) Speak(v, interrupt: false);
                }
            }
        }

        public override void AnnounceCurrent()
        {
            if (_graph == null) return;
            // An unfocused screen with nothing focused has nothing to announce — and Rerender would
            // auto-seat a phantom focus at the start node.
            if (_state.CurKey == null && Screen != null && Screen.StartUnfocused) return;
            if (!_graph.Rerender()) return;
            var node = _graph.CurrentNode;
            if (node == null) return;
            Speak(ComposeMove(null, node, entry: true));
            _lastSpokenKey = node.Id;
            _lastSpokenNode = node;
        }


        // ---- input ----

        public override bool OnInputJustPressed(InputAction action)
        {
            switch (action.Key)
            {
                case "ui.up": return Arrow(NavDirection.Up);
                case "ui.down": return Arrow(NavDirection.Down);
                case "ui.left": return Arrow(NavDirection.Left);
                case "ui.right": return Arrow(NavDirection.Right);
                case "ui.next": return Tab(1);
                case "ui.prev": return Tab(-1);
                case "ui.home": return JumpEdge(first: true);
                case "ui.end": return JumpEdge(first: false);
                // Region jumps consume only when the focused node is IN a region (adapter FlowSheets
                // stamp regions too) — elsewhere Ctrl+arrows bubble to any global binding on them.
                case "ui.regionPrev": return _graph?.CurrentNode?.RegionKey != null && RegionJump(-1);
                case "ui.regionNext": return _graph?.CurrentNode?.RegionKey != null && RegionJump(1);
                case "ui.activate":
                {
                    if (_graph?.CurrentNode == null) return false;
                    VtableActivate();
                    return true;
                }
                case "ui.secondary":
                {
                    var node = _graph?.CurrentNode;
                    if (node == null) return false;
                    if (node.Vtable.OnSecondary != null) _graph.Secondary();
                    return true;
                }
                case "ui.back":
                    return Screen != null && Screen.OnBack();
                case "ui.tooltip":
                {
                    var node = _graph?.CurrentNode;
                    if (node == null) return false;
                    if (node.Vtable.OnTooltip != null) { _graph.Tooltip(); return true; }
                    Speak(Loc.T("nav.no_details"));
                    return true;
                }
                case "ui.look":
                {
                    var node = _graph?.CurrentNode;
                    if (node == null) return false;
                    Speak(LookAt(node.Vtable.Look?.Invoke()), interrupt: true);
                    return true;
                }
                case "ui.look_scene":
                    Speak(LookAt(Screen?.Scene), interrupt: true);
                    return true;
                case "ui.drag":
                {
                    var node = _graph?.CurrentNode;
                    if (node == null) return false;
                    if (node.Vtable.OnDrag != null) { _graph.Drag(); return true; }
                    Speak(Loc.T("drag.no_target"));
                    return true;
                }
                case "ui.delete":
                {
                    var node = _graph?.CurrentNode;
                    if (node == null) return false;
                    if (node.Vtable.OnDelete != null) { _graph.Delete(); return true; }
                    Speak(Loc.T("delete.no_target"));
                    return true;
                }
                default:
                    return false;
            }
        }

        public override bool Applies(InputAction action)
        {
            var node = _graph?.CurrentNode;
            switch (action.Key)
            {
                case "ui.up": case "ui.down": case "ui.left": case "ui.right":
                case "ui.home": case "ui.end": case "ui.activate":
                    return node != null;
                case "ui.next": case "ui.prev":
                    return _graph?.Current != null && _graph.Current.Order.Count > 0;
                case "ui.regionPrev": case "ui.regionNext":
                    return node?.RegionKey != null;
                case "ui.secondary": return node?.Vtable.OnSecondary != null;
                case "ui.tooltip": return node?.Vtable.OnTooltip != null;
                case "ui.drag": return node?.Vtable.OnDrag != null;
                case "ui.delete": return node?.Vtable.OnDelete != null;
                case "ui.look": return node != null; // listed even where there's no picture to describe
                case "ui.look_scene": return NineKingsAccess.Looks.LookBook.Get(Screen?.Scene) != null;
                case "ui.go_grid": return GridStops().Count > 0;
                default: return true;
            }
        }

        private static GraphDir ToDir(NavDirection dir)
        {
            switch (dir)
            {
                case NavDirection.Up: return GraphDir.Up;
                case NavDirection.Down: return GraphDir.Down;
                case NavDirection.Left: return GraphDir.Left;
                default: return GraphDir.Right;
            }
        }

        private bool Arrow(NavDirection dir)
        {
            var focusNode = _graph?.CurrentNode;
            if (focusNode == null) return false;

            // A focused slider/dropdown adjusts on Left/Right (priority over any navigation).
            if (dir == NavDirection.Left || dir == NavDirection.Right)
            {
                if (VtableAdjust(dir == NavDirection.Right ? 1 : -1)) return true;
            }

            // Edge-wired movement first (rows/grids/flattened tree rows all ride edges).
            var move = _graph.Move(ToDir(dir));
            if (move.Moved) { AnnounceMove(move); return true; }

            // At an edge. Left/Right get tree semantics: expand/collapse a group, descend into an
            // expanded one, ascend from a child — generic engine operations over Parent/Expandable.
            if (dir == NavDirection.Left || dir == NavDirection.Right)
            {
                var tr = dir == NavDirection.Right ? _graph.TreeRight() : _graph.TreeLeft();
                switch (tr.Kind)
                {
                    case KeyGraph.TreeMove.Expanded:
                    case KeyGraph.TreeMove.Collapsed:
                        SpeakFocusedState();
                        return true;
                    case KeyGraph.TreeMove.EmptyGroup:
                        Speak(Loc.T("nav.no_details"), interrupt: true);
                        return true;
                    case KeyGraph.TreeMove.Descended:
                    case KeyGraph.TreeMove.Ascended:
                        AnnounceMove(tr.Move);
                        return true;
                    case KeyGraph.TreeMove.Leaf:
                        return true; // inside a tree; nothing that way — consume
                }
            }

            // Nothing moved: consume edges inside trees (old behavior); bubble from plain lists so
            // an unfocused screen's arrows fall through to the overlay.
            return KeyGraph.InTree(focusNode);
        }

        // Speak the focused group's post-toggle state (its full readout includes expanded/collapsed) and
        // rebaseline the differ+live watch so the toggle isn't re-announced.
        private void SpeakFocusedState()
        {
            var node = _graph.CurrentNode;
            if (node == null) return;
            Speak(GraphAnnouncer.LeafText(node), interrupt: true);
            _lastSpokenKey = node.Id;
            _lastSpokenNode = node;
            _liveKey = null;
        }

        private bool Tab(int step)
        {
            // Snapshot BEFORE rerendering: Reconcile auto-seats a null cursor at the start node, and an
            // unfocused screen's Tab must enter at the first stop, not step from that phantom seat.
            bool wasUnfocused = _state.CurKey == null;
            if (_graph == null || !_graph.Rerender())
                return false; // no focusable content: on an unfocused-capable screen Tab has nothing to enter

            // Past the ends, a screen that starts unfocused returns to that state rather than wrapping.
            bool startUnfocused = Screen != null && Screen.StartUnfocused;
            bool wrap = Screen != null && Screen.Wrap && !startUnfocused;
            var stop = _graph.TargetStop(step, wrap, wasUnfocused, out bool pastEnd);
            if (pastEnd)
            {
                if (startUnfocused)
                {
                    Blur(); // truly unfocused → a later re-entry stays in exploration
                    if (!string.IsNullOrEmpty(Screen.ScreenName)) Speak(Screen.ScreenName, interrupt: true);
                }
                return true; // at the end; consume
            }
            return stop != null && LandOnStop(stop);
        }

        // Land on a stop (Tab cycling).
        private bool LandOnStop(object stopKey)
        {
            // Remembered position → SELECTED member → first node (the shared StopLanding — so Tab
            // into a radio/tab group lands on the current pick, not the top).
            var land = KeyGraph.StopLanding(_graph.Current, _graph.State, stopKey);
            if (land != null) Land(land);
            return true;
        }

        // Focus a node now and say it, interrupting.
        private void Land(GraphNode land)
        {
            if (!_graph.Focus(land.Id)) return;

            var node = _graph.CurrentNode;
            PlayHover(node);
            Speak(ComposeMove(_lastSpokenNode, node, entry: false), interrupt: true);
            _lastSpokenKey = node.Id;
            _lastSpokenNode = node;
        }

        // The landed node's own hover sound when it declares one.
        private static void PlayHover(NineKingsAccess.UI.Graph.GraphNode node)
        {
            var custom = node?.Vtable?.HoverSound;
            if (custom == null) return;
            try { custom(); }
            catch (System.Exception e) { Main.Log?.Error("[nav] hover sound failed: " + e.Message); }
        }

        private bool JumpEdge(bool first)
        {
            var focusNode = _graph?.CurrentNode;
            if (focusNode == null) return false;

            // In a tree (adapter or native): first/last sibling at the current depth.
            if (KeyGraph.InTree(focusNode))
            {
                var sib = _graph.MoveToSiblingEdge(first);
                if (sib.Moved) AnnounceMove(sib);
                return true;
            }

            // First/last along the vertical axis of the current structure.
            var move = _graph.MoveToEdge(first ? GraphDir.Up : GraphDir.Down);
            if (move.Moved) AnnounceMove(move);
            return true;
        }

        private bool RegionJump(int dir)
        {
            var result = _graph.MoveRegion(dir);
            if (!result.Moved) return true; // no region that way → consume
            AnnounceMove(result, regionEntry: true);
            return true;
        }


        // The game's highlight follows focus: run the focused node's OnFocus once per landing.
        private ControlId _highlightKey;

        private void Highlight(GraphNode node)
        {
            if (node == null || (_highlightKey != null && _highlightKey.Equals(node.Id))) return;
            _highlightKey = node.Id;
            var onFocus = node.Vtable?.OnFocus;
            if (onFocus == null) return;
            try { onFocus(); }
            catch (Exception e) { Main.Log?.Error("OnFocus threw for " + node.Id + ": " + e); }
        }

        private void AnnounceMove(MoveResult result, bool regionEntry = false)
        {
            var node = result.To;
            if (node == null) return;
            Highlight(node);
            PlayHover(node);
            Speak(ComposeMove(result.From, node, entry: false, transitionLabel: result.TransitionLabel, regionEntry: regionEntry), interrupt: true);
            _lastSpokenKey = node.Id;
            _lastSpokenNode = node;
        }

        // Run the focused node's vtable activation; speak its StateText as immediate feedback when it
        // declares one, and rebaseline the live watch so the same change isn't spoken twice.
        private bool VtableActivate()
        {
            var node = _graph.CurrentNode;
            if (node?.Vtable.OnActivate == null) return false;
            _graph.Activate();
            node = _graph.CurrentNode;
            var st = node?.Vtable.StateText;
            if (st != null)
            {
                Speak(st(), interrupt: true);
                _liveKey = null; // rebaseline: the change was just spoken synchronously
            }
            return true;
        }

        private bool VtableAdjust(int sign)
        {
            var node = _graph.CurrentNode;
            if (node?.Vtable.OnAdjust == null) return false;
            _graph.TryAdjust(sign, large: false);
            node = _graph.CurrentNode;
            var st = node?.Vtable.StateText;
            if (st != null)
            {
                Speak(st(), interrupt: true);
                _liveKey = null; // rebaseline: the change was just spoken synchronously
            }
            return true;
        }

        // ---- composition (GraphAnnouncer for lists/trees; ported sheet/table framing for grids) ----

        private string ComposeMove(GraphNode from, GraphNode to, bool entry, string transitionLabel = null, bool regionEntry = false)
        {
            return GraphAnnouncer.Compose(entry ? null : from, to, transitionLabel);
        }
    }
}
