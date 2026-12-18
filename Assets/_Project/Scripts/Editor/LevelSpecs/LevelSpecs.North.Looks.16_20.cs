using Game.Balance;

namespace Game.Editor
{
    /// <summary>
    /// How Northern Crown's levels 16 to 20 look (draft C3-P4, art of round C3ART2; see <see cref="NorthLook"/>, which falls
    /// through to these). Ground layers, roads, landmarks and lights are C3ART2's table (IMPORT.md, "Look per level"); the mist
    /// colours are its renders'. The props are still the continent's first kit until the second prop list exists.
    /// rF9: the light of 17 to 20 raised after the first stills (mean grey 49/49/44/34 against the 50-75 band).
    /// </summary>
    public static partial class LevelSpecs
    {
        private static LookSpec NorthLook16To20(string key, Cell landmark)
        {
            switch (key)
            {
                case "C3_16":
                    // Meltwater Locks: soft green-white light over thawing basins, thick low turquoise mist, the locks lit from inside.
                    return new LookSpec
                    {
                        Light = "#F2FFF2", SunPitch = 48f, LightIntensity = 1.1f, Mist = "#7FA9A6", MistStrength = 1.1f,
                        MossCoverage = ThirdAlt, GroundLayer = "LockIce", AltLayer = "MeltGravel", RoadLayer = "RoadSilt",
                        Props = new[] { "IceShard", "Reed", "Boulder", "Frond", "IceShard", "Rock" },
                        Landmark = Glowing(NorthMark("Lock terraces", "LockTerraces", landmark), "#4FD8C8", 0.25f, 3f, 0f),
                        SetPieces = MeltwaterDressing,
                    };
                case "C3_17":
                    // Long Night: dark blue snow under a high cold moon; the road is the brightest thing on screen, the watcher's
                    // eyes pale yellow. No cyan rim or glow on the drifts (IMPORT.md: it read as a sea with foam).
                    return new LookSpec
                    {
                        Light = "#99DBFF", SunPitch = 54f, LightIntensity = 1.12f, Mist = "#2E3560", MistStrength = 0.8f,
                        MossCoverage = FifthAlt, GroundLayer = "NightSnow", AltLayer = "SlateBed", RoadLayer = "RoadLamp",
                        Props = new[] { "Snowdrift", "Spire", "Rock", "Snowdrift", "DeadTree", "Spire" },
                        Landmark = Glowing(NorthMark("Night watcher", "NightWatcher", landmark), "#FFE68C", 0.35f, 2.5f, 0f),
                        SetPieces = LongNightDressing,
                    };
                case "C3_18":
                    // Crown Stair: the terraces at violet dusk, the sun low in the west, and the hollows breaking open in cracks
                    // of icy cyan light. Round ART: it read as Broken Ring (C3_14, the same low gold sun, slate patches and columns),
                    // so the light, the shadows' direction, the grading and the decor glow turn violet and cold (never warm: an ice
                    // level holds nothing that reads as lava), and a court of horns, cracks and lit bulbs stands round the stair.
                    return new LookSpec
                    {
                        Light = "#DED6FF", SunPitch = 32f, SunYaw = 140f, LightIntensity = 1.7f, Mist = "#6A5A8E", MistStrength = 0.8f,
                        ShadowTint = "#CABCF6", HighlightTint = "#D6E6FF", Saturation = 14f, DecorGlow = "#6FD8FF", Accent = "#7FC8FF", Rim = "#B4A6FF",
                        MossCoverage = 0.52f, GroundLayer = "StairStone", AltLayer = "SlateBed", RoadLayer = "RoadStair",
                        Props = new[] { "Column", "Scree", "Rock", "Column", "Snowdrift", "Boulder" },
                        Landmark = NorthMark("Crown stair", "CrownStair", landmark),
                        SetPieces = CrownStairDressing,
                    };
                case "C3_19":
                    // Three Gates: iron-dark silt and rust mist, warm pink light; war stakes and wreck round the old gates.
                    return new LookSpec
                    {
                        Light = "#FFE6DB", SunPitch = 42f, LightIntensity = 1.6f, Mist = "#6B4C49", MistStrength = 0.75f,
                        MossCoverage = QuarterAlt, GroundLayer = "IronSilt", AltLayer = "SlateBed", RoadLayer = "RoadRime",
                        Props = new[] { "Spike", "Rock", "Column", "Scree", "Spike", "Boulder" },
                        Landmark = NorthMark("Three gates", "ThreeGates", landmark),
                        SetPieces = ThreeGatesDressing,
                    };
                default:
                    // Warden's Lake: green-grey mist low over the lake ice, jade light in the split seal on the shore.
                    return new LookSpec
                    {
                        Light = "#D6F7FF", SunPitch = 46f, LightIntensity = 1.85f, Mist = "#5F7D7C", MistStrength = 1f,
                        MossCoverage = ThirdAlt, GroundLayer = "LakeShingle", AltLayer = "WardenIce", RoadLayer = "RoadWarden",
                        Props = new[] { "IceShard", "Spire", "Boulder", "IceShard", "Crystal", "Rock" },
                        Landmark = Glowing(NorthMark("Seal lid", "SealLid", landmark), "#52F0CF", 0.4f, 3.5f, 0f),
                        SetPieces = WardenLakeDressing,
                    };
            }
        }

