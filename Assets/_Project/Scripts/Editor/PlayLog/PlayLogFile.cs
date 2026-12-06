using System;
using System.IO;
using System.Text;

namespace Game.Editor.PlayLog
{
    /// <summary>
    /// The file one game is logged to, a line at a time, under the project's Logs folder (git-ignored): never the saves,
    /// never <c>persistentDataPath</c>. A write that fails ends the log quietly; the game never notices.
    /// </summary>
    public sealed class PlayLogFile
    {
        /// <summary>Under the project's folder.</summary>
        public const string Folder = "Logs/Playtests";

        private readonly string _path;

        public PlayLogFile(string path)
        {
            _path = path;
        }

        public string Path => _path;

        /// <summary>True once a write has failed: nothing more is written.</summary>
        public bool Failed { get; private set; }

        /// <summary>The path of a game's log: <c>&lt;project&gt;/Logs/Playtests/&lt;date&gt;_&lt;level&gt;_&lt;difficulty&gt;.jsonl</c>.</summary>
        public static string PathFor(string projectFolder, DateTime startedAt, string level, string difficulty) =>
            System.IO.Path.Combine(projectFolder, Folder, $"{startedAt:yyyy-MM-dd_HH-mm-ss}_{Safe(level)}_{Safe(difficulty)}.jsonl");

        public void Append(string line)
        {
            if (Failed)
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_path));
                File.AppendAllText(_path, line + "\n", new UTF8Encoding(false));
            }
            catch (Exception)
            {
                // A full disk, a locked or a missing folder: whatever it is, the player is in the middle of a game.
                Failed = true;
            }
        }

        private static string Safe(string name)
        {
            var text = new StringBuilder();
            foreach (char c in name ?? string.Empty)
            {
                text.Append(char.IsLetterOrDigit(c) || c == '_' ? c : '-');
            }

            return text.Length > 0 ? text.ToString() : "unknown";
        }
    }
}
