namespace Game.Enemies
{
    /// <summary>
    /// How a creature's blow on a gun looks (round 88p; views read it, logic does not): what its body does over the
    /// wind-up and what reaches the gun when the blow lands.
    /// </summary>
    public enum StrikeStyle
    {
        /// <summary>Pulls back, holds, lunges at the gun.</summary>
        Lunge = 0,

        /// <summary>Rears up, comes down with its whole weight; a shock runs along the ground to the gun.</summary>
        Slam = 1,

        /// <summary>Coils, then whips a glob at the gun in an arc; it splats there.</summary>
        Lash = 2,

        /// <summary>Crouches and bristles, then shoots a splinter straight at the gun.</summary>
        Volley = 3,
    }
}
