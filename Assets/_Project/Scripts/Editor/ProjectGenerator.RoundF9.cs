using System.Text;
using Game.Core;
using Game.Enemies;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Round F9 in data, for a project the full generator is never run on: the Frost Warden's finale numbers (its freeze ring,
    /// its pace by health, its march and its kneel, rC3P4 DESIGNS.md section 1) and its Codex text, and Northern Crown's
    /// levels 16 to 20 from their specs (draft C3-P4). Run <see cref="ApplyRoundF9Art"/> first. Safe to run again.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>The levels this batch imports, in play order.</summary>
        public static readonly string[] NorthBatchFour = { "C3_16", "C3_17", "C3_18", "C3_19", "C3_20" };

        // The finale's first numbers (DESIGNS.md, "first"): a ring every 24 s after 2 s of haze, a quarter of the guns within
        // 4 cells and at most six, frozen 4 s (a fire tax of about 4/24 on the nearest guns); x1.35 at 40% of its bar, x1.4 on
        // top below half.
        public const float WardenRingSeconds = 24f;
        public const float WardenRingWarnSeconds = 2f;
        public const float WardenRingReachCells = 4f;
        public const float WardenRingShare = 0.25f;
        public const int WardenRingCap = 6;
        public const float WardenRingFreezeSeconds = 4f;
        public const float WardenPaceLow = 1.35f;
        public const float WardenMarchBelow = 0.5f;
        public const float WardenMarchPace = 1.4f;

        // The share of the bar it came up with that drives its lake raid off. Its ice armour lets only half of every hit through
        // (ArmourSoak 0.5), so the Matriarch's shares (0.12 on Easy and Medium, 0.15 by default) are halved to ask the
        // same work of the guns. rF9: at 0.15 no Medium plan drove it off and it stood at the last gate until the base fell.
        public static readonly DifficultyShare[] WardenRaidShares =
        {
            new DifficultyShare("Easy", 0.06f), new DifficultyShare("Medium", 0.06f),
            new DifficultyShare("Hard", 0.075f), new DifficultyShare("Psycho", 0.075f),
        };

        private const string WardenBossId = "FrostWarden";

        private const string WardenSignatureText = "A frost crust armours it until heavy fire has broken it, and it calls Cragbacks out of the frost around it as it walks. Every gate it reaches it breathes into an ice block: the gate keeps standing but holds its fire for eight seconds. It climbs onto the block, and the creatures behind it follow over, then it breaks down through it and the gate is a wreck you can rebuild. Each gate it breaks makes it angrier and faster. Its ice armour lets only half of every hit through; below 40% of its health the armour bursts off and it runs. On its own lake it comes up once to test the shore and dives again when it has been hurt. When it comes back for good it freezes the guns nearest to it every so often, walks faster as it weakens, and below half its health marches on your base.";

        [MenuItem("Tools/Generate/F9 Frost Warden finale data")]
        public static void ApplyRoundF9DataMenu() => Debug.Log(ApplyRoundF9Data());

        [MenuItem("Tools/Generate/F9 Northern Crown levels 16 to 20")]
        public static void ApplyRoundF9LevelsMenu() => Debug.Log(ApplyRoundF9Levels());

        /// <summary>
        /// Writes the Frost Warden's finale numbers into its boss data; nothing else is touched. Its Codex text is not written
        /// here: the asset holds the localisation key (the keying pass of the level apply puts it there), and the new sentences
        /// live in en.data.txt under that key. Writing the plain text would undo the keying on every run.
        /// </summary>
        public static string ApplyRoundF9Data()
        {
            var boss = AssetDatabase.LoadAssetAtPath<BossDefinition>($"{BossFolder}/{WardenBossId}Boss.asset");
            if (boss == null)
            {
                return "the Frost Warden's boss data is missing: nothing written";
            }

            var so = new SerializedObject(boss);
            WriteWardenFinale(so);
            WriteRaidShares(so, WardenSpec());
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(boss);
            AssetDatabase.SaveAssetIfDirty(boss);
            GateBreakerPower power = boss.GateBreaker;
            return $"{boss.name}: ring every {power.RingSeconds} s (haze {power.RingWarnSeconds} s), {power.RingShare:P0} of the guns within {power.RingReachCells} cells, "
                + $"at most {power.RingCap}, frozen {power.RingFreezeSeconds} s; pace x{power.PaceLow} at its exposed phase, march below {power.MarchBelow} at x{power.MarchPace}; "
                + $"kneels {power.KneelOnDeath}, result held {boss.ResultHoldSeconds:0.00} s; raid ends at {boss.Raid.BarShareOn("Medium")} of its bar on Medium, "
                + $"{boss.Raid.BarShareOn("Hard")} on Hard";
        }

        /// <summary>Levels 16 to 20 with their maps, story rows, waves and look variants.</summary>
        public static string ApplyRoundF9Levels()
        {
            var report = new StringBuilder();
            report.Append(ApplyNorthLevels(NorthBatchFour));
            report.Append(ApplyLookVariants(NorthBatchFour));
            return report.ToString();
        }

        private static BossSpec WardenSpec()
        {
            foreach (BossSpec spec in ContinentBosses())
            {
                if (spec.Id == WardenBossId)
                {
                    return spec;
                }
            }

            return null;
        }

        // The Frost Warden's finale, for a fresh asset (CreateBossData) and for this step. The win screen waits for its kneel.
        private static void WriteWardenFinale(SerializedObject boss)
        {
            boss.FindProperty("_gateBreaker._ringSeconds").floatValue = WardenRingSeconds;
            boss.FindProperty("_gateBreaker._ringWarnSeconds").floatValue = WardenRingWarnSeconds;
            boss.FindProperty("_gateBreaker._ringReachCells").floatValue = WardenRingReachCells;
            boss.FindProperty("_gateBreaker._ringShare").floatValue = WardenRingShare;
            boss.FindProperty("_gateBreaker._ringCap").intValue = WardenRingCap;
            boss.FindProperty("_gateBreaker._ringFreezeSeconds").floatValue = WardenRingFreezeSeconds;
            boss.FindProperty("_gateBreaker._paceLow").floatValue = WardenPaceLow;
            boss.FindProperty("_gateBreaker._marchBelow").floatValue = WardenMarchBelow;
            boss.FindProperty("_gateBreaker._marchPace").floatValue = WardenMarchPace;
            boss.FindProperty("_gateBreaker._kneelOnDeath").boolValue = true;
            ModelArtDefinition art = Art(WardenBossId);
            int kneel = art != null ? art.IndexOf(ModelClipRole.Kneel) : -1;
            if (kneel >= 0)
            {
                boss.FindProperty("_resultHoldSeconds").floatValue = art.Clips[kneel].Length;
            }
        }
    }
}
