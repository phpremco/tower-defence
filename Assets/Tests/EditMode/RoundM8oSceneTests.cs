using Game.Bosses;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.EditMode
{
    /// <summary>
    /// Round M8o: the boss scenes' plain state and data. EditMode, because none of it needs a frame, a camera or a clip
    /// graph. The focus director and the scenes themselves are in PlayMode (RoundM8oLifecycleTests).
    /// </summary>
    public sealed class RoundM8oSceneTests
    {
        private const int Clip = 4;
        private const float Frame = 0.02f;
        private const float GameRate = 1.4f;
        private const float Stop = 26f / 30f;
        private const float Rounding = 7e-9f;
        private const string Data = "Assets/_Project/Data/";

        private static EnemyDefinition Gravemaw => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(Data + "Enemies/Gravemaw.asset");
        private static LevelDefinition Level20 => AssetDatabase.LoadAssetAtPath<LevelDefinition>(Data + "Levels/Level_C1_20.asset");

        private static float ScaleOf(EnemyDefinition boss) => boss.Scale * boss.Art.Scale;

        [TestCase(0f)]
        [TestCase(0.3f)]
        [TestCase(5f)]
        public void ThePose_NeverStepsBack_AndEndsOnTheGamesOwnClock(float sceneSeconds)
        {
            var lead = new PoseLead();
            lead.Begin(Clip, 0f, GameRate);
            for (float t = 0f; t < sceneSeconds; t += Frame)
            {
                float before = lead.Shown;
                lead.Advance(Frame, 0.8f, Stop);
                Assert.IsFalse(lead.Follow(0f), "held");
                Assert.GreaterOrEqual(lead.Shown, before);
            }

            float shown = lead.Shown;
            Assert.LessOrEqual(shown, Stop);
            float natural = 0f;
            bool caughtUp = false;
            for (int i = 0; i < 100 && !caughtUp; i++)
            {
                natural += Frame * GameRate;
                caughtUp = lead.Follow(Frame);
                Assert.AreEqual(natural, lead.Natural, "the same sums as the clip's own clock");
                Assert.AreEqual(natural >= shown, caughtUp);
            }

            Assert.IsTrue(caughtUp);
        }

        // Red on M8m's draft for the positive rest, which ended the scene's part.
        [TestCase(Rounding)]
        [TestCase(-Rounding)]
        public void ARoundingRestInAHeldFrame_DoesNotEndTheScenesPart(float rest)
        {
            var lead = new PoseLead();
            lead.Begin(Clip, 0f, GameRate);
            lead.Advance(0.3f, 1f, Stop);
            Assert.IsFalse(lead.Follow(rest));
            lead.Advance(0.3f, 1f, Stop);
            Assert.AreEqual(0.6f, lead.Shown, 1e-5f);
        }

        [Test]
        public void ARealGameStep_EndsTheScenesPart_WithoutBeingTold()
        {
            var lead = new PoseLead();
            lead.Begin(Clip, 0f, GameRate);
            lead.Advance(0.5f, 0.8f, Stop);
            lead.Follow(Frame);
            float shown = lead.Shown;
            lead.Advance(1f, 1f, Stop);
            Assert.AreEqual(shown, lead.Shown);
        }

        [Test]
        public void AnotherOwnersHold_IsSeen_WithAndWithoutOnesOwn()
        {
            var holds = new TimeHolds();
            object scene = new object();
            object panel = new object();
            Assert.IsFalse(holds.IsHeldByOther(scene));
            holds.Acquire(scene);
            Assert.IsFalse(holds.IsHeldByOther(scene));
            holds.Acquire(panel);
            Assert.IsTrue(holds.IsHeldByOther(scene));
            holds.Release(scene);
            Assert.IsTrue(holds.IsHeldByOther(scene));
            holds.Release(panel);
            Assert.IsFalse(holds.IsHeld);
        }

        // Red on M8m's draft: unmeasured travel read as zero. The Gravemaw's SurfaceBurst has a main moment but no travel.
        [Test]
        public void AStopInAClipWithoutMeasuredTravel_IsRefused()
        {
            EnemyDefinition boss = Gravemaw;
            ModelClip clip = boss.Art.Clips[boss.Art.IndexOf(ModelClipRole.SurfaceBurst)];
            Assert.IsFalse(clip.HasTravel, "this clip has been measured since: use another one without travel here");
            CheckRefused(boss, ModelClipRole.SurfaceBurst, clip.EventSeconds * 0.5f);
        }

        // The first is red on M8m's draft, which passed over a stop of zero. The throw is at 1 s.
        [TestCase(0f)]
        [TestCase(1f)]
        [TestCase(99f)]
        public void AStopAtTheStart_OrFromTheMainMomentOn_IsRefused(float showTo) =>
            CheckRefused(Gravemaw, ModelClipRole.SurfaceThrow, showTo);

        // Red until BossSceneData.Apply() has run, and on M8m's draft, which never looked at the travel.
        [Test]
        public void AStopAfterTheBodyHasTravelled_IsRefused()
        {
            EnemyDefinition boss = Gravemaw;
            BossSceneTiming timing = boss.Boss.Scene;
            Assert.IsTrue(timing.TryStop(ModelClipRole.SurfaceThrow, boss.Art, ScaleOf(boss), out _));
            Assert.IsFalse(timing.TryStop(ModelClipRole.SurfaceThrow, boss.Art, ScaleOf(boss) * 10f, out _), "ten times as large");
        }

        private static void CheckRefused(EnemyDefinition boss, ModelClipRole role, float showTo)
        {
            BossDefinition copy = Object.Instantiate(boss.Boss);
            try
            {
                var so = new SerializedObject(copy);
                SerializedProperty stops = so.FindProperty("_scene._stops");
                stops.arraySize = 1;
                stops.GetArrayElementAtIndex(0).FindPropertyRelative("Clip").intValue = (int)role;
                stops.GetArrayElementAtIndex(0).FindPropertyRelative("ShowTo").floatValue = showTo;
                so.ApplyModifiedPropertiesWithoutUndo();
                Assert.IsNotNull(copy.Scene.Problem(boss.Art, ScaleOf(boss)));
                Assert.IsFalse(copy.Scene.TryStop(role, boss.Art, ScaleOf(boss), out _));
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }

        // Assets from before these fields must load with the defaults and not with zeros.
        [Test]
        public void EveryBoss_LoadsWithTheDefaultTimes_AndHasOnlySafeStops()
        {
            int bosses = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition"))
            {
                var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (enemy.Boss == null)
                {
                    continue;
                }

                bosses++;
                BossSceneTiming timing = enemy.Boss.Scene;
                Assert.AreEqual(0.5f, timing.Full.HeaveSeconds, 1e-5f, enemy.name);
                Assert.AreEqual(0.8f, timing.Full.RiseRate, 1e-5f, enemy.name);
                Assert.AreEqual(0.5f, timing.Repeat.StandSeconds, 1e-5f, enemy.name);
                Assert.Greater(timing.CameoSinkSeconds, 0f, enemy.name);
                Assert.Greater(timing.CameoRoar.y, timing.CameoRoar.x, enemy.name);
                Assert.IsNull(timing.Problem(enemy.Art, enemy.Art != null ? ScaleOf(enemy) : 1f), enemy.name);
            }

            Assert.Greater(bosses, 0);
        }

        // Red until BossSceneData.Apply() has run.
        [Test]
        public void TheGravemawsScenes_LastAsAgreed()
        {
            EnemyDefinition boss = Gravemaw;
            BossSceneTiming timing = boss.Boss.Scene;
            Assert.IsTrue(timing.TryStop(ModelClipRole.SurfaceThrow, boss.Art, ScaleOf(boss), out float showTo));
            Assert.AreEqual(2.78f, timing.Full.SecondsFor(showTo), 0.02f, "4.5 s with the two glides");
            Assert.AreEqual(1.57f, timing.Repeat.SecondsFor(showTo), 0.02f, "3.3 s with the two glides");
        }

        // Red until BossSceneData.Apply() has run. M8m's draft compared no rocks.
        [Test]
        public void TheCameo_RisesOnlyFromTheRockThatBursts()
        {
            LevelDefinition level = Level20;
            int ways = 0;
            for (int i = 0; i < level.BurrowSpots.Length; i++)
            {
                Vector3 spot = level.BurrowSpotAt(i);
                Vector3 rock = level.BurrowRockAt(i);
                ways += CameoRise.For(level, Gravemaw, spot, rock) != null ? 1 : 0;
                Assert.IsNull(CameoRise.For(level, Gravemaw, spot, rock + Vector3.right), "another rock: the plain cameo");
            }

            Assert.Greater(ways, 0);
            Assert.IsNull(CameoRise.For(level, null, Vector3.zero, Vector3.zero), "no boss");
            Assert.IsNull(CameoRise.For(null, Gravemaw, Vector3.zero, Vector3.zero), "no level");
        }

        // Red until BossSceneData.Apply() has run, and would not compile on M8m's draft. Catches a moved spot or rock, or a
        // changed stop, that silently turns level 20's cameo into the plain one. Worked out by hand from the stored data.
        [Test]
        public void TheCameoAtRock_10_22_IsTheRealWayOut()
        {
            LevelDefinition level = Level20;
            int spot = System.Array.IndexOf(level.BurrowSpots, new Vector2Int(10, 22));
            Assert.GreaterOrEqual(spot, 0);
            Vector3 rock = level.BurrowRockAt(spot);
            CameoRise way = CameoRise.For(level, Gravemaw, level.BurrowSpotAt(spot), rock);
            Assert.IsNotNull(way);
            Assert.AreEqual(Stop, way.ShowTo, 1e-4f);
            Assert.AreEqual(0.4f, way.RoarFrom, 1e-5f);
            Assert.AreEqual(0f, Vector3.Distance(new Vector3(-13.2f, 0f, 12.8f), rock), 0.01f);
            Assert.AreEqual(0f, Vector3.Distance(new Vector3(-13.615f, 0f, 13.484f), way.Start), 0.01f, "0.8 behind its rock");
            Assert.Greater(Vector3.Dot(way.Facing, new Vector3(0.519f, 0f, -0.855f)), 0.999f, "from its rock to where it stands");
            Assert.AreEqual(5.28f, way.SecondsFor(2.5f), 0.02f, "with the two glides of 0.85 s: 6.98");
            ModelClip roar = Gravemaw.Art.Clips[Gravemaw.Art.IndexOf(ModelClipRole.Roar)];
            Assert.AreEqual(2.2f, roar.Length, 0.01f);
            Assert.AreEqual(0, roar.Clip.events.Length, "an animation event that the shorter roar could cut off");
        }

        // Red until BossSceneData.Apply() has run. M8m's draft had no roar.
        [Test]
        public void TheCameosCourse_HeavesRisesRoarsStandsAndSinks()
        {
            CameoRise way = null;
            LevelDefinition level = Level20;
            for (int i = 0; i < level.BurrowSpots.Length && way == null; i++)
            {
                way = CameoRise.For(level, Gravemaw, level.BurrowSpotAt(i), level.BurrowRockAt(i));
            }

            Assert.IsNotNull(way);
            const float Stand = 2.5f;
            float risen = Gravemaw.Boss.Scene.Full.RiseSeconds(way.ShowTo);
            Assert.AreEqual(1f, way.UnderAt(way.HeaveSeconds), 1e-5f, "out of sight until the rock bursts");
            Assert.AreEqual(0f, way.PoseAt(way.HeaveSeconds), 1e-5f);
            Assert.AreEqual(0f, way.UnderAt(risen), 1e-5f);
            Assert.AreEqual(way.ShowTo, way.PoseAt(risen), 1e-4f);
            Assert.IsFalse(way.RoarsAt(risen - 0.01f));
            Assert.IsTrue(way.RoarsAt(risen + 0.01f));
            Assert.IsFalse(way.RoarsAt(way.StandEnd(Stand) - 0.01f), "reared up again before it sinks");
            Assert.IsFalse(way.RoarsAt(way.StandEnd(0f) + 0.001f), "a short stand never cuts the roar");
            Assert.AreEqual(0f, way.SunkAt(0f));
            Assert.Greater(way.SecondsFor(Stand), way.StandEnd(Stand));
        }
    }
}
