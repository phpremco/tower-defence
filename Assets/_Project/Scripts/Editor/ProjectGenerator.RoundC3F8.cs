using System.Collections.Generic;
using System.Text;
using Game.Hero;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Round C3-F8 in data, for a project the full generator is never run on: Spencer's Overclock, Northern Crown's ability
    /// perk. The perk, the ability it opens in his third button slot, and their texts. No level grants it yet: that is
    /// Northern Crown's 15. Safe to run again.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>Overclock's perk id: the one the reward of Northern Crown's level 15 names.</summary>
        public const string OverclockId = "Perk_Overclock";
        public const string OverclockAbilityId = "Ability_Overclock";

        /// <summary>The hero's button it sits on, counted from zero: after the Shockwave and the repair.</summary>
        public const int OverclockSlot = Game.Levels.HeroController.HeldPostSlot;

        // First values: Field Repair's reach, so both ask for guns round his post, and up for 8 of every 45 seconds. That is
        // a tenth more from the guns it reaches over a whole fight, and half as much again in the moment that needs it.
        public const float OverclockRateBonus = 0.5f;
        public const float OverclockSeconds = 8f;
        public const float OverclockCooldown = 45f;
        public const float OverclockRadius = 3.5f;
        private static readonly Color OverclockTint = new Color(0.62f, 0.86f, 1f);

        private const string OverclockName = "Overclock";
        private const string OverclockPerkText = "Spencer overclocks the turrets around him: they fire 50% faster for 8 seconds. It has its own button. On a gamepad, hold the button that sends him to the next post.";
        private const string OverclockAbilityText = "Every turret near Spencer fires 50% faster for 8 seconds.";

        [MenuItem("Tools/Generate/C3-F8 Overclock")]
        public static void ApplyRoundC3F8Menu() => Debug.Log(ApplyRoundC3F8());

        /// <summary>The perk, the ability in the hero's third slot, the perk listed on the hero, and the keys of their texts.</summary>
        public static string ApplyRoundC3F8()
        {
            var hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(HeroPath);
            if (hero == null)
            {
                return $"{HeroPath} is missing: nothing written";
            }

            var perks = new Dictionary<string, HeroPerkDefinition>();
            AddOverclock(perks);
            HeroAbilityDefinition ability = WriteOverclock(perks[OverclockId], hero);
            bool listed = ListPerkOnHero(hero, perks[OverclockId]);
            AssetDatabase.SaveAssets();
            var report = new StringBuilder();
            report.Append(System.FormattableString.Invariant(
                $"{ability.name}: rate +{ability.RateBonus:0.##} for {ability.Seconds:0} s within {ability.Radius:0.#}, every {ability.Cooldown:0} s, problem '{ability.Problem()}'\n"));
            report.Append($"slot {OverclockSlot} of {hero.Abilities.Length}: {(hero.Abilities[OverclockSlot] == ability ? "yes" : "NO")}; {(listed ? "listed on the hero now" : "already on the hero")} ({hero.Perks.Length} perks)\n");
            foreach (string missing in LocalisationTables.KeyKnownTexts(out int _))
            {
                report.Append("NO TABLE LINE ").Append(missing).Append('\n');
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        // The perk asset, for the full generator's hero perks step and for this round's step.
        private static void AddOverclock(IDictionary<string, HeroPerkDefinition> perks)
        {
            var perk = LoadOrCreate<HeroPerkDefinition>($"{PerkFolder}/{OverclockId}.asset");
            var so = new SerializedObject(perk);
            so.FindProperty("_displayName").stringValue = LocalisationTables.KeyOrText(perk, "_displayName", OverclockName);
            so.FindProperty("_slot").enumValueIndex = (int)HeroPerkSlot.Ability;
            so.FindProperty("_description").stringValue = LocalisationTables.KeyOrText(perk, "_description", OverclockPerkText);
            if (so.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(perk);
            }

            perks[OverclockId] = perk;
        }

        // The ability in its slot on the hero; the slot stays empty in play until the perk is owned (RequiresPerk).
        private static HeroAbilityDefinition WriteOverclock(HeroPerkDefinition perk, HeroDefinition hero)
        {
            HeroAbilityDefinition ability = CreateAbility(OverclockAbilityId, OverclockName, HeroAbilityKind.Overclock, OverclockCooldown, 0, 0f, OverclockRadius, 0f, OverclockTint, OverclockAbilityText);
            var so = new SerializedObject(ability);
            so.FindProperty("_displayName").stringValue = LocalisationTables.KeyOrText(ability, "_displayName", OverclockName);
            so.FindProperty("_description").stringValue = LocalisationTables.KeyOrText(ability, "_description", OverclockAbilityText);
            so.FindProperty("_rateBonus").floatValue = OverclockRateBonus;
            so.FindProperty("_seconds").floatValue = OverclockSeconds;
            so.FindProperty("_requiresPerk").objectReferenceValue = perk;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ability);

            var props = new SerializedObject(hero);
            SerializedProperty slots = props.FindProperty("_abilities");
            slots.arraySize = Mathf.Max(slots.arraySize, OverclockSlot + 1);
            slots.GetArrayElementAtIndex(OverclockSlot).objectReferenceValue = ability;
            if (props.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(hero);
            }

            return ability;
        }
    }
}
