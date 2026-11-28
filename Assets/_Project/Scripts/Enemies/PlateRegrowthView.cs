using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Enemies
{
    /// <summary>
    /// S5 M4f, view only: the tell of a boss's plate growing back (<see cref="BossAbilityKind.Regrow"/>). A crown of
    /// crystal plates pushes out of the ground round the boss, leaning in over it, stands for a moment and closes onto
    /// the body, in the power's colour. Before it the regrowth was a puff of sparks ("I never saw it grow"). Built
    /// once per boss and reused for every pulse; it follows the boss while it shows and leaves the field with it.
    /// </summary>
    public sealed class PlateRegrowthView : MonoBehaviour
    {
        private const int Plates = 9;
        private const float GrowSeconds = 0.5f;
        private const float HoldSeconds = 1.3f;
        private const float CloseSeconds = 0.45f;
        // A plate comes up a little after its neighbour, so the crown runs round the boss instead of popping.
        private const float StaggerSeconds = 0.05f;
        private const float RingShare = 1.05f;
        private const float PlateHeight = 1.3f;
        private const float PlateWidth = 0.5f;
        private const float LeanDegrees = 24f;
        private const float Overshoot = 1.18f;
        // A glow that leaves the facets their shading: brighter and the bloom burns the plates to flat white cards.
        private const float Glow = 1.5f;
        private const float BodyShare = 0.8f;
        private const float Smoothness = 0.85f;
        private const float TallShare = 1.3f;
        private const float ShortShare = 0.85f;
        private const float CloseInShare = 0.6f;
        // The crystal mesh stands from 0.45 to 1.9 on its own axis: its foot is brought to the ground.
        private const float MeshFoot = 0.45f;
        private const float MeshLength = 1.45f;

        private static Mesh _mesh;

        private readonly Transform[] _plates = new Transform[Plates];
        private readonly Vector3[] _outward = new Vector3[Plates];
        private readonly float[] _sizes = new float[Plates];
        private Transform _target;
        private Material _material;
        private float _radius;
        private float _age = float.PositiveInfinity;

        /// <summary>Seconds one showing lasts.</summary>
        public static float Seconds => GrowSeconds + HoldSeconds + CloseSeconds + Plates * StaggerSeconds;

        /// <summary>True while the crown stands.</summary>
        public bool Showing => _age < Seconds;

        public static PlateRegrowthView Create(Transform parent, Transform target, float bodyHalfWidth)
        {
            var go = new GameObject("PlateRegrowth");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<PlateRegrowthView>();
            view._target = target;
            view._radius = Mathf.Max(0.5f, bodyHalfWidth) * RingShare;
            view.Build();
            go.SetActive(false);
            return view;
        }

        /// <summary>Raises the crown in this colour.</summary>
        public void Show(Color colour)
        {
            _material.SetColor("_BaseColor", colour * BodyShare);
            _material.SetColor("_EmissionColor", colour * Glow);
            _age = 0f;
            gameObject.SetActive(true);
            Pose();
        }

        private void Build()
        {
            if (_mesh == null)
            {
                _mesh = BaseModuleFactory.CoreCrystal();
            }

            _material = SurfaceMaterials.Create(Color.white, Glow, Smoothness);
            for (int i = 0; i < Plates; i++)
            {
                var plate = new GameObject("Plate", typeof(MeshFilter), typeof(MeshRenderer));
                plate.transform.SetParent(transform, false);
                plate.GetComponent<MeshFilter>().sharedMesh = _mesh;
                var meshRenderer = plate.GetComponent<MeshRenderer>();
                meshRenderer.sharedMaterial = _material;
                meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
                float angle = i / (float)Plates * 360f;
                _outward[i] = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                // Leaning in over the boss: the plates close like a shell.
                plate.transform.localRotation = Quaternion.AngleAxis(-LeanDegrees, Vector3.Cross(Vector3.up, _outward[i])) * Quaternion.Euler(0f, angle, 0f);
                // Every other plate stands taller, so the crown is jagged.
                _sizes[i] = i % 2 == 0 ? TallShare : ShortShare;
                _plates[i] = plate.transform;
            }
        }

        private void LateUpdate()
        {
            _age += Time.deltaTime;
            if (!Showing || _target == null)
            {
                gameObject.SetActive(false);
                return;
            }

            Pose();
        }

        private void Pose()
        {
            Vector3 at = _target.position;
            transform.position = new Vector3(at.x, 0f, at.z);
            for (int i = 0; i < Plates; i++)
            {
                float age = _age - i * StaggerSeconds;
                float size = Size(age) * _sizes[i];
                float height = size * PlateHeight / MeshLength;
                float width = Mathf.Min(1f, size) * PlateWidth;
                // While closing the plates slide in onto the body.
                float closing = Mathf.Clamp01((age - GrowSeconds - HoldSeconds) / CloseSeconds);
                Transform plate = _plates[i];
                plate.localPosition = _outward[i] * (_radius * (1f - closing * CloseInShare)) - plate.localRotation * Vector3.up * (MeshFoot * height);
                plate.localScale = new Vector3(width, height, width);
            }
        }

        // Up with a little overshoot, standing, then down into the body.
        private static float Size(float age)
        {
            if (age <= 0f)
            {
                return 0f;
            }

            if (age < GrowSeconds)
            {
                float t = age / GrowSeconds;
                return Mathf.Sin(t * Mathf.PI * 0.5f) * Mathf.Lerp(Overshoot, 1f, t * t);
            }

            if (age < GrowSeconds + HoldSeconds)
            {
                return 1f;
            }

            return 1f - Mathf.Clamp01((age - GrowSeconds - HoldSeconds) / CloseSeconds);
        }

        private void OnDestroy()
        {
            if (_material != null)
            {
                Destroy(_material);
            }
        }
    }
}
