namespace Game.Editor
{
    /// <summary>
    /// The story rows of Northern Crown's levels 11 to 15 (draft C3-P3; texts in STORY_C3_11_15.md). Every last boss of these
    /// levels is one the crew has met, so none has a row. The first sight of the Glazeback carries its scan. Every level warns of its first flyers two waves ahead (C3-H4), as levels 6 to 10 do.
    /// </summary>
    public static partial class LevelSpecs
    {
        /// <summary>The first sighting of the Glazeback, on Black Ice Narrows; it carries the creature's scan.</summary>
        public const string NorthGlazeDialogue = "Dlg_C3_15_Glaze";

        private static StorySpec[] NorthStory11To15(string key)
        {
            switch (key)
            {
                case "C3_11":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C3_11_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = GaleFirstFlyers - 2, Dialogue = "Dlg_C3_11_Air" },
                        new StorySpec { Kind = "WaveStart", Wave = GaleFlockWave, Dialogue = "Dlg_C3_11_Flock" },
                        new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_C3_11_Won" },
                    };
                case "C3_12":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C3_12_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = FlockfallFirstRoost - 2, Dialogue = "Dlg_C3_12_Air" },
                        new StorySpec { Kind = "WaveStart", Wave = FlockfallSecondRoost, Dialogue = "Dlg_C3_12_Roost" },
                    };
                case "C3_13":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C3_13_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = KilnFirstRaid - 2, Dialogue = "Dlg_C3_13_Air" },
                        new StorySpec { Kind = "WaveStart", Wave = KilnSplitWave, Dialogue = "Dlg_C3_13_Split" },
                    };
                case "C3_14":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C3_14_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = BrokenRingFirstRaid - 2, Dialogue = "Dlg_C3_14_Air" },
                        new StorySpec { Kind = "WaveStart", Wave = BrokenRingThreeSides, Dialogue = "Dlg_C3_14_Sides" },
                    };
                case "C3_15":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C3_15_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = BlackIceFirstRaid - 2, Dialogue = "Dlg_C3_15_Air" },
                        new StorySpec { Kind = "WaveStart", Wave = BlackIceBreaks - 2, Dialogue = "Dlg_C3_15_Ice" },
                        new StorySpec { Kind = "FirstSighting", Enemy = ProjectGenerator.GlazebackId, Dialogue = NorthGlazeDialogue },
                        new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_C3_15_Won" },
                    };
                default:
                    return NorthStory16To20(key);
            }
        }
    }
}
