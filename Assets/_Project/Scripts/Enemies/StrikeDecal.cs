namespace Game.Enemies
{
    /// <summary>Round 88r: what a strike leaves on or under the thing it hit (view only).</summary>
    public enum StrikeDecal
    {
        None = 0,

        /// <summary>A cracked blotch on the ground that glows and cools.</summary>
        Scorch = 1,

        /// <summary>A star of sharp slivers on the ground.</summary>
        Star = 2,

        /// <summary>Three gouges, drawn on the target itself, square to the camera.</summary>
        Claw = 3,

        /// <summary>A wet pool on the ground that shrinks away.</summary>
        Pool = 4,
    }
}
