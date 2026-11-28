using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Core
{
    /// <summary>
    /// Soft pools and sheets of light that are added over whatever is below: a radial glow on the ground under a
    /// crystal, the shimmer of an energy field. Textures and meshes are generated once and shared.
    /// </summary>
    public static class GlowDecal
    {
        private const int TextureSize = 64;
        private const int ScanlineSize = 64;
        private const float DecalHeight = 0.035f;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");

        private static Texture2D _radial;
        private static Material _strikeMark;
        private static Material _shockFront;
        private static Material _fissure;
        private static Texture2D _scanlines;
        private static Texture2D _blade;
        private static Mesh _quad;
        private static readonly Dictionary<Color, Material> RadialMaterials = new Dictionary<Color, Material>();
        private const int RingSegments = 48;
        private const int RingHoleSteps = 20;
        private const float MaxRingHole = 0.95f;
        private const float MinRingRadius = 0.001f;
        private static readonly Dictionary<Color, Material> RingMaterials = new Dictionary<Color, Material>();
        private static readonly Dictionary<int, Mesh> Annuli = new Dictionary<int, Mesh>();

        /// <summary>A pool of light on the ground, strongest in the middle and gone at the edge.</summary>
        public static GameObject PlacePool(Transform parent, Color colour, float radius, float height = DecalHeight)
        {
            MarkerArt art = MarkerArt.Active;
            MeshRenderer painted = art != null ? art.Place(MarkerKind.GlowPool, parent, "GlowPool") : null;
            if (painted != null)
            {
                // The painted pool lies flat already (README round 25b): scale = diameter.
                painted.transform.localPosition = new Vector3(0f, height, 0f);
                painted.transform.localScale = new Vector3(radius * 2f, 1f, radius * 2f);
                painted.sharedMaterial = RadialMaterial(colour);
                return painted.gameObject;
            }

            var go = new GameObject("GlowPool");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, height, 0f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = Quad();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = RadialMaterial(colour);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        /// <summary>
        /// A ring of light flat on the ground (the lit rim of a hole): dark at <paramref name="inner"/> and at
        /// <paramref name="outer"/>, strongest halfway. The annulus is cut across the radial texture, so its glow
        /// falls off to both edges as a pool's does to one.
        /// </summary>
        public static GameObject PlaceRing(Transform parent, Color colour, float inner, float outer, float height = DecalHeight)
        {
            var go = new GameObject("GlowRing");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, height, 0f);
            go.transform.localScale = new Vector3(outer, 1f, outer);
            go.AddComponent<MeshFilter>().sharedMesh = Annulus(Mathf.Clamp(inner / Mathf.Max(outer, MinRingRadius), 0f, MaxRingHole));
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = RingMaterial(colour);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private static Material RingMaterial(Color colour)
        {
            if (!RingMaterials.TryGetValue(colour, out Material material) || material == null)
            {
                material = Additive(Radial(), colour);
                RingMaterials[colour] = material;
            }

            return material;
        }

        // A flat ring of outer radius 1 with a hole of the given share, facing up. Across the ring the texture runs from
        // its edge (dark) through its middle (bright) to the opposite edge.
        private static Mesh Annulus(float hole)
        {
            int key = Mathf.RoundToInt(hole * RingHoleSteps);
            if (Annuli.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            hole = key / (float)RingHoleSteps;
            float[] radii = { hole, (hole + 1f) * 0.5f, 1f };
            var vertices = new Vector3[(RingSegments + 1) * radii.Length];
            var uv = new Vector2[vertices.Length];
            var normals = new Vector3[vertices.Length];
            var triangles = new int[RingSegments * (radii.Length - 1) * 6];
            int t = 0;
            for (int s = 0; s <= RingSegments; s++)
            {
                float angle = s / (float)RingSegments * Mathf.PI * 2f;
                for (int r = 0; r < radii.Length; r++)
                {
                    int i = s * radii.Length + r;
                    vertices[i] = new Vector3(Mathf.Cos(angle) * radii[r], 0f, Mathf.Sin(angle) * radii[r]);
                    uv[i] = new Vector2(0.5f, r / (radii.Length - 1f));
                    normals[i] = Vector3.up;
                    if (s < RingSegments && r < radii.Length - 1)
                    {
                        // Wound to face up: the camera only ever looks down on it.
                        int next = i + radii.Length;
                        triangles[t++] = i;
                        triangles[t++] = next;
                        triangles[t++] = i + 1;
                        triangles[t++] = next;
                        triangles[t++] = next + 1;
                        triangles[t++] = i + 1;
                    }
                }
            }

            var mesh = new Mesh { name = "GlowRing", vertices = vertices, uv = uv, normals = normals, triangles = triangles };
            mesh.RecalculateBounds();
            Annuli[key] = mesh;
            return mesh;
        }

        /// <summary>An additive material that fades out towards the edge of its quad.</summary>
        public static Material RadialMaterial(Color colour)
        {
            if (RadialMaterials.TryGetValue(colour, out Material cached) && cached != null)
            {
                return cached;
            }

            Material material = Painted(MarkerKind.GlowPool, colour) ?? Additive(Radial(), colour);
            RadialMaterials[colour] = material;
            return material;
        }

        /// <summary>
        /// An additive glow for a blade mesh whose UV x runs from the core (0) to the rim (1) and UV y from the base (0) to
        /// the tip (1): bright along the core, soft at the edge, fading out at both ends.
        /// </summary>
        public static Material BladeMaterial(Color colour) => Painted(MarkerKind.GlowBlade, colour) ?? Additive(Blade(), colour);

        /// <summary>An additive material with horizontal lines, for energy fields; scroll its texture to animate it.</summary>
        public static Material ScanlineMaterial(Color colour) => Painted(MarkerKind.EnergyField, colour) ?? Additive(Scanlines(), colour);

        /// <summary>Recolours a material from this class (painted or fallback) without knowing which it is.</summary>
        public static void SetColour(Material material, Color colour)
        {
            material.SetColor(EmissionColorId, colour);
            material.SetColor(MarkerArt.Tint, colour);
        }

        /// <summary>Moves the texture of a material from this class along, to animate a field or a streak.</summary>
        public static void SetScroll(Material material, Vector2 offset)
        {
            if (material.HasProperty(MainTexId))
            {
                material.SetTextureOffset(MainTexId, offset);
                return;
            }

            material.SetTextureOffset(BaseMapId, offset);
            material.SetTextureOffset(EmissionMapId, offset);
        }

        // README round 25b: the painted channel pack in a tinted copy of the marker material, or null without the art.
        private static Material Painted(MarkerKind kind, Color colour)
        {
            MarkerArt art = MarkerArt.Active;
            Material shared = art != null ? art.Material(kind) : null;
            if (shared == null)
            {
                return null;
            }

            var material = new Material(shared);
            material.SetColor(MarkerArt.Tint, colour);
            return material;
        }

        public static Mesh Quad()
        {
            if (_quad != null)
            {
                return _quad;
            }

            _quad = new Mesh { name = "GlowQuad" };
            _quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f) };
            _quad.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            _quad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            _quad.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 };
            _quad.RecalculateBounds();
            return _quad;
        }

        /// <summary>The shader of every additive card: the texture in the emission colour, fog only dims it.</summary>
        public const string AdditiveShaderName = "Game/GlowAdditive";

        private static Shader _additiveShader;

        /// <summary>An unlit additive material wearing <paramref name="texture"/> in <paramref name="colour"/> (black adds nothing).</summary>
        public static Material Additive(Texture2D texture, Color colour)
        {
            Material material = AdditiveBase();
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.black);
            material.SetTexture("_EmissionMap", texture);
            material.SetColor("_EmissionColor", colour);
            return material;
        }

        /// <summary>
        /// A fresh additive material without texture or colour. On <see cref="AdditiveShaderName"/>: the stock lit
        /// shader set to additive mixed the scene fog into the card, so on a level with a pale fog every card added
        /// a pale square where its texture was black (Ironback Pass, 2026-11-28). The lit set-up remains the
        /// fallback for a build that lost the shader.
        /// </summary>
        public static Material AdditiveBase()
        {
            if (_additiveShader == null)
            {
                _additiveShader = Shader.Find(AdditiveShaderName);
            }

            if (_additiveShader != null)
            {
                return new Material(_additiveShader);
            }

            var material = PipelineMaterials.Lit();
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.One);
            material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.EnableKeyword("_EMISSION");
            return material;
        }

        /// <summary>
        /// Round 88p: the mark a creature's blow lays under its target, one material for every mark: a ring of uneven
        /// fangs that point inward, like a maw closing on the gun. Additive and white; a renderer colours and fades its
        /// own through a property block (<see cref="SetMarkColour"/>).
        /// </summary>
        public static Material StrikeMarkMaterial() => _strikeMark != null ? _strikeMark : _strikeMark = Additive(Maw(), Color.white);

        /// <summary>Colours one mark; black shows nothing (the material only adds light).</summary>
        public static void SetMarkColour(Renderer renderer, MaterialPropertyBlock block, Color colour)
        {
            block.Clear();
            block.SetColor(EmissionColorId, colour);
            renderer.SetPropertyBlock(block);
        }

        /// <summary>Where the maw's ring lies on its card, as a share of the card's half width.</summary>
        public const float MawRing = 0.84f;

        private const int MawFangs = 13;
        private const float MawBand = 0.035f;
        private const float MawShortFang = 0.66f;
        private const float MawLongFang = 0.42f;
        private const float MawFangWidth = 0.62f;
        private const float MawHaze = 0.16f;
        private const float MawHazePower = 5f;
        // A fang is sharp-edged over its last quarter and dimmer towards its tip.
        private const float MawFangEdge = 0.75f;
        private const float MawTipGlow = 0.55f;
        // The usual sine hash: one fixed pseudo-random length per fang.
        private const float HashFrequency = 12.9898f;
        private const float HashScale = 43758.5453f;

        private static Texture2D Maw()
        {
            const int size = TextureSize * 2;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f;
                    float v = (y + 0.5f) / size * 2f - 1f;
                    float value = MawValue(Mathf.Sqrt(u * u + v * v), Mathf.Atan2(v, u));
                    pixels[y * size + x] = new Color(value, value, value, 1f);
                }
            }

            return Finish(pixels, size, "StrikeMaw", TextureWrapMode.Clamp);
        }

        // The band, the fang of this angle's sector (each its own length, so the ring never looks stamped) and a haze inside.
        private static float MawValue(float distance, float angle)
        {
            float band = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(distance - MawRing) / MawBand);
            float turn = (angle / (2f * Mathf.PI) + 1f) % 1f * MawFangs;
            int fang = Mathf.FloorToInt(turn) % MawFangs;
            float across = Mathf.Abs(turn - Mathf.Floor(turn) - 0.5f) * 2f;
            float tip = Mathf.Lerp(MawShortFang, MawLongFang, Mathf.Repeat(Mathf.Sin(fang * HashFrequency) * HashScale, 1f));
            float down = Mathf.InverseLerp(tip, MawRing, distance);
            float tooth = distance < MawRing && distance > tip ? 1f - Mathf.SmoothStep(MawFangEdge, 1f, across / Mathf.Max(0.001f, down * MawFangWidth)) : 0f;
            float haze = distance < MawRing ? MawHaze * Mathf.Pow(Mathf.Clamp01(distance / MawRing), MawHazePower) : 0f;
            return Mathf.Clamp01(Mathf.Max(band, tooth * Mathf.Lerp(MawTipGlow, 1f, down)) + haze);
        }

        /// <summary>
        /// Round 88q: the front of a slam's shock on the ground, one material for every slam: a shallow broken arc that
        /// bows the way the card's +Y points, sharp at its leading edge with a haze trailing behind it, gone towards the
        /// card's sides. Additive and white; coloured per renderer with <see cref="SetMarkColour"/>.
        /// </summary>
        public static Material ShockFrontMaterial() => _shockFront != null ? _shockFront : _shockFront = Additive(Painted("ShockFront", ShockFrontValue), Color.white);

        /// <summary>
        /// Round 88q: the crack a slam's shock leaves on the ground behind its front: one jagged glowing line along the
        /// card's Y, faint where it starts (the feet) and whole where it ends (the front). Same use as the front.
        /// </summary>
        public static Material FissureMaterial() => _fissure != null ? _fissure : _fissure = Additive(Painted("ShockFissure", FissureValue), Color.white);

        /// <summary>How far ahead of its card's centre the shock front's leading point lies, as a share of the card's length.</summary>
        public const float ShockFrontLead = 0.35f;

        // The arc is a piece of a circle whose centre lies below the card; its plates break the front into steps.
        private const float ArcCentre = 1.5f;
        private const float ArcRadius = ArcCentre + ShockFrontLead * 2f;
        private const float ArcPlates = 22f;
        private const float ArcJag = 0.1f;
        private const float ArcEdge = 0.1f;
        private const float ArcHaze = 0.28f;
        private const float ArcHazeGlow = 0.55f;
        private const int FissureKnots = 9;
        private const float FissureSway = 0.55f;
        private const float FissureCore = 0.17f;
        private const float FissureHaze = 0.3f;
        private const float FissureHazeGlow = 0.3f;
        private const float FissureTail = 0.45f;
        private const float FissureHead = 0.08f;

        private static Texture2D Painted(string name, System.Func<float, float, float> value, int scale = 2)
        {
            int size = TextureSize * scale;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float shade = Mathf.Clamp01(value((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f));
                    pixels[y * size + x] = new Color(shade, shade, shade, 1f);
                }
            }

            return Finish(pixels, size, name, TextureWrapMode.Clamp);
        }

        // Zero up to <from>, one from <to>, eased between (Mathf.SmoothStep blends two values instead).
        private static float Ramp(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));

        private static float Hash(int index) => Mathf.Repeat(Mathf.Sin((index + 1) * HashFrequency) * HashScale, 1f);

        private static float ShockFrontValue(float u, float v)
        {
            float rise = v + ArcCentre;
            int plate = Mathf.FloorToInt(Mathf.Atan2(u, rise) * ArcPlates);
            float past = Mathf.Sqrt(u * u + rise * rise) - (ArcRadius + (Hash(plate) - 0.5f) * ArcJag);
            float edge = 1f - Ramp(0f, ArcEdge, Mathf.Abs(past));
            float haze = past < 0f ? Mathf.Exp(past / ArcHaze) * ArcHazeGlow : 0f;
            float sides = 1f - u * u;
            return Mathf.Max(edge, haze) * sides * sides;
        }

        private static float FissureValue(float u, float v)
        {
            float along = (v + 1f) * 0.5f * FissureKnots;
            int knot = Mathf.Min(Mathf.FloorToInt(along), FissureKnots - 1);
            float line = Mathf.Lerp(FissureKnot(knot), FissureKnot(knot + 1), along - knot);
            float off = Mathf.Abs(u - line);
            float core = 1f - Ramp(0f, FissureCore, off);
            float haze = Mathf.Exp(-off / FissureHaze) * FissureHazeGlow;
            float share = along / FissureKnots;
            float ends = Ramp(0f, FissureTail, share) * (1f - Ramp(1f - FissureHead, 1f, share));
            float sides = 1f - u * u;
            return Mathf.Max(core, haze) * ends * sides;
        }

        // The crack starts and ends on the card's middle line and sways between.
        private static float FissureKnot(int knot) => knot <= 0 || knot >= FissureKnots ? 0f : (Hash(knot) - 0.5f) * 2f * FissureSway;

        private static readonly Material[] EdgeMarks = new Material[7];

        /// <summary>
        /// Round 88r: the mark of a blow with the edge of what is coming (lava crust, a zigzag of charge, drips of
        /// acid, slivers, tongues of flame, grains); <see cref="MarkEdge.Fangs"/> is the maw of round 88p. One shared
        /// material per edge, the ring on every one at <see cref="MawRing"/>; coloured per renderer with <see cref="SetMarkColour"/>.
        /// </summary>
        public static Material StrikeMarkMaterial(MarkEdge edge)
        {
            int index = Mathf.Clamp((int)edge, 0, EdgeMarks.Length - 1);
            if (EdgeMarks[index] == null)
            {
                EdgeMarks[index] = index == (int)MarkEdge.Fangs ? StrikeMarkMaterial() : Additive(Painted("StrikeMark" + (MarkEdge)index, EdgeValue((MarkEdge)index), EdgeTextureScale), Color.white);
            }

            return EdgeMarks[index];
        }

        // The zigzag and the slivers are thin: these marks are painted at twice the maw's size.
        private const int EdgeTextureScale = 4;

        private static System.Func<float, float, float> EdgeValue(MarkEdge edge)
        {
            switch (edge)
            {
                case MarkEdge.Molten:
                    return (u, v) => MoltenRing(Mathf.Sqrt(u * u + v * v), Mathf.Atan2(v, u));
                case MarkEdge.Arc:
                    return (u, v) => ArcRing(Mathf.Sqrt(u * u + v * v), Mathf.Atan2(v, u));
                case MarkEdge.Drip:
                    return (u, v) => DripRing(Mathf.Sqrt(u * u + v * v), Mathf.Atan2(v, u));
                case MarkEdge.Shards:
                    return (u, v) => ShardRing(Mathf.Sqrt(u * u + v * v), Mathf.Atan2(v, u));
                case MarkEdge.Flames:
                    return (u, v) => FlameRing(Mathf.Sqrt(u * u + v * v), Mathf.Atan2(v, u));
                default:
                    return (u, v) => DotRing(Mathf.Sqrt(u * u + v * v), Mathf.Atan2(v, u));
            }
        }

        private const float TwoPi = 2f * Mathf.PI;

        // Which of <count> sectors an angle lies in, and how far across it (0 to 1).
        private static int Sector(float angle, int count, out float across)
        {
            float turn = (angle / TwoPi + 1f) % 1f * count;
            int sector = Mathf.FloorToInt(turn) % count;
            across = turn - Mathf.Floor(turn);
            return sector;
        }

        private const int MoltenCracks = 9;

        // A crust whose line wanders, cracks that run inward from it on a jagged way, and the glow of what is under it.
        private static float MoltenRing(float distance, float angle)
        {
            float ring = MawRing + 0.03f * Mathf.Sin(angle * 5f + 1f) + 0.02f * Mathf.Sin(angle * 13f + 2f);
            float thick = 0.03f + 0.02f * (0.5f + 0.5f * Mathf.Sin(angle * 7f + 0.6f));
            float band = 1f - Ramp(thick * 0.5f, thick, Mathf.Abs(distance - ring));
            int crack = Sector(angle, MoltenCracks, out float across);
            float tip = Mathf.Lerp(0.42f, 0.66f, Hash(crack));
            float value = band;
            if (distance < ring && distance > tip)
            {
                float line = 0.5f + 0.2f * Mathf.Sin(distance * 31f + crack * 2.1f) * (ring - distance) / (ring - tip);
                float off = Mathf.Abs(across - line) * distance * TwoPi / MoltenCracks;
                float depth = (distance - tip) / (ring - tip);
                value = Mathf.Max(value, (1f - Ramp(0f, 0.012f + 0.02f * depth, off)) * Mathf.Lerp(0.5f, 1f, depth));
            }

            float under = distance < ring ? Mathf.Exp((distance - ring) / 0.08f) * 0.5f : 0f;
            return Mathf.Clamp01(Mathf.Max(value, under));
        }

        private const int ArcSteps = 28;
        private const int ArcSpurs = 7;

        // A thin line that jumps in and out round the ring, with spurs that fork off it inward.
        private static float ArcRing(float distance, float angle)
        {
            int step = Sector(angle, ArcSteps, out float across);
            float ring = MawRing + (Mathf.Lerp(Hash(step), Hash((step + 1) % ArcSteps), across) - 0.5f) * 0.13f;
            float off = Mathf.Abs(distance - ring);
            float value = Mathf.Max(1f - Ramp(0.006f, 0.02f, off), Mathf.Exp(-off / 0.045f) * 0.4f);
            int spur = Sector(angle, ArcSpurs, out float over);
            float tip = Mathf.Lerp(0.5f, 0.68f, Hash(spur + 40));
            if (distance < ring && distance > tip)
            {
                // The spur zigzags: a triangle wave across its sector as it runs in.
                float wave = Mathf.Abs(Mathf.Repeat(distance * 14f + spur, 2f) - 1f) - 0.5f;
                float side = Mathf.Abs(over - 0.5f - wave * 0.22f) * distance * TwoPi / ArcSpurs;
                float depth = (distance - tip) / (ring - tip);
                value = Mathf.Max(value, (1f - Ramp(0.004f, 0.016f, side)) * Mathf.Lerp(0.35f, 0.9f, depth));
            }

            return Mathf.Clamp01(value);
        }

        private const int Drips = 11;

        // A wet band, drips of uneven length hanging inward from it with round ends, and a loose drop under some.
        private static float DripRing(float distance, float angle)
        {
            float value = 1f - Ramp(0.02f, 0.04f, Mathf.Abs(distance - MawRing));
            int drip = Sector(angle, Drips, out float across);
            float length = Mathf.Lerp(0.07f, 0.3f, Hash(drip + 11));
            float width = Mathf.Lerp(0.035f, 0.06f, Hash(drip + 23));
            float x = (across - 0.5f) * distance * TwoPi / Drips;
            float y = MawRing - distance;
            if (y > 0f && y < length)
            {
                value = Mathf.Max(value, 1f - Ramp(0.6f, 1f, Mathf.Abs(x) / (width * (1f - 0.35f * y / length))));
            }

            float bead = width * 1.3f;
            value = Mathf.Max(value, 1f - Ramp(0.65f, 1f, Mathf.Sqrt(x * x + (y - length) * (y - length)) / bead));
            if (drip % 2 == 0)
            {
                float fall = y - length - bead - 0.06f;
                value = Mathf.Max(value, (1f - Ramp(0.5f, 1f, Mathf.Sqrt(x * x + fall * fall) / 0.022f)) * 0.8f);
            }

            float sheen = distance < MawRing ? Mathf.Exp((distance - MawRing) / 0.05f) * 0.3f : 0f;
            return Mathf.Clamp01(Mathf.Max(value, sheen));
        }

        private const int ShardSlivers = 19;

        // Many thin slivers pointing inward, every one its own length, on a hair of a ring; every third stabs outward too.
        private static float ShardRing(float distance, float angle)
        {
            float value = (1f - Ramp(0.004f, 0.014f, Mathf.Abs(distance - MawRing))) * 0.8f;
            int sliver = Sector(angle, ShardSlivers, out float across);
            float tip = Mathf.Lerp(0.36f, 0.7f, Hash(sliver + 5));
            float side = Mathf.Abs(across - 0.5f) * 2f;
            if (distance < MawRing && distance > tip)
            {
                float down = (distance - tip) / (MawRing - tip);
                // One face of the sliver is lit, the other half as bright: it reads as cut, not drawn.
                float facet = across < 0.5f ? 1f : 0.55f;
                value = Mathf.Max(value, (1f - Ramp(0.7f, 1f, side / Mathf.Max(0.001f, down * 0.5f))) * facet);
            }
            else if (sliver % 3 == 0 && distance >= MawRing && distance < 0.98f)
            {
                float up = 1f - (distance - MawRing) / (0.98f - MawRing);
                value = Mathf.Max(value, 1f - Ramp(0.7f, 1f, side / Mathf.Max(0.001f, up * 0.4f)));
            }

            return Mathf.Clamp01(value);
        }

        private const int FlameTongues = 10;

        // Tongues that lick inward and sway, soft at their edges, on a band that flickers in width.
        private static float FlameRing(float distance, float angle)
        {
            float thick = 0.025f + 0.02f * (0.5f + 0.5f * Mathf.Sin(angle * 9f));
            float value = 1f - Ramp(thick * 0.4f, thick, Mathf.Abs(distance - MawRing));
            int tongue = Sector(angle, FlameTongues, out float across);
            float tip = Mathf.Lerp(0.4f, 0.64f, Hash(tongue + 3));
            if (distance < MawRing && distance > tip)
            {
                float down = (distance - tip) / (MawRing - tip);
                float sway = 0.22f * Mathf.Sin((1f - down) * 3.4f + tongue * 1.7f) * (1f - down);
                float side = Mathf.Abs(across - 0.5f - sway) * 2f;
                value = Mathf.Max(value, (1f - Ramp(0.35f, 1f, side / Mathf.Max(0.001f, Mathf.Sqrt(down) * 0.62f))) * Mathf.Lerp(0.45f, 1f, down));
            }

            return Mathf.Clamp01(value);
        }

        private const int DotGrains = 24;

        // Grains of uneven size on the ring and a looser, smaller row inside it.
        private static float DotRing(float distance, float angle)
        {
            float value = 0f;
            for (int row = 0; row < 2; row++)
            {
                float turned = angle + row * Mathf.PI / DotGrains;
                int grain = Sector(turned, DotGrains, out float across);
                float ring = MawRing - row * 0.11f + (Hash(grain + row * 50) - 0.5f) * 0.05f;
                float radius = Mathf.Lerp(0.022f, 0.055f, Hash(grain + 7 + row * 31)) * (row == 0 ? 1f : 0.7f);
                float x = (across - 0.5f) * distance * TwoPi / DotGrains;
                float y = distance - ring;
                value = Mathf.Max(value, (1f - Ramp(0.55f, 1f, Mathf.Sqrt(x * x + y * y) / radius)) * (row == 0 ? 1f : 0.7f));
            }

            return value;
        }

        private static Material _scorch;
        private static Material _star;
        private static Material _claws;
        private static Material _ooze;

        /// <summary>
        /// Round 88r: what a burning blow leaves on the ground: an uneven blotch, brightest along the cracks that run
        /// out of its middle. Additive and white; coloured and faded per renderer with <see cref="SetMarkColour"/>.
        /// </summary>
        public static Material ScorchMaterial() => _scorch != null ? _scorch : _scorch = Additive(Painted("StrikeScorch", ScorchValue), Color.white);

        /// <summary>Round 88r: a star of sharp slivers of uneven length round a small bright heart (crystal, rime, a burn of charge).</summary>
        public static Material StarMaterial() => _star != null ? _star : _star = Additive(Painted("StrikeStar", StarValue), Color.white);

        /// <summary>
        /// Round 88r: three torn gouges along the card's Y, each tapering to a point at both ends: a claw's rake across a
        /// gun, or stretched along the ground the furrows of a rending slam.
        /// </summary>
        public static Material ClawMaterial() => _claws != null ? _claws : _claws = Additive(Painted("StrikeClaws", ClawValue), Color.white);

        /// <summary>Round 88r: a lumpy surge of slime along the card's Y with drops beside it, the ground runner of a slam of slime.</summary>
        public static Material OozeMaterial() => _ooze != null ? _ooze : _ooze = Additive(Painted("StrikeOoze", OozeValue), Color.white);

        private const float ScorchRadius = 0.6f;
        private const float ScorchLobes = 0.24f;
        private const int ScorchCracks = 7;
        private const float ScorchCrackWidth = 0.07f;
        private const float ScorchBody = 0.42f;
        private const int StarSlivers = 11;
        private const float StarShort = 0.4f;
        private const float StarLong = 0.96f;
        private const float StarWidth = 0.5f;
        private const float StarHeart = 0.13f;
        private const float ClawSpacing = 0.44f;
        private const float ClawBow = 0.13f;
        private const float ClawWidth = 0.1f;
        private const float ClawHaze = 0.2f;
        private const float OozeWidth = 0.2f;
        private const float OozeLumps = 0.14f;
        private const float OozeSway = 0.3f;
        private const int OozeDrops = 9;

        private static float ScorchValue(float u, float v)
        {
            float distance = Mathf.Sqrt(u * u + v * v);
            float angle = Mathf.Atan2(v, u);
            // The edge wanders with the angle, so no two sides of the blotch are alike.
            float edge = ScorchRadius + ScorchLobes * (0.6f * Mathf.Sin(angle * 3f + 1.3f) + 0.4f * Mathf.Sin(angle * 7f + 4.1f));
            if (distance >= edge)
            {
                return 0f;
            }

            float inside = 1f - distance / edge;
            float body = ScorchBody * Mathf.Sqrt(inside);
            float turn = (angle / (2f * Mathf.PI) + 1f) % 1f * ScorchCracks;
            int crack = Mathf.FloorToInt(turn) % ScorchCracks;
            float off = Mathf.Abs(turn - Mathf.Floor(turn) - 0.25f - 0.5f * Hash(crack)) * distance;
            float vein = (1f - Ramp(0f, ScorchCrackWidth, off)) * Ramp(0f, 0.25f, inside);
            float rim = (1f - Ramp(0f, 0.16f, inside)) * 0.5f;
            return Mathf.Max(body, Mathf.Max(vein, rim)) * Ramp(0f, 0.06f, inside);
        }

        private static float StarValue(float u, float v)
        {
            float distance = Mathf.Sqrt(u * u + v * v);
            float turn = (Mathf.Atan2(v, u) / (2f * Mathf.PI) + 1f) % 1f * StarSlivers;
            int sliver = Mathf.FloorToInt(turn) % StarSlivers;
            float length = Mathf.Lerp(StarShort, StarLong, Hash(sliver));
            float across = Mathf.Abs(turn - Mathf.Floor(turn) - 0.5f) * 2f;
            float left = 1f - distance / length;
            float blade = distance < length ? 1f - Ramp(0.55f, 1f, across / Mathf.Max(0.001f, left * StarWidth)) : 0f;
            float heart = Mathf.Exp(-distance / StarHeart);
            return Mathf.Max(blade * Mathf.Lerp(0.5f, 1f, left), heart);
        }

        private static float ClawValue(float u, float v)
        {
            float value = 0f;
            for (int k = -1; k <= 1; k++)
            {
                // The middle gouge is the longest; each bows a little and is offset along the rake.
                float reach = k == 0 ? 0.95f : 0.78f;
                float along = (v - k * 0.07f) / reach;
                if (Mathf.Abs(along) >= 1f)
                {
                    continue;
                }

                float line = k * ClawSpacing + ClawBow * Mathf.Sin(v * 1.7f + k * 0.9f);
                float width = ClawWidth * Mathf.Pow(1f - along * along, 0.75f);
                float off = Mathf.Abs(u - line);
                float core = 1f - Ramp(width * 0.45f, width, off);
                float haze = Mathf.Exp(-off / (ClawHaze * (1f - Mathf.Abs(along)) + 0.001f)) * 0.3f * (1f - Mathf.Abs(along));
                value = Mathf.Max(value, Mathf.Max(core, haze));
            }

            return value;
        }

        private static float OozeValue(float u, float v)
        {
            float share = (v + 1f) * 0.5f;
            float line = OozeSway * Mathf.Sin(v * 3.1f + 0.7f) * Mathf.Sin(share * Mathf.PI);
            float width = OozeWidth + OozeLumps * Mathf.Sin(v * 11f + 2f) * Mathf.Sin(v * 5.3f);
            float ends = Ramp(0f, 0.3f, share) * (1f - Ramp(0.9f, 1f, share));
            float off = Mathf.Abs(u - line);
            float surge = (1f - Ramp(width * 0.6f, width, off)) * ends;
            float sheen = (1f - Ramp(0f, width * 0.35f, off)) * 0.35f * ends;
            float drops = 0f;
            for (int i = 0; i < OozeDrops; i++)
            {
                float du = u - (Hash(i * 3) - 0.5f) * 1.5f;
                float dv = v - (Hash(i * 3 + 1) * 1.6f - 0.8f);
                float radius = 0.04f + 0.05f * Hash(i * 3 + 2);
                drops = Mathf.Max(drops, 1f - Ramp(radius * 0.6f, radius, Mathf.Sqrt(du * du + dv * dv)));
            }

            return Mathf.Clamp01(Mathf.Max(surge * 0.75f + sheen, drops * 0.7f));
        }

        private static Texture2D Radial()
        {
            if (_radial != null)
            {
                return _radial;
            }

            var pixels = new Color32[TextureSize * TextureSize];
            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    float u = (x + 0.5f) / TextureSize * 2f - 1f;
                    float v = (y + 0.5f) / TextureSize * 2f - 1f;
                    float d = Mathf.Sqrt(u * u + v * v);
                    float value = Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f);
                    pixels[y * TextureSize + x] = new Color(value, value, value, 1f);
                }
            }

            _radial = Finish(pixels, TextureSize, "GlowRadial", TextureWrapMode.Clamp);
            return _radial;
        }

        private static Texture2D Blade()
        {
            if (_blade != null)
            {
                return _blade;
            }

            var pixels = new Color32[TextureSize * TextureSize];
            for (int y = 0; y < TextureSize; y++)
            {
                float along = (y + 0.5f) / TextureSize;
                float ends = Mathf.Clamp01(along / 0.08f) * Mathf.Clamp01((1f - along) / 0.2f);
                for (int x = 0; x < TextureSize; x++)
                {
                    float across = (x + 0.5f) / TextureSize;
                    float value = Mathf.Pow(1f - across, 1.6f) * ends;
                    pixels[y * TextureSize + x] = new Color(value, value, value, 1f);
                }
            }

            _blade = Finish(pixels, TextureSize, "GlowBlade", TextureWrapMode.Clamp);
            return _blade;
        }

        private static Texture2D Scanlines()
        {
            if (_scanlines != null)
            {
                return _scanlines;
            }

            var pixels = new Color32[ScanlineSize * ScanlineSize];
            for (int y = 0; y < ScanlineSize; y++)
            {
                float line = 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(y / (float)ScanlineSize * Mathf.PI * 2f * 6f), 3f);
                for (int x = 0; x < ScanlineSize; x++)
                {
                    float edge = 1f - Mathf.Pow(Mathf.Abs((x + 0.5f) / ScanlineSize * 2f - 1f), 4f);
                    float value = line * edge;
                    pixels[y * ScanlineSize + x] = new Color(value, value, value, 1f);
                }
            }

            _scanlines = Finish(pixels, ScanlineSize, "GlowScanlines", TextureWrapMode.Repeat);
            return _scanlines;
        }

        private static Texture2D Finish(Color32[] pixels, int size, string name, TextureWrapMode wrap)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, false)
            {
                name = name,
                wrapMode = wrap,
                filterMode = FilterMode.Bilinear,
            };
            texture.SetPixels32(pixels);
            texture.Apply(true);
            return texture;
        }
    }
}
