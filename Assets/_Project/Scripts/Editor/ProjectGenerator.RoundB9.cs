using Game.Enemies;
using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Round B9 (ruling 193) in data, for a project the full generator is never run on: the Gravemaw's second fight
    /// package. One step that writes only what this round changed and is safe to run again: its body and armour, its
    /// throw and weak-point numbers, its support packs, its bar at Drillhead Prime on every difficulty and the cap on its
    /// burrow bark. The lane switch's numbers are the class defaults of <see cref="LaneSwitchPower"/>.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>Its book body and armour: the sum the finale stage set (39825), the armour 40% of it.</summary>
        public const float GravemawBody = 23895f;
        public const float GravemawArmour = 15930f;

        /// <summary>The share of a gun's full health its throw costs.</summary>
        public const float GravemawThrowHealthShare = 0.5f;

        /// <summary>How often Spencer says the burrow line in one fight.</summary>
        public const int GravemawBurrowBarks = 1;

        private const float SupportSpacing = 0.25f;
        private const string SkitterId = "Skitter";
        private const string ProwlerId = "Prowler";
        private const string RollerId = "Roller";

        private readonly struct SupportSpec
        {
            public SupportSpec(string difficulty, float firstDelay, float interval, int maxAlive, params (string Id, int Count)[][] packs)
            {
                Difficulty = difficulty;
                FirstDelay = firstDelay;
                Interval = interval;
                MaxAlive = maxAlive;
                Packs = packs;
            }

            public string Difficulty { get; }
            public float FirstDelay { get; }
            public float Interval { get; }
            public int MaxAlive { get; }
            public (string Id, int Count)[][] Packs { get; }
        }

        // Small packs of the creatures Drillhead Prime already sends; Medium is modest, each step up comes sooner and larger.
        private static SupportSpec[] GravemawSupport() => new[]
        {
            new SupportSpec("Easy", 30f, 45f, 8, new[] { (SkitterId, 4) }),
            new SupportSpec("Medium", 25f, 32f, 10, new[] { (SkitterId, 5) }, new[] { (SkitterId, 3), (ProwlerId, 1) }),
            new SupportSpec("Hard", 20f, 26f, 14, new[] { (SkitterId, 6), (ProwlerId, 1) }, new[] { (SkitterId, 4), (RollerId, 2) }),
            new SupportSpec("Psycho", 15f, 22f, 18, new[] { (SkitterId, 8), (ProwlerId, 2) }, new[] { (SkitterId, 5), (RollerId, 3) }),
        };

        /// <summary>Writes this round's values into the Gravemaw's assets, the level 20 waves and its intro; no solve, no layout.</summary>
        public static string ApplyRoundB9Data()
        {
            BossSpec spec = GravemawSpec();
            var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/{GravemawId}.asset");
            var boss = AssetDatabase.LoadAssetAtPath<BossDefinition>($"{BossFolder}/{GravemawId}Boss.asset");
            var waves = AssetDatabase.LoadAssetAtPath<LevelWaves>($"{DataRoot}/Waves/Waves_{DrillheadKey}.asset");
            var intro = AssetDatabase.LoadAssetAtPath<BossIntroDefinition>($"{DataRoot}/Story/Intros/Intro_{GravemawId}.asset");
            if (spec == null || enemy == null || boss == null || waves == null || intro == null)
            {
                return "the Gravemaw's spec, enemy, boss data, intro or level 20 waves are missing: nothing written";
            }

            var so = new SerializedObject(enemy);
            so.FindProperty("_attackDamage").floatValue = spec.Creature.AttackDamage;
            so.FindProperty("_maxHealth").floatValue = GravemawBody;
            so.FindProperty("_armor").floatValue = GravemawArmour;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(enemy);

            var bo = new SerializedObject(boss);
            WriteBurrowNumbers(bo, spec);
            string support = WriteSupport(bo, spec.Support);
            bo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(boss);

            string finale = WriteFinaleBars(waves, LevelSpecs.DrillFinaleBoss);
            string bark = WriteBarkCap(intro, BossMoment.Burrow, GravemawBurrowBarks);
            AssetDatabase.SaveAssets();
            return $"{enemy.name}: body {enemy.MaxHealth}, armour {enemy.Armor}, attack damage {enemy.AttackDamage}; "
                + $"burrow: throw share {boss.Burrow.ThrowHealthShare}, window break share {boss.Burrow.WindowBreakShare}; {support}; {finale}; {bark}";
        }

        // The Burrow signature's numbers a spec carries, for a fresh asset (CreateBossData) and for this step.
        private static void WriteBurrowNumbers(SerializedObject boss, BossSpec spec)
        {
            boss.FindProperty("_burrow._minAhead").floatValue = spec.BurrowMinAhead;
            boss.FindProperty("_burrow._windowBreakShare").floatValue = spec.BurrowWindowBreakShare;
            boss.FindProperty("_burrow._throwHealthShare").floatValue = spec.BurrowThrowHealthShare;
            boss.FindProperty("_burrow._entranceRoadCells").floatValue = spec.BurrowEntranceRoadCells;
        }

        private static string WriteSupport(SerializedObject boss, SupportSpec[] rows)
        {
            boss.FindProperty("_support._spacing").floatValue = SupportSpacing;
            SerializedProperty list = boss.FindProperty("_support._rows");
            list.arraySize = rows.Length;
            for (int r = 0; r < rows.Length; r++)
            {
                SerializedProperty row = list.GetArrayElementAtIndex(r);
                row.FindPropertyRelative("_difficulty").stringValue = rows[r].Difficulty;
                row.FindPropertyRelative("_firstDelay").floatValue = rows[r].FirstDelay;
                row.FindPropertyRelative("_interval").floatValue = rows[r].Interval;
                row.FindPropertyRelative("_maxAlive").intValue = rows[r].MaxAlive;
                SerializedProperty packs = row.FindPropertyRelative("_packs");
                packs.arraySize = rows[r].Packs.Length;
                for (int p = 0; p < rows[r].Packs.Length; p++)
                {
                    SerializedProperty members = packs.GetArrayElementAtIndex(p).FindPropertyRelative("_members");
                    members.arraySize = rows[r].Packs[p].Length;
                    for (int m = 0; m < rows[r].Packs[p].Length; m++)
                    {
                        (string id, int count) = rows[r].Packs[p][m];
                        var creature = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/{id}.asset");
                        if (creature == null)
                        {
                            return $"support: no creature {id}";
                        }

                        SerializedProperty member = members.GetArrayElementAtIndex(m);
                        member.FindPropertyRelative("Enemy").objectReferenceValue = creature;
                        member.FindPropertyRelative("Count").intValue = count;
                    }
                }
            }

            return $"support rows {rows.Length}";
        }

        // The continent boss's own multiplier on the last wave of every difficulty, in the catalogue's order.
        private static string WriteFinaleBars(LevelWaves waves, float[] multipliers)
        {
            string[] names = { "Easy", MediumName, "Hard", "Psycho" };
            var so = new SerializedObject(waves);
            SerializedProperty sets = so.FindProperty("_difficultyWaves");
            int written = 0;
            for (int i = 0; i < sets.arraySize; i++)
            {
                SerializedProperty set = sets.GetArrayElementAtIndex(i);
                Object difficulty = set.FindPropertyRelative("Difficulty").objectReferenceValue;
                int index = difficulty != null ? System.Array.IndexOf(names, difficulty.name) : -1;
                if (index < 0 || index >= multipliers.Length)
                {
                    continue;
                }

                SerializedProperty list = set.FindPropertyRelative("Waves");
                list.GetArrayElementAtIndex(list.arraySize - 1).FindPropertyRelative("_continentBossHealth").floatValue = multipliers[index];
                written++;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(waves);
            return $"level 20 continent boss multipliers written on {written} difficulties ({string.Join(" / ", multipliers)})";
        }

        private static string WriteBarkCap(BossIntroDefinition intro, BossMoment moment, int cap)
        {
            var so = new SerializedObject(intro);
            SerializedProperty barks = so.FindProperty("_barks");
            int written = 0;
            for (int i = 0; i < barks.arraySize; i++)
            {
                SerializedProperty bark = barks.GetArrayElementAtIndex(i);
                if (bark.FindPropertyRelative("Moment").intValue == (int)moment)
                {
                    bark.FindPropertyRelative("_maxPerFight").intValue = cap;
                    written++;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(intro);
            return $"{intro.name}: {moment} bark at most {cap} a fight ({written} line)";
        }
    }
}
