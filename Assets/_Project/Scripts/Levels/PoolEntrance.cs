using System.Collections.Generic;
using Game.Enemies;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// Which pool of a level a boss that rises out of one comes up in (Docs/BOSSES.md). In one place, because the boss
    /// itself, the roots that announce a rooted boss, the next-wave preview, the marker and the approach sound must all
    /// name the same pool. Pure logic over the level's data.
    /// </summary>
    public static class PoolEntrance
    {
        // A boss rising out of a pool takes one that joins the road no later than this share of the way to the base.
        private const float MaxRoadShare = 0.5f;

        /// <summary>
        /// The largest pool whose way to the road joins it in the road's first half, so the fight runs the road (a lake
        /// by the base would skip it); without one, the pool that joins the road earliest. False when the level has none.
        /// </summary>
        public static bool TryFind(LevelDefinition level, LiquidPools pools, PoolKinds kinds, out TerrainKind kind, out int index)
        {
            kind = TerrainKind.Ground;
            index = -1;
            int size = 0;
            float earliest = float.PositiveInfinity;
            bool early = false;
            foreach (TerrainKind candidate in KindsOf(kinds))
            {
                for (int p = 0; p < pools.Count(candidate); p++)
                {
                    IReadOnlyList<Vector2Int> pool = pools.Pool(candidate, p);
                    float share = RoadShareAt(level, Middle(level.Grid, pool));
                    bool isEarly = share <= MaxRoadShare;
                    bool better = isEarly ? !early || pool.Count > size : !early && share < earliest;
                    if (better)
                    {
                        size = pool.Count;
                        kind = candidate;
                        index = p;
                        early |= isEarly;
                        earliest = Mathf.Min(earliest, share);
                    }
                }
            }

            return index >= 0;
        }

        /// <summary>The pool cell nearest the middle of the pool.</summary>
        public static Vector3 Middle(GridMap grid, IReadOnlyList<Vector2Int> cells)
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < cells.Count; i++)
            {
                sum += grid.CellToWorld(cells[i]);
            }

            Vector3 centre = sum / Mathf.Max(1, cells.Count);
            Vector3 best = centre;
            float bestSqr = float.PositiveInfinity;
            for (int i = 0; i < cells.Count; i++)
            {
                Vector3 at = grid.CellToWorld(cells[i]);
                float dx = at.x - centre.x;
                float dz = at.z - centre.z;
                float sqr = dx * dx + dz * dz;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = at;
                }
            }

            return best;
        }

        /// <summary>How far along the road (0 at its start, 1 at the base) a walker from that point joins it.</summary>
        public static float RoadShareAt(LevelDefinition level, Vector3 point)
        {
            Vector3[] route = OffRoadRoute.Build(level, point, out float progress);
            float rest = 0f;
            for (int i = 2; i < route.Length; i++)
            {
                rest += Vector3.Distance(route[i - 1], route[i]);
            }

            float total = progress + rest;
            return total > 0f ? progress / total : 0f;
        }

        /// <summary>The terrain kinds behind a boss's pool flags.</summary>
        public static IEnumerable<TerrainKind> KindsOf(PoolKinds kinds)
        {
            if ((kinds & PoolKinds.Quicksand) != 0) yield return TerrainKind.Quicksand;
            if ((kinds & PoolKinds.Water) != 0) yield return TerrainKind.Water;
            if ((kinds & PoolKinds.Bog) != 0) yield return TerrainKind.Bog;
            if ((kinds & PoolKinds.Lava) != 0) yield return TerrainKind.Lava;
            if ((kinds & PoolKinds.Ice) != 0) yield return TerrainKind.Ice;
        }
    }
}
