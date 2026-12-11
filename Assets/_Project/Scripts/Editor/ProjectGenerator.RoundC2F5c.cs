using System.Collections.Generic;
using Game.Hero;
using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Round C2-F5c in data, for a project the full generator is never run on: Spencer's Dash, continent 2's ability perk.
    /// The perk, the Dash ability it opens, the Dash named on the hero, the perk listed on the hero, the opening of its
    /// debut level (C2_15) and the texts keyed. Writes only those and is safe to run again. No level grants the perk yet:
    /// it becomes the reward of C2_14 with batch C2-L3 (<see cref="LevelSpecs.AshenDashPerkId"/>).
    /// </summary>
    public static partial class ProjectGenerator
    {
        public const string DashAbilityId = "Ability_Dash";

        // An ordinary flight crosses a 30 m stretch in 0.4 s of take-off plus 2.3 s in the air, long enough to lose a
        // gate's fight; the dash does it in 0.8 s, quick enough to answer a gate that calls for him and still be seen as
        // a flight (the landing clip has time to play). Every 12 s: one rescue per wave burst and the way back after it,
        // not a hero who is everywhere at once. He is out of every creature's reach in any flight, so the dash needs no
        // invulnerability of its own: it shortens the time he is out of the fight instead.
        public const float DashSpeedMultiplier = 3f;
        public const float DashCooldown = 12f;
        private static readonly Color DashTint = new Color(0.45f, 0.85f, 1f);

        private const string DashName = "Dash";
        private const string DashPerkText = "Spencer's jetpack gets a boost. When it is charged, his next flight to another gate is a dash: much faster and without the take-off.";
        private const string DashAbilityText = "The next jet flight to another gate is much faster and leaves at once. Recharges after every dash.";
        private const string DashTip = "When Spencer's Dash is charged, his next flight to another gate is a dash: much faster and without the take-off. The order that moves him shows when it is ready.";

        /// <summary>Writes the perk and the Dash, names the Dash on the hero, lists the perk, writes the debut's opening and keys the texts.</summary>
        public static string ApplyRoundC2F5c()
        {
            var hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(HeroPath);
            if (hero == null)
            {
                return $"{HeroPath} is missing: nothing written";
            }

            var perks = new Dictionary<string, HeroPerkDefinition>();
            AddDash(perks);
            HeroAbilityDefinition dash = WriteDash(perks[LevelSpecs.AshenDashPerkId], hero);
            bool listed = ListPerkOnHero(hero, perks[LevelSpecs.AshenDashPerkId]);
            CreateAshenDashDebut(Speaker("Ora"), Speaker("Voss"), Speaker("Mercer"));
            AssetDatabase.SaveAssets();
            List<string> missing = LocalisationTables.KeyKnownTexts(out int keyed);
            AssetDatabase.SaveAssets();
            string numbers = System.FormattableString.Invariant(
                $"{dash.name}: x{dash.SpeedMultiplier:0.##} flight speed, no take-off, every {dash.Cooldown:0} s, problem '{dash.Problem()}'; 30 m: {hero.SwitchSeconds(30f):0.##} s -> {hero.DashSeconds(30f):0.##} s");
            string texts = missing.Count > 0 ? ":\n" + string.Join("\n", missing) : string.Empty;
            return $"{numbers}; named on the hero: {(hero.Dash == dash ? "yes" : "NO")}; {(listed ? "listed on the hero now" : "already on the hero")} ({hero.Perks.Length} perks); opening {LevelSpecs.AshenDashDebutDialogue}; {keyed} text field(s) keyed, {missing.Count} the table lacks{texts}";
        }

        // The perk asset, for the full generator's hero perks step and for this round's step.
        private static void AddDash(IDictionary<string, HeroPerkDefinition> perks)
        {
            var perk = LoadOrCreate<HeroPerkDefinition>($"{PerkFolder}/{LevelSpecs.AshenDashPerkId}.asset");
            var so = new SerializedObject(perk);
            so.FindProperty("_displayName").stringValue = LocalisationTables.KeyOrText(perk, "_displayName", DashName);
            so.FindProperty("_slot").enumValueIndex = (int)HeroPerkSlot.Ability;
            so.FindProperty("_description").stringValue = LocalisationTables.KeyOrText(perk, "_description", DashPerkText);
            if (so.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(perk);
            }

            perks[LevelSpecs.AshenDashPerkId] = perk;
        }

        // The Dash the perk opens, named on the hero: it takes no button slot, the order to fly to a post uses it.
        private static HeroAbilityDefinition WriteDash(HeroPerkDefinition perk, HeroDefinition hero)
        {
            EnsureFolder(AbilityFolder);
            var dash = LoadOrCreate<HeroAbilityDefinition>($"{AbilityFolder}/{DashAbilityId}.asset");
            var so = new SerializedObject(dash);
            so.FindProperty("_displayName").stringValue = LocalisationTables.KeyOrText(dash, "_displayName", DashName);
            so.FindProperty("_kind").enumValueIndex = (int)HeroAbilityKind.Dash;
            so.FindProperty("_cooldown").floatValue = DashCooldown;
            so.FindProperty("_moneyCost").intValue = 0;
            so.FindProperty("_damage").floatValue = 0f;
            so.FindProperty("_radius").floatValue = 0f;
            so.FindProperty("_fraction").floatValue = 0f;
            so.FindProperty("_speedMultiplier").floatValue = DashSpeedMultiplier;
            so.FindProperty("_requiresPerk").objectReferenceValue = perk;
            so.FindProperty("_tint").colorValue = DashTint;
            so.FindProperty("_description").stringValue = LocalisationTables.KeyOrText(dash, "_description", DashAbilityText);
            if (so.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(dash);
            }

            var named = new SerializedObject(hero);
            named.FindProperty("_dash").objectReferenceValue = dash;
            if (named.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(hero);
            }

            return dash;
        }

        /// <summary>
        /// The Dash's debut on level 15 (<see cref="LevelSpecs.AshenDashDebutDialogue"/>), written ahead of its level as the
        /// beacon's was. Every line is a proposal; the second road of the level (a route window) is why the dash matters there.
        /// </summary>
        private static void CreateAshenDashDebut(SpeakerDefinition ora, SpeakerDefinition voss, SpeakerDefinition mercer)
        {
            CreateDialogue(LevelSpecs.AshenDashDebutDialogue,
                Say(voss, "I rebuilt your jetpack's burner, Spencer. Once it has charged, your next jump to a gate is a dash. No warm-up, gone in a blink."),
                Say(ora, "Dash charge shown on the move order. It recharges from the moment you leave."),
                Say(mercer, "A second road on these steps and only one of me. Now I can cover both."));
            WriteLoadingTip(LevelSpecs.AshenDashDebutDialogue, DashTip);
        }
    }
}
