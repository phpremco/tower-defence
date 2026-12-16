using System.Collections.Generic;
using Game.Core;
using Game.PathObjects;
using Game.Platform;
using Game.Towers;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// The player's hands on the field. Towers go on any buildable cell. Confirming on an empty cell starts placing:
    /// a preview with its range follows the cursor and a second confirm builds it. Confirming on a tower opens its
    /// action icons (upgrade, repair, sell). Works with stick, d-pad, WASD and mouse.
    /// </summary>
    public sealed class PlacementController : MonoBehaviour
    {
        private const float StickThreshold = 0.5f;
        // How finely a parking roller's road is looked at for the base's footprint (round FIX1): a tenth of a cell.
        private const float ParkSampleCells = 0.1f;
        public const int BaseTurretSides = 2;

        // C2-F1: the turn that takes a front mount of the base to its mirror on the back.
        private const float BackTurn = 180f;
        private const int BaseTurretSearchCells = 4;
        private const float StickRepeatSeconds = 0.16f;
        private const float PointerMovedPixels = 1f;
        private const float PointerActiveSeconds = 2f;
        private const float MarkerHeight = 0.06f;
        private const float MarkerCellFraction = 0.96f;

        // The marker on a build cell is the footprint of a pedestal, standing where the tower would stand.
        private const float MarkerFootprintCells = 0.7f;
        // Kept under 0.3, otherwise a shifted pedestal (0.7 cells wide) runs into a tower on the next cell.
        private const float RoadClearanceCells = 0.15f;

        // A pedestal shifted the full clearance hangs a little into the next cell, so when that cell is water,
        // a cliff edge, a rock or the edge of the map the tower only moves as far as its own cell allows.
        private const float FittedClearanceCells = 0.05f;
        private static readonly Vector2Int[] Neighbours = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        private const float MarkerEmission = 1.6f;

        // What the pointer can hit before the ground: every structure as a column the size of its drawn model, measured
        // from its renderers at most once a second (models swap on an upgrade, a wreck or a rebuild).
        private const float ColumnRefreshSeconds = 1f;
        private const float DefaultColumnHeightCells = 1.4f;
        private const float MinColumnRadiusCells = 0.3f;
        private const float MaxColumnRadiusCells = 0.5f;

        // The cursor is a soft tint while browsing (a gamepad needs to see where it is) and firmer while placing.
        private const float BrowsingAlpha = 0.28f;
        private const float PlacingAlpha = 0.55f;
        // The painted cursor carries its own falloff and halo, so it shows at a fuller strength.
        private const float PaintedBrowsingAlpha = 0.5f;
        private const float PaintedPlacingAlpha = 0.9f;
        private static readonly Color ValidColor = new Color(0.3f, 1f, 0.8f);
        private static readonly Color InvalidColor = new Color(1f, 0.3f, 0.25f);
        private static readonly Color TowerColor = new Color(1f, 0.9f, 0.35f);

        private readonly Dictionary<Vector2Int, Tower> _towers = new Dictionary<Vector2Int, Tower>();

        private static readonly Vector2Int[] NeighbourSteps = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        private readonly HashSet<Vector2Int> _pathObjectCells = new HashSet<Vector2Int>();
        private Tower _combinePartner;
        private readonly List<Tower> _blockades = new List<Tower>();

        private LevelContext _context;
        private IInputProvider _input;
        private Camera _camera;
        private Transform _parent;
        private BuildGrid _buildGrid;
        private GridMap _map;
        private TerrainMap _terrain;
        private Vector2Int _cursor;
        private Transform _marker;
        private bool _markerShown;
        private Renderer _markerRenderer;
        private bool _paintedMarker;
        private MaterialPropertyBlock _markerBlock;
        private RangeIndicator _range;
        private Tower _ghost;
        private TowerDefinition _ghostDefinition;
        private string _cellMessage = string.Empty;
        private float _repeatTimer;
        private float _lastPointerMove = float.NegativeInfinity;
        private Vector2 _lastPointer;
        // The pointer moved the cursor last (not the stick), and what it last aimed along, with something in hand or not.
        private bool _pointerAims;
        private bool _aimed;
        private Ray _aimedRay;
        private bool _aimedInHand;
        private readonly List<TowerPicking.Column> _columns = new List<TowerPicking.Column>();
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private float _columnsValidUntil = float.NegativeInfinity;
        private System.Func<Vector3, float> _groundHeight;

        /// <summary>The level's fixed blockades, in the order the level lists them.</summary>
        public IReadOnlyList<Tower> Blockades => _blockades;

        public void Initialize(LevelContext context, IInputProvider input, Camera camera, Transform parent)
        {
            _context = context;
            _input = input;
            _camera = camera;
            _parent = parent;
            _map = context.Level.Grid;
            _terrain = context.Level.Terrain;
            _buildGrid = new BuildGrid(context.Level);
            _groundHeight = point => _terrain.HeightAt(_map.WorldToCell(point));
            _context.SelectedTower = context.AvailableTowers.Count > 0 ? context.AvailableTowers[0] : null;
            SpawnBlockades();
            SpawnBaseTurrets();

            float size = _map.CellSize;
            MarkerArt art = MarkerArt.Active;
            _markerRenderer = art != null ? art.Place(MarkerKind.PlacementCursor, parent, "PlacementCursor") : null;
            _paintedMarker = _markerRenderer != null;
            _markerBlock = new MaterialPropertyBlock();
            if (!_paintedMarker)
            {
                GameObject marker = PlaceholderVisuals.CreatePrimitive(
                    PrimitiveType.Cube, ValidColor, parent, Vector3.zero, new Vector3(size * MarkerCellFraction, 0.03f, size * MarkerCellFraction), MarkerEmission);
                _markerRenderer = marker.GetComponent<Renderer>();
            }

            _marker = _markerRenderer.transform;
            _range = RangeIndicator.Create(parent);

            _cursor = new Vector2Int(_map.Size.x / 2, _map.Size.y / 2);
            context.CursorCell = _cursor;
            _lastPointer = input.PointerPosition;

            _input.Confirmed += OnConfirmed;
            _input.Cancelled += OnCancelled;
            _input.NextTower += OnNextTower;
            _input.PreviousTower += OnPreviousTower;
            _input.UpgradePressed += OnUpgrade;
            _input.RepairPressed += OnRepair;
            _input.SellPressed += OnSell;
            _context.UpgradeRequested.Subscribe(OnUpgrade);
            _context.RepairRequested.Subscribe(OnRepair);
            _context.SellRequested.Subscribe(OnSell);
            _context.RepairFocusRequested.Subscribe(OnRepairFocus);
            _context.CombineRequested.Subscribe(OnCombine);
            _context.SelectionChanged.Subscribe(Refresh);
            Refresh();
        }

        private void OnDestroy()
        {
            if (_input != null)
            {
                _input.Confirmed -= OnConfirmed;
                _input.Cancelled -= OnCancelled;
                _input.NextTower -= OnNextTower;
                _input.PreviousTower -= OnPreviousTower;
                _input.UpgradePressed -= OnUpgrade;
                _input.RepairPressed -= OnRepair;
                _input.SellPressed -= OnSell;
            }

            if (_context != null)
            {
                _context.UpgradeRequested.Unsubscribe(OnUpgrade);
                _context.RepairRequested.Unsubscribe(OnRepair);
                _context.SellRequested.Unsubscribe(OnSell);
                _context.RepairFocusRequested.Unsubscribe(OnRepairFocus);
                _context.CombineRequested.Unsubscribe(OnCombine);
            _context.SelectionChanged.Unsubscribe(Refresh);
            }
        }

        private void Update()
        {
            // A focus moment moves the camera, not the player: the cursor stays on its cell until it is over.
            if (_context == null || _context.Outcome != LevelOutcome.Running || _context.Paused || _context.FocusActive)
            {
                return;
            }

            // A gadget's supply runs on game time: it stands still in a pause and during a focus moment, as the field does.
            TickStock();
            // The mouse is tracked in every mode so a click away from an open menu lands on the cell under it.
            UpdatePointer();
            // The pointer going quiet (or waking) changes whether the marker belongs on screen.
            if (_context.Mode == PlacementMode.Browsing && _markerShown == PointerActive && !_towers.ContainsKey(_cursor))
            {
                Refresh();
            }
            // While the overview is held the stick aims the overview, not the build cursor; while the hero panel is open the
            // stick walks its buttons (the cursor would otherwise wander off the post under an open panel).
            if (_context.Mode != PlacementMode.TowerMenu && _context.HeroMenuPost < 0 && !_context.OverviewActive)
            {
                UpdateStick();
            }
        }

        private bool PointerActive => Time.unscaledTime - _lastPointerMove < PointerActiveSeconds;

        // The HUD's cards and the status line hear of a cooldown once a second and when it ends, not every frame.
        private void TickStock()
        {
            if (_context.Stock.Tick(Time.deltaTime))
            {
                Refresh();
            }
        }

        private void UpdateStick()
        {
            Vector2 move = _input.CursorMove;
            if (move.magnitude < StickThreshold)
            {
                _repeatTimer = 0f;
                return;
            }

            _repeatTimer -= Time.unscaledDeltaTime;
            if (_repeatTimer > 0f)
            {
                return;
            }

            _repeatTimer = StickRepeatSeconds;
            _pointerAims = false;
            _aimed = false;
            MoveCursor(GridCursor.Step(_cursor, move, _map));
        }

        private void UpdatePointer()
        {
            Vector2 pointer = _input.PointerPosition;
            bool moved = (pointer - _lastPointer).sqrMagnitude >= PointerMovedPixels * PointerMovedPixels;
            if (moved)
            {
                _lastPointer = pointer;
                _lastPointerMove = Time.unscaledTime;
                _pointerAims = true;
            }

            if (_pointerAims)
            {
                AimPointer();
            }
        }

        // The cell under the pointer as it is now. Not only a move changes it: so does the view panning or zooming under
        // a pointer that lies still, and taking something in hand or putting it down. A pointer over the interface is
        // aimed as soon as it is off it, also when its last move fell in the frame it left.
        private void AimPointer()
        {
            if (_context.PointerOverUi || _context.OverviewActive)
            {
                return;
            }

            bool inHand = _context.Mode == PlacementMode.Placing;
            Ray ray = _camera.ScreenPointToRay(_input.PointerPosition);
            if (_aimed && inHand == _aimedInHand && ray.origin == _aimedRay.origin && ray.direction == _aimedRay.direction)
            {
                return;
            }

            _aimed = true;
            _aimedInHand = inHand;
            _aimedRay = ray;

            // While looking around, a structure drawn under the pointer wins over the ground behind it: the slanted
            // camera draws a tower's body over the cells past its foot. With something in hand only the ground counts.
            if (TowerPicking.TryAim(ray, inHand ? null : PickColumns(), _groundHeight, TerrainMap.PlateauHeight, _map, out Vector2Int cell))
            {
                MoveCursor(cell);
            }
        }

        // One column per occupied cell: a tower where it stands (shifted from the road), a gate on each cell of its rung.
        private List<TowerPicking.Column> PickColumns()
        {
            if (Time.unscaledTime < _columnsValidUntil)
            {
                return _columns;
            }

            _columns.Clear();
            bool measured = true;
            foreach (KeyValuePair<Vector2Int, Tower> pair in _towers)
            {
                Tower tower = pair.Value;
                if (tower == null)
                {
                    // Destroyed outside the controller (a test clearing the field): nothing to pick.
                    continue;
                }

                bool gate = tower.Definition.BlocksGroundEnemies;
                Vector3 foot = gate ? CellWorld(pair.Key) : tower.Position;
                measured &= Measure(tower, foot, out float radius, out float height);
                _columns.Add(new TowerPicking.Column(pair.Key, foot, gate ? MaxColumnRadiusCells * _map.CellSize : radius, height));
            }

            // A model that has not been built yet is measured again on the next pointer move.
            _columnsValidUntil = measured ? Time.unscaledTime + ColumnRefreshSeconds : float.NegativeInfinity;
            return _columns;
        }

        private void InvalidatePickColumns() => _columnsValidUntil = float.NegativeInfinity;

        // How high and how wide the structure's model is drawn round its foot, from its visible mesh renderers.
        private bool Measure(Tower tower, Vector3 foot, out float radius, out float height)
        {
            float cell = _map.CellSize;
            radius = MinColumnRadiusCells * cell;
            height = DefaultColumnHeightCells * cell;
            tower.GetComponentsInChildren(false, _renderers);
            bool any = false;
            Bounds bounds = default;
            for (int i = 0; i < _renderers.Count; i++)
            {
                Renderer renderer = _renderers[i];
                if (!(renderer is MeshRenderer || renderer is SkinnedMeshRenderer) || !renderer.enabled)
                {
                    continue;
                }

                if (any)
                {
                    bounds.Encapsulate(renderer.bounds);
                }
                else
                {
                    bounds = renderer.bounds;
                    any = true;
                }
            }

            if (!any)
            {
                return false;
            }

            height = Mathf.Max(bounds.max.y - foot.y, MinColumnRadiusCells * cell);
            float reach = Mathf.Max(Mathf.Max(foot.x - bounds.min.x, bounds.max.x - foot.x), Mathf.Max(foot.z - bounds.min.z, bounds.max.z - foot.z));
            radius = Mathf.Clamp(reach, MinColumnRadiusCells * cell, MaxColumnRadiusCells * cell);
            return true;
        }

        private void MoveCursor(Vector2Int cell)
        {
            if (cell == _cursor)
            {
                return;
            }

            _cursor = cell;
            _context.CursorCell = cell;
            _cellMessage = string.Empty;
            Refresh();
        }

        private void OnConfirmed()
        {
            if (_context.OverviewActive)
            {
                return;
            }

            if (_context.Outcome != LevelOutcome.Running || _context.InputBlocked || _context.PointerOverUi)
            {
                Debug.Log($"[Placement] confirm ignored: outcome={_context.Outcome} paused={_context.Paused} held={_context.Held} pointerOverUi={_context.PointerOverUi}");
                return;
            }

            // A click means the cell under it now: the press comes before this frame's Update, so the cursor may still be
            // on the cell of the frame before.
            if (_input.FromPointer)
            {
                _pointerAims = true;
                AimPointer();
            }

            Debug.Log($"[Placement] confirm: mode={_context.Mode} cell={_cursor} canBuild={_buildGrid.CanBuild(_cursor)} road={_buildGrid.IsRoad(_cursor)} blocked={_buildGrid.IsBlocked(_cursor)} selected={(_context.SelectedTower != null ? _context.SelectedTower.name : "none")} money={_context.Wallet.Money}");

            // A click away from the hero's spot closes its panel, then acts on the cell as usual.
            if (_context.HeroMenuPost >= 0 && HeroPostAt(_cursor) != _context.HeroMenuPost)
            {
                _context.HeroMenuPost = -1;
            }

            if (_context.BaseMenuOpen && !IsBaseCell(_cursor))
            {
                _context.BaseMenuOpen = false;
            }

            switch (_context.Mode)
            {
                case PlacementMode.Browsing:
                    ConfirmWhileBrowsing();
                    break;
                case PlacementMode.Placing:
                    TryPlace();
                    break;
                case PlacementMode.TowerMenu:
                    // Gamepad and keyboard act through the focused icon. A mouse click elsewhere closes the icons.
                    if (PointerActive)
                    {
                        CloseMenu();
                        ConfirmWhileBrowsing();
                    }

                    break;
            }
        }

        private void ConfirmWhileBrowsing()
        {
            if (_towers.TryGetValue(_cursor, out Tower tower))
            {
                // A wrecked tower has nothing left but its scrap value, so one click takes it: no menu in between.
                if (tower.IsWrecked && tower.CanBeSold)
                {
                    _cellMessage = Loc.Format("placement.scrapped_for", tower.SellValue);
                    RemoveForMoney(tower);
                    Refresh();
                    return;
                }

                _context.SelectedPlacedTower = tower;
                _context.Mode = PlacementMode.TowerMenu;
            }
            else if (HeroPostAt(_cursor) >= 0)
            {
                _context.HeroMenuPost = HeroPostAt(_cursor);
                _cellMessage = string.Empty;
            }
            // The base's doorstep opens the drone panel, once the level offers drones at all.
            else if (IsBaseCell(_cursor) && _context.Level.Drones.Length > 0)
            {
                _context.BaseMenuOpen = true;
                _cellMessage = string.Empty;
            }
            else if (_context.SelectedPathObject != null && CanPlacePathObject(_context.SelectedPathObject, _cursor))
            {
                _cellMessage = string.Empty;
                _context.Mode = PlacementMode.Placing;
            }
            else if (_context.SelectedPathObject == null && CanBuildTower(_cursor) && _context.SelectedTower != null)
            {
                _cellMessage = string.Empty;
                _context.Mode = PlacementMode.Placing;
            }
            else
            {
                _cellMessage = DescribeBlockedCell();
            }

            Refresh();
        }

        // The base stands at the end of the main road; the last rung of the road is its doorstep and opens its menu.
        private bool IsBaseCell(Vector2Int cell)
        {
            Vector2Int[] main = _context.Level.MainRoad;
            return main.Length > 0 && _context.Level.Road.RungContains(main[main.Length - 1], cell);
        }

        // The index of the hero post whose standing spot is this cell, or -1.
        private int HeroPostAt(Vector2Int cell)
        {
            Vector2Int[] cells = _context.HeroPostCells;
            for (int i = 0; i < cells.Length; i++)
            {
                if (_context.Level.Road.RungContains(cells[i], cell))
                {
                    return i;
                }
            }

            return -1;
        }

        private void OnCancelled()
        {
            if (_context.InputBlocked)
            {
                return;
            }

            if (_context.HeroMenuPost >= 0 || _context.BaseMenuOpen)
            {
                _context.HeroMenuPost = -1;
                _context.BaseMenuOpen = false;
                Refresh();
                return;
            }

            switch (_context.Mode)
            {
                case PlacementMode.Placing:
                    _context.Mode = PlacementMode.Browsing;
                    Refresh();
                    break;
                case PlacementMode.TowerMenu:
                    CloseMenu();
                    break;
            }
        }

        private void CloseMenu()
        {
            _context.SelectedPlacedTower = null;
            _context.Mode = PlacementMode.Browsing;
            Refresh();
        }

        /// <summary>
        /// Builds a tower on the free build cell nearest the map centre, as a player would: the card is picked, the cursor
        /// moves there and the same placement as a confirm press runs (money is spent). For the smoke test of a player
        /// build, which cannot aim a cursor at a cell it does not know. False when no cell is free or the money is short.
        /// </summary>
        public bool TryBuildNearCentre(TowerDefinition definition, out Vector2Int cell)
        {
            cell = default;
            if (definition == null || !FindFreeCellNearCentre(out cell))
            {
                return false;
            }

            _context.SelectedPathObject = null;
            _context.SelectTower(definition);
            MoveCursor(cell);
            TryPlace();
            return _towers.ContainsKey(cell);
        }

        private bool FindFreeCellNearCentre(out Vector2Int best)
        {
            best = default;
            var centre = new Vector2Int(_map.Size.x / 2, _map.Size.y / 2);
            int bestDistance = int.MaxValue;
            for (int x = 0; x < _map.Size.x; x++)
            {
                for (int y = 0; y < _map.Size.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    int distance = (cell - centre).sqrMagnitude;
                    if (distance < bestDistance && CanBuildTower(cell) && !_towers.ContainsKey(cell))
                    {
                        best = cell;
                        bestDistance = distance;
                    }
                }
            }

            return bestDistance != int.MaxValue;
        }

        private void TryPlace()
        {
            if (_context.SelectedPathObject != null)
            {
                TryPlacePathObject(_context.SelectedPathObject);
                return;
            }

            TowerDefinition definition = _context.SelectedTower;
            if (definition == null || !CanBuildTower(_cursor) || !_context.Wallet.TrySpend(definition.BuildCost))
            {
                Debug.Log($"[Placement] place refused: tower={(definition != null ? definition.name : "none")} canBuild={_buildGrid.CanBuild(_cursor)} money={_context.Wallet.Money}");
                return;
            }

            Tower tower = CreateTower(definition, _cursor, preview: false);
            _towers[_cursor] = tower;
            _buildGrid.Occupy(_cursor);
            InvalidatePickColumns();
            _context.Mode = PlacementMode.Browsing;
            _context.TowerBuilt.Raise();
            Refresh();
        }

        // Blockades are part of the level, so they stand from the start and use the same menu as towers.
        private void SpawnBlockades()
        {
            RoadCorridor road = _context.Level.Road;
            foreach (BlockadeSpot spot in _context.Level.Blockades)
            {
                Tower blockade = CreateTower(spot.Blockade, spot.Cell, preview: false);
                Vector3 along = road.DirectionAt(spot.Cell);
                blockade.transform.rotation = Quaternion.LookRotation(along);
                _blockades.Add(blockade);

                // The gate spans the corridor, and the rung in front of it is the hero's place: both stay free of
                // anything else. Every cell of the gate's rung opens the gate's menu.
                var stand = spot.Cell - new Vector2Int(Mathf.RoundToInt(along.x), Mathf.RoundToInt(along.z));
                foreach (Vector2Int cell in road.Rung(spot.Cell))
                {
                    _towers[cell] = blockade;
                    _buildGrid.Occupy(cell);
                }

                foreach (Vector2Int cell in road.Rung(stand))
                {
                    _buildGrid.Occupy(cell);
                }
            }
        }

        // The base's own guns come from the permanent base weapon upgrade: one turret beside the road at level one,
        // one on each side at level two, and both already upgraded at level three. They can be upgraded further
        // with money like any tower, but never sold.
        private void SpawnBaseTurrets()
        {
            TowerDefinition turret = _context.Level.BaseTurret;
            int weaponLevel = _context.GlobalModifiers.BaseWeaponLevel;
            if (turret == null || weaponLevel <= 0)
            {
                return;
            }

            Vector2Int[] road = _context.Level.MainRoad;
            Vector2Int baseCell = road[road.Length - 1];
            Vector3 along = _context.Level.Road.DirectionAt(baseCell);
            var side = new Vector2Int(-Mathf.RoundToInt(along.z), Mathf.RoundToInt(along.x));
            int count = Mathf.Min(BaseTurretSides, weaponLevel);
            int startLevel = Mathf.Clamp(weaponLevel - BaseTurretSides, 0, turret.MaxLevelIndex);
            BaseArtDefinition art = _context.Level.Theme != null ? _context.Level.Theme.BaseArt : null;
            if (art != null && art.TurretMounts.Length >= count)
            {
                MountBaseTurrets(turret, art, count, startLevel);
                return;
            }

            for (int i = 0; i < count; i++)
            {
                Vector2Int step = i == 0 ? side : -side;
                for (int k = 1; k <= BaseTurretSearchCells; k++)
                {
                    Vector2Int cell = baseCell + step * k;
                    if (!_map.Contains(cell) || !_buildGrid.CanBuild(cell) || _towers.ContainsKey(cell))
                    {
                        continue;
                    }

                    Tower tower = CreateTower(turret, cell, preview: false);
                    for (int level = 0; level < startLevel; level++)
                    {
                        tower.Upgrade();
                    }

                    _towers[cell] = tower;
                    _buildGrid.Occupy(cell);
                    break;
                }
            }
        }

        // The imported base has its own gun mounts on its front hardpoints (inside its footprint, where no tower may be
        // built): the turrets stand there, each keyed to the cell under it so the cursor still selects and upgrades it.
        private void MountBaseTurrets(TowerDefinition turret, BaseArtDefinition art, int count, int startLevel)
        {
            Vector3 centre = LevelVisualBuilder.BasePosition(_context.Level);
            Quaternion facing = LevelVisualBuilder.BaseFacing(_context.Level);
            // C2-F1: a split centre base has a door on each side; its second gun takes the mirror of its mount on the back,
            // facing the other road, so each front has a gun of the base's own.
            bool split = BaseFronts.IsSplit(_context.Level);
            for (int i = 0; i < count; i++)
            {
                Quaternion side = split && i % 2 == 1 ? facing * Quaternion.Euler(0f, BackTurn, 0f) : facing;
                Vector3 mount = BaseArtDefinition.ToWorld(art.TurretMounts[i], centre, side);
                Vector2Int cell = _map.WorldToCell(mount);
                if (!_map.Contains(cell) || _towers.ContainsKey(cell))
                {
                    continue;
                }

                Tower tower = CreateTower(turret, cell, preview: false);
                tower.transform.position = mount;
                for (int level = 0; level < startLevel; level++)
                {
                    tower.Upgrade();
                }

                _towers[cell] = tower;
                _buildGrid.Occupy(cell);
            }
        }

        // Raised ground lifts what stands on it; the grid itself stays flat.
        private Vector3 CellWorld(Vector2Int cell)
        {
            Vector3 world = _map.CellToWorld(cell);
            world.y = _terrain.HeightAt(cell);
            return world;
        }

        // A tower on a cell beside the road stands back from it, so a shoulder stays open between the walking
        // lane and the gun; the tower keeps its cell, only its spot inside the cell moves. Gates stay on the road.
        private Vector3 RoadClearance(Vector2Int cell)
        {
            Vector2Int away = Vector2Int.zero;
            for (int i = 0; i < Neighbours.Length; i++)
            {
                if (_buildGrid.IsRoad(cell + Neighbours[i]))
                {
                    away -= Neighbours[i];
                }
            }

            if (away == Vector2Int.zero)
            {
                return Vector3.zero;
            }

            float clearance = PlainGroundAround(cell, away) ? RoadClearanceCells : FittedClearanceCells;
            return new Vector3(away.x, 0f, away.y).normalized * (clearance * _map.CellSize);
        }

        // True when every cell the shifted pedestal could overhang is level ground like the tower's own cell.
        private bool PlainGroundAround(Vector2Int cell, Vector2Int away)
        {
            float height = _terrain.HeightAt(cell);
            for (int x = Mathf.Min(0, away.x); x <= Mathf.Max(0, away.x); x++)
            {
                for (int y = Mathf.Min(0, away.y); y <= Mathf.Max(0, away.y); y++)
                {
                    Vector2Int other = cell + new Vector2Int(x, y);
                    if (!_map.Contains(other) || _terrain.IsLiquid(other) || _buildGrid.IsBlocked(other) || !Mathf.Approximately(_terrain.HeightAt(other), height))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private Tower CreateTower(TowerDefinition definition, Vector2Int cell, bool preview)
        {
            var go = new GameObject(preview ? "TowerPreview" : $"Tower_{definition.DisplayName}");
            go.transform.SetParent(_parent, false);
            var tower = go.AddComponent<Tower>();
            if (definition.BlocksGroundEnemies)
            {
                // A gate stands on the centre line and spans the whole corridor.
                Vector3 centre = _context.Level.Road.CentreOf(cell);
                go.transform.position = new Vector3(centre.x, CellWorld(cell).y, centre.z);
                tower.Span = _context.Level.Road.Width * _map.CellSize;
            }
            else
            {
                go.transform.position = CellWorld(cell) + RoadClearance(cell);
            }

            go.AddComponent<TowerView>();
            tower.Initialize(definition, _context.Targets, _context.Projectiles, _context.ModifiersFor(definition));
            // A gate stands on the road; everything else takes what its ground gives (high ground reaches further).
            tower.GroundRange = definition.BlocksGroundEnemies ? 1f : TerrainBalance.RangeMultiplier(_context.Level, cell);
            if (preview)
            {
                tower.enabled = false;
            }
            else
            {
                tower.Register(_context.Structures);
                tower.Wrecked += OnWrecked;
                tower.RepairFocusChanged += _context.RepairFocusChanged.Raise;
            }

            return tower;
        }

        private void OnWrecked(Tower tower)
        {
            InvalidatePickColumns();
            _context.StructureWrecked.Raise(tower.Position);
            _context.TowerWrecked.Raise(tower);
        }

        private void OnUpgrade()
        {
            Tower tower = _context.SelectedPlacedTower;
            if (_context.InputBlocked || _context.Mode != PlacementMode.TowerMenu || tower == null || !tower.CanUpgrade)
            {
                return;
            }

            if (_context.Wallet.TrySpend(tower.NextUpgradeCost))
            {
                InvalidatePickColumns();
                tower.Upgrade();
                _context.TowerUpgraded.Raise();
                Refresh();
            }
        }

        private void OnRepair()
        {
            Tower tower = _context.SelectedPlacedTower;
            if (_context.InputBlocked || _context.Mode != PlacementMode.TowerMenu || tower == null || !tower.NeedsRepair)
            {
                return;
            }

            if (_context.Wallet.TrySpend(tower.RepairCost))
            {
                tower.RepairFully();
                InvalidatePickColumns();
                _context.TowerRepaired.Raise();
                Refresh();
            }
        }

        // Free and at once: the mark only tells the repair crew where to go first.
        private void OnRepairFocus()
        {
            Tower tower = _context.SelectedPlacedTower;
            if (_context.InputBlocked || _context.Mode != PlacementMode.TowerMenu || tower == null || !tower.CanFocusRepair)
            {
                return;
            }

            tower.SetRepairFocus(!tower.RepairFocus);
            Refresh();
        }

        private void OnSell()
        {
            Tower tower = _context.SelectedPlacedTower;
            if (_context.InputBlocked || _context.Mode != PlacementMode.TowerMenu || tower == null)
            {
                return;
            }

            if (!tower.CanBeSold)
            {
                // The sell shortcut is the "send hero here" shortcut on a blockade.
                _context.HeroSendRequested.Raise();
                return;
            }

            RemoveForMoney(tower);
            CloseMenu();
        }

        // Sells or scraps a tower: its value goes to the wallet and its cell is free again.
        private void RemoveForMoney(Tower tower)
        {
            _context.Wallet.Add(tower.SellValue);
            if (tower.IsWrecked)
            {
                _context.TowerScrapped.Raise();
            }
            else
            {
                _context.TowerSold.Raise();
            }
            Vector2Int cell = _map.WorldToCell(tower.Position);
            _towers.Remove(cell);
            _buildGrid.Release(cell);
            InvalidatePickColumns();
            tower.Retire();
            Destroy(tower.gameObject);
        }

        private void OnNextTower() => CycleSelection(1);

        private void OnPreviousTower() => CycleSelection(-1);

        // The shoulder buttons walk the whole build bar, street weapons included: the cards themselves take no focus, so
        // without this a gamepad could never pick a street weapon.
        private void CycleSelection(int direction)
        {
            IReadOnlyList<TowerDefinition> towers = _context.AvailableTowers;
            IReadOnlyList<PathObjectDefinition> streetWeapons = _context.AvailablePathObjects;
            int next = SelectionCycle.Next(CurrentBarPosition(), towers.Count, streetWeapons.Count, direction);
            if (next < 0)
            {
                return;
            }

            if (next < towers.Count)
            {
                _context.SelectTower(towers[next]);
            }
            else
            {
                _context.SelectPathObject(streetWeapons[next - towers.Count]);
            }

            Refresh();
        }

        private int CurrentBarPosition()
        {
            IReadOnlyList<TowerDefinition> towers = _context.AvailableTowers;
            if (_context.SelectedPathObject != null)
            {
                IReadOnlyList<PathObjectDefinition> streetWeapons = _context.AvailablePathObjects;
                for (int i = 0; i < streetWeapons.Count; i++)
                {
                    if (streetWeapons[i] == _context.SelectedPathObject)
                    {
                        return towers.Count + i;
                    }
                }
            }

            for (int i = 0; i < towers.Count; i++)
            {
                if (towers[i] == _context.SelectedTower)
                {
                    return i;
                }
            }

            return 0;
        }

        /// <summary>Updates the cursor marker, the placement preview, the range ring and the status text.</summary>
        private void Refresh()
        {
            Vector3 world = CellWorld(_cursor);
            bool hasTower = _towers.TryGetValue(_cursor, out Tower hovered);
            PlaceMarker(world, hasTower, hovered);
            bool placing = _context.Mode == PlacementMode.Placing;
            TowerDefinition selected = _context.SelectedTower;
            PathObjectDefinition pathObject = _context.SelectedPathObject;
            bool cellFree = pathObject != null ? CanPlacePathObject(pathObject, _cursor) : CanBuildTower(_cursor);
            int price = pathObject != null ? pathObject.Cost : selected != null ? selected.BuildCost : 0;
            bool inStock = pathObject == null || _context.Stock.CanPlace(pathObject);
            bool valid = !hasTower && cellFree && inStock && (pathObject != null || selected != null) && _context.Wallet.CanAfford(price);

            // No square under a mouse that is only looking around: the marker shows while placing, over a tower
            // that can be opened, or when a stick or the keys drive the cursor and it is the only thing to see.
            bool browsing = _context.Mode == PlacementMode.Browsing;
            _markerShown = placing || (browsing && (hasTower || !PointerActive));
            _marker.gameObject.SetActive(_markerShown);
            Color markerColor = hasTower ? TowerColor : (placing ? valid : cellFree) ? ValidColor : InvalidColor;
            if (_paintedMarker)
            {
                MarkerArt.SetTint(_markerRenderer, _markerBlock, new Color(markerColor.r, markerColor.g, markerColor.b, placing ? PaintedPlacingAlpha : PaintedBrowsingAlpha));
            }
            else
            {
                _markerRenderer.sharedMaterial = PlaceholderVisuals.TransparentMaterialFor(markerColor, placing ? PlacingAlpha : BrowsingAlpha, MarkerEmission);
            }

            UpdateOffer();
            // The preview and its range ring stand where the tower itself would stand: shifted away from the road.
            Vector3 stand = _buildGrid.IsRoad(_cursor) ? world : world + RoadClearance(_cursor);
            UpdateGhost(placing && pathObject == null, selected, stand);
            UpdateRange(placing, pathObject != null ? null : selected, valid, hasTower, hovered, stand);
            if (placing && pathObject != null)
            {
                _range.Show(world, pathObject.Radius, valid ? ValidColor : InvalidColor);
            }

            _context.Status = placing ? (pathObject != null ? PathObjectStatus(pathObject, valid) : PlacingStatus(selected, valid)) : _cellMessage;
            _context.Changed.Raise();
        }

        // On a build cell the marker shows exactly where the tower will stand (shifted away from the road, like the
        // tower itself); on the road it covers the whole cell, which is what a path object takes.
        private void PlaceMarker(Vector3 world, bool hasTower, Tower hovered)
        {
            bool wholeCell = _buildGrid.IsRoad(_cursor);
            Vector3 at = wholeCell ? world : hasTower ? hovered.Position : world + RoadClearance(_cursor);
            float size = _map.CellSize * (wholeCell ? MarkerCellFraction : MarkerFootprintCells);
            _marker.position = new Vector3(at.x, world.y + MarkerHeight, at.z);
            // The painted cursor has its cell edge at MarkerCellFraction of its scale and a halo beyond it.
            _marker.localScale = _paintedMarker ? Vector3.one * (size / MarkerCellFraction) : new Vector3(size, _marker.localScale.y, size);
        }

        private void UpdateGhost(bool placing, TowerDefinition selected, Vector3 world)
        {
            if (!placing || selected == null)
            {
                if (_ghost != null)
                {
                    Destroy(_ghost.gameObject);
                    _ghost = null;
                    _ghostDefinition = null;
                }

                return;
            }

            if (_ghost != null && _ghostDefinition != selected)
            {
                Destroy(_ghost.gameObject);
                _ghost = null;
            }

            if (_ghost == null)
            {
                _ghost = CreateTower(selected, _cursor, preview: true);
                _ghostDefinition = selected;
            }

            _ghost.transform.position = world;
        }

        private void UpdateRange(bool placing, TowerDefinition selected, bool valid, bool hasTower, Tower hovered, Vector3 world)
        {
            if (placing && selected != null)
            {
                float range = selected.GetLevel(0).Range * _context.ModifiersFor(selected).TowerRangeMultiplier * TerrainBalance.RangeMultiplier(_context.Level, _cursor);
                _range.Show(world, range, valid ? ValidColor : InvalidColor);
            }
            else if (_context.Mode == PlacementMode.TowerMenu && _context.SelectedPlacedTower != null)
            {
                _range.Show(_context.SelectedPlacedTower.Position, _context.SelectedPlacedTower.Range, TowerColor);
            }
            else if (hasTower)
            {
                _range.Show(hovered.Position, hovered.Range, TowerColor);
            }
            else
            {
                _range.Hide();
            }
        }

        // Road objects need a free road cell (blockades and the hero's cells count as taken), the others a free build cell.
        private bool CanPlacePathObject(PathObjectDefinition definition, Vector2Int cell)
        {
            if (_towers.ContainsKey(cell) || _pathObjectCells.Contains(cell))
            {
                return false;
            }

            if (definition.Placement == PathObjectPlacement.Road)
            {
                return _buildGrid.IsRoad(cell) && !_buildGrid.IsOccupied(cell);
            }

            return CanBuildTower(cell);
        }

        // A free pad that no boss has overgrown (Docs/BOSSES.md, Rotbloom: "you cannot build there").
        private bool CanBuildTower(Vector2Int cell) => _buildGrid.CanBuild(cell) && !_context.ClosedPads.Contains(cell);

        private void TryPlacePathObject(PathObjectDefinition definition)
        {
            if (!CanPlacePathObject(definition, _cursor) || !_context.Stock.CanPlace(definition) || !_context.Wallet.TrySpend(definition.Cost))
            {
                return;
            }

            var go = new GameObject($"PathObject_{definition.DisplayName}");
            go.transform.SetParent(_parent, false);
            go.transform.position = CellWorld(_cursor);

            Vector3[] road = new Vector3[0];
            int next = 0;
            if (definition.Kind == PathObjectKind.Roller && _context.Level.Road.TryLocate(_cursor, out Vector3[] route, out int nextIndex))
            {
                road = route;
                next = nextIndex;
                if (definition.ParkSeconds > 0f)
                {
                    // Round FIX1: a roller that parks at its road's end stops on the base's doorstep, not inside the base.
                    LevelDefinition level = _context.Level;
                    road = RollerRoad.StopShortOf(route, go.transform.position, nextIndex, point => LevelVisualBuilder.UnderBase(level, point, definition.ParkClearance), level.CellSize * ParkSampleCells);
                }
            }

            var pathObject = go.AddComponent<PathObject>();
            pathObject.Initialize(definition, _context.Targets, road, next, _context.Structures);
            go.AddComponent<PathObjectView>().Initialize(pathObject);

            Vector2Int cell = _cursor;
            _pathObjectCells.Add(cell);
            _context.Stock.Placed(definition);
            // A decoy's call and its end are drawn from its data, as a mine's blast is.
            pathObject.Pulsed += (position, radius) =>
            {
                if (definition.PulseVfx != null)
                {
                    _context.Projectiles.PlayBurst(position, radius, definition.PulseVfx, definition.Color);
                }
            };
            pathObject.Destroyed += position => _context.Projectiles.PlayBurst(position, definition.TriggerRadius, definition.ImpactVfx != null ? definition.ImpactVfx : _context.Projectiles.Vfx.Death, definition.Color);
            pathObject.Triggered += (position, radius) =>
            {
                _context.Projectiles.PlayBurst(position, radius, definition.ImpactVfx != null ? definition.ImpactVfx : _context.Projectiles.Vfx.Mine, definition.Color);
                _context.PathObjectTriggered.Raise(definition);
            };
            pathObject.Finished += finished =>
            {
                _pathObjectCells.Remove(cell);
                _context.Stock.Finished(definition);
                Destroy(finished.gameObject);
            };

            _context.Mode = PlacementMode.Browsing;
            _context.PathObjectSpawned.Raise(pathObject);
            _context.PathObjectPlaced.Raise();
            Refresh();
        }

        private string PathObjectStatus(PathObjectDefinition definition, bool valid)
        {
            if (valid)
            {
                return Loc.Format("placement.in_hand", definition.DisplayName, definition.Cost);
            }

            if (!_context.Stock.HasRoom(definition))
            {
                return Loc.Format("placement.gadget_standing", definition.DisplayName);
            }

            float wait = _context.Stock.CooldownLeft(definition);
            if (wait > 0f)
            {
                return Loc.Format("placement.gadget_recharging", definition.DisplayName, Mathf.CeilToInt(wait));
            }

            return CanPlacePathObject(definition, _cursor) ? Loc.Get("placement.not_enough_money") : Loc.Get("placement.cannot_place");
        }

        // Works out whether the selected tower has a neighbour it can be combined with, so the menu can offer it.
        private void UpdateOffer()
        {
            _combinePartner = null;
            _context.CombineOffer = null;
            Tower selected = _context.SelectedPlacedTower;
            if (_context.Mode != PlacementMode.TowerMenu || selected == null || selected.Definition.BlocksGroundEnemies || selected.IsWrecked)
            {
                return;
            }

            Vector2Int cell = _map.WorldToCell(selected.Position);
            foreach (Vector2Int step in NeighbourSteps)
            {
                if (!_towers.TryGetValue(cell + step, out Tower neighbour) || neighbour.IsWrecked || neighbour.Definition.BlocksGroundEnemies)
                {
                    continue;
                }

                foreach (CombineRecipe recipe in _context.Recipes)
                {
                    if (recipe.Matches(selected.Definition, neighbour.Definition))
                    {
                        _combinePartner = neighbour;
                        _context.CombineOffer = recipe;
                        return;
                    }
                }
            }
        }

        // Both towers go and one hybrid takes the selected tower's place; the value of both carries over for selling.
        private void OnCombine()
        {
            Tower selected = _context.SelectedPlacedTower;
            CombineRecipe recipe = _context.CombineOffer;
            Tower partner = _combinePartner;
            if (_context.InputBlocked || _context.Mode != PlacementMode.TowerMenu || selected == null || partner == null || recipe == null || !_context.Wallet.TrySpend(recipe.Cost))
            {
                return;
            }

            Vector2Int cell = _map.WorldToCell(selected.Position);
            Vector2Int partnerCell = _map.WorldToCell(partner.Position);
            int inherited = selected.TotalSpent + partner.TotalSpent;

            RemoveTower(selected, cell, release: false);
            RemoveTower(partner, partnerCell, release: true);

            Tower hybrid = CreateTower(recipe.Result, cell, preview: false);
            // The hybrid keeps the lower of the two levels: the stronger partner lifts the result no further.
            hybrid.SetLevel(Mathf.Min(selected.LevelIndex, partner.LevelIndex));
            hybrid.InheritedValue = inherited;
            // The crew keeps coming to the cell first when either half was marked for it.
            hybrid.SetRepairFocus(selected.RepairFocus || partner.RepairFocus);
            _towers[cell] = hybrid;
            InvalidatePickColumns();
            _context.TowerUpgraded.Raise();
            CloseMenu();
        }

        private void RemoveTower(Tower tower, Vector2Int cell, bool release)
        {
            _towers.Remove(cell);
            if (release)
            {
                _buildGrid.Release(cell);
            }

            tower.Retire();
            Destroy(tower.gameObject);
        }

        private string DescribeBlockedCell()
        {
            if (_context.SelectedPathObject != null)
            {
                return _context.SelectedPathObject.Placement == PathObjectPlacement.Road ? Loc.Get("placement.goes_on_road") : Loc.Get("placement.goes_beside_road");
            }

            if (_context.SelectedTower == null)
            {
                return Loc.Get("placement.pick_tower");
            }

            if (_buildGrid.IsRoad(_cursor))
            {
                return Loc.Get("placement.not_on_road");
            }

            if (_buildGrid.IsSlope(_cursor))
            {
                return Loc.Get("placement.too_steep");
            }

            return _buildGrid.IsBlocked(_cursor) ? Loc.Get("placement.in_the_way") : Loc.Get("placement.cannot_build");
        }

        private string PlacingStatus(TowerDefinition selected, bool valid)
        {
            if (valid)
            {
                // The tower in hand, its price and what it does against ground and sky (the cards only carry two badges).
                string reach = TargetRead.Label(selected);
                string ground = HighGroundNote(_cursor);
                // A capped blast says how many creatures it hurts as built (round 88b).
                string blast = BlastRead.Label(selected, 0);
                return Loc.Format("placement.in_hand", selected.DisplayName, selected.BuildCost) + (reach.Length > 0 ? "  -  " + reach : string.Empty) + (blast.Length > 0 ? "  -  " + blast : string.Empty) + (ground.Length > 0 ? "  -  " + ground : string.Empty);
            }

            if (_context.ClosedPads.Contains(_cursor))
            {
                return Loc.Get("placement.overgrown");
            }

            if (_buildGrid.IsSlope(_cursor))
            {
                return Loc.Get("placement.too_steep");
            }

            if (!_buildGrid.CanBuild(_cursor))
            {
                return Loc.Get("placement.cannot_build");
            }

            return Loc.Get("placement.not_enough_money");
        }

        // What the cell under the cursor adds to a tower's reach, in the words of the status line; empty on the plain.
        private string HighGroundNote(Vector2Int cell)
        {
            TerrainRules rules = _context.Level.TerrainRules;
            return rules != null && TerrainBalance.RangeMultiplier(_context.Level, cell) > 1f ? Loc.Format("level.high_ground_range", rules.HighGroundLabel) : string.Empty;
        }
    }
}



