using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// One front the sinkholes of a map add (C2-F6, <see cref="FrontLedger.SinkholeFronts"/>): the sinkholes whose
    /// creatures join the main road behind the same gates, and the gate that holds them.
    /// </summary>
    public sealed class SinkholeFront
    {
        /// <summary>Gates of the main road the creatures come up behind (one or more).</summary>
        public int GatesPassed;

        /// <summary>Gates of the main road still between them and the base.</summary>
        public int GatesAhead;

        /// <summary>The first of those gates: the front's own defence gate; null when none stands ahead.</summary>
        public Cell? Gate;

        /// <summary>The earliest cell of the main road's walk (by index) where the front's creatures join it.</summary>
        public int Join;

        /// <summary>The front's sinkholes, as indices into the list the fronts were made from.</summary>
        public readonly List<int> Sinkholes = new List<int>();
    }
}
