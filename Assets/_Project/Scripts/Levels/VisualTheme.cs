using Game.Core;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>Look and sound of one level as data: palette, light, fog, bloom and ambience. Changing it needs no code.</summary>
    [CreateAssetMenu(menuName = "Game/Visual Theme", fileName = "VisualTheme")]
    public sealed class VisualTheme : ScriptableObject
    {
        [SerializeField] private Color _backgroundColor = new Color(0.04f, 0.05f, 0.08f);
        [SerializeField] private Color _groundColor = new Color(0.25f, 0.28f, 0.33f);

        [Tooltip("How much brighter than the continent's ground this level's ground reads, on a level whose theme wears an environment set: 1 is the set's own ground, 2 about one and a half times as bright (the painted tint has a ceiling).")]
        [SerializeField, Min(0.25f)] private float _groundLift = 1f;
        [Tooltip("S5: the hue of this level's ground against the continent's ground set (white: as the set is). Multiplied onto the ground and its patches, never onto road, rock face or units.")]
        [ColorUsage(false)] [SerializeField] private Color _groundTint = Color.white;
        [Tooltip("S5: the hue of this level's road against the continent's (white: as the set is).")]
        [ColorUsage(false)] [SerializeField] private Color _roadTint = Color.white;
        [Tooltip("S5: the glow of this level's decoration (crystals, spires, trees) in place of the hue baked into the set's materials; alpha zero keeps the set's own glow.")]
        [SerializeField] private Color _decorGlow = new Color(0f, 0f, 0f, 0f);
        [Tooltip("S5 M4e: decoration kinds that do not glow on this level (boulders whose baked rings would read as another level's hue).")]
        [SerializeField] private PropKind[] _plainProps = new PropKind[0];
        [Tooltip("S5: the wind on the floating motes, in units a second along x and z (snow that slants, dust that streams).")]
        [SerializeField] private Vector2 _ambientDrift = Vector2.zero;
        [SerializeField] private Color _pathColor = new Color(0.12f, 0.14f, 0.18f);
        [SerializeField] private Color _slotColor = new Color(0.2f, 0.38f, 0.6f);
        [SerializeField] private Color _baseColor = new Color(0.3f, 0.7f, 1f);

        [Header("Landscape")]
        [SerializeField] private Color _rockColor = new Color(0.3f, 0.3f, 0.34f);
        [SerializeField] private Color _accentColor = new Color(0.3f, 0.9f, 1f);
        [SerializeField] private Color _waterColor = new Color(0.1f, 0.4f, 0.55f);
        [SerializeField] private Color _lavaColor = new Color(1f, 0.45f, 0.1f);
        [SerializeField] private Color _sandColor = new Color(0.62f, 0.5f, 0.3f);
        [SerializeField] private Color _iceColor = new Color(0.75f, 0.9f, 1f);
        [SerializeField] private Color _bogColor = new Color(0.18f, 0.24f, 0.12f);

        /// <summary>The glow of the veins at the bottom of a rift.</summary>
        [SerializeField] private Color _riftColor = new Color(1f, 0.58f, 0.25f);

        /// <summary>The glow of the gates the enemies come through: hot red on most worlds, cold on the ice.</summary>
        [SerializeField] private Color _spawnColor = new Color(1f, 0.4f, 0.25f);
        [SerializeField] private Color _plantColor = new Color(0.2f, 0.5f, 0.35f);
        [SerializeField] private PropKind[] _propKinds = { PropKind.Rock, PropKind.Boulder, PropKind.Crystal, PropKind.Frond };
        [SerializeField] [Range(0f, 1f)] private float _veinStrength = 0.5f;
        [SerializeField] [Min(0f)] private float _ambientRate = 10f;
        [SerializeField] private float _ambientRise = 0.15f;

        [Header("Sound")]
        [SerializeField] private AmbienceKind _ambience = AmbienceKind.Wind;

        [Header("Light and atmosphere")]
        [SerializeField] private Color _lightColor = new Color(0.8f, 0.85f, 1f);
        [SerializeField] [Min(0f)] private float _lightIntensity = 1.1f;
        [SerializeField] private Color _fogColor = new Color(0.06f, 0.08f, 0.12f);
        [SerializeField] [Min(0f)] private float _fogDensity = 0.015f;
        [SerializeField] [Min(0f)] private float _bloomIntensity = 1.2f;

        [Header("Light rig")]
        [Tooltip("Height of the sun above the horizon. Lower suns throw longer shadows and model shapes better.")]
        [SerializeField] [Range(15f, 80f)] private float _sunPitch = 42f;
        [SerializeField] [Range(-180f, 180f)] private float _sunYaw = -35f;
        [Tooltip("A second, shadowless light from behind the field that lines the edges of every shape.")]
        [SerializeField] private Color _rimColor = new Color(0.35f, 0.85f, 1f);
        [SerializeField] [Min(0f)] private float _rimIntensity = 0.5f;
        [Tooltip("Colour of the light coming from above: ambient on upward faces and the reflection on shiny metal.")]
        [SerializeField] private Color _skyColor = new Color(0.35f, 0.45f, 0.65f);
        [Tooltip("The Blender sky (a lat-long cubemap) mirrored by metal and water; empty paints a small one from the colours above.")]
        [SerializeField] private Cubemap _skyCubemap;
        [SerializeField] private Cubemap _skyCubemapLow;
        [Tooltip("Reflection strength of the Blender sky (its report's exposure): the PNG stores the glow through a soft shoulder.")]
        [SerializeField] [Min(0f)] private float _skyExposure = 1.3f;

        [Header("Colour grading")]
        [SerializeField] [Range(-50f, 80f)] private float _contrast = 12f;
        [SerializeField] [Range(-50f, 80f)] private float _saturation = 8f;
        [SerializeField] private Color _shadowTint = new Color(0.9f, 0.95f, 1.1f);
        [SerializeField] private Color _highlightTint = new Color(1.05f, 1f, 0.95f);

        [Header("Imported models")]
        [Tooltip("The Blender colony base; empty keeps the procedural outpost.")]
        [SerializeField] private BaseArtDefinition _baseArt;
        [Tooltip("The Blender resource node (full, half and empty meshes); empty keeps the procedural crystal cluster.")]
        [SerializeField] private ModelArtDefinition _resourceNodeArt;
        [Tooltip("The continent's Blender environment (ground layers, kit, decor); empty keeps the procedural landscape.")]
        [SerializeField] private EnvironmentSet _environment;
        [Tooltip("The continent's pool surfaces (Game/Liquid per kind); empty keeps the painted liquid sheets.")]
        [SerializeField] private LiquidSet _liquids;
        [Tooltip("The ground mist sheets (Blender mist textures); empty keeps the painted mist.")]
        [SerializeField] private MistDefinition _mist;

        [Header("Decor clearance")]
        [Tooltip("Free ground kept round every structure (base, gates, entrances, mines, nests): no rock, plant, cliff or silhouette may reach into it.")]
        [SerializeField] [Min(0f)] private float _decorClearance = 0.5f;
        [SerializeField] private Color _clearedTint = new Color(0.16f, 0.13f, 0.2f);
        [SerializeField] [Range(0f, 1f)] private float _clearedDarkening = 0.35f;
        [SerializeField] [Range(0f, 1f)] private float _clearedCracks = 0.7f;
        [Tooltip("How brightly the cracks of cleared ground carry the level's glow (0 = dark cracks only). The lit rim round build ground stays.")]
        [SerializeField] [Range(0f, 2f)] private float _clearedCrackGlow = 0.85f;
        [Tooltip("Closed ground (cleared cells) is strewn with low broken rock: pieces per cell (3.4 is three, and a fourth on four cells in ten; 4 since round 88n, with more splinters, so it reads from the whole-map view). Zero leaves it bare.")]
        [SerializeField] [Range(0f, 6f)] private float _closedRubble = 4f;
        [Tooltip("The size of a piece of that rubble, smallest and largest, as a scale on the decoration's own size. Keep it low: it lies beside the road and must hide no creature.")]
        [SerializeField] private Vector2 _closedRubbleScale = new Vector2(0.45f, 0.85f);
        [Tooltip("Share of the pieces that are crystal splinters instead of rock.")]
        [SerializeField] [Range(0f, 1f)] private float _closedShards = 0.4f;
        [Tooltip("Second-line build cells are drawn as foundation plates in this colour (the colony's cool metal), so they stand out of the closed ground.")]
        [SerializeField] private Color _foundationColor = new Color(0.45f, 0.62f, 0.85f);
        [Tooltip("How far a plate's ground is blended to the foundation colour (0 = plain ground).")]
        [SerializeField] [Range(0f, 1f)] private float _foundationBlend = 0.8f;
        [Tooltip("How brightly a plate's frame glows (0 = no light).")]
        [SerializeField] [Range(0f, 2f)] private float _foundationGlow = 1.2f;
        [Tooltip("How far the procedural outpost reaches round its middle; an imported base measures its own model.")]
        [SerializeField] [Min(0.5f)] private float _baseFootprint = 3.7f;

        public float DecorClearance => _decorClearance;

        /// <summary>
        /// Round 88j: how cleared ground looks (open ground that holds no tower, <see cref="LevelDefinition.ClearedCells"/>):
        /// the tint it is washed with, how far it is darkened and how strongly its cracks show, so the player sees where
        /// he cannot build without trying.
        /// </summary>
        public Color ClearedTint => _clearedTint;
        public float ClearedDarkening => _clearedDarkening;
        public float ClearedCracks => _clearedCracks;

        /// <summary>
        /// Round 88m (Remco: the dark cracked ground "reads as flat floor"): closed ground is physically rough. Low
        /// broken rock, scree and crystal splinters lie on every cleared cell (<see cref="PropScatterBuilder"/>): how
        /// many pieces a cell, how large (smallest and largest) and what share of them are splinters. Looks only; the
        /// cells are closed by the level's data whatever lies on them.
        /// </summary>
        public float ClosedRubble => _closedRubble;
        public Vector2 ClosedRubbleScale => _closedRubbleScale;
        public float ClosedShards => _closedShards;

        /// <summary>
        /// Round 88k: the glow in the cracks of cleared ground (1.6 in round 88j, in code). Between the roads of Shard Ridge
        /// the lit cracks read as a circuit board and drowned the build pockets they surround: the cracks stay as dark
        /// lines with a faint glow, and the lit rim alone marks where build ground begins.
        /// </summary>
        public float ClearedCrackGlow => _clearedCrackGlow;

        /// <summary>
        /// Round 88l: the look of a second-line build cell (<see cref="LevelDefinition.SecondLineCells"/>). Thin pale
        /// outlines on dark ground did not read as "build here"; a plate in the colony's cool metal with a lit frame does.
        /// </summary>
        public Color FoundationColor => _foundationColor;
        public float FoundationBlend => _foundationBlend;
        public float FoundationGlow => _foundationGlow;
        public float BaseFootprint => _baseFootprint;
        public Color BackgroundColor => _backgroundColor;
        public Color GroundColor => _groundColor;

        /// <summary>The level's ground against the continent's (S5 round A): above 1 the same ground set reads brighter.</summary>
        public float GroundLift => Mathf.Max(0.25f, _groundLift);

        /// <summary>The hue of the level's ground against the continent's ground set (S5 look variety); white keeps the set's.</summary>
        public Color GroundTint => _groundTint;

        /// <summary>The hue of the level's road against the continent's; white keeps the set's.</summary>
        public Color RoadTint => _roadTint;

        /// <summary>True when the level's decoration glows in a colour of its own (<see cref="DecorGlow"/>).</summary>
        public bool HasDecorGlow => _decorGlow.a > 0f;

        /// <summary>True for a decoration kind that wears no glow on this level.</summary>
        public bool IsPlain(PropKind kind) => _plainProps != null && System.Array.IndexOf(_plainProps, kind) >= 0;

        /// <summary>The glow of the level's decoration, in place of the hue baked into the set's materials.</summary>
        public Color DecorGlow => _decorGlow;

        // Guards the hue against a decor glow of black.
        private const float MinGlowPeak = 0.01f;

        /// <summary>
        /// The colour a glowing piece of decor sheds on this level: its own on a level without a decor glow, else the
        /// level's hue at the piece's own strength. The piece's material, the light it casts, the pool under it, its
        /// sparks and its remains all read this, so a crystal that glows turquoise never lights the ground pink.
        /// </summary>
        public Color GlowFor(Color own)
        {
            if (!HasDecorGlow)
            {
                return own;
            }

            float scale = own.maxColorComponent / Mathf.Max(_decorGlow.maxColorComponent, MinGlowPeak);
            return new Color(_decorGlow.r * scale, _decorGlow.g * scale, _decorGlow.b * scale, own.a);
        }

        /// <summary>The wind on the floating motes, along x and z.</summary>
        public Vector2 AmbientDrift => _ambientDrift;
        public Color PathColor => _pathColor;
        public Color SlotColor => _slotColor;
        public Color BaseColor => _baseColor;
        public Color RockColor => _rockColor;

        /// <summary>The glow colour of the level's plants, crystals and veins in the ground.</summary>
        public Color AccentColor => _accentColor;

        public Color WaterColor => _waterColor;
        public Color LavaColor => _lavaColor;
        public Color SandColor => _sandColor;
        public Color IceColor => _iceColor;
        public Color BogColor => _bogColor;
        public Color RiftColor => _riftColor;
        public Color SpawnColor => _spawnColor;

        /// <summary>The colour of leaves, stalks and caps; the glow on them comes from the accent.</summary>
        public Color PlantColor => _plantColor;

        /// <summary>The decorations this level grows. A kind listed twice is scattered twice as often.</summary>
        public PropKind[] PropKinds => _propKinds;

        /// <summary>How strongly glowing veins show in the ground, from none to a full network.</summary>
        public float VeinStrength => _veinStrength;

        /// <summary>Floating motes per second (spores, embers, dust) and their vertical speed; negative falls.</summary>
        public float AmbientRate => _ambientRate;
        public float AmbientRise => _ambientRise;

        /// <summary>The looping background sound of the level.</summary>
        public AmbienceKind Ambience => _ambience;

        public Color LightColor => _lightColor;
        public float LightIntensity => _lightIntensity;
        public Color FogColor => _fogColor;
        public float FogDensity => _fogDensity;
        public float BloomIntensity => _bloomIntensity;
        public float SunPitch => _sunPitch;
        public float SunYaw => _sunYaw;
        public Color RimColor => _rimColor;
        public float RimIntensity => _rimIntensity;
        public Color SkyColor => _skyColor;
        public float SkyExposure => _skyExposure;

        /// <summary>The Blender sky for the quality profile, or null when the theme has none.</summary>
        public Cubemap SkyCubemapFor(bool low) => low && _skyCubemapLow != null ? _skyCubemapLow : _skyCubemap;
        public float Contrast => _contrast;
        public float Saturation => _saturation;
        public Color ShadowTint => _shadowTint;
        public Color HighlightTint => _highlightTint;
        public BaseArtDefinition BaseArt => _baseArt;
        public ModelArtDefinition ResourceNodeArt => _resourceNodeArt;
        public EnvironmentSet Environment => _environment;
        public LiquidSet Liquids => _liquids;
        public MistDefinition Mist => _mist;
    }
}



