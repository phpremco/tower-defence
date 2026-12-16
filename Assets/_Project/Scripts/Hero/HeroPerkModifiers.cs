using System.Collections.Generic;

namespace Game.Hero
{
    /// <summary>What the hero's unlocked perks change, multiplied together; built once when the level starts.</summary>
    public readonly struct HeroPerkModifiers
    {
        // The line of fire of a shot that passes through no one; read only once a perk widens the shot.
        private const float NoPierceHalfWidth = 0.5f;

        public static readonly HeroPerkModifiers None = new HeroPerkModifiers(1f, 1f);

        public HeroPerkModifiers(float rangedIntervalMultiplier, float reloadMultiplier, int meleeTargets = 1, float meleeReachMultiplier = 1f, float extraTargetShare = 1f,
            int rangedTargets = 1, float rangedExtraShare = 1f, float pierceHalfWidth = NoPierceHalfWidth, float rangedArmourShare = 0f,
            int arcTargets = 0, float arcRadius = 0f, float arcShare = 0f)
        {
            RangedIntervalMultiplier = rangedIntervalMultiplier;
            ReloadMultiplier = reloadMultiplier;
            MeleeTargets = meleeTargets;
            MeleeReachMultiplier = meleeReachMultiplier;
            ExtraTargetShare = extraTargetShare;
            RangedTargets = rangedTargets;
            RangedExtraShare = rangedExtraShare;
            PierceHalfWidth = pierceHalfWidth;
            RangedArmourShare = rangedArmourShare;
            ArcTargets = arcRadius > 0f && arcShare > 0f ? arcTargets : 0;
            ArcRadius = arcRadius;
            ArcShare = arcShare;
        }

        /// <summary>Creatures the charge of a cut jumps on to (Arc Blade); zero without such a perk.</summary>
        public int ArcTargets { get; }

        /// <summary>How far one jump reaches from the creature it leaves.</summary>
        public float ArcRadius { get; }

        /// <summary>The share of the blade's damage every creature the charge jumps to takes.</summary>
        public float ArcShare { get; }

        /// <summary>Creatures one cut of the blade hits; one without a perk that widens it.</summary>
        public int MeleeTargets { get; }

        /// <summary>Scales the reach of the blade.</summary>
        public float MeleeReachMultiplier { get; }

        /// <summary>The share of the blade's damage every creature after the first takes from one cut.</summary>
        public float ExtraTargetShare { get; }

        /// <summary>Creatures one pistol shot hits (Crysium Rounds); one without a perk that lets it pass through.</summary>
        public int RangedTargets { get; }

        /// <summary>The share of the pistol's damage every creature behind the first takes from one shot.</summary>
        public float RangedExtraShare { get; }

        /// <summary>Half the width of the shot's line of fire, for the creatures behind the first.</summary>
        public float PierceHalfWidth { get; }

        /// <summary>Share of a pistol hit that works on armour at least (Armor Piercing); zero without such a perk.</summary>
        public float RangedArmourShare { get; }

        /// <summary>Scales the time between two shots of the ranged weapon.</summary>
        public float RangedIntervalMultiplier { get; }

        /// <summary>Scales the time the ranged weapon needs to reload.</summary>
        public float ReloadMultiplier { get; }

        public static HeroPerkModifiers From(IEnumerable<HeroPerkDefinition> perks)
        {
            float interval = 1f;
            float reload = 1f;
            int targets = 1;
            float reach = 1f;
            float share = 1f;
            int shotTargets = 1;
            float shotShare = 1f;
            float shotWidth = NoPierceHalfWidth;
            float armourShare = 0f;
            int arcs = 0;
            float arcRadius = 0f;
            float arcShare = 0f;
            if (perks != null)
            {
                foreach (HeroPerkDefinition perk in perks)
                {
                    if (perk != null)
                    {
                        interval *= perk.RangedIntervalMultiplier;
                        reload *= perk.ReloadMultiplier;
                        reach *= perk.MeleeReachMultiplier;
                        armourShare = System.Math.Max(armourShare, perk.RangedArmourShare);
                        if (perk.ArcTargets > arcs)
                        {
                            arcs = perk.ArcTargets;
                            arcRadius = perk.ArcRadius;
                            arcShare = perk.ArcShare;
                        }

                        // The widest cut wins, with its own share for the creatures after the first.
                        if (perk.MeleeTargets > targets)
                        {
                            targets = perk.MeleeTargets;
                            share = perk.ExtraTargetShare;
                        }

                        // So does the shot that passes through the most, with its own share and line of fire.
                        if (perk.RangedTargets > shotTargets)
                        {
                            shotTargets = perk.RangedTargets;
                            shotShare = perk.RangedExtraShare;
                            shotWidth = perk.PierceHalfWidth;
                        }
                    }
                }
            }

            return new HeroPerkModifiers(interval, reload, targets, reach, share, shotTargets, shotShare, shotWidth, armourShare, arcs, arcRadius, arcShare);
        }

        /// <summary>Seconds per shot of a gun over a whole magazine and its reload: what its damage per second follows.</summary>
        public static float EffectiveInterval(float interval, int magazine, float reloadSeconds)
        {
            return magazine > 0 ? (magazine * interval + reloadSeconds) / magazine : interval;
        }
    }
}
