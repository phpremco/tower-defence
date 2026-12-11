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
        private bool _cameoFocus;
        private BurrowSpotView _spots;
        private BossRiseScenes _scenes;
        private BossSupport _support;
        private BossRaid _raid;
        private Transform _burnTrails;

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
            _scenes = gameObject.AddComponent<BossRiseScenes>();
            _scenes.Initialize(context);
            _support = new BossSupport(context, spawner);
            _raid = new BossRaid(context, spawner, waves);
            spawner.RaiderStays = KeepRaider;
            if (_spots != null)
            {
                _scenes.Opened += _spots.Open;
                _scenes.Cancelled += _spots.Cancel;
                _cameo.Announced += OnCameoAnnounced;
                _cameo.Surfaced += OnCameoSurfaced;
            }

            _cameo.Dived += OnCameoDived;
        }

        /// <summary>The surfacing rocks of the level, or null on a level without burrow spots.</summary>
        public BurrowSpotView Spots => _spots;

        /// <summary>The scenes shown each time a boss comes up (for tests and probes).</summary>
        public BossRiseScenes Scenes => _scenes;

        /// <summary>The support packs of the bosses on the field (for tests and probes).</summary>
        public BossSupport Support => _support;

        /// <summary>The level's boss raid (for tests and probes).</summary>
        public BossRaid Raid => _raid;

        private Vector3 CameoPoint()
        {
            LevelDefinition level = _context.Level;
            return level.Road.IsRoad(CameoCell) ? level.Road.CentreOf(CameoCell) : level.Grid.CellToWorld(CameoCell);
        }

        private void OnCameoAnnounced(float seconds) => _spots.Announce(CameoPoint(), seconds);

        private void OnCameoSurfaced(float seconds)
        {
            if (!_cameoFocus || _context.Focus == null)
            {
                _spots.ShowCameo(CameoPoint(), BurrowingBoss());
                return;
            }

            // The game is held while it shows, so it stays up until the moment is over, shown or skipped, and only then
            // is anything said about it.
            _cameo.WaitForEnd();
            EnemyDefinition boss = BurrowingBoss();
            Vector3 rock = _spots.RockAt(CameoPoint());
            CameoRise way = CameoRise.For(_context.Level, boss, CameoPoint(), rock);
            _context.Focus.Show(new FocusMoment(
                rock,
                way != null ? way.SecondsFor(seconds) : _spots.CameoSeconds(seconds),
                () => _spots.ShowCameo(CameoPoint(), boss, _context.Focus, seconds, way),
                _cameo.Finish));
        }

        private void OnCameoDived()
        {
            if (_spots != null)
            {
                _spots.DiveCameo();
                _spots.LowerUnused(CameoPoint());
            }

            _context.BossCameoShown.Raise();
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
                _support.Tick(Time.deltaTime);
                _raid.Tick(Time.deltaTime);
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
            if (_spawner != null)
            {
                _spawner.RaiderStays = null;
            }

            _support?.Dispose();
        }

        private void OnEventMarked(LevelEvent levelEvent, Vector2Int cell, float seconds)
        {
            if (levelEvent.Kind == LevelEventKind.BossCameo)
            {
                CameoCell = cell;
                _cameoFocus = levelEvent.Focus;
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

            _raid.OnWaveStarted();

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
            if (definition.BurnTrailSeconds > 0f)
            {
                BurnTrailView.Attach(enemy, BurnTrails(), InLava);
            }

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

            brain.IsRaid = _raid.Sending;
            // Ruling 196: a boss that raided this level before comes back with the bar it left with.
            if (!brain.IsRaid && _context.BossCarry.TryGet(definition, out float body, out float armour))
            {
                enemy.Health.LowerTo(body, armour);
            }

            // Before it begins: its first steps run at once.
            _scenes.Watch(brain);
            brain.Begin();
            _support.Follow(brain);
            _raid.Follow(brain);
            if (!(brain.Signature is BurrowSignature burrow))
            {
                return;
            }

            // A pooled boss keeps its signature: never twice.
            burrow.SurfaceWarned -= OnSurfaceWarned;
            burrow.SurfaceWarned += OnSurfaceWarned;
            burrow.Surfaced -= OnSurfaced;
            burrow.Surfaced += OnSurfaced;
            if (_spots != null)
            {
                burrow.SurfaceAnnounced -= _spots.Announce;
                burrow.SurfaceAnnounced += _spots.Announce;
                burrow.Surfaced -= _spots.Surface;
                burrow.Surfaced += _spots.Surface;
            }
        }

        // Ruling 207: the spawner asks before it sends a boss whose raider is still up. Kept, the raider is the wave's
        // boss: its raid clock is gone, its packs start, its bar stays. One that is already diving away is not kept.
        private bool KeepRaider(Enemy raider)
        {
            if (!raider.TryGetComponent(out ContinentBossBrain brain) || !brain.IsRaid || !(brain.Signature is IRaidingSignature raiding) || raiding.LeavingRaid)
            {
                return false;
            }

            _raid.KeepForItsFight(brain);
            raiding.EndRaid();
            _support.Follow(brain);
            return true;
        }

        // Round B9 (ruling 193): its burrows play live; the HUD's marker is told where it comes up, and when it has.
        private void OnSurfaceWarned(Vector3 at, float seconds) => _context.BossSurfaceWarned.Raise(new SurfaceWarning(at, seconds));

        private void OnSurfaced(Vector3 at) => _context.BossSurfaced.Raise(at);

        // The burning trails of the fire walkers lie on the field, not under the creatures that lay them.
        private Transform BurnTrails()
        {
            if (_burnTrails == null)
            {
                _burnTrails = new GameObject("BurnTrails").transform;
                _burnTrails.SetParent(transform, false);
            }

            return _burnTrails;
        }

        private bool InLava(Vector3 at) => _context.Level.Terrain.KindAt(_context.Level.Grid.WorldToCell(at)) == TerrainKind.Lava;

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
