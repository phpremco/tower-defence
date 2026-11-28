using System;
using System.Collections.Generic;
using Game.Balance;
using Game.Editor;
using Game.Enemies;
using Game.Levels;
using Game.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round 88m, Remco 2026-11-25 after Shard Ridge on Hard ("still easy; once you know where the air raids are you
    /// can't lose"): on a map of fronts the waves lean on one front for a few waves and then swing to the other, by a
    /// general rule per difficulty. The same bodies, dealt unevenly; never in the opening, on a raid or on a boss wave;
    /// a front with less ground takes less of the lean; the stored waves say which road is heavy, the next-wave preview
    /// shows the split per road and Dr. Voss calls the first swing once.
    /// </summary>
    public sealed class Round88mTests
    {
        private const string ShardRidgeKey = "C1_03";
        private const string LandingSiteKey = "C1_01";
        private const string SkitterPath = "Assets/_Project/Data/Enemies/Skitter.asset";
        private const int Difficulties = 4;
        private const int Easy = 0;
        private const int Hard = 2;
        private const int KillZoneReach = 4;

        // How far the dealt share of a leaning wave's threat may stand from the rule's: packs walk in whole.
        private const float ShareSlack = 0.08f;

        // The heavy row's bar against the other row's: see TheStoredWaves_NameTheirHeavyRoad_AndThePreviewReadsIt.
        private const float WeightSlack = 0.9f;

        // A lean too small to move a body, for reading a wave "dealt evenly" without the flank coming back.
        private const float NoLeanToSpeakOf = 0.0001f;

        // The level's kill zones are counted on the level as built; the script's numbers may drift this far from them.
        private const int GroundSlack = 2;

        private static IEnumerable<CampaignLevelSpec> SplitSpecs()
        {
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                // Curator-approved 2026-11-28 (S5 M4b): these are the rules of a map of two fronts (a heavy front takes more
                // than half, the ground of both fronts). Hollow Strata has three; RoundM4bTests reads its lean.
                if (spec.Waves.SplitFronts && spec.Waves.ExtraRoads.Length == 0)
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

        [Test]
        public void TheLean_ComesInRuns_NeverInTheOpening_OnARaidOrOnABossWave()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            BalanceRules rules = loaded.Model.Rules;
            int judged = 0;
            foreach (CampaignLevelSpec spec in SplitSpecs())
            {
                WaveScriptSpec script = WaveScripts.ByKey(spec.Key);
                int secondRoad = loaded.Model.Facts[loaded.Model.IndexOf(spec.Key)].SecondRoad;
                Assert.GreaterOrEqual(secondRoad, 0, $"{spec.Key}: a second road");
                for (int d = 0; d < Difficulties; d++)
                {
                    int run = 0;
                    int lane = -1;
                    for (int number = 1; number <= script.Waves; number++)
                    {
                        WaveLean lean = WaveGrammar.LeanOn(script, d, number, secondRoad, rules);
                        string where = $"{spec.Key} difficulty {d} wave {number}";
                        if (!lean.Leans)
                        {
                            Assert.IsFalse(lean.Swing, where);
                            continue;
                        }

                        Assert.Greater(rules.Grammar.FrontLeanFor(d), 0f, $"{where}: this difficulty does not lean");
                        Assert.Greater(number, rules.Grammar.SurpriseFreeWavesFor(d), $"{where}: the opening is even");
                        Assert.AreNotEqual(WaveComposer.Kind.Air, WaveComposer.KindOf(script, d, number), $"{where}: a raid is even");
                        Assert.IsNull(WaveComposer.BossOn(script, d, number), $"{where}: a boss's crowd is even");
                        Assert.Greater(lean.Share, WaveLean.Even, where);

                        // The first run is the first road's; a run is as long as the rule says, then the lean swings.
                        bool swings = lane >= 0 && lean.Lane != lane;
                        Assert.AreEqual(swings, lean.Swing, $"{where}: the swing is the first wave on another front");
                        if (lane < 0)
                        {
                            Assert.AreEqual(0, lean.Lane, $"{where}: the first lean is on the first road");
                        }

                        run = swings || lane < 0 ? 1 : run + 1;
                        Assert.LessOrEqual(run, rules.Grammar.LeanRunFor(d), $"{where}: a run is no longer than the rule");
                        if (swings)
                        {
                            judged++;
                        }

                        lane = lean.Lane;
                    }

                    if (rules.Grammar.FrontLeanFor(d) > 0f)
                    {
                        Assert.GreaterOrEqual(lane, 0, $"{spec.Key} difficulty {d}: no wave leans");
                    }
                }
            }

            Assert.Greater(judged, 0, "no swing was read");
            Assert.AreEqual(0f, rules.Grammar.FrontLeanFor(Easy), "Easy deals every wave evenly");
        }

        [Test]
        public void AMapOfOneRoad_NeverLeans()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                if (spec.Waves.SplitFronts)
                {
                    continue;
                }

                WaveScriptSpec script = WaveScripts.ByKey(spec.Key);
                int index = loaded.Model.IndexOf(spec.Key);
                int secondRoad = index >= 0 ? loaded.Model.Facts[index].SecondRoad : -1;
                for (int d = 0; d < Difficulties; d++)
                {
                    for (int number = 1; number <= script.Waves; number++)
                    {
                        Assert.IsFalse(WaveGrammar.LeanOn(script, d, number, secondRoad, loaded.Model.Rules).Leans, $"{spec.Key} difficulty {d} wave {number}");
                    }
                }
            }
        }

        [Test]
        public void ALeaningWave_SendsTheSameBodies_DealtByItsShare()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            CampaignModel model = loaded.Model;
            WaveGrammarRules grammar = model.Rules.Grammar;
            float[] rule = grammar.FrontLean;
            int judged = 0;
            foreach (CampaignLevelSpec spec in SplitSpecs())
            {
                WaveScriptSpec script = WaveScripts.ByKey(spec.Key);
                int secondRoad = model.Facts[model.IndexOf(spec.Key)].SecondRoad;
                for (int d = 0; d < Difficulties; d++)
                {
                    for (int number = 1; number <= script.Waves; number++)
                    {
                        WaveLean lean = WaveGrammar.LeanOn(script, d, number, secondRoad, model.Rules);
                        if (!lean.Leans)
                        {
                            continue;
                        }

                        WaveSpec leaning = WaveComposer.Compose(script, model.Enemies, d, number, 1f, secondRoad, model.Rules);
                        Dictionary<string, int> even;
                        try
                        {
                            grammar.FrontLean = new[] { NoLeanToSpeakOf };
                            even = Bodies(WaveComposer.Compose(script, model.Enemies, d, number, 1f, secondRoad, model.Rules), -1);
                        }
                        finally
                        {
                            grammar.FrontLean = rule;
                        }

                        string where = $"{spec.Key} difficulty {d} wave {number}";
                        CollectionAssert.AreEquivalent(even, Bodies(leaning, -1), $"{where}: the lean moves bodies, it adds and drops none");
                        int heavyPath = lean.Lane == 0 ? WaveComposer.Road : secondRoad;
                        Assert.AreEqual(heavyPath, leaning.LeanPath, $"{where}: the wave names its heavy road");
                        // Round 88n: the lean is dealt by threat (a plated pack is half a wave), so the share is read in
                        // threat; the head count of the heavy front may be the smaller one.
                        float heavy = RoadThreat(leaning, heavyPath, model.Rules);
                        float all = RoadThreat(leaning, -1, model.Rules);
                        int bodies = Sum(Bodies(leaning, -1)) - RiftBodies(leaning);
                        Assert.Greater(heavy * 2f, all, $"{where}: the heavy front gets more than half the threat ({heavy:0.0} of {all:0.0})");
                        // A wave of a handful of bodies is dealt to within a pack; the share is read where it can show.
                        if (bodies >= 20)
                        {
                            Assert.AreEqual(lean.Share, heavy / all, ShareSlack, $"{where}: {heavy:0.0} of {all:0.0} threat on the heavy front");
                            judged++;
                        }
                    }
                }
            }

            Assert.Greater(judged, 10, "too few leaning waves were read");
        }

        // The walkers of a wave per kind (bosses apart), on one path or on all of them (-1).
        private static Dictionary<string, int> Bodies(WaveSpec wave, int path)
        {
            var bodies = new Dictionary<string, int>();
            foreach (GroupSpec group in wave.Groups)
            {
                if (group.Enemy == null || group.Enemy.Flies || group.Enemy.IsBoss || (path >= 0 && (group.Path != path || group.Source != 0)))
                {
                    continue;
                }

                bodies[group.Enemy.Id] = (bodies.TryGetValue(group.Enemy.Id, out int had) ? had : 0) + group.Count;
            }

            return bodies;
        }

        // The threat of a wave's walkers at the gates (bosses and rift troops apart), on one path or on all of them (-1).
        private static float RoadThreat(WaveSpec wave, int path, BalanceRules rules)
        {
            float threat = 0f;
            foreach (GroupSpec group in wave.Groups)
            {
                if (group.Enemy != null && !group.Enemy.Flies && !group.Enemy.IsBoss && group.Source == 0 && (path < 0 || group.Path == path))
                {
                    threat += group.Count * Threat.Of(group.Enemy, rules);
                }
            }

            return threat;
        }

        private static int RiftBodies(WaveSpec wave)
        {
            int bodies = 0;
            foreach (GroupSpec group in wave.Groups)
            {
                bodies += group.Enemy != null && !group.Enemy.Flies && !group.Enemy.IsBoss && group.Source != 0 ? group.Count : 0;
            }

            return bodies;
        }

        private static int Sum(Dictionary<string, int> bodies)
        {
            int sum = 0;
            foreach (int count in bodies.Values)
            {
                sum += count;
            }

            return sum;
        }

        [Test]
        public void AFrontWithLessGround_TakesLessOfTheLean_AndTheGroundIsTheLevels()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            WaveGrammarRules grammar = loaded.Model.Rules.Grammar;
            foreach (CampaignLevelSpec spec in SplitSpecs())
            {
                WaveScriptSpec script = WaveScripts.ByKey(spec.Key);
                Assert.AreEqual(2, script.FrontGround.Length, $"{spec.Key}: the ground of both fronts");
                LevelDefinition level = Level(spec.Key);
                int secondRoad = BalanceLedger.SecondRoad(level);
                Assert.AreEqual(script.FrontGround[0], KillZone(level, 0, -1), GroundSlack, $"{spec.Key}: the first road's kill zone as built");
                Assert.AreEqual(script.FrontGround[1], KillZone(level, secondRoad, 0), GroundSlack, $"{spec.Key}: the second road's kill zone as built");

                int small = script.FrontGround[0] <= script.FrontGround[1] ? 0 : 1;
                float ratio = script.FrontGround[small] / script.FrontGround[1 - small];
                Assert.Less(ratio, 1f, $"{spec.Key}: one front has less ground");
                Assert.AreEqual(1f, WaveGrammar.GroundShare(script, 1 - small), 1e-4f, spec.Key);
                Assert.AreEqual(ratio, WaveGrammar.GroundShare(script, small), 1e-4f, spec.Key);
                for (int d = 0; d < Difficulties; d++)
                {
                    for (int number = 1; number <= script.Waves; number++)
                    {
                        WaveLean lean = WaveGrammar.LeanOn(script, d, number, secondRoad, loaded.Model.Rules);
                        if (lean.Leans)
                        {
                            // Round 88n: a swarm takes its own share of the lean.
                            float own = WaveComposer.KindOf(script, d, number) == WaveComposer.Kind.Rush ? grammar.SwarmLean : 1f;
                            // S5 M4d: a level may hold the small front's share of the lean up (WaveScriptSpec.LeanGroundFloor; Ironback Pass, Medium).
                            float expected = WaveLean.Even + grammar.FrontLeanFor(d) * own * (lean.Lane == small ? Math.Max(ratio, script.LeanGroundFloorFor(d)) : 1f);
                            Assert.AreEqual(expected, lean.Share, 1e-4f, $"{spec.Key} difficulty {d} wave {number}");
                        }
                    }
                }
            }
        }

        // Build cells within reach of the gates that stand on this road alone (Tools/PlayTest/r88l_numbers.cs).
        private static int KillZone(LevelDefinition level, int path, int otherPath)
        {
            List<Vector2Int> own = Walk(level.Paths[path]);
            List<Vector2Int> other = otherPath >= 0 ? Walk(level.Paths[otherPath]) : new List<Vector2Int>();
            var gates = new List<Vector2Int>();
            foreach (BlockadeSpot spot in level.Blockades)
            {
                if (own.Contains(spot.Cell) && !other.Contains(spot.Cell))
                {
                    gates.Add(spot.Cell);
                }
            }

            var build = new BuildGrid(level);
            int zone = 0;
            for (int x = 0; x < level.GridSize.x; x++)
            {
                for (int y = 0; y < level.GridSize.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    zone += build.CanBuild(cell) && gates.Exists(gate => (gate - cell).sqrMagnitude <= KillZoneReach * KillZoneReach) ? 1 : 0;
                }
            }

            return zone;
        }

        private static List<Vector2Int> Walk(EnemyPath path)
        {
            var walk = new List<Vector2Int>();
            for (int i = 0; i + 1 < path.Waypoints.Length; i++)
            {
                Vector2Int a = path.Waypoints[i];
                Vector2Int b = path.Waypoints[i + 1];
                var step = new Vector2Int(Math.Sign(b.x - a.x), Math.Sign(b.y - a.y));
                for (Vector2Int c = a; c != b; c += step)
                {
                    walk.Add(c);
                }
            }

            walk.Add(path.Waypoints[path.Waypoints.Length - 1]);
            return walk;
        }

        [Test]
        public void TheStoredWaves_NameTheirHeavyRoad_AndThePreviewReadsIt()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            CampaignModel model = loaded.Model;
            var roads = new List<int>();
            var shares = new List<RoadShare>();
            int swings = 0;
            foreach (CampaignLevelSpec spec in LevelSpecs.Crystal)
            {
                LevelDefinition level = Level(spec.Key);
                WaveScriptSpec script = WaveScripts.ByKey(spec.Key);
                // The solve sets the script's flyer floors (which waves are raids on a difficulty), as it did for the stored waves.
                model.BuildWaves(model.IndexOf(spec.Key), script, out _);
                int secondRoad = model.Facts[model.IndexOf(spec.Key)].SecondRoad;
                FrontSplit.Roads(level, roads);
                Assert.AreEqual(script.SplitFronts, roads.Count >= 2, $"{spec.Key}: the preview shows roads on a map of fronts");
                for (int d = 0; d < Difficulties; d++)
                {
                    DifficultyProfile difficulty = loaded.Catalog.Difficulties[d];
                    WaveDefinition[] waves = level.GetWaves(difficulty);
                    Assert.AreEqual(script.Waves, waves.Length, spec.Key);
                    int last = WaveDefinition.NoLean;
                    for (int i = 0; i < waves.Length; i++)
                    {
                        string where = $"{spec.Key} difficulty {d} wave {i + 1}";
                        // Round 88n: a raid that leans on a flight route leans its walkers on the front under it; it takes
                        // no turn in the ground waves' runs, but the game reads a swing from one stored wave to the next.
                        WaveLean raid = WaveGrammar.RaidGroundLean(script, d, i + 1, secondRoad, model.Rules);
                        WaveLean lean = raid.Leans ? raid : WaveGrammar.LeanOn(script, d, i + 1, secondRoad, model.Rules);
                        // S5 M4b: the lane's road among the level's roads (the first and the second road on a map of two).
                        int expected = !lean.Leans ? WaveDefinition.NoLean : roads[lean.Lane];
                        Assert.AreEqual(expected, waves[i].LeanPath, $"{where}: the stored wave's heavy road");
                        bool swing = lean.Leans && last != WaveDefinition.NoLean && expected != last;
                        Assert.AreEqual(swing, FrontSplit.IsSwing(waves, i), $"{where}: the swing as the game reads it");
                        swings += swing ? 1 : 0;
                        last = lean.Leans ? expected : last;

                        FrontSplit.Collect(waves[i], roads, difficulty, shares);
                        Assert.AreEqual(script.SplitFronts ? roads.Count : 0, shares.Count, where);
                        if (!lean.Leans || shares.Count == 0)
                        {
                            Assert.IsFalse(shares.Exists(share => share.Heavy), $"{where}: no heavy row on an even wave");
                            continue;
                        }

                        RoadShare heavy = shares.Find(share => share.Heavy);
                        Assert.AreEqual(expected, heavy.PathIndex, where);
                        foreach (RoadShare share in shares)
                        {
                            // Round 88n: the bar follows the walkers' health; a boss on the other road apart.
                            // The wave is dealt by threat (armour priced above health) before the difficulty's head count;
                            // the bar reads plain health and armour after it, so on a small lean (55 / 45) the two rows
                            // may stand a few per cent the other way.
                            Assert.GreaterOrEqual(heavy.Weight, share.Weight * WeightSlack, $"{where}: the heavy row is the longest");
                        }
                    }
                }
            }

            Assert.Greater(swings, 0, "no stored wave swings");
        }

        [Test]
        public void TheSplit_CountsWalkersPerEntrance_AndASwingNeedsALeanBefore()
        {
            var skitter = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(SkitterPath);
            Assert.IsNotNull(skitter, SkitterPath);
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            DifficultyProfile medium = loaded.Catalog.Difficulties[1];
            LevelDefinition level = Level(ShardRidgeKey);
            var roads = new List<int>();
            FrontSplit.Roads(level, roads);
            Assert.AreEqual(2, roads.Count, "Shard Ridge has two entrances");
            Assert.AreNotEqual(FrontSplit.EntranceOf(level, roads[0]), FrontSplit.EntranceOf(level, roads[1]));

            SpawnGroup Group(int path, int count, SpawnSource source = SpawnSource.Gate) =>
                new SpawnGroup { Enemy = skitter, Count = count, PathIndex = path, Source = source, Interval = 1f };
            var north = new WaveDefinition(new[] { Group(roads[0], 7), Group(roads[1], 3), Group(roads[0], 4, SpawnSource.Nest) }, leanPath: roads[0]);
            var south = new WaveDefinition(new[] { Group(roads[0], 2), Group(roads[1], 8) }, leanPath: roads[1]);
            var even = new WaveDefinition(new[] { Group(roads[0], 5), Group(roads[1], 5) });
            Assert.AreEqual(WaveDefinition.NoLean, even.LeanPath, "a wave leans only when it says so");

            var shares = new List<RoadShare>();
            FrontSplit.Collect(north, roads, medium, shares);
            Assert.AreEqual(7, shares[0].Count, "what climbs out of a rift is no road's");
            Assert.AreEqual(3, shares[1].Count);
            Assert.IsTrue(shares[0].Heavy && !shares[1].Heavy);
            Assert.AreEqual(10, FrontSplit.Total(shares));

            WaveDefinition[] waves = { even, north, north, even, south, south, north };
            bool[] swing = { false, false, false, false, true, false, true };
            for (int i = 0; i < waves.Length; i++)
            {
                Assert.AreEqual(swing[i], FrontSplit.IsSwing(waves, i), $"wave {i + 1}");
            }

            // A level with one entrance shows no rows at all.
            FrontSplit.Roads(Level(LandingSiteKey), roads);
            Assert.Less(roads.Count, 2, "Landing Site has one entrance");
            FrontSplit.Collect(north, roads, medium, shares);
            Assert.AreEqual(0, shares.Count);
        }

        [Test]
        public void VossCallsTheFirstSwing_AndTheLoadingTipFits()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            StoryDefinition story = loaded.Catalog.Story;
            Assert.IsNotNull(story, "the campaign's story");
            DialogueDefinition call = story.FrontSwingWarning;
            Assert.IsNotNull(call, "the story holds the call of the first swing (Tools/PlayTest/Scripts/ApplyRound88m.cs)");
            Assert.AreEqual(ProjectGenerator.FrontSwingWarningId, call.Id);
            Assert.GreaterOrEqual(call.Lines.Count, 2);
            Assert.IsNotEmpty(call.LoadingTip);
            Assert.LessOrEqual(call.LoadingTip.Length, LoadingTips.MaxLength);
            Assert.IsTrue(Game.Core.Loc.Has("hud.lean_marker") && Game.Core.Loc.Has("story.entry_front_swing"), "the marker's word and the story index line are in the tables");

            // Shard Ridge on Hard swings, so the call has a wave to play on.
            WaveDefinition[] waves = Level(ShardRidgeKey).GetWaves(loaded.Catalog.Difficulties[Hard]);
            bool swings = false;
            for (int i = 0; i < waves.Length; i++)
            {
                swings |= FrontSplit.IsSwing(waves, i);
            }

            Assert.IsTrue(swings);
        }
    }
}
