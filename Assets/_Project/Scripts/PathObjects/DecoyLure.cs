using System;
using Game.Combat;
using UnityEngine;

namespace Game.PathObjects
{
    /// <summary>
    /// What the creatures see of a Decoy Beacon (C2-F4): a thing with health that calls walkers within its radius and
    /// takes their bites. Plain class; the <see cref="PathObject"/> that owns it puts it in the level's
    /// <see cref="StructureRegistry"/> as a lure and takes it out again when the beacon is spent.
    /// </summary>
    public sealed class DecoyLure : ILure
    {
        private readonly Health _health;
        private bool _retired;

        public DecoyLure(Vector3 position, PathObjectDefinition definition)
        {
            Position = position;
            LureRadius = definition.Radius;
            BiteDistance = definition.TriggerRadius;
            _health = new Health(definition.Health, 0f);
        }

        public Vector3 Position { get; }

        public float LureRadius { get; }

        public float BiteDistance { get; }

        public bool IsAlive => !_retired && !_health.IsDead;

        /// <summary>A lure bars no road: creatures come to it, it does not stand in their way.</summary>
        public bool BlocksGround => false;

        public bool IsBase => false;

        public float HealthFraction => _health.Fraction;

        /// <summary>Raised with the damage of every bite that landed, for the view.</summary>
        public event Action<float> Bitten;

        public void TakeDamage(float amount)
        {
            if (!IsAlive || amount <= 0f)
            {
                return;
            }

            // Taken first: with nobody listening the event's argument would never be worked out.
            float landed = _health.TakeDamage(amount);
            Bitten?.Invoke(landed);
        }

        /// <summary>Nothing repairs a beacon: it is set out to be eaten.</summary>
        public void Repair(float amount)
        {
        }

        /// <summary>Its time is up: it stops calling, whatever health it has left.</summary>
        public void Retire() => _retired = true;
    }
}
