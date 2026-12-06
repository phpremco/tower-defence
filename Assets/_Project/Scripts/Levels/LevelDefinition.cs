using UnityEngine;
using Game.Core;
using Game.Drones;
using Game.Hero;
using Game.PathObjects;
using Game.Towers;

namespace Game.Levels
{
    /// <summary>
    /// Everything that makes one level, as data: grid, paths, build slots, available towers, waves and look.
    /// A new level is a new asset, not new code.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Level Definition", fileName = "LevelDefinition")]
    public sealed class LevelDefinition : ScriptableObject
    {
        [SerializeField] private string _displayName = "New Level";
        /// <summary>The part of the planet this level takes, as the map names it.</summary>
        [SerializeField] private string _regionName = "";
        /// <summary>The piece of story read before the first wave. Empty means no briefing.</summary>
        [SerializeField] [TextArea(3, 6)] private string _briefing = "";
        [SerializeField] private Vector2Int _gridSize = new Vector2Int(16, 10);
        [SerializeField] [Min(0.1f)] private float _cellSize = 1f;
        [SerializeField] private VisualTheme _theme;
        [SerializeField] private CameraSettings _camera = CameraSettings.Default;
        [SerializeField] private EnemyPath[] _paths = new EnemyPath[0];
        /// <summary>How many cells wide every road is. The waypoints are the first row; extra rows lie to the right of travel.</summary>
        [SerializeField] [Min(1)] private int _roadWidth = 1;
        /// <summary>Open road areas where roads may meet: road cells that belong to no single path.</summary>
        [SerializeField] private Vector2Int[] _plazaCells = new Vector2Int[0];
        [SerializeField] private Vector2Int[] _blockedCells = new Vector2Int[0];
        /// <summary>Round 88i: open ground no tower stands on and no rock marks (the closed approach of a forward-defence map).</summary>
        [SerializeField] private Vector2Int[] _clearedCells = new Vector2Int[0];
        /// <summary>Round 88l: the build cells of the second line (the fallback ground before the base); the ground painter marks them.</summary>
        [SerializeField] private Vector2Int[] _secondLineCells = new Vector2Int[0];
        [SerializeField] private BlockadeSpot[] _blockades = new BlockadeSpot[0];
        [SerializeField] private TerrainPatch[] _terrain = new TerrainPatch[0];
        /// <summary>The ring of ground round raised ground that its slope runs out on; no tower stands on it (<see cref="PlateauSkirt"/>).</summary>
        [SerializeField] private Vector2Int[] _slopeCells = new Vector2Int[0];
        /// <summary>What the landscape does to a tower (reach on high ground); one asset shared by every level.</summary>
        [SerializeField] private TerrainRules _terrainRules;
        [SerializeField] private Vector2Int[] _mineCells = new Vector2Int[0];
        /// <summary>
        /// The rocks and cracks a burrowing boss may surface on (S5 decision D6): cells beside the roads, standing on the
        /// map and marked in the recon view from wave 1, so "build where it comes up" is a plan. Empty on every level
        /// without such a boss: it then burrows to the tower that hurt it most, as it always did.
        /// </summary>
        [SerializeField] private Vector2Int[] _burrowSpots = new Vector2Int[0];
        /// <summary>
        /// S5 M7a: where the rock of each burrow spot lies, in cells (so it may lie between cells or off the field's edge):
        /// beside the road where the boss comes up, never on it. The boss is shown rising there and moving onto the
        /// road; the game itself knows only the spots. The ground under a rock on the field is closed
        /// (<see cref="ClearedCells"/>). Empty: the rocks lie on the spots.
        /// </summary>
        [SerializeField] private Vector2[] _burrowRocks = new Vector2[0];
        /// <summary>S5 M4: what the level is known by (a colonnade, a frozen fall); view only, see <see cref="LevelLandmark"/>.</summary>
        [SerializeField] private LevelLandmark[] _landmarks = new LevelLandmark[0];
        /// <summary>S5 M6, view only: the spans that carry a road over a ravine (Kestrel Drop), see <see cref="RoadSpan"/>.</summary>
        [SerializeField] private RoadSpan[] _spans = new RoadSpan[0];
        /// <summary>
        /// S5 M4, view only: dry shoulder cells of a road's crossing that are drawn under water, so a causeway has
        /// water against it (Prism Causeway). The game's terrain (<see cref="Terrain"/>), build cells and paths do
        /// not know them; only the builders of the field's look read <see cref="ViewTerrain"/>.
        /// </summary>
        [SerializeField] private Vector2Int[] _floodedCells = new Vector2Int[0];
        /// <summary>Where bosses come up: the gate, a pool or the ground. Pool and ground entrances name a cell.</summary>
        [SerializeField] private BossEntrance _bossEntrance;

