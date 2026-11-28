using System.Collections.Generic;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// The validator of a level's road windows (S5 3.9, <see cref="RouteWindow"/>) against the level they are written
    /// for and the waves it stores: a window names a main ground road of the level, once, and never the first (the
    /// side roads walk its last cells, so it cannot close); a road that opens or closes has a gate of its own (it is
    /// a front, not a back door); on every wave of every difficulty at least one main road is open; and no wave sends
    /// a walker onto a road that is closed on that wave: not through its gate, not through a boss entrance, and not
    /// out of a nest or a pool whose way to the road joins it. That holds the wave scripts' own road plans and the
    /// windows together. The level validator and the tests run it.
    /// </summary>
    public static class RouteChecks
    {
        public static void Check(LevelDefinition level, IReadOnlyList<DifficultyProfile> difficulties, List<string> errors)
        {
            RouteWindow[] windows = level.Routes;
            if (windows.Length == 0)
            {
                return;
            }

            var mainRoads = new List<int>();
            FrontSplit.Roads(level, mainRoads);
            for (int i = 0; i < windows.Length; i++)
            {
                RouteWindow window = windows[i];
                string problem = window.Problem();
                if (problem != null)
                {
                    errors.Add($"{level.name}: {problem}.");
                }

                if (!mainRoads.Contains(window.PathIndex))
                {
                    errors.Add($"{level.name}: a road window names path {window.PathIndex}, which is no main ground road with an entrance of its own.");
                    continue;
                }

                if (window.PathIndex == mainRoads[0])
                {
                    errors.Add($"{level.name}: a road window names path {window.PathIndex}, the level's first main road: the other roads join it, so it stays open.");
                }

                for (int j = 0; j < i; j++)
                {
                    if (windows[j].PathIndex == window.PathIndex)
                    {
                        errors.Add($"{level.name}: road {window.PathIndex} has two windows.");
                    }
                }

                if (!HasGate(level, window.PathIndex, mainRoads))
                {
                    errors.Add($"{level.name}: road {window.PathIndex} opens or closes during the level but has no gate of its own.");
                }
            }

            var joins = new Joins(level);
            for (int d = 0; d < difficulties.Count; d++)
            {
                CheckWaves(level, difficulties[d], mainRoads, joins, errors);
            }
        }

        // Wave by wave on one difficulty: a road stays open, and nothing walks in where the road is closed.
        private static void CheckWaves(LevelDefinition level, DifficultyProfile difficulty, List<int> mainRoads, Joins joins, List<string> errors)
        {
            WaveDefinition[] waves = level.GetWaves(difficulty);
            RouteWindow[] windows = level.Routes;
            for (int w = 0; waves != null && w < waves.Length; w++)
            {
                int open = mainRoads.Count;
                for (int i = 0; i < windows.Length; i++)
                {
                    if (!mainRoads.Contains(windows[i].PathIndex) || windows[i].OpenOn(w + 1, difficulty))
                    {
                        continue;
                    }

                    open--;
                    string sender = Sender(level, waves[w], windows[i].PathIndex, joins);
                    if (sender != null)
                    {
                        errors.Add($"{level.name} {difficulty.name} wave {w + 1}: {sender} on road {windows[i].PathIndex}, which is closed on that wave.");
                    }
                }

                if (open <= 0)
                {
                    errors.Add($"{level.name} {difficulty.name} wave {w + 1}: every main road is closed.");
                }
            }
        }

        // The first group of the wave that would set a creature on the road, in words, or null. A gate group is
        // written for the road; a boss entrance is the gate or a place of its own; a nest or a pool sends its walkers
        // to the nearest road cell (OffRoadRoute, as the spawner does when no road is closed). Flyers out of a nest
        // fly: a closed road does not concern them.
        private static string Sender(LevelDefinition level, WaveDefinition wave, int pathIndex, Joins joins)
        {
            IReadOnlyList<SpawnGroup> groups = wave.Groups;
            for (int g = 0; g < groups.Count; g++)
            {
                SpawnGroup group = groups[g];
                if (group.Enemy == null || group.Count <= 0)
                {
                    continue;
                }

                SpawnSource source = group.Source;
                bool atGate = source == SpawnSource.Gate || (source == SpawnSource.Entrance && level.BossEntrance.Kind == EntranceKind.Gate);
                if (atGate)
                {
                    if (group.PathIndex == pathIndex)
                    {
                        return $"{group.Enemy.name} come in at the gate";
                    }

                    continue;
                }

                if (group.Enemy.Flies)
                {
                    continue;
                }

                if (source == SpawnSource.Entrance)
                {
                    if (joins.RoadOf(level.BossEntrance.Cell) == pathIndex)
                    {
                        return $"{group.Enemy.name} come out of the boss entrance";
                    }
                }
                else if (source == SpawnSource.Nest)
                {
                    if (joins.NestJoins(group, pathIndex))
                    {
                        return $"{group.Enemy.name} come out of a nest";
                    }
                }
                else if (joins.PoolJoins(source, group.Enemy.IsBoss, pathIndex))
                {
                    return $"{group.Enemy.name} come out of a {source} pool";
                }
            }

            return null;
        }

        // A gate belongs to the first main road that walks over its cell (FrontSplit's rule); the road needs one.
        private static bool HasGate(LevelDefinition level, int pathIndex, List<int> mainRoads)
        {
            BlockadeSpot[] gates = level.Blockades;
            for (int g = 0; gates != null && g < gates.Length; g++)
            {
                int road = FrontSplit.RoadOfGate(level, gates[g].Cell, mainRoads);
                if (road >= 0 && mainRoads[road] == pathIndex)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Which road a creature that starts off the road joins, per cell, read once per level: the path of the road
        /// cell nearest to it (<see cref="OffRoadRoute.NearestRoadCell"/>, <see cref="RoadCorridor.PathOf"/>).
        /// </summary>
        private sealed class Joins
        {
            private readonly LevelDefinition _level;
            private readonly LiquidPools _pools;
            private readonly Dictionary<Vector2Int, int> _roadOf = new Dictionary<Vector2Int, int>();

            public Joins(LevelDefinition level)
            {
                _level = level;
                _pools = new LiquidPools(level);
            }

            public int RoadOf(Vector2Int cell)
            {
                if (!_roadOf.TryGetValue(cell, out int road))
                {
                    road = _level.Road.PathOf(OffRoadRoute.NearestRoadCell(_level, _level.Grid.CellToWorld(cell)));
                    _roadOf[cell] = road;
                }

                return road;
            }

            // The nest the group names, or any nest of the creature's element it may be drawn from.
            public bool NestJoins(SpawnGroup group, int pathIndex)
            {
                ElementNest[] nests = _level.Nests;
                if (group.Nest > 0)
                {
                    return group.Nest <= nests.Length && RoadOf(nests[group.Nest - 1].Cell) == pathIndex;
                }

                for (int n = 0; n < nests.Length; n++)
                {
                    if (nests[n].Element == group.Enemy.Element && RoadOf(nests[n].Cell) == pathIndex)
                    {
                        return true;
                    }
                }

                return false;
            }

            // The pool the spawner would take (the one nearest the main road's start, or the boss entrance for a
            // boss), any cell of it: the surface cell a creature climbs out of is drawn per spawn.
            public bool PoolJoins(SpawnSource source, bool boss, int pathIndex)
            {
                Vector2Int near = boss ? _level.BossEntrance.Cell : _level.MainRoad[0];
                if (!_pools.TryFindPool(LiquidPools.KindOf(source), near, out IReadOnlyList<Vector2Int> pool))
                {
                    return false;
                }

                for (int i = 0; i < pool.Count; i++)
                {
                    if (RoadOf(pool[i]) == pathIndex)
                    {
                        return true;
                    }
                }

                return false;
            }
        }
    }
}
