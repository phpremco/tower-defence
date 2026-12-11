using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The heap of earth a digger pushes up while it travels under the ground (view only, <see cref="HiddenWindowView"/>):
    /// a low dome one unit across and one high, its rim ragged so it reads as churned earth and not as a stone, with a thin
    /// skirt below the ground line so it never floats on a slope. Built once and shared by every digger; the view scales it.
    /// </summary>
    public static class SandMoundMesh
    {
        private const int Segments = 28;
        private const int Rings = 7;
        // How far the rim strays from a circle, and how sharply the dome falls to it: a soft shoulder, then a quick drop.
        private const float RimRagged = 0.14f;
        private const float ShoulderPower = 0.65f;
        private const float SkirtDepth = 0.08f;
        private const float SkirtReach = 1.06f;
        // Lumps on the dome's face: turned-over earth catches the light in clumps, where a smooth dome reads as a cap or a jelly.
        private const float Lumps = 0.16f;

        private static Mesh _mesh;

        public static Mesh Shared => _mesh != null ? _mesh : _mesh = Build();

        private static Mesh Build()
        {
            // Rings from the crown (0) to the rim (Rings), then one skirt ring under the ground line.
            var vertices = new Vector3[1 + Segments * (Rings + 1)];
            vertices[0] = Vector3.up;
            for (int ring = 1; ring <= Rings + 1; ring++)
            {
                bool skirt = ring > Rings;
                float t = skirt ? 1f : ring / (float)Rings;
                for (int s = 0; s < Segments; s++)
                {
                    float angle = s * Mathf.PI * 2f / Segments;
                    float rim = 1f + RimRagged * Mathf.Sin(3f * angle + 1.3f) * Mathf.Cos(5f * angle);
                    float radius = 0.5f * t * rim * (skirt ? SkirtReach : 1f);
                    float lump = ring < Rings ? 1f + Lumps * Mathf.Sin(7f * angle + 2.1f * ring) * Mathf.Cos(4f * angle - 1.7f * ring) : 1f;
                    float height = skirt ? -SkirtDepth : Mathf.Pow(1f - t * t, ShoulderPower) * lump;
                    vertices[1 + (ring - 1) * Segments + s] = new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
                }
            }

            var triangles = new int[Segments * 3 + Segments * Rings * 6];
            int k = 0;
            for (int s = 0; s < Segments; s++)
            {
                triangles[k++] = 0;
                triangles[k++] = 1 + (s + 1) % Segments;
                triangles[k++] = 1 + s;
            }

            for (int ring = 1; ring <= Rings; ring++)
            {
                int inner = 1 + (ring - 1) * Segments;
                int outer = inner + Segments;
                for (int s = 0; s < Segments; s++)
                {
                    int next = (s + 1) % Segments;
                    triangles[k++] = inner + s;
                    triangles[k++] = inner + next;
                    triangles[k++] = outer + next;
                    triangles[k++] = inner + s;
                    triangles[k++] = outer + next;
                    triangles[k++] = outer + s;
                }
            }

            var mesh = new Mesh { name = "SandMound", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
