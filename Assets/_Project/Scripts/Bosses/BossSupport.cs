using System.Collections.Generic;
using Game.Enemies;
using Game.Levels;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// Sends a boss its support (ruling 193): while it lives, small packs of ordinary creatures come in now and then, by
    /// its data's row for the difficulty (<see cref="BossSupportPower"/>). A pack enters at the normal entrance of the
    /// road the boss is on (or is coming up on), so it walks into the guns the boss is fighting and skips no gate; its
    /// creatures are the wave's own, as tough and as well paid. The packs stop the moment the boss is gone, and what
    /// still walks of them flees into the ground, unpaid (ruling 195): a leftover pack must not hold up the win. Owned
    /// and ticked by the <see cref="BossDirector"/>.
    /// </summary>
    public sealed class BossSupport
    {
        private const string RoadState = "Road";

        private sealed class Watch
        {
            public ContinentBossBrain Brain;
            public BossSupportRow Row;
            public BossSupportClock Clock;
            public bool Landed;
        }

        private readonly LevelContext _context;
        private readonly EnemySpawner _spawner;
        private readonly List<int> _roads = new List<int>(4);
        private readonly List<Watch> _watched = new List<Watch>(2);
        private readonly List<Enemy> _alive = new List<Enemy>(32);
        private readonly List<EnemyDefinition> _queue = new List<EnemyDefinition>(16);
        private int _queuePath;
        private float _queueWait;
        private bool _sending;

        public BossSupport(LevelContext context, EnemySpawner spawner)
        {
            _context = context;
            _spawner = spawner;
            FrontSplit.Roads(context.Level, _roads);
            context.EnemySpawned.Subscribe(OnSpawned);
            context.EnemyKilled.Subscribe(OnKilled);
        }

        /// <summary>How many packs were sent in this level, for tests and probes.</summary>
        public int PacksSent { get; private set; }

        /// <summary>Support creatures still alive.</summary>
        public int Alive => _alive.Count;

        /// <summary>How many support creatures fled into the ground when their boss was gone, for tests and probes.</summary>
        public int Fled { get; private set; }

        /// <summary>The path the last pack came in on; -1 before the first.</summary>
        public int LastPath { get; private set; } = -1;

        public void Dispose()
        {
            _context.EnemySpawned.Unsubscribe(OnSpawned);
            _context.EnemyKilled.Unsubscribe(OnKilled);
        }

        /// <summary>
        /// A boss enters (a pooled boss again): its packs start over. A boss without a row for this difficulty gets none,
        /// and neither does a boss on its raid (ruling 196): packs come with its fight only.
        /// </summary>
        public void Follow(ContinentBossBrain brain)
        {
            for (int i = _watched.Count - 1; i >= 0; i--)
            {
                if (_watched[i].Brain == brain)
                {
                    _watched.RemoveAt(i);
                }
            }

            BossSupportRow row = _spawner != null && _context.Difficulty != null ? brain.Boss.Support.RowFor(_context.Difficulty.name) : null;
            if (row != null && row.Packs.Length > 0 && !brain.IsRaid)
            {
                _watched.Add(new Watch { Brain = brain, Row = row, Clock = new BossSupportClock(row.FirstDelay, row.Interval, row.MaxAlive, row.Packs.Length) });
            }
        }

        public void Tick(float deltaTime)
        {
            for (int i = _alive.Count - 1; i >= 0; i--)
            {
                // One that reached the base is gone without a kill.
                if (_alive[i] == null || !_alive[i].IsAlive)
                {
                    _alive.RemoveAt(i);
                }
            }

            for (int i = _watched.Count - 1; i >= 0; i--)
            {
                Watch watch = _watched[i];
                if (watch.Brain == null || !watch.Brain.Alive)
                {
                    // Its support ends with it, the creatures of a pack still to come included.
                    _watched.RemoveAt(i);
                    _queue.Clear();
                    if (_watched.Count == 0)
                    {
                        Flee();
                    }

                    continue;
                }

                watch.Landed |= watch.Brain.State == RoadState;
                if (watch.Landed && _queue.Count == 0 && watch.Clock.Tick(deltaTime, _alive.Count, out int pack))
                {
                    Call(watch, pack);
                }
            }

            SendQueued(deltaTime);
        }

        // The last boss is gone: its support leaves the field where it stands, without a bounty or a bite at the base.
        private void Flee()
        {
            for (int i = _alive.Count - 1; i >= 0; i--)
            {
                Enemy creature = _alive[i];
                if (creature != null && creature.IsAlive)
                {
                    _context.BossSupportFled.Raise(creature.Position);
                    _spawner.Withdraw(creature);
                    Fled++;
                }
            }

            _alive.Clear();
        }

        private void Call(Watch watch, int pack)
        {
            foreach (BossSupportMember member in watch.Row.Packs[pack].Members)
            {
                for (int n = 0; member.Enemy != null && n < member.Count; n++)
                {
                    _queue.Add(member.Enemy);
                }
            }

            _queuePath = RoadOf(watch.Brain);
            _queueWait = 0f;
            LastPath = _queuePath;
            PacksSent++;
        }

        // One creature at a time, a short step apart, so a pack comes in as a file and not as one heap.
        private void SendQueued(float deltaTime)
        {
            if (_queue.Count == 0)
            {
                return;
            }

            _queueWait -= deltaTime;
            while (_queue.Count > 0 && _queueWait <= 0f)
            {
                EnemyDefinition creature = _queue[0];
                _queue.RemoveAt(0);
                _queueWait += _watched.Count > 0 ? _watched[0].Brain.Boss.Support.Spacing : 0f;
                _sending = true;
                _spawner.Spawn(creature, _queuePath);
                _sending = false;
            }
        }

        // The ground road the boss is on, or the one it is coming up on while it is under the ground.
        private int RoadOf(ContinentBossBrain brain)
        {
            LevelDefinition level = _context.Level;
            Vector3 at = brain.Enemy.ReturnsTo ?? brain.transform.position;
            int path = level.Road.PathOf(OffRoadRoute.NearestRoadCell(level, at));
            if (_roads.Contains(path))
            {
                return path;
            }

            return _roads.Count > 0 ? _roads[0] : Mathf.Max(0, path);
        }

        private void OnSpawned(Enemy enemy)
        {
            if (_sending)
            {
                _alive.Add(enemy);
            }
        }

        private void OnKilled(Enemy enemy) => _alive.Remove(enemy);
    }
}
