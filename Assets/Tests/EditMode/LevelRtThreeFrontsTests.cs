using System.Collections.Generic;
using Game.Balance;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// S5 level runtime: a map of three fronts in the wave model (<see cref="WaveScriptSpec.ExtraRoads"/>). A wave on
    /// every road walks all three, an even wave deals every kind in thirds, a leaning wave gives one front its share
    /// and the other two the rest alike, the lean takes its runs over all three fronts, and a level of two roads is
    /// dealt as it always was. Pure: no assets, no editor (the same file runs under Tools/LevelRtLab).
    /// </summary>
    public sealed class LevelRtThreeFrontsTests
    {
        private const int SecondRoad = 3;
        private const int ThirdRoad = 4;
        private const int Easy = 0;
        private const int Hard = 2;
        private const int Waves = 24;
        private static readonly BalanceRules Rules = BalanceRules.Default;

        private static Dictionary<string, EnemyStats> Enemies() => new Dictionary<string, EnemyStats>
        {
            ["Ant"] = new EnemyStats { Id = "Ant", Health = 11f, Speed = 1.6f, Reward = 1 },
            ["Dog"] = new EnemyStats { Id = "Dog", Health = 34f, Speed = 1.5f, Reward = 3 },
            ["Tank"] = new EnemyStats { Id = "Tank", Health = 155f, Armor = 405f, Speed = 0.7f, Reward = 20 },
            ["Bat"] = new EnemyStats { Id = "Bat", Health = 40f, Speed = 1.3f, Flies = true, Layer = Layer.Air, Reward = 3 },
            ["Queen"] = new EnemyStats { Id = "Queen", Health = 900f, Speed = 0.55f, IsBoss = true, Reward = 100 },
        };

        // Loose walkers only, so the dealing can be counted body by body; no raids, no boss before the last wave.
        private static WaveScriptSpec Script(int roads) => new WaveScriptSpec
        {
            Key = "T3_" + roads,
            Waves = Waves,
            Budget = 30f,
            FinalBudget = 160f,
            SplitFronts = true,
            ExtraRoads = roads > 2 ? new[] { ThirdRoad } : new int[0],
            FrontGround = roads > 2 ? new[] { 50f, 50f, 50f } : new[] { 50f, 50f },
            Troops = new[]
            {
                new TroopSpec { Enemy = "Ant", Weight = 2f, Interval = 0.6f, Loose = true },
                new TroopSpec { Enemy = "Dog", Weight = 1.5f, Interval = 0.9f, Loose = true },
                new TroopSpec { Enemy = "Tank", FirstWave = 6, Weight = 1f, Interval = 3f, Loose = true },
            },
            Flyer = "Bat",
            Rhythm = "P",
            Bosses = new[] { new BossSpec { Wave = Waves, Enemy = "Queen" } },
        };

        [Test]
        public void TwoRoads_AreCountedAndNamedAsTheyWere()
        {
            WaveScriptSpec two = Script(2);
            Assert.AreEqual(1, WaveGrammar.RoadCount(two, -1));
            Assert.AreEqual(2, WaveGrammar.RoadCount(two, SecondRoad));
            Assert.AreEqual(MainRoads.Both, WaveGrammar.EveryRoad(two, SecondRoad));
            Assert.AreEqual(MainRoads.First, WaveGrammar.EveryRoad(two, -1));
            Assert.AreEqual(WaveLean.Even, WaveLean.EvenOf(2), 0f);
            Assert.AreEqual(WaveLean.Even, WaveLean.EvenOf(1), 0f);
            Assert.AreEqual(MainRoads.All, WaveGrammar.EveryRoad(Script(3), SecondRoad));
            Assert.AreEqual(1f / 3f, WaveLean.EvenOf(3), 1e-6f);
        }

        [Test]
        public void ThreeFronts_EveryWaveWalksAllThreeRoads()
        {
            WaveScriptSpec script = Script(3);
            Dictionary<string, EnemyStats> enemies = Enemies();
            for (int d = 0; d < 4; d++)
            {
                for (int number = 1; number <= Waves; number++)
                {
                    Assert.AreEqual(MainRoads.All, WaveGrammar.RoadsOn(script, enemies, d, number, SecondRoad, Rules), $"difficulty {d} wave {number}");
                    WaveSpec wave = WaveComposer.Compose(script, enemies, d, number, 1f, SecondRoad, Rules);
                    int[] bodies = Bodies(wave);
                    Assert.Greater(bodies[0], 0, $"difficulty {d} wave {number}: the first road");
                    Assert.Greater(bodies[1], 0, $"difficulty {d} wave {number}: the second road");
                    Assert.Greater(bodies[2], 0, $"difficulty {d} wave {number}: the third road");
                    Assert.AreEqual(0, bodies[3], $"difficulty {d} wave {number}: no walker on a path that is no road");
                }
            }
        }

        [Test]
        public void ThreeFronts_AnEvenWave_DealsEveryKindInThirds()
        {
            WaveScriptSpec script = Script(3);
            Dictionary<string, EnemyStats> enemies = Enemies();
            // Easy does not lean (WaveGrammarRules.FrontLean is zero there): every front its share of every kind.
            int even = 0;
            for (int number = 1; number < Waves; number++)
            {
                Assert.IsFalse(WaveGrammar.LeanOn(script, Easy, number, SecondRoad, Rules).Leans, $"wave {number}");
                WaveSpec wave = WaveComposer.Compose(script, enemies, Easy, number, 1f, SecondRoad, Rules);
                if (wave.Surprise != SurpriseKind.None)
                {
                    // A flank is extra bodies down the second road alone, as on a map of two fronts: not the front's dealing.
                    continue;
                }

                even++;
                // The plated troop is left out: past its grace window it closes ranks and a pack is dealt whole.
                foreach (string kind in new[] { "Ant", "Dog" })
                {
                    int[] had = Bodies(wave, kind);
                    int most = System.Math.Max(had[0], System.Math.Max(had[1], had[2]));
                    int least = System.Math.Min(had[0], System.Math.Min(had[1], had[2]));
                    Assert.LessOrEqual(most - least, 1, $"wave {number}: {kind} dealt {had[0]}/{had[1]}/{had[2]}");
                }
            }

            Assert.Greater(even, Waves / 2, "most waves carry no surprise");
        }

        [Test]
        public void ThreeFronts_TheLeanTakesItsRunsOverAllThree_AndTheHeavyFrontGetsItsShare()
        {
            WaveScriptSpec script = Script(3);
            Dictionary<string, EnemyStats> enemies = Enemies();
            float lean = Rules.Grammar.FrontLeanFor(Hard);
            Assert.Greater(lean, 0f, "Hard leans");
            var lanes = new HashSet<int>();
            int leaning = 0;
            int last = -1;
            for (int number = 1; number < Waves; number++)
            {
                WaveLean plan = WaveGrammar.LeanOn(script, Hard, number, SecondRoad, Rules);
                if (!plan.Leans)
                {
                    continue;
                }

                leaning++;
                lanes.Add(plan.Lane);
                Assert.AreEqual(1f / 3f + lean, plan.Share, 1e-4f, $"wave {number}: the even third plus the lean, on fronts of equal ground");
                Assert.AreEqual(last >= 0 && plan.Lane != last, plan.Swing, $"wave {number}: a swing is the first wave on another front");
                last = plan.Lane;

                WaveSpec wave = WaveComposer.Compose(script, enemies, Hard, number, 1f, SecondRoad, Rules);
                int heavyPath = plan.Lane == 0 ? WaveComposer.Road : plan.Lane == 1 ? SecondRoad : ThirdRoad;
                Assert.AreEqual(heavyPath, wave.LeanPath, $"wave {number}: the wave says which road it leans on");
                Assert.AreEqual(plan.Share, wave.LeanShare, 1e-6f, $"wave {number}");
                float[] threat = Threats(wave, enemies);
                float total = threat[0] + threat[1] + threat[2];
                float heavy = threat[plan.Lane] / total;
                // A cluster is dealt whole, so the share is met to within the weight of the heaviest body of the wave.
                float slack = Threat.Of(enemies["Tank"], Rules) / total + 0.02f;
                Assert.AreEqual(plan.Share, heavy, slack, $"wave {number}: the heavy front's share of the wave's threat");
                for (int other = 0; other < 3; other++)
                {
                    if (other != plan.Lane)
                    {
                        Assert.AreEqual((1f - plan.Share) / 2f, threat[other] / total, slack, $"wave {number}: front {other} gets half of the rest");
                    }
                }
            }

            Assert.Greater(leaning, 6, "enough leaning waves to see the runs");
            Assert.AreEqual(3, lanes.Count, "every front has its run");
        }

        [Test]
        public void ThreeFronts_ASmallFrontLeansByItsGround()
        {
            WaveScriptSpec script = Script(3);
            script.FrontGround = new[] { 50f, 50f, 25f };
            float lean = Rules.Grammar.FrontLeanFor(Hard);
            bool seen = false;
            for (int number = 1; number < Waves; number++)
            {
                WaveLean plan = WaveGrammar.LeanOn(script, Hard, number, SecondRoad, Rules);
                if (plan.Leans && plan.Lane == 2)
                {
                    seen = true;
                    Assert.AreEqual(1f / 3f + lean * 0.5f, plan.Share, 1e-4f, $"wave {number}: half the lean on half the ground");
                }
            }

            Assert.IsTrue(seen, "the third front has a run");
        }

        [Test]
        public void ThreeFronts_AWaveTheLevelWritesOntoTwoRoads_LeavesTheThirdEmptyAndDoesNotLean()
        {
            WaveScriptSpec script = Script(3);
            script.RoadPlan = new[] { new RoadSpec { Wave = 9, Roads = MainRoads.Both }, new RoadSpec { Wave = 10, Roads = MainRoads.First | MainRoads.Third } };
            Dictionary<string, EnemyStats> enemies = Enemies();
            WaveSpec nine = WaveComposer.Compose(script, enemies, Hard, 9, 1f, SecondRoad, Rules);
            int[] bodies = Bodies(nine);
            Assert.Greater(bodies[0], 0);
            Assert.Greater(bodies[1], 0);
            Assert.AreEqual(0, bodies[2], "the third road is quiet");
            Assert.AreEqual(-1, nine.LeanPath, "a wave the level wrote does not lean");

            WaveSpec ten = WaveComposer.Compose(script, enemies, Hard, 10, 1f, SecondRoad, Rules);
            bodies = Bodies(ten);
            Assert.Greater(bodies[0], 0);
            Assert.AreEqual(0, bodies[1], "the second road is quiet");
            Assert.Greater(bodies[2], 0);
        }

        [Test]
        public void ThreeRoads_ThatAreNoFronts_TakeTurnsOnTheSideRoads()
        {
            WaveScriptSpec script = Script(3);
            script.SplitFronts = false;
            Dictionary<string, EnemyStats> enemies = Enemies();
            var calm = BalanceRules.Default;
            calm.Grammar.Surprises = false;
            var seen = new HashSet<MainRoads>();
            for (int number = 1; number < Waves; number++)
            {
                MainRoads roads = WaveGrammar.RoadsOn(script, enemies, Easy, number, SecondRoad, calm);
                seen.Add(roads);
                Assert.IsTrue(roads == MainRoads.First || roads == MainRoads.Second || roads == MainRoads.Third || roads == MainRoads.All, $"wave {number}: {roads}");
            }

            Assert.AreEqual(MainRoads.First, WaveGrammar.RoadsOn(script, enemies, Easy, 1, SecondRoad, calm), "the first wave of a level is one road");
            Assert.IsTrue(seen.Contains(MainRoads.Second) && seen.Contains(MainRoads.Third) && seen.Contains(MainRoads.All), "each side road and every road have their waves");
            Assert.AreEqual(MainRoads.All, WaveGrammar.RoadsOn(script, enemies, Easy, Waves, SecondRoad, calm), "the last wave comes down every road");
        }

        [Test]
        public void ABoss_MayWalkInOnTheThirdRoad()
        {
            WaveScriptSpec script = Script(3);
            script.Bosses = new[] { new BossSpec { Wave = Waves, Enemy = "Queen", Routes = new[] { BossRoute.ThirdRoad } } };
            WaveSpec last = WaveComposer.Compose(script, Enemies(), Hard, Waves, 1f, SecondRoad, Rules);
            GroupSpec boss = last.Groups.Find(g => g.Enemy.IsBoss);
            Assert.IsNotNull(boss);
            Assert.AreEqual(ThirdRoad, boss.Path);

            // On a level without a third road the boss keeps to the main gate.
            WaveScriptSpec two = Script(2);
            two.Bosses = script.Bosses;
            Assert.AreEqual(WaveComposer.Road, WaveComposer.Compose(two, Enemies(), Hard, Waves, 1f, SecondRoad, Rules).Groups.Find(g => g.Enemy.IsBoss).Path);
        }

        [Test]
        public void TheLedgersFronts_TakeTheLoadOfThreeRoads()
        {
            // FrontLedger.Loads reads the front of a group from the geometry; three fronts are three entries.
            var roads = new List<RoadInput>
            {
                new RoadInput { PathIndex = WaveComposer.Road, Waypoints = new[] { new Cell(0, 10), new Cell(30, 10) } },
                new RoadInput { PathIndex = SecondRoad, Waypoints = new[] { new Cell(0, 2), new Cell(24, 2), new Cell(24, 10), new Cell(30, 10) } },
                new RoadInput { PathIndex = ThirdRoad, Waypoints = new[] { new Cell(0, 18), new Cell(27, 18), new Cell(27, 10), new Cell(30, 10) } },
            };
            var gates = new List<Cell> { new Cell(12, 10), new Cell(12, 2), new Cell(12, 18) };
            LevelGeometry geometry = LevelGeometry.Build(roads, new List<RoadInput>(), gates, null, new List<Cell>(), 1f);
            geometry.SetFronts(new List<(Cell Gate, int Gates, int[] Paths)>
            {
                (gates[0], 1, new[] { WaveComposer.Road }), (gates[1], 1, new[] { SecondRoad }), (gates[2], 1, new[] { ThirdRoad }),
            });
            Assert.AreEqual(3, geometry.Fronts.Count);
            var load = new WaveLoad { StreamHealth = 600f, BossHealth = 900f };
            load.Groups.Add(new WaveGroup { Count = 10, Health = 10f, Path = WaveComposer.Road });
            load.Groups.Add(new WaveGroup { Count = 20, Health = 10f, Path = SecondRoad });
            load.Groups.Add(new WaveGroup { Count = 30, Health = 10f, Path = ThirdRoad });
            load.Groups.Add(new WaveGroup { Count = 1, Health = 900f, Path = ThirdRoad, IsBoss = true });
            var stream = new float[3];
            var boss = new float[3];
            FrontLedger.Loads(geometry, load, stream, boss);
            Assert.AreEqual(100f, stream[0], 0.01f);
            Assert.AreEqual(200f, stream[1], 0.01f);
            Assert.AreEqual(300f, stream[2], 0.01f);
            Assert.AreEqual(900f, boss[2], 0.01f);
            Assert.AreEqual(0f, boss[0] + boss[1], 0.01f);
            // The defence is as good as its worst front: the third, with half the walkers and the boss.
            float pressure = FrontLedger.GroundPressure(geometry, load, new[] { 100f, 100f, 100f }, new[] { 300f, 300f, 300f });
            Assert.AreEqual(300f / 100f + 900f / 300f, pressure, 0.01f);
        }

        // Walkers through the gates per road (first, second, third) and, last, on any other path.
        private static int[] Bodies(WaveSpec wave, string kind = null)
        {
            var bodies = new int[4];
            foreach (GroupSpec group in wave.Groups)
            {
                if (group.Enemy.Flies || group.Enemy.IsBoss || group.Source != 0 || (kind != null && group.Enemy.Id != kind))
                {
                    continue;
                }

                bodies[group.Path == WaveComposer.Road ? 0 : group.Path == SecondRoad ? 1 : group.Path == ThirdRoad ? 2 : 3] += group.Count;
            }

            return bodies;
        }

        private static float[] Threats(WaveSpec wave, Dictionary<string, EnemyStats> enemies)
        {
            var threat = new float[3];
            foreach (GroupSpec group in wave.Groups)
            {
                if (!group.Enemy.Flies && !group.Enemy.IsBoss && group.Source == 0)
                {
                    threat[group.Path == WaveComposer.Road ? 0 : group.Path == SecondRoad ? 1 : 2] += group.Count * Threat.Of(group.Enemy, Rules);
                }
            }

            return threat;
        }
    }
}
