namespace Game.Enemies
{
    /// <summary>
    /// Round 88r: what a creature's attack is made of (views read it, logic does not). Its <see cref="StrikeStyle"/>
    /// says how the body moves; the theme says what leaves it, what flies and what is left on the thing it hit
    /// (<see cref="StrikeLook"/>).
    /// </summary>
    public enum StrikeTheme
    {
        /// <summary>Teeth, blades and spines: slash marks, a few sparks, chips of plating.</summary>
        Claw = 0,

        /// <summary>Lava: a glowing crack or a molten bomb, a splash of burning drops, a scorch that cools.</summary>
        Molten = 1,

        /// <summary>Raw charge: a forked arc that snaps to its target, crackling sparks, a burn star.</summary>
        Arc = 2,

        /// <summary>Acid, slime and venom: a dripping glob, a splat that clings, a pool that eats and steams.</summary>
        Acid = 3,

        /// <summary>Crystal: a faceted shard, a burst of bright splinters, a star of slivers on the ground.</summary>
        Crystal = 4,

        /// <summary>Fire: a ball of flame with a tail of embers, a lick of flame and smoke.</summary>
        Ember = 5,

        /// <summary>Ice: a pale shard with a violet rim, a puff of frost, a rime star.</summary>
        Frost = 6,

        /// <summary>Spores: a seed pod that trails dust and bursts into a drifting cloud.</summary>
        Spore = 7,

        /// <summary>Sand and grit: a blast of grains and a cloud of dust.</summary>
        Dust = 8,
    }
}
