using System.Collections.Generic;
using Game.Balance;
using Game.Enemies;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// How a wave's walkers are split over the main roads of a level that has more than one entrance (round 88m): the
    /// numbers behind the per-road rows of the next-wave preview and Dr. Voss's call of the first swing. Read from the wave's own data, like <see cref="WavePreview"/>, so it always matches what
    /// calling the wave would bring. What comes out of a rift or a pool is not a road's and is left out here: where
    /// those open stays a surprise.
    /// </summary>
    public static class FrontSplit
    {
        /// <summary>
        /// The main ground roads of a level that start at entrances of their own, in the order of the level's paths.
        /// Fewer than two means the level has one front and the preview shows no split.
        /// </summary>
        public static void Roads(LevelDefinition level, List<int> into)
        {
            into.Clear();
            EnemyPath[] paths = level != null ? level.Paths : null;
            for (int i = 0; paths != null && i < paths.Length; i++)
            {
                if (!paths[i].Flying && paths[i].Waypoints != null && paths[i].Waypoints.Length > 0 && level.RoleOfPath(i) == SpawnRole.Main && !SharesEntrance(paths, into, i))
                {
                    into.Add(i);
                }
            }
        }

        private static bool SharesEntrance(EnemyPath[] paths, List<int> roads, int index)
        {
            for (int r = 0; r < roads.Count; r++)
            {
                if (paths[roads[r]].Waypoints[0] == paths[index].Waypoints[0])
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Per road of <paramref name="roads"/> the walkers of the wave that enter there on the difficulty, a boss
        /// included; empty for no wave or a level with one road.
        /// </summary>
        /// <param name="routes">Per road of <paramref name="roads"/> the flight route over its gates (<see cref="RoutesOver"/>), or null to leave the flyers out.</param>
        /// <param name="offRoadBoss">The wave's boss when it comes up away from the roads (<see cref="BossApproach.IsOffRoad"/>): it is in no road's number.</param>
        public static void Collect(WaveDefinition wave, IReadOnlyList<int> roads, DifficultyProfile difficulty, List<RoadShare> into, IReadOnlyList<int> routes = null, EnemyDefinition offRoadBoss = null)
        {
            into.Clear();
            if (wave == null || difficulty == null || roads == null || roads.Count < 2)
            {
                return;
            }

            for (int r = 0; r < roads.Count; r++)
            {
                int count = 0;
                int flyers = 0;
                float weight = 0f;
                int route = routes != null && r < routes.Count ? routes[r] : NoRoute;
                IReadOnlyList<SpawnGroup> groups = wave.Groups;
                for (int g = 0; g < groups.Count; g++)
                {
                    SpawnGroup group = groups[g];
                    if (group.Enemy == null || group.Source != SpawnSource.Gate || group.Enemy == offRoadBoss)
                    {
                        continue;
                    }

                    if (!group.Enemy.Flies && group.PathIndex == roads[r])
                    {
                        int walkers = WaveScheduler.CountOf(group, difficulty);
                        count += walkers;
                        // A boss's bar is scaled apart from its wave; here it weighs as its book says, which is plenty.
                        weight += walkers * (group.Enemy.MaxHealth + group.Enemy.Armor);
                    }
                    else if (group.Enemy.Flies && group.PathIndex == route)
                    {
                        flyers += WaveScheduler.CountOf(group, difficulty);
                    }
                }

                into.Add(new RoadShare(roads[r], count, LeanOf(wave) == roads[r], flyers, weight));
            }
        }

        /// <summary>
        /// The road a wave leans on as the player is told it (round B9, ruling 193): the wave's own
        /// <see cref="WaveDefinition.LeanPath"/>, but <see cref="WaveDefinition.NoLean"/> for a wave that carries a boss.
        /// The boss is the news of that wave; a heavy road beside it says nothing.
        /// </summary>
        public static int LeanOf(WaveDefinition wave)
        {
            if (wave == null)
            {
                return WaveDefinition.NoLean;
            }

            IReadOnlyList<SpawnGroup> groups = wave.Groups;
            for (int g = 0; g < groups.Count; g++)
            {
                if (groups[g].Enemy != null && groups[g].Enemy.IsBoss)
                {
                    return WaveDefinition.NoLean;
                }
            }

            return wave.LeanPath;
        }

        /// <summary><see cref="RoutesOver"/> of a road no flight route crosses.</summary>
        public const int NoRoute = -1;

        /// <summary>
        /// Per road of <paramref name="roads"/> the flight route (an index into the level's paths) that crosses the
        /// kill zone of the road's own gates (round 88n): the route that comes within
        /// <see cref="LayoutChecks.KillZoneReach"/> cells of one of them, the nearest when two do; <see cref="NoRoute"/>
        /// for a road no route crosses. A route belongs to one road only, the one whose gates it comes nearest. On a
        /// level whose routes fly straight to the base (no positional raids) every road reads <see cref="NoRoute"/>.
        /// </summary>
        public static void RoutesOver(LevelDefinition level, IReadOnlyList<int> roads, List<int> into)
        {
            into.Clear();
            for (int r = 0; r < roads.Count; r++)
            {
                into.Add(NoRoute);
            }

            EnemyPath[] paths = level != null ? level.Paths : null;
            var nearest = new float[roads.Count];
            for (int p = 0; paths != null && p < paths.Length; p++)
            {
                if (!paths[p].Flying || paths[p].Waypoints == null || paths[p].Waypoints.Length < 2)
                {
                    continue;
                }

                int road = RoadUnder(level, paths[p], roads, out float distance);
                if (road >= 0 && (into[road] == NoRoute || distance < nearest[road]))
                {
                    into[road] = p;
                    nearest[road] = distance;
                }
            }
        }

        // The road (an index into roads) whose own gates a flight route comes nearest, within a kill zone's reach; -1 for none.
        private static int RoadUnder(LevelDefinition level, EnemyPath route, IReadOnlyList<int> roads, out float distance)
        {
            int best = -1;
            distance = LayoutChecks.KillZoneReach;
            BlockadeSpot[] gates = level.Blockades;
            for (int g = 0; gates != null && g < gates.Length; g++)
            {
                int road = RoadOfGate(level, gates[g].Cell, roads);
                float to = road >= 0 ? DistanceTo(route.Waypoints, gates[g].Cell) : float.MaxValue;
                if (to <= distance && (best < 0 || to < distance || road == best))
                {
                    distance = to;
                    best = road;
                }
            }

            return best;
        }

        /// <summary>
        /// The first of the roads (an index into <paramref name="roads"/>) that walks over the gate's cell, or -1: a
        /// gate past the junction belongs to the first road.
        /// </summary>
        public static int RoadOfGate(LevelDefinition level, Vector2Int gate, IReadOnlyList<int> roads)
        {
            for (int r = 0; r < roads.Count; r++)
            {
                Vector2Int[] corners = level.Paths[roads[r]].Waypoints;
                for (int i = 0; i + 1 < corners.Length; i++)
                {
                    if (DistanceToSegment(gate, corners[i], corners[i + 1]) < OnRoad)
                    {
                        return r;
                    }
                }
            }

            return -1;
        }

        // A gate's cell lies on a road's centre line; half a cell tells it from the next row.
        private const float OnRoad = 0.5f;

        private static float DistanceTo(Vector2Int[] route, Vector2Int cell)
        {
            float least = float.MaxValue;
            for (int i = 0; i + 1 < route.Length; i++)
            {
                least = Mathf.Min(least, DistanceToSegment(cell, route[i], route[i + 1]));
            }

            return least;
        }

        private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 along = b - a;
            float t = along.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(point - a, along) / along.sqrMagnitude) : 0f;
            return Vector2.Distance(point, a + along * t);
        }

        /// <summary>The weight (health and armour) of the walkers of all the listed roads together.</summary>
        public static float TotalWeight(IReadOnlyList<RoadShare> shares)
        {
            float total = 0f;
            for (int i = 0; i < shares.Count; i++)
            {
                total += shares[i].Weight;
            }

            return total;
        }

        /// <summary>The walkers of all the listed roads together.</summary>
        public static int Total(IReadOnlyList<RoadShare> shares)
        {
            int total = 0;
            for (int i = 0; i < shares.Count; i++)
            {
                total += shares[i].Count;
            }

            return total;
        }

        /// <summary>
        /// True for a wave that leans on another road than the last leaning wave before it: the swing the player is
        /// told of. The first leaning wave of a level is no swing (there is nothing to swing from).
        /// </summary>
        public static bool IsSwing(IReadOnlyList<WaveDefinition> waves, int index)
        {
            if (waves == null || index < 0 || index >= waves.Count || LeanOf(waves[index]) == WaveDefinition.NoLean)
            {
                return false;
            }

            for (int i = index - 1; i >= 0; i--)
            {
                if (LeanOf(waves[i]) != WaveDefinition.NoLean)
                {
                    return LeanOf(waves[i]) != LeanOf(waves[index]);
                }
            }

            return false;
        }

        /// <summary>Where the walkers of a road enter the field, in the world.</summary>
        public static Vector3 EntranceOf(LevelDefinition level, int pathIndex) =>
            level.Grid.CellToWorld(level.Paths[pathIndex].Waypoints[0]);
    }
}
