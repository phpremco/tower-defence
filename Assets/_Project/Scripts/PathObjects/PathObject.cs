using System;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.PathObjects
{
    /// <summary>
    /// Runs one placed path object: waits and explodes (mine), slows (slow field), rolls along the road (roller) or
    /// calls walkers to bite it (decoy).
    /// Has no knowledge of how it looks.
    /// </summary>
    public sealed class PathObject : MonoBehaviour
    {
        private const float ArrivalDistance = 0.02f;
        private const float SlowRefreshSeconds = 0.3f;

        private readonly List<ITargetable> _buffer = new List<ITargetable>(32);

        private PathObjectDefinition _definition;
        private TargetRegistry _targets;
        private Vector3[] _road;
        private int _nextWaypoint;
        private float _age;
        private bool _finished;

        // A roller's drop, pacing and parking, and its gun (S5 3.6, the R.A.T.): plain classes, off for a roller without them.
        private readonly RollerDrive _drive = new RollerDrive();
        private readonly RollerGun _gun = new RollerGun();
        private readonly RollerRoad _line = new RollerRoad();

        // Road still ahead of a roller; measured on its first step, when it stands where it was placed.
        private float _toGoal = -1f;

        // A decoy's lure in the level's registry, and the seconds since its last pulse.
        private StructureRegistry _structures;
        private float _sincePulse;

        /// <summary>What the creatures bite of a decoy; null for every other kind.</summary>
        public DecoyLure Lure { get; private set; }

        /// <summary>Raised with position and radius every time a decoy's call pulses: only to be shown.</summary>
        public event Action<Vector3, float> Pulsed;

        /// <summary>Raised with its position once when a decoy is bitten to pieces (not when its time runs out).</summary>
        public event Action<Vector3> Destroyed;

        public PathObjectDefinition Definition => _definition;

        /// <summary>Raised with position and radius when a mine goes off.</summary>
        public event Action<Vector3, float> Triggered;

        /// <summary>Raised once when the object is used up, expires or reaches the end of the road.</summary>
        public event Action<PathObject> Finished;

        /// <summary>Raised once when a dropped roller is on the ground and starts to work (the carrier lets go).</summary>
        public event Action Deployed
        {
            add => _drive.Deployed += value;
            remove => _drive.Deployed -= value;
        }

        /// <summary>Raised once when a roller reaches the end of its road and stays there as a turret.</summary>
        public event Action Parked
        {
            add => _drive.Parked += value;
            remove => _drive.Parked -= value;
        }

        /// <summary>Raised once when a roller's escort time is spent: it stops keeping the leader's pace and drives through.</summary>
        public event Action EscortSpent
        {
            add => _drive.EscortSpent += value;
            remove => _drive.EscortSpent -= value;
        }

        /// <summary>Raised with the place of the creature a roller's gun just shot.</summary>
        public event Action<Vector3> Fired
        {
            add => _gun.Fired += value;
            remove => _gun.Fired -= value;
        }

        /// <summary>Raised with the place of each creature a roller rams, every step it touches it: only to be shown.</summary>
        public event Action<Vector3> Rammed;

        /// <summary>True while a roller is still being dropped: nothing waits on the view for it, the time is the logic's.</summary>
        public bool IsDropping => _drive.IsDropping;

        /// <summary>True while a roller stands at the end of its road as a turret.</summary>
        public bool IsParked => _drive.IsParked;

        /// <param name="road">Waypoints of the road a roller follows. Ignored by other kinds.</param>
        /// <param name="nextWaypoint">Index of the waypoint a roller heads for first.</param>
        /// <param name="structures">Where a decoy puts its lure. Ignored by other kinds.</param>
        public void Initialize(PathObjectDefinition definition, TargetRegistry targets, Vector3[] road, int nextWaypoint, StructureRegistry structures = null)
        {
            _definition = definition;
            if (definition.Kind == PathObjectKind.Decoy && structures != null)
            {
                _structures = structures;
                Lure = new DecoyLure(transform.position, definition);
                structures.AddLure(Lure);
                // The first pulse leaves with the first step: the call is seen the moment it stands.
                _sincePulse = definition.PulseSeconds;
            }

            _targets = targets;
            _road = road;
            _nextWaypoint = nextWaypoint;
            _toGoal = -1f;
            _line.Reset(road);
            _drive.Reset(definition.DropSeconds, definition.ParkSeconds, definition.PaceRange > 0f ? definition.EscortSeconds : 0f);
            _gun.Reset();
        }

        /// <summary>Advances the object by a time step. Update calls it with the frame time; tests call it directly.</summary>
        public void Step(float deltaTime)
        {
            if (_finished)
            {
                return;
            }

            _age += deltaTime;
            if (_definition.Lifetime > 0f && _age >= _definition.Lifetime)
            {
                Finish();
                return;
            }

            switch (_definition.Kind)
            {
                case PathObjectKind.Mine:
                    UpdateMine();
                    break;
                case PathObjectKind.SlowField:
                    UpdateSlowField();
                    break;
                case PathObjectKind.Roller:
                    UpdateRoller(deltaTime);
                    break;
                case PathObjectKind.Decoy:
                    UpdateDecoy(deltaTime);
                    break;
            }
        }

        // The creatures do the work (Enemy reads the lure from the registry); the decoy only notices it has been eaten
        // and shows its call.
        private void UpdateDecoy(float deltaTime)
        {
            if (Lure == null)
            {
                return;
            }

            if (!Lure.IsAlive)
            {
                Destroyed?.Invoke(transform.position);
                Finish();
                return;
            }

            if (_definition.PulseSeconds <= 0f)
            {
                return;
            }

            _sincePulse += deltaTime;
            if (_sincePulse >= _definition.PulseSeconds)
            {
                _sincePulse = 0f;
                Pulsed?.Invoke(transform.position, _definition.Radius);
            }
        }

        private void Update() => Step(Time.deltaTime);

        private void UpdateMine()
        {
            _targets.FindInRadius(transform.position, _definition.TriggerRadius, _definition.Targets, _buffer);
            if (_buffer.Count == 0)
            {
                return;
            }

            _targets.FindInRadius(transform.position, _definition.Radius, _definition.Targets, _buffer);
            for (int i = 0; i < _buffer.Count; i++)
            {
                Hit(_buffer[i], _definition.Damage);
            }

            Triggered?.Invoke(transform.position, _definition.Radius);
            Finish();
        }

        private void UpdateSlowField()
        {
            _targets.FindInRadius(transform.position, _definition.Radius, _definition.Targets, _buffer);
            for (int i = 0; i < _buffer.Count; i++)
            {
                _buffer[i].ApplySlow(_definition.SlowFactor, SlowRefreshSeconds);
            }
        }

        private void UpdateRoller(float deltaTime)
        {
            if (_toGoal < 0f)
            {
                _toGoal = RoadLeft();
            }

            float step = _drive.Advance(deltaTime, _definition.Speed, _toGoal, LeaderToGoal());
            if (_drive.IsDropping)
            {
                // Still in the carrier's claws: it does not move, ram or shoot.
                return;
            }

            Move(step);
            if (_nextWaypoint >= _road.Length)
            {
                _drive.Arrive();
            }

            if (_drive.IsExpired)
            {
                Finish();
                return;
            }

            _targets.FindInRadius(transform.position, _definition.Radius, _definition.Targets, _buffer);
            float damage = _definition.Damage * deltaTime;
            for (int i = 0; i < _buffer.Count; i++)
            {
                // Told before the hit: the last one kills, and the creature may be gone after it.
                if (_buffer[i].IsAlive)
                {
                    Rammed?.Invoke(_buffer[i].Position);
                }

                Hit(_buffer[i], damage);
            }

            if (_definition.HasGun)
            {
                _gun.Tick(deltaTime, transform.position, _targets, _definition.ShotDamage, _definition.ShotInterval, _definition.ShotRange, _definition.Targets, _definition.ShotProfile, _definition);
            }
        }

        // The road still ahead of the foremost creature within the pace range that walks the roller's own road, measured
        // on that road (a creature's own DistanceToGoal is the length of its own route, which may be another road). A
        // creature counts as on this road when the ram could touch it from the road: within the contact radius beside
        // it. A roller without a pace range, with its escort time spent, or one that stands parked has no leader.
        private float LeaderToGoal()
        {
            if (_definition.PaceRange <= 0f || _drive.EscortRemaining <= 0f || _drive.IsDropping || _drive.IsParked)
            {
                return RollerDrive.NoLeader;
            }

            _targets.FindInRadius(transform.position, _definition.PaceRange, _definition.Targets, _buffer);
            return _line.LeaderToGoal(_buffer, _definition.Radius);
        }

        private float RoadLeft()
        {
            float length = 0f;
            Vector3 from = transform.position;
            for (int i = _nextWaypoint; i < _road.Length; i++)
            {
                Vector3 leg = _road[i] - from;
                leg.y = 0f;
                length += leg.magnitude;
                from = _road[i];
            }

            return length;
        }

        private void Move(float remaining)
        {
            _toGoal = Mathf.Max(0f, _toGoal - remaining);
            while (remaining > 0f && _nextWaypoint < _road.Length)
            {
                Vector3 toTarget = _road[_nextWaypoint] - transform.position;
                toTarget.y = 0f;
                float distance = toTarget.magnitude;
                if (distance <= remaining + ArrivalDistance)
                {
                    transform.position = new Vector3(_road[_nextWaypoint].x, transform.position.y, _road[_nextWaypoint].z);
                    remaining -= distance;
                    _nextWaypoint++;
                    continue;
                }

                transform.position += toTarget / distance * remaining;
                remaining = 0f;
            }
        }

        // The blast or the roll is passed with its definition as the source, so a boss knows a lava ball burned it. Armour
        // takes it by the object's damage type: a mine's blast in full, a burn or a ram at their share (per tick or per hit
        // makes no difference: the pool is spent point for point).
        private void Hit(ITargetable target, float damage) => Hits.Deal(target, damage, _definition.Profile, _definition);

        private void Finish()
        {
            _finished = true;
            ReleaseLure();
            Finished?.Invoke(this);
        }

        // A decoy taken off the field any other way (the level ends) lets its walkers go too.
        private void OnDestroy() => ReleaseLure();

        private void ReleaseLure()
        {
            if (Lure != null && _structures != null)
            {
                Lure.Retire();
                _structures.RemoveLure(Lure);
                _structures = null;
            }
        }
    }
}
