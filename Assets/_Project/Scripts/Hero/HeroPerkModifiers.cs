using System.Collections.Generic;

namespace Game.Hero
{
    /// <summary>What the hero's unlocked perks change, multiplied together; built once when the level starts.</summary>
    public readonly struct HeroPerkModifiers
    {
        public static readonly HeroPerkModifiers None = new HeroPerkModifiers(1f, 1f);

        public HeroPerkModifiers(float rangedIntervalMultiplier, float reloadMultiplier, int meleeTargets = 1, float meleeReachMultiplier = 1f, float extraTargetShare = 1f)
        {
            RangedIntervalMultiplier = rangedIntervalMultiplier;
            ReloadMultiplier = reloadMultiplier;
            MeleeTargets = meleeTargets;
            MeleeReachMultiplier = meleeReachMultiplier;
            ExtraTargetShare = extraTargetShare;
        }

        /// <summary>Creatures one cut of the blade hits; one without a perk that widens it.</summary>
        public int MeleeTargets { get; }

        /// <summary>Scales the reach of the blade.</summary>
        public float MeleeReachMultiplier { get; }

        /// <summary>The share of the blade's damage every creature after the first takes from one cut.</summary>
        public float ExtraTargetShare { get; }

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
            if (perks != null)
            {
                foreach (HeroPerkDefinition perk in perks)
                {
                    if (perk != null)
                    {
                        interval *= perk.RangedIntervalMultiplier;
                        reload *= perk.ReloadMultiplier;
                        reach *= perk.MeleeReachMultiplier;
                        // The widest cut wins, with its own share for the creatures after the first.
                        if (perk.MeleeTargets > targets)
                        {
                            targets = perk.MeleeTargets;
                            share = perk.ExtraTargetShare;
                        }
                    }
                }
            }

            return new HeroPerkModifiers(interval, reload, targets, reach, share);
        }

        /// <summary>Seconds per shot of a gun over a whole magazine and its reload: what its damage per second follows.</summary>
        public static float EffectiveInterval(float interval, int magazine, float reloadSeconds)
        {
            return magazine > 0 ? (magazine * interval + reloadSeconds) / magazine : interval;
        }
    }
}
