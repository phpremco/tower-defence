using System;
using Game.Balance;
using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.Drones
{
    /// <summary>What a drone is busy with, for the view to show.</summary>
    public enum DroneActivity
    {
        /// <summary>Hovering at the base with nothing to do.</summary>
        Idle,

        /// <summary>On its way somewhere.</summary>
        Flying,

        /// <summary>Hanging over a structure and welding it back together.</summary>
        Repairing,

        /// <summary>Drilling ore out of a resource node.</summary>
        Mining,

        /// <summary>Knocked out: limping home to charge before it goes back to work.</summary>
        Recharging,

        /// <summary>Carrying a load back to the base.</summary>
        Hauling,

        /// <summary>Holding position over prey and shooting.</summary>
        Fighting,

        /// <summary>Over its repair job with the welder off: the structure was struck a moment ago (round FB1, the repair pause).</summary>
        Holding,
    }

    /// <summary>
    /// A drone that works on its own: the repair drone takes repair jobs from the shared dispatcher, the harvest
    /// drone mines a resource node and carries the yield home, the attack drone hunts the enemy furthest along
    /// the road. Round 88r: no creature attacks a drone. It is on no list a creature picks a target from (it never
    /// joins the level's StructureRegistry), so nothing aims at it, braces for it, stops for it or catches it in a
    /// blast. Has no knowledge of how it looks.
    /// </summary>
    public sealed class Drone : MonoBehaviour, IStructure
    {
        private const float Altitude = 2.2f;
        private const float WorkDistance = HarvestRule.WorkDistance;
        private const float RetargetSeconds = 0.5f;
        private const float NodeJitter = 6f;

        // The attack drone hunts anywhere on the field and keeps a little distance from its prey.
        private const float HuntRange = 1000f;
        private const float StandoffFraction = 0.7f;

        private DroneDefinition _definition;
        private DroneWorld _world;
        private Vector3 _home;
        private float _speed;
        private DroneModifiers _modifiers;
        private float _retarget;
        private IStructure _repairTarget;
        private int _nodeIndex = -1;
        private float _harvestRemaining;
        private int _carried;
        private ITargetable _prey;
        private float _bearing;
        private Vector3 _nodePlace;
        private float _cooldown;
        private Vector3 _lastPosition;
        private bool _recharging;
        private float _rechargeUntil;
        private float _deltaTime;

        public DroneDefinition Definition => _definition;

        public Health Health { get; private set; }

        public Vector3 Position => transform.position;

        public bool IsAlive => Health != null && !Health.IsDead;

        /// <summary>Drones never block the road.</summary>
        public bool BlocksGround => false;
        public bool IsBase => false;

        /// <summary>Drones are not repaired; the full bar keeps repair drones from trying to heal each other.</summary>
        public float HealthFraction => 1f;

        /// <summary>The point the drone works on right now, for the light beam. Null while it is idle or hunting.</summary>
        public Vector3? WorkPoint { get; private set; }

        /// <summary>True while a harvest drone carries a load home.</summary>
        public bool IsCarrying => _carried > 0;

        /// <summary>Where the drone is heading, so the view can turn it that way.</summary>
        public Vector3 Heading { get; private set; } = Vector3.forward;

        /// <summary>What the drone is doing this frame.</summary>
        public DroneActivity Activity { get; private set; }

        /// <summary>
        /// The drone's battery for the HUD, 0 to 1 (round 88g): what its hull has left while it works (a flyer's hits drain
        /// it), and while it is down at home how far its charge has come back.
        /// </summary>
        public float Battery =>
            _recharging ? 1f - Mathf.Clamp01((_rechargeUntil - Time.time) / Mathf.Max(0.01f, _definition.RechargeSeconds)) : Health != null ? Health.Fraction : 0f;

        /// <summary>What the drone is busy with in the four words the HUD shows.</summary>
        public DroneState State => DroneStates.Of(Activity);

        /// <summary>How fast the drone moved last frame, as a share of its top speed, so the view can tilt it.</summary>
        public float Pace { get; private set; }

        /// <summary>Raised when the drone is shot down; it goes home to charge rather than being lost.</summary>
        public event Action<Drone> Downed;

        /// <summary>Raised with the target position whenever the attack drone fires.</summary>
        public event Action<Vector3> Fired;

        /// <summary>Raised when a harvest drone hands its load in at the base, with its coins before the difficulty's income share.</summary>
        public event Action<int> Delivered;

        /// <summary>Raised with the coins a load really brought, once the purse has them.</summary>
        public event Action<int> Paid;

        /// <summary>Raised when the drone settles at home with nothing to do (true) and when it sets off again (false).</summary>
        public event Action<Drone, bool> HomeChanged;

        /// <summary>Where the drone lives: it idles, charges and hands its loads in above this point.</summary>
        public Vector3 Home => _home;

        /// <summary>True while the drone waits or charges at home.</summary>
        public bool IsHome { get; private set; }

        public void Initialize(DroneDefinition definition, Vector3 start, DroneModifiers modifiers, DroneWorld world)
        {
            _definition = definition;
            _world = world;
            _home = new Vector3(world.Home.x, Altitude, world.Home.z);
            _modifiers = modifiers;
            _speed = definition.Speed * modifiers.SpeedMultiplier;
            Health = new Health(definition.MaxHealth * modifiers.HealthMultiplier);
            Health.Died += OnDied;
            transform.position = new Vector3(start.x, Altitude, start.z);
            _lastPosition = transform.position;
            // A drone launched over its home starts there; its first frame tells whether it sets off at once.
            Vector3 fromHome = transform.position - _home;
            IsHome = fromHome.x * fromHome.x + fromHome.z * fromHome.z <= WorkDistance * WorkDistance;
        }

        /// <summary>Told by whoever paid for the load, so what is shown over the drone is what the purse got.</summary>
        public void ReportPaid(int coins) => Paid?.Invoke(coins);

        public void TakeDamage(float amount) => Health.TakeDamage(amount);

        public void Repair(float amount)
        {
        }

        private void OnDestroy()
        {
            if (Health != null)
            {
                Health.Died -= OnDied;
                LeaveAirspace();
            }
        }

        private void Update() => Step(Time.deltaTime);

        /// <summary>Advances the drone by a time step. Update calls it with the frame time; tests call it directly.</summary>
        public void Step(float deltaTime)
        {
            _deltaTime = deltaTime;
            if (!IsAlive && !_recharging)
            {
                return;
            }

            if (_recharging)
            {
                UpdateRecharge();
            }
            else
            {
                UpdateWork();
            }

            UpdateHome();

            float step = _speed * _deltaTime;
            Pace = step > 0f ? Mathf.Clamp01(Vector3.Distance(transform.position, _lastPosition) / step) : 0f;
            _lastPosition = transform.position;
        }

        // Home means idle or charging over the home point; the base's bays hear about it only when that changes.
        private void UpdateHome()
        {
            bool waiting = Activity == DroneActivity.Idle || Activity == DroneActivity.Recharging;
            Vector3 offset = transform.position - _home;
            bool home = waiting && offset.x * offset.x + offset.z * offset.z <= WorkDistance * WorkDistance;
            if (home != IsHome)
            {
                IsHome = home;
                HomeChanged?.Invoke(this, home);
            }
        }

        private void UpdateWork()
        {
            switch (_definition.Kind)
            {
                case DroneKind.Repair:
                    UpdateRepair();
                    break;
                case DroneKind.Harvest:
                    UpdateHarvest();
                    break;
                default:
                    UpdateAttack();
                    break;
            }
        }

        // Home first, then the charge runs; whole again, it goes back to work.
        private void UpdateRecharge()
        {
            Activity = DroneActivity.Recharging;
            WorkPoint = null;
            if (FlyTo(_home) > WorkDistance || Time.time < _rechargeUntil)
            {
                return;
            }

            _recharging = false;
            Health.Heal(Health.Max);
            Activity = DroneActivity.Idle;
        }

        // The dispatcher hands out the work; the drone only asks again now and then, or at once when its job is done.
        private void UpdateRepair()
        {
            _retarget -= _deltaTime;
            // Whole, a wreck no crew can raise, or no longer on the field: a tower sold under repair is still a live object to this reference, so
            // the registry decides, and the dispatcher is asked again at once instead of at the next retarget.
            bool done = _repairTarget != null && (!RepairDispatcher.NeedsWork(_repairTarget) || !_world.Structures.Contains(_repairTarget));
            if (_repairTarget == null || done || _retarget <= 0f)
            {
                _retarget = RetargetSeconds;
                _repairTarget = _world.Repairs.Assign(this, transform.position, _speed, _repairTarget, _definition.RepairPauseSeconds);
            }

            if (_repairTarget == null)
            {
                WorkPoint = null;
                Activity = FlyTo(_home) <= WorkDistance ? DroneActivity.Idle : DroneActivity.Flying;
                return;
            }

            if (FlyTo(Above(_repairTarget.Position)) <= WorkDistance)
            {
                // Round FB1: no weld on what was struck a moment ago. It keeps its light on the job and starts the moment the pause is over.
                bool held = RepairDispatcher.UnderFire(_repairTarget, _definition.RepairPauseSeconds);
                if (!held)
                {
                    _repairTarget.Repair(_definition.RepairPerSecond * _modifiers.OutputMultiplier * _deltaTime);
                }

                WorkPoint = _repairTarget.Position;
                Activity = held ? DroneActivity.Holding : DroneActivity.Repairing;
            }
            else
            {
                WorkPoint = null;
                Activity = DroneActivity.Flying;
            }
        }

        // A full load goes home first; otherwise the drone works a resource node for a few seconds and carries the
        // yield to the base.
        private void UpdateHarvest()
        {
            if (_carried > 0)
            {
                WorkPoint = null;
                Activity = DroneActivity.Hauling;
                if (FlyTo(_home) <= WorkDistance)
                {
                    Delivered?.Invoke(_carried);
                    _carried = 0;
                }

                return;
            }

            if (_world.ResourceNodes == null || _world.ResourceNodes.Length == 0)
            {
                WorkPoint = null;
                Activity = FlyTo(_home) <= WorkDistance ? DroneActivity.Idle : DroneActivity.Flying;
                return;
            }

            Harvest();
        }

        private void Harvest()
        {
            if (_nodeIndex < 0)
            {
                _nodeIndex = NearestNode();
                _nodePlace = _nodeIndex >= 0 ? _world.Airspace.TakePlace(this, _nodeIndex) : Vector3.zero;
                _harvestRemaining = _definition.HarvestSeconds / _modifiers.TempoMultiplier;
                if (_nodeIndex < 0)
                {
                    // Every node is spent: the drone waits at home.
                    WorkPoint = null;
                    Activity = FlyTo(_home) <= WorkDistance ? DroneActivity.Idle : DroneActivity.Flying;
                    return;
                }
            }

            Vector3 node = _world.ResourceNodes[_nodeIndex];
            if (FlyTo(Above(node + _nodePlace)) > WorkDistance)
            {
                WorkPoint = null;
                Activity = DroneActivity.Flying;
                return;
            }

            WorkPoint = node;
            Activity = DroneActivity.Mining;
            _harvestRemaining -= _deltaTime;
            if (_harvestRemaining <= 0f)
            {
                // Remco 2026-11-28: harvest drone keeps its cap; harvested money has no limit.
                // Every trip brings something home: how much, the level's ore decides.
                _carried = _world.Ore.Dig(_definition.HarvestValue, _modifiers.OutputMultiplier);
                _nodeIndex = -1;
                _world.Airspace.LeavePlace(this);
                WorkPoint = null;
            }
        }

        // The enemy furthest along the road is the most urgent one; the drone closes to firing range and hovers
        // there while it shoots, on a station of its own round the target (DroneAirspace), moving on when the target falls.
        private void UpdateAttack()
        {
            WorkPoint = null;
            _retarget -= _deltaTime;
            _cooldown -= _deltaTime;
            if (_prey == null || !_prey.IsAlive || _retarget <= 0f)
            {
                _retarget = RetargetSeconds;
                ITargetable next = _world.Targets.FindBest(transform.position, HuntRange, _definition.Targets);
                if (next != null && next != _prey)
                {
                    _bearing = BearingFrom(next.Position);
                }

                _prey = next;
            }

            if (_prey == null)
            {
                _world.Airspace.Leave(this);
                Activity = FlyTo(_home) <= WorkDistance ? DroneActivity.Idle : DroneActivity.Flying;
                return;
            }

            Vector3 preyPosition = _prey.Position;
            float standoff = _definition.Range * StandoffFraction;
            _bearing = _world.Airspace.Settle(this, preyPosition, standoff, _bearing, _deltaTime);
            FlyTo(Above(DroneAirspace.On(preyPosition, standoff, _bearing)));
            float distance = FlatDistance(transform.position, preyPosition);
            bool fighting = distance <= _definition.Range;
            if (fighting)
            {
                Heading = Flat(preyPosition - transform.position);
            }

            Activity = fighting ? DroneActivity.Fighting : DroneActivity.Flying;

            if (distance <= _definition.Range && _cooldown <= 0f)
            {
                _cooldown = _definition.FireInterval / _modifiers.TempoMultiplier;
                _world.Projectiles.Fire(transform.position, _prey, _definition.Damage * _modifiers.OutputMultiplier, _definition.ProjectileSpeed, 0f, _definition.Targets, 1f, 0f, _definition.ProjectileStyle, _definition.Color, profile: _definition.Profile);
                Fired?.Invoke(preyPosition);
            }
        }

        // The side of the prey it is on now, so it flies straight to the near side of the ring.
        private float BearingFrom(Vector3 prey)
        {
            float dx = transform.position.x - prey.x;
            float dz = transform.position.z - prey.z;
            return dx * dx + dz * dz > 0.0001f ? Mathf.Atan2(dz, dx) : _bearing;
        }

        private void LeaveAirspace()
        {
            _world.Airspace.Leave(this);
            _world.Airspace.LeavePlace(this);
        }

        // The closest node, or -1 on a level without ore.
        private int NearestNode()
        {
            Vector3[] nodes = _world.ResourceNodes;
            int best = -1;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < nodes.Length; i++)
            {
                Vector3 d = nodes[i] - _home;
                d.y = 0f;
                float sqr = d.sqrMagnitude + (float)_world.OreDraws.NextDouble() * NodeJitter;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = i;
                }
            }

            return best;
        }

        // Moves towards a point and returns the distance that is left on the ground plane.
        private float FlyTo(Vector3 destination)
        {
            Vector3 toTarget = destination - transform.position;
            float distance = toTarget.magnitude;
            float step = _speed * _deltaTime;
            if (distance > 0.001f)
            {
                Heading = Flat(toTarget);
            }

            transform.position = distance <= step ? destination : transform.position + toTarget / distance * step;
            return FlatDistance(transform.position, destination);
        }

        private static Vector3 Above(Vector3 point) => new Vector3(point.x, Altitude, point.z);

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private Vector3 Flat(Vector3 direction)
        {
            direction.y = 0f;
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : Heading;
        }

        private void OnDied()
        {
            if (_definition.Kind == DroneKind.Repair)
            {
                _world.Repairs.Release(this, _repairTarget);
            }

            _world.Airspace.Leave(this);
            WorkPoint = null;
            _repairTarget = null;
            _prey = null;
            _recharging = true;
            _rechargeUntil = Time.time + _definition.RechargeSeconds;
            Activity = DroneActivity.Recharging;
            Downed?.Invoke(this);
        }
    }
}
