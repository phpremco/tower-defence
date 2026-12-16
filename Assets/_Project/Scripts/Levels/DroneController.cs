using System.Collections.Generic;
using Game.Balance;
using Game.Core;
using Game.Drones;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// Launches drones. Every level can use them: the player pays drone energy to send a repair, harvest or attack
    /// drone from the base (round 88t; never money). The energy builds up here: by the second once the first wave
    /// is out, and a lump as each wave has come out in full. No drone comes free. Once flying, drones work on their own.
    /// </summary>
    public sealed class DroneController : MonoBehaviour
    {
        private const float SpawnSpread = 0.6f;

        private LevelContext _context;
        private Transform _parent;
        private Vector3 _home;
        private Vector3[] _docks;
        private Vector3[] _idleSpots;
        private DroneAirspace _airspace;
        private int _launched;
        private Vector3[] _mineNodes;
        private RepairDispatcher _repairs;
        private System.Random _oreDraws;
        private OreSeam _ore;
        private readonly List<Drone> _drones = new List<Drone>();

        /// <summary>Every drone in the air right now, for audio and effects that follow them.</summary>
        public IReadOnlyList<Drone> Drones => _drones;

        /// <param name="oreDraws">The stream of the harvest drones' choice of ore (<see cref="LevelSession.OreStream"/>); null for a fresh draw.</param>
        public void Initialize(LevelContext context, Transform parent, System.Random oreDraws = null)
        {
            _oreDraws = oreDraws ?? new System.Random();
            _ore = new OreSeam(BalanceRules.Default);
            _airspace = new DroneAirspace();
            _context = context;
            _parent = parent;

            Vector2Int[] road = context.Level.MainRoad;
            _home = context.Level.Road.CentreOf(road[road.Length - 1]);
            BaseArtDefinition art = context.Level.Theme != null ? context.Level.Theme.BaseArt : null;
            _docks = BasePoints(context.Level, art != null ? art.DockPoints : null);
            _idleSpots = BasePoints(context.Level, art != null ? art.IdlePoints : null);

            Vector2Int[] mines = context.Level.MineCells;
            _mineNodes = new Vector3[mines.Length];
            for (int i = 0; i < mines.Length; i++)
            {
                _mineNodes[i] = context.Level.Grid.CellToWorld(mines[i]);
            }

            _repairs = new RepairDispatcher(context.Structures);
            context.DroneRequested.Subscribe(OnRequested);
            context.WaveFinished.Subscribe(OnWaveFinished);
        }

        // The bays charge while the level is fought: not before the first wave (waiting there must earn nothing)
        // and not after the level is decided. Time.deltaTime is game time, so pause and dialogue hold it too.
        private void Update()
        {
            if (_context != null && _context.Outcome == LevelOutcome.Running && _context.WaveNumber > 0)
            {
                _context.DroneEnergy.Tick(Time.deltaTime);
            }
        }

        private void OnWaveFinished(int wave) => _context.DroneEnergy.WaveFinished();

        private void OnDestroy()
        {
            if (_context != null)
            {
                _context.DroneRequested.Unsubscribe(OnRequested);
                _context.WaveFinished.Unsubscribe(OnWaveFinished);
            }
        }

        private void OnRequested(DroneDefinition definition)
        {
            // A dialogue or the pause menu owns confirm, so a focused drone card must not buy behind it.
            if (_context.InputBlocked || !_context.CanLaunch(definition))
            {
                return;
            }

            if (_context.DroneEnergy.TrySpend(definition.EnergyCost))
            {
                Launch(definition);
            }
        }

        private void Launch(DroneDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            var go = new GameObject($"Drone_{definition.DisplayName}");
            go.transform.SetParent(_parent, false);
            var drone = go.AddComponent<Drone>();

            // The first drones each live in a bay of the base and start from it; the next ones hover over the base deck at a
            // spot of their own (the base art's idle points), and only past those do they wait side by side at the road end.
            Vector3 home = HomeFor(_launched, out float offset);
            var side = new Vector3(offset, 0f, 0f);
            _launched++;
            var world = new DroneWorld(home + side, _context.Structures, _repairs, _context.Targets, _context.Projectiles, _mineNodes, _oreDraws, _ore, _airspace);
            drone.Initialize(definition, home + side, _context.ModifiersFor(definition), world);
            go.AddComponent<DroneView>().Initialize(drone);
            drone.Downed += OnDowned;
            drone.Delivered += value => OnCollected(drone, value);
            _drones.Add(drone);
            _context.DroneLaunched.Raise(drone);

            _context.SetActiveDrones(definition, _context.ActiveDrones(definition) + 1);
            _context.DronesChanged.Raise();
        }

        // A bay, else an idle spot over the deck, else the road end with a place beside it of their own so they do not stack.
        private Vector3 HomeFor(int index, out float offset)
        {
            offset = 0f;
            if (index < _docks.Length)
            {
                return _docks[index];
            }

            index -= _docks.Length;
            if (index < _idleSpots.Length)
            {
                return _idleSpots[index];
            }

            offset = ((index % 4) - 1.5f) * SpawnSpread;
            return _home;
        }

        // Points of the imported base (its bays or idle spots) on the field, or none (the procedural outpost has neither).
        private static Vector3[] BasePoints(LevelDefinition level, Vector3[] local)
        {
            if (local == null || level.MainRoad.Length == 0)
            {
                return new Vector3[0];
            }

            Vector3 centre = LevelVisualBuilder.BasePosition(level);
            Quaternion facing = LevelVisualBuilder.BaseFacing(level);
            var points = new Vector3[local.Length];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = BaseArtDefinition.ToWorld(local[i], centre, facing);
            }

            return points;
        }

        private void OnCollected(Drone drone, int value) => drone.ReportPaid(_context.Wallet.Earn(value));

        // A drone that is shot down is not gone: it charges at home and comes back, so the HUD only hears about it.
        private void OnDowned(Drone drone) => _context.DronesChanged.Raise();
    }
}
