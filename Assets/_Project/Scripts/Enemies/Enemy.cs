using System;
using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Walks or flies along a list of waypoints and can be targeted. Rollers alternate walking with faster rolling,
    /// flyers may stop to strike the gates they pass, trail layers drop a patch every so often, and anything can be
    /// slowed or hurried for a while. Has no knowledge of how it looks.
    /// </summary>
    public sealed class Enemy : MonoBehaviour, ITargetable, ISourcedTarget, IHitBudget, IFamilyMember, IConditionable, IChillable, IHuddled
    {
        private const float ArrivalDistance = 0.02f;
        private const float MinSpeedFactor = Afflictions.MinSpeedFactor;
        private const float MaxSpeedFactor = 3f;

        /// <summary>How near a gate a walker comes before the gate holds it: one cell in front is kept free for the hero.</summary>
        public const float BlockadeStopDistance = 1.4f;

        /// <summary>Seconds a creature keeps biting a gate that loses no health before it gives up and burrows away.</summary>
        public const float GateStalemateSeconds = 45f;
        private const float StalemateHeadway = 0.001f;

        // Distance between two patches of a trail, so a slow crawler still leaves an unbroken smear.
        private const float TrailSpacing = 0.55f;

        private EnemyDefinition _definition;
        private Vector3[] _waypoints;
        private int _nextWaypoint;
        private float _travelled;
        private float _toGoal;
        private float _heightOffset;
        private TargetRegistry _registry;
        private StructureRegistry _structures;
        private float _attackCooldown;

        // The gate a held creature is gnawing at, how long, and the health it found there: no headway for GateStalemateSeconds and
        // it gives up (round 25: a lone Skitter at a drone-repaired gate out of every gun's reach held Shard Ridge Easy open for ever).
        private IStructure _heldBlocker;
        private float _heldSeconds;
        private float _heldHealthFraction;
        private bool _active;

        // Slow, condition and regrowth (S5): one pure class for the creature's whole pooled life, reset in Initialize.
        private readonly Afflictions _afflictions = new Afflictions();
        private float _hasteFactor = 1f;
        private float _hasteRemaining;
        private float _speedMultiplier = 1f;
        private float _structureDamageMultiplier = 1f;

        // Round 88j: the share of its bite whatever bars the road takes (a level boss lands part of it; the base takes all).
        private float _gateBiteShare = 1f;
        // C3, the weavers' threads: who mends it now, and what it has had back from threads in this life, in points.
        private FrostThreads _mender;
        private float _mended;
        private bool _rolling;
        private float _rollTimer;
        private int _gateStrikesLeft;
        private int _gunStrikesLeft;
        private IStructure _gunTarget;
        private IStructure _siegeTarget;
        private bool _siegedThisStep;
        // Round 88o, a walker: the seconds it still stands after its last blow, and the seconds it still walks on before
        // it may brace again.
        private float _strikeRecovery;
        private float _strikeRest;
        private readonly System.Collections.Generic.List<IStructure> _gunsInReach = new System.Collections.Generic.List<IStructure>(1);
        private float _sinceTrailDrop;
        private bool _directed;
        private float _concealedShare = -1f;
        private float _pace = 1f;
        private float _damageScale = 1f;
        private readonly SealedIce _ice = new SealedIce();
        private bool _warded;
        private float _bridgeLift;

        // C2-F4, the Decoy Beacon: the lure it is drawn to, where it left its road for it, and whether it is off the
        // road still (on its way to the lure, biting it, or walking back once the lure is gone).
        private ILure _lure;
        private Vector3 _lureAnchor;
        private bool _offRoad;

        // The walkers a lure draws stand in a fan on the road's side of it, each at its own place (told apart by the pace
        // each already has), so a pack does not pile up on one spot.
        private const float LureFanDegrees = 140f;
        private const float LureFanSpread = 53f;

        // A walker passing a gate a boss stands on climbs over it within this distance of the gate's middle.
        private const float BridgeReach = 1.6f;

        public EnemyDefinition Definition => _definition;

        /// <summary>How fast this individual walks compared to its kind, so a group does not march in step.</summary>
        public float SpeedMultiplier => _speedMultiplier;

        public Health Health { get; private set; }

        /// <summary>Its bounty, before its wave's share and the difficulty's income.</summary>
        public int Reward { get; private set; }

        /// <summary>The wave that sent it (1 is the first), or sent the creature it came from; 0 outside a wave.</summary>
        public int SentByWave { get; private set; }

        /// <summary>Names the wave it belongs to; the next Initialize resets it.</summary>
        public void SentBy(int wave) => SentByWave = wave;

        public Vector3 Position => transform.position;

        /// <summary>Direction of travel on the ground plane, for views that turn towards it.</summary>
        public Vector3 Heading { get; private set; } = Vector3.forward;

        /// <summary>
        /// How much of its own width a body that lies on the ground keeps across its heading (1: all of it), so a road
        /// narrower than it fits it between the edge stones. Set by the spawner from the road; views read it.
        /// </summary>
        public float BodyFit { get; private set; } = 1f;

        /// <summary>Narrows a ground body to a share of its width (clamped to 0.1..1); the next Initialize resets it.</summary>
        public void FitBody(float share) => BodyFit = Mathf.Clamp(share, 0.1f, 1f);

        public TargetLayers Layer => _definition.Layer;

        /// <summary>Distance covered along the road, counted from the road's start even for enemies that joined it halfway.</summary>
        public float PathProgress => _travelled;

        /// <summary>
        /// The road still ahead of it, to the end of its own route. Guns rank by this and not by <see cref="PathProgress"/>:
        /// a side road or an air route is far shorter than the main road, so a creature at the last gate had "travelled"
        /// less than one halfway down the main road and the guns shot past it (Remco, 2026-11-23).
        /// </summary>
        public float DistanceToGoal => _toGoal;

        public bool IsAlive => _active && Health != null && !Health.IsDead;

        /// <summary>Where this enemy came up, so the view can play the right entrance.</summary>
        public EnemyOrigin Origin { get; private set; }

        /// <summary>True while a roller is curled up and rolling.</summary>
        public bool IsRolling => _rolling;

        /// <summary>True while a haste (a trail or a pack's rage) is pushing this creature on.</summary>
        public bool IsHasted => _hasteRemaining > 0f;

        /// <summary>True while a chilling hit still holds the creature back.</summary>
        public bool IsSlowed => _afflictions.IsSlowed;

        /// <summary>True while a cold gun's hit holds it (<see cref="IChillable"/>): what the Shatter breaks.</summary>
        public bool IsChilled => _afflictions.IsChilled;

        /// <summary>True while its clear ice holds (C3-F7, <see cref="SealedIce"/>): only a share of every hit comes through.</summary>
        public bool IsSealed => _ice.Holds;

        /// <summary>Raised when fire on the chilled creature breaks its ice, before that hit lands.</summary>
        public event Action<Enemy> SealBroke;

        /// <summary>True while a film is on it (<see cref="IConditionable"/>): it takes the film's pulses and nothing heals it.</summary>
        public bool IsConditioned => _afflictions.IsConditioned;

        /// <summary>True while its body is knitting back (a regrowing kind, wounded and left alone).</summary>
        public bool IsRegrowing => _afflictions.IsRegrowing;

        /// <summary>
        /// Sets what healing is worth on this creature while a film is on it, for a test or a lab. In play nothing
        /// calls it: <see cref="Initialize"/> already sets the creature's own value (EnemyDefinition.ConditionHealFactorOr:
        /// a boss's own factor, else the combat rules'). It takes hold with the next film.
        /// </summary>
        public void SetConditionedHealFactor(float factor) => _afflictions.ConditionedHealFactor = factor;

        /// <summary>Raised after Initialize, so a view can rebind to the new Health.</summary>
        public event Action<Enemy> Initialized;

        /// <summary>
        /// Raised at the end of every <see cref="Step"/> the creature is still on the field for, with its time step: the parts
        /// that run on the creature's own clock (its hidden window) step here, so whoever steps a creature by hand (a probe, a
        /// test) steps them too, in the same order as a frame does.
        /// </summary>
        public event Action<float> Stepped;

        public event Action<Enemy> Killed;

        public event Action<Enemy> ReachedEnd;

        /// <summary>Raised when the enemy is taken off the field, killed or not; every view clears what it hung beside it.</summary>
        public event Action<Enemy> Deactivated;

        /// <summary>Raised each time this enemy hits a structure, with the place it hit, so a view can play the attack.</summary>
        public event Action<Vector3> Attacked;

        /// <summary>
        /// Round 88n: the creature has stopped and braces for a blow on a gun at the given place, which lands after the
        /// given seconds. For the view (a pose, a glow) and for sound; the timing is the logic's own.
        /// </summary>
        public event Action<Vector3, float> Braced;

        /// <summary>
        /// Round 88r: the creature stands at a gate or the base (a walker held up, a flyer over a gate, anything at the
        /// end of its road) and its next blow lands there after the given seconds. For views only: a boss's blow on a
        /// gate is drawn coming, as its blow on a gun is.
        /// </summary>
        public event Action<Vector3, float> SiegeBraced;

        /// <summary>True while the creature stands at a gate or the base and hits it (round 88r, for views).</summary>
        public bool IsBesieging => _siegeTarget != null;

        /// <summary>True while a lure holds the creature: it walks up to it or bites it. A hidden one cannot stay hidden then.</summary>
        public bool IsLured => _lure != null;

        /// <summary>Round 88p: a braced blow has just landed on this gun. For views only (the gun's flinch).</summary>
        public event Action<IStructure> GunStruck;

        /// <summary>True while the creature stands or hovers still to strike a gun (round 88n).</summary>
        public bool IsStriking => _strikeRecovery > 0f || (!GunLost() && _gunStrikesLeft > 0);

        // True when the gun it was striking is no target any more: none chosen, wrecked, or gone from the level (sold,
        // or its object destroyed with a wreck cleared: a structure leaves the registry before its object goes).
        private bool GunLost() => _gunTarget == null || !_structures.Contains(_gunTarget) || !_gunTarget.IsAlive;

        /// <summary>Raised when a roller curls up (true) or unrolls (false).</summary>
        public event Action<bool> RollChanged;

        /// <summary>Raised when a slow takes hold on a creature that was moving freely, so audio can play the chill once.</summary>
        public event Action Slowed
        {
            add => _afflictions.Slowed += value;
            remove => _afflictions.Slowed -= value;
        }

        /// <summary>
        /// Raised when a film takes hold (S5 3.4): the health bar shows its film and struck-out plus, the body its view.
        /// A view must also clear its film, chill and regrowth marks on <see cref="Initialized"/> and
        /// <see cref="Deactivated"/>: a creature that dies under a film or is pooled gets no ending event.
        /// </summary>
        public event Action Conditioned
        {
            add => _afflictions.Conditioned += value;
            remove => _afflictions.Conditioned -= value;
        }

        /// <summary>Raised when the film's last pulse has landed and healing works again.</summary>
        public event Action ConditionEnded
        {
            add => _afflictions.ConditionEnded += value;
            remove => _afflictions.ConditionEnded -= value;
        }

        /// <summary>Raised when the body starts (true) or stops (false) knitting back (S5 3.3): the health bar's glow and chevrons.</summary>
        public event Action<bool> RegrowthChanged
        {
            add => _afflictions.RegrowthChanged += value;
            remove => _afflictions.RegrowthChanged -= value;
        }

        /// <summary>Raised with the ground position where a trail layer left a fresh patch.</summary>
        public event Action<Enemy, Vector3> TrailDropped;

        /// <summary>Raised with the creature, what hit it (a tower, or null) and the damage it took.</summary>
        public event Action<Enemy, object, float> DamagedBy;

        /// <summary>Raised for every pulse of the film on it, with what the pulse did; raised as well as <see cref="DamagedBy"/>.</summary>
        public event Action<Enemy, float> FilmHurt;

        /// <summary>Raised with the damage of anything that reached it while it was hidden (a mine going off over a burrow).</summary>
        public event Action<Enemy, float> StruckWhileHidden;

        /// <summary>Raised every step a living gate holds a walker up, with that gate.</summary>
        public event Action<Enemy, IStructure> HeldByGate;

        /// <summary>Raised when the creature gives up on a gate it makes no headway against (see GateStalemateSeconds).</summary>
        public event Action<Enemy> GaveUp;

        /// <summary>True while a boss mechanic moves the creature itself: its own walk, siege and attacks wait.</summary>
        public bool IsDirected => _directed;

        /// <summary>
        /// Where a boss that an act has taken off its road will come back to it, while the act knows; else null. What it
        /// sends out meanwhile joins a road no further along (Game.Levels.CalledRoads).
        /// </summary>
        public Vector3? ReturnsTo { get; private set; }

        /// <summary>True while it is hidden under the ground or a liquid: towers cannot aim at it.</summary>
        public bool IsConcealed => _concealedShare >= 0f;

        /// <summary>True while a boss ward seals it: every hit, aimed or blast, is turned away (towers still aim and fire).</summary>
        public bool IsWarded => _warded;

        /// <summary>World units per second it walks right now, before slows and hastes.</summary>
        public float GroundSpeed => _definition.Speed * _speedMultiplier * _pace;

        public void Initialize(
            EnemyDefinition definition,
            Vector3[] waypoints,
            float healthMultiplier,
            float rewardMultiplier,
            float heightOffset,
            TargetRegistry registry,
            StructureRegistry structures,
            float speedMultiplier = 1f,
            EnemyOrigin origin = EnemyOrigin.Gate,
            float progressOffset = 0f,
            float structureDamageMultiplier = 1f,
            float gateBiteShare = 1f)
        {
            _definition = definition;
            _speedMultiplier = speedMultiplier;
            _structureDamageMultiplier = structureDamageMultiplier;
            _gateBiteShare = gateBiteShare;
            _waypoints = waypoints;
            // Faces along its road from the first frame, so a creature that stands still (the menu guardian) does not
            // keep the default heading and show the player its back.
            if (waypoints.Length > 1)
            {
                Vector3 first = waypoints[1] - waypoints[0];
                first.y = 0f;
                if (first.sqrMagnitude > 0.000001f)
                {
                    Heading = first.normalized;
                }
            }

            _nextWaypoint = 1;
            _travelled = progressOffset;
            _toGoal = RouteLength(waypoints);
            _heightOffset = heightOffset;
            _registry = registry;
            _structures = structures;
            _attackCooldown = 0f;
            _heldBlocker = null;
            _heldSeconds = 0f;
            _lure = null;
            _offRoad = false;
            CombatRules rules = definition.Rules;
            _afflictions.Reset(
                definition.RegrowPerSecond,
                definition.RegrowDelay,
                rules != null ? rules.ConditionPulseSeconds : CombatRules.DefaultConditionPulseSeconds,
                definition.ConditionHealFactorOr(rules != null ? rules.ConditionedHealFactor : 0f));
            _afflictions.FilmDamageFactor = definition.FilmDamageFactor;
            _mender = null;
            _mended = 0f;
            _hasteFactor = 1f;
            _hasteRemaining = 0f;
            _rolling = false;
            _rollTimer = definition.WalkSeconds;
            _gateStrikesLeft = definition.Flies ? definition.GateStrikes : 0;
            _gunStrikesLeft = definition.GunStrikes;
            _siegeTarget = null;
            _gunTarget = null;
            _strikeRecovery = 0f;
            _strikeRest = 0f;
            _sinceTrailDrop = 0f;
            _directed = false;
            ReturnsTo = null;
            _concealedShare = -1f;
            _warded = false;
            _pace = 1f;
            _damageScale = 1f;
            _ice.Reset(definition.Seal);
            _bridgeLift = 0f;
            SourceScale = null;
            BodyFit = 1f;
            Origin = origin;
            Reward = Mathf.RoundToInt(definition.Reward * rewardMultiplier);
            SentByWave = 0;
            Health = new Health(definition.MaxHealth * healthMultiplier, definition.Armor * healthMultiplier);
            Health.Died += OnDied;
            transform.position = waypoints[0] + Vector3.up * heightOffset;
            Heading = waypoints.Length > 1 ? Flat(waypoints[1] - waypoints[0]) : Vector3.forward;
            _active = true;
            _registry.Add(this);
            Initialized?.Invoke(this);
        }

        /// <summary>What it is made of, as the combat rules' family table reads it (<see cref="IFamilyMember"/>).</summary>
        public CreatureFamily Family => _definition != null ? _definition.Family : CreatureFamily.None;

        // Filled and read within one call, so every creature shares it.
        private static readonly System.Collections.Generic.List<ITargetable> PackAround = new System.Collections.Generic.List<ITargetable>(32);

        /// <summary>Share of a blast that lands on it (C3, <see cref="IHuddled"/>): its pack is counted only when a blast asks, never per frame.</summary>
        public float BlastShare
        {
            get
            {
                if (_definition == null || !_definition.Huddle.Huddles || !_active)
                {
                    return 1f;
                }

                int mates = 0;
                _registry.FindInRadius(Position, _definition.Huddle.Radius, Layer, PackAround);
                foreach (ITargetable other in PackAround)
                {
                    mates += other is Enemy mate && mate != this && mate.Definition == _definition ? 1 : 0;
                }

                PackAround.Clear();
                return _definition.Huddle.ShareWith(mates);
            }
        }

        /// <summary>The weaver whose thread it hangs on (C3, <see cref="FrostThreads"/>), or null.</summary>
        public FrostThreads Mender => _mender;

        /// <summary>What threads have given it back in this life, in points: never more than the weaver's life share of its body.</summary>
        public float MendedPoints => _mended;

        /// <summary>
        /// True when a thread has something to mend on it: it is wounded in the open, no film blocks its healing and its
        /// budget is not spent. A boss takes no thread: its health is the fight's length.
        /// </summary>
        public bool CanBeMended(float lifeShare) =>
            IsAlive && !_definition.IsBoss && !IsConcealed && Health.Current < Health.Max && Health.HealFactor > 0f && _mended < lifeShare * Health.Max;

        public void TieTo(FrostThreads mender) => _mender = mender;

        /// <summary>Lets go of the thread, if it is this weaver's.</summary>
        public void Untie(FrostThreads mender)
        {
            if (_mender == mender)
            {
                _mender = null;
            }
        }

        /// <summary>Knits back a share of its maximum body, up to what it lost and what its budget has left; body only, through the door every heal takes.</summary>
        public void Mend(float share, float lifeShare)
        {
            if (!IsAlive)
            {
                return;
            }

            float before = Health.Current;
            Health.Heal(Mathf.Min(share * Health.Max, lifeShare * Health.Max - _mended));
            _mended += Health.Current - before;
        }

        /// <summary>The creatures of its own layer within a radius of it, itself included.</summary>
        public void FindAround(float radius, System.Collections.Generic.List<ITargetable> results) => _registry.FindInRadius(Position, radius, Layer, results);

        // Anything without a source (a mine, the hero, a pulse) counts as a blast: it still reaches a hidden boss in part.
        public void TakeDamage(float amount) => TakeDamageFrom(amount, null, true);

        /// <summary>
        /// The size of the one aimed hit of this kind that would kill it now (<see cref="IHitBudget"/>); infinite while it
        /// is warded or hidden. A boss's own scaling per source is left out: a boss never dies to one pulse.
        /// </summary>
        public float HitToKill(DamageProfile profile)
        {
            float share = profile.Against(Layer, Family) * _damageScale * _ice.DamageShare;
            if (Health == null || !_active || _warded || IsConcealed || share <= 0f)
            {
                return float.PositiveInfinity;
            }

            return Health.HitToKill(Hits.ArmourFactorOf(profile)) / share;
        }

        public void TakeDamageFrom(float amount, object source, bool splash, float armourFactor = 1f)
        {
            if (Health == null || !_active || _warded)
            {
                return;
            }

            if (IsConcealed)
            {
                // An aimed shot cannot find it; a blast that lands on the spot reaches it at a share.
                if (!splash)
                {
                    return;
                }

                StruckWhileHidden?.Invoke(this, amount);
                amount *= _concealedShare;
            }

            // Broken before the hit is weighed, so the fire that breaks the ice lands in full.
            if (_ice.Crack(source, IsChilled))
            {
                SealBroke?.Invoke(this);
            }

            amount *= _damageScale * _ice.DamageShare;
            if (SourceScale != null)
            {
                amount *= SourceScale(source);
            }

            if (amount <= 0f)
            {
                return;
            }

            // The event carries what the hit was worth (armour chipped plus body hurt), so a tally sees a light pulse on armour as the fraction it was.
            // Noted before the hit lands: a killing hit then stops the regrowth (and tells its view) before the death is announced.
            _afflictions.NoteHit();
            bool film = _afflictions.IsPulsing;
            float dealt = Health.TakeDamage(amount, armourFactor);
            if (film)
            {
                FilmHurt?.Invoke(this, dealt);
            }

            DamagedBy?.Invoke(this, source, dealt);
        }

        /// <summary>Lays a film on it or renews it (<see cref="IConditionable"/>); nothing clings to a warded or hidden creature.</summary>
        public void ApplyCondition(Condition condition, object source)
        {
            if (!_active || _warded || IsConcealed)
            {
                return;
            }

            _afflictions.ApplyCondition(condition, source, Health);
        }

        /// <summary>Hands the creature to a boss mechanic (true) or back to its own walk (false).</summary>
        public void SetDirected(bool directed) => _directed = directed;

        /// <summary>Says where an act will bring it back to its road, or null when that is not known (any more).</summary>
        public void SetReturnsTo(Vector3? point) => ReturnsTo = point;

        /// <summary>
        /// Hides it from aiming (under the ground or a liquid), with the share of a blast that still reaches it; zero means
        /// nothing gets through. Shows it again when <paramref name="concealed"/> is false.
        /// </summary>
        public void SetConcealed(bool concealed, float blastShare = 0f)
        {
            _concealedShare = concealed ? Mathf.Clamp01(blastShare) : -1f;
            _registry?.SetConcealed(this, concealed);
        }

        /// <summary>Seals the creature against every hit (a boss ward) or opens it again.</summary>
        public void SetWarded(bool warded) => _warded = warded;

        /// <summary>A speed factor of its own on top of its kind's (an enraged boss).</summary>
        public void SetPace(float pace) => _pace = Mathf.Max(MinSpeedFactor, pace);

        /// <summary>The share of every hit that lands (ice armour soaking it, a cracked armour letting double through).</summary>
        public float DamageScale => _damageScale;

        public void SetDamageScale(float scale) => _damageScale = Mathf.Max(0f, scale);

        /// <summary>
        /// A share of the hits from one source on top of <see cref="DamageScale"/> (a boss that has learned a weapon takes
        /// half from it), or null for every source alike. Cleared whenever the creature is sent out again.
        /// </summary>
        public Func<object, float> SourceScale { get; set; }

        /// <summary>Puts a directed creature at a point (its height included) facing a direction on the ground.</summary>
        public void Place(Vector3 position, Vector3 heading)
        {
            transform.position = position;
            Heading = Flat(heading);
        }

        /// <summary>Gives the creature a new way to walk from where it is, counted from a road progress, and lets it walk.</summary>
        public void Reroute(Vector3[] route, float progress)
        {
            _waypoints = route;
            _nextWaypoint = route.Length > 1 ? 1 : route.Length;
            _travelled = progress;
            _directed = false;
            ReturnsTo = null;
            // A new way starts where it stands: whatever drew it off its old road is behind it.
            _lure = null;
            _offRoad = false;
            _toGoal = RouteLength(route);
            // S5 P2: a new way ends a stop at a gun, so a blow braced for before a dive never lands from where it comes up.
            if (_gunTarget != null || _strikeRecovery > 0f)
            {
                WalkOn();
                _gunTarget = null;
                _attackCooldown = 0f;
            }

            if (route.Length > 1)
            {
                Heading = Flat(route[1] - route[0]);
            }
        }


        /// <summary>
        /// Round C2-F9: the speed of a walk the creature does not lead itself (a boss's hunt or its way back to the road):
        /// its own speed under the slow on it, whose clock runs while it walks, as on the road. A Cryo holds a boss off the
        /// road as much as on it.
        /// </summary>
        public float DirectedSpeed(float deltaTime) => GroundSpeed * _afflictions.ConsumeSlow(deltaTime);

        public void ApplySlow(float speedFactor, float seconds)
        {
            if (!_active || seconds <= 0f)
            {
                return;
            }

            _afflictions.ApplySlow(speedFactor, seconds);
        }

        public void NoteChill(float seconds)
        {
            if (_active)
            {
                _afflictions.NoteChill(_ice.ChillSeconds(seconds));
            }
        }

        /// <summary>Speeds the creature up for a while; the strongest haste wins, like slows. Slows still apply on top.</summary>
        public void ApplyHaste(float speedFactor, float seconds)
        {
            if (!_active || seconds <= 0f)
            {
                return;
            }

            if (_hasteRemaining <= 0f || speedFactor >= _hasteFactor)
            {
                _hasteFactor = Mathf.Clamp(speedFactor, 1f, MaxSpeedFactor);
            }

            _hasteRemaining = Mathf.Max(_hasteRemaining, seconds);
        }

        /// <summary>Called by whoever pools this enemy when it is released.</summary>
        public void Deactivate()
        {
            if (!_active)
            {
                return;
            }

            _active = false;
            _concealedShare = -1f;
            _warded = false;
            _directed = false;
            ReturnsTo = null;
            _registry.Remove(this);
            Health.Died -= OnDied;
            // The film goes with the creature and lets go of the tower that laid it.
            _afflictions.Release();
            Deactivated?.Invoke(this);
        }

        /// <summary>The way still ahead: from where the enemy stands now to the end of its route.</summary>
        public Vector3[] RemainingRoute()
        {
            int left = Mathf.Max(0, _waypoints.Length - _nextWaypoint);
            var route = new Vector3[left + 1];
            route[0] = new Vector3(transform.position.x, 0f, transform.position.z);
            for (int i = 0; i < left; i++)
            {
                route[i + 1] = _waypoints[_nextWaypoint + i];
            }

            return route;
        }

        private static float RouteLength(Vector3[] route)
        {
            float length = 0f;
            for (int i = 1; i < route.Length; i++)
            {
                length += Vector3.Distance(route[i - 1], route[i]);
            }

            return length;
        }

        private void Update() => Step(Time.deltaTime);

        /// <summary>Advances the enemy by a time step. Update calls it with the frame time; tests call it directly.</summary>
        public void Step(float deltaTime)
        {
            if (!_active)
            {
                return;
            }

            // A film and regrowth run on whatever it does: held at a gate, striking a gun or moved by a boss mechanic.
            // The slow does not: it keeps the clock it always had and runs down only while the creature walks (CurrentSpeedFactor).
            _afflictions.Tick(deltaTime, Health, this);
            if (_active && !_directed)
            {
                _siegedThisStep = false;
                Advance(deltaTime);
                if (!_siegedThisStep)
                {
                    _siegeTarget = null;
                }
            }

            if (_active)
            {
                Stepped?.Invoke(deltaTime);
            }
        }

        private void Advance(float deltaTime)
        {
            if (IsHeldByBlockade(deltaTime))
            {
                // Nothing rolls through a gate: a roller unrolls to bite and starts a fresh walk afterwards.
                if (_rolling)
                {
                    SetRolling(false);
                }

                return;
            }

            if (IsDrawnOffRoad(deltaTime))
            {
                if (_rolling)
                {
                    SetRolling(false);
                }

                return;
            }

            if (IsStrikingGate(deltaTime))
            {
                return;
            }

            // Rounds 88n and 88o: a creature has one target at a time. It stands or hovers still at a gun while it
            // strikes it and never fires in passing.
            if (IsStrikingGun(deltaTime))
            {
                return;
            }

            UpdateRoll(deltaTime);
            // The climb over a bridged gate is laid on top of the walk, so the walk itself stays on the flat route.
            transform.position -= Vector3.up * _bridgeLift;

            float remaining = GroundSpeed * CurrentSpeedFactor(deltaTime) * deltaTime;
            float stepped = 0f;

            while (remaining > 0f && _nextWaypoint < _waypoints.Length)
            {
                Vector3 target = _waypoints[_nextWaypoint] + Vector3.up * _heightOffset;
                Vector3 toTarget = target - transform.position;
                float distance = toTarget.magnitude;

                if (distance <= remaining + ArrivalDistance)
                {
                    transform.position = target;
                    if (distance > ArrivalDistance)
                    {
                        Heading = Flat(toTarget);
                    }

                    remaining -= distance;
                    stepped += distance;
                    _travelled += distance;
                    _toGoal -= distance;
                    _nextWaypoint++;
                    continue;
                }

                Heading = Flat(toTarget);
                transform.position += toTarget / distance * remaining;
                _travelled += remaining;
                _toGoal -= remaining;
                stepped += remaining;
                remaining = 0f;
            }

            DropTrail(stepped);
            _bridgeLift = _definition.Flies ? 0f : _structures.BridgeLiftAt(transform.position, BridgeReach);
            transform.position += Vector3.up * _bridgeLift;

            if (_nextWaypoint >= _waypoints.Length && !IsBesiegingEnd(deltaTime))
            {
                ReachedEnd?.Invoke(this);
            }
        }

        private float CurrentSpeedFactor(float deltaTime)
        {
            float roll = _rolling ? _definition.RollSpeedMultiplier : 1f;
            float slow = _afflictions.ConsumeSlow(deltaTime);

            float haste = 1f;
            if (_hasteRemaining > 0f)
            {
                _hasteRemaining -= deltaTime;
                haste = _hasteFactor;
            }

            return roll * slow * haste;
        }

        // A trail layer leaves a patch every so many units of road behind it.
        private void DropTrail(float stepped)
        {
            if (!_definition.LeavesTrail || stepped <= 0f)
            {
                return;
            }

            _sinceTrailDrop += stepped;
            if (_sinceTrailDrop >= TrailSpacing)
            {
                _sinceTrailDrop = 0f;
                TrailDropped?.Invoke(this, transform.position);
            }
        }

        private void UpdateRoll(float deltaTime)
        {
            if (!_definition.Rolls)
            {
                return;
            }

            _rollTimer -= deltaTime;
            if (_rollTimer <= 0f)
            {
                SetRolling(!_rolling);
            }
        }

        private void SetRolling(bool rolling)
        {
            _rolling = rolling;
            _rollTimer = rolling ? _definition.RollSeconds : _definition.WalkSeconds;
            RollChanged?.Invoke(rolling);
        }

        // Walkers cannot pass a living blockade: they stop in front of it and hit it until it falls.
        private bool IsHeldByBlockade(float deltaTime)
        {
            if (_definition.Flies)
            {
                return false;
            }

            IStructure blocker = _structures.FindBlocker(transform.position, BlockadeStopDistance);
            if (blocker == null)
            {
                _heldBlocker = null;
                return false;
            }

            HeldByGate?.Invoke(this, blocker);
            if (_directed)
            {
                return true;
            }

            if (IsStalemate(blocker, deltaTime))
            {
                GaveUp?.Invoke(this);
                return true;
            }

            _attackCooldown -= deltaTime;
            bool struck = _attackCooldown <= 0f;
            if (struck)
            {
                blocker.TakeDamage(_definition.BlockadeDamage * _structureDamageMultiplier * (blocker.IsBase ? 1f : _gateBiteShare));
                Attacked?.Invoke(blocker.Position);
                _attackCooldown = Cadence.Idle(Cadence.Rearm(_attackCooldown, SiegeTempo(blocker)));
            }

            Besiege(blocker, struck);
            return true;
        }

        // C2-F4: a walker within a lure's radius leaves the road, walks up to the lure and bites it as it would a gate
        // (the same bite, at the same tempo), for as long as the lure lives. Then it walks back to where it left the road
        // and goes on; another lure that reaches that point draws it again. The road it has covered does not change
        // while it is off it, so the guns rank it as they did.
        private bool IsDrawnOffRoad(float deltaTime)
        {
            if (_lure != null && !_lure.IsAlive)
            {
                _lure = null;
            }

            if (_lure == null)
            {
                if (!_offRoad && !_definition.FollowsLures)
                {
                    return false;
                }

                _lure = _structures.FindLure(_offRoad ? _lureAnchor : transform.position);
                if (_lure == null)
                {
                    return _offRoad && !WalkBackToRoad(deltaTime);
                }

                if (!_offRoad)
                {
                    LeaveRoad();
                }
            }

            if (!StepTowards(LureStand(), deltaTime))
            {
                return true;
            }

            Heading = Flat(_lure.Position - transform.position);
            _attackCooldown -= deltaTime;
            bool struck = _attackCooldown <= 0f;
            if (struck)
            {
                _lure.TakeDamage(_definition.BlockadeDamage * _structureDamageMultiplier);
                Attacked?.Invoke(_lure.Position);
                _attackCooldown = Cadence.Idle(Cadence.Rearm(_attackCooldown, _definition.AttackInterval));
            }

            Besiege(_lure, struck);
            return true;
        }

        private void LeaveRoad()
        {
            // The climb over a bridged gate belongs to the road it leaves.
            transform.position -= Vector3.up * _bridgeLift;
            _bridgeLift = 0f;
            _lureAnchor = transform.position;
            _offRoad = true;
        }

        // Where this creature stands to bite: at the lure's bite distance, on the side it came from, turned by its own
        // share of the fan.
        private Vector3 LureStand()
        {
            Vector3 lure = _lure.Position;
            Vector3 side = _lureAnchor - lure;
            side.y = 0f;
            side = side.sqrMagnitude > 0.0001f ? side.normalized : -Heading;
            float share = _speedMultiplier * LureFanSpread;
            float turn = (share - Mathf.Floor(share) - 0.5f) * LureFanDegrees;
            Vector3 stand = lure + Quaternion.AngleAxis(turn, Vector3.up) * side * _lure.BiteDistance;
            stand.y = transform.position.y;
            return stand;
        }

        // True once it is back where it left the road.
        private bool WalkBackToRoad(float deltaTime)
        {
            if (StepTowards(_lureAnchor, deltaTime))
            {
                _offRoad = false;
            }

            return !_offRoad;
        }

        // Walks off the road towards a point at its own speed (slows and hastes count); true when it stands there.
        private bool StepTowards(Vector3 point, float deltaTime)
        {
            Vector3 toPoint = point - transform.position;
            toPoint.y = 0f;
            float distance = toPoint.magnitude;
            if (distance <= ArrivalDistance)
            {
                return true;
            }

            float step = GroundSpeed * CurrentSpeedFactor(deltaTime) * deltaTime;
            Heading = Flat(toPoint);
            if (distance <= step + ArrivalDistance)
            {
                transform.position += toPoint;
                return true;
            }

            transform.position += toPoint / distance * step;
            return false;
        }

        // A flyer with strikes left hovers over a gate it reaches and hits it a few times before flying on.
        // A gate whose health has not dropped since the creature arrived (a repair crew keeps up with its bites) is a stalemate after
        // GateStalemateSeconds; any headway, or another gate, starts the clock again.
        private bool IsStalemate(IStructure blocker, float deltaTime)
        {
            if (!ReferenceEquals(blocker, _heldBlocker) || blocker.HealthFraction < _heldHealthFraction - StalemateHeadway)
            {
                _heldBlocker = blocker;
                _heldSeconds = 0f;
                _heldHealthFraction = blocker.HealthFraction;
                return false;
            }

            _heldSeconds += deltaTime;
            return _heldSeconds >= GateStalemateSeconds;
        }

        private bool IsStrikingGate(float deltaTime)
        {
            if (_gateStrikesLeft <= 0)
            {
                return false;
            }

            IStructure gate = _structures.FindBlocker(transform.position, _definition.AttackRange);
            if (gate == null)
            {
                return false;
            }

            Heading = Flat(gate.Position - transform.position);
            _attackCooldown -= deltaTime;
            bool struck = _attackCooldown <= 0f;
            if (struck)
            {
                float damage = _definition.AttackDamage > 0f ? _definition.AttackDamage : _definition.BlockadeDamage;
                gate.TakeDamage(damage * _structureDamageMultiplier);
                Attacked?.Invoke(gate.Position);
                _attackCooldown = Cadence.Idle(Cadence.Rearm(_attackCooldown, _definition.AttackInterval));
                _gateStrikesLeft--;
            }

            if (_gateStrikesLeft > 0)
            {
                Besiege(gate, struck);
            }

            return true;
        }

        // At the end of the road a living base (or a gate standing there) is besieged: the creature stays and hits it
        // until one of them falls. Only with nothing left to attack does it slip through.
        private bool IsBesiegingEnd(float deltaTime)
        {
            IStructure target = _structures.FindBlocker(transform.position, _definition.AttackRange);
            if (target == null)
            {
                return false;
            }

            Heading = Flat(target.Position - transform.position);
            _attackCooldown -= deltaTime;
            bool struck = _attackCooldown <= 0f;
            if (struck)
            {
                target.TakeDamage(_definition.BlockadeDamage * _structureDamageMultiplier);
                Attacked?.Invoke(target.Position);
                _attackCooldown = Cadence.Idle(Cadence.Rearm(_attackCooldown, SiegeTempo(target)));
            }

            Besiege(target, struck);
            return true;
        }

        // Round 88r, for views only: a creature that stands at a gate or the base tells when its next blow will land,
        // as it arrives and after every blow, so the blow can be drawn coming. Nothing in the siege itself changes.
        private void Besiege(IStructure target, bool struck)
        {
            _siegedThisStep = true;
            bool arrived = !ReferenceEquals(target, _siegeTarget);
            _siegeTarget = target;
            if ((arrived || struck) && _attackCooldown > 0f)
            {
                SiegeBraced?.Invoke(target.Position, _attackCooldown);
            }
        }

        // The base has a tempo of its own in data (round 88n for flyers, 88o for walkers); a flyer that ends its route
        // has nothing else left to hit, so whatever stands there takes that tempo.
        private float SiegeTempo(IStructure target) => target.IsBase || _definition.Flies ? _definition.BaseSiegeInterval : _definition.AttackInterval;

        // Rounds 88n and 88o: a creature with blows left for the guns stops at the nearest gun in its reach and strikes
        // it, one blow per interval, each braced for first. While it stands it hits nothing else and gets no nearer the
        // base: a gun it attacks costs it time under the guns. A flyer has its blows for its whole flight and flies on
        // when they are spent or the gun is down. A walker has them per stop: after the last one it recovers on the
        // spot, then walks on for a rest before it may brace again, at the same gun or the next. Until these rounds a
        // creature fired at the nearest structure in passing, every interval for its whole way, at full speed.
        private bool IsStrikingGun(float deltaTime)
        {
            if (_strikeRecovery > 0f)
            {
                _strikeRecovery -= deltaTime;
                if (_strikeRecovery > 0f)
                {
                    return true;
                }

                WalkOn();
                return false;
            }

            if (_gunStrikesLeft <= 0 || _definition.GunDamage <= 0f)
            {
                _gunTarget = null;
                return false;
            }

            if (GunLost())
            {
                _gunTarget = null;
                if (_strikeRest > 0f)
                {
                    _strikeRest -= deltaTime;
                    return false;
                }

                _structures.FindNearest(transform.position, _definition.StructureReach, 1, _gunsInReach, openOnly: true);
                _gunTarget = _gunsInReach.Count > 0 ? _gunsInReach[0] : null;
                _gunsInReach.Clear();
                if (_gunTarget == null)
                {
                    return false;
                }

                // It stops, braces and aims before the first blow lands.
                _attackCooldown = _definition.StrikeWindUp;
                Braced?.Invoke(_gunTarget.Position, _attackCooldown);
            }

            Heading = Flat(_gunTarget.Position - transform.position);
            _attackCooldown -= deltaTime;
            if (_attackCooldown <= 0f)
            {
                _gunTarget.TakeDamage(_definition.GunDamage * _structureDamageMultiplier);
                Attacked?.Invoke(_gunTarget.Position);
                GunStruck?.Invoke(_gunTarget);
                _attackCooldown = Cadence.Idle(Cadence.Rearm(_attackCooldown, _definition.GunStrikeInterval));
                _gunStrikesLeft--;
                if (_gunStrikesLeft > 0 && !GunLost())
                {
                    Braced?.Invoke(_gunTarget.Position, _attackCooldown);
                    return true;
                }

                _attackCooldown = 0f;
                _gunTarget = null;
                if (_definition.Flies)
                {
                    // Spent, or the gun is down: it flies on at once (the last blow's recovery is the flight itself);
                    // with blows left it looks for the next gun on its next step.
                    return false;
                }

                _strikeRecovery = _definition.StrikeRecovery;
                if (_strikeRecovery <= 0f)
                {
                    WalkOn();
                    return false;
                }
            }

            return true;
        }

        // A walker's stop is over: it has its blows again for the next one and walks for its rest first.
        private void WalkOn()
        {
            _strikeRecovery = 0f;
            _gunStrikesLeft = _definition.GunStrikes;
            _strikeRest = _definition.StrikeRest;
        }

        private Vector3 Flat(Vector3 direction)
        {
            direction.y = 0f;
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : Heading;
        }

        private void OnDied() => Killed?.Invoke(this);
    }
}
