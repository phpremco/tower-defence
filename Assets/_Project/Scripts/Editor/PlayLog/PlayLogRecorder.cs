using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Game.Core;
using Game.Drones;
using Game.Economy;
using Game.Enemies;
using Game.Hero;
using Game.Levels;
using Game.Towers;

namespace Game.Editor.PlayLog
{
    /// <summary>
    /// Writes down one game for the balance work, as JSON lines handed to its writer: a "start" line (the
    /// level, the difficulty, the permanent upgrades in use), a "wave" line when a wave gives way to the next (the money
    /// by source, the guns with their cells, gates, base, drones, what got through and how far anything came), a "boss"
    /// line when a boss falls or the game ends, a "timing" line when a wave's last walker is dead (<see cref="GateTimingLog"/>),
    /// and an "end" line. Since format 2 a wave line also tells where the hero stood and went, the abilities used and the
    /// coins spent on repairs, so a replay can do the same. Since format 3 it also tells how the hero fared
    /// (<see cref="HeroHealthLog"/>), and there is a "tank" line per tank (<see cref="TankLog"/>) and a "fronts" line
    /// where a rush and tanks shared a road (<see cref="RoadFronts"/>). It only listens to events the game raises anyway and
    /// reads what it shows; nothing in the game knows it exists. It records nothing about the player.
    /// </summary>
    public sealed class PlayLogRecorder
    {
        /// <summary>The result of a level that was left before its end.</summary>
        public const string Left = "left";

        private const float SampleSeconds = 0.5f;
        private const float BossSampleSeconds = 2f;
        private const float TimingSampleSeconds = 0.2f;

        // 2 (S5 M8d): the hero's post, moves and abilities and the repairs in the wave line, and the timing lines.
        // 3 (S5 M8g): the hero's health in the wave line, and the tank and fronts lines.
        // 4 (rHUM): the data the level was played on in the start line ("data", see DataStamp), and a "buy" line per gun built
        // or raised (the wave, the time and the bank after it), so a replay knows when he bought and what he kept in hand.
        private const int Format = 4;

        private sealed class Boss
        {
            public string Name;
            public int Wave;
            public float SpawnedAt;
            public float MaxHealth;
            public readonly StringBuilder Samples = new StringBuilder();
        }

        private readonly LevelContext _context;
        private readonly Action<string> _write;
        private readonly Func<float> _clock;
        private readonly List<Enemy> _alive = new List<Enemy>(256);
        private readonly HashSet<Enemy> _heard = new HashSet<Enemy>();
        private readonly HashSet<Drone> _drones = new HashSet<Drone>();
        private readonly Dictionary<Enemy, Boss> _bosses = new Dictionary<Enemy, Boss>();

        private int _money;
        private int _wave;
        private float _waveStart;
        private float _nextSample;
        private float _nextBossSample;
        private float _nextTiming;
        private readonly GateTimingLog _timing;
        private readonly TankLog _tanks;
        private readonly RoadFronts _fronts;
        private readonly HeroHealthLog _heroHealth;

        // The creature that came in last; the game names its road right after it.
        private Enemy _last;

        // The hero's post when the wave's line opened, and what happened since, as JSON lists.
        private Commander _hero;
        private int _openingPost = -1;
        private int _post = -1;
        private readonly StringBuilder _moves = new StringBuilder();
        private readonly StringBuilder _abilities = new StringBuilder();

        // The gun or gate that was selected when the last sum was spent, as it was then: a repair is told after it is done.
        private Tower _paidFor;
        private int _paid;
        private bool _paidForWreck;
        private float _paidForHealth;
        private int _repairSpent;
        private readonly StringBuilder _repairs = new StringBuilder();

        // Money lands a moment before the event that says where it came from.
        private int _unclaimed;
        private int _kills;
        private int _harvest;
        private int _earlyCall;
        private int _sold;
        private int _drop;
        private int _other;
        private int _spent;
        private int _killed;
        private int _leaks;
        private float _furthestGround;
        private float _furthestAir;
        private bool _finished;

