using System.Collections.Generic;
using Game.Enemies;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// Where a wave's boss really comes from (round PT2). The wave's data only says which road it fights on: a boss with
    /// an arrival of its own (<see cref="BossArrival"/>) rises from a pool or under the colony's rig, so the road rows of
    /// the preview, the alarm's marker and the approach sound read this instead of the wave's path. It follows the same
    /// choices the spawner and the boss's own entrance make.
    /// </summary>
    public readonly struct BossApproach
    {
        private BossApproach(EnemyDefinition boss, BossWayIn way, Vector3 point, TerrainKind liquid)
        {
            Boss = boss;
            Way = way;
            Point = point;
            Liquid = liquid;
        }

        /// <summary>The boss, or null when the wave brings none.</summary>
        public EnemyDefinition Boss { get; }

        public BossWayIn Way { get; }

        /// <summary>Where it comes up, in the world: the middle of its pool, or the start of its road.</summary>
        public Vector3 Point { get; }

        /// <summary>The liquid it rises from; <see cref="TerrainKind.Ground"/> unless <see cref="Way"/> is a pool.</summary>
        public TerrainKind Liquid { get; }

        /// <summary>True for a boss that does not come down a road: it belongs in no road's row.</summary>
        public bool IsOffRoad => Boss != null && (Way == BossWayIn.Pool || Way == BossWayIn.Ground);

        /// <summary>True for a boss that does not simply walk in: the preview gives its arrival a row of its own.</summary>
        public bool IsTold => Boss != null && Way != BossWayIn.Road;

        /// <summary>The approach of a wave's (first) boss; one without a boss for a wave that brings none.</summary>
        public static BossApproach Of(LevelDefinition level, WaveDefinition wave)
        {
            IReadOnlyList<SpawnGroup> groups = wave != null ? wave.Groups : null;
            for (int i = 0; groups != null && i < groups.Count; i++)
            {
                if (groups[i].Enemy != null && groups[i].Enemy.IsBoss)
                {
                    return Of(level, groups[i].Enemy, groups[i].Source, groups[i].PathIndex);
                }
            }

            return default;
        }

        /// <summary>The approach of a boss sent from this source down this path.</summary>
        public static BossApproach Of(LevelDefinition level, EnemyDefinition boss, SpawnSource source, int pathIndex)
        {
            if (boss == null)
            {
                return default;
            }

            if (boss.Boss != null && boss.Boss.Arrival == BossArrival.ColonyRig)
            {
                var clearance = new StructureClearance(level);
                if (clearance.HasColonyRig)
                {
                    return new BossApproach(boss, BossWayIn.Ground, clearance.ColonyRigPosition, TerrainKind.Ground);
                }
            }

            // Its own pool goes before whatever the wave names: the boss moves itself there (ContinentBossBrain).
            if (boss.Boss != null && boss.Boss.Arrival == BossArrival.Pool)
            {
                var pools = new LiquidPools(level);
                if (PoolEntrance.TryFind(level, pools, boss.Boss.Dive.Pools, out TerrainKind kind, out int pool))
                {
                    return new BossApproach(boss, BossWayIn.Pool, PoolEntrance.Middle(level.Grid, pools.Pool(kind, pool)), kind);
                }
            }

            BossEntrance entrance = level.BossEntrance;
            if (source == SpawnSource.Entrance && entrance.Kind != EntranceKind.Gate)
            {
                BossWayIn way = entrance.Kind == EntranceKind.Pool ? BossWayIn.Pool : BossWayIn.Ground;
                return new BossApproach(boss, way, level.Grid.CellToWorld(entrance.Cell), way == BossWayIn.Pool ? level.Terrain.KindAt(entrance.Cell) : TerrainKind.Ground);
            }

            if (source != SpawnSource.Gate && source != SpawnSource.Entrance && source != SpawnSource.Nest)
            {
                return new BossApproach(boss, BossWayIn.Pool, level.Grid.CellToWorld(entrance.Cell), LiquidPools.KindOf(source));
            }

            BossWayIn byRoad = boss.Boss != null && boss.Boss.EntersFromTheGround ? BossWayIn.Burrow : BossWayIn.Road;
            return new BossApproach(boss, byRoad, FrontSplit.EntranceOf(level, pathIndex), TerrainKind.Ground);
        }
    }
}
