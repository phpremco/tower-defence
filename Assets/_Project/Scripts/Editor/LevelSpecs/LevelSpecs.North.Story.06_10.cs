namespace Game.Editor
{
    /// <summary>
    /// The story rows of Northern Crown's levels 6 to 10 (batch C3-L2; texts of round C3ART, ruling 274). The first sight of
    /// the Hoarweaver carries its scan, as the Shardback's does. ORA speaks of the whiteout a wave before it: the preview
    /// is blank from then on.
    /// </summary>
    public static partial class LevelSpecs
    {
        /// <summary>The first sighting of the Hoarweaver, on Cairnfield; it carries the creature's scan.</summary>
        public const string NorthWeaverDialogue = "Dlg_C3_06_Mend";

        private static StorySpec[] NorthStory06To10(string key)
        {
            switch (key)
            {
                case "C3_06":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C3_06_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = CairnfieldFirstRaid - 2, Dialogue = "Dlg_C3_06_Air" },
                        new StorySpec { Kind = "FirstSighting", Enemy = ProjectGenerator.HoarweaverId, Dialogue = NorthWeaverDialogue },
                        new StorySpec { Kind = "BossSpawn", Enemy = ProjectGenerator.FloebreakerId, Dialogue = "Dlg_C3_06_Boss" },
                    };
                case "C3_07":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C3_07_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = CrevasseFirstRaid - 2, Dialogue = "Dlg_C3_07_Air" },
                        new StorySpec { Kind = "WaveStart", Wave = CrevasseWeaverWave, Dialogue = "Dlg_C3_07_Mend" },
                        new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_C3_07_Won" },
                    };
                case "C3_08":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C3_08_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = HollowFirstRaid - 2, Dialogue = "Dlg_C3_08_Air" },
                        new StorySpec { Kind = "BossSpawn", Enemy = ProjectGenerator.HoarMatronId, Dialogue = "Dlg_C3_08_Boss" },
                        new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_C3_08_Won" },
                    };
                case "C3_09":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C3_09_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = VeinwayFirstRaid - 2, Dialogue = "Dlg_C3_09_Air" },
                        new StorySpec { Kind = "WaveStart", Wave = VeinwayDialogueWave, Dialogue = "Dlg_C3_09_Veins" },
                    };
                case "C3_10":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C3_10_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = RelayFirstRaid - 2, Dialogue = "Dlg_C3_10_Air" },
                        new StorySpec { Kind = "WaveStart", Wave = RelayMessageWave, Dialogue = "Dlg_C3_10_Message" },
                        new StorySpec { Kind = "WaveStart", Wave = RelayWhiteoutFrom - 1, Dialogue = "Dlg_C3_10_Whiteout" },
                        new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_C3_10_Won" },
                    };
                default:
                    return NorthStory11To15(key);
            }
        }
    }
}
