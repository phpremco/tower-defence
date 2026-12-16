using System.Collections.Generic;
using Game.Balance;

namespace Game.Editor
{
    /// <summary>
    /// The level sites of S-69-CRYS as the planet was painted around them (<c>ArtSource/Exports/Planet_S69/layout.json</c>,
    /// version 22b: an organic route walked over the land, at least 6.1 degrees apart). Copied here so a fresh clone
    /// without ArtSource builds the same map; a continent without a painted route falls back to <see cref="NodePlacer"/>.
    /// Sites run in level order, from the landing site onward.
    /// </summary>
    public static class PlanetLayout
    {
        public const string Version = "22b";

        private static readonly GlobePoint[] CrystalPlains =
        {
            new GlobePoint(-56.07f, -11.07f), new GlobePoint(-49.75f, -10.37f), new GlobePoint(-44.82f, -4.04f), new GlobePoint(-37.79f, -4.04f),
            new GlobePoint(-28.65f, 0.88f), new GlobePoint(-20.21f, 0.88f), new GlobePoint(-16f, 6.5f), new GlobePoint(-12.48f, 12.13f),
            new GlobePoint(-18.81f, 12.13f), new GlobePoint(-24.43f, 8.61f), new GlobePoint(-32.87f, 6.5f), new GlobePoint(-41.31f, 5.1f),
            new GlobePoint(-49.04f, 2.29f), new GlobePoint(-57.48f, -1.93f), new GlobePoint(-61.7f, 2.99f), new GlobePoint(-55.37f, 4.39f),
            new GlobePoint(-48.34f, 8.61f), new GlobePoint(-43.42f, 13.54f), new GlobePoint(-37.79f, 10.72f), new GlobePoint(-29.36f, 12.83f),
        };

        // Round C2-F0: Ashen Reach was painted without sites (22b has a node guard for Crystal Plains only), so its route was
        // walked over the painted maps as they are, by the same guided walk (Planet_S69_Regions and _Height, seed 2212):
        // on its land at least 2.8 degrees from any sea, 6.35 to 10.7 degrees a step, off the mountain chain, no more than
        // 26 degrees from the region's middle. It lands on the west coast facing Crystal Plains, turns through both southern
        // arms and ends on the north coast, the way the Burrowers withdraw after the finale.
        private static readonly GlobePoint[] AshenReach =
        {
            new GlobePoint(38.14f, -12.13f), new GlobePoint(39.55f, -19.16f), new GlobePoint(42.36f, -29f), new GlobePoint(45.88f, -35.33f),
            new GlobePoint(52.21f, -39.55f), new GlobePoint(52.91f, -32.52f), new GlobePoint(55.72f, -24.08f), new GlobePoint(57.83f, -14.24f),
            new GlobePoint(65.57f, -15.64f), new GlobePoint(67.68f, -26.19f), new GlobePoint(76.11f, -33.22f), new GlobePoint(76.82f, -24.08f),
            new GlobePoint(79.63f, -14.24f), new GlobePoint(83.14f, -8.61f), new GlobePoint(82.44f, -2.29f), new GlobePoint(76.11f, 4.75f),
            new GlobePoint(69.79f, 2.64f), new GlobePoint(63.46f, 3.34f), new GlobePoint(57.13f, 4.04f), new GlobePoint(49.39f, 6.15f),
        };

        // Round C3-F0: Northern Crown's route, walked over the painted maps by the same guided walk (Planet_S69_Regions and
        // _Height, seed 3301, in a plane round the region's middle because the region holds the pole): on its land at least
        // 2.8 degrees from any sea, 6.16 to 10.92 degrees a step, at most 26.2 degrees from the middle. It lands on the
        // southern tip that faces Ashen Reach's last coast, crosses the south from west to east, runs back along the valley
        // under the mountains, rounds the pole and ends inside the eastern range, where the Warden's lake lies.
        private static readonly GlobePoint[] NorthernCrown =
        {
            new GlobePoint(33.22f, 41.31f), new GlobePoint(33.93f, 51.86f), new GlobePoint(46.58f, 56.78f), new GlobePoint(65.57f, 56.07f),
            new GlobePoint(76.82f, 53.96f), new GlobePoint(82.44f, 62.4f), new GlobePoint(99.32f, 56.78f), new GlobePoint(110.57f, 56.78f),
            new GlobePoint(100.02f, 64.51f), new GlobePoint(84.55f, 68.73f), new GlobePoint(66.27f, 68.73f), new GlobePoint(39.55f, 65.21f),
            new GlobePoint(24.79f, 61.7f), new GlobePoint(7.91f, 62.4f), new GlobePoint(2.29f, 72.95f), new GlobePoint(-2.64f, 83.5f),
            new GlobePoint(85.25f, 86.31f), new GlobePoint(118.3f, 76.46f), new GlobePoint(117.6f, 68.73f), new GlobePoint(100.02f, 72.25f),
        };

        private static readonly Dictionary<string, GlobePoint[]> ByContinent = new Dictionary<string, GlobePoint[]> { { "C1", CrystalPlains }, { "C2", AshenReach }, { "C3", NorthernCrown } };

        /// <summary>The painted sites of a continent by key (C1 ...), or null when its route is not painted yet.</summary>
        public static GlobePoint[] Sites(string continentKey) => ByContinent.TryGetValue(continentKey, out GlobePoint[] sites) ? (GlobePoint[])sites.Clone() : null;
    }
}
