using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;

namespace Game.Editor.PlayLog
{
    /// <summary>
    /// A short fingerprint of the data a level is played on (round rHUM): the level asset and every asset it depends on
    /// (its waves, creatures, guns, difficulties), read as the files on disk. Stamped into a play log's start line, so a log
    /// can be matched to the data it was played on and a retune makes the old logs visibly stale. Editor only.
    /// </summary>
    public static class DataStamp
    {
        private const int Length = 12;

        public static string Of(UnityEngine.Object level)
        {
            string path = level != null ? AssetDatabase.GetAssetPath(level) : string.Empty;
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            var files = new List<string>(AssetDatabase.GetDependencies(path, true));
            files.RemoveAll(f => !f.EndsWith(".asset", StringComparison.Ordinal));
            files.Sort(StringComparer.Ordinal);
            using (MD5 md5 = MD5.Create())
            {
                foreach (string file in files)
                {
                    byte[] bytes = File.ReadAllBytes(file);
                    md5.TransformBlock(bytes, 0, bytes.Length, null, 0);
                }

                md5.TransformFinalBlock(new byte[0], 0, 0);
                return BitConverter.ToString(md5.Hash).Replace("-", string.Empty).Substring(0, Length).ToLowerInvariant();
            }
        }
    }
}