        // Round ART: melt light. Bowls of meltwater and dripping reeds by the thawing channels, steam from vents in the cleared ground.
        private static SetPieceSpec[] MeltwaterDressing => new[]
        {
            new SetPieceSpec("Decor_MeltBowl", 32f, 7.5f, 20f, 1.2f), new SetPieceSpec("Decor_MeltBowl", 20.5f, 7f, -30f, 0.9f),
            new SetPieceSpec("Flora_DripReed", 10.5f, 16.2f, 0f, 1f), new SetPieceSpec("Flora_DripReed", 17f, 16.4f, 50f, 1.1f),
            new SetPieceSpec("Flora_DripReed", 32.6f, 13.3f, -20f, 1.1f),
            new SetPieceSpec("Decor_SteamVent", 14f, 4.5f, 0f, 1f), new SetPieceSpec("Decor_SteamVent", 27.5f, 15.3f, 40f, 1f),
        };

        // Round ART: the long night's watchers. Eye stones stare from the cleared ground, glowing bulbs between them.
        private static SetPieceSpec[] LongNightDressing => new[]
        {
            new SetPieceSpec("Decor_EyeStone", 27.4f, 13.5f, 0f, 1.1f), new SetPieceSpec("Decor_EyeStone", 31.7f, 20.4f, 0f, 1f),
            new SetPieceSpec("Decor_EyeStone", 36.2f, 11.6f, 15f, 0.9f), new SetPieceSpec("Flora_ShardBulb", 32f, 18f, 30f, 1.1f),
        };

        // Round ART: the old war round the three gates. Stakes and the wrecks of the first landings in the cleared ground.
        private static SetPieceSpec[] ThreeGatesDressing => new[]
        {
            new SetPieceSpec("Decor_WarStake", 7f, 18f, 0f, 1f), new SetPieceSpec("Decor_WarStake", 7f, 10.5f, 180f, 1f),
            new SetPieceSpec("Decor_WarStake", 17.5f, 15.3f, 20f, 1f), new SetPieceSpec("Decor_CrateStack", 30f, 10.7f, -15f, 1f),
            new SetPieceSpec("Decor_SledWreck", 35.5f, 15.5f, 160f, 1f), new SetPieceSpec("Decor_PipeWreck", 20.5f, 4.6f, 10f, 1f),
        };

        // Round ART: the stair's court. Horns line the road above the stair, cracks of cold light open in the cleared ground of the
        // south hollow, glowing bulbs and broken slabs between the terraces. Every piece stands on ground no tower takes
        // (cleared cells, the terraces' slopes), off the roads and the cells in front of a build cell (RoundArtSetPieceTests).
        private static SetPieceSpec[] CrownStairDressing => new[]
        {
            new SetPieceSpec("Decor_CrownHorn", 11.4f, 19.3f, 0f, 1.2f), new SetPieceSpec("Decor_CrownHorn", 15.5f, 19.8f, 15f, 1.15f),
            new SetPieceSpec("Decor_CrownHorn", 19.1f, 19.8f, -10f, 1.2f),
            new SetPieceSpec("Decor_RimeCrack", 14f, 10f, 10f, 1.5f), new SetPieceSpec("Decor_RimeCrack", 17f, 9.8f, 0f, 1.5f),
            new SetPieceSpec("Decor_RimeCrack", 28.4f, 9.6f, 35f, 1.2f), new SetPieceSpec("Decor_RimeCrack", 7.8f, 14.5f, 10f, 1.3f),
            new SetPieceSpec("Flora_ShardBulb", 17f, 15.2f, 0f, 1.1f), new SetPieceSpec("Flora_ShardBulb", 25.5f, 16.6f, 60f, 1f),
            new SetPieceSpec("Flora_ShardBulb", 7.2f, 14.6f, -40f, 1f),
            new SetPieceSpec("Decor_SlateHeap", 31.5f, 14.6f, 20f, 1f), new SetPieceSpec("Decor_SlateHeap", 29.5f, 11.5f, -30f, 0.9f),
            new SetPieceSpec("Decor_SlateHeap", 25f, 20.8f, 70f, 0.9f),
            new SetPieceSpec("Decor_FrostPillar", 23.6f, 17.6f, 0f, 1f),
        };

