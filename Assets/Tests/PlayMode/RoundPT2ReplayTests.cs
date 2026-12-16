using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using Game.Bosses;
using Game.Core;
using Game.Drones;
using Game.Economy;
using Game.Enemies;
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
    /// Round PT2: the last wave only, against the defence Remco stood with at the end of a run he won (the gun list, levels,
    /// cells, drones and permanent upgrades of his logs of 2026-12-12, Medium). Nothing is bought or sold while it plays, so two
    /// builds of the game can be compared on the same field. Writes one line every two seconds and a verdict to the log
    /// ("[PT2]"); it judges nothing. Only in a worker copy (<see cref="SaveGuard"/>).
    /// </summary>
    public sealed class RoundPT2ReplayTests
    {
        private const string Data = "Assets/_Project/Data/";
        private const float Step = 0.05f;
        private const float SampleSeconds = 2f;
        private const float MostGameSeconds = 900f;
        // A player's hands: one gun sold and one built every so often, so many cells ahead of her on her road.
        private const float MoveEverySeconds = 10f;
        private const float AimAhead = 9f;
        private const int SearchCells = 8;
        private const int Medium = 1;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        public enum Player
        {
            Stands,
            Answers,
            Follows,
        }

        private readonly struct Gun
        {
            public Gun(string id, int level, int x, int y)
            {
                Id = id;
                Level = level;
                Cell = new Vector2Int(x, y);
            }

            public string Id { get; }
            public int Level { get; }
            public Vector2Int Cell { get; }
        }

        private sealed class Field
        {
            public string Level;
            public string Boss;
            // What the raid took off her armour before the fight, as in his run; 0 for none.
            public float Lost;
            public int Money;
            public int HeroPost;
            public Gun[] Guns;
            // Gates above level 1, by cell.
            public Gun[] Gates;
            public (DroneKind Kind, int Count)[] Drones;
            public (string Id, int Level)[] Upgrades;
        }

        private static readonly Field Caldera = new Field
        {
            Level = "Level_C2_20",
            Boss = "CinderMatriarch",
            Lost = 31860f - 28135f,
            Money = 163,
            HeroPost = 4,
            Guns = new[]
            {
                new Gun("Rocket", 1, 39, 14), new Gun("Railgun", 3, 21, 3), new Gun("Railgun", 3, 27, 17), new Gun("Cannon", 3, 30, 20),
                new Gun("Cannon", 3, 38, 14), new Gun("Laser", 3, 20, 3), new Gun("Tesla", 3, 19, 2), new Gun("Cannon", 2, 28, 17),
                new Gun("Rocket", 3, 39, 11), new Gun("Tesla", 3, 27, 20), new Gun("Rocket", 1, 22, 4), new Gun("Railgun", 3, 27, 21),
                new Gun("Railgun", 3, 20, 7), new Gun("Railgun", 3, 32, 10), new Gun("Railgun", 1, 35, 15), new Gun("AcidSprayer", 3, 28, 16),
                new Gun("Cannon", 2, 27, 6), new Gun("Cannon", 3, 30, 4), new Gun("Cannon", 3, 30, 6), new Gun("Tesla", 3, 30, 9),
                new Gun("Laser", 3, 29, 15), new Gun("AcidSprayer", 3, 30, 10), new Gun("AcidSprayer", 3, 28, 15), new Gun("AcidSprayer", 3, 24, 7),
            },
            Gates = new[] { new Gun("Blockade", 2, 32, 19), new Gun("Blockade", 3, 21, 0), new Gun("Blockade", 2, 31, 8) },
            Drones = new[] { (DroneKind.Repair, 3), (DroneKind.Harvest, 2), (DroneKind.Attack, 3) },
            Upgrades = new[]
            {
                ("Base_Weapon", 1), ("BlockadeHealth", 2), ("PulseRifle_Damage", 4), ("PulseRifle_Range", 4), ("PulseRifle_FireRate", 4),
                ("Cannon_Damage", 3), ("Cannon_Range", 1),
            },
        };

        // Wave 55 stood with the cold towers she hunted; by the end of wave 56 he had sold them.
        private static readonly Field CalderaWave55 = new Field
        {
            Level = Caldera.Level,
            Boss = Caldera.Boss,
            Lost = Caldera.Lost,
            Money = 1375,
            HeroPost = 0,
            Guns = new[]
            {
                new Gun("PulseRifle", 3, 7, 2), new Gun("PulseRifle", 3, 8, 22), new Gun("Cannon", 3, 5, 21), new Gun("Cannon", 3, 4, 3),
                new Gun("Laser", 1, 8, 21), new Gun("Laser", 3, 7, 3), new Gun("Cryo", 3, 4, 18), new Gun("Cryo", 3, 3, 6),
                new Gun("Cryo", 3, 28, 16), new Gun("Cryo", 3, 23, 3), new Gun("Rocket", 1, 39, 14), new Gun("Rocket", 1, 22, 4),
                new Gun("AcidSprayer", 3, 3, 21), new Gun("AcidSprayer", 3, 8, 2), new Gun("Railgun", 3, 21, 3), new Gun("Railgun", 3, 27, 17),
                new Gun("Rocket", 3, 9, 22), new Gun("Rocket", 3, 39, 11), new Gun("Cannon", 3, 30, 20), new Gun("Cannon", 3, 38, 14),
                new Gun("Laser", 3, 20, 3), new Gun("Tesla", 3, 19, 2), new Gun("Tesla", 3, 27, 20), new Gun("Cannon", 2, 28, 17),
            },
            Gates = new[] { new Gun("Blockade", 2, 32, 19), new Gun("Blockade", 3, 21, 0) },
            Drones = Caldera.Drones,
            Upgrades = Caldera.Upgrades,
        };

        private static readonly Field Kiln = new Field
        {
            Level = "Level_C2_07",
            Boss = "Kilnstrider",
            Money = 617,
            HeroPost = 3,
            Guns = new[]
            {
                new Gun("Cryo", 1, 5, 9), new Gun("Cryo", 2, 14, 21), new Gun("Laser", 1, 15, 21), new Gun("Laser", 3, 5, 8),
                new Gun("Laser", 1, 8, 4), new Gun("Cannon", 3, 5, 7), new Gun("Tesla", 3, 17, 4), new Gun("Rocket", 2, 39, 13),
                new Gun("Tesla", 3, 17, 18), new Gun("Cannon", 3, 16, 18), new Gun("Rocket", 3, 41, 8), new Gun("Cannon", 1, 16, 21),
                new Gun("Rocket", 3, 21, 21), new Gun("AcidSprayer", 3, 4, 9), new Gun("AcidSprayer", 3, 8, 17), new Gun("Rocket", 1, 27, 7),
            },
            Gates = Array.Empty<Gun>(),
            Drones = new[] { (DroneKind.Repair, 1), (DroneKind.Harvest, 2), (DroneKind.Attack, 2) },
            Upgrades = Caldera.Upgrades,
        };

        // His Gravemaw win of 2026-12-12 23:23 (the curator's addition to item 4): C1_20 must stay about as hard as it was.
        private static readonly Field Gravemaw = new Field
        {
            Level = "Level_C1_20",
            Boss = "Gravemaw",
            Lost = 31860f - 26999f,
            Money = 1016,
            HeroPost = 0,
            Guns = new[]
            {
                new Gun("Railgun", 3, 6, 5), new Gun("Laser", 3, 5, 9), new Gun("Laser", 3, 11, 3), new Gun("PulseRifle", 3, 14, 4),
                new Gun("PulseRifle", 3, 8, 20), new Gun("Rocket", 3, 39, 13), new Gun("Tesla", 3, 15, 4), new Gun("Tesla", 3, 9, 20),
                new Gun("Cannon", 3, 8, 19), new Gun("Cannon", 3, 9, 3), new Gun("Cannon", 3, 16, 4), new Gun("Cannon", 3, 10, 20),
                new Gun("Cannon", 3, 14, 7), new Gun("Cannon", 1, 11, 20), new Gun("Cannon", 2, 10, 19), new Gun("Cannon", 3, 15, 7),
                new Gun("Railgun", 3, 13, 19), new Gun("Rocket", 3, 39, 10), new Gun("Railgun", 3, 16, 8), new Gun("AcidSprayer", 3, 11, 4),
                new Gun("AcidSprayer", 3, 8, 15), new Gun("Cannon", 3, 11, 19),
            },
            Gates = new[] { new Gun("Blockade", 3, 13, 22), new Gun("Blockade", 3, 18, 6) },
            Drones = Caldera.Drones,
            Upgrades = Caldera.Upgrades,
        };

        private readonly SortedDictionary<string, float> _dealt = new SortedDictionary<string, float>();
        private int _errors;
        private Enemy _boss;
        private float _film;
        private int _pulses;
        private float _biggestPulse;
        private int _seed = 1;
        // What a film is worth on the boss in this run; below zero keeps the rules' own value.
        private float _filmFactor = -1f;
        // What a repair drone welds a second in this run (the asset in memory, given back after it); below zero keeps it.
        private float _weld = -1f;
        private DroneDefinition _welder;
        private float _welderOwn;
        // What the player does with his guns while she is up, and the march values of this run (the asset in memory, given back after it).
        private Player _player;
        private int _difficulty = Medium;
        private float _nextMove;
        private int _sold;
        private int _built;
        private HuntPower _hunt;
        private float _takenOwn;
        private float _siegeOwn;
        private float _belowOwn;

        [SetUp]
        public void Listen()
        {
            SaveGuard.AssertIsolated();
            _errors = 0;
            _boss = null;
            _film = 0f;
            _pulses = 0;
            _biggestPulse = 0f;
            _seed = 1;
            _filmFactor = -1f;
            _weld = -1f;
            _player = Player.Stands;
            _difficulty = Medium;
            _nextMove = 0f;
            _sold = 0;
            _built = 0;
            _dealt.Clear();
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void Reset()
        {
            Application.logMessageReceived -= OnLog;
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            if (_welder != null)
            {
                Weld.SetValue(_welder, _welderOwn);
                _welder = null;
            }

            if (_hunt != null)
            {
                Taken.SetValue(_hunt, _takenOwn);
                Siege.SetValue(_hunt, _siegeOwn);
                Below.SetValue(_hunt, _belowOwn);
                _hunt = null;
            }
        }

        private static FieldInfo Weld => typeof(DroneDefinition).GetField("_repairPerSecond", Hidden);

        private static FieldInfo Taken => typeof(HuntPower).GetField("_marchDamageTaken", Hidden);

        private static FieldInfo Below => typeof(HuntPower).GetField("_marchBelow", Hidden);

        private static FieldInfo Siege => typeof(HuntPower).GetField("_marchBaseFactor", Hidden);

        private void OnLog(string condition, string stackTrace, LogType type) => _errors += type == LogType.Log ? 0 : 1;

        [UnityTest]
        [Explicit("A measurement for the curator, not a check: it plays one boss wave and writes what happened.")]
        [Category("Balance")]
        [Timeout(3600000)]
        public IEnumerator Caldera_LastDefence() => Play("C2_20 final guns", Caldera);

        [UnityTest]
        [Explicit("A measurement for the curator, not a check: it plays one boss wave and writes what happened.")]
        [Category("Balance")]
        [Timeout(3600000)]
        public IEnumerator Caldera_Wave55Defence() => Play("C2_20 wave 55 guns", CalderaWave55);

        [UnityTest]
        [Explicit("A measurement for the curator, not a check: it plays one boss wave and writes what happened.")]
        [Category("Balance")]
        [Timeout(3600000)]
        public IEnumerator Kilnstrider_LastDefence() => Play("C2_07 final guns", Kiln);

        /// <summary>
        /// One fight with the two values of the round switched apart: the film in full or at the rules' factor on the boss,
        /// and the repair drones at 8 a second (as before) or at their data's rate. Film full with 8 is the game before.
        /// </summary>
        [UnityTest]
        [Explicit("A measurement for the curator, not a check: it plays one boss wave and writes what happened.")]
        [Category("Balance")]
        [Timeout(3600000)]
        public IEnumerator Gravemaw_LastDefence([Values(1f, -1f)] float filmFactor, [Values(8f, -1f)] float weld, [Values(1, 2, 3)] int seed)
        {
            yield return Switched("C1_20", Gravemaw, filmFactor, weld, seed);
        }

        [UnityTest]
        [Explicit("A measurement for the curator, not a check: it plays one boss wave and writes what happened.")]
        [Category("Balance")]
        [Timeout(3600000)]
        public IEnumerator Kilnstrider_Switched([Values(1f, -1f)] float filmFactor, [Values(8f, -1f)] float weld)
        {
            yield return Switched("C2_07", Kiln, filmFactor, weld, 1);
        }

        [UnityTest]
        [Explicit("A measurement for the curator, not a check: it plays one boss wave and writes what happened.")]
        [Category("Balance")]
        [Timeout(3600000)]
        public IEnumerator Caldera_Switched([Values(1f, -1f)] float filmFactor, [Values(8f, -1f)] float weld)
        {
            yield return Switched("C2_20", Caldera, filmFactor, weld, 1);
        }

        /// <summary>
        /// The finale with the price of her rage and her blows on the base at other values, against his last defence standing still, the same one answering her march,
        /// and the defence he began the fight with moved along with her from the start (he sold for 2265 and spent 4135 while she was up).
        /// </summary>
        [UnityTest]
        [Explicit("A measurement for the curator, not a check: it plays one boss wave and writes what happened.")]
        [Category("Balance")]
        [Timeout(3600000)]
        public IEnumerator Caldera_March([Values(Player.Stands, Player.Answers)] Player player, [Values(1.5f)] float taken, [Values(0.5f, 0.45f, 0.4f)] float below, [Values(1f, 0.8f)] float siege, [Values(1, 2, 3)] int seed)
        {
            _player = player;
            _seed = seed;
            var matriarch = AssetDatabase.LoadAssetAtPath<BossDefinition>(Data + "Enemies/Bosses/CinderMatriarchBoss.asset");
            Assert.IsNotNull(matriarch);
            _hunt = matriarch.Hunt;
            _takenOwn = _hunt.MarchDamageTaken;
            _siegeOwn = _hunt.MarchBaseFactor;
            Taken.SetValue(_hunt, taken);
            Siege.SetValue(_hunt, siege);
            _belowOwn = _hunt.MarchBelow;
            Below.SetValue(_hunt, below);
            yield return Play("C2_20 " + player + " hits x" + taken.ToString("0.00", CultureInfo.InvariantCulture) + " below " + below.ToString("0.00", CultureInfo.InvariantCulture) + " siege x" + siege.ToString("0.00 ", CultureInfo.InvariantCulture) + "seed " + seed, player == Player.Follows ? CalderaWave55 : Caldera);
        }

        /// <summary>The finale as its data stands on the other difficulties (ruling 261: told, not tuned).</summary>
        [UnityTest]
        [Explicit("A measurement for the curator, not a check: it plays one boss wave and writes what happened.")]
        [Category("Balance")]
        [Timeout(3600000)]
        public IEnumerator Caldera_OnDifficulty([Values(Player.Stands, Player.Answers)] Player player, [Values(0, 2, 3)] int difficulty)
        {
            _player = player;
            _difficulty = difficulty;
            yield return Play("C2_20 " + player + " difficulty " + difficulty, Caldera);
        }

        // A gun her road ahead does not pass any more is sold, and its money stands again as a Cannon or Railgun by her road ahead.
        private void Move(LevelContext context, PlacementController placement)
        {
            if (Time.time < _nextMove)
            {
                return;
            }

            _nextMove = Time.time + MoveEverySeconds;
            Vector3[] ahead = _boss.RemainingRoute();
            var taken = new HashSet<Vector2Int>();
            Tower behind = null;
            for (int i = 0; i < context.Structures.Count; i++)
            {
                if (!(context.Structures[i] is Tower tower))
                {
                    continue;
                }

                taken.Add(context.Level.Grid.WorldToCell(tower.Position));
                if (behind == null && tower.CanBeSold && Distance(ahead, tower.Position) > tower.Range)
                {
                    behind = tower;
                }
            }

            if (behind != null)
            {
                typeof(PlacementController).GetMethod("RemoveForMoney", Hidden).Invoke(placement, new object[] { behind });
                _sold++;
            }

            var definition = AssetDatabase.LoadAssetAtPath<TowerDefinition>(Data + "Towers/" + (_built % 2 == 0 ? "Cannon" : "Railgun") + ".asset");
            int price = definition.GetLevel(0).Cost + definition.GetLevel(1).Cost + definition.GetLevel(2).Cost;
            if (context.Wallet.Money < price || !FreeCell(context, placement, ahead, taken, out Vector2Int cell))
            {
                return;
            }

            Assert.IsTrue(context.Wallet.TrySpend(price));
            ((Tower)typeof(PlacementController).GetMethod("CreateTower", Hidden).Invoke(placement, new object[] { definition, cell, false })).SetLevel(2);
            _built++;
        }

        // The free pad nearest to the point of her road some way ahead of her.
        private static bool FreeCell(LevelContext context, PlacementController placement, Vector3[] ahead, HashSet<Vector2Int> taken, out Vector2Int best)
        {
            Vector3 aim = ahead[ahead.Length - 1];
            float left = AimAhead;
            for (int i = 1; i < ahead.Length; i++)
            {
                float leg = Vector3.Distance(ahead[i - 1], ahead[i]);
                if (leg >= left)
                {
                    aim = Vector3.Lerp(ahead[i - 1], ahead[i], left / leg);
                    break;
                }

                left -= leg;
            }

            MethodInfo free = typeof(PlacementController).GetMethod("CanBuildTower", Hidden);
            Vector2Int centre = context.Level.Grid.WorldToCell(aim);
            best = default;
            float nearest = float.MaxValue;
            for (int x = -SearchCells; x <= SearchCells; x++)
            {
                for (int y = -SearchCells; y <= SearchCells; y++)
                {
                    var cell = new Vector2Int(centre.x + x, centre.y + y);
                    float distance = new Vector2(x, y).magnitude;
                    if (distance < nearest && !taken.Contains(cell) && (bool)free.Invoke(placement, new object[] { cell }))
                    {
                        nearest = distance;
                        best = cell;
                    }
                }
            }

            return nearest < float.MaxValue;
        }

        private static float Distance(Vector3[] route, Vector3 from)
        {
            float nearest = float.MaxValue;
            for (int i = 1; i < route.Length; i++)
            {
                Vector3 leg = route[i] - route[i - 1];
                float along = leg.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(from - route[i - 1], leg) / leg.sqrMagnitude) : 0f;
                Vector3 to = from - (route[i - 1] + leg * along);
                to.y = 0f;
                nearest = Mathf.Min(nearest, to.magnitude);
            }

            return nearest;
        }

        private IEnumerator Switched(string name, Field field, float filmFactor, float weld, int seed)
        {
            _filmFactor = filmFactor;
            _weld = weld;
            _seed = seed;
            yield return Play(name + " film " + (filmFactor < 0f ? "rules" : "full") + " weld " + (weld < 0f ? "data" : F(weld).Trim()) + " seed " + seed, field);
        }

        private IEnumerator Play(string name, Field field)
        {
            SceneManager.LoadScene(SceneNames.Boot);
            yield return null;
            yield return null;
            SaveGuard.UseMemoryProgress();
            var progress = Services.Get<ProgressService>();
            foreach ((string id, int level) in field.Upgrades)
            {
                progress.Data.Upgrades.Add(new UpgradeLevel { Id = id, Level = level });
            }

            var level20 = AssetDatabase.LoadAssetAtPath<LevelDefinition>(Data + "Levels/" + field.Level + ".asset");
            DifficultyProfile profile = Services.Get<CampaignCatalog>().Difficulties[_difficulty];
            WaveDefinition[] waves = level20.GetWaves(profile);
            UnityEngine.Random.InitState(_seed);
            Services.Register(new LevelSession(level20, profile, false, null, new[] { waves[waves.Length - 1] }, field.Money, _seed));
            Time.captureDeltaTime = Step;
            SceneManager.LoadScene(SceneNames.Level);
            LevelContext context = null;
            while (context == null || context.Level == null || Object.FindAnyObjectByType<BossDirector>() == null)
            {
                yield return null;
                Services.TryGet(out context);
            }

            Stand(context, field);
            context.EnemySpawned.Subscribe(enemy => OnSpawned(enemy, field));
            yield return null;
            yield return Watch(name, context);
        }

        private void OnSpawned(Enemy enemy, Field field)
        {
            if (enemy.Definition.name != field.Boss)
            {
                return;
            }

            _boss = enemy;
            enemy.FilmHurt += (_, dealt) =>
            {
                _film += dealt;
                _pulses++;
                _biggestPulse = Mathf.Max(_biggestPulse, dealt);
            };
            enemy.DamagedBy += (_, source, dealt) =>
            {
                string by = source is Tower tower ? tower.Definition.name : source != null ? source.GetType().Name : "other";
                _dealt[by] = (_dealt.TryGetValue(by, out float sum) ? sum : 0f) + dealt;
            };
            if (_filmFactor >= 0f)
            {
                var afflictions = (Game.Combat.Afflictions)typeof(Enemy).GetField("_afflictions", Hidden).GetValue(enemy);
                afflictions.FilmDamageFactor = _filmFactor;
            }

            if (field.Lost > 0f)
            {
                // On another difficulty the raid takes its own share of the bar there.
                float lost = _difficulty == Medium ? field.Lost
                    : enemy.Definition.Boss.Raid.BarShareOn(Services.Get<CampaignCatalog>().Difficulties[_difficulty].name) * (enemy.Health.Max + enemy.Health.ArmorMax);
                float armour = Mathf.Max(0f, enemy.Health.Armor - lost);
                enemy.Health.LowerTo(enemy.Health.Current - Mathf.Max(0f, lost - enemy.Health.Armor), armour);
            }
        }

        private void Stand(LevelContext context, Field field)
        {
            var placement = Object.FindAnyObjectByType<PlacementController>();
            MethodInfo create = typeof(PlacementController).GetMethod("CreateTower", Hidden);
            foreach (Gun gun in field.Guns)
            {
                var definition = AssetDatabase.LoadAssetAtPath<TowerDefinition>(Data + "Towers/" + gun.Id + ".asset");
                Assert.IsNotNull(definition, gun.Id);
                ((Tower)create.Invoke(placement, new object[] { definition, gun.Cell, false })).SetLevel(gun.Level - 1);
            }

            foreach (Tower tower in Object.FindObjectsByType<Tower>())
            {
                foreach (Gun gate in field.Gates)
                {
                    if (tower.Definition.BlocksGroundEnemies && context.Level.Grid.WorldToCell(tower.Position) == gate.Cell)
                    {
                        tower.SetLevel(gate.Level - 1);
                    }
                }
            }

            MethodInfo launch = typeof(DroneController).GetMethod("Launch", Hidden);
            var drones = Object.FindAnyObjectByType<DroneController>();
            foreach ((DroneKind kind, int count) in field.Drones)
            {
                DroneDefinition definition = Array.Find(context.Level.Drones, d => d.Kind == kind);
                if (definition != null && kind == DroneKind.Repair && _weld >= 0f)
                {
                    _welder = definition;
                    _welderOwn = definition.RepairPerSecond;
                    Weld.SetValue(definition, _weld);
                }

                for (int i = 0; definition != null && i < count; i++)
                {
                    launch.Invoke(drones, new object[] { definition });
                }
            }

            context.Hero?.MoveTo(field.HeroPost);
        }

        private IEnumerator Watch(string name, LevelContext context)
        {
            var placement = Object.FindAnyObjectByType<PlacementController>();
            float began = Time.time;
            float spawned = -1f;
            float died = -1f;
            float furthest = 0f;
            float next = 0f;
            float baseLow = context.BaseHealth.Current;
            string states = string.Empty;
            string last = string.Empty;
            bool below = false;
            float halfAt = Time.time;
            while (Time.time - began < MostGameSeconds && context.Outcome == LevelOutcome.Running)
            {
                yield return null;
                baseLow = Mathf.Min(baseLow, context.BaseHealth.Current);
                if (_boss == null)
                {
                    continue;
                }

                spawned = spawned < 0f ? Time.time : spawned;
                if (!_boss.IsAlive)
                {
                    died = died < 0f ? Time.time : died;
                    continue;
                }

                if (_player == Player.Follows || (_player == Player.Answers && below))
                {
                    Move(context, placement);
                }

                float share = Share(_boss);
                furthest = Mathf.Max(furthest, share);
                var brain = _boss.GetComponent<ContinentBossBrain>();
                string state = brain != null ? brain.State : "Road";
                if (state != last)
                {
                    last = state;
                    states += F(Time.time - spawned) + state + " ";
                }

                if (!below && _boss.Health.BarFraction < 0.5f)
                {
                    below = true;
                    halfAt = Time.time;
                    Say(name, "below half at " + F(Time.time - spawned) + "share " + share.ToString("0.000", CultureInfo.InvariantCulture));
                }

                if (Time.time >= next)
                {
                    next = Time.time + SampleSeconds;
                    Say(name, F(Time.time - spawned) + share.ToString("0.000", CultureInfo.InvariantCulture) + " bar "
                        + F(_boss.Health.Current + _boss.Health.Armor) + state + " base " + F(context.BaseHealth.Current) + "gates " + Gates(context) + " guns " + Guns(context));
                }
            }

            float full = _boss != null ? _boss.Health.Max + _boss.Health.ArmorMax : 0f;
            Say(name, "VERDICT " + context.Outcome + " fight " + F((died < 0f ? Time.time : died) - spawned) + "s bar " + F(full) + "furthest "
                + furthest.ToString("0.000", CultureInfo.InvariantCulture) + " base " + F(context.BaseHealth.Current) + "/ " + F(context.BaseHealth.Max) + "low " + F(baseLow)
                + "gates " + Gates(context) + " guns " + Guns(context) + " sold " + _sold + " built " + _built + " money " + context.Wallet.Money + " left " + F(_boss != null && _boss.IsAlive ? _boss.Health.BarFraction * 100f : 0f) + "% half to end " + F((died < 0f ? Time.time : died) - halfAt) + " not-Log lines " + _errors);
            Say(name, "STATES " + states);
            float all = 0f;
            string shares = string.Empty;
            foreach (KeyValuePair<string, float> dealt in _dealt)
            {
                all += dealt.Value;
                shares += dealt.Key + " " + F(dealt.Value);
            }

            Say(name, "DAMAGE film " + F(_film) + "in " + _pulses + " pulses, biggest " + F(_biggestPulse) + "share " + (_film / Mathf.Max(1f, all)).ToString("0.000", CultureInfo.InvariantCulture) + " of " + F(all) + "| " + shares);
            Assert.Greater(spawned, 0f, "the boss never came");
        }

        private static float Share(Enemy boss)
        {
            Vector3[] ahead = boss.RemainingRoute();
            float left = 0f;
            for (int i = 1; i < ahead.Length; i++)
            {
                left += Vector3.Distance(ahead[i - 1], ahead[i]);
            }

            float all = boss.PathProgress + left;
            return all > 0f ? boss.PathProgress / all : 0f;
        }

        private static string Gates(LevelContext context)
        {
            var text = new StringBuilder();
            for (int i = 0; i < context.Structures.Count; i++)
            {
                if (context.Structures[i] is Tower tower && tower.Definition.BlocksGroundEnemies)
                {
                    text.Append(tower.HealthFraction.ToString("0.0", CultureInfo.InvariantCulture)).Append(' ');
                }
            }

            return text.ToString();
        }

        private static int Guns(LevelContext context)
        {
            int count = 0;
            for (int i = 0; i < context.Structures.Count; i++)
            {
                count += context.Structures[i] is Tower tower && !tower.Definition.BlocksGroundEnemies && tower.IsAlive ? 1 : 0;
            }

            return count;
        }

        private static string F(float value) => value.ToString("0.0", CultureInfo.InvariantCulture) + " ";

        private static void Say(string name, string line) => Debug.Log("[PT2] " + name + ": " + line);
    }
}
