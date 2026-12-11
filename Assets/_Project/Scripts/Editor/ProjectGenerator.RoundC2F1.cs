using System.Collections.Generic;
using Game.Hero;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Round C2-F1 in data, for a project the full generator is never run on. One step that writes only what this round
    /// adds and is safe to run again: Ashen Reach's dialogues of levels 1 to 5 (bound to their levels when those are
    /// imported) and Spencer's Crysium Rounds, the continent's pistol perk, listed on the hero so a level can grant it.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>Crysium Rounds' asset name: the id the reward of Ashen Reach's level 4 names (plan C2: reward 4, debut 5).</summary>
        public const string CrysiumRoundsId = "Perk_CrysiumRounds";

        /// <summary>
        /// STORY.md, continent 2's pistol upgrade: "bullets pass through 2 creatures". One shot hits the creature it was aimed
        /// at and the one behind it on the line of fire, both at full damage (a first value for the ledger and the bots).
        /// </summary>
        public const int CrysiumRoundsTargets = 2;
        public const float CrysiumRoundsExtraShare = 1f;

        /// <summary>Half a cell beside the line of fire: a file on the road lines up, a creature on the next lane does not.</summary>
        public const float CrysiumRoundsHalfWidth = 0.5f;

        private const string CrysiumRoundsName = "Crysium Rounds";
        private const string CrysiumRoundsText = "Spencer's pistol shot passes through the creature it hits and strikes the one behind it.";

        /// <summary>Writes this round's dialogues and perk, lists the perk on the hero and keys their texts; nothing else is touched.</summary>
        public static string ApplyRoundC2F1Data()
        {
            var hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(HeroPath);
            if (hero == null)
            {
                return $"{HeroPath} is missing: nothing written";
            }

            CreateAshenDialogues01To05(Speaker("Ora"), Speaker("Voss"), Speaker("Mercer"));
            var perks = new Dictionary<string, HeroPerkDefinition>();
            AddCrysiumRounds(perks);
            bool listed = ListPerkOnHero(hero, perks[CrysiumRoundsId]);
            AssetDatabase.SaveAssets();
            List<string> missing = LocalisationTables.KeyKnownTexts(out int keyed);
            AssetDatabase.SaveAssets();
            HeroPerkDefinition perk = perks[CrysiumRoundsId];
            string numbers = System.FormattableString.Invariant(
                $"{perk.name}: {perk.RangedTargets} creatures a shot, the others at {perk.RangedExtraShare:0.##}, line half width {perk.PierceHalfWidth:0.##}");
            string texts = missing.Count > 0 ? ":\n" + string.Join("\n", missing) : string.Empty;
            return $"{numbers}; {(listed ? "listed on the hero now" : "already on the hero")} ({hero.Perks.Length} perks); {keyed} text field(s) keyed, {missing.Count} the table lacks{texts}";
        }

        // The perk asset with its numbers, for the full generator's hero perks step and for this round's step.
        private static void AddCrysiumRounds(IDictionary<string, HeroPerkDefinition> perks)
        {
            var perk = LoadOrCreate<HeroPerkDefinition>($"{PerkFolder}/{CrysiumRoundsId}.asset");
            var so = new SerializedObject(perk);
            so.FindProperty("_displayName").stringValue = LocalisationTables.KeyOrText(perk, "_displayName", CrysiumRoundsName);
            so.FindProperty("_slot").enumValueIndex = (int)HeroPerkSlot.Pistol;
            so.FindProperty("_description").stringValue = LocalisationTables.KeyOrText(perk, "_description", CrysiumRoundsText);
            so.FindProperty("_rangedTargets").intValue = CrysiumRoundsTargets;
            so.FindProperty("_rangedExtraShare").floatValue = CrysiumRoundsExtraShare;
            so.FindProperty("_pierceHalfWidth").floatValue = CrysiumRoundsHalfWidth;
            if (so.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(perk);
            }

            perks[CrysiumRoundsId] = perk;
        }

        // Appends the perk to the hero's list when it is not on it yet; true when it was appended.
        private static bool ListPerkOnHero(HeroDefinition hero, HeroPerkDefinition perk)
        {
            if (System.Array.IndexOf(hero.Perks, perk) >= 0)
            {
                return false;
            }

            var so = new SerializedObject(hero);
            SerializedProperty list = so.FindProperty("_perks");
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = perk;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(hero);
            return true;
        }
    }
}
