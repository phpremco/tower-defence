using Game.Combat;
using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Hero
{
    /// <summary>
    /// What the hero's abilities and reloads look like: the shockwave from the effect library (rings, glow, refraction,
    /// sparks, shards and dust; without the library's art a plain dust ring under the hero view's ring), a welding beam from
    /// the hero to the gate with green sparks for a repair, and a short glint at the gun when it reloads (yellow when a perk
    /// makes it fast), and a ring of sparks in the Dash's colour where a dash leaves the ground (C2-F5c). Listens to the
    /// commander's events only.
    /// </summary>
    public sealed class HeroAbilityView : MonoBehaviour
    {
        private const float BeamSeconds = 2f;
        private const float BeamWidth = 0.07f;
        private const float BeamHeight = 0.9f;
        private const float BeamFlicker = 22f;
        // README (rig): in Repair the left fist aims the beam, so the beam leaves this socket when the figure has it.
        private const string BeamSocket = "Weapon_L";
        // The soft glows at the fist and on the gate, as multiples of the beam's width.
        private const float SourceFlareScale = 4f;
        private const float ImpactFlareScale = 6f;
        private const int DustCount = 36;
        private const int WeldCount = 4;
        private const float WeldInterval = 0.12f;
        private const int GlintCount = 6;
        private const float GlintHeight = 1.1f;
        private static readonly Color DustColor = new Color(0.62f, 0.56f, 0.48f, 0.7f);
        private static readonly Color WeldColor = new Color(0.45f, 1f, 0.55f);
        // Field Repair on a gun in reach: a burst of sparks on it, more than one tick of the gate's weld.
        private const int MendSparkCount = 14;
        private static readonly Color ReloadColor = new Color(0.35f, 0.95f, 1f);
        private static readonly Color FastReloadColor = new Color(1f, 0.9f, 0.35f);
        // The Dash's burst: sparks blown flat out of the jets where he leaves, quicker and wider than the reload's glint.
        private const int DashSparkCount = 28;
        private const float DashSparkSpeed = 4.5f;
        private const float DashSparkHeight = 0.3f;

        private Commander _hero;
        private ParticleSystem _dust;
        private ShockwaveView _shockwave;
        private ShockwaveVfxDefinition _shockwaveVfx;
        private ParticleSystem _weld;
        private ParticleSystem _glint;
        private ParticleSystem _dashBurst;
        private LineRenderer _beam;
        private BeamFlare _source;
        private BeamFlare _impact;
        private Transform _fist;
        private bool _fistSearched;
        private float _beamLeft;
        private int _dashSparks;
        private float _nextWeld;
        private Color _beamColor;

        public void Initialize(Commander hero, VfxQuality quality)
        {
            _hero = hero;
            float particleScale = quality.ParticleScale;
            _shockwaveVfx = Services.TryGet(out VfxLibrary library) ? library.Shockwave : null;
            if (_shockwaveVfx != null)
            {
                // Under the level, not the hero: a wave stays where it was struck when he walks on.
                _shockwave = ShockwaveView.Create(transform.parent, quality);
            }
            else
            {
                _dust = ParticleKit.UseSmoke(ParticleKit.Create(transform, "AbilityDust", new Vector3(0f, 0.1f, 0f), DustColor, 0.6f, 1.1f, 0.12f, 0.3f, 2.5f, 4.5f, -0.05f, Scaled(DustCount * 2, particleScale), 0.3f));
            }

            _weld = ParticleKit.Create(transform.parent, "WeldSparks", Vector3.zero, WeldColor * 2f, 0.2f, 0.45f, 0.02f, 0.05f, 1f, 2.5f, 1.5f, Scaled(60, particleScale), 0.1f);
            _glint = ParticleKit.Create(transform, "ReloadGlint", new Vector3(0f, GlintHeight, 0f), ReloadColor * 2f, 0.15f, 0.3f, 0.03f, 0.07f, 0.4f, 1.2f, 0f, Scaled(20, particleScale), 0.08f);
            // Under the level, not the hero: the burst stays where he left while he is already far away.
            _dashBurst = ParticleKit.Create(transform.parent, "DashBurst", Vector3.zero, ReloadColor * 2f, 0.25f, 0.5f, 0.08f, 0.15f, 0f, 0f, 0f, Scaled(DashSparkCount * 2, particleScale), 0.1f);
            _dashSparks = Scaled(DashSparkCount, particleScale);

            var beamGo = new GameObject("RepairBeam");
            beamGo.transform.SetParent(transform, false);
            _beam = beamGo.AddComponent<LineRenderer>();
            _beam.useWorldSpace = true;
            _beam.widthMultiplier = BeamWidth;
            LineKit.UseFlaredBeam(_beam);
            _beam.shadowCastingMode = ShadowCastingMode.Off;
            _beam.enabled = false;
            _source = BeamFlare.Create(transform, "RepairSource");
            _impact = BeamFlare.Create(transform, "RepairImpact");

            _hero.AbilityUsed += OnAbilityUsed;
            _hero.Reloading += OnReloading;
            _hero.StructureMended += OnStructureMended;
            _hero.Dashed += OnDashed;
        }

        private static int Scaled(int count, float scale) => Mathf.Max(1, Mathf.RoundToInt(count * scale));

        private void OnDestroy()
        {
            if (_hero != null)
            {
                _hero.AbilityUsed -= OnAbilityUsed;
                _hero.Reloading -= OnReloading;
                _hero.StructureMended -= OnStructureMended;
                _hero.Dashed -= OnDashed;
            }

            if (_weld != null)
            {
                Destroy(_weld.gameObject);
            }

            if (_shockwave != null)
            {
                Destroy(_shockwave.gameObject);
            }

            if (_dashBurst != null)
            {
                Destroy(_dashBurst.gameObject);
            }
        }

        private void OnAbilityUsed(int slot, HeroAbilityDefinition ability, Vector3 position)
        {
            switch (ability.Kind)
            {
                case HeroAbilityKind.Shockwave:
                    if (_shockwave != null)
                    {
                        // The fist lands a moment after the ability is used (HeroArtView); the wave leaves with it.
                        _shockwave.Play(position, ability.Radius, ability.Tint, _shockwaveVfx, HeroArtView.AbilityLeadSeconds);
                    }
                    else
                    {
                        EmitRing(_dust, DustCount, ability.Radius * 0.5f);
                    }

                    break;
                case HeroAbilityKind.GateRepair:
                case HeroAbilityKind.FieldRepair:
                    _beamLeft = BeamSeconds;
                    _beamColor = Color.Lerp(ability.Tint, Color.white, 0.3f);
                    _beam.enabled = true;
                    break;
            }
        }

        // A placeholder for the weld beams to each gun (S5 3.7): the sparks of the gate's weld, once, on the mended gun.
        private void OnStructureMended(Vector3 hero, Vector3 gun)
        {
            _weld.transform.position = gun + Vector3.up * BeamHeight;
            _weld.Emit(MendSparkCount);
        }

        // The jets kick a flat ring of sparks in the Dash's colour off the ground he leaves.
        private void OnDashed(HeroAbilityDefinition dash, Vector3 from, Vector3 to)
        {
            ParticleSystem.MainModule main = _dashBurst.main;
            main.startColor = Color.Lerp(dash.Tint, Color.white, 0.3f) * 2f;
            _dashBurst.transform.position = from + Vector3.up * DashSparkHeight;
            EmitRing(_dashBurst, _dashSparks, DashSparkSpeed);
        }

        // The dust leaves the hero outwards along the ground, so the ring reads as a blast and not a puff.
        private static void EmitRing(ParticleSystem system, int count, float speed)
        {
            var emit = new ParticleSystem.EmitParams();
            Vector3 centre = system.transform.position;
            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2f / count;
                var direction = new Vector3(Mathf.Cos(angle), 0.08f, Mathf.Sin(angle));
                emit.position = centre + direction * 0.3f;
                emit.velocity = direction * (speed + Random.Range(0f, 1.2f));
                emit.applyShapeToPosition = false;
                system.Emit(emit, 1);
            }
        }

        private void OnReloading(float seconds)
        {
            bool fast = _hero.Perks.ReloadMultiplier < 1f;
            ParticleSystem.MainModule main = _glint.main;
            main.startColor = (fast ? FastReloadColor : ReloadColor) * 2f;
            _glint.Emit(GlintCount);
        }

        private void LateUpdate()
        {
            if (_beamLeft <= 0f)
            {
                return;
            }

            _beamLeft -= Time.deltaTime;
            if (_beamLeft <= 0f || _hero.IsDown)
            {
                _beamLeft = 0f;
                _beam.enabled = false;
                _source.Hide();
                _impact.Hide();
                return;
            }

            Transform fist = Fist();
            Vector3 from = fist != null ? fist.position : _hero.transform.position + Vector3.up * BeamHeight;
            Vector3 to = _hero.GuardedPosition + Vector3.up * BeamHeight;
            LineKit.Straight(_beam, from, to, LineKit.FlaredEndWidth);
            float flicker = 0.75f + 0.25f * Mathf.Sin(Time.time * BeamFlicker);
            float fade = Mathf.Clamp01(_beamLeft / 0.3f);
            Color colour = _beamColor * flicker;
            colour.a = fade;
            _beam.startColor = colour;
            _beam.endColor = colour;
            _source.Show(from, BeamWidth * SourceFlareScale, colour, fade);
            _impact.Show(to, BeamWidth * ImpactFlareScale, colour, fade);

            _nextWeld -= Time.deltaTime;
            if (_nextWeld <= 0f)
            {
                _nextWeld = WeldInterval;
                _weld.transform.position = to;
                _weld.Emit(WeldCount);
            }
        }

        // The figure is built after this view, so the fist is looked up the first time a beam needs it.
        private Transform Fist()
        {
            if (!_fistSearched)
            {
                _fistSearched = true;
                foreach (Transform child in _hero.GetComponentsInChildren<Transform>())
                {
                    if (child.name == BeamSocket)
                    {
                        _fist = child;
                        break;
                    }
                }
            }

            return _fist;
        }
    }
}
