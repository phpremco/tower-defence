using System.Collections.Generic;
using Game.Core;
using Game.Drones;
using Game.PathObjects;

namespace Game.Editor
{
    /// <summary>
    /// Which Blender exports of our own side the game imports in stage 3a (README rounds 9, 11 and 14): the gate, the base,
    /// the three drones, the path objects and the resource node, and which definition wears each. Exports that no game
    /// data uses yet are built as ready art without an owner (the R.A.T. and its carrier).
    /// </summary>
    public static class BlenderColonyCatalog
    {
        public const string GateAsset = "Gate";
        public const string BaseAsset = "Base";
        public const string ResourceNodeAsset = "Env/ResourceNode";
        public static readonly string[] GateLevels = { "G1", "G2", "G3" };
        public const string GateWreck = "Gate_Wreck";
        public const string BaseDamage = "Base_Damage";
        public const string BaseWreck = "Base_Wreck";

        /// <summary>The NTI flag that flies in the base's courtyard (Spencer pass 3), placed by its report.</summary>
        public const string FlagAsset = "NTI_Flag";

        /// <summary>The model each drone kind wears.</summary>
        public static readonly IReadOnlyDictionary<DroneKind, string> Drones = new Dictionary<DroneKind, string>
        {
            { DroneKind.Repair, "Drone_Repair" },
            { DroneKind.Harvest, "Drone_Harvest" },
            { DroneKind.Attack, "Drone_Attack" },
        };

        /// <summary>The model each path object look wears; looks not listed keep their procedural model.</summary>
        public static readonly IReadOnlyDictionary<PathObjectLook, string> PathObjects = new Dictionary<PathObjectLook, string>
        {
            { PathObjectLook.Mine, "Gadget_Mine" },
            { PathObjectLook.Chrono, "Gadget_Chrono" },
            { PathObjectLook.LavaBall, "Gadget_LavaBall" },
            // S5 3.6: the R.A.T. is the tracked model behind the same look (the old wheeled drone stays built, unworn).
            { PathObjectLook.GroundDrone, RatAsset },
            { PathObjectLook.Barrel, "Gadget_Barrel" },
            // C2-F4: the Decoy Beacon wears the thumper of round 18 (build_gadgets3.py), built ahead of its data until now.
            { PathObjectLook.Beacon, "Gadget_Decoy" },
        };

        /// <summary>Built ahead of their data: no path object or drone wears them yet.</summary>
        public static readonly string[] Unworn = { "Gadget_GroundDrone", "Gadget_RATCarrier" };

        public const string RatAsset = "Gadget_RAT";

        /// <summary>What each take is for, by its name in the exports.</summary>
        public static readonly IReadOnlyDictionary<string, ModelClipRole> Roles = new Dictionary<string, ModelClipRole>
        {
            { "Idle", ModelClipRole.Idle },
            { "Fly", ModelClipRole.Move },
            { "Drive", ModelClipRole.Move },
            { "Carry", ModelClipRole.Move },
            { "Work", ModelClipRole.Work },
            { "Hit", ModelClipRole.Hit },
            { "Repair", ModelClipRole.Repair },
            { "Build", ModelClipRole.Build },
            { "Collapse", ModelClipRole.Death },
            { "Arm", ModelClipRole.Deploy },
            { "Deploy", ModelClipRole.Deploy },
            { "Drop", ModelClipRole.Deploy },
            { "Land", ModelClipRole.Deploy },
            { "Fire", ModelClipRole.Fire },
            // The Decoy Beacon's hammer blow, played with every call it sends out (C2-F4, PathObject.Pulsed).
            { "Pulse", ModelClipRole.Fire },
            // The R.A.T. braking at the base ring and scanning (S5 3.6, PathObject.Parked).
            { "Park", ModelClipRole.Work },
            // The flag's cloth in the wind is its resting cycle.
            { "Wave", ModelClipRole.Idle },
        };

        /// <summary>Every export folder stage 3a reads.</summary>
        public static IEnumerable<string> SyncedAssets()
        {
            yield return GateAsset;
            yield return BaseAsset;
            yield return FlagAsset;
            yield return ResourceNodeAsset;
            foreach (string drone in Drones.Values)
            {
                yield return drone;
            }

            foreach (string gadget in PathObjects.Values)
            {
                yield return gadget;
            }

            foreach (string gadget in Unworn)
            {
                yield return gadget;
            }
        }

        /// <summary>The further model files beside an export's own FBX: the gate levels and wreck, the base overlay and wreck.</summary>
        public static IReadOnlyDictionary<string, string[]> ExtraModels()
        {
            var levels = new List<string>();
            foreach (string level in GateLevels)
            {
                levels.Add($"{GateAsset}_{level}.fbx");
            }

            levels.Add(GateWreck + ".fbx");
            return new Dictionary<string, string[]>
            {
                { GateAsset, levels.ToArray() },
                { BaseAsset, new[] { BaseDamage + ".fbx", BaseWreck + ".fbx" } },
            };
        }
    }
}
