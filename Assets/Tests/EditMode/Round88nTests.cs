using System;
using System.Collections.Generic;
using Game.Balance;
using Game.Editor;
using Game.Levels;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round 88n, Remco on Shard Ridge ("once you know where the air raids are you can't lose"): positional raids. On a
    /// map of fronts each flight route crosses one front's gates and no gun covers both routes before the ring round the
    /// base; the raids take turns leaning on a route, a leaning raid rides a full ground wave on the front under it, and
    /// the next-wave preview counts the flyers on the row of the front they fly over. Easy and every map without such
    /// routes are as they were.
    /// </summary>
    public sealed class Round88nTests
    {
        private const string ShardRidgeKey = "C1_03";
        private const string RocketPath = "Assets/_Project/Data/Towers/Rocket.asset";
        private const string TerrainRulesPath = "Assets/_Project/Data/Balance/TerrainRules.asset";
        private const int Difficulties = 4;
        private const int Easy = 0;
        private const int Hard = 2;

        // How far the heavy front's share of a wave's threat may stand from the rule's once the heaviest go first.
        private const float ThreatSlack = 0.06f;

        // A leaning raid's ground stream against the thin stream it replaces: clearly more, whatever the rounding of packs.
        private const float FullOverThin = 1.2f;

        // The heavy row's bar against the other's: the deal is by threat before the head count, the bar plain health after it.
        private const float WeightSlack = 0.9f;

        private static IEnumerable<CampaignLevelSpec> PositionalSpecs()
        {
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                if (spec.Waves.AirRouteFronts.Length > 0)
                {
                    yield return spec;
                }
            }
        }

        private static LevelDefinition Level(string key)
        {
            string path = $"Assets/_Project/Data/Levels/Level_{key}.asset";
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
            Assert.IsNotNull(level, path);
            return level;
        }

        private static RoadLayout PassingLayout(CampaignLevelSpec spec)
        {
            var failures = new List<string>();
            for (int attempt = 0; attempt < RoadGenerator.Attempts; attempt++)
            {
                RoadLayout layout = RoadGenerator.Build(spec.Layout, attempt);
                List<string> errors = LayoutChecks.Check(layout, spec.Layout, BalanceSheet.Rules);
                if (errors.Count == 0)
                {
                    return layout;
                }

                failures.Add($"attempt {attempt}: {string.Join("; ", errors)}");
            }

            Assert.Fail($"{spec.Key}: no attempt passes the layout checks\n{string.Join("\n", failures)}");
            return null;
        }

        // The level's script with the flyer floors the solve sets (which waves are raids on a difficulty), as the stored waves have them.
        private static WaveScriptSpec Solved(CampaignModel model, string key)
        {
            WaveScriptSpec script = WaveScripts.ByKey(key);
            model.BuildWaves(model.IndexOf(key), script, out _);
            return script;
        }

        private static bool IsRaid(WaveScriptSpec script, int difficulty, int number) =>
            WaveComposer.KindOf(script, difficulty, number) == WaveComposer.Kind.Air && WaveComposer.BossOn(script, difficulty, number) == null;

        private static int Flyers(WaveSpec wave, int path)
        {
            int flyers = 0;
            foreach (GroupSpec group in wave.Groups)
            {
                flyers += group.Enemy != null && group.Enemy.Flies && !group.Enemy.IsBoss && group.Path == path ? group.Count : 0;
            }

            return flyers;
        }

        private static float WalkerThreat(WaveSpec wave, BalanceRules rules)
        {
            float threat = 0f;
            foreach (GroupSpec group in wave.Groups)
            {
                threat += group.Enemy != null && !group.Enemy.Flies && !group.Enemy.IsBoss ? group.Count * Threat.Of(group.Enemy, rules) : 0f;
            }

            return threat;
        }

        [Test]
        public void EveryMapOfFronts_HasPositionalRaids()
        {
            int maps = 0;
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                // Curator-approved 2026-11-28 (S5 M4b): a level has two flight routes, one over each of two fronts; a map of
                // three fronts (Hollow Strata) writes none and its raids split evenly.
                if (!spec.Waves.SplitFronts || spec.Waves.ExtraRoads.Length > 0)
                {
                    continue;
                }

                Assert.IsTrue(spec.Layout.Forward.AuthorsAirRoutes, $"{spec.Key} writes its flight routes");
                // S5 M6b (2026-11-29, FLAGGED for the curator): each route over one front, in either order. On every map
                // before Kestrel Drop the north route crossed the long road's gates; Kestrel Drop's long road runs along
                // the south edge and its track along the north edge, so its north route crosses the track's ({ 1, 0 }).
                // Which front lies under which route as built is held by GroupUnder in
                // AFlightRoute_CrossesItsFrontsGates_AndNoGunCoversBothBeforeTheBase.
                CollectionAssert.AreEquivalent(new[] { 0, 1 }, spec.Waves.AirRouteFronts, $"{spec.Key}: one route over the long road's gates, one over the track's");
                maps++;
            }

            // S5 M4b (2026-11-28): the count follows the campaign and the drafted specs (it was 4: Shard Ridge, Fault
            // Line, Crysium Vein and Prism Causeway; Ironback Pass and Hollow Strata joined in round M4).
            Assert.GreaterOrEqual(maps, 5, "Shard Ridge, Fault Line, Crysium Vein, Prism Causeway and Ironback Pass");
        }

        [Test]
        public void ARaid_TakesItsTurnOnARoute_AndRidesAFullGroundWaveOnTheFrontUnderIt()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            CampaignModel model = loaded.Model;
            WaveGrammarRules grammar = model.Rules.Grammar;
            float[] rule = grammar.RaidLean;
            int judged = 0;
            foreach (CampaignLevelSpec spec in PositionalSpecs())
            {
                WaveScriptSpec script = Solved(model, spec.Key);
                int secondRoad = model.Facts[model.IndexOf(spec.Key)].SecondRoad;
                Assert.GreaterOrEqual(secondRoad, 0, $"{spec.Key}: a second road");
                Assert.IsTrue(script.SplitFronts, $"{spec.Key}: positional raids are a split map's");
                for (int d = 0; d < Difficulties; d++)
                {
                    int turn = 0;
                    float full = 0f;
                    float thin = 0f;
                    for (int number = 1; number <= script.Waves; number++)
                    {
                        string where = $"{spec.Key} difficulty {d} wave {number}";
                        WaveLean lean = WaveGrammar.RaidLeanOn(script, d, number, grammar);
                        // Curator 2026-11-28 (S5 M5b): nor a raid on a wave the level wrote off a front under a route
                        // (Ember Shelf's sealed crust road); it takes no turn either.
                        if (!IsRaid(script, d, number) || grammar.RaidLeanFor(d) <= 0f || WaveGrammar.OffARouteFront(script, d, number))
                        {
                            Assert.IsFalse(lean.Leans, $"{where}: only a raid leans on a route, only where the difficulty says so, and never on a sealed road");
                            continue;
                        }

                        Assert.IsTrue(lean.Leans, where);
                        Assert.AreEqual(turn % 2, lean.Lane, $"{where}: the raids take turns, the first on the north route");
                        Assert.AreEqual(turn > 0, lean.Swing, where);
                        Assert.AreEqual(WaveLean.Even + grammar.RaidLeanFor(d), lean.Share, 1e-4f, where);
                        turn++;

                        WaveSpec raid = WaveComposer.Compose(script, model.Enemies, d, number, 1f, secondRoad, model.Rules);
                        int heavyRoute = lean.Lane == 0 ? WaveComposer.NorthAirRoute : WaveComposer.SouthAirRoute;
                        int lightRoute = lean.Lane == 0 ? WaveComposer.SouthAirRoute : WaveComposer.NorthAirRoute;
                        int heavy = Flyers(raid, heavyRoute);
                        int all = heavy + Flyers(raid, lightRoute);
                        Assert.GreaterOrEqual(heavy * 2, all, $"{where}: the route of the turn gets the larger share ({heavy} of {all})");
                        // One flyer is the finest a share can be dealt.
                        Assert.AreEqual(lean.Share, heavy / (float)all, 0.5f / all + 1e-4f, $"{where}: {heavy} of {all} on the heavy route");

                        // The ground under it: the front under the route, and a full wave where the even raid has a thin stream.
                        int front = script.AirRouteFronts[lean.Lane];
                        Assert.AreEqual(front == 0 ? WaveComposer.Road : secondRoad, raid.LeanPath, $"{where}: the walkers lean on the front under the route");
                        WaveLean ground = WaveGrammar.RaidGroundLean(script, d, number, secondRoad, model.Rules);
                        Assert.AreEqual(front, ground.Lane, where);
                        Assert.IsFalse(WaveGrammar.LeanOn(script, d, number, secondRoad, model.Rules).Leans, $"{where}: a raid takes no turn in the ground waves' runs");

                        WaveSpec even;
                        try
                        {
                            grammar.RaidLean = new[] { 0f };
                            even = WaveComposer.Compose(script, model.Enemies, d, number, 1f, secondRoad, model.Rules);
                        }
                        finally
                        {
                            grammar.RaidLean = rule;
                        }

                        Assert.AreEqual(WaveDefinition.NoLean, even.LeanPath, $"{where}: without the rule the raid is even");
                        Assert.AreEqual(Flyers(even, WaveComposer.NorthAirRoute) + Flyers(even, WaveComposer.SouthAirRoute), all, $"{where}: the lean moves flyers, it adds and drops none");
                        // Packs walk in whole, so one raid may gain little; over the level's raids the stream is clearly fuller.
                        Assert.GreaterOrEqual(WalkerThreat(raid, model.Rules), WalkerThreat(even, model.Rules), $"{where}: a leaning raid's ground is no thinner");
                        full += WalkerThreat(raid, model.Rules);
                        thin += WalkerThreat(even, model.Rules);
                        judged++;
                    }

                    // Round 88o: a difficulty that lets a raid ride only a share of a full wave (WaveGrammarRules.RaidGround,
                    // Medium and Hard) is fuller than the thin stream, not by the full wave's margin.
                    if (turn > 0 && grammar.RaidGroundFor(d) >= 1f)
                    {
                        Assert.Greater(full, thin * FullOverThin, $"{spec.Key} difficulty {d}: the leaning raids ride full ground waves ({full:0} against {thin:0})");
                    }
                    else if (turn > 0)
                    {
                        Assert.Greater(full, thin, $"{spec.Key} difficulty {d}: the leaning raids ride more than a thin stream ({full:0} against {thin:0})");
                    }
                }
            }

            Assert.Greater(judged, 5, "too few leaning raids were read");
            Assert.AreEqual(0f, grammar.RaidLeanFor(Easy), "Easy splits every raid evenly");
        }

        [Test]
        public void AMapWithoutPositionalRoutes_SplitsEveryRaidEvenly()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                WaveScriptSpec script = WaveScripts.ByKey(spec.Key);
                Assert.AreEqual(spec.Layout.Forward != null && spec.Layout.Forward.AuthorsAirRoutes, script.AirRouteFronts.Length > 0, $"{spec.Key}: the script's route fronts follow the map's written routes");
                if (script.AirRouteFronts.Length > 0)
                {
                    continue;
                }

                for (int d = 0; d < Difficulties; d++)
                {
                    for (int number = 1; number <= script.Waves; number++)
                    {
                        Assert.IsFalse(WaveGrammar.RaidLeanOn(script, d, number, loaded.Model.Rules.Grammar).Leans, $"{spec.Key} difficulty {d} wave {number}");
                    }
                }
            }
        }

        [Test]
        public void AFlightRoute_CrossesItsFrontsGates_AndNoGunCoversBothBeforeTheBase()
        {
            int judged = 0;
            foreach (CampaignLevelSpec spec in PositionalSpecs())
            {
                // Passing the checks is the rule itself (LayoutChecks.CheckFlightRoutes); the rest holds the script and the
                // level asset to the layout.
                RoadLayout layout = PassingLayout(spec);
                var groups = new List<List<Cell>> { new List<Cell>(), new List<Cell>() };
                List<Cell> main = LayoutGeometry.Walk(layout.Road);
                foreach (Cell gate in layout.Gates)
                {
                    groups[LayoutGeometry.IndexOf(main, gate) >= 0 ? 0 : 1].Add(gate);
                }

                Assert.AreEqual(spec.Waves.AirRouteFronts[0], LayoutChecks.GroupUnder(layout.NorthAir, groups), $"{spec.Key}: the front under the north route");
                Assert.AreEqual(spec.Waves.AirRouteFronts[1], LayoutChecks.GroupUnder(layout.SouthAir, groups), $"{spec.Key}: the front under the south route");

                LevelDefinition level = Level(spec.Key);
                CollectionAssert.AreEqual(Vectors(layout.NorthAir), level.Paths[WaveComposer.NorthAirRoute].Waypoints, $"{spec.Key}: the level's north route is the spec's (Tools/PlayTest/Scripts/ApplyRound88n.cs)");
                CollectionAssert.AreEqual(Vectors(layout.SouthAir), level.Paths[WaveComposer.SouthAirRoute].Waypoints, $"{spec.Key}: the level's south route is the spec's");

                // The preview reads the same from the level as built.
                var roads = new List<int>();
                var routes = new List<int>();
                FrontSplit.Roads(level, roads);
                FrontSplit.RoutesOver(level, roads, routes);
                Assert.AreEqual(2, roads.Count, spec.Key);
                for (int route = 0; route < 2; route++)
                {
                    int road = spec.Waves.AirRouteFronts[route] == 0 ? WaveComposer.Road : roads.Find(r => r != WaveComposer.Road);
                    Assert.AreEqual(WaveComposer.NorthAirRoute + route, routes[roads.IndexOf(road)], $"{spec.Key}: the preview's route over road {road}");
                }

                judged++;
            }

            Assert.Greater(judged, 0, "no level writes its flight routes");
        }

        [Test]
        public void RoutesStraightToTheBase_FailTheRule()
        {
            CampaignLevelSpec spec = LevelSpecs.ByKey(ShardRidgeKey);
            ForwardDefenceSpec forward = spec.Layout.Forward;
            Cell[] north = forward.NorthAirVia;
            Cell[] south = forward.SouthAirVia;
            RoadLayout written = PassingLayout(spec);
            try
            {
                // Round 88m's routes: over the middle of the map and straight to the base, both ending over the block
                // south of the stretch.
                forward.NorthAirVia = new[] { new Cell(22, 20) };
                forward.SouthAirVia = new[] { new Cell(17, 1) };
                RoadLayout old = RoadGenerator.Build(spec.Layout, written.Attempt);
                List<string> errors = LayoutChecks.Check(old, spec.Layout, BalanceSheet.Rules);
                Assert.IsTrue(errors.Exists(e => e.Contains("covers both air routes")) || errors.Exists(e => e.Contains("crosses no gate group")), string.Join("; ", errors));
                CollectionAssert.AreEqual(written.Gates, old.Gates, "a flight route moves no gate");
                Assert.AreEqual(written.Terrain.Count, old.Terrain.Count, "a flight route moves no terrain");
                Assert.AreEqual(written.Nests.Count, old.Nests.Count);
            }
            finally
            {
                forward.NorthAirVia = north;
                forward.SouthAirVia = south;
            }
        }

        [Test]
        public void TheRulesSkyGunReach_IsTheRocketsRange()
        {
            var rocket = AssetDatabase.LoadAssetAtPath<TowerDefinition>(RocketPath);
            Assert.IsNotNull(rocket, RocketPath);
            float reach = 0f;
            for (int i = 0; i <= rocket.MaxLevelIndex; i++)
            {
                reach = Mathf.Max(reach, rocket.GetLevel(i).Range);
            }

            Assert.AreEqual(reach, LayoutChecks.SkyGunReach, 1e-3f, "LayoutChecks.SkyGunReach follows the first continent's sky gun");
            var terrain = AssetDatabase.LoadAssetAtPath<TerrainRules>(TerrainRulesPath);
            Assert.IsNotNull(terrain, TerrainRulesPath);
            Assert.AreEqual(terrain.HighGroundRange, LayoutChecks.HighGroundReach, 1e-3f, "and its reach from high ground follows the terrain rules");
        }

        [Test]
        public void ThePreviewsRows_CountTheFlyersOverTheirFront()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            CampaignModel model = loaded.Model;
            var roads = new List<int>();
            var routes = new List<int>();
            var shares = new List<RoadShare>();
            int raids = 0;
            foreach (CampaignLevelSpec spec in PositionalSpecs())
            {
                LevelDefinition level = Level(spec.Key);
                WaveScriptSpec script = Solved(model, spec.Key);
                FrontSplit.Roads(level, roads);
                FrontSplit.RoutesOver(level, roads, routes);
                for (int d = 0; d < Difficulties; d++)
                {
                    DifficultyProfile difficulty = loaded.Catalog.Difficulties[d];
                    WaveDefinition[] waves = level.GetWaves(difficulty);
                    for (int i = 0; i < waves.Length; i++)
                    {
                        string where = $"{spec.Key} difficulty {d} wave {i + 1}";
                        FrontSplit.Collect(waves[i], roads, difficulty, shares, routes);
                        int rowFlyers = 0;
                        foreach (RoadShare share in shares)
                        {
                            rowFlyers += share.Flyers;
                        }

                        Assert.AreEqual(StoredFlyers(waves[i], level, difficulty), rowFlyers, $"{where}: every flyer on a route is on a row");
                        WaveLean lean = WaveGrammar.RaidLeanOn(script, d, i + 1, model.Rules.Grammar);
                        if (!lean.Leans)
                        {
                            continue;
                        }

                        Assert.IsTrue(waves[i].AirRaid, where);
                        RoadShare heavy = shares.Find(share => share.Heavy);
                        Assert.AreEqual(WaveComposer.NorthAirRoute + lean.Lane, routes[shares.IndexOf(heavy)], $"{where}: the heavy row is the front under the raid's route");
                        foreach (RoadShare share in shares)
                        {
                            Assert.GreaterOrEqual(heavy.Flyers, share.Flyers, $"{where}: the heavy row counts the most flyers");
                            Assert.GreaterOrEqual(heavy.Weight, share.Weight * WeightSlack, $"{where}: and its walkers weigh the most");
                        }

                        raids++;
                    }
                }
            }

            Assert.Greater(raids, 5, "too few stored raids lean");
        }

        [Test]
        public void ASwarm_TakesItsOwnShareOfTheLean_AndKeepsItsTurn()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            CampaignModel model = loaded.Model;
            WaveGrammarRules grammar = model.Rules.Grammar;
            float rule = grammar.SwarmLean;
            Assert.Less(rule, 1f, "a swarm leans less than the other waves");
            int swarms = 0;
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                // Curator-approved 2026-11-28 (S5 M4b): the share is written for two fronts; RoundM4bTests reads three.
                if (!spec.Waves.SplitFronts || spec.Waves.ExtraRoads.Length > 0)
                {
                    continue;
                }

                WaveScriptSpec script = Solved(model, spec.Key);
                int secondRoad = model.Facts[model.IndexOf(spec.Key)].SecondRoad;
                for (int d = 0; d < Difficulties; d++)
                {
                    var asRuled = new WaveLean[script.Waves];
                    for (int number = 1; number <= script.Waves; number++)
                    {
                        asRuled[number - 1] = WaveGrammar.LeanOn(script, d, number, secondRoad, model.Rules);
                    }

                    try
                    {
                        // With every swarm dealt evenly the other waves lean on the same fronts by the same shares: a
                        // swarm takes its turn in the runs whatever its own share.
                        grammar.SwarmLean = 0f;
                        for (int number = 1; number <= script.Waves; number++)
                        {
                            string where = $"{spec.Key} difficulty {d} wave {number}";
                            WaveLean even = WaveGrammar.LeanOn(script, d, number, secondRoad, model.Rules);
                            WaveLean lean = asRuled[number - 1];
                            if (WaveComposer.KindOf(script, d, number) != WaveComposer.Kind.Rush)
                            {
                                Assert.AreEqual(lean.Lane, even.Lane, $"{where}: the front of a wave that is no swarm");
                                Assert.AreEqual(lean.Share, even.Share, 1e-5f, where);
                                continue;
                            }

                            Assert.IsFalse(even.Leans, $"{where}: a swarm without a share of the lean is even");
                            if (lean.Leans)
                            {
                                float full = grammar.FrontLeanFor(d) * WaveGrammar.LeanGround(script, lean.Lane, d);
                                Assert.AreEqual(WaveLean.Even + full * rule, lean.Share, 1e-4f, $"{where}: the swarm's share of the lean");
                                swarms++;
                            }
                        }
                    }
                    finally
                    {
                        grammar.SwarmLean = rule;
                    }
                }
            }

            Assert.Greater(swarms, 0, "no swarm leans");
        }

        [Test]
        public void ALeaningWave_GivesTheHeavyFrontItsShareOfTheThreat_ThePlatedWalkersFirst()
        {
            // Shard Ridge on Hard, the waves round 88m measured at 87 % and 11 % of their health on the first road where
            // the rule says 70 % and 36 %: one plated walker is half such a wave, and it was dealt last.
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            CampaignModel model = loaded.Model;
            WaveScriptSpec script = Solved(model, ShardRidgeKey);
            int secondRoad = model.Facts[model.IndexOf(ShardRidgeKey)].SecondRoad;
            foreach (int number in new[] { 7, 9 })
            {
                WaveLean lean = WaveGrammar.LeanOn(script, Hard, number, secondRoad, model.Rules);
                Assert.IsTrue(lean.Leans, $"wave {number} leans");
                WaveSpec wave = WaveComposer.Compose(script, model.Enemies, Hard, number, 1f, secondRoad, model.Rules);
                int heavyPath = lean.Lane == 0 ? WaveComposer.Road : secondRoad;
                float heavy = 0f;
                float all = 0f;
                float plated = 0f;
                float platedHeavy = 0f;
                foreach (GroupSpec group in wave.Groups)
                {
                    if (group.Enemy.Flies || group.Enemy.IsBoss || group.Source != 0)
                    {
                        continue;
                    }

                    float threat = group.Count * Threat.Of(group.Enemy, model.Rules);
                    all += threat;
                    heavy += group.Path == heavyPath ? threat : 0f;
                    plated += group.Enemy.Armor > 0f ? threat : 0f;
                    platedHeavy += group.Enemy.Armor > 0f && group.Path == heavyPath ? threat : 0f;
                }

                Assert.AreEqual(lean.Share, heavy / all, ThreatSlack, $"wave {number}: {heavy:0.0} of {all:0.0} threat on the heavy front");
                Assert.Greater(plated, 0f, $"wave {number} has plated walkers");
                Assert.GreaterOrEqual(platedHeavy * 2f, plated, $"wave {number}: the plated walkers go to the heavy front first");
            }
        }

        private static int StoredFlyers(WaveDefinition wave, LevelDefinition level, DifficultyProfile difficulty)
        {
            int flyers = 0;
            foreach (SpawnGroup group in wave.Groups)
            {
                bool onRoute = group.Enemy != null && group.Enemy.Flies && group.Source == SpawnSource.Gate && level.Paths[group.PathIndex].Flying;
                flyers += onRoute ? WaveScheduler.CountOf(group, difficulty) : 0;
            }

            return flyers;
        }

        private static Vector2Int[] Vectors(Cell[] cells) => Array.ConvertAll(cells, cell => new Vector2Int(cell.X, cell.Y));
    }
}
