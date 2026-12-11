using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Core;
using Game.Economy;
using Game.Enemies;
using Game.Levels;
using Game.PathObjects;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// Round C2-F4 in Play Mode, the Decoy Beacon in a real level (copies in memory of Ashen Reach levels with the beacon
    /// on their bar; no asset on disk is touched). Set down through the game's own placement beside a dug-in Siftjaw, the
    /// beacon brings it up; its supply then holds the next one back; the next one is bitten by a Prowler that left the
    /// road for it. And the sensible bot, given the beacon on a level with diggers, sets at least one down.
    /// </summary>
    public sealed class RoundC2F4SceneTests
    {
        private const string LevelPath = "Assets/_Project/Data/Levels/Level_C2_01.asset";
        private const string BotLevel = "Level_C2_09";
        private const string DecoyPath = "Assets/_Project/Data/PathObjects/DecoyBeacon.asset";
        private const string EnemyFolder = "Assets/_Project/Data/Enemies";
        private const int Medium = 1;
        private const int Diggers = 6;
        private const int Biters = 6;
        // Tough enough to walk the whole road under the hero's and the gate's fire.
        private const float Toughness = 30f;
        private const float SpawnInterval = 1.5f;
        private const float StartDelay = 1f;
        // The biters come when the first beacon's cooldown is nearly over.
        private const float BitersAfter = 25f;
        // A last wave far off keeps the level running while the test watches.
        private const float LastWaveAfter = 600f;
        private const float Speed = 4f;
        private const float GameSecondsLimit = 200f;
        private const int FrameLimit = 60000;
        // A pad this much inside the beacon's call of a creature is close enough to try.
        private const float InsideCall = 0.6f;
        private const int PadSearch = 3;
        private const int Seed = 7;
        private const int BotSeed = 1;

        private static readonly FieldInfo CursorField = typeof(PlacementController).GetField("_cursor", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly MethodInfo PlacePathObject = typeof(PlacementController).GetMethod("TryPlacePathObject", BindingFlags.NonPublic | BindingFlags.Instance);

        private LevelContext _context;
        private float _timeScale;
        private readonly List<Enemy> _spawned = new List<Enemy>();
        private readonly List<PathObject> _placed = new List<PathObject>();

        [SetUp]
        public void SetUp()
        {
            _timeScale = Time.timeScale;
        }

        [TearDown]
        public void TearDown()
        {
            BalanceProbeTests.Override = null;
            Time.captureDeltaTime = 0f;
            Time.timeScale = _timeScale;
            _context?.EnemySpawned.Unsubscribe(OnSpawned);
            _context?.PathObjectSpawned.Unsubscribe(OnPlaced);
        }

        [UnityTest]
        public IEnumerator ABeacon_BringsADugInSiftjawUp_AndAProwlerLeavesTheRoadToBiteIt()
        {
            var decoy = AssetDatabase.LoadAssetAtPath<PathObjectDefinition>(DecoyPath);
            Assert.IsNotNull(decoy, "no Decoy Beacon asset");
            yield return Load(decoy);
            CollectionAssert.Contains(_context.Level.PathObjects, decoy, "the beacon is on this level's bar");
            Assert.IsTrue(_context.Stock.CanPlace(decoy));
            var placement = Object.FindAnyObjectByType<PlacementController>();
            Assert.IsNotNull(placement);
            int forcedUp = 0;
            int money = _context.Wallet.Money;

            Time.timeScale = Speed;
            // A Siftjaw underground with a free pad inside the beacon's call: the beacon is set down there.
            Enemy digger = null;
            yield return Until(() => (digger = SetDownBeside(placement, decoy, e => e.IsConcealed)) != null, "a dug-in Siftjaw beside a free pad");
            Assert.AreEqual(1, _placed.Count, "the game's own placement made it");
            PathObject first = _placed[0];
            Assert.IsNotNull(first.Lure);
            Assert.IsNotNull(first.GetComponent<PathObjectView>(), "it has its look");
            Assert.AreEqual(money - decoy.Cost, _context.Wallet.Money, "at its price");
            digger.GetComponent<HiddenWindow>().Surfaced += by => forcedUp += by ? 1 : 0;
            Enemy called = digger;
            yield return Until(() => called.IsLured && !called.IsConcealed, "the Siftjaw to come up for the beacon");
            Assert.AreEqual(1, forcedUp, "the beacon's call brought it up, not its own clock");
            Assert.IsFalse(called.GetComponent<HiddenWindow>().Phase == HiddenPhase.Hidden);

            // The supply: one at a time, and the next only after the cooldown.
            Assert.AreEqual(1, _context.Stock.Standing(decoy));
            Assert.IsFalse(_context.Stock.CanPlace(decoy));
            Assert.IsNull(SetDownBeside(placement, decoy, e => e.IsAlive), "a second beacon is refused while the first stands");
            Assert.AreEqual(1, _placed.Count);
            yield return Until(() => first == null || first.Lure == null || !first.Lure.IsAlive, "the first beacon to be spent");
            yield return Until(() => _context.Stock.CanPlace(decoy), "the cooldown");
            Assert.AreEqual(0, _context.Stock.Standing(decoy));

            // A Prowler on the road with a free pad inside the call: the second beacon, and it is bitten.
            Enemy prowler = null;
            yield return Until(() => (prowler = SetDownBeside(placement, decoy, e => e.Definition.name == "Prowler" && !e.IsBesieging)) != null, "a Prowler beside a free pad");
            Assert.AreEqual(2, _placed.Count);
            PathObject second = _placed[1];
            int bites = 0;
            Enemy biter = prowler;
            biter.Attacked += at =>
            {
                if (second != null && second.Lure != null && Vector3.Distance(at, second.Lure.Position) < 0.01f)
                {
                    bites++;
                }
            };
            Vector3 onRoad = biter.Position;
            yield return Until(() => bites > 0, "the Prowler's bite on the beacon");
            Assert.IsTrue(biter.IsLured);
            Assert.IsTrue(biter.IsBesieging, "it bites as it bites a gate");
            Assert.Less(second.Lure.HealthFraction, 1f, "the beacon took the bite");
            Vector3 offset = biter.Position - second.Lure.Position;
            offset.y = 0f;
            Assert.AreEqual(decoy.TriggerRadius, offset.magnitude, 0.1f, "it stands at the beacon, off the road it was on");
            Assert.Greater(Vector3.Distance(onRoad, biter.Position), 0.2f);
        }

        [UnityTest]
        [Timeout(3600000)]
        public IEnumerator TheSensibleBot_SetsABeaconDown_OnALevelWithDiggers()
        {
            var decoy = AssetDatabase.LoadAssetAtPath<PathObjectDefinition>(DecoyPath);
            Assert.IsNotNull(decoy, "no Decoy Beacon asset");
            CampaignCatalog catalog = BalancePipelineTests.Catalog();
            Assert.IsNotNull(catalog);
            int node = -1;
            for (int i = 0; i < catalog.Nodes.Count; i++)
            {
                if (catalog.Nodes[i].Level != null && catalog.Nodes[i].Level.name == BotLevel)
                {
                    node = i;
                }
            }

            Assert.GreaterOrEqual(node, 0, BotLevel + " is not on the map");
            LevelDefinition level = WithBeacon(catalog.Nodes[node].Level, decoy, keepStory: true);
            level.name = BotLevel;
            BalanceProbeTests.Override = new BalanceProbeTests.ProbeOverride
            {
                Level = level,
                Waves = null,
                StartingMoney = -1,
                Player = ProbePlayer.StateFor(catalog, node, Medium, false),
                Owned = BalanceProbeTests.OwnedTowers(catalog, node, Medium),
            };
            var results = new List<BalanceProbeTests.ProbeResult>();
            yield return BalanceProbeTests.Probe(new List<(int, int)> { (node, Medium) }, ProbeStrategy.SensibleBot(), results, BotSeed);
            BalanceProbeTests.Override = null;
            Assert.AreEqual(1, results.Count, "the probe recorded no run");
            BalanceProbeTests.ProbeResult run = results[0];
            int beacons = run.Moves.FindAll(m => m.Kind == Game.Balance.PlanStep.Decoy && m.Item == decoy.name).Count;
            Debug.Log($"[C2F4] sensible bot on {BotLevel} Medium seed {BotSeed}: {run.Outcome} at wave {run.Wave}/{run.WaveCount}, {beacons} beacons, {run.TowersBuilt} guns built, base {run.BaseHealth:0}/{run.BaseMax:0}");
            Assert.Greater(beacons, 0, "the bot never set a beacon down");
            Assert.Greater(run.TowersBuilt, 0, "and it still builds guns");
        }

        // ---------------------------------------------------------------- the level

        private IEnumerator Load(PathObjectDefinition decoy)
        {
            SaveGuard.AssertIsolated();
            SceneManager.LoadScene(SceneNames.Boot);
            yield return null;
            yield return null;
            SaveGuard.UseMemoryProgress();
            EnemyDefinition siftjaw = Creature("Siftjaw");
            EnemyDefinition prowler = Creature("Prowler");
            EnemyDefinition skitter = Creature("Skitter");
            var progress = Services.Get<ProgressService>();
            progress.MarkEnemySeen(siftjaw.name);
            progress.MarkEnemySeen(prowler.name);
            progress.MarkEnemySeen(skitter.name);
            var catalog = Services.Get<CampaignCatalog>();
            LevelDefinition copy = WithBeacon(AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath), decoy, keepStory: false);
            var waves = new[]
            {
                new WaveDefinition(new[] { Group(siftjaw, Diggers) }, 0f, StartDelay, Toughness),
                new WaveDefinition(new[] { Group(prowler, Biters) }, 0f, BitersAfter, Toughness),
                new WaveDefinition(new[] { Group(skitter, 1) }, 0f, LastWaveAfter),
            };
            Services.Register(new LevelSession(copy, catalog.Difficulties[Medium], false, null, waves, -1, Seed));
            SceneManager.LoadScene(SceneNames.Level);
            yield return Until(() => Services.TryGet(out _context) && _context.Level != null && _context.Stock != null, "the level");
            _spawned.Clear();
            _placed.Clear();
            _context.EnemySpawned.Subscribe(OnSpawned);
            _context.PathObjectSpawned.Subscribe(OnPlaced);
        }

        private static EnemyDefinition Creature(string id)
        {
            var creature = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{EnemyFolder}/{id}.asset");
            Assert.IsNotNull(creature, id);
            return creature;
        }

        private static SpawnGroup Group(EnemyDefinition enemy, int count) =>
            new SpawnGroup { Enemy = enemy, Count = count, Interval = SpawnInterval, Delay = 0f, Source = SpawnSource.Gate };

        // A copy in memory with the beacon on its bar. It is kept until Play Mode ends, because the level still uses it.
        private static LevelDefinition WithBeacon(LevelDefinition level, PathObjectDefinition decoy, bool keepStory)
        {
            Assert.IsNotNull(level);
            LevelDefinition copy = Object.Instantiate(level);
            copy.hideFlags = HideFlags.DontSave;
            var so = new SerializedObject(copy);
            if (!keepStory)
            {
                so.FindProperty("_story").arraySize = 0;
            }

            SerializedProperty bar = so.FindProperty("_pathObjects");
            bar.arraySize++;
            bar.GetArrayElementAtIndex(bar.arraySize - 1).objectReferenceValue = decoy;
            so.ApplyModifiedPropertiesWithoutUndo();
            return copy;
        }

        private void OnSpawned(Enemy enemy) => _spawned.Add(enemy);

        private void OnPlaced(PathObject pathObject) => _placed.Add(pathObject);

        // Tries the cells around every living creature that fits: the nearest first, each well inside the beacon's call of
        // it. The game's placement refuses whatever is no free pad. Returns the creature a beacon now stands beside.
        private Enemy SetDownBeside(PlacementController placement, PathObjectDefinition decoy, Predicate<Enemy> fits)
        {
            foreach (Enemy enemy in _spawned)
            {
                if (enemy == null || !enemy.IsAlive || !enemy.gameObject.activeInHierarchy || enemy.IsLured || !fits(enemy))
                {
                    continue;
                }

                Vector2Int at = _context.Level.Grid.WorldToCell(enemy.Position);
                var cells = new List<Vector2Int>();
                for (int x = -PadSearch; x <= PadSearch; x++)
                {
                    for (int y = -PadSearch; y <= PadSearch; y++)
                    {
                        var cell = new Vector2Int(at.x + x, at.y + y);
                        if (_context.Level.Grid.Contains(cell) && Flat(_context.Level.Grid.CellToWorld(cell), enemy.Position) <= decoy.Radius - InsideCall)
                        {
                            cells.Add(cell);
                        }
                    }
                }

                cells.Sort((a, b) => Flat(_context.Level.Grid.CellToWorld(a), enemy.Position).CompareTo(Flat(_context.Level.Grid.CellToWorld(b), enemy.Position)));
                int before = _placed.Count;
                foreach (Vector2Int cell in cells)
                {
                    CursorField.SetValue(placement, cell);
                    PlacePathObject.Invoke(placement, new object[] { decoy });
                    if (_placed.Count > before)
                    {
                        return enemy;
                    }
                }
            }

            return null;
        }

        private static float Flat(Vector3 a, Vector3 b)
        {
            Vector3 offset = a - b;
            offset.y = 0f;
            return offset.magnitude;
        }

        // ---------------------------------------------------------------- waiting

        // Waits in game time, letting any conversation pass; the level must not end on the way.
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
