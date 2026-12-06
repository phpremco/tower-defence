using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// An imported creature shown outside a fight (a menu turntable, the codex, an icon): its model standing on the
    /// ground in its idle cycle, posed at once so a single rendered frame already shows it at rest. Frees the model's
    /// graphs and material with its object.
    /// </summary>
    public sealed class CreatureDisplay : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private CreatureModel _model;
        private CreatureClips _clips;
        private float _scale;

        /// <summary>The clock it moves on; null for the game's (a scene shown while the game is held runs on its own).</summary>
        public System.Func<float> Clock { get; set; }

        /// <summary>Plays one of the creature's clips once over its cycle, from a clip time on; nothing when it has none of that role.</summary>
        public void Play(ModelClipRole role, float from = 0f)
        {
            int index = _model.Art.IndexOf(role);
            if (index >= 0)
            {
                _model.Player.PlayOnce(index, from);
            }
        }

        /// <summary>
        /// Rests at a time in a clip instead of in its idle. Two clips on top that cross-fade let up to a tenth of what
        /// lies under them through, and a clip that ends fades to it.
        /// </summary>
        public void Rest(ModelClipRole role, float seconds)
        {
            int index = _model.Art.IndexOf(role);
            if (index >= 0)
            {
                _clips.Scripted = true;
                _model.Player.Loop(index, 0f, seconds);
            }
        }

        /// <summary>Holds a clip on top at a time in it; the caller moves the time.</summary>
        public void Pose(ModelClipRole role, float seconds)
        {
            int index = _model.Art.IndexOf(role);
            if (index < 0)
            {
                return;
            }

            if (_model.Player.Once != index)
            {
                _model.Player.PlayOnce(index, seconds, true, 0f);
            }

            _model.Player.SetOnceTime(seconds);
        }

        public static Transform Build(Transform parent, EnemyDefinition definition)
        {
            var root = new GameObject($"{definition.name}_display").transform;
            root.SetParent(parent, false);
            var display = root.gameObject.AddComponent<CreatureDisplay>();
            ModelArtDefinition art = definition.Art;
            display._scale = definition.Scale * art.Scale;
            display._model = CreatureModel.Create(root, art, display._scale, ModelQuality.IsLow);
            // Shown as framed before the creatures were turned to walk head first: the face to the camera side (-Z).
            display._model.Root.localRotation = Quaternion.identity;
            display._clips = new CreatureClips(display._model.Player, art, System.Array.Empty<string>());
            display._clips.Restart();
            display._model.Player.Evaluate();
            Expose(display._model, art.DisplayExposure);
            if (art.BodyCentrePivot)
            {
                // A flyer's origin is its body centre: lift it so it hovers just clear of the floor it is shown on.
                display._model.Root.localPosition = Vector3.up * (art.Height * display._scale);
            }

            return root;
        }

        // A pale body (the Frost Warden's stone and ice) washes out white under a display stage's lights: its painted colour
        // is toned down on the display's own material copies, the glow left as it is.
        private static void Expose(CreatureModel model, float exposure)
        {
            if (Mathf.Approximately(exposure, 1f))
            {
                return;
            }

            foreach (Material material in model.Materials)
            {
                if (material.HasProperty(BaseColorId))
                {
                    Color colour = material.GetColor(BaseColorId);
                    material.SetColor(BaseColorId, new Color(colour.r * exposure, colour.g * exposure, colour.b * exposure, colour.a));
                }
            }
        }

        private void Update() => _clips.Tick(Clock != null ? Clock() : Time.deltaTime, 0f, false, false, _scale);

        private void OnDestroy() => _model?.Dispose();
    }
}
