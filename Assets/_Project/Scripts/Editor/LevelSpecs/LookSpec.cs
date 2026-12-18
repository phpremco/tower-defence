namespace Game.Editor
{
    /// <summary>
    /// S5 draft (Tools/PlayTest/S5_look_variety.md): what sets a level's look apart, as pure data beside its tint name.
    /// Colours are hex strings ("#RRGGBB"; empty leaves the continent's value), so the spec stays free of engine types.
    /// Numbers are nullable: one the level does not write keeps the value of its tint (a look that only sets colours
    /// changes no sun, fog, bloom or grading).
    /// TODO(unity): ProjectGenerator reads this into the level's <c>Palette</c> (a <c>ContinentTints</c> entry under
    /// <see cref="CampaignLevelSpec.Tint"/>), the variant <c>EnvironmentSet</c> and <c>MistDefinition</c>; fields marked
    /// "small code" need the brief's section C first and are ignored until then.
    /// </summary>
    public sealed class LookSpec
    {
        // ---- Palette (brief A1): fields of ProjectGenerator.Palette by the same name.
        public string Background = string.Empty;
        public string Ground = string.Empty;
        public string Rock = string.Empty;
        public string Accent = string.Empty;
        public string Plant = string.Empty;

        /// <summary>The colour of the level's liquid (the palette's Water, Lava, Ice, Bog or Sand, by <see cref="LiquidElement"/>).</summary>
        public string Liquid = string.Empty;
        public string LiquidElement = string.Empty;
        public string Rift = string.Empty;
        public string Light = string.Empty;
        public float? LightIntensity;
        public float? SunPitch;
        public float? SunYaw;
        public string Sky = string.Empty;

        /// <summary>S5 M6: the sky the level wears in place of the continent's ("C1_Dusk", "C1_Night": the file Sky_&lt;name&gt;.png of the sky folder) and its exposure; empty keeps the theme's.</summary>
        public string SkyMap = string.Empty;
        public float SkyExposure = 1.3f;
        public string Rim = string.Empty;
        public string Fog = string.Empty;
        public float? FogDensity;
        public float? Bloom;
        public float? Vein;
        public float? GroundLift;

        // ---- Grading (brief A2); unset keeps the tint's.
        public float? Contrast;
        public float? Saturation;
        public string ShadowTint = string.Empty;
        public string HighlightTint = string.Empty;

        /// <summary>Six <c>PropKind</c> names, the level's decor family at least twice (brief A3).</summary>
        public string[] Props = new string[0];

        // ---- Ambient (brief A5): AmbienceKind name, particles per second, rise (negative falls: snow, ash).
        public string Ambience = string.Empty;
        public float? AmbientRate;
        public float? AmbientRise;

        /// <summary>Small code (brief C11): the wind's x and z drift of the ambient particles.</summary>
        public float AmbientDriftX;
        public float AmbientDriftZ;

        // ---- Generated variants (brief B6, B7).
        /// <summary>Moss amount of the variant EnvironmentSet (<c>_altCoverage</c>); negative keeps the continent's.</summary>
        public float MossCoverage = -1f;

        /// <summary>
        /// A tiling set of the continent's folder (S5 M2: "Glass", "Slate", "Basalt") worn by the level's variant set
        /// in place of the continent's ground layer; empty keeps the continent's.
        /// </summary>
        public string GroundLayer = string.Empty;

        /// <summary>As <see cref="GroundLayer"/> for the second layer: the moss patches and the tops of raised ground.</summary>
        public string AltLayer = string.Empty;

        /// <summary>
        /// S5 M4e: as <see cref="GroundLayer"/> for the road (Basalt Gate's flagstones in place of the continent's
        /// cobble); empty keeps the continent's.
        /// </summary>
        public string RoadLayer = string.Empty;

        /// <summary>
        /// S5 M4e: the road's tint times this. A dark layer worn as the road must still read against the ground, and a
        /// hex colour cannot lift it.
        /// </summary>
        public float RoadLift = 1f;

        /// <summary>
        /// S5 M8d: the ground's tint times this, as <see cref="RoadLift"/> for the road. <see cref="GroundLift"/> stops
        /// helping once the painting's tint reaches the shader's cap (2.2); this doesn't.
        /// </summary>
        public float GroundTintLift = 1f;

        /// <summary>Silhouette names the variant set keeps ("Mesa", "Ridge"); null keeps the continent's three, empty has none.</summary>
        public string[] Silhouettes;

        /// <summary>The mist variant's colour; "none" for a level without mist, empty for the continent's.</summary>
        public string Mist = string.Empty;

        /// <summary>S5 M4: the mist variant's layers at this share of the continent's alpha (a squall's white sheets hid the road at 1).</summary>
        public float MistStrength = 1f;

        // ---- Small code (brief C8, C9).
        public string GroundTint = string.Empty;
        public string RoadTint = string.Empty;
        public string DecorGlow = string.Empty;

        /// <summary>S5 M4e: <c>PropKind</c> names that do not glow on this level (VisualTheme.IsPlain).</summary>
        public string[] PlainProps = new string[0];

        /// <summary>Small code (brief C10): the level's landmark, or null.</summary>
        public LandmarkSpec Landmark;

        /// <summary>Round ART: the level's hand-placed dressing, written onto its environment variant (view only); none: no dressing.</summary>
        public SetPieceSpec[] SetPieces = new SetPieceSpec[0];
    }
}
