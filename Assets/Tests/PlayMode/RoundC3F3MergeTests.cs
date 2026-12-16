using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Combat;
using Game.Core;
using Game.Economy;
using Game.Enemies;
using Game.Levels;
using Game.Towers;
using Game.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// C3-F3 in Play Mode, on the merge proof map (<c>Level_MergeProof</c>, no campaign level): two guns side by side become
    /// one through the tower menu, reached with the stick alone; the Arc Laser's beam runs on through a pack and the
    /// Shatter breaks a body its own cold holds, each with its own effect on screen; and the first win shows the
    /// combination the level teaches.
    /// </summary>
    public sealed class RoundC3F3MergeTests
    {
        private const string LevelPath = "Assets/_Project/Data/TestLevels/Level_MergeProof.asset";
        private const string Data = "Assets/_Project/Data/";
        private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        private const float Step = 0.05f;
        private const float GameSecondsLimit = 300f;
        private const int FrameLimit = 30000;
        private const int Seed = 7;
        private const int Purse = 5000;

        private static readonly string[] Parents = { "Cryo", "Railgun", "Laser", "Tesla" };

        // Halfway down the map's first leg (LevelSpecs.MergeProof).
        private static readonly Vector2Int FirstLeg = new Vector2Int(14, 3);

        private LevelContext _context;
        private PlacementController _placement;

        [TearDown]
        public void TearDown() => Time.captureDeltaTime = 0f;

        [UnityTest]
        public IEnumerator TwoGunsSideBySide_BecomeOne_WithTheStickAlone()
        {
            yield return Load(Wave("Skitter", 1, 1f, 60f));
            _context.Wallet.Add(Purse);
            (Vector2Int cell, Vector2Int beside) = PairOfFreeCells();
            Tower cryo = Build("Cryo", beside);
            Tower railgun = Build("Railgun", cell);
            railgun.SetLevel(1);
            int money = _context.Wallet.Money;

            // The A press on the gun opens its menu; the offer is on it at once.
            typeof(PlacementController).GetField("_cursor", Hidden).SetValue(_placement, cell);
            typeof(PlacementController).GetMethod("OnConfirmed", Hidden).Invoke(_placement, null);
            Assert.AreEqual(PlacementMode.TowerMenu, _context.Mode);
            CombineRecipe offer = _context.CombineOffer;
            Assert.IsNotNull(offer, "two parents side by side are offered their recipe");
            Assert.AreEqual("Shatter", offer.Result.name);
            yield return null;
            yield return null;
            yield return null;

            var combine = (Button)typeof(TowerMenuView).GetField("_combine", Hidden).GetValue(Object.FindAnyObjectByType<TowerMenuView>());
            Assert.IsTrue(combine.gameObject.activeInHierarchy && combine.IsInteractable(), "the button can be pressed");
            Assert.IsTrue(ReachedWithTheStick(combine), "the combine button is reached from where the menu's focus starts");
            ExecuteEvents.Execute(combine.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
            yield return null;

            var towers = (Dictionary<Vector2Int, Tower>)typeof(PlacementController).GetField("_towers", Hidden).GetValue(_placement);
            Assert.IsTrue(towers.TryGetValue(cell, out Tower merged), "one gun stands on the chosen cell");
            Assert.AreEqual("Shatter", merged.Definition.name);
            Assert.AreEqual(0, merged.LevelIndex, "the lower of the two levels");
            Assert.IsFalse(towers.ContainsKey(beside), "the other cell is free again");
            Assert.AreEqual(money - offer.Cost, _context.Wallet.Money);
            Assert.IsTrue(cryo == null && railgun == null, "both guns are gone");
        }

        [UnityTest]
        public IEnumerator TheArcLaser_RunsOnThroughAPack()
        {
            yield return Load(Wave("Skitter", 12, 0.4f, 1f));
            var jumps = new List<int>();
            Tower gun = Build("ArcLaser", CellBesideTheRoad());
            yield return Until(() =>
            {
                jumps.Clear();
                foreach (LineRenderer line in Object.FindObjectsByType<LineRenderer>())
                {
                    if (line.enabled && line.name == "JumpArc")
                    {
                        jumps.Add(line.positionCount);
                    }
                }

                return jumps.Count >= 2;
            }, "two arcs from creature to creature at once");
            Assert.IsFalse(gun.IsWrecked);
        }

        [UnityTest]
        public IEnumerator TheStormFlak_RunsOnThroughAFlock_AndLeavesTheRoadAlone()
        {
            yield return Load(Wave("Skyray", 8, 0.5f, 4f));
            Build("StormFlak", CellBesideTheRoad());
            yield return Until(() =>
            {
                foreach (LineRenderer line in Object.FindObjectsByType<LineRenderer>())
                {
                    if (line.enabled && line.name == "JumpArc" && line.positionCount >= 2)
                    {
                        return true;
                    }
                }

                return false;
            }, "an arc from flyer to flyer");

            yield return Load(Wave("Bulwark", 1, 1f, 1f));
            Enemy walker = null;
            _context.EnemySpawned.Subscribe(enemy => walker = enemy);
            Build("StormFlak", CellBesideTheRoad());
            yield return Until(() => walker != null, "a walker on the road");
            float full = walker.Health.Current;
            for (float waited = 0f; waited < 6f; waited += Time.deltaTime)
            {
                yield return null;
            }

            Assert.AreEqual(full, walker.Health.Current, 0.001f, "it never fires at the ground");
        }

        [UnityTest]
        public IEnumerator TheShatter_BreaksABodyItsOwnColdHolds()
        {
            yield return Load(Wave("Bulwark", 1, 1f, 1f));
            Enemy target = null;
            _context.EnemySpawned.Subscribe(enemy => target = enemy);
            Build("Shatter", CellBesideTheRoad());
            yield return Until(() => target != null && target.IsChilled, "a chilled Bulwark");
            float damage = AssetDatabase.LoadAssetAtPath<TowerDefinition>(Data + "Towers/Shatter.asset").GetLevel(0).Damage;
            float before = target.Health.Current;
            yield return Until(() => target.Health.Current < before - 0.01f || !target.IsAlive, "the second slug");
            if (target.IsAlive)
            {
                Assert.AreEqual(2f * damage, before - target.Health.Current, 1f, "the second slug lands twice, through the plates");
            }

            Assert.IsNotNull(GameObject.Find("BrokenIce"), "the ice bursts off it");
        }

        [UnityTest]
        public IEnumerator TheFirstWin_ShowsTheCombinationTheLevelTeaches()
        {
            yield return Load(Wave("Skitter", 1, 1f, 1f));
            for (int i = 0; i < 3; i++)
            {
                Build("ArcLaser", CellBesideTheRoad());
            }

            float waited = 0f;
            while (_context.Outcome == LevelOutcome.Running)
            {
                waited += Time.deltaTime;
                Assert.Less(waited, GameSecondsLimit, "the level is not won");
                SkipTalk();
                yield return null;
            }

            Assert.AreEqual(LevelOutcome.Won, _context.Outcome);
            string expected = Loc.Format("result.new_combination", AssetDatabase.LoadAssetAtPath<TowerDefinition>(Data + "Towers/Shatter.asset").DisplayName);
            for (int frame = 0; frame < FrameLimit; frame++)
            {
                SkipTalk();
                foreach (Text text in Object.FindObjectsByType<Text>())
                {
                    if (text.text == expected)
                    {
                        Assert.AreEqual("Shatter", _context.Result.NewRecipe.name);
                        yield break;
                    }
                }

                yield return null;
            }

            Assert.Fail("the result screen never names the combination");
        }

        // ---------------------------------------------------------------- the level

        private IEnumerator Load(WaveDefinition wave)
        {
            SaveGuard.AssertIsolated();
            SceneManager.LoadScene(SceneNames.Boot);
            yield return null;
            yield return null;
            SaveGuard.UseMemoryProgress();
            // A player of the third continent owns both parents of each gun; a recipe with a missing parent is not offered.
            foreach (string gun in Parents)
            {
                Services.Get<ProgressService>().UnlockTower(gun);
            }

            var catalog = Services.Get<CampaignCatalog>();
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            Assert.IsNotNull(level, "the proof map is made by ProjectGenerator.ApplyMergeProofLevel");
            Services.Register(new LevelSession(level, catalog.Difficulties[1], false, null, new[] { wave }, -1, Seed));
            Time.captureDeltaTime = Step;
            _context = null;
            SceneManager.LoadScene(SceneNames.Level);
            yield return Until(() => Services.TryGet(out _context) && _context.Level != null && _context.Base != null, "the level");
            yield return Until(() => !_context.InputBlocked && !_context.FocusActive, "the player's turn");
            _placement = Object.FindAnyObjectByType<PlacementController>();
        }

        private static WaveDefinition Wave(string enemy, int count, float interval, float startDelay)
        {
            var creature = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{Data}Enemies/{enemy}.asset");
            Assert.IsNotNull(creature, enemy);
            var group = new SpawnGroup { Enemy = creature, Count = count, Interval = interval, Delay = 0f, Source = SpawnSource.Gate, PathIndex = 0 };
            return new WaveDefinition(new List<SpawnGroup> { group }, 0f, startDelay);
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

        private (Vector2Int, Vector2Int) PairOfFreeCells()
        {
            GridMap grid = _context.Level.Grid;
            for (int x = 0; x + 1 < grid.Size.x; x++)
            {
                for (int y = 0; y < grid.Size.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (Free(cell) && Free(cell + Vector2Int.right))
                    {
                        return (cell, cell + Vector2Int.right);
                    }
                }
            }

            Assert.Fail("no two free cells side by side");
            return default;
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

        // Every selectable reached from the focused one by moving the stick, as the event system moves the focus.
        private static bool ReachedWithTheStick(Selectable wanted)
        {
            GameObject start = EventSystem.current.currentSelectedGameObject;
            Assert.IsNotNull(start, "the open menu holds the focus");
            var open = new Queue<Selectable>();
            var seen = new HashSet<Selectable>();
            open.Enqueue(start.GetComponent<Selectable>());
            while (open.Count > 0)
            {
                Selectable at = open.Dequeue();
                if (at == null || !seen.Add(at))
                {
                    continue;
                }

                if (at == wanted)
                {
                    return true;
                }

                open.Enqueue(at.FindSelectableOnLeft());
                open.Enqueue(at.FindSelectableOnRight());
                open.Enqueue(at.FindSelectableOnUp());
                open.Enqueue(at.FindSelectableOnDown());
            }

            return false;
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
