using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Enemies
{
    /// <summary>
    /// Rounds 88o and 88p, view only: what a creature shows while it stands or hovers still to strike a gun
    /// (<see cref="Enemy.Braced"/>, <see cref="Enemy.IsStriking"/>), and since round 88r what a boss shows while it
    /// stands at a gate or the base (<see cref="Enemy.SiegeBraced"/>). The blow is told on its target: a serrated ring in
    /// the creature's strike colour lies on the ground under the gun and closes on it over the wind-up. The body
    /// follows three beats (<see cref="Pull"/>, the hold, <see cref="Lunge"/>) that EnemyView lays over its pose, and
    /// glows up in the strike colour (<see cref="Glow"/>). When the blow lands the ring snaps open and is gone and the
    /// target shows what hit it, by the creature's <see cref="StrikeTheme"/> (<see cref="StrikeImpactView"/>); a
    /// <see cref="StrikeStyle.Slam"/> sends a broken arc along the ground from its feet to the gun, a
    /// <see cref="StrikeStyle.Lash"/> or <see cref="StrikeStyle.Volley"/> throws what its theme throws
    /// (<see cref="EnemyBoltView"/>) so that it lands with the blow. The timing is the logic's own and nothing here feeds back
    /// into it. Everything is built once per creature and goes back to the pool with it.
    /// </summary>
    public sealed class EnemyBraceView : MonoBehaviour
    {
        // The three beats, as shares of the wind-up: pull back, hold, and a lunge that ends on the blow.
        private const float PullShare = 0.6f;
        private const float LungeSeconds = 0.09f;
        private const float MaxLungeShare = 0.3f;
        // After the blow the body swings back through rest and settles.
        private const float SettleSeconds = 0.5f;
        private const float SettleDamping = 7f;
        private const float SettleSwings = 1.6f;
        private const float RecoverSeconds = 0.3f;
        private const float GlowFadeSeconds = 0.3f;
        private const float WindUpGlow = 0.8f;
        // The hold trembles: the creature strains against its own wind-up.
        private const float TrembleSpeed = 46f;

        // The mark under the gun: from this many cells out to this close, brighter as it closes, turning slowly.
        private const float RingOuter = 1.25f;
        private const float RingInner = 0.5f;
        private const float RingHeight = 0.07f;
        private const float RingStartAlpha = 0.3f;
        private const float RingGlow = 2.4f;
        private const float RingHitGlow = 2.5f;
        private const float RingTurnDegrees = 70f;
        private const float RingPopSeconds = 0.2f;
        private const float RingPopSize = 1.05f;
        private const float BossRing = 1.6f;
        // A slam's shock runs along the ground from the creature's feet to the gun in this many seconds, there as the blow
        // lands, then fades on the spot. Sizes in cells: the arc across and deep, the crack it leaves behind it.
        private const float ShockSeconds = 0.16f;
        private const float ShockAfterSeconds = 0.3f;
        private const float ShockGlow = 2f;
        private const float ShockWidth = 1.6f;
        private const float ShockDepth = 0.9f;
        private const float ShockStartSize = 0.55f;
        private const float ShockSwell = 1.2f;
        // The arc is never wider than this share of the way it has to go: a gun right at the feet gets a small one.
        private const float ShockMaxWidthShare = 0.7f;
        private const float FissureWidth = 0.9f;
        private const float FissureGlow = 1.3f;
        private const float MinShockReach = 0.05f;

        private const float HitHeight = 0.45f;
        private const float BossBurst = 1.8f;

        // The thrown thing of a lash and a volley: seconds in the air, how high it arcs, where it leaves the body.
        private const float GlobSeconds = 0.42f;
        private const float GlobArc = 1.1f;
        private const float GlobSize = 1.1f;
        private const float ShardSeconds = 0.13f;
        private const float ShardArc = 0.08f;
        private const float ShardSize = 0.8f;
        private const float MaxFlightShare = 0.6f;
        private const float ThrowHeight = 0.55f;
        private const float ThrowForward = 0.3f;
        private const float MinThrownSize = 0.8f;
        private const float MaxThrownSize = 2.4f;
        private const float MinHeading = 0.0001f;

        private StrikeStyle _style;
        private StrikeTheme _theme;
        private Color _colour;
        private bool _boss;
        private MeshRenderer _ring;
        private MeshRenderer _shock;
        private MeshRenderer _fissure;
        private MaterialPropertyBlock _block;
        private StrikeImpactView _impact;
        private EnemyBoltView _thrown;
        private Transform _thrower;
        private Vector3 _target;
        private Vector3 _from;
        private float _seconds = 1f;
        private float _wind;
        private float _sinceHit = float.PositiveInfinity;
        private float _pullFrom;
        private float _spin;
        private bool _winding;
        private bool _threw;

        /// <summary>Zero at rest, one while pulled back; falls to zero as the lunge goes out.</summary>
        public float Pull { get; private set; }

        /// <summary>Zero at rest, one at the blow; swings through zero and settles after it.</summary>
        public float Lunge { get; private set; }

        /// <summary>A unit wobble while the creature holds its wind-up, zero otherwise.</summary>
        public float Tremble { get; private set; }

        /// <summary>The strike colour's hold on the body: rises over the wind-up, peaks on the blow, fades.</summary>
        public float Glow { get; private set; }

        /// <summary>Raised weapons and open jaws: up over the wind-up, down after the blow.</summary>
        public float Level { get; private set; }

        /// <summary>Flat, from the creature to its target; forward until a wind-up has started.</summary>
        public Vector3 Towards { get; private set; } = Vector3.forward;

        /// <summary>True from the start of a wind-up until its blow lands or it is dropped.</summary>
        public bool IsWinding => _winding;

        /// <summary>How far the wind-up under way has come, zero to one; zero without one.</summary>
        public float WindShare => _winding ? Mathf.Clamp01(_wind / _seconds) : 0f;

        /// <summary>True from the start of a wind-up until the body has settled after the blow.</summary>
        public bool IsPosed => _winding || _sinceHit < SettleSeconds || Pull > 0f || Level > 0f || Glow > 0f;

        public Color Colour => _colour;

        public StrikeStyle Style => _style;

        public static EnemyBraceView Create(Transform parent, EnemyDefinition definition)
        {
            var go = new GameObject("Strike");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<EnemyBraceView>();
            view._style = definition.StrikeStyle;
            view._theme = definition.StrikeTheme;
            view._colour = definition.StrikeColor;
            view._boss = definition.IsBoss;
            view.Build(parent);
            return view;
        }

        private void Build(Transform field)
        {
            _block = new MaterialPropertyBlock();
            _ring = Mark();
            if (_style == StrikeStyle.Slam)
            {
                _shock = Card("StrikeShock", GlowDecal.ShockFrontMaterial());
                _fissure = Card("StrikeFissure", RunnerMaterial(StrikeLook.For(_theme).Runner));
            }

            _impact = StrikeImpactView.Create(transform, _theme, _colour);
            if (_style == StrikeStyle.Lash || _style == StrikeStyle.Volley)
            {
                _thrown = EnemyBoltView.Create(field, _colour, _theme);
            }
        }

        // What a slam sends along the ground behind its front: a crack of lava, a surge of slime, the furrows of a rake.
        private static Material RunnerMaterial(StrikeRunner runner)
        {
            switch (runner)
            {
                case StrikeRunner.Ooze:
                    return GlowDecal.OozeMaterial();
                case StrikeRunner.Gouge:
                    return GlowDecal.ClawMaterial();
                default:
                    return GlowDecal.FissureMaterial();
            }
        }

        // The mark under the gun: one flat card with the shared maw material, coloured through a property block.
        private MeshRenderer Mark() => Card("StrikeMark", GlowDecal.StrikeMarkMaterial(StrikeLook.For(_theme).Edge));

        // One flat additive card of this view, off until it is shown.
        private MeshRenderer Card(string cardName, Material material)
        {
            var go = new GameObject(cardName);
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

        /// <summary>A wind-up starts: the blow lands on the target after the given seconds.</summary>
        public void Begin(Vector3 target, float seconds)
        {
            _target = target;
            _seconds = Mathf.Max(seconds, 0.01f);
            _wind = 0f;
            _pullFrom = Pull;
            _winding = true;
            _threw = false;
            _sinceHit = float.PositiveInfinity;
            _spin = Random.Range(0f, 360f);
            gameObject.SetActive(true);
        }

        /// <summary>The blow lands. True when it was braced for, so the caller can skip its own wind-up.</summary>
        public bool Strike()
        {
            bool braced = _winding;
            _winding = false;
            if (!braced)
            {
                return false;
            }

            _sinceHit = 0f;
            Pull = 0f;
            Lunge = 1f;
            Glow = 1f;
            Burst();
            return true;
        }

        /// <summary>Back to rest at once: a fresh life out of the pool, or off the field.</summary>
        public void Clear()
        {
            _winding = false;
            _sinceHit = float.PositiveInfinity;
            Pull = 0f;
            Lunge = 0f;
            Tremble = 0f;
            Glow = 0f;
            Level = 0f;
            if (_thrown != null)
            {
                _thrown.Cancel();
            }

            _impact.Clear();
            gameObject.SetActive(false);
        }

        /// <summary>The body the blows leave from (round 88t): an arc thrown at the target stays rooted in it.</summary>
        public void TieTo(Transform thrower) => _thrower = thrower;

        /// <summary>
        /// Advances the beats and the mark; the body calls it every frame with where it is and how long it is. A
        /// wind-up whose creature no longer stands (its gun was sold under it) is dropped.
        /// </summary>
        public void Tick(float deltaTime, bool striking, Vector3 body, float bodyLength)
        {
            if (_winding && !striking)
            {
                _winding = false;
            }

            _from = body;
            if (_winding)
            {
                Wind(deltaTime, body, bodyLength);
            }
            else
            {
                Settle(deltaTime);
            }

            ShowMark(_winding || _sinceHit < Mathf.Max(RingPopSeconds, ShockAfterSeconds));
        }

        private void Wind(float deltaTime, Vector3 body, float bodyLength)
        {
            _wind += deltaTime;
            Vector3 towards = _target - body;
            towards.y = 0f;
            Towards = towards.sqrMagnitude > MinHeading ? towards.normalized : Towards;

            float lunge = Mathf.Min(LungeSeconds, _seconds * MaxLungeShare);
            float pulled = Mathf.Lerp(_pullFrom, 1f, EaseOut(Mathf.Clamp01(_wind / (_seconds * PullShare))));
            float out01 = Mathf.Clamp01((_wind - (_seconds - lunge)) / lunge);
            // The lunge accelerates into the blow; the pull is given back as it goes.
            Lunge = out01 * out01;
            Pull = pulled * (1f - out01);
            bool holding = _wind > _seconds * PullShare && out01 <= 0f;
            Tremble = holding ? Mathf.Sin(_wind * TrembleSpeed) : 0f;
            float share = Mathf.Clamp01(_wind / _seconds);
            Glow = share * share * WindUpGlow;
            Level = Mathf.Max(Level, pulled);
            Throw(body, bodyLength);
        }

        private void Settle(float deltaTime)
        {
            _sinceHit += deltaTime;
            // A damped swing: out at the blow, back through rest, still within half a second.
            Lunge = _sinceHit < SettleSeconds
                ? Mathf.Exp(-SettleDamping * _sinceHit) * Mathf.Cos(_sinceHit / SettleSeconds * SettleSwings * 2f * Mathf.PI)
                : 0f;
            Pull = Mathf.MoveTowards(Pull, 0f, deltaTime / RecoverSeconds);
            Tremble = 0f;
            Glow = Mathf.MoveTowards(Glow, 0f, deltaTime / GlowFadeSeconds);
            Level = Mathf.MoveTowards(Level, 0f, deltaTime / RecoverSeconds);
        }

        // A lash's glob and a volley's splinter leave so that they land with the blow.
        private void Throw(Vector3 body, float bodyLength)
        {
            if (_thrown == null || _threw)
            {
                return;
            }

            bool lash = _style == StrikeStyle.Lash;
            float flight = Mathf.Min(lash ? GlobSeconds : ShardSeconds, _seconds * MaxFlightShare);
            if (_wind < _seconds - flight)
            {
                return;
            }

            _threw = true;
            Vector3 from = body + Vector3.up * (ThrowHeight * bodyLength) + Towards * (ThrowForward * bodyLength);
            float size = Mathf.Clamp(bodyLength, MinThrownSize, MaxThrownSize) * (lash ? GlobSize : ShardSize);
            _thrown.Lob(from, _target + Vector3.up * HitHeight, size, flight, lash ? GlobArc : ShardArc);
            _thrown.Follow(_thrower);
        }

        private void ShowMark(bool marked)
        {
            float size = _boss ? BossRing : 1f;
            if (_ring.gameObject.activeSelf != marked)
            {
                _ring.gameObject.SetActive(marked);
            }

            if (marked)
            {
                var ground = new Vector3(_target.x, _target.y + RingHeight, _target.z);
                float share = Mathf.Clamp01(_wind / _seconds);
                if (_winding)
                {
                    PlaceMark(ground, Mathf.Lerp(RingOuter, RingInner, EaseOut(share)) * size, _spin + share * RingTurnDegrees, Mathf.Lerp(RingStartAlpha, 1f, share) * (1f + share));
                }
                else
                {
                    float pop = Mathf.Clamp01(_sinceHit / RingPopSeconds);
                    PlaceMark(ground, Mathf.Lerp(RingInner, RingPopSize, EaseOut(pop)) * size, _spin + RingTurnDegrees, (1f - pop) * (1f - pop) * RingHitGlow);
                }
            }

            ShowShock();
        }

        // The slam's shock: a broken arc leaves the feet a moment before the blow, runs along the ground to the gun and
        // is there when the blow lands, a crack glowing behind it. It never goes past the gun: it swells a little there
        // and is gone.
        private void ShowShock()
        {
            if (_shock == null)
            {
                return;
            }

            float run = _winding ? (_wind - (_seconds - ShockSeconds)) / ShockSeconds : 1f + _sinceHit / ShockAfterSeconds;
            var feet = new Vector3(_from.x, _target.y + RingHeight, _from.z);
            Vector3 line = new Vector3(_target.x, feet.y, _target.z) - feet;
            float reach = line.magnitude;
            bool shown = run > 0f && run < 2f && reach > MinShockReach;
            if (_shock.gameObject.activeSelf != shown)
            {
                _shock.gameObject.SetActive(shown);
                _fissure.gameObject.SetActive(shown);
            }

            if (!shown)
            {
                return;
            }

            Vector3 heading = line / reach;
            float along = Mathf.Clamp01(run);
            float after = Mathf.Clamp01(run - 1f);
            float fade = (1f - after) * (1f - after);
            float size = (_boss ? BossRing : 1f) * Mathf.Lerp(ShockStartSize, 1f, along) * Mathf.Lerp(1f, ShockSwell, EaseOut(after));
            Quaternion flat = Quaternion.Euler(90f, Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg, 0f);
            float depth = ShockDepth * size;
            Transform front = _shock.transform;
            front.SetPositionAndRotation(feet + heading * (reach * along - GlowDecal.ShockFrontLead * depth), flat);
            front.localScale = new Vector3(Mathf.Min(ShockWidth * size, reach * ShockMaxWidthShare), depth, 1f);
            GlowDecal.SetMarkColour(_shock, _block, _colour * (RingGlow * ShockGlow * fade));
            float cracked = reach * along;
            Transform crack = _fissure.transform;
            crack.SetPositionAndRotation(feet + heading * (cracked * 0.5f), flat);
            crack.localScale = new Vector3(FissureWidth * (_boss ? BossRing : 1f), cracked, 1f);
            GlowDecal.SetMarkColour(_fissure, _block, _colour * (RingGlow * FissureGlow * fade));
        }

        // The card lies flat; its fangs' ring sits at the given radius. The material adds light, so its colour is its strength.
        private void PlaceMark(Vector3 centre, float radius, float turn, float strength)
        {
            Transform at = _ring.transform;
            at.position = centre;
            at.rotation = Quaternion.Euler(90f, turn, 0f);
            float width = radius * 2f / GlowDecal.MawRing;
            at.localScale = new Vector3(width, width, 1f);
            GlowDecal.SetMarkColour(_ring, _block, _colour * (RingGlow * strength));
        }

        // The blow on its target: what the creature's theme leaves there.
        private void Burst() => _impact.Burst(_target + Vector3.up * HitHeight, _target.y, _boss ? BossBurst : 1f);

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
    }
}
