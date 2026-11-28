using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Enemies
{
    /// <summary>
    /// What a creature throws at a structure, by its <see cref="StrikeTheme"/> (round 88r): a dripping glob of acid, a
    /// ball of flame with a tail of embers, a faceted shard, a pod of spores, or no thing at all but a forked arc that
    /// creeps to its target and snaps bright when it lands. The damage is the logic's own; this only draws the flight.
    /// Each view owns a few and reuses them. Since round 88r every bolt, a boss's volley too, draws a thin streak in the
    /// beam profile behind it (the wide lit ribbon of round 88c bleached to a pale banner).
    /// </summary>
    [DefaultExecutionOrder(LateOrder)]
    public sealed class EnemyBoltView : MonoBehaviour
    {
        // After the bodies have been posed in their own LateUpdate, so an arc is rooted in this frame's body.
        private const int LateOrder = 500;

        private const float BaseSpeed = 7f;
        private const float ArcHeight = 0.35f;
        private const float CoreSize = 0.12f;
        private const float HaloSize = 0.26f;
        private const float HaloAlpha = 0.35f;
        private const float CoreEmission = 3.5f;
        private const int Sparks = 10;
        private const float MinHeading = 0.000001f;
        private const float MinSeconds = 0.12f;
        // The streak: bright at the head, deeper and fainter towards its tail, so it reads as something thrown.
        private const float StreakHead = 0.75f;
        private const float StreakTail = 0.3f;
        private const float LowParticleShare = 0.5f;
        // The arc of a charge: a faint leader creeps to the target over the flight, then the whole arc stands bright
        // for a blink, forked, redrawn every few hundredths of a second.
        private const int ArcPoints = 10;
        private const float ArcHold = 0.22f;
        private const float ArcFlicker = 0.035f;
        private const float ArcJitter = 0.26f;
        private const float LeaderGlow = 0.8f;
        private const float StrikeGlow = 1f;
        private const float LeaderWidth = 0.8f;
        private const float ForkFrom = 0.45f;
        private const float ForkReach = 0.9f;
        private const float ForkWidth = 0.6f;

        private StrikeLook _look;
        private Transform _core;
        private Transform _halo;
        private ParticleSystem _sparks;
        private ParticleSystem _shed;
        private Vector3 _from;
        private Vector3 _to;
        private float _seconds;
        private float _age = float.PositiveInfinity;
        private float _size = 1f;
        private float _arc = ArcHeight;
        private bool _painted;
        private TrailRenderer _trail;
        private LineRenderer _bolt;
        private LineRenderer _fork;
        private Color _colour;
        private Color _hot;
        private float _flicker;
        private bool _landed;
        // Round 88t: an arc is tied to what throws it. Its start is read from the thrower every frame, so a boss that
        // drifts on while the leader creeps never leaves the arc's root behind; the jagged shape is rolled only on
        // the flicker, as an offset per point, and laid over the fresh span each frame.
        private Transform _source;
        private Vector3 _sourceOffset;
        private readonly Vector2[] _boltSway = new Vector2[ArcPoints];
        private readonly Vector2[] _forkSway = new Vector2[ArcPoints];
        private float _forkOff;
        private Color _glow;
        private float _width;

        public bool InFlight => _age < _seconds;

        public static EnemyBoltView Create(Transform parent, Color color, StrikeTheme theme = StrikeTheme.Claw)
        {
            var go = new GameObject("EnemyBolt");
            go.transform.SetParent(parent, false);
            var bolt = go.AddComponent<EnemyBoltView>();
            StrikeLook look = StrikeLook.For(theme);
            bolt._look = look;
            bolt._colour = color;
            bolt._hot = look.Hot(color);
            if (look.Lightning)
            {
                bolt._bolt = bolt.Arc("Arc", 1f);
                bolt._fork = bolt.Arc("Fork", ForkWidth);
            }
            else
            {
                bolt.BuildHead(go.transform, color);
                bolt._trail = bolt.BuildStreak();
            }

            Color spark = bolt._hot * 2f;
            spark.a = 1f;
            bolt._sparks = ParticleKit.Create(parent, "BoltSparks", Vector3.zero, spark, 0.25f, 0.5f, 0.03f, 0.07f, 0.8f, 2.4f, 0.8f, Sparks * 3, 0.1f);
            if (look.ShedRate > 0f && !look.Lightning)
            {
                bolt._shed = ParticleKit.Create(parent, "BoltShed", Vector3.zero, look.ShedCovering ? color : bolt._hot, look.ShedSeconds * 0.6f, look.ShedSeconds, look.ShedSize * 0.5f, look.ShedSize, 0f, 0.4f, look.ShedGravity, 64, 0.06f);
                if (look.ShedCovering)
                {
                    ParticleKit.UseCoveringCell(bolt._shed, look.ShedCell);
                }
                else
                {
                    ParticleKit.UseCell(bolt._shed, look.ShedCell);
                }
            }

            go.SetActive(false);
            return bolt;
        }

        private void BuildHead(Transform root, Color color)
        {
            MarkerArt art = MarkerArt.Active;
            if (art != null && art.Has(MarkerKind.EnemyBolt) && art.Has(MarkerKind.EnemyBoltGlow))
            {
                // README round 25b: a veined glob with a wake and barbs, inside a warm glow shell, flying head first.
                var block = new MaterialPropertyBlock();
                MeshRenderer core = art.Place(MarkerKind.EnemyBolt, root);
                MeshRenderer glow = art.Place(MarkerKind.EnemyBoltGlow, root);
                MarkerArt.SetTint(core, block, _hot);
                MarkerArt.SetTint(glow, block, color);
                _core = core.transform;
                _halo = glow.transform;
                _painted = true;
                return;
            }

            _core = PlaceholderVisuals.CreatePrimitive(PrimitiveType.Sphere, Color.Lerp(color, Color.white, 0.5f), root, Vector3.zero, Vector3.one * CoreSize, CoreEmission).transform;
            GameObject halo = PlaceholderVisuals.CreatePrimitive(PrimitiveType.Sphere, color, root, Vector3.zero, Vector3.one * HaloSize);
            halo.GetComponent<Renderer>().sharedMaterial = PlaceholderVisuals.TransparentMaterialFor(color, HaloAlpha, 1.5f);
            _halo = halo.transform;
        }

        public void Fire(Vector3 from, Vector3 to, float size)
        {
            _arc = ArcHeight * size;
            Launch(from, to, size, Mathf.Max(MinSeconds, Vector3.Distance(from, to) / BaseSpeed));
        }

        /// <summary>
        /// A lobbed bolt (a boss's volley, a braced blow): in the air for exactly <paramref name="seconds"/>, rising
        /// <paramref name="arc"/> world units on the way, so it lands when the logic's blow does.
        /// </summary>
        public void Lob(Vector3 from, Vector3 to, float size, float seconds, float arc)
        {
            _arc = arc;
            Launch(from, to, size, Mathf.Max(MinSeconds, seconds));
        }

        /// <summary>
        /// Ties the start of the shot just launched to its thrower (round 88t): an arc keeps leaving
        /// <paramref name="source"/>, at the offset it was launched with, for as long as it shows. A thrown thing has
        /// left the body and flies on from where it was let go.
        /// </summary>
        public void Follow(Transform source)
        {
            if (!_look.Lightning || source == null)
            {
                return;
            }

            _source = source;
            _sourceOffset = _from - source.position;
        }

        /// <summary>Where the shot starts this frame (an arc's follows its thrower).</summary>
        public Vector3 Start => _from;

        private void Launch(Vector3 from, Vector3 to, float size, float seconds)
        {
            _source = null;
            _from = from;
            _to = to;
            _size = size;
            _seconds = seconds;
            _age = 0f;
            _flicker = 0f;
            _landed = false;
            transform.localScale = _look.Lightning ? Vector3.one : Vector3.Scale(_look.Head, Vector3.one * size);
            transform.position = from;
            gameObject.SetActive(true);
            if (_trail != null)
            {
                _trail.Clear();
                _trail.widthMultiplier = _look.StreakWidth * Mathf.Sqrt(size);
                _trail.emitting = true;
            }

            if (_shed != null)
            {
                ParticleKit.SetRate(_shed, _look.ShedRate * (ModelQuality.IsLow ? LowParticleShare : 1f));
            }
        }

        private TrailRenderer BuildStreak()
        {
            var trail = gameObject.AddComponent<TrailRenderer>();
            LineKit.UseBeam(trail);
            trail.time = _look.StreakSeconds;
            trail.minVertexDistance = 0.03f;
            trail.widthMultiplier = _look.StreakWidth;
            Color head = _hot * StreakHead;
            head.a = 1f;
            Color tail = _colour * StreakTail;
            tail.a = 1f;
            trail.startColor = head;
            trail.endColor = tail;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            return trail;
        }

        private LineRenderer Arc(string arcName, float width)
        {
            var go = new GameObject(arcName);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = ArcPoints;
            line.widthMultiplier = _look.StreakWidth * width;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            LineKit.UseBeam(line);
            return line;
        }

        /// <summary>Takes the bolt out of the air, with its sparks, when its owner leaves the field.</summary>
        public void Cancel()
        {
            _age = float.PositiveInfinity;
            _sparks.Clear(true);
            if (_shed != null)
            {
                ParticleKit.SetRate(_shed, 0f);
                _shed.Clear(true);
            }

            gameObject.SetActive(false);
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / _seconds);
            if (_look.Lightning)
            {
                return;
            }

            Vector3 at = Vector3.Lerp(_from, _to, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * _arc);
            Vector3 heading = at - transform.position;
            transform.position = at;
            if (_shed != null)
            {
                _shed.transform.position = at;
            }

            float pulse = 1f + Mathf.Sin(_age * 30f) * 0.15f;
            if (_painted)
            {
                if (heading.sqrMagnitude > MinHeading)
                {
                    transform.rotation = Quaternion.LookRotation(heading);
                }

                _halo.localScale = Vector3.one * pulse;
                _core.localRotation = Quaternion.Euler(0f, 0f, _age * 400f);
            }
            else
            {
                _halo.localScale = Vector3.one * (HaloSize * pulse);
                _core.localRotation = Quaternion.Euler(0f, _age * 400f, 0f);
            }

            if (t >= 1f)
            {
                Land();
                gameObject.SetActive(false);
            }
        }

        // An arc is laid out after the animation has moved the bone it leaves from, so its root is this frame's.
        private void LateUpdate()
        {
            if (_look.Lightning)
            {
                DriveArc(Mathf.Clamp01(_age / _seconds));
            }
        }

        private void Land()
        {
            if (_landed)
            {
                return;
            }

            _landed = true;
            // The arc redraws itself bright at once, whatever its flicker clock says.
            _flicker = 0f;
            _sparks.transform.position = _to;
            _sparks.Emit(Sparks);
            if (_shed != null)
            {
                ParticleKit.SetRate(_shed, 0f);
            }
        }

        // The leader creeps along a jagged way to the target; when it arrives the whole arc stands bright and forked
        // for a blink. The jagged shape is rolled every few hundredths of a second, never per frame, so the arc
        // stutters as lightning does; where it hangs is laid out every frame, from the thrower as it is now.
        private void DriveArc(float t)
        {
            bool struck = t >= 1f;
            if (struck)
            {
                Land();
                if (_age > _seconds + ArcHold)
                {
                    gameObject.SetActive(false);
                    return;
                }
            }

            if (_source != null && _source.gameObject.activeInHierarchy)
            {
                _from = _source.position + _sourceOffset;
            }

            _flicker -= Time.deltaTime;
            if (_flicker <= 0f)
            {
                _flicker = ArcFlicker;
                RollArc(struck);
            }

            LayArc(t, struck);
        }

        // The look of this flicker: how bright, how wide, and how far each point stands off the straight way (as a
        // share of the jitter, sideways and up).
        private void RollArc(bool struck)
        {
            float fade = struck ? 1f - Mathf.Clamp01((_age - _seconds) / ArcHold) * 0.6f : 1f;
            _glow = _hot * ((struck ? StrikeGlow : LeaderGlow) * fade);
            _glow.a = 1f;
            _width = _look.StreakWidth * Mathf.Sqrt(_size) * (struck ? 1f : LeaderWidth);
            for (int i = 0; i < ArcPoints; i++)
            {
                _boltSway[i] = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f));
                _forkSway[i] = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f));
            }

            _forkOff = Random.Range(0.5f, 1f) * ForkReach * (Random.value < 0.5f ? -1f : 1f);
        }

        private void LayArc(float t, bool struck)
        {
            Vector3 head = Vector3.Lerp(_from, _to, t);
            Vector3 way = head - _from;
            float reach = way.magnitude;
            Vector3 side = reach > 0.001f ? Vector3.Cross(way / reach, Vector3.up) : Vector3.right;
            float jitter = Mathf.Min(ArcJitter * Mathf.Sqrt(_size), reach * 0.2f);
            _bolt.widthMultiplier = _width;
            _bolt.startColor = _glow;
            _bolt.endColor = _glow;
            Vector3 forkRoot = _from;
            for (int i = 0; i < ArcPoints; i++)
            {
                float along = i / (float)(ArcPoints - 1);
                // The sine is nought at both ends: the arc always leaves the thrower's own point and ends on its head.
                float swing = Mathf.Sin(along * Mathf.PI) * jitter;
                Vector3 point = Vector3.Lerp(_from, head, along) + side * (_boltSway[i].x * swing) + Vector3.up * (_boltSway[i].y * swing * 0.6f + Mathf.Sin(along * Mathf.PI) * _arc * 0.35f);
                _bolt.SetPosition(i, point);
                if (along <= ForkFrom)
                {
                    forkRoot = point;
                }
            }

            _fork.enabled = struck;
            if (!struck)
            {
                return;
            }

            // The fork leaves the arc part of the way along and dies short of the target, off to one side.
            Vector3 forkEnd = Vector3.Lerp(forkRoot, _to, 0.6f) + side * (_forkOff * Mathf.Min(1f, reach * 0.3f));
            _fork.widthMultiplier = _width * ForkWidth;
            _fork.startColor = _glow;
            Color tip = _glow * 0.4f;
            tip.a = 1f;
            _fork.endColor = tip;
            for (int i = 0; i < ArcPoints; i++)
            {
                float along = i / (float)(ArcPoints - 1);
                float swing = Mathf.Sin(along * Mathf.PI) * jitter * 0.6f;
                _fork.SetPosition(i, Vector3.Lerp(forkRoot, forkEnd, along) + side * (_forkSway[i].x * swing) + Vector3.up * (_forkSway[i].y * swing * 0.5f));
            }
        }
    }
}
