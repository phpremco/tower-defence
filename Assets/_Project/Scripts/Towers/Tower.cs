using System;
using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.Towers
{
    /// <summary>
    /// Finds a target in range and fires projectiles, can be damaged, repaired, upgraded and sold.
    /// Has no knowledge of how it looks.
    /// </summary>
    public sealed class Tower : MonoBehaviour, IStructure, IStruck, ICrewRaisable, IRepairFocus, IGuardable, IMendable, ISupportSource, IBridgeable, IChargeable
    {
        private const float MuzzleHeight = 1f;
        private const float MuzzleForward = 0.55f;
        private const float SupportRefreshSeconds = 0.25f;

        // A throw never wrecks a tower: it keeps at least this much health.
        private const float HealthKeptAfterToss = 1f;

        private TowerDefinition _definition;

        // Read once from the definition: a tower that lays a film aims at the creature that wears none yet.
        private bool _laysCondition;
        private TargetRegistry _registry;
        private StructureRegistry _structures;
        private ProjectilePool _projectiles;
        private PlayerModifiers _modifiers;
        private float _cooldown;
        private ITargetable _beamTarget;

        // The creature the last shot went to: a turret pays its retarget time when the next one goes elsewhere (Retarget).
        private ITargetable _aimed;
        private bool _beamLive;
        // The creatures this frame's pulses are about to kill (a pulse lands a frame after it leaves): passed over when the
        // beam looks for its next creature in the same frame.
        private readonly ITargetable[] _beamDoomed = new ITargetable[Cadence.MaxPerFrame];
        private int _beamDoomedCount;
        private float _supportRange;
        private float _supportRate;
        private float _supportTimer;

        public TowerDefinition Definition => _definition;

        public Vector3 Position => transform.position;

        public Health Health { get; private set; }

        /// <summary>Zero-based upgrade level. Stars shown are LevelIndex + 1.</summary>
        public int LevelIndex { get; private set; }

        public bool CanUpgrade => !IsWrecked && LevelIndex < _definition.MaxLevelIndex;

        public int NextUpgradeCost => _definition.GetLevel(LevelIndex + 1).Cost;

        public bool IsWrecked => Health.IsDead;

        public bool IsAlive => !IsWrecked;

        /// <summary>The weakest the tower becomes while damaged, as a multiplier on damage and fire rate.</summary>
        public float Power => IsWrecked ? 0f : _definition.DamagedPowerFloor + (1f - _definition.DamagedPowerFloor) * Health.Fraction;

        /// <summary>Range after upgrades, in world units.</summary>
        public float Range => _definition.GetLevel(LevelIndex).Range * _modifiers.TowerRangeMultiplier * GroundRange * (_definition.IsSupport ? 1f : 1f + _supportRange);

        /// <summary>
        /// What the ground under the tower does to its reach (1 on the plain, more on raised ground: the level's
        /// TerrainRules). Set by whoever stands the tower on its cell.
        /// </summary>
        public float GroundRange { get; set; } = 1f;

        /// <summary>Value carried over from the towers this one was combined from, so selling it is fair.</summary>
        public int InheritedValue { get; set; }

        public float HealthFraction => Health.Fraction;

        public float SupportRadius => _definition.IsSupport && IsAlive ? _definition.GetLevel(LevelIndex).Range * _modifiers.TowerRangeMultiplier * GroundRange : 0f;

        public float RangeBonus => _definition.SupportRangeBonus * SupportScale;

        public float RateBonus => _definition.SupportRateBonus * SupportScale;

        // A mast's boost at its level (a named upgrade step in the data; zero in the data is one).
        private float SupportScale
        {
            get
            {
                float scale = _definition.GetLevel(LevelIndex).SupportScale;
                return scale > 0f ? scale : 1f;
            }
        }

        public int TotalSpent
        {
            get
            {
                int total = InheritedValue;
                for (int i = 0; i <= LevelIndex; i++)
                {
                    total += _definition.GetLevel(i).Cost;
                }

                return total;
            }
        }

        public int SellValue => Mathf.FloorToInt(TotalSpent * (IsWrecked ? _definition.ScrapFraction : _definition.SellRefundFraction));

        /// <summary>
        /// How wide the structure is across the road, in world units. A gate spans the whole corridor; the level
        /// sets this before the tower is initialised, so the view can build the right width.
        /// </summary>
        public float Span { get; set; } = 1f;

        /// <summary>Blockades are part of the level: they cannot be sold, only repaired or rebuilt.</summary>
        public bool CanBeSold => !_definition.BlocksGroundEnemies && !_definition.IsBaseDefence;

        public bool BlocksGround => _definition.BlocksGroundEnemies && IsAlive && !IsBridged;

        /// <summary>A gate a boss stands on lets the walkers behind it follow over its top (Docs/BOSSES.md).</summary>
        public bool IsBridged => _definition.BlocksGroundEnemies && IsAlive && Burden > 0f && _burdenBridges;

        public float BridgeHeight => BridgedHeight;
        public bool IsBase => false;

        /// <summary>A wrecked blockade can be rebuilt; a wrecked tower is scrapped and built again instead; a wrecked base defence waits for the repair crew (<see cref="AwaitsCrew"/>).</summary>
        public bool NeedsRepair => _definition.BlocksGroundEnemies ? IsWrecked || Health.Current < Health.Max : !IsWrecked && Health.Current < Health.Max;

        public int RepairCost
        {
            get
            {
                if (!NeedsRepair)
                {
                    return 0;
                }

                return IsWrecked ? _definition.BuildCost : Mathf.CeilToInt((Health.Max - Health.Current) * _definition.RepairCostPerHealth);
            }
        }

        public event Action<Tower> LevelChanged;

        /// <summary>Raised when health changes or the tower becomes a wreck.</summary>
        public event Action<Tower> StateChanged;

        /// <summary>Raised with the world position of the target whenever the tower fires.</summary>
        public event Action<Vector3> Fired;

        /// <summary>
        /// Where a shot at a target position leaves, set by the view to the mouth of the barrel that fires it (the view may
        /// turn the head first); without it the tower guesses.
        /// </summary>
        public Func<Vector3, Vector3> MuzzleProvider { get; set; }

        /// <summary>Raised with the target's position and the seconds until the first shot when a beam locks onto a new target.</summary>
        public event Action<Vector3, float> Charging;

        /// <summary>Seconds until the tower may fire again; zero when it is ready.</summary>
        public float SecondsUntilReady => Mathf.Max(0f, _cooldown);

        /// <summary>Raised once when the tower goes from standing to wrecked.</summary>
        public event Action<Tower> Wrecked;

        private bool _wasWrecked;
        private bool _burdenBridges = true;
        private float _raised;
        private float _upsetRemaining;
        private float _frozenRemaining;
        private float _jamRemaining;
        private float _overchargeRate = 1f;
        private float _overchargeRemaining;
        private float _overgrowthRate = 1f;
        private bool _drained;

        // The top of a gate's beam, where a walker following a boss over it climbs (ClimbLayer.GateHeight in the bosses).
        private const float BridgedHeight = 1.15f;

        /// <summary>What its damage is made of (<see cref="IChargeable"/>).</summary>
        public DamageType DamageType => _definition.DamageType;

        /// <summary>True while a burst of charge keeps it silent (a lightning strike beside it): it stands, whole, and fires nothing.</summary>
        public bool IsJammed => _jamRemaining > 0f && !IsWrecked;

        /// <summary>True while a burst of charge it feeds on makes it fire faster.</summary>
        public bool IsOvercharged => _overchargeRemaining > 0f && !IsWrecked;

        /// <summary>Raised with the tower and the seconds it falls silent for.</summary>
        public event Action<Tower, float> Jammed;

        /// <summary>Raised with the tower and the seconds it stays overcharged.</summary>
        public event Action<Tower, float> Overcharged;

        public void Jam(float seconds)
        {
            if (IsWrecked || seconds <= 0f)
            {
                return;
            }

            _jamRemaining = Mathf.Max(_jamRemaining, seconds);
            _beamTarget = null;
            _beamLive = false;
            Jammed?.Invoke(this, seconds);
        }

        public void Overcharge(float rate, float seconds)
        {
            if (IsWrecked || seconds <= 0f || rate <= 1f)
            {
                return;
            }

            _overchargeRate = IsOvercharged ? Mathf.Max(_overchargeRate, rate) : rate;
            _overchargeRemaining = Mathf.Max(_overchargeRemaining, seconds);
            Overcharged?.Invoke(this, seconds);
        }

        /// <summary>True while the tower lies tilted after a boss threw it: it fires nothing until it has righted itself.</summary>
        public bool IsUpset => _upsetRemaining > 0f;

        /// <summary>Seconds until a thrown tower stands upright again.</summary>
        public float UpsetRemaining => Mathf.Max(0f, _upsetRemaining);

        /// <summary>How hard a boss standing on this structure weighs it down, from 0 (nothing) to 1 (full weight).</summary>
        public float Burden { get; private set; }

        /// <summary>Raised with the tower, the direction it was flung and the seconds it stays upset.</summary>
        public event Action<Tower, Vector3, float> Tossed;

        /// <summary>Raised when the weight on the structure changes, so the view can sag it.</summary>
        public event Action<Tower> BurdenChanged;

        /// <summary>
        /// A boss breaks out beside the tower and flings it: it loses a share of its full health (never its last hit point)
        /// and lies tilted, silent, for a while before it rights itself.
        /// </summary>
        public void Toss(Vector3 away, float healthShare, float upsetSeconds)
        {
            if (IsWrecked)
            {
                return;
            }

            float loss = Mathf.Min(Health.Max * healthShare, Health.Current - HealthKeptAfterToss);
            if (loss > 0f)
            {
                Health.TakeDamage(loss);
            }

            _upsetRemaining = Mathf.Max(_upsetRemaining, upsetSeconds);
            _beamTarget = null;
            _beamLive = false;
            Tossed?.Invoke(this, away, upsetSeconds);
        }

        /// <summary>True while a boss's breath holds the structure in an ice block: it stands and blocks, but fires nothing and takes no hits.</summary>
        public bool IsFrozen => _frozenRemaining > 0f && !IsWrecked;

        /// <summary>Seconds the ice block still holds.</summary>
        public float FrozenRemaining => IsFrozen ? _frozenRemaining : 0f;

        /// <summary>Raised when the structure freezes into an ice block (true) or thaws out of it (false).</summary>
        public event Action<Tower, bool> FrozenChanged;

        /// <summary>Raised when a boss smashes or shatters the structure into a wreck, with where the blow came from.</summary>
        public event Action<Tower, Vector3> Smashed;

        /// <summary>A boss's breath turns the structure into an ice block for a while (it keeps standing).</summary>
        public void Freeze(float seconds)
        {
            if (IsWrecked || seconds <= 0f)
            {
                return;
            }

            bool fresh = !IsFrozen;
            _frozenRemaining = Mathf.Max(_frozenRemaining, seconds);
            _beamTarget = null;
            _beamLive = false;
            if (fresh)
            {
                FrozenChanged?.Invoke(this, true);
            }
        }

        /// <summary>Breaks the ice early (the hero's repair): the structure is itself again, nothing lost.</summary>
        public void Thaw()
        {
            if (!IsFrozen)
            {
                return;
            }

            _frozenRemaining = 0f;
            FrozenChanged?.Invoke(this, false);
        }

        /// <summary>A boss's blow turns the structure into a wreck at once, whatever its health and guard (a rebuild brings it back).</summary>
        public void Smash(Vector3 from)
        {
            if (IsWrecked)
            {
                return;
            }

            bool wasFrozen = IsFrozen;
            _frozenRemaining = 0f;
            _upsetRemaining = 0f;
            if (wasFrozen)
            {
                FrozenChanged?.Invoke(this, false);
            }

            Smashed?.Invoke(this, from);
            Health.TakeDamage(Health.Current);
        }

        /// <summary>True while a boss's vines grow over the tower: it fires slower until splash or the hero burns them off.</summary>
        public bool IsOvergrown => _overgrowthRate < 1f;

        /// <summary>Raised when vines overgrow the tower (true) or are burned off it (false).</summary>
        public event Action<Tower, bool> OvergrowthChanged;

        /// <summary>A boss's spores overgrow the tower: it fires at a share of its rate until they are cleared.</summary>
        public void Overgrow(float fireRate)
        {
            bool fresh = !IsOvergrown;
            _overgrowthRate = Mathf.Clamp(fireRate, 0.05f, 1f);
            if (fresh && IsOvergrown)
            {
                OvergrowthChanged?.Invoke(this, true);
            }
        }

        /// <summary>Burns the vines off (a blast on the pad, the hero's repair): the tower fires at its full rate again.</summary>
        public void ClearOvergrowth()
        {
            if (!IsOvergrown)
            {
                return;
            }

            _overgrowthRate = 1f;
            OvergrowthChanged?.Invoke(this, false);
        }

        /// <summary>True while a boss drains the structure's gun: it holds no fire but still blocks.</summary>
        public bool IsDrained => _drained;

        /// <summary>Raised when a boss drains the gun (true) or the drain ends (false).</summary>
        public event Action<Tower, bool> DrainedChanged;

        /// <summary>A boss drains the gun (it still blocks the road) or gives it back.</summary>
        public void SetDrained(bool drained)
        {
            if (drained == _drained)
            {
                return;
            }

            _drained = drained;
            _beamTarget = null;
            _beamLive = false;
            DrainedChanged?.Invoke(this, drained);
        }

        /// <summary>
        /// Sets the weight of a boss standing on the structure (0 when it has left). <paramref name="bridges"/> says whether
        /// that boss lets the walkers follow it over a gate (<see cref="IsBridged"/>); the sag shows either way.
        /// </summary>
        public void SetBurden(float burden, bool bridges = true)
        {
            _burdenBridges = bridges;
            burden = Mathf.Clamp01(burden);
            if (!Mathf.Approximately(burden, Burden))
            {
                Burden = burden;
                BurdenChanged?.Invoke(this);
            }
        }

        public void Initialize(TowerDefinition definition, TargetRegistry registry, ProjectilePool projectiles, PlayerModifiers modifiers)
        {
            _definition = definition;
            _laysCondition = definition.LaysCondition;
            _registry = registry;
            _projectiles = projectiles;
            _modifiers = modifiers;
            LevelIndex = 0;
            Health = new Health((definition.MaxHealth + definition.GetLevel(0).HealthBonus) * HealthMultiplier);
            Health.Changed += OnHealthChanged;
            LevelChanged?.Invoke(this);
        }

        /// <summary>Makes enemies able to attack this tower. Preview ghosts are never registered.</summary>
        public void Register(StructureRegistry structures)
        {
            _structures = structures;
            _structures.Add(this);
        }

        public void Retire()
        {
            _structures?.Remove(this);
            Health.Changed -= OnHealthChanged;
        }

        /// <summary>The hero standing here, if any. It takes a share of every hit.</summary>
        public IDamageGuard Guard { get; set; }

        public void TakeDamage(float amount)
        {
            // An ice block shrugs off blows; only the boss that froze it breaks it.
            if (IsFrozen)
            {
                return;
            }

            // A gun takes the difficulty's share of a blow; whatever bars the road takes it in full (round 88f).
            if (!_definition.BlocksGroundEnemies && _structures != null)
            {
                amount *= _structures.GunDamageShare;
            }

            if (amount > 0f)
            {
                _struckAt = Time.time;
            }

            Health.TakeDamage(Guard != null ? Guard.Absorb(amount) : amount);
        }

        // Round FB1: the repair crew waits for a pause after the last blow (IStruck). A blow the hero took for it counts too.
        private float _struckAt = float.NegativeInfinity;

        public float SecondsSinceStruck => Time.time - _struckAt;

        // A wreck is rebuilt, not patched up, so the hero's repair has nothing to do on one.
        public bool CanRestore => !IsWrecked && (Health.Current < Health.Max || IsFrozen || IsOvergrown);

        // The hero's repair also thaws a frozen gate (Docs/BOSSES.md, Frost Warden), so it is not lost.
        public void Restore(float fraction)
        {
            if (!IsWrecked)
            {
                Thaw();
                ClearOvergrowth();
                Health.Heal(Health.Max * fraction);
            }
        }

        // The hero's Field Repair on the guns around him (IMendable): health only. It leaves ice and vines where they
        // are, which stay the guarded gate's repair (Restore above), a blast or their own clock to end.
        public bool CanMend => !IsWrecked && Health.Current < Health.Max;

        public void Mend(float fraction)
        {
            if (!IsWrecked)
            {
                Health.Heal(Health.Max * fraction);
            }
        }

        public void RepairFully() => Health.Heal(Health.Max);

        /// <summary>A wrecked base defence waits for a repair crew: it cannot be sold or bought again, so the crew raises it (round 88d).</summary>
        public bool AwaitsCrew => IsWrecked && _definition.IsBaseDefence;

        /// <summary>
        /// True while the player wants the repair crew here first (round 88g, the toggle on the tower menu). It stays through
        /// an upgrade, a repair and, on a gate or a base turret, through a wreck and its rebuild; a gun that is wrecked loses
        /// it, because its wreck is scrapped and whatever is built on the cell is another gun.
        /// </summary>
        public bool RepairFocus { get; private set; }

        /// <summary>False for the wreck of a gun: the crew has no work on it, so there is nothing to put first.</summary>
        public bool CanFocusRepair => !IsWrecked || !CanBeSold;

        /// <summary>Raised when the player marks the structure for the repair crew or takes the mark off.</summary>
        public event Action<Tower> RepairFocusChanged;

        /// <summary>Marks the structure for the repair crew, or takes the mark off.</summary>
        public void SetRepairFocus(bool focus)
        {
            focus &= CanFocusRepair;
            if (focus == RepairFocus)
            {
                return;
            }

            RepairFocus = focus;
            RepairFocusChanged?.Invoke(this);
        }

        /// <summary>
        /// The repair crew's work. A standing structure is patched up as the work comes in; a wreck that
        /// <see cref="AwaitsCrew"/> stands again, whole, once the crew has put in work worth all of its health, so it
        /// does not come back with a sliver of health under the same fire that wrecked it. Any other wreck is left alone.
        /// </summary>
        public void Repair(float amount)
        {
            if (!IsWrecked)
            {
                Health.Heal(amount);
                return;
            }

            if (!AwaitsCrew)
            {
                return;
            }

            _raised += amount;
            if (_raised >= Health.Max)
            {
                Health.Heal(Health.Max);
            }
        }

        public void Upgrade()
        {
            if (!CanUpgrade)
            {
                return;
            }

            LevelIndex++;
            Health.Extend(_definition.GetLevel(LevelIndex).HealthBonus * HealthMultiplier);
            // A refit is a rebuild: the crew patches every dent while the new parts go in.
            Health.Heal(Health.Max);
            LevelChanged?.Invoke(this);
        }

        /// <summary>Starts a freshly built tower at an inherited level, with every level's health bonus applied.</summary>
        public void SetLevel(int levelIndex)
        {
            while (LevelIndex < levelIndex && CanUpgrade)
            {
                Upgrade();
            }
        }

        private float HealthMultiplier => _definition.BlocksGroundEnemies ? _modifiers.BlockadeHealthMultiplier : _modifiers.TowerHealthMultiplier;

        private void Update()
        {
            RefreshSupport();
            if (IsWrecked)
            {
                _beamTarget = null;
                _beamLive = false;
                return;
            }

            if (_upsetRemaining > 0f)
            {
                _upsetRemaining -= Time.deltaTime;
                _beamTarget = null;
                _beamLive = false;
                return;
            }

            if (_overchargeRemaining > 0f)
            {
                _overchargeRemaining -= Time.deltaTime;
            }

            if (_jamRemaining > 0f)
            {
                _jamRemaining -= Time.deltaTime;
                _beamTarget = null;
                _beamLive = false;
                return;
            }

            if (_frozenRemaining > 0f)
            {
                _frozenRemaining -= Time.deltaTime;
                _beamTarget = null;
                _beamLive = false;
                if (_frozenRemaining <= 0f)
                {
                    FrozenChanged?.Invoke(this, false);
                }

                return;
            }

            if (_drained)
            {
                _beamTarget = null;
                _beamLive = false;
                return;
            }

            ReleaseBeam();
            _cooldown -= Time.deltaTime;
            if (_cooldown > 0f)
            {
                return;
            }

            TowerLevel level = _definition.GetLevel(LevelIndex);
            if (level.Damage <= 0f)
            {
                // A blockade without a gun yet only holds the line.
                return;
            }

            // A long frame (high game speed, low frame rate) may owe more than one shot; see Cadence.
            _beamDoomedCount = 0;
            float underWay = 0f;
            for (int shots = 0; Cadence.Due(_cooldown, shots); shots++)
            {
                ITargetable target = _beamTarget ?? FindTarget();
                if (target == null)
                {
                    _beamTarget = null;
                    _beamLive = false;
                    _aimed = null;
                    break;
                }

                // A beam is continuous: an idle beam charges before it burns, a live one swings straight on to the next
                // creature. Charging on every new target (until 2026-11-05) left the laser at a fifth of its damage in a
                // swarm, where the creature furthest along changes all the time.
                if (_definition.IsBeam && !ReferenceEquals(target, _beamTarget))
                {
                    _beamTarget = target;
                    underWay = 0f;
                    if (!_beamLive)
                    {
                        _cooldown = _definition.BeamLockSeconds;
                        Charging?.Invoke(target.Position, _definition.BeamLockSeconds);
                        return;
                    }
                }

                float interval = level.FireInterval / (_modifiers.TowerFireRateMultiplier * (1f + _supportRate) * Mathf.Max(0.05f, Power) * _overgrowthRate * (_overchargeRemaining > 0f ? _overchargeRate : 1f));
                if (!_definition.IsBeam)
                {
                    // The swing to a new creature is owed like a reload, so a long frame pays it in full and shoots on.
                    float swing = Retarget.Seconds(_aimed != null, ReferenceEquals(target, _aimed), _definition.RetargetSeconds);
                    _aimed = target;
                    if (swing > 0f)
                    {
                        _cooldown = Cadence.Rearm(_cooldown, swing);
                        continue;
                    }

                    Shoot(level, target);
                    _cooldown = Cadence.Rearm(_cooldown, interval);
                    continue;
                }

                // The pulse that kills is paid for as it leaves, by the share of it the creature still needs (BeamBudget), and
                // the beam lets go at once: the next pulse this frame owes goes to the next creature, not into a body that
                // is as good as dead. A pulse is a frame under way, so what this frame already sent is taken off first.
                float damage = level.Damage * _modifiers.TowerDamageMultiplier * Power;
                float needed = target is IHitBudget budget ? BeamBudget.Needed(budget.HitToKill(_definition.Profile), underWay) : float.PositiveInfinity;
                Shoot(level, target);
                _beamLive = true;
                _cooldown = Cadence.Rearm(_cooldown, BeamBudget.Seconds(interval, needed, damage, _definition.BeamSweepSeconds));
                if (BeamBudget.Kills(needed, damage))
                {
                    _beamDoomed[_beamDoomedCount++] = target;
                    _beamTarget = null;
                    underWay = 0f;
                }
                else
                {
                    underWay += damage;
                }
            }

            _cooldown = Cadence.Idle(_cooldown);
        }

        // The creature furthest along in reach; a beam passes over the ones its pulses of this frame are about to kill.
        // A tower that lays a film (the Acid Sprayer) first looks for the creature nearest its goal that wears none yet.
        private ITargetable FindTarget() => _laysCondition
            ? _registry.FindBestUnconditioned(transform.position, Range, _definition.Targets)
            : _registry.FindBest(transform.position, Range, _definition.Targets, _beamDoomed, _beamDoomedCount);

        // A beam holds its creature until it dies or walks out of reach, then it is free for the next one. A kill by its own
        // pulse is settled when the pulse is fired (Update, BeamBudget): it wastes nothing on a body that is already dead,
        // which is what makes it the swarm gun, and gains nothing either. Until round 85 every kill cost the sweep time
        // alone, so creatures that died in one pulse died four times as fast as the beam's data says (twenty a second),
        // and the beam was worth the more the lower a difficulty's health: far too much on Easy and Medium.
        private void ReleaseBeam()
        {
            if (_beamTarget != null && (!_beamTarget.IsAlive || FlatDistanceSqr(transform.position, _beamTarget.Position) > Range * Range))
            {
                _beamTarget = null;
            }
        }

        private static float FlatDistanceSqr(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return dx * dx + dz * dz;
        }

        private void Shoot(TowerLevel level, ITargetable target)
        {
            // What the shot is worth on each creature it hits (armour, the sky) is the combat rules' and is taken where it lands.
            float damage = level.Damage * _modifiers.TowerDamageMultiplier * Power;
            // The shot leaves from the mouth of the barrel: a little above the base and towards the target.
            Vector3 towards = target.Position - transform.position;
            towards.y = 0f;
            Vector3 muzzle = MuzzleProvider != null
                ? MuzzleProvider(target.Position)
                : transform.position + Vector3.up * MuzzleHeight + (towards.sqrMagnitude > 0.0001f ? towards.normalized * MuzzleForward : Vector3.zero);
            // A chilling tower grows its slow with its stars instead of its damage.
            float slowFactor = level.SlowFactor > 0f ? level.SlowFactor : _definition.SlowFactor;
            float slowSeconds = level.SlowSeconds > 0f ? level.SlowSeconds : _definition.SlowSeconds;
            _projectiles.Fire(muzzle, target, damage, _definition.ProjectileSpeed, _definition.SplashRadius, _definition.Targets, slowFactor, slowSeconds, _definition.ProjectileStyle, _definition.Color, _definition.FuseRadius, this, _definition.RetargetRadius, _definition.Homing, _definition.SplashTargetsAt(LevelIndex), _definition.Profile, _definition.ConditionAt(LevelIndex).Stronger(_modifiers.TowerDamageMultiplier, _definition.FilmUpgradeShare), _definition.EffectAt(LevelIndex));
            Fired?.Invoke(target.Position);
        }

        // Support towers nearby boost range and fire rate. Checked a few times per second, not every frame.
        private void RefreshSupport()
        {
            _supportTimer -= Time.deltaTime;
            if (_supportTimer > 0f || _structures == null)
            {
                return;
            }

            _supportTimer = SupportRefreshSeconds;
            _structures.SupportAt(transform.position, out _supportRange, out _supportRate);
        }

        private void OnHealthChanged(float _)
        {
            if (IsWrecked && !_wasWrecked)
            {
                _wasWrecked = true;
                _raised = 0f;
                Wrecked?.Invoke(this);
                // The wreck of a gun is no work for the crew, so its mark goes (the setter refuses a mark it cannot hold).
                SetRepairFocus(RepairFocus);
            }
            else if (!IsWrecked)
            {
                _wasWrecked = false;
            }

            StateChanged?.Invoke(this);
        }
    }
}
