using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// TEST FIX (ruling 198 c): level 20's data no longer has the Gravemaw's cameo (its raid on wave 30 is the first
    /// meeting), but the cameo's code stays. The cases written about the cameo put the event back into the in-memory
    /// copy of the level they load, with the numbers the level's data had; nothing is written to disk.
    /// </summary>
    internal static class Level20Cameo
    {
        private static readonly Vector2Int Cell = new Vector2Int(10, 22);
        private static readonly Color Tint = new Color(1f, 0.95f, 0.62f, 1f);
        private const int Wave = 29;
        private const float Delay = 8f;
        private const float Seconds = 6f;
        private const float Radius = 1.5f;
        private const float Exposed = 2.5f;
        private const int Feeds = 4;
        private const float FeedSeconds = 6f;
        private const float FeedRate = 1.5f;

        /// <summary>Adds the cameo event to this copy of the level when it has none.</summary>
        public static void Ensure(SerializedObject level)
        {
            SerializedProperty events = level.FindProperty("_events");
            for (int i = 0; i < events.arraySize; i++)
            {
                if (events.GetArrayElementAtIndex(i).FindPropertyRelative("_kind").intValue == (int)LevelEventKind.BossCameo)
                {
                    return;
                }
            }

            events.InsertArrayElementAtIndex(events.arraySize);
            SerializedProperty cameo = events.GetArrayElementAtIndex(events.arraySize - 1);
            cameo.FindPropertyRelative("_kind").intValue = (int)LevelEventKind.BossCameo;
            cameo.FindPropertyRelative("_fromWave").intValue = Wave;
            cameo.FindPropertyRelative("_toWave").intValue = Wave;
            SerializedProperty cells = cameo.FindPropertyRelative("_cells");
            cells.arraySize = 1;
            cells.GetArrayElementAtIndex(0).vector2IntValue = Cell;
            cameo.FindPropertyRelative("_delay").floatValue = Delay;
            cameo.FindPropertyRelative("_seconds").floatValue = Seconds;
            cameo.FindPropertyRelative("_radius").floatValue = Radius;
            cameo.FindPropertyRelative("_amount").floatValue = Exposed;
            cameo.FindPropertyRelative("_energy").intValue = 0;
            cameo.FindPropertyRelative("_coinsPerDifficulty").arraySize = 0;
            cameo.FindPropertyRelative("_feeds").intValue = Feeds;
            cameo.FindPropertyRelative("_feedSeconds").floatValue = FeedSeconds;
            cameo.FindPropertyRelative("_feedRate").floatValue = FeedRate;
            cameo.FindPropertyRelative("_focus").boolValue = true;
            cameo.FindPropertyRelative("_color").colorValue = Tint;
        }
    }
}