        [Tooltip("The raid of the level's last boss before its fight (ruling 196): the wave that brings it and the ground road it breaks out on. Wave 0: none.")]
        [SerializeField] private BossRaidSpot _bossRaid;

        /// <summary>Where element creatures come up. Each nest names a cell off the road and the element it belongs to.</summary>
        [SerializeField] private ElementNest[] _nests = new ElementNest[0];
        /// <summary>
        /// The roles of the spawn points (round 81, <see cref="SpawnRole"/>). A ground path is a main path unless its index is
        /// listed here as a surprise path; a nest is a surprise point unless its number (from 1) is listed as a main nest.
        /// </summary>
        [SerializeField] private int[] _surprisePaths = new int[0];
        [SerializeField] private int[] _mainNests = new int[0];
        /// <summary>How the nests open and close per wave and what they and the route gates look like; empty keeps the static ones.</summary>
        [SerializeField] private SpawnOriginDefinition _spawnOrigins;
        [SerializeField] private Texture2D _terrainAlbedo;
        [SerializeField] private Texture2D _terrainEmission;
        /// <summary>Makes every enemy of this level tougher, so later levels are harder before difficulty is applied.</summary>
        [SerializeField] [Min(0.1f)] private float _enemyHealthMultiplier = 1f;

        /// <summary>
        /// The permanent tower upgrade (damage times fire rate, minus one) the balance model expects a Medium player to
        /// bring by now, written by the generator for reference. It does not scale enemies: the wave solver already
        /// sized the waves against it.
        /// </summary>
        [SerializeField] [Range(0f, 1f)] private float _expectedUpgradeBonus;

        /// <summary>
        /// The builder bot's decision for this level, per difficulty (Easy to Psycho; a shorter array repeats its last entry): the
        /// scale on the human target pressure its waves were calibrated to (1 = the curve). Written by the generator from
        /// Tools/PlayTest/wave_tuning.txt; the ledger checks read it so they judge the level against the curve it was given.
        /// </summary>
        [SerializeField] private float[] _balanceTargetScale = { 1f };

        /// <summary>The base's own gun, built out by the permanent base weapon upgrade. May be null.</summary>
        [SerializeField] private TowerDefinition _baseTurret;
        [SerializeField] private HeroDefinition _hero;
        [SerializeField] private DroneDefinition _repairDrone;
        [SerializeField] private DroneDefinition _harvestDrone;
        [SerializeField] private DroneDefinition _attackDrone;
        [SerializeField] private CombineRecipe[] _recipes = new CombineRecipe[0];
        [SerializeField] private PathObjectDefinition[] _pathObjects = new PathObjectDefinition[0];
        [SerializeField] private TowerDefinition[] _availableTowers = new TowerDefinition[0];
        [SerializeField] [Min(0)] private int _startingMoney = 150;

        /// <summary>
        /// The level's own start money per difficulty (round 88e, Remco: "make the start money different per level, then
        /// we can tune difficulty with it without touching the shared ratios"). An entry wins over the shared rule
        /// (<see cref="StartMoneyRule"/>); a difficulty without one starts on the rule. The generator leaves this list alone.
        /// </summary>
        [SerializeField] private LevelStartMoney[] _startMoney = new LevelStartMoney[0];

