namespace Game.Combat
{
    /// <summary>
    /// The state of one creature's clear ice (C3-F7, <see cref="SealSpec"/>): it holds until fire meets cold, and then it is
    /// gone for the rest of that life. No look and no scene, so the rule is tested on its own.
    /// </summary>
    public sealed class SealedIce
    {
        private SealSpec _spec;

        /// <summary>True while the ice is whole.</summary>
        public bool Holds { get; private set; }

        /// <summary>Share of a hit that comes through now.</summary>
        public float DamageShare => Holds ? _spec.DamageShare : 1f;

        /// <summary>A new life: sealed again, or never sealed for a kind without the ice.</summary>
        public void Reset(SealSpec spec)
        {
            _spec = spec;
            Holds = spec.Seals;
        }

        /// <summary>How long a cold hit of this many seconds counts as a chill.</summary>
        public float ChillSeconds(float seconds) => Holds && _spec.ChillFactor > 1f ? seconds * _spec.ChillFactor : seconds;

        /// <summary>A hit from this source landed: true when it breaks the ice, which takes fire on a chilled body.</summary>
        public bool Crack(object source, bool chilled)
        {
            if (!Holds || !chilled || !(source is IBurningSource burning) || !burning.Burns)
            {
                return false;
            }

            Holds = false;
            return true;
        }
    }
}
