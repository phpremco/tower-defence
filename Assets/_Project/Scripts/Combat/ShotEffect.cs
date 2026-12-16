namespace Game.Combat
{
    /// <summary>
    /// What a merged gun's shot does beside its damage (C3-F3): hit harder on a body the cold already grips (Shatter), and
    /// jump on to the creatures beside the one it struck (Arc Laser). Data of the tower, carried by the shot and read where
    /// it lands; <see cref="None"/> for every other weapon, whose hits stay exactly what they were.
    /// </summary>
    public readonly struct ShotEffect
    {
        public static readonly ShotEffect None = default;

        private readonly float _chilledFactor;

        /// <param name="chilledFactor">What a hit is multiplied by on a chilled creature; one or less changes nothing.</param>
        /// <param name="jumps">Most creatures the shot jumps on to after the one it struck.</param>
        /// <param name="jumpRadius">How far one jump reaches, in cells, from the creature it leaves.</param>
        /// <param name="jumpShare">What each jump keeps of the hit before it.</param>
        public ShotEffect(float chilledFactor, int jumps, float jumpRadius, float jumpShare)
        {
            _chilledFactor = chilledFactor;
            Jumps = jumpRadius > 0f && jumpShare > 0f ? jumps : 0;
            JumpRadius = jumpRadius;
            JumpShare = jumpShare;
        }

        public float ChilledFactor => _chilledFactor > 1f ? _chilledFactor : 1f;

        public int Jumps { get; }

        public float JumpRadius { get; }

        public float JumpShare { get; }

        /// <summary>True when the hit breaks this target: it is chilled, and the shot is worth more on a chilled body.</summary>
        public bool Breaks(ITargetable target) => _chilledFactor > 1f && target is IChillable body && body.IsChilled;

        /// <summary>What a hit on this target is multiplied by.</summary>
        public float FactorOn(ITargetable target) => Breaks(target) ? _chilledFactor : 1f;
    }
}
