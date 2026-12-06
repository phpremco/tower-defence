using System;
using System.Collections.Generic;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using Game.Towers;
using UnityEngine;

namespace Game.Editor.PlayLog
{
    /// <summary>
    /// Follows the walkers of every wave to the first gate of their road that stood when the wave started, and hands a
    /// <see cref="GateTiming"/> line to its writer once the wave's last one is dead. It only reads. A creature that
    /// doesn't come in at the start of a road (out of a nest, a pool or a boss) has no road here and isn't counted.
    /// </summary>
    public sealed class GateTimingLog
    {
        // A tank is a walker slower than this (cells a second) with at least this much health and armour in its data.
        private const float TankSpeed = 1f;
        private const float TankHealth = 200f;

        // Where a creature stands before a gate, and how far off a road's line a gate may lie, in cells.
        private const float StandBeforeGate = 1.4f;
        private const float GateOffRoad = 1.5f;

        // A walker in an outer lane stops a little short of the stand point on the road's line: biting the gate from this
        // close counts as standing there.
        private const float BitesWithin = 2f;

        private sealed class Road
        {
            public GateTiming Timing;
            public Tower Gate;
            public string Cell;
            public float Stand;
        }

        private sealed class Followed
        {
            public Road Road;
            public GateTiming.Walker Walker;
        }

        private readonly LevelContext _context;
        private readonly Action<string> _write;
        private readonly Dictionary<int, Road> _roads = new Dictionary<int, Road>();
        private readonly List<Road> _open = new List<Road>();
        private readonly Dictionary<Enemy, Followed> _followed = new Dictionary<Enemy, Followed>();
        private int _wave;
        private float _waveStart;
        private Enemy _last;

        public GateTimingLog(LevelContext context, Action<string> write)
        {
            _context = context;
            _write = write;
        }

        /// <summary>Told when a followed walker has reached its gate, by the timing line's own rule.</summary>
        public Action<Enemy, float> Arrived { get; set; }

        /// <summary>Whether a walker of this kind is a tank.</summary>
        public static bool IsTank(EnemyDefinition kind) => kind.Speed < TankSpeed && kind.MaxHealth + kind.Armor >= TankHealth;

        /// <summary>The cell, as JSON, of the road's first gate that stood when the wave under way started; null without one.</summary>
        public string GateOf(int path) => _roads.TryGetValue(path, out Road road) ? road.Cell : null;

        public void WaveStarted(int wave, float now)
        {
            WaveSent();
            _roads.Clear();
            _wave = wave;
            _waveStart = now;
            for (int path = 0; path < _context.Level.Paths.Length; path++)
            {
                if (!_context.Level.Paths[path].Flying && FirstGate(path, out Tower gate, out float progress))
                {
                    Vector2Int cell = _context.Level.Grid.WorldToCell(gate.Position);
                    float stand = progress - StandBeforeGate * _context.Level.CellSize;
                    string gateCell = FormattableString.Invariant($"[{cell.x},{cell.y}]");
                    var road = new Road { Gate = gate, Cell = gateCell, Stand = stand, Timing = new GateTiming(wave, path, now, gateCell, stand) };
                    _roads[path] = road;
                    _open.Add(road);
                }
            }
        }

        /// <summary>The wave under way has sent everything.</summary>
        public void WaveSent()
        {
            foreach (Road road in _roads.Values)
            {
                road.Timing.AllSent = true;
            }
        }

        /// <summary>The creature that came in last; the game names its road right after it.</summary>
        public void Spawned(Enemy enemy)
        {
            // A pooled creature that was never heard to die can't be followed under two waves.
            Gone(enemy, 0f, _waveStart);
            _last = enemy;
        }

        public void CameInAt(int path)
        {
            Enemy enemy = _last;
            _last = null;
            if (_wave == 0 || enemy == null || enemy.Definition.IsBoss || enemy.Layer == TargetLayers.Air || !_roads.TryGetValue(path, out Road road))
            {
                return;
            }

            EnemyDefinition kind = enemy.Definition;
            _followed[enemy] = new Followed { Road = road, Walker = road.Timing.Add(kind.name, IsTank(kind)) };
        }

        public void Gone(Enemy enemy, float share, float now)
        {
            if (_followed.TryGetValue(enemy, out Followed followed))
            {
                _followed.Remove(enemy);
                followed.Road.Timing.Died(followed.Walker, share, now);
            }
        }

        public void Look(float now)
        {
            foreach (KeyValuePair<Enemy, Followed> pair in _followed)
            {
                if (pair.Key != null && pair.Key.IsAlive)
                {
                    Road road = pair.Value.Road;
                    float at = pair.Key.PathProgress;
                    bool bites = pair.Key.IsBesieging && at > road.Stand - BitesWithin * _context.Level.CellSize;
                    bool reached = pair.Value.Walker.Reached;
                    road.Timing.Look(pair.Value.Walker, bites ? Mathf.Max(at, road.Stand) : at, now, HealthOf(road.Gate));
                    if (!reached && pair.Value.Walker.Reached)
                    {
                        Arrived?.Invoke(pair.Key, now);
                    }
                }
            }

            for (int i = _open.Count - 1; i >= 0; i--)
            {
                Road road = _open[i];
                road.Timing.LookAtGate(HealthOf(road.Gate));
                if (road.Timing.Over)
                {
                    Write(road);
                    _open.RemoveAt(i);
                }
            }
        }

        /// <summary>The level is over: every wave still open is written as it stands.</summary>
        public void Finish()
        {
            for (int i = 0; i < _open.Count; i++)
            {
                Write(_open[i]);
            }

            _open.Clear();
            _followed.Clear();
        }

        private void Write(Road road)
        {
            if (!road.Timing.IsEmpty)
            {
                _write(road.Timing.Line());
            }
        }

        private static float HealthOf(Tower gate) => gate != null && !gate.IsWrecked ? gate.Health.Fraction : 0f;

        private bool FirstGate(int path, out Tower first, out float progress)
        {
            first = null;
            progress = float.PositiveInfinity;
            for (int i = 0; _context.Structures != null && i < _context.Structures.Count; i++)
            {
                if (_context.Structures[i] is Tower tower && tower.Definition.BlocksGroundEnemies && tower.IsAlive
                    && Along(path, tower.Position, out float at) && at < progress)
                {
                    first = tower;
                    progress = at;
                }
            }

            return first != null;
        }

        // How far along a road's line the point lies, when it lies on the road at all.
        private bool Along(int path, Vector3 point, out float at)
        {
            Vector2Int[] cells = _context.Level.Paths[path].Waypoints;
            float reach = GateOffRoad * _context.Level.CellSize;
            float best = reach * reach;
            float length = 0f;
            at = -1f;
            for (int i = 1; i < cells.Length; i++)
            {
                Vector3 from = Centre(cells[i - 1]);
                Vector3 leg = Centre(cells[i]) - from;
                Vector3 to = point - from;
                leg.y = to.y = 0f;
                float t = leg.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(to, leg) / leg.sqrMagnitude) : 0f;
                float off = (to - leg * t).sqrMagnitude;
                if (off < best)
                {
                    best = off;
                    at = length + leg.magnitude * t;
                }

                length += leg.magnitude;
            }

            return at >= 0f;
        }

        private Vector3 Centre(Vector2Int cell) =>
            _context.Level.Road.IsRoad(cell) ? _context.Level.Road.CentreOf(cell) : _context.Level.Grid.CellToWorld(cell);
    }
}
