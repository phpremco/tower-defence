using Game.Enemies;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Round B12 (ruling 211) in data, for a project the full generator is never run on. One step that writes only what
    /// this round changed and is safe to run again: the Gravemaw's raid ends at <see cref="BossRaidPower.DefaultBarShare"/>
    /// of its bar, a gate takes half of its weight and blows (a full gate holds twice as long against it; the base and
    /// every other creature are untouched), and a gate it stands on keeps holding the walkers behind it.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>
        /// What a gate takes of the Gravemaw's weight and blows. Measured before (Medium, Remco's gates): 43.5 points a
        /// second, a full one-star gate (700) down 16 s after it lands on it, a two-star gate (1120) after 26 s; half of
        /// that doubles both.
        /// </summary>
        public const float GravemawGateDamageShare = 0.5f;

        /// <summary>
        /// Remco's level 20 game of 2026-12-09: Rollers rolled over a gate that still stood at three quarters of its health
        /// because the Gravemaw lay on it, which read as a fault. Its gates hold until they fall.
        /// </summary>
        public const bool GravemawWalkersFollowOverGates = false;

        /// <summary>Writes this round's values into the Gravemaw's boss data; nothing else is touched.</summary>
        public static string ApplyRoundB12Data()
        {
            BossSpec spec = GravemawSpec();
            var boss = AssetDatabase.LoadAssetAtPath<BossDefinition>($"{BossFolder}/{GravemawId}Boss.asset");
            if (spec == null || boss == null)
            {
                return "the Gravemaw's spec or boss data is missing: nothing written";
            }

            var so = new SerializedObject(boss);
            so.FindProperty("_raid._barShare").floatValue = BossRaidPower.DefaultBarShare;
            WriteGateNumbers(so, spec);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(boss);
            AssetDatabase.SaveAssets();
            return $"{boss.name}: raid until {boss.Raid.BarShare} of its bar is lost; a gate takes {boss.Climb.GateDamageShare} of its weight and blows; "
                + $"walkers follow it over a gate {boss.Climb.WalkersFollowOverGates}";
        }

        // What a boss does to a gate it climbs, for a fresh asset (CreateBossData) and for this step.
        private static void WriteGateNumbers(SerializedObject boss, BossSpec spec)
        {
            boss.FindProperty("_climb._gateDamageShare").floatValue = spec.GateDamageShare;
            boss.FindProperty("_climb._walkersFollowOverGates").boolValue = spec.WalkersFollowOverGates;
        }
    }
}
