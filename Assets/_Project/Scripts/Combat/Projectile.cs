using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Homing projectile. Deals direct damage, or splash damage when the radius is above zero. It knows its style
    /// and colour only to pass them on to its view and the impact effect; it never looks at them itself.
    /// </summary>
    public sealed class Projectile : MonoBehaviour
    {
        private const float HitDistance = 0.15f;

        private readonly List<ITargetable> _splashTargetList = new List<ITargetable>();

        private TargetRegistry _registry;
        private Action<Projectile> _release;
        private ITargetable _target;
        private Vector3 _lastTargetPosition;
        private float _damage;
        private float _speed;
        private float _splashRadius;
        private TargetLayers _mask;
        private float _slowFactor = 1f;
        private float _slowSeconds;
        private float _startDistance;
        private float _fuseRadius;
        private Vector3 _impactPoint;
        private object _source;
        private DamageProfile _profile = DamageProfile.Full;

        // What a merged gun's shot does beside its damage; ShotEffect.None for every other weapon.
        private ShotEffect _effect;

        // The creatures this shot has struck, and where, while it jumps on.
        private readonly List<ITargetable> _struck = new List<ITargetable>();
        private readonly List<Vector3> _jumpPoints = new List<Vector3>();

        // The film the shot leaves on what it hits (the Acid Sprayer); Condition.None for every other weapon.
        private Condition _condition;

        /// <summary>Raised when the projectile leaves the barrel, so the view can dress it.</summary>
        public event Action<Projectile> Launched;

        /// <summary>Raised when the projectile lands: world position, splash radius (zero for single target) and colour.</summary>
        public event Action<Vector3, float, Color, ProjectileStyle> Impacted;

        /// <summary>Raised before <see cref="Impacted"/> when the shot ran on to other creatures: where it struck, in order, the first creature included.</summary>
        public event Action<IReadOnlyList<Vector3>, Color> Jumped;

        /// <summary>Raised when the shot broke a chilled creature (the Shatter), with where.</summary>
        public event Action<Vector3, Color> Broke;

        public ProjectileStyle Style { get; private set; }

        public Color Color { get; private set; }

        /// <summary>Where the shot left from.</summary>
        public Vector3 Origin { get; private set; }

        /// <summary>Where the shot is heading right now.</summary>
        public Vector3 Destination => _lastTargetPosition;

        /// <summary>How far along the flight the shot is, from zero at the muzzle to one at the target.</summary>
        public float Progress
        {
            get
            {
                float remaining = (_lastTargetPosition - transform.position).magnitude;
                return _startDistance > 0.0001f ? Mathf.Clamp01(1f - remaining / _startDistance) : 1f;
            }
        }

        private TargetLayers _aimedLayer;

        // A guided shot whose creature died in flight turns to the nearest live creature of the same layer this close to where
        // it was heading; zero never turns. The tower's data sets it (TowerDefinition.RetargetRadius: missiles turn, bullets,
        // shells and instant beams do not).
        private float _retargetRadius;

        // False for a shell fired at the spot its creature stood on: it flies its time and bursts there, so a fast runner can be
        // out of the blast by then while a queue or a pack is not (TowerDefinition.Homing, round 21a3).
        private bool _homing = true;

        // Most creatures one blast hurts, the nearest to the impact first; zero hurts everything in the radius (TowerDefinition.SplashTargetsAt, the cap at the firing tower's level).
        private int _splashTargets;

        public void Launch(
            Vector3 from,
            ITargetable target,
            float damage,
            float speed,
            float splashRadius,
            TargetLayers mask,
            TargetRegistry registry,
            Action<Projectile> release,
            float slowFactor,
            float slowSeconds,
            ProjectileStyle style,
            Color color,
            float fuseRadius = 0f,
            object source = null,
            float retargetRadius = 0f,
            bool homing = true,
            int splashTargets = 0,
            DamageProfile? profile = null,
            Condition condition = default,
            ShotEffect effect = default)
        {
            _condition = condition;
            _effect = effect;
            transform.position = from;
            _source = source;
            Origin = from;
            _target = target;
            _lastTargetPosition = target.Position;
            _aimedLayer = target.Layer;
            _retargetRadius = retargetRadius;
            _homing = homing;
            _splashTargets = splashTargets;
            _profile = profile ?? DamageProfile.Full;
            _startDistance = (_lastTargetPosition - from).magnitude;
            _damage = damage;
            _speed = speed;
            _splashRadius = splashRadius;
            _mask = mask;
            _registry = registry;
            _release = release;
            _slowFactor = slowFactor;
            _fuseRadius = fuseRadius;
            _slowSeconds = slowSeconds;
            Style = style;
            Color = color;
            Launched?.Invoke(this);
        }

        private void Update()
        {
            if (_homing && _retargetRadius > 0f && _target != null && !_target.IsAlive)
            {
                Retarget();
            }

            if (_homing && _target != null && _target.IsAlive)
            {
                _lastTargetPosition = _target.Position;
            }

            Vector3 toTarget = _lastTargetPosition - transform.position;
            float step = _speed * Time.deltaTime;

            // A fused shell bursts where it is, near the flyer; any other shot lands on its target.
            if (_fuseRadius > 0f)
            {
                if (ProximityFuse.ShouldBurst(transform.position, _lastTargetPosition, _fuseRadius, Mathf.Max(step, HitDistance)))
                {
                    _impactPoint = ProximityFuse.BurstPoint(transform.position, _lastTargetPosition, _fuseRadius);
                    Impact();
                    return;
                }
            }
            else if (toTarget.magnitude <= Mathf.Max(step, HitDistance))
            {
                _impactPoint = _lastTargetPosition;
                Impact();
                return;
            }

            transform.position += toTarget.normalized * step;
        }

        private void Retarget()
        {
            _registry.FindInRadius(_lastTargetPosition, _retargetRadius, _mask, _splashTargetList);
            ITargetable nearest = null;
            float best = float.MaxValue;
            for (int i = 0; i < _splashTargetList.Count; i++)
            {
                ITargetable candidate = _splashTargetList[i];
                float distance = (candidate.Position - _lastTargetPosition).sqrMagnitude;
                if (candidate.Layer == _aimedLayer && !_registry.IsConcealed(candidate) && distance < best)
                {
                    best = distance;
                    nearest = candidate;
                }
            }

            _target = nearest;
        }

        private void Impact()
        {
            if (_splashRadius > 0f)
            {
                _registry.FindInRadius(_impactPoint, _splashRadius, _mask, _splashTargetList);
                CapSplash();
                for (int i = 0; i < _splashTargetList.Count; i++)
                {
                    Deal(_splashTargetList[i], true);
                    Hits.Chill(_splashTargetList[i], _slowFactor, _slowSeconds, _profile);
                }
            }
            else if (_target != null && _target.IsAlive)
            {
                Deal(_target, false);
                Hits.Chill(_target, _slowFactor, _slowSeconds, _profile);
                Jump();
            }

            Impacted?.Invoke(_impactPoint, _splashRadius, Color, Style);
            _target = null;
            _source = null;
            _release(this);
        }

        // The shot runs on from the creature it struck: each jump takes the nearest living creature within reach of the last
        // one that this shot has not struck yet, at its share of the hit before. It runs on from a body it killed as well.
        private void Jump()
        {
            if (_effect.Jumps <= 0)
            {
                return;
            }

            _struck.Clear();
            _jumpPoints.Clear();
            _struck.Add(_target);
            _jumpPoints.Add(_impactPoint);
            float damage = _damage;
            Vector3 at = _impactPoint;
            for (int jump = 0; jump < _effect.Jumps; jump++)
            {
                ITargetable next = NearestUnstruck(at);
                if (next == null)
                {
                    break;
                }

                damage *= _effect.JumpShare;
                at = next.Position;
                _struck.Add(next);
                _jumpPoints.Add(at);
                Hits.Deal(next, damage * _effect.FactorOn(next), _profile, _source, false);
            }

            _struck.Clear();
            if (_jumpPoints.Count > 1)
            {
                Jumped?.Invoke(_jumpPoints, Color);
            }
        }

        private ITargetable NearestUnstruck(Vector3 from)
        {
            _registry.FindInRadius(from, _effect.JumpRadius, _mask, _splashTargetList);
            ITargetable nearest = null;
            float best = float.MaxValue;
            for (int i = 0; i < _splashTargetList.Count; i++)
            {
                ITargetable candidate = _splashTargetList[i];
                float distance = (candidate.Position - from).sqrMagnitude;
                if (distance < best && candidate.IsAlive && !_registry.IsConcealed(candidate) && !_struck.Contains(candidate))
                {
                    best = distance;
                    nearest = candidate;
                }
            }

            return nearest;
        }

        // Keeps the nearest creatures to the impact up to the cap (a partial selection sort: the lists are short).
        private void CapSplash()
        {
            if (_splashTargets <= 0 || _splashTargetList.Count <= _splashTargets)
            {
                return;
            }

            for (int i = 0; i < _splashTargets; i++)
            {
                int nearest = i;
                float best = (_splashTargetList[i].Position - _impactPoint).sqrMagnitude;
                for (int j = i + 1; j < _splashTargetList.Count; j++)
                {
                    float distance = (_splashTargetList[j].Position - _impactPoint).sqrMagnitude;
                    if (distance < best)
                    {
                        best = distance;
                        nearest = j;
                    }
                }

                (_splashTargetList[i], _splashTargetList[nearest]) = (_splashTargetList[nearest], _splashTargetList[i]);
            }

            _splashTargetList.RemoveRange(_splashTargets, _splashTargetList.Count - _splashTargets);
        }

        private void Deal(ITargetable target, bool splash)
        {
            bool breaks = _effect.Breaks(target);
            Hits.Deal(target, breaks ? _damage * _effect.ChilledFactor : _damage, _profile, _source, splash);
            if (breaks)
            {
                Broke?.Invoke(target.Position, Color);
            }

            // The film is laid after the hit, on what survived it and can wear one.
            if (!_condition.IsNone && target.IsAlive && target is IConditionable film)
            {
                film.ApplyCondition(_condition, _source);
            }
        }
    }
}
