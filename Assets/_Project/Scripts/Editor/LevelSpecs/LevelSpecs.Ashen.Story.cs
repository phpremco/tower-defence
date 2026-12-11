namespace Game.Editor
{
    /// <summary>
    /// The story rows of Ashen Reach levels 1 to 10 (round C2-F1, plan row C2-F7a, and batch C2-L2), levels 1 to 5 written before the levels so their
    /// dialogues exist when the levels are imported: the spec of each level takes its rows from
    /// <see cref="AshenStory"/>, and <c>ApplyCampaignLevels</c> binds them as it binds Crystal Plains'. Every row starts
    /// on a moment each level has on every difficulty (its start, its win), so none depends on a wave number or a creature
    /// the specs have not fixed yet.
    /// </summary>
    public static partial class LevelSpecs
    {
        /// <summary>The opening of the Cryo Turret's debut level, with Voss's "Fight fire with cold" (C2-F3).</summary>
        public const string AshenCryoDebutDialogue = "Dlg_C2_07_Start";

        /// <summary>
        /// The level keys that have story rows here, in play order. C2-F3 adds level 7's opening ahead of its level: the Cryo
        /// Turret debuts there with Voss's line (<see cref="AshenCryo"/>); levels 6 to 10 came with batch C2-L2. C2-F4 adds level
        /// 13's the same way: the Decoy Beacon debuts there with Voss's line and the line of the first one set down. C2-F5c
        /// adds level 15's opening: Spencer's Dash debuts there. Batch C2-L3 adds levels 11, 12 and 14 and the rest of 13 and 15; batch C2-L4 levels 16 to 19, batch C2-L5
        /// (with plan row C2-F7b folded in) the finale, level 20.
        /// </summary>
        public static readonly string[] AshenStoryKeys = { "C2_01", "C2_02", "C2_03", "C2_04", "C2_05", "C2_06", "C2_07", "C2_08", "C2_09", "C2_10", "C2_11", "C2_12", "C2_13", "C2_14", "C2_15", "C2_16", "C2_17", "C2_18", "C2_19", "C2_20" };

        /// <summary>The story rows of an Ashen Reach level (a fresh array each call), or none for a level without rows here.</summary>
        public static StorySpec[] AshenStory(string key)
        {
            switch (key)
            {
                case "C2_01":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C2_01_Start" },
                        new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_C2_01_Won" },
                    };
                case "C2_02":
                    return new[] { new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C2_02_Start" } };
                case "C2_03":
                    return new[] { new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C2_03_Start" } };
                case "C2_04":
                    // The level's reward is Crysium Rounds (its spec: RewardHeroPerk = "Perk_CrysiumRounds"); the win line leads up to it.
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C2_04_Start" },
                        new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_C2_04_Won" },
                    };
                case "C2_05":
                    // Crysium Rounds debuts here with its line (unlock rule S3: reward of level N-1, debut at the start of level N).
                    return new[] { new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C2_05_Start" } };
                case "C2_06":
                    // The Slagstrider's teaser (it wades out of the river late in the level) and the lead-in to the
                    // level's reward, the Cryo Turret.
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C2_06_Start" },
                        new StorySpec { Kind = "FirstSighting", Enemy = "Slagstrider", Dialogue = "Dlg_C2_06_Strider" },
                        new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_C2_06_Won" },
                    };
                case "C2_07":
                    // The Cryo Turret debuts here with its line (level 6's reward, AshenCryo).
                    return new[] { new StorySpec { Kind = "LevelStart", Dialogue = AshenCryoDebutDialogue } };
                case "C2_08":
                    // The Siftjaw's teaser: the first diggers go under late in the level.
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C2_08_Start" },
                        new StorySpec { Kind = "FirstSighting", Enemy = "Siftjaw", Dialogue = "Dlg_C2_08_Digger" },
                    };
                case "C2_09":
                    // The first sinkhole opens on a fixed wave on every difficulty; the win line leads up to the level's
                    // reward, the Charged Slash (its spec: RewardHeroPerk = "Perk_ChargedSlash").
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C2_09_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = SinkFirstSinkhole, Dialogue = "Dlg_C2_09_Sinkhole" },
                        new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_C2_09_Won" },
                    };
                case "C2_10":
                    // ORA's first glitch (Docs/STORY.md, hint A) and the Charged Slash's debut, in one opening.
                    return new[] { new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C2_10_Start" } };
                case "C2_11":
                    // The company's first notice (the set-up of level 12's quota) and the quarry's first pack.
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C2_11_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = QuotaFirstCut, Dialogue = "Dlg_C2_11_Cut" },
                    };
                case AshenDecoyRewardLevel:
                    // The company's message (script: the quota up by 40 %) mid-level, the well that breaks, and the lead-in
                    // to the level's reward, the Decoy Beacon.
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C2_12_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = FurnaceQuotaWave, Dialogue = "Dlg_C2_12_Quota" },
                        new StorySpec { Kind = "WaveStart", Wave = FurnaceWellBreaks, Dialogue = "Dlg_C2_12_Well" },
                        new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_C2_12_Won" },
                    };
                case AshenDecoyDebutLevel:
                    // The Decoy Beacon debuts here with Voss's line (level 12's reward) and a line for the first one set
                    // down; the first sinkhole's line.
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = AshenDecoyDebutDialogue }, AshenDecoyFirstUse,
                        new StorySpec { Kind = "WaveStart", Wave = DuneSeaFirstSinkhole, Dialogue = "Dlg_C2_13_Sinkhole" },
                    };
                case AshenDashRewardLevel:
                    // Fire and sand together; the win line leads up to the level's reward, the Dash.
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C2_14_Start" },
                        new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_C2_14_Won" },
                    };
                case AshenDashDebutLevel:
                    // Spencer's Dash debuts here with Voss's line (level 14's reward); the glass breaks over the south
                    // road (on the route's change, so the line is spoken on the wave it opens).
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = AshenDashDebutDialogue },
                        new StorySpec { Kind = "RouteChanged", Road = 1, Dialogue = "Dlg_C2_15_Glass" },
                    };
                case "C2_16":
                    // The base in the middle; the waves come faster from here on (script, levels 16 to 19).
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C2_16_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = RingFasterWave, Dialogue = "Dlg_C2_16_Faster" },
                    };
                case "C2_17":
                    // The flood: spoken on the wave it comes (a wave line, so it plays on every difficulty).
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C2_17_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = DeltaFlood, Dialogue = "Dlg_C2_17_Flood" },
                    };
                case "C2_18":
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C2_18_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = HollowFirstSinkhole, Dialogue = "Dlg_C2_18_Floor" },
                    };
                case "C2_19":
                    // The last level before the Cinder Matriarch: its win line leads into her caldera (C2_20).
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C2_19_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = MesaGlassFirstSinkhole, Dialogue = "Dlg_C2_19_Glass" },
                        new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_C2_19_Won" },
                    };
                case "C2_20":
                    // The finale: the alarm of her raid (a wave line, so it plays on every difficulty, before her entrance
                    // and its intro), her return on the last wave, her death and the end of the continent with the hook north.
                    return new[]
                    {
                        new StorySpec { Kind = "LevelStart", Dialogue = "Dlg_C2_20_Start" },
                        new StorySpec { Kind = "WaveStart", Wave = AshenFinaleRaidWave, Dialogue = "Dlg_C2_20_Rise" },
                        new StorySpec { Kind = "WaveStart", Wave = AshenFinaleWaves, Dialogue = "Dlg_C2_20_Return" },
                        new StorySpec { Kind = "BossDefeated", Enemy = "CinderMatriarch", Dialogue = "Dlg_C2_20_Down" },
                        new StorySpec { Kind = "LevelWon", Dialogue = "Dlg_C2_20_Won" },
                    };
                default:
                    return new StorySpec[0];
            }
        }
    }
}
