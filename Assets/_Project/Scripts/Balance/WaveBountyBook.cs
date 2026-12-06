using System;

namespace Game.Balance
{
    /// <summary>
    /// Pays the bounties of one level by the share of the wave that sent each creature (<see cref="WaveBounty"/>). A kill
    /// pays what the wave's paid sum grows by, in the order the creatures fall. So the part of a coin still owed is kept
    /// per wave for the whole level, no wave's remainder pays for another's, and a wave's sum doesn't depend on the order.
    /// </summary>
    public sealed class WaveBountyBook
    {
        private const int StartCapacity = 64;

        private bool[] _open = new bool[StartCapacity];
        private float[] _shares = new float[StartCapacity];
        private long[] _fallen = new long[StartCapacity];

        /// <summary>The share of its bounties the wave (1 is the first) pays, set as it starts.</summary>
        public void Open(int wave, float share)
        {
            if (wave < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(wave));
            }

            if (wave >= _open.Length)
            {
                int size = Math.Max(wave + 1, _open.Length * 2);
                Array.Resize(ref _open, size);
                Array.Resize(ref _shares, size);
                Array.Resize(ref _fallen, size);
            }

            _open[wave] = true;
            _shares[wave] = share;
        }

        /// <summary>The coins a creature of this wave pays now, before the difficulty's income. One that no wave sent pays in full.</summary>
        public int Pay(int wave, int bounty)
        {
            if (wave < 0 || wave >= _open.Length || !_open[wave])
            {
                return bounty;
            }

            long before = _fallen[wave];
            _fallen[wave] = before + bounty;
            return (int)(WaveBounty.Paid(_fallen[wave], _shares[wave]) - WaveBounty.Paid(before, _shares[wave]));
        }
    }
}
