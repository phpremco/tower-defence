using System.Collections.Generic;
using Game.Balance;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round 88l, Remco 2026-11-25 after Shard Ridge on Hard ("when all gates fall you can't do much anymore: from the plaza
    /// they go straight right, and one of the four spots is the air defence anyway"): the second line holds ground along
    /// the stretch from where the roads meet to the base, it is written on the level so the ground painter marks it, the
    /// forward-defence rules hold on every level built that way, a split map's boss walks in with its difficulty's share,
    /// and a forward map may author its nests.
    /// </summary>
    public sealed class Round88lTests
    {
        private const string CatalogPath = "Assets/_Project/Data/Levels/CampaignCatalog.asset";
        private const string ShardRidgeKey = "C1_03";
        private const string LandingSiteKey = "C1_01";
        private const int GunReach = 4;
        private const int StretchSpotsLeast = 8;
        private const int SkyGunRoom = 2;

        private static IEnumerable<CampaignLevelSpec> ForwardSpecs()
        {
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                if (spec.Layout.Forward != null)
                {
                    yield return spec;
                }
            }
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

        private static LevelDefinition Level(string key)
        {
            string path = $"Assets/_Project/Data/Levels/Level_{key}.asset";
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
            Assert.IsNotNull(level, path);
            return level;
        }

        // The road cells from where the last road joins (or, on a one-road map, the start of the approach) to the base.
        private static List<Cell> Stretch(RoadLayout layout, ForwardDefenceSpec forward)
        {
            // Ruling 244 (batch C2-L4): a split map's second road ends at the base's far side, off the main road; its
            // stretch is the last approach cells of each road, as for a join inside the base ring below.
            if (layout.IsSplitBase)
            {
                int cells = RoadGenerator.ApproachCells(layout, forward);
                var both = new List<Cell>();
                foreach (Cell[] road in layout.Approaches)
                {
                    List<Cell> each = LayoutGeometry.Walk(road);
                    int start = System.Math.Max(0, each.Count - 1 - cells);
                    both.AddRange(each.GetRange(start, each.Count - start));
                }

                return both;
            }

            List<Cell> walk = LayoutGeometry.Walk(layout.Road);
            int from = walk.Count - 1 - RoadGenerator.ApproachCells(layout, forward);
            if (layout.SecondRoad != null)
            {
                from = LayoutGeometry.IndexOf(walk, layout.SecondRoad[layout.SecondRoad.Length - 1]);
                // S5 M6b (2026-11-29, FLAGGED for the curator): a second road that joins inside the base ring (Drillhead
                // Prime's, three cells before the base) leaves no stretch a second-line cell may stand by
                // (LayoutChecks.BaseRing); there the stretch is the last approach cells of each road before the join,
                // and the level's two pockets stand one by each road's last leg.
                if (walk.Count - 1 - from <= LayoutChecks.BaseRing)
                {
                    int approach = RoadGenerator.ApproachCells(layout, forward);
                    List<Cell> stretch = walk.GetRange(walk.Count - 1 - approach, approach + 1);
                    List<Cell> side = LayoutGeometry.Walk(layout.SecondRoad);
                    int sideFrom = System.Math.Max(0, side.Count - 1 - approach);
                    stretch.AddRange(side.GetRange(sideFrom, side.Count - sideFrom));
                    return stretch;
                }
            }

            return walk.GetRange(from, walk.Count - from);
        }

        private static bool Reaches(Cell spot, List<Cell> road)
        {
            foreach (Cell cell in road)
            {
                int dx = cell.X - spot.X;
                int dy = cell.Y - spot.Y;
                if (dx * dx + dy * dy <= GunReach * GunReach)
                {
                    return true;
                }
            }

            return false;
        }

        [Test]
        public void EveryForwardSpec_PassesTheLayoutChecks_AndLandingSiteKeepsItsDrawnMap()
        {
            Assert.IsNull(LevelSpecs.ByKey(LandingSiteKey).Layout.Forward, "Landing Site stays as it plays (Remco)");
            int forward = 0;
            foreach (CampaignLevelSpec spec in ForwardSpecs())
            {
                forward++;
                Assert.IsNotNull(PassingLayout(spec));
            }

            Assert.GreaterOrEqual(forward, 2, "Shard Ridge and Fault Line at least");
        }

        [Test]
        public void TheSecondLine_CoversTheStretchToTheBase_WithRoomForSkyGuns()
        {
            foreach (CampaignLevelSpec spec in ForwardSpecs())
            {
                RoadLayout layout = PassingLayout(spec);
                List<Cell> stretch = Stretch(layout, spec.Layout.Forward);
                var spots = new List<Cell>(layout.SecondLine);
                spots.AddRange(layout.EmergencySpots);
                int onStretch = spots.FindAll(spot => Reaches(spot, stretch)).Count;
                // Two of them may hold sky guns and the ground fallback is still a block of guns, not a pair.
                Assert.GreaterOrEqual(onStretch, StretchSpotsLeast, $"{spec.Key}: second-line cells within a gun's reach of the last stretch");
                Assert.GreaterOrEqual(onStretch - SkyGunRoom, layout.EmergencySpots.Count + 2, $"{spec.Key}: ground guns left beside two sky guns");
            }
        }

        [Test]
        public void ShardRidgesStretchBlock_LiesOutOfReachOfTheMiddleLeg()
        {
            CampaignLevelSpec spec = LevelSpecs.ByKey(ShardRidgeKey);
            RoadLayout layout = PassingLayout(spec);
            List<Cell> walk = LayoutGeometry.Walk(layout.Road);
            int firstGate = LayoutGeometry.IndexOf(walk, layout.Gates[0]);
            List<Cell> beforeTheGates = walk.GetRange(0, firstGate);
            foreach (Cell cell in layout.SecondLine)
            {
                // A fallback gun that also shot the walkers before their gates would be the old block between the legs again.
                Assert.IsFalse(Reaches(cell, beforeTheGates), $"second-line cell {cell} reaches the road before the gates");
            }
        }

        [Test]
        public void ARectangleOverAnEmergencySpot_CountsTheCellOnce()
        {
            RoadLayout layout = PassingLayout(LevelSpecs.ByKey(ShardRidgeKey));
            var seen = new HashSet<long>();
            foreach (Cell cell in layout.SecondLine)
            {
                Assert.IsTrue(seen.Add(LayoutGeometry.Key(cell)), $"{cell} twice in the second line");
            }

            foreach (Cell spot in layout.EmergencySpots)
            {
                Assert.IsTrue(seen.Add(LayoutGeometry.Key(spot)), $"emergency spot {spot} is in a pocket as well");
            }
        }

        [Test]
        public void TheWrittenLevels_CarryTheirSecondLine_AsBuildGround_AndTheThemeMarksIt()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CatalogPath);
            Assert.IsNotNull(catalog, CatalogPath);
            var forwardNames = new HashSet<string>();
            foreach (CampaignLevelSpec spec in ForwardSpecs())
            {
                forwardNames.Add("Level_" + spec.Key);
                LevelDefinition level = Level(spec.Key);
                RoadLayout layout = PassingLayout(spec);
                var expected = new List<Vector2Int>();
                foreach (Cell cell in layout.SecondLine)
                {
                    expected.Add(new Vector2Int(cell.X, cell.Y));
                }

                foreach (Cell cell in layout.EmergencySpots)
                {
                    expected.Add(new Vector2Int(cell.X, cell.Y));
                }

                CollectionAssert.AreEquivalent(expected, level.SecondLineCells, $"{level.name}: second-line cells");
                var build = new BuildGrid(level);
                foreach (Vector2Int cell in level.SecondLineCells)
                {
                    Assert.IsTrue(build.CanBuild(cell), $"{level.name}: second-line cell {cell} holds a tower");
                }

                // Thin pale outlines did not read as "build here": the plates carry a colour and a light of their own.
                Assert.Greater(level.Theme.FoundationBlend, 0.5f, $"{level.name}: the plate's colour");
                Assert.Greater(level.Theme.FoundationGlow, 0.5f, $"{level.name}: the frame's light");
            }

            foreach (MapNode node in catalog.Nodes)
            {
                if (node.Level != null && !forwardNames.Contains(node.Level.name))
                {
                    Assert.IsEmpty(node.Level.SecondLineCells, $"{node.Level.name} has second-line cells");
                }
            }
        }

        [Test]
        public void ASplitMapsBoss_WalksInWithItsDifficultysShare_AndItsFloorStays()
        {
            BalanceRules rules = BalanceSheet.Rules;
            for (int difficulty = 0; difficulty < 3; difficulty++)
            {
                Assert.AreEqual(1f, rules.SplitFrontBossFor(difficulty), $"difficulty {difficulty} was measured doable at the formula bar");
            }

            Assert.Less(rules.SplitFrontBossFor(3), 1f, "Psycho");
            Assert.Greater(rules.SplitFrontBossFor(3), 0.7f, "a boss stays a boss");

            var boss = new EnemyStats { Id = "TestBoss", Health = 800f, Armor = 200f, IsBoss = true };
            float whole = WaveSolver.BossMultiple(boss, new BossYardstick(), rules, 2, 3, 1f, 1f);
            float shared = WaveSolver.BossMultiple(boss, new BossYardstick(), rules, 2, 3, 1f, 1f, rules.SplitFrontBossFor(3));
            Assert.AreEqual(whole * rules.SplitFrontBossFor(3), shared, whole * 0.001f, "the share comes off the formula bar");

            // A floor that binds is not moved: the boss stays the toughest thing its level has sent.
            var met = new BossYardstick();
            var walker = new EnemyStats { Id = "TestWalker", Health = 4000f };
            var wave = new WaveSpec();
            wave.Groups.Add(new GroupSpec { Enemy = walker });
            met.Meet(wave, 1f);
            float floored = WaveSolver.BossMultiple(boss, met, rules, 2, 3, 1f, 1f, 0.1f);
            Assert.AreEqual(met.Multiple(boss, rules.BossOverRegularFor(3)), floored, floored * 0.001f, "the floor of the toughest walker");
        }

        [Test]
        public void AuthoredNests_ComeFirst_AndTheSeedDrawsTheRest()
        {
            int authoredLevels = 0;
            foreach (CampaignLevelSpec spec in ForwardSpecs())
            {
                Cell[] authored = spec.Layout.Forward.Nests;
                if (authored.Length == 0)
                {
                    continue;
                }

                authoredLevels++;
                RoadLayout layout = PassingLayout(spec);
                int wanted = 0;
                foreach (NestCount count in spec.Layout.Nests)
                {
                    wanted += count.Count;
                }

                Assert.AreEqual(wanted, layout.Nests.Count, $"{spec.Key}: nests");
                for (int i = 0; i < authored.Length; i++)
                {
                    // S5 round A: a flipped map is written with its base in the east; its nests lie where the mirror puts them.
                    Cell expected = spec.Layout.Forward.Flip ? LayoutFlip.Across(layout, authored[i]) : authored[i];
                    Assert.AreEqual(expected, layout.Nests[i].Cell, $"{spec.Key}: nest {i}");
                }

                LevelDefinition level = Level(spec.Key);
                foreach (Cell cell in authored)
                {
                    Cell built = spec.Layout.Forward.Flip ? LayoutFlip.Across(layout, cell) : cell;
                    Assert.IsTrue(System.Array.Exists(level.Nests, nest => nest.Cell == new Vector2Int(built.X, built.Y)), $"{level.name}: the nest at {built}");
                }
            }

            Assert.Greater(authoredLevels, 0, "Fault Line authors its rifts");
        }
    }
}
