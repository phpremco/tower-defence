using Game.Balance;
using static Game.Editor.WaveScripts;

namespace Game.Editor
{
    /// <summary>
    /// C2-F1: the split centre base outside the campaign. <see cref="SplitProof"/> is a test map, not a level of the
    /// campaign (no map node, no catalog entry, no story, no reward): it proves the layout rules, the two fronts of the
    /// balance model, the base's two faces in play and the bot on both sides before batch C2-L4 writes C2_16 and C2_19
    /// with the same hooks (<see cref="SplitBaseRoad"/>, <see cref="ForwardDefenceSpec.SplitBase"/>). Its assets are
    /// made by <c>ProjectGenerator.ApplySplitProofLevel</c> into their own folder, away from the campaign's.
    /// </summary>
    public static partial class LevelSpecs
    {
        /// <summary>The proof map's key: its assets are Level_SplitProof and Waves_SplitProof.</summary>
        public const string SplitProofKey = "SplitProof";

        public const int SplitProofWaves = 30;
        private const int SplitProofEarlyBossWave = 16;
        private const string SplitProofRhythm = "PPRPHP" + "PRPPHP" + "RPPPHP" + "PRPPHP" + "RPPHPP";

        /// <summary>
        /// Hook for C2_16 and C2_19 (C2-F1): the road that reaches a split base from the other side, written as its corners
        /// up to its last turn; the cell it ends on (<see cref="SplitBase.FacingEnd"/>, past the main road's last cell and
        /// lined up with its corridor) is added from the main road, so a spec never writes it by hand.
        /// </summary>
        public static Cell[] SplitBaseRoad(Cell[] mainRoad, int roadWidth, params Cell[] corners)
        {
            Cell end = SplitBase.FacingEnd(mainRoad[mainRoad.Length - 1], SplitBase.LastStep(mainRoad), roadWidth);
            var road = new Cell[corners.Length + 1];
            corners.CopyTo(road, 0);
            road[corners.Length] = end;
            return road;
        }

        // The west road winds through the west half in an S and runs east into the base; the east road is the same walk
        // turned half round the base (98 cells against 95, the same S turned about the base), entering at the east edge and running west into the base from
        // the other side. Each road carries two gates of its own in the middle of its walk and a second line of two
        // pockets inside its approach; nothing is shared but the base.
        private static readonly Cell[] SplitProofWest =
        {
            new Cell(0, 3), new Cell(17, 3), new Cell(17, 8), new Cell(3, 8), new Cell(3, 23), new Cell(17, 23), new Cell(17, 18),
            new Cell(8, 18), new Cell(8, 13), new Cell(19, 13),
        };

        public static readonly CampaignLevelSpec SplitProof = new CampaignLevelSpec
        {
            Key = SplitProofKey,
            Name = "Split Proof",
            Area = "Test ground",
            Briefing = "A test map of the split centre base: one road from the west and one from the east, each to its own side of the base.",
            Tint = AshenTint("C2_15"),
            Layout = new LayoutSpec
            {
                Key = SplitProofKey, Template = RoadTemplate.LateJoin, Seed = 216, Width = 44, Height = 26, Legs = 5, Gates = 4,
                Forward = new ForwardDefenceSpec
                {
                    Road = SplitProofWest,
                    SecondRoad = SplitBaseRoad(SplitProofWest, 2, new Cell(43, 22), new Cell(23, 22), new Cell(23, 17), new Cell(37, 17), new Cell(37, 2),
                        new Cell(23, 2), new Cell(23, 7), new Cell(32, 7), new Cell(32, 12)),
                    SplitBase = true,
                    MainGateShares = new[] { 0.45, 0.62 },
                    SecondGateShares = new[] { 0.45, 0.62 },
                    // Two pockets inside each approach: between the last leg and the leg before it, and under the last leg.
                    SecondLine = new[]
                    {
                        new Cell(10, 15), new Cell(13, 16), new Cell(10, 10), new Cell(14, 10),
                        new Cell(27, 9), new Cell(30, 10), new Cell(26, 15), new Cell(30, 15),
                    },
                    ApproachFlats = string.Empty,
                },
                Terrain = new[] { new TerrainShare("Stone", 0.04f) },
            },
            Waves = new WaveScriptSpec
            {
                Key = SplitProofKey,
                Waves = SplitProofWaves,
                SplitFronts = true,
                FrontGround = new float[0],
                Budget = 14f, FinalBudget = 220f,
                Troops = new[]
                {
                    Join("Skitter", 1, 2.2f, 0.4f, pack: 8), Join("Prowler", 2, 1.6f, 1f, pack: 5), Join("Slagstrider", 3, 1.8f, 1.1f),
                    Join("Skitter", 4, 0.6f, 1f, loose: true), Join("Siftjaw", 6, 1.6f, 1.2f), Join("Cragback", 8, 1.2f, 2.2f),
                },
                Flyer = "Skyray",
                FlyerInterval = 0.8f,
                AirWaves = new[] { 8, 18, 26, 12, 22 },
                AirWavesPerDifficulty = new[] { 2, 3, 4, 5 },
                AirSprinkleFrom = 1,
                Rhythm = SplitProofRhythm,
                // A boss down each road: the Sandreaver from the east halfway, the Kilnstrider from the west at the end.
                Bosses = new[] { Boss(SplitProofWaves, "Kilnstrider"), Boss(SplitProofEarlyBossWave, "Sandreaver", 0, new[] { BossRoute.SecondRoad }) },
            },
            Money = AshenMoney + CrystalMoneyStep * 15,
            StartEnergy = FirstDroneByWaveThree,
        };
    }
}
