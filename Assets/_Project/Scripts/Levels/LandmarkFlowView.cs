using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Levels
{
    /// <summary>
    /// The streams of a landmark that flow (S5 M7a, the lava fall of Molten Stair), view only. A landmark is one mesh on
    /// one baked sheet whose every face has its own place, so nothing on it can move. This takes the parts painted in a
    /// corner of that sheet (<see cref="LevelLandmark.FlowAtlas"/>), lays them once more just over the piece with a
    /// pattern of hot streaks that runs along the fall, and lets sparks and steam burst where each stream lands.
    /// </summary>
    public sealed class LandmarkFlowView : MonoBehaviour
    {
        // A part smaller than this is a speck of lava on a rock that happens to lie in the same corner of the sheet.
        private const int LeastTriangles = 60;
        private const float SheetSteps = 4096f;
        private const float Skin = 0.025f;

        // The pattern: one tile of it across and along the fall, in the piece's own units.
        private const float TileAcross = 0.9f;
        private const float TileAlong = 1.9f;
        private const int TextureWidth = 64;
        private const int TextureHeight = 128;
        private const int Streaks = 46;
        private const float Emission = 1.5f;
        private const float Sway = 0.03f;
        private const float SwaySpeed = 1.3f;

        private const float FootHeight = 0.3f;
        private const float FootForward = 0.5f;
        private const float SparkRate = 30f;
        private const float SteamRate = 4f;
        private const float PoolLift = 0.35f;
        private const float PoolRadius = 1.1f;
        // Soft hot froth along the front of each foot, so a stream runs into the pool instead of ending on it.
        private const float BoilRate = 60f;
        private const float BoilForward = 0.2f;
        private const float BoilDepth = 0.22f;
        private const float PulseSpeed = 5f;
        private const float PulseDepth = 0.25f;
        private static readonly Color Cool = new Color(0.2f, 0.025f, 0.008f);
        private static readonly Color Warm = new Color(1f, 0.28f, 0.03f);
        private static readonly Color Hot = new Color(1f, 0.82f, 0.32f);
        private static readonly Color Spark = new Color(1f, 0.6f, 0.15f, 1f);
        private static readonly Color Boil = new Color(1f, 0.5f, 0.1f, 0.85f);
        private static readonly Color Steam = new Color(0.8f, 0.5f, 0.36f, 0.45f);
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

        private Mesh _mesh;
        private Material _material;
        private Texture2D _pattern;
        private Material _poolMaterial;
        private Color _poolColour;
        private float _speed;
        private float _offset;

        /// <summary>Lays the streams over the piece standing at this place; returns null when nothing on it flows.</summary>
        public static LandmarkFlowView Create(Transform parent, EnvironmentMesh piece, Matrix4x4 place, LevelLandmark landmark)
        {
            if (landmark.FlowAtlas.width <= 0f || landmark.FlowSpeed <= 0f || !piece.Mesh.isReadable)
            {
                return null;
            }

            var view = new GameObject($"Landmark flow {landmark.Mesh}").AddComponent<LandmarkFlowView>();
            view.transform.SetParent(parent, false);
            view.Build(piece, place, landmark);
            return view;
        }

        private void OnDestroy()
        {
            Destroy(_mesh);
            Destroy(_material);
            Destroy(_pattern);
            Destroy(_poolMaterial);
        }

        private void Build(EnvironmentMesh piece, Matrix4x4 place, LevelLandmark landmark)
        {
            _speed = landmark.FlowSpeed / TileAlong;
            Vector3[] positions = piece.Mesh.vertices;
            Vector3[] normals = piece.Mesh.normals;
            int[] triangles = piece.Mesh.triangles;
            var vertices = new List<Vector3>();
            var facing = new List<Vector3>();
            var uvs = new List<Vector2>();
            var faces = new List<int>();
            foreach (List<int> stream in Streams(piece.Mesh, triangles, landmark.FlowAtlas))
            {
                Vector3 foot = Vector3.zero;
                int feet = 0;
                float front = float.PositiveInfinity;
                float left = float.PositiveInfinity;
                float right = float.NegativeInfinity;
                foreach (int triangle in stream)
                {
                    for (int corner = 0; corner < 3; corner++)
                    {
                        int index = triangles[triangle * 3 + corner];
                        Vector3 at = piece.Node.MultiplyPoint3x4(positions[index]);
                        Vector3 outward = piece.Node.MultiplyVector(normals[index]).normalized;
                        faces.Add(vertices.Count);
                        vertices.Add(place.MultiplyPoint3x4(at + outward * Skin));
                        facing.Add(place.MultiplyVector(outward).normalized);
                        // Over the lip towards the front and then down: both run the same way along the fall.
                        uvs.Add(new Vector2(at.x / TileAcross, (at.y + at.z) / TileAlong));
                        if (at.y < FootHeight)
                        {
                            foot += at;
                            feet++;
                            front = Mathf.Min(front, at.z);
                            left = Mathf.Min(left, at.x);
                            right = Mathf.Max(right, at.x);
                        }
                    }
                }

                if (feet > 0)
                {
                    AddSplash(place.MultiplyPoint3x4(foot / feet + Vector3.back * FootForward));
                    var middle = new Vector3((left + right) * 0.5f, foot.y / feet, front - BoilForward);
                    AddBoil(place.MultiplyPoint3x4(middle) + Vector3.up * PoolLift, place.rotation, (right - left) * place.lossyScale.x);
                }
            }

            _mesh = new Mesh { name = "LandmarkFlow" };
            _mesh.SetVertices(vertices);
            _mesh.SetNormals(facing);
            _mesh.SetUVs(0, uvs);
            _mesh.SetTriangles(faces, 0);
            _mesh.RecalculateBounds();
            _pattern = Pattern();
            _material = PipelineMaterials.Lit();
            _material.SetColor(BaseColorId, Color.white);
            _material.SetTexture(BaseMapId, _pattern);
            _material.SetFloat(SmoothnessId, 0.2f);
            _material.EnableKeyword("_EMISSION");
            _material.SetTexture(EmissionMapId, _pattern);
            _material.SetColor(EmissionColorId, Color.white * Emission);
            var shown = gameObject.AddComponent<MeshRenderer>();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            shown.sharedMaterial = _material;
            shown.shadowCastingMode = ShadowCastingMode.Off;
        }

        // The islands of the sheet that lie in the flowing corner, as lists of triangles: faces that share an edge on the
        // sheet belong together.
        private static List<List<int>> Streams(Mesh mesh, int[] triangles, Rect atlas)
        {
            Vector2[] uv = mesh.uv;
            var first = new Dictionary<Vector2Int, int>();
            var root = new int[uv.Length];
            for (int i = 0; i < uv.Length; i++)
            {
                var key = new Vector2Int(Mathf.RoundToInt(uv[i].x * SheetSteps), Mathf.RoundToInt(uv[i].y * SheetSteps));
                if (!first.TryGetValue(key, out int same))
                {
                    first[key] = same = i;
                }

                root[i] = same;
            }

            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = Find(root, triangles[i]);
                root[Find(root, triangles[i + 1])] = a;
                root[Find(root, triangles[i + 2])] = a;
            }

            var islands = new Dictionary<int, List<int>>();
            var outside = new HashSet<int>();
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int island = Find(root, triangles[i]);
                if (!islands.TryGetValue(island, out List<int> list))
                {
                    islands[island] = list = new List<int>();
                }

                list.Add(i / 3);
                if (!atlas.Contains(uv[triangles[i]]) || !atlas.Contains(uv[triangles[i + 1]]) || !atlas.Contains(uv[triangles[i + 2]]))
                {
                    outside.Add(island);
                }
            }

            var streams = new List<List<int>>();
            foreach (KeyValuePair<int, List<int>> island in islands)
            {
                if (!outside.Contains(island.Key) && island.Value.Count >= LeastTriangles)
                {
                    streams.Add(island.Value);
                }
            }

            return streams;
        }

        private static int Find(int[] root, int index)
        {
            while (root[index] != index)
            {
                index = root[index] = root[root[index]];
            }

            return index;
        }

        // Long hot streaks on cooling crust, wrapped on both sides so the tile repeats without a seam.
        private static Texture2D Pattern()
        {
            var random = new System.Random(18);
            var centres = new Vector2[Streaks];
            var sizes = new Vector2[Streaks];
            var heats = new float[Streaks];
            for (int i = 0; i < Streaks; i++)
            {
                centres[i] = new Vector2((float)random.NextDouble(), (float)random.NextDouble());
                sizes[i] = new Vector2(0.03f + 0.07f * (float)random.NextDouble(), 0.08f + 0.2f * (float)random.NextDouble());
                heats[i] = i % 3 == 0 ? -0.55f : 0.25f + 0.5f * (float)random.NextDouble();
            }

            var pixels = new Color[TextureWidth * TextureHeight];
            for (int y = 0; y < TextureHeight; y++)
            {
                for (int x = 0; x < TextureWidth; x++)
                {
                    float heat = 0.32f;
                    for (int i = 0; i < Streaks; i++)
                    {
                        float dx = Wrapped((x + 0.5f) / TextureWidth - centres[i].x) / sizes[i].x;
                        float dy = Wrapped((y + 0.5f) / TextureHeight - centres[i].y) / sizes[i].y;
                        heat += heats[i] * Mathf.Exp(-dx * dx - dy * dy);
                    }

                    heat = Mathf.Clamp01(heat);
                    pixels[y * TextureWidth + x] = heat < 0.55f ? Color.Lerp(Cool, Warm, heat / 0.55f) : Color.Lerp(Warm, Hot, (heat - 0.55f) / 0.45f);
                }
            }

            var texture = new Texture2D(TextureWidth, TextureHeight, TextureFormat.RGBA32, true) { name = "LandmarkFlow", wrapMode = TextureWrapMode.Repeat };
            texture.SetPixels(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static float Wrapped(float difference) => difference - Mathf.Round(difference);

        // Where a stream lands: sparks thrown up and falling back, slow steam, and a hot pool that flares.
        private void AddSplash(Vector3 at)
        {
            ParticleSystem sparks = ParticleKit.Create(transform, "Splash", at, Spark, 0.4f, 0.9f, 0.1f, 0.24f, 1.4f, 3.4f, 1.1f, 60, 0.3f);
            ParticleSystem.ShapeModule shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 38f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            ParticleKit.SetRate(sparks, SparkRate);
            ParticleSystem steam = ParticleKit.UseSmoke(ParticleKit.Create(transform, "Steam", at, Steam, 1f, 2f, 0.5f, 1f, 0.3f, 0.8f, -0.06f, 20, 0.35f));
            ParticleKit.SetRate(steam, SteamRate);

            var holder = new GameObject("Splash pool").transform;
            holder.SetParent(transform, false);
            holder.position = at;
            Renderer pool = GlowDecal.PlacePool(holder, Spark, PoolRadius, PoolLift).GetComponent<Renderer>();
            if (_poolMaterial == null)
            {
                _poolMaterial = new Material(pool.sharedMaterial);
                _poolColour = Spark;
            }

            pool.sharedMaterial = _poolMaterial;
        }

        private void AddBoil(Vector3 at, Quaternion facing, float width)
        {
            ParticleSystem boil = ParticleKit.Create(transform, "Boil", at, Boil, 0.45f, 0.85f, 0.2f, 0.36f, 0.1f, 0.4f, -0.02f, 90, 0.1f);
            boil.transform.rotation = facing;
            ParticleSystem.ShapeModule shape = boil.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(width, 0.05f, BoilDepth);
            ParticleKit.SetRate(boil, BoilRate * width);
        }

        private void Update()
        {
            _offset = Mathf.Repeat(_offset + _speed * Time.deltaTime, 1f);
            // A little sideways too, so the streaks do not run down a ruler.
            var offset = new Vector2(Mathf.Sin(Time.time * SwaySpeed) * Sway, _offset);
            _material.SetTextureOffset(BaseMapId, offset);
            if (_poolMaterial != null)
            {
                GlowDecal.SetColour(_poolMaterial, _poolColour * (1f + PulseDepth * Mathf.Sin(Time.time * PulseSpeed)));
            }
        }
    }
}
