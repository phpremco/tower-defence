using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Bosses;
using Game.Enemies;
using Game.Levels;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// Round FIX1 (Remco, C2_20 Medium, 2026-12-15): the Cinder Matriarch stood at the bank of her pool for eight minutes.
    /// Her first act after the rise was a hunt for a Cryo she found no room to strike (a Cryo in a block of guns); the hunt
    /// gave up before it took her back to the road, and nothing else ever did. On the lava arena, Medium, from the real
    /// start (<see cref="RoundP2Field"/>): such a Cryo is built while she swims to the bank, and she must be on her road
    /// and walking it soon after her rise. Only in a worker copy.
    /// </summary>
    public sealed class RoundFix1BossRoadTests
    {
        private const string ArenaPath = "Assets/_Project/Data/Levels/Arena/Arena_Lava.asset";
        private const string MatriarchPath = "Assets/_Project/Data/Enemies/CinderMatriarch.asset";
        private const string CryoPath = "Assets/_Project/Data/Towers/Cryo.asset";
        private const string RiflePath = "Assets/_Project/Data/Towers/PulseRifle.asset";
        private const float Lethal = 1e9f;
        // The Cryo's block lies this many cells from where she comes up, at most: well inside her hunting reach.
        private const float BlockNearCells = 8f;
        // Game seconds after her rise within which she must have set off along her road, and how far she must get then.
        private const float OnTheRoadWithin = 20f;
        private const float WalkSeconds = 10f;
        private const float WalkCells = 1f;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private readonly RoundP2Field _f = new RoundP2Field();
        private readonly List<Enemy> _others = new List<Enemy>();

        private static EnemyDefinition Matriarch => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(MatriarchPath);

        private static LevelDefinition Arena => AssetDatabase.LoadAssetAtPath<LevelDefinition>(ArenaPath);

        [OneTimeSetUp]
        public void OnlyInAWorkerCopy() => SaveGuard.AssertIsolated();

        [SetUp]
        public void CountProblems() => _f.CountProblems();

        [TearDown]
        public void CleanUp() => _f.CleanUp();

        // Catches a boss left standing off its road with no act: after a hunt with no room to strike she is on her road
        // and walks it.
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator AHuntWithNoRoomToStrike_RightAfterHerRise_LeavesHerOnHerRoad_Walking()
        {
            Assert.IsNotNull(Matriarch, "her data is missing");
            Assert.IsNotNull(Arena, "the lava arena is missing");
            yield return _f.Load(null, seen: true, level: Arena, boss: Matriarch);
            _f.Context.EnemySpawned.Subscribe(OnSpawned);
            yield return _f.Deploy();
            _f.Speed(2);

            // While she swims to the bank: a Cryo in a full ring of guns near where she comes up. The guns answer it
            // (ruling 179), so she goes for it, and the ring leaves her no place to stand and strike.
            yield return _f.SkippingLinesUntil(() =>
            {
                KillTheOthers();
                return _f.Boss != null && _f.Boss.IsAlive && _f.Brain != null && _f.Brain.State == "Entrance" && _f.Boss.ReturnsTo.HasValue;
            }, "her swim to the bank");
            Vector2Int middle = FreeBlockNear(_f.Boss.ReturnsTo.Value, BlockNearCells);
            Build(CryoPath, middle);
            for (int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    if (x != 0 || y != 0)
                    {
                        Build(RiflePath, middle + new Vector2Int(x, y));
                    }
                }
            }

            bool unreachable = false;
            float roseAt = -1f;
            float roadAt = -1f;
            yield return _f.SkippingLinesUntil(() =>
            {
                KillTheOthers();
                unreachable |= Unreachable() > 0;
                if (roseAt < 0f && _f.Brain.State != "Entrance" && _f.Brain.State != "Bursting" && _f.Brain.State != "Roar")
                {
                    roseAt = Time.time;
                }

                if (roseAt >= 0f && !_f.Boss.IsDirected && _f.Brain.State == "Road")
                {
                    roadAt = Time.time;
                }

                return roadAt >= 0f || (roseAt >= 0f && Time.time - roseAt > OnTheRoadWithin) || !_f.Boss.IsAlive;
            }, "her road after the rise");

            if (!unreachable)
            {
                Assert.Inconclusive("the block left her room to strike: the case of the bug was not built here");
            }

            Assert.IsTrue(_f.Boss.IsAlive, "she died before the case could be read");
            Assert.GreaterOrEqual(roadAt, 0f, $"she stood off her road {OnTheRoadWithin} game seconds after her rise (state {_f.Brain.State})");
            Assert.GreaterOrEqual(_f.Brain.Record.RoadReturns, 1, "she reached her road without the brain's return: the case was another");

            float from = _f.Boss.PathProgress;
            float until = Time.time + WalkSeconds;
            yield return _f.SkippingLinesUntil(() =>
            {
                KillTheOthers();
                return Time.time >= until || !_f.Boss.IsAlive;
            }, WalkSeconds + " game seconds on her road");
            Assert.Greater(_f.Boss.PathProgress - from, WalkCells * _f.Cell, "she does not walk her road");
            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }

        private void OnSpawned(Enemy enemy)
        {
            if (enemy.Definition.Boss == null)
            {
                _others.Add(enemy);
            }
        }

        // Nothing but her walks, and the base holds while she is watched.
        private void KillTheOthers()
        {
            _f.Context.BaseHealth.Heal(_f.Context.BaseHealth.Max);
            for (int i = _others.Count - 1; i >= 0; i--)
            {
                Enemy other = _others[i];
                if (other != null && other.IsAlive && other.Definition != Matriarch.Boss.Hunt.Hatchling && other.Definition != Matriarch.Boss.Hunt.Egg)
                {
                    other.Health.TakeDamage(Lethal);
                }

                _others.RemoveAt(i);
            }
        }

        // The towers her hunt has given up on for now (HuntSignature's own set).
        private int Unreachable()
        {
            if (!(_f.Brain.Signature is HuntSignature hunt))
            {
                return 0;
            }

            var set = (HashSet<Tower>)typeof(HuntSignature).GetField("_unreachable", Hidden).GetValue(hunt);
            return set.Count;
        }

        // The middle of the nearest three by three block of free pads to a point, within a few cells of it.
        private Vector2Int FreeBlockNear(Vector3 point, float maxCells)
        {
            var placement = Object.FindAnyObjectByType<PlacementController>();
            MethodInfo canBuild = typeof(PlacementController).GetMethod("CanBuildTower", Hidden);
            GridMap grid = _f.Context.Level.Grid;
            Vector2Int best = new Vector2Int(-1, -1);
            float bestDistance = maxCells * _f.Cell;
            for (int x = 1; x < grid.Size.x - 1; x++)
            {
                for (int y = 1; y < grid.Size.y - 1; y++)
                {
                    var cell = new Vector2Int(x, y);
                    float distance = RoundP2Field.Flat(grid.CellToWorld(cell), point);
                    if (distance <= bestDistance && BlockFree(placement, canBuild, cell))
                    {
                        bestDistance = distance;
                        best = cell;
                    }
                }
            }

            Assert.GreaterOrEqual(best.x, 0, "no free block of pads near " + point);
            return best;
        }

        private static bool BlockFree(PlacementController placement, MethodInfo canBuild, Vector2Int middle)
        {
            for (int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    if (!(bool)canBuild.Invoke(placement, new object[] { middle + new Vector2Int(x, y) }))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        // Straight onto the cell, as RoundC2F9FightTests.Build does (the arena's tower bar holds no Cryo).
        private static Tower Build(string path, Vector2Int cell)
        {
            var placement = Object.FindAnyObjectByType<PlacementController>();
            var tower = AssetDatabase.LoadAssetAtPath<TowerDefinition>(path);
            MethodInfo create = typeof(PlacementController).GetMethod("CreateTower", Hidden);
            var built = (Tower)create.Invoke(placement, new object[] { tower, cell, false });
            Assert.IsNotNull(built, path + " was not built");
            return built;
        }
    }
}
