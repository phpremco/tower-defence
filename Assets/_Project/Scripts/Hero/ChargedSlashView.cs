using Game.Combat;
using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Hero
{
    /// <summary>
    /// Charged Slash (C2-F5b), view only. While the blade charges a glow gathers at his sword arm, growing and pulsing
    /// faster as the charge builds, and a faint arc on the ground before him widens to show where the blow will land. On
    /// release a broad arc of light sweeps across that swath with a flash (a real light on profiles that allow lights),
    /// both as strong as the charge was; a cancelled charge fades out. Listens to the commander's charge events only.
    /// </summary>
    public sealed class ChargedSlashView : MonoBehaviour
    {
        private const int Points = 24;
        private const float Height = 0.75f;
        private const float GlowHeight = 1.05f;
        private const float GlowForward = 0.45f;
        private const float GlowMinSize = 0.5f;
        private const float GlowMaxSize = 1.9f;
        private const float GlowMinStrength = 0.35f;
        private const float PulseSlow = 3f;
        private const float PulseFast = 13f;
        private const float PulseDepth = 0.18f;
        // At full charge the glow throbs harder, so the player can feel the moment to let go.
        private const float FullPulseDepth = 0.35f;
        private const float PreviewWidth = 0.12f;
        private const float PreviewMinAlpha = 0.18f;
        private const float PreviewMaxAlpha = 0.55f;
        private const float SlashMinWidth = 0.6f;
        private const float SlashMaxWidth = 1.3f;
        private const float SweepSeconds = 0.1f;
        private const float FadeSeconds = 0.38f;
        private const float CancelSeconds = 0.2f;
        private const float FlashMinSize = 1.6f;
        private const float FlashMaxSize = 4f;
        private const float LightMinIntensity = 2f;
        private const float LightMaxIntensity = 7f;
        private const float LightRangeScale = 2.2f;
        private const float Glow = 2.8f;
        private const float TailAlpha = 0.2f;
        private const float FullShare = 0.999f;

        private readonly Vector3[] _positions = new Vector3[Points];
        private readonly GradientColorKey[] _colours = new GradientColorKey[2];
        private readonly GradientAlphaKey[] _alphas = new GradientAlphaKey[3];
        private Commander _hero;
        private BeamFlare _glow;
        private LineRenderer _preview;
        private LineRenderer _slash;
        private Light _light;
        private Gradient _gradient;
        private Color _colour;
        private Vector3 _centre;
        private Vector3 _facing = Vector3.forward;
        private Vector3 _flashAt;
        private float _radius;
        private float _arc;
        private float _share;
        private float _clock;
        private float _slashAge = float.PositiveInfinity;
        private float _cancelLeft;

        public void Initialize(Commander hero, VfxQuality quality)
        {
            _hero = hero;
            _glow = BeamFlare.Create(transform, "ChargeGlow");
            _glow.Hide();
            _preview = Line("ChargePreview", PreviewWidth);
            _slash = Line("ChargedSlash", SlashMaxWidth);
            _gradient = new Gradient();
            if (quality.Lights)
            {
                _light = new GameObject("ChargedSlashLight").AddComponent<Light>();
                _light.transform.SetParent(transform, false);
                _light.type = LightType.Point;
                _light.shadows = LightShadows.None;
                _light.renderMode = LightRenderMode.ForcePixel;
                _light.enabled = false;
            }

            _hero.ChargeStarted += OnChargeStarted;
            _hero.ChargeReleased += OnChargeReleased;
            _hero.ChargeCancelled += OnChargeCancelled;
        }

        private LineRenderer Line(string name, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = Points;
            line.widthMultiplier = width;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            LineKit.UseBeam(line);
            line.enabled = false;
            return line;
        }

        private void OnDestroy()
        {
            if (_hero != null)
            {
                _hero.ChargeStarted -= OnChargeStarted;
                _hero.ChargeReleased -= OnChargeReleased;
                _hero.ChargeCancelled -= OnChargeCancelled;
            }
        }

        private void OnChargeStarted(HeroAbilityDefinition ability)
        {
            SetColour(ability.Tint);
            _radius = ability.Radius;
            _arc = ability.ArcDegrees;
            _clock = 0f;
            _cancelLeft = 0f;
            _preview.enabled = true;
        }

        private void OnChargeReleased(HeroAbilityDefinition ability, float share, int struck)
        {
            SetColour(ability.Tint);
            _radius = ability.Radius;
            _arc = ability.ArcDegrees;
            _share = share;
            _centre = _hero.transform.position + Vector3.up * Height;
            _facing = _hero.Facing;
            _flashAt = _centre + _facing * (_radius * 0.5f);
            _slashAge = 0f;
            _preview.enabled = false;
            _slash.widthMultiplier = Mathf.Lerp(SlashMinWidth, SlashMaxWidth, share);
            _slash.enabled = true;
            _glow.Hide();
            if (_light != null)
            {
                _light.color = _colour;
                _light.range = _radius * LightRangeScale;
                _light.transform.position = _flashAt + Vector3.up;
                _light.enabled = true;
            }
        }

        private void OnChargeCancelled()
        {
            _preview.enabled = false;
            _cancelLeft = CancelSeconds;
        }

        private void SetColour(Color tint)
        {
            _colour = tint * Glow;
            _colour.a = 1f;
            _colours[0] = new GradientColorKey(_colour, 0f);
            _colours[1] = new GradientColorKey(_colour, 1f);
        }

        private void LateUpdate()
        {
            if (_hero.IsCharging)
            {
                Charge(Time.deltaTime);
            }
            else if (_cancelLeft > 0f)
            {
                FadeOut(Time.deltaTime);
            }

            if (_slash.enabled)
            {
                Slash(Time.deltaTime);
            }
        }

        private void Charge(float seconds)
        {
            _share = _hero.ChargeShare;
            _clock += seconds * Mathf.Lerp(PulseSlow, PulseFast, _share);
            float depth = _share >= FullShare ? FullPulseDepth : PulseDepth;
            float pulse = 1f + depth * Mathf.Sin(_clock);
            Vector3 hero = _hero.transform.position;
            float size = Mathf.Lerp(GlowMinSize, GlowMaxSize, _share) * pulse;
            _glow.Show(GlowAt(hero), size, _colour, Mathf.Lerp(GlowMinStrength, 1f, _share));

            // The ground arc shows the swath the blow will cover; it brightens as the blow grows.
            _centre = hero + Vector3.up * Height;
            _facing = _hero.Facing;
            Lay(_preview, 1f, Mathf.Lerp(PreviewMinAlpha, PreviewMaxAlpha, _share) * pulse);
        }

        private Vector3 GlowAt(Vector3 hero) => hero + Vector3.up * GlowHeight + _hero.Facing * GlowForward;

        private void FadeOut(float seconds)
        {
            _cancelLeft -= seconds;
            if (_cancelLeft <= 0f)
            {
                _glow.Hide();
                return;
            }

            float left = _cancelLeft / CancelSeconds;
            _glow.Show(GlowAt(_hero.transform.position), Mathf.Lerp(GlowMinSize, GlowMaxSize, _share) * left, _colour, left);
        }

        private void Slash(float seconds)
        {
            _slashAge += seconds;
            if (_slashAge >= SweepSeconds + FadeSeconds)
            {
                _slash.enabled = false;
                _glow.Hide();
                if (_light != null)
                {
                    _light.enabled = false;
                }

                return;
            }

            float fade = 1f - Mathf.Clamp01((_slashAge - SweepSeconds) / FadeSeconds);
            float strength = fade * fade;
            Lay(_slash, Mathf.Clamp01(_slashAge / SweepSeconds), strength);
            _glow.Show(_flashAt, Mathf.Lerp(FlashMinSize, FlashMaxSize, _share), _colour, strength);
            if (_light != null)
            {
                _light.intensity = Mathf.Lerp(LightMinIntensity, LightMaxIntensity, _share) * strength;
            }
        }

        // The arc from the left of his facing as far as the sweep has come; its head is brightest, its tail thin.
        private void Lay(LineRenderer line, float swept, float strength)
        {
            float from = -_arc * 0.5f;
            float to = from + _arc * Mathf.Max(swept, 0.05f);
            Quaternion facing = Quaternion.LookRotation(_facing, Vector3.up);
            for (int i = 0; i < Points; i++)
            {
                float angle = Mathf.Lerp(from, to, i / (Points - 1f));
                _positions[i] = _centre + facing * (Quaternion.Euler(0f, angle, 0f) * Vector3.forward) * _radius;
            }

            line.SetPositions(_positions);
            _alphas[0] = new GradientAlphaKey(TailAlpha * strength, 0f);
            _alphas[1] = new GradientAlphaKey(strength, 0.8f);
            _alphas[2] = new GradientAlphaKey(strength, 1f);
            _gradient.SetKeys(_colours, _alphas);
            line.colorGradient = _gradient;
        }
    }
}
