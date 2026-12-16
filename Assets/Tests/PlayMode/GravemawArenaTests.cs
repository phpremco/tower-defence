using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Bosses;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>
    /// Fights Gravemaw on his own level with the arena's wave, sped up, to its death: it enters at the start of the road,
    /// dives under at each of its three thresholds, throws towers that survive the throw, and its body never stands on a
    /// tower's or a living gate's footprint except when it climbs onto a structure by design. Nothing may log an error.
    /// </summary>
    public sealed class GravemawArenaTests
    {
        // Every frame advances the fight by exactly this much game time (Time.captureDeltaTime), and the level's draws are
        // seeded: until round 20 the test ran at four times real time, so the editor's frame rate decided where the boss stood
        // at each threshold, which tower had hurt it most and so which burrow it planned (an intermittent "Burrowed: on ...").
        private const float StepSeconds = 1f / 15f;
        private const int Seed = 1;
        // TEST FIX (round MNT1, ruling 268): his own level, not the arena's. There the second road is too short for a lane switch
        // (ruling 193), so every burrow was called off and no tower was ever thrown.
        private const string LevelPath = "Assets/_Project/Data/Levels/Level_C1_20.asset";
        private const string ArgPath = "Tools/PlayTest/gravemaw_arg.txt";
        private const float TimeoutSeconds = 240f;
        private const int Towers = 10;

        // The test speeds the fight up: every second of game time the towers, in turn, add this share of the boss's health.
        private const float ExtraSharePerSecond = 0.012f;

        [UnityTest]
        public IEnumerator Gravemaw_FoughtToDeath_BurrowsThreeTimes_ThrowsTowersThatSurvive_NeverStandsOnAFootprint()
        {
            SceneManager.LoadScene(SceneNames.Boot);
            yield return null;
            yield return null;
            var catalog = Services.Get<CampaignCatalog>();
            BossArenaDefinition arena = catalog.BossArena;
            Assert.IsNotNull(arena, "no boss arena on the campaign");
            EnemyDefinition gravemaw = arena.Bosses[0];
            Services.Register(new LevelSession(AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath), arena.Difficulty, false, null, arena.WavesFor(gravemaw), arena.StartingMoney, Setting("seed", Seed)));
            SceneManager.LoadScene(SceneNames.Level);
            yield return null;
            yield return null;
            LevelContext context = null;
            while (context == null)
            {
                Services.TryGet(out context);
                yield return null;
            }

            List<Tower> built = Build(context, Towers);
            Assert.GreaterOrEqual(built.Count, Towers / 2, "too few towers could be built");
            // CHANGED (PLAN rP2 section 7, ruling 178: the boss now strikes guns): whether a thrown tower stands is read as it
            // lands, in the toss itself; its blows may wreck it later in the fight.
            var aliveWhenLanded = new Dictionary<Tower, bool>();
            foreach (Tower tower in built)
            {
                tower.Tossed += (thrown, away, seconds) => aliveWhenLanded[thrown] = thrown.IsAlive;
            }
            context.FastForwardWaveRequested.Raise();
            Time.timeScale = 1f;
            Time.captureDeltaTime = Setting("step", StepSeconds);

            float started = Time.realtimeSinceStartup;
            ContinentBossBrain brain = null;
            Enemy boss = null;
            var overlaps = new List<string>();
            float sinceExtra = 0f;
            int turn = 0;
            while (Time.realtimeSinceStartup - started < TimeoutSeconds && context.Outcome == LevelOutcome.Running)
            {
                if (brain == null)
                {
                    brain = Object.FindAnyObjectByType<ContinentBossBrain>();
                    boss = brain != null ? brain.GetComponent<Enemy>() : null;
                }

                if (boss != null && boss.IsAlive)
                {
                    CheckFootprint(context, boss, brain, overlaps);
                    sinceExtra += Time.deltaTime;
                    // TEST FIX (ruling 188: the player's stand-in fires whenever he is targetable): players shoot him in every
                    // state he can be aimed at, a gate climb included, not only on his road. Same share, same sources.
                    if (sinceExtra >= 1f && !boss.IsConcealed && !brain.Hidden)
                    {
                        sinceExtra = 0f;
                        Tower source = built[turn++ % built.Count];
                        if (source.IsAlive)
                        {
                            boss.TakeDamageFrom(boss.Health.Max * ExtraSharePerSecond, source, false);
                        }
                    }
                }

                yield return null;
            }

            Time.captureDeltaTime = 0f;
            Assert.IsNotNull(brain, "Gravemaw never came");
            Assert.AreEqual(LevelOutcome.Won, context.Outcome, $"the fight did not end in a win (last state {brain.State}, health {boss.Health.Fraction:0.00})");
            Assert.AreEqual(3, brain.Burrows, "it dives under at 75, 50 and 25 percent");
            Assert.Greater(brain.Record.WentUnder, 0, "every burrow was called off: none was a dive");
            Assert.Greater(brain.Thrown.Count, 0, "it never threw a tower");
            foreach (Tower thrown in brain.Thrown)
            {
                Assert.IsTrue(aliveWhenLanded.TryGetValue(thrown, out bool alive) && alive, $"{thrown.Definition.name} was wrecked by the throw");
            }

            Assert.IsEmpty(overlaps, string.Join("\n", overlaps));
            ColonyRigView rig = Object.FindAnyObjectByType<ColonyRigView>();
            // TEST FIX (round MNT1, ruling 268): he comes in at the road's start now (ruling 196), so the rig stays up.
            Assert.IsNotNull(rig, "no colony rig on his own level: the next line proves nothing");
            Assert.AreEqual(gravemaw.Boss.Arrival == BossArrival.ColonyRig, rig.Smashed, "the rig falls when he enters through it, and only then");
            LogAssert.NoUnexpectedReceived();
        }

        // A run cut off by the timeout must not leave the editor stepping in fixed game time.
        [TearDown]
        public void ResetTime()
        {
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
        }

        // An optional "step=S" or "seed=N" line in the arg file replays the fight with other steps or draws (Docs/BOSSES.md).
        private static float Setting(string key, float fallback)
        {
            if (!System.IO.File.Exists(ArgPath))
            {
                return fallback;
            }

            foreach (string line in System.IO.File.ReadAllLines(ArgPath))
            {
                string[] parts = line.Split('=');
                if (parts.Length == 2 && parts[0].Trim() == key && float.TryParse(parts[1].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float value))
                {
                    return value;
                }
            }

            return fallback;
        }

        private static int Setting(string key, int fallback) => (int)Setting(key, (float)fallback);

        // Its pivot inside a standing tower's cell, or a living gate's, while it is not climbing a structure by design.
        private static void CheckFootprint(LevelContext context, Enemy boss, ContinentBossBrain brain, List<string> overlaps)
        {
            if (brain.OnStructure || overlaps.Count > 5)
            {
                return;
            }

            GridMap grid = context.Level.Grid;
            Vector2Int cell = grid.WorldToCell(boss.Position);
            for (int i = 0; i < context.Structures.Count; i++)
            {
                if (!(context.Structures[i] is Tower tower))
                {
                    continue;
                }

                Vector2Int at = grid.WorldToCell(tower.Position);
                bool gate = tower.Definition.BlocksGroundEnemies;
                bool hit = gate ? tower.IsAlive && new List<Vector2Int>(context.Level.Road.Rung(at)).Contains(cell) : at == cell;
                if (hit)
                {
                    overlaps.Add($"{brain.State}: on {tower.Definition.name} at {cell}");
                }
            }
        }

        // The arena's money buys towers on free pads beside the road, spread out, the cheapest kinds first.
        private static List<Tower> Build(LevelContext context, int count)
        {
            var placement = Object.FindAnyObjectByType<PlacementController>();
            MethodInfo create = typeof(PlacementController).GetMethod("CreateTower", BindingFlags.NonPublic | BindingFlags.Instance);
            LevelDefinition level = context.Level;
            var grid = new BuildGrid(level);
            var road = new List<Vector2Int>(level.Road.Cells);
            var spots = new List<Vector2Int>();
            for (int x = 0; x < level.GridSize.x; x++)
            {
                for (int y = 0; y < level.GridSize.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (grid.CanBuild(cell) && road.Exists(r => Mathf.Abs(r.x - cell.x) <= 1 && Mathf.Abs(r.y - cell.y) <= 1))
                    {
                        spots.Add(cell);
                    }
                }
            }

            // TEST FIX (round MNT1, ruling 268): since round B9 (ruling 193) a burrow is a switch to another road with a gun that answers it, so
            // the guns stand along every ground road, evenly over its first half, instead of round one place on the first.
            var roads = new List<int>();
            FrontSplit.Roads(level, roads);
            var built = new List<Tower>();
            var used = new List<Vector2Int>();
            for (int i = 0; i < count; i++)
            {
                int perRoad = count / roads.Count;
                var line = new RoadLine(level.Road.Route(roads[i % roads.Count]));
                Vector3 at = line.At(line.Length * 0.5f * (i / roads.Count + 1) / perRoad, out _);
                Vector2Int near = level.Grid.WorldToCell(at);
                spots.Sort((a, b) => Vector2Int.Distance(a, near).CompareTo(Vector2Int.Distance(b, near)));
                int free = spots.FindIndex(s => !used.Exists(u => Vector2Int.Distance(u, s) < 2.5f));
                if (free < 0)
                {
                    break;
                }

                // The kind goes by the place on the road, so every road has the same guns.
                TowerDefinition kind = context.AvailableTowers[i / roads.Count % context.AvailableTowers.Count];
                built.Add((Tower)create.Invoke(placement, new object[] { kind, spots[free], false }));
                used.Add(spots[free]);
            }

            return built;
        }
    }
}
