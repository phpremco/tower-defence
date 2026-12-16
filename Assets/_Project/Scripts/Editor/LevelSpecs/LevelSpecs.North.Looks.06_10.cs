using Game.Balance;

namespace Game.Editor
{
    /// <summary>
    /// C3-B1: how Northern Crown's levels 6 to 10 look (see <see cref="NorthLook"/>, which falls through to these). Layers,
    /// coverage, props and landmarks are the art round's (rC3ART); every light was checked in the proof map that wears it
    /// (<see cref="NorthProofs"/>): a mean brightness of 50 to 75 in a still of the field.
    /// </summary>
    public static partial class LevelSpecs
    {
        private static LookSpec NorthLook06To10(string key, Cell landmark)
        {
            switch (key)
            {
                case "C3_06":
                    // Cairnfield: frozen tundra under a low gold sun, dark stacked stones.
                    return new LookSpec
                    {
                        Light = "#FFE6BD", SunPitch = 38f,
                        MossCoverage = FifthAlt, GroundLayer = "CairnTundra", AltLayer = "SlateBed", RoadLayer = "RoadFrost",
                        Props = new[] { "Boulder", "Rock", "DeadTree", "Boulder", "Reed", "Snowdrift" },
                        Landmark = NorthMark("Cairn kings", "CairnKings", landmark),
                    };
                case "C3_07":
                    // Blue Crevasse: hard blue ice, cold light from the side.
                    return new LookSpec
                    {
                        Light = "#CCEBFF", SunPitch = 50f,
                        MossCoverage = ThirdAlt, GroundLayer = "BlueIce", AltLayer = "ClearIce", RoadLayer = "RoadGully",
                        Props = new[] { "Spire", "IceShard", "Spire", "Rock", "Snowdrift", "IceShard" },
                        Landmark = NorthMark("Serac maw", "SeracMaw", landmark),
                    };
                case "C3_08":
                    // Weaver's Hollow: webbed snow in a violet haze; the green of the weavers is the only warm light.
                    return new LookSpec
                    {
                        Light = "#F0DBFF", SunPitch = 50f, GroundTint = "#C0BACE",
                        MossCoverage = FifthAlt, GroundLayer = "ThreadSnow", AltLayer = "SlateBed", RoadLayer = "RoadPeat",
                        Props = new[] { "Tendril", "DeadTree", "Mushroom", "Snowdrift", "Tendril", "Reed" },
                        Landmark = Glowing(NorthMark("The loom", "Loom", landmark), "#8A5CFF", 0.5f, 3.5f, 0f),
                    };
                case "C3_09":
                    // Veinway: dark rock, the veins and the pit carry the light.
                    return new LookSpec
                    {
                        Light = "#D9D9FF", SunPitch = 48f, LightIntensity = 1.2f, GroundTintLift = 1.3f,
                        MossCoverage = QuarterAlt, GroundLayer = "VeinRock", AltLayer = "SlateBed", RoadLayer = "RoadShale",
                        Props = new[] { "GlowTree", "Column", "Rock", "GlowTree", "Column", "Boulder" },
                        Landmark = Glowing(NorthMark("Vein pit", "VeinPit", landmark), "#FF4FC8", 0.6f, 4f, 1.8f),
                    };
                case "C3_10":
                    // Relay Nine: flat storm light over trampled snow and company plates.
                    return new LookSpec
                    {
                        Light = "#FFF5E6", SunPitch = 62f, LightIntensity = 1f, GroundTint = "#A2ACBC",
                        MossCoverage = FifthAlt, GroundLayer = "StormSnow", AltLayer = "Sastrugi", RoadLayer = "RoadPlate",
                        Props = new[] { "Snowdrift", "Scree", "Spike", "Scree", "Snowdrift", "Rock" },
                        AmbientDriftX = 0.8f,
                        Landmark = NorthMark("Relay mast", "RelayMast", landmark),
                    };
                default:
                    return NorthLook11To15(key, landmark);
            }
        }

        private static LandmarkSpec Glowing(LandmarkSpec landmark, string glow, float strength, float radius, float ring)
        {
            landmark.Glow = glow;
            landmark.GlowStrength = strength;
            landmark.GlowRadius = radius;
            landmark.GlowRing = ring;
            return landmark;
        }
    }
}
