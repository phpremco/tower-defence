using System.Collections.Generic;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// S5 review, ruling 2: a probe bot reads the coming wave through the same gate as the HUD
    /// (<see cref="LevelContext.PreviewWave"/>), so under a squall that hides the next wave its preview is empty: it
    /// buys no counter and no sky gun from a wave the player cannot see. No scene, no level asset: a context with a
    /// schedule and a wave is enough. Written outside Unity (needs Unity verification).
    /// </summary>
    public sealed class WhiteoutBlindBotTests
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object made in _made)
            {
                Object.DestroyImmediate(made);
            }

            _made.Clear();
        }

        private T Make<T>() where T : ScriptableObject
        {
            var made = ScriptableObject.CreateInstance<T>();
            _made.Add(made);
            return made;
        }

        [Test]
        public void Preview_IsEmpty_WhileASquallHidesTheNextWave_AndBackWhenItLifts()
        {
            var level = Make<LevelDefinition>();
            var runner = Make<EnemyDefinition>();
            var context = new LevelContext(level, Make<DifficultyProfile>(), null, null, null, null, null, null, null, null, 1, true);
            WaveDefinition[] waves =
            {
                Wave(runner), Wave(runner), Wave(runner), Wave(runner), Wave(runner),
            };
            // The squall hides waves 3 and 4.
            context.Events = new LevelEventSchedule(new[] { LevelEvent.Whiteout(3, 4) });
            var run = new BotRun(ProbeStrategy.Greedy, 1);

            // Before wave 1 and while wave 1 runs, the next wave (1, then 2) is in plain sight.
            for (int started = 0; started <= 1; started++)
            {
                Start(context, waves, started);
                Assert.IsFalse(context.NextWaveHidden, $"{started} waves started");
                Assert.AreEqual(1, run.Preview(context).Count, $"{started} waves started: the bot reads the next wave");
            }

            // While waves 2 and 3 run, the next wave (3, then 4) is hidden: the bot reads nothing, whatever it holds.
            for (int started = 2; started <= 3; started++)
            {
                Start(context, waves, started);
                Assert.IsTrue(context.NextWaveHidden, $"{started} waves started");
                Assert.IsNull(context.PreviewWave);
                Assert.AreEqual(0, run.Preview(context).Count, $"{started} waves started: a hidden wave is no preview");
                Assert.AreEqual(0, run.PreviewCount(context, Game.Core.EnemyTraits.Airborne));
                Assert.AreEqual(Game.Core.EnemyTraits.None, run.PreviewTraits(context));
            }

            // Wave 4 runs, wave 5 comes: the squall is over the field still, but the next wave can be read again.
            Start(context, waves, 4);
            Assert.IsFalse(context.NextWaveHidden);
            Assert.AreEqual(1, run.Preview(context).Count, "the wave after the span is read again");
        }

        // The context as the level controller leaves it once this many waves have started.
        private static void Start(LevelContext context, WaveDefinition[] waves, int started)
        {
            context.WaveNumber = started;
            context.NextWave = started < waves.Length ? waves[started] : null;
        }

        private static WaveDefinition Wave(EnemyDefinition enemy) =>
            new WaveDefinition(new[] { new SpawnGroup { Enemy = enemy, Count = 4, Interval = 1f } });
    }
}
