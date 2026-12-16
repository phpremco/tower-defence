using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Game.Balance;
using Game.Economy;
using Game.Levels;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static System.FormattableString;

namespace Game.Tests
{
    /// <summary>
    /// Feasibility (ruling 256): can a level be won at a health multiple by someone who knows what comes when? The plan search
    /// (Game.Balance.StrategySearch, run outside the editor on exported cells) hands over its best few different plans; this
    /// plays them in turn and stops at the first win. The player does only what a player can do, but judges every purchase
    /// with the level's whole script in hand, the boss raid included (<see cref="BossRaidFacts"/>, <see cref="BossForesight"/>).
    /// Nothing is learnt from a lost run. The first two plans are also played to the letter, as the build order the paper took
    /// (planN_script): the deciding player weighs all fronts as one and leaves a road that opens late without guns.
    ///
    /// Tools/PlayTest/feasibility_arg.txt: "units=node:difficulty:multiple:seed,..." and optionally "plans=N" (the most plans per
    /// unit) and "more=1" (wait for units that are added while it runs). Plans are read from Tools/PlayTest/Feasible as LEVEL_DIFFICULTY_xMULTIPLE_planN.json. Every run and every verdict
    /// is appended to Tools/PlayTest/feasibility_records.txt.
    /// </summary>
    public sealed class FeasibilityProbeTests
    {
        private const string ArgPath = "Tools/PlayTest/feasibility_arg.txt";
        private const string RecordsPath = "Tools/PlayTest/feasibility_records.txt";
        private const string PlansFolder = "Tools/PlayTest/Feasible";
        private const int DefaultPlans = 4;
        private const int ScriptedPlans = 2;

        // While the argument file has this line the test waits for more units instead of ending.
        private const string MoreKey = "more";
        private const float PollSeconds = 2f;

        [TearDown]
        public void ResetOverride()
        {
            ContinentBossLift.Restore();
            BalanceProbeTests.Override = null;
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
        }

        [UnityTest]
        [Category("Balance")]
        [Explicit("Plays searched plans until one wins, per unit of Tools/PlayTest/feasibility_arg.txt; run it on the worker clones.")]
        [Timeout(72000000)]
        public IEnumerator Measure_Feasibility()
        {
            CampaignCatalog catalog = BalancePipelineTests.Catalog();
            Assert.IsNotNull(catalog, "run the generator first");
            var finished = new HashSet<string>();
            while (true)
            {
                // Read again for every unit: the runner adds the next multiple once it knows this one's answer.
                Dictionary<string, string> arguments = Arguments();
                int plans = arguments.TryGetValue("plans", out string count) ? int.Parse(count, CultureInfo.InvariantCulture) : DefaultPlans;
                string unit = Array.Find(arguments["units"].Split(','), u => u.Length > 0 && !finished.Contains(u));
                if (unit == null)
                {
                    if (!arguments.ContainsKey(MoreKey))
                    {
                        break;
                    }

                    yield return new WaitForSecondsRealtime(PollSeconds);
                    continue;
                }

                finished.Add(unit);
                string[] parts = unit.Split(':');
                Assert.AreEqual(4, parts.Length, "a unit is node:difficulty:multiple:seed, got " + unit);
                int node = int.Parse(parts[0], CultureInfo.InvariantCulture);
                int difficulty = int.Parse(parts[1], CultureInfo.InvariantCulture);
                float multiple = float.Parse(parts[2], CultureInfo.InvariantCulture);
                int seed = int.Parse(parts[3], CultureInfo.InvariantCulture);
                LevelDefinition level = catalog.Nodes[node].Level;
                Assert.IsNotNull(level, $"node {node} has no level");
                List<Candidate> candidates = Candidates(level.name, difficulty, multiple, plans);
                Assert.IsNotEmpty(candidates, $"no plans for {unit} in {PlansFolder}: search them first");
                var results = new List<BalanceProbeTests.ProbeResult>();
                BalanceProbeTests.ProbeResult best = null;
                string bestPlan = string.Empty;
                int played = 0;
                foreach (Candidate plan in candidates)
                {
                    float started = Time.realtimeSinceStartup;
                    yield return Play(catalog, node, difficulty, multiple, seed, level, plan, results);
                    BalanceProbeTests.ProbeResult result = results[results.Count - 1];
                    results.Clear();
                    played++;
                    Append(RunLine(level.name, difficulty, plan, seed, multiple, result, Time.realtimeSinceStartup - started));
                    if (best == null || result.Outcome == LevelOutcome.Won || (best.Outcome != LevelOutcome.Won && result.Wave > best.Wave))
                    {
                        best = result;
                        bestPlan = plan.Name;
                    }

                    if (result.Outcome == LevelOutcome.Won)
                    {
                        break;
                    }
                }

                bool won = best.Outcome == LevelOutcome.Won;
                Append(Invariant($"fcell|{level.name}|{difficulty}|{multiple:0.###}|{seed}|{(won ? "yes" : "no")}|{bestPlan}|{played}|wave {best.Wave}/{best.WaveCount}|base {best.BaseHealth:0}/{best.BaseMax:0}|{(won ? "won" : Why(best))}"));
            }
        }

