using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Levels
{
    /// <summary>
    /// A hole in the ground with a real depth (S5 M7a, under the spans of Kestrel Drop), view only. The field's ground is
    /// a flat sheet, so the hole is opened as Gravemaw's fissure is: an opening at ground level clears the depth of what
    /// was drawn there (<c>Game/DepthPunch</c>, in two stages), and the rock walls below it are drawn after that. They
    /// step down in ledges and lose their light with the depth, to a dim glow at the bottom; loose rock lies on the rim.
    /// What hangs or falls in the hole must be drawn after it too: <see cref="InsideQueue"/>.
    /// Without the fissure's materials (a bare test) there is no hole, and the caller draws what it has.
    /// </summary>
    public sealed class ChasmView : MonoBehaviour
    {
        /// <summary>The render queue of things that reach below the ground in a chasm: after its walls.</summary>
        public const int InsideQueue = WallQueue + 1;

        // The fissure's opening is drawn at Geometry +1 and +2 (its materials hold that).
        private const int WallQueue = (int)RenderQueue.Geometry + 3;

        // Over the road's own surface; its pull towards the camera is far less than the fissure's, or the opening would
        // win from the bridge deck that lies a hand over it.
        private const float OpeningLift = 0.04f;
        private const float OpeningPull = 0.03f;
        private const float SideStep = 0.45f;
        private const float RimJitter = 0.2f;
        private const float RockStep = 0.75f;
        private const int FloorColour = 5;
        private const float FloorGlow = 0.5f;
        private const float FloorShare = 0.16f;

        // The walls, ring by ring from the rim down: how deep, and how far the ring stands in from the rim (a ledge where
        // the next one stands further in).
        private static readonly float[] Depths = { 0f, 0.45f, 0.6f, 1.5f, 1.75f, 2.9f, 3.2f, 5f };
        private static readonly float[] Insets = { 0f, 0.04f, 0.2f, 0.16f, 0.36f, 0.3f, 0.46f, 0.42f };

        // The colour of the wall under each ring: rock in shadow at the rim (as light as the rocks
        // on the ground, the far wall read as blocks hanging behind the bridge), nearly nothing at the bottom.
        private static readonly int[] BandColours = { 0, 1, 1, 2, 2, 3, 4 };
        private static readonly float[] Light = { 0.5f, 0.36f, 0.25f, 0.15f, 0.08f };
        private const float LooseRockShade = 0.72f;
        private static readonly int BiasId = Shader.PropertyToID("_Bias");

        private readonly List<Object> _owned = new List<Object>();

        /// <summary>Opens the hole; null without the materials that open it.</summary>
        /// <param name="along">The way along the bridge: the hole is <paramref name="length"/> long that way and <paramref name="width"/> across.</param>
        /// <param name="rock">The colour of the rock at the rim.</param>
        /// <param name="glow">The colour of the light at the bottom.</param>
        /// <param name="roadHalf">Half the width of the road across the hole: no loose rock lies on the rim there.</param>
        public static ChasmView Create(Transform parent, Vector3 centre, Vector3 along, float length, float width, float roadHalf, Color rock, Color glow)
        {
            BossFxArt art = BossFxArt.Active;
            if (art == null || art.FissurePunch == null || art.FissureClear == null)
            {
                return null;
            }

            var view = new GameObject("Chasm").AddComponent<ChasmView>();
            view.transform.SetParent(parent, false);
            // Local x runs along the bridge, z across it.
            view.transform.SetPositionAndRotation(centre, Quaternion.LookRotation(Vector3.Cross(along, Vector3.up), Vector3.up));
            // The same hole every time the level is built.
            Random.State state = Random.state;
            Random.InitState(Mathf.RoundToInt(centre.x * 31f + centre.z * 17f));
            view.Build(art, length * 0.5f, width * 0.5f, roadHalf, rock, glow);
            Random.state = state;
            return view;
        }

        private void OnDestroy()
        {
            foreach (Object owned in _owned)
            {
                Destroy(owned);
            }
        }

        private void Build(BossFxArt art, float halfLength, float halfWidth, float roadHalf, Color rock, Color glow)
        {
            List<Vector3> rim = Rim(halfLength, halfWidth, roadHalf);
            AddPiece("Opening", OpeningMesh(rim), Copy(art.FissurePunch), Copy(art.FissureClear));

            var colours = new Material[FloorColour + 1];
            for (int i = 0; i < Light.Length; i++)
            {
                colours[i] = Rock(rock * Light[i]);
                colours[i].renderQueue = WallQueue;
            }

            colours[FloorColour] = Own(SurfaceMaterials.Create(glow * FloorShare, FloorGlow, 0f));
            colours[FloorColour].renderQueue = WallQueue;
            AddPiece("Walls", WallMesh(rim), colours);
            AddPiece("Rim rocks", RimRocks(rim, roadHalf), Rock(rock), Rock(rock * LooseRockShade));
        }

        // The edge of the hole, counter-clockwise seen from above: ragged, but straight where the road meets it.
        private static List<Vector3> Rim(float halfLength, float halfWidth, float roadHalf)
        {
            var rim = new List<Vector3>();
            Side(rim, new Vector3(halfLength, 0f, -halfWidth), new Vector3(halfLength, 0f, halfWidth), roadHalf, true);
            Side(rim, new Vector3(halfLength, 0f, halfWidth), new Vector3(-halfLength, 0f, halfWidth), roadHalf, false);
            Side(rim, new Vector3(-halfLength, 0f, halfWidth), new Vector3(-halfLength, 0f, -halfWidth), roadHalf, true);
            Side(rim, new Vector3(-halfLength, 0f, -halfWidth), new Vector3(halfLength, 0f, -halfWidth), roadHalf, false);
            return rim;
        }

        private static void Side(List<Vector3> rim, Vector3 from, Vector3 to, float roadHalf, bool road)
        {
            int steps = Mathf.Max(2, Mathf.RoundToInt(Vector3.Distance(from, to) / SideStep));
            Vector3 outward = Vector3.Cross((to - from).normalized, Vector3.up) * -1f;
            for (int i = 0; i < steps; i++)
            {
                Vector3 at = Vector3.Lerp(from, to, i / (float)steps);
                bool straight = road && Mathf.Abs(at.z) < roadHalf + SideStep;
                rim.Add(straight ? at : at + outward * Random.Range(-RimJitter, RimJitter * 1.5f) + (to - from).normalized * Random.Range(-RimJitter, RimJitter) * 0.5f);
            }
        }

        // A fan over the rim, with the reveal data the punch shader reads: open over its whole length.
        private Mesh OpeningMesh(List<Vector3> rim)
        {
            var vertices = new List<Vector3> { Vector3.up * OpeningLift };
            var triangles = new List<int>();
            for (int i = 0; i < rim.Count; i++)
            {
                vertices.Add(rim[i] + Vector3.up * OpeningLift);
                triangles.Add(0);
                triangles.Add(1 + (i + 1) % rim.Count);
                triangles.Add(1 + i);
            }

            var zero = new Vector2[vertices.Count];
            var opaque = new Color[vertices.Count];
            for (int i = 0; i < opaque.Length; i++)
            {
                opaque[i] = Color.white;
            }

            var mesh = new Mesh { name = "ChasmOpening", subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetColors(opaque);
            mesh.SetUVs(1, zero);
            mesh.SetUVs(2, zero);
            mesh.SetUVs(3, zero);
            // Both stages draw the same opening.
            mesh.SetTriangles(triangles, 0);
            mesh.SetTriangles(triangles, 1);
            mesh.RecalculateBounds();
            _owned.Add(mesh);
            return mesh;
        }

        // Flat-shaded faces ring by ring, each ring of its own roughness, and the bottom.
        private Mesh WallMesh(List<Vector3> rim)
        {
            var vertices = new List<Vector3>();
            var faces = new List<int>[FloorColour + 1];
            for (int i = 0; i < faces.Length; i++)
            {
                faces[i] = new List<int>();
            }

            var ring = new List<Vector3>();
            foreach (Vector3 at in rim)
            {
                ring.Add(at + Vector3.up * OpeningLift);
            }

            for (int r = 1; r < Depths.Length; r++)
            {
                var next = new List<Vector3>();
                foreach (Vector3 at in rim)
                {
                    // In towards the middle line, so a narrow hole narrows as little as a wide one.
                    float x = Mathf.Sign(at.x) * Mathf.Max(0f, Mathf.Abs(at.x) - Insets[r] - Random.Range(0f, 0.16f));
                    float z = Mathf.Sign(at.z) * Mathf.Max(0f, Mathf.Abs(at.z) - Insets[r] - Random.Range(0f, 0.16f));
                    next.Add(new Vector3(x, -Depths[r] - Random.Range(0f, 0.12f), z));
                }

                for (int i = 0; i < ring.Count; i++)
                {
                    int j = (i + 1) % ring.Count;
                    Face(vertices, faces[BandColours[r - 1]], ring[i], next[i], next[j]);
                    Face(vertices, faces[BandColours[r - 1]], ring[i], next[j], ring[j]);
                }

                ring = next;
            }

            Vector3 bottom = Vector3.down * Depths[Depths.Length - 1];
            for (int i = 0; i < ring.Count; i++)
            {
                Face(vertices, faces[FloorColour], bottom, ring[(i + 1) % ring.Count], ring[i]);
            }

            return Finish("ChasmWalls", vertices, faces);
        }

        private static void Face(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c)
        {
            for (int i = 0; i < 3; i++)
            {
                triangles.Add(vertices.Count + i);
            }

            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
        }

        private Mesh Finish(string label, List<Vector3> vertices, List<int>[] faces)
        {
            var mesh = new Mesh { name = label, subMeshCount = faces.Length };
            mesh.SetVertices(vertices);
            for (int i = 0; i < faces.Length; i++)
            {
                mesh.SetTriangles(faces[i], i);
            }

            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _owned.Add(mesh);
            return mesh;
        }

        // Broken rock along the edge, so the hole is torn out of the ground instead of cut; none where the road comes in.
        private Mesh RimRocks(List<Vector3> rim, float roadHalf)
        {
            var builder = new PropMeshBuilder(2);
            float left = 0f;
            for (int i = 0; i < rim.Count; i++)
            {
                Vector3 from = rim[i];
                Vector3 to = rim[(i + 1) % rim.Count];
                left -= Vector3.Distance(from, to);
                if (left > 0f || Mathf.Abs(from.z) < roadHalf + 0.5f)
                {
                    continue;
                }

                left = RockStep * Random.Range(0.6f, 1.4f);
                float size = Random.Range(0.16f, 0.42f);
                Vector3 at = from * (1f + size * 0.25f / Mathf.Max(1f, from.magnitude)) + Vector3.up * (size * 0.1f);
                builder.AddBlob(at, new Vector3(size, size * Random.Range(0.5f, 0.9f), size * Random.Range(0.7f, 1.1f)), 4, 6, 0.28f, Random.Range(0, 1000), i % 2, true);
            }

            Mesh mesh = builder.ToMesh("ChasmRim");
            _owned.Add(mesh);
            return mesh;
        }

        private void AddPiece(string label, Mesh mesh, params Material[] materials)
        {
            var piece = new GameObject(label);
            piece.transform.SetParent(transform, false);
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            var shown = piece.AddComponent<MeshRenderer>();
            shown.sharedMaterials = materials;
            shown.shadowCastingMode = ShadowCastingMode.Off;
        }

        private Material Rock(Color colour)
        {
            colour.a = 1f;
            return Own(SurfaceMaterials.SetRim(SurfaceMaterials.Create(colour, 0f, 0.15f), colour, 0.15f));
        }

        private Material Copy(Material stage)
        {
            Material copy = Own(new Material(stage));
            copy.SetFloat(BiasId, OpeningPull);
            return copy;
        }

        private Material Own(Material material)
        {
            _owned.Add(material);
            return material;
        }
    }
}
