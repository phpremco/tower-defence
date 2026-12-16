using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Bosses;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>
    /// Round MNT1 (ruling 268): a boss that swims through a pool comes up on its way, at most its limit further along
    /// its road. On the arena's Shard Ridge the first leg of the road passes a quicksand pool whose far bank lies by the base's
    /// door: without the limit the Gravemaw takes it there, past every gate (the second case, which proves the field bites).
    /// </summary>
    public sealed class RoundMnt1DiveTests
    {
        private const string Gravemaw = "Gravemaw";
        private const string SealedOne = "SealedOne";
        private const float StepSeconds = 1f / 15f;
        private const float TimeoutSeconds = 240f;
        // Cells of the main road behind it when it has passed the pool on both legs beside it.
        private const float PastThePool = 46f;
        // Its burst clip carries it off the place the rule measured by less than this share of the road.
        private const float LandingSlack = 0.02f;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        private static readonly FieldInfo Limit = typeof(DivePower).GetField("_maxRoadGain", Hidden);

        private DivePower _dive;
        private float _limit;

        [TearDown]
        public void GiveBack()
        {
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            if (_dive != null)
            {
                Limit.SetValue(_dive, _limit);
                _dive = null;
            }
        }

        // The Sealed One really swims through that pool, to its near bank. For the Gravemaw its way out would lie by the base's
        // door, so he leaves it alone and walks on; that he would take it is the second case.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator APoolWithAFarBank_NeverCarriesItFurtherThanItsLimit([Values(SealedOne, Gravemaw)] string bossName)
        {
            var gains = new List<float>();
            yield return WalkPastThePool(bossName, null, gains);
            Assert.IsTrue(bossName != SealedOne || gains.Count > 0, "it took no swim at all: this proves nothing");
            foreach (float gain in gains)
            {
                Assert.LessOrEqual(gain, _limit + LandingSlack, "a swim carried it past its limit");
            }
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator WithoutTheLimit_TheSamePoolCarriesItToTheBase()
        {
            var gains = new List<float>();
            yield return WalkPastThePool(Gravemaw, 1f, gains);
            Assert.IsNotEmpty(gains, "it took no swim at all");
            Assert.Greater(Mathf.Max(gains.ToArray()), 0.5f, "no far swim on this field: the limit's own case proves nothing");
        }

        // Nothing shoots it; it walks its road past the pool. Each swim's gain is the share of the road between the place it
        // dived from and the place it walks on from.
        private IEnumerator WalkPastThePool(string bossName, float? limit, List<float> gains)
        {
            var harness = new BossArenaHarness();
            yield return harness.Load(bossName);
            LevelContext context = harness.Context;
            _dive = harness.Boss.Boss.Dive;
            _limit = _dive.MaxRoadGain;
            if (limit.HasValue)
            {
                Limit.SetValue(_dive, limit.Value);
            }

            context.FastForwardWaveRequested.Raise();
            Time.timeScale = 1f;
            Time.captureDeltaTime = StepSeconds;
            float started = Time.realtimeSinceStartup;
            ContinentBossBrain brain = null;
            Enemy boss = null;
            float? from = null;
            while (Time.realtimeSinceStartup - started < TimeoutSeconds && context.Outcome == LevelOutcome.Running)
            {
                if (brain == null)
                {
                    brain = Object.FindAnyObjectByType<ContinentBossBrain>();
                    boss = brain != null ? brain.GetComponent<Enemy>() : null;
                }

                context.BaseHealth.Heal(context.BaseHealth.Max);
                if (boss != null && from == null && brain.State == "Diving")
                {
                    from = PoolEntrance.RoadShareAt(context.Level, boss.Position);
                }
                else if (from != null && (brain.State == "Walking" || brain.State == "Road"))
                {
                    gains.Add(PoolEntrance.RoadShareAt(context.Level, boss.Position) - from.Value);
                    from = null;
                }

                if (boss != null && from == null && brain.State == "Road" && boss.PathProgress > PastThePool * context.Level.CellSize)
                {
                    break;
                }

                yield return null;
            }

            Assert.IsNotNull(brain, bossName + " never came");
            Assert.AreEqual(LevelOutcome.Running, context.Outcome, "the level ended first");
            Assert.Greater(boss.PathProgress, PastThePool * context.Level.CellSize, "it never got past the pool, it is " + brain.State + " at " + boss.PathProgress);
            TestContext.Out.WriteLine("[MNT1] gains " + string.Join(" ", gains));
        }
    }
}
