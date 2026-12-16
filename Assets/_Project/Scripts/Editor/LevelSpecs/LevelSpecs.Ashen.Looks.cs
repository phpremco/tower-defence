using Game.Balance;

namespace Game.Editor
{
    /// <summary>
    /// The looks of Ashen Reach levels 1 to 20 (round C2-F8a, look kit 1, and batches C2-L2 to C2-L5), levels 1 to 5 written before the levels so their themes exist
    /// when the levels are imported: a level's spec names <see cref="AshenTint"/> and <see cref="AshenLook"/> of its key,
    /// with the landmark's cell once its map is drawn. The continent reads as pale ash and dunes first, black glass and
    /// cinder after, lava in one level of the five (PLAN_C2 risk "C2 looks like C1_17/18"); every look keeps its road the
    /// clearest band on the map and stays lighter than Kestrel Drop's first still (playtest 2026-11-29: level 19 too dark).
    /// A look writes only what sets its level apart from its tint (the tint carries the light, the props and the air).
    /// Level 1 wears the continent's mist (ProjectGenerator.AshenMistPath) and no variant of it, so the others' variants
    /// are copied from a mist no look changes; their strengths are relative to it.
    /// </summary>
    public static partial class LevelSpecs
    {
        /// <summary>The level keys that have a look here, in play order.</summary>
        public static readonly string[] AshenLookKeys = { "C2_01", "C2_02", "C2_03", "C2_04", "C2_05", "C2_06", "C2_07", "C2_08", "C2_09", "C2_10", "C2_11", "C2_12", "C2_13", "C2_14", "C2_15", "C2_16", "C2_17", "C2_18", "C2_19", "C2_20" };

