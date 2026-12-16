namespace Game.Hero
{
    /// <summary>What a hero ability does when it is used. Values are only ever appended (Field Repair follows later).</summary>
    public enum HeroAbilityKind
    {
        /// <summary>A ring of force around the hero that hurts everything within its radius.</summary>
        Shockwave = 0,

        /// <summary>Gives the guarded gate (or the base) back a share of its health.</summary>
        GateRepair = 1,

        /// <summary>
        /// Gate Repair's upgrade (S5): the guarded gate and every standing gun and base turret near the hero get a share
        /// of their health back at once. It never raises a wreck.
        /// </summary>
        FieldRepair = 2,

        /// <summary>
        /// C2-F5b: held on the button of the ability that lists it (<see cref="HeroAbilityDefinition.Held"/>), the blade
        /// charges, and on release one heavy cut strikes every ground creature in an arc before the hero; the longer the
        /// charge, the harder (<see cref="ChargedSlash"/>).
        /// </summary>
        ChargedSlash = 3,

        /// <summary>
        /// C2-F5c: no button of its own. Named by the hero (<see cref="HeroDefinition.Dash"/>), it makes the next jetpack
        /// flight to another post a dash: faster by its <see cref="HeroAbilityDefinition.SpeedMultiplier"/> and without the
        /// take-off on the spot. Then it cools down, and the flights after it are ordinary until it is ready again.
        /// </summary>
        Dash = 4,

        /// <summary>
        /// C3-F8: every standing gun and base turret near the hero fires faster for some seconds
        /// (<see cref="Hero.Overclock"/>).
        /// </summary>
        Overclock = 5,
    }
}
