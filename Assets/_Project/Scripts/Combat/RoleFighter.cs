using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// One creature of a reference fight (the role matrix, the stream duel): a body on the game's own <see cref="Health"/>
    /// with the game's own <see cref="Afflictions"/>, so a film's pulses, the heal block and a regrower's knitting are
    /// played by the classes the game plays them with and not by a second copy of their arithmetic. It is a target like
    /// any other to <see cref="Hits.Deal"/>: the weapon's layer share, family factor and armour rule are taken there.
    /// It walks nowhere and shows nothing; who plays the fight moves it.
    /// </summary>
    public sealed class RoleFighter : ITargetable, ISourcedTarget, IFamilyMember, IConditionable, IChillable, IHuddled
    {
        private readonly Afflictions _afflictions = new Afflictions();

        /// <param name="regrowShare">Share of its maximum body it regrows a second once left alone; zero for most.</param>
        /// <param name="pulseSeconds">Seconds between two pulses of a film (the combat rules).</param>
        /// <param name="conditionedHealFactor">What healing is worth on it under a film (the combat rules, or its own).</param>
        /// <param name="filmDamageFactor">What a film's damage is worth on it: the combat rules' factor on a boss; zero or less is in full.</param>
        public RoleFighter(float body, float armour, TargetLayers layer, CreatureFamily family, float regrowShare, float regrowDelay, float pulseSeconds, float conditionedHealFactor, float filmDamageFactor = 1f)
        {
            Health = new Health(body, armour);
            Layer = layer;
            Family = family;
            _afflictions.Reset(regrowShare, regrowDelay, pulseSeconds, conditionedHealFactor);
            _afflictions.FilmDamageFactor = filmDamageFactor > 0f ? filmDamageFactor : 1f;
        }

        public Health Health { get; }

        public TargetLayers Layer { get; }

        public CreatureFamily Family { get; }

        /// <summary>Share of a blast that lands on it: who plays the fight knows who stands around it and sets it before the blast.</summary>
        public float BlastShare { get; set; } = 1f;

        public Vector3 Position => Vector3.zero;

        public float DistanceToGoal => 0f;

        public bool IsAlive => !Health.IsDead;

        public bool IsConditioned => _afflictions.IsConditioned;

        public bool IsChilled => _afflictions.IsChilled;

        public void NoteChill(float seconds) => _afflictions.NoteChill(seconds);

        /// <summary>
        /// Bar (body plus armour) every hit and every pulse took off it so far, as the stream duel credits a hit
        /// (<see cref="Health.WorthOnBar"/>): a slug that bypasses armour is credited the plate that falls with the body.
        /// </summary>
        public float BarTaken { get; private set; }

        public void TakeDamage(float amount) => TakeDamageFrom(amount, null, false);

        public void TakeDamageFrom(float amount, object source, bool splash, float armourFactor = 1f) => Land(amount, armourFactor);

        /// <summary>One hit, landed as the creature takes it, and the bar it took off (zero on the dead).</summary>
        public float Land(float amount, float armourFactor)
        {
            if (Health.IsDead)
            {
                return 0f;
            }

            // As the creature does it (Enemy.TakeDamageFrom): the hit is noted first, so it holds the regrowth off.
            _afflictions.NoteHit();
            float worth = Health.WorthOnBar(Health.TakeDamage(amount, armourFactor), armourFactor);
            BarTaken += worth;
            return worth;
        }

        public void ApplySlow(float speedFactor, float seconds)
        {
        }

        public void ApplyCondition(Condition condition, object source)
        {
            if (!Health.IsDead)
            {
                _afflictions.ApplyCondition(condition, source, Health);
            }
        }

        /// <summary>A stretch of the fight's clock: the film lands the pulses that are due, a chill wears off and a body left alone grows back.</summary>
        public void Tick(float seconds)
        {
            _afflictions.ConsumeSlow(seconds);
            _afflictions.Tick(seconds, Health, this);
        }
    }
}