        /// <summary>The tint (a row of the generator's tint table) an Ashen Reach level wears, or empty for a key without a look.</summary>
        public static string AshenTint(string key)
        {
            switch (key)
            {
                case "C2_01":
                case "C2_02":
                case "C2_06":
                case "C2_10":
                case "C2_11":
                case "C2_16":
                    return "Ash";
                case "C2_03":
                case "C2_08":
                case "C2_09":
                case "C2_13":
                case "C2_18":
                    return "Dune";
                case "C2_04":
                case "C2_07":
                case "C2_12":
                case "C2_17":
                case "C2_20":
                    return "Cinder";
                case "C2_05":
                case "C2_14":
                case "C2_15":
                case "C2_19":
                    return "Obsidian";
                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// The look of an Ashen Reach level (a fresh object each call), its landmark standing on <paramref name="landmark"/>;
        /// null for a key without a look. The cell is the map's: the level's spec passes it once the layout is drawn.
        /// </summary>
        public static LookSpec AshenLook(string key, Cell landmark)
        {
            switch (key)
            {
                case "C2_01":
                    // Ashfall Landing: a plain of pale grey fallen ash under a smoke sky; the road is the dark band of
                    // slate laid across it (the reverse of every Crystal Plains level), the chimneys the only tall thing.
                    return new LookSpec
                    {
                        GroundTint = "#E8EAF0", GroundTintLift = 1.15f,
                        AmbientDriftX = 0.35f, AmbientDriftZ = 0.1f,
                        MossCoverage = 0.25f, GroundLayer = "AshPlain", AltLayer = "GroundAlt", RoadLayer = "RoadSlate",
                        SkyMap = "CrystalPlains",
                        Landmark = new LandmarkSpec
                        {
                            Name = "Ash chimneys on the plain", Mesh = "Ash_Landmark_AshChimneys", Cell = landmark, Scale = 1f,
                            ClearCells = 2.5f, Glow = "#FF8A3A", GlowStrength = 0.6f, GlowRadius = 2.6f, EmissionGain = 1.2f,
                        },
                    };
                case "C2_02":
                    // Pumice Flats: the same pale plain, crusted in charcoal patches round a pumice arch, a warmer hue.
                    return new LookSpec
                    {
                        GroundTint = "#F2E4D8",
                        Props = new[] { "Rock", "Scree", "Boulder", "Column", "Frond", "Scree" },
                        AmbientRate = 14f, AmbientDriftX = 0.3f,
                        MossCoverage = 0.5f, GroundLayer = "AshPlain", AltLayer = "Ground", RoadLayer = "RoadSlate",
                        Mist = "#A08C7C", MistStrength = 0.9f, SkyMap = "CrystalPlains",
                        Landmark = new LandmarkSpec
                        {
                            Name = "Pumice arch", Mesh = "Ash_Landmark_PumiceArch", Cell = landmark, Scale = 1f, ClearCells = 2.5f,
                            Glow = "#FF8A3A", GlowStrength = 0.4f, GlowRadius = 2.4f,
                        },
                    };
                case "C2_03":
                    // Glassdune Pass: bone-pale dunes drifted with grey ash under a cooler, dustier light; black glass blades.
                    return new LookSpec
                    {
                        AmbientDriftX = 0.6f, AmbientDriftZ = -0.1f,
                        MossCoverage = 0.3f, GroundLayer = "Dune", AltLayer = "AshPlain", RoadLayer = "RoadSlate",
                        Mist = "#B4AA98", MistStrength = 0.8f, SkyMap = "CrystalPlains",
                        Landmark = new LandmarkSpec
                        {
                            Name = "Glass wave on the dune", Mesh = "Ash_Landmark_GlassWave", Cell = landmark, Scale = 1f, ClearCells = 2.8f,
                            Glow = "#FFDC9A", GlowStrength = 0.35f, GlowRadius = 2.6f,
                        },
                    };
                case "C2_04":
                    // Cinderwall: loose plum cinder under grey ash drifts, the pale slab road back on top, vents steaming. The
                    // ground tint pulls the cinder from red to violet-grey: Crystal Plains' lava shelf is the red one.
                    return new LookSpec
                    {
                        GroundTint = "#C4BED8", GroundTintLift = 1.2f,
                        AmbientDriftX = 0.15f,
                        MossCoverage = 0.4f, GroundLayer = "Cinder", AltLayer = "AshPlain",
                        Mist = "#6E6070", MistStrength = 1.1f, SkyMap = "CrystalPlains",
                        Landmark = new LandmarkSpec
                        {
                            Name = "Larva hive in the cinder", Mesh = "Ash_Landmark_LarvaHive", Cell = landmark, Scale = 1f, ClearCells = 2.8f,
                            Glow = "#FF7A2A", GlowStrength = 0.8f, GlowRadius = 3f, EmissionGain = 1.2f,
                        },
                    };
                case "C2_05":
                    // Smoke Causeway: black glass islands in a lava field under grey smoke; the lava is the light, the
                    // glass mirrors a cold sky, the pale road and the ash drifts carry the value.
                    return new LookSpec
                    {
                        AmbientDriftX = 0.2f,
                        MossCoverage = 0.45f, GroundLayer = "Obsidian", AltLayer = "GroundAlt",
                        Mist = "#6E6670", MistStrength = 1.35f, SkyMap = "CrystalPlains",
                        Landmark = new LandmarkSpec
                        {
                            Name = "Split obsidian spire", Mesh = "Ash_Landmark_ObsidianSpire", Cell = landmark, Scale = 1f, ClearCells = 2.5f,
                            Glow = "#FFB050", GlowStrength = 0.7f, GlowRadius = 2.6f, EmissionGain = 1.3f,
                        },
                    };
                case "C2_06":
                    // Kiln Run: a warm ochre ash plain cut in two by one bright river; the dark slate road and the two
                    // spans are the only things that cross it. Pale ground, one line of fire: the reverse of Smoke
                    // Causeway's black islands, and nothing like Crystal Plains' dark lava shelf.
                    return new LookSpec
                    {
                        GroundTint = "#F2DCC0", GroundTintLift = 1.1f,
                        Props = new[] { "Column", "Rock", "Scree", "Column", "Boulder", "DeadTree" },
                        AmbientDriftX = 0.25f, AmbientDriftZ = 0.1f,
                        MossCoverage = 0.35f, GroundLayer = "AshPlain", AltLayer = "Cinder", RoadLayer = "RoadSlate",
                        Mist = "#A8907C", MistStrength = 0.85f, SkyMap = "CrystalPlains",
                        Landmark = new LandmarkSpec
                        {
                            Name = "Kiln stacks on the bank", Mesh = "Ash_Landmark_KilnStacks", Cell = landmark, Scale = 1f, ClearCells = 2.8f,
                            Glow = "#FF8A3A", GlowStrength = 0.7f, GlowRadius = 2.8f, EmissionGain = 1.25f,
                        },
                    };
                case "C2_07":
                    // Hearthbreak: rust-brown cinder south of a lava lake, the pale slab road winding over it and the
                    // causeway a pale line through the fire. Warmer and browner than Cinderwall's violet cinder.
                    return new LookSpec
                    {
                        GroundTint = "#E6C4A8", GroundTintLift = 1.25f,
                        AmbientDriftX = 0.1f, AmbientDriftZ = 0.2f,
                        MossCoverage = 0.3f, GroundLayer = "Cinder", AltLayer = "Obsidian",
                        Mist = "#7A6258", MistStrength = 1.15f, SkyMap = "CrystalPlains",
                        Landmark = new LandmarkSpec
                        {
                            Name = "Broken hearth", Mesh = "Ash_Landmark_BrokenHearth", Cell = landmark, Scale = 1f, ClearCells = 2.8f,
                            Glow = "#FFA040", GlowStrength = 0.8f, GlowRadius = 3f, EmissionGain = 1.3f,
                        },
                    };
                case "C2_08":
                    // Shifting Sea: gold dunes under a low sun, long shadows off the ridges, quicksand the paler bays
                    // between; no ember anywhere. Warmer and more golden than Glassdune Pass's bone-pale dunes.
                    return new LookSpec
                    {
                        GroundTint = "#F6DEA6", GroundTintLift = 1.05f,
                        SunPitch = 27f, SunYaw = -74f, Light = "#FFF0D6",
                        Props = new[] { "Snowdrift", "Spire", "Snowdrift", "Rock", "Snowdrift", "Spike" },
                        AmbientDriftX = 0.8f, AmbientDriftZ = 0.15f, AmbientRate = 28f,
                        MossCoverage = 0.2f, GroundLayer = "Dune", AltLayer = "Dune", RoadLayer = "RoadSlate",
                        Mist = "#C8B48C", MistStrength = 0.7f, SkyMap = "CrystalPlains",
                        Landmark = new LandmarkSpec
                        {
                            Name = "Dune sails", Mesh = "Ash_Landmark_DuneSails", Cell = landmark, Scale = 1.1f, ClearCells = 2.8f,
                            Glow = "#FFE0A0", GlowStrength = 0.3f, GlowRadius = 2.6f,
                        },
                    };
                case "C2_09":
                    // Sinkhole Basin: a dry grey-green basin floor, cracked ash over sand, under a cool high light; the
                    // sinkholes are the dark things in it. Cooler and greyer than both dune levels.
                    return new LookSpec
                    {
                        GroundTint = "#D2D8C4", GroundTintLift = 1.1f,
                        SunPitch = 58f, SunYaw = -20f,
                        Props = new[] { "Rock", "Scree", "Boulder", "Snowdrift", "Scree", "DeadTree" },
                        AmbientDriftX = 0.2f, AmbientDriftZ = -0.2f, AmbientRate = 12f,
                        MossCoverage = 0.55f, GroundLayer = "AshPlain", AltLayer = "Dune", RoadLayer = "RoadSlate",
                        Mist = "#98A090", MistStrength = 0.9f, SkyMap = "CrystalPlains",
                        Landmark = new LandmarkSpec
                        {
                            Name = "Ringed sink", Mesh = "Ash_Landmark_SinkRing", Cell = landmark, Scale = 1.15f, ClearCells = 3f,
                            Glow = "#C8D8B0", GlowStrength = 0.25f, GlowRadius = 2.6f,
                        },
                    };
                case "C2_10":
                    // Ashen Crossroads: grey ash where three roads meet, dune sand drifting in from the south and cinder
                    // from the north; the pale slab roads are the lightest thing, the waystones mark the meeting.
                    return new LookSpec
                    {
                        GroundTint = "#DCD0C8", GroundTintLift = 1.2f,
                        Props = new[] { "Column", "Scree", "Snowdrift", "Rock", "Spike", "DeadTree" },
                        AmbientDriftX = 0.3f, AmbientDriftZ = 0.3f,
                        MossCoverage = 0.5f, GroundLayer = "Cinder", AltLayer = "Dune",
                        Mist = "#8C8078", MistStrength = 1f, SkyMap = "CrystalPlains",
                        Landmark = new LandmarkSpec
                        {
                            Name = "Waystones at the crossing", Mesh = "Ash_Landmark_Waystones", Cell = landmark, Scale = 1.1f, ClearCells = 2.6f,
                            Glow = "#FFB050", GlowStrength = 0.6f, GlowRadius = 2.6f, EmissionGain = 1.2f,
                        },
                    };
                case "C2_11":
                    // Quota Ridge: a cold blue-grey slate ridge under a high white light, streaked with rust where the
                    // company has cut into it; the terraces are dark rock, the quota rig the one made thing on it. The
                    // coolest ash level of the continent, nothing like Cinderwall's violet cinder.
                    return new LookSpec
                    {
                        GroundTint = "#CCD4E0", GroundTintLift = 1.15f,
                        SunPitch = 54f, SunYaw = -40f, Light = "#F4F6FF",
                        Props = new[] { "Rock", "Column", "Scree", "Boulder", "Rock", "Spike" },
                        AmbientDriftX = 0.3f, AmbientDriftZ = -0.1f, AmbientRate = 10f,
                        MossCoverage = 0.45f, GroundLayer = "AshPlain", AltLayer = "Cinder", RoadLayer = "RoadSlate",
                        Mist = "#8C96A4", MistStrength = 0.8f, SkyMap = "CrystalPlains",
                        Landmark = new LandmarkSpec
                        {
                            Name = "Quota rig on the crest", Mesh = "Ash_Landmark_QuotaRig", Cell = landmark, Scale = 1f, ClearCells = 2.6f,
                            Glow = "#FFD27A", GlowStrength = 0.55f, GlowRadius = 2.6f, EmissionGain = 1.2f,
                        },
                    };
                case "C2_12":
                    // Furnace Wells: a pale rose-grey ash field pocked with small round lava wells, each a hot eye in
                    // the ash; the slab road pale on top. Paler and pinker than Hearthbreak's rust cinder, and no lake:
                    // the fire is in spots.
                    return new LookSpec
                    {
                        GroundTint = "#F0D8D4", GroundTintLift = 1.2f,
                        Props = new[] { "Scree", "Column", "Rock", "Scree", "Boulder", "DeadTree" },
                        AmbientDriftX = 0.15f, AmbientDriftZ = 0.15f, AmbientRate = 16f,
                        MossCoverage = 0.35f, GroundLayer = "AshPlain", AltLayer = "Cinder",
                        Mist = "#9C7C74", MistStrength = 0.95f, SkyMap = "CrystalPlains",
                        Landmark = new LandmarkSpec
                        {
                            Name = "Furnace crown over a well", Mesh = "Ash_Landmark_FurnaceCrown", Cell = landmark, Scale = 1f, ClearCells = 2.8f,
                            Glow = "#FF8A3A", GlowStrength = 0.8f, GlowRadius = 3f, EmissionGain = 1.3f,
                        },
                    };
                case "C2_13":
                    // Dune Sea: red-apricot dunes under a low evening sun from the west, long shadows off every ridge,
                    // quicksand the paler flats; giant ribs of something old stick out of one dune. Redder than Shifting
                    // Sea's gold and warmer than Glassdune's bone.
                    return new LookSpec
                    {
                        GroundTint = "#F4C4A4", GroundTintLift = 1.05f,
                        SunPitch = 22f, SunYaw = 75f, Light = "#FFE2C4",
                        Props = new[] { "Snowdrift", "Rock", "Snowdrift", "Spire", "Snowdrift", "Boulder" },
                        AmbientDriftX = 0.9f, AmbientDriftZ = -0.1f, AmbientRate = 30f,
                        MossCoverage = 0.15f, GroundLayer = "Dune", AltLayer = "Dune", RoadLayer = "RoadSlate",
                        Mist = "#C49C84", MistStrength = 0.7f, SkyMap = "CrystalPlains",
                        Landmark = new LandmarkSpec
                        {
                            Name = "Ribs in the dune", Mesh = "Ash_Landmark_DuneRibs", Cell = landmark, Scale = 1.1f, ClearCells = 2.8f,
                            Glow = "#FFD8B0", GlowStrength = 0.25f, GlowRadius = 2.6f,
                        },
                    };
                case "C2_14":
                    // Twin Calderas: grey ash rims round two bright craters, black glass between them; the craters are
                    // the light. Pale ash on the ground keeps it off Crystal Plains' dark lava shelf, the two round pools
                    // keep it off Smoke Causeway's islands.
                    return new LookSpec
                    {
                        GroundTint = "#DCD4D0", GroundTintLift = 1.25f,
                        Props = new[] { "Spike", "Scree", "Column", "Boulder", "Scree", "Rock" },
                        AmbientDriftX = 0.1f, AmbientDriftZ = 0.25f, AmbientRate = 18f,
                        MossCoverage = 0.55f, GroundLayer = "AshPlain", AltLayer = "Obsidian",
                        Mist = "#7C6C68", MistStrength = 1.05f, SkyMap = "CrystalPlains",
                        Landmark = new LandmarkSpec
                        {
                            Name = "Broken crater rim", Mesh = "Ash_Landmark_CraterRim", Cell = landmark, Scale = 1f, ClearCells = 2.8f,
                            Glow = "#FF9040", GlowStrength = 0.75f, GlowRadius = 3f, EmissionGain = 1.3f,
                        },
                    };
                case "C2_15":
                    // Obsidian Steps: black glass in steps under a cold violet sky, pale ash drifted in the corners, the
                    // pale slab roads the lightest thing; no lava anywhere, the glass mirrors the sky. Cooler and lighter
                    // than Smoke Causeway, which is lit by its lava.
                    return new LookSpec
                    {
                        GroundTint = "#D8D0F0", GroundTintLift = 1.35f,
                        SunPitch = 48f, SunYaw = -55f, Light = "#EEE8FF",
                        Props = new[] { "Spike", "Rock", "Spike", "Scree", "Column", "Spike" },
                        AmbientDriftX = 0.2f, AmbientDriftZ = 0.1f, AmbientRate = 12f,
                        MossCoverage = 0.4f, GroundLayer = "Obsidian", AltLayer = "AshPlain",
                        Mist = "#8A84A4", MistStrength = 0.9f, SkyMap = "CrystalPlains",
                        Landmark = new LandmarkSpec
                        {
                            Name = "Glass stair", Mesh = "Ash_Landmark_GlassStair", Cell = landmark, Scale = 1f, ClearCells = 2.6f,
                            Glow = "#C0A0FF", GlowStrength = 0.45f, GlowRadius = 2.6f, EmissionGain = 1.1f,
                        },
                    };
                case "C2_16":
                    // Ash Ring: pale lichen-grey ash under a soft warm light, a broken ring of standing ash stones in it; the
                    // two slab roads run in from either side to the base in the middle. Olive-grey where Quota Ridge is blue
                    // and Ashfall Landing white; no lava.
                    return new LookSpec
                    {
                        GroundTint = "#E2E6D2", GroundTintLift = 1.15f,
                        SunPitch = 46f, SunYaw = -30f, Light = "#FFF4E2",
                        Props = new[] { "Column", "Rock", "Scree", "Boulder", "Column", "DeadTree" },
                        AmbientDriftX = 0.25f, AmbientDriftZ = 0.2f, AmbientRate = 14f,
                        MossCoverage = 0.5f, GroundLayer = "AshPlain", AltLayer = "GroundAlt", RoadLayer = "RoadSlate",
                        Mist = "#8E8C78", MistStrength = 0.85f, SkyMap = "CrystalPlains",
                        Landmark = new LandmarkSpec
                        {
                            Name = "Ring of ash stones", Mesh = "Ash_Landmark_AshRing", Cell = landmark, Scale = 1f, ClearCells = 2.8f,
                            Glow = "#FFC27A", GlowStrength = 0.45f, GlowRadius = 2.8f, EmissionGain = 1.1f,
                        },
                    };
                case "C2_17":
                    // Ember Delta: charcoal cinder between bright arms of lava that fan out to the east, the pale slab roads
                    // on the islands between them. Greyer and colder ground than Hearthbreak's rust or Furnace Wells' rose,
                    // and the lava in long arms, not a lake, wells or calderas.
                    return new LookSpec
                    {
                        GroundTint = "#CCC8C4", GroundTintLift = 1.3f,
                        SunPitch = 44f, SunYaw = -60f,
                        Props = new[] { "Scree", "Spike", "Rock", "Scree", "Column", "Boulder" },
                        AmbientDriftX = 0.3f, AmbientDriftZ = 0.05f, AmbientRate = 20f,
                        MossCoverage = 0.4f, GroundLayer = "Cinder", AltLayer = "Obsidian",
                        Mist = "#6E5E56", MistStrength = 1.05f, SkyMap = "CrystalPlains",
                        Landmark = new LandmarkSpec
                        {
                            Name = "Ember fan", Mesh = "Ash_Landmark_EmberFan", Cell = landmark, Scale = 1f, ClearCells = 2.8f,
                            Glow = "#FF7A2A", GlowStrength = 0.85f, GlowRadius = 3f, EmissionGain = 1.35f,
                        },
                    };
                case "C2_18":
                    // Smelter's Hollow: pale bone-white crater sand under a low east light, one slag pool glowing at the bottom,
                    // the company's old crucible on the rim. C2 balance round: lifted from brass-tan to bone with ash drifts and a
                    // light dust haze, so it no longer reads as Ember Delta's lava on brown (curator, contact_c2l4).
                    return new LookSpec
                    {
                        GroundTint = "#F2E8D6", GroundTintLift = 1.3f,
                        SunPitch = 30f, SunYaw = 70f, Light = "#FFF0DC",
                        Props = new[] { "Rock", "Scree", "Column", "Snowdrift", "Boulder", "Scree" },
                        AmbientDriftX = 0.5f, AmbientDriftZ = 0.2f, AmbientRate = 22f,
                        MossCoverage = 0.35f, GroundLayer = "Dune", AltLayer = "AshPlain", RoadLayer = "RoadSlate",
                        Mist = "#B8AA94", MistStrength = 0.8f, SkyMap = "CrystalPlains",
                        Landmark = new LandmarkSpec
                        {
                            Name = "Old crucible on the rim", Mesh = "Ash_Landmark_Crucible", Cell = landmark, Scale = 1f, ClearCells = 2.8f,
                            Glow = "#FF9A44", GlowStrength = 0.7f, GlowRadius = 2.8f, EmissionGain = 1.25f,
                        },
                    };
                case "C2_19":
                    // Black Glass Mesa: steel-blue black glass on a table under a cold high light, ash drifted in its cracks,
                    // a red glow on the horizon where the caldera waits; the pale slab roads climb to the base in the middle.
                    // Bluer and flatter than Obsidian Steps' violet terraces, and darker glass than Smoke Causeway's islands:
                    // charcoal cinder in the cracks, not Obsidian Steps' pale ash, the glass lifted so the mesa stays readable
                    // (rC2L4 stills: slate roads made it too dark).
                    return new LookSpec
                    {
                        GroundTint = "#C4D6F8", GroundTintLift = 1.65f,
                        SunPitch = 52f, SunYaw = -48f, Light = "#F0F2FF",
                        Props = new[] { "Spike", "Scree", "Rock", "Spike", "Boulder", "Spike" },
                        AmbientDriftX = 0.2f, AmbientDriftZ = 0.15f, AmbientRate = 12f,
                        MossCoverage = 0.3f, GroundLayer = "Obsidian", AltLayer = "Cinder",
                        Mist = "#66708A", MistStrength = 0.95f, SkyMap = "CrystalPlains",
                        Landmark = new LandmarkSpec
                        {
                            Name = "Split glass monolith", Mesh = "Ash_Landmark_GlassMonolith", Cell = landmark, Scale = 1.05f, ClearCells = 2.8f,
                            Glow = "#FF5A3A", GlowStrength = 0.6f, GlowRadius = 2.8f, EmissionGain = 1.3f,
                        },
                    };
                case "C2_20":
                    // Matriarch's Caldera: one great lake of lava glowing in the west half, a dark rim of charcoal cinder and
                    // black glass round it, the pale slab roads on the rim. Darker ground and a redder, lower light than Ember
                    // Delta's arms or Smelter's slag pool (C2-L4: those two read as lava squares on brown); the pool is the
                    // set piece, her brood spire stands on its west bank.
                    return new LookSpec
                    {
                        GroundTint = "#A8A2A8", GroundTintLift = 1.05f,
                        SunPitch = 58f, SunYaw = 20f, Light = "#FFD2B8",
                        Props = new[] { "Spike", "Scree", "Rock", "Spike", "Boulder", "Scree" },
                        AmbientDriftX = 0.2f, AmbientDriftZ = 0.25f, AmbientRate = 24f,
                        MossCoverage = 0.25f, GroundLayer = "Obsidian", AltLayer = "Cinder", RoadLayer = "RoadSlate",
                        Mist = "#5C3A30", MistStrength = 1.05f, SkyMap = "CrystalPlains",
                        Landmark = new LandmarkSpec
                        {
                            Name = "Brood spire on the caldera's bank", Mesh = "Ash_Landmark_BroodSpire", Cell = landmark, Scale = 1.05f, ClearCells = 2.8f,
                            Glow = "#FF4A1A", GlowStrength = 0.9f, GlowRadius = 3f, EmissionGain = 1.4f,
                        },
                    };
                default:
                    return null;
            }
        }
    }
}
