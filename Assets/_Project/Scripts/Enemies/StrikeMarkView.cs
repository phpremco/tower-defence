using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Enemies
{
    /// <summary>
    /// Round 88r, view only: the fanged mark of round 88p as a thing of its own, for the blows that are no braced
    /// strike of a body: under every gun a boss's volley flies at (it closes over the flight and snaps open when the
    /// bolt lands), under the thing a boss's beam burns, and round a boss whose pulse is about to go off. One flat
    /// card with the shared material of its edge (<see cref="GlowDecal.StrikeMarkMaterial(MarkEdge)"/>: the boss's
    /// strike theme says whether it is fangs, a lava crust, a zigzag of charge...), coloured through a property block.
    /// </summary>
    public sealed class StrikeMarkView : MonoBehaviour
    {
        private const float RingOuter = 1.25f;
        private const float RingInner = 0.5f;
        private const float RingHeight = 0.07f;
        private const float RingStartAlpha = 0.3f;
        private const float RingGlow = 2.4f;
        private const float RingHitGlow = 2.5f;
        private const float RingTurnDegrees = 70f;
        private const float RingPopSeconds = 0.2f;
        private const float RingPopGrowth = 2.1f;
        // A ring that was held at a radius of its own (a pulse's reach) is wide already: it only swells a little as it goes.
        private const float HeldPopGrowth = 1.2f;
        // A mark whose blow never came (its target was wrecked or sold under the bolt) fades this long after it was due.
        private const float OverdueSeconds = 0.25f;
        private const float HoldTurnSpeed = 50f;
        private const float HoldPulseSpeed = 9f;
        private const float HoldPulseDepth = 0.25f;

        private enum Phase
        {
            Off,
            Closing,
            Held,
            Popping,
        }

        private MeshRenderer _ring;
        private MaterialPropertyBlock _block;
        private Phase _phase;
        private Vector3 _ground;
        private Color _colour;
        private float _size = 1f;
        private float _seconds = 1f;
        private float _age;
        private float _spin;
        private float _radius;
        private bool _held;
        private float _popGrowth = RingPopGrowth;

        /// <summary>Where the mark lies while it shows.</summary>
        public Vector3 Ground => _ground;

        /// <summary>True from <see cref="Begin"/> until the blow it waits for has landed or is overdue.</summary>
        public bool IsClosing => _phase == Phase.Closing;

        /// <summary>True while anything of the mark is drawn (for probes and tests).</summary>
        public bool Showing => _phase != Phase.Off;

        public static StrikeMarkView Create(Transform parent, MarkEdge edge)
        {
            var go = new GameObject("StrikeMark");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = GlowDecal.Quad();
            var view = go.AddComponent<StrikeMarkView>();
            view._ring = go.AddComponent<MeshRenderer>();
            view._ring.sharedMaterial = GlowDecal.StrikeMarkMaterial(edge);
            view._ring.shadowCastingMode = ShadowCastingMode.Off;
            view._ring.receiveShadows = false;
            view._ring.lightProbeUsage = LightProbeUsage.Off;
            view._ring.reflectionProbeUsage = ReflectionProbeUsage.Off;
            view._block = new MaterialPropertyBlock();
            go.SetActive(false);
            return view;
        }

        /// <summary>A blow lands on this ground point after the given seconds: the mark closes on it until then.</summary>
        public void Begin(Vector3 ground, float seconds, float size, Color colour)
        {
            _ground = ground;
            _seconds = Mathf.Max(seconds, 0.01f);
            _size = size;
            _colour = colour;
            _age = 0f;
            _spin = Random.Range(0f, 360f);
            _phase = Phase.Closing;
            gameObject.SetActive(true);
            Draw();
        }

        /// <summary>
        /// Called every frame while something lasts: the ring lies at a radius round a point, turning slowly, at a
        /// strength of zero to one (a beam that burns its target, a pulse that is building). It is gone the frame
        /// after the last call, or snaps open on <see cref="Land"/>.
        /// </summary>
        public void Hold(Vector3 ground, float radius, float strength, Color colour)
        {
            if (_phase != Phase.Held)
            {
                _spin = Random.Range(0f, 360f);
                _age = 0f;
                gameObject.SetActive(true);
            }

            _phase = Phase.Held;
            _held = true;
            _ground = ground;
            _colour = colour;
            _radius = radius;
            float pulse = 1f - HoldPulseDepth * (0.5f + 0.5f * Mathf.Sin(_age * HoldPulseSpeed));
            Place(radius, _spin + _age * HoldTurnSpeed, Mathf.Lerp(RingStartAlpha, 1f, strength) * (1f + strength) * pulse);
        }

        /// <summary>The blow has landed: the mark snaps open and is gone.</summary>
        public void Land()
        {
            if (_phase == Phase.Off || _phase == Phase.Popping)
            {
                return;
            }

            _popGrowth = HeldPopGrowth;
            if (_phase == Phase.Closing)
            {
                _popGrowth = RingPopGrowth;
                _radius = RingInner * _size;
                _spin += RingTurnDegrees;
            }

            _phase = Phase.Popping;
            _age = 0f;
        }

        public void Clear()
        {
            _phase = Phase.Off;
            gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            _age += Time.deltaTime;
            switch (_phase)
            {
                case Phase.Closing:
                    if (_age > _seconds + OverdueSeconds)
                    {
                        Clear();
                        return;
                    }

                    Draw();
                    break;
                case Phase.Held:
                    // Nobody held it this frame: whatever it marked is over.
                    if (!_held)
                    {
                        Clear();
                    }

                    _held = false;
                    break;
                case Phase.Popping:
                    float pop = Mathf.Clamp01(_age / RingPopSeconds);
                    if (pop >= 1f)
                    {
                        Clear();
                        return;
                    }

                    Place(_radius * Mathf.Lerp(1f, _popGrowth, EaseOut(pop)), _spin, (1f - pop) * (1f - pop) * RingHitGlow);
                    break;
            }
        }

        private void Draw()
        {
            float share = Mathf.Clamp01(_age / _seconds);
            Place(Mathf.Lerp(RingOuter, RingInner, EaseOut(share)) * _size, _spin + share * RingTurnDegrees, Mathf.Lerp(RingStartAlpha, 1f, share) * (1f + share));
        }

        // The card lies flat; the ring of its fangs sits at the given radius. The material adds light, so its colour is its strength.
        private void Place(float radius, float turn, float strength)
        {
            Transform at = transform;
            at.SetPositionAndRotation(new Vector3(_ground.x, _ground.y + RingHeight, _ground.z), Quaternion.Euler(90f, turn, 0f));
            float width = radius * 2f / GlowDecal.MawRing;
            at.localScale = new Vector3(width, width, 1f);
            GlowDecal.SetMarkColour(_ring, _block, _colour * (RingGlow * strength));
        }

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
    }
}
