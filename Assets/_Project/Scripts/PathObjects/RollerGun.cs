using System;
using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.PathObjects
{
    /// <summary>
    /// The gun on a roller (S5 3.6, the R.A.T.): on its own rhythm (<see cref="Cadence"/>, so the frame length does not
    /// change its fire) it shoots the creature nearest its goal within its range, an aimed hit through
    /// <see cref="Hits.Deal"/> credited to its definition. Plain class, no scene; <see cref="PathObject"/> ticks it
    /// while the roller drives and while it stands parked, never during the drop.
    /// </summary>
    public sealed class RollerGun
    {
        private float _cooldown;

        /// <summary>Raised with the place of the creature it just shot, for the view's tracer and the sound.</summary>
        public event Action<Vector3> Fired;

        /// <summary>A new roller: the first shot is free.</summary>
        public void Reset() => _cooldown = 0f;

        /// <summary>One step: fires every shot that is due at whatever is nearest its goal in range. Returns the shots fired.</summary>
        /// <param name="source">What the shots are credited to (the path object's definition, as its ram is).</param>
        public int Tick(float deltaTime, Vector3 position, TargetRegistry targets, float damage, float interval, float range, TargetLayers mask, DamageProfile profile, object source)
        {
            if (damage <= 0f || interval <= 0f || range <= 0f || targets == null)
            {
                return 0;
            }

            _cooldown -= deltaTime;
            int shots = 0;
            while (Cadence.Due(_cooldown, shots))
            {
                ITargetable target = targets.FindBest(position, range, mask);
                if (target == null)
                {
                    break;
                }

                Hits.Deal(target, damage, profile, source, false);
                Fired?.Invoke(target.Position);
                _cooldown = Cadence.Rearm(_cooldown, interval);
                shots++;
            }

            _cooldown = Cadence.Idle(_cooldown);
            return shots;
        }
    }
}
