using System.Collections.Generic;
using Game.Core;
using Game.Levels;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// The tints of a continent's palette as a table (S5 round A; they were a switch in <c>ContinentPalette</c>): each
    /// level names one in its spec (<see cref="CampaignLevelSpec.Tint"/>) and the tint changes what sets that level
    /// apart from the continent's base palette. A level whose tint is not listed wears the base palette. The six tints
    /// of levels 1 to 6 are the values the switch held.
    /// </summary>
    public static partial class ProjectGenerator
    {
        private delegate void Tint(ref Palette palette);

        private static readonly Dictionary<string, Tint> ContinentTints = new Dictionary<string, Tint>
        {
            {
                "Wood", (ref Palette p) =>
                {
                    p.Ground = new Color(0.12f, 0.17f, 0.18f);
                    p.Accent = new Color(0.4f, 0.95f, 0.85f);
                    p.Plant = new Color(0.2f, 0.5f, 0.44f);
                    p.Props = new[] { PropKind.Frond, PropKind.GlowTree, PropKind.Crystal, PropKind.Frond, PropKind.Rock, PropKind.Mushroom };
                    p.Ambience = AmbienceKind.Forest;
                    p.AmbientRate = 18f;
                }
            },
            {
                "Sand", (ref Palette p) =>
                {
                    p.Ground = new Color(0.2f, 0.18f, 0.2f);
                    p.Sand = new Color(0.62f, 0.55f, 0.44f);
                    p.Accent = new Color(0.9f, 0.78f, 1f);
                    p.Rock = new Color(0.44f, 0.4f, 0.42f);
                    p.Props = new[] { PropKind.Rock, PropKind.Boulder, PropKind.Crystal, PropKind.Spire, PropKind.Rock, PropKind.Boulder };
                }
            },
            {
                "Water", (ref Palette p) =>
                {
                    p.Ground = new Color(0.13f, 0.16f, 0.23f);
                    p.Water = new Color(0.06f, 0.42f, 0.66f);
                    p.Accent = new Color(0.4f, 0.8f, 1f);
                    p.Plant = new Color(0.24f, 0.44f, 0.5f);
                    p.Props = new[] { PropKind.Frond, PropKind.Rock, PropKind.Crystal, PropKind.Reed, PropKind.Boulder, PropKind.Frond };
                }
            },
            {
                "Stone", (ref Palette p) =>
                {
                    // Grey-ochre basalt cut by amber rifts: the warmest of the plains without turning into lava.
                    p.Ground = new Color(0.17f, 0.16f, 0.17f);
                    p.Rock = new Color(0.42f, 0.38f, 0.36f);
                    p.Accent = new Color(1f, 0.7f, 0.45f);
                    p.Rift = new Color(1f, 0.6f, 0.28f);
                    p.Vein = 0.65f;
                    p.Props = new[] { PropKind.Boulder, PropKind.Rock, PropKind.Scree, PropKind.Crystal, PropKind.Boulder, PropKind.Spire };
                }
            },
            {
                "Vein", (ref Palette p) =>
                {
                    // The Crysium vein: bright crystal light running through the ground, more bloom, cyan and violet.
                    p.Ground = new Color(0.12f, 0.12f, 0.2f);
                    p.Accent = new Color(0.55f, 0.9f, 1f);
                    p.Vein = 0.7f;
                    p.Bloom = 1.6f;
                    p.Props = new[] { PropKind.Crystal, PropKind.Spire, PropKind.Crystal, PropKind.Rock, PropKind.Crystal, PropKind.Boulder };
                    p.AmbientRate = 16f;
                }
            },
            {
                "Fire", (ref Palette p) =>
                {
                    p.Ground = new Color(0.17f, 0.13f, 0.16f);
                    p.Accent = new Color(1f, 0.6f, 0.4f);
                    p.Rock = new Color(0.36f, 0.3f, 0.34f);
                    p.Bloom = 1.6f;
                    p.Vein = 0.75f;
                    p.Props = new[] { PropKind.Crystal, PropKind.Spike, PropKind.Rock, PropKind.Crystal, PropKind.Boulder, PropKind.Spire };
                    p.Ambience = AmbienceKind.Lava;
                    p.AmbientRate = 20f;
                    p.AmbientRise = 0.4f;
                }
            },
            {
                // Whistling Narrows (S5): a canyon of rust-violet rock under pale dust, lit low from the side so the
                // walls throw long shadows, with dust streaming on the wind.
                "Canyon", (ref Palette p) =>
                {
                    p.Background = new Color(0.05f, 0.03f, 0.05f);
                    p.Ground = new Color(0.23f, 0.15f, 0.18f);
                    p.GroundLift = 1.25f;
                    p.Rock = new Color(0.52f, 0.33f, 0.36f);
                    p.Sand = new Color(0.68f, 0.58f, 0.52f);
                    p.Accent = new Color(0.86f, 0.62f, 0.96f);
                    p.Rift = new Color(1f, 0.5f, 0.3f);
                    p.Light = new Color(1f, 0.9f, 0.8f);
                    p.LightIntensity = 1.35f;
                    p.SunPitch = 26f;
                    p.SunYaw = -68f;
                    p.Sky = new Color(0.4f, 0.3f, 0.4f);
                    p.Fog = new Color(0.1f, 0.06f, 0.08f);
                    p.FogDensity = 0.014f;
                    p.Vein = 0.35f;
                    p.Plant = new Color(0.42f, 0.3f, 0.36f);
                    p.Props = new[] { PropKind.Boulder, PropKind.Spire, PropKind.Scree, PropKind.Rock, PropKind.Spire, PropKind.Boulder };
                    p.Ambience = AmbienceKind.Wind;
                    p.AmbientRate = 24f;
                    p.AmbientRise = 0.05f;
                }
            },
            {
                // Prism Causeway (S5): near-black water round islands of white-violet glass, the brightest bloom of
                // the continent so far.
                "Prism", (ref Palette p) =>
                {
                    p.Background = new Color(0.01f, 0.01f, 0.03f);
                    p.Ground = new Color(0.34f, 0.33f, 0.47f);
                    p.GroundLift = 2.2f;
                    p.Rock = new Color(0.62f, 0.62f, 0.8f);
                    p.Accent = new Color(0.86f, 0.8f, 1f);
                    p.Water = new Color(0.03f, 0.04f, 0.13f);
                    p.Light = new Color(0.9f, 0.92f, 1f);
                    p.LightIntensity = 1.7f;
                    p.Sky = new Color(0.3f, 0.3f, 0.5f);
                    p.Fog = new Color(0.02f, 0.02f, 0.06f);
                    p.Bloom = 1.9f;
                    p.Vein = 0.8f;
                    p.Plant = new Color(0.5f, 0.5f, 0.76f);
                    p.Props = new[] { PropKind.Crystal, PropKind.Spire, PropKind.Crystal, PropKind.Rock, PropKind.Crystal, PropKind.Spire };
                    p.AmbientRate = 14f;
                }
            },
            {
                // Sparkfield (S5): indigo ground under a standing storm, lit electric white-yellow from high up, with
                // crystal pylons for props and the air full of drifting sparks.
                "Storm", (ref Palette p) =>
                {
                    p.Background = new Color(0.02f, 0.02f, 0.07f);
                    p.Ground = new Color(0.1f, 0.12f, 0.34f);
                    p.GroundLift = 1.35f;
                    p.Rock = new Color(0.34f, 0.34f, 0.58f);
                    p.Accent = new Color(1f, 0.95f, 0.62f);
                    p.Light = new Color(0.96f, 0.96f, 0.84f);
                    p.LightIntensity = 1.3f;
                    p.SunPitch = 58f;
                    p.SunYaw = 24f;
                    p.Sky = new Color(0.26f, 0.26f, 0.52f);
                    p.Rim = new Color(1f, 0.96f, 0.7f);
                    p.Fog = new Color(0.05f, 0.05f, 0.14f);
                    p.FogDensity = 0.012f;
                    p.Bloom = 1.7f;
                    p.Vein = 0.9f;
                    p.Plant = new Color(0.36f, 0.34f, 0.62f);
                    p.Props = new[] { PropKind.Spire, PropKind.Crystal, PropKind.Spire, PropKind.Rock, PropKind.Crystal, PropKind.Spire };
                    p.Ambience = AmbienceKind.Wind;
                    p.AmbientRate = 26f;
                    p.AmbientRise = 0.5f;
                }
            },
            {
                // Thousand Steps (S5): slate-blue steps under a cold white light from high in the north, long hard
                // shadows down the terraces and cyan in every crystal.
                "Terrace", (ref Palette p) =>
                {
                    p.Background = new Color(0.03f, 0.04f, 0.06f);
                    p.Ground = new Color(0.2f, 0.25f, 0.33f);
                    p.GroundLift = 1.35f;
                    p.Rock = new Color(0.42f, 0.5f, 0.6f);
                    p.Accent = new Color(0.45f, 0.95f, 1f);
                    p.Rift = new Color(1f, 0.62f, 0.3f);
                    p.Light = new Color(0.92f, 0.96f, 1f);
                    p.LightIntensity = 1.5f;
                    p.SunPitch = 40f;
                    p.SunYaw = 18f;
                    p.Sky = new Color(0.36f, 0.44f, 0.56f);
                    p.Fog = new Color(0.06f, 0.08f, 0.11f);
                    p.FogDensity = 0.012f;
                    p.Vein = 0.5f;
                    p.Plant = new Color(0.3f, 0.44f, 0.5f);
                    p.Props = new[] { PropKind.Boulder, PropKind.Rock, PropKind.Scree, PropKind.Crystal, PropKind.Boulder, PropKind.Spire };
                    p.Ambience = AmbienceKind.Wind;
                    p.AmbientRate = 12f;
                }
            },

            // Ashen Reach (C2-F8a): the continent's four looks. Smoke-grey night over pale ash, pale dunes, cinder and
            // black glass; ember is the accent, never the ground, so the continent does not read as Crystal Plains' lava
            // shelf (C1_17, C1_18). The ground layers (LevelSpecs.AshenLook) carry most of the value; the tints set the
            // light, the painting's neutral, the props and the air.
            {
                "Ash", (ref Palette p) =>
                {
                    p.Background = new Color(0.05f, 0.04f, 0.035f);
                    p.Ground = new Color(0.34f, 0.32f, 0.3f);
                    p.Rock = new Color(0.22f, 0.2f, 0.19f);
                    p.Accent = new Color(1f, 0.56f, 0.24f);
                    p.Rift = new Color(1f, 0.5f, 0.2f);
                    p.Sand = new Color(0.55f, 0.5f, 0.44f);
                    p.Light = new Color(0.98f, 0.95f, 0.92f);
                    p.LightIntensity = 1.3f;
                    p.SunPitch = 46f;
                    p.SunYaw = -40f;
                    p.Sky = new Color(0.33f, 0.31f, 0.3f);
                    p.Rim = new Color(1f, 0.74f, 0.5f);
                    p.Fog = new Color(0.1f, 0.09f, 0.085f);
                    p.FogDensity = 0.008f;
                    p.Bloom = 1.2f;
                    p.Vein = 0.35f;
                    p.Plant = new Color(0.3f, 0.27f, 0.25f);
                    p.Contrast = 10f;
                    p.Saturation = -8f;
                    p.Props = new[] { PropKind.Column, PropKind.Snowdrift, PropKind.Rock, PropKind.Column, PropKind.Scree, PropKind.DeadTree };
                    p.Ambience = AmbienceKind.Wind;
                    p.AmbientRate = 16f;
                    p.AmbientRise = -0.12f;
                }
            },
            {
                "Dune", (ref Palette p) =>
                {
                    p.Background = new Color(0.04f, 0.04f, 0.045f);
                    p.Ground = new Color(0.4f, 0.37f, 0.33f);
                    p.Rock = new Color(0.16f, 0.15f, 0.16f);
                    p.Accent = new Color(1f, 0.82f, 0.55f);
                    p.Rift = new Color(1f, 0.62f, 0.3f);
                    p.Sand = new Color(0.62f, 0.57f, 0.5f);
                    p.Light = new Color(0.95f, 0.96f, 1f);
                    p.LightIntensity = 1.35f;
                    p.SunPitch = 34f;
                    p.SunYaw = -62f;
                    p.Sky = new Color(0.4f, 0.4f, 0.44f);
                    p.Rim = new Color(0.86f, 0.9f, 1f);
                    p.Fog = new Color(0.1f, 0.095f, 0.09f);
                    p.FogDensity = 0.009f;
                    p.Bloom = 1.1f;
                    p.Vein = 0.25f;
                    p.Plant = new Color(0.34f, 0.31f, 0.28f);
                    p.Contrast = 10f;
                    p.Saturation = -8f;
                    p.Props = new[] { PropKind.Snowdrift, PropKind.Crystal, PropKind.Spike, PropKind.Snowdrift, PropKind.Spire, PropKind.Spike };
                    p.Ambience = AmbienceKind.Wind;
                    p.AmbientRate = 22f;
                    p.AmbientRise = 0.02f;
                }
            },
            {
                "Cinder", (ref Palette p) =>
                {
                    p.Background = new Color(0.045f, 0.03f, 0.03f);
                    p.Ground = new Color(0.15f, 0.12f, 0.13f);
                    p.GroundLift = 1.3f;
                    p.Rock = new Color(0.22f, 0.18f, 0.19f);
                    p.Accent = new Color(1f, 0.5f, 0.2f);
                    p.Rift = new Color(1f, 0.48f, 0.18f);
                    p.Sand = new Color(0.46f, 0.36f, 0.3f);
                    p.Light = new Color(0.97f, 0.92f, 0.92f);
                    p.LightIntensity = 1.45f;
                    p.SunPitch = 40f;
                    p.SunYaw = -28f;
                    p.Sky = new Color(0.3f, 0.27f, 0.31f);
                    p.Rim = new Color(1f, 0.66f, 0.42f);
                    p.Fog = new Color(0.085f, 0.065f, 0.075f);
                    p.FogDensity = 0.009f;
                    p.Bloom = 1.35f;
                    p.Vein = 0.5f;
                    p.Plant = new Color(0.3f, 0.22f, 0.2f);
                    p.Contrast = 10f;
                    p.Saturation = -6f;
                    p.Props = new[] { PropKind.Scree, PropKind.Rock, PropKind.Column, PropKind.Scree, PropKind.Boulder, PropKind.Frond };
                    p.Ambience = AmbienceKind.Wind;
                    p.AmbientRate = 18f;
                    p.AmbientRise = 0.35f;
                }
            },
            {
                // Northern Crown (C3-F0): blue-white snow under a low pale sun, dark slate roads, clear blue ice. The snow is
                // kept well under white, so pale creatures, our blue guns and the health bars stand out on it.
                "Snow", (ref Palette p) =>
                {
                    p.Background = new Color(0.07f, 0.09f, 0.12f);
                    p.Ground = new Color(0.5f, 0.56f, 0.64f);
                    p.GroundLift = 1.8f;
                    p.Rock = new Color(0.3f, 0.34f, 0.4f);
                    p.Accent = new Color(0.62f, 0.86f, 1f);
                    p.Rift = new Color(0.45f, 0.8f, 1f);
                    p.Light = new Color(0.9f, 0.95f, 1f);
                    p.LightIntensity = 1.45f;
                    p.SunPitch = 34f;
                    p.SunYaw = 150f;
                    p.Sky = new Color(0.42f, 0.48f, 0.56f);
                    p.Rim = new Color(0.86f, 0.94f, 1f);
                    p.Fog = new Color(0.3f, 0.36f, 0.44f);
                    p.FogDensity = 0.012f;
                    p.Bloom = 1.25f;
                    p.Vein = 0.2f;
                    p.Plant = new Color(0.4f, 0.52f, 0.6f);
                    p.Contrast = 6f;
                    p.Saturation = -8f;
                    p.Props = new[] { PropKind.Snowdrift, PropKind.IceShard, PropKind.Boulder, PropKind.Frond, PropKind.Rock, PropKind.Scree };
                    p.Ambience = AmbienceKind.Blizzard;
                    p.AmbientRate = 18f;
                    p.AmbientRise = -0.3f;
                }
            },
            {
                "Obsidian", (ref Palette p) =>
                {
                    p.Background = new Color(0.03f, 0.028f, 0.035f);
                    p.Ground = new Color(0.1f, 0.095f, 0.11f);
                    p.GroundLift = 1.6f;
                    p.Rock = new Color(0.12f, 0.11f, 0.13f);
                    p.Accent = new Color(1f, 0.62f, 0.28f);
                    p.Rift = new Color(1f, 0.55f, 0.22f);
                    p.Lava = new Color(1f, 0.5f, 0.16f);
                    p.Light = new Color(0.92f, 0.93f, 1f);
                    p.LightIntensity = 1.5f;
                    p.SunPitch = 52f;
                    p.SunYaw = -30f;
                    p.Sky = new Color(0.34f, 0.33f, 0.4f);
                    p.Rim = new Color(1f, 0.7f, 0.45f);
                    p.Fog = new Color(0.09f, 0.085f, 0.1f);
                    p.FogDensity = 0.009f;
                    p.Bloom = 1.5f;
                    p.Vein = 0.55f;
                    p.Plant = new Color(0.22f, 0.21f, 0.24f);
                    p.Contrast = 9f;
                    p.Props = new[] { PropKind.Spike, PropKind.IceShard, PropKind.Rock, PropKind.Spike, PropKind.Scree, PropKind.Spire };
                    p.Ambience = AmbienceKind.Lava;
                    p.AmbientRate = 20f;
                    p.AmbientRise = 0.6f;
                }
            },
        };
    }
}
