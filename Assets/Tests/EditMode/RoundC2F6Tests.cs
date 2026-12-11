using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Game.Balance;
using Game.Combat;
using Game.Core;
using Game.Editor;
using Game.Enemies;
using Game.Hero;
using Game.Levels;
using Game.Platform;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Tests
{
    /// <summary>
    /// Round C2-F6 and C2-F5b. Sinkholes: field entrances that open at a given wave, shut and hidden until three waves of
    /// warning, never drawn before they open, checked by the layout rules and the level validator, and counted as a front
    /// of their own behind a gate. Charged Slash: the charge curve, the arc, the press that becomes a tap or a charge,
    /// the hero's charge and release, the button's bindings and the round's data.
    /// </summary>
    public sealed class RoundC2F6Tests
    {
        private const string InputPath = "Assets/_Project/Settings/Input/GameInput.inputactions";
        private const string HeroAbility1 = "HeroAbility1";
        private const string AbilityFolder = "Assets/_Project/Data/Hero/Abilities";
        private const string PerkPath = "Assets/_Project/Data/Hero/Perks/Perk_ChargedSlash.asset";
        private const string HeroPath = "Assets/_Project/Data/Hero/Commander.asset";
        private const string LevelPath = "Assets/_Project/Data/Levels/Level_C2_01.asset";
        private const int OpensAt = 6;
        private const float NestDelay = 4f;
        private const float Step = 0.05f;
        private const float Tolerance = 1e-4f;

        private readonly List<Object> _created = new List<Object>();

        private sealed class Target : ITargetable
        {
            public Vector3 Position { get; set; }

            public TargetLayers Layer { get; set; } = TargetLayers.Ground;

            public float DistanceToGoal => 0f;

            public bool IsAlive => true;

            public float Taken { get; private set; }

            public void TakeDamage(float amount) => Taken += amount;

            public void ApplySlow(float speedFactor, float seconds)
            {
            }
        }

        private sealed class Guarded : IGuardable
        {
            public Vector3 Position { get; set; }

            public IDamageGuard Guard { get; set; }

            public bool CanRestore => false;

            public void Restore(float fraction)
            {
            }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        private T Made<T>(T thing) where T : Object
        {
            _created.Add(thing);
            return thing;
        }

        // ---- sinkholes: the nest data ----------------------------------------------------------------------------------

        [Test]
        public void ASinkhole_IsShutUntilItsWave_AndWarnsTheThreeWavesBefore()
        {
            var plain = new ElementNest { OpensAtWave = 0 };
            var first = new ElementNest { OpensAtWave = 1 };
            var sinkhole = new ElementNest { OpensAtWave = OpensAt };

            Assert.IsFalse(plain.IsSinkhole);
            Assert.IsFalse(first.IsSinkhole, "a nest open from the first wave is a nest");
            Assert.IsTrue(plain.OpenOn(1) && first.OpenOn(1));
            Assert.AreEqual(0, plain.WarningOn(1));
            Assert.IsTrue(sinkhole.IsSinkhole);
            Assert.IsFalse(sinkhole.OpenOn(OpensAt - 1));
            Assert.IsTrue(sinkhole.OpenOn(OpensAt));
            Assert.IsTrue(sinkhole.OpenOn(OpensAt + 4), "open for good");

            int[] expected = { 0, 0, 3, 2, 1, 0, 0 };
            for (int wave = 1; wave <= OpensAt + 1; wave++)
            {
                Assert.AreEqual(expected[wave - 1], sinkhole.WarningOn(wave), $"wave {wave}");
            }
        }

        [Test]
        public void TheRulesShareOneWarning_TheRouteWindowsThreeWaves()
        {
            Assert.AreEqual(3, RouteWindow.DefaultWarnWaves);
            Assert.AreEqual(RouteWindow.DefaultWarnWaves, ElementNest.WarnWaves);
            Assert.AreEqual(ElementNest.WarnWaves, LayoutChecks.SinkholeWarnWaves, "Game.Balance keeps its own copy");
            Assert.AreEqual(ElementNest.FirstSinkholeWave, LayoutChecks.MinSinkholeWave);
            Assert.AreEqual(5, ElementNest.FirstSinkholeWave, "a quiet first wave, then the whole warning");
        }

        // ---- sinkholes: the draw and the origins --------------------------------------------------------------------

        private EnemyDefinition Stone()
        {
            EnemyDefinition stone = Made(ScriptableObject.CreateInstance<EnemyDefinition>());
            var so = new SerializedObject(stone);
            so.FindProperty("_element").enumValueIndex = (int)Element.Stone;
            so.ApplyModifiedPropertiesWithoutUndo();
            return stone;
        }

        private static ElementNest[] StoneNests() => new[]
        {
            new ElementNest { Cell = new Vector2Int(2, 2), Element = Element.Stone },
            new ElementNest { Cell = new Vector2Int(9, 9), Element = Element.Stone, OpensAtWave = OpensAt },
        };

        private static WaveDefinition NestWave(EnemyDefinition enemy, int nest) => new WaveDefinition(new[]
        {
            new SpawnGroup { Enemy = enemy, Count = 3, Interval = 1f, Delay = NestDelay, Source = SpawnSource.Nest, Nest = nest },
        });

        [Test]
        public void TheDraw_NeverSendsACreatureThroughASinkholeBeforeItOpens()
        {
            EnemyDefinition stone = Stone();
            DifficultyProfile difficulty = Made(ScriptableObject.CreateInstance<DifficultyProfile>());
            ElementNest[] nests = StoneNests();
            for (int seed = 0; seed < 16; seed++)
            {
                NestAssignment early = NestAssignment.Draw(NestWave(stone, 0), difficulty, nests, new System.Random(seed), OpensAt - 1);
                for (int k = 0; k < early.CountOf(0); k++)
                {
                    Assert.AreEqual(0, early.NestOf(0, k), $"seed {seed}: the sinkhole is still shut");
                }
            }

            NestAssignment authoredEarly = NestAssignment.Draw(NestWave(stone, 2), difficulty, nests, new System.Random(1), OpensAt - 1);
            Assert.AreEqual(0, authoredEarly.NestOf(0, 0), "a group written for it before it opens falls back on the open nest");
            NestAssignment authored = NestAssignment.Draw(NestWave(stone, 2), difficulty, nests, new System.Random(1), OpensAt);
            for (int k = 0; k < authored.CountOf(0); k++)
            {
                Assert.AreEqual(1, authored.NestOf(0, k), "from its wave on the sinkhole takes the group written for it");
            }
        }

        private OriginDirector SinkholeDirector(EnemyDefinition stone, DifficultyProfile difficulty, out WaveDefinition[] waves)
        {
            waves = new WaveDefinition[OpensAt + 1];
            var assignments = new List<NestAssignment>();
            for (int w = 0; w < waves.Length; w++)
            {
                waves[w] = NestWave(stone, w + 1 >= OpensAt ? 2 : 1);
                assignments.Add(NestAssignment.Draw(waves[w], difficulty, StoneNests(), new System.Random(w), w + 1));
            }

            return new OriginDirector(2, assignments, new OriginTiming(2.5f, 1.8f, 2.53f, 3.2f), StoneNests());
        }

        [Test]
        public void TheOrigin_StaysClosedAndUnseen_IsMarkedOnItsWarning_AndBurstsOpenOnItsWave()
        {
            EnemyDefinition stone = Stone();
            DifficultyProfile difficulty = Made(ScriptableObject.CreateInstance<DifficultyProfile>());
            OriginDirector director = SinkholeDirector(stone, difficulty, out WaveDefinition[] waves);
            var signals = new List<(int Origin, OriginSignal Signal)>();
            director.Signalled += (origin, signal) => signals.Add((origin, signal));

            Assert.IsTrue(director.IsSinkhole(1));
            Assert.IsFalse(director.IsSinkhole(0));
            Assert.AreEqual(OriginState.Marked, director.StateOf(0), "the plain nest is used from the first wave");
            Assert.AreEqual(OriginState.Closed, director.StateOf(1), "nothing shows of the sinkhole yet");
            Assert.AreEqual(0, director.Countdown);

            int[] warning = { 0, 0, 3, 2, 1, 0, 0 };
            for (int w = 0; w < waves.Length; w++)
            {
                signals.Clear();
                director.BeginWave(w, new WaveScheduler(waves[w], difficulty));
                int number = w + 1;
                Assert.AreEqual(warning[w], director.WarningOf(1), $"wave {number}");
                Assert.AreEqual(warning[w], director.Countdown, $"wave {number}: the HUD's count");
                bool warns = warning[w] > 0;
                Assert.AreEqual(warns, signals.Contains((1, OriginSignal.Warned)), $"wave {number}: a warning every wave of it");
                if (warns)
                {
                    Assert.AreEqual(OriginState.Marked, director.StateOf(1), $"wave {number}: the cracks show");
                    Assert.AreEqual(1f - (warning[w] - 1) / 3f, director.Nearness(1), Tolerance, $"wave {number}: the view builds up");
                }
                else if (number < OpensAt)
                {
                    Assert.AreEqual(OriginState.Closed, director.StateOf(1), $"wave {number}");
                    Assert.AreEqual(0f, director.Nearness(1));
                }

                if (number == OpensAt - ElementNest.WarnWaves)
                {
                    Assert.IsTrue(signals.Contains((1, OriginSignal.StateChanged)), "closed to marked is a change the view hears");
                }

                bool burst = Run(director, NestDelay + 1f, signals);
                Assert.AreEqual(number == OpensAt, burst, $"wave {number}: the ground bursts on its wave, once");
            }

            Assert.AreEqual(OriginState.Open, director.StateOf(1), "open for good");
        }

        // Runs the director's clock, letting every due creature out; true when the sinkhole burst.
        private static bool Run(OriginDirector director, float seconds, List<(int Origin, OriginSignal Signal)> signals)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                director.Advance(Step);
            }

            return signals.Contains((1, OriginSignal.Burst));
        }

        [Test]
        public void ASinkholeNoWaveUses_NeverWarns()
        {
            DifficultyProfile difficulty = Made(ScriptableObject.CreateInstance<DifficultyProfile>());
            var walker = Made(ScriptableObject.CreateInstance<EnemyDefinition>());
            var gateOnly = new WaveDefinition(new[] { new SpawnGroup { Enemy = walker, Count = 2, Interval = 1f, Source = SpawnSource.Gate } });
            var assignments = new List<NestAssignment>();
            for (int w = 0; w < OpensAt; w++)
            {
                assignments.Add(NestAssignment.Draw(gateOnly, difficulty, StoneNests(), new System.Random(w), w + 1));
            }

            var director = new OriginDirector(2, assignments, new OriginTiming(2.5f, 1.8f, 2.53f, 3.2f), StoneNests());
            for (int w = 0; w < OpensAt; w++)
            {
                director.BeginWave(w, new WaveScheduler(gateOnly, difficulty));
                Assert.AreEqual(0, director.Countdown);
                Assert.AreEqual(OriginState.Closed, director.StateOf(1));
            }
        }

        // ---- sinkholes: fronts --------------------------------------------------------------------------------------

        private static List<Cell> StraightWalk(int length)
        {
            var walk = new List<Cell>();
            for (int x = 0; x < length; x++)
            {
                walk.Add(new Cell(x, 5));
            }

            return walk;
        }

        [Test]
        public void ASinkholeBehindAGate_IsAFrontOfItsOwn_SharedByThoseBehindTheSameGates()
        {
            List<Cell> walk = StraightWalk(30);
            var gates = new List<Cell> { new Cell(10, 6), new Cell(20, 4), new Cell(15, 15) };
            var sinkholes = new List<Cell> { new Cell(5, 8), new Cell(14, 8), new Cell(16, 2), new Cell(25, 8) };

            List<SinkholeFront> fronts = FrontLedger.SinkholeFronts(walk, gates, sinkholes);

            Assert.AreEqual(2, fronts.Count, "in front of every gate: none; behind the first: one for two sinkholes; behind both: one");
            Assert.AreEqual(1, fronts[0].GatesPassed);
            Assert.AreEqual(1, fronts[0].GatesAhead, "the gate off the road is no gate of the main road");
            Assert.AreEqual(new Cell(20, 4), fronts[0].Gate.Value, "held by the next gate down the road");
            Assert.AreEqual(14, fronts[0].Join);
            CollectionAssert.AreEqual(new[] { 1, 2 }, fronts[0].Sinkholes);
            Assert.AreEqual(2, fronts[1].GatesPassed);
            Assert.AreEqual(0, fronts[1].GatesAhead);
            Assert.IsFalse(fronts[1].Gate.HasValue, "behind the last gate nothing holds it but the base");
            CollectionAssert.AreEqual(new[] { 3 }, fronts[1].Sinkholes);

            Assert.IsEmpty(FrontLedger.SinkholeFronts(walk, gates, new List<Cell> { new Cell(3, 3) }));
            Assert.IsEmpty(FrontLedger.SinkholeFronts(new List<Cell>(), gates, sinkholes));
        }

        // ---- sinkholes: the layout rules ------------------------------------------------------------------------------

        private static LayoutSpec Spec()
        {
            return new LayoutSpec
            {
                Key = "Test_Sinkhole",
                Template = RoadTemplate.Serpentine,
                Seed = 3,
                Width = 40,
                Height = 22,
                Legs = 3,
                Gates = 4,
                MaxFronts = 4,
                Terrain = new[] { new TerrainShare("Water", 0.05f) },
                Nests = new[] { new NestCount("Water", 1) },
            };
        }

        private static RoadLayout Passing(LayoutSpec spec)
        {
            for (int attempt = 0; attempt < RoadGenerator.Attempts; attempt++)
            {
                RoadLayout layout = RoadGenerator.Build(spec, attempt);
                if (LayoutChecks.Check(layout, spec, BalanceRules.Default).Count == 0)
                {
                    return layout;
                }
            }

            Assert.Fail("no passing layout for the test spec");
            return null;
        }

        private static List<string> SinkholeErrors(RoadLayout layout, LayoutSpec spec)
        {
            return LayoutChecks.Check(layout, spec, BalanceRules.Default).FindAll(e => e.Contains("sinkhole") || e.Contains("ground fronts"));
        }

        // A cell three cells beside the main road, between its first and last gate, where a sinkhole passes every rule.
        private static Cell FairSinkhole(RoadLayout layout, LayoutSpec spec)
        {
            List<Cell> walk = LayoutGeometry.Walk(layout.Road);
            int from = walk.Count / 4;
            int to = walk.Count * 3 / 4;
            for (int i = from; i < to; i++)
            {
                foreach (Cell offset in new[] { new Cell(0, 3), new Cell(0, -3), new Cell(3, 0), new Cell(-3, 0) })
                {
                    var cell = new Cell(walk[i].X + offset.X, walk[i].Y + offset.Y);
                    layout.Sinkholes.Add(new LayoutSinkhole(cell, "Sand", LayoutChecks.MinSinkholeWave));
                    bool fair = SinkholeErrors(layout, spec).Count == 0 && LayoutChecks.SinkholeFronts(layout).Count == 1;
                    layout.Sinkholes.Clear();
                    if (fair)
                    {
                        return cell;
                    }
                }
            }

            Assert.Fail("no fair sinkhole cell beside the road");
            return default;
        }

        [Test]
        public void TheLayoutRules_PassAFairSinkhole_AndNameEveryBrokenRule()
        {
            LayoutSpec spec = Spec();
            RoadLayout layout = Passing(spec);
            Cell fair = FairSinkhole(layout, spec);
            List<Cell> walk = LayoutGeometry.Walk(layout.Road);

            Assert.That(Broken(layout, spec, new LayoutSinkhole(fair, "Sand", LayoutChecks.MinSinkholeWave)), Is.Empty);
            StringAssert.Contains("before wave 5", Broken(layout, spec, new LayoutSinkhole(fair, "Sand", LayoutChecks.MinSinkholeWave - 1)));
            StringAssert.Contains("lies on the road", Broken(layout, spec, new LayoutSinkhole(walk[walk.Count / 2], "Sand", 8)));
            StringAssert.Contains("off the grid", Broken(layout, spec, new LayoutSinkhole(new Cell(-1, 3), "Sand", 8)));
            StringAssert.Contains("next to the base", Broken(layout, spec, new LayoutSinkhole(new Cell(layout.Base.X, layout.Base.Y + (layout.Base.Y + 2 < layout.Height ? 2 : -2)), "Sand", 8)));
            StringAssert.Contains($"more than {LayoutChecks.SinkholeRoadReach} cells from the road", Broken(layout, spec, new LayoutSinkhole(Farthest(layout, walk), "Sand", 8)));
            StringAssert.Contains("behind its last gate", Broken(layout, spec, new LayoutSinkhole(BehindLastGate(layout, walk), "Sand", 8)));

            layout.Nests.Add(new LayoutNest(new Cell(fair.X + 1, fair.Y), "Water"));
            StringAssert.Contains("of the Water nest", Broken(layout, spec, new LayoutSinkhole(fair, "Sand", 8)));
            layout.Nests.RemoveAt(layout.Nests.Count - 1);

            layout.Sinkholes.Add(new LayoutSinkhole(fair, "Sand", 8));
            StringAssert.Contains("of the sinkhole at", Broken(layout, spec, new LayoutSinkhole(new Cell(fair.X + 1, fair.Y), "Sand", 8)));
            layout.Sinkholes.Clear();

            layout.Terrain.Add(new LayoutPatch(fair, LayoutTerrain.Water));
            StringAssert.Contains("not on plain ground", Broken(layout, spec, new LayoutSinkhole(fair, "Sand", 8)));
        }

        // The sinkhole's own errors on the layout, as one text; the sinkhole is taken off again.
        private static string Broken(RoadLayout layout, LayoutSpec spec, LayoutSinkhole sinkhole)
        {
            layout.Sinkholes.Add(sinkhole);
            List<string> errors = SinkholeErrors(layout, spec);
            layout.Sinkholes.RemoveAt(layout.Sinkholes.Count - 1);
            return string.Join("\n", errors);
        }

        private static Cell Farthest(RoadLayout layout, List<Cell> walk)
        {
            var best = new Cell(0, 0);
            int far = -1;
            for (int x = 0; x < layout.Width; x++)
            {
                for (int y = 0; y < layout.Height; y++)
                {
                    LayoutGeometry.Nearest(walk, new Cell(x, y), out int distance);
                    if (distance > far)
                    {
                        far = distance;
                        best = new Cell(x, y);
                    }
                }
            }

            Assert.Greater(far, LayoutChecks.SinkholeRoadReach * LayoutChecks.SinkholeRoadReach, "the map has ground far from the road");
            return best;
        }

        // The road cell just past its last gate: whatever comes out there has no gate ahead of it.
        private static Cell BehindLastGate(RoadLayout layout, List<Cell> walk)
        {
            int last = -1;
            foreach (Cell gate in layout.Gates)
            {
                last = System.Math.Max(last, LayoutGeometry.Nearest(walk, gate, out _));
            }

            return walk[System.Math.Min(walk.Count - 1, last + 1)];
        }

        [Test]
        public void ASinkholeBehindAGate_CountsAsAFront_AgainstTheTempo()
        {
            LayoutSpec spec = Spec();
            RoadLayout layout = Passing(spec);
            Cell fair = FairSinkhole(layout, spec);
            spec.MaxFronts = Fronts(layout, spec);

            layout.Sinkholes.Add(new LayoutSinkhole(fair, "Sand", 8));
            Assert.AreEqual(1, LayoutChecks.SinkholeFronts(layout).Count);
            StringAssert.Contains($"{spec.MaxFronts + 1} ground fronts", string.Join("\n", LayoutChecks.Check(layout, spec, BalanceRules.Default)));
            spec.MaxFronts++;
            Assert.IsFalse(LayoutChecks.Check(layout, spec, BalanceRules.Default).Exists(e => e.Contains("ground fronts")), "one more front allowed: passes");
        }

        // The fewest fronts the layout passes with, without sinkholes.
        private static int Fronts(RoadLayout layout, LayoutSpec spec)
        {
            for (int fronts = 1; fronts <= 4; fronts++)
            {
                spec.MaxFronts = fronts;
                if (!LayoutChecks.Check(layout, spec, BalanceRules.Default).Exists(e => e.Contains("ground fronts")))
                {
                    return fronts;
                }
            }

            Assert.Fail("the layout has more than four fronts");
            return 0;
        }

        [Test]
        public void TheGenerator_PlacesTheSpecsSinkholes_AndKeepsTheirCellsFree()
        {
            LayoutSpec spec = Spec();
            Cell fair = FairSinkhole(Passing(spec), spec);
            spec.Sinkholes = new[] { new LayoutSinkhole(fair, "Sand", 7) };
            for (int attempt = 0; attempt < 4; attempt++)
            {
                RoadLayout layout = RoadGenerator.Build(spec, attempt);
                Assert.AreEqual(1, layout.Sinkholes.Count, $"attempt {attempt}");
                Assert.AreEqual(7, layout.Sinkholes[0].OpensAtWave);
                Assert.AreEqual("Sand", layout.Sinkholes[0].Element);
                Assert.IsFalse(layout.Terrain.Exists(p => p.Cell.Equals(layout.Sinkholes[0].Cell)), "no terrain on its cell");
                Assert.IsFalse(layout.Nests.Exists(n => n.Cell.Equals(layout.Sinkholes[0].Cell)), "no nest on its cell");
            }
        }

        // ---- sinkholes: the level validator ---------------------------------------------------------------------------

        [Test]
        public void TheValidator_WantsASinkholeOnPlainGround_AfterItsWarning_AndWithinEveryDifficultysWaves()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            Assert.IsNotNull(level);
            Vector2Int ground = GroundBeside(level, level.MainRoad.Length / 2, 1);

            StringAssert.Contains("opens at wave 2", SinkholeErrors(level, ground, 2));
            StringAssert.Contains("after the last wave", SinkholeErrors(level, ground, 999));
            Assert.IsEmpty(SinkholeErrors(level, ground, ElementNest.FirstSinkholeWave), "a fair sinkhole passes, past the nests' 60 % too");
            Vector2Int last = GroundBeside(level, level.MainRoad.Length - 1, -1);
            StringAssert.Contains("behind its last gate", SinkholeErrors(level, last, ElementNest.FirstSinkholeWave), "beside the base");
        }

        private string SinkholeErrors(LevelDefinition level, Vector2Int cell, int opensAt)
        {
            LevelDefinition copy = Made(Object.Instantiate(level));
            var so = new SerializedObject(copy);
            SerializedProperty nests = so.FindProperty("_nests");
            nests.arraySize++;
            SerializedProperty nest = nests.GetArrayElementAtIndex(nests.arraySize - 1);
            nest.FindPropertyRelative("Cell").vector2IntValue = cell;
            nest.FindPropertyRelative("Element").enumValueIndex = (int)Element.Sand;
            nest.FindPropertyRelative("OpensAtWave").intValue = opensAt;
            so.ApplyModifiedPropertiesWithoutUndo();
            var errors = new List<string>();
            LevelValidator.Validate(copy, errors);
            return string.Join("\n", errors.FindAll(e => e.Contains("sinkhole")));
        }

        // A plain ground cell three cells beside the level's main road, from a waypoint on in one direction.
        private static Vector2Int GroundBeside(LevelDefinition level, int from, int direction)
        {
            Vector2Int[] road = level.MainRoad;
            for (int i = from; i >= 0 && i < road.Length; i += direction)
            {
                foreach (Vector2Int offset in new[] { new Vector2Int(0, 3), new Vector2Int(0, -3), new Vector2Int(3, 0), new Vector2Int(-3, 0) })
                {
                    Vector2Int cell = road[i] + offset;
                    if (level.Grid.Contains(cell) && !level.Road.IsRoad(cell) && level.Terrain.KindAt(cell) == TerrainKind.Ground)
                    {
                        return cell;
                    }
                }
            }

            Assert.Fail("no plain ground beside the road");
            return default;
        }

        // ---- Charged Slash: the numbers -------------------------------------------------------------------------------

        private HeroAbilityDefinition Slash(float damage = 150f, float radius = 2.6f, float arc = 160f)
        {
            HeroAbilityDefinition ability = Made(HeroAbilityTests.CreateAbility(HeroAbilityKind.ChargedSlash, 15f, 0, damage, radius));
            var so = new SerializedObject(ability);
            so.FindProperty("_targets").intValue = (int)TargetLayers.Ground;
            so.FindProperty("_holdSeconds").floatValue = 0.3f;
            so.FindProperty("_chargeSeconds").floatValue = 1.2f;
            so.FindProperty("_minChargeShare").floatValue = 0.35f;
            so.FindProperty("_arcDegrees").floatValue = arc;
            so.ApplyModifiedPropertiesWithoutUndo();
            return ability;
        }

        [Test]
        public void TheCharge_ClimbsEvenly_FromItsFloorToTheFullBlow_AndNoFurther()
        {
            HeroAbilityDefinition slash = Slash();
            Assert.AreEqual(0f, ChargedSlash.Share(slash, 0f), Tolerance);
            Assert.AreEqual(0.5f, ChargedSlash.Share(slash, 0.6f), Tolerance);
            Assert.AreEqual(1f, ChargedSlash.Share(slash, 1.2f), Tolerance);
            Assert.AreEqual(1f, ChargedSlash.Share(slash, 9f), Tolerance, "holding on gives nothing more");

            Assert.AreEqual(52.5f, ChargedSlash.DamageAt(slash, 0f), Tolerance, "a blow let go at once: 35 %");
            Assert.AreEqual(101.25f, ChargedSlash.DamageAt(slash, 0.5f), Tolerance);
            Assert.AreEqual(150f, ChargedSlash.DamageAt(slash, 1f), Tolerance);
            Assert.AreEqual(150f, ChargedSlash.DamageAt(slash, 2f), Tolerance);
            Assert.IsNull(slash.Problem(), "no problem");

            var so = new SerializedObject(slash);
            so.FindProperty("_chargeSeconds").floatValue = 0f;
            so.ApplyModifiedPropertiesWithoutUndo();
            StringAssert.Contains("charge time", slash.Problem());
        }

        [Test]
        public void TheArc_IsCentredOnHisFacing_OnTheGroundPlane()
        {
            Vector3 from = Vector3.zero;
            Vector3 facing = Vector3.right;
            Assert.IsTrue(ChargedSlash.InArc(from, facing, new Vector3(2f, 3f, 0f), 160f), "straight ahead, height ignored");
            Assert.IsTrue(ChargedSlash.InArc(from, facing, Quaternion.Euler(0f, 79f, 0f) * Vector3.right, 160f));
            Assert.IsFalse(ChargedSlash.InArc(from, facing, Quaternion.Euler(0f, 81f, 0f) * Vector3.right, 160f));
            Assert.IsFalse(ChargedSlash.InArc(from, facing, Vector3.left, 160f), "behind him");
            Assert.IsTrue(ChargedSlash.InArc(from, facing, Vector3.zero, 160f), "on his feet");
            Assert.IsTrue(ChargedSlash.InArc(from, facing, Vector3.left, 360f), "all round");
        }

        // ---- Charged Slash: the press --------------------------------------------------------------------------------

        [Test]
        public void APress_ShorterThanTheHold_IsATap_ALongerOneCharges_AndItsReleaseStrikes()
        {
            var hold = new HeroAbilityHold();
            Assert.AreEqual(HeroAbilityHoldStep.None, hold.Step(true, 1f, 0.3f), "nothing followed");

            hold.Press(0);
            Assert.AreEqual(HeroAbilityHoldStep.None, hold.Step(true, 0.2f, 0.3f));
            Assert.AreEqual(HeroAbilityHoldStep.Tap, hold.Step(false, 0.02f, 0.3f));
            Assert.IsFalse(hold.Active);

            hold.Press(0);
            hold.Press(1);
            Assert.AreEqual(0, hold.Slot, "a second button while one is followed is ignored");
            Assert.AreEqual(HeroAbilityHoldStep.None, hold.Step(true, 0.2f, 0.3f));
            Assert.AreEqual(HeroAbilityHoldStep.StartCharge, hold.Step(true, 0.2f, 0.3f));
            Assert.IsTrue(hold.Charging);
            Assert.AreEqual(HeroAbilityHoldStep.None, hold.Step(true, 2f, 0.3f), "the charge starts once");
            Assert.AreEqual(HeroAbilityHoldStep.Release, hold.Step(false, 0.02f, 0.3f));
            Assert.IsFalse(hold.Active);

            hold.Press(0);
            hold.Cancel();
            Assert.AreEqual(HeroAbilityHoldStep.None, hold.Step(false, 0.02f, 0.3f), "a cancelled press gives nothing");
        }

        // ---- Charged Slash: the hero ----------------------------------------------------------------------------------

        private Commander Hero(HeroAbilityDefinition slash, HeroPerkDefinition perk, bool owned, TargetRegistry targets)
        {
            HeroAbilityDefinition shockwave = Made(HeroAbilityTests.CreateAbility(HeroAbilityKind.Shockwave, 20f, 0, 40f, 3.2f));
            var button = new SerializedObject(shockwave);
            button.FindProperty("_held").objectReferenceValue = slash;
            button.ApplyModifiedPropertiesWithoutUndo();
            var gated = new SerializedObject(slash);
            gated.FindProperty("_requiresPerk").objectReferenceValue = perk;
            gated.ApplyModifiedPropertiesWithoutUndo();

            HeroDefinition definition = Made(ScriptableObject.CreateInstance<HeroDefinition>());
            var so = new SerializedObject(definition);
            so.FindProperty("_weapon").objectReferenceValue = Made(ScriptableObject.CreateInstance<HeroWeaponDefinition>());
            SerializedProperty slots = so.FindProperty("_abilities");
            slots.arraySize = 1;
            slots.GetArrayElementAtIndex(0).objectReferenceValue = shockwave;
            so.ApplyModifiedPropertiesWithoutUndo();

            Commander hero = Made(new GameObject("Hero")).AddComponent<Commander>();
            var posts = new List<HeroPost> { new HeroPost(new Guarded(), Vector3.zero, Vector3.right) };
            hero.Initialize(definition, targets, posts, 0, PlayerModifiers.None, owned ? new[] { perk } : new HeroPerkDefinition[0]);
            return hero;
        }

        [Test]
        public void WithoutThePerk_TheButtonOnlyTaps()
        {
            HeroPerkDefinition perk = Made(ScriptableObject.CreateInstance<HeroPerkDefinition>());
            Commander hero = Hero(Slash(), perk, false, new TargetRegistry());
            Assert.IsNull(hero.HeldAt(0));
            Assert.IsFalse(hero.CanCharge(0));
            Assert.IsFalse(hero.BeginCharge(0));
        }

        [Test]
        public void TheHero_ChargesAndStrikesTheGroundBeforeHim_AndTheShockwaveStaysReady()
        {
            HeroPerkDefinition perk = Made(ScriptableObject.CreateInstance<HeroPerkDefinition>());
            var targets = new TargetRegistry();
            Commander hero = Hero(Slash(), perk, true, targets);
            var ahead = new Target { Position = new Vector3(1.5f, 0f, 0.5f) };
            var behind = new Target { Position = new Vector3(-1.5f, 0f, 0f) };
            var flyer = new Target { Position = new Vector3(1f, 0f, 0f), Layer = TargetLayers.Air };
            var far = new Target { Position = new Vector3(4f, 0f, 0f) };
            targets.Add(ahead);
            targets.Add(behind);
            targets.Add(flyer);
            targets.Add(far);
            var released = new List<(float Share, int Struck)>();
            int started = 0;
            hero.ChargeStarted += ability => started++;
            hero.ChargeReleased += (ability, share, struck) => released.Add((share, struck));

            Assert.IsNotNull(hero.HeldAt(0));
            Assert.IsTrue(hero.BeginCharge(0));
            Assert.AreEqual(1, started);
            Assert.IsTrue(hero.IsCharging);
            Assert.IsFalse(hero.BeginCharge(0), "one charge at a time");
            Assert.IsTrue(hero.ReleaseCharge());

            Assert.AreEqual(52.5f, ahead.Taken, Tolerance, "a blow let go at once");
            Assert.AreEqual(0f, behind.Taken, "behind him");
            Assert.AreEqual(0f, flyer.Taken, "the blade never reaches the sky");
            Assert.AreEqual(0f, far.Taken, "out of reach");
            Assert.AreEqual((0f, 1), released[0]);
            Assert.IsFalse(hero.IsCharging);
            Assert.IsFalse(hero.CanCharge(0), "the blow cools down");
            Assert.IsTrue(hero.CanUse(0), "the Shockwave keeps its own readiness");
            Assert.IsFalse(hero.ReleaseCharge(), "nothing charging");
        }

        [Test]
        public void AFullCharge_StrikesTheWholeBlow_AndACancelledOne_KeepsItReady()
        {
            HeroPerkDefinition perk = Made(ScriptableObject.CreateInstance<HeroPerkDefinition>());
            var targets = new TargetRegistry();
            Commander hero = Hero(Slash(), perk, true, targets);
            var ahead = new Target { Position = new Vector3(2f, 0f, 0f) };
            targets.Add(ahead);
            int cancelled = 0;
            hero.ChargeCancelled += () => cancelled++;

            Assert.IsTrue(hero.BeginCharge(0));
            hero.CancelCharge();
            Assert.AreEqual(1, cancelled);
            Assert.AreEqual(0f, ahead.Taken);
            Assert.IsTrue(hero.CanCharge(0), "a cancelled charge costs nothing");

            Assert.IsTrue(hero.BeginCharge(0));
            typeof(Commander).GetField("_chargeSeconds", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(hero, 5f);
            Assert.AreEqual(1f, hero.ChargeShare, Tolerance);
            Assert.IsTrue(hero.ReleaseCharge());
            Assert.AreEqual(150f, ahead.Taken, Tolerance);
        }

        // ---- Charged Slash: the button -------------------------------------------------------------------------------

        [Test]
        public void TheShockwaveButton_IsHeldOnTheKeyAndTheTrigger_ByTheSameAction()
        {
            InputActionAsset asset = InputActionAsset.FromJson(File.ReadAllText(InputPath));
            try
            {
                InputAction action = asset.FindActionMap("Gameplay", true).FindAction(HeroAbility1, true);
                Assert.AreEqual(InputActionType.Button, action.type, "IsPressed follows the button while it is down");
                var paths = new List<string>();
                foreach (InputBinding binding in action.bindings)
                {
                    Assert.IsTrue(string.IsNullOrEmpty(binding.interactions), binding.path + ": a hold interaction would hide the press until it fires");
                    paths.Add(binding.path);
                }

                CollectionAssert.Contains(paths, "<Keyboard>/f", "keyboard and mouse play");
                CollectionAssert.Contains(paths, "<Gamepad>/leftTrigger", "the pad");
                Assert.IsTrue(string.IsNullOrEmpty(action.interactions));

                var provider = new InputSystemProvider(asset, null, null);
                Assert.AreEqual("<Keyboard>/f", provider.ControlPath(GameAction.HeroAbility1, InputDeviceKind.KeyboardMouse));
                Assert.AreEqual("<Gamepad>/leftTrigger", provider.ControlPath(GameAction.HeroAbility1, InputDeviceKind.Gamepad));
                Assert.IsFalse(provider.HeroAbilityHeld(0), "nothing pressed");
                Assert.IsFalse(provider.HeroAbilityHeld(7), "no such slot");
                provider.Dispose();
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }

            IInputProvider fake = new FakeInputProvider();
            Assert.IsFalse(fake.HeroAbilityHeld(0), "a provider without a hold never holds");
        }

        // ---- the round's data ---------------------------------------------------------------------------------------

        [Test]
        public void TheData_HoldsTheSlashOnTheShockwavesButton_BehindItsBladePerk()
        {
            var slash = AssetDatabase.LoadAssetAtPath<HeroAbilityDefinition>($"{AbilityFolder}/{ProjectGenerator.ChargedSlashAbilityId}.asset");
            var shockwave = AssetDatabase.LoadAssetAtPath<HeroAbilityDefinition>($"{AbilityFolder}/Ability_Shockwave.asset");
            var perk = AssetDatabase.LoadAssetAtPath<HeroPerkDefinition>(PerkPath);
            var hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(HeroPath);
            Assert.IsNotNull(slash);
            Assert.IsNotNull(perk);

            Assert.AreEqual(HeroAbilityKind.ChargedSlash, slash.Kind);
            Assert.AreEqual(3, (int)HeroAbilityKind.ChargedSlash, "appended, the stored kinds keep their numbers");
            Assert.AreEqual(ProjectGenerator.ChargedSlashDamage, slash.Damage);
            Assert.AreEqual(ProjectGenerator.ChargedSlashRadius, slash.Radius);
            Assert.AreEqual(ProjectGenerator.ChargedSlashArc, slash.ArcDegrees);
            Assert.AreEqual(ProjectGenerator.ChargedSlashCooldown, slash.Cooldown);
            Assert.AreEqual(ProjectGenerator.ChargedSlashHoldSeconds, slash.HoldSeconds);
            Assert.AreEqual(ProjectGenerator.ChargedSlashChargeSeconds, slash.ChargeSeconds);
            Assert.AreEqual(ProjectGenerator.ChargedSlashMinShare, slash.MinChargeShare);
            Assert.AreEqual(TargetLayers.Ground, slash.Targets);
            Assert.AreEqual(DamageType.Blade, slash.DamageType);
            Assert.IsNotNull(slash.Profile, "it reads the rule table");
            Assert.AreEqual(0, slash.MoneyCost);
            Assert.AreSame(perk, slash.RequiresPerk);
            Assert.IsNull(slash.Problem(), "no problem");

            Assert.AreSame(slash, shockwave.Held, "a held press of the Shockwave's button charges it");
            Assert.IsNull(shockwave.Problem(), "no problem");
            Assert.AreEqual(HeroPerkSlot.Blade, perk.Slot, "continent 2's blade perk");
            CollectionAssert.Contains(hero.Perks, perk, "a level's reward can grant it");
            CollectionAssert.DoesNotContain(hero.Abilities, slash, "it takes no slot of its own");
            Assert.AreEqual(DamageType.Blade, ProjectGenerator.WeaponDamageTypes["Hero/Abilities/Ability_ChargedSlash"]);
            StringAssert.StartsWith("data.", new SerializedObject(slash).FindProperty("_displayName").stringValue, "keyed for the table");
            StringAssert.StartsWith("data.", new SerializedObject(perk).FindProperty("_description").stringValue);
        }
    }
}
