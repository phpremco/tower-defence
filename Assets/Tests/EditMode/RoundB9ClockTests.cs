using Game.Bosses;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// Round B9 (ruling 193), the two clocks of the finale: when a lane switch comes due (a health threshold or a stay,
    /// never before the least stay) and when a support pack comes (a delay, then every interval, in turn, held back while
    /// too many of its creatures live).
    /// </summary>
    public sealed class RoundB9ClockTests
    {
        private const float Eps = 1e-4f;

        [Test]
        public void ADive_IsNeverDue_BeforeTheLeastStay_WhateverItsHealth()
        {
            var clock = new LaneClock(40f, 15f);
            clock.Tick(14.9f);
            Assert.IsFalse(clock.IsDue(true));
            clock.Tick(0.2f);
            Assert.IsTrue(clock.IsDue(true));
            Assert.IsFalse(clock.IsDue(false), "without a threshold only the stay brings it");
        }

        [Test]
        public void ADive_ComesDue_AfterItsStay_WithoutAThreshold()
        {
            var clock = new LaneClock(40f, 15f);
            clock.Tick(39.9f);
            Assert.IsFalse(clock.IsDue(false));
            clock.Tick(0.2f);
            Assert.IsTrue(clock.IsDue(false));
            Assert.AreEqual(40.1f, clock.Stayed, Eps);
        }

        [Test]
        public void ALanding_StartsTheStayOver()
        {
            var clock = new LaneClock(40f, 15f);
            clock.Tick(60f);
            clock.Landed();
            Assert.AreEqual(0f, clock.Stayed, Eps);
            Assert.IsFalse(clock.IsDue(true));
            clock.Tick(15f);
            Assert.IsTrue(clock.IsDue(true));
        }

        [Test]
        public void ALeastStay_LongerThanTheStay_IsTheStay()
        {
            var clock = new LaneClock(10f, 30f);
            clock.Tick(10f);
            Assert.IsTrue(clock.IsDue(false));
        }

        [Test]
        public void TheFirstPack_ComesAfterItsDelay_ThenOneEveryInterval_InTurn()
        {
            var clock = new BossSupportClock(25f, 32f, 10, 2);
            Assert.IsFalse(clock.Tick(24.9f, 0, out int pack));
            Assert.AreEqual(-1, pack);
            Assert.IsTrue(clock.Tick(0.2f, 0, out pack));
            Assert.AreEqual(0, pack);
            Assert.IsFalse(clock.Tick(31.9f, 0, out _));
            Assert.IsTrue(clock.Tick(0.2f, 0, out pack));
            Assert.AreEqual(1, pack);
            Assert.IsTrue(clock.Tick(32f, 0, out pack));
            Assert.AreEqual(0, pack, "after the last pack the first again");
            Assert.AreEqual(3, clock.Sent);
        }

        [Test]
        public void APack_WaitsWhileTooManyOfItsCreaturesLive_AndComesAsSoonAsTheyAreFewer()
        {
            var clock = new BossSupportClock(25f, 32f, 10, 2);
            Assert.IsFalse(clock.Tick(30f, 10, out _), "ten alive is the cap");
            Assert.IsFalse(clock.Tick(30f, 12, out _));
            Assert.AreEqual(0, clock.Sent);
            Assert.IsTrue(clock.Tick(0.1f, 9, out int pack));
            Assert.AreEqual(0, pack);
            Assert.IsFalse(clock.Tick(31f, 0, out _), "the next one a full interval later");
        }

        [Test]
        public void ARowWithoutPacks_SendsNone()
        {
            var clock = new BossSupportClock(0f, 1f, 10, 0);
            Assert.IsFalse(clock.Tick(100f, 0, out int pack));
            Assert.AreEqual(-1, pack);
            Assert.AreEqual(0, clock.Sent);
        }
    }
}
