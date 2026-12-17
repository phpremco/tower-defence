using Game.Balance;

namespace Game.Editor
{
    /// <summary>
    /// How Northern Crown's levels 11 to 15 look (draft C3-P3, art of round C3ART2; see <see cref="NorthLook"/>, which falls
    /// through to these). Ground layers, roads and landmarks are C3ART2's; the lights are the ones its renders used. The props
    /// are still the continent's first kit: the new decor of C3ART2 needs a second prop list per continent first.
    /// </summary>
    public static partial class LevelSpecs
    {
        private static LookSpec NorthLook11To15(string key, Cell landmark)
        {
            switch (key)
            {
                case "C3_11":
                    // Gale Shelf: rose sandstone swept clean by the wind, a drop with no floor, low warm light from the side.
                    return new LookSpec
                    {
                        Light = "#FFD6C2", SunPitch = 36f,
                        MossCoverage = FifthAlt, GroundLayer = "RoseShelf", AltLayer = "Sastrugi", RoadLayer = "RoadGale",
                        Props = new[] { "Spike", "Scree", "Rock", "Spike", "Snowdrift", "Scree" },
                        AmbientDriftX = 1.2f,
                        Landmark = NorthMark("Page stone", "PageStone", landmark),
                    };
                case "C3_12":
                    // Flockfall Basin: broad quiet sage frost trodden by thousands of claws, pale roosts.
                    return new LookSpec
                    {
                        Light = "#FAFFDB", SunPitch = 46f, LightIntensity = 0.95f,
                        MossCoverage = ThirdAlt, GroundLayer = "SageFrost", AltLayer = "LakeShingle", RoadLayer = "RoadShale",
                        Props = new[] { "Frond", "DeadTree", "Reed", "Boulder", "Frond", "Snowdrift" },
                        Landmark = NorthMark("Roost tree", "RoostTree", landmark),
                    };
                case "C3_13":
                    // Kiln Cracks: snow split by amber heat; amber on the ground is heat from here on.
                    return new LookSpec
                    {
                        Light = "#FFD9B8", SunPitch = 40f, LightIntensity = 1f,
                        MossCoverage = QuarterAlt, GroundLayer = "KilnSnow", AltLayer = "KilnAsh", RoadLayer = "RoadAsh",
                        Props = new[] { "Rock", "Column", "Boulder", "Rock", "Scree", "Column" },
                        Landmark = Glowing(NorthMark("Split kiln", "SplitKiln", landmark), "#FF8A2B", 0.8f, 4f, 0f),
                    };
                case "C3_14":
                    // Broken Ring: pale gold stone under a low clear sun, long shadows, little snow.
                    return new LookSpec
                    {
                        Light = "#FFE0A3", SunPitch = 33f,
                        MossCoverage = FifthAlt, GroundLayer = "RingStone", AltLayer = "SlateBed", RoadLayer = "RoadCobble",
                        Props = new[] { "Column", "Boulder", "Column", "Rock", "Reed", "Boulder" },
                        Landmark = NorthMark("Broken ring", "BrokenRing", landmark),
                    };
                case "C3_15":
                    // Black Ice Narrows: clear black ice between low shores, cold blue light.
                    return new LookSpec
                    {
                        Light = "#E6F2FF", SunPitch = 44f, LightIntensity = 1.2f,
                        MossCoverage = QuarterAlt, GroundLayer = "BlackIce", AltLayer = "Sastrugi", RoadLayer = "RoadRime",
                        Props = new[] { "IceShard", "Spire", "IceShard", "Snowdrift", "Rock", "Spire" },
                        Landmark = NorthMark("Ice jam", "IceJam", landmark),
                    };
                default:
                    return NorthLook16To20(key, landmark);
            }
        }
    }
}
