using Game.Balance;
using Game.Combat;
using UnityEngine;

namespace Game.Drones
{
    /// <summary>Everything a drone needs from the level to do its job, handed over once when it is launched.</summary>
    public readonly struct DroneWorld
    {
        public DroneWorld(Vector3 home, StructureRegistry structures, RepairDispatcher repairs, TargetRegistry targets, ProjectilePool projectiles, Vector3[] resourceNodes, System.Random oreDraws = null, OreSeam ore = null, DroneAirspace airspace = null)
        {
            Repairs = repairs;
            Home = home;
            Structures = structures;
            Targets = targets;
            Projectiles = projectiles;
            ResourceNodes = resourceNodes;
            OreDraws = oreDraws ?? new System.Random();
            Ore = ore ?? new OreSeam(BalanceRules.Default);
            Airspace = airspace ?? new DroneAirspace();
        }

        /// <summary>Where the base is: drones start here and the harvest drone delivers here.</summary>
        public Vector3 Home { get; }

        public StructureRegistry Structures { get; }

        /// <summary>Shares out the repair work between the repair drones of the level.</summary>
        public RepairDispatcher Repairs { get; }
        public TargetRegistry Targets { get; }
        public ProjectilePool Projectiles { get; }

        /// <summary>The ore nodes. Remco 2026-11-28: harvest drone keeps its cap; harvested money has no limit: a node never runs dry.</summary>
        public Vector3[] ResourceNodes { get; }

        /// <summary>What the level's ore gives, shared by all its harvest drones.</summary>
        public OreSeam Ore { get; }

        /// <summary>Who hangs where, shared by all drones of the level, so they do not hover on one spot.</summary>
        public DroneAirspace Airspace { get; }

        /// <summary>The draws of which node a harvest drone flies to: nothing else uses them, and they use no other stream.</summary>
        public System.Random OreDraws { get; }
    }
}
