using System;
using System.IO;
using Game.Core;
using Game.Economy;
using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.PlayLog
{
    /// <summary>
    /// Editor only (this assembly is in no build): logs every game a player plays in the editor, for the balance work.
    /// It watches from outside for a level that starts and puts a <see cref="PlayLogRecorder"/> on it. Off for bots,
    /// tools and tests: they start a level without its briefing, and their editors run in batch mode. The environment
    /// variable TD_PLAYLOG overrules both ways: 1 logs every level, 0 none. Anything that goes wrong in here ends the
    /// log of that game and is never thrown into it.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayLogHook
    {
        public const string Switch = "TD_PLAYLOG";

        private static PlayLogRecorder _recorder;
        private static LevelContext _seen;

        static PlayLogHook()
        {
            EditorApplication.update += OnUpdate;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        /// <param name="playerWatches">The level was started for a player (with its briefing and story).</param>
        /// <param name="practice">A boss arena, whose waves are no level's.</param>
        /// <param name="overrule">The environment's own word: "1" on, "0" off, anything else none.</param>
        public static bool ShouldRecord(bool playerWatches, bool practice, bool batchMode, string overrule)
        {
            if (overrule == "1" || overrule == "0")
            {
                return overrule == "1";
            }

            return playerWatches && !practice && !batchMode;
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode)
            {
                Close();
                _seen = null;
            }
        }

        private static void OnUpdate()
        {
            if (!EditorApplication.isPlaying)
            {
                return;
            }

            try
            {
                Watch();
            }
            catch (Exception)
            {
                // A log that cannot be kept is given up; the game goes on.
                _recorder?.Abandon();
                _recorder = null;
            }
        }

        private static void Watch()
        {
            bool inLevel = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == SceneNames.Level;
            if (_recorder != null && !inLevel)
            {
                Close();
            }

            if (!inLevel || !Services.TryGet(out LevelContext context))
            {
                return;
            }

            // The level's controllers are added after its context is registered; its events are the last it waits for.
            if (!ReferenceEquals(context, _seen) && context.Events != null)
            {
                Close();
                _seen = context;
                if (ShouldRecord(context.StoryEnabled, context.Practice, Application.isBatchMode, Environment.GetEnvironmentVariable(Switch)))
                {
                    Open(context);
                }
            }

            _recorder?.Tick();
        }

        private static void Open(LevelContext context)
        {
            string level = context.Level.name;
            string difficulty = context.Difficulty != null ? context.Difficulty.name : string.Empty;
            string project = Path.GetDirectoryName(Application.dataPath);
            var file = new PlayLogFile(PlayLogFile.PathFor(project, DateTime.Now, level, difficulty));
            _recorder = new PlayLogRecorder(context, () => Time.time, file.Append);
            // The log must name the upgrades the level was played with: developer mode's, when it is on.
            ProgressService service = context.DevKit;
            if (service == null)
            {
                Services.TryGet(out service);
            }

            ProgressData progress = service?.Data;
            _recorder.Start(level, difficulty, progress?.Upgrades, Application.version, DataStamp.Of(context.Level));
        }

        private static void Close()
        {
            try
            {
                _recorder?.Finish(PlayLogRecorder.Left);
            }
            catch (Exception)
            {
                // Half torn down with its scene: what was written so far stands.
            }

            _recorder = null;
        }
    }
}