        /// <summary>
        /// The level's own drone energy at the start per difficulty (S5 Pre-A). An entry wins over the difficulty's figure
        /// (<see cref="StartEnergyRule"/>); a difficulty without one starts on that figure. The generator leaves this list alone.
        /// </summary>
        [SerializeField] private LevelStartEnergy[] _startEnergy = new LevelStartEnergy[0];

        [Tooltip("What the level does on its own over its waves (S5): a lightning strike on marked cells, waves that run as one surge, a squall, a supply pod, a quake. Empty for a level without any.")]
        [SerializeField] private LevelEvent[] _events = new LevelEvent[0];
        [Tooltip("Roads that open or close during the level (S5): a road sealed under a crust, a span that falls. Empty for a level whose roads are open throughout.")]
        [SerializeField] private RouteWindow[] _routes = new RouteWindow[0];
        [SerializeField] [Min(1)] private int _baseHealth = 20;
        [SerializeField] private LevelWaves _waves;
        [SerializeField] private LevelReward _reward;

        /// <summary>Share of base health that must be left for two and for three stars, in that order.</summary>
        [SerializeField] private float[] _starBaseHealthFractions = { 0.5f, 0.9f };

        /// <summary>Dialogues tied to moments in this level, played in array order when several match one moment.</summary>
        [SerializeField] private StoryTrigger[] _story = new StoryTrigger[0];

        public string Id => name;
        public string DisplayName => Loc.Get(_displayName);
        public string RegionName => Loc.Get(_regionName);
        public string Briefing => Loc.Get(_briefing);
        public Vector2Int GridSize => _gridSize;
        public float CellSize => _cellSize;
        public VisualTheme Theme => _theme;
        public CameraSettings Camera => _camera;
        public EnemyPath[] Paths => _paths;
        public int RoadWidth => _roadWidth;
        public Vector2Int[] PlazaCells => _plazaCells;

        /// <summary>Road cells, rows, directions and centre lines, cached because every system that touches the road asks for it.</summary>
        public RoadCorridor Road => _road ??= new RoadCorridor(this);

        /// <summary>Waypoints of the first road path: the main road, which also ends at the base.</summary>
        public Vector2Int[] MainRoad
        {
            get
            {
                for (int i = 0; i < _paths.Length; i++)
                {
                    if (!_paths[i].Flying)
                    {
                        return _paths[i].Waypoints;
                    }
                }

                return new Vector2Int[0];
            }
        }
        /// <summary>Cells where nothing can be built. Every other cell off the road is buildable.</summary>
        public Vector2Int[] BlockedCells => _blockedCells;

        /// <summary>
        /// Open ground kept free of towers: plain to look at (no rock formation, no build pad), so the road beside it stays
        /// in view. A blocked cell carries a rock instead.
        /// </summary>
        public Vector2Int[] ClearedCells => _clearedCells;

        /// <summary>
        /// The second line: the build cells behind the gates where a broken front can still be answered. Ordinary build
        /// ground for the rules; the ground painter draws them as foundation plates so they stand out of the closed ground.
        /// </summary>
        public Vector2Int[] SecondLineCells => _secondLineCells;
        /// <summary>Fixed blockades on the road. Ground enemies stop at them until they are destroyed.</summary>
        public BlockadeSpot[] Blockades => _blockades;

        /// <summary>Resource nodes that collector drones mine for money. They cannot be built on.</summary>
        public Vector2Int[] MineCells => _mineCells;

        /// <summary>The cells a burrowing boss may surface on; empty when the level names none.</summary>
        public Vector2Int[] BurrowSpots => _burrowSpots ?? new Vector2Int[0];

        /// <summary>Cells the rock of a burrow spot takes up round its middle: no decor stands there, and no tower.</summary>
        public const float BurrowRockRadius = 1.1f;

        /// <summary>Cells between where a boss stands after a burrow and the rock it came up out of, at the most: a rock further off is not used.</summary>
        public const float MostBurrowRockCells = 5f;

        /// <summary>Where the rocks of the burrow spots lie, in cells, in the order of the spots; empty when they lie on the spots.</summary>
        public Vector2[] BurrowRocks => _burrowRocks ?? new Vector2[0];