        // The hole's slush has frozen over to black new ice by this wave (rC3ART2 IMPORT section 3: slush 31-45, new ice 46-59).
        private const int WardenHoleSkinWave = 46;

        // Round ART: the Warden's lake. His shadow lies under the ice where he breaks out (the west end, by his exit at (6,23)),
        // the hole he leaves on his raid, slush in it, then black new ice until he comes again on the last wave; an ice seal
        // closes the lake road until the raid; heaved shore plates on the north shore; dark fangs on the island; wrecks of
        // the first landings on the cleared ground.
        private static SetPieceSpec[] WardenLakeDressing => new[]
        {
            new SetPieceSpec("Lake_Shadow", 8.8f, 23.8f, 90f, 0.58f) { Lift = 0.09f, UntilWave = WardenRaidWave },
            new SetPieceSpec("Lake_Hole", 8.8f, 23.8f, 90f, 0.58f) { Lift = 0.04f, FromWave = WardenRaidWave },
            new SetPieceSpec("Lake_HoleSlush", 8.8f, 23.8f, 90f, 0.58f) { Lift = 0.08f, FromWave = WardenRaidWave + 1, UntilWave = WardenHoleSkinWave },
            new SetPieceSpec("Lake_HoleSkin", 8.8f, 23.8f, 90f, 0.58f) { Lift = 0.08f, FromWave = WardenHoleSkinWave, UntilWave = WardenLakeWaves },
            new SetPieceSpec("Lake_RoadSeal", 2.5f, 23.5f, 90f, 0.55f) { UntilWave = WardenRaidWave, SealsRoad = true },
            new SetPieceSpec("Lake_Shore_A", 8.2f, 25.75f, 0f, 0.9f), new SetPieceSpec("Lake_Shore_B", 10.4f, 25.75f, 0f, 0.9f),
            new SetPieceSpec("Lake_Shore_A", 12.6f, 25.75f, 0f, 0.9f), new SetPieceSpec("Lake_Shore_B", 14.8f, 25.75f, 0f, 0.9f),
            new SetPieceSpec("Lake_Shore_A", 17f, 25.75f, 0f, 0.9f), new SetPieceSpec("Lake_Shore_B", 19.2f, 25.75f, 0f, 0.9f),
            new SetPieceSpec("Lake_Shore_A", 20.6f, 25.75f, 0f, 0.8f),
            new SetPieceSpec("Decor_LakeFang", 14.6f, 23.2f, 0f, 1.6f), new SetPieceSpec("Decor_LakeFang", 17.2f, 22f, 40f, 1.3f),
            new SetPieceSpec("Decor_LakeFang", 19.6f, 23.3f, -30f, 1.7f), new SetPieceSpec("Decor_LakeFang", 13.9f, 21.6f, 70f, 1.1f),
            new SetPieceSpec("Decor_LakeFang", 20.6f, 21.7f, 120f, 1.2f), new SetPieceSpec("Decor_IceBoulder", 16f, 23.6f, 10f, 1f),
            new SetPieceSpec("Decor_SledWreck", 30.5f, 17.5f, 30f, 1f), new SetPieceSpec("Decor_PipeWreck", 12f, 15f, -20f, 1.05f),
            new SetPieceSpec("Decor_IceTeeth", 27f, 10f, 0f, 1f), new SetPieceSpec("Decor_IceBoulder", 8.5f, 10f, 30f, 0.8f),
        };
    }
}
