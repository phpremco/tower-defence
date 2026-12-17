namespace Game.Bosses
{
    /// <summary>
    /// The Frost Warden's pace in its finale (round F9): it walks faster as it weakens, from x1 at a full bar to its low pace
    /// at its exposed phase and flat below that, and below its march share the march factor comes on top. The rage of the
    /// broken gates multiplies on top of both (the signature does that). Zero numbers leave the pace at x1. Pure logic.
    /// </summary>
    public static class WardenPace
    {
        /// <summary>The pace by health alone.</summary>
        /// <param name="bar">Its bar, 1 full.</param>
        /// <param name="paceLow">The pace at the exposed bar and below; zero or less is off.</param>
        /// <param name="exposedBar">The bar where its exposed phase starts.</param>
        public static float ByHealth(float bar, float paceLow, float exposedBar)
        {
            if (paceLow <= 0f || exposedBar >= 1f)
            {
                return 1f;
            }

            if (bar <= exposedBar)
            {
                return paceLow;
            }

            float t = (1f - bar) / (1f - exposedBar);
            return 1f + (paceLow - 1f) * (t < 0f ? 0f : t);
        }

        /// <summary>The march factor: its march pace below its march share, else x1 (zero numbers are off).</summary>
        public static float March(float bar, float marchBelow, float marchPace) =>
            Marching(bar, marchBelow) && marchPace > 0f ? marchPace : 1f;

        /// <summary>True below its march share.</summary>
        public static bool Marching(float bar, float marchBelow) => marchBelow > 0f && bar <= marchBelow;

        /// <summary>Pace by health times the march factor (the rage comes on top).</summary>
        public static float Pace(float bar, float paceLow, float exposedBar, float marchBelow, float marchPace) =>
            ByHealth(bar, paceLow, exposedBar) * March(bar, marchBelow, marchPace);
    }
}