        private static IEnumerator Play(CampaignCatalog catalog, int node, int difficulty, float multiple, int seed, LevelDefinition level, Candidate plan, List<BalanceProbeTests.ProbeResult> results)
        {
            // The ledger is read before the multiple is set on the level or its difficulty: it carries the multiple itself.
            BalanceProbeTests.LedgerView ledger = Foresighted(catalog, node, difficulty, multiple, level, plan.Strategy);
            LevelDefinition scaled = HeadroomProbeTests.Scaled(level, multiple);
            ContinentBossLift lift = ContinentBossLift.For(level, catalog.Difficulties[difficulty], multiple);
            BalanceProbeTests.Override = new BalanceProbeTests.ProbeOverride
            {
                Level = scaled,
                Waves = null,
                StartingMoney = -1,
                Player = ProbePlayer.StateFor(catalog, node, difficulty, false),
                Owned = BalanceProbeTests.OwnedTowers(catalog, node, difficulty),
                Ledger = ledger,
            };
            int before = results.Count;
            yield return BalanceProbeTests.Probe(new List<(int, int)> { (node, difficulty) }, plan.Script != null ? ProbeStrategy.ScriptedGuardingRifts(plan.Script) : ProbeStrategy.AdaptiveGuardingRifts(plan.Strategy), results, seed);
            BalanceProbeTests.Override = null;
            lift?.Dispose();
            UnityEngine.Object.Destroy(scaled);
            Assert.AreEqual(before + 1, results.Count, "the probe recorded no run");
        }

        // The level as the plan's player knows it: every wave at its real toughness, the raid on its wave, and each boss
        // foreseen as many waves ahead as the plan says.
        private static BalanceProbeTests.LedgerView Foresighted(CampaignCatalog catalog, int node, int difficulty, float multiple, LevelDefinition level, StrategySpec plan)
        {
            CampaignModel model = Model(catalog);
            int index = 0;
            for (int i = 0; i < node; i++)
            {
                index += catalog.Nodes[i].Level != null ? 1 : 0;
            }

            var waves = new List<WaveSpec>();
            foreach (WaveDefinition wave in level.GetWaves(catalog.Difficulties[difficulty]))
            {
                WaveSpec spec = BalanceLedger.Spec(wave, model.Enemies);
                spec.Number = waves.Count + 1;
                waves.Add(spec);
            }

            LevelInput input = model.InputFor(index, difficulty).WithFamilies(plan.ReadsFamilies);
            DifficultyStats stats = model.Difficulties[difficulty];
            stats = stats.WithHealth(stats.Health * multiple);
            IReadOnlyList<WaveSpec> fought = PlanCell.Fought(waves, BossRaidLedger.Of(level, catalog.Difficulties[difficulty]), BossRaidLedger.MarchOf(level, catalog.Difficulties[difficulty]));
            BalanceProbeTests.LedgerView view = BalanceProbeTests.LedgerFor(input, fought, stats);
            if (plan.BossLead > 0)
            {
                view.Loads.Clear();
                view.Loads.AddRange(BalanceProbeTests.LedgerFor(input, BossForesight.Of(fought, plan.BossLead), stats).Loads);
            }

            return view;
        }

        private static CampaignModel Model(CampaignCatalog catalog)
        {
#if UNITY_EDITOR
            var upgrades = UnityEditor.AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(BalanceProbeTests.UpgradesPath);
            var unlocks = UnityEditor.AssetDatabase.LoadAssetAtPath<UnlockTable>(BalanceProbeTests.UnlocksPath);
            var calibration = UnityEditor.AssetDatabase.LoadAssetAtPath<BalanceCalibration>(BalanceCalibration.AssetPath);
            return BalanceLedger.Campaign(catalog, upgrades, unlocks.StartingTowerIds, BalanceRules.Default, calibration);
#else
            return new CampaignModel();
#endif
        }

