using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.Towers
{
    /// <summary>
    /// What a burst of charge does to the look of a gun (S5, a lightning strike beside it), view only. A silenced gun
    /// crackles: sparks of the strike jump off it and a stuttering glow shorts over it until it fires again. A gun that feeds on the charge glows in the
    /// colony's own cold light, pulsing, for as long as it fires faster. Built on the first burst.
    /// </summary>
    [RequireComponent(typeof(Tower))]
    public sealed class TowerChargeView : MonoBehaviour
    {
        private const float Height = 0.75f;
        private const float JamSparkRate = 44f;
        private const float JamGlowSize = 1.5f;
        private const float JamGlowStrength = 0.9f;
        private const float JamFlickerSpeed = 37f;
        private const float GlowSize = 2.1f;
        private const float GlowStrength = 1.3f;
        private const float GlowPulseSpeed = 9f;
        private const float GlowPulse = 0.3f;
        private const float OverchargeSparkRate = 14f;

        // The strike's own pale yellow on a gun it silenced; the colony's cold blue-white on a gun it feeds.
        private static readonly Color JamColour = new Color(1f, 0.93f, 0.55f) * 2.4f;
        private static readonly Color FeedColour = new Color(0.62f, 0.86f, 1f);

        private Tower _tower;
        private ParticleSystem _jamSparks;
        private ParticleSystem _feedSparks;
        private BeamFlare _glow;
        private BeamFlare _jamGlow;
        private bool _jammed;
        private bool _fed;

        private void Awake()
        {
            _tower = GetComponent<Tower>();
            _tower.Jammed += OnCharged;
            _tower.Overcharged += OnCharged;
            enabled = false;
        }

        private void OnDestroy()
        {
            if (_tower != null)
            {
                _tower.Jammed -= OnCharged;
                _tower.Overcharged -= OnCharged;
            }
        }

        private void OnCharged(Tower tower, float seconds)
        {
            if (_jamSparks == null)
            {
                _jamSparks = ParticleKit.Create(transform, "JamSparks", Vector3.up * Height, JamColour, 0.2f, 0.5f, 0.07f, 0.16f, 1.5f, 4.5f, 1.4f, 60, 0.4f);
                _feedSparks = ParticleKit.Create(transform, "FeedSparks", Vector3.up * Height, FeedColour * 2.4f, 0.2f, 0.5f, 0.03f, 0.07f, 0.6f, 2f, -0.6f, 30, 0.4f);
                _glow = BeamFlare.Create(transform, "FeedGlow");
                _glow.Hide();
                _jamGlow = BeamFlare.Create(transform, "JamGlow");
                _jamGlow.Hide();
            }

            enabled = true;
        }

        private void Update()
        {
            bool jammed = _tower.IsJammed;
            bool fed = _tower.IsOvercharged;
            if (jammed != _jammed)
            {
                _jammed = jammed;
                ParticleKit.SetRate(_jamSparks, jammed ? JamSparkRate : 0f);
                if (!jammed)
                {
                    _jamGlow.Hide();
                }
            }

            if (jammed)
            {
                // An uneven stutter, not a pulse: the gun is shorting, not charging.
                float stutter = Mathf.Abs(Mathf.Sin(Time.time * JamFlickerSpeed) * Mathf.Sin(Time.time * JamFlickerSpeed * 0.37f));
                _jamGlow.Show(transform.position + Vector3.up * Height, JamGlowSize, JamColour, JamGlowStrength * stutter);
            }

            if (fed != _fed)
            {
                _fed = fed;
                ParticleKit.SetRate(_feedSparks, fed ? OverchargeSparkRate : 0f);
                if (!fed)
                {
                    _glow.Hide();
                }
            }

            if (fed)
            {
                float pulse = 1f - GlowPulse * (0.5f + 0.5f * Mathf.Sin(Time.time * GlowPulseSpeed));
                _glow.Show(transform.position + Vector3.up * Height, GlowSize, FeedColour, GlowStrength * pulse);
            }

            enabled = jammed || fed;
        }
    }
}
