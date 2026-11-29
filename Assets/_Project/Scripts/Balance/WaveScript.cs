namespace Game.Balance
{
    /// <summary>Where a boss walks in from, per difficulty.</summary>
    public enum BossRoute
    {
        /// <summary>Through the main gate with the other creatures: the default for the whole first world.</summary>
        MainGate = 0,

        /// <summary>Through the gate of the second road, a second front for the boss alone.</summary>
        SecondRoad = 1,

        /// <summary>Up through the level's own boss entrance (a pool or the open ground).</summary>
        Entrance = 2,

        /// <summary>S5: through the gate of the third road (the first of <see cref="WaveScriptSpec.ExtraRoads"/>); the main gate on a level without one.</summary>
        ThirdRoad = 3,
    }

    /// <summary>One creature of a level's roster: when it joins, how much of the budget it takes and how it arrives.</summary>
    public sealed class TroopSpec
    {
        public string Enemy = string.Empty;
        public int FirstWave = 1;

        /// <summary>
        /// S5 specs v2: the last wave (from 1) this troop walks in, or 0 for "to the end". A long level writes its
        /// roster in acts with it, so wave 40 is not wave 12 with a larger budget; every level that says nothing keeps
        /// its troops to the last wave, as before.
        /// </summary>
        public int LastWave;
        public float Weight = 1f;
        public float Interval = 1f;

        /// <summary>Spawn source as the game stores it: 0 the gate, otherwise a pool kind or 4 for the element nests.</summary>
        public int Source;
        public float Delay;

        /// <summary>
        /// For a troop out of the element nests: the level's nest every group of it comes out of, counted from 1 in the level's
        /// nests (round 74); 0 lets each creature draw a nest of its element. Author it where the troop comes in ones and twos
        /// and the level has more than one nest for it (the level validator insists), so the rift it uses is the same on every run.
        /// </summary>
        public int Nest;

        /// <summary>Index of the easiest difficulty this troop joins on; easy may be spared a species.</summary>
        public int MinDifficulty;

        /// <summary>Index of the hardest difficulty this troop joins on (round 68: a troop that comes later on the easier difficulties only).</summary>
        public int MaxDifficulty = int.MaxValue;

        /// <summary>Creatures that never come alone come in groups of about this many; zero mixes singles and threes.</summary>
        public int Pack;

        /// <summary>
        /// Creatures that come one at a time, a whole interval apart: too spread for a shell to catch two, so rate of fire is
        /// the answer (round 21a, Docs/BALANCE.md "Roles by enemy"). Ignored for a pack species.
        /// </summary>
        public bool Loose;
    }

    /// <summary>A boss, the wave it walks in on, from which difficulty, and its way in per difficulty.</summary>
    public sealed class BossSpec
    {
        public int Wave;
        public string Enemy = string.Empty;

        /// <summary>Easiest difficulty with this boss: harder difficulties add boss waves (GAME_DESIGN).</summary>
        public int MinDifficulty;

        /// <summary>Route per difficulty index (Easy to Psycho); a shorter array repeats its last entry.</summary>
        public BossRoute[] Routes = { BossRoute.MainGate };

        public BossRoute RouteFor(int difficulty) => Routes.Length == 0 ? BossRoute.MainGate : Routes[difficulty < Routes.Length ? difficulty : Routes.Length - 1];
    }

    /// <summary>
    /// A level's wave script: how many waves, which creatures join and from which wave, the rhythm of wave kinds, which
    /// waves turn into air raids per difficulty, and on which waves a boss walks in. The script sets the size of the crowd;
    /// how tough the creatures are comes from the solver, so the script carries the level's character, not its balance.
    /// </summary>
    public sealed class WaveScriptSpec
    {
        public string Key = string.Empty;
        public int Waves;

        /// <summary>
        /// Threat budget of the first and the last wave (one point is twenty health); the curve between is geometric.
        /// This is the size of the crowd, and with it the kill money. How tough each creature is comes from the solver.
        /// </summary>
        public float Budget = 8f;
        public float FinalBudget = 100f;

        public float BudgetOf(int number) =>
            Waves <= 1 ? Budget : Budget * (float)System.Math.Pow(FinalBudget / Budget, (number - 1) / (double)(Waves - 1));

        /// <summary>
        /// S5 round C4: stretches of the level whose crowd is thinned on some difficulties (the first entry that applies
        /// to a wave counts). Empty leaves every wave its whole budget.
        /// </summary>
        public CrowdSpec[] Crowd = new CrowdSpec[0];

        /// <summary>The budget of a wave on a difficulty: the curve's, times the level's own share for that stretch.</summary>
        public float BudgetOf(int number, int difficulty)
        {
            foreach (CrowdSpec crowd in Crowd)
            {
                if (crowd.AppliesTo(number, difficulty))
                {
                    return BudgetOf(number) * crowd.Share;
                }
            }

            return BudgetOf(number);
        }

        public TroopSpec[] Troops = new TroopSpec[0];

        /// <summary>The creature of the air raids and of the escorts behind the last boss.</summary>
        public string Flyer = string.Empty;

        /// <summary>Seconds between two flyers of an air raid: a small value packs the raid so splash flak is the answer.</summary>
        public float FlyerInterval = 1.6f;

        /// <summary>Wave numbers (from 1) that become air raids; a difficulty takes the first few of them.</summary>
        public int[] AirWaves = new int[0];
        public int[] AirWavesPerDifficulty = { 0, 0, 0, 0 };

        /// <summary>
        /// How much bigger an air raid is per difficulty (Easy to Psycho): the flyer crowd and the pressure the solver aims
        /// the raid at grow together, so there are more flyers of about the same toughness and splash matters more. A
        /// shorter array repeats its last entry.
        /// </summary>
        public float[] AirRaidScale = { 1f };

        public float AirRaidScaleFor(int difficulty) =>
            AirRaidScale.Length == 0 ? 1f : AirRaidScale[difficulty < AirRaidScale.Length ? difficulty : AirRaidScale.Length - 1];

        /// <summary>From this difficulty index on, plain waves after the first air raid also carry a few flyers.</summary>
        public int AirSprinkleFrom = 4;

        /// <summary>
        /// Per difficulty, the earliest wave the first air raid may come on (0 = as written): the difficulty's raids shift together
        /// until the first reaches it, and a floor past the last wave removes them. The solver owns it (the Easy raid rule, round
        /// 22f, <see cref="CampaignModel.EasyRaidFloor"/>: no raid before the expected player can afford a sky gun, plus a wave;
        /// the first-flyer rule, round 77, <see cref="BalanceRules.FlyersAfterBounties"/>).
        /// </summary>
        public int[] FirstAirWaveFloor = { 0 };

        public int FirstAirWaveFloorFor(int difficulty) => FirstAirWaveFloor == null || FirstAirWaveFloor.Length == 0 ? 0 : FirstAirWaveFloor[difficulty < FirstAirWaveFloor.Length ? difficulty : FirstAirWaveFloor.Length - 1];

        /// <summary>
        /// Per difficulty, the earliest wave a flying troop may join (0 = as written). The solver owns it: the first-flyer rule
        /// (round 77, <see cref="BalanceRules.FlyersAfterBounties"/>) holds the troops back with the raids, because it is about
        /// the first flyer a player meets, whatever sends it. Apart from <see cref="FirstAirWaveFloor"/>: the Easy raid rule
        /// moves raids only and leaves a nest's few flyers where the script wrote them.
        /// </summary>
        public int[] FlyingTroopFloor = { 0 };

        public int FlyingTroopFloorFor(int difficulty) => FlyingTroopFloor == null || FlyingTroopFloor.Length == 0 ? 0 : FlyingTroopFloor[difficulty < FlyingTroopFloor.Length ? difficulty : FlyingTroopFloor.Length - 1];

        /// <summary>
        /// The level's own scalar from the closed loop (WaveTuning, Tools/PlayTest/wave_tuning.txt): one factor on the health of
        /// every ordinary creature of the level, the same on every difficulty since round 87 (one entry; the array is the
        /// form the level asset stores).
        /// </summary>
        public float[] TargetScale = { 1f };

        public float TargetScaleFor(int difficulty) => TargetScale == null || TargetScale.Length == 0 ? 1f : TargetScale[difficulty < TargetScale.Length ? difficulty : TargetScale.Length - 1];

        /// <summary>
        /// S5 round C2: the level's scalar per difficulty (Easy to Psycho; a shorter array repeats its last entry), on
        /// top of the level's one scalar of the closed loop. One by default, and then <see cref="TargetScale"/> keeps
        /// its one entry. The formula's Hard walker is softer than Medium's and pays more a wave
        /// (<see cref="BalanceRules.DifficultyScale"/> 1.074 against 1.634, frozen): Hard is the harder cell through
        /// what a breach costs at the gates and through its second boss. On a map whose first leg holds the whole
        /// defence nothing reaches a gate, the second boss dies in front of the first one, and Hard and Psycho play
        /// lighter than Medium (Sparkfield and Thousand Steps, measured). This is that level's own answer: its walkers
        /// on the difficulties the map does not carry. Bosses are not moved by it (<see cref="WaveFormula.BossBar"/>).
        /// </summary>
        public float[] WalkerShare = { 1f };

        public float WalkerShareFor(int difficulty) => WalkerShare == null || WalkerShare.Length == 0 ? 1f : WalkerShare[difficulty < WalkerShare.Length ? difficulty : WalkerShare.Length - 1];

        /// <summary>True when the level writes a share of its own for some difficulty.</summary>
        public bool HasWalkerShare => WalkerShare != null && System.Array.Exists(WalkerShare, share => share != 1f);

        /// <summary>
        /// S5 round B: the share of its formula bar a boss walks in with when it comes before the level's last wave,
        /// per difficulty (Easy to Psycho; a shorter array repeats its last entry). One by default. The floor is not
        /// moved by it (a boss stays the toughest thing its level has sent) and the last boss keeps its whole bar, so
        /// it still grows with the difficulty and the level. A level's own lever for a cell its early boss decides: on
        /// Glass Meadows Hard the Core Wisp of wave 9 outlived two more waves behind the swarm (the guns shoot what is
        /// nearest the base) and the level fell with it still on the road.
        /// </summary>
        public float[] EarlyBossShare = { 1f };

        /// <summary>
        /// S5 M4 (curator, specs v2): the most of a wave's budget its authored groups take from the front. At 1 a
        /// group that costs the whole budget is the whole wave (levels 1 to 10 as built); at 0.6 the rest still walks
        /// as an escort, so a procession of plate does not meet the gates alone.
        /// </summary>
        public float AuthoredShare = 1f;

        /// <summary>
        /// S5 M4c (curator, 2026-11-28): the share of its formula bar the level's last boss walks in with, per
        /// difficulty (Easy to Psycho; a shorter array repeats its last entry). One by default, as levels 1 to 10
        /// are built. The floor is not moved by it. A level's own lever for the boss ladder where the floor of the
        /// level before it (plated walkers) outgrew this level's formula bar: the boss is raised, not the walkers.
        /// </summary>
        public float[] LastBossShare = { 1f };

        public float LastBossShareFor(int difficulty) => LastBossShare == null || LastBossShare.Length == 0 ? 1f : LastBossShare[difficulty < LastBossShare.Length ? difficulty : LastBossShare.Length - 1];

        /// <summary>
        /// S5 M6c: the health multiplier a continent boss walks in with on this level, per difficulty (Easy to Psycho; a
        /// shorter array repeats its last entry), in place of its wave's. Its wave's multiplier is the walkers': it grows
        /// with the level's length and scalar (x3 at wave 60 of Drillhead Prime), so a finale boss sized on its arena came
        /// out several times too tough and moved every time the walkers were tuned. None written (the default) leaves the
        /// boss on its wave's multiplier, as the boss arena fights it.
        /// </summary>
        public float[] FinaleBossHealth;

        /// <summary>Zero when the level writes none: the boss then takes its wave's multiplier.</summary>
        public float FinaleBossHealthFor(int difficulty) => FinaleBossHealth == null || FinaleBossHealth.Length == 0 ? 0f : FinaleBossHealth[difficulty < FinaleBossHealth.Length ? difficulty : FinaleBossHealth.Length - 1];

        public float EarlyBossShareFor(int difficulty) => EarlyBossShare == null || EarlyBossShare.Length == 0 ? 1f : EarlyBossShare[difficulty < EarlyBossShare.Length ? difficulty : EarlyBossShare.Length - 1];

        /// <summary>Waves of grace per difficulty after a counter trait first appears (the combat rules' window; the generator writes both from one table).</summary>
        public int[] GraceWaves = { 0 };

        /// <summary>Waves after the grace window within which a defence without the counter must have lost; the growth runs through them.</summary>
        public int[] FallWithinWaves = { 0 };

        public int FallWithinWavesFor(int difficulty) => FallWithinWaves == null || FallWithinWaves.Length == 0 ? 0 : FallWithinWaves[difficulty < FallWithinWaves.Length ? difficulty : FallWithinWaves.Length - 1];

        public int GraceWavesFor(int difficulty) => GraceWaves == null || GraceWaves.Length == 0 ? 0 : GraceWaves[difficulty < GraceWaves.Length ? difficulty : GraceWaves.Length - 1];

        /// <summary>The composer's memory of the wave each counter trait first appears in, per difficulty (<see cref="WaveComposer.Growth"/>).</summary>
        internal readonly System.Collections.Generic.Dictionary<long, int> FirstTraitWaves = new System.Collections.Generic.Dictionary<long, int>();

        /// <summary>The grammar's memory of the waves that carry a surprise, per difficulty (<see cref="WaveGrammar.SurpriseOn"/>).</summary>
        internal readonly System.Collections.Generic.Dictionary<long, SurpriseKind[]> SurprisePlans = new System.Collections.Generic.Dictionary<long, SurpriseKind[]>();

        private static float At(float[] values, int difficulty, float fallback) => values == null || values.Length == 0 ? fallback : values[difficulty < values.Length ? difficulty : values.Length - 1];

        /// <summary>
        /// One letter per wave: P plain (a stream in clusters, later a combo swarm), R rush (a swarm), H heavy (a tank with its
        /// escort). A shorter string repeats. Air raids, surprises and the layout of a boss wave are not written here: the wave
        /// grammar places them (<see cref="WaveGrammar"/>, Docs/WAVE_GRAMMAR.md).
        /// </summary>
        public string Rhythm = "P";
        public BossSpec[] Bosses = new BossSpec[0];

        /// <summary>Small fixed groups that preview a coming creature late in the level.</summary>
        public TeaserSpec[] Teasers = new TeaserSpec[0];

        /// <summary>
        /// The level's own surprises, per wave (round 81): each replaces the grammar's default for its wave on the
        /// difficulties it names. Empty leaves every wave to the grammar's rules.
        /// </summary>
        public SurpriseSpec[] Surprises = new SurpriseSpec[0];

        /// <summary>
        /// The main roads the level writes per wave (round 82): each replaces the grammar's default choice for its wave on
        /// the difficulties it names. Empty leaves every wave to the grammar's rule (<see cref="WaveGrammar.RoadsOn"/>).
        /// </summary>
        public RoadSpec[] RoadPlan = new RoadSpec[0];

        /// <summary>
        /// Round 88j: true on a map whose roads are fronts of their own (forward defence: gates on each road, none shared).
        /// Every wave then walks in on every road, so each front meets its share of every wave and no front has to hold
        /// a whole wave alone; a wave that alternates roads would ask for the whole defence twice. The level's own
        /// <see cref="RoadPlan"/> still wins on the waves it names.
        /// </summary>
        public bool SplitFronts;

        /// <summary>
        /// Round 88m, a map of fronts: the open ground of each front's kill zone (build cells within reach of its gate
        /// group), the first road's before the second's (and the third's after it, S5). A wave that leans on a front (<see cref="WaveGrammar.LeanOn"/>)
        /// leans in full on the front with the most ground and by the ratio of the grounds on a smaller one, so a short
        /// track is never asked more than its ground can hold. Empty counts every front alike. A test holds the numbers
        /// to the level as built (Round88mTests).
        /// </summary>
        public float[] FrontGround = new float[0];

        /// <summary>
        /// S5 M4d, a map whose small front has so little ground that a wave leaning on it barely leans (Ironback Pass's
        /// track, Medium: 53.8 %, which one plated body fills alone, so the preview named a road whose row was the
        /// shorter one): the least share of the difficulty's lean any front of this level takes, per difficulty. Empty
        /// or zero leaves the ratio of the grounds as it is (<see cref="FrontGround"/>); 1 leans in full on every front.
        /// </summary>
        public float[] LeanGroundFloor = new float[0];

        public float LeanGroundFloorFor(int difficulty) =>
            LeanGroundFloor == null || LeanGroundFloor.Length == 0 ? 0f : LeanGroundFloor[difficulty < LeanGroundFloor.Length ? System.Math.Max(0, difficulty) : LeanGroundFloor.Length - 1];

        /// <summary>
        /// Round 88n, a map of fronts whose flight routes each cross one front's kill zone: the front (0 the first
        /// road's, 1 the second road's, 2 the third's) under the north route and under the south route. With it the raids are
        /// positional (<see cref="WaveGrammar.RaidLeanOn"/>); empty leaves every raid split evenly. A test holds the
        /// numbers to the level as built (Round88nTests).
        /// </summary>
        public int[] AirRouteFronts = new int[0];

        /// <summary>
        /// S5, a map of more than two fronts: the path indices of the level's main roads after the second, in the
        /// order of <see cref="MainRoads"/> (the third road first). The second road's index comes in with every call,
        /// as it always did; these ride on the script like <see cref="FrontGround"/> and a test holds them to the
        /// level as built. Empty on every level of one or two roads, which the grammar then deals exactly as before.
        /// </summary>
        public int[] ExtraRoads = new int[0];

        /// <summary>
        /// The grammar's memory of the fronts the waves lean on, per difficulty (<see cref="WaveGrammar.LeanOn"/>). The
        /// key's second half is zero on a map of one or two fronts and holds the count and the ground of the fronts
        /// after the second on a wider map.
        /// </summary>
        internal readonly System.Collections.Generic.Dictionary<(long Rule, long Wide), WaveLean[]> LeanPlans = new System.Collections.Generic.Dictionary<(long Rule, long Wide), WaveLean[]>();

        /// <summary>The roads the level writes for this wave on this difficulty (the first that applies), or null.</summary>
        public RoadSpec RoadsFor(int number, int difficulty)
        {
            foreach (RoadSpec roads in RoadPlan)
            {
                if (roads.AppliesTo(number, difficulty))
                {
                    return roads;
                }
            }

            return null;
        }

        /// <summary>The surprise the level writes for this wave on this difficulty (the first that applies), or null.</summary>
        public SurpriseSpec SurpriseFor(int number, int difficulty)
        {
            foreach (SurpriseSpec surprise in Surprises)
            {
                if (surprise.AppliesTo(number, difficulty))
                {
                    return surprise;
                }
            }

            return null;
        }
    }
}
