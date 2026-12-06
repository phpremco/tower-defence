using Game.Core;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// Stands a level's landmarks (<see cref="LevelDefinition.Landmarks"/>) on its ground: the set's piece of that
    /// name at the cell's height, its own emission at the landmark's gain, and a pool or a ring of light on the ground
    /// round it in the landmark's colour (S5 M4e: a point light did not reach the ground under the game's camera).
    /// A set without the piece gets nothing. View only.
    /// </summary>
    public static class LandmarkBuilder
    {
        // The pieces are modelled with their front on Blender's -y, which the import leaves facing the camera (low z).
        private const float FrontToCamera = 0f;

        // Above the ground and its decals (GlowDecal's own height is for flat ground under a small crystal).
        private const float GlowLift = 0.08f;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        /// <summary>Returns how many landmarks were placed.</summary>
        public static int Build(LevelDefinition level, EnvironmentSet set, TerrainField field, EnvironmentInstancer instancer, Transform parent, bool low)
        {
            if (set == null || instancer == null)
            {
                return 0;
            }

            int placed = 0;
            foreach (LevelLandmark landmark in level.Landmarks)
            {
                EnvironmentMesh mesh = set.Landmark(landmark.Mesh);
                if (mesh == null)
                {
                    continue;
                }

                Vector3 at = level.Grid.CellToWorld(landmark.Cell);
                at.y = field.HeightAt(at.x, at.z);
                Quaternion facing = Quaternion.Euler(0f, FrontToCamera + landmark.Yaw, 0f);
                Material brighter = Brighter(mesh.MaterialFor(low), landmark.EmissionGain, instancer);
                Matrix4x4 place = Matrix4x4.TRS(at, facing, Vector3.one * landmark.Scale);
                instancer.Add(mesh, place, low, brighter);
                bool flows = LandmarkFlowView.Create(parent, mesh, place, landmark) != null;
                placed++;
                // A piece that flows lights its own feet. It stands in a pit, whose bank and whose own rock cut the one
                // flat glow to a pale slab with hard edges.
                if (!flows && landmark.GlowStrength > 0f && landmark.GlowRadius > 0f)
                {
                    AddGlow(landmark, at, level.CellSize, parent);
                }
            }

            return placed;
        }

        // The piece's material with its emission at the landmark's gain; null (the set's own) at a gain of 1.
        private static Material Brighter(Material source, float gain, EnvironmentInstancer instancer)
        {
            if (Mathf.Approximately(gain, 1f) || !source.HasProperty(EmissionColorId))
            {
                return null;
            }

            Material copy = instancer.Own(source);
            copy.SetColor(EmissionColorId, source.GetColor(EmissionColorId) * gain);
            return copy;
        }

        private static void AddGlow(LevelLandmark landmark, Vector3 at, float cellSize, Transform parent)
        {
            Transform holder = new GameObject($"Landmark glow {landmark.Mesh}").transform;
            holder.SetParent(parent, false);
            holder.position = at;
            Color colour = landmark.Glow * landmark.GlowStrength;
            float radius = landmark.GlowRadius * cellSize;
            if (landmark.GlowRing > 0f)
            {
                GlowDecal.PlaceRing(holder, colour, landmark.GlowRing * cellSize, radius, GlowLift);
            }
            else
            {
                GlowDecal.PlacePool(holder, colour, radius, GlowLift);
            }
        }
    }
}
