using System.Collections.Generic;
using System.Linq;
using Game.Balance;
using Game.Drones;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// S5 round C: the terrace map (<see cref="ForwardDefenceSpec.Terraces"/> and its checks), levels 9 and 10 as built
    /// (Sparkfield with its lightning, Thousand Steps with three gate groups, its terraces and its surge), and the plan
    /// search's reading of the combat rules' family table (<see cref="LevelInput.ReadsFamilies"/>): a searched plan
    /// prices a Laser against an energy body as the game lands it, the wave ledger does not.
    /// </summary>
    public sealed class RoundCTests
    {
        private const string Sparkfield = "C1_09";
        private const string Steps = "C1_10";
        private const string Ironback = "C1_12";
        private const int FirstDroneLatest = 4;
        private const int EnergyFamily = (int)Game.Core.CreatureFamily.Energy;
        private static readonly BalanceRules Rules = BalanceRules.Default;

        private static RoadLayout FirstFair(LayoutSpec spec)
        {
            for (int attempt = 0; attempt < RoadGenerator.Attempts; attempt++)
            {
                RoadLayout layout = RoadGenerator.Build(spec, attempt);
                if (LayoutChecks.Check(layout, spec, Rules).Count == 0)
                {
                    return layout;
                }
            }

            return null;
        }

        private static LevelDefinition Level(string key) => AssetDatabase.LoadAssetAtPath<LevelDefinition>($"Assets/_Project/Data/Levels/Level_{key}.asset");

        // ---- terraces -----------------------------------------------------------------------------------------------

        [Test]
        public void ThousandSteps_HasThreeGateGroups_TwoTwoAndOne_EachWithATerraceInAHighGunsReach()
        {
            CampaignLevelSpec spec = LevelSpecs.ByKey(Steps);
            Assert.AreEqual(3, spec.Layout.Forward.MinGateGroups);
            RoadLayout layout = FirstFair(spec.Layout);
            Assert.IsNotNull(layout, "the terrace map passes the checks");
            List<List<Cell>> groups = LayoutChecks.GateGroups(layout);
            CollectionAssert.AreEqual(new[] { 2, 2, 1 }, groups.Select(g => g.Count).ToArray(), "a gate group on each step down");
            float reach = LayoutChecks.GroundGunReach * LayoutChecks.HighGroundReach;
            foreach (List<Cell> group in groups)
            {
                Assert.IsTrue(layout.Terraces.Any(cell => group.Any(gate => Distance(cell, gate) <= reach)), $"the group at {group[0]} has high ground in reach");
            }
        }

        [Test]
        public void ATerrace_IsRaisedGroundOffTheRoad_OutsideTheClosedApproach()
        {
            RoadLayout layout = FirstFair(LevelSpecs.ByKey(Steps).Layout);
            Assert.IsNotNull(layout);
            Assert.Greater(layout.Terraces.Count, 0);
            HashSet<long> road = LayoutGeometry.Corridor(layout.Road, layout.RoadWidth);
            var closed = new HashSet<long>(layout.Sealed.Select(LayoutGeometry.Key));
            var raised = new HashSet<long>(layout.Terrain.Where(p => p.Kind == LayoutTerrain.Raised).Select(p => LayoutGeometry.Key(p.Cell)));
            foreach (Cell cell in layout.Terraces)
            {
                Assert.IsTrue(raised.Contains(LayoutGeometry.Key(cell)), $"{cell} is raised ground");
                Assert.IsFalse(closed.Contains(LayoutGeometry.Key(cell)), $"{cell} lies outside the closed approach");
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        Assert.IsFalse(road.Contains(LayoutGeometry.Key(new Cell(cell.X + dx, cell.Y + dy))), $"{cell} keeps a step from the road: the slope needs it");
                    }
                }
            }
        }

        [Test]
        public void TheChecks_RefuseATerraceThatOverlooksOneLeg_OneTooSmall_AndAGroupWithoutOne()
        {
            // A strip along the map's north edge sees the top leg alone.
            CampaignLevelSpec oneLeg = LevelSpecs.ByKey(Steps);
            oneLeg.Layout.Forward.Terraces = oneLeg.Layout.Forward.Terraces.Concat(new[] { new Cell(10, 23), new Cell(17, 23) }).ToArray();
            Assert.IsTrue(Errors(oneLeg).Exists(e => e.Contains("overlooks 1 leg")), string.Join("; ", Errors(oneLeg)));

            CampaignLevelSpec small = LevelSpecs.ByKey(Steps);
            small.Layout.Forward.Terraces = small.Layout.Forward.Terraces.Concat(new[] { new Cell(21, 16), new Cell(22, 16) }).ToArray();
            Assert.IsTrue(Errors(small).Exists(e => e.Contains("a terrace needs")), string.Join("; ", Errors(small)));

            // Without the lower terrace the gate on the bottom step has no high ground.
            CampaignLevelSpec bare = LevelSpecs.ByKey(Steps);
            bare.Layout.Forward.Terraces = bare.Layout.Forward.Terraces.Take(4).ToArray();
            Assert.IsTrue(Errors(bare).Exists(e => e.Contains("no terrace within a high gun's reach")), string.Join("; ", Errors(bare)));

            // A map without terraces is not asked for any.
            Assert.AreEqual(0, LevelSpecs.ByKey(Sparkfield).Layout.Forward.Terraces.Length);
            Assert.IsNotNull(FirstFair(LevelSpecs.ByKey(Sparkfield).Layout));
        }

        private static int WaveCount(LevelDefinition level)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/_Project/Data/Levels/CampaignCatalog.asset");
            return level.Waves.For(catalog.Difficulties[AcceptanceRules.Medium]).Length;
        }

        private static List<string> Errors(CampaignLevelSpec spec) => LayoutChecks.Check(RoadGenerator.Build(spec.Layout, 0), spec.Layout, Rules);

        private static float Distance(Cell a, Cell b) => Mathf.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

        // ---- the levels as built ------------------------------------------------------------------------------------

        [Test]
        public void Sparkfield_HasTwoPairsOfGates_AndThousandStepsBuildsOnItsTerraces()
        {
            RoadLayout sparkfield = FirstFair(LevelSpecs.ByKey(Sparkfield).Layout);
            Assert.IsNotNull(sparkfield);
            CollectionAssert.AreEqual(new[] { 2, 2 }, LayoutChecks.GateGroups(sparkfield).Select(g => g.Count).ToArray());

            LevelDefinition steps = Level(Steps);
            Assert.IsNotNull(steps, "run Tools/PlayTest/Scripts/ApplyRoundC.cs");
            Assert.AreEqual(5, steps.Blockades.Length);
            RoadLayout layout = FirstFair(LevelSpecs.ByKey(Steps).Layout);
            var grid = new BuildGrid(steps);
            int raised = 0;
            int buildable = 0;
            foreach (Cell cell in layout.Terraces)
            {
                var at = new Vector2Int(cell.X, cell.Y);
                raised += steps.Terrain.KindAt(at) == TerrainKind.Raised ? 1 : 0;
                buildable += grid.CanBuild(at) ? 1 : 0;
            }

            Assert.AreEqual(layout.Terraces.Count, raised, "every terrace cell is high ground in the level");
            Assert.GreaterOrEqual(buildable, layout.Terraces.Count * 3 / 4, "a gun can stand on a terrace (the sight rule and a rock may take a cell)");
        }

        [Test]
        public void BothLevels_PassTheValidator_AndPayForTheFirstRepairDroneByWaveFourOnMedium()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/_Project/Data/Levels/CampaignCatalog.asset");
            DifficultyProfile medium = catalog.Difficulties[AcceptanceRules.Medium];
            foreach (string key in new[] { Sparkfield, Steps })
            {
                LevelDefinition level = Level(key);
                Assert.IsNotNull(level, key);
                var errors = new List<string>();
                Assert.IsTrue(LevelValidator.Validate(level, errors), $"{key}: {string.Join("; ", errors)}");
                DroneDefinition repair = level.RepairDrone;
                Assert.IsNotNull(repair, $"{key} sells the repair drone");
                int wave = WaveTiming.FirstDroneWave(level, medium, repair);
                Assert.IsTrue(wave >= 1 && wave <= FirstDroneLatest, $"{key}: the first repair drone is affordable in wave {wave} on Medium, the spec asks wave {FirstDroneLatest} at the latest (S5 1.3)");
                Assert.IsTrue(catalog.Nodes.Any(n => n.Level == level), $"{key} has its site on the map");
            }
        }

        [Test]
        public void Sparkfield_IsStruckFromWaveTwelve_WhereAPlayerBuilds_AndGrantsWideSlash()
        {
            LevelDefinition level = Level(Sparkfield);
            Assert.AreEqual(1, level.Events.Length);
            LevelEvent lightning = level.Events[0];
            Assert.AreEqual(LevelEventKind.Lightning, lightning.Kind);
            Assert.AreEqual(12, lightning.FromWave);
            Assert.IsNull(lightning.Problem(WaveCount(level), level.Grid));
            var grid = new BuildGrid(level);
            float reach = LevelValidator.GroundReach(level);
            foreach (Vector2Int cell in lightning.Cells)
            {
                Assert.IsTrue(grid.CanBuild(cell), $"{cell} is a build cell: a cell nobody builds on is no event");
                Assert.IsTrue(level.Blockades.Any(gate => Vector2Int.Distance(gate.Cell, cell) <= reach), $"{cell} lies in a kill zone");
            }

            Assert.IsNotNull(level.Reward.HeroPerk, "Sparkfield grants a perk");
            Assert.AreEqual("Perk_WideSlash", level.Reward.HeroPerk.name);
            Assert.IsTrue(level.AvailableTowers.Any(t => t.Id == "Tesla"), "the Tesla debuts here");
        }

        [Test]
        public void ThousandSteps_RunsWavesFourteenToSixteenAsOneSurge()
        {
            LevelDefinition level = Level(Steps);
            Assert.AreEqual(36, WaveCount(level));
            Assert.AreEqual(1, level.Events.Length);
            LevelEvent surge = level.Events[0];
            Assert.AreEqual(LevelEventKind.Surge, surge.Kind);
            Assert.AreEqual(28, surge.FromWave);
            Assert.AreEqual(30, surge.ToWave);
            Assert.IsNull(surge.Problem(WaveCount(level), level.Grid));
        }

        [Test]
        public void OnlySparkfieldAndThousandSteps_CarryAnEvent()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:LevelDefinition", new[] { "Assets/_Project/Data/Levels" }))
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                // S5 M4b (2026-11-28): Ironback Pass carries its squall (LevelEvent.Whiteout) since round M4.
                // S5 M5 (2026-11-28): Lichen Terraces (the pod), Corroded Basin (the surge) and Ember Shelf (the quake) joined.
                bool carries = level.name == "Level_" + Sparkfield || level.name == "Level_" + Steps || level.name == "Level_" + Ironback
                    || level.name == "Level_C1_15" || level.name == "Level_C1_16" || level.name == "Level_C1_17";
                // S5 M6 (2026-11-28): Drillhead Prime carries its tremor (four quakes and the Gravemaw's cameo).
                // TEST FIX (ruling 198 c): the cameo is dropped in data (the raid on wave 30 is the first meeting): four quakes.
                int expected = level.name == "Level_C1_20" ? 4 : carries ? 1 : NorthernCrownEvents.TryGetValue(level.name, out int north) ? north : 0;
                Assert.AreEqual(expected, level.Events.Length, level.name);
            }
        }

        // (round rRED): Northern Crown writes its own events in its specs: Veinway's surge (C3_09), Relay Nine's
        // whiteout (C3_10), Kiln Cracks' quake (C3_13), Meltwater Locks' three thaws (C3_16) and Long Night's dark (C3_17).
        // Every other level of continents 2 and 3 still carries none.
        private static readonly Dictionary<string, int> NorthernCrownEvents = new Dictionary<string, int>
        {
            { "Level_C3_09", 1 }, { "Level_C3_10", 1 }, { "Level_C3_13", 1 }, { "Level_C3_16", 3 }, { "Level_C3_17", 1 },
        };

        // ---- the family table in a searched plan --------------------------------------------------------------------

        private static WaveLoad EnergyBossLoad(LevelInput level, out DifficultyStats difficulty)
        {
            difficulty = new DifficultyStats { Id = "Test" };
            var wave = new WaveSpec();
            wave.Groups.Add(new GroupSpec { Enemy = new EnemyStats { Id = "Core", Health = 900f, Speed = 0.6f, IsBoss = true, Family = EnergyFamily }, Count = 1, Interval = 1f });
            wave.Groups.Add(new GroupSpec { Enemy = new EnemyStats { Id = "Spark", Health = 30f, Speed = 1f, Family = EnergyFamily }, Count = 10, Interval = 1f });
            wave.Groups.Add(new GroupSpec { Enemy = new EnemyStats { Id = "Ant", Health = 30f, Speed = 1f }, Count = 10, Interval = 1f });
            return WaveLoad.Of(level, wave, difficulty, Rules);
        }

        private static TowerStats Beam() => new TowerStats
        {
            Id = "Beam", Targets = Layer.Ground, FamilyFactors = new[] { 1f, 1.5f },
            Levels = new[] { new TowerLevelStats(100, 10f, 4f, 0.5f) },
        };

        private static TowerStats Rifle() => new TowerStats { Id = "Rifle", Targets = Layer.Ground, Levels = new[] { new TowerLevelStats(100, 10f, 4f, 0.5f) } };

        [Test]
        public void AWave_KnowsWhatItsFamiliesAreWorthToAGun()
        {
            var level = new LevelInput();
            WaveLoad load = EnergyBossLoad(level, out _);
            Assert.AreEqual(1.5f, load.BossFamilyLift(Beam()), 1e-4f, "the boss is an energy body: the whole beam bonus");
            Assert.AreEqual(1.25f, load.StreamFamilyLift(Beam()), 1e-4f, "half the stream is energy: half the bonus");
            Assert.AreEqual(1f, load.BossFamilyLift(Rifle()), 1e-6f, "a gun without a family row lands as it is");
            Assert.AreEqual(1f, load.StreamFamilyLift(Rifle()), 1e-6f);
        }

        [Test]
        public void APlanThatReadsFamilies_PricesTheBeamHigher_AndTheWaveLedgerDoesNot()
        {
            var level = new LevelInput();
            level.Towers.Add(Beam());
            level.Towers.Add(Rifle());
            Assert.IsFalse(level.ReadsFamilies, "the wave ledger does not read the family table: no stored wave moves");
            WaveLoad load = EnergyBossLoad(level, out _);
            var cover = new SpotCover { GroundPass = 4f, ApproachPass = 4f };

            Ledger.Option beamBlind = Ledger.Capacity(level, load, Rules, level.Towers[0], 0, cover);
            Ledger.Option rifleBlind = Ledger.Capacity(level, load, Rules, level.Towers[1], 0, cover);
            Assert.AreEqual(rifleBlind.Single, beamBlind.Single, 1e-4f, "without the table the two guns are the same gun");
            Assert.AreEqual(rifleBlind.Stream, beamBlind.Stream, 1e-4f);

            LevelInput reading = level.WithFamilies(true);
            Assert.IsTrue(reading.ReadsFamilies);
            Assert.IsFalse(level.ReadsFamilies, "the level it was made from is untouched");
            Assert.AreSame(level, level.WithFamilies(false));
            Ledger.Option beam = Ledger.Capacity(reading, load, Rules, reading.Towers[0], 0, cover);
            Ledger.Option rifle = Ledger.Capacity(reading, load, Rules, reading.Towers[1], 0, cover);
            Assert.AreEqual(beamBlind.Single * 1.5f, beam.Single, 1e-3f, "on the energy boss the beam is worth half as much again");
            Assert.AreEqual(beamBlind.Stream * 1.25f, beam.Stream, 1e-3f);
            Assert.AreEqual(rifleBlind.Single, rifle.Single, 1e-4f);
        }

        [Test]
        public void TheLaser_CarriesItsFamilyRowIntoTheModel_AndASearchedStrategyReadsIt()
        {
            var laser = AssetDatabase.LoadAssetAtPath<Game.Towers.TowerDefinition>("Assets/_Project/Data/Towers/Laser.asset");
            var rifle = AssetDatabase.LoadAssetAtPath<Game.Towers.TowerDefinition>("Assets/_Project/Data/Towers/PulseRifle.asset");
            var coreWisp = AssetDatabase.LoadAssetAtPath<Game.Enemies.EnemyDefinition>("Assets/_Project/Data/Enemies/CoreWisp.asset");
            Assert.AreEqual(1.5f, BalanceLedger.Stats(laser).FamilyFactor(EnergyFamily), 1e-4f, "a beam overloads an energy body");
            Assert.IsNull(BalanceLedger.Stats(rifle).FamilyFactors, "a gun whose damage type has no family row carries none");
            Assert.AreEqual(EnergyFamily, BalanceLedger.Stats(coreWisp).Family);

            Assert.IsFalse(new StrategySpec().ReadsFamilies, "a strategy written before reads as it did");
            Assert.IsFalse(JsonUtility.FromJson<StrategySpec>("{\"Name\":\"old\"}").ReadsFamilies, "and so does its file");
            Assert.IsFalse(StrategySpec.Creative("L", 0).ReadsFamilies, "the creative reference too");
        }

        // ---- a plan without its favourite gun -----------------------------------------------------------------------

        private static TowerStats Gun(string id, int targets = Layer.Ground) => new TowerStats { Id = id, Targets = targets, Levels = new[] { new TowerLevelStats(100, 10f, 4f, 0.5f) } };

        private static PlanSpec Built(params string[] guns) => new PlanSpec { Steps = guns.Select(g => new PlanStep { Kind = PlanStep.Build, Item = g }).ToArray() };

        [Test]
        public void WhereNothingHoldsOnPaper_TheReplayAlsoGetsTheBestPlanWithoutItsFavouriteGun()
        {
            var input = new PlanSearchInput { Level = new LevelInput(), MaxTowerTypes = 4 };
            input.Level.Towers.AddRange(new[] { Gun("Rifle"), Gun("Cannon"), Gun("Beam"), Gun("Flak", Layer.Air) });
            input.RoleGuns.Add(new[] { "Cannon" });
            input.RoleGuns.Add(new[] { "Flak" });
            var best = new StrategySpec { Name = "best", UpgradeBias = 1.4f };

            StrategySpec variant = StrategySearch.WithoutFavourite(input, best, Built("Cannon", "Rifle", "Rifle", "Rifle", "Flak"));
            Assert.IsNotNull(variant);
            CollectionAssert.AreEqual(new[] { "Cannon", "Beam", "Flak" }, variant.Types, "everything it owns but the gun it massed");
            Assert.AreEqual(1.4f, variant.UpgradeBias, "and otherwise the same way of playing");
            Assert.AreEqual(0, best.Types.Length, "the plan it was made from is untouched");

            Assert.IsNull(StrategySearch.WithoutFavourite(input, best, Built("Cannon", "Cannon", "Rifle")), "a gun the level's roles need is not taken away");
            Assert.IsNull(StrategySearch.WithoutFavourite(input, best, Built()), "a plan that built nothing has no favourite");

            var capped = new StrategySpec { Types = new[] { "Rifle", "Cannon", "Flak" } };
            CollectionAssert.AreEqual(new[] { "Cannon", "Flak" }, StrategySearch.WithoutFavourite(input, capped, Built("Rifle", "Rifle", "Cannon")).Types, "a plan with a gun set of its own loses the favourite from that set");
        }
    }
}
