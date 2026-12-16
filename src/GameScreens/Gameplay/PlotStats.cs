using System.Collections.Generic;
using Core.Kingdoms;
using Core.Popups;
using GameplayInterface;
using I2.Loc;
using NineKingsAccess.Screens;
using TMPro;

namespace NineKingsAccess.GameScreens.Gameplay
{
    /// <summary>
    /// What hovering a plot shows. Pointing at a plot with a card on it opens the game's plot popup
    /// (Core.Popups.TerrainPopup) after a moment: the card's name and stars, its stats as the game
    /// words them ("Health: 120"), each with the change a held card would make, its unit count, its
    /// description, and the spells cast on it, each with how many times. A plot a cataclysm will strike
    /// shows an alert, whose words the game's calendar popup gives.
    ///
    /// <see cref="Open"/> reads the popup into the details reader, the spells as links to their
    /// pages. When the popup is not up (it waits for a hover, and the tutorial holds it back until it
    /// teaches hovering) the same lines are made from the numbers the game would fill it with. <see cref="Alert"/> is the alert's
    /// words, for the plot's state.
    /// </summary>
    internal static class PlotStats
    {
        /// <summary>The plot's popup, when the one on screen is this plot's.</summary>
        public static TerrainPopup Popup(KingdomArea area)
        {
            var popup = TerrainPopup.Instance;
            return popup != null && area != null && area._lvlPopup == popup && popup.isActiveAndEnabled ? popup : null;
        }

        /// <summary>The plot's page in the details reader.</summary>
        public static void Open(KingdomArea area)
        {
            if (area == null || area.Placed == null) return;
            var popup = Popup(area);
            if (popup != null)
            {
                DetailsScreen.Open(GameUi.Text(popup.m_CardName), string.Join("\n", Lines(popup)), Spells(area));
                return;
            }
            // Ask for the popup as hovering does (the tutorial's hover step waits for it), and read the
            // same numbers now rather than wait for it.
            area.ShowPopup(0f);
            var lines = DataLines(area);
            if (lines == null) CardReader.OpenCard(area.Placed);
            else DetailsScreen.Open(area.Placed.ItemName, string.Join("\n", lines), Spells(area));
        }

        /// <summary>The plot's unit count, as its popup would show it; -1 when the popup would not.</summary>
        public static long Units(KingdomArea area)
        {
            TerrainPopup.CreationArgs args;
            PopupVisibility shown;
            if (area == null || area.Placed == null || !PopupData(area, out args, out shown)) return -1;
            return shown.ShowEntityCount ? args.entityCount : -1;
        }

        /// <summary>The popup's lines made from the numbers the game would fill it with
        /// (KingdomArea.TryGetPopupData), worded as TerrainPopup words them: for when the popup is not
        /// up, as during the tutorial before it teaches hovering. Null when the game has no numbers.</summary>
        public static List<string> DataLines(KingdomArea area)
        {
            TerrainPopup.CreationArgs a;
            PopupVisibility shown;
            if (area == null || area.Placed == null || !PopupData(area, out a, out shown)) return null;
            var lines = new List<string>();
            if (a.level > 0)
                lines.Add(LocalizationManager.GetTermTranslation("KingSelection_KingLevel").Replace("{VAR1}", a.level.ToString()));
            if (shown.ShowEntityCount) lines.Add(Loc.T("card.units", new { value = a.entityCount }));
            if (shown.ShowHealth) lines.Add(Term("TerrainPopup_Health", Number(a.health)));
            if (shown.ShowAttack)
                lines.Add(Term("TerrainPopup_Strength", double.IsInfinity(a.attackStrength) || a.attackStrength >= float.MaxValue
                    ? LocalizationManager.GetTermTranslation("PopUp_Infinity") : Number(a.attackStrength)));
            if (shown.ShowAttackSpeed) lines.Add(Term("TerrainPopup_AtkSpeed", Speed(a.attackSpeed)));
            if (shown.ShowSecondaryAttackSpeed) lines.Add(Term("TerrainPopup_Summon", Speed(a.secondaryAttackSpeed)));
            long crit = (long)System.Math.Min(100.0, System.Math.Max(0.0, System.Math.Round(a.critChance01 * 100.0, 0)));
            if (shown.ShowCritChance && crit != 0)
                lines.Add(Term("TerrainPopup_CritChance", crit.ToString(Core.Global.FORMAT_INTEGER_PERCENT)));
            if (shown.ShowMoveSpeed && System.Math.Round(a.moveSpeed, 1) != 0.0)
                lines.Add(Term("TerrainPopup_MoveSpeed", Number(a.moveSpeed)));
            if (shown.ShowProjectiles) lines.Add(Term("TerrainPopup_Projectiles", a.projectiles.ToString()));
            if (shown.ShowEffectStacks) lines.Add(Term("TerrainPopup_EffectStacks", a.effectStacks.ToString()));
            if (shown.ShowStun) lines.Add(Term("TerrainPopup_Stun", a.stunDuration.ToString(Core.Global.FORMAT_ONE_DECIMAL_SECONDS)));
            if (shown.ShowCardDescription && !string.IsNullOrWhiteSpace(a.cardDescription))
                lines.Add(TextUtil.StripRichText(a.cardDescription));
            if (!string.IsNullOrWhiteSpace(a.cataclysmDescription)) lines.Add(TextUtil.StripRichText(a.cataclysmDescription));
            return lines;
        }

        private static string Term(string term, string value) => LocalizationManager.GetTermTranslation(term).Replace("{VAR1}", value);

        private static string Number(double value)
            => value.ToString(Core.Global.GetScientificNotationWithDecimals(value, twoDecimalPlaces: false));

