using System;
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
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// Round C2-F9 on the lava arena, Medium, from the real start (<see cref="RoundP2Field"/>): the Cinder Matriarch brought
    /// to the Gravemaw's standard. Her raid rises out of the lava in one held scene that ends with her own roar, leaves at
    /// her share of the bar into the lava with no kill and no bounty, and her fight starts with what she left with. Her
    /// eggs come only in her fight, below half her bar, at a bank a gun covers; she hunts a Cryo only once a gun covers
    /// it, and a slow holds her on that walk as on the road. Only in a worker copy.
    /// </summary>
    public sealed class RoundC2F9FightTests
    {
        private const string ArenaPath = "Assets/_Project/Data/Levels/Arena/Arena_Lava.asset";
        private const string MatriarchPath = "Assets/_Project/Data/Enemies/CinderMatriarch.asset";
        private const string SkitterPath = "Assets/_Project/Data/Enemies/Skitter.asset";
        private const string CryoPath = "Assets/_Project/Data/Towers/Cryo.asset";
        private const string RiflePath = "Assets/_Project/Data/Towers/PulseRifle.asset";
        private const float Lethal = 1e9f;
        // Game seconds before the quiet wave's one creature comes: the raid is over well before.
        private const float QuietSeconds = 110f;
        // The arena's second ground road: the quiet wave's creature keeps off hers.
        private const int OtherRoadPath = 3;
        // Game seconds past her walk to a bank within which she must be gone (her dive and the act she is in).
        private const float LeaveSlack = 15f;
        // Game seconds a covered thing is given before it counts as left alone.
        private const float LeftAloneSeconds = 20f;
        // Her bar for the brood: under half, as her data's phase asks.
        private const float UnderHalf = 0.45f;
        // A Cryo cell this many cells ahead of her on her heading, and a gun this near the Cryo.
        private const float CryoAheadCells = 4f;
        private const float GunNearCells = 2.5f;
        private const float TestSlow = 0.5f;
        private const float TestSlowSeconds = 60f;
        // The step of one frame may run this much over her slowed speed (the frame's own rounding).
        private const float StepSlack = 1.2f;
        private const int SlowedFramesNeeded = 20;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private readonly RoundP2Field _f = new RoundP2Field();
        private readonly List<Enemy> _others = new List<Enemy>();
        private readonly List<bool> _roaredHeld = new List<bool>();
        private readonly List<(float Body, float Armour)> _bossCameWith = new List<(float, float)>();
        private int _alarms;
        private int _bossKills;
        private int _raidsEnded;
        private bool _holdTheBase;
        private LevelWaves _storedCopy;

        private static EnemyDefinition Matriarch => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(MatriarchPath);

        private static LevelDefinition Arena => AssetDatabase.LoadAssetAtPath<LevelDefinition>(ArenaPath);

        private BossRaid Raid => _f.Director.Raid;

        private HuntSignature Hunt => (HuntSignature)_f.Brain.Signature;

        [OneTimeSetUp]
        public void OnlyInAWorkerCopy() => SaveGuard.AssertIsolated();

        [SetUp]
        public void CountProblems() => _f.CountProblems();

        [TearDown]
        public void CleanUp()
        {
            _f.CleanUp();
            if (_storedCopy != null)
            {
                Object.DestroyImmediate(_storedCopy);
                _storedCopy = null;
            }
        }

        // ---------------------------------------------------------------- helpers

        private static WaveDefinition QuietWave()
        {
            var skitter = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(SkitterPath);
            Assert.IsNotNull(skitter);
            return new WaveDefinition(new[]
            {
                new SpawnGroup { Enemy = skitter, Count = 1, PathIndex = OtherRoadPath, Source = SpawnSource.Gate, Interval = 1f, Delay = QuietSeconds },
            });
        }

        private void RaidOnTheFirstWave(SerializedObject level)
        {
            level.FindProperty("_bossRaid.Wave").intValue = 1;
            level.FindProperty("_bossRaid.PathIndex").intValue = 0;
            // TEST FIX (rulings 247, 247b): the arena keeps level 6's stored waves, whose last wave brings no continent boss, so
            // the level's own check would call the raid invalid. An in-memory copy of them gets her at the end of every set,
            // alone at the road's start (only for that check; the session's waves, hers last, are what the field plays).
            var stored = (LevelWaves)level.FindProperty("_waves").objectReferenceValue;
            _storedCopy = Object.Instantiate(stored);
            _storedCopy.hideFlags = HideFlags.DontSave;
            var hers = new WaveDefinition(new[]
            {
                new SpawnGroup { Enemy = Matriarch, Count = 1, PathIndex = 0, Source = SpawnSource.Gate, Interval = 1f, Delay = 0f },
            });
            DifficultyWaves[] sets = _storedCopy.Sets;
            for (int i = 0; i < sets.Length; i++)
            {
                var longer = new List<WaveDefinition>(sets[i].Waves) { hers };
                sets[i].Waves = longer.ToArray();
            }

            level.FindProperty("_waves").objectReferenceValue = _storedCopy;
        }

        private IEnumerator LoadTheField(bool raid)
        {
            _others.Clear();
            _roaredHeld.Clear();
            _bossCameWith.Clear();
            _alarms = _bossKills = _raidsEnded = 0;
            // TEST FIX (ruling 247): the arena's road is short; in her fight cases the base must outlast the minutes she is watched.
            _holdTheBase = !raid;
            Assert.IsNotNull(Matriarch, "her data is missing");
            Assert.IsNotNull(Arena, "the lava arena is missing");
            yield return _f.Load(raid ? RaidOnTheFirstWave : (Action<SerializedObject>)null, seen: true, level: Arena, boss: Matriarch,
                before: raid ? new[] { QuietWave() } : null);
            _f.Context.BossWaveStarted.Subscribe(() => _alarms++);
            _f.Context.BossRaidEnded.Subscribe(at => _raidsEnded++);
            _f.Context.BossRoared.Subscribe(roar => _roaredHeld.Add(_f.Context.FocusActive));
            _f.Context.EnemyKilled.Subscribe(enemy => _bossKills += enemy.Definition.Boss != null ? 1 : 0);
            _f.Context.EnemySpawned.Subscribe(OnSpawned);
            yield return _f.Deploy();
            _f.Speed(2);
        }

        private void OnSpawned(Enemy enemy)
        {
            if (enemy.Definition.Boss == null)
            {
                _others.Add(enemy);
                return;
            }

            _bossCameWith.Add((enemy.Health.Current, enemy.Health.Armor));
        }

        // Nothing but her walks: what the waves send (not her brood) is killed as it comes. In her fight cases the base is held.
        private void KillTheOthers()
        {
            if (_holdTheBase)
            {
                _f.Context.BaseHealth.Heal(_f.Context.BaseHealth.Max);
            }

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

        private IEnumerator ThroughHerRise(int scene)
        {
            yield return _f.SkippingLinesUntil(() =>
            {
                KillTheOthers();
                return _f.Boss != null && _f.Boss.IsAlive && _bossCameWith.Count >= scene;
            }, "her coming");
            yield return _f.UntilAsked(scene);
            yield return _f.UntilLanded(scene);
            yield return null;
        }

        private IEnumerator GameSeconds(float seconds)
        {
            float until = Time.time + seconds;
            yield return _f.SkippingLinesUntil(() =>
            {
                KillTheOthers();
                return Time.time >= until || _f.Context.Outcome != LevelOutcome.Running;
            }, seconds + " game seconds");
        }

        private static object SfxPlayer()
        {
            foreach (MonoBehaviour behaviour in Object.FindObjectsByType<MonoBehaviour>())
            {
                if (behaviour.GetType().Name == "SfxPlayer")
                {
                    return behaviour;
                }
            }

            Assert.Fail("no SfxPlayer in the level");
            return null;
        }

        private static T Read<T>(object owner, string property) => (T)owner.GetType().GetProperty(property, Hidden).GetValue(owner);

        // The free cell a player could build on nearest a point, within a few cells of it.
        private Vector2Int FreeCellNear(Vector3 point, float maxCells)
        {
            var placement = Object.FindAnyObjectByType<PlacementController>();
            MethodInfo canBuild = typeof(PlacementController).GetMethod("CanBuildTower", Hidden);
            GridMap grid = _f.Context.Level.Grid;
            Vector2Int best = new Vector2Int(-1, -1);
            float bestDistance = maxCells * _f.Cell;
            for (int x = 0; x < grid.Size.x; x++)
            {
                for (int y = 0; y < grid.Size.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    float distance = RoundP2Field.Flat(grid.CellToWorld(cell), point);
                    if (distance <= bestDistance && (bool)canBuild.Invoke(placement, new object[] { cell }))
                    {
                        bestDistance = distance;
                        best = cell;
                    }
                }
            }

            Assert.GreaterOrEqual(best.x, 0, "no free cell near " + point);
            return best;
        }

        // TEST FIX (ruling 247c): straight onto the cell, as BossArenaHarness.Build does; the arena's tower bar (read from the
        // progress at load) holds no Cryo, so a build through the bar placed another tower.
        private static Tower Build(string path, Vector2Int cell)
        {
            var placement = Object.FindAnyObjectByType<PlacementController>();
            var tower = AssetDatabase.LoadAssetAtPath<TowerDefinition>(path);
            MethodInfo create = typeof(PlacementController).GetMethod("CreateTower", Hidden);
            var built = (Tower)create.Invoke(placement, new object[] { tower, cell, false });
            Assert.IsNotNull(built, path + " was not built");
            Assert.AreSame(tower, built.Definition, "another tower was built than " + path);
            return built;
        }

        // ---------------------------------------------------------------- the cases

        // Catches a raid without an alarm, a rise that is not one held scene or not ended by her own roar heard once, a
        // meter that does not start at nothing or never fills, a raid that does not end at her share, a leave that is not
        // a dive, a kill or a bounty for leaving, a brood or a pack during the raid, and a carry that is not what she left with.
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator HerRaid_RisesInOneHeldSceneWithHerRoar_AndAtHerShareSheDivesAway_Alive_Unpaid_Carried()
        {
            yield return LoadTheField(true);
            object sfx = SfxPlayer();
            yield return ThroughHerRise(1);
            Assert.IsTrue(_f.Brain.IsRaid, "she is not marked a raider");
            Assert.AreEqual(1, _alarms, "the boss alarm was not told once");
            Assert.AreSame(Matriarch, _f.Context.ComingBoss, "the HUD does not name her");
            Assert.AreEqual(1, _f.Director.Scenes.Asked, "her rise was not one scene");
            CollectionAssert.AreEqual(new[] { true }, _f.ScenesBegun, "her scene was not begun as an entrance");
            CollectionAssert.AreEqual(new[] { true }, _roaredHeld, "not one roar inside her held rise");
            Assert.AreEqual(1, Read<int>(sfx, "RoarsHeard"), "one roar sound for one roar clip");
            AudioClip clip = Read<AudioClip>(sfx, "LastRoarClip");
            SoundSet roars = Matriarch.Voice.Roars;
            Assert.IsTrue(clip == roars[0] || clip == roars[1], "the sound is not one of her recorded roars");
            Assert.That(_f.Brain.RaidProgress, Is.InRange(0f, 0.05f), "her meter does not start at nothing");

            float share = Matriarch.Boss.Raid.BarShareOn(_f.Context.Difficulty.name);
            float startBar = _f.Boss.Health.BarFraction;
            int money = _f.Context.Wallet.Money;
            float baseHealth = _f.Context.BaseHealth.Current;
            yield return GameSeconds(2f);
            Assert.AreEqual(0, Raid.Left, "she left with her bar whole");
            _f.LowerBarTo(startBar * (1f - share) - 0.01f);
            float leftAt = Time.time;
            float body = 0f;
            float armour = 0f;
            float meter = 0f;
            bool dived = false;
            yield return _f.SkippingLinesUntil(() =>
            {
                KillTheOthers();
                if (Raid.Underway && _f.Boss.IsAlive)
                {
                    body = _f.Boss.Health.Current;
                    armour = _f.Boss.Health.Armor;
                    meter = Mathf.Max(meter, _f.Brain.RaidProgress);
                    dived |= _f.Brain.State == "Diving";
                }

                return Raid.Left >= 1 || _f.Context.Outcome != LevelOutcome.Running;
            }, "her raid's end");

            float walk = Matriarch.Boss.Hunt.LeaveWalkCells * _f.Cell / Mathf.Max(0.01f, Matriarch.Speed);
            Assert.AreEqual(1, Raid.Left, "she did not leave");
            Assert.AreEqual(1, _raidsEnded, "the field was not told once that she left");
            Assert.LessOrEqual(Time.time - leftAt, walk + LeaveSlack, "she stayed long past her share");
            Assert.GreaterOrEqual(meter, 1f, "her meter never showed the raid driven off");
            Assert.IsTrue(dived, "she did not dive away");
            Assert.AreEqual(1, _f.Brain.Record.WentUnder, "her dive was not one going under");
            Assert.IsFalse(_f.Boss.IsAlive, "she is still on the field");
            Assert.IsFalse(_f.Boss.Health.IsDead, "she was killed");
            Assert.AreEqual(0, _bossKills, "a boss kill was told");
            Assert.AreEqual(money, _f.Context.Wallet.Money, "her leaving paid");
            Assert.AreEqual(baseHealth, _f.Context.BaseHealth.Current, "the base was bitten");
            Assert.AreEqual(LevelOutcome.Running, _f.Context.Outcome);
            Assert.IsNull(_f.Context.ComingBoss, "the HUD still names her");
            Assert.IsTrue(_f.Context.BossCarry.TryGet(Matriarch, out float carriedBody, out float carriedArmour), "nothing was carried");
            Assert.AreEqual(body, carriedBody, 0.01f, "the carried body is not what she left with");
            Assert.AreEqual(armour, carriedArmour, 0.01f, "the carried armour is not what she left with");
            Assert.AreEqual(0, _f.Brain.Record.EggsLaid, "eggs during the raid");
            Assert.AreEqual(0, _f.Director.Support.PacksSent, "a support pack during the raid");
            Assert.AreEqual(1, _f.Director.Scenes.Asked, "a scene beyond her rise");
            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }

        // Catches a fight that starts with a full bar or other numbers than she left with, a return that is not a held rise
        // with her roar, a fight still marked a raid, and a meter that stays up in her fight.
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator HerFight_StartsWithWhatSheLeftWith_RisingAgainInAHeldScene_WithoutAMeter()
        {
            yield return LoadTheField(true);
            yield return ThroughHerRise(1);
            float full = _bossCameWith[0].Body + _bossCameWith[0].Armour;
            float share = Matriarch.Boss.Raid.BarShareOn(_f.Context.Difficulty.name);
            _f.LowerBarTo(_f.Boss.Health.BarFraction * (1f - share) - 0.01f);
            yield return _f.SkippingLinesUntil(() =>
            {
                KillTheOthers();
                return Raid.Left >= 1 || _f.Context.Outcome != LevelOutcome.Running;
            }, "her raid's end");
            Assert.IsTrue(_f.Context.BossCarry.TryGet(Matriarch, out float body, out float armour), "nothing was carried");

            yield return ThroughHerRise(2);
            Assert.IsFalse(_f.Brain.IsRaid, "her fight is marked a raid");
            Assert.AreEqual(body, _bossCameWith[1].Body, 0.01f, "her fight did not start with the body she left with");
            Assert.AreEqual(armour, _bossCameWith[1].Armour, 0.01f, "her fight did not start with the armour she left with");
            Assert.AreEqual(full, _f.Boss.Health.Max + _f.Boss.Health.ArmorMax, 0.5f, "her full bar differs between raid and fight");
            Assert.AreEqual(2, _f.Director.Scenes.Asked, "her return was not one scene");
            CollectionAssert.AreEqual(new[] { true, true }, _f.ScenesBegun, "her return was not begun as an entrance");
            CollectionAssert.AreEqual(new[] { true, true }, _roaredHeld, "one roar inside each held rise");
            Assert.AreEqual(2, _alarms, "the boss alarm: once for the raid, once for her wave");
            Assert.Less(_f.Brain.RaidProgress, 0f, "a meter in her fight");
            Assert.AreEqual(1, Raid.Left, "a second raid");
            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }

        // Catches eggs that never come below half her bar in her fight, and eggs that neither hatch nor are shot.
        // TEST FIX (ruling 247): her eggs need no gun at the bank (the larvae walk the road into the guns).
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator HerBrood_ComesBelowHalfHerBar_InHerFight_AndHatchesHerLarvae()
        {
            yield return LoadTheField(false);
            yield return ThroughHerRise(1);
            _f.LowerBarTo(UnderHalf);
            yield return _f.SkippingLinesUntil(() =>
            {
                KillTheOthers();
                return _f.Brain.Record.EggsLaid >= 1 || !_f.Boss.IsAlive || _f.Context.Outcome != LevelOutcome.Running;
            }, "her first egg");
            Assert.GreaterOrEqual(_f.Brain.Record.EggsLaid, 1, "no egg below half her bar");
            yield return _f.SkippingLinesUntil(() =>
            {
                KillTheOthers();
                return _f.Brain.Record.EggsHatched + _f.Brain.Record.EggsShot >= _f.Brain.Record.EggsLaid || _f.Context.Outcome != LevelOutcome.Running;
            }, "her eggs hatched or shot");
            Assert.GreaterOrEqual(_f.Brain.Record.EggsHatched + _f.Brain.Record.EggsShot, 1, "an egg neither hatched nor was shot");
            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }

        // Ruling 179 and the cold. Catches a hunt for a Cryo no gun covers, no hunt once one does, and a slow that does
        // not hold her on her walk to it.
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator SheHuntsACryo_OnlyOnceAGunCoversIt_AndASlowHoldsHerOnTheWay()
        {
            yield return LoadTheField(false);
            yield return ThroughHerRise(1);
            yield return _f.UntilState("Road");
            // TEST FIX (ruling 249): ahead along her road, not her heading on one frame (her step onto the road's centre line).
            Vector3 road = _f.Context.Level.Road.DirectionAt(_f.Context.Level.Grid.WorldToCell(_f.Boss.Position));
            Vector3 ahead = _f.Boss.Position + road * (CryoAheadCells * _f.Cell);
            // TEST FIX (ruling 249b): two cells more to search, as the arena's road corner holds no free cell within four.
            Tower cryo = Build(CryoPath, FreeCellNear(ahead, CryoAheadCells + 2));
            yield return GameSeconds(LeftAloneSeconds * 0.5f);
            Assert.AreEqual(0, _f.Brain.Record.Hunts, "she hunted a Cryo no gun covers");

            Build(RiflePath, FreeCellNear(cryo.Position, GunNearCells));
            yield return _f.SkippingLinesUntil(() =>
            {
                KillTheOthers();
                return Hunt.Hunted == cryo || !_f.Boss.IsAlive || _f.Context.Outcome != LevelOutcome.Running;
            }, "her hunt for the covered Cryo");
            Assert.AreSame(cryo, Hunt.Hunted, "she did not hunt the covered Cryo");
            // TEST FIX (ruling 249c): her smell (roar and heat line) comes before her walk; the slow is for the walk.
            yield return _f.SkippingLinesUntil(() =>
            {
                KillTheOthers();
                return _f.Brain.State != "Smelling" || !_f.Boss.IsAlive;
            }, "her smell");

            _f.Boss.ApplySlow(TestSlow, TestSlowSeconds);
            Vector3 last = _f.Boss.Position;
            float most = 0f;
            int frames = 0;
            yield return RoundP2Field.Until(() =>
            {
                Vector3 now = _f.Boss.Position;
                if (_f.Brain.State == "Hunting" && Time.deltaTime > 0f)
                {
                    most = Mathf.Max(most, RoundP2Field.Flat(now, last) / Time.deltaTime);
                    frames++;
                }

                last = now;
                return _f.Brain.State != "Hunting" || frames >= SlowedFramesNeeded * 3 || !_f.Boss.IsAlive;
            }, "her slowed walk");
            Assert.GreaterOrEqual(frames, SlowedFramesNeeded, "too short a walk to tell");
            Assert.LessOrEqual(most, _f.Boss.GroundSpeed * TestSlow * StepSlack, "the slow did not hold her on her walk");
            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }
    }
}