        // What stands on the field, as it was last looked at: when a level is left its towers are gone with their scene.
        private string _guns = "[]";
        private string _gates = "[]";

        /// <param name="context">The game to follow; it is only listened to.</param>
        /// <param name="clock">The game's time (the game's speed and its pauses are in it).</param>
        public PlayLogRecorder(LevelContext context, Func<float> clock, Action<string> write)
        {
            _context = context;
            _clock = clock;
            _write = write;
            _money = context.Wallet.Money;
            _waveStart = clock();
            _timing = new GateTimingLog(context, write);
            _tanks = new TankLog(write);
            _timing.Arrived = _tanks.Arrived;
            _fronts = new RoadFronts(context.Level.CellSize, write);
            _heroHealth = new HeroHealthLog(clock, Abandon);
            context.Wallet.Changed += OnMoney;
            context.WaveStarted.Subscribe(OnWaveStarted);
            context.WaveCalledEarly.Subscribe(OnCalledEarly);
            context.EnemySpawned.Subscribe(OnSpawned);
            context.EnemyKilled.Subscribe(OnKilled);
            context.GateSpawned.Subscribe(OnCameIn);
            context.WaveFinished.Subscribe(OnWaveSent);
            context.TowerRepaired.Subscribe(OnRepaired);
            context.TowerSold.Subscribe(OnSold);
            context.TowerScrapped.Subscribe(OnSold);
            context.DroneLaunched.Subscribe(OnDroneLaunched);
            context.Changed.Subscribe(OnChanged);
            context.TowerBuilt.Subscribe(OnBuilt);
            context.TowerUpgraded.Subscribe(OnUpgraded);
            if (context.Events != null)
            {
                context.Events.Landed += OnLanded;
            }

            HearHero();
        }

        public LevelContext Context => _context;

        /// <summary>True once the game's end is written.</summary>
        public bool Finished => _finished;

        /// <summary>The first line. <paramref name="upgrades"/> are the permanent upgrades in use and their levels.</summary>
        public void Start(string level, string difficulty, IReadOnlyList<UpgradeLevel> upgrades, string version, string data = "")
        {
            var bought = new JsonLine();
            for (int i = 0; upgrades != null && i < upgrades.Count; i++)
            {
                if (upgrades[i].Level > 0)
                {
                    bought.Add(upgrades[i].Id, upgrades[i].Level);
                }
            }

            _write(new JsonLine()
                .Add("type", "start")
                .Add("format", Format)
                .Add("version", version)
                .Add("data", data ?? string.Empty)
                .Add("level", level)
                .Add("difficulty", difficulty)
                .Add("waves", _context.WaveCount)
                .Add("money", _context.Wallet.Money)
                .Add("energy", _context.DroneEnergy != null ? _context.DroneEnergy.Stored : 0)
                .Add("base", _context.BaseHealth != null ? _context.BaseHealth.Max : 0f)
                .Add("infinite_money", _context.Wallet.Infinite)
                .Raw("upgrades", bought.ToString())
                .ToString());
        }

        /// <summary>Called often (every editor frame): looks now and then how far the creatures have come and how the bosses stand.</summary>
        public void Tick()
        {
            float now = _clock();
            if (_finished)
            {
                return;
            }

            HearHero();
            if (now >= _nextTiming)
            {
                _nextTiming = now + TimingSampleSeconds;
                _timing.Look(now);
                _fronts.Look(now);
            }

            if (now < _nextSample)
            {
                return;
            }

            _nextSample = now + SampleSeconds;
            bool bosses = now >= _nextBossSample;
            if (bosses)
            {
                _nextBossSample = now + BossSampleSeconds;
                LookAtStructures();
            }

            for (int i = 0; i < _alive.Count; i++)
            {
                Enemy enemy = _alive[i];
                if (enemy != null && enemy.IsAlive)
                {
                    Measure(enemy);
                    if (bosses && _bosses.TryGetValue(enemy, out Boss boss))
                    {
                        Sample(boss, enemy, now);
                    }
                }
            }
        }

