using Game.Core;
using Game.Enemies;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Round C2-F9 in data, for a project the full generator is never run on: the Cinder Matriarch brought to the
    /// Gravemaw's standard. One step that writes only what this round changed and is safe to run again: her fire body
    /// (the Lava Ball at half, the Cryo's slow deeper), gates that take her in full (the default, written back), a kinder raid share on Easy and Medium,
    /// her brood, and her roar. Her health is not here: like the Gravemaw's it is her finale's own multiplier per
    /// difficulty (<see cref="LevelSpecs.AshenFinaleBoss"/>, the bar rule in Docs/COMBAT_RULES.md), written with her
    /// level's waves.
    /// </summary>
    public static partial class ProjectGenerator
    {
        private const string MatriarchId = "CinderMatriarch";

        /// <summary>
        /// The share of the bar she came up with that ends her raid, where it differs from <see cref="BossRaidPower.DefaultBarShare"/>
        /// (0.15, Hard and Psycho). Remco missed the Gravemaw's 15% by 21 points (rGM1): on Easy and Medium her raid ends
        /// at 12%, a fifth less to find, and the boss bar shows the way there.
        /// </summary>
        public static readonly DifficultyShare[] MatriarchRaidShares = { new DifficultyShare("Easy", 0.12f), new DifficultyShare("Medium", 0.12f) };

        /// <summary>Her brood (her fight's support; a raider lays none): below half her bar, two clutches 30 s apart (her data before this round).</summary>
        public const int MatriarchBroodPhase = 1;
        public const int MatriarchClutches = 2;
        public const float MatriarchClutchInterval = 30f;

        /// <summary>Her roars (Approved/Bosses/Special/matriarch_roar_01, _02): a hiss through a burning throat.</summary>
        public const string MatriarchRoar = "Bosses/Special/matriarch_roar";

        private const string MatriarchSignatureText = "Her shell is plated lava that heavy fire must break; every so often it goes molten for five seconds and nothing hurts her; fire larvae crawl out of her trail to keep your guns busy. Cold kills her brood, so she hunts your cold towers (every tower that slows): the nearest one your guns guard, never one that stands alone, and smashes it into a wreck you can rebuild, one each time she sets out and never more than about a quarter of your towers; between two hunts she comes a good way down the road. Without cold she walks the road to your base. Her trail of lava burns the towers it touches, and walkers less. Half-way through her level she raids once and dives back into the lava when you have driven her off; what she lost stays lost. Below half her health the hunting is over: she catches fire and marches on your base, faster and through the gates in her way, and drops eggs in the lava of her own trail that hatch into fire larvae after ten seconds. Her rage costs her the shell: the plates stand open and glow, she goes molten no more, and every hit counts for half as much again.";
        private const string MatriarchTelegraphText = "She rises out of the largest lava pool. When she sets out she rears up, a thin line of heat runs from her to the tower she hunts, and that tower starts to glow warm. At half her health she roars and catches fire: from then on she comes for your base. On her raid the meter under her bar shows how close you are to driving her off.";
        private const string MatriarchCounterText = "The Cryo slows her hard, so she comes for it: guard every cold tower with guns and let her walk into them. Heavy fire breaks her plates; a Lava Ball only warms her (half damage). Shoot her eggs before they hatch, and keep strong guns at your last gates: she ends there.";

        /// <summary>Writes this round's values into the Cinder Matriarch's creature, boss and voice data; nothing else is touched.</summary>
        public static string ApplyRoundC2F9Data()
        {
            BossSpec spec = MatriarchSpec();
            var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/{MatriarchId}.asset");
            var boss = AssetDatabase.LoadAssetAtPath<BossDefinition>($"{BossFolder}/{MatriarchId}Boss.asset");
            var voice = AssetDatabase.LoadAssetAtPath<CreatureVoice>($"{DataRoot}/Audio/Voices/Voice_{MatriarchId}.asset");
            if (spec == null || enemy == null || boss == null || voice == null)
            {
                return "the Cinder Matriarch's spec, creature, boss or voice data is missing: nothing written";
            }

            var creature = new SerializedObject(enemy);
            creature.FindProperty("_family").enumValueIndex = (int)FamilyOf(MatriarchId);
            creature.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(enemy);

            var so = new SerializedObject(boss);
            WriteGateNumbers(so, spec);
            WriteRaidShares(so, spec);
            so.FindProperty("_scene._heldRise").boolValue = spec.HeldRise;
            so.FindProperty("_hunt._clutches").intValue = spec.Clutches;
            WriteBrood(so, spec);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(boss);

            var sound = new SerializedObject(voice);
            int roars = WriteRoars(sound, spec.Voice);
            sound.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(voice);
            AssetDatabase.SaveAssets();
            return $"{enemy.name}: family {enemy.Family}; {boss.name}: raid until {boss.Raid.BarShareOn("Medium")} of its bar on Medium "
                + $"({boss.Raid.BarShareOn("Hard")} on Hard); a gate takes {boss.Climb.GateDamageShare}; walkers follow {boss.Climb.WalkersFollowOverGates}; "
                + $"{boss.Hunt.Clutches} clutches from phase {boss.Hunt.BroodPhase}; held rise {boss.Scene.HeldRise}; {voice.name}: {roars} roars";
        }

        private static BossSpec MatriarchSpec()
        {
            foreach (BossSpec spec in ContinentBosses())
            {
                if (spec.Id == MatriarchId)
                {
                    return spec;
                }
            }

            return null;
        }

        // The shares of its bar that end its raid per difficulty, for a fresh asset (CreateBossData) and for this step.
        private static void WriteRaidShares(SerializedObject boss, BossSpec spec)
        {
            SerializedProperty list = boss.FindProperty("_raid._barShareOn");
            list.arraySize = spec.RaidShareOn.Length;
            for (int i = 0; i < spec.RaidShareOn.Length; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("Difficulty").stringValue = spec.RaidShareOn[i].Difficulty;
                entry.FindPropertyRelative("Share").floatValue = spec.RaidShareOn[i].Share;
            }
        }

        // When a hunter lays its eggs, for a fresh asset (CreateBossData) and for this step.
        private static void WriteBrood(SerializedObject boss, BossSpec spec)
        {
            boss.FindProperty("_hunt._broodPhase").intValue = spec.BroodPhase;
            boss.FindProperty("_hunt._clutchInterval").floatValue = spec.ClutchInterval;
        }
    }
}
