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
    /// its jetpack (<see cref="HeroFlight"/>), out of every creature's reach until it touches down. Has no knowledge of how
    /// it looks.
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
        private HeroGear _gear;
        private HeroAbilityState[] _abilities = new HeroAbilityState[0];

        // The level's structures, for an ability that mends the guns around him (Field Repair); null in a fixture without them.
        private StructureRegistry _structures;
        private readonly List<IStructure> _mended = new List<IStructure>();
        private int _shotsFired;
        private float _reloadRemaining;
        private HeroFlight _flight;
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
                return;
            }

            _flight = new HeroFlight(transform.position, stand, _definition.FlightSpeed, _definition.TakeoffSeconds, _definition.FlightHeight, airborne);
        }

        /// <summary>The ability in a slot, or null for an empty or locked slot.</summary>
        public HeroAbilityState AbilityAt(int slot) => slot >= 0 && slot < _abilities.Length ? _abilities[slot] : null;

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
            Hits.Deal(target, weapon.Damage * _damageMultiplier, weapon.Profile);
            Struck?.Invoke(target.Position, weapon);
            if (!ranged)
            {
                SlashOthers(weapon, target);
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
        private void SlashOthers(HeroWeaponDefinition blade, ITargetable first)
        {
            int wanted = Mathf.Min(_perks.MeleeTargets, _slashed.Length);
            if (wanted <= 1)
            {
                return;
            }

            _slashed[0] = first;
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

            System.Array.Clear(_slashed, 0, bodies);
            Slashed?.Invoke(bodies);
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
