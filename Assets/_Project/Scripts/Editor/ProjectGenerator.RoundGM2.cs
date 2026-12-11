using Game.Levels;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Round GM2 (ruling 236) in data, for a project the full generator is never run on: level 20's waves get the
    /// Gravemaw's health multipliers of <see cref="LevelSpecs.DrillFinaleBoss"/> (Medium x2 of the old bar instead of
    /// x2.5). Writes nothing else and is safe to run again.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>Writes the continent boss multipliers into level 20's waves; no solve, no layout.</summary>
        public static string ApplyRoundGM2()
        {
            var waves = AssetDatabase.LoadAssetAtPath<LevelWaves>($"{DataRoot}/Waves/Waves_{DrillheadKey}.asset");
            if (waves == null)
            {
                return "level 20's waves are missing: nothing written";
            }

            string finale = WriteFinaleBars(waves, LevelSpecs.DrillFinaleBoss);
            AssetDatabase.SaveAssets();
            return finale;
        }
    }
}