        /// <summary>Where the rock of a burrow spot lies in the world: its own place, or the spot's road point without one.</summary>
        public Vector3 BurrowRockAt(int spot)
        {
            if (spot < BurrowRocks.Length)
            {
                Vector2 cell = BurrowRocks[spot];
                return Grid.CellToWorld(Vector2Int.zero) + new Vector3(cell.x, 0f, cell.y) * CellSize;
            }

            return BurrowSpotAt(spot);
        }

        /// <summary>A burrow spot's own point in the world: the middle of the road at its cell.</summary>
        public Vector3 BurrowSpotAt(int spot)
        {
            Vector2Int own = BurrowSpots[spot];
            return Road.IsRoad(own) ? Road.CentreOf(own) : Grid.CellToWorld(own);
        }

        /// <summary>True when the rock of a burrow spot covers part of this cell.</summary>
        public static bool UnderBurrowRock(Vector2 rock, Vector2Int cell)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(rock.x - cell.x) - 0.5f);
            float dy = Mathf.Max(0f, Mathf.Abs(rock.y - cell.y) - 0.5f);
            return dx * dx + dy * dy < BurrowRockRadius * BurrowRockRadius;
        }
        public LevelLandmark[] Landmarks => _landmarks ?? new LevelLandmark[0];
        public RoadSpan[] Spans => _spans ?? new RoadSpan[0];
        public Vector2Int[] FloodedCells => _floodedCells ?? new Vector2Int[0];

        /// <summary>The terrain as the field is drawn: the game's terrain with the flooded cells as water. The game's own map where a level floods nothing.</summary>
        public TerrainMap ViewTerrain => FloodedCells.Length == 0 ? Terrain : _viewTerrainMap ??= new TerrainMap(WithFlooded());

        /// <summary>How and where the bosses of this level arrive.</summary>
        public BossEntrance BossEntrance => _bossEntrance;

        /// <summary>The raid of the level's last boss before its fight; <see cref="BossRaidSpot.Exists"/> is false on a level without one.</summary>
        public BossRaidSpot BossRaid => _bossRaid;

        /// <summary>The element nests of this level; a spawn group with source Nest picks one that matches its creature.</summary>
        public ElementNest[] Nests => _nests;

        /// <summary>The role of the path with this index: main, unless the level lists it as a surprise path.</summary>
        public SpawnRole RoleOfPath(int index) => System.Array.IndexOf(_surprisePaths, index) >= 0 ? SpawnRole.Surprise : SpawnRole.Main;

        /// <summary>The role of the nest with this number (from 1): a surprise point, unless the level lists it as a main nest.</summary>
        public SpawnRole RoleOfNest(int number) => System.Array.IndexOf(_mainNests, number) >= 0 ? SpawnRole.Main : SpawnRole.Surprise;

        /// <summary>The living spawn origins and gates, or null for the static nests and procedural gates.</summary>
        public SpawnOriginDefinition SpawnOrigins => _spawnOrigins;

        /// <summary>Raised ground and liquids. Liquids cannot hold towers; every other cell is plain ground.</summary>
        public TerrainPatch[] TerrainPatches => _terrain;

        /// <summary>The ring round raised ground its slope runs out on. Nothing can be built on it.</summary>
        public Vector2Int[] SlopeCells => _slopeCells;

        /// <summary>The landscape's rules for towers, or null for a level without any (every cell is then worth the same).</summary>
        public TerrainRules TerrainRules => _terrainRules;

        /// <summary>The ground texture painted ahead of time by the generator, or null to paint it when the level loads.</summary>
        public Texture2D TerrainAlbedo => _terrainAlbedo;

        public Texture2D TerrainEmission => _terrainEmission;

        /// <summary>Lookup built from <see cref="TerrainPatches"/>, cached because several systems ask for it.</summary>
        public TerrainMap Terrain => _terrainMap ??= new TerrainMap(_terrain);

        // S5 M6: a flooded cell is drawn as the liquid nearest to it along a row or a column (a span's banks are
        // ravine, a causeway's shoulders lake); water where none lies within reach.
        private const int FloodReach = 6;
        private static readonly Vector2Int[] FloodSides = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        private TerrainKind FloodKind(Vector2Int cell)
        {
            for (int reach = 1; reach <= FloodReach; reach++)
            {
                foreach (Vector2Int side in FloodSides)
                {
                    TerrainKind kind = Terrain.KindAt(cell + side * reach);
                    if (TerrainMap.IsLiquid(kind))
                    {
                        return kind;
                    }
                }
            }

            return TerrainKind.Water;
        }

        private System.Collections.Generic.IEnumerable<TerrainPatch> WithFlooded()
        {
            foreach (TerrainPatch patch in _terrain)
            {
                yield return patch;
            }

            foreach (Vector2Int cell in FloodedCells)
            {
                if (Terrain.KindAt(cell) == TerrainKind.Ground)
                {
                    yield return new TerrainPatch { Cell = cell, Kind = FloodKind(cell) };
                }
            }
        }

        /// <summary>The commander for this level, or null for a level without one.</summary>
        public float EnemyHealthMultiplier => _enemyHealthMultiplier;
        public float ExpectedUpgradeBonus => _expectedUpgradeBonus;
        public float[] BalanceTargetScale => _balanceTargetScale != null && _balanceTargetScale.Length > 0 ? _balanceTargetScale : new[] { 1f };

        /// <summary>
        /// Everything the level itself adds to enemy health. The permanent upgrades the player brings are no longer a flat
        /// factor here: the wave solver sizes every wave against the upgrades the progression model expects (see
        /// Docs/BALANCE.md), and <see cref="ExpectedUpgradeBonus"/> only reports that expectation.
        /// </summary>
        public float EnemyHealthScale => _enemyHealthMultiplier;

        /// <summary>The balance model's field ease per difficulty (see the field).</summary>
        public TowerDefinition BaseTurret => _baseTurret;
        public HeroDefinition Hero => _hero;

        /// <summary>The kinds of drone this level uses. How many fly comes from permanent upgrades.</summary>
        public DroneDefinition RepairDrone => _repairDrone;
        public DroneDefinition HarvestDrone => _harvestDrone;
        public DroneDefinition AttackDrone => _attackDrone;

        /// <summary>The drone kinds this level offers, in the order the base menu shows them; missing kinds are left out.</summary>
        public DroneDefinition[] Drones
        {
            get
            {
                var list = new System.Collections.Generic.List<DroneDefinition>(3);
                foreach (DroneDefinition drone in new[] { _repairDrone, _harvestDrone, _attackDrone })
                {
                    if (drone != null)
                    {
                        list.Add(drone);
                    }
                }

                return list.ToArray();
            }
        }

        /// <summary>Recipes the player can use in this level to combine neighbouring towers.</summary>
        public CombineRecipe[] Recipes => _recipes;

        /// <summary>Path objects that are for sale in this level.</summary>
        public PathObjectDefinition[] PathObjects => _pathObjects;
        public TowerDefinition[] AvailableTowers => _availableTowers;
        public int StartingMoney => _startingMoney;

        /// <summary>True, with the sum, when this level sets its own start money for the difficulty.</summary>
        public bool TryGetStartMoney(DifficultyProfile difficulty, out int money)
        {
            for (int i = 0; _startMoney != null && i < _startMoney.Length; i++)
            {
                if (difficulty != null && _startMoney[i].Difficulty == difficulty)
                {
                    money = _startMoney[i].Money;
                    return true;
                }
            }

            money = 0;
            return false;
        }

        /// <summary>True, with the amount, when this level sets its own drone energy at the start for the difficulty.</summary>
        public bool TryGetStartEnergy(DifficultyProfile difficulty, out int energy)
        {
            for (int i = 0; _startEnergy != null && i < _startEnergy.Length; i++)
            {
                if (difficulty != null && _startEnergy[i].Difficulty == difficulty)
                {
                    energy = _startEnergy[i].Energy;
                    return true;
                }
            }

            energy = 0;
            return false;
        }

        // A start energy entry is read by its difficulty and capped by that difficulty's store: one that names none, names
        // one twice or holds more than the store can is a typing mistake.
        private string StartEnergyProblem()
        {
            for (int i = 0; _startEnergy != null && i < _startEnergy.Length; i++)
            {
                DifficultyProfile difficulty = _startEnergy[i].Difficulty;
                if (difficulty == null)
                {
                    return $"start energy entry {i + 1} names no difficulty";
                }

                if (_startEnergy[i].Energy < 0 || _startEnergy[i].Energy > difficulty.DroneEnergyCap)
                {
                    return $"start energy {_startEnergy[i].Energy} on {difficulty.name} is outside 0 to the store's cap of {difficulty.DroneEnergyCap}";
                }

                for (int j = 0; j < i; j++)
                {
                    if (_startEnergy[j].Difficulty == difficulty)
                    {
                        return $"start energy is set twice for {difficulty.name}";
                    }
                }
            }

            return null;
        }
        public int BaseHealth => _baseHealth;
        /// <summary>The asset that holds every wave of this level, or null for a level without waves.</summary>
        public LevelWaves Waves => _waves;
        public DifficultyWaves[] DifficultyWaves => _waves != null ? _waves.Sets : NoWaves;
        public LevelReward Reward => _reward;
        public float[] StarBaseHealthFractions => _starBaseHealthFractions;
        public StoryTrigger[] StoryTriggers => _story ?? NoStory;

        public GridMap Grid => new GridMap(_gridSize, _cellSize);

        /// <summary>The level's own events over its waves (<see cref="LevelEventSchedule"/>); empty for most levels.</summary>
        public LevelEvent[] Events => _events ?? NoEvents;

        private static readonly LevelEvent[] NoEvents = new LevelEvent[0];

        /// <summary>The roads that open or close during the level (<see cref="RouteSchedule"/>); empty for most levels.</summary>
        public RouteWindow[] Routes => _routes ?? NoRoutes;

        private static readonly RouteWindow[] NoRoutes = new RouteWindow[0];

        // A window's own numbers and its path; RouteChecks holds the windows to the roads' gates and to the waves.
        private string RouteProblem()
        {
            for (int i = 0; _routes != null && i < _routes.Length; i++)
            {
                if (_routes[i] == null)
                {
                    return "an empty road window";
                }

                string problem = _routes[i].Problem();
                if (problem != null)
                {
                    return problem;
                }

                int path = _routes[i].PathIndex;
                if (path >= _paths.Length || _paths[path].Flying)
                {
                    return $"a road window names path {path}, which is no ground path of the level";
                }
            }

            return null;
        }

        /// <summary>
        /// Null when the level's boss raid fits every wave set it stores (before the last wave, on a ground road) and that
        /// set's last wave brings a boss with a fight of its own to raid; otherwise what is wrong.
        /// </summary>
        public string RaidProblem()
        {
            if (!_bossRaid.Exists)
            {
                return null;
            }

            foreach (DifficultyWaves set in DifficultyWaves)
            {
                if (set.Waves == null || set.Waves.Length == 0)
                {
                    continue;
                }

                string problem = _bossRaid.Problem(set.Waves.Length, _paths);
                if (problem != null)
                {
                    return problem;
                }

                if (BossRaidSpot.FinaleBoss(set.Waves) == null)
                {
                    return $"the boss raid on wave {_bossRaid.Wave} has no boss to send: the last wave brings no continent boss.";
                }
            }

            return null;
        }

        // An event is read against the longest wave set the level stores: one that spans waves the level has not, or
        // marks a cell off the map, is a typing mistake.
        private string EventProblem()
        {
            int waves = 0;
            foreach (DifficultyWaves set in DifficultyWaves)
            {
                waves = Mathf.Max(waves, set.Waves != null ? set.Waves.Length : 0);
            }

            for (int i = 0; _events != null && i < _events.Length; i++)
            {
                string problem = _events[i] != null ? _events[i].Problem(waves, Grid) : "an empty event";
                if (problem != null)
                {
                    return problem;
                }
            }

            return null;
        }

        /// <summary>Size of the playing field in world units.</summary>
        public Vector2 WorldSize => new Vector2(_gridSize.x * _cellSize, _gridSize.y * _cellSize);

        /// <summary>Returns the waves for a difficulty, or null when the level has none for it.</summary>
        public WaveDefinition[] GetWaves(DifficultyProfile difficulty) => _waves != null ? _waves.For(difficulty) : null;

        /// <summary>Basic checks that every level needs. LevelValidator adds the gameplay checks.</summary>
        public bool IsValid(out string error)
        {
            if (string.IsNullOrWhiteSpace(_displayName))
            {
                error = "Display name is empty.";
                return false;
            }

            if (_gridSize.x <= 0 || _gridSize.y <= 0)
            {
                error = "Grid size must be positive.";
                return false;
            }

            if (_theme == null)
            {
                error = "Visual theme is missing.";
                return false;
            }

            return SpawnRolesAreValid(out error);
        }

        // A surprise path is a ground path of the level and never the only one; a main nest is a nest of the level.
        private bool SpawnRolesAreValid(out string error)
        {
            int mainGround = 0;
            for (int i = 0; i < _paths.Length; i++)
            {
                mainGround += !_paths[i].Flying && RoleOfPath(i) == SpawnRole.Main ? 1 : 0;
            }

            foreach (int index in _surprisePaths)
            {
                if (index < 0 || index >= _paths.Length || _paths[index].Flying)
                {
                    error = $"Surprise path {index} is not a ground path of the level.";
                    return false;
                }
            }

            if (_surprisePaths.Length > 0 && mainGround == 0)
            {
                error = "Every ground path is a surprise path: a level needs a main path.";
                return false;
            }

            foreach (int number in _mainNests)
            {
                if (number < 1 || number > _nests.Length)
                {
                    error = $"Main nest {number} is not a nest of the level.";
                    return false;
                }
            }

            error = null;
            return true;
        }

        [System.NonSerialized] private TerrainMap _terrainMap;
        [System.NonSerialized] private TerrainMap _viewTerrainMap;
        [System.NonSerialized] private RoadCorridor _road;
        private static readonly DifficultyWaves[] NoWaves = new DifficultyWaves[0];
        private static readonly StoryTrigger[] NoStory = new StoryTrigger[0];

        // Only a saved level is judged: tests and tools build in-memory levels field by field, and a half-built one is not an
        // error in the data (it filled the console with "LevelDefinition '' is invalid" during the EditMode run).
