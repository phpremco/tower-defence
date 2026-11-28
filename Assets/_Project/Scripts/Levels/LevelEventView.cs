using Game.Combat;
using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Levels
{
    /// <summary>
    /// What the lightning of a level looks like (S5, <see cref="LevelEventSchedule"/>), view only. A marked cell wears a
    /// crackling ring of the strike's reach that closes and brightens until the strike lands; the strike is a forked
    /// bolt from the sky that flickers for a blink, a flash on the ground, sparks, and a burn star that fades. The
    /// colour is the event's own: the storm's, neither the colony's nor the creatures'. Built on the first mark, reused
    /// after; one strike is shown at a time (a level marks one cell a wave).
    /// </summary>
    public sealed class LevelEventView : MonoBehaviour
    {
        private const float MarkHeight = 0.08f;
        private const float MarkStartSize = 1.35f;
        private const float MarkStartAlpha = 0.35f;
        private const float MarkGlow = 2.2f;
        private const float MarkTurnDegrees = 110f;
        private const float MarkFlickerSpeed = 31f;
        private const float MarkFlicker = 0.25f;

        private const float BoltSeconds = 0.32f;
        private const float BoltHeight = 16f;
        private const float BoltLean = 2.5f;
        private const float BoltWidth = 0.55f;
        private const float BoltJitter = 0.9f;
        private const float BoltRedrawSeconds = 0.05f;
        private const float BoltGlow = 3.2f;
        private const int BoltPoints = 12;
        private const int ForkPoints = 5;
        private const float ForkWidth = 0.28f;
        private const float ForkReach = 3.2f;

        private const float FlashSize = 5.5f;
        private const float FlashStrength = 2.4f;
        private const float StarSeconds = 1.6f;
        private const float StarGlow = 2.6f;
        private const float StarSize = 1.15f;
        private const int SparkBurst = 36;
        private const float LightIntensity = 9f;
        private const float LightRange = 9f;

        private readonly Vector3[] _boltPath = new Vector3[BoltPoints];
        private readonly Vector3[] _forkPath = new Vector3[ForkPoints];
        private LevelContext _context;
        private LevelEventSchedule _schedule;
        private MaterialPropertyBlock _block;
        private MeshRenderer _mark;
        private MeshRenderer _star;
        private LineRenderer _bolt;
        private LineRenderer _fork;
        private BeamFlare _flash;
        private ParticleSystem _sparks;
        private Light _light;
        private Color _colour = Color.white;
        private Vector3 _at;
        private float _radius = 1f;
        private float _fuse = 1f;
        private float _marked = float.PositiveInfinity;
        private float _sinceLanded = float.PositiveInfinity;
        private float _redraw;
        private float _spin;
        private bool _marking;

        public void Initialize(LevelContext context)
        {
            _context = context;
            _schedule = context.Events;
            _schedule.Marked += OnMarked;
            _schedule.Landed += OnLanded;
        }

        private void OnDestroy()
        {
            if (_schedule != null)
            {
                _schedule.Marked -= OnMarked;
                _schedule.Landed -= OnLanded;
            }
        }

        private void OnMarked(LevelEvent levelEvent, Vector2Int cell, float seconds)
        {
            if (levelEvent.Kind != LevelEventKind.Lightning)
            {
                return;
            }

            Build();
            _colour = levelEvent.Color;
            _at = _context.Level.Grid.CellToWorld(cell);
            _radius = levelEvent.Radius * _context.Level.CellSize;
            _fuse = Mathf.Max(0.01f, seconds);
            _marked = 0f;
            _marking = true;
            _spin = Random.Range(0f, 360f);
            _mark.gameObject.SetActive(true);
        }

        private void OnLanded(LevelEvent levelEvent, Vector2Int cell)
        {
            if (levelEvent.Kind != LevelEventKind.Lightning)
            {
                return;
            }

            Build();
            _colour = levelEvent.Color;
            _at = _context.Level.Grid.CellToWorld(cell);
            _radius = levelEvent.Radius * _context.Level.CellSize;
            _marking = false;
            _mark.gameObject.SetActive(false);
            _sinceLanded = 0f;
            _redraw = 0f;
            _bolt.enabled = true;
            _fork.enabled = true;
            _star.gameObject.SetActive(true);
            _light.enabled = true;
            _sparks.transform.position = _at + Vector3.up * 0.3f;
            ParticleSystem.MainModule main = _sparks.main;
            main.startColor = Hot(_colour) * BoltGlow;
            _sparks.Emit(SparkBurst);
        }

        private void Update()
        {
            if (_mark == null)
            {
                return;
            }

            if (_marking)
            {
                ShowMark();
            }

            if (_sinceLanded < StarSeconds)
            {
                _sinceLanded += Time.deltaTime;
                ShowStrike();
            }
        }

        // The ring of the strike's reach: wide and faint at first, on the reach itself and bright when the strike lands.
        private void ShowMark()
        {
            _marked += Time.deltaTime;
            float share = Mathf.Clamp01(_marked / _fuse);
            float eased = 1f - (1f - share) * (1f - share);
            float flicker = 1f - MarkFlicker * (0.5f + 0.5f * Mathf.Sin(_marked * MarkFlickerSpeed));
            Place(_mark, _radius * Mathf.Lerp(MarkStartSize, 1f, eased), _spin + share * MarkTurnDegrees, _colour * (MarkGlow * Mathf.Lerp(MarkStartAlpha, 1f, share) * (1f + share) * flicker));
        }

        private void ShowStrike()
        {
            bool striking = _sinceLanded < BoltSeconds;
            if (_bolt.enabled != striking)
            {
                _bolt.enabled = striking;
                _fork.enabled = striking;
                _light.enabled = striking;
                if (!striking)
                {
                    _flash.Hide();
                }
            }

            if (striking)
            {
                float left = 1f - _sinceLanded / BoltSeconds;
                _redraw -= Time.deltaTime;
                if (_redraw <= 0f)
                {
                    _redraw = BoltRedrawSeconds;
                    DrawBolt();
                }

                Color lit = Hot(_colour) * (BoltGlow * left);
                lit.a = 1f;
                _bolt.startColor = lit;
                _bolt.endColor = lit;
                _fork.startColor = lit;
                _fork.endColor = lit * 0.6f;
                _flash.Show(_at + Vector3.up * 0.4f, FlashSize * (0.6f + 0.4f * left), Hot(_colour), FlashStrength * left);
                _light.intensity = LightIntensity * left;
            }

            float faded = Mathf.Clamp01(_sinceLanded / StarSeconds);
            if (faded >= 1f)
            {
                _star.gameObject.SetActive(false);
                return;
            }

            Place(_star, _radius * StarSize, _spin, _colour * (StarGlow * (1f - faded) * (1f - faded)));
        }

        // A fresh jagged path from the sky to the cell, and a fork that leaves it a third of the way up.
        private void DrawBolt()
        {
            Vector3 top = _at + new Vector3(Random.Range(-BoltLean, BoltLean), BoltHeight, Random.Range(-BoltLean, BoltLean));
            for (int i = 0; i < BoltPoints; i++)
            {
                float t = i / (BoltPoints - 1f);
                Vector3 point = Vector3.Lerp(top, _at, t);
                // Pinned at both ends, widest in the middle.
                float sway = BoltJitter * Mathf.Sin(t * Mathf.PI);
                _boltPath[i] = point + new Vector3(Random.Range(-sway, sway), 0f, Random.Range(-sway, sway));
            }

            _bolt.SetPositions(_boltPath);
            Vector3 root = _boltPath[BoltPoints * 2 / 3];
            Vector3 tip = new Vector3(_at.x + Random.Range(-ForkReach, ForkReach), _at.y, _at.z + Random.Range(-ForkReach, ForkReach));
            for (int i = 0; i < ForkPoints; i++)
            {
                float t = i / (ForkPoints - 1f);
                float sway = BoltJitter * 0.5f * Mathf.Sin(t * Mathf.PI);
                _forkPath[i] = Vector3.Lerp(root, tip, t) + new Vector3(Random.Range(-sway, sway), 0f, Random.Range(-sway, sway));
            }

            _fork.SetPositions(_forkPath);
        }

        private void Place(MeshRenderer card, float radius, float turn, Color colour)
        {
            Transform at = card.transform;
            at.position = new Vector3(_at.x, _at.y + MarkHeight, _at.z);
            at.rotation = Quaternion.Euler(90f, turn, 0f);
            float width = radius * 2f / GlowDecal.MawRing;
            at.localScale = new Vector3(width, width, 1f);
            GlowDecal.SetMarkColour(card, _block, colour);
        }

        // The core of the strike burns nearly white, whatever the colour of the storm.
        private static Color Hot(Color colour) => Color.Lerp(colour, Color.white, 0.55f);

        private void Build()
        {
            if (_mark != null)
            {
                return;
            }

            _block = new MaterialPropertyBlock();
            _mark = Card("LightningMark", GlowDecal.StrikeMarkMaterial(MarkEdge.Arc));
            _star = Card("LightningStar", GlowDecal.StarMaterial());
            _bolt = Line("LightningBolt", BoltPoints, BoltWidth);
            _fork = Line("LightningFork", ForkPoints, ForkWidth);
            _flash = BeamFlare.Create(transform, "LightningFlash");
            _flash.Hide();
            _sparks = ParticleKit.Create(transform, "LightningSparks", Vector3.zero, Color.white, 0.25f, 0.6f, 0.05f, 0.12f, 3f, 8f, 1.2f, SparkBurst * 2, 0.3f);
            var lamp = new GameObject("LightningLight");
            lamp.transform.SetParent(transform, false);
            _light = lamp.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.range = LightRange;
            _light.shadows = LightShadows.None;
            _light.enabled = false;
        }

        private MeshRenderer Card(string cardName, Material material)
        {
            var go = new GameObject(cardName);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = GlowDecal.Quad();
            var card = go.AddComponent<MeshRenderer>();
            card.sharedMaterial = material;
            card.shadowCastingMode = ShadowCastingMode.Off;
            card.receiveShadows = false;
            card.lightProbeUsage = LightProbeUsage.Off;
            card.reflectionProbeUsage = ReflectionProbeUsage.Off;
            go.SetActive(false);
            return card;
        }

        private LineRenderer Line(string lineName, int points, float width)
        {
            var go = new GameObject(lineName);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = points;
            line.widthMultiplier = width;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            LineKit.UseBeam(line);
            line.enabled = false;
            return line;
        }
    }
}
