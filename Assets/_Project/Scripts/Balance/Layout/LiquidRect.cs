namespace Game.Balance
{
    /// <summary>
    /// A rectangle of one element's liquid as a level writes it (<see cref="ForwardDefenceSpec.Liquids"/>): two opposite
    /// corner cells and the element ("Water", "Fire", "Sand", "Ice", "Bog", "Stone").
    /// </summary>
    public readonly struct LiquidRect
    {
        public LiquidRect(string element, Cell from, Cell to)
        {
            Element = element;
            From = from;
            To = to;
        }

        public string Element { get; }
        public Cell From { get; }
        public Cell To { get; }
    }
}
