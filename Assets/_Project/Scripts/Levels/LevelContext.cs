using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Drones;
using Game.Economy;
using Game.Enemies;
using Game.PathObjects;
using Game.Hero;
using Game.Towers;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// Shared state of the level being played. Controllers write to it and raise events; the HUD reads it.
    /// Gameplay never references the HUD.
    /// </summary>
    public sealed class LevelContext
    {
        private readonly Dictionary<string, PlayerModifiers> _towerModifiers;
        // The same owner set the clock uses: closing one overlay never frees the camera while another still covers it.
        private readonly TimeHolds _cameraHolds = new TimeHolds();
        private readonly TimeHolds _waveCallHolds = new TimeHolds();

        public LevelContext(
            LevelDefinition level,
            DifficultyProfile difficulty,
            Wallet wallet,
            Health baseHealth,
            TargetRegistry targets,
            StructureRegistry structures,
            ProjectilePool projectiles,
            IReadOnlyList<TowerDefinition> allTowers,
            IReadOnlyList<TowerDefinition> availableTowers,
            Dictionary<string, PlayerModifiers> towerModifiers,
            int waveCount,
            bool fastForwardAllowed)
        {
            Level = level;
            Difficulty = difficulty;
            Wallet = wallet;
            BaseHealth = baseHealth;
            Targets = targets;
            Structures = structures;
            Projectiles = projectiles;
            AllTowers = allTowers;
            AvailableTowers = availableTowers;
            _towerModifiers = towerModifiers;
            WaveCount = waveCount;
            FastForwardAllowed = fastForwardAllowed;
            AvailablePathObjects = level.PathObjects;
            Recipes = RecipeRules.Offered(level, null, availableTowers);
            DroneEnergy = difficulty != null
                ? new DroneEnergy(StartEnergyRule.For(level, difficulty), difficulty.DroneEnergyPerSecond, difficulty.DroneEnergyPerWave, difficulty.DroneEnergyCap, wallet != null && wallet.Infinite)
                : DroneEnergy.None();
        }

        public LevelDefinition Level { get; }
        public DifficultyProfile Difficulty { get; }
        public Wallet Wallet { get; }

        /// <summary>
        /// Round 88t: what drones are bought with. It builds up by itself during the level at the difficulty's rate
        /// (the drone controller keeps its clock); money never buys a drone.
        /// </summary>
        public DroneEnergy DroneEnergy { get; }
        public Health BaseHealth { get; }

        /// <summary>The base as a structure on the field: it blocks the end of the road and takes the hits.</summary>
        public BaseStructure Base { get; set; }
        public TargetRegistry Targets { get; }
        public StructureRegistry Structures { get; }
        public ProjectilePool Projectiles { get; }

        /// <summary>Every tower this level offers, including ones the player has not unlocked yet.</summary>
        public IReadOnlyList<TowerDefinition> AllTowers { get; }

        /// <summary>The towers the player may build right now.</summary>
        public IReadOnlyList<TowerDefinition> AvailableTowers { get; }

        /// <summary>Permanent upgrades that do not belong to one tower: base, blockades and hero.</summary>
        public PlayerModifiers GlobalModifiers { get; set; } = PlayerModifiers.None;

        /// <summary>Developer mode's expected player this level is played with (<see cref="ExpectedPlayerKit"/>), or null for the save's own upgrades.</summary>
        public ProgressService DevKit { get; set; }

        public int WaveCount { get; }

        /// <summary>
        /// Developer mode lets tests and tools fast-forward a wave: the rest of the running wave comes out at once and the next
        /// wave starts, with no bonus and none of the call rules (round 73; it was the skip wave of rounds 71-72).
        /// </summary>
        public bool FastForwardAllowed { get; }

        /// <summary>Number of the wave that started most recently, zero before the first wave.</summary>
        public int WaveNumber { get; set; }

        /// <summary>
        /// The wave that starts next (the one a call would bring), or null once the last wave has started. The wave preview
        /// reads it; the level controller keeps it up to date.
        /// </summary>
        public WaveDefinition NextWave { get; set; }

        public LevelOutcome Outcome { get; set; }

        /// <summary>Set once the level has ended.</summary>
        public LevelResult Result { get; set; }

        public bool Paused { get; set; }

        /// <summary>True while an overlay (briefing, codex, recon, dialogue) holds the game clock. Mirrored by the time controller.</summary>
        public bool Held { get; set; }

        /// <summary>
        /// Gameplay input (placing, hero actions, calling a wave, game speed) is ignored while this is true, so a key
        /// press meant for an overlay never also acts on the field underneath.
        /// </summary>
        public bool InputBlocked => Paused || Held;

        /// <summary>Shows the moments of the level the player must not miss; null in a level that shows none (bots, tools, tests).</summary>
        public FocusDirector Focus { get; set; }

        /// <summary>True while such a moment has the screen; the game is held as well, and the build cursor stays where it is.</summary>
        public bool FocusActive { get; set; }

        /// <summary>
        /// A boss has shown itself for its cameo and is gone again: after its focus moment, or once it dived when the
        /// level plays the cameo without one.
        /// </summary>
        public GameEvent BossCameoShown { get; } = new GameEvent();

        /// <summary>
        /// True while an overlay that covers the field (the codex) is open: the camera then ignores the player's zoom and
        /// pan, so a scroll meant for the overlay's list never moves the view underneath. The pause menu does not block it,
        /// so a paused player can still look around.
        /// </summary>
        public bool CameraBlocked => _cameraHolds.IsHeld;

        /// <summary>Blocks the player's camera input under this owner until <see cref="UnblockCamera"/>; several owners may hold at once.</summary>
        public void BlockCamera(object owner) => _cameraHolds.Acquire(owner);

        public void UnblockCamera(object owner) => _cameraHolds.Release(owner);

        /// <summary>A practice run (the developer boss arena): winning or losing pays nothing and saves nothing.</summary>
        public bool Practice { get; set; }

        /// <summary>Whether this run plays story dialogues. The campaign flow allows it; tests and tools do not.</summary>
        public bool StoryEnabled { get; set; }

        /// <summary>Whether the hero meets the continent bosses with their intro beat and barks (Docs/BOSS_INTROS.md).</summary>
        public bool BossIntros { get; set; }

        /// <summary>True while a dialogue plays or waits to play. The result screen waits for it to clear.</summary>
        public bool StoryBusy { get; set; }

        /// <summary>The level's dialogue player. The HUD sets its presenter; until then the level queues no story.</summary>
        public DialoguePlayer Dialogue { get; set; }

        /// <summary>True while the level waits for the player to read the briefing and deploy.</summary>
        public bool BriefingPending { get; set; }

        /// <summary>True while the recon fly-over before the first wave is still to be shown.</summary>
        public bool ReconPending { get; set; }

        public TowerDefinition SelectedTower { get; set; }

        public PlacementMode Mode { get; set; }

        /// <summary>The grid cell under the placement cursor (mouse or gamepad), for views that follow it.</summary>
        public Vector2Int CursorCell { get; set; }

        /// <summary>The placed tower whose action icons are open, or null.</summary>
        public Tower SelectedPlacedTower { get; set; }

        /// <summary>Short message about the current placement, such as why a spot is not allowed. Empty when idle.</summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>Seconds until the next wave begins, or zero while a wave is spawning.</summary>
        public float NextWaveCountdown { get; set; }

        /// <summary>Set by the HUD every frame so a click on a HUD icon does not also act on the field.</summary>
        public bool PointerOverUi { get; set; }

        /// <summary>True while the overview is held or easing back: a click then picks where the camera goes, never a cell.</summary>
        public bool OverviewActive { get; set; }

        /// <summary>Raised whenever something the HUD shows has changed.</summary>
        public GameEvent Changed { get; } = new GameEvent();

        /// <summary>Indices of the flying paths the current or upcoming wave will use. Only these routes are drawn.</summary>
        public HashSet<int> ActiveRoutes { get; } = new HashSet<int>();

        public GameEvent RoutesChanged { get; } = new GameEvent();

        public GameEvent UpgradeRequested { get; } = new GameEvent();
        public GameEvent RepairRequested { get; } = new GameEvent();
        public GameEvent SellRequested { get; } = new GameEvent();

        /// <summary>Raised by the tower menu: put the repair crew on the selected structure first, or stop doing so (round 88g).</summary>
        public GameEvent RepairFocusRequested { get; } = new GameEvent();

        /// <summary>Raised with the structure whose mark for the repair crew was set or cleared, by the player or by its wreck.</summary>
        public GameEvent<Tower> RepairFocusChanged { get; } = new GameEvent<Tower>();
        /// <summary>The player asks to call the next wave in now, on top of the creatures on the field (any player; the rules decide).</summary>
        public GameEvent CallWaveRequested { get; } = new GameEvent();

        /// <summary>Developer fast-forward, ignored unless <see cref="FastForwardAllowed"/>.</summary>
        public GameEvent FastForwardWaveRequested { get; } = new GameEvent();

        /// <summary>Why the next wave cannot be called now, or <see cref="Levels.WaveCallBlock.None"/>; updated by the level controller every frame.</summary>
        public WaveCallBlock WaveCallBlock { get; set; } = WaveCallBlock.LevelOver;

        public bool CanCallWave => WaveCallBlock == WaveCallBlock.None;

        /// <summary>Raised with the bonus when a wave was called early (zero when the countdown had less than a coin left).</summary>
        public GameEvent<int> WaveCalledEarly { get; } = new GameEvent<int>();

        /// <summary>True while a beat that must not be cut short (a boss intro) holds the wave call.</summary>
        public bool WaveCallHeld => _waveCallHolds.IsHeld;

        /// <summary>Holds the wave call under this owner until <see cref="ReleaseWaveCall"/>; several owners may hold at once.</summary>
        public void HoldWaveCall(object owner) => _waveCallHolds.Acquire(owner);

        public void ReleaseWaveCall(object owner) => _waveCallHolds.Release(owner);

        /// <summary>Raised whenever an enemy is defeated, for audio and effects.</summary>
        public GameEvent EnemyDefeated { get; } = new GameEvent();

        /// <summary>The commander, or null when the level has none.</summary>
        public Commander Hero { get; set; }

        /// <summary>Display names of the hero's posts, in the order the hero indexes them.</summary>
        public string[] HeroPostNames { get; set; } = new string[0];

        /// <summary>The hero perks the player has unlocked, applied when the hero is created.</summary>
        public IReadOnlyCollection<HeroPerkDefinition> HeroPerks { get; set; } = new HeroPerkDefinition[0];

        /// <summary>Asks the hero to take up the post of the placed tower that is currently selected.</summary>
        public GameEvent HeroSendRequested { get; } = new GameEvent();

        /// <summary>Asks the camera to glide to a point on the ground, as when the hero is sent to a post.</summary>
        public GameEvent<Vector3> CameraFocusRequested { get; } = new GameEvent<Vector3>();

        /// <summary>Raised with the enemy that was just defeated, while its position and definition are still valid.</summary>
        public GameEvent<Enemy> EnemyKilled { get; } = new GameEvent<Enemy>();

        /// <summary>Raised with every enemy as it enters the field.</summary>
        public GameEvent<Enemy> EnemySpawned { get; } = new GameEvent<Enemy>();

        /// <summary>A creature came through the gate of the path with this index.</summary>
        public GameEvent<int> GateSpawned { get; } = new GameEvent<int>();

        /// <summary>The cycle of the level's spawn origins (its nests), or null when the level keeps static nests.</summary>
        public OriginDirector Origins { get; set; }

        /// <summary>Raised with the place an enemy hit a tower, blockade or the base.</summary>
        public GameEvent<Vector3> StructureHit { get; } = new GameEvent<Vector3>();

        /// <summary>A boss smashed a piece of decoration off the road (a crystal, a plant, a rock) at this point.</summary>
        public GameEvent<Vector3> DecorSmashed { get; } = new GameEvent<Vector3>();

        /// <summary>Raised with the position of a tower or gate that has just been destroyed.</summary>
        public GameEvent<Vector3> StructureWrecked { get; } = new GameEvent<Vector3>();

        /// <summary>Raised with the tower or gate that has just been destroyed, for sounds that differ between the two.</summary>
        public GameEvent<Tower> TowerWrecked { get; } = new GameEvent<Tower>();

        /// <summary>Raised when a wave begins spawning.</summary>
        public GameEvent WaveStarted { get; } = new GameEvent();

        /// <summary>Raised with a wave's number when its last creature has come out (round 88t: the drone energy of a wave).</summary>
        public GameEvent<int> WaveFinished { get; } = new GameEvent<int>();

        /// <summary>True while the wave that started last carries a boss of its own.</summary>
        public bool BossWave { get; set; }

        /// <summary>The boss the running wave brings, or the one an earlier wave brought while it lives; null otherwise.</summary>
        public EnemyDefinition ComingBoss { get; set; }

        /// <summary>Where the boss the last boss alarm was for really comes up: its road, its pool or the ground (round PT2).</summary>
        public BossApproach BossApproach { get; set; }

        /// <summary>
        /// The boss of an earlier wave that is still on the field while the running wave brings none; null otherwise. The HUD
        /// names it instead of calling the wave a boss wave.
        /// </summary>
        public EnemyDefinition LingeringBoss => !BossWave && BossesAlive > 0 ? ComingBoss : null;

        /// <summary>Raised when a wave with a boss in it begins, before the boss itself appears.</summary>
        public GameEvent BossWaveStarted { get; } = new GameEvent();

        /// <summary>Creatures alive on the field right now (the HUD counts them during a surge).</summary>
        public int Contacts { get; set; }

        /// <summary>The level's own events (lightning, a surge of waves): views and the HUD listen to it. Never null once the level runs.</summary>
        public LevelEventSchedule Events { get; set; }

        /// <summary>The roads that open or close during the level (S5): views and the HUD listen to it. Never null once the level runs.</summary>
        public RouteSchedule Routes { get; set; }

        /// <summary>
        /// True while a squall hides the wave that starts next (S5, <see cref="LevelEventSchedule.HidesPreview"/>): the
        /// preview, the split per road and every call of where it leans stay blank.
        /// </summary>
        public bool NextWaveHidden => Events != null && NextWave != null && Events.HidesPreview(WaveNumber + 1);

        /// <summary>
        /// The wave that starts next as far as anyone may know it: <see cref="NextWave"/>, or null while a squall
        /// hides it. THE gate of the whiteout: the HUD's preview, the lean marker, Voss's swing call, the flight
        /// routes drawn ahead of a raid and the probe bots all read the coming wave through this and nothing else,
        /// so what a player cannot see no reader can. Only the level controller, which has to start the wave, reads
        /// <see cref="NextWave"/> itself.
        /// </summary>
        public WaveDefinition PreviewWave => NextWaveHidden ? null : NextWave;

        /// <summary>How many bosses are on the field right now.</summary>
        public int BossesAlive { get; set; }

        /// <summary>What a boss left its raid with (ruling 196): its fight in the last wave starts with no more.</summary>
        public BossCarry BossCarry { get; } = new BossCarry();

        /// <summary>Raised with the place when a raiding boss has dived away for good: no kill, no bounty, the level goes on.</summary>
        public GameEvent<Vector3> BossRaidEnded { get; } = new GameEvent<Vector3>();

        /// <summary>Raised each time a boss begins to roar (its Roar clip starts), for whoever makes it heard (ruling 197).</summary>
        public GameEvent<BossRoar> BossRoared { get; } = new GameEvent<BossRoar>();

        /// <summary>Raised when a burrowing boss is about to break out of the ground on another road: where and how soon.</summary>
        public GameEvent<SurfaceWarning> BossSurfaceWarned { get; } = new GameEvent<SurfaceWarning>();

        /// <summary>Raised with the place of each support creature that flees into the ground when its boss is gone.</summary>
        public GameEvent<Vector3> BossSupportFled { get; } = new GameEvent<Vector3>();

        /// <summary>Raised with the place when a burrowing boss breaks out of the ground after a burrow.</summary>
        public GameEvent<Vector3> BossSurfaced { get; } = new GameEvent<Vector3>();

        /// <summary>Raised with the centre of a boss shockwave, for the camera and audio.</summary>
        public GameEvent<Vector3> BossPulsed { get; } = new GameEvent<Vector3>();

        /// <summary>Raised when a boss laser switches on (true) or off (false).</summary>
        public GameEvent<bool> BossLaserChanged { get; } = new GameEvent<bool>();

        /// <summary>Raised with the boss position when it releases minions.</summary>
        public GameEvent<Vector3> BossMinionsReleased { get; } = new GameEvent<Vector3>();

        /// <summary>Raised with the launch point whenever a boss hurls a volley of bolts.</summary>
        public GameEvent<Vector3> BossVolleyed { get; } = new GameEvent<Vector3>();

        /// <summary>Raised with the boss position whenever it rallies the field.</summary>
        public GameEvent<Vector3> BossRallied { get; } = new GameEvent<Vector3>();

        /// <summary>Raised with the strength of a continent boss's real impact (breaking out, a throw), for one short camera kick.</summary>
        public GameEvent<float> BossImpact { get; } = new GameEvent<float>();

        /// <summary>Raised with the place of a rift behind the defence gate when Voss warns about it (the HUD points at it).</summary>
        public GameEvent<Vector3> RearNestWarned { get; } = new GameEvent<Vector3>();


        /// <summary>Raised where a surprise comes out: the first creature out of a surprise spawn point or a nest behind the gate after a silence (the radar and the HUD ping it, <see cref="SurpriseWatch"/>).</summary>
        public GameEvent<Vector3> SurpriseSpotted { get; } = new GameEvent<Vector3>();

        /// <summary>The ground itself changed at this point (a span cracks or falls): the screen points at it as at a surprise, without its sound.</summary>
        public GameEvent<Vector3> PlaceCalled { get; } = new GameEvent<Vector3>();

        /// <summary>Raised with the gate a boss is heading for to freeze it (the haze and the crack of the ice).</summary>
        public GameEvent<Vector3> BossGateWarned { get; } = new GameEvent<Vector3>();

        /// <summary>Raised with a gate a boss has just breathed into an ice block.</summary>
        public GameEvent<Vector3> BossGateFrozen { get; } = new GameEvent<Vector3>();

        /// <summary>Raised where a boss opens up to fire its spores (the sweet rising sound of the telegraph).</summary>
        public GameEvent<Vector3> BossBloomed { get; } = new GameEvent<Vector3>();

        /// <summary>Raised where a boss bursts into its shards.</summary>
        public GameEvent<Vector3> BossSplit { get; } = new GameEvent<Vector3>();

        /// <summary>Raised with ORA's line when a boss has learned a weapon (the HUD shows it under the boss bar).</summary>
        public GameEvent<string> BossAdapted { get; } = new GameEvent<string>();

        /// <summary>The tower type a boss has learned and takes only a share from, for the boss bar; null when none.</summary>
        public TowerDefinition BossDampened { get; set; }

        /// <summary>Build pads nothing may be built on right now (overgrown by a boss's spores).</summary>
        public HashSet<Vector2Int> ClosedPads { get; } = new HashSet<Vector2Int>();

        /// <summary>How loud the ground rumbles under a burrowing boss right now, 0 to 1; audio swells with it.</summary>
        public float BossRumble { get; set; }

        /// <summary>Confirmations of the player's actions on the field, for audio and effects.</summary>
        public GameEvent TowerBuilt { get; } = new GameEvent();
        public GameEvent TowerUpgraded { get; } = new GameEvent();
        public GameEvent TowerRepaired { get; } = new GameEvent();
        public GameEvent TowerSold { get; } = new GameEvent();
        public GameEvent PathObjectPlaced { get; } = new GameEvent();

        /// <summary>Raised instead of a sale when a wreck is cleared for scrap.</summary>
        public GameEvent TowerScrapped { get; } = new GameEvent();

        /// <summary>Raised with every path object as it lands on the field, so audio can follow it until it is used up.</summary>
        public GameEvent<PathObject> PathObjectSpawned { get; } = new GameEvent<PathObject>();

        /// <summary>Raised with the definition of a mine or barrel that has just gone off.</summary>
        public GameEvent<PathObjectDefinition> PathObjectTriggered { get; } = new GameEvent<PathObjectDefinition>();

        /// <summary>The HUD asks for a drone of the given type; the drone controller buys it if energy and room allow.</summary>
        public GameEvent<DroneDefinition> DroneRequested { get; } = new GameEvent<DroneDefinition>();

        private readonly Dictionary<DroneDefinition, int> _activeDrones = new Dictionary<DroneDefinition, int>();

        private readonly Dictionary<string, DroneModifiers> _droneModifiers = new Dictionary<string, DroneModifiers>();

        /// <summary>Stores the permanent upgrades of one drone type, by the drone asset name.</summary>
        public void SetDroneModifiers(string droneId, DroneModifiers modifiers) => _droneModifiers[droneId] = modifiers;

        public DroneModifiers ModifiersFor(DroneDefinition drone)
        {
            return drone != null && _droneModifiers.TryGetValue(drone.name, out DroneModifiers modifiers) ? modifiers : DroneModifiers.None;
        }

        /// <summary>How many drones of this type may fly at once, upgrades included.</summary>
        public int MaxDrones(DroneDefinition drone) => drone == null ? 0 : drone.MaxActive + ModifiersFor(drone).ExtraCount;

        public int ActiveDrones(DroneDefinition definition) => definition != null && _activeDrones.TryGetValue(definition, out int count) ? count : 0;

        public void SetActiveDrones(DroneDefinition definition, int count) => _activeDrones[definition] = count;

        /// <summary>
        /// Round 88t: true when a drone of this type can be launched now: a bay is free and the drone energy in store
        /// covers its price. Money plays no part. The card of the Drones panel is lit by this and the launch checks it.
        /// </summary>
        public bool CanLaunch(DroneDefinition drone) => drone != null && ActiveDrones(drone) < MaxDrones(drone) && DroneEnergy.CanAfford(drone.EnergyCost);

        /// <summary>Raised when the number of flying drones changes, so the HUD can grey out a full type.</summary>
        public GameEvent DronesChanged { get; } = new GameEvent();

        /// <summary>Raised with every drone as it is launched, so the base can open a bay for it.</summary>
        public GameEvent<Drone> DroneLaunched { get; } = new GameEvent<Drone>();

        /// <summary>The path object that is chosen for placing, or null when towers are being placed.</summary>
        public PathObjectDefinition SelectedPathObject { get; set; }

        /// <summary>Path objects the level sells, in the order of the bar.</summary>
        public IReadOnlyList<PathObjectDefinition> AvailablePathObjects { get; private set; }

        /// <summary>The supply of the street weapons that have a limit or a cooldown (the Decoy Beacon); the others are always in stock.</summary>
        public PathObjectStock Stock { get; } = new PathObjectStock();

        /// <summary>Narrows the street weapons on offer to the loadout the player chose for this level.</summary>
        public void SetLoadout(IReadOnlyList<PathObjectDefinition> loadout) => AvailablePathObjects = loadout;

        /// <summary>
        /// The weapon combinations on offer in this level: the level's list, kept to what the player knows once the
        /// bootstrapper has read the progress (<see cref="RecipeRules"/>), and to those with both guns on the build bar.
        /// </summary>
        public IReadOnlyList<CombineRecipe> Recipes { get; private set; }

        /// <summary>Narrows the combinations to what the player knows.</summary>
        public void SetRecipes(IReadOnlyList<CombineRecipe> recipes) => Recipes = recipes;

        /// <summary>The recipe the selected placed tower can use with a neighbour right now, or null.</summary>
        public CombineRecipe CombineOffer { get; set; }

        /// <summary>Asks to combine the selected placed tower with its neighbour.</summary>
        public GameEvent CombineRequested { get; } = new GameEvent();

        /// <summary>Asks to use the hero ability in a slot; the hero controller checks the gates and takes the price.</summary>
        public GameEvent<int> HeroAbilityRequested { get; } = new GameEvent<int>();

        /// <summary>
        /// C2-F5b: the ability slot whose HUD button the pointer holds down now, or -1. The HUD sets it while a mouse
        /// button is down on a button that can charge (Charged Slash), so the mouse can hold it like the key or trigger.
        /// </summary>
        public int HeroAbilityPointerHeld { get; set; } = -1;

        /// <summary>Asks to send the hero to a post by index; the hero controller checks the gates, as for the abilities.</summary>
        public GameEvent<int> HeroPostRequested { get; } = new GameEvent<int>();

        /// <summary>The grid cell where the hero stands for each post, in the same order as the post names.</summary>
        public Vector2Int[] HeroPostCells { get; set; } = new Vector2Int[0];

        /// <summary>The post whose spot the player clicked, or -1. Opens the hero panel or the "move here" icon.</summary>
        public int HeroMenuPost { get; set; } = -1;

        /// <summary>True while the drone panel has the gamepad focus: confirming on the base doorstep gives it, cancel takes it.</summary>
        public bool BaseMenuOpen { get; set; }

        public PlayerModifiers ModifiersFor(TowerDefinition tower)
        {
            return _towerModifiers.TryGetValue(tower.Id, out PlayerModifiers modifiers) ? modifiers : PlayerModifiers.None;
        }

        public bool IsUnlocked(TowerDefinition tower)
        {
            for (int i = 0; i < AvailableTowers.Count; i++)
            {
                if (AvailableTowers[i] == tower)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Selects a tower to build. Ignored for towers that are not unlocked.</summary>
        /// <summary>Raised when the player picks something to build, so the preview appears at once.</summary>
        public GameEvent SelectionChanged { get; } = new GameEvent();

        // Picking a card starts placing right away: the preview follows the cursor until it is confirmed or cancelled.
        public void SelectTower(TowerDefinition tower)
        {
            if (tower == null || !IsUnlocked(tower))
            {
                return;
            }

            SelectedTower = tower;
            SelectedPathObject = null;
            StartPlacing();
        }

        /// <summary>Selects a path object to place instead of a tower.</summary>
        public void SelectPathObject(PathObjectDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            SelectedPathObject = definition;
            StartPlacing();
        }

        private void StartPlacing()
        {
            if (Mode == PlacementMode.Browsing)
            {
                Mode = PlacementMode.Placing;
            }

            SelectionChanged.Raise();
            Changed.Raise();
        }
    }
}