        /// <summary>One plan to play: its strategy, and the paper's build order when that is to be followed to the letter.</summary>
        private sealed class Candidate
        {
            public string Name;
            public StrategySpec Strategy;
            public PlanSpec Script;
        }

        private static List<Candidate> Candidates(string level, int difficulty, float multiple, int most)
        {
            var plans = new List<Candidate>();
            for (int i = 1; i <= most; i++)
            {
                string path = Path.Combine(PlansFolder, Invariant($"{level}_{difficulty}_x{multiple:0.00}_plan{i}.json"));
                if (!File.Exists(path))
                {
                    continue;
                }

                var strategy = JsonUtility.FromJson<StrategySpec>(File.ReadAllText(path));
                plans.Add(new Candidate { Name = strategy.Name, Strategy = strategy });
                string script = path.Replace(".json", "_script.json");
                if (i <= ScriptedPlans && File.Exists(script))
                {
                    plans.Add(new Candidate { Name = strategy.Name + "_script", Strategy = strategy, Script = JsonUtility.FromJson<PlanSpec>(File.ReadAllText(script)) });
                }
            }

            return plans;
        }

        // On a no: the wave it fell in and what got through, from the run's own records.
        private static string Why(BalanceProbeTests.ProbeResult result)
        {
            var text = new StringBuilder(Invariant($"fell in wave {result.Wave}; base lost"));
            foreach (WaveRecord record in result.Records)
            {
                if (record.BaseLost > 0f)
                {
                    text.Append(Invariant($" w{record.Wave} {record.BaseLost:0}"));
                }
            }

            result.Reach.TryGetValue(result.Wave, out float reach);
            return text.Append(Invariant($"; furthest creature {reach:0.00} of the road; guns {result.TowersStanding} standing, {result.TowersWrecked} wrecked; {result.CoinsUnspent} coins unspent")).ToString();
        }

        private static string RunLine(string level, int difficulty, Candidate plan, int seed, float multiple, BalanceProbeTests.ProbeResult result, float wallSeconds)
        {
            var moves = new List<string>();
            foreach (PlanStep step in result.Moves)
            {
                moves.Add(Invariant($"{step.Kind}:{step.Item}:{step.X}:{step.Y}:{step.Wave}"));
            }

            string outcome = result.Outcome == LevelOutcome.Won ? "won" : result.Outcome == LevelOutcome.Running ? "stalled" : "lost";
            return string.Join("|", "frun", level, I(difficulty), plan.Name, I(seed), F(multiple), outcome, I(result.Wave), I(result.WaveCount),
                F(result.BaseHealth), F(result.BaseMax), I(result.Stars), F(result.GameSeconds), F(wallSeconds), I(result.TowersBuilt), I(result.Upgrades),
                I(result.CoinsUnspent), I(result.Earned), I(result.RepairSpent), Series(result.Reach, F), LostPerWave(result),
                Series(result.Purse, I), string.Join(";", moves), Invariant($"lead {plan.Strategy.BossLead} wrecked {result.TowersWrecked}"), ProbeStamp.Line);
        }

        private static string Series<T>(Dictionary<int, T> perWave, Func<T, string> text)
        {
            var waves = new List<int>(perWave.Keys);
            waves.Sort();
            return string.Join(";", waves.ConvertAll(w => I(w) + "=" + text(perWave[w])));
        }

        private static string LostPerWave(BalanceProbeTests.ProbeResult result)
        {
            var lost = new List<string>();
            foreach (WaveRecord record in result.Records)
            {
                if (record.BaseLost > 0f)
                {
                    lost.Add(I(record.Wave) + "=" + F(record.BaseLost));
                }
            }

            return string.Join(";", lost);
        }

        private static Dictionary<string, string> Arguments()
        {
            var arguments = new Dictionary<string, string>();
            Assert.IsTrue(File.Exists(ArgPath), "write units=node:difficulty:multiple:seed into " + ArgPath);
            foreach (string line in File.ReadAllLines(ArgPath))
            {
                int split = line.IndexOf('=');
                if (split > 0)
                {
                    arguments[line.Substring(0, split).Trim()] = line.Substring(split + 1).Trim();
                }
            }

            Assert.IsTrue(arguments.ContainsKey("units"), "no units line in " + ArgPath);
            return arguments;
        }

        private static void Append(string text) => File.AppendAllText(RecordsPath, text + "\n", new UTF8Encoding(false));

        private static string I(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static string F(float value) => value.ToString("0.####", CultureInfo.InvariantCulture);
    }
}
