namespace Game.Editor
{
    /// <summary>Round ART2: the dressing per level (cells, degrees, scale) and the Crystal Plains looks; written by the round's placer, checked by RoundArtSetPieceTests.</summary>
    public static partial class LevelSpecs
    {
        private static SetPieceSpec[] Dressing(string key)
        {
            switch (key)
            {
                case "C1_01":
                    // Landing Site: the colony's burn scar and its scrap.
                    return new[]
                    {
                        new SetPieceSpec("Landmark_BurnScar", 11.5f, -6f, -12f, 0.95f) { Clearing = 2.5f },
                        new SetPieceSpec("Decor_LanderScrap", -0.5f, 0.5f, -15f, 1.25f),
                        new SetPieceSpec("Decor_LanderScrap", 1f, -0.5f, 0f, 1f),
                        new SetPieceSpec("Decor_LanderScrap", -1f, 2.5f, 0f, 0.9f),
                        new SetPieceSpec("Decor_SurveyWreck", 11f, 3f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SurveyWreck", 12f, 0f, 0f, 1.25f),
                        new SetPieceSpec("Decor_ScorchGlass", 36.5f, 7f, 0f, 1.25f),
                        new SetPieceSpec("Decor_ScorchGlass", 36.5f, 4.5f, 15f, 1.1f),
                        new SetPieceSpec("Decor_ScorchGlass", 37f, 2.5f, 15f, 0.9f),
                        new SetPieceSpec("Decor_CrystalStump", 23.5f, 3f, 0f, 0.9f),
                        new SetPieceSpec("Decor_CrystalStump", 22f, 2.5f, 0f, 1f),
                        new SetPieceSpec("Flora_SpineFan", 3f, 20f, 15f, 1.25f),
                        new SetPieceSpec("Flora_SpineFan", 5f, 20f, 15f, 1.1f),
                    };
                case "C1_02":
                    // Glass Meadows: giant glass reeds on the shore, reeds and bell caps by the pools.
                    return new[]
                    {
                        new SetPieceSpec("Landmark_GlassReeds", 28f, 20f, 12f, 0.95f) { Clearing = 1.5f },
                        new SetPieceSpec("Flora_GlassReed", 27f, 11f, 0f, 1.25f),
                        new SetPieceSpec("Flora_GlassReed", 26.5f, 10f, -30f, 1f),
                        new SetPieceSpec("Flora_GlassReed", 27f, 9f, 0f, 1.25f),
                        new SetPieceSpec("Flora_GlassReed", 9f, 20.5f, -30f, 1.1f),
                        new SetPieceSpec("Flora_BellCap", 26.5f, 16.5f, -15f, 1.25f),
                        new SetPieceSpec("Flora_BellCap", 30f, 9f, 0f, 1.1f),
                        new SetPieceSpec("Flora_BellCap", 38f, 9.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_CrystalStump", 9f, 2f, 0f, 1f),
                        new SetPieceSpec("Decor_CrystalStump", 11f, 2f, 0f, 0.9f),
                        new SetPieceSpec("Flora_SpineFan", -0.5f, 21f, 0f, 1.25f),
                    };
                case "C1_03":
                    // Shard Ridge: one huge crystal blade, tilted shards along the ridge.
                    return new[]
                    {
                        new SetPieceSpec("Landmark_ShardCrest", 42f, 20.5f, -12f, 0.95f) { Clearing = 1.5f },
                        new SetPieceSpec("Decor_ShardTilt", 26f, 12.5f, -15f, 1.25f),
                        new SetPieceSpec("Decor_ShardTilt", 28f, 13f, 0f, 1.1f),
                        new SetPieceSpec("Decor_ShardTilt", 30f, 13f, 0f, 1.1f),
                        new SetPieceSpec("Decor_ShardTilt", 27f, 3f, 0f, 1.1f),
                        new SetPieceSpec("Decor_CrystalStump", 17.5f, 12.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_CrystalStump", 16f, 12f, 0f, 0.9f),
                        new SetPieceSpec("Flora_SpineFan", 31.5f, 6.5f, -15f, 1.25f),
                        new SetPieceSpec("Flora_SpineFan", 33.5f, 2.5f, 30f, 1.1f),
                        new SetPieceSpec("Decor_BurrowMound", 3f, -0.5f, 30f, 1f),
                    };
                case "C1_04":
                    // Fault Line: the lifted fault step and its torn lips.
                    return new[]
                    {
                        new SetPieceSpec("Landmark_FaultStep", 12f, -4.5f, 0f, 1.05f) { Clearing = 2.5f },
                        new SetPieceSpec("Decor_FaultLip", 20.5f, 11.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_FaultLip", 18.5f, 11.5f, -15f, 1.1f),
                        new SetPieceSpec("Decor_FaultLip", 17.5f, 13f, 0f, 0.9f),
                        new SetPieceSpec("Decor_FaultLip", 35.5f, 13f, -15f, 1.25f),
                        new SetPieceSpec("Decor_ScorchGlass", -0.5f, 21f, 0f, 1.1f),
                        new SetPieceSpec("Decor_ScorchGlass", 1f, 22.5f, 30f, 1f),
                        new SetPieceSpec("Decor_SurveyWreck", 28.5f, 3f, 0f, 1.25f),
                        new SetPieceSpec("Decor_CrystalStump", 7.5f, 20f, 0f, 0.9f),
                        new SetPieceSpec("Decor_CrystalStump", 5f, 20.5f, -30f, 0.9f),
                        new SetPieceSpec("Flora_SpineFan", 23.5f, 7.5f, -15f, 1.25f),
                    };
                case "C1_05":
                    // Quartz Flats: a split geode between the pools, small geodes and reeds.
                    return new[]
                    {
                        new SetPieceSpec("Landmark_Geode", 12.5f, -3f, -12f, 0.95f) { Clearing = 2.5f },
                        new SetPieceSpec("Decor_Geode", 26.5f, 10f, 30f, 1.25f),
                        new SetPieceSpec("Decor_Geode", 26.5f, 12f, 15f, 1.25f),
                        new SetPieceSpec("Decor_Geode", 30.5f, 11.5f, -15f, 1.25f),
                        new SetPieceSpec("Decor_Geode", 30.5f, 3f, -15f, 1.1f),
                        new SetPieceSpec("Flora_GlassReed", 24.5f, 1f, 0f, 1.25f),
                        new SetPieceSpec("Flora_GlassReed", 24f, 2f, 15f, 1f),
                        new SetPieceSpec("Flora_BellCap", 27.5f, 0f, 0f, 1.1f),
                        new SetPieceSpec("Flora_BellCap", 29.5f, 0f, 0f, 1.1f),
                        new SetPieceSpec("Decor_CrystalStump", -0.5f, 20.5f, -15f, 1.25f),
                    };
                case "C1_06":
                    // Crysium Vein: the clamped vein knot the colony mines, clamps along the vein.
                    return new[]
                    {
                        new SetPieceSpec("Landmark_VeinKnot", 12.5f, -5f, 0f, 0.95f) { Clearing = 2.5f },
                        new SetPieceSpec("Decor_CrysiumClamp", 24f, 12.5f, 30f, 1.25f),
                        new SetPieceSpec("Decor_CrysiumClamp", 26f, 12f, 0f, 0.9f),
                        new SetPieceSpec("Decor_CrysiumClamp", 27f, 14f, 0f, 0.9f),
                        new SetPieceSpec("Decor_CrysiumClamp", 33.5f, 5f, 0f, 1.25f),
                        new SetPieceSpec("Flora_GlassReed", 27f, 3f, -15f, 1.25f),
                        new SetPieceSpec("Flora_BellCap", 34f, 13.5f, -30f, 1.25f),
                        new SetPieceSpec("Flora_BellCap", 33f, 12f, -30f, 1.1f),
                        new SetPieceSpec("Decor_CrystalStump", 2.5f, 0f, 0f, 1f),
                        new SetPieceSpec("Decor_CrystalStump", 2f, -1.5f, 15f, 1.1f),
                        new SetPieceSpec("Flora_SpineFan", 17.5f, 12.5f, 0f, 1.25f),
                    };
                case "C1_07":
                    // Whistling Narrows: wind pipes on the shoulder, holed stones and burrows.
                    return new[]
                    {
                        new SetPieceSpec("Landmark_WindPipes", -2.5f, 15f, 0f, 1.05f) { Clearing = 1.5f },
                        new SetPieceSpec("Decor_WindHole", 9f, 7f, 0f, 1.25f),
                        new SetPieceSpec("Decor_WindHole", 7.5f, 7f, 30f, 0.9f),
                        new SetPieceSpec("Decor_WindHole", 6.5f, 8f, 30f, 1.1f),
                        new SetPieceSpec("Decor_WindHole", 16.5f, 4f, 0f, 1.25f),
                        new SetPieceSpec("Decor_BurrowMound", 2.5f, 1.5f, -30f, 0.9f),
                        new SetPieceSpec("Decor_BurrowMound", 4.5f, 1.5f, -30f, 1f),
                        new SetPieceSpec("Flora_SpineFan", 22f, 14f, 30f, 0.9f),
                        new SetPieceSpec("Flora_SpineFan", 22.5f, 7.5f, 15f, 0.9f),
                    };
                case "C1_08":
                    // Glass islands: crystal stumps, tilted shards and scorch glass.
                    return new[]
                    {
                        new SetPieceSpec("Decor_CrystalStump", 39.5f, 6f, 0f, 1.25f),
                        new SetPieceSpec("Decor_CrystalStump", 41f, 6.5f, -15f, 0.9f),
                        new SetPieceSpec("Decor_ShardTilt", 12f, 23f, -15f, 1.25f),
                        new SetPieceSpec("Decor_ShardTilt", 8f, 23f, 0f, 1.1f),
                        new SetPieceSpec("Decor_ScorchGlass", 34.5f, 15f, -30f, 0.9f),
                        new SetPieceSpec("Decor_ScorchGlass", 36.5f, 14.5f, 15f, 1f),
                        new SetPieceSpec("Flora_SpineFan", 34.5f, 23f, -15f, 1.25f),
                    };
                case "C1_09":
                    // Sparkfield: the spark coil and a field of spark rods on scorched glass.
                    return new[]
                    {
                        new SetPieceSpec("Landmark_SparkCoil", -2.5f, 7.5f, 0f, 1.05f) { Clearing = 1.5f },
                        new SetPieceSpec("Decor_SparkRod", 19f, 0.5f, 15f, 1.25f),
                        new SetPieceSpec("Decor_SparkRod", 21f, 0.5f, 15f, 0.9f),
                        new SetPieceSpec("Decor_SparkRod", 16f, 0.5f, -15f, 0.9f),
                        new SetPieceSpec("Decor_SparkRod", 32f, 17.5f, -15f, 1.25f),
                        new SetPieceSpec("Decor_SparkRod", 30.5f, 17.5f, 0f, 0.9f),
                        new SetPieceSpec("Decor_ScorchGlass", 22.5f, 17.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_ScorchGlass", 20f, 18f, -30f, 1.25f),
                        new SetPieceSpec("Decor_ScorchGlass", 21f, 13.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_CrystalStump", 3f, 0f, 15f, 1.25f),
                        new SetPieceSpec("Decor_CrystalStump", 4f, -1.5f, 0f, 1.25f),
                    };
                case "C1_10":
                    // Thousand Steps: a slate stair on a terrace, slate stacks below.
                    return new[]
                    {
                        new SetPieceSpec("Landmark_SlateStair", -2.5f, 10f, 0f, 1.05f) { Clearing = 1.5f },
                        new SetPieceSpec("Decor_SlateStack", 30.5f, 6.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SlateStack", 29.5f, 8f, 30f, 1f),
                        new SetPieceSpec("Decor_SlateStack", 28f, 9f, -15f, 0.9f),
                        new SetPieceSpec("Decor_SlateStack", 17.5f, 6.5f, -15f, 1.25f),
                        new SetPieceSpec("Flora_SpineFan", 36.5f, 2f, 0f, 1.25f),
                        new SetPieceSpec("Flora_SpineFan", 36f, 0f, 30f, 1.25f),
                        new SetPieceSpec("Decor_BurrowMound", -0.5f, 23f, -15f, 1f),
                    };
                case "C1_11":
                    // Basalt: slate stacks and fault lips, one survey wreck.
                    return new[]
                    {
                        new SetPieceSpec("Decor_SlateStack", 29.5f, 1f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SlateStack", 31.5f, 1f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SlateStack", 33.5f, 1f, 0f, 1.25f),
                        new SetPieceSpec("Decor_FaultLip", 4f, 0.5f, 15f, 1.25f),
                        new SetPieceSpec("Decor_FaultLip", 6f, 0.5f, 15f, 1.1f),
                        new SetPieceSpec("Decor_FaultLip", 8f, 0.5f, 15f, 1.25f),
                        new SetPieceSpec("Decor_SurveyWreck", 19.5f, 1f, 0f, 1.25f),
                    };
                case "C1_12":
                    // Snow: only colony scrap (no crystal or rock props on ice).
                    return new[]
                    {
                        new SetPieceSpec("Decor_LanderScrap", 15f, 13.5f, 15f, 1.25f),
                        new SetPieceSpec("Decor_LanderScrap", 13f, 13.5f, 30f, 1.25f),
                        new SetPieceSpec("Decor_SurveyWreck", 22f, 11f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SurveyWreck", 20f, 11f, -15f, 0.9f),
                    };
                case "C1_13":
                    // Mesa: wind holes, burrows and tilted shards.
                    return new[]
                    {
                        new SetPieceSpec("Decor_WindHole", 33.5f, 22f, -30f, 1.25f),
                        new SetPieceSpec("Decor_WindHole", 35f, 22f, 30f, 0.9f),
                        new SetPieceSpec("Decor_WindHole", 36.5f, 22f, -15f, 1.1f),
                        new SetPieceSpec("Decor_BurrowMound", 36.5f, 14.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_BurrowMound", 36.5f, 12f, 15f, 1f),
                        new SetPieceSpec("Decor_ShardTilt", 32f, 9f, 30f, 1.25f),
                        new SetPieceSpec("Decor_ShardTilt", 32f, 11f, 15f, 1.1f),
                    };
                case "C1_14":
                    // Violet hollow: shards, geodes and stumps.
                    return new[]
                    {
                        new SetPieceSpec("Decor_ShardTilt", 32f, 9.5f, 15f, 1.25f),
                        new SetPieceSpec("Decor_ShardTilt", 34f, 9f, 30f, 1.25f),
                        new SetPieceSpec("Decor_ShardTilt", 36f, 9.5f, 15f, 1.25f),
                        new SetPieceSpec("Decor_Geode", 34.5f, 22.5f, -30f, 1.25f),
                        new SetPieceSpec("Decor_Geode", 36f, 21.5f, -15f, 0.9f),
                        new SetPieceSpec("Decor_Geode", 36f, 18.5f, 0f, 0.9f),
                        new SetPieceSpec("Decor_CrystalStump", 40.5f, 0.5f, -30f, 1.25f),
                        new SetPieceSpec("Decor_CrystalStump", 39f, 1f, 0f, 0.9f),
                    };
                case "C1_15":
                    // Lichen: bell caps and spine fans.
                    return new[]
                    {
                        new SetPieceSpec("Flora_BellCap", 4f, 4f, -15f, 1.25f),
                        new SetPieceSpec("Flora_BellCap", 4f, 1f, 0f, 1.1f),
                        new SetPieceSpec("Flora_BellCap", 5.5f, 0f, 30f, 1.25f),
                        new SetPieceSpec("Flora_SpineFan", 24f, 14f, -15f, 1.25f),
                        new SetPieceSpec("Flora_SpineFan", 22f, 14f, -30f, 1.1f),
                        new SetPieceSpec("Flora_SpineFan", 22f, 16f, -15f, 1.25f),
                        new SetPieceSpec("Decor_FaultLip", 28f, 21.5f, 0f, 1.25f),
                    };
                case "C1_16":
                    // Verdigris: slate stacks, fault lips and spine fans.
                    return new[]
                    {
                        new SetPieceSpec("Decor_SlateStack", 12.5f, 5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SlateStack", 14.5f, 5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SlateStack", 16.5f, 5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_FaultLip", 13.5f, 13f, 0f, 1.25f),
                        new SetPieceSpec("Decor_FaultLip", 14.5f, 15f, 0f, 0.9f),
                        new SetPieceSpec("Flora_SpineFan", 8.5f, 18f, 0f, 1.25f),
                        new SetPieceSpec("Flora_SpineFan", 10.5f, 18.5f, 30f, 1.25f),
                    };
                case "C1_17":
                    // Ember Shelf: the basalt shelf over the lava, basalt drips on the lava edges.
                    return new[]
                    {
                        new SetPieceSpec("Landmark_EmberLedge", -3f, 13.5f, 0f, 1.05f) { Clearing = 1.5f },
                        new SetPieceSpec("Decor_BasaltDrip", 25f, 13f, 30f, 1.25f),
                        new SetPieceSpec("Decor_BasaltDrip", 25.5f, 14.5f, -30f, 1f),
                        new SetPieceSpec("Decor_BasaltDrip", 26f, 11f, 0f, 1f),
                        new SetPieceSpec("Decor_BasaltDrip", 4f, 0f, 15f, 0.9f),
                        new SetPieceSpec("Decor_BasaltDrip", 2.5f, 0f, -30f, 0.9f),
                    };
                case "C1_18":
                    // Lava: basalt drips on the lava edges.
                    return new[]
                    {
                        new SetPieceSpec("Decor_BasaltDrip", 12.5f, 10f, 0f, 1f),
                        new SetPieceSpec("Decor_BasaltDrip", 14.5f, 10f, 0f, 1f),
                        new SetPieceSpec("Decor_BasaltDrip", 16.5f, 10f, 0f, 1f),
                        new SetPieceSpec("Decor_BasaltDrip", 15f, 17f, 0f, 1f),
                        new SetPieceSpec("Decor_BasaltDrip", 17f, 17f, 0f, 1f),
                    };
                case "C1_19":
                    // Dusk: lander scrap, survey wrecks, stumps and fans.
                    return new[]
                    {
                        new SetPieceSpec("Decor_LanderScrap", 13f, 11.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_LanderScrap", 11f, 11.5f, -15f, 1.25f),
                        new SetPieceSpec("Decor_SurveyWreck", 22.5f, 15f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SurveyWreck", 21f, 12f, 0f, 1.25f),
                        new SetPieceSpec("Decor_CrystalStump", 3.5f, 10.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_CrystalStump", 5.5f, 10.5f, 0f, 1.25f),
                        new SetPieceSpec("Flora_SpineFan", 12.5f, 19.5f, -15f, 1.25f),
                        new SetPieceSpec("Flora_SpineFan", 12f, 17.5f, 0f, 1.1f),
                        new SetPieceSpec("Decor_BurrowMound", 9f, 25f, 30f, 0.9f),
                    };
                case "C1_20":
                    // Gravemaw crosses this map: low pieces only (wrecks, scorch glass, scrap).
                    return new[]
                    {
                        new SetPieceSpec("Decor_SurveyWreck", 38.5f, 3f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SurveyWreck", 42.5f, 3.5f, -15f, 1f),
                        new SetPieceSpec("Decor_ScorchGlass", 39f, 15f, 30f, 1.25f),
                        new SetPieceSpec("Decor_ScorchGlass", 36f, 9.5f, 0f, 1.1f),
                        new SetPieceSpec("Decor_LanderScrap", 3.5f, 0f, -15f, 0.9f),
                        new SetPieceSpec("Decor_LanderScrap", 2f, -1f, -30f, 1f),
                    };
                case "C2_01":
                    // Ashfall Landing.
                    return new[]
                    {
                        new SetPieceSpec("Decor_PumiceBoulder", 32.5f, 11f, 15f, 1.25f),
                        new SetPieceSpec("Decor_PumiceBoulder", 32.5f, 13f, -30f, 1.1f),
                        new SetPieceSpec("Flora_CinderWhip", 36.5f, 17f, 0f, 1.25f),
                        new SetPieceSpec("Flora_CinderWhip", 34.5f, 17f, -15f, 1.1f),
                        new SetPieceSpec("Decor_AshCairn", 36f, 8f, 0f, 1f),
                        new SetPieceSpec("Decor_AshCairn", 36f, 9.5f, 0f, 1f),
                        new SetPieceSpec("Decor_RustMarker", 36f, 13.5f, 30f, 1.25f),
                    };
                case "C2_02":
                    // Pumice Flats.
                    return new[]
                    {
                        new SetPieceSpec("Decor_PumiceBoulder", 30f, 14.5f, -15f, 1.25f),
                        new SetPieceSpec("Decor_PumiceBoulder", 28f, 15f, -15f, 1.25f),
                        new SetPieceSpec("Decor_PumiceBoulder", 27f, 13f, -30f, 1.25f),
                        new SetPieceSpec("Flora_AshCoral", 38f, 1.5f, 0f, 1.25f),
                        new SetPieceSpec("Flora_AshCoral", 38.5f, 3f, 15f, 0.9f),
                        new SetPieceSpec("Flora_AshCoral", 38.5f, 4.5f, 15f, 1f),
                        new SetPieceSpec("Flora_CinderWhip", 30f, 6.5f, -30f, 1.25f),
                    };
                case "C2_03":
                    // Glassdune Pass.
                    return new[]
                    {
                        new SetPieceSpec("Decor_GlassBlister", 2.5f, 0f, 0f, 1.25f),
                        new SetPieceSpec("Decor_GlassBlister", 4f, -0.5f, 15f, 0.9f),
                        new SetPieceSpec("Decor_GlassBlister", 5.5f, -1f, -15f, 1f),
                        new SetPieceSpec("Decor_GlassBlister", 24f, 19.5f, 30f, 1.25f),
                        new SetPieceSpec("Decor_AshCairn", 16.5f, 23f, 15f, 1.25f),
                        new SetPieceSpec("Decor_AshCairn", 18f, 23f, 0f, 1.25f),
                        new SetPieceSpec("Decor_PumiceBoulder", 32f, 19.5f, 15f, 1.25f),
                    };
                case "C2_04":
                    // Cinderwall: larva husks by the nests.
                    return new[]
                    {
                        new SetPieceSpec("Decor_LarvaHusk", 15f, 15.5f, 30f, 1.25f),
                        new SetPieceSpec("Decor_LarvaHusk", 16.5f, 14.5f, 15f, 1.25f),
                        new SetPieceSpec("Decor_LarvaHusk", 15f, 13.5f, 30f, 1.25f),
                        new SetPieceSpec("Decor_LarvaHusk", 3.5f, 20.5f, 30f, 1.25f),
                        new SetPieceSpec("Flora_CinderWhip", 32f, 16f, 0f, 0.9f),
                        new SetPieceSpec("Flora_CinderWhip", 28f, 13f, 0f, 0.9f),
                        new SetPieceSpec("Decor_SlagHeap", 19.5f, 20f, -30f, 1.25f),
                    };
                case "C2_05":
                    // Smoke Causeway: glass blisters and ember mounds by the lava.
                    return new[]
                    {
                        new SetPieceSpec("Decor_GlassBlister", 34.5f, 0.5f, -15f, 1.25f),
                        new SetPieceSpec("Decor_GlassBlister", 37f, 0f, 0f, 1f),
                        new SetPieceSpec("Decor_GlassBlister", 39f, 0f, 0f, 1f),
                        new SetPieceSpec("Decor_EmberMound", 37.5f, 7.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_EmberMound", 41.5f, 5.5f, -15f, 1.25f),
                        new SetPieceSpec("Decor_TuffFin", 12.5f, 1f, 15f, 1.25f),
                    };
                case "C2_06":
                    // Kiln Run: slag heaps and rust markers.
                    return new[]
                    {
                        new SetPieceSpec("Decor_SlagHeap", 36f, 8.5f, 30f, 1.25f),
                        new SetPieceSpec("Decor_SlagHeap", 34.5f, 7f, -15f, 1f),
                        new SetPieceSpec("Decor_SlagHeap", 33f, 8.5f, -30f, 1.1f),
                        new SetPieceSpec("Decor_RustMarker", 35f, 17f, -15f, 1.25f),
                        new SetPieceSpec("Decor_RustMarker", 35f, 18.5f, -15f, 1.25f),
                        new SetPieceSpec("Flora_CinderWhip", 31.5f, 14f, -15f, 1.1f),
                    };
                case "C2_07":
                    // Tuff fins.
                    return new[]
                    {
                        new SetPieceSpec("Decor_TuffFin", 36f, 13f, 0f, 1.25f),
                        new SetPieceSpec("Decor_TuffFin", 34.5f, 12.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_TuffFin", 34.5f, 11f, -15f, 1.1f),
                        new SetPieceSpec("Flora_CinderWhip", 42f, 18.5f, 0f, 1.25f),
                        new SetPieceSpec("Flora_CinderWhip", 42f, 20.5f, 30f, 1.1f),
                        new SetPieceSpec("Decor_PumiceBoulder", 38.5f, 4.5f, -30f, 1.25f),
                    };
                case "C2_08":
                    // Dune sea: bone arches and sand skulls.
                    return new[]
                    {
                        new SetPieceSpec("Decor_BoneArch", 30.5f, 16.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_BoneArch", 30.5f, 14f, 15f, 1.1f),
                        new SetPieceSpec("Decor_SandSkull", 39.5f, 13f, -15f, 1.1f),
                        new SetPieceSpec("Decor_SandSkull", 35.5f, 11.5f, 15f, 0.9f),
                        new SetPieceSpec("Flora_AshCoral", 40f, 6f, 15f, 1f),
                        new SetPieceSpec("Flora_AshCoral", 38.5f, 7f, 0f, 0.9f),
                    };
                case "C2_09":
                    // Cinder whips, pumice and cairns.
                    return new[]
                    {
                        new SetPieceSpec("Flora_CinderWhip", 35f, 8.5f, 15f, 1.25f),
                        new SetPieceSpec("Flora_CinderWhip", 36.5f, 7.5f, -30f, 1.1f),
                        new SetPieceSpec("Decor_PumiceBoulder", 32.5f, 15.5f, 30f, 1.25f),
                        new SetPieceSpec("Decor_PumiceBoulder", 31f, 14.5f, 0f, 0.9f),
                        new SetPieceSpec("Decor_AshCairn", 35f, 0f, 0f, 1.25f),
                        new SetPieceSpec("Decor_AshCairn", 37f, 0f, 0f, 1.25f),
                    };
                case "C2_10":
                    // Waystones: more cairns along the way.
                    return new[]
                    {
                        new SetPieceSpec("Decor_AshCairn", 41f, 19f, 15f, 1.25f),
                        new SetPieceSpec("Decor_AshCairn", 41f, 20.5f, 15f, 1.25f),
                        new SetPieceSpec("Decor_AshCairn", 41f, 22f, 15f, 1.25f),
                        new SetPieceSpec("Decor_AshCairn", 34f, 14f, 0f, 1.25f),
                        new SetPieceSpec("Decor_RustMarker", 3.5f, 0f, -15f, 1.25f),
                        new SetPieceSpec("Decor_PumiceBoulder", 26.5f, 10.5f, 15f, 1.25f),
                    };
                case "C2_11":
                    // Quota rig: claim markers and slag.
                    return new[]
                    {
                        new SetPieceSpec("Decor_RustMarker", 33f, 10f, 15f, 1.25f),
                        new SetPieceSpec("Decor_RustMarker", 33f, 11.5f, 15f, 1.25f),
                        new SetPieceSpec("Decor_RustMarker", 33f, 13f, 15f, 1.25f),
                        new SetPieceSpec("Decor_SlagHeap", 39.5f, 18.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SlagHeap", 36.5f, 16.5f, 30f, 1f),
                        new SetPieceSpec("Decor_SlagHeap", 34.5f, 16.5f, 0f, 1.1f),
                    };
                case "C2_12":
                    // Furnace: ember mounds and slag.
                    return new[]
                    {
                        new SetPieceSpec("Decor_EmberMound", 29f, 13.5f, -30f, 1.25f),
                        new SetPieceSpec("Decor_EmberMound", 31f, 13.5f, -30f, 1.1f),
                        new SetPieceSpec("Decor_EmberMound", 29.5f, 11.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SlagHeap", 39.5f, 15.5f, -15f, 1.25f),
                        new SetPieceSpec("Decor_SlagHeap", 39.5f, 18f, 30f, 0.9f),
                        new SetPieceSpec("Decor_TuffFin", 34.5f, 23f, -15f, 1.25f),
                    };
                case "C2_13":
                    // Dune ribs: bone arches and sand skulls.
                    return new[]
                    {
                        new SetPieceSpec("Decor_BoneArch", 21.5f, 24.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_BoneArch", 19f, 25f, -30f, 1.25f),
                        new SetPieceSpec("Decor_SandSkull", 34.5f, 18.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SandSkull", 37f, 19f, -30f, 0.9f),
                        new SetPieceSpec("Flora_AshCoral", 37.5f, 7.5f, 0f, 1.25f),
                        new SetPieceSpec("Flora_AshCoral", 37f, 9f, -30f, 0.9f),
                    };
                case "C2_14":
                    // Crater rim: tuff fins.
                    return new[]
                    {
                        new SetPieceSpec("Decor_TuffFin", 31f, 14f, 15f, 1.25f),
                        new SetPieceSpec("Decor_TuffFin", 29.5f, 14f, -30f, 0.9f),
                        new SetPieceSpec("Decor_TuffFin", 29.5f, 11f, -15f, 1.25f),
                        new SetPieceSpec("Decor_PumiceBoulder", 42f, 25f, -30f, 1.25f),
                        new SetPieceSpec("Decor_PumiceBoulder", 42.5f, 23f, -30f, 1.25f),
                        new SetPieceSpec("Flora_CinderWhip", 38f, 6.5f, 0f, 1.25f),
                    };
                case "C2_15":
                    // Glass stair: glass blisters and cairns.
                    return new[]
                    {
                        new SetPieceSpec("Decor_GlassBlister", 37.5f, 0f, 0f, 1.25f),
                        new SetPieceSpec("Decor_GlassBlister", 39f, 0.5f, -15f, 1.1f),
                        new SetPieceSpec("Decor_GlassBlister", 38f, 2f, 0f, 1f),
                        new SetPieceSpec("Decor_GlassBlister", 32.5f, 7f, 0f, 1.25f),
                        new SetPieceSpec("Decor_AshCairn", 41f, 25f, -15f, 1.25f),
                        new SetPieceSpec("Decor_AshCairn", 39.5f, 25f, 0f, 1.25f),
                    };
                case "C2_16":
                    // Ash ring: cairns and fins.
                    return new[]
                    {
                        new SetPieceSpec("Decor_AshCairn", 35f, 15f, 0f, 1.25f),
                        new SetPieceSpec("Decor_AshCairn", 35f, 13.5f, -15f, 1.1f),
                        new SetPieceSpec("Decor_AshCairn", 36f, 12.5f, -30f, 1.25f),
                        new SetPieceSpec("Decor_TuffFin", 12.5f, 11f, 15f, 1.25f),
                        new SetPieceSpec("Decor_TuffFin", 12.5f, 7f, 30f, 1f),
                        new SetPieceSpec("Flora_CinderWhip", 27.5f, 9.5f, -15f, 1.25f),
                    };
                case "C2_17":
                    // Ember fan: ember mounds.
                    return new[]
                    {
                        new SetPieceSpec("Decor_EmberMound", 26f, 9.5f, -30f, 1.25f),
                        new SetPieceSpec("Decor_EmberMound", 24.5f, 11.5f, -30f, 1f),
                        new SetPieceSpec("Decor_EmberMound", 28.5f, 15.5f, -15f, 1.25f),
                        new SetPieceSpec("Flora_CinderWhip", 37f, 16f, 0f, 1.25f),
                        new SetPieceSpec("Flora_CinderWhip", 39f, 16.5f, 30f, 1.25f),
                        new SetPieceSpec("Decor_SlagHeap", 33f, 9.5f, 30f, 1.25f),
                    };
                case "C2_18":
                    // Crucible: slag, markers and ember mounds.
                    return new[]
                    {
                        new SetPieceSpec("Decor_SlagHeap", 39.5f, 17.5f, -30f, 1.25f),
                        new SetPieceSpec("Decor_SlagHeap", 41.5f, 18f, -15f, 0.9f),
                        new SetPieceSpec("Decor_SlagHeap", 39.5f, 22.5f, 15f, 1.25f),
                        new SetPieceSpec("Decor_RustMarker", 35f, 11f, 15f, 1.25f),
                        new SetPieceSpec("Decor_RustMarker", 34f, 10f, -30f, 1.1f),
                        new SetPieceSpec("Decor_EmberMound", 32f, 15.5f, -15f, 1.25f),
                        new SetPieceSpec("Decor_EmberMound", 33.5f, 14.5f, 0f, 0.9f),
                    };
                case "C2_19":
                    // Glass monolith: blisters, fins and a cairn.
                    return new[]
                    {
                        new SetPieceSpec("Decor_GlassBlister", 7f, 21f, 0f, 1.25f),
                        new SetPieceSpec("Decor_GlassBlister", 8.5f, 20.5f, 15f, 1.1f),
                        new SetPieceSpec("Decor_GlassBlister", 10f, 20f, -15f, 0.9f),
                        new SetPieceSpec("Decor_TuffFin", 7.5f, 11f, 15f, 1.25f),
                        new SetPieceSpec("Decor_TuffFin", 9f, 11f, 0f, 1.1f),
                        new SetPieceSpec("Decor_AshCairn", 30f, 13.5f, 15f, 1.25f),
                    };
                case "C2_20":
                    // The Matriarch hunts off the road here: low pieces only.
                    return new[]
                    {
                        new SetPieceSpec("Decor_LarvaHusk", 37f, 1.5f, 30f, 1.25f),
                        new SetPieceSpec("Decor_LarvaHusk", 39f, 1.5f, 30f, 1.25f),
                        new SetPieceSpec("Decor_LarvaHusk", 38f, 0f, 30f, 1.25f),
                        new SetPieceSpec("Decor_EmberMound", 36.5f, 24.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_EmberMound", 34.5f, 24.5f, -15f, 1.1f),
                        new SetPieceSpec("Decor_GlassBlister", 34.5f, 16.5f, 30f, 1.25f),
                    };
                case "C3_01":
                    // Rimefall: wind ice and craters.
                    return new[]
                    {
                        new SetPieceSpec("Decor_WindIce", 7.5f, 3.5f, 20f, 1.25f),
                        new SetPieceSpec("Decor_WindIce", 5f, 4f, 20f, 1.25f),
                        new SetPieceSpec("Decor_WindIce", 4.5f, 6f, 20f, 0.9f),
                        new SetPieceSpec("Decor_SnowCrater", 4.5f, 18.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SnowCrater", 8.5f, 16.5f, -15f, 1.1f),
                        new SetPieceSpec("Decor_GlacierBoulder", 40f, 0f, 0f, 0.9f),
                        new SetPieceSpec("Decor_GlacierBoulder", 37.5f, -1f, 0f, 0.9f),
                        new SetPieceSpec("Decor_FrostCairn", -0.5f, 0f, -30f, 1.25f),
                    };
                case "C3_02":
                    // Gullies: ice ribs and blooms.
                    return new[]
                    {
                        new SetPieceSpec("Decor_IceRib", 33.5f, 15.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_IceRib", 33.5f, 13f, 15f, 0.9f),
                        new SetPieceSpec("Flora_IceBloom", 37f, 6f, 0f, 1.25f),
                        new SetPieceSpec("Flora_IceBloom", 37f, 7.5f, 0f, 1.1f),
                        new SetPieceSpec("Decor_GlacierBoulder", -0.5f, 23f, -15f, 1.25f),
                        new SetPieceSpec("Decor_GlacierBoulder", -2.5f, 21.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SnowCrater", 39.5f, 19.5f, 15f, 0.9f),
                    };
                case "C3_03":
                    // Glasswater.
                    return new[]
                    {
                        new SetPieceSpec("Decor_GlacierBoulder", 41.5f, 17f, 0f, 1.25f),
                        new SetPieceSpec("Decor_GlacierBoulder", 36.5f, 16f, 0f, 0.9f),
                        new SetPieceSpec("Decor_FrostCairn", 4.5f, 1f, 0f, 1f),
                        new SetPieceSpec("Decor_FrostCairn", 6.5f, 1f, 0f, 1f),
                        new SetPieceSpec("Decor_SnowCrater", -0.5f, 5.5f, -15f, 1.1f),
                        new SetPieceSpec("Decor_SnowCrater", -2.5f, 4.5f, 30f, 1.1f),
                    };
                case "C3_04":
                    // Wind arch: rime needles with the wind.
                    return new[]
                    {
                        new SetPieceSpec("Decor_RimeNeedle", 30f, 17f, 0f, 1.25f),
                        new SetPieceSpec("Decor_RimeNeedle", 32f, 17f, 10f, 1.1f),
                        new SetPieceSpec("Decor_RimeNeedle", 33.5f, 15.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_WindIce", 36f, 2f, 0f, 1.25f),
                        new SetPieceSpec("Decor_WindIce", 38f, 3f, 10f, 1.1f),
                        new SetPieceSpec("Decor_FrostCairn", 30f, 9f, -30f, 1.25f),
                    };
                case "C3_05":
                    // Frozen nests and husks.
                    return new[]
                    {
                        new SetPieceSpec("Decor_FrozenHusk", 23.5f, 0.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_FrozenHusk", 24f, 2.5f, -30f, 1f),
                        new SetPieceSpec("Decor_FrozenNest", 24.5f, 24.5f, 15f, 1.25f),
                        new SetPieceSpec("Decor_FrozenNest", 26.5f, 24.5f, 15f, 1.25f),
                        new SetPieceSpec("Decor_GlacierBoulder", 18f, 16.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_GlacierBoulder", 19.5f, 21f, 15f, 0.9f),
                    };
                case "C3_06":
                    // Cairnfield: more cairns.
                    return new[]
                    {
                        new SetPieceSpec("Decor_FrostCairn", 38.5f, 2.5f, -15f, 1.25f),
                        new SetPieceSpec("Decor_FrostCairn", 36f, 2f, 0f, 1f),
                        new SetPieceSpec("Decor_FrostCairn", 39f, 5f, 0f, 0.9f),
                        new SetPieceSpec("Decor_FrostCairn", 28.5f, 8.5f, 15f, 1.25f),
                        new SetPieceSpec("Decor_SnowCrater", 32.5f, 20f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SnowCrater", 31.5f, 18f, -15f, 1f),
                    };
                case "C3_07":
                    // Serac maw: ice ribs.
                    return new[]
                    {
                        new SetPieceSpec("Decor_IceRib", 15.5f, 1f, -15f, 1.25f),
                        new SetPieceSpec("Decor_IceRib", 18f, 0.5f, 0f, 1f),
                        new SetPieceSpec("Decor_IceRib", 17.5f, 5.5f, 0f, 1.1f),
                        new SetPieceSpec("Decor_GlacierBoulder", 7.5f, 1f, 15f, 1.25f),
                        new SetPieceSpec("Decor_GlacierBoulder", 10f, 1.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SnowCrater", 6.5f, 10f, 30f, 1f),
                    };
                case "C3_08":
                    // Weaver hollow: frozen nests and husks.
                    return new[]
                    {
                        new SetPieceSpec("Decor_FrozenNest", 11f, 16.5f, 15f, 1.25f),
                        new SetPieceSpec("Decor_FrozenNest", 11f, 14.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_FrozenNest", 13f, 14.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_FrozenHusk", 31.5f, 12f, 0f, 1.25f),
                        new SetPieceSpec("Decor_FrozenHusk", 32f, 10f, 0f, 0.9f),
                        new SetPieceSpec("Flora_IceBloom", 19f, 7f, 0f, 1.1f),
                    };
                case "C3_09":
                    // Veinway: aurora shards.
                    return new[]
                    {
                        new SetPieceSpec("Decor_AuroraShard", 39f, 4.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_AuroraShard", 38f, 3f, 0f, 1.25f),
                        new SetPieceSpec("Decor_AuroraShard", 36.5f, 3f, 30f, 0.9f),
                        new SetPieceSpec("Decor_AuroraShard", 31f, 12.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SnowCrater", 18.5f, 10.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SnowCrater", 18.5f, 14.5f, 0f, 1.1f),
                    };
                case "C3_10":
                    // Relay: core drills.
                    return new[]
                    {
                        new SetPieceSpec("Decor_CoreDrill", 37f, 14.5f, 15f, 1.25f),
                        new SetPieceSpec("Decor_CoreDrill", 35f, 14.5f, 30f, 1.1f),
                        new SetPieceSpec("Decor_FrostCairn", 6.5f, 14.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_FrostCairn", 5f, 14f, 0f, 1f),
                        new SetPieceSpec("Decor_GlacierBoulder", 17f, 8.5f, 0f, 1.25f),
                    };
                case "C3_11":
                    // Gale: needles and wind ice.
                    return new[]
                    {
                        new SetPieceSpec("Decor_RimeNeedle", 5f, 3.5f, 40f, 1.25f),
                        new SetPieceSpec("Decor_RimeNeedle", 4.5f, 5.5f, 40f, 1.25f),
                        new SetPieceSpec("Decor_RimeNeedle", 7f, 3.5f, 40f, 1.25f),
                        new SetPieceSpec("Decor_WindIce", 10f, 16.5f, 40f, 1.25f),
                        new SetPieceSpec("Decor_WindIce", 4.5f, 15.5f, 40f, 1f),
                        new SetPieceSpec("Decor_WindIce", 4.5f, 13.5f, 30f, 0.9f),
                    };
                case "C3_12":
                    // Flockfall: ice blooms and frost kelp.
                    return new[]
                    {
                        new SetPieceSpec("Flora_IceBloom", 31f, 8f, 0f, 1.25f),
                        new SetPieceSpec("Flora_IceBloom", 32.5f, 7.5f, 15f, 1.25f),
                        new SetPieceSpec("Flora_IceBloom", 34f, 7.5f, 0f, 1.1f),
                        new SetPieceSpec("Flora_FrostKelp", 10.5f, 14f, 0f, 1.25f),
                        new SetPieceSpec("Flora_FrostKelp", 12f, 14f, -30f, 0.9f),
                        new SetPieceSpec("Flora_FrostKelp", 13.5f, 14.5f, 15f, 1.25f),
                    };
                case "C3_13":
                    // Kiln Cracks: craters, boulders, a husk.
                    return new[]
                    {
                        new SetPieceSpec("Decor_SnowCrater", 32f, 13.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SnowCrater", 33.5f, 17.5f, 30f, 0.9f),
                        new SetPieceSpec("Decor_SnowCrater", 35.5f, 17.5f, 30f, 0.9f),
                        new SetPieceSpec("Decor_GlacierBoulder", 41.5f, 25f, 30f, 1.25f),
                        new SetPieceSpec("Decor_GlacierBoulder", 41.5f, 22f, 15f, 1f),
                        new SetPieceSpec("Decor_FrozenHusk", 38.5f, 8f, 0f, 1.25f),
                    };
                case "C3_14":
                    // Broken ring.
                    return new[]
                    {
                        new SetPieceSpec("Decor_FrostCairn", 12f, 14.5f, 15f, 1.25f),
                        new SetPieceSpec("Decor_FrostCairn", 14f, 14.5f, 15f, 1.25f),
                        new SetPieceSpec("Decor_GlacierBoulder", 28.5f, 16f, 30f, 1.25f),
                        new SetPieceSpec("Decor_GlacierBoulder", 26f, 16.5f, -15f, 1.25f),
                        new SetPieceSpec("Decor_SnowCrater", 36.5f, 9.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SnowCrater", 32.5f, 10f, 15f, 1.1f),
                    };
                case "C3_15":
                    // Black ice: needles, wind ice, ribs.
                    return new[]
                    {
                        new SetPieceSpec("Decor_RimeNeedle", 42f, 0f, -20f, 1.25f),
                        new SetPieceSpec("Decor_RimeNeedle", 43f, 1.5f, -20f, 1f),
                        new SetPieceSpec("Decor_WindIce", 29.5f, 15.5f, -20f, 1.25f),
                        new SetPieceSpec("Decor_WindIce", 30.5f, 13.5f, -20f, 1.1f),
                        new SetPieceSpec("Decor_IceRib", 38.5f, 7.5f, -15f, 1f),
                        new SetPieceSpec("Decor_IceRib", 42.5f, 6.5f, 0f, 1f),
                    };
                case "C3_16":
                    // Meltwater Locks: blooms and kelp by the melt.
                    return new[]
                    {
                        new SetPieceSpec("Flora_IceBloom", 8f, 9f, 0f, 1.1f),
                        new SetPieceSpec("Flora_IceBloom", 7f, 10f, 0f, 1.1f),
                        new SetPieceSpec("Flora_FrostKelp", 29f, 2f, 0f, 1.1f),
                        new SetPieceSpec("Flora_FrostKelp", 32f, 5f, 0f, 1.25f),
                    };
                case "C3_17":
                    // Long Night: aurora shards and craters.
                    return new[]
                    {
                        new SetPieceSpec("Decor_AuroraShard", 37f, 3.5f, 0f, 1.25f),
                        new SetPieceSpec("Decor_AuroraShard", 36.5f, 5f, -30f, 1.1f),
                        new SetPieceSpec("Decor_AuroraShard", 37f, 6.5f, 0f, 0.9f),
                        new SetPieceSpec("Decor_SnowCrater", 42.5f, 10f, 0f, 1.25f),
                        new SetPieceSpec("Decor_SnowCrater", 41.5f, 8f, -15f, 1f),
                    };
                case "C3_19":
                    // Three Gates: core drills and a husk.
                    return new[]
                    {
                        new SetPieceSpec("Decor_CoreDrill", 40f, 10.5f, 30f, 1.25f),
                        new SetPieceSpec("Decor_CoreDrill", 38f, 10.5f, 0f, 1.1f),
                        new SetPieceSpec("Decor_FrozenHusk", 14f, 8.5f, -30f, 1.1f),
                    };
                default:
                    return new SetPieceSpec[0];
            }
        }

        private static LookSpec CrystalAccent(string key)
        {
            switch (key)
            {
                case "C1_01":
                    // Landing Site: a pale dawn over the landing plain, warmer light, lighter ground (it keeps the continent's mist: the other levels' mists are copied from it).
                    return new LookSpec { Light = "#FFE6D2", LightIntensity = 1.6f, SunPitch = 38f, GroundTint = "#F0ECFF", GroundTintLift = 1.6f };
                case "C1_02":
                    // Glass Meadows: teal meadow light, the crystals glow sea-green like the reeds.
                    return new LookSpec { GroundTint = "#C8F0E6", GroundTintLift = 1.2f, Light = "#E6FFF4", LightIntensity = 1.35f, DecorGlow = "#5CFFD8", Mist = "#3C6E68", MistStrength = 0.9f };
                case "C1_03":
                    // Shard Ridge: warm sand dusk from the side, lilac crystal light.
                    return new LookSpec { GroundTint = "#F0DCC8", GroundTintLift = 1.25f, Light = "#FFDDB8", LightIntensity = 1.4f, SunPitch = 34f, SunYaw = -40f, DecorGlow = "#D7A4FF", Mist = "#806458", MistStrength = 0.8f };
                case "C1_04":
                    // Fault Line: grey stone under flat white light, gold glow out of the cracks.
                    return new LookSpec { GroundTint = "#D8D4CC", GroundTintLift = 1.2f, Light = "#F2EEE6", LightIntensity = 1.35f, DecorGlow = "#FFD27A", Mist = "#5A4C44", MistStrength = 0.8f };
                case "C1_05":
                    // Quartz Flats: pale blue noon over the pools, ice-blue quartz.
                    return new LookSpec { GroundTint = "#D4E4F8", GroundTintLift = 1.3f, Light = "#E8F4FF", LightIntensity = 1.45f, SunPitch = 55f, DecorGlow = "#A8D0FF", Mist = "#56789A", MistStrength = 0.8f };
                case "C1_06":
                    // Crysium Vein: violet-blue ground under cold light, the crystals burn cyan like the vein.
                    return new LookSpec { GroundTint = "#C8C0F0", GroundTintLift = 1.15f, Light = "#D6E6FF", DecorGlow = "#62E0FF", Mist = "#2C4C70", MistStrength = 1f };
                case "C1_07":
                    // Whistling Narrows: rose sandstone in a brighter low sun, coral glow.
                    return new LookSpec { GroundTint = "#F4D4C8", GroundTintLift = 1.5f, LightIntensity = 1.7f, DecorGlow = "#FF9C78", Mist = "#8A5A54", MistStrength = 0.8f };
                case "C1_09":
                    // Sparkfield: indigo storm ground, every crystal lit storm yellow.
                    return new LookSpec { GroundTint = "#D0D6FF", GroundTintLift = 1.1f, DecorGlow = "#FFE870", Mist = "#3A4470", MistStrength = 0.9f };
                default:
                    return new LookSpec();
            }
        }
    }
}
