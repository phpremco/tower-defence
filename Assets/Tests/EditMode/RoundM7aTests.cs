using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Bosses;
using Game.Combat;
using Game.Core;
using Game.Economy;
using Game.Editor;
using Game.Editor.PlayLog;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// S5 round M7a (2026-11-29): the focus moment and what asks for one, the burrow rocks beside the road, the film's
    /// summed numbers, bridge tiles only where a road runs through liquid, and the editor's play log.
    /// </summary>
    public sealed class RoundM7aTests
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const string Drillhead = "C1_20";
        private const float GateReach = 4f;
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject made in _made)
            {
                UnityEngine.Object.DestroyImmediate(made);
            }

            _made.Clear();
        }

        private static LevelDefinition Level(string key) => AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/Level_{key}.asset");

        private static DifficultyProfile Medium() => AssetDatabase.LoadAssetAtPath<DifficultyProfile>($"{DataRoot}/Difficulty/Medium.asset");

        // ------------------------------------------------------------ focus moment

        [TestCase(0.02f)]
        [TestCase(0.1f)]
        [TestCase(5f)]
        public void AFocusMoment_GoesThere_Shows_AndComesBack_WithoutJumpingAStage(float step)
        {
            var timeline = new FocusTimeline(0.85f, 0.3f);
            Assert.AreEqual(FocusTimeline.Stage.Idle, timeline.Current);
            timeline.Begin(3f);
            var seen = new List<FocusTimeline.Stage> { timeline.Current };
            float length = 0f;
            for (int i = 0; i < 1000 && timeline.Current != FocusTimeline.Stage.Idle; i++)
            {
                length += step;
                if (timeline.Tick(step))
                {
                    seen.Add(timeline.Current);
                }
            }

            CollectionAssert.AreEqual(new[] { FocusTimeline.Stage.GlidingThere, FocusTimeline.Stage.Showing, FocusTimeline.Stage.GlidingBack, FocusTimeline.Stage.Idle }, seen);
            Assert.GreaterOrEqual(length, 4.7f - 0.01f, "its whole length");
        }

        [Test]
        public void ASkip_GoesStraightBack_Once_AndAPausedMomentStandsStill()
        {
            var timeline = new FocusTimeline(0.85f, 0.3f);
            Assert.IsFalse(timeline.Skip(), "nothing to skip");
            timeline.Begin(3f);
            timeline.Tick(0.4f);
            float share = timeline.Share;
            timeline.Tick(0f);
            Assert.AreEqual(share, timeline.Share, "a pause hands it no time");
            Assert.IsTrue(timeline.Skip());
            Assert.AreEqual(FocusTimeline.Stage.GlidingBack, timeline.Current, "the thing is never shown");
            Assert.IsFalse(timeline.Skip(), "already on its way back");
            timeline.Tick(0.31f);
            Assert.AreEqual(FocusTimeline.Stage.Idle, timeline.Current);
        }

        [Test]
        public void ACameoInAFocusMoment_StaysUpUntilTheMomentIsOver()
        {
            var cameo = new BurrowCameo();
            int dived = 0;
            cameo.Dived += () => dived++;
            cameo.Begin(1f, 2f);
            cameo.Finish();
            Assert.AreEqual(0, dived, "not up yet");
            cameo.Tick(1f);
            Assert.IsTrue(cameo.IsExposed);
            cameo.WaitForEnd();
            cameo.Tick(100f);
            Assert.IsTrue(cameo.IsExposed, "the game's clock no longer ends it");
            cameo.Finish();
            cameo.Finish();
            Assert.AreEqual(1, dived, "told once");
            Assert.AreEqual(BurrowCameo.Stage.Done, cameo.Current);
        }

        [Test]
        public void TheCameosWords_StillWaitForACameo_ThatLevel20NoLongerHas()
        {
            LevelDefinition level = Level(Drillhead);
            // Ruling 198: level 20's cameo is dropped (the raid is the first meeting); its words are still in the data and
            // wait for a cameo that no longer comes.
            Assert.IsFalse(level.Events.Any(e => e.Kind == LevelEventKind.BossCameo), "level 20 still has a cameo");
            StoryTrigger words = level.StoryTriggers.Single(t => t.Dialogue != null && t.Dialogue.Id == "Dlg_L20_Cameo");
            Assert.AreEqual(StoryTriggerKind.BossCameo, words.Kind, "not on a wave of its own");
            Assert.IsNull(words.Problem());
            Assert.IsTrue(StoryTriggerSelector.Matches(words, StoryEvent.BossCameo()));
            Assert.IsFalse(StoryTriggerSelector.Matches(words, StoryEvent.WaveStart(30)));
        }

        [Test]
        public void OnlyTheSpanThatFalls_IsAFocusMoment()
        {
            LevelDefinition level = Level("C1_19");
            foreach (RoadSpan span in level.Spans)
            {
                Assert.AreEqual(level.Routes.Any(route => route.PathIndex == span.PathIndex), span.Focus, $"the span of path {span.PathIndex}");
            }
        }

        [Test]
        public void WordsAboutARoad_ListenToARoadThatOpensOrCloses()
        {
            int found = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:LevelDefinition", new[] { DataRoot + "/Levels" }))
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (StoryTrigger words in level.StoryTriggers.Where(t => t.Kind == StoryTriggerKind.RouteChanged))
                {
                    found++;
                    Assert.IsTrue(level.Routes.Any(route => route.PathIndex == words.PathIndex), $"{level.name}: {words.Dialogue.Id} waits for path {words.PathIndex}, which never changes");
                }
            }

            Assert.AreEqual(3, found, "Ember Shelf's crust, Kestrel Drop's span and the Obsidian Steps' glass (batch C2-L3)");
        }

        // ------------------------------------------------------------ the picture never moves the game

        [Test]
        public void ASpanThatFalls_LeavesTheGamesRandomStreamAlone()
        {
            UnityEngine.Random.State before = UnityEngine.Random.state;
            SpanCollapse fall = SpanCollapse.Create(null, Vector3.zero, Quaternion.identity, 2f, 1.5f, Color.grey, () => 0f, false);
            _made.Add(fall.gameObject);
            Assert.Greater(fall.transform.childCount, 10, "its pieces are made");
            Assert.AreEqual(JsonUtility.ToJson(before), JsonUtility.ToJson(UnityEngine.Random.state));
        }

        [Test]
        public void TheRandomStream_IsPutBackAfterAHold_AlsoWhenItThrows()
        {
            UnityEngine.Random.State before = UnityEngine.Random.state;
            float expected = UnityEngine.Random.value;
            UnityEngine.Random.state = before;
            Assert.Throws<InvalidOperationException>(() =>
            {
                using (RandomHold.Begin())
                {
                    Assert.That(UnityEngine.Random.value, Is.InRange(0f, 1f));
                    throw new InvalidOperationException();
                }
            });
            Assert.AreEqual(expected, UnityEngine.Random.value);
        }

        // ------------------------------------------------------------ burrow rocks

        [Test]
        public void TheBurrowRocks_LieBesideTheRoad_OnGroundNobodyNeeds()
        {
            LevelDefinition level = Level(Drillhead);
            Assert.AreEqual(level.BurrowSpots.Length, level.BurrowRocks.Length, "a rock for every spot");
            var closed = new HashSet<Vector2Int>(level.ClearedCells);
            closed.UnionWith(level.BlockedCells);
            foreach (Vector2 rock in level.BurrowRocks)
            {
                float nearestRoad = level.Road.Cells.Min(cell => Vector2.Distance(cell, rock));
                Assert.That(nearestRoad, Is.InRange(LevelDefinition.BurrowRockRadius + 0.5f, 4f), $"{rock}: beside the road");
                for (int x = 0; x < level.GridSize.x; x++)
                {
                    for (int y = 0; y < level.GridSize.y; y++)
                    {
                        var cell = new Vector2Int(x, y);
                        if (!LevelDefinition.UnderBurrowRock(rock, cell))
                        {
                            continue;
                        }

                        Assert.IsFalse(level.Road.IsRoad(cell), $"{cell}: no road under {rock}");
                        Assert.IsTrue(closed.Contains(cell), $"{cell}: no tower under {rock}");
                        CollectionAssert.DoesNotContain(level.SecondLineCells, cell);
                        CollectionAssert.DoesNotContain(level.MineCells, cell);
                        foreach (BlockadeSpot gate in level.Blockades)
                        {
                            Assert.Greater((gate.Cell - cell).magnitude, GateReach, $"{cell}: in the kill zone of {gate.Cell}");
                        }
                    }
                }
            }
        }

        // ------------------------------------------------------------ the film's numbers

        [Test]
        public void TheFilm_IsSummedPerCreature_OncePerSecond()
        {
            var tally = new FilmTally<string>(1f, 1f, 8, 4);
            var shown = new List<(string, float)>();
            tally.Shown += (owner, sum, weight, place) => shown.Add((owner, sum));
            for (int pulse = 0; pulse < 10; pulse++)
            {
                tally.Add("bulwark", 2f, 155f);
                tally.Tick(0.1f, 1f);
            }

            tally.Tick(0.05f, 1f);
            Assert.AreEqual(1, shown.Count, "one number, not one a pulse");
            Assert.AreEqual("bulwark", shown[0].Item1);
            Assert.AreEqual(20f, shown[0].Item2, 2.01f);
            tally.Tick(1f, 1f);
            tally.Tick(1f, 1f);
            Assert.AreEqual(0, tally.Count, "its film is over: forgotten");
        }

        [Test]
        public void HundredsOfCoatedCreatures_ShowOnlyTheHeaviest()
        {
            const int places = 6;
            var tally = new FilmTally<object>(1f, 1f, 40, places);
            var weights = new float[places];
            var replaced = 0;
            tally.Shown += (owner, sum, weight, place) =>
            {
                replaced += weights[place] > 0f ? 1 : 0;
                weights[place] = weight;
            };
            for (int i = 0; i < 300; i++)
            {
                tally.Add(new object(), 5f, 10f + i);
            }

            var boss = new object();
            tally.Add(boss, 50f, 1000000f);
            Assert.LessOrEqual(tally.Count, 40);
            tally.Tick(1f, 1f);
            CollectionAssert.Contains(weights, 1000000f, "the boss always has its number");
            Assert.AreEqual(1 + places - 1, weights.Count(weight => weight >= 10f + 300 - places), "and the rest are the heaviest");

            // A light creature never takes a place from a heavy one that still shows.
            var light = new object();
            tally.Add(light, 5f, 1f);
            tally.Remove(light, 1f);
            CollectionAssert.DoesNotContain(weights, 1f);
        }

        // ------------------------------------------------------------ bridge tiles

        [TestCase("C1_08", true)]
        [TestCase("C1_18", false)]
        public void BridgeTiles_LieOnlyWhereTheRoadRunsThroughLiquid(string key, bool bridged)
        {
            LevelDefinition level = Level(key);
            var field = new GameObject("Field");
            _made.Add(field);
            var instancer = EnvironmentInstancer.Create(field.transform);
            int tiles = CausewayBuilder.Build(level, level.Theme.Environment, instancer, false);
            Assert.AreEqual(bridged, tiles > 0, $"{key}: {tiles} tiles");
        }

        // ------------------------------------------------------------ the play log

        [Test]
        public void ThePlayLog_TellsAWave_ItsMoneyBySource_AndTheEnd()
        {
            LevelDefinition level = Level("C1_03");
            var wallet = new Wallet(300, false);
            var context = new LevelContext(level, Medium(), wallet, new Health(800f), new TargetRegistry(), new StructureRegistry(), null, null, null, null, 16, false);
            var lines = new List<string>();
            float now = 0f;
            var recorder = new PlayLogRecorder(context, () => now, lines.Add);
            recorder.Start(level.name, "Medium", new[] { new UpgradeLevel { Id = "range \"x\"", Level = 2 }, new UpgradeLevel { Id = "none", Level = 0 } }, "0.1");
            StringAssert.Contains("\"upgrades\":{\"range \\\"x\\\"\":2}", lines[0]);
            StringAssert.Contains("\"money\":300", lines[0]);

            context.WaveNumber = 1;
            context.WaveStarted.Raise();
            now = 12.5f;
            wallet.TrySpend(120);
            wallet.Add(40);
            context.TowerSold.Raise();
            wallet.Add(7);
            Assert.AreEqual(1, lines.Count, "the wave is still going");

            // Called early: the bonus lands before the next wave starts, but is named after it.
            wallet.Add(25);
            context.WaveNumber = 2;
            context.WaveStarted.Raise();
            context.WaveCalledEarly.Raise(25);
            Assert.AreEqual(2, lines.Count);
            StringAssert.Contains("\"type\":\"wave\",\"wave\":1", lines[1]);
            StringAssert.Contains("\"sold\":40", lines[1]);
            StringAssert.Contains("\"early_call\":0", lines[1]);
            StringAssert.Contains("\"other\":7", lines[1]);
            StringAssert.Contains("\"spent\":120", lines[1]);
            StringAssert.Contains("\"t_end\":12.5", lines[1]);

            context.Outcome = LevelOutcome.Won;
            context.Changed.Raise();
            context.Changed.Raise();
            Assert.AreEqual(4, lines.Count, "the last wave and one end");
            StringAssert.Contains("\"early_call\":25", lines[2]);
            StringAssert.Contains("\"type\":\"end\",\"result\":\"won\",\"wave\":2", lines[3]);
            foreach (string line in lines)
            {
                Assert.IsNotNull(JsonUtility.FromJson<AnyLine>(line).type, line);
            }

            wallet.Add(5);
            context.WaveStarted.Raise();
            Assert.AreEqual(4, lines.Count, "it has let go of the game");
        }

        [Serializable]
        private sealed class AnyLine
        {
            public string type;
        }

        [Test]
        public void ALogThatCannotBeWritten_NeverReachesTheGame()
        {
            string file = Path.GetTempFileName();
            try
            {
                // Its folder is a file, so every write must fail.
                var log = new PlayLogFile(Path.Combine(file, "sub", "game.jsonl"));
                Assert.DoesNotThrow(() => log.Append("{}"));
                Assert.IsTrue(log.Failed);
                Assert.DoesNotThrow(() => log.Append("{}"));
            }
            finally
            {
                File.Delete(file);
            }

            var wallet = new Wallet(100, false);
            var context = new LevelContext(Level("C1_03"), Medium(), wallet, new Health(800f), new TargetRegistry(), new StructureRegistry(), null, null, null, null, 16, false);
            var recorder = new PlayLogRecorder(context, () => 0f, _ => throw new IOException("no disk"));
            context.WaveNumber = 1;
            context.WaveStarted.Raise();
            context.WaveNumber = 2;
            Assert.DoesNotThrow(() => context.WaveStarted.Raise(), "a writer that throws");
            Assert.IsTrue(recorder.Finished, "ends the log");
            Assert.DoesNotThrow(() => wallet.Add(5));
        }

        [Test]
        public void ThePlayLog_LiesInTheProjectsLogs_AndOnlyFollowsAPlayer()
        {
            string path = PlayLogFile.PathFor("P", new DateTime(2026, 11, 29, 16, 5, 9), "Level_C1_20", "Very Hard").Replace('\\', '/');
            Assert.AreEqual("P/Logs/Playtests/2026-11-29_16-05-09_Level_C1_20_Very-Hard.jsonl", path);

            Assert.IsTrue(PlayLogHook.ShouldRecord(true, false, false, null), "a player's game");
            Assert.IsFalse(PlayLogHook.ShouldRecord(false, false, false, null), "a bot's or a tool's");
            Assert.IsFalse(PlayLogHook.ShouldRecord(true, true, false, null), "the boss arena");
            Assert.IsFalse(PlayLogHook.ShouldRecord(true, false, true, null), "a batch editor");
            Assert.IsTrue(PlayLogHook.ShouldRecord(false, false, true, "1"), "asked for");
            Assert.IsFalse(PlayLogHook.ShouldRecord(true, false, false, "0"), "switched off");
        }
    }
}
