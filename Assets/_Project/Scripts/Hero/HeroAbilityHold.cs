namespace Game.Hero
{
    /// <summary>
    /// One press of an ability button whose slot holds a Charged Slash (C2-F5b), as plain C#: a press that ends before
    /// the hold time is a tap (the slot's own ability, on release), a press held past it starts the charge, and its
    /// release lets the blow fall. The caller feeds it whether the button is still down and the game time that passed.
    /// </summary>
    public sealed class HeroAbilityHold
    {
        /// <summary>No press is being followed.</summary>
        public const int NoSlot = -1;

        /// <summary>The slot whose button is followed, or <see cref="NoSlot"/>.</summary>
        public int Slot { get; private set; } = NoSlot;

        /// <summary>Seconds the button has been held.</summary>
        public float Held { get; private set; }

        /// <summary>True once the press has turned into a charge.</summary>
        public bool Charging { get; private set; }

        public bool Active => Slot != NoSlot;

        /// <summary>A press of the slot's button begins; a press while another is followed is ignored.</summary>
        public void Press(int slot)
        {
            if (Active)
            {
                return;
            }

            Slot = slot;
            Held = 0f;
            Charging = false;
        }

        /// <summary>
        /// Follows the press one step: whether the button is still down and the seconds since the last step. Returns
        /// what the press became on this step; once it is a tap or a release, nothing is followed any more.
        /// </summary>
        public HeroAbilityHoldStep Step(bool down, float seconds, float holdSeconds)
        {
            if (!Active)
            {
                return HeroAbilityHoldStep.None;
            }

            if (!down)
            {
                HeroAbilityHoldStep ended = Charging ? HeroAbilityHoldStep.Release : HeroAbilityHoldStep.Tap;
                Cancel();
                return ended;
            }

            Held += seconds;
            if (!Charging && Held >= holdSeconds)
            {
                Charging = true;
                return HeroAbilityHoldStep.StartCharge;
            }

            return HeroAbilityHoldStep.None;
        }

        /// <summary>Stops following the press without a result.</summary>
        public void Cancel()
        {
            Slot = NoSlot;
            Held = 0f;
            Charging = false;
        }
    }
}