        // As TerrainPopup.SetAttackSpeedText: capped speeds show the cap and "(MAX)".
        private static string Speed(double value)
        {
            float cap = Core.Wave.Options.TooltipHitsPerSecondCap;
            if (TerrainPopup.GetDisplayedAttackSpeed(value) >= cap) return cap.ToString("0.000") + " (MAX)";
            return value.ToString(Core.Global.GetScientificNotationWithDecimals(value, twoDecimalPlaces: true));
        }

        /// <summary>The popup's lines, in the order it shows them.</summary>
        public static List<string> Lines(TerrainPopup popup)
        {
            var lines = new List<string>();
            if (popup.Level > 0)
                lines.Add(LocalizationManager.GetTermTranslation("KingSelection_KingLevel").Replace("{VAR1}", popup.Level.ToString()));
            if (Shown(popup.m_EntityCount))
                lines.Add(Loc.T("card.units", new { value = GameUi.Text(popup.m_EntityCount) }));
            Stat(lines, popup.m_Health, popup.m_NextHealthText);
            Stat(lines, popup.m_Attack, popup.m_NextAttackText);
            Stat(lines, popup.m_AttackSpeed, popup.m_NextAttackSpeedText);
            Stat(lines, popup.m_SecondaryAttackSpeed, popup.m_NextSecondaryAttackSpeedText);
            Stat(lines, popup.m_CriticalChance, popup.m_NextCriticalChanceText);
            Stat(lines, popup.m_MoveSpeed, popup.m_NextMoveSpeedText);
            Stat(lines, popup.m_Projectiles, popup.m_NextProjectilesText);
            Stat(lines, popup.m_EffectStacks, popup.m_NextEffectStacksText);
            Stat(lines, popup.m_Stun, popup.m_NextStunText);
            if (Shown(popup.m_CardDescription)) lines.Add(GameUi.Text(popup.m_CardDescription));
            if (Shown(popup.m_CataclysmDescription)) lines.Add(GameUi.Text(popup.m_CataclysmDescription));
            return lines;
        }

        private static bool Shown(TMP_Text text) => text != null && text.gameObject.activeSelf && !string.IsNullOrWhiteSpace(text.text);

        // "Health: 120", and the held card's change beside it as the popup shows it ("Health: 120, 180").
        private static void Stat(List<string> lines, TMP_Text stat, TMP_Text next)
        {
            if (!Shown(stat)) return;
            var line = GameUi.Text(stat);
            if (Shown(next)) line += ", " + GameUi.Text(next);
            lines.Add(line);
        }

        // The spells cast on the plot, as the popup's icons show them: the card and how many times.
        private static List<DetailsScreen.Link> Spells(KingdomArea area)
        {
            var links = new List<DetailsScreen.Link>();
            var effects = area.CardEffects;
            if (effects == null) return links;
            foreach (var pair in effects.GetValues())
            {
                var card = pair.Key;
                if (card == null || !card.ShowTerrainPopup) continue;
                var label = pair.Value != 1 ? card.ItemName + ", " + pair.Value : card.ItemName;
                links.Add(new DetailsScreen.Link { Label = label, Open = () => CardReader.OpenCard(card) });
            }
            return links;
        }

        /// <summary>The cataclysm alert on a plot, in the calendar popup's words ("Earthquake: this
        /// plot…"); null when the plot has none.</summary>
        public static string Alert(KingdomArea area)
        {
            if (area == null || area.m_AlertIcon == null || !area.m_AlertIcon.activeInHierarchy) return null;
            var view = GameplayUI.PlacingView;
            string title, description;
            if (view == null || !view.TryGetEffectiveCataclysmText(true, out title, out description)) return null;
            return TextUtil.StripRichText(title + ": " + description);
        }

        /// <summary>KingdomArea.TryGetPopupData. Under IL2CPP the generated wrapper is unusable: it
        /// passes the game an 8-byte slot for the CreationArgs struct, the game writes the whole struct
        /// into it, and the overrun smashes the stack and kills the process. So the call is made here
        /// with a boxed CreationArgs as the storage.</summary>
        private static bool PopupData(KingdomArea area, out TerrainPopup.CreationArgs args, out PopupVisibility shown)
        {
#if IL2CPP
            unsafe
            {
                args = new TerrainPopup.CreationArgs();
                var visibility = default(PopupVisibility);
                bool special = false;
                System.IntPtr* argv = stackalloc System.IntPtr[3];
                argv[0] = Il2CppInterop.Runtime.IL2CPP.il2cpp_object_unbox(args.Pointer);
                argv[1] = (System.IntPtr)(&visibility);
                argv[2] = (System.IntPtr)(&special);
                System.IntPtr exception = System.IntPtr.Zero;
                System.IntPtr result = Il2CppInterop.Runtime.IL2CPP.il2cpp_runtime_invoke(
                    TryGetPopupDataMethod(),
                    area.Pointer, (void**)argv, ref exception);
                Il2CppInterop.Runtime.Il2CppException.RaiseExceptionIfNecessary(exception);
                shown = visibility;
                return *(bool*)Il2CppInterop.Runtime.IL2CPP.il2cpp_object_unbox(result);
            }
#else
            return area.TryGetPopupData(out args, out shown, out _);
#endif
        }

#if IL2CPP
        private static System.IntPtr _tryGetPopupData;

        // The game's MethodInfo, which the generated wrapper keeps in a private static field.
        private static System.IntPtr TryGetPopupDataMethod()
        {
            if (_tryGetPopupData == System.IntPtr.Zero)
                _tryGetPopupData = (System.IntPtr)typeof(KingdomArea)
                    .GetField("NativeMethodInfoPtr_TryGetPopupData_Public_Boolean_byref_CreationArgs_byref_PopupVisibility_byref_Boolean_0",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                    .GetValue(null);
            return _tryGetPopupData;
        }
#endif
    }
}
