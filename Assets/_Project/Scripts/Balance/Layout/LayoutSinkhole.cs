namespace Game.Balance
{
    /// <summary>
    /// A sinkhole of a map (C2-F6): a field entrance at an authored cell that breaks open at a given wave, warned three
    /// waves ahead, and sends creatures of its element to the nearest road from then on. It may lie behind a gate by
    /// design; then it is a front of its own (<see cref="FrontLedger.SinkholeFronts"/>). Written on the level as a nest
    /// that opens late.
    /// </summary>
    public readonly struct LayoutSinkhole
    {
        public LayoutSinkhole(Cell cell, string element, int opensAtWave)
        {
            Cell = cell;
            Element = element;
            OpensAtWave = opensAtWave;
        }

        public Cell Cell { get; }

        /// <summary>The element of the creatures that come out of it, as <see cref="NestCount.Element"/> names it.</summary>
        public string Element { get; }

        /// <summary>The first wave anything comes out of it.</summary>
        public int OpensAtWave { get; }
    }
}
