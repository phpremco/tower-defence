using System;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Round C3T in data, for a project the full generator is never run on: Northern Crown's levels 16 to 20 calibrated
    /// against the pressure judge (HumanPlans on the expected player). Only the named levels are imported again from their
    /// specs, with their look variants; Warden's Lake also takes the Frost Warden's finale and raid numbers. Safe to run
    /// again: unchanged specs change no file.
    /// </summary>
    public static partial class ProjectGenerator
    {
        private const string WardensLakeKey = "C3_20";

        [MenuItem("Tools/Generate/C3T Northern Crown 16 to 20 calibration")]
        public static void ApplyRoundC3TMenu() => Debug.Log(ApplyRoundC3T(NorthBatchFour));

        /// <summary>Imports the named levels of Northern Crown's fourth batch again; returns the reports.</summary>
        public static string ApplyRoundC3T(params string[] keys)
        {
            var report = new StringBuilder();
            report.Append(ApplyNorthLevels(keys));
            report.Append(ApplyLookVariants(keys));
            if (Array.IndexOf(keys, WardensLakeKey) >= 0)
            {
                report.Append('\n').Append(ApplyRoundF9Data());
            }

            return report.ToString();
        }
    }
}
