namespace Game.Balance
{
    /// <summary>
    /// Forward defence (round 88i, defence in depth since round 88j): a map whose gates are forward protection. The roads
    /// are authored, each road carries its own gates in the middle of its walk, the roads meet only near the base and no
    /// gate stands on the last stretch. The ground within a gun's reach of that stretch is closed for towers but for a
    /// second line: a small pocket of build cells where the roads have met and a few spots before the base, clearly
    /// fewer than a gate's kill zone holds, so a broken front is a setback and not the end of the level.
    /// </summary>
    public sealed class ForwardDefenceSpec
    {
        /// <summary>Corner cells of the main road, from the west edge to the base on the east edge.</summary>
        public Cell[] Road = new Cell[0];

        /// <summary>Corner cells of the second road; its last cell lies on the main road's last leg (the junction).</summary>
        public Cell[] SecondRoad = new Cell[0];

        /// <summary>Gates on the main road, each as a share of its walk.</summary>
        public double[] MainGateShares = new double[0];

        /// <summary>Gates on the second road, each as a share of its walk from its own spawn to the base.</summary>
        public double[] SecondGateShares = new double[0];

        /// <summary>The last share of the main road's walk that is the approach; every road's last cells of that count belong to it.</summary>
        public double ApproachShare = 0.18;

        /// <summary>
        /// Cells from the approach's road within which no tower stands: the reach of the roster's ground guns (4 to 4.3),
        /// so a gun on the nearest open cell touches the approach at most at the tip of its range.
        /// </summary>
        public double ApproachReach = 4.0;

        /// <summary>Cells round every gate that stay plain ground (no liquid, no plateau, no nest): the kill zone's build ground.</summary>
        public int GateGround = 6;

        /// <summary>
        /// The second line (round 88j): build pockets inside the closed approach, each a rectangle given by two opposite
        /// corner cells (so the array holds pairs). <see cref="LayoutChecks"/> holds their size against the gates' kill zones.
        /// </summary>
        public Cell[] SecondLine = new Cell[0];

        /// <summary>
        /// Round 88l: nests at authored cells, taking the elements of <see cref="LayoutSpec.Nests"/> in order (the rest are
        /// drawn by the seed). A forward-defence map closes or reserves most ground a drawn nest could take (three to five
        /// cells off the early road); an authored nest may lie in the closed ground, where a rift beside the road belongs.
        /// </summary>
        public Cell[] Nests = new Cell[0];

        /// <summary>
        /// The element whose liquid fills the closed ground south of the base's road, off the road's shoulder ("Sand": the
        /// sand flats of Shard Ridge; "Stone": rifts); empty leaves all of it cleared ground.
        /// </summary>
        public string ApproachFlats = "Sand";

        /// <summary>
        /// Round 88n, positional flight routes: the cells the north route flies over between its corner of the map and
        /// the base, and the south route's. Each route crosses the kill zone of one road's gates and the two come down on
        /// the base from opposite sides, so no gun covers both before the ring round the base
        /// (<see cref="LayoutChecks"/> holds both). Empty leaves a route as the seed draws it: over the middle of the map
        /// straight to the base.
        /// </summary>
        public Cell[] NorthAirVia = new Cell[0];
        public Cell[] SouthAirVia = new Cell[0];

        /// <summary>True where the level writes its flight routes: the raids of such a map are positional.</summary>
        public bool AuthorsAirRoutes => NorthAirVia.Length > 0 && SouthAirVia.Length > 0;

        /// <summary>
        /// S5 round A, an island map: rectangles of land, each given by two opposite corner cells (so the array holds
        /// pairs). Where it is set, everything off the road that is no island, no second line and not the base's own
        /// ground is <see cref="IslandLiquid"/>: build ground exists only on the islands, and the roads between them
        /// are bridges. Empty on a map of open ground.
        /// </summary>
        public Cell[] Islands = new Cell[0];

        /// <summary>
        /// S5 round C, a terrace map: strips of high ground between the legs of a road that zigzags, each a rectangle
        /// given by two opposite corner cells (so the array holds pairs). A gun on a terrace's edge sees the leg above
        /// it and the leg below, so on such a map reach is bought with height; every gate group has one within reach
        /// (<see cref="LayoutChecks"/> holds both). The seed draws nothing on them. Empty on every other map.
        /// </summary>
        public Cell[] Terraces = new Cell[0];

