using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The small packs of ordinary creatures that trickle in while a boss lives (ruling 193), per difficulty. A boss
    /// without rows, or a difficulty without a row, gets none.
    /// </summary>
    [Serializable]
    public sealed class BossSupportPower
    {
        [SerializeField] private BossSupportRow[] _rows = new BossSupportRow[0];
        [Tooltip("Seconds between two creatures of one pack at the entrance.")]
        [SerializeField] [Min(0.05f)] private float _spacing = 0.25f;

        public BossSupportRow[] Rows => _rows ?? new BossSupportRow[0];
        public float Spacing => _spacing;

        /// <summary>The row of a difficulty (the profile's asset name), or null.</summary>
        public BossSupportRow RowFor(string difficulty)
        {
            foreach (BossSupportRow row in Rows)
            {
                if (row != null && row.Difficulty == difficulty)
                {
                    return row;
                }
            }

            return null;
        }

        /// <summary>Null when the rows make sense, otherwise what is wrong (BossDefinition's validation asks).</summary>
        public string Problem()
        {
            BossSupportRow[] rows = Rows;
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i] == null || string.IsNullOrEmpty(rows[i].Difficulty))
                {
                    return $"support row {i} names no difficulty.";
                }

                if (rows[i].Packs.Length == 0)
                {
                    return $"support row {i} ({rows[i].Difficulty}) has no pack.";
                }

                foreach (BossSupportPack pack in rows[i].Packs)
                {
                    if (pack == null || pack.Size == 0)
                    {
                        return $"support row {i} ({rows[i].Difficulty}) has an empty pack.";
                    }
                }

                for (int j = 0; j < i; j++)
                {
                    if (rows[j] != null && rows[j].Difficulty == rows[i].Difficulty)
                    {
                        return $"support rows {j} and {i} are for the same difficulty.";
                    }
                }
            }

            return null;
        }
    }
}
