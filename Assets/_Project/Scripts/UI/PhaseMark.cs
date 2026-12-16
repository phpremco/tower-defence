namespace Game.UI
{
    /// <summary>
    /// Where a boss's phase mark stands on its two rows (armour over body). A phase starts at a share of the whole bar, and
    /// the armour goes before the body, so the mark lies on the row that share has reached by then. Pure logic.
    /// </summary>
    public static class PhaseMark
    {
        /// <param name="startsAt">Share of the whole bar, armour and body together, at which the phase starts.</param>
        /// <param name="at">Where on its row the mark stands, from 0 to 1.</param>
        /// <returns>True when the mark belongs on the armour row, false for the body row.</returns>
        public static bool Place(float startsAt, float body, float armour, out float at)
        {
            float left = startsAt * (body + armour);
            bool onArmour = left > body && armour > 0f;
            at = onArmour ? (left - body) / armour : left / body;
            return onArmour;
        }
    }
}
