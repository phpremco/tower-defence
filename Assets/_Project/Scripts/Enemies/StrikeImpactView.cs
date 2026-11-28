using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Enemies
{
    /// <summary>
    /// Round 88r, view only: what a creature's blow leaves on the thing it hit, by its <see cref="StrikeTheme"/> and in
    /// its strike colour: a flash that lights the ground round it for a blink, a shock ring that runs out over the
    /// ground with the edge of the theme, streaks, what breaks or splashes off, what rises after it, and a mark that
    /// stays for a second or two (a scorch that cools, a pool that is eaten away, a star of slivers, a rake of claws,
    /// a crackle of charge). Bold on purpose (Remco: "the attack effects may be really bold"), but short and no wider
    /// than a few cells, so a gun under it is hidden for a blink only. One per creature that needs it, built once and
    /// reused for every blow; it goes off the field with its creature. On the Low profile it throws half the
    /// particles and casts no light.
    /// </summary>
    public sealed class StrikeImpactView : MonoBehaviour
    {
        private const float FlashSeconds = 0.08f;
        private const float FlashSize = 3f;
        private const float FlashBrightness = 4.5f;
        // The light of the flash on the ground and the guns round it (High profile only): a point light that is gone
        // in a few frames.
        private const float LightSeconds = 0.22f;
        private const float LightRange = 4.5f;
        private const float LightPeak = 8f;
        private const float LightHeight = 0.9f;
        // The shock ring: from this radius to that one (cells), in this many seconds, fading as it runs.
        private const float WaveSeconds = 0.34f;
        private const float WaveFrom = 0.35f;
        private const float WaveTo = 1.9f;
        private const float WaveGlow = 4f;
        private const float WaveFadePower = 1.3f;
        // The mark that stays is lit well over its look's own glow and holds it for most of its time: on a pale road an
        // additive mark is otherwise gone in a blink.
        private const float DecalBoost = 1.8f;
        private const float DecalFadePower = 1.2f;
        private const float WaveHeight = 0.085f;
        private const float BurstShare = 1.5f;
        private const float SparkBrightness = 4f;
        private const float StreakStretch = 0.06f;
        private const float LowParticleShare = 0.5f;
        private const float DecalHeight = 0.075f;
        private const float PoolHeight = 0.05f;
        // The mark on the ground starts in the hot colour and cools to this share of the strike colour while it fades.
        private const float CooledShare = 0.55f;
        private const float DecalPopSeconds = 0.07f;
        private const float DecalPopFrom = 0.55f;
        // A rake of claws lies across the target, square to the camera, turned a little differently every time.
        private const float ClawTurn = 40f;
        private const float ClawFoot = 0.7f;
        private const float MaxClawScale = 1.3f;
        // The crackle after a blow of charge: short arcs that jump round the target for a blink.
        private const int Crackles = 3;
        private const int CracklePoints = 6;
        private const float CrackleSeconds = 0.26f;
        private const float CrackleFlicker = 0.04f;
        private const float CrackleReach = 0.75f;
        private const float CrackleWidth = 0.07f;
        private const float CrackleGlow = 1f;

        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        private StrikeLook _look;
        private Color _colour;
        private Color _hot;
        private MaterialPropertyBlock _block;
        private ParticleSystem _flash;
        private ParticleSystem _sparks;
        private ParticleSystem _chips;
        private ParticleSystem _wisps;
        private ParticleSystem _pool;
        private MeshRenderer _decal;
        private MeshRenderer _wave;
        private Light _light;
        private float _waveTurn;
        private LineRenderer[] _crackles;
        private Camera _eye;
        private Vector3 _at;
        private float _scale = 1f;
        private float _age = float.PositiveInfinity;
        private float _flicker;

        public static StrikeImpactView Create(Transform parent, StrikeTheme theme, Color colour)
        {
            var go = new GameObject("StrikeImpact");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<StrikeImpactView>();
            view._look = StrikeLook.For(theme);
            view._colour = colour;
            view._hot = view._look.Hot(colour);
            view.Build();
            go.SetActive(false);
            return view;
        }

        private void Build()
        {
            StrikeLook look = _look;
            _block = new MaterialPropertyBlock();
            _flash = Brighten(ParticleKit.Create(transform, "Flash", Vector3.zero, _hot, FlashSeconds, FlashSeconds, 1f, 1f, 0f, 0f, 0f, 2, 0f), FlashBrightness);
            _sparks = ParticleKit.Create(transform, "Sparks", Vector3.zero, _hot, look.SparkSeconds * 0.5f, look.SparkSeconds, 0.1f, 0.2f, look.SparkSpeed * 0.4f, look.SparkSpeed, 1.3f, look.Sparks * 4, 0.12f);
            var streaks = _sparks.GetComponent<ParticleSystemRenderer>();
            streaks.renderMode = ParticleSystemRenderMode.Stretch;
            streaks.lengthScale = look.SparkLength;
            streaks.velocityScale = StreakStretch;
            Brighten(_sparks, SparkBrightness);

            _chips = ParticleKit.Create(transform, "Chips", Vector3.zero, look.ChipCovering ? look.Chip(_colour) : _hot, look.ChipSeconds * 0.6f, look.ChipSeconds, look.ChipSize * 0.5f, look.ChipSize, look.ChipSpeed * 0.35f, look.ChipSpeed, look.ChipGravity, look.Chips * 4, 0.18f);
            if (look.ChipCovering)
            {
                ParticleKit.UseCoveringCell(_chips, look.ChipCell);
            }
            else
            {
                Brighten(ParticleKit.UseCell(_chips, look.ChipCell), look.ChipGlow);
            }

            if (look.Wisps > 0)
            {
                // Negative gravity: they rise and swell, as smoke does.
                _wisps = ParticleKit.UseCoveringCell(
                    ParticleKit.Create(transform, "Wisps", Vector3.zero, look.Wisp(_colour), look.WispSeconds * 0.6f, look.WispSeconds, look.WispSize * 0.5f, look.WispSize, 0.1f, 0.5f, -0.12f, look.Wisps * 4, 0.3f),
                    MarkerArt.ParticleCell.Mote);
            }

            BuildDecal(look);
            _wave = Card(GlowDecal.StrikeMarkMaterial(look.Edge));
            var lamp = new GameObject("Light");
            lamp.transform.SetParent(transform, false);
            _light = lamp.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.shadows = LightShadows.None;
            _light.color = _hot;
            _light.enabled = false;
            if (look.Lightning)
            {
                BuildCrackles();
            }
        }

        private void BuildDecal(StrikeLook look)
        {
            switch (look.Decal)
            {
                case StrikeDecal.Scorch:
                    _decal = Card(GlowDecal.ScorchMaterial());
                    break;
                case StrikeDecal.Star:
                    _decal = Card(GlowDecal.StarMaterial());
                    break;
                case StrikeDecal.Claw:
                    _decal = Card(GlowDecal.ClawMaterial());
                    break;
                case StrikeDecal.Pool:
                    _pool = ParticleKit.UseCoveringCell(ParticleKit.Create(transform, "Pool", Vector3.zero, _colour, look.DecalSeconds, look.DecalSeconds, 1f, 1f, 0f, 0f, 0f, 4, 0f), MarkerArt.ParticleCell.GooDecal);
                    _pool.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                    break;
            }
        }

        private MeshRenderer Card(Material material)
        {
            var go = new GameObject("Mark");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = GlowDecal.Quad();
            var mark = go.AddComponent<MeshRenderer>();
            mark.sharedMaterial = material;
            mark.shadowCastingMode = ShadowCastingMode.Off;
            mark.receiveShadows = false;
            mark.lightProbeUsage = LightProbeUsage.Off;
            mark.reflectionProbeUsage = ReflectionProbeUsage.Off;
            go.SetActive(false);
            return mark;
        }

        private void BuildCrackles()
        {
            _crackles = new LineRenderer[Crackles];
            for (int i = 0; i < Crackles; i++)
            {
                var go = new GameObject("Crackle");
                go.transform.SetParent(transform, false);
                var line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.positionCount = CracklePoints;
                line.widthMultiplier = CrackleWidth;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                LineKit.UseBeam(line);
                line.enabled = false;
                _crackles[i] = line;
            }
        }

        /// <summary>
        /// The blow lands at <paramref name="hit"/> (a point on the target); the mark lies on the ground at
        /// <paramref name="groundY"/> under it. <paramref name="scale"/> is one for an ordinary creature.
        /// </summary>
        public void Burst(Vector3 hit, float groundY, float scale)
        {
            gameObject.SetActive(true);
            enabled = true;
            StrikeLook look = _look;
            _at = hit;
            _scale = scale;
            _age = 0f;
            _flicker = 0f;
            bool low = ModelQuality.IsLow;
            float share = (low ? LowParticleShare : BurstShare) * scale;
            _waveTurn = Random.Range(0f, 360f);
            _wave.transform.position = new Vector3(hit.x, groundY + WaveHeight, hit.z);
            _wave.gameObject.SetActive(true);
            DriveWave();
            _light.enabled = !low;
            _light.range = LightRange * Mathf.Sqrt(scale);
            _light.transform.position = new Vector3(hit.x, groundY + LightHeight, hit.z);
            DriveLight();
            _flash.Emit(new ParticleSystem.EmitParams { position = hit, startSize = FlashSize * Mathf.Sqrt(scale), startLifetime = FlashSeconds, velocity = Vector3.zero, applyShapeToPosition = false }, 1);
            Emit(_sparks, hit, look.Sparks * share);
            Emit(_chips, hit, look.Chips * share);
            if (_wisps != null)
            {
                Emit(_wisps, hit, look.Wisps * share);
            }

            var ground = new Vector3(hit.x, groundY, hit.z);
            if (_pool != null)
            {
                _pool.Emit(new ParticleSystem.EmitParams { position = ground + Vector3.up * PoolHeight, startSize = look.DecalSize * scale, startLifetime = look.DecalSeconds, velocity = Vector3.zero, applyShapeToPosition = false, rotation3D = new Vector3(0f, Random.Range(0f, 360f), 0f) }, 1);
            }

            if (_decal != null)
            {
                PlaceDecal(look, hit, ground);
            }
        }

        private static void Emit(ParticleSystem system, Vector3 at, float count)
        {
            system.transform.position = at;
            system.Emit(Mathf.Max(1, Mathf.RoundToInt(count)));
        }

        private void PlaceDecal(StrikeLook look, Vector3 hit, Vector3 ground)
        {
            Transform mark = _decal.transform;
            if (look.Decal == StrikeDecal.Claw)
            {
                // Round 88s (Remco: no rake standing over the gun): gouges scored into the ground at the target's
                // foot, on the camera's side of it so the target does not stand on them.
                Camera eye = Eye();
                Vector3 near = eye != null ? -eye.transform.forward : Vector3.back;
                near.y = 0f;
                mark.SetPositionAndRotation(ground + near.normalized * (ClawFoot * Mathf.Min(_scale, MaxClawScale)) + Vector3.up * DecalHeight, Quaternion.Euler(90f, Random.Range(-ClawTurn, ClawTurn), 0f));
            }
            else
            {
                mark.SetPositionAndRotation(ground + Vector3.up * DecalHeight, Quaternion.Euler(90f, Random.Range(0f, 360f), 0f));
            }

            _decal.gameObject.SetActive(true);
            DriveDecal();
        }

        /// <summary>Everything off at once: the creature left the field.</summary>
        public void Clear()
        {
            _age = float.PositiveInfinity;
            HideMarks();
            gameObject.SetActive(false);
        }

        private void HideMarks()
        {
            if (_decal != null)
            {
                _decal.gameObject.SetActive(false);
            }

            _wave.gameObject.SetActive(false);
            _light.enabled = false;
            if (_crackles != null)
            {
                for (int i = 0; i < _crackles.Length; i++)
                {
                    _crackles[i].enabled = false;
                }
            }
        }

        private void Update()
        {
            _age += Time.deltaTime;
            bool marked = _decal != null && _age < _look.DecalSeconds;
            bool crackling = _crackles != null && _age < CrackleSeconds;
            if (marked)
            {
                DriveDecal();
            }
            else if (_decal != null && _decal.gameObject.activeSelf)
            {
                _decal.gameObject.SetActive(false);
            }

            DriveCrackles(crackling);
            bool waving = _age < WaveSeconds;
            if (waving)
            {
                DriveWave();
            }
            else if (_wave.gameObject.activeSelf)
            {
                _wave.gameObject.SetActive(false);
            }

            bool lit = _light.enabled && _age < LightSeconds;
            if (lit)
            {
                DriveLight();
            }
            else
            {
                _light.enabled = false;
            }

            if (!marked && !crackling && !waving && !lit)
            {
                // The particles live on by themselves; nothing here needs a frame until the next blow.
                enabled = false;
            }
        }

        private void DriveDecal()
        {
            StrikeLook look = _look;
            float t = Mathf.Clamp01(_age / look.DecalSeconds);
            float pop = Mathf.Clamp01(_age / DecalPopSeconds);
            // The gouges at a target's foot never grow with a boss as the other marks do: they stay a creature's claws.
            float grown = look.Decal == StrikeDecal.Claw ? Mathf.Min(_scale, MaxClawScale) : _scale;
            float size = look.DecalSize * grown * Mathf.Lerp(DecalPopFrom, 1f, 1f - (1f - pop) * (1f - pop));
            _decal.transform.localScale = new Vector3(size, size, 1f);
            // Hot at first, then the strike colour deepening as it cools; gone by the end.
            Color colour = Color.Lerp(_hot, _colour * CooledShare, Mathf.Sqrt(t));
            GlowDecal.SetMarkColour(_decal, _block, colour * (look.DecalGlow * DecalBoost * Mathf.Pow(1f - t, DecalFadePower)));
        }

        private void DriveWave()
        {
            float t = Mathf.Clamp01(_age / WaveSeconds);
            float radius = Mathf.Lerp(WaveFrom, WaveTo, 1f - (1f - t) * (1f - t)) * _scale;
            float width = radius * 2f / GlowDecal.MawRing;
            Transform wave = _wave.transform;
            wave.rotation = Quaternion.Euler(90f, _waveTurn, 0f);
            wave.localScale = new Vector3(width, width, 1f);
            GlowDecal.SetMarkColour(_wave, _block, _hot * (WaveGlow * Mathf.Pow(1f - t, WaveFadePower)));
        }

        private void DriveLight()
        {
            float t = Mathf.Clamp01(_age / LightSeconds);
            _light.intensity = LightPeak * Mathf.Sqrt(_scale) * (1f - t) * (1f - t);
        }

        private void DriveCrackles(bool crackling)
        {
            if (_crackles == null)
            {
                return;
            }

            if (!crackling)
            {
                if (_crackles[0].enabled)
                {
                    for (int i = 0; i < _crackles.Length; i++)
                    {
                        _crackles[i].enabled = false;
                    }
                }

                return;
            }

            _flicker -= Time.deltaTime;
            if (_flicker > 0f)
            {
                return;
            }

            _flicker = CrackleFlicker;
            float fade = 1f - _age / CrackleSeconds;
            Color glow = _hot * (CrackleGlow * fade);
            glow.a = 1f;
            for (int i = 0; i < _crackles.Length; i++)
            {
                LineRenderer line = _crackles[i];
                line.enabled = true;
                line.startColor = glow;
                line.endColor = glow;
                Vector3 from = _at + Random.insideUnitSphere * (0.15f * _scale);
                Vector3 to = _at + Random.onUnitSphere * (CrackleReach * _scale);
                to.y = Mathf.Max(to.y, _at.y - 0.35f);
                for (int p = 0; p < CracklePoints; p++)
                {
                    float along = p / (float)(CracklePoints - 1);
                    float jitter = Mathf.Sin(along * Mathf.PI) * 0.2f * _scale;
                    line.SetPosition(p, Vector3.Lerp(from, to, along) + Random.insideUnitSphere * jitter);
                }
            }
        }

        private Camera Eye()
        {
            if (_eye == null)
            {
                _eye = Camera.main;
            }

            return _eye;
        }

        // A particle's own colour stops at white; the shared glow material's intensity, set for this renderer alone,
        // is what makes a burst bright enough for the bloom.
        private ParticleSystem Brighten(ParticleSystem system, float intensity)
        {
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.GetPropertyBlock(_block);
            _block.SetFloat(IntensityId, intensity);
            renderer.SetPropertyBlock(_block);
            return system;
        }
    }
}
