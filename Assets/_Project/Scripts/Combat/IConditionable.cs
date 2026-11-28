namespace Game.Combat
{
    /// <summary>
    /// A target a film can cling to (S5 3.4). A side interface, like <see cref="ISourcedTarget"/> and
    /// <see cref="IFamilyMember"/>: a projectile asks for it where it lands and a sprayer where it aims, and
    /// <see cref="ITargetable"/> and its fakes stay as they are. A gate, the hero and a test fixture do not offer it.
    /// </summary>
    public interface IConditionable
    {
        /// <summary>True while a film is on it: it takes its pulses and nothing heals it.</summary>
        bool IsConditioned { get; }

        /// <summary>
        /// Lays the film on, or renews it: the strongest on this body wins and the timer starts again; films never stack.
        /// </summary>
        /// <param name="source">What laid it (a tower), credited with the film's damage and the kill; or null.</param>
        void ApplyCondition(Condition condition, object source);
    }
}