        /// <summary>Writes what is open and lets go of the game: at its end, or when the level is left ("left").</summary>
        public void Finish(string result)
        {
            if (_finished)
            {
                return;
            }

            _finished = true;
            try
            {
                WriteWave(result != Left);
                foreach (KeyValuePair<Enemy, Boss> boss in _bosses)
                {
                    WriteBoss(boss.Value, null);
                }

                _bosses.Clear();
                _timing.Finish();
                _tanks.Finish();
                _fronts.Finish();
                _write(new JsonLine()
                    .Add("type", "end")
                    .Add("result", result)
                    .Add("wave", _context.WaveNumber)
                    .Add("t", _clock())
                    .Add("stars", _context.Result != null ? _context.Result.Stars : 0)
                    .Add("base", _context.BaseHealth != null ? _context.BaseHealth.Current : 0f)
                    .Add("money", _context.Wallet.Money)
                    .ToString());
            }
            finally
            {
                Release();
            }
        }

        /// <summary>Lets go of the game without writing anything more.</summary>
        public void Abandon()
        {
            _finished = true;
            Release();
        }

        // The game raises these events: whatever goes wrong here ends the log and never reaches it.
        private void Safely(Action write)
        {
            try
            {
                write();
            }
            catch (Exception)
            {
                Abandon();
            }
        }

        private void Release()
        {
            _context.Wallet.Changed -= OnMoney;
            _context.WaveStarted.Unsubscribe(OnWaveStarted);
            _context.WaveCalledEarly.Unsubscribe(OnCalledEarly);
            _context.EnemySpawned.Unsubscribe(OnSpawned);
            _context.EnemyKilled.Unsubscribe(OnKilled);
            _context.GateSpawned.Unsubscribe(OnCameIn);
            _context.WaveFinished.Unsubscribe(OnWaveSent);
            _context.TowerRepaired.Unsubscribe(OnRepaired);
            _context.TowerSold.Unsubscribe(OnSold);
            _context.TowerScrapped.Unsubscribe(OnSold);
            _context.DroneLaunched.Unsubscribe(OnDroneLaunched);
            _context.Changed.Unsubscribe(OnChanged);
            _context.TowerBuilt.Unsubscribe(OnBuilt);
            _context.TowerUpgraded.Unsubscribe(OnUpgraded);
            if (_context.Events != null)
            {
                _context.Events.Landed -= OnLanded;
            }

            if (_hero != null)
            {
                _hero.Changed -= OnHeroChanged;
                _hero.AbilityUsed -= OnAbilityUsed;
            }

            _heroHealth.Release();

            foreach (Enemy enemy in _heard)
            {
                if (enemy != null)
                {
                    enemy.ReachedEnd -= OnReachedEnd;
                    enemy.Deactivated -= OnDeactivated;
                }
            }

            foreach (Drone drone in _drones)
            {
                if (drone != null)
                {
                    drone.Delivered -= OnDelivered;
                }
            }
        }

        private void OnMoney(int money) => Safely(() => CountMoney(money));

        private void CountMoney(int money)
        {
            int change = money - _money;
            _money = money;
            if (change < 0)
            {
                _spent -= change;
                RememberPaidFor(-change);
                return;
            }

            // Nobody claimed the sum before this one.
            _other += _unclaimed;
            _unclaimed = change;
        }

        private int Claim()
        {
            int claimed = _unclaimed;
            _unclaimed = 0;
            return claimed;
        }

        // A repair is paid first, then done, then told: what it was and how bad it was are only here to be read.
        private void RememberPaidFor(int coins)
        {
            _paidFor = _context.SelectedPlacedTower;
            _paid = coins;
            if (_paidFor != null)
            {
                _paidForWreck = _paidFor.IsWrecked;
                _paidForHealth = _paidFor.Health.Fraction;
            }
        }

