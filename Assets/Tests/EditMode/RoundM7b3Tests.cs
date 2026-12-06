using System.Collections.Generic;
using System.Linq;
using Game.Bosses;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// S5 round M7b-3 (2026-11-29): on a level with known burrow spots a boss leaves a gate that still holds only for a
    /// burrow that really happens. Otherwise it stays until the gate falls, and the burrow stays due until then.
    /// </summary>
    public sealed class RoundM7b3Tests
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const float BossScale = 0.8f;
        private const float BarMax = 1000f;
        private const float WindowShare = 0.04f;

        private static LevelDefinition Level(string key) => key == "arena"
            ? AssetDatabase.LoadAssetAtPath<BossArenaDefinition>($"{DataRoot}/Levels/BossArena.asset").Level
            : AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/Level_{key}.asset");

        private static EnemyDefinition Gravemaw => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/Gravemaw.asset");

        private static BurrowPower Power => Gravemaw.Boss.Burrow;

        private static ModelClip Clip(ModelClipRole role)
        {
            ModelArtDefinition art = Gravemaw.Art;
            return art.Clips[art.IndexOf(role)];
        }

        private static float MountReach => Clip(ModelClipRole.GateMount).AnchorForward * BossScale;

        private static float DismountReach => Clip(ModelClipRole.GateDismount).EndOffset.x * BossScale;

        private static LevelDefinition _oldLayout;

        // RETARGET (S5 P2, ruling 179 q1): level 20 lost its spot past the last gate, but the rule for the last burrow past
        // the gates stays in the code for later levels. The cases about that rule play on level 20 as it was laid out
        // before, in memory only: its third spot (37, 16) and rock (39.3, 16) put back.
        private static LevelDefinition OldLayout
        {
            get
            {
                if (_oldLayout == null)
                {
                    _oldLayout = Object.Instantiate(Level("C1_20"));
                    var so = new SerializedObject(_oldLayout);
                    so.FindProperty("_burrowSpots").GetArrayElementAtIndex(2).vector2IntValue = new Vector2Int(37, 16);
                    so.FindProperty("_burrowRocks").GetArrayElementAtIndex(2).vector2Value = new Vector2(39.3f, 16f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                return _oldLayout;
            }
        }

        [OneTimeTearDown]
        public void DropOldLayout()
        {
            if (_oldLayout != null)
            {
                Object.DestroyImmediate(_oldLayout);
                _oldLayout = null;
            }
        }

        // The fight's plan on level 20, as BurrowSignature makes it, with the windows played so far.
        private sealed class Fight
        {
            public readonly BurrowLandings Landings;
            public readonly WeakPointWindow Window = new WeakPointWindow();
            public readonly ThresholdTracker Burrows = new ThresholdTracker(Power.Thresholds);
            public readonly BurrowWindows Windows;
            public readonly GateBurrow Gate;
            public int LinesAsked;

            public Fight(int fired, bool oldLayout = false)
            {
                Landings = new BurrowLandings(oldLayout ? OldLayout : Level("C1_20"), Power.SpotBesideRoad, Power.GateClearance);
                Windows = new BurrowWindows(Window);
                Windows.Reset();
                var reach = new BurrowReach(Power.MinAhead, Power.MaxAhead, Power.BreakSteps, Power.LastSurfacesPastGates, Power.TelegraphSeconds, Power.LastTelegraphSeconds);
                // COMPILE (S5 P2): the next standing gate is asked from the fight; here every gate of the level stands.
                Gate = new GateBurrow(Landings, BurrowSpots.Of(Landings), reach, Windows, Landings.NextGateAfter);
                for (int i = 0; i < fired; i++)
                {
                    Assert.IsTrue(Burrows.TryCross(0f));
                }
            }

            public float[] Gates
            {
                get
                {
                    var gates = new List<float>();
                    for (float at = Landings.NextGateAfter(0f); !float.IsPositiveInfinity(at); at = Landings.NextGateAfter(at))
                    {
                        gates.Add(at);
                    }

                    return gates.ToArray();
                }
            }

            public void Play(bool afterBurrow, float hit)
            {
                Windows.Opened(afterBurrow);
                Window.Open(Power.ExposedSeconds, BarMax, WindowShare);
                Window.Hit(hit);
                Window.Tick(Power.ExposedSeconds + 1f);
            }

            public bool TryLeave(float gate, bool line = true) => Gate.TryLeave(Burrows, 0f, gate - MountReach, plan =>
            {
                LinesAsked++;
                return line;
            });
        }

        // ------------------------------------------------------------ it stays

        // None of these windows permits the last burrow past the gates; the fight that brought the fault to light is
        // "return, untouched" with two fired: both came due on the road, the third on the first gate.
        [TestCase("none")]
        [TestCase("return untouched")]
        [TestCase("return broken")]
        [TestCase("burrow hit")]
        [TestCase("burrow broken")]
        public void WithoutAPlan_ItStaysOnEveryGateOfLevel20_AndTheBurrowStaysDue(string windows)
        {
            for (int fired = 0; fired < Power.Thresholds.Length; fired++)
            {
                var fight = new Fight(fired);
                Assert.AreEqual(3, fight.Gates.Length);
                foreach (float gate in fight.Gates)
                {
                    fight = new Fight(fired);
                    switch (windows)
                    {
                        case "return untouched": fight.Play(false, 0f); break;
                        case "return broken": fight.Play(false, BarMax * WindowShare); break;
                        case "burrow hit": fight.Play(true, 1f); break;
                        case "burrow broken": fight.Play(true, BarMax * WindowShare); break;
                    }

                    float before = fight.Windows.BreakBefore;
                    for (int loop = 0; loop < 20; loop++)
                    {
                        Assert.IsFalse(fight.TryLeave(gate), $"gate {gate}, {fired} fired, loop {loop}");
                    }

                    Assert.AreEqual(0, fight.LinesAsked, "no line is searched for a burrow that is cancelled");
                    Assert.AreEqual(fired, fight.Burrows.Passed, "nothing fired");
                    Assert.IsTrue(fight.Burrows.IsDue(0f), "it is still due");
                    Assert.AreEqual(before, fight.Windows.BreakBefore, "the window before it is not used up");
                    Assert.IsFalse(fight.Gate.TryTake(out _));
                }
            }
        }

        [Test]
        public void NoOrdinaryBurrow_TakesItOffAnyGate_WhateverTheWindows()
        {
            foreach (bool offered in new[] { false, true })
            {
                for (int fired = 0; fired < Power.Thresholds.Length - 1; fired++)
                {
                    foreach (float gate in new Fight(fired).Gates)
                    {
                        var fight = new Fight(fired);
                        fight.Play(offered, 0f);
                        Assert.IsFalse(fight.TryLeave(gate), $"gate {gate}, {fired} fired, offered {offered}");
                    }
                }
            }
        }

        [Test]
        public void WithNothingDue_ItNeverLeaves()
        {
            var fight = new Fight(2);
            fight.Play(true, 0f);
            Assert.IsFalse(fight.Gate.TryLeave(fight.Burrows, 1f, 24f, plan => true));
            Assert.AreEqual(2, fight.Burrows.Passed);
        }

        // ------------------------------------------------------------ it leaves for a burrow that happens

        [Test]
        public void WithAValidPlan_TheLastBurrow_TakesItOffEveryGate_ToTheSpotBehindThem()
        {
            foreach (float gate in new Fight(2, true).Gates)
            {
                var fight = new Fight(2, true);
                fight.Play(true, 0f);
                Assert.IsTrue(fight.TryLeave(gate), $"gate {gate}");
                Assert.AreEqual(1, fight.LinesAsked);
                Assert.IsTrue(fight.Burrows.Done, "it has fired");
                Assert.IsFalse(fight.Burrows.TryCross(0f), "and does not fire again on the road");
                Assert.IsTrue(fight.Gate.TryTake(out BurrowPlan plan));
                BurrowLanding landing = fight.Landings.All[plan.Spot];
                Assert.IsTrue(plan.PastGates);
                Assert.Greater(landing.Progress, fight.Landings.LastGateProgress, "D6: behind every gate, and nowhere else");
                Assert.AreEqual(Power.LastTelegraphSeconds, plan.TelegraphSeconds, "with its long warning");
                Assert.IsTrue(Level("C1_20").Road.IsRoad(Level("C1_20").Grid.WorldToCell(landing.Stand)));
                Assert.IsFalse(fight.Gate.TryTake(out _), "once");
            }
        }

        [Test]
        public void APlanWithoutALine_LeavesItOnItsGate_UntilThereIsOne()
        {
            foreach (float gate in new Fight(2, true).Gates)
            {
                var fight = new Fight(2, true);
                fight.Play(true, 0f);
                for (int loop = 0; loop < 5; loop++)
                {
                    Assert.IsFalse(fight.TryLeave(gate, false));
                }

                Assert.AreEqual(5, fight.LinesAsked);
                Assert.IsTrue(fight.Burrows.IsDue(0f), "still due");
                Assert.IsFalse(fight.Gate.TryTake(out _), "nothing is kept");
                Assert.IsTrue(fight.TryLeave(gate, true), "a gun is sold and the way opens");
                Assert.IsTrue(fight.Gate.TryTake(out _));
            }
        }

        // ------------------------------------------------------------ the gate falls

        [Test]
        public void WhenTheGateFalls_EveryBurrowDue_FiresOnceInOrder_PlannedFromBehindIt()
        {
            foreach (float gate in new Fight(0).Gates)
            {
                var fight = new Fight(1);
                fight.Play(false, 0f);
                Assert.IsFalse(fight.TryLeave(gate));
                float behind = gate + DismountReach;
                int fired = 0;
                while (fight.Burrows.TryCross(0f))
                {
                    fired++;
                    BurrowPlan plan = fight.Gate.PlanOnRoad(behind, fight.Burrows.Done);
                    Assert.IsTrue(plan.Cancelled || fight.Landings.All[plan.Spot].Progress < fight.Landings.NextGateAfter(behind), $"behind gate {gate}: never past the next one");
                }

                Assert.AreEqual(2, fired, "the second and the third, each once");
            }
        }

        [Test]
        public void WhenTheGateFalls_TheLastBurrow_StillPassesTheGates_WhenAWindowAllowsIt()
        {
            foreach (float gate in new Fight(0, true).Gates)
            {
                var fight = new Fight(2, true);
                fight.Play(true, 0f);
                Assert.IsFalse(fight.TryLeave(gate, false), "no line while the gate stood");
                Assert.IsTrue(fight.Burrows.TryCross(0f));
                BurrowPlan plan = fight.Gate.PlanOnRoad(gate + DismountReach, fight.Burrows.Done);
                Assert.IsTrue(plan.PastGates);
            }
        }

        // ------------------------------------------------------------ the levels' data

        [Test]
        public void OnlyLevel20_HasKnownSpots()
        {
            string[] with = AssetDatabase.FindAssets("t:LevelDefinition", new[] { $"{DataRoot}/Levels" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<LevelDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(level => level.BurrowSpots.Length > 0).Select(level => level.name).ToArray();
            CollectionAssert.AreEqual(new[] { "Level_C1_20" }, with, "a new level with spots needs its own gate and burrow checks");
        }
    }
}
