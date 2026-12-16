namespace NineKingsAccess.Looks
{
    /// <summary>The look keys of the game's things, as <see cref="LookBook"/> files them.</summary>
    public static class Looks
    {
        /// <summary>A card's picture. A card in play is a copy of its asset, "Soldier(Clone)".</summary>
        public static string Card(Core.Itens.CardSo card)
            => card != null ? "cards/" + card.name.Replace("(Clone)", "").Trim() : null;

        /// <summary>A decree's icon. A decree in play is a copy of its asset.</summary>
        public static string Decree(Policies.Policy policy)
            => policy != null ? "decrees/" + policy.name.Replace("(Clone)", "").Trim() : null;

        /// <summary>A perk's icon.</summary>
        public static string Perk(PerkSystem.Perk perk)
            => perk != null ? "perks/" + ((UnityEngine.Object)perk).name.Replace("(Clone)", "").Trim() : null;

        /// <summary>A blessing's icon, found by the picture the prophet shows (the view keeps no
        /// blessing, only its name, words and picture).</summary>
        public static string Blessing(UnityEngine.Sprite icon)
        {
            if (icon == null) return null;
            foreach (var blessing in UnityEngine.Resources.FindObjectsOfTypeAll<Cataclysms.Cataclysm>())
                if (blessing.Sprite == icon) return "blessings/" + ((UnityEngine.Object)blessing).name.Replace("(Clone)", "").Trim();
            return null;
        }

        /// <summary>A quest's picture, as its page shows it.</summary>
        public static string Quest(Challenges.ChallengeSO quest)
            => quest != null ? "quests/" + quest.name.Replace("(Clone)", "").Trim() : null;

        /// <summary>One of a king's pictures, by the king's asset name ("Nature"; KingSo hides the
        /// asset name behind its translated one): "card", "face", "backdrop" (the king select screen
        /// behind it), "rebellion".</summary>
        public static string King(Core.Entities.KingSo king, string picture)
            => king != null ? "kings/" + ((UnityEngine.Object)king).name + " " + picture : null;

        /// <summary>What a card put on a plot stands there as, at its shown level: a building
        /// ("buildings/Farm 2", its back and front pieces as BuildSo.UpdateSprites sets them, the last
        /// one past its top level), a unit ("units/Soldier 2", as TroopSo.GetSprite picks, down to
        /// the highest level that has its own picture); anything else, its card.</summary>
        public static string Placed(Core.Itens.CardSo card)
        {
            if (card == null) return null;
            var name = "/" + card.name.Replace("(Clone)", "").Trim() + " ";
            int level = card.TooltipLevel;
            if (card.As<Core.Itens.BuildSo>() is Core.Itens.BuildSo build)
            {
                int top = System.Math.Max(System.Math.Max(build.BuildSprites?.Length ?? 0, build.FrontBuildSprites?.Length ?? 0), 1);
                return "buildings" + name + System.Math.Min(System.Math.Max(level, 1), top);
            }
            if (card.Is<Core.Itens.TroopSo>())
            {
                for (int lv = System.Math.Min(System.Math.Max(level, 1), 4); lv >= 1; lv--)
                    if (LookBook.Get("units" + name + lv) != null) return "units" + name + lv;
            }
            return Card(card);
        }

        /// <summary>The main menu's backdrop: the small kingdom MenuMapSpawner puts up for the king last
        /// played ("menus/MenuMap_KingOfBlood").</summary>
        public static string MenuMap()
        {
            var spawner = UnityEngine.Object.FindFirstObjectByType<MenuMaps.MenuMapSpawner>();
            if (spawner == null || spawner.transform.childCount == 0) return null;
            return "menus/" + spawner.transform.GetChild(0).name.Replace("(Clone)", "").Trim();
        }

        /// <summary>A multiplayer king's face, from the pictures of its parts as the game put them up
        /// (head, eyes, mouth, background): each part is a KingSkinItemSO, "skins/KingOfBlood_Head_Afro".</summary>
        public static string Face(params UnityEngine.Sprite[] parts)
        {
            if (_skinParts == null)
            {
                _skinParts = new System.Collections.Generic.Dictionary<UnityEngine.Sprite, string>();
                foreach (var item in UnityEngine.Resources.FindObjectsOfTypeAll<MultiplayerSystems.KingSkinItemSO>())
                    if (item.Sprite != null && !_skinParts.ContainsKey(item.Sprite)) _skinParts[item.Sprite] = "skins/" + item.name;
            }
            var keys = new System.Collections.Generic.List<string>();
            foreach (var sprite in parts)
                if (sprite != null && _skinParts.TryGetValue(sprite, out var key)) keys.Add(key);
            return keys.Count > 0 ? string.Join("|", keys) : null;
        }

        private static System.Collections.Generic.Dictionary<UnityEngine.Sprite, string> _skinParts;

        /// <summary>The ground a king's kingdom stands on, by its map's asset name: kings can share a
        /// map (Chaos and the Jacks use the King of Nothing's).</summary>
        public static string Kingdom(Core.Entities.KingSo king)
            => king != null && king.MapPrefab != null ? "kingdoms/" + king.MapPrefab.name : null;
    }
}
