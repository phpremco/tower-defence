using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Game.Balance;
using Game.Levels;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// The start money of a level that has not been measured yet (round 88h): the shared rule's sum times the factor
    /// <see cref="StartMoneyEstimate"/> reads from the level's map and script. The generator writes it into a level it
    /// creates (<see cref="WriteMissing"/>), so the game, the bots and the balance model all start that level on the
    /// same coins (<see cref="StartMoneyRule"/> reads the level's own sum first). A level that exists keeps what it
    /// has: its sums come from the closed loop (Tools/PlayTest/start_money.py) or from Remco.
    /// The weights live in Tools/PlayTest/start_money_estimate.txt, "name weight" lines, fitted on the measured levels.
    /// </summary>
    public static class StartMoneyEstimator
    {
        public const string WeightsPath = "Tools/PlayTest/start_money_estimate.txt";
        public const string ReportPath = "Tools/PlayTest/start_money_features.txt";
        private const string ShortRoadKey = "short_road";
        private const string GateRunKey = "gate_run";
        private const string RaidShareKey = "raid_share";

        /// <summary>The fitted weights; all zero (the shared rule's sum unchanged) while the file is missing.</summary>
        public static StartMoneyWeights Weights()
        {
            var values = new Dictionary<string, float>();
            if (File.Exists(WeightsPath))
            {
                foreach (string line in File.ReadAllLines(WeightsPath))
                {
                    string[] parts = line.Split(' ');
                    if (parts.Length == 2 && !line.StartsWith("#") && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
                    {
                        values[parts[0]] = value;
                    }
                }
            }

            values.TryGetValue(ShortRoadKey, out float shortRoad);
            values.TryGetValue(GateRunKey, out float gateRun);
            values.TryGetValue(RaidShareKey, out float raidShare);
            return new StartMoneyWeights(shortRoad, gateRun, raidShare);
        }

        public static StartMoneyFeatures Features(LevelDefinition level, DifficultyProfile difficulty)
        {
            WaveDefinition[] waves = level.GetWaves(difficulty);
            int raids = 0;
            for (int i = 0; waves != null && i < waves.Length; i++)
            {
                raids += waves[i] != null && waves[i].AirRaid ? 1 : 0;
            }

            return StartMoneyEstimate.Read(BalanceLedger.Shape(level), raids, waves != null ? waves.Length : 0);
        }

        public static int Estimate(LevelDefinition level, DifficultyProfile difficulty, StartMoneyWeights weights) =>
            StartMoneyEstimate.Money(StartMoneyRule.Shared(level, difficulty), Features(level, difficulty), weights);

        /// <summary>
        /// Writes the estimate as the level's own sum on every difficulty it sets none for, where the estimate differs
        /// from the shared rule. Returns what it wrote, for the generator's log.
        /// </summary>
        public static string WriteMissing(LevelDefinition level, IReadOnlyList<DifficultyProfile> difficulties) => WriteMissing(level, difficulties, Weights());

        public static string WriteMissing(LevelDefinition level, IReadOnlyList<DifficultyProfile> difficulties, StartMoneyWeights weights)
        {
            var so = new SerializedObject(level);
            SerializedProperty list = so.FindProperty("_startMoney");
            var written = new StringBuilder();
            foreach (DifficultyProfile difficulty in difficulties)
            {
                int estimate = Estimate(level, difficulty, weights);
                if (level.TryGetStartMoney(difficulty, out _) || estimate == StartMoneyRule.Shared(level, difficulty))
                {
                    continue;
                }

                int index = list.arraySize;
                list.InsertArrayElementAtIndex(index);
                SerializedProperty entry = list.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("Difficulty").objectReferenceValue = difficulty;
                entry.FindPropertyRelative("Money").intValue = estimate;
                written.Append(Invariant($" {difficulty.name} {estimate}"));
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(level);
            return written.Length > 0 ? $"{level.name}: estimated start money{written}" : $"{level.name}: starts on the shared rule";
        }

        /// <summary>
        /// Every campaign level on every difficulty: the features, the shared rule's sum, the estimate and the sum the
        /// level starts on. One line per cell, read by Tools/PlayTest/start_money.py (the fit and its error).
        /// </summary>
        public static string Report(CampaignCatalog catalog)
        {
            StartMoneyWeights weights = Weights();
            var text = new StringBuilder("# level difficulty short_road gate_run raid_share shared estimate stored own\n");
            foreach (MapNode node in catalog.Nodes)
            {
                if (node.Level == null)
                {
                    continue;
                }

                for (int d = 0; d < catalog.Difficulties.Count; d++)
                {
                    DifficultyProfile difficulty = catalog.Difficulties[d];
                    StartMoneyFeatures f = Features(node.Level, difficulty);
                    bool own = node.Level.TryGetStartMoney(difficulty, out _);
                    text.Append(Invariant($"{node.Level.name.Replace("Level_", string.Empty)} {d} {f.ShortRoad:0.###} {f.GateRun:0.###} {f.RaidShare:0.###} {StartMoneyRule.Shared(node.Level, difficulty)} {Estimate(node.Level, difficulty, weights)} {StartMoneyRule.For(node.Level, difficulty)} {(own ? 1 : 0)}\n"));
                }
            }

            File.WriteAllText(ReportPath, text.ToString());
            return text.ToString();
        }

        private static string Invariant(System.FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
    }
}
