using System;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Runs the special powers of a boss: pulses that damage every structure around it, a laser that locks onto the
    /// nearest tower, gate or hero and burns it, bursts of minions, volleys of bolts at several structures, rallying
    /// calls that hurry the whole field, regrowing armour, wards that turn every hit away for a few seconds, and splitting
    /// off minions as its health falls. Timing and
    /// strength come from the ability definitions. Pure logic; the view reads the laser state and listens for the rest.
    /// </summary>
    [RequireComponent(typeof(Enemy))]
    public sealed class BossAbilities : MonoBehaviour
    {
        private const float BeamHeight = 0.9f;
        private const float TargetHeight = 0.5f;
        private const float RetrySeconds = 2f;
        private const float HoldRangeFactor = 1.3f;
        // How often the target a due laser will lock onto is looked for again while none is in reach.
        private const float AimSearchSeconds = 0.25f;

        private readonly List<IStructure> _volleyTargets = new List<IStructure>(8);
        private readonly List<Vector3> _volleyPoints = new List<Vector3>(8);
        private readonly List<VolleyBolt> _boltsInFlight = new List<VolleyBolt>(8);

        private Enemy _enemy;
        private StructureRegistry _structures;
        private Action<EnemyDefinition, Enemy> _spawnMinion;
        private Func<Vector3, float, IStructure> _findTarget;
        private Action<Enemy, float, float> _rally;
        private IStructure _laserTarget;
        private IStructure _pendingLaserTarget;
        private float _aimSearchCooldown;
        private BossAbilityDefinition[] _abilities = new BossAbilityDefinition[0];
        private float[] _timers = new float[0];
        private float[] _splitAt = new float[0];
        private float _damageMultiplier = 1f;
        private float _escortShare = 1f;
        private readonly EscortBrood _brood = new EscortBrood();
        private Action<EnemyDefinition, Enemy, float, float> _spawnEscort;
        private EscortSettings _escort;
        private bool _broodHeld;
        private bool _wardHeld;
        private EnemyDefinition _escortHeavy;
        private float _escortHealthScale = 1f;
        private float _escortRoad;
        private float _escortFrom;
        private int _escortCalls;
        private int _laserIndex = -1;
        private float _laserElapsed;
        private int _wardIndex = -1;
        private float _wardRemaining;

        /// <summary>True while the laser beam is on.</summary>
        public bool LaserActive => _laserIndex >= 0;

        public Vector3 LaserOrigin { get; private set; }

        public Vector3 LaserEnd { get; private set; }

        /// <summary>Raised with the centre, radius and colour of every pulse.</summary>
        public event Action<Vector3, float, Color> Pulsed;

        /// <summary>Raised with the boss position and colour whenever it releases minions.</summary>
        public event Action<Vector3, Color> MinionsReleased;

        /// <summary>Raised when the laser switches on (true) or off (false).</summary>
        public event Action<bool> LaserChanged;

        /// <summary>Raised with the launch point, the points aimed at, the colour and the seconds of flight whenever a volley is launched.</summary>
        public event Action<Vector3, IReadOnlyList<Vector3>, Color, float> Volleyed;

        /// <summary>Raised with the point and the colour when one bolt of a volley lands and its damage is dealt.</summary>
        public event Action<Vector3, Color> VolleyLanded;

        // One bolt of a volley on its way: the damage is dealt when it lands (round 88c), not when it leaves.
        private struct VolleyBolt
        {
            public IStructure Target;
            public Vector3 Point;
            public float Damage;
            public float Left;
            public Color Color;
        }

        /// <summary>Raised with the boss position and colour whenever it rallies the field.</summary>
        public event Action<Vector3, Color> Rallied;

        /// <summary>Raised with the colour whenever armour grows back.</summary>
        public event Action<Color> Regrown;

        /// <summary>Raised when a ward goes up (true) and when it drops (false), with the power's colour.</summary>
        public event Action<bool, Color> Warded;

        /// <summary>True while a ward seals the boss.</summary>
        public bool WardActive => _wardIndex >= 0;

        /// <param name="findTarget">The nearest thing worth a laser within a range of a point, or null.</param>
        /// <param name="rally">Hurries every living creature but the caller by a speed factor for a time.</param>
        public void Initialize(StructureRegistry structures, Action<EnemyDefinition, Enemy> spawnMinion, Func<Vector3, float, IStructure> findTarget, Action<Enemy, float, float> rally = null)
        {
            _structures = structures;
            _spawnMinion = spawnMinion;
            _findTarget = findTarget;
            _rally = rally;
            _enemy = GetComponent<Enemy>();
            _enemy.Initialized += OnInitialized;
        }

        /// <summary>
        /// Seconds until the next timed use of a power kind, or infinity when the boss has none (or only one that
        /// fires on health). Views read it to start a wind-up in time; it changes nothing.
        /// </summary>
        public float SecondsUntil(BossAbilityKind kind)
        {
            float soonest = float.PositiveInfinity;
            for (int i = 0; i < _abilities.Length; i++)
            {
                if (_abilities[i].Kind == kind && kind != BossAbilityKind.Split && _timers[i] < soonest)
                {
                    soonest = _timers[i];
                }
            }

            return soonest;
        }

        /// <summary>
        /// Where the laser points, so the view can turn the body to it: the target it burns while the beam is on, and before
        /// that, once a laser is due within <paramref name="leadSeconds"/>, the one it will lock onto. That target is kept and
        /// the laser fires at it while it stays in reach, so the beam goes where the body turned. False when no laser is due
        /// that soon or nothing is in reach.
        /// </summary>
        public bool TryLaserAim(float leadSeconds, out Vector3 point)
        {
            point = default;
            if (_laserIndex >= 0)
            {
                // Sold or combined this frame: the beam still ends where the gun stood, and the next step stops it.
                point = IsGone(_laserTarget) ? LaserEnd - Vector3.up * TargetHeight : _laserTarget.Position;
                return true;
            }

            int due = DueLaser(leadSeconds);
            if (due < 0)
            {
                _pendingLaserTarget = null;
                return false;
            }

            _aimSearchCooldown -= Time.deltaTime;
            if (!InReach(_pendingLaserTarget, _abilities[due].Range) && _aimSearchCooldown <= 0f)
            {
                _aimSearchCooldown = AimSearchSeconds;
                _pendingLaserTarget = _findTarget?.Invoke(_enemy.Position, _abilities[due].Range);
            }

            if (!InReach(_pendingLaserTarget, _abilities[due].Range))
            {
                return false;
            }

            point = _pendingLaserTarget.Position;
            return true;
        }

        /// <summary>Scales the damage of every power, so the difficulty profile reaches the boss as well.</summary>
        public void SetDamageMultiplier(float multiplier) => _damageMultiplier = multiplier;

        /// <summary>Round 30: the difficulty's share of every escort call (the Spawn power); a split brood keeps its count.</summary>
        public void SetEscortShare(float share) => _escortShare = Mathf.Clamp01(share);

        /// <summary>
        /// Round 88b: the escort rule of a level boss and the way its brood reaches the field (creature, boss, health
        /// multiplier, bounty share). Without a staged walk (<see cref="StageEscort"/>) a Spawn power keeps its plain count.
        /// </summary>
        public void SetEscortRule(EscortSettings settings, Action<EnemyDefinition, Enemy, float, float> spawnEscort)
        {
            _escort = settings;
            _spawnEscort = spawnEscort;
        }

        /// <summary>
        /// Puts the Spawn power of the boss just sent out under the escort rule: a brood worth a share of its bar over the
        /// walk ahead, growing as it nears the base. Called after the boss is initialised, once per walk.
        /// </summary>
        /// <param name="roadLength">Length of the route ahead of it, spawn to base.</param>
        /// <param name="healthScale">The multiplier the ordinary creatures of its own wave walk in with; its escort gets the same.</param>
        /// <param name="heavy">The plated walker a share of the brood comes as, or null for none.</param>
        public void StageEscort(float roadLength, float healthScale, EnemyDefinition heavy)
        {
            EnemyDefinition minion = EscortCreature();
            float speed = _enemy.Definition.AverageSpeed;
            if (minion == null || _spawnEscort == null || roadLength <= 0f || speed <= 0f)
            {
                return;
            }

            _escortHeavy = heavy;
            _escortHealthScale = healthScale;
            _escortRoad = roadLength;
            _escortFrom = _enemy.PathProgress;
            _escortCalls = 0;
            float bar = _enemy.Health.Max + _enemy.Health.ArmorMax;
            float heavyCost = heavy != null ? (heavy.MaxHealth + heavy.Armor) * healthScale : 0f;
            _brood.Begin(_escort, bar, roadLength / speed, (minion.MaxHealth + minion.Armor) * healthScale, heavyCost);
        }

        /// <summary>
        /// For the walk under way it calls no brood at all (a boss on its raid, ruling 201: it comes alone). Its other
        /// powers go on. A pooled boss sent out again calls its brood as before.
        /// </summary>
        public void HoldBrood() => _broodHeld = true;

        /// <summary>Ruling 207: a raider kept as its own wave's boss calls its brood from here on.</summary>
        public void ReleaseBrood() => _broodHeld = false;

        /// <summary>No more wards until it is sent out again, and the one that is up drops (an enraged boss whose shell stays open).</summary>
        public void HoldWard()
        {
            _wardHeld = true;
            DropWard();
        }

        /// <summary>The brood of the walk under way; the lab and the tests read what it sent.</summary>
        public EscortBrood Brood => _brood;

        private EnemyDefinition EscortCreature()
        {
            for (int i = 0; i < _abilities.Length; i++)
            {
                if (_abilities[i].Kind == BossAbilityKind.Spawn && _abilities[i].Minion != null)
                {
                    return _abilities[i].Minion;
                }
            }

            return null;
        }

        private void OnDestroy()
        {
            if (_enemy != null)
            {
                _enemy.Initialized -= OnInitialized;
            }
        }

        // A pooled boss is switched off when it dies or leaves, and Update stops with it: the beam must go out here.
        private void OnDisable()
        {
            StopLaser();
            // Its bolts in the air go out with it (the view takes them out of the sky too).
            _boltsInFlight.Clear();
        }

        // A pooled boss starts its clocks afresh each time it is sent out.
        private void OnInitialized(Enemy enemy)
        {
            _abilities = enemy.Definition.Abilities;
            if (_timers.Length != _abilities.Length)
            {
                _timers = new float[_abilities.Length];
                _splitAt = new float[_abilities.Length];
            }

            for (int i = 0; i < _abilities.Length; i++)
            {
                _timers[i] = _abilities[i].FirstDelay;
                _splitAt[i] = 1f - _abilities[i].TriggerFraction;
            }

            _pendingLaserTarget = null;
            _boltsInFlight.Clear();
            // A pooled boss sent out again has no staged walk until the spawner stages the new one.
            _brood.Stop();
            _broodHeld = false;
            _wardHeld = false;
            StopLaser();
        }

        private void Update() => Step(Time.deltaTime);

        /// <summary>Advances the powers by a time step. Update calls it with the frame time; tests call it directly.</summary>
        public void Step(float dt)
        {
            if (_enemy == null || !_enemy.IsAlive)
            {
                StopLaser();
                DropWard();
                return;
            }

            if (_laserIndex >= 0)
            {
                BurnTarget(dt);
            }

            LandBolts(dt);

            if (_wardIndex >= 0)
            {
                _wardRemaining -= dt;
                if (_wardRemaining <= 0f)
                {
                    DropWard();
                }
            }

            for (int i = 0; i < _abilities.Length; i++)
            {
                if (_abilities[i].Kind == BossAbilityKind.Split)
                {
                    TrySplit(i);
                    continue;
                }

                if ((_broodHeld && _abilities[i].Kind == BossAbilityKind.Spawn) || (_wardHeld && _abilities[i].Kind == BossAbilityKind.Ward))
                {
                    continue;
                }

                _timers[i] -= dt;
                if (_timers[i] > 0f)
                {
                    continue;
                }

                _timers[i] = _abilities[i].Interval;
                Use(i);
            }
        }

        private void Use(int index)
        {
            BossAbilityDefinition ability = _abilities[index];
            switch (ability.Kind)
            {
                case BossAbilityKind.Pulse:
                    _structures.DamageInRadius(_enemy.Position, ability.Radius, ability.Damage * _damageMultiplier);
                    Pulsed?.Invoke(_enemy.Position, ability.Radius, ability.Color);
                    break;
                case BossAbilityKind.Laser:
                    // Without a target in reach the boss tries again shortly instead of waiting a whole interval.
                    IStructure target = _laserIndex < 0 ? LaserTargetFor(ability) : null;
                    if (target == null)
                    {
                        _timers[index] = RetrySeconds;
                        break;
                    }

                    _laserIndex = index;
                    _laserTarget = target;
                    _laserElapsed = 0f;
                    LaserOrigin = _enemy.Position + Vector3.up * BeamHeight;
                    LaserEnd = target.Position + Vector3.up * TargetHeight;
                    LaserChanged?.Invoke(true);
                    break;
                case BossAbilityKind.Volley:
                    _structures.FindNearest(_enemy.Position, ability.Range, ability.TargetCount, _volleyTargets, ability.SparesBlockers);
                    if (_volleyTargets.Count == 0)
                    {
                        _timers[index] = RetrySeconds;
                        break;
                    }

                    _volleyPoints.Clear();
                    for (int i = 0; i < _volleyTargets.Count; i++)
                    {
                        _volleyPoints.Add(_volleyTargets[i].Position);
                        _boltsInFlight.Add(new VolleyBolt { Target = _volleyTargets[i], Point = _volleyTargets[i].Position, Damage = ability.Damage * _damageMultiplier, Left = ability.FlightSeconds, Color = ability.Color });
                    }

                    Volleyed?.Invoke(_enemy.Position + Vector3.up * BeamHeight, _volleyPoints, ability.Color, ability.FlightSeconds);
                    // A volley without a flight time lands in the step it is fired.
                    LandBolts(0f);
                    break;
                case BossAbilityKind.Rally:
                    _rally?.Invoke(_enemy, ability.SpeedFactor, ability.SweepSeconds);
                    Rallied?.Invoke(_enemy.Position, ability.Color);
                    break;
                case BossAbilityKind.Regrow:
                    // Under a film nothing grows back (Health.HealFactor), so neither the plates nor their effect show.
                    if (_enemy.Health.ArmorFraction < 1f && _enemy.Health.HealFactor > 0f)
                    {
                        // The power's figure is in points of the plate as defined; the plate on the field carries the
                        // wave's and the difficulty's scale, and the growth with it. Flat, 60 points on a plate of
                        // 1800 was nothing to see or to feel (Remco 2026-11-28).
                        float defined = _enemy.Definition.Armor;
                        float scale = defined > 0f ? _enemy.Health.ArmorMax / defined : 1f;
                        _enemy.Health.RestoreArmor(ability.Damage * scale);
                        Regrown?.Invoke(ability.Color);
                    }

                    break;
                case BossAbilityKind.Ward:
                    // A ward never stacks: a second one while sealed only restarts the clock.
                    _wardIndex = index;
                    _wardRemaining = ability.SweepSeconds;
                    _enemy.SetWarded(true);
                    Warded?.Invoke(true, ability.Color);
                    break;
                default:
                    ReleaseMinions(ability);
                    break;
            }
        }

        // The target the body has turned to while it is still in reach, else the nearest one now.
        private IStructure LaserTargetFor(BossAbilityDefinition ability)
        {
            IStructure target = InReach(_pendingLaserTarget, ability.Range) ? _pendingLaserTarget : _findTarget?.Invoke(_enemy.Position, ability.Range);
            _pendingLaserTarget = null;
            return target;
        }

        // Measured flat, as the search (StructureRegistry.FindNearest) measures it, so a flyer's height never drops a target it found.
        private bool InReach(IStructure target, float range)
        {
            if (IsGone(target) || !target.IsAlive)
            {
                return false;
            }

            Vector3 way = target.Position - _enemy.Position;
            way.y = 0f;
            return way.sqrMagnitude <= range * range;
        }

        // The timed laser due soonest within the lead, or -1.
        private int DueLaser(float leadSeconds)
        {
            int due = -1;
            for (int i = 0; i < _abilities.Length; i++)
            {
                if (_abilities[i].Kind == BossAbilityKind.Laser && _timers[i] <= leadSeconds && (due < 0 || _timers[i] < _timers[due]))
                {
                    due = i;
                }
            }

            return due;
        }

        // The bolts of a volley land after their flight: a gun wrecked, sold or scrapped in the meantime takes nothing (a
        // sold gun is gone from the registry and from the scene: it must not be touched, only asked for by the registry).
        private void LandBolts(float dt)
        {
            for (int i = _boltsInFlight.Count - 1; i >= 0; i--)
            {
                VolleyBolt bolt = _boltsInFlight[i];
                bolt.Left -= dt;
                if (bolt.Left > 0f)
                {
                    _boltsInFlight[i] = bolt;
                    continue;
                }

                _boltsInFlight.RemoveAt(i);
                if (_structures.Contains(bolt.Target) && bolt.Target.IsAlive)
                {
                    bolt.Target.TakeDamage(bolt.Damage);
                    VolleyLanded?.Invoke(bolt.Point, bolt.Color);
                }
            }
        }

        // Each time the health falls past the next share, a brood of minions breaks off.
        private void TrySplit(int index)
        {
            BossAbilityDefinition ability = _abilities[index];
            float fraction = _enemy.Health.BarFraction;
            while (_splitAt[index] > 0f && fraction <= _splitAt[index])
            {
                _splitAt[index] -= ability.TriggerFraction;
                ReleaseMinions(ability);
            }
        }

        private void ReleaseMinions(BossAbilityDefinition ability)
        {
            if (ability.Kind == BossAbilityKind.Spawn && _brood.Active)
            {
                ReleaseEscort(ability);
                return;
            }

            int count = ability.Kind == BossAbilityKind.Spawn ? Mathf.Max(1, Mathf.RoundToInt(ability.MinionCount * _escortShare)) : ability.MinionCount;
            for (int i = 0; i < count; i++)
            {
                _spawnMinion?.Invoke(ability.Minion, _enemy);
            }

            MinionsReleased?.Invoke(_enemy.Position, ability.Color);
        }

        // A level boss under the escort rule: the call buys what the brood's budget pays for at this point of the walk.
        private void ReleaseEscort(BossAbilityDefinition ability)
        {
            float seconds = _escortCalls == 0 ? ability.FirstDelay : ability.Interval;
            _escortCalls++;
            _brood.Cast(seconds, (_enemy.PathProgress - _escortFrom) / _escortRoad, out int light, out int heavy);
            for (int i = 0; i < heavy; i++)
            {
                _spawnEscort(_escortHeavy, _enemy, _escortHealthScale, _escort.BountyShare);
            }

            for (int i = 0; i < light; i++)
            {
                _spawnEscort(ability.Minion, _enemy, _escortHealthScale, _escort.BountyShare);
            }

            // A call that buys nothing (a small brood early in the walk) makes no sound and no flash.
            if (light + heavy > 0)
            {
                MinionsReleased?.Invoke(_enemy.Position, ability.Color);
            }
        }

        // The beam follows its target and burns it for the beam's duration, or until the target falls or walks out of reach.
        private void BurnTarget(float dt)
        {
            BossAbilityDefinition ability = _abilities[_laserIndex];
            _laserElapsed += dt;
            if (IsGone(_laserTarget))
            {
                StopLaser();
                return;
            }

            Vector3 aim = _laserTarget.Position;
            float reach = ability.Range * HoldRangeFactor;
            bool lost = !_laserTarget.IsAlive || (aim - _enemy.Position).sqrMagnitude > reach * reach;
            if (lost || _laserElapsed >= ability.SweepSeconds)
            {
                StopLaser();
                return;
            }

            LaserOrigin = _enemy.Position + Vector3.up * BeamHeight;
            LaserEnd = aim + Vector3.up * TargetHeight;
            _laserTarget.TakeDamage(ability.Damage * _damageMultiplier * dt);
        }

        // A gun the player sells or combines under the beam is destroyed, not wrecked; through the interface it reads as there.
        private static bool IsGone(IStructure target) => target == null || (target is UnityEngine.Object engineObject && engineObject == null);

        private void DropWard()
        {
            if (_wardIndex < 0)
            {
                return;
            }

            Color color = _abilities[_wardIndex].Color;
            _wardIndex = -1;
            _wardRemaining = 0f;
            if (_enemy != null)
            {
                _enemy.SetWarded(false);
            }

            Warded?.Invoke(false, color);
        }

        private void StopLaser()
        {
            if (_laserIndex >= 0)
            {
                _laserIndex = -1;
                _laserTarget = null;
                LaserChanged?.Invoke(false);
            }
        }
    }
}
