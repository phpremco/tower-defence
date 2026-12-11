using System;
using System.Collections;
using System.Collections.Generic;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// C2-F1 in Play Mode, on the split-base test map (<c>Level_SplitProof</c>, no campaign level): the base stands between
    /// the two road ends, the hero has a post at each of its doors, and creatures sent down both roads strike the base, each
    /// from its own side. The strike run plays a copy in memory without gates or hero and with waves of its own.
    /// </summary>
    public sealed class SplitBaseSceneTests
    {
        private const string LevelPath = "Assets/_Project/Data/TestLevels/Level_SplitProof.asset";
        private const string WalkerPath = "Assets/_Project/Data/Enemies/Cragback.asset";
        private const int Waves = 2;
        private const int WalkersPerRoad = 2;
        private const float StartDelay = 1f;
        // A fixed step of game time per frame (ruling 242): batch frames are short, so the limits are counted in game time.
        private const float Step = 0.05f;
        private const float GameSecondsLimit = 600f;
        private const int FrameLimit = 60000;
        private const int Seed = 7;
        // A creature that strikes the base stands at its side, within this many cells of its centre.
        private const float StrikeReachCells = 4f;
        private const float Tolerance = 0.01f;

        private LevelContext _context;
        private readonly Dictionary<Enemy, bool> _fromMain = new Dictionary<Enemy, bool>();

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            _context?.EnemySpawned.Unsubscribe(OnSpawned);
            _fromMain.Clear();
        }

        [UnityTest]
        public IEnumerator TheBase_StandsBetweenTheRoadEnds_WithAHeroPostAtEachDoor()
        {
            yield return Load(null, null);
            LevelDefinition level = _context.Level;
            List<int> approaches = BaseFronts.ApproachPaths(level);
            Assert.AreEqual(2, approaches.Count);
            Vector3 main = level.Road.CentreOf(BaseFronts.EndOf(level, approaches[0]));
            Vector3 far = level.Road.CentreOf(BaseFronts.EndOf(level, approaches[1]));
            Vector3 middle = (main + far) * 0.5f;
            Assert.AreEqual(middle.x, _context.Base.Position.x, Tolerance, "the base stands between the two road ends");
            Assert.AreEqual(middle.z, _context.Base.Position.z, Tolerance, "the base stands between the two road ends");
            Assert.IsNotNull(_context.Hero);
            Assert.AreEqual(level.Blockades.Length + approaches.Count, _context.Hero.PostCount, "a post per gate and one per door of the base");
            Assert.AreEqual(level.Blockades.Length + approaches.Count, _context.HeroPostNames.Length);
        }

        [UnityTest]
        public IEnumerator CreaturesOnBothRoads_StrikeTheBase_EachFromItsOwnSide()
        {
            var walker = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(WalkerPath);
            Assert.IsNotNull(walker);
            var source = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            Assert.IsNotNull(source, "the proof map is made by ProjectGenerator.ApplySplitProofLevel");
            List<int> approaches = BaseFronts.ApproachPaths(source);
            yield return Load(OpenField, OwnWaves(walker, approaches));
            Vector3 inbound = BaseFronts.InboundAt(_context.Level, approaches[0]);
            float reach = StrikeReachCells * _context.Level.CellSize;
            int mainStrikes = 0;
            int farStrikes = 0;
            float health = _context.BaseHealth.Current;
            yield return Until(() =>
            {
                if (_context.BaseHealth.Current < health)
                {
                    // Every creature at the base when it loses health is counted on the side it stands on, against the road it came down.
                    foreach (KeyValuePair<Enemy, bool> pair in _fromMain)
                    {
                        Enemy enemy = pair.Key;
                        if (!enemy.IsAlive || Vector3.Distance(enemy.transform.position, _context.Base.Position) > reach)
                        {
                            continue;
                        }

                        bool mainSide = Vector3.Dot(enemy.transform.position - _context.Base.Position, inbound) < 0f;
                        Assert.AreEqual(pair.Value, mainSide, "a creature strikes the base from the side of the road it came down");
                        mainStrikes += pair.Value ? 1 : 0;
                        farStrikes += pair.Value ? 0 : 1;
                    }
                }

                health = _context.BaseHealth.Current;
                return mainStrikes > 0 && farStrikes > 0;
            }, "strikes on the base from both roads");
        }

        // ---------------------------------------------------------------- the level

        private IEnumerator Load(Action<SerializedObject> change, WaveDefinition[] waves)
        {
            SaveGuard.AssertIsolated();
            SceneManager.LoadScene(SceneNames.Boot);
            yield return null;
            yield return null;
            SaveGuard.UseMemoryProgress();
            var catalog = Services.Get<CampaignCatalog>();
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            Assert.IsNotNull(level, "the proof map is made by ProjectGenerator.ApplySplitProofLevel");
            LevelDefinition played = change != null ? Changed(level, change) : level;
            Services.Register(new LevelSession(played, catalog.Difficulties[1], false, null, waves, -1, Seed));
            Time.captureDeltaTime = Step;
            SceneManager.LoadScene(SceneNames.Level);
            yield return Until(() => Services.TryGet(out _context) && _context.Level != null && _context.Base != null, "the level");
            _fromMain.Clear();
            _context.EnemySpawned.Subscribe(OnSpawned);
        }

        // Which road a creature came down: the main road enters at the west edge, the far road at the east edge.
        private void OnSpawned(Enemy enemy) => _fromMain[enemy] = enemy.transform.position.x < _context.Base.Position.x;

        // No gates and no hero: nothing holds the creatures before the base; no story to interrupt.
        private static void OpenField(SerializedObject level)
        {
            level.FindProperty("_blockades").arraySize = 0;
            level.FindProperty("_story").arraySize = 0;
            level.FindProperty("_hero").objectReferenceValue = null;
        }

        // Each wave sends the same walkers down every road that reaches the base.
        private static WaveDefinition[] OwnWaves(EnemyDefinition walker, List<int> approaches)
        {
            var waves = new WaveDefinition[Waves];
            for (int w = 0; w < Waves; w++)
            {
                var groups = new List<SpawnGroup>();
                foreach (int path in approaches)
                {
                    groups.Add(new SpawnGroup { Enemy = walker, Count = WalkersPerRoad, Interval = 1f, Delay = 0f, Source = SpawnSource.Gate, PathIndex = path });
                }

                waves[w] = new WaveDefinition(groups, 0f, StartDelay);
            }

            return waves;
        }

        // A copy in memory: no asset on disk is touched. It is kept until Play Mode ends, because the level still uses it.
        private static T Changed<T>(T asset, Action<SerializedObject> change) where T : Object
        {
            T copy = Object.Instantiate(asset);
            copy.hideFlags = HideFlags.DontSave;
            var so = new SerializedObject(copy);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            return copy;
        }

        // Waits in game time, letting any conversation pass; the level must not end or stall on the way.
        private IEnumerator Until(Func<bool> done, string what)
        {
            float waited = 0f;
            for (int frame = 0; !done(); frame++)
            {
                Assert.Less(frame, FrameLimit, $"no {what} after {FrameLimit} frames");
                if (_context != null && _context.Dialogue != null && _context.Dialogue.IsPlaying)
                {
                    _context.Dialogue.SkipConversation();
                }

                Assert.IsTrue(_context == null || _context.Outcome == LevelOutcome.Running, $"the level ended before {what}");
                waited += Time.deltaTime;
                Assert.Less(waited, GameSecondsLimit, $"waited too long for {what}");
                yield return null;
            }
        }
    }
}
