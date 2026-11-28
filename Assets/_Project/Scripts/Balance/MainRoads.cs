using System;

namespace Game.Balance
{
    /// <summary>
    /// The main roads the front of a wave walks in on (round 82). A level that forks has two, a map of three fronts
    /// three (S5, <see cref="WaveScriptSpec.ExtraRoads"/>); the wave grammar picks a subset per wave and difficulty
    /// (<see cref="WaveGrammar.RoadsOn"/>) and a level may write its own (<see cref="RoadSpec"/>). A level with one
    /// road always uses <see cref="First"/>. A bit per road, in the order of the level's main ground paths.
    /// </summary>
    [Flags]
    public enum MainRoads
    {
        None = 0,
        First = 1,
        Second = 2,
        Both = First | Second,

        /// <summary>S5: the third road of a map of three fronts (the first of <see cref="WaveScriptSpec.ExtraRoads"/>).</summary>
        Third = 4,
        All = First | Second | Third,
    }
}
