using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>One combination a level offers this player (C3-F10): two guns on neighbouring cells become one, for a price.</summary>
    public sealed class MergeStats
    {
        /// <summary>The neighbours in the order the game looks for a partner (PlacementController).</summary>
        private static readonly Cell[] Steps = { new Cell(0, 1), new Cell(0, -1), new Cell(-1, 0), new Cell(1, 0) };

        /// <summary>Id of the combination, which is the item of a <see cref="PlanStep.Merge"/> step.</summary>
        public string Id = string.Empty;
        public string First = string.Empty;
        public string Second = string.Empty;

        /// <summary>The merged gun; in a <see cref="LevelInput"/> it stands among the towers, marked <see cref="TowerStats.Merged"/>.</summary>
        public TowerStats Result;
        public int Cost;

        /// <summary>True when the combination takes exactly these two kinds, in either order.</summary>
        public bool Matches(string a, string b) => (a == First && b == Second) || (a == Second && b == First);

        /// <summary>The kind a gun still needs beside it, or null when the combination does not take the gun.</summary>
        public string PartnerOf(string tower) => tower == First ? Second : tower == Second ? First : null;

        public static IEnumerable<Cell> Neighbours(Cell cell)
        {
            foreach (Cell step in Steps)
            {
                yield return new Cell(cell.X + step.X, cell.Y + step.Y);
            }
        }
    }
}
