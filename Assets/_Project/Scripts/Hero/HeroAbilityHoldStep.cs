namespace Game.Hero
{
    /// <summary>What a followed press of an ability button became on one step (<see cref="HeroAbilityHold.Step"/>).</summary>
    public enum HeroAbilityHoldStep
    {
        /// <summary>Nothing changed: still held, or nothing is followed.</summary>
        None = 0,

        /// <summary>Released before the hold time: the slot's own ability.</summary>
        Tap = 1,

        /// <summary>Held past the hold time: the charge starts.</summary>
        StartCharge = 2,

        /// <summary>Released while charging: the blow falls.</summary>
        Release = 3,
    }
}
