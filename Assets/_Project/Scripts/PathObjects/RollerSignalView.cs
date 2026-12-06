using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.PathObjects
{
    /// <summary>
    /// What makes a roller with a gun readable in a crowd: a ring on the road as wide as its ram, a beacon with a turning
    /// crest above the creatures, a tracer with sparks for every shot, and pale sparks where it rams. The shots and sparks
    /// are drawn over the creatures and their bars: it fights in the middle of them, and they hid every shot. View only.
    /// </summary>
    public sealed class RollerSignalView : MonoBehaviour
    {
        private const float RingHeight = 0.05f;
        // The painted ring's radius at scale 1.
        private const float PaintedRingRadius = 0.5f;
        // Over the tallest walker that crowds it; the beacon's own mesh is as tall as from here to the crest.
        private const float BeaconBottom = 1.1f;
        private const float CrestHeight = 2.4f;
        private const float CrestScale = 1.5f;
        private const float CrestSpin = 90f;

        // It fires every 0.3 s and a tracer lasts 0.16 s; more than one shot can fall in one frame at high speed.
        private const int Tracers = 4;
        private const float TracerSeconds = 0.16f;
        private const float CoreWidth = 0.16f;
        private const float GlowWidth = 0.6f;
        private const float GlowAlpha = 0.8f;
        private const float HitHeight = 0.65f;
        private const float TurretShare = 1f;

        private const int HitSparks = 14;
        private const int RamSparks = 3;
        private const int MaxSparks = 120;
        private const float SparkBrightness = 2.2f;

        // A ram touches its creatures every frame; its sparks come at this pace however many there are.
        private const float RamSparkSeconds = 0.12f;
        // After the creatures' health bars, which are drawn over everything else on the field.
        private const int OverCrowdQueue = 3900;
        private static readonly int ZTestId = Shader.PropertyToID("_ZTest");
        private static readonly Color RamColor = new Color(1f, 0.9f, 0.45f);

        private readonly LineRenderer[] _cores = new LineRenderer[Tracers];
        private readonly LineRenderer[] _glows = new LineRenderer[Tracers];
        private readonly BeamFade[] _coreFades = new BeamFade[Tracers];
        private readonly BeamFade[] _glowFades = new BeamFade[Tracers];

        private PathObject _object;
        private ParticleSystem _hitSparks;
        private ParticleSystem _ramSparks;
        private Material _beamMaterial;
        private Material _sparkMaterial;
        private Transform _crest;
        private float _turretHeight;
        private float _nextRam;
        private int _tracer;
        private int _sparkDivisor = 1;

        /// <param name="modelHeight">How high the roller is drawn: its shots start near its top.</param>
        public void Initialize(PathObject pathObject, float modelHeight)
        {
            _object = pathObject;
            _turretHeight = modelHeight * TurretShare;
            _sparkDivisor = ModelQuality.IsLow ? 2 : 1;
            Color color = pathObject.Definition.Color;
            BuildMarkers(color, pathObject.Definition.Radius);
            for (int i = 0; i < Tracers; i++)
            {
                _glows[i] = Line("TracerGlow", new Color(color.r, color.g, color.b, GlowAlpha), out _glowFades[i]);
                _cores[i] = Line("TracerCore", Color.white, out _coreFades[i]);
            }

            _hitSparks = Sparks("HitSparks", color);
            _ramSparks = Sparks("RamSparks", RamColor);
            _object.Fired += OnFired;
            _object.Rammed += OnRammed;
        }

        private void BuildMarkers(Color color, float reach)
        {
            MarkerArt art = MarkerArt.Active;
            if (art == null)
            {
                return;
            }

            var block = new MaterialPropertyBlock();
            MeshRenderer ring = art.Place(MarkerKind.HeroRing, transform, "RamRing");
            if (ring != null)
            {
                ring.transform.localPosition = new Vector3(0f, RingHeight, 0f);
                ring.transform.localScale = Vector3.one * (reach / PaintedRingRadius);
                MarkerArt.SetTint(ring, block, color);
            }

            MeshRenderer beacon = art.Place(MarkerKind.HeroBeacon, transform, "Beacon");
            if (beacon != null)
            {
                beacon.transform.localPosition = new Vector3(0f, BeaconBottom, 0f);
                MarkerArt.SetTint(beacon, block, color);
            }

            MeshRenderer crest = art.Place(MarkerKind.HeroEmblem, transform, "Crest");
            if (crest != null)
            {
                _crest = crest.transform;
                _crest.localPosition = new Vector3(0f, CrestHeight, 0f);
                _crest.localScale = Vector3.one * CrestScale;
                MarkerArt.SetTint(crest, block, color);
            }
        }

        private LineRenderer Line(string lineName, Color color, out BeamFade fade)
        {
            var go = new GameObject(lineName);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            fade = go.AddComponent<BeamFade>();
            line.useWorldSpace = true;
            line.startColor = color;
            line.endColor = color;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            LineKit.UseBeam(line);
            _beamMaterial = _beamMaterial != null ? _beamMaterial : OverCrowd(line.sharedMaterial);
            line.sharedMaterial = _beamMaterial;
            line.enabled = false;
            return line;
        }

        private ParticleSystem Sparks(string systemName, Color color)
        {
            Color glow = color * SparkBrightness;
            glow.a = 1f;
            ParticleSystem system = ParticleKit.Create(transform, systemName, Vector3.zero, glow, 0.15f, 0.35f, 0.2f, 0.4f, 1f, 2.6f, 0.5f, MaxSparks, 0.08f);
            var sparks = system.GetComponent<ParticleSystemRenderer>();
            _sparkMaterial = _sparkMaterial != null ? _sparkMaterial : OverCrowd(sparks.sharedMaterial);
            sparks.sharedMaterial = _sparkMaterial;
            return system;
        }

        // Its own copy: the shared one belongs to every beam and spark in the game. Freed with the view.
        private static Material OverCrowd(Material shared)
        {
            var copy = new Material(shared) { name = shared.name + "_OverCrowd", renderQueue = OverCrowdQueue };
            if (copy.HasProperty(ZTestId))
            {
                copy.SetFloat(ZTestId, (float)UnityEngine.Rendering.CompareFunction.Always);
            }

            return copy;
        }

        private void OnFired(Vector3 at)
        {
            Vector3 from = transform.position + Vector3.up * _turretHeight;
            Vector3 to = at + Vector3.up * HitHeight;
            Show(_glows[_tracer], _glowFades[_tracer], GlowWidth, from, to);
            Show(_cores[_tracer], _coreFades[_tracer], CoreWidth, from, to);
            _tracer = (_tracer + 1) % Tracers;
            _hitSparks.transform.position = to;
            _hitSparks.Emit(HitSparks / _sparkDivisor);
        }

        private static void Show(LineRenderer line, BeamFade fade, float width, Vector3 from, Vector3 to)
        {
            fade.Show(width);
            // Laid out point by point: the beam's ends taper to nothing, so a line of two points has no width anywhere.
            LineKit.Straight(line, from, to);
            fade.Begin(TracerSeconds);
        }

        private void OnRammed(Vector3 at)
        {
            if (Time.time < _nextRam)
            {
                return;
            }

            _nextRam = Time.time + RamSparkSeconds;
            _ramSparks.transform.position = at + Vector3.up * HitHeight;
            _ramSparks.Emit(Mathf.Max(1, RamSparks / _sparkDivisor));
        }

        private void Update()
        {
            if (_crest != null)
            {
                _crest.Rotate(0f, CrestSpin * Time.deltaTime, 0f, Space.World);
            }
        }

        private void OnDestroy()
        {
            if (_object != null)
            {
                _object.Fired -= OnFired;
                _object.Rammed -= OnRammed;
            }

            Destroy(_beamMaterial);
            Destroy(_sparkMaterial);
        }
    }
}