        // [t, "Blockade", x, y, coins (0 with infinite money), share of its health before, whether it was rebuilt from a wreck]
        private void OnRepaired() => Safely(() =>
        {
            Tower tower = _context.SelectedPlacedTower;
            bool known = tower != null && ReferenceEquals(tower, _paidFor);
            if (tower != null)
            {
                UnityEngine.Vector2Int cell = _context.Level.Grid.WorldToCell(tower.Position);
                int coins = known ? _paid : 0;
                _repairSpent += coins;
                Open(_repairs).Append(JsonLine.Quoted(tower.Definition.name))
                    .Append(',').Append(Whole(cell.x)).Append(',').Append(Whole(cell.y)).Append(',').Append(Whole(coins))
                    .Append(',').Append(known ? JsonLine.Number(_paidForHealth) : "null")
                    .Append(',').Append(known ? _paidForWreck ? "true" : "false" : "null").Append(']');
            }

            _paidFor = null;
        });

        // The hero is put on the field after the level's other parts, so it is looked for until it is there.
        private void HearHero()
        {
            if (_hero != null || _context.Hero == null)
            {
                return;
            }

            _hero = _context.Hero;
            _openingPost = _post = _hero.PostIndex;
            _hero.Changed += OnHeroChanged;
            _hero.AbilityUsed += OnAbilityUsed;
            _heroHealth.Hear(_hero);
        }

        // [t, post]: when it was sent, not when it got there.
        private void OnHeroChanged() => Safely(() =>
        {
            if (_hero.PostIndex != _post)
            {
                _post = _hero.PostIndex;
                Open(_moves).Append(Whole(_post)).Append(']');
            }
        });

        // [t, "ability", slot, post, x, z of where it stood]
        private void OnAbilityUsed(int slot, HeroAbilityDefinition ability, UnityEngine.Vector3 at) => Safely(() =>
            Open(_abilities).Append(JsonLine.Quoted(ability.Id)).Append(',').Append(Whole(slot)).Append(',').Append(Whole(_hero.PostIndex))
                .Append(',').Append(JsonLine.Number(at.x)).Append(',').Append(JsonLine.Number(at.z)).Append(']'));

        // A new entry of a list, which starts with the time it happened at.
        private StringBuilder Open(StringBuilder list) =>
            list.Append(list.Length > 0 ? "," : string.Empty).Append('[').Append(JsonLine.Number(_clock())).Append(',');

        private static string Whole(int value) => value.ToString(CultureInfo.InvariantCulture);

        private string DescribeHero()
        {
            var hero = new JsonLine().Add("post", _openingPost).Add("post_end", _post);
            if (_hero != null)
            {
                UnityEngine.Vector2Int cell = _context.Level.Grid.WorldToCell(_hero.GuardedPosition);
                hero.Raw("gate_end", "[" + Whole(cell.x) + "," + Whole(cell.y) + "]").Add("down", _hero.IsDown);
            }

            return hero.Raw("moves", "[" + _moves + "]").Raw("abilities", "[" + _abilities + "]").ToString();
        }

        private void OnCameIn(int path) => Safely(() =>
        {
            _timing.CameInAt(path);
            Enemy enemy = _last;
            _last = null;
            if (enemy != null && !enemy.Definition.IsBoss && enemy.Layer != TargetLayers.Air)
            {
                _tanks.CameIn(enemy, path, _timing.GateOf(path));
                _fronts.CameIn(enemy, path, GateTimingLog.IsTank(enemy.Definition));
            }
        });

        private void OnWaveSent(int wave) => Safely(() =>
        {
            _timing.WaveSent();
            _fronts.WaveSent();
        });

        private void OnKilled(Enemy enemy) => Safely(() =>
        {
            _timing.Gone(enemy, ShareOf(enemy), _clock());
            _tanks.Gone(enemy, ShareOf(enemy), _clock(), "killed");
            _fronts.Gone(enemy);
            _kills += Claim();
            _killed++;
            if (_bosses.TryGetValue(enemy, out Boss boss))
            {
                _bosses.Remove(enemy);
                float now = _clock();
                Sample(boss, enemy, now);
                WriteBoss(boss, now);
            }
        });

        private void OnDelivered(int value) => Safely(() => _harvest += Claim());

        private void OnSold() => Safely(() => _sold += Claim());

