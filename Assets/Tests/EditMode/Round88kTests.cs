using System;
using System.Collections.Generic;
using Game.Balance;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// Round 88k, what the bots showed on Shard Ridge's two fronts. (1) A front's guns stand at its gate: the search
    /// ranked spots on road in reach alone and left the main gate group without a gun, so the Brood Mother and her brood
    /// took three gates unshot. (2) Every front meets its share of every kind: clusters dealt in turns put seven of nine
    /// Cragbacks of the last wave on the south track. (3) The glow in the cracks of cleared ground is the theme's.
    /// </summary>
    public sealed class Round88kTests
    {
        private const float GunReach = 4f;
        private const string SplitLevel = "C1_03";
        private const string ThemePath = "Assets/_Project/Data/Levels/Level_C1_03.asset";

        // The largest cluster a pack of n is cut into (WaveComposer.Scatter: n, n + 1, n, n + 2).
        private const int PackSpread = 2;

        // A road that passes a spot twice before it reaches its gate, and a second road with a gate of its own.
        private static LevelGeometry BendBeforeTheGate()
        {
            var roads = new List<RoadInput>
            {
                new RoadInput { PathIndex = 0, Waypoints = new[] { new Cell(0, 12), new Cell(8, 12), new Cell(8, 8), new Cell(0, 8), new Cell(0, 4), new Cell(30, 4) } },
                new RoadInput { PathIndex = 1, Waypoints = new[] { new Cell(0, -10), new Cell(30, -10), new Cell(30, 4) } },
            };
            var gates = new List<Cell> { new Cell(20, 4), new Cell(20, -10) };
            var spots = new List<Cell> { InTheBend, AtTheGate, new Cell(18, -8), new Cell(17, -12) };
            LevelGeometry geometry = LevelGeometry.Build(roads, new List<RoadInput>(), gates, gates[0], spots, 1f);
            geometry.SetFronts(new List<(Cell Gate, int Gates, int[] Paths)> { (gates[0], 1, new[] { 0 }), (gates[1], 1, new[] { 1 }) });
            return geometry;
        }

        private static readonly Cell InTheBend = new Cell(4, 10);
        private static readonly Cell AtTheGate = new Cell(18, 6);

        [Test]
        public void OnASplitMap_AFrontsRankingStartsAtItsGate()
        {
            LevelGeometry geometry = BendBeforeTheGate();
            Assert.IsTrue(geometry.SplitFronts);
            Assert.IsFalse(geometry.GuardsQueue(InTheBend, GunReach, 0), "the spot in the bend is out of reach of the gate");
            Assert.IsTrue(geometry.GuardsQueue(AtTheGate, GunReach, 0), "the spot at the gate guards its queue");
            Assert.Greater(geometry.FrontScore(InTheBend, GunReach, 0, false), geometry.FrontScore(AtTheGate, GunReach, 0, false),
                "the bend has more road in reach: on that measure alone it would rank first (the test reads nothing otherwise)");

            List<Cell> ranked = geometry.Rank(GunReach, false, false);
            Assert.Less(ranked.IndexOf(AtTheGate), ranked.IndexOf(InTheBend), "the gate's spot ranks before the bend's");
            Assert.AreEqual(0, FrontLedger.FrontOf(geometry, ranked[0], GunReach) + FrontLedger.FrontOf(geometry, ranked[1], GunReach) - 1,
                "the first two spots stand on the two fronts");
            Assert.IsTrue(geometry.GuardsQueue(ranked[0], GunReach, FrontLedger.FrontOf(geometry, ranked[0], GunReach)), "the first spot guards a queue");
            Assert.IsTrue(geometry.GuardsQueue(ranked[1], GunReach, FrontLedger.FrontOf(geometry, ranked[1], GunReach)), "the second spot guards a queue");
        }

        [Test]
        public void OnAMapOfFronts_EveryFrontMeetsItsShareOfEveryKind()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            CampaignModel model = loaded.Model;
            int index = model.IndexOf(SplitLevel);
            WaveScriptSpec script = WaveScripts.ByKey(SplitLevel);
            Assert.GreaterOrEqual(index, 0, SplitLevel);
            Assert.IsTrue(script.SplitFronts, $"{SplitLevel} is the map of fronts this test reads");
            int secondRoad = model.Facts[index].SecondRoad;
            Assert.GreaterOrEqual(secondRoad, 0, "a second road");

            var packs = new Dictionary<string, int>();
            foreach (TroopSpec troop in script.Troops)
            {
                packs[troop.Enemy] = Math.Max(packs.TryGetValue(troop.Enemy, out int pack) ? pack : 0, troop.Pack);
            }

            int judged = 0;
            for (int d = 0; d < loaded.Catalog.Difficulties.Count; d++)
            {
                for (int number = 1; number <= script.Waves; number++)
                {
                    // A surprise is the level's or the grammar's own choice of road; its creatures are not the front's.
                    // A wave that leans on one front (round 88m) deals by the lean's shares: Round88mTests reads those.
                    // So does a raid that leans on a flight route (round 88n, Round88nTests).
                    if (WaveGrammar.SurpriseOn(script, model.Enemies, d, number, secondRoad, model.Rules) != SurpriseKind.None
                        || WaveGrammar.LeanOn(script, d, number, secondRoad, model.Rules).Leans
                        || WaveGrammar.RaidLeanOn(script, d, number, model.Rules.Grammar).Leans)
                    {
                        continue;
                    }

                    var first = new Dictionary<string, int>();
                    var second = new Dictionary<string, int>();
                    foreach (GroupSpec group in WaveComposer.Compose(script, model.Enemies, d, number, 1f, secondRoad, model.Rules).Groups)
                    {
                        if (group.Enemy == null || group.Enemy.Flies || group.Source != 0 || WaveComposer.BossOn(script, d, number)?.Enemy == group.Enemy.Id)
                        {
                            continue;
                        }

                        Dictionary<string, int> road = group.Path == secondRoad ? second : first;
                        road[group.Enemy.Id] = (road.TryGetValue(group.Enemy.Id, out int had) ? had : 0) + group.Count;
                    }

                    var kinds = new HashSet<string>(first.Keys);
                    kinds.UnionWith(second.Keys);
                    foreach (string kind in kinds)
                    {
                        first.TryGetValue(kind, out int a);
                        second.TryGetValue(kind, out int b);
                        // Loose bodies end level (one apart at most); a pack walks in whole, so a kind that comes in packs
                        // may stand one cluster apart.
                        int most = packs.TryGetValue(kind, out int pack) && pack > 0 ? pack + PackSpread : 1;
                        Assert.LessOrEqual(Math.Abs(a - b), most, $"difficulty {d} wave {number}: {kind} {a} on the main road, {b} on the second");
                        judged++;
                    }
                }
            }

            Assert.Greater(judged, 0);
        }

        [Test]
        public void TheCrackGlowOfClearedGround_IsTheThemes_AndFaint()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(ThemePath);
            Assert.IsNotNull(level, ThemePath);
            Assert.Greater(level.ClearedCells.Length, 0, "Shard Ridge has cleared ground");
            Assert.Greater(level.Theme.ClearedCrackGlow, 0f, "the cracks still carry a little glow");
            Assert.Less(level.Theme.ClearedCrackGlow, 1f, "well under round 88j's 1.6: the lit rim marks the build ground, not the cracks");
        }
    }
}
