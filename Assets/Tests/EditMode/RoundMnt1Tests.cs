using Game.Bosses;
using Game.Enemies;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>Round MNT1: a boss's swim stays on its way, and its phase marks stand where its phases really start.</summary>
    public sealed class RoundMnt1Tests
    {
        private const float Gain = 0.1f;
        private const float SetBack = 0.05f;

        // Catches a swim that skips most of the road: the Gravemaw dived at 32 of 107 cells and rose at the base's door.
        [TestCase(0.30f, 0.99f, false)]
        [TestCase(0.30f, 0.41f, false)]
        [TestCase(0.30f, 0.39f, true)]
        [TestCase(0.30f, 0.30f, true)]
        [TestCase(0.30f, 0.26f, true)]
        [TestCase(0.30f, 0.20f, false)]
        public void ASwim_StaysOnItsWay(float from, float to, bool allowed)
        {
            Assert.AreEqual(allowed, PoolDiveRules.StaysOnItsWay(from, to, Gain, SetBack));
        }

        // A raider may come up further back, but it too never swims past the defence.
        [TestCase(0.60f, 0.10f, true)]
        [TestCase(0.60f, 0.95f, false)]
        public void ARaidersSwim_HasNoSetBackLimit_ButTheSameGain(float from, float to, bool allowed)
        {
            Assert.AreEqual(allowed, PoolDiveRules.StaysOnItsWay(from, to, Gain, float.PositiveInfinity));
        }

        [Test]
        public void ADive_GainsATenthOfTheRoadAtMost_UnlessDataSaysOtherwise()
        {
            Assert.AreEqual(Gain, new DivePower().MaxRoadGain, 1e-4f);
        }

        // Catches marks placed on the body alone: with 1.5 times as much body as armour, a phase at three quarters of the
        // whole bar starts while the armour still stands.
        [TestCase(0.75f, 60f, 40f, true, 0.375f)]
        [TestCase(0.61f, 60f, 40f, true, 0.025f)]
        [TestCase(0.57f, 60f, 40f, false, 0.95f)]
        [TestCase(0.30f, 60f, 40f, false, 0.5f)]
        [TestCase(0.50f, 100f, 0f, false, 0.5f)]
        public void APhaseMark_StandsOnTheRowItsShareHasReached(float startsAt, float body, float armour, bool onArmour, float at)
        {
            Assert.AreEqual(onArmour, PhaseMark.Place(startsAt, body, armour, out float place));
            Assert.AreEqual(at, place, 1e-4f);
        }
    }
}