        private void OnBuilt() => Safely(() => Bought("build"));

        private void OnUpgraded() => Safely(() => Bought("upgrade"));

        // The guns' cells stay in the wave line; this line only dates the purchase and shows the bank it left.
        private void Bought(string what) => _write(new JsonLine()
            .Add("type", "buy")
            .Add("wave", _context.WaveNumber)
            .Add("t", _clock())
            .Add("what", what)
            .Add("bank", _context.Wallet.Money)
            .ToString());

        private void OnCalledEarly(int bonus) => Safely(() => _earlyCall += Claim());

        private void OnLanded(LevelEvent levelEvent, UnityEngine.Vector2Int cell) => Safely(() =>
        {
            if (levelEvent.Kind == LevelEventKind.SupplyDrop)
            {
                _drop += Claim();
            }
        });

        private void OnWaveStarted() => Safely(() =>
        {
            if (_wave > 0)
            {
                WriteWave(true);
            }

            _wave = _context.WaveNumber;
            _waveStart = _clock();
            _timing.WaveStarted(_wave, _waveStart);
            _fronts.WaveStarted(_wave, _waveStart);
        });

        private void OnSpawned(Enemy enemy) => Safely(() =>
        {
            Follow(enemy);
            _timing.Spawned(enemy);
            _tanks.Spawned(enemy, _clock());
            _last = enemy;
        });

        private void Follow(Enemy enemy)
        {
            // A pooled creature comes by again every time it is sent out: it is listened to once.
            if (_heard.Add(enemy))
            {
                enemy.ReachedEnd += OnReachedEnd;
                enemy.Deactivated += OnDeactivated;
                _heroHealth.Hear(enemy);
            }

            if (!_alive.Contains(enemy))
            {
                _alive.Add(enemy);
            }

            if (enemy.Definition != null && enemy.Definition.IsBoss)
            {
                _bosses[enemy] = new Boss
                {
                    Name = enemy.Definition.name,
                    Wave = _context.WaveNumber,
                    SpawnedAt = _clock(),
                    MaxHealth = enemy.Health != null ? enemy.Health.Max + enemy.Health.ArmorMax : 0f,
                };
            }
        }

        private void OnReachedEnd(Enemy enemy) => Safely(() =>
        {
            _leaks++;
            Measure(enemy);
            _tanks.Gone(enemy, ShareOf(enemy), _clock(), "base");
        });

        private void OnDeactivated(Enemy enemy) => Safely(() =>
        {
            _alive.Remove(enemy);
            _timing.Gone(enemy, ShareOf(enemy), _clock());
            _tanks.Gone(enemy, ShareOf(enemy), _clock(), "gone");
            _fronts.Gone(enemy);
        });

        private void OnDroneLaunched(Drone drone) => Safely(() =>
        {
            if (_drones.Add(drone))
            {
                drone.Delivered += OnDelivered;
            }
        });

        private void OnChanged()
        {
            if (_context.Outcome != LevelOutcome.Running)
            {
                Safely(() => Finish(_context.Outcome == LevelOutcome.Won ? "won" : "lost"));
            }
        }

        internal static float ShareOf(Enemy enemy)
        {
            float whole = enemy.PathProgress + enemy.DistanceToGoal;
            return whole > 0f ? enemy.PathProgress / whole : 0f;
        }

        private void Measure(Enemy enemy)
        {
            float share = ShareOf(enemy);
            if (enemy.Layer == TargetLayers.Air)
            {
                _furthestAir = Math.Max(_furthestAir, share);
            }
            else
            {
                _furthestGround = Math.Max(_furthestGround, share);
            }
        }

        // [seconds since it came, share of its road, health left with its armour]
        private static void Sample(Boss boss, Enemy enemy, float now)
        {
            float health = enemy.Health.Current + enemy.Health.Armor;
            boss.Samples.Append(boss.Samples.Length > 0 ? "," : string.Empty)
                .Append('[').Append(JsonLine.Number(now - boss.SpawnedAt, 1)).Append(',').Append(JsonLine.Number(ShareOf(enemy), 3)).Append(',').Append(JsonLine.Number(health, 0)).Append(']');
        }

