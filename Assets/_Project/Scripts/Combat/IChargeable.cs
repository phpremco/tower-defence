using Game.Core;

namespace Game.Combat
{
    /// <summary>
    /// A structure a burst of charge acts on (S5: a lightning strike beside it): it falls silent for a while, or, when
    /// its own damage is made of that charge, fires faster. A side interface: <see cref="IStructure"/> and its fakes
    /// are untouched.
    /// </summary>
    public interface IChargeable
    {
        /// <summary>What its damage is made of; a strike asks it to know a gun that feeds on charge.</summary>
        DamageType DamageType { get; }

        /// <summary>Fires nothing for this long; the longest silence wins.</summary>
        void Jam(float seconds);

        /// <summary>Fires this much faster for this long; the strongest and the longest win.</summary>
        void Overcharge(float rate, float seconds);
    }
}
