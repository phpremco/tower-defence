namespace Game.Balance
{
    /// <summary>
    /// How many cold towers (the Cryo) a player stands against fire walkers (C2-F3). Fire shrugs off the Lava Ball and outruns
    /// the shells, and the Cryo is its named counter (cold bites fire: a deeper chill, <c>CombatRules</c>), so a player who
    /// sees fire walkers on the field or in the next wave's preview puts one Cryo where the guns are, and a second once a
    /// wave brings a whole file of them. The probe bots read this rule, as they read the flyer and splash habits.
    /// </summary>
    public static class ColdCounter
    {
        /// <summary>
        /// Fire walkers in sight that one Cryo is sized for. A Cryo chills what passes it one at a time, and a file longer
        /// than this walks out of its reach before the first of them is dead (a Slagstrider troop wave on C2 is about this long).
        /// </summary>
        public const int FireWalkersPerCold = 10;

        /// <summary>The cold towers wanted with this many fire walkers in sight: none without fire, then one per file.</summary>
        public static int Wanted(int fireInSight) => fireInSight <= 0 ? 0 : 1 + (fireInSight - 1) / FireWalkersPerCold;

        /// <summary>True when the player should stand another cold tower now.</summary>
        public static bool WantsAnother(int fireInSight, int coldStanding) => coldStanding < Wanted(fireInSight);
    }
}
