using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Hero
{
    /// <summary>
    /// Wide Slash, view only: every cut of the widened blade (<see cref="Commander.Slashed"/>) draws one arc of light
    /// in the blade's colour across the ground before him, as wide as his reach. The arc sweeps out from one side to the
    /// other in a blink (alternating sides, as his cuts do) and fades where it lies. One line, built once.
    /// </summary>
    public sealed class WideSlashView : MonoBehaviour
    {
        private const int Points = 20;
        private const float ArcDegrees = 170f;
        private const float SweepSeconds = 0.12f;
        private const float FadeSeconds = 0.26f;
        private const float Height = 0.75f;
        private const float Width = 0.7f;
        // The arc lies a little inside his reach: its outer edge is where the blade's tip passes.
        private const float RadiusShare = 0.85f;
        private const float Glow = 2.6f;
        private const float TailAlpha = 0.15f;

        private readonly Vector3[] _positions = new Vector3[Points];
        private Commander _hero;
        private LineRenderer _line;
        private Gradient _gradient;
        private readonly GradientColorKey[] _colours = new GradientColorKey[2];
        private readonly GradientAlphaKey[] _alphas = new GradientAlphaKey[3];
        private Color _colour;
        private Vector3 _centre;
        private Vector3 _facing = Vector3.forward;
        private float _radius;
        private float _age = float.PositiveInfinity;
        private float _side = 1f;

        public static WideSlashView Create(Transform parent, Commander hero, Color bladeColour)
        {
            var go = new GameObject("WideSlash");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<WideSlashView>();
            view.Build(hero, bladeColour);
            return view;
        }

        private void Build(Commander hero, Color bladeColour)
        {
            _hero = hero;
            _colour = bladeColour * Glow;
            _colour.a = 1f;
            _line = gameObject.AddComponent<LineRenderer>();
            _line.useWorldSpace = true;
            _line.positionCount = Points;
            _line.widthMultiplier = Width;
            _line.shadowCastingMode = ShadowCastingMode.Off;
            _line.receiveShadows = false;
            LineKit.UseBeam(_line);
            _gradient = new Gradient();
            _colours[0] = new GradientColorKey(_colour, 0f);
            _colours[1] = new GradientColorKey(_colour, 1f);
            _line.enabled = false;
            _hero.Slashed += OnSlashed;
        }

        private void OnDestroy()
        {
            if (_hero != null)
            {
                _hero.Slashed -= OnSlashed;
            }
        }

        private void OnSlashed(int bodies)
        {
            _centre = _hero.transform.position + Vector3.up * Height;
            _facing = _hero.Facing;
            _radius = _hero.MeleeReach * RadiusShare;
            _side = -_side;
            _age = 0f;
            _line.enabled = true;
            Lay(0f, 1f);
        }

        private void Update()
        {
            if (!_line.enabled)
            {
                return;
            }

            _age += Time.deltaTime;
            if (_age >= SweepSeconds + FadeSeconds)
            {
                _line.enabled = false;
                return;
            }

            float fade = 1f - Mathf.Clamp01((_age - SweepSeconds) / FadeSeconds);
            Lay(Mathf.Clamp01(_age / SweepSeconds), fade * fade);
        }

        // The arc from its starting side as far as the blade has come; its head is brightest, its tail thin.
        private void Lay(float swept, float strength)
        {
            float from = -ArcDegrees * 0.5f * _side;
            float to = from + ArcDegrees * Mathf.Max(swept, 0.05f) * _side;
            Quaternion facing = Quaternion.LookRotation(_facing, Vector3.up);
            for (int i = 0; i < Points; i++)
            {
                float angle = Mathf.Lerp(from, to, i / (Points - 1f));
                _positions[i] = _centre + facing * (Quaternion.Euler(0f, angle, 0f) * Vector3.forward) * _radius;
            }

            _line.SetPositions(_positions);
            _alphas[0] = new GradientAlphaKey(TailAlpha * strength, 0f);
            _alphas[1] = new GradientAlphaKey(strength, 0.8f);
            _alphas[2] = new GradientAlphaKey(strength, 1f);
            _gradient.SetKeys(_colours, _alphas);
            _line.colorGradient = _gradient;
        }
    }
}