#if UNITY_EDITOR
        private bool IsDataAsset => UnityEditor.EditorUtility.IsPersistent(this);
#else
        private bool IsDataAsset => true;
#endif

        private void OnValidate()
        {
            _terrainMap = null;
            _viewTerrainMap = null;
            _road = null;
            if (IsDataAsset && !IsValid(out string error))
            {
                Debug.LogWarning($"LevelDefinition '{name}' is invalid: {error}", this);
            }

            string eventProblem = _events != null && _events.Length > 0 ? EventProblem() : null;
            if (eventProblem != null)
            {
                Debug.LogWarning($"LevelDefinition '{name}': {eventProblem}", this);
            }

            string raidProblem = RaidProblem();
            if (raidProblem != null)
            {
                Debug.LogWarning($"LevelDefinition '{name}': {raidProblem}", this);
            }

            string routeProblem = _routes != null && _routes.Length > 0 ? RouteProblem() : null;
            if (routeProblem != null)
            {
                Debug.LogWarning($"LevelDefinition '{name}': {routeProblem}", this);
            }

            string energyProblem = StartEnergyProblem();
            if (energyProblem != null)
            {
                Debug.LogWarning($"LevelDefinition '{name}': {energyProblem}", this);
            }

            for (int i = 0; _story != null && i < _story.Length; i++)
            {
                string problem = _story[i].Problem();
                if (problem != null)
                {
                    Debug.LogWarning($"LevelDefinition '{name}': story trigger {i + 1} ({_story[i].Kind}) {problem}", this);
                }
            }
        }
    }
}




