namespace Game.Editor
{
    /// <summary>
    /// The story rows of Northern Crown's levels 1 to 5 (batch C3-L1; levels 6 to 10 are in LevelSpecs.North.Story.06_10.cs; texts of round C3ART, rulings 271 and 280), the twin of
    /// <see cref="AshenStory"/>. The first sight of the Shardback and of the Shiverling plays on the level's own row, and
    /// the creature's scan hangs on that same dialogue (<c>ProjectGenerator.ScanHints</c>), so only one thing speaks at a time.
    /// </summary>
    public static partial class LevelSpecs
    {
        /// <summary>The first sighting of the Shardback, on Hoarfrost Gullies; it carries the creature's scan.</summary>
        public const string NorthShardbackDialogue = "Dlg_C3_02_IceArmour";

        /// <summary>The first sighting of the Shiverling, on Howling Flats; it carries the creature's scan.</summary>
        public const string NorthShiverlingDialogue = "Dlg_C3_04_Swarm";

        /// <summary>The level keys that have story rows here, in play order.</summary>
        public static readonly string[] NorthStoryKeys = { "C3_01", "C3_02", "C3_03", "C3_04", "C3_05", "C3_06", "C3_07", "C3_08", "C3_09", "C3_10" };

        /// <summary>The story rows of a Northern Crown level (a fresh array each call), or none for a level without rows here.</summary>
        public static StorySpec[] NorthStory(string key)
        {
            switch (key)
            {
                case "C3_01":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C3_01_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = RimefallFirstRaid - 2, Dialogue = "Dlg_C3_01_Air" },
                        new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_C3_01_Won" },
                    };
                case "C3_02":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C3_02_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = GulliesFirstRaid - 2, Dialogue = "Dlg_C3_02_Air" },
                        new StorySpec { Kind = "FirstSighting", Enemy = ProjectGenerator.ShardbackId, Dialogue = NorthShardbackDialogue },
                        new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_C3_02_Won" },
                    };
                case "C3_03":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C3_03_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = GlasswaterFirstRaid - 2, Dialogue = "Dlg_C3_03_Air" },
                    };
                case "C3_04":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C3_04_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = FlatsFirstRaid - 2, Dialogue = "Dlg_C3_04_Air" },
                        new StorySpec { Kind = "WaveStart", Wave = FlatsFreeze - 1, Dialogue = "Dlg_C3_04_Freeze" },
                        new StorySpec { Kind = "FirstSighting", Enemy = ProjectGenerator.ShiverlingId, Dialogue = NorthShiverlingDialogue },
                        new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_C3_04_Won" },
                    };
                case "C3_05":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C3_05_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = SplitfangFirstRaid - 2, Dialogue = "Dlg_C3_05_Air" },
                        new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_C3_05_Won" },
                    };
                default:
                    return NorthStory06To10(key);
            }
        }
    }
}
