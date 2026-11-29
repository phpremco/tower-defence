using Game.Economy;
using Game.Enemies;
using Game.Levels;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// Hands every continent boss that enters the level its brain (a pooled boss keeps the one it got), builds the field
    /// the bosses share once, and remembers each boss the player meets so the Codex opens its entry. Listens to the
    /// level's spawn event only; nothing in the level knows the bosses are run from here.
    /// </summary>
    public sealed class BossDirector : MonoBehaviour
    {
        private LevelContext _context;
        private ProgressService _progress;
        private BossField _field;
        private EnvironmentInstancer _decor;
        private ColonyRigView _rig;
        private EnemySpawner _spawner;
        private RootOmen _omen;
        private WaveDefinition[] _waves;
        private LevelEventSchedule _events;
        private readonly BurrowCameo _cameo = new BurrowCameo();
        private BurrowSpotView _spots;

        public void Initialize(LevelContext context, EnemySpawner spawner, ProgressService progress, WaveDefinition[] waves = null)
        {
            _waves = waves;
            _context = context;
            _spawner = spawner;
            _progress = progress;
            // The environment and the rig are built before the gameplay; they are looked up once, here.
            _decor = FindAnyObjectByType<EnvironmentInstancer>();
            _rig = FindAnyObjectByType<ColonyRigView>();
            context.EnemySpawned.Subscribe(OnSpawned);
            context.WaveStarted.Subscribe(OnWaveStarted);
            // S5 M6: the surfacing rocks of a level that names burrow spots stand from the first moment, and the cameo
            // of its boss is shown on them.
            _spots = BurrowSpotView.Create(context, transform, _rig);
            if (_spots != null)
            {
                _cameo.Announced += OnCameoAnnounced;
                _cameo.Surfaced += OnCameoSurfaced;
                _cameo.Dived += _spots.DiveCameo;
            }
        }

        /// <summary>The surfacing rocks of the level, or null on a level without burrow spots.</summary>
        public BurrowSpotView Spots => _spots;

        private Vector3 CameoPoint()
        {
            LevelDefinition level = _context.Level;
            return level.Road.IsRoad(CameoCell) ? level.Road.CentreOf(CameoCell) : level.Grid.CellToWorld(CameoCell);
        }

        private void OnCameoAnnounced(float seconds) => _spots.Announce(CameoPoint(), seconds);

        private void OnCameoSurfaced(float seconds)
        {
            Vector3 facing = _context.Level.Road.DirectionAt(CameoCell);
            _spots.ShowCameo(CameoPoint(), BurrowingBoss(), facing.sqrMagnitude > 0.01f ? facing : Vector3.right);
        }

        // The boss of this level that burrows: the one whose cameo it is.
        private EnemyDefinition BurrowingBoss()
        {
            for (int w = 0; _waves != null && w < _waves.Length; w++)
            {
                foreach (SpawnGroup group in _waves[w].Groups)
                {
                    if (group.Enemy != null && group.Enemy.Boss != null && group.Enemy.Boss.Signature == BossSignature.Burrow)
                    {
                        return group.Enemy;
                    }
                }
            }

            return null;
        }

        /// <summary>The roots that announce a rooted boss over the waves before it, for the tests and probes.</summary>
        public RootOmen Omen => _omen;

        /// <summary>
        /// The timeline of the level's boss cameo (a <see cref="LevelEventKind.BossCameo"/> event of the level): announced
        /// when the schedule marks its cell, exposed for the event's seconds, then dived. Views and the boss's body
        /// (round J) listen to it; <see cref="CameoCell"/> is where.
        /// </summary>
        public BurrowCameo Cameo => _cameo;

        /// <summary>The cell of the cameo under way or last played; <see cref="LevelEvent.NoCell"/> before the first.</summary>
        public Vector2Int CameoCell { get; private set; } = LevelEvent.NoCell;

        private void Update()
        {
            if (_context != null && _context.Outcome == LevelOutcome.Running)
            {
                _cameo.Tick(Time.deltaTime);
            }
        }

        private void OnDestroy()
        {
            if (_events != null)
            {
                _events.Marked -= OnEventMarked;
            }

            _context?.EnemySpawned.Unsubscribe(OnSpawned);
            _context?.WaveStarted.Unsubscribe(OnWaveStarted);
        }

        private void OnEventMarked(LevelEvent levelEvent, Vector2Int cell, float seconds)
        {
            if (levelEvent.Kind == LevelEventKind.BossCameo)
            {
                CameoCell = cell;
                _cameo.Begin(seconds, levelEvent.Exposed);
            }
        }

        private void OnWaveStarted()
        {
            // The level controller makes the schedule after this director is set up, and before its first wave.
            if (_events == null && _context.Events != null)
            {
                _events = _context.Events;
                _events.Marked += OnEventMarked;
            }

            // Only a level that sends a boss with roots builds the boss field this early.
            if (_omen == null && !RootOmen.Needed(_waves))
            {
                return;
            }

            _omen ??= new RootOmen(Field(), _waves);
            _omen.OnWaveStarted(_context.WaveNumber - 1);
        }

        private void OnSpawned(Enemy enemy)
        {
            EnemyDefinition definition = enemy.Definition;
            // Read before it is marked: the boss intro plays the full beat only for a first meeting.
            bool firstMeeting = _progress == null || !_progress.HasSeenEnemy(definition.name);
            if (definition.IsBoss && !_context.Practice)
            {
                _progress?.MarkEnemySeen(definition.name);
            }

            if (definition.Boss == null)
            {
                return;
            }

            var brain = enemy.GetComponent<ContinentBossBrain>();
            if (brain == null)
            {
                brain = enemy.gameObject.AddComponent<ContinentBossBrain>();
                brain.Initialize(Field());
            }

            brain.FirstMeeting = firstMeeting;
            // A boss with an entrance of its own (a crack to the rig, a pool) rises its own way, not out of the spawn.
            if (definition.Boss.Arrival != BossArrival.Wave)
            {
                enemy.GetComponent<EnemyView>()?.SkipSpawn();
            }

            brain.Begin();
            if (_spots != null && brain.Signature is BurrowSignature burrow)
            {
                // A pooled boss keeps its signature: never twice.
                burrow.SurfaceAnnounced -= _spots.Announce;
                burrow.SurfaceAnnounced += _spots.Announce;
                burrow.Surfaced -= _spots.Surface;
                burrow.Surfaced += _spots.Surface;
            }
        }

        private BossField Field()
        {
            if (_field == null)
            {
                var effects = new GameObject("BossEffects").transform;
                effects.SetParent(transform, false);
                _field = new BossField(_context, _decor != null ? _decor.Formations : null, _decor, _rig, _spawner, effects);
            }

            return _field;
        }
    }
}
