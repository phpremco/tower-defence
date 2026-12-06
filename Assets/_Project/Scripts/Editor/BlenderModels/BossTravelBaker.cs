using System.Collections.Generic;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// S5 M7b: measures how far a fixed-pivot travel clip has carried the body on each of its frames and writes it to the
    /// clip (<see cref="ModelClip.TravelAt"/>), for the clips whose creature's own position moves along with the body: the
    /// middle of its spine ahead of where the same bones are in the idle pose. Runs in the creature build and on its own
    /// from the menu; running it again gives the same data.
    /// </summary>
    public static class BossTravelBaker
    {
        private const float FramesPerSecond = 30f;

        private static readonly Dictionary<string, (ModelClipRole Clip, string[] Spine)> Measured = new Dictionary<string, (ModelClipRole, string[])>
        {
            { "Gravemaw", (ModelClipRole.SurfaceThrow, new[] { "Seg_1", "Seg_2", "Seg_3", "Seg_5" }) },
        };

        [MenuItem("Tools/Generate/Boss Clip Travel")]
        public static void BakeAll()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:ModelArtDefinition"))
            {
                Bake(AssetDatabase.LoadAssetAtPath<ModelArtDefinition>(AssetDatabase.GUIDToAssetPath(guid)));
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>Writes the travel of the art's measured clip; art without one is left alone.</summary>
        public static void Bake(ModelArtDefinition art)
        {
            if (art == null || !Measured.TryGetValue(art.name, out (ModelClipRole Clip, string[] Spine) row))
            {
                return;
            }

            int index = art.IndexOf(row.Clip);
            if (index < 0 || art.IndexOf(ModelClipRole.Idle) < 0)
            {
                throw new System.InvalidOperationException($"{art.name}: no {row.Clip} or idle clip to measure.");
            }

            float[] travel = Measure(art, art.Clips[index], row.Spine);
            var so = new SerializedObject(art);
            SerializedProperty array = so.FindProperty("_clips").GetArrayElementAtIndex(index).FindPropertyRelative("_travel");
            array.arraySize = travel.Length;
            for (int i = 0; i < travel.Length; i++)
            {
                array.GetArrayElementAtIndex(i).floatValue = travel[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(art);
        }

        // From the pivot to the clip's end offset, never back: a rearing spine leans behind the pivot without going there.
        private static float[] Measure(ModelArtDefinition art, ModelClip clip, string[] spine)
        {
            var holder = new GameObject("TravelProbe") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                ArtModel model = ArtModel.CreateSampled(holder.transform, art, ownMaterial: false);
                model.Sample(ModelClipRole.Idle, 0f, true);
                float rest = Middle(model, art, spine);
                var travel = new float[Mathf.RoundToInt(clip.Length * FramesPerSecond) + 1];
                float reached = 0f;
                for (int i = 0; i < travel.Length; i++)
                {
                    model.Sample(clip.Role, i / FramesPerSecond, false);
                    reached = Mathf.Clamp(Middle(model, art, spine) - rest, reached, clip.EndOffset.x);
                    travel[i] = reached;
                }

                travel[travel.Length - 1] = clip.EndOffset.x;
                return travel;
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
        }

        // How far ahead (the way the creature faces) the middle of the spine is, in model units.
        private static float Middle(ArtModel model, ModelArtDefinition art, string[] spine)
        {
            float ahead = 0f;
            foreach (string name in spine)
            {
                Transform bone = model.Find(name);
                if (bone == null)
                {
                    throw new System.InvalidOperationException($"{art.name}: no {name} bone.");
                }

                // The exports face -Z.
                ahead -= model.Root.InverseTransformPoint(bone.position).z;
            }

            return ahead / spine.Length;
        }
    }
}
