using System.Collections.Generic;
using Game.Enemies;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// The road a creature takes that a boss sends out (S5 M7b-1c), one rule for every boss and level. While the boss walks
    /// its own road the creature goes on down that road. While one of the boss's acts has it off its road (under the
    /// ground, in a pool, at its entrance), the route it last walked says nothing about where it is, so the creature joins
    /// the nearest open road: no further along than the boss itself will join one, and in front of every gate the boss has
    /// not yet passed when it left its road, so nothing a boss calls skips a gate. The gates are the level's, standing or fallen.
    /// </summary>
    public sealed class CalledRoads
    {
        // A route's point or a gate this near to a road's middle line (in cells) lies on that road.
        private const float OnLineCells = 0.5f;

        // How much longer than the straight line (in cells) a stretch of road may be that still runs along it: a lane's width.
        private const float LaneCells = 1f;

        private readonly LevelDefinition _level;
        private readonly RoadLine[] _lines;
        private readonly List<float>[] _gates;

        public CalledRoads(LevelDefinition level)
        {
            _level = level;
            _lines = new RoadLine[level.Paths.Length];
            _gates = new List<float>[level.Paths.Length];
            for (int i = 0; i < _lines.Length; i++)
            {
                if (level.Paths[i].Flying)
                {
                    continue;
                }

                _lines[i] = new RoadLine(level.Road.Route(i));
                _gates[i] = new List<float>();
                foreach (BlockadeSpot gate in level.Blockades)
                {
                    float at = _lines[i].Project(level.Road.CentreOf(gate.Cell), out float off);
                    if (off <= OnLineCells * level.CellSize)
                    {
                        _gates[i].Add(at);
                    }
                }
            }
        }

        /// <summary>
        /// True when what a boss sends out can walk the boss's own remaining route: the boss walks that route itself, or an
        /// act holds it on the very stretch of road the route goes on along (a blow, a climb over a gate).
        /// </summary>
        public bool FollowsItsRoute(Enemy boss) => !boss.IsDirected || RunsAlongRoad(boss.RemainingRoute());

        /// <summary>True when the first leg of a route runs along one of the roads, forwards.</summary>
        public bool RunsAlongRoad(Vector3[] route)
        {
            if (route.Length < 2)
            {
                return true;
            }

            float cell = _level.CellSize;
            float straight = FlatDistance(route[0], route[1]);
            foreach (RoadLine line in _lines)
            {
                if (line == null)
                {
                    continue;
                }

                float from = line.Project(route[0], out float off);
                float to = line.Project(route[1], out float offNext);
                if (off <= _level.Road.HalfWidthCells * cell && offNext <= OnLineCells * cell
                    && to >= from && Mathf.Abs(to - from - straight) <= LaneCells * cell)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>For each path of the level, the furthest road length at which what this boss sends out now may join it.</summary>
        public float[] LimitsOf(Enemy boss) => LimitsOf(boss.Position, boss.RemainingRoute(), boss.PathProgress, boss.ReturnsTo);

        /// <param name="at">Where the boss is.</param>
        /// <param name="route">The rest of the route it last walked.</param>
        /// <param name="progress">How far along its road it was when it left that route.</param>
        /// <param name="returnsTo">Where it will come back to its road, when its act knows; else it would join from where it is.</param>
        public float[] LimitsOf(Vector3 at, Vector3[] route, float progress, Vector3? returnsTo)
        {
            Vector2Int cell = OffRoadRoute.NearestRoadCell(_level, returnsTo ?? at);
            if (!OffRoadRoute.TryProgress(_level.Road, cell, out int joins, out float join))
            {
                // It will join on a plaza, which belongs to no path: then the creature starts at the start of a road.
                return new float[_lines.Length];
            }

            float left = _lines[joins].Length - join;
            var limits = new float[_lines.Length];
            for (int i = 0; i < limits.Length; i++)
            {
                if (_lines[i] == null)
                {
                    continue;
                }

                // On another road the creature has at least as far to go as the boss will have, and every gate ahead of it.
                float furthest = i == joins ? join : _lines[i].Length - left;
                float passed = i == joins && WasOn(_lines[i], route) ? Mathf.Min(progress, join) : 0f;
                limits[i] = Mathf.Min(furthest, NextGate(i, passed) - Enemy.BlockadeStopDistance);
            }

            return limits;
        }

        private bool WasOn(RoadLine line, Vector3[] route)
        {
            if (route.Length < 2)
            {
                return true;
            }

            line.Project(route[1], out float off);
            return off <= OnLineCells * _level.CellSize;
        }

        private float NextGate(int path, float passed)
        {
            float next = float.PositiveInfinity;
            foreach (float gate in _gates[path])
            {
                if (gate > passed && gate < next)
                {
                    next = gate;
                }
            }

            return next;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = b.y;
            return Vector3.Distance(a, b);
        }
    }
}
