using System.Collections.Generic;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// Paints the ground texture of a level in code: soft patches of colour, bare rock on the steep parts, wet
    /// shores, glowing veins and a cobbled road with lit edges. Everything is derived from the terrain field and the
    /// level's theme, so a new level only needs new data.
    /// </summary>
    public static class TerrainPainter
    {
        private const float TexelsPerUnit = 30f;
        private const int MaxTextureSize = 2048;
        private const float GridLineWidth = 0.014f;
        private const float GridLineLift = 0.1f;
        private const float PadLift = 0.06f;
        private const float ClearedPadLift = 0.35f;
        private const float ClearedPadLine = 0.6f;
        private const float ClearedEdgeCells = 0.3f;
        private const float ClearedTintBlend = 0.55f;
        private const float ClearedCrackScale = 2.6f;
        private const float ClearedRimWidth = 0.07f;
        private const float ClearedRimGlow = 1.4f;
        // A foundation plate (round 88l), in shares of a cell: the gap to the cell's edge, the lit frame inside it, and
        // the size of the bolt squares in its corners.
        private const float PlateGap = 0.06f;
        private const float PlateFrame = 0.05f;
        private const float PlateBolt = 0.2f;
        private const float PlateFrameLift = 1.5f;
        private const float PlateSeamDarkening = 0.45f;
        // The share of the frame's glow that the plate's face carries: the ground shader darkens the albedo, so a face
        // without light of its own reads as dark slate, not as a plate.
        private const float PlateFaceGlow = 0.14f;
        private const float StoneScale = 6f;
        private const float EdgeGlowWidth = 0.055f;
        private const float EdgeGlowEmission = 1f;
        private const float VeinInside = 0.12f;
        private const float FadeStartCells = 5.5f;
        private const float FadeEndCells = 8.8f;
        private const float FarDarkening = 0.4f;
        private const float CliffStrataDarkening = 0.3f;
        private const float CliffLipPlateau = 0.78f;
        private const float CliffLipWidth = 0.08f;
        private const float CliffSeamPlateau = 0.45f;
        private const float CliffSeamWidth = 0.16f;
        private const float CliffSeamWander = 0.3f;
        private const float CliffSeamGlow = 2.4f;
        private const float BankRock = 0.9f;
        private const float BankPale = 2.2f;
        private const float BankShade = 0.6f;
        private const float PlateauTopLift = 1.9f;
        private const float PlateauTopBlend = 0.7f;
        private const float PebbleScale = 4.1f;
        private const float PebbleEdge = 0.63f;
        private const float RiftStrataBands = 40f;
        private const float PebbleStrength = 0.5f;
        private const float LichenScale = 0.9f;
        private const float LichenStrength = 0.45f;
        private const float FissureScale = 1.6f;
        private const float FissureDarkening = 0.35f;

        public readonly struct Result
        {
            public readonly Texture2D Albedo;
            public readonly Texture2D Emission;

            public Result(Texture2D albedo, Texture2D emission)
            {
                Albedo = albedo;
                Emission = emission;
            }
        }

        public static Result Paint(LevelDefinition level, VisualTheme theme, TerrainField field, RoadShape road)
        {
            int width = Mathf.Min(MaxTextureSize, Mathf.RoundToInt(field.Width * TexelsPerUnit));
            int height = Mathf.Min(MaxTextureSize, Mathf.RoundToInt(field.Depth * TexelsPerUnit));
            var albedo = new Color32[width * height];
            var emission = new Color32[width * height];

            var context = new PaintContext(level, theme, field, road);
            for (int ty = 0; ty < height; ty++)
            {
                float z = field.MinZ + (ty + 0.5f) / height * field.Depth;
                for (int tx = 0; tx < width; tx++)
                {
                    float x = field.MinX + (tx + 0.5f) / width * field.Width;
                    context.Shade(x, z, out Color color, out Color glow);
                    albedo[ty * width + tx] = color;
                    emission[ty * width + tx] = glow;
                }
            }

            return new Result(ToTexture(albedo, width, height, "TerrainAlbedo"), ToTexture(emission, width, height, "TerrainEmission"));
        }

        private static Texture2D ToTexture(Color32[] pixels, int width, int height, string name)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8,
            };
            texture.SetPixels32(pixels);
            texture.Apply(true);
            return texture;
        }

        // Everything the per-pixel shading needs, resolved once.
        private sealed class PaintContext
        {
            private readonly TerrainField _field;
            private readonly RoadShape _road;
            private readonly GridMap _grid;
            private readonly TerrainMap _terrain;
            private readonly HashSet<Vector2Int> _blocked;
            private readonly HashSet<Vector2Int> _cleared;
            private readonly HashSet<Vector2Int> _secondLine;
            private readonly Color _foundation;
            private readonly float _foundationBlend;
            private readonly float _foundationGlow;
            private readonly Color _clearedTint;
            private readonly float _clearedDarkening;
            private readonly float _clearedCracks;
            private readonly float _clearedCrackGlow;
            private readonly RoadCorridor _roadCells;
            private readonly Color _ground;
            private readonly Color _groundLight;
            private readonly Color _rock;
            private readonly Color _accent;
            private readonly Color _stone;
            private readonly Color _edgeGlow;
            private readonly Color _lichen;
            private readonly Color _lava;
            private readonly Color _sand;
            private readonly Color _water;
            private readonly Color _ice;
            private readonly Color _bog;
            private readonly Color _riftGlow;
            private readonly float _vein;
            private readonly float _halfWidth;
            private readonly float _seed;

            public PaintContext(LevelDefinition level, VisualTheme theme, TerrainField field, RoadShape road)
            {
                _field = field;
                _road = road;
                _grid = level.Grid;
                _terrain = level.ViewTerrain;
                _blocked = new HashSet<Vector2Int>(level.BlockedCells);
                _blocked.UnionWith(level.MineCells);
                _cleared = new HashSet<Vector2Int>(level.ClearedCells);
                _secondLine = new HashSet<Vector2Int>(level.SecondLineCells);
                _foundation = theme.FoundationColor;
                _foundationBlend = theme.FoundationBlend;
                _foundationGlow = theme.FoundationGlow;
                _clearedTint = theme.ClearedTint;
                _clearedDarkening = theme.ClearedDarkening;
                _clearedCracks = theme.ClearedCracks;
                _clearedCrackGlow = theme.ClearedCrackGlow;
                _roadCells = level.Road;
                _ground = theme.GroundColor;
                _groundLight = Color.Lerp(theme.GroundColor, Color.white, 0.18f);
                _rock = theme.RockColor;
                _accent = theme.AccentColor;
                _stone = Color.Lerp(theme.GroundColor, theme.PathColor, 0.55f);
                _edgeGlow = theme.PathColor;
                _lichen = Color.Lerp(theme.PlantColor, theme.GroundColor, 0.45f);
                _lava = theme.LavaColor;
                _sand = theme.SandColor;
                _water = theme.WaterColor;
                _ice = theme.IceColor;
                _bog = theme.BogColor;
                _riftGlow = theme.RiftColor;
                _vein = theme.VeinStrength;
                _halfWidth = road.HalfWidth;
                _seed = Mathf.Abs(level.name.GetHashCode() % 997);
            }

            public void Shade(float x, float z, out Color color, out Color glow)
            {
                float large = TerrainNoise.Fbm(x * 0.2f, z * 0.2f, 3, _seed);
                float medium = TerrainNoise.Fbm(x * 1.1f + 17f, z * 1.1f, 3, _seed);
                float grain = Mathf.PerlinNoise(x * 7.3f + _seed, z * 7.3f);

                color = _ground * (0.95f + 0.6f * large);
                color = Color.Lerp(color, _groundLight, TerrainNoise.SmoothStep(0.55f, 0.78f, medium) * 0.55f);
                color *= 0.9f + 0.2f * grain;
                ShadeSurface(x, z, grain, ref color);
                glow = Color.black;

                float outside = _field.OutsideAt(x, z);
                float slope = _field.SlopeAt(x, z);
                float plateau = _field.PlateauAt(x, z);
                float hills = TerrainNoise.SmoothStep(1.2f, 5f, outside);

                // Bare rock where it is steep and on the far hills; the top of a plateau is lighter.
                float rockiness = Mathf.Clamp01(TerrainNoise.SmoothStep(0.8f, 1.7f, slope) * 0.85f + hills * 0.7f + (medium - 0.5f) * 0.4f * hills);
                color = Color.Lerp(color, _rock * (0.65f + 0.7f * medium), rockiness);
                // Raised ground must read as raised from straight above (round 65: it slopes down over a cell, with no
                // wall to see): a bank of bare rock that is pale where it meets the top and dark at its foot, as if lit
                // from above, a clearly paler top, and the seam of the level's glow in the bank.
                float bank = plateau * (1f - plateau) * 4f;
                color = Color.Lerp(color, _rock * (BankPale + 0.4f * medium), bank * plateau * BankRock);
                color *= 1f - bank * (1f - plateau) * BankShade;
                color = Color.Lerp(color, _groundLight * PlateauTopLift, TerrainNoise.SmoothStep(0.7f, 0.97f, plateau) * PlateauTopBlend);
                ShadeCliff(x, z, plateau, medium, ref color, ref glow);

                ShadeLiquids(x, z, medium, ref color, ref glow);
                ShadeVeins(x, z, outside, ref color, ref glow);
                ShadeCleared(x, z, medium, ref color, ref glow);
                ShadeBuildPads(x, z, grain, ref color, ref glow);
                ShadeBlocked(x, z, medium, ref color);
                ShadeRoad(x, z, medium, ref color, ref glow);

                // Past the rim the land only dims, so the field reads as the lit place in a dark landscape; its lights go out.
                float far = TerrainNoise.SmoothStep(FadeStartCells, FadeEndCells, outside);
                color *= 1f - FarDarkening * far;
                glow *= 1f - far;
                color.a = 1f;
                glow.a = 1f;
            }

            // The skin of the ground itself: scattered small stones in the rock colour, patches of lichen in a
            // muted plant tint, and fine dark fissures, so bare ground is never one flat wash of colour.
            private void ShadeSurface(float x, float z, float grain, ref Color color)
            {
                float pebble = TerrainNoise.SmoothStep(PebbleEdge, PebbleEdge + 0.08f, Mathf.PerlinNoise(x * PebbleScale + _seed * 1.7f, z * PebbleScale + 3f));
                color = Color.Lerp(color, _rock * (0.9f + 0.3f * grain), pebble * PebbleStrength);
                float lichen = TerrainNoise.SmoothStep(0.58f, 0.7f, TerrainNoise.Fbm(x * LichenScale + 41f, z * LichenScale, 2, _seed)) * TerrainNoise.SmoothStep(0.4f, 0.6f, grain);
                color = Color.Lerp(color, _lichen, lichen * LichenStrength);
                float fissure = TerrainNoise.SmoothStep(0.94f, 0.985f, TerrainNoise.Ridge(x * FissureScale, z * FissureScale, _seed + 23f));
                color *= 1f - fissure * FissureDarkening;
            }

            // Layered strata on the bank, a pale worn lip along the top edge and a seam of the level's glow where the
            // rock was split, so raised ground reads as solid ground with height. The seam comes and goes along the
            // bank like a vein in the rock; a closed line round the plateau would read as drawn on.
            private void ShadeCliff(float x, float z, float plateau, float noise, ref Color color, ref Color glow)
            {
                float face = TerrainNoise.SmoothStep(0.12f, 0.5f, plateau) * (1f - TerrainNoise.SmoothStep(0.72f, 0.9f, plateau));
                if (face <= 0f)
                {
                    return;
                }

                float strata = 0.5f + 0.5f * Mathf.Sin(plateau * Mathf.PI * 9f + noise * 3f);
                color *= 1f - face * strata * CliffStrataDarkening;
                float lip = 1f - Mathf.Clamp01(Mathf.Abs(plateau - CliffLipPlateau) / CliffLipWidth);
                color = Color.Lerp(color, _rock * 1.5f, lip * face * 0.6f);
                float wander = (TerrainNoise.Fbm(x * 0.9f + 11f, z * 0.9f, 2, _seed) - 0.5f) * CliffSeamWander;
                float seam = 1f - Mathf.Clamp01(Mathf.Abs(plateau - CliffSeamPlateau - wander) / CliffSeamWidth);
                float exposed = TerrainNoise.SmoothStep(0.3f, 0.46f, TerrainNoise.Fbm(x * 1.4f, z * 1.4f + 29f, 2, _seed));
                glow += _accent * (seam * seam * face * exposed * CliffSeamGlow * (0.4f + 0.6f * _vein) * (0.6f + 0.4f * noise));
            }

            private void ShadeLiquids(float x, float z, float noise, ref Color color, ref Color glow)
            {
                float water = _field.WaterAt(x, z);
                float lava = _field.LavaAt(x, z);
                float sand = _field.SandAt(x, z);

                // A pale beach runs down to the water, turns wet and dark at the waterline and darkens with depth.
                float beach = TerrainNoise.SmoothStep(0.02f, 0.1f, water) * (1f - TerrainNoise.SmoothStep(0.14f, 0.22f, water));
                Color sandy = Color.Lerp(_groundLight, _sand, 0.5f) * (0.95f + 0.25f * noise);
                color = Color.Lerp(color, sandy, beach * 0.85f);
                float wet = TerrainNoise.SmoothStep(0.13f, 0.24f, water);
                color = Color.Lerp(color, color * 0.45f + _water * 0.25f, wet);
                color = Color.Lerp(color, _water * 0.55f, TerrainNoise.SmoothStep(0.3f, 0.95f, water));
                float foam = 1f - Mathf.Clamp01(Mathf.Abs(water - 0.19f) / 0.04f);
                color = Color.Lerp(color, Color.Lerp(_water, Color.white, 0.7f), foam * (0.4f + 0.4f * noise));

                // Lava: a crater rim of ash-grey broken rock with hot cracks, then scorched black down to the melt.
                float crater = TerrainNoise.SmoothStep(0.02f, 0.1f, lava) * (1f - TerrainNoise.SmoothStep(0.18f, 0.3f, lava));
                color = Color.Lerp(color, _rock * (1.1f + 0.6f * noise), crater * 0.85f);
                float cracks = TerrainNoise.SmoothStep(0.93f, 0.99f, TerrainNoise.Ridge(x * 2.2f, z * 2.2f, _seed + 9f));
                glow += _lava * (crater * cracks * 1.2f);
                float lavaEdge = TerrainNoise.SmoothStep(0.2f, 0.5f, lava);
                color = Color.Lerp(color, _rock * 0.3f, lavaEdge);
                float heat = lavaEdge * (1f - TerrainNoise.SmoothStep(0.55f, 0.95f, lava));
                glow += _lava * heat * (0.4f + 0.5f * noise);

                // Sand: a wide dry fringe that fades into the churning middle.
                float sandEdge = TerrainNoise.SmoothStep(0.02f, 0.45f, sand);
                color = Color.Lerp(color, _sand * (0.8f + 0.4f * noise), sandEdge);

                // Ice: a snowy shore that whitens towards the sheet, with frost cracks glinting along the edge.
                float ice = _field.IceAt(x, z);
                float snow = TerrainNoise.SmoothStep(0.02f, 0.3f, ice);
                color = Color.Lerp(color, Color.Lerp(_ice, Color.white, 0.6f) * (0.9f + 0.2f * noise), snow * 0.9f);
                float frost = TerrainNoise.SmoothStep(0.93f, 0.99f, TerrainNoise.Ridge(x * 2.6f, z * 2.6f, _seed + 17f));
                glow += _ice * (TerrainNoise.SmoothStep(0.05f, 0.25f, ice) * frost * 0.5f);

                // Bog: a wide fringe of dark wet mud and rotting growth sinking into the mire.
                float bog = _field.BogAt(x, z);
                float mud = TerrainNoise.SmoothStep(0.02f, 0.4f, bog);
                color = Color.Lerp(color, Color.Lerp(_bog, _lichen, 0.3f) * (0.7f + 0.4f * noise), mud * 0.9f);

                // Rift: broken grey rock on the rim, then layered strata down the walls, darker towards the floor, with
                // a little of the vein light catching the lowest layers.
                float rift = _field.RiftAt(x, z);
                float rubble = TerrainNoise.SmoothStep(0.01f, 0.12f, rift) * (1f - TerrainNoise.SmoothStep(0.12f, 0.3f, rift));
                color = Color.Lerp(color, _rock * (0.95f + 0.5f * noise), rubble * 0.8f);
                float wall = TerrainNoise.SmoothStep(0.08f, 0.35f, rift);
                float strata = 0.5f + 0.5f * Mathf.Sin(rift * RiftStrataBands + noise * 1.5f);
                color = Color.Lerp(color, _rock * Mathf.Lerp(0.85f, 0.35f, rift) * (0.75f + 0.45f * strata), wall);
                glow += _riftGlow * (TerrainNoise.SmoothStep(0.3f, 0.6f, rift) * strata * 0.25f);
            }

            // Thin glowing cracks and roots in the ground: strong far from the field, a hint inside it.
            private void ShadeVeins(float x, float z, float outside, ref Color color, ref Color glow)
            {
                if (_vein <= 0f)
                {
                    return;
                }

                float ridge = TerrainNoise.Ridge(x * 0.85f, z * 0.85f, _seed + 5f);
                float vein = TerrainNoise.SmoothStep(0.955f, 0.995f, ridge);
                float strength = Mathf.Lerp(VeinInside, 1f, TerrainNoise.SmoothStep(0.5f, 3f, outside)) * _vein;
                vein *= strength * (1f - _field.RoadAt(x, z));
                color = Color.Lerp(color, _accent * 0.6f, vein * 0.5f);
                glow += _accent * vein * 1.3f;
            }

            // Faint cell edges and a slightly lighter pad show where a tower may be placed.
            private void ShadeBuildPads(float x, float z, float grain, ref Color color, ref Color glow)
            {
                Vector2Int cell = _grid.WorldToCell(new Vector3(x, 0f, z));
                if (!_grid.Contains(cell) || _roadCells.IsRoad(cell) || _blocked.Contains(cell) || _cleared.Contains(cell) || _terrain.IsLiquid(cell))
                {
                    return;
                }

                Vector3 centre = _grid.CellToWorld(cell);
                float half = _grid.CellSize * 0.5f;
                float edge = Mathf.Min(half - Mathf.Abs(x - centre.x), half - Mathf.Abs(z - centre.z));
                if (_secondLine.Contains(cell))
                {
                    ShadePlate(edge / _grid.CellSize, Mathf.Max(Mathf.Abs(x - centre.x), Mathf.Abs(z - centre.z)) / _grid.CellSize, Mathf.Min(Mathf.Abs(x - centre.x), Mathf.Abs(z - centre.z)) / _grid.CellSize, grain, ref color, ref glow);
                    return;
                }

                // A level with cleared ground draws its pads plainly: the two kinds of ground have to read apart at a glance.
                bool plain = _cleared.Count > 0;
                color *= 1f + (plain ? ClearedPadLift : PadLift);
                if (edge < GridLineWidth * (plain ? 2f : 1f))
                {
                    color *= 1f + (plain ? ClearedPadLine : GridLineLift);
                }
            }

            // A second-line cell (round 88l): a foundation plate in the colony's metal, a dark seam to its neighbours, a lit
            // frame and four corner squares, so the fallback ground reads as "build here" from the whole-map view.
            // <paramref name="edge"/> is the distance to the cell's edge, <paramref name="far"/> and <paramref name="near"/>
            // the larger and smaller distance to its centre lines, all in cells.
            private void ShadePlate(float edge, float far, float near, float grain, ref Color color, ref Color glow)
            {
                if (edge < PlateGap)
                {
                    color *= 1f - PlateSeamDarkening;
                    return;
                }

                color = Color.Lerp(color, _foundation * (0.85f + 0.3f * grain), _foundationBlend);
                glow += _foundation * (_foundationGlow * PlateFaceGlow);
                bool frame = edge < PlateGap + PlateFrame;
                bool bolt = far > 0.5f - PlateGap - PlateBolt && near > 0.5f - PlateGap - PlateBolt;
                if (frame || bolt)
                {
                    color = Color.Lerp(color, _foundation * PlateFrameLift, frame ? 1f : 0.5f);
                    glow += _foundation * (_foundationGlow * (frame ? 1f : 0.4f));
                }
            }

            // Cleared ground (round 88j): broken, dark scree no foundation holds on. Washed with the theme's tint, darkened,
            // crazed with fine cracks that carry a little of the level's glow, and closed off by a thin lit rim where it
            // meets ground a tower may stand on. The wash fades in over a third of a cell, so the border follows the cells
            // without reading as a drawn rectangle.
            private void ShadeCleared(float x, float z, float noise, ref Color color, ref Color glow)
            {
                if (_cleared.Count == 0)
                {
                    return;
                }

                Vector2Int cell = _grid.WorldToCell(new Vector3(x, 0f, z));
                if (!_cleared.Contains(cell))
                {
                    return;
                }

                Vector3 centre = _grid.CellToWorld(cell);
                float half = _grid.CellSize * 0.5f;
                float dx = x - centre.x;
                float dz = z - centre.z;
                // Distance to the nearest side of the cell beyond which a tower may stand.
                float border = float.MaxValue;
                border = Mathf.Min(border, IsBuildGround(cell + Vector2Int.right) ? half - dx : float.MaxValue);
                border = Mathf.Min(border, IsBuildGround(cell + Vector2Int.left) ? half + dx : float.MaxValue);
                border = Mathf.Min(border, IsBuildGround(cell + Vector2Int.up) ? half - dz : float.MaxValue);
                border = Mathf.Min(border, IsBuildGround(cell + Vector2Int.down) ? half + dz : float.MaxValue);
                bool bordered = border < float.MaxValue;
                float inside = bordered ? TerrainNoise.SmoothStep(0f, ClearedEdgeCells * _grid.CellSize, border + (noise - 0.5f) * 0.12f) : 1f;

                Color wash = Color.Lerp(color, _clearedTint * (0.8f + 0.5f * noise), ClearedTintBlend) * (1f - _clearedDarkening);
                float crack = TerrainNoise.SmoothStep(0.86f, 0.95f, TerrainNoise.Ridge(x * ClearedCrackScale + 7f, z * ClearedCrackScale, _seed + 31f));
                wash *= 1f - crack * _clearedCracks;
                color = Color.Lerp(color, wash, inside);
                glow += _accent * (crack * _clearedCracks * _clearedCrackGlow * inside * (0.3f + 0.7f * noise));

                float rim = bordered ? 1f - Mathf.Clamp01(Mathf.Abs(border - ClearedRimWidth) / ClearedRimWidth) : 0f;
                glow += _accent * (rim * rim * ClearedRimGlow);
                color = Color.Lerp(color, _accent * 0.5f, rim * rim * 0.35f);
            }

            private bool IsBuildGround(Vector2Int cell) =>
                _grid.Contains(cell) && !_cleared.Contains(cell) && !_blocked.Contains(cell) && !_roadCells.IsRoad(cell) && !_terrain.IsLiquid(cell);

            private void ShadeBlocked(float x, float z, float noise, ref Color color)
            {
                Vector2Int cell = _grid.WorldToCell(new Vector3(x, 0f, z));
                if (_blocked.Contains(cell))
                {
                    Vector3 centre = _grid.CellToWorld(cell);
                    float distance = Mathf.Sqrt((x - centre.x) * (x - centre.x) + (z - centre.z) * (z - centre.z));
                    float patch = 1f - TerrainNoise.SmoothStep(0.25f, 0.6f, distance + (noise - 0.5f) * 0.3f);
                    color = Color.Lerp(color, _rock * 0.85f, patch * 0.4f);
                }
            }

            // A cobbled road: irregular stones with dark mortar, worn edges and a lit rim so the way is readable.
            private void ShadeRoad(float x, float z, float noise, ref Color color, ref Color glow)
            {
                float distance = _road.DistanceTo(x, z);
                float wobble = (Mathf.PerlinNoise(x * 2.4f + _seed, z * 2.4f) - 0.5f) * 0.1f * _field.CellSize;
                float half = _halfWidth + wobble;

                float shoulder = 1f - TerrainNoise.SmoothStep(half, half + _field.CellSize * 0.22f, distance);
                if (shoulder <= 0f)
                {
                    return;
                }

                // Trodden earth that fades into the surrounding ground.
                color = Color.Lerp(color, _stone * 0.55f * (0.8f + 0.4f * noise), shoulder * 0.7f);

                float body = 1f - TerrainNoise.SmoothStep(half - 0.02f, half + 0.025f, distance);
                if (body <= 0f)
                {
                    return;
                }

                CobbleAt(x, z, out float mortar, out float tone);
                Color stone = _stone * (0.7f + 0.55f * tone) * (0.9f + 0.2f * noise);
                Color road = Color.Lerp(stone, stone * 0.35f, mortar);
                color = Color.Lerp(color, road, body);

                float rim = 1f - Mathf.Clamp01(Mathf.Abs(distance - (half - EdgeGlowWidth * 0.5f)) / EdgeGlowWidth);
                glow += _edgeGlow * rim * rim * EdgeGlowEmission;
                color = Color.Lerp(color, _edgeGlow * 0.8f, rim * rim * 0.5f);
            }

            // Jittered-grid cells: the distance to the nearest and second nearest centre gives stone and mortar.
            private static void CobbleAt(float x, float z, out float mortar, out float tone)
            {
                float u = x * StoneScale;
                float v = z * StoneScale;
                int cx = Mathf.FloorToInt(u);
                int cz = Mathf.FloorToInt(v);
                float best = float.MaxValue;
                float second = float.MaxValue;
                int bestX = 0;
                int bestZ = 0;

                for (int dz = -1; dz <= 1; dz++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = cx + dx;
                        int nz = cz + dz;
                        float px = nx + 0.2f + 0.6f * TerrainNoise.Hash(nx, nz, 1);
                        float pz = nz + 0.2f + 0.6f * TerrainNoise.Hash(nx, nz, 2);
                        float d = (u - px) * (u - px) + (v - pz) * (v - pz);
                        if (d < best)
                        {
                            second = best;
                            best = d;
                            bestX = nx;
                            bestZ = nz;
                        }
                        else if (d < second)
                        {
                            second = d;
                        }
                    }
                }

                float gap = Mathf.Sqrt(second) - Mathf.Sqrt(best);
                mortar = 1f - TerrainNoise.SmoothStep(0.03f, 0.16f, gap);
                tone = TerrainNoise.Hash(bestX, bestZ, 3);
            }
        }
    }
}
