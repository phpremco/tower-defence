namespace Game.Levels
{
    /// <summary>How a boss really comes onto the field, as the player is told it (<see cref="BossApproach"/>).</summary>
    public enum BossWayIn
    {
        /// <summary>Over the road its wave sends it down (walking in).</summary>
        Road = 0,

        /// <summary>Up out of a pool: lava, water, ice, a bog or quicksand.</summary>
        Pool = 1,

        /// <summary>Out of the ground away from the roads.</summary>
        Ground = 2,

        /// <summary>Out of the ground on its own road, from a burrow.</summary>
        Burrow = 3,
    }
}
