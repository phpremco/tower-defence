using System.Linq;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Round B9b (rulings 196, 197, 198, 205) in data, for a project the full generator is never run on. One step that
    /// writes only what this round changed and is safe to run again: the Gravemaw breaks out at the start of its road
    /// (its arrival, the cells into the road), its burrows flank forward only, level 20 gets its raid wave and loses the
    /// cameo one wave before it, its voice gets its recorded roars, and level 20's waves get the boss's health
    /// multipliers of ruling 205 (<see cref="LevelSpecs.DrillFinaleBoss"/>). The raid's own numbers are the class
    /// defaults of <see cref="BossRaidPower"/>.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>Cells from the first cell of its road to where the Gravemaw breaks out.</summary>
        public const float GravemawEntranceRoadCells = 3f;

        /// <summary>Ruling 198: a burrow never lands further from the base than where it went under.</summary>
        public const float GravemawLaneMaxLossCells = 0f;

        /// <summary>Writes this round's values into the Gravemaw's boss data and voice and into level 20; no solve, no layout.</summary>
        public static string ApplyRoundB9bData()
        {
            BossSpec spec = GravemawSpec();
            CampaignLevelSpec drillhead = LevelSpecs.All.FirstOrDefault(candidate => candidate.Key == DrillheadKey);
            var boss = AssetDatabase.LoadAssetAtPath<BossDefinition>($"{BossFolder}/{GravemawId}Boss.asset");
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/Level_{DrillheadKey}.asset");
            var voice = AssetDatabase.LoadAssetAtPath<CreatureVoice>($"{VoicesFolder}/Voice_{GravemawId}.asset");
            var waves = AssetDatabase.LoadAssetAtPath<LevelWaves>($"{DataRoot}/Waves/Waves_{DrillheadKey}.asset");
            if (spec == null || drillhead == null || boss == null || level == null || voice == null || waves == null)
            {
                return "the Gravemaw's spec, boss data or voice, or level 20, its spec or its waves are missing: nothing written";
            }

            var bo = new SerializedObject(boss);
            bo.FindProperty("_arrival").enumValueIndex = (int)spec.Arrival;
            WriteBurrowNumbers(bo, spec);
            bo.FindProperty("_burrow._lanes._maxLossCells").floatValue = GravemawLaneMaxLossCells;
            bo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(boss);

            var lo = new SerializedObject(level);
            WriteBossRaid(lo, drillhead.BossRaid);
            int dropped = DropEvents(lo.FindProperty("_events"), LevelEventKind.BossCameo);
            lo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(level);

            var vo = new SerializedObject(voice);
            int roars = WriteRoars(vo, spec.Voice);
            vo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(voice);

            string finale = WriteFinaleBars(waves, LevelSpecs.DrillFinaleBoss);
            AssetDatabase.SaveAssets();
            return $"{boss.name}: arrival {boss.Arrival}, entrance {boss.Burrow.EntranceRoadCells} cells into its road, lane max loss {boss.Burrow.Lanes.MaxLossCells}, "
                + $"raid until {boss.Raid.BarShare} of its bar is lost; "
                + $"{level.name}: raid on wave {level.BossRaid.Wave} on path {level.BossRaid.PathIndex}, {dropped} cameo event dropped; {voice.name}: {roars} roars; {finale}";
        }

        // The level's raid, for a fresh layout (WriteLayout) and for this step.
        private static void WriteBossRaid(SerializedObject level, BossRaidSpot raid)
        {
            SerializedProperty spot = level.FindProperty("_bossRaid");
            spot.FindPropertyRelative("Wave").intValue = raid.Wave;
            spot.FindPropertyRelative("PathIndex").intValue = raid.PathIndex;
        }

        // A voice's recorded roars, for a fresh voice (CreateVoice) and for this step.
        private static int WriteRoars(SerializedObject voice, VoiceSpec spec)
        {
            System.Collections.Generic.List<UnityEngine.AudioClip> clips = ApprovedClips(spec.Roar);
            FillSet(voice.FindProperty("_roars"), clips, spec.Pitch);
            return clips.Count;
        }

        private static int DropEvents(SerializedProperty events, LevelEventKind kind)
        {
            int dropped = 0;
            for (int i = events.arraySize - 1; i >= 0; i--)
            {
                if (events.GetArrayElementAtIndex(i).FindPropertyRelative("_kind").intValue == (int)kind)
                {
                    events.DeleteArrayElementAtIndex(i);
                    dropped++;
                }
            }

            return dropped;
        }
    }
}
