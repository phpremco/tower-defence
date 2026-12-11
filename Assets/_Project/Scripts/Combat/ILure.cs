namespace Game.Combat
{
    /// <summary>
    /// Something the player set out to be bitten (the Decoy Beacon, C2-F4): walkers that come within its radius leave
    /// the road, walk up to it and bite it as they bite a gate, until it is gone. It bars nothing and is no gun, so
    /// it lives beside the structures in the <see cref="StructureRegistry"/> and not among them: no flyer strikes it,
    /// no boss volley finds it and no drone repairs it.
    /// </summary>
    public interface ILure : IStructure
    {
        /// <summary>How far from it a walker is drawn in, in world units.</summary>
        float LureRadius { get; }

        /// <summary>How near a walker comes before it stops and bites.</summary>
        float BiteDistance { get; }
    }
}