        private void WriteBoss(Boss boss, float? diedAt)
        {
            _write(new JsonLine()
                .Add("type", "boss")
                .Add("boss", boss.Name)
                .Add("wave", boss.Wave)
                .Add("t_spawn", boss.SpawnedAt)
                .Raw("t_death", diedAt.HasValue ? JsonLine.Number(diedAt.Value) : "null")
                .Add("health", boss.MaxHealth, 0)
                .Raw("road", "[" + boss.Samples + "]")
                .ToString());
        }

        private void LookAtStructures()
        {
            var guns = new StringBuilder("[");
            var gates = new StringBuilder("[");
            for (int i = 0; _context.Structures != null && i < _context.Structures.Count; i++)
            {
                if (_context.Structures[i] is Tower tower)
                {
                    Describe(tower, tower.Definition.BlocksGroundEnemies ? gates : guns);
                }
            }

            _guns = guns.Append(']').ToString();
            _gates = gates.Append(']').ToString();
        }

        // With its field standing it is looked at now; otherwise as it was a moment ago.
        private void WriteWave(bool fieldStands)
        {
            if (fieldStands)
            {
                LookAtStructures();
            }

            // The bonus of an early call has landed but is the next wave's: it is claimed there.
            string earned = new JsonLine()
                .Add("kills", _kills).Add("harvest", _harvest).Add("early_call", _earlyCall)
                .Add("sold", _sold).Add("drop", _drop).Add("other", _other).ToString();
            var drones = new JsonLine();
            AddDrones(drones, "repair", _context.Level.RepairDrone);
            AddDrones(drones, "harvest", _context.Level.HarvestDrone);
            AddDrones(drones, "attack", _context.Level.AttackDrone);
            _write(new JsonLine()
                .Add("type", "wave")
                .Add("wave", _wave)
                .Add("t_start", _waveStart)
                .Add("t_end", _clock())
                .Add("money", _context.Wallet.Money)
                .Raw("earned", earned)
                .Add("spent", _spent)
                .Add("energy", _context.DroneEnergy != null ? _context.DroneEnergy.Stored : 0)
                .Add("killed", _killed)
                .Add("leaks", _leaks)
                .Add("alive", _alive.Count)
                .Add("furthest", _furthestGround, 3)
                .Add("furthest_air", _furthestAir, 3)
                .Add("base", _context.BaseHealth != null ? _context.BaseHealth.Current : 0f, 0)
                .Raw("gates", _gates)
                .Raw("guns", _guns)
                .Raw("drones", drones.ToString())
                .Raw("hero", DescribeHero())
                .Add("repair_spent", _repairSpent)
                .Raw("repairs", "[" + _repairs + "]")
                .Raw("hero_health", _heroHealth.Take())
                .ToString());
            _openingPost = _post;
            _repairSpent = 0;
            _moves.Clear();
            _abilities.Clear();
            _repairs.Clear();
            _kills = _harvest = _earlyCall = _sold = _drop = _other = _spent = _killed = _leaks = 0;
            _furthestGround = _furthestAir = 0f;
        }

        private void AddDrones(JsonLine line, string name, DroneDefinition drone) => line.Add(name, _context.ActiveDrones(drone));

        // ["PulseRifle", level (1 is as built), x, y, share of its health]
        private void Describe(Tower tower, StringBuilder into)
        {
            UnityEngine.Vector2Int cell = _context.Level.Grid.WorldToCell(tower.Position);
            into.Append(into.Length > 1 ? "," : string.Empty)
                .Append('[').Append(JsonLine.Quoted(tower.Definition.name))
                .Append(',').Append((tower.LevelIndex + 1).ToString(CultureInfo.InvariantCulture))
                .Append(',').Append(cell.x.ToString(CultureInfo.InvariantCulture))
                .Append(',').Append(cell.y.ToString(CultureInfo.InvariantCulture))
                .Append(',').Append(JsonLine.Number(tower.Health.Fraction))
                .Append(']');
        }
    }
}
