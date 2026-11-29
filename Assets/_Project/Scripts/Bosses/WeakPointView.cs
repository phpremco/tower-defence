using Game.Core;
using Game.Enemies;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// The weak point of a burrowing boss while its window is open (S5 3.8, decision D6; the curator's ruling after
    /// M3: a pulsing glow and a marker ring in the boss's colour): a light on the gland on its nape, and on the ground
    /// under it a ring that tightens as the window runs out, so "hit it now" reads at play zoom. The ring flashes
    /// white when the window is broken. View only: it listens to the <see cref="WeakPointWindow"/> and follows the
    /// boss's view.
    /// </summary>
    public sealed class WeakPointView : MonoBehaviour
    {
        public const string Bone = "WeakPoint";

        private const float RingInner = 0.82f;
        private const float RingWide = 3.2f;
        private const float RingTight = 1.8f;
        private const float RingHeight = 0.07f;
        private const float PulseSpeed = 9f;
        private const float PulseDepth = 0.3f;
        private const float LightIntensity = 9f;
        private const float LightRange = 5f;
        private const float BrokenSeconds = 0.6f;
        private const float BrokenGain = 2.5f;

        private static readonly Color Amber = new Color(1f, 0.62f, 0.15f, 1f);

        private WeakPointWindow _window;
        private EnemyView _boss;
        private Transform _ring;
        private Material _ringMaterial;
        private Light _light;
        private float _seconds = 1f;
        private float _age;
        private float _sinceBroken = float.PositiveInfinity;

        public static WeakPointView Create(Transform parent, WeakPointWindow window, EnemyView boss)
        {
            var go = new GameObject("WeakPoint");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<WeakPointView>();
            view._window = window;
            view._boss = boss;
            view._ring = GlowDecal.PlaceRing(go.transform, Amber, RingInner, 1f, RingHeight).transform;
            MeshRenderer renderer = view._ring.GetComponentInChildren<MeshRenderer>();
            if (renderer != null)
            {
                // Its own copy: the white flash of a broken window must not tint every amber ring on the field.
                view._ringMaterial = new Material(renderer.sharedMaterial);
                renderer.sharedMaterial = view._ringMaterial;
            }

            var lamp = new GameObject("Glow");
            lamp.transform.SetParent(go.transform, false);
            view._light = lamp.AddComponent<Light>();
            view._light.type = LightType.Point;
            view._light.color = Amber;
            view._light.range = LightRange;
            view._light.shadows = LightShadows.None;
            window.Opened += view.OnOpened;
            window.Extended += view.OnExtended;
            window.Broken += view.OnBroken;
            window.Closed += view.OnClosed;
            go.SetActive(false);
            return view;
        }

        private void OnDestroy()
        {
            if (_window != null)
            {
                _window.Opened -= OnOpened;
                _window.Extended -= OnExtended;
                _window.Broken -= OnBroken;
                _window.Closed -= OnClosed;
            }

            if (_ringMaterial != null)
            {
                Destroy(_ringMaterial);
            }
        }

        private void OnOpened(float seconds)
        {
            _seconds = Mathf.Max(0.1f, seconds);
            _age = 0f;
            _sinceBroken = float.PositiveInfinity;
            Tint(Amber);
            gameObject.SetActive(true);
            Follow();
        }

        private void OnExtended(float seconds) => _seconds += seconds;

        private void OnBroken() => _sinceBroken = 0f;

        private void OnClosed(float broken) => gameObject.SetActive(false);

        private void LateUpdate()
        {
            if (_boss == null || !_boss.gameObject.activeInHierarchy)
            {
                gameObject.SetActive(false);
                return;
            }

            float dt = Time.deltaTime;
            _age += dt;
            _sinceBroken += dt;
            Follow();
        }

        private void Follow()
        {
            Vector3 gland = _boss.SocketPosition(Bone);
            Vector3 feet = _boss.transform.position;
            float pulse = 1f + Mathf.Sin(_age * PulseSpeed) * PulseDepth;
            bool flash = _sinceBroken < BrokenSeconds;
            float left = 1f - Mathf.Clamp01(_age / _seconds);
            float radius = Mathf.Lerp(RingTight, RingWide, left);
            _ring.position = new Vector3(feet.x, feet.y + RingHeight, feet.z);
            _ring.localScale = new Vector3(radius, 1f, radius);
            _light.transform.position = gland;
            _light.intensity = LightIntensity * pulse * (flash ? BrokenGain : 1f);
            _light.color = flash ? Color.white : Amber;
            Tint(flash ? Color.white : Amber * (0.75f + 0.25f * pulse));
        }

        private void Tint(Color colour)
        {
            if (_ringMaterial != null)
            {
                GlowDecal.SetColour(_ringMaterial, colour);
            }
        }
    }
}
