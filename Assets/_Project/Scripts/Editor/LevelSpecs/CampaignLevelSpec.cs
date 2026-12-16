using Game.Balance;

namespace Game.Editor
{
    /// <summary>
    /// One campaign level as data: names and briefing, the map template (<see cref="LayoutSpec"/>), the wave script, the
    /// reward, the story triggers and the economy. Pure C# with no engine types, like <see cref="WaveScripts"/>, so the
    /// BalanceLab tool compiles it too. The generator step "Campaign levels" turns each spec into
    /// <c>Data/Levels/Level_&lt;Key&gt;.asset</c>; the key is the asset id and never changes once shipped.
    /// </summary>
    public sealed class CampaignLevelSpec
    {
        public string Key = string.Empty;
        public string Name = string.Empty;

        /// <summary>The part of the continent the level takes, as the map panel names it under the continent.</summary>
        public string Area = string.Empty;

        /// <summary>The default LevelStart text, shown when the level has no opening dialogue.</summary>
        public string Briefing = string.Empty;

        public LayoutSpec Layout = new LayoutSpec();
        public WaveScriptSpec Waves = new WaveScriptSpec();

        /// <summary>
        /// Ruling 279: the level's last boss carries a larger bar than its place on the boss ladder asks for, on purpose, so
        /// the next level is not held to it (WaveFormulaTests). Read by the tests only; it changes no wave and no asset.
        /// </summary>
        public bool LastBossRaisedOnPurpose;

        /// <summary>Why the last boss is raised; required when <see cref="LastBossRaisedOnPurpose"/> is set.</summary>
        public string LastBossRaisedReason = string.Empty;

        /// <summary>The element whose colours tint the continent palette for this level (Water, Wood, Sand, Fire or Crystal).</summary>
        public string Tint = "Crystal";

        /// <summary>Tower id granted on the first clear, or null. A weapon debuts in the level after the one that grants it.</summary>
        public string RewardTower;

        /// <summary>Path object ids granted on the first clear.</summary>
        public string[] RewardGadgets = new string[0];

        /// <summary>Hero perk id (asset name) granted on the first clear, or null.</summary>
        public string RewardHeroPerk;

        /// <summary>
        /// Weapon combination (recipe id) taught on the first clear, or null. It is offered from the level after the one
        /// that teaches it, like a gadget (C3-F1).
        /// </summary>
        public string RewardRecipe;

        /// <summary>
        /// Recipe ids the level offers beside those the levels before it taught. Empty on every campaign level; a test map
        /// outside the campaign names its own here.
        /// </summary>
        public string[] Recipes = new string[0];

        /// <summary>Where the reward comes from in the story: a <c>Game.Levels.UnlockSource</c> name.</summary>
        public string Source = "None";

        /// <summary>The line on the result screen that tells where the new weapon came from.</summary>
        public string RewardStory = string.Empty;

        /// <summary>Who made what the level unlocks, shown on the result screen instead of the source text ("Rebuilt by Dr. Voss's lab").</summary>
        public string Credit = string.Empty;

        /// <summary>
        /// Drone ids (asset names) this level offers for the first time; every later level offers them too. The level's story
        /// should introduce each one (a LevelStart dialogue whose IntroducedDrones names it, see DroneIntroTests).
        /// </summary>
        public string[] IntroduceDrones = new string[0];

        public StorySpec[] Story = new StorySpec[0];

        public int Money = 200;

        /// <summary>
        /// Drone energy in store when the level starts, per difficulty (Easy to Psycho; S5 1.3): how a level brings its
        /// first repair drone forward to before its first wear source. Empty leaves the level on the difficulty's own
        /// start (zero), as levels 1 to 6 are.
        /// </summary>
        public int[] StartEnergy = new int[0];

        /// <summary>
        /// What the level does on its own over its waves (S5 3.9: lightning on marked cells, waves that run as one
        /// surge), written to the level asset. Cells are written as the map is, unmirrored: a flipped map mirrors them
        /// with the rest. Empty leaves the level's list alone.
        /// </summary>
        public Game.Levels.LevelEvent[] Events = new Game.Levels.LevelEvent[0];

        /// <summary>Ruling 196: the wave on which the level's last boss raids once before its fight, and its road; none by default.</summary>
        public Game.Levels.BossRaidSpot BossRaid;
        public int BaseHealth = 600;

        /// <summary>S5 draft: the level's look beside its tint (S5_look_variety.md); null wears the tint alone.</summary>
        public LookSpec Look;

        /// <summary>S5 draft (levels 17, 19): roads that open or close during the level; empty on every other level.</summary>
        public RouteScheduleSpec[] Routes = new RouteScheduleSpec[0];

        /// <summary>
        /// S5 (level 20, spec 3.8): the cells a burrowing boss may surface on, marked on the map from wave 1 (rocks
        /// and cracks), written unmirrored as the map is. S5 M6: written to <c>LevelDefinition.BurrowSpots</c>.
        /// </summary>
        public Cell[] BossSpots = new Cell[0];

        /// <summary>
        /// S5 M7a: where the rock of each boss spot lies (x, y in cells, fractions allowed, off the field allowed), in
        /// the order of the spots, unmirrored. S5 M7b: the boss comes up out of it and goes straight to where its road
        /// passes the spot, so it lies beside the road at its spot, at most five cells off, with only its own closed
        /// ground and the road between (<c>LevelValidator</c>). Keep them off gates, kill zones, second-line cells and
        /// ore; the ground under them is closed.
        /// </summary>
        public float[][] BossRocks = new float[0][];

        /// <summary>S5 M6 (level 19): the spans that carry a road over a ravine; view only.</summary>
        public SpanSpec[] Spans = new SpanSpec[0];
    }
}
