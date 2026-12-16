using System.Collections;
using System.Collections.Generic;
using System.IO;
using Game.Balance;
using Game.Economy;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using static System.FormattableString;

namespace Game.Tests
{
    /// <summary>
    /// C3-F10: the merge proof map (<c>Level_MergeProof</c>) played by the bot with the best strategy of two searches, one
    /// that may combine guns and one that never does. The first test plays a difficulty once each way and holds the bot to the
    /// rule: combinations where they are allowed, none where they are not. The ladder is explicit and reads
    /// Tools/PlayTest/merge_arg.txt ("multiples=1,1.25", "difficulties=1,2", "seeds=7"); every run goes to Logs/merge_ladder.txt.
    /// </summary>
    public sealed class MergeProofBotTests
    {
        private const string LevelPath = "Assets/_Project/Data/TestLevels/Level_MergeProof.asset";
        private const string ArgPath = "Tools/PlayTest/merge_arg.txt";
        private const string RecordsPath = "Logs/merge_ladder.txt";
        private const int Continent = 2;
        private const int Samples = 400;
        private const int Spots = 6;
        private const int SearchSeed = 1;

        private readonly List<BalanceProbeTests.ProbeResult> _results = new List<BalanceProbeTests.ProbeResult>();

        [TearDown]
        public void ResetOverride()
        {
            BalanceProbeTests.Override = null;
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
        }

        [UnityTest]
        [Category("Balance")]
        [Explicit("Plays the whole proof map twice per cell of the ladder.")]
        [Timeout(36000000)]
        public IEnumerator Bot_WithAndWithoutCombinations()
        {
            foreach (float difficulty in Setting("difficulties", 1f))
            {
                foreach (float multiple in Setting("multiples", 1f))
                {
                    foreach (float seed in Setting("seeds", 7f))
                    {
                        foreach (bool merges in new[] { false, true })
                        {
                            yield return Play((int)difficulty, multiple, (int)seed, merges);
                            BalanceProbeTests.ProbeResult result = _results[0];
                            int made = result.Moves.FindAll(m => m.Kind == PlanStep.Merge).Count;
                            if (!merges)
                            {
                                Assert.AreEqual(0, made, "a combination in the mode that forbids them");
                            }
                        }
                    }
                }
            }
        }

        private IEnumerator Play(int difficulty, float multiple, int seed, bool merges)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(BalanceProbeTests.CampaignPath);
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            Assert.IsNotNull(level, "the proof map is made by ProjectGenerator.ApplyMergeProofLevel");
            var upgrades = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(BalanceProbeTests.UpgradesPath);
            var unlocks = AssetDatabase.LoadAssetAtPath<UnlockTable>(BalanceProbeTests.UnlocksPath);
            CampaignModel model = BalanceLedger.Campaign(catalog, upgrades, unlocks.StartingTowerIds, BalanceRules.Default);
            BalanceLedger.AddLevel(model, level, Continent, catalog.Difficulties);
            AssetDatabase.LoadAssetAtPath<BalanceCalibration>(BalanceCalibration.AssetPath)?.Apply(model);
            int index = model.Levels.Count - 1;
            DifficultyProfile profile = catalog.Difficulties[difficulty];
            StrategySpec spec = Search(model, index, level, profile, difficulty, multiple, merges, out PlanOutcome paper);

            LevelDefinition scaled = HeadroomProbeTests.Scaled(level, multiple);
            var ledger = new BalanceProbeTests.LedgerView { Rules = model.Rules, Judge = model.Rules.HumanWithHero(), Input = model.InputFor(index, difficulty) };
            ledger.Lines.AddRange(BalanceLedger.Evaluate(model, index, scaled, profile, difficulty, ledger.Loads));
            BalanceProbeTests.Override = new BalanceProbeTests.ProbeOverride
            {
                Level = scaled,
                Waves = null,
                StartingMoney = -1,
                Player = model.PlayerAt(index, difficulty),
                Owned = BalanceProbeTests.OwnedTowers(catalog, catalog.Nodes.Count, difficulty),
                Ledger = ledger,
            };
            _results.Clear();
            yield return BalanceProbeTests.Probe(new List<(int, int)> { (0, difficulty) }, ProbeStrategy.Adaptive(spec), _results, seed);
            BalanceProbeTests.Override = null;
            Object.Destroy(scaled);
            Assert.AreEqual(1, _results.Count, "the probe recorded no run");
            BalanceProbeTests.ProbeResult result = _results[0];
            var made = new List<string>();
            foreach (PlanStep move in result.Moves)
            {
                if (move.Kind == PlanStep.Merge)
                {
                    made.Add(Invariant($"{move.Item} w{move.Wave}"));
                }
            }

            File.AppendAllText(RecordsPath, Invariant($"{profile.name,-7} x{multiple:0.00} seed {seed} {(merges ? "merging " : "no merge")} {result.Outcome,-5} wave {result.Wave}/{result.WaveCount} base {result.BaseHealth:0}/{result.BaseMax:0} upgrades {result.Upgrades} coins left {result.CoinsUnspent} combined {made.Count} [{string.Join(", ", made)}] | paper holds {paper.Holds} fell {paper.FallWave} merges {paper.Merges}\n"));
        }

        private static StrategySpec Search(CampaignModel model, int index, LevelDefinition level, DifficultyProfile profile, int difficulty, float multiple, bool merges, out PlanOutcome paper)
        {
            var waves = new List<WaveSpec>();
            foreach (WaveDefinition wave in level.GetWaves(profile))
            {
                waves.Add(BalanceLedger.Spec(wave, model.Enemies));
            }

            var cell = new PlanCell { LevelKey = level.name, Difficulty = difficulty, Level = model.InputFor(index, difficulty), Waves = waves, Stats = model.Difficulties[difficulty], Rules = model.Rules };
            PlanSearchInput input = cell.Input(multiple, Samples, Spots, SearchSeed);
            input.AllowMerges = merges;
            StrategySearchResult found = StrategySearch.Run(input);
            // The best strategy that combines, where they are allowed: the question is what combining brings, not whether the paper prefers it.
            (StrategySpec Strategy, PlanOutcome Outcome) best = merges && found.BestMerging.Outcome != null ? found.BestMerging : found.Top[0];
            paper = best.Outcome;
            return best.Strategy;
        }

        private static List<float> Setting(string key, float fallback)
        {
            var values = new List<float>();
            foreach (string line in File.Exists(ArgPath) ? File.ReadAllLines(ArgPath) : new string[0])
            {
                string[] parts = line.Split('=');
                if (parts.Length != 2 || parts[0].Trim() != key)
                {
                    continue;
                }

                foreach (string item in parts[1].Split(','))
                {
                    if (float.TryParse(item.Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float value))
                    {
                        values.Add(value);
                    }
                }
            }

            return values.Count > 0 ? values : new List<float> { fallback };
        }
    }
}
