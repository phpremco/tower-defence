using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Game.Balance;
using Game.Economy;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>
    /// C2-F1: the sensible bot on the split-base test map (<c>Level_SplitProof</c>) on Medium, one ladder of health multiples.
    /// The map is read as the balance model reads it (after the last level of the catalog, the player the model expects
    /// there), the bot's ledger is the map's own, and every run must build guns on both sides of the base; at least one rung
    /// must be won. The ladder is Tools/PlayTest/splitbase_arg.txt ("multiples=0.8,1,1.2", "seed=7"), every run goes to
    /// Logs/split_base_ladder.txt. Explicit: a ladder plays whole levels.
    /// </summary>
    public sealed class SplitBaseBotTests
    {
        private const string LevelPath = "Assets/_Project/Data/TestLevels/Level_SplitProof.asset";
        private const string ArgPath = "Tools/PlayTest/splitbase_arg.txt";
        private const string RecordsPath = "Logs/split_base_ladder.txt";
        private const int Medium = 1;
        private const int DefaultSeed = 7;
        private const int Continent = 1;
        private static readonly float[] DefaultMultiples = { 1f };

        [TearDown]
        public void ResetOverride()
        {
            BalanceProbeTests.Override = null;
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
        }

        [UnityTest]
        [Category("Balance")]
        [Explicit("Plays the whole test map once per rung of the ladder.")]
        [Timeout(36000000)]
        public IEnumerator SensibleBot_BuildsBothSides_AndWinsARung()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(BalanceProbeTests.CampaignPath);
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            Assert.IsNotNull(level, "the proof map is made by ProjectGenerator.ApplySplitProofLevel");
            CampaignModel model = Model(catalog, level, out int index);
            float middle = Middle(level);
            var text = new StringBuilder();
            int wins = 0;
            foreach (float multiple in Multiples())
            {
                LevelDefinition scaled = HeadroomProbeTests.Scaled(level, multiple);
                BalanceProbeTests.Override = new BalanceProbeTests.ProbeOverride
                {
                    Level = scaled,
                    Waves = null,
                    StartingMoney = -1,
                    Player = model.PlayerAt(index, Medium),
                    Owned = BalanceProbeTests.OwnedTowers(catalog, catalog.Nodes.Count, Medium),
                    Ledger = Ledger(model, index, level, catalog.Difficulties[Medium]),
                };
                var results = new List<BalanceProbeTests.ProbeResult>();
                yield return BalanceProbeTests.Probe(new List<(int, int)> { (0, Medium) }, ProbeStrategy.SensibleBot(), results, Seed());
                BalanceProbeTests.Override = null;
                Object.Destroy(scaled);
                Assert.AreEqual(1, results.Count, "the probe recorded no run");
                BalanceProbeTests.ProbeResult result = results[0];
                int west = 0;
                int east = 0;
                foreach (PlanStep move in result.Moves)
                {
                    if (move.Kind == PlanStep.Build)
                    {
                        west += move.X < middle ? 1 : 0;
                        east += move.X > middle ? 1 : 0;
                    }
                }

                wins += result.Outcome == LevelOutcome.Won ? 1 : 0;
                text.Append(string.Format(CultureInfo.InvariantCulture, "x{0:0.00} {1} wave {2}/{3} base {4:0}/{5:0} built west {6} east {7} upgrades {8} coins left {9}\n",
                    multiple, result.Outcome, result.Wave, result.WaveCount, result.BaseHealth, result.BaseMax, west, east, result.Upgrades, result.CoinsUnspent));
                File.AppendAllText(RecordsPath, text.ToString());
                text.Clear();
                Assert.Greater(west, 0, $"x{multiple}: the bot built nothing on the west side");
                Assert.Greater(east, 0, $"x{multiple}: the bot built nothing on the east side");
            }

            Assert.Greater(wins, 0, "no rung of the ladder was won, see " + RecordsPath);
        }

        // The model of the catalog with the test map read after its last level, calibrated as the generator wrote its waves.
        private static CampaignModel Model(CampaignCatalog catalog, LevelDefinition level, out int index)
        {
            var upgrades = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(BalanceProbeTests.UpgradesPath);
            var unlocks = AssetDatabase.LoadAssetAtPath<UnlockTable>(BalanceProbeTests.UnlocksPath);
            CampaignModel model = BalanceLedger.Campaign(catalog, upgrades, unlocks.StartingTowerIds, BalanceRules.Default);
            foreach (DifficultyWaves set in level.DifficultyWaves)
            {
                foreach (WaveDefinition wave in set.Waves)
                {
                    foreach (SpawnGroup group in wave.Groups)
                    {
                        if (group.Enemy != null && !model.Enemies.ContainsKey(group.Enemy.name))
                        {
                            model.Enemies[group.Enemy.name] = BalanceLedger.Stats(group.Enemy);
                        }
                    }
                }
            }

            BalanceLedger.AddLevel(model, level, Continent, catalog.Difficulties);
            index = model.Levels.Count - 1;
            AssetDatabase.LoadAssetAtPath<BalanceCalibration>(BalanceCalibration.AssetPath)?.Apply(model);
            return model;
        }

        private static BalanceProbeTests.LedgerView Ledger(CampaignModel model, int index, LevelDefinition level, DifficultyProfile profile)
        {
            var view = new BalanceProbeTests.LedgerView { Rules = BalanceRules.Default };
            view.Judge = view.Rules.HumanWithHero();
            view.Input = model.InputFor(index, Medium);
            view.Lines.AddRange(BalanceLedger.Evaluate(model, index, level, profile, Medium, view.Loads));
            return view;
        }

        // The column between the two road ends: a gun west of it guards the main road's door, east of it the far road's.
        private static float Middle(LevelDefinition level)
        {
            List<int> approaches = BaseFronts.ApproachPaths(level);
            Assert.AreEqual(2, approaches.Count);
            return (BaseFronts.EndOf(level, approaches[0]).x + BaseFronts.EndOf(level, approaches[1]).x) * 0.5f;
        }

        private static List<float> Multiples()
        {
            var multiples = new List<float>();
            foreach (string part in Setting("multiples", string.Empty).Split(','))
            {
                if (float.TryParse(part.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float value) && value > 0f)
                {
                    multiples.Add(value);
                }
            }

            return multiples.Count > 0 ? multiples : new List<float>(DefaultMultiples);
        }

        private static int Seed() => int.TryParse(Setting("seed", string.Empty), out int seed) ? seed : DefaultSeed;

        private static string Setting(string key, string fallback)
        {
            if (!File.Exists(ArgPath))
            {
                return fallback;
            }

            foreach (string line in File.ReadAllLines(ArgPath))
            {
                int equals = line.IndexOf('=');
                if (equals > 0 && line.Substring(0, equals).Trim() == key)
                {
                    return line.Substring(equals + 1).Trim();
                }
            }

            return fallback;
        }
    }
}
