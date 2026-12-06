using System.Reflection;
using Game.Enemies;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// TEST FIX (ruling 196): the Gravemaw's data now names the start of its road as its arrival, and no boss asset
    /// names the colony rig any more. The rig entrance's code stays, so the classes written about it (the entrance scene
    /// from the rig, the trip back, the arena's walk-in) run it with the arrival put back in memory for the case. Nothing
    /// is written to disk: the field of the loaded asset is set, and set back when the case is over.
    /// </summary>
    internal static class GravemawArrival
    {
        private static readonly FieldInfo Arrival = typeof(BossDefinition).GetField("_arrival", BindingFlags.Instance | BindingFlags.NonPublic);
        private static BossArrival? _kept;

        private static BossDefinition Boss => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(RoundP2Field.BossPath).Boss;

        /// <summary>For this case the Gravemaw comes up under the colony rig, as before ruling 196.</summary>
        public static void UseTheRig()
        {
            BossDefinition boss = Boss;
            _kept ??= boss.Arrival;
            Arrival.SetValue(boss, BossArrival.ColonyRig);
        }

        /// <summary>Its arrival is its data's again.</summary>
        public static void Restore()
        {
            if (_kept.HasValue)
            {
                Arrival.SetValue(Boss, _kept.Value);
                _kept = null;
            }
        }
    }
}
