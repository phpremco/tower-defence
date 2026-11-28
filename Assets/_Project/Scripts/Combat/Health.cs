using System;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Hit points with events. Plain class so enemies, the base and towers can share it. An optional pool of armour sits
    /// in front of the hit points (Remco's design, round 24): while any armour is left, a hit works on the armour at the
    /// weapon's armour factor (a heavy shell at one or more strips it point for point, a light pulse at a fraction chips
    /// it slowly), and nothing reaches the body; the part of a hit the armour did not need carries on to the body in
    /// full. Once the armour is gone every weapon lands in full. A weapon that bypasses armour (S5, the Railgun's slug:
    /// <see cref="IgnoreArmour"/>) lands on the body at once and leaves the pool as it was. The balance model uses the
    /// same rule (<c>Game.Balance.ArmourMix</c>).
    /// </summary>
    public sealed class Health
    {
        /// <summary>
        /// The armour factor of a hit that goes through the plates without working on them (the combat rules'
        /// <c>DamageRule.BypassesArmour</c>, carried as <c>DamageProfile.BypassesArmour</c>): the whole hit lands on the
        /// body and the pool is untouched. It is the limit of a factor that needs nothing to get past a point of armour,
        /// but it is handled as its own rule, never by multiplying: a large factor would strip the pool, this leaves it.
        /// </summary>
        public const float IgnoreArmour = float.PositiveInfinity;

        /// <summary>True for the armour factor of a hit that bypasses the pool.</summary>
        public static bool Bypasses(float armourFactor) => float.IsPositiveInfinity(armourFactor);

        public Health(float max) : this(max, 0f)
        {
        }

        /// <param name="armor">Hit points of the armour pool; zero for creatures without one.</param>
        public Health(float max, float armor)
        {
            Max = Mathf.Max(1f, max);
            Current = Max;
            ArmorMax = Mathf.Max(0f, armor);
            Armor = ArmorMax;
        }

        public float Max { get; private set; }

        public float Current { get; private set; }

        public float ArmorMax { get; private set; }

        public float Armor { get; private set; }

        public bool IsDead => Current <= 0f;

        public float Fraction => Current / Max;

        /// <summary>
        /// Share of the whole bar still on, body and armour together, from 0 to 1: what the player sees shrink. A boss reads
        /// its phases on this (round 86): on the body alone a boss in armour kept its first phase until every plate was gone.
        /// </summary>
        public float BarFraction => (Current + Armor) / (Max + ArmorMax);

        /// <summary>Share of the armour still on, from 0 to 1; zero for creatures that never had any.</summary>
        public float ArmorFraction => ArmorMax > 0f ? Armor / ArmorMax : 0f;

        public bool HasArmor => Armor > 0f;

        /// <summary>
        /// What healing is worth on the owner (S5 3.4): one by default, the film's heal factor while a condition is on a
        /// creature (zero: nothing heals it). The one number <see cref="Heal"/> and <see cref="RestoreArmor"/> multiply
        /// by, so a creature's regrowth and a boss's regenerating powers all stop through it. <see cref="Extend"/> and
        /// <see cref="Refill"/> are not healing and ignore it. Nobody sets it on a tower, a gate, the hero or the base.
        /// </summary>
        public float HealFactor
        {
            get => _healFactor;
            set => _healFactor = Mathf.Max(0f, value);
        }

        private float _healFactor = 1f;

        public event Action<float> Changed;

        /// <summary>Raised with the armour left whenever a hit chips it or something restores it.</summary>
        public event Action<float> ArmorChanged;

        /// <summary>Raised once when a hit takes the last of the armour, for views that show it breaking.</summary>
        public event Action ArmorBroken;

        public event Action Died;

        /// <summary>Raises the maximum and gives the extra hit points to the owner, so an upgrade also heals by its size.</summary>
        public void Extend(float extraMax)
        {
            if (extraMax <= 0f || IsDead)
            {
                return;
            }

            Max += extraMax;
            Current += extraMax;
            Changed?.Invoke(Current);
        }

        /// <summary>Gives the owner a new maximum and fills it to that (a boss's shard that takes its share of the whole).</summary>
        public void Refill(float max)
        {
            if (max <= 0f || IsDead)
            {
                return;
            }

            Max = max;
            Current = max;
            Changed?.Invoke(Current);
        }

        /// <summary>
        /// Gives the owner a new body and a new armour pool, both full (a boss's shard that takes its share of the body and
        /// of the armour the giant had left).
        /// </summary>
        public void Refill(float max, float armor)
        {
            if (max <= 0f || IsDead)
            {
                return;
            }

            ArmorMax = Mathf.Max(0f, armor);
            Armor = ArmorMax;
            ArmorChanged?.Invoke(Armor);
            Refill(max);
        }

        /// <summary>
        /// Brings both pools down to these values where they are above them, never up (a giant whose pools follow those of
        /// its shards). Unlike a hit it takes from each pool directly: the armour does not stand in front of the body here.
        /// </summary>
        public void LowerTo(float current, float armor)
        {
            if (IsDead)
            {
                return;
            }

            if (armor < Armor)
            {
                bool had = Armor > 0f;
                Armor = Mathf.Max(0f, armor);
                ArmorChanged?.Invoke(Armor);
                if (had && Armor <= 0f)
                {
                    ArmorBroken?.Invoke();
                }
            }

            if (current < Current)
            {
                Current = Mathf.Max(0f, current);
                Changed?.Invoke(Current);
                if (IsDead)
                {
                    Died?.Invoke();
                }
            }
        }

        /// <summary>Restores health at the owner's <see cref="HealFactor"/>, never above the maximum.</summary>
        public void Heal(float amount)
        {
            amount *= _healFactor;
            if (amount <= 0f)
            {
                return;
            }

            Current = Mathf.Min(Max, Current + amount);
            Changed?.Invoke(Current);
        }

        /// <summary>Grows armour back at the owner's <see cref="HealFactor"/>, never above what the creature started with.</summary>
        public void RestoreArmor(float amount)
        {
            amount *= _healFactor;
            if (amount <= 0f || ArmorMax <= 0f || IsDead)
            {
                return;
            }

            Armor = Mathf.Min(ArmorMax, Armor + amount);
            ArmorChanged?.Invoke(Armor);
        }

        /// <summary>
        /// The share of a hit the armour takes before the body is reached: all of it while the armour can absorb the whole
        /// hit at the weapon's factor, less once the hit is bigger than what is left. Zero without armour.
        /// </summary>
        public static float ArmourShareOfHit(float hit, float armor, float armourFactor)
        {
            if (armor <= 0f || hit <= 0f || Bypasses(armourFactor))
            {
                return 0f;
            }

            // A weapon that cannot work on armour at all is swallowed whole while any is left.
            return armourFactor <= 0f ? 1f : Mathf.Min(1f, armor / (hit * armourFactor));
        }

        /// <summary>
        /// The size of the one hit that would kill it now, for a weapon that works on armour at this share: the body plus
        /// the armour at what it costs that weapon. Infinite while armour stands that the weapon cannot touch; the body
        /// alone for a weapon that bypasses armour.
        /// </summary>
        public float HitToKill(float armourFactor)
        {
            if (Armor <= 0f || Bypasses(armourFactor))
            {
                return Current;
            }

            return armourFactor <= 0f ? float.PositiveInfinity : Current + Armor / armourFactor;
        }

        /// <summary>
        /// What a hit was worth on the whole bar (body plus armour), from what <see cref="TakeDamage(float, float)"/>
        /// returned for it. For a weapon that works on the pool that is the points it took off. A hit that bypasses
        /// armour hurts the body alone, and the plate falls with the body: it is worth the bar by the share of the body
        /// it took, so a slug and a shell that each kill the same creature took the same bar off. The balance model
        /// credits a bypass by the same ratio (<c>Game.Balance.ArmourMix.ShareOf</c>); the stream duel reads this.
        /// </summary>
        public float WorthOnBar(float dealt, float armourFactor) =>
            Bypasses(armourFactor) && ArmorMax > 0f ? dealt * (Max + ArmorMax) / Max : dealt;

        /// <summary>A hit from a weapon that works on armour as well as it does on the body.</summary>
        public float TakeDamage(float amount) => TakeDamage(amount, 1f);

        /// <summary>
        /// One hit. Returns the points it took off the creature in all: armour chipped plus body hurt, which is what the
        /// damage of the hit was worth (a light pulse on armour is worth a fraction of itself).
        /// </summary>
        /// <param name="armourFactor">Share of the hit that works on armour; one for a heavy shell, under one for light fire, <see cref="IgnoreArmour"/> for a hit that goes through the plates onto the body.</param>
        public float TakeDamage(float amount, float armourFactor)
        {
            if (IsDead || amount <= 0f)
            {
                return 0f;
            }

            float dealt = 0f;
            // A hit that bypasses armour skips the pool whole: nothing is chipped and no armour event is raised.
            if (Armor > 0f && !Bypasses(armourFactor))
            {
                float share = ArmourShareOfHit(amount, Armor, armourFactor);
                float chipped = Mathf.Min(Armor, share * amount * armourFactor);
                Armor -= chipped;
                dealt += chipped;
                amount *= 1f - share;
                ArmorChanged?.Invoke(Armor);
                if (Armor <= 0f)
                {
                    Armor = 0f;
                    ArmorBroken?.Invoke();
                }
            }

            if (amount <= 0f)
            {
                return dealt;
            }

            float hurt = Mathf.Min(Current, amount);
            Current -= hurt;
            dealt += hurt;
            Changed?.Invoke(Current);

            if (IsDead)
            {
                Died?.Invoke();
            }

            return dealt;
        }
    }
}