        /// <summary>The element whose liquid lies between the islands of an island map.</summary>
        public string IslandLiquid = "Water";

        /// <summary>Cells round the base (Chebyshev) that stay cleared ground on an island map: the base's own island.</summary>
        public int BaseIsland = 6;

        /// <summary>
        /// S5 round A: the map is written with its base on the east edge and mirrored when it is finished
        /// (<see cref="LayoutFlip"/>), so the base stands on the west edge and the creatures come from the east.
        /// </summary>
        public bool Flip;

        /// <summary>
        /// S5 (D1): gate groups the map must have, counted as <see cref="LayoutChecks.GateGroups"/> counts them. A
        /// one-road map of S5 asks two, so no single kill zone holds every gate; 1 leaves the older maps as they are.
        /// </summary>
        public int MinGateGroups = 1;

        /// <summary>
        /// S5 round G draft (level 14, three fronts): a third authored road, written as <see cref="SecondRoad"/> is: its
        /// last cell lies on the main road's last leg. Its gates stand at <see cref="ThirdGateShares"/> of its walk from
        /// its own spawn to the base. Not mirrored: a map with a third road is not flipped.
        /// </summary>
        public Cell[] ThirdRoad = new Cell[0];
        public double[] ThirdGateShares = new double[0];

        /// <summary>
        /// S5 round G draft (level 16): the base stands in the middle of the map (<see cref="BaseEdge.Centre"/>). The main
        /// road enters at the west edge and ends at the base; the second road enters at the east edge and joins the main
        /// road's last leg a few cells before the base, as on every map of two roads. The base keeps one front (its
        /// facing, turret sides, drone docks and the hero's post are those of any base); only its place is new.
        /// </summary>
        public bool CentreBase;

        /// <summary>
        /// C2-F1 (levels C2_16 and C2_19): the split centre base (<see cref="BaseEdge.CentreSplit"/>). The main road enters
        /// at the west edge and ends at the base in the middle of the map; the second road enters at the east edge and ends
        /// at the base from the other side, on <see cref="Game.Balance.SplitBase.FacingEnd"/>: the roads share no cell, so
        /// the base has a front per road (a turret side, a hero post and a pair of spots before it each). Each road has its
        /// own approach, closed like any approach; the length rule counts the longest road and asks each other a share of
        /// it (<see cref="LayoutChecks.SplitRoadShare"/>). A third road may join the main road's last leg as on any map.
        /// Not mirrored and not with <see cref="CentreBase"/>.
        /// </summary>
        public bool SplitBase;

        /// <summary>
        /// S5 draft (levels 12 to 20): liquid where the level writes it, each a rectangle of one element's liquid (an ice
        /// sheet, a lava channel, a ravine). A cell of it stays ground on the road and its shoulder, round a gate, on
        /// the second line and in the closed approach, so a rectangle may be drawn straight across a road: the road
        /// is then a span over it.
        /// </summary>
        public LiquidRect[] Liquids = new LiquidRect[0];

        /// <summary>
        /// S5 draft (level 11): blocks of raised ground where the level writes them, each a rectangle given by two
        /// opposite corner cells (so the array holds pairs). Raised as a terrace is, but no terrace: the checks ask
        /// nothing of them, they shape the ground between the gates.
        /// </summary>
        public Cell[] Plateaus = new Cell[0];

        /// <summary>
        /// S5 specs v2 (levels 11, 15, 18): bare ground where the level writes it, each a rectangle given by two
        /// opposite corner cells (so the array holds pairs). No tower stands on it and nothing is drawn on it: it is
        /// closed ground like the approach (<see cref="RoadLayout.Sealed"/>, the level's cleared cells), right up to
        /// the road's edge, which a liquid cannot do (it keeps the shoulder dry). A lead-in no gun lines, a stretch
        /// between two kill zones that is a gadget's lane. Road cells, liquid, raised ground, the second line, the
        /// spots before the base and nests are left as they are. Empty on every other map.
        /// </summary>
        public Cell[] BareGround = new Cell[0];

        /// <summary>Build cells left beside the road just before the base, alternating sides: the last answer of the second line.</summary>
        public int EmergencySpots = 4;

        /// <summary>Walk cells before the base where the first pair of emergency spots lies (clear of the base model).</summary>
        public int EmergencyBack = 4;
    }
}
