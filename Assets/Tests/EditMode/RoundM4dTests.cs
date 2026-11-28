using Game.Balance;
using Game.Editor;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// S5 round M4d (2026-11-28, the curator's ruling): a level may hold up the share of the difficulty's lean its
    /// small front takes (<see cref="WaveScriptSpec.LeanGroundFloor"/>), so a wave that leans on it leans for real.
    /// Levels 1 to 10 write none and are dealt as before. Round88mTests and Round88nTests hold the stored waves.
    /// </summary>
    public sealed class RoundM4dTests
    {
        private const int Difficulties = 4;
        private const int Medium = 1;
        private const int Hard = 2;
        private const int FirstLevelWithAFloor = 11;
        private const string Ironback = "C1_12";
        private const int Track = 1;

        [Test]
        public void ALeanGroundFloor_HoldsTheSmallFrontsShareUp_AndNoneLeavesTheGroundsRatio()
        {
            var script = new WaveScriptSpec { FrontGround = new[] { 60f, 30f } };
            Assert.AreEqual(0.5f, WaveGrammar.LeanGround(script, 1, Medium), 0.0001f, "no floor: the ratio of the grounds");
            Assert.AreEqual(1f, WaveGrammar.LeanGround(script, 0, Medium), 0.0001f);

            script.LeanGroundFloor = new[] { 0f, 0.8f, 0.2f };
            Assert.AreEqual(0.8f, WaveGrammar.LeanGround(script, 1, Medium), 0.0001f, "the floor holds the small front up");
            Assert.AreEqual(0.5f, WaveGrammar.LeanGround(script, 1, Hard), 0.0001f, "a floor under the ratio changes nothing");
            Assert.AreEqual(0.5f, WaveGrammar.LeanGround(script, 1, Hard + 1), 0.0001f, "a shorter list repeats its last entry");
            Assert.AreEqual(1f, WaveGrammar.LeanGround(script, 0, Medium), 0.0001f, "the largest front leans in full as it did");
            Assert.AreEqual(0.5f, WaveGrammar.GroundShare(script, 1), 0.0001f, "the ground itself is not moved");
        }

        [Test]
        public void IronbacksTrack_LeansInFullOnMedium_AndTheLevelsBuiltBeforeItWriteNoFloor()
        {
            foreach (CampaignLevelSpec spec in LevelSpecs.Crystal)
            {
                // "C1_07": the level's number on its continent.
                int number = int.Parse(spec.Key.Substring(spec.Key.IndexOf('_') + 1));
                WaveScriptSpec script = WaveScripts.ByKey(spec.Key);
                Assert.IsNotNull(script, spec.Key);
                for (int d = 0; d < Difficulties && number < FirstLevelWithAFloor; d++)
                {
                    Assert.AreEqual(0f, script.LeanGroundFloorFor(d), $"{spec.Key} difficulty {d}: dealt by its ground alone");
                }
            }

            WaveScriptSpec ironback = WaveScripts.ByKey(Ironback);
            Assert.AreEqual(1f, WaveGrammar.LeanGround(ironback, Track, Medium), 0.0001f, "Medium: the track takes the whole lean");
            Assert.Less(WaveGrammar.LeanGround(ironback, Track, Hard), 1f, "Hard: the track's ground decides, as built");
        }
    }
}
