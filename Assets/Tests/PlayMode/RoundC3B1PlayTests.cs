using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Combat;
using Game.Core;
using Game.Economy;
using Game.Enemies;
using Game.Hero;
using Game.Levels;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// C3-B1 in Play Mode, on Northern Crown's proof maps 6 to 10 (<c>Level_C3_Proof06</c> to <c>10</c>, no campaign
    /// levels): the Hoarweaver mends what it is tied to and lets go when it falls or acid stops the healing, all three new
    /// creatures attack and die with their own clips, a shell of the Corrosive Blast wets a group, the slash of the Arc
    /// Blade jumps on, and Relay Nine's whiteout snows.
    /// </summary>
    public sealed class RoundC3B1PlayTests
    {
        private const string Data = "Assets/_Project/Data/";
        private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        private const float Step = 0.05f;
        private const float GameSecondsLimit = 300f;
        private const int FrameLimit = 30000;
        private const int Seed = 7;
        private const float Deadly = 100000f;

        // Halfway down the maps' first leg (LevelSpecs.NorthProofOf).
        private static readonly Vector2Int FirstLeg = new Vector2Int(12, 3);

        private LevelContext _context;
        private PlacementController _placement;

        [TearDown]
        public void TearDown() => Time.captureDeltaTime = 0f;

        [UnityTest]
        public IEnumerator TheHoarweaver_MendsWhatWalksBesideIt_UntilItFalls()
        {
            yield return Load("06", Wave(("Prowler", 3, 0.5f, 0f), ("Hoarweaver", 1, 1f, 0.5f)));
            Enemy weaver = null;
            yield return Until(() => (weaver = Find("Hoarweaver", _ => true)) != null, "the Hoarweaver");
            Enemy hurt = null;
            yield return Until(() => (hurt = Find("Prowler", e => (e.Position - weaver.Position).magnitude < 1.2f)) != null, "a Prowler beside it");
            float full = hurt.Health.Max;
            hurt.Health.TakeDamage(full * 0.5f);
            float wounded = hurt.Health.Current;
            yield return Until(() => hurt.Mender != null, "a thread");
            Assert.AreSame(weaver.GetComponent<FrostThreads>(), hurt.Mender);
            yield return Until(() => hurt.Health.Current > wounded + full * 0.05f, "the body to knit back");
            Assert.IsNotNull(GameObject.Find("Thread"), "the thread is seen");
            Assert.Less(hurt.MendedPoints, full * weaver.Definition.Mend.LifeShare + 0.01f);

            weaver.Health.TakeDamage(Deadly, Health.IgnoreArmour);
            yield return null;
            yield return null;
            Assert.IsNull(hurt.Mender, "no weaver, no thread");
            float then = hurt.Health.Current;
            for (int i = 0; i < 20; i++)
            {
                yield return null;
            }

            Assert.LessOrEqual(hurt.Health.Current, then, "and nothing mends it any more");
        }

        [UnityTest]
        public IEnumerator AFilmOfAcid_StopsTheMending()
        {
            yield return Load("08", Wave(("Lichenhide", 3, 1.2f, 0f), ("Hoarweaver", 2, 1f, 0.5f)));
            Enemy wet = null;
            Tower gun = Build("CorrosiveBlast", CellBesideTheRoad());
            yield return Until(() => (wet = Find("Lichenhide", e => e.IsConditioned)) != null, "a wet Lichenhide");
            Assert.AreEqual(0f, wet.Health.HealFactor, 0.001f);
            yield return null;
            yield return null;
            Assert.IsNull(wet.Mender, "a thread finds nothing to hold on a wet body");
            Assert.IsFalse(gun.IsWrecked);
        }

        [UnityTest]
        public IEnumerator EachNewCreature_AttacksWhatBarsIt_AndDiesInItsOwnBody([Values("Hoarweaver", "HoarMatron", "Floebreaker")] string creature)
        {
            yield return Load("06", Wave((creature, 1, 1f, 0f)));
            Enemy biter = null;
            _context.EnemySpawned.Subscribe(enemy => enemy.Attacked += _ => biter = enemy.Definition.name == creature ? enemy : biter);
            yield return Until(() => biter != null && biter.IsAlive, "a blow of the " + creature);
            foreach (ModelClipRole role in new[] { ModelClipRole.Move, ModelClipRole.Attack, ModelClipRole.Death, ModelClipRole.Power })
            {
                Assert.IsTrue(biter.GetComponent<EnemyView>().HasClip(role), $"{creature} has its own {role}");
            }

            Assert.AreEqual(0f, biter.transform.position.y, 0.25f, "on the ground, not over it");
            biter.Health.TakeDamage(Deadly, Health.IgnoreArmour);
            Assert.IsFalse(biter.IsAlive);
            yield return null;
            Assert.IsNotNull(Object.FindAnyObjectByType<ModelCorpse>(), "it leaves its own body, not a shape");
        }

        [UnityTest]
        public IEnumerator OneShellOfTheCorrosiveBlast_WetsAWholeGroup()
        {
            yield return Load("07", Wave(("Siftjaw", 1, 1f, 0f), ("Lichenhide", 6, 0.5f, 0f)));
            Build("CorrosiveBlast", CellBesideTheRoad());
            int most = 0;
            yield return Until(() =>
            {
                int wet = 0;
                foreach (Enemy enemy in Object.FindObjectsByType<Enemy>())
                {
                    wet += enemy.IsAlive && enemy.IsConditioned ? 1 : 0;
                }

                most = Mathf.Max(most, wet);
                return most >= 3;
            }, "three wet bodies after a shell");
        }

        [UnityTest]
        public IEnumerator TheArcBlade_JumpsFromTheSlashedCreature_ToOnesBesideIt()
        {
            yield return Load("10", Wave(("Lichenhide", 4, 0.5f, 0f)), arcBlade: true);
            Assert.IsNotNull(_context.Hero);
            int struck = 0;
            _context.Hero.Arced += points => struck = Mathf.Max(struck, points.Count);
            yield return Until(() => struck > 0, "an arc");
            Assert.That(struck, Is.InRange(2, 3), "the slashed creature and one or two more");
        }

        [UnityTest]
        public IEnumerator RelayNinesWhiteout_SnowsWhileThePreviewIsBlank_AndLifts()
        {
            yield return Load("10", Wave(("Skitter", 1, 1f, 60f)));
            var snow = Object.FindAnyObjectByType<SquallSnowView>();
            Assert.IsNotNull(snow);
            Assert.IsNull(snow.Snow, "no flakes before the squall");
            int from = WhiteoutFrom();
            _context.Events.BeginWave(from - 1);
            Assert.IsNotNull(snow.Snow);
            Assert.Greater(snow.Snow.emission.rateOverTime.constant, 0f);
            for (int i = 0; i < 40; i++)
            {
                yield return null;
            }

            Assert.Greater(snow.Snow.particleCount, 50);
            _context.Events.BeginWave(from + 10);
            Assert.AreEqual(0f, snow.Snow.emission.rateOverTime.constant, "it lifts");
        }

        // The proof map's own whiteout, as its asset has it.
        private int WhiteoutFrom()
        {
            foreach (LevelEvent e in _context.Level.Events)
            {
                if (e.Kind == LevelEventKind.Whiteout)
                {
                    return e.FromWave;
                }
            }

            Assert.Fail("the map has no whiteout");
            return 0;
        }

        // ---------------------------------------------------------------- the level

        private IEnumerator Load(string look, WaveDefinition wave, bool arcBlade = false)
        {
            SaveGuard.AssertIsolated();
            SceneManager.LoadScene(SceneNames.Boot);
            yield return null;
            yield return null;
            SaveGuard.UseMemoryProgress();
            if (arcBlade)
            {
                Services.Get<ProgressService>().UnlockHeroPerk(AssetDatabase.LoadAssetAtPath<HeroPerkDefinition>(Data + "Hero/Perks/Perk_ArcBlade.asset").Id);
            }

            var catalog = Services.Get<CampaignCatalog>();
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{Data}TestLevels/Level_C3_Proof{look}.asset");
            Assert.IsNotNull(level, "the proof map is made by ProjectGenerator.ApplyNorthProofLevels");
            Services.Register(new LevelSession(level, catalog.Difficulties[1], false, null, new[] { wave }, -1, Seed));
            Time.captureDeltaTime = Step;
            _context = null;
            SceneManager.LoadScene(SceneNames.Level);
            yield return Until(() => Services.TryGet(out _context) && _context.Level != null && _context.Base != null, "the level");
            yield return Until(() => !_context.InputBlocked && !_context.FocusActive, "the player's turn");
            _placement = Object.FindAnyObjectByType<PlacementController>();
        }

        private static WaveDefinition Wave(params (string Enemy, int Count, float Interval, float Delay)[] groups)
        {
            var list = new List<SpawnGroup>();
            foreach ((string enemy, int count, float interval, float delay) in groups)
            {
                var creature = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{Data}Enemies/{enemy}.asset");
                Assert.IsNotNull(creature, enemy);
                list.Add(new SpawnGroup { Enemy = creature, Count = count, Interval = interval, Delay = delay, Source = SpawnSource.Gate, PathIndex = 0 });
            }

            return new WaveDefinition(list, 0f, 1f);
        }

        private static Enemy Find(string creature, Predicate<Enemy> fits)
        {
            foreach (Enemy enemy in Object.FindObjectsByType<Enemy>())
            {
                if (enemy.IsAlive && enemy.Definition.name == creature && fits(enemy))
                {
                    return enemy;
                }
            }

            return null;
        }

        private bool Free(Vector2Int cell) => (bool)typeof(PlacementController).GetMethod("CanBuildTower", Hidden).Invoke(_placement, new object[] { cell });

        private Tower Build(string tower, Vector2Int cell)
        {
            var definition = AssetDatabase.LoadAssetAtPath<TowerDefinition>($"{Data}Towers/{tower}.asset");
            var built = (Tower)typeof(PlacementController).GetMethod("CreateTower", Hidden).Invoke(_placement, new object[] { definition, cell, false });
            var towers = (Dictionary<Vector2Int, Tower>)typeof(PlacementController).GetField("_towers", Hidden).GetValue(_placement);
            towers[cell] = built;
            object grid = typeof(PlacementController).GetField("_buildGrid", Hidden).GetValue(_placement);
            grid.GetType().GetMethod("Occupy").Invoke(grid, new object[] { cell });
            return built;
        }

        // The free cell nearest the middle of the first leg, so every gun built here covers the walk.
        private Vector2Int CellBesideTheRoad()
        {
            GridMap grid = _context.Level.Grid;
            var towers = (Dictionary<Vector2Int, Tower>)typeof(PlacementController).GetField("_towers", Hidden).GetValue(_placement);
            Vector3 at = _context.Level.Road.CentreOf(FirstLeg);
            Vector2Int best = default;
            float nearest = float.PositiveInfinity;
            for (int x = 0; x < grid.Size.x; x++)
            {
                for (int y = 0; y < grid.Size.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    float distance = (grid.CellToWorld(cell) - at).sqrMagnitude;
                    if (distance < nearest && !towers.ContainsKey(cell) && Free(cell))
                    {
                        nearest = distance;
                        best = cell;
                    }
                }
            }

            Assert.Less(nearest, 25f, "no free cell beside the road");
            return best;
        }

        private void SkipTalk()
        {
            if (_context != null && _context.Dialogue != null && _context.Dialogue.IsPlaying)
            {
                _context.Dialogue.SkipConversation();
            }
        }

        private IEnumerator Until(Func<bool> done, string what)
        {
            float waited = 0f;
            for (int frame = 0; !done(); frame++)
            {
                Assert.Less(frame, FrameLimit, $"no {what} after {FrameLimit} frames");
                SkipTalk();
                Assert.IsTrue(_context == null || _context.Outcome == LevelOutcome.Running, $"the level ended before {what}");
                waited += Time.deltaTime;
                Assert.Less(waited, GameSecondsLimit, $"waited too long for {what}");
                yield return null;
            }
        }
    }
}
