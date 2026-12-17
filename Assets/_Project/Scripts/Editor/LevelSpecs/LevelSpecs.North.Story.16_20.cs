namespace Game.Editor
{
    /// <summary>
    /// The story rows of Northern Crown's levels 16 to 20 (draft C3-P4; texts in STORY_C3_16_20.md). Each level warns of its
    /// first flyers two waves ahead (C3-H4's rule). The finale's rows follow PLAN_C3 section 3 and Docs/STORY.md's closing lines.
    /// </summary>
    public static partial class LevelSpecs
    {
        /// <summary>The first sight of the Frost Warden: under the ice on wave 1 of his lake. Carries his scan.</summary>
        public const string NorthWardenDialogue = "Dlg_C3_20_Start";

        private static StorySpec[] NorthStory16To20(string key)
        {
            switch (key)
            {
                case "C3_16":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C3_16_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = LocksFirstRaid - 2, Dialogue = "Dlg_C3_16_Air" },
                        new StorySpec { Kind = "FirstSighting", Enemy = ProjectGenerator.GlazebackId, Dialogue = "Dlg_C3_16_Glaze" },
                        new StorySpec { Kind = "WaveStart", Wave = LocksMiddleDrains - 1, Dialogue = "Dlg_C3_16_Drain" },
                    };
                case "C3_17":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C3_17_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = LongNightFirstRaid - 2, Dialogue = "Dlg_C3_17_Air" },
                        new StorySpec { Kind = "WaveStart", Wave = LongNightDarkFrom, Dialogue = "Dlg_C3_17_Dark" },
                    };
                case "C3_18":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C3_18_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = CrownStairFirstRaid - 2, Dialogue = "Dlg_C3_18_Air" },
                        new StorySpec { Kind = "WaveStart", Wave = CrownStairSecondLanding, Dialogue = "Dlg_C3_18_Lake" },
                    };
                case "C3_19":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C3_19_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = ThreeGatesFirstRaid - 2, Dialogue = "Dlg_C3_19_Air" },
                        new StorySpec { Kind = "WaveStart", Wave = ThreeGatesLakeWave, Dialogue = "Dlg_C3_19_Still" },
                    };
                default:
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = NorthWardenDialogue },
                        new StorySpec { Kind = "WaveStart", Wave = WardenFirstRaid - 2, Dialogue = "Dlg_C3_20_Air" },
                        new StorySpec { Kind = "WaveStart", Wave = WardenRaidWave - 2, Dialogue = "Dlg_C3_20_Stir" },
                        new StorySpec { Kind = "WaveStart", Wave = WardenRaidWave, Dialogue = "Dlg_C3_20_Rise" },
                        new StorySpec { Kind = "WaveStart", Wave = WardenLakeWaves, Dialogue = "Dlg_C3_20_Return" },
                        new StorySpec { Kind = "BossDefeated", Enemy = "FrostWarden", Dialogue = "Dlg_C3_20_Down" },
                        new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_C3_20_Won" },
                    };
            }
        }
    }
}
