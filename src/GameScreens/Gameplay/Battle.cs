using System.Collections.Generic;
using Core;
using Core.Entities;
using Core.Kingdoms;
using GameplayInterface;
using I2.Loc;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;
using UnityEngine;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// A battle, as its bar at the bottom of the screen shows it (GameplayUI_BattleBar): the player's
    /// army and the enemy's, each as its king's name and units alive out of units at the start, the
    /// ghosts left when the game shows them, and the base's attack charge. Read as a stop named
    /// "Battle" while the bar is up, and announced: "Battle Start" when it comes up, then the enemy's
    /// army once it has all arrived ("King of Spells: 3 Wizards, 2 Warlocks"), each army's losses
    /// and gains by unit (once the numbers have held still for 0.3 seconds, as one batch: "King of
    /// Nature lost 2 Wolves, 1 Boar, 12 left"), what each base attack fired did (BaseAttackReport),
    /// and "The Battle Is Over" with the final numbers.
    ///
    /// The base attack hits a circle where the cursor is while the interact button is held, once
    /// charged. Targets are clusters of enemies: groups that fit in the attack's circle, the biggest
    /// first, weighted towards those nearer the base. [ and ] step through them, putting the cursor on
    /// each (so the game's aiming circle shows there) and reading what is in it. Backslash, or Enter on
    /// the attack, fires at the chosen cluster (the best one when none is chosen): it aims there and holds
    /// the controller interact button until the shot goes, through the game's own attack
    /// (PlayerBase.Update).
    /// </summary>
    internal static class Battle
    {
        private const string P = "battle";
        public static readonly object Stop = "battle";
        private const float FireTimeout = 0.5f;  // how long the button is held waiting for the shot
        private const float NearWeight = 0.5f;   // the nearest cluster counts this much more than the farthest

        private static bool _wasUp;
        // Units alive when last spoken, and as now seen; a change is spoken once the numbers have held
        // still for a moment, as one batch, so a burst of deaths is one line rather than many.
        private const float BatchQuiet = 0.3f;
        private static string _allySpoken, _enemySpoken, _allySeen, _enemySeen;
        private static float _batchAt = -1f;
        private static bool _wasReady;
        private static string _endTally;
        private static float _fireUntil = -1f;
        // Each side's units by name when last spoken.
        private static Dictionary<string, long> _allyRoster, _enemyRoster;
        private static bool _armyPending; // the enemy's army is still to be read at the battle's start
        private const float FocusWait = 3f; // how long the battle's stop waits for the army to be read
        private static float _focusAt = -1f;

        // The chosen target: the enemies in it, followed as they move.
        private static List<Troop> _target;
        private static int _targetIndex = -1;

        public static GameplayUI_BattleBar Bar()
        {
            var bar = GameplayUI.Instance != null ? GameplayUI.BattleBar : null;
            return bar != null && bar.IsActive() ? bar : null;
        }

        // ---- reading the bar ----

        // "9 | 9" as the bar shows it, read as alive and total.
        private static string Units(TMPro.TMP_Text text)
        {
            var raw = GameUi.Text(text);
            if (string.IsNullOrEmpty(raw)) return null;
            var parts = raw.Split('|');
            if (parts.Length != 2) return raw;
            return Loc.T("battle.units", new { alive = parts[0].Trim(), total = parts[1].Trim() });
        }

        private static string Alive(TMPro.TMP_Text text)
        {
            var raw = GameUi.Text(text);
            return string.IsNullOrEmpty(raw) ? null : raw.Split('|')[0].Trim();
        }

        private static string Tally(GameplayUI_BattleBar bar)
            => Loc.T("battle.tally", new
            {
                ally = GameUi.Text(bar.m_AllySliderKingName),
                allyAlive = Alive(bar.m_AllySliderFGTxt),
                enemy = GameUi.Text(bar.m_EnemySliderKingName),
                enemyAlive = Alive(bar.m_EnemySliderFGTxt),
            });

        public static void Build(GraphBuilder b)
        {
            var bar = Bar();
            if (bar == null) return;
            b.BeginStop(Stop).PushContext(LocalizationManager.GetTermTranslation("WaveType_Battle"));
            if (bar.m_PowerSlider != null && bar.m_PowerSlider.gameObject.activeInHierarchy)
                b.AddItem(ControlId.Structural(P + ":attack"), new NodeVtable
                {
                    Announcements = new List<NodeAnnouncement>
                    {
                        GraphNodes.LabelPart(() => Loc.T("battle.base_attack")),
                        new NodeAnnouncement(AttackState, kind: AnnouncementKinds.Value),
                    },
                    OnActivate = Fire,
                });
            b.AddItem(ControlId.Structural(P + ":ally"), Army(() => GameUi.Text(bar.m_AllySliderKingName), () => Units(bar.m_AllySliderFGTxt)));
            if (bar.m_ImpsLeftSlider != null && bar.m_ImpsLeftSlider.gameObject.activeInHierarchy)
                b.AddItem(ControlId.Structural(P + ":ghosts"), Army(
                    () => GameUi.Text(bar.m_ImpsLeftSlider.GetComponentInChildren<TMPro.TMP_Text>(true)),
                    () => Units(bar.m_SecondaryPlayerSliderFGTxt)));
            b.AddItem(ControlId.Structural(P + ":enemy"), Army(() => GameUi.Text(bar.m_EnemySliderKingName), () => Units(bar.m_EnemySliderFGTxt)));
            BossBars.Build(b, bar);
            b.PopContext();
        }

        private static NodeVtable Army(System.Func<string> name, System.Func<string> units)
            => GraphNodes.Text(name).With(new NodeAnnouncement(units, kind: AnnouncementKinds.Value));

        // ---- the base attack ----

        private static bool AutoAttack => GameplayUI_ChangeSpeedView.AutoAttackEnabled;

        // As PlayerBase.Update decides whether the base can attack at all.
        private static bool CanAttack(PlayerBase pb)
        {
            var data = Wave.Data;
            return pb != null && data != null && data.Running && data.CombatOn && data.EntitiesCanAct
                && pb._attackFunction != null && pb._getAttackCircleRadius != null && pb._canAttack != null
                && Wave.EnemiesAlive > 0 && pb._canAttack.Invoke();
        }

        // The game's own test for a shot (time past the next attack time). AttackRechargePercentage is
        // no good for this: it reads 0 at the start of a battle, after SetupAttack, while the base is ready.
        private static bool Ready(PlayerBase pb) => Time.time >= pb._nextAttackTime;

        private static float Charge(PlayerBase pb)
        {
            if (Ready(pb)) return 1f;
            float span = pb._nextAttackTime - pb._lastAttackTime;
            return span > 0f ? Mathf.Clamp01((Time.time - pb._lastAttackTime) / span) : 0f;
        }

        private static string AttackState()
        {
            var pb = Wave.PlayerBase;
            if (AutoAttack) return Loc.T("battle.attack_auto");
            if (!CanAttack(pb)) return Loc.T("battle.attack_unavailable");
            if (Ready(pb)) return Loc.T("battle.attack_ready");
            return Loc.T("battle.attack_charging", new { percent = Mathf.FloorToInt(Charge(pb) * 100f) });
        }

        /// <summary>Fire at the chosen cluster, or the best one.</summary>
        public static void Fire()
        {
            var pb = Wave.PlayerBase;
            if (Bar() == null) return;
            if (AutoAttack || !CanAttack(pb) || !Ready(pb))
            {
                Tts.Speak(AttackState(), interrupt: true);
                return;
            }
            Vector3 center;
            if (!TargetCenter(out center))
            {
                var clusters = Clusters(pb);
                if (clusters.Count == 0) return;
                _target = clusters[0].Members;
                _targetIndex = 0;
                center = clusters[0].Center;
            }
            AimAt(pb, center);
            pb.AimingPosition = center; // start the aim there rather than gliding to it
            var button = Core.Input.ControllerInteract;
            button.m_Performing = true;
            button.IsPressing = true;
            _fireUntil = Time.unscaledTime + FireTimeout;
        }

        // The game aims at the cursor plus the king's attack offset.
        private static void AimAt(PlayerBase pb, Vector3 world)
        {
            var camera = Camera.main;
            if (camera == null) return;
            var offset = (Vector3)Wave.PlayerKing.Scriptable.AttackOffset;
            Core.Cursor.Position = camera.WorldToScreenPoint(world - offset);
        }

        // Let go of the button once the shot is gone (the base is recharging) or the wait ran out.
        private static void TickFire()
        {
            if (_fireUntil < 0f) return;
            var pb = Wave.PlayerBase;
            bool fired = pb != null && !Ready(pb);
            if (!fired && Time.unscaledTime < _fireUntil) return;
            _fireUntil = -1f;
            if (!CardDrag.Holding) Core.Input.ControllerInteract.m_Performing = false;
            if (fired) BaseAttackReport.Open();
            // The last enemy can fall while the button is held, and the game holds the shot.
            else Tts.Speak(Loc.T(Wave.EnemiesAlive > 0 ? "battle.attack_failed" : "battle.no_targets"), interrupt: true);
        }

        // ---- targets ----

        private sealed class Cluster
        {
            public List<Troop> Members;
            public Vector3 Center;
            public float Score;
        }

        internal static bool IsAlive(Troop t)
            => t != null && t.isActiveAndEnabled
               && (t._data.flags & (TroopJobFlags.IsAlive | TroopJobFlags.Disposed)) == TroopJobFlags.IsAlive;

        private static List<Troop> LiveEnemies()
        {
            var list = new List<Troop>();
            if (Wave.Enemies == null) return list;
            foreach (var t in Wave.Enemies)
                if (IsAlive(t)) list.Add(t);
            return list;
        }

        private static Vector3 Centroid(List<Troop> troops)
        {
            var sum = Vector3.zero;
            foreach (var t in troops) sum += t.transform.position;
            return sum / troops.Count;
        }

        // Greedy: the enemy with the most others inside an attack circle around it founds a cluster of
        // them; repeat with the rest. Then score each by size, weighted towards nearer the base.
        private static List<Cluster> Clusters(PlayerBase pb)
        {
            var clusters = new List<Cluster>();
            var rest = LiveEnemies();
            if (rest.Count == 0) return clusters;
            float radius = Mathf.Max(0.1f, pb._getAttackCircleRadius.Invoke().x);
            float r2 = radius * radius;
            while (rest.Count > 0)
            {
                int best = 0, bestCount = -1;
                for (int i = 0; i < rest.Count; i++)
                {
                    int count = 0;
                    var p = rest[i].transform.position;
                    foreach (var o in rest)
                        if ((o.transform.position - p).sqrMagnitude <= r2) count++;
                    if (count > bestCount) { best = i; bestCount = count; }
                }
                var founder = rest[best].transform.position;
                var members = new List<Troop>();
                foreach (var o in rest)
                    if ((o.transform.position - founder).sqrMagnitude <= r2) members.Add(o);
                foreach (var m in members) rest.Remove(m);
                clusters.Add(new Cluster { Members = members, Center = Centroid(members) });
            }
            var basePos = pb.transform.position;
            float far = 0f;
            foreach (var c in clusters) far = Mathf.Max(far, (c.Center - basePos).magnitude);
            foreach (var c in clusters)
            {
                float nearness = far > 0f ? 1f - (c.Center - basePos).magnitude / far : 1f;
                c.Score = c.Members.Count * (1f + NearWeight * nearness);
            }
            clusters.Sort((a, c) => c.Score.CompareTo(a.Score));
            return clusters;
        }

        private static bool TargetCenter(out Vector3 center)
        {
            center = Vector3.zero;
            if (_target == null) return false;
            _target.RemoveAll(t => !IsAlive(t));
            if (_target.Count == 0) { _target = null; return false; }
            center = Centroid(_target);
            return true;
        }

        /// <summary>Step to the next (+1) or previous (-1) cluster, from the best.</summary>
        public static void StepTarget(int step)
        {
            var pb = Wave.PlayerBase;
            if (Bar() == null || pb == null) return;
            var clusters = Clusters(pb);
            if (clusters.Count == 0)
            {
                _target = null;
                Tts.Speak(Loc.T("battle.no_targets"), interrupt: true);
                return;
            }
            _targetIndex = _targetIndex < 0 ? (step > 0 ? 0 : clusters.Count - 1)
                : ((_targetIndex + step) % clusters.Count + clusters.Count) % clusters.Count;
            var c = clusters[_targetIndex];
            _target = c.Members;
            AimAt(pb, c.Center);
            Tts.Speak(Describe(c.Members) + ", " + Loc.T("nav.position", new { index = _targetIndex + 1, count = clusters.Count }), interrupt: true);
        }

        // A unit's name: its card's, else the card whose prefab it comes from (an enemy Boar has no card
        // of its own but is the Boar card's unit), else its entity's name.
        private static Dictionary<EntitySo, string> _unitNames;

        private static string UnitName(Troop t)
        {
            if (t.CardScriptable != null && !string.IsNullOrEmpty(t.CardScriptable.ItemName)) return t.CardScriptable.ItemName;
            var entity = t.Scriptable;
            if (entity == null) return Loc.T("battle.unit");
            if (_unitNames == null)
            {
                _unitNames = new Dictionary<EntitySo, string>();
                foreach (var ge in Game.Entities.entities)
                {
                    var card = ge?.Entity;
                    if (card == null || card.ObjectPrefab == null) continue;
                    foreach (var e in card.ObjectPrefab.GetComponentsInChildren<Entity>(true))
                        if (e.Scriptable != null && !_unitNames.ContainsKey(e.Scriptable)) _unitNames[e.Scriptable] = card.ItemName;
                }
            }
            string name;
            if (_unitNames.TryGetValue(entity, out name) && !string.IsNullOrEmpty(name)) return name;
            return entity.name.Replace("_Enemy", "").Replace("_", " ");
        }

        // "3 Wolves, 2 Sporelings": the units in it by card, most first.
        internal static string Describe(List<Troop> members)
        {
            var counts = new Dictionary<string, long>();
            foreach (var t in members)
            {
                var name = UnitName(t);
                long n;
                counts.TryGetValue(name, out n);
                counts[name] = n + 1;
            }
            return Counts(counts);
        }

        // "3 Wolves, 2 Sporelings", most first (ties in the order first seen).
        private static string Counts(Dictionary<string, long> counts)
        {
            var order = new List<KeyValuePair<string, long>>(counts);
            var index = new Dictionary<string, int>();
            for (int i = 0; i < order.Count; i++) index[order[i].Key] = i;
            order.Sort((a, c) => a.Value != c.Value ? c.Value.CompareTo(a.Value) : index[a.Key].CompareTo(index[c.Key]));
            var parts = new List<string>();
            foreach (var pair in order) parts.Add(Plural.Count(pair.Value, pair.Key));
            return string.Join(", ", parts);
        }

        // The units on a side by name, as the bar counts them: a cluster of allies counts each of its
        // members, and sporelings and units the enemy cannot see are left out.
        private static Dictionary<string, long> Roster(List<Troop> troops, bool allies)
        {
            var roster = new Dictionary<string, long>();
            if (troops == null) return roster;
            foreach (var t in troops)
            {
                if (!IsAlive(t) || t.Is<Sporeling>() || t.Is<PlayerBaseTarget>()) continue;
                if ((t._data.flags & (TroopJobFlags.IgnoredByEnemies | TroopJobFlags.InvisibleForEnemies)) != 0) continue;
                var name = UnitName(t);
                long n;
                roster.TryGetValue(name, out n);
                roster[name] = n + (allies ? 1 + t.clusterSize : 1);
            }
            return roster;
        }

        // ---- announcements ----

        public static void Tick()
        {
            TickFire();
            BaseAttackReport.Tick();
            var bar = Bar();
            BossBars.Tick(bar);
            bool up = bar != null;
            if (up && !_wasUp)
            {
                Tts.Speak(LocalizationManager.GetTermTranslation("UI_BattleStart"));
                _allySpoken = _allySeen = Alive(bar.m_AllySliderFGTxt);
                _enemySpoken = _enemySeen = Alive(bar.m_EnemySliderFGTxt);
                _allyRoster = Roster(Wave.Allies.ToManaged(), true);
                _enemyRoster = Roster(Wave.Enemies.ToManaged(), false);
                _armyPending = true;
                _focusAt = Time.unscaledTime + FocusWait;
                _batchAt = -1f;
                _wasReady = true; // the base starts charged; only a return to ready is news
                _target = null;
                _targetIndex = -1;
            }
            else if (up)
            {
                var ally = Alive(bar.m_AllySliderFGTxt);
                var enemy = Alive(bar.m_EnemySliderFGTxt);
                if (ally != _allySeen || enemy != _enemySeen)
                {
                    _allySeen = ally;
                    _enemySeen = enemy;
                    _batchAt = Time.unscaledTime + BatchQuiet;
                }
                // The attack coming back to ready, once each time.
                var pb = Wave.PlayerBase;
                bool ready = !AutoAttack && CanAttack(pb) && Ready(pb);
                if (ready && !_wasReady) Tts.Speak(Loc.T("battle.attack_ready_now"));
                _wasReady = ready;
                // Who we are fighting, once the enemy has finished arriving: "King of Spells: 3 Wizards,
                // 2 Warlocks". Until then their arrivals are not read as gains.
                if (_armyPending && Wave.Data != null && !Wave.Data.SpawningEnemies && Wave.EnemiesAlive > 0)
                {
                    _armyPending = false;
                    _enemyRoster = Roster(Wave.Enemies.ToManaged(), false);
                    _enemySpoken = _enemySeen = enemy;
                    Tts.Speak(Loc.T("battle.enemy_army", new { king = GameUi.Text(bar.m_EnemySliderKingName), units = Counts(_enemyRoster) }));
                }
                // The battle's stop is landed on after the army is read (both queued, so in order), or
                // after a moment when no army comes.
                if (_focusAt >= 0f && (!_armyPending || Time.unscaledTime >= _focusAt))
                {
                    _focusAt = -1f;
                    NineKingsAccess.UI.Navigation.FocusStop(Stop);
                }
                if (_batchAt >= 0f && Time.unscaledTime >= _batchAt)
                {
                    _batchAt = -1f;
                    SpeakChange(Loc.T("battle.side_you"), ref _allySpoken, ally, ref _allyRoster, Roster(Wave.Allies.ToManaged(), true));
                    if (!_armyPending)
                        SpeakChange(Loc.T("battle.side_enemy"), ref _enemySpoken, enemy, ref _enemyRoster, Roster(Wave.Enemies.ToManaged(), false));
                }
            }
            else if (!up && _wasUp)
            {
                // The battle's stop is gone; land back on the kingdom without reading it out.
                if (Equals(NineKingsAccess.UI.Navigation.FocusedStopKey, Stop)) KingdomScreen.ReturnToGridQuietly();
                Tts.Speak(LocalizationManager.GetTermTranslation("AfterGame_Multiplayer"));
                if (_endTally != null) Tts.Speak(_endTally);
                _target = null;
                _targetIndex = -1;
            }
            // The bar's numbers are gone once it closes, so the last ones seen are kept for the end.
            if (up) _endTally = Tally(bar);
            _wasUp = up;
        }

        // "Enemy lost 2 Wolves, 1 Boar, 12 left" (or gained, when units are added); a battle has one
        // enemy, so the sides are you and the enemy, the kings named only in the opening army read. Named by
        // what the side's units were and are now. Units the bar counts but the field does not hold (an
        // army past the field's cap) have no names, so a change only among them is said as a number.
        private static void SpeakChange(string side, ref string spoken, string now,
            ref Dictionary<string, long> roster, Dictionary<string, long> current)
        {
            var before = roster ?? new Dictionary<string, long>();
            roster = current;
            if (now == spoken) return;
            var lost = new Dictionary<string, long>();
            var gained = new Dictionary<string, long>();
            foreach (var pair in before)
            {
                long n;
                current.TryGetValue(pair.Key, out n);
                if (n < pair.Value) lost[pair.Key] = pair.Value - n;
            }
            foreach (var pair in current)
            {
                long n;
                before.TryGetValue(pair.Key, out n);
                if (pair.Value > n) gained[pair.Key] = pair.Value - n;
            }
            long was, after;
            bool numbers = long.TryParse(spoken.TrimStart('+'), out was) & long.TryParse(now.TrimStart('+'), out after);
            spoken = now;
            if (lost.Count == 0 && gained.Count == 0)
            {
                if (!numbers) { Tts.Speak(side + " " + now); return; }
                var units = Plural.T("count.units", System.Math.Abs(after - was), new { count = System.Math.Abs(after - was) });
                Tts.Speak(Loc.T(after < was ? "battle.lost" : "battle.gained", new { side, units, alive = now }));
            }
            else if (gained.Count == 0)
                Tts.Speak(Loc.T("battle.lost", new { side, units = Counts(lost), alive = now }));
            else if (lost.Count == 0)
                Tts.Speak(Loc.T("battle.gained", new { side, units = Counts(gained), alive = now }));
            else
                Tts.Speak(Loc.T("battle.lost_gained", new { side, lost = Counts(lost), gained = Counts(gained), alive = now }));
        }

        public static void Reset()
        {
            if (_fireUntil >= 0f && !CardDrag.Holding) Core.Input.ControllerInteract.m_Performing = false;
            _fireUntil = -1f;
            _wasUp = false;
            _allyRoster = _enemyRoster = null;
            _focusAt = -1f;
            BaseAttackReport.Reset();
            _target = null;
            _targetIndex = -1;
        }
    }
}
