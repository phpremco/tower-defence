using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.Hero
{
    /// <summary>
    /// The hero. Stands at one post in front of a blockade (or at the base), hits the enemies that come within reach
    /// and takes a share of the hits on a guarded blockade. When its health runs out it is down for a while and then
    /// stands up again. Its ability buttons come from data (<see cref="HeroAbilityDefinition"/>), its gun reloads after a
    /// magazine, and unlocked perks shorten that. It walks between the lanes of one gate and flies to another gate with
    /// its jetpack (<see cref="HeroFlight"/>), out of every creature's reach until it touches down; a ready Dash (C2-F5c)
    /// makes such a flight fast and without its take-off. Has no knowledge of how it looks.
    /// </summary>
    public sealed class Commander : MonoBehaviour, IDamageGuard
    {
        private const float ArrivalDistance = 0.05f;

        private readonly List<ITargetable> _buffer = new List<ITargetable>(32);

        private HeroDefinition _definition;
        private TargetRegistry _targets;
        private IReadOnlyList<HeroPost> _posts;
        private int _postIndex;
        private float _damageMultiplier = 1f;
        private float _strikeCooldown;
        private float _reviveRemaining;
        private HeroPerkModifiers _perks = HeroPerkModifiers.None;

        // The most creatures one cut can go through, whatever a perk asks.
        private const int MaxSlashTargets = 8;
        private readonly ITargetable[] _slashed = new ITargetable[MaxSlashTargets];

        // Where the charge of one cut struck, in order (Arc Blade); reused, so a cut allocates nothing.
        private readonly List<Vector3> _arcPoints = new List<Vector3>(MaxSlashTargets);

        // The most creatures one pistol shot can pass through, whatever a perk asks, and the creatures in its reach.
        private const int MaxShotTargets = 8;
        private readonly ITargetable[] _pierced = new ITargetable[MaxShotTargets];
        private readonly List<ITargetable> _inReach = new List<ITargetable>(32);
        private HeroGear _gear;
        private HeroAbilityState[] _abilities = new HeroAbilityState[0];

        // C2-F5b: per slot, the ability a held press of its button charges once its perk is owned (null: the slot only taps),
        // the slot charging now (-1: none) and the seconds it has charged.
        private HeroAbilityState[] _held = new HeroAbilityState[0];
        private int _chargeSlot = -1;
        private float _chargeSeconds;

        // The level's structures, for an ability that mends the guns around him (Field Repair); null in a fixture without them.
        private StructureRegistry _structures;
        private readonly List<IStructure> _mended = new List<IStructure>();
        private int _shotsFired;
        private float _reloadRemaining;
        private HeroFlight _flight;

        // C2-F5c: the Dash's readiness (null without it or its perk), and whether the flight under way is a dash.
        private HeroAbilityState _dash;
        private bool _dashing;
        private float _sinceHurt = float.PositiveInfinity;
        private HeroWeaponDefinition _drawn;
        private float _drawRemaining;
        private float _drawnRemaining;

        public HeroDefinition Definition => _definition;

        public Health Health { get; private set; }

        public bool IsDown { get; private set; }

        /// <summary>True while the hero moves between posts, walking or flying.</summary>
        public bool IsWalking { get; private set; }

        /// <summary>True while the move is a jetpack flight to another gate: he neither fights nor can be reached.</summary>
        public bool IsFlying => _flight != null;

        /// <summary>True once the pack has lifted him off the ground on a flight.</summary>
        public bool IsAirborne => _flight != null && _flight.IsAirborne;

        /// <summary>C2-F5c: true while the flight under way is a dash (fast, without a take-off).</summary>
        public bool IsDashing => _flight != null && _dashing;

        /// <summary>C2-F5c: the Dash and its cooldown, or null when the hero has none or its perk is not owned.</summary>
        public HeroAbilityState Dash => _dash;

        /// <summary>Seconds until the flight touches down at its post (the take-off included), or zero when not flying.</summary>
        public float FlightSecondsToTouchdown => _flight != null ? _flight.SecondsToTouchdown : 0f;

        /// <summary>Direction on the ground plane the hero currently looks in.</summary>
        public Vector3 Facing { get; private set; } = Vector3.forward;

        /// <summary>What the last strike went for, or null; the view keeps the weapon on it between strikes.</summary>
        public ITargetable Target { get; private set; }

        /// <summary>Index of the post the hero stands at, or is walking to.</summary>
        public int PostIndex => _postIndex;

        public int PostCount => _posts.Count;

        public float ReviveRemaining => _reviveRemaining;

        /// <summary>The ability slots, by button; a slot is null while the perk it needs is not unlocked.</summary>
        public IReadOnlyList<HeroAbilityState> Abilities => _abilities;

        /// <summary>The permanent gear he carries into this level: the companion drone, the armour, the blade's tier.</summary>
        public HeroGear Gear => _gear;

        /// <summary>True while his health is climbing back out of a fight (the companion drone shows it).</summary>
        public bool IsMending { get; private set; }

        /// <summary>The perks in force for this level.</summary>
        public HeroPerkModifiers Perks => _perks;

        /// <summary>Seconds left on the ranged weapon's reload; zero while it has shots.</summary>
        public float ReloadRemaining => _reloadRemaining;

        /// <summary>How far the blade reaches, with a perk that widens its sweep.</summary>
        public float MeleeReach => _definition.Weapon != null ? _definition.Weapon.Reach * _perks.MeleeReachMultiplier : 0f;

        /// <summary>Seconds between two shots of the ranged weapon with the perks applied.</summary>
        public float RangedInterval => _definition.RangedWeapon != null ? _definition.RangedWeapon.AttackInterval * _perks.RangedIntervalMultiplier : 0f;

        /// <summary>Seconds a full reload of the ranged weapon takes with the perks applied.</summary>
        public float ReloadSeconds => _definition.RangedWeapon != null ? _definition.RangedWeapon.ReloadSeconds * _perks.ReloadMultiplier : 0f;

        /// <summary>Where the structure the hero guards right now stands.</summary>
        public Vector3 GuardedPosition => _posts[_postIndex].Guarded.Position;

        /// <summary>Where the hero stands for a post, so the HUD can find the spot to click.</summary>
        public Vector3 StandAt(int postIndex) => _posts[postIndex].Stand;

        /// <summary>True when the hero stands at, or is walking to, the post that guards the structure at this position.</summary>
        public bool IsAt(Vector3 guardedPosition)
        {
            Vector3 delta = _posts[_postIndex].Guarded.Position - guardedPosition;
            delta.y = 0f;
            return delta.sqrMagnitude < 0.01f;
        }

        /// <summary>Raised when anything the HUD shows changes: post, down state, health or cooldowns.</summary>
        public event Action Changed;

        /// <summary>Raised with the enemy's position and the weapon used whenever the hero attacks.</summary>
        public event Action<Vector3, HeroWeaponDefinition> Struck;

        /// <summary>Raised after a cut of a widened blade (Wide Slash) with the number of creatures it went through. Views only.</summary>
        public event Action<int> Slashed;

        /// <summary>Raised after a cut whose charge ran on (Arc Blade) with the places it struck in order, the body it left first. Views only.</summary>
        public event Action<IReadOnlyList<Vector3>> Arced;

        /// <summary>
        /// Raised with the weapon when the hero takes it in hand to fight (the first strike of an engagement, or a change of
        /// weapon); its first blow or shot follows the weapon's draw time later.
        /// </summary>
        public event Action<HeroWeaponDefinition> Drawing;

        /// <summary>Raised when the hero's health runs out and it goes down.</summary>
        public event Action Downed;

        /// <summary>Raised when a downed hero stands up again.</summary>
        public event Action Revived;

        /// <summary>Raised with the slot, the ability and the hero's position whenever an ability is used.</summary>
        public event Action<int, HeroAbilityDefinition, Vector3> AbilityUsed;

        /// <summary>C2-F5c: a flight left as a dash, with the Dash, where he took off and the stand of the post he dashes to.</summary>
        public event Action<HeroAbilityDefinition, Vector3, Vector3> Dashed;

        /// <summary>C2-F5b: the blade starts to charge with this ability (Charged Slash).</summary>
        public event Action<HeroAbilityDefinition> ChargeStarted;

        /// <summary>C2-F5b: the charged blow fell, with its ability, the share of the full charge and how many creatures it struck.</summary>
        public event Action<HeroAbilityDefinition, float, int> ChargeReleased;

        /// <summary>C2-F5b: a charge ended without a blow (he went down, walked or took off).</summary>
        public event Action ChargeCancelled;

        /// <summary>
        /// Raised once per gun a Field Repair mended, with where the hero stands and where the gun is: one weld beam each
        /// for the view. The gate he guards is not among them (its own view shows the repair, as for the gate repair).
        /// </summary>
        public event Action<Vector3, Vector3> StructureMended;

        /// <summary>Gives the hero the level's structures, so an ability can reach the guns around him. Without them Field Repair mends only what he guards.</summary>
        public void SetStructures(StructureRegistry structures) => _structures = structures;

        /// <summary>Raised with the reload time when the ranged weapon runs dry and starts to reload.</summary>
        public event Action<float> Reloading;

        /// <summary>Raised with where it is when something huge appears that the hero recoils from (a boss's first entrance).</summary>
        public event Action<Vector3> Startled;

        /// <summary>Raised when the hero calls out (a bark): the view points and shouts.</summary>
        public event Action Called;

        /// <summary>The hero recoils from something huge at a point; only the views react, the fight goes on.</summary>
        public void Startle(Vector3 at)
        {
            if (!IsDown)
            {
                Startled?.Invoke(at);
            }
        }

        /// <summary>The hero calls out a short line; only the views react.</summary>
        public void CallOut()
        {
            if (!IsDown)
            {
                Called?.Invoke();
            }
        }

        public void Initialize(HeroDefinition definition, TargetRegistry targets, IReadOnlyList<HeroPost> posts, int startPost, PlayerModifiers modifiers)
        {
            Initialize(definition, targets, posts, startPost, modifiers, null);
        }

        /// <param name="unlockedPerks">The perks the player has earned; they set the modifiers and open the abilities that need them.</param>
        public void Initialize(HeroDefinition definition, TargetRegistry targets, IReadOnlyList<HeroPost> posts, int startPost, PlayerModifiers modifiers, IReadOnlyCollection<HeroPerkDefinition> unlockedPerks)
        {
            _definition = definition;
            _targets = targets;
            _posts = posts;
            _damageMultiplier = modifiers.HeroDamageMultiplier;
            _gear = modifiers.HeroGear;
            _perks = HeroPerkModifiers.From(unlockedPerks);
            _abilities = BuildAbilities(definition.Abilities, unlockedPerks);
            _held = BuildHeld(_abilities, unlockedPerks);
            _dash = BuildDash(definition.Dash, unlockedPerks);
            _dashing = false;
            Health = new Health(definition.MaxHealth * modifiers.HeroHealthMultiplier);
            _sinceHurt = float.PositiveInfinity;
            Health.Died += OnDied;
            Health.Changed += OnHealthChanged;
            _postIndex = Mathf.Clamp(startPost, 0, posts.Count - 1);
            transform.position = _posts[_postIndex].Stand;
            Facing = _posts[_postIndex].Facing;
            Arrive();
        }

        private static HeroAbilityState[] BuildAbilities(HeroAbilityDefinition[] definitions, IReadOnlyCollection<HeroPerkDefinition> perks)
        {
            var states = new HeroAbilityState[definitions.Length];
            for (int i = 0; i < definitions.Length; i++)
            {
                // An upgraded ability takes its predecessor's place in the same slot, so the HUD and the input never move.
                HeroAbilityDefinition ability = Upgraded(definitions[i], perks);
                bool open = ability != null && (ability.RequiresPerk == null || Contains(perks, ability.RequiresPerk));
                states[i] = open ? new HeroAbilityState(ability) : null;
            }

            return states;
        }

        // The held ability of every open slot whose ability lists one, once its own perk is owned.
        private static HeroAbilityState[] BuildHeld(HeroAbilityState[] slots, IReadOnlyCollection<HeroPerkDefinition> perks)
        {
            var held = new HeroAbilityState[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                HeroAbilityDefinition ability = slots[i] != null ? slots[i].Definition.Held : null;
                bool open = ability != null && (ability.RequiresPerk == null || Contains(perks, ability.RequiresPerk));
                held[i] = open ? new HeroAbilityState(ability) : null;
            }

            return held;
        }

        // The Dash once its perk is owned; it takes no button slot, so the HUD and the input keep their places.
        private static HeroAbilityState BuildDash(HeroAbilityDefinition dash, IReadOnlyCollection<HeroPerkDefinition> perks)
        {
            bool open = dash != null && dash.Kind == HeroAbilityKind.Dash && (dash.RequiresPerk == null || Contains(perks, dash.RequiresPerk));
            return open ? new HeroAbilityState(dash) : null;
        }

        /// <summary>
        /// The ability a slot really holds: the listed one, or what it is upgraded to once its perk is owned
        /// (HeroAbilityDefinition.UpgradedBy; Gate Repair becomes Field Repair). One step: an upgrade is not upgraded again.
        /// </summary>
        public static HeroAbilityDefinition Upgraded(HeroAbilityDefinition ability, IReadOnlyCollection<HeroPerkDefinition> perks) =>
            ability != null && ability.UpgradedBy != null && ability.UpgradedTo != null && Contains(perks, ability.UpgradedBy) ? ability.UpgradedTo : ability;

        private static bool Contains(IReadOnlyCollection<HeroPerkDefinition> perks, HeroPerkDefinition perk)
        {
            if (perks == null)
            {
                return false;
            }

            foreach (HeroPerkDefinition owned in perks)
            {
                if (owned == perk)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnDestroy()
        {
            if (Health != null)
            {
                Health.Died -= OnDied;
                Health.Changed -= OnHealthChanged;
            }
        }

        /// <summary>
        /// Sends the hero to a post. A near post (a lane of the same gate) is walked to; a farther one is flown to with the
        /// jetpack, over the field. A new order in flight turns the flight in the air. A downed hero stands up at the new
        /// post instead.
        /// </summary>
        public void MoveTo(int postIndex)
        {
            if (postIndex < 0 || postIndex >= _posts.Count || (postIndex == _postIndex && !IsWalking))
            {
                return;
            }

            ReleaseGuard();
            _postIndex = postIndex;
            if (IsDown)
            {
                transform.position = _posts[_postIndex].Stand;
                Facing = _posts[_postIndex].Facing;
            }
            else
            {
                IsWalking = true;
                StartFlightIfFar();
            }

            Changed?.Invoke();
        }

        private void StartFlightIfFar()
        {
            Vector3 stand = _posts[_postIndex].Stand;
            Vector3 flat = stand - transform.position;
            flat.y = 0f;
            bool airborne = IsAirborne;
            if (!airborne && !_definition.FliesBetween(flat.magnitude))
            {
                // Walking from here; a flight that had not left the ground yet is called off.
                _flight = null;
                _dashing = false;
                return;
            }

            // A new order during a dash turns the dash in the air and costs nothing more; any other flight ordered while the
            // Dash is ready is a dash, and starts its cooldown.
            bool turning = IsDashing;
            bool dash = turning || (_dash != null && _dash.Ready);
            float speed = _definition.FlightSpeed * (dash ? _dash.Definition.SpeedMultiplier : 1f);
            float takeoff = dash ? 0f : _definition.TakeoffSeconds;
            Vector3 from = transform.position;
            _flight = new HeroFlight(from, stand, speed, takeoff, _definition.FlightHeight, airborne);
            _dashing = dash;
            if (dash && !turning)
            {
                _dash.Begin();
                Dashed?.Invoke(_dash.Definition, from, stand);
            }
        }

        /// <summary>The ability in a slot, or null for an empty or locked slot.</summary>
        public HeroAbilityState AbilityAt(int slot) => slot >= 0 && slot < _abilities.Length ? _abilities[slot] : null;

        /// <summary>C2-F5b: the ability a held press of a slot's button charges, or null when the slot only taps.</summary>
        public HeroAbilityState HeldAt(int slot) => slot >= 0 && slot < _held.Length ? _held[slot] : null;

        /// <summary>True while the blade charges.</summary>
        public bool IsCharging => _chargeSlot >= 0;

        /// <summary>How far the charge has come, from zero to one; zero when nothing charges.</summary>
        public float ChargeShare => IsCharging ? ChargedSlash.Share(_held[_chargeSlot].Definition, _chargeSeconds) : 0f;

        /// <summary>The ability charging now, or null.</summary>
        public HeroAbilityDefinition ChargingAbility => IsCharging ? _held[_chargeSlot].Definition : null;

        /// <summary>True when a held press of the slot's button could start a charge now: he stands at his post and the blow is ready.</summary>
        public bool CanCharge(int slot)
        {
            HeroAbilityState held = HeldAt(slot);
            return held != null && held.Ready && !IsCharging && !IsDown && !IsFlying && !IsWalking;
        }

        /// <summary>Starts charging the slot's held ability when it can; the charge then grows with the game's time.</summary>
        public bool BeginCharge(int slot)
        {
            if (!CanCharge(slot))
            {
                return false;
            }

            _chargeSlot = slot;
            _chargeSeconds = 0f;
            ChargeStarted?.Invoke(_held[slot].Definition);
            return true;
        }

        /// <summary>Lets the charged blow fall at the charge it has; false when nothing was charging.</summary>
        public bool ReleaseCharge()
        {
            if (!IsCharging)
            {
                return false;
            }

            HeroAbilityState state = _held[_chargeSlot];
            float share = ChargeShare;
            int struck = HeroAbilityEffects.Slash(state.Definition, transform.position, Facing, share, _targets, _buffer);
            _chargeSlot = -1;
            state.Begin();
            ChargeReleased?.Invoke(state.Definition, share, struck);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Ends a charge without a blow; the ability keeps its readiness.</summary>
        public void CancelCharge()
        {
            if (!IsCharging)
            {
                return;
            }

            _chargeSlot = -1;
            ChargeCancelled?.Invoke();
        }

        // A charge grows while he stands at his post; going down, walking or taking off spends it for nothing.
        private void TickCharge(float seconds)
        {
            if (!IsCharging)
            {
                return;
            }

            if (IsDown || IsFlying || IsWalking)
            {
                CancelCharge();
                return;
            }

            _chargeSeconds += seconds;
        }

        /// <summary>True when the ability in the slot could be used right now, apart from what it costs.</summary>
        public bool CanUse(int slot)
        {
            HeroAbilityState state = AbilityAt(slot);
            return state != null && !IsDown && !IsFlying && state.Ready && HeroAbilityEffects.CanApply(state.Definition, _posts[_postIndex].Guarded, !IsWalking, transform.position, _structures);
        }

        /// <summary>Uses the ability in a slot when it can; the caller has paid its price already.</summary>
        public bool TryUse(int slot)
        {
            if (!CanUse(slot))
            {
                return false;
            }

            HeroAbilityState state = _abilities[slot];
            HeroAbilityEffects.Apply(state.Definition, transform.position, _targets, _buffer, _posts[_postIndex].Guarded, _structures, _mended);
            state.Begin();
            AbilityUsed?.Invoke(slot, state.Definition, transform.position);
            for (int i = 0; i < _mended.Count; i++)
            {
                StructureMended?.Invoke(transform.position, _mended[i].Position);
            }

            _mended.Clear();
            Changed?.Invoke();
            return true;
        }

        /// <summary>Hurts the hero directly, as slime or acid on the ground does. A downed hero is past hurting, a flying one above it.</summary>
        public void TakeHazardDamage(float damage)
        {
            if (IsDown || IsFlying || damage <= 0f)
            {
                return;
            }

            Hurt(damage);
        }

        /// <summary>Takes the hero's share of a hit on the guarded structure and returns what goes through.</summary>
        public float Absorb(float damage)
        {
            if (IsDown || IsWalking)
            {
                return damage;
            }

            float taken = damage * _definition.GuardShare;
            Hurt(taken);
            return damage - taken;
        }

        private void Update()
        {
            TickCooldowns(Time.deltaTime);
            TickCharge(Time.deltaTime);

            if (IsDown)
            {
                IsMending = false;
                _reviveRemaining -= Time.deltaTime;
                if (_reviveRemaining <= 0f)
                {
                    Health.Heal(Health.Max);
                    IsDown = false;
                    Arrive();
                    Revived?.Invoke();
                    Changed?.Invoke();
                }

                return;
            }

            Recover(Time.deltaTime);
            if (IsFlying)
            {
                Fly();
            }
            else if (IsWalking)
            {
                Walk();
            }
            else
            {
                Strike();
            }
        }

        // The armour takes its share off every hit, whatever dealt it: a strike, the guarded gate's share, slime underfoot.
        private void Hurt(float damage)
        {
            _sinceHurt = 0f;
            Health.TakeDamage(damage * _gear.DamageTakenMultiplier);
        }

        // Out of a fight he patches himself up: a few seconds after the last hit his health climbs back, so he arrives at
        // the next wave whole instead of carrying every earlier siege with him (round 24; the rate and delay are data).
        private void Recover(float seconds)
        {
            _sinceHurt += seconds;
            IsMending = _definition.RegenPerSecond > 0f && _sinceHurt >= _definition.RegenDelaySeconds && Health.Current < Health.Max;
            if (!IsMending)
            {
                return;
            }

            // The companion drone works on him while he mends: the same pause after a hit, a faster climb.
            Health.Heal(_definition.RegenPerSecond * _gear.RegenMultiplier * seconds);
        }

        private void TickCooldowns(float seconds)
        {
            bool shownChanged = false;
            for (int i = 0; i < _abilities.Length; i++)
            {
                if (_abilities[i] != null && _abilities[i].Tick(seconds))
                {
                    shownChanged = true;
                }

                if (_held[i] != null && _held[i].Tick(seconds))
                {
                    shownChanged = true;
                }
            }

            if (_dash != null && _dash.Tick(seconds))
            {
                shownChanged = true;
            }

            if (_reloadRemaining > 0f)
            {
                _reloadRemaining = Mathf.Max(0f, _reloadRemaining - seconds);
            }

            _drawRemaining = Mathf.Max(0f, _drawRemaining - seconds);
            _drawnRemaining = Mathf.Max(0f, _drawnRemaining - seconds);

            if (shownChanged)
            {
                Changed?.Invoke();
            }
        }

        private void Walk()
        {
            Vector3 destination = _posts[_postIndex].Stand;
            Vector3 toTarget = destination - transform.position;
            toTarget.y = 0f;
            float step = _definition.WalkSpeed * Time.deltaTime;
            if (toTarget.magnitude <= step + ArrivalDistance)
            {
                transform.position = destination;
                Facing = _posts[_postIndex].Facing;
                Arrive();
                Changed?.Invoke();
                return;
            }

            Facing = toTarget.normalized;
            transform.position += toTarget.normalized * step;
        }

        private void Fly()
        {
            transform.position = _flight.Tick(Time.deltaTime);
            Facing = _flight.Heading;
            if (!_flight.IsDone)
            {
                return;
            }

            _flight = null;
            _dashing = false;
            transform.position = _posts[_postIndex].Stand;
            Facing = _posts[_postIndex].Facing;
            Arrive();
            Changed?.Invoke();
        }

        private void Arrive()
        {
            IsWalking = false;
            _posts[_postIndex].Guarded.Guard = this;
        }

        private void ReleaseGuard()
        {
            if (ReferenceEquals(_posts[_postIndex].Guarded.Guard, this))
            {
                _posts[_postIndex].Guarded.Guard = null;
            }
        }

        // An attack: whatever stands within reach of the melee weapon gets the blade; otherwise the gun takes
        // anything within its own reach, unless it is reloading. The target takes the damage straight away (a bolt is
        // too fast to dodge) and the view plays the swing or the shot of the weapon used.
        private void Strike()
        {
            _strikeCooldown -= Time.deltaTime;
            // A long frame may owe more than one attack; see Cadence.
            int strikes = 0;
            while (Cadence.Due(_strikeCooldown, strikes) && StrikeOnce())
            {
                strikes++;
            }

            _strikeCooldown = Cadence.Idle(_strikeCooldown);
        }

        private bool StrikeOnce()
        {
            HeroWeaponDefinition weapon = _definition.Weapon;
            ITargetable target = _targets.FindBest(transform.position, MeleeReach, weapon.Targets);
            bool ranged = false;
            if (target == null && _definition.RangedWeapon != null)
            {
                weapon = _definition.RangedWeapon;
                target = _targets.FindBest(transform.position, weapon.Reach, weapon.Targets);
                ranged = true;
            }

            Target = target;
            if (target == null || (ranged && _reloadRemaining > 0f))
            {
                return false;
            }

            Vector3 toTarget = target.Position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.0001f)
            {
                Facing = toTarget.normalized;
            }

            if (!InHand(weapon))
            {
                return false;
            }

            // Without a tower as source his blow counts as a blast, as it did before: it still reaches a hidden boss in part.
            // The line of fire is taken before the hit: a creature it kills may leave the field at once.
            Vector3 aim = target.Position;
            Hits.Deal(target, weapon.Damage * _damageMultiplier, ranged ? PistolProfile(weapon) : weapon.Profile);
            Struck?.Invoke(target.Position, weapon);
            if (ranged)
            {
                PierceOthers(weapon, target, aim);
            }
            else
            {
                ArcOn(weapon, aim, SlashOthers(weapon, target));
            }

            _strikeCooldown = Cadence.Rearm(_strikeCooldown, ranged ? RangedInterval : weapon.AttackInterval);
            _drawnRemaining = weapon.StayDrawnSeconds;
            if (ranged)
            {
                CountShot(weapon);
            }

            return true;
        }

        // Wide Slash: the same cut goes on through the next creatures nearest their goal within his reach, each at the
        // perk's share of the blade. The registry passes over the ones already cut, so nothing is sorted or allocated.
        private int SlashOthers(HeroWeaponDefinition blade, ITargetable first)
        {
            _slashed[0] = first;
            int wanted = Mathf.Min(_perks.MeleeTargets, _slashed.Length);
            if (wanted <= 1)
            {
                return 1;
            }

            int bodies = 1;
            float damage = blade.Damage * _damageMultiplier * _perks.ExtraTargetShare;
            while (bodies < wanted)
            {
                ITargetable next = _targets.FindBest(transform.position, MeleeReach, blade.Targets, _slashed, bodies);
                if (next == null)
                {
                    break;
                }

                Hits.Deal(next, damage, blade.Profile);
                _slashed[bodies++] = next;
            }

            Slashed?.Invoke(bodies);
            return bodies;
        }

        // Arc Blade: the charge in the cut runs on from the creature he aimed at, each jump to the nearest one within its
        // reach that neither the blade nor the charge has struck yet. Blade damage all the way, at the perk's share. The
        // first body's place was taken before the blow: a creature it killed may have left the field.
        private void ArcOn(HeroWeaponDefinition blade, Vector3 from, int struck)
        {
            if (_perks.ArcTargets > 0)
            {
                _arcPoints.Clear();
                _arcPoints.Add(from);
                float damage = blade.Damage * _damageMultiplier * _perks.ArcShare;
                for (int jump = 0; jump < _perks.ArcTargets && struck < _slashed.Length; jump++)
                {
                    ITargetable next = NearestUnstruck(_arcPoints[_arcPoints.Count - 1], blade.Targets, struck);
                    if (next == null)
                    {
                        break;
                    }

                    _arcPoints.Add(next.Position);
                    _slashed[struck++] = next;
                    Hits.Deal(next, damage, blade.Profile);
                }

                if (_arcPoints.Count > 1)
                {
                    Arced?.Invoke(_arcPoints);
                }
            }

            System.Array.Clear(_slashed, 0, _slashed.Length);
        }

        private ITargetable NearestUnstruck(Vector3 from, TargetLayers mask, int struck)
        {
            _targets.FindInRadius(from, _perks.ArcRadius, mask, _inReach);
            ITargetable nearest = null;
            float best = float.MaxValue;
            for (int i = 0; i < _inReach.Count; i++)
            {
                ITargetable candidate = _inReach[i];
                float distance = (candidate.Position - from).sqrMagnitude;
                if (distance < best && candidate.IsAlive && !_targets.IsConcealed(candidate) && Array.IndexOf(_slashed, candidate, 0, struck) < 0)
                {
                    best = distance;
                    nearest = candidate;
                }
            }

            return nearest;
        }

        // What the pistol's rounds are worth with the perks he owns (Armor Piercing).
        private DamageProfile PistolProfile(HeroWeaponDefinition gun) => gun.Profile.WithArmourAtLeast(_perks.RangedArmourShare);

        // Crysium Rounds: the shot goes on through the creatures behind the one it was aimed at, the nearest behind first,
        // each at the perk's share of the pistol. Only what the gun could aim at counts: a hidden creature is not hit. The
        // list and the array are reused, so a shot allocates nothing.
        private void PierceOthers(HeroWeaponDefinition gun, ITargetable first, Vector3 aim)
        {
            int wanted = Mathf.Min(_perks.RangedTargets, _pierced.Length);
            if (wanted <= 1)
            {
                return;
            }

            _targets.FindInRadius(transform.position, gun.Reach, gun.Targets, _inReach);
            _pierced[0] = first;
            int bodies = 1;
            float damage = gun.Damage * _damageMultiplier * _perks.RangedExtraShare;
            while (bodies < wanted)
            {
                ITargetable next = NearestBehind(aim, bodies);
                if (next == null)
                {
                    break;
                }

                Hits.Deal(next, damage, PistolProfile(gun));
                _pierced[bodies++] = next;
            }

            System.Array.Clear(_pierced, 0, bodies);
            _inReach.Clear();
        }

        private ITargetable NearestBehind(Vector3 aim, int passed)
        {
            ITargetable nearest = null;
            float nearestBeyond = float.PositiveInfinity;
            for (int i = 0; i < _inReach.Count; i++)
            {
                ITargetable candidate = _inReach[i];
                if (!candidate.IsAlive || _targets.IsConcealed(candidate) || System.Array.IndexOf(_pierced, candidate, 0, passed) >= 0)
                {
                    continue;
                }

                if (PiercingShot.Behind(transform.position, aim, candidate.Position, _perks.PierceHalfWidth, out float beyond) && beyond < nearestBeyond)
                {
                    nearest = candidate;
                    nearestBeyond = beyond;
                }
            }

            return nearest;
        }

        // A weapon fires only once it is in hand: the first strike of an engagement (or with the other weapon) starts the
        // draw and waits its draw time; while it stays drawn between strikes nothing waits, so the rate of fire is unchanged.
        private bool InHand(HeroWeaponDefinition weapon)
        {
            if (_drawn != weapon || _drawnRemaining <= 0f)
            {
                _drawn = weapon;
                _drawRemaining = weapon.DrawSeconds;
                _drawnRemaining = weapon.DrawSeconds + weapon.StayDrawnSeconds;
                Drawing?.Invoke(weapon);
            }

            return _drawRemaining <= 0f;
        }

        private void PutAway()
        {
            _drawn = null;
            _drawRemaining = 0f;
            _drawnRemaining = 0f;
        }

        private void CountShot(HeroWeaponDefinition weapon)
        {
            if (weapon.Magazine <= 0)
            {
                return;
            }

            _shotsFired++;
            if (_shotsFired >= weapon.Magazine)
            {
                _shotsFired = 0;
                _reloadRemaining = ReloadSeconds;
                // The gun stays in hand through the reload.
                _drawnRemaining = Mathf.Max(_drawnRemaining, _reloadRemaining + weapon.StayDrawnSeconds);
                Reloading?.Invoke(_reloadRemaining);
            }
        }

        private void OnDied()
        {
            if (_flight != null)
            {
                // Nothing reaches him in the air, but a fall still ends on the ground under him.
                Vector3 position = transform.position;
                position.y = _posts[_postIndex].Stand.y;
                transform.position = position;
                _flight = null;
                _dashing = false;
            }

            IsDown = true;
            IsWalking = false;
            PutAway();
            _reviveRemaining = _definition.ReviveSeconds;
            ReleaseGuard();
            Downed?.Invoke();
            Changed?.Invoke();
        }

        private void OnHealthChanged(float _) => Changed?.Invoke();
    }
}
