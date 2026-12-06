using System.Collections.Generic;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// S5 round M7b-1c: the pressure record carries the harvested coins and the purse at the start of the last wave. They
    /// stand at the end of its note, so no field moves and every reader of older records still reads both kinds.
    /// </summary>
    public sealed class RoundM7cRecordTests
    {
        [Test]
        public void TheHarvestNote_SaysBothNumbers_AndHoldsNoFieldSeparator()
        {
            string note = PressureProbeTests.HarvestNote(598, new Dictionary<int, int> { [1] = 510, [60] = 26 }, 60);
            Assert.AreEqual("; harvested 598 last wave purse 26", note);
            StringAssert.DoesNotContain("|", note);
        }

        [Test]
        public void ARunThatNeverReachedTheLastWave_SaysSo()
        {
            string note = PressureProbeTests.HarvestNote(40, new Dictionary<int, int> { [1] = 510 }, 60);
            Assert.AreEqual("; harvested 40 last wave purse none", note);
        }
    }
}
