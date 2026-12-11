using System.Collections.Generic;
using System.IO;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Batch C2-L1 in data, for a project the full generator is never run on: Ashen Reach's levels 1 to 5 from their
    /// specs (LevelSpecs.Ashen.01_05.cs), as ApplyRoundM6 made Crystal Plains' last three. One step, safe to run again:
    /// the levels with their maps, landmarks, baked ground, map sites and story rows (ApplyCampaignLevels, which also
    /// solves the campaign's waves and estimates the start money of a level without sums), then the continent's look
    /// kit over their themes again, so each wears the continent's set and mist with its own variants as round C2-F8a
    /// wrote them. Texts the English table lacks are printed as "key = text": add them to
    /// Resources/Localization/en.data.txt by hand and run again.
    /// The waves of every level outside the batch stay as they are stored: the import's solve covers the whole campaign,
    /// and Crystal Plains' last three levels hold waves later rounds wrote (M7b to B11), which today's solve does not
    /// give back. A wave file of another level that the solve changed is put back byte for byte and named in the report.
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>The levels this batch imports, in play order.</summary>
        public static readonly string[] AshenBatchOne = { "C2_01", "C2_02", "C2_03", "C2_04", "C2_05" };

        /// <summary>Imports the batch's levels and puts their themes back on the continent's look kit; returns both reports.</summary>
        public static string ApplyRoundC2L1()
        {
            var report = new System.Text.StringBuilder();
            Dictionary<string, byte[]> stored = WavesOutside(AshenBatchOne);
            report.Append(ApplyCampaignLevels(AshenBatchOne));
            report.Append(PutBack(stored)).Append('\n');
            report.Append(ApplyRoundC2F8aLooks());
            return report.ToString();
        }

        // The wave files of every level that is not in the batch, as they are on disk now.
        private static Dictionary<string, byte[]> WavesOutside(string[] batch)
        {
            var stored = new Dictionary<string, byte[]>();
            var mine = new HashSet<string>();
            foreach (string key in batch)
            {
                mine.Add($"{WavesFolder}/Waves_{key}.asset");
            }

            foreach (string guid in AssetDatabase.FindAssets("t:LevelWaves", new[] { WavesFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!mine.Contains(path))
                {
                    stored[path] = File.ReadAllBytes(path);
                }
            }

            return stored;
        }

        // Writes back each file the solve changed and names it; a file the solve gave back unchanged is left alone.
        private static string PutBack(Dictionary<string, byte[]> stored)
        {
            AssetDatabase.SaveAssets();
            var kept = new List<string>();
            foreach (KeyValuePair<string, byte[]> file in stored)
            {
                if (!File.Exists(file.Key) || !SameBytes(File.ReadAllBytes(file.Key), file.Value))
                {
                    File.WriteAllBytes(file.Key, file.Value);
                    AssetDatabase.ImportAsset(file.Key, ImportAssetOptions.ForceUpdate);
                    kept.Add(Path.GetFileNameWithoutExtension(file.Key));
                }
            }

            kept.Sort(System.StringComparer.Ordinal);
            return kept.Count == 0
                ? $"waves of the {stored.Count} other levels: the solve gave every one back as stored"
                : $"waves of the {stored.Count} other levels: {kept.Count} kept as stored against the solve ({string.Join(", ", kept)})";
        }

        private static bool SameBytes(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
            {
                return false;
            }

            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
