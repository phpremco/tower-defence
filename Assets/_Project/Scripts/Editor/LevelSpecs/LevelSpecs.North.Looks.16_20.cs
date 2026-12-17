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
                    };
                case "C3_18":
                    // Crown Stair: grey-blue flagstones in low gold light, mist only in the dips between the steps.
                    return new LookSpec
                    {
                        Light = "#FFE6C7", SunPitch = 34f, LightIntensity = 1.08f, Mist = "#7C86A0", MistStrength = 0.7f,
                        MossCoverage = 0.52f, GroundLayer = "StairStone", AltLayer = "SlateBed", RoadLayer = "RoadStair",
                        Props = new[] { "Column", "Scree", "Rock", "Column", "Snowdrift", "Boulder" },
                        Landmark = NorthMark("Crown stair", "CrownStair", landmark),
                    };
                case "C3_19":
                    // Three Gates: iron-dark silt and rust mist, warm pink light; war stakes and wreck round the old gates.
                    return new LookSpec
                    {
                        Light = "#FFE6DB", SunPitch = 42f, LightIntensity = 1.6f, Mist = "#6B4C49", MistStrength = 0.75f,
                        MossCoverage = QuarterAlt, GroundLayer = "IronSilt", AltLayer = "SlateBed", RoadLayer = "RoadRime",
                        Props = new[] { "Spike", "Rock", "Column", "Scree", "Spike", "Boulder" },
                        Landmark = NorthMark("Three gates", "ThreeGates", landmark),
                    };
                default:
                    // Warden's Lake: green-grey mist low over the lake ice, jade light in the split seal on the shore.
                    return new LookSpec
                    {
                        Light = "#D6F7FF", SunPitch = 46f, LightIntensity = 1.85f, Mist = "#5F7D7C", MistStrength = 1f,
                        MossCoverage = ThirdAlt, GroundLayer = "LakeShingle", AltLayer = "WardenIce", RoadLayer = "RoadWarden",
                        Props = new[] { "IceShard", "Spire", "Boulder", "IceShard", "Crystal", "Rock" },
                        Landmark = Glowing(NorthMark("Seal lid", "SealLid", landmark), "#52F0CF", 0.4f, 3.5f, 0f),
                    };
            }
        }
    }
}
