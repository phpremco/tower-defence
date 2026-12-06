using Game.Enemies;
using Game.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round B9 (ruling 193), what the boss marker points at: the boss, and from the warning of a surfacing until it
    /// breaks the ground the place it comes up; a warning nobody answers lets go by itself.
    /// </summary>
    public sealed class RoundB9MarkerTests
    {
        private static readonly Vector3 Boss = new Vector3(4f, 0f, 9f);
        private static readonly Vector3 Hole = new Vector3(30f, 0f, 12f);

        private static EnemyDefinition Creature(string name) =>
            AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/" + name + ".asset");

        [Test]
        public void TheAlarmsArrow_PointsAtTheEntrance_OnlyForABossThatWalksIn()
        {
            Assert.IsNotNull(Creature("Gravemaw").Boss);
            Assert.IsFalse(BossMarkerTarget.PointsAtEntrance(Creature("Gravemaw")), "ruling 195: it comes up out of the ground");
            Assert.IsNotNull(Creature("FrostWarden").Boss);
            Assert.IsTrue(BossMarkerTarget.PointsAtEntrance(Creature("FrostWarden")), "a boss that walks in keeps its arrow");
            Assert.IsTrue(BossMarkerTarget.PointsAtEntrance(Creature("Skitter")));
            Assert.IsTrue(BossMarkerTarget.PointsAtEntrance(null));
        }

        [Test]
        public void ABossFromUnderTheGround_IsWaitedFor_UntilItBreaksOut()
        {
            var target = new BossMarkerTarget();
            Assert.IsFalse(target.AwaitsEntrance);
            target.Await(true);
            target.See(false);
            Assert.IsTrue(target.AwaitsEntrance, "not yet under the ground: still waited for");
            target.See(true);
            Assert.IsTrue(target.AwaitsEntrance);
            target.Clear();
            Assert.IsFalse(target.AwaitsEntrance, "it broke the ground");

            target.Await(true);
            target.See(true);
            target.See(false);
            Assert.IsFalse(target.AwaitsEntrance, "under and up again without a word: the wait is over all the same");

            target.Await(false);
            target.See(true);
            Assert.IsFalse(target.AwaitsEntrance, "a boss that walks in is never waited for");
        }

        [Test]
        public void WithoutAWarning_TheMarkerFollowsTheBoss()
        {
            var target = new BossMarkerTarget();
            Assert.IsFalse(target.Warning);
            Assert.AreEqual(Boss, target.Resolve(Boss));
        }

        [Test]
        public void AWarning_PointsAtThePlace_UntilItBreaksTheGround()
        {
            var target = new BossMarkerTarget();
            target.Warn(Hole, 3.5f);
            target.Tick(3f);
            Assert.IsTrue(target.Warning);
            Assert.AreEqual(Hole, target.Resolve(Boss));
            target.Clear();
            Assert.IsFalse(target.Warning);
            Assert.AreEqual(Boss, target.Resolve(Boss));
        }

        [Test]
        public void AWarningNobodyAnswers_LetsGoALittleAfterItsSeconds()
        {
            var target = new BossMarkerTarget();
            target.Warn(Hole, 3.5f);
            target.Tick(3.5f + BossMarkerTarget.Grace - 0.1f);
            Assert.IsTrue(target.Warning);
            target.Tick(0.2f);
            Assert.IsFalse(target.Warning);
            Assert.AreEqual(Boss, target.Resolve(Boss));
        }

        [Test]
        public void ASecondWarning_TakesThePlaceOfTheFirst()
        {
            var target = new BossMarkerTarget();
            target.Warn(Hole, 1f);
            target.Tick(2f);
            target.Warn(Boss + Vector3.right, 3.5f);
            target.Tick(2f);
            Assert.IsTrue(target.Warning);
            Assert.AreEqual(Boss + Vector3.right, target.Resolve(Boss));
        }
    }
}
