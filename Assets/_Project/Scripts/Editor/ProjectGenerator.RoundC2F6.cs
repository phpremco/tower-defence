using System.Collections.Generic;
using Game.Core;
using Game.Hero;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Round C2-F5b in data, for a project the full generator is never run on: Spencer's Charged Slash, continent 2's blade
    /// perk. The perk, the ability it opens, the ability held on the Shockwave's button, the perk listed on the hero and
    /// the texts keyed. Writes only those and is safe to run again.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>Charged Slash's perk id: the one the reward of Ashen Reach's level 9 names (plan C2: reward 9, debut 10).</summary>
        public const string ChargedSlashPerkId = "Perk_ChargedSlash";
        public const string ChargedSlashAbilityId = "Ability_ChargedSlash";

        // The full blow: about eight sword cuts in one, on everything on the ground in a wide arc before him and a little
        // further than the Shockwave's ring reaches on his side. A blow let go at once still lands a third of it, so a
        // panicked release is never wasted. The cooldown is shorter than the Shockwave's: the blow covers half the ground.
        public const float ChargedSlashDamage = 150f;
        public const float ChargedSlashRadius = 2.6f;
        public const float ChargedSlashArc = 160f;
        public const float ChargedSlashCooldown = 15f;
        public const float ChargedSlashHoldSeconds = 0.3f;
        public const float ChargedSlashChargeSeconds = 1.2f;
        public const float ChargedSlashMinShare = 0.35f;
        private static readonly Color ChargedSlashTint = new Color(0.3f, 0.95f, 1f);

        private const string ChargedSlashName = "Charged Slash";
        private const string ChargedSlashPerkText = "Hold the Shockwave button to charge Spencer's laser blade, and let go for a heavy sweep before him. A quick press still fires the Shockwave.";
        private const string ChargedSlashAbilityText = "A heavy sweep of the charged laser blade that cuts everything on the ground in front of Spencer. The longer the charge, the harder the blow.";

        /// <summary>Writes the perk and its ability, holds the ability on the Shockwave's button, lists the perk on the hero and keys the texts.</summary>
        public static string ApplyRoundC2F6Data()
        {
            var hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(HeroPath);
            var shockwave = AssetDatabase.LoadAssetAtPath<HeroAbilityDefinition>($"{AbilityFolder}/Ability_Shockwave.asset");
            if (hero == null || shockwave == null)
            {
                return $"{HeroPath} or Ability_Shockwave is missing: nothing written";
            }

            var perks = new Dictionary<string, HeroPerkDefinition>();
            AddChargedSlash(perks);
            HeroAbilityDefinition ability = WriteChargedSlash(perks[ChargedSlashPerkId], shockwave);
            bool listed = ListPerkOnHero(hero, perks[ChargedSlashPerkId]);
            AssetDatabase.SaveAssets();
            List<string> missing = LocalisationTables.KeyKnownTexts(out int keyed);
            AssetDatabase.SaveAssets();
            string numbers = System.FormattableString.Invariant(
                $"{ability.name}: {ability.Damage:0} damage over {ability.Radius:0.##} m in {ability.ArcDegrees:0} deg, every {ability.Cooldown:0} s, hold {ability.HoldSeconds:0.##} s, charge {ability.ChargeSeconds:0.##} s from {ability.MinChargeShare:0.##}, problem '{ability.Problem()}'");
            string texts = missing.Count > 0 ? ":\n" + string.Join("\n", missing) : string.Empty;
            return $"{numbers}; held on {shockwave.name}: {(shockwave.Held == ability ? "yes" : "NO")}; {(listed ? "listed on the hero now" : "already on the hero")} ({hero.Perks.Length} perks); {keyed} text field(s) keyed, {missing.Count} the table lacks{texts}";
        }

        // The perk asset, for the full generator's hero perks step and for this round's step.
        private static void AddChargedSlash(IDictionary<string, HeroPerkDefinition> perks)
        {
            var perk = LoadOrCreate<HeroPerkDefinition>($"{PerkFolder}/{ChargedSlashPerkId}.asset");
            var so = new SerializedObject(perk);
            so.FindProperty("_displayName").stringValue = LocalisationTables.KeyOrText(perk, "_displayName", ChargedSlashName);
            so.FindProperty("_slot").enumValueIndex = (int)HeroPerkSlot.Blade;
            so.FindProperty("_description").stringValue = LocalisationTables.KeyOrText(perk, "_description", ChargedSlashPerkText);
            if (so.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(perk);
            }

            perks[ChargedSlashPerkId] = perk;
        }

        // The ability the perk opens, and the Shockwave's button holding it: a tap stays the Shockwave.
        private static HeroAbilityDefinition WriteChargedSlash(HeroPerkDefinition perk, HeroAbilityDefinition shockwave)
        {
            EnsureFolder(AbilityFolder);
            var ability = LoadOrCreate<HeroAbilityDefinition>($"{AbilityFolder}/{ChargedSlashAbilityId}.asset");
            var so = new SerializedObject(ability);
            so.FindProperty("_displayName").stringValue = LocalisationTables.KeyOrText(ability, "_displayName", ChargedSlashName);
            so.FindProperty("_kind").enumValueIndex = (int)HeroAbilityKind.ChargedSlash;
            so.FindProperty("_cooldown").floatValue = ChargedSlashCooldown;
            so.FindProperty("_moneyCost").intValue = 0;
            so.FindProperty("_damage").floatValue = ChargedSlashDamage;
            so.FindProperty("_radius").floatValue = ChargedSlashRadius;
            so.FindProperty("_fraction").floatValue = 0f;
            so.FindProperty("_targets").intValue = (int)TargetLayers.Ground;
            so.FindProperty("_requiresPerk").objectReferenceValue = perk;
            so.FindProperty("_holdSeconds").floatValue = ChargedSlashHoldSeconds;
            so.FindProperty("_chargeSeconds").floatValue = ChargedSlashChargeSeconds;
            so.FindProperty("_minChargeShare").floatValue = ChargedSlashMinShare;
            so.FindProperty("_arcDegrees").floatValue = ChargedSlashArc;
            so.FindProperty("_tint").colorValue = ChargedSlashTint;
            so.FindProperty("_description").stringValue = LocalisationTables.KeyOrText(ability, "_description", ChargedSlashAbilityText);
            StampDamage(so, $"Hero/Abilities/{ChargedSlashAbilityId}");
            if (so.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(ability);
            }

            var button = new SerializedObject(shockwave);
            button.FindProperty("_held").objectReferenceValue = ability;
            if (button.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(shockwave);
            }

            return ability;
        }
    }
}
