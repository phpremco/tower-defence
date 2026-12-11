using Game.Core;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// The look of one spawn origin (README round 23): the living burrow or liquid vent and its clips, glow, light and
    /// spores, following the <see cref="OriginDirector"/>. Closed shows bare ground; Marked breathes (a burrow's cracks
    /// pulse); the opening rumbles up to the burst, where the effect library's earth burst plays and the camera kicks
    /// once; open it idles and swells as each creature comes out, and it stays open between waves. View only.
    /// A sinkhole (C2-F6) shows bare ground until its warning; then its cracks pulse brighter and faster with every
    /// wave its opening comes nearer, and its first burst throws a wider cloud of sand.
    /// </summary>
    public sealed class SpawnOriginView : MonoBehaviour
    {
        private const string GlowSocket = "Glow";
        private const string DustSocket = "Dust";
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        // A sinkhole's warning: its cracks' glow from the first warning wave to the last, the pulse that quickens with it,
        // and its opening burst as a multiple of an ordinary origin's.
        private const float WarnGlowFloor = 2f;
        private const float WarnGlowPeak = 6f;
        private const float WarnPulseQuickening = 1.5f;
        // Its light, as a share of the way from the closed origin's light to the open one's: the cracks light the ground
        // around them more with every wave of the warning, so the spot reads from across the field.
        private const float WarnLightFloor = 0.4f;
        private const float WarnLightPeak = 1f;
        private const float SinkholeBurstScale = 1.7f;

        private ArtModel _model;
        private SpawnOriginArt _art;
        private SpawnOriginDefinition _definition;
        private Color _tint;
        private Color _fullGlow;
        private Light _light;
        private ParticleSystem _spores;
        private GameObject _pool;
        private Transform _dust;
        private LevelContext _context;
        private OriginDirector _director;
        private int _index = -1;
        private OriginState _state = OriginState.Closed;
        private float _stateTime;
        private float _glowFrom;
        private float _glow;
        private int _closedClip;
        private int _markedClip;
        private int _openClip;
        private int _idleClip;
        private int _spawnClip;

        /// <summary>Builds the model in its closed pose; <see cref="Bind"/> hands it to the director.</summary>
        /// <param name="index">The nest this origin stands on, which is its index in the director.</param>
        public void Initialize(int index, SpawnOriginArt art, SpawnOriginDefinition definition, Color tint, ParticleSystem spores, GameObject pool)
        {
            _index = index;
            _art = art;
            _definition = definition;
            _tint = tint;
            _spores = spores;
            _pool = pool;
            _model = ArtModel.Create(transform, art.Model, true);
            KeepBoundsLive(_model);
            Material material = _model.Material;
            Color baked = material.GetColor(EmissionColorId);
            _fullGlow = art.TintWithElement ? tint * baked.maxColorComponent : baked;
            ModelArtDefinition model = art.Model;
            _closedClip = model.IndexOf(ModelClipRole.Closed);
            _markedClip = model.IndexOf(ModelClipRole.Marked);
            _openClip = model.IndexOf(ModelClipRole.Open);
            _idleClip = model.IndexOf(ModelClipRole.Idle);
            _spawnClip = model.IndexOf(ModelClipRole.Spawn);
            Transform glow = _model.Find(GlowSocket);
            _dust = _model.Find(DustSocket) ?? transform;
            _light = CreateLight(glow != null ? glow : transform, tint, definition.LightRange);
            if (_spores != null)
            {
                _spores.transform.SetParent(glow != null ? glow : transform, false);
            }

            Enter(OriginState.Closed);
        }

        /// <summary>Follows its origin in the level's director from now on.</summary>
        public void Bind(LevelContext context)
        {
            _context = context;
            _director = context.Origins;
            if (_director == null || _index >= _director.Count)
            {
                return;
            }

            _director.Signalled += OnSignalled;
            Enter(_director.StateOf(_index));
        }

        /// <summary>The state and the clip on top, for probes.</summary>
        public string Describe() => $"{_state} {_stateTime:0.0}s glow {_glow:0.00} once {(_model?.Player != null ? _model.Player.Once : -1)}";

        public OriginState State => _state;

        private void OnDestroy()
        {
            if (_director != null)
            {
                _director.Signalled -= OnSignalled;
            }

            _model?.Dispose();
        }

        private void OnSignalled(int origin, OriginSignal signal)
        {
            if (origin != _index)
            {
                return;
            }

            switch (signal)
            {
                case OriginSignal.StateChanged:
                    Enter(_director.StateOf(origin));
                    break;
                case OriginSignal.Burst:
                    Burst();
                    break;
                case OriginSignal.Emerged:
                    _model.Player?.PlayOnce(_spawnClip);
                    break;
                case OriginSignal.Warned:
                    // The glow climbs from where it is to the new wave's level.
                    _glowFrom = _glow;
                    _stateTime = 0f;
                    break;
            }
        }

        private void Enter(OriginState state)
        {
            _state = state;
            _stateTime = 0f;
            _glowFrom = _glow;
            ModelClipPlayer player = _model.Player;
            if (player == null)
            {
                return;
            }

            switch (state)
            {
                case OriginState.Closed:
                    player.Loop(_closedClip >= 0 ? _closedClip : _markedClip, 1f);
                    player.StopOnce();
                    break;
                case OriginState.Marked:
                    player.Loop(_markedClip, 1f);
                    player.StopOnce();

                    break;
                case OriginState.Opening:
                    player.Loop(_markedClip, 1f);
                    player.PlayOnce(_openClip, 0f, true);
                    break;
                case OriginState.Open:
                    // The idle starts on the opening's last frame: swap the cycle under the held clip, then let it go.
                    player.Loop(_idleClip, 1f);
                    player.StopOnce();
                    break;
            }

            // A sinkhole is bare ground until its warning: nothing of it shows.
            _model.SetActive(state != OriginState.Closed || !IsSinkhole);
            bool open = state == OriginState.Opening || state == OriginState.Open;
            if (_spores != null)
            {
                if (open)
                {
                    _spores.Play();
                }
                else
                {
                    _spores.Stop();
                }
            }

            if (_pool != null)
            {
                _pool.SetActive(state != OriginState.Closed);
            }
        }

        private void Burst()
        {
            if (_context == null || _definition.BurstVfx == null)
            {
                return;
            }

            Vector3 at = _dust.position;
            float scale = IsSinkhole ? SinkholeBurstScale : 1f;
            _context.Projectiles.PlayBurst(at, _definition.BurstRadius * scale, _definition.BurstVfx, _tint);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _stateTime += dt;
            _model?.Player?.Tick(dt);
            _glow = GlowNow();
            _model.Material.SetColor(EmissionColorId, _fullGlow * _glow);
            Vector2 light = _definition.LightIntensity;
            _light.enabled = _state != OriginState.Closed;
            _light.intensity = Mathf.Lerp(light.x, light.y, Mathf.Max(OpenShare(), WarnLight()));
        }

        private bool IsSinkhole => _director != null && _director.IsSinkhole(_index);

        private float WarnLight() =>
            _state == OriginState.Marked && IsSinkhole ? Mathf.Lerp(WarnLightFloor, WarnLightPeak, _director.Nearness(_index)) : 0f;

        // A burrow's cracks show only the glow: dark when closed, a slow pulse when marked. A vent's glow stays on.
        private float GlowNow()
        {
            float marked = _art.GlowMarks ? MarkedGlow() : 1f;
            float closed = _art.GlowMarks ? 0f : 1f;
            float ramp = Mathf.Clamp01(_stateTime / _definition.OpenGlowSeconds);
            switch (_state)
            {
                case OriginState.Closed: return closed;
                case OriginState.Marked: return Mathf.Lerp(_glowFrom, marked, ramp);
                case OriginState.Opening: return Mathf.Lerp(_glowFrom, 1f, ramp);
                default: return 1f;
            }
        }

        // An ordinary origin breathes; a sinkhole's breath grows with the nearness of its opening.
        private float MarkedGlow()
        {
            float near = IsSinkhole ? _director.Nearness(_index) : -1f;
            return near < 0f ? Pulse(1f) : Pulse(1f + near * WarnPulseQuickening) * Mathf.Lerp(WarnGlowFloor, WarnGlowPeak, near);
        }

        private float Pulse(float quickening)
        {
            Vector2 range = _definition.MarkedGlow;
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 2f * quickening / _definition.MarkedPulseSeconds);
            return Mathf.Lerp(range.x, range.y, wave);
        }

        private float OpenShare()
        {
            float ramp = Mathf.Clamp01(_stateTime / _definition.OpenGlowSeconds);
            switch (_state)
            {
                case OriginState.Opening: return ramp;
                case OriginState.Open: return 1f;
                default: return 0f;
            }
        }

        /// <summary>
        /// The bind pose lies a long way below the pivot (the maw stored underground) and the clips move the mesh far from
        /// it, so a skinned origin or gate measures its bounds every frame; there are only a handful on a level.
        /// </summary>
        public static void KeepBoundsLive(ArtModel model)
        {
            foreach (Renderer renderer in model.Renderers)
            {
                if (renderer is SkinnedMeshRenderer skinned)
                {
                    skinned.updateWhenOffscreen = true;
                }
            }
        }

        private static Light CreateLight(Transform parent, Color colour, float range)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = colour;
            light.range = range;
            light.shadows = LightShadows.None;
            return light;
        }
    }
}
