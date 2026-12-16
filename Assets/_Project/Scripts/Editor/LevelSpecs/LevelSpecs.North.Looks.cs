using Game.Balance;

namespace Game.Editor
{
    /// <summary>
    /// C3-A2: how Northern Crown's levels 1 to 5 look, by level key, for their specs to take (the twin of
    /// <see cref="AshenLook"/>). Layers, coverage and landmarks are the art round's (rC3ART); level 1's light was checked in
    /// the proof map (<see cref="NorthProof"/>), the light of 2 to 5 is the art round's render light and not checked in game.
    /// </summary>
    public static partial class LevelSpecs
    {
        // The painter lays the alt layer where its noise is above MossCoverage, so a higher number is less of it. Measured
        // share of the ground at each: what the art round rendered, in the painter's numbers.
        private const float FifthAlt = 0.5f;
        private const float QuarterAlt = 0.48f;
        private const float ThirdAlt = 0.46f;

        public static LookSpec NorthLook(string key, Cell landmark)
        {
            switch (key)
            {
                case "C3_01":
                    // Rimefall Landing: an open snow field under a low warm sun, a dark frosted road and the frozen fall.
                    return new LookSpec
                    {
                        // Full white snow swallowed the build cells, the money and the drone prices; toned to dusk snow they read.
                        Light = "#FFE3C0", SunPitch = 34f, GroundTint = "#9CAAC2",
                        MossCoverage = FifthAlt, GroundLayer = "SnowField", AltLayer = "Sastrugi", RoadLayer = "RoadFrost",
                        Props = new[] { "Snowdrift", "Rock", "IceShard", "Spike", "Boulder", "Frond" },
                        AmbientDriftX = 0.35f,
                        Landmark = NorthMark("Frozen fall", "FrozenFall", landmark),
                    };
                case "C3_02":
                    return new LookSpec
                    {
                        Light = "#DCEBFF", SunPitch = 44f,
                        MossCoverage = ThirdAlt, GroundLayer = "GullySnow", AltLayer = "SlateBed", RoadLayer = "RoadGully",
                        Props = new[] { "Snowdrift", "Rock", "Column", "Snowdrift", "DeadTree", "Boulder" },
                        Landmark = NorthMark("Snow ribs", "SnowRibs", landmark),
                    };
                case "C3_03":
                    return new LookSpec
                    {
                        Light = "#FFF2E0", SunPitch = 48f, RoadLift = 1.7f,
                        MossCoverage = ThirdAlt, GroundLayer = "FloeIce", AltLayer = "ClearIce", RoadLayer = "RoadIce",
                        Props = new[] { "IceShard", "IceShard", "Crystal", "Frond", "Snowdrift", "Rock" },
                        Landmark = NorthMark("Glass spire", "GlassSpire", landmark),
                    };
                case "C3_04":
                    return new LookSpec
                    {
                        Light = "#F0F2FF", SunPitch = 60f, LightIntensity = 1.05f, GroundTint = "#FFE0E6", GroundTintLift = 1.1f,
                        MossCoverage = QuarterAlt, GroundLayer = "Sastrugi", AltLayer = "ClearIce", RoadLayer = "RoadFrost",
                        Props = new[] { "Spike", "Snowdrift", "Spike", "Rock", "IceShard", "Frond" },
                        AmbientDriftX = 0.8f,
                        Landmark = NorthMark("Wind arch", "WindArch", landmark),
                    };
                case "C3_05":
                    return new LookSpec
                    {
                        Light = "#FFE6D6", SunPitch = 46f, LightIntensity = 1.45f, GroundTintLift = 1.4f,
                        MossCoverage = ThirdAlt, GroundLayer = "SlateBed", AltLayer = "GullySnow", RoadLayer = "RoadScree",
                        Props = new[] { "Column", "Rock", "Boulder", "DeadTree", "Snowdrift", "Column" },
                        Landmark = NorthMark("Twin fang", "TwinFang", landmark),
                    };
                default:
                    return NorthLook06To10(key, landmark);
            }
        }

        private static LandmarkSpec NorthMark(string name, string mesh, Cell cell) =>
            new LandmarkSpec { Name = name, Mesh = "North_Landmark_" + mesh, Cell = cell, Scale = 1f, ClearCells = 2.5f };
    }
}
