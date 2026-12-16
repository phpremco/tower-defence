using System.Collections.Generic;
using Game.Balance;
using Game.Combat;
using Game.Core;
using Game.Enemies;
using Game.Hero;
using UnityEngine;
using UnityEngine.Pool;

namespace Game.Levels
{
    /// <summary>
    /// Creates pooled enemies and sends them on their way: down the path their spawn group names, up out of a pool
    /// or an element nest towards the nearest road, or, for bosses, through the level's own entrance. Applies kill
    /// rewards and base damage, runs the slime trails and the pack rage, and answers a boss's rallying call. Every
    /// enemy gets its own lane on the road, pace and flying height, so a wave reads as a crowd. Flyers that strike
    /// gates get a detour over the gate nearest their route.
    /// </summary>
    public sealed class EnemySpawner
    {
        private const float AirHeight = 1.6f;
        private const float AirHeightVariation = 0.3f;
        private const float AirLateralCells = 0.7f;
        private const float DeathBurstRadius = 0.5f;
        private const float BossBurstRadius = 1.5f;
        private const float SpeedVariation = 0.12f;
        private const float MinionSpread = 0.4f;
        private const float VolleyBurstRadius = 0.9f;
        private const float VolleyBurstHeight = 0.5f;
        private const float SlimeRadiusCells = 0.55f;

        // How far from the centre line a walker may be: up to the inner face of the edge stones, less a small gap and the
        // room its own body takes (Remco 2026-11-05: the slug boss slid under the stones). Every extra cell of road width
        // adds a little less of spread, so the crowd stays off the very edge in the corners. A body whose data gives no
        // width is estimated from its scale.
        private const float KerbMargin = 0.05f;
        private const float BodyHalfWidthPerScale = 0.3f;
        // A ground body (a slug's foot) wider than the road narrows to fit between the stones, but never below this share.
        private const float MinBodyFit = 0.8f;
        private const float MaxLateralCells = 0.35f;
        private const float MaxLateralPerExtraCell = 0.35f;
        private const float MinLateral = 0.02f;
        // The tightest arc any flyer turns on, in cells, however slow it flies.
        private const float MinTurnRadiusCells = 0.75f;
        // A flyer that swings past a gate on an arc must come within this share of its attack range of the gate.
        private const float GateSwingReachShare = 0.6f;

        private readonly LevelContext _context;
        private readonly Transform _parent;
        private readonly Vector3[][] _paths;
        private readonly float _kerb;
        private readonly float _maxLateral;
        private readonly int _firstFlightPath;
        private readonly System.Random _random;
        private readonly EnemyDeathEffectPool _deathEffects;
        private readonly LiquidPools _liquids;
        private readonly Vector3[] _gates;
        private readonly List<Enemy> _living = new List<Enemy>(128);
        // Ruling 196: the bosses on a raid; they bite no base.
        private readonly HashSet<Enemy> _raiders = new HashSet<Enemy>();
        private int _escortSlot;
        private readonly List<int> _nestBuffer = new List<int>(8);
        private readonly SurpriseWatch _surprises;
        private readonly EscortSettings _escort;
        private readonly CalledRoads _calledRoads;
        // The toughest plated walker sent so far in this level: the plated part of a level boss's brood (EscortRule).
        private EnemyDefinition _toughestPlated;
        private HeroTarget _heroTarget;
        private readonly WaveBountyBook _bounties = new WaveBountyBook();
        private int _wave;
        private readonly Dictionary<EnemyDefinition, ObjectPool<Enemy>> _pools = new Dictionary<EnemyDefinition, ObjectPool<Enemy>>();

        /// <param name="random">The spawner's draws (nest choice, spread, pool cells); seeded for a reproducible run.</param>
        public EnemySpawner(LevelContext context, Transform parent, System.Random random = null)
        {
            _random = random ?? new System.Random();
            _context = context;
            _parent = parent;
            _deathEffects = new EnemyDeathEffectPool(parent);
            _liquids = new LiquidPools(context.Level);
            Slime = new SlimeField(_living, context.Structures, SlimeRadiusCells * context.Level.CellSize, context.Difficulty.StructureDamageMultiplier);

            RoadCorridor road = context.Level.Road;
            _paths = new Vector3[context.Level.Paths.Length][];
            _firstFlightPath = 0;
            for (int i = 0; i < _paths.Length; i++)
            {
                _paths[i] = road.Route(i);
                if (_firstFlightPath == 0 && context.Level.Paths[i].Flying)
                {
                    _firstFlightPath = i;
                }
            }

            _gates = new Vector3[context.Level.Blockades.Length];
            for (int i = 0; i < _gates.Length; i++)
            {
                _gates[i] = road.CentreOf(context.Level.Blockades[i].Cell);
            }

            _kerb = road.HalfWidthCells * context.Level.CellSize - KerbMargin;
            _maxLateral = StrayCells(road.Width) * context.Level.CellSize;
            _surprises = SurpriseWatch.For(context.Level);
            _calledRoads = new CalledRoads(context.Level);
            _escort = EscortRule.For(context.Difficulty, BalanceRules.Default);
        }

        /// <summary>
        /// Every creature on the field, whatever sent it: a wave, a nest, a boss's brood, a split. Counted off the list
        /// itself (round 88c), so the level can never read "cleared" while one of them still lives.
        /// </summary>
        public int Alive => _living.Count;

        /// <summary>Every enemy on the field right now, in spawn order.</summary>
        public IReadOnlyList<Enemy> Living => _living;

        /// <summary>The slime the trail layers leave; the level view draws it.</summary>
        public SlimeField Slime { get; }

        /// <summary>Health scale of the wave under way, set by the controller; minions a boss releases inherit it.</summary>
        public float WaveHealthScale { get; set; } = 1f;

        /// <summary>The current wave's level boss health on top of <see cref="WaveHealthScale"/> (WaveDefinition.BossHealthScale); a continent boss does not take it.</summary>
        public float WaveBossHealthScale { get; set; } = 1f;

        /// <summary>The current wave's own multiplier for a continent boss, in place of <see cref="WaveHealthScale"/> (WaveDefinition.ContinentBossHealth); zero leaves it on the wave's.</summary>
        public float WaveContinentBossHealth { get; set; }

        /// <summary>The share of its bounty a boss of the current wave pays (<see cref="BossBounty"/>): settled as it is sent, whatever wave it dies in.</summary>
        public float WaveBossBountyShare { get; set; } = 1f;

        /// <summary>Whether a boss of a level's last wave pays anything, for what the player is told about it.</summary>
        public static bool LastWaveBossPays => BalanceRules.Default.FinalBossBountyShare > 0f;

        /// <summary>
        /// The wave (1 is the first) that sends what is spawned from now on, and the share of their bounties its creatures
        /// pay (<see cref="WaveBounty"/>), whichever wave they fall in.
        /// </summary>
        public void BeginWave(int wave, float bountyShare)
        {
            _wave = wave;
            _bounties.Open(wave, bountyShare);
        }

        /// <summary>Advances what the spawner runs between spawns: the slime on the road. Called once per frame.</summary>
        public void Step(float deltaTime)
        {
            Slime.SetHero(_context.Hero);
            Slime.Step(deltaTime);
        }

        /// <summary>How far from the centre line of a road this many cells wide a walker may stray, in cells.</summary>
        public static float StrayCells(int roadWidth) => MaxLateralCells + (roadWidth - 1) * MaxLateralPerExtraCell;

        /// <summary>How far past the middle of the road's outer row of cells a walker may stray, in cells.</summary>
        public static float StrayPastRowCells(int roadWidth) => Mathf.Max(0f, StrayCells(roadWidth) - (roadWidth - 1) * 0.5f);

        /// <param name="nest">For a nest spawn, the index of the level's nest it comes out of; -1 picks one at random.</param>
        public void Spawn(EnemyDefinition definition, int pathIndex, SpawnSource source = SpawnSource.Gate, int nest = -1)
        {
            if (definition.Boss != null && KeepsRaider(definition))
            {
                return;
            }

            LevelDefinition level = _context.Level;
            if (definition.Boss != null && definition.Boss.Arrival == BossArrival.ColonyRig && TrySpawnAtRig(definition))
            {
                return;
            }

            if (BreaksOutOnItsRoad(definition))
            {
                SpawnUnderRoad(definition, pathIndex);
                return;
            }

            // The wave says per group where a boss comes in; an entrance the level does not have falls back to the gate.
            if (source == SpawnSource.Entrance)
            {
                if (level.BossEntrance.Kind != EntranceKind.Gate)
                {
                    SpawnThroughEntrance(definition, level.BossEntrance);
                    return;
                }

                source = SpawnSource.Gate;
            }

            if (source == SpawnSource.Nest)
            {
                SpawnFromNest(definition, nest);
                return;
            }

            if (source != SpawnSource.Gate)
            {
                SpawnFromPool(definition, LiquidPools.KindOf(source), definition.IsBoss ? level.BossEntrance.Cell : level.MainRoad[0]);
                return;
            }

            bool air = definition.Flies;
            float cell = level.CellSize;
            float lateralRoom = air
                ? AirLateralCells * cell
                : Mathf.Clamp(_kerb - BodyHalf(definition), 0f, _maxLateral);
            float lateral = Range(-lateralRoom, lateralRoom);
            Vector3[] route = Mathf.Abs(lateral) > MinLateral ? PathOffset.Shift(_paths[pathIndex], lateral) : _paths[pathIndex];
            if (air)
            {
                route = FlightRoute(definition, route);
            }

            Launch(definition, route, FlightHeight(definition), EnemyOrigin.Gate, 0f);
            _context.GateSpawned.Raise(pathIndex);
            if (_surprises.PathSpawned(pathIndex, Time.time))
            {
                _context.SurpriseSpotted.Raise(_paths[pathIndex][0]);
            }
        }

        // Ruling 196: a boss that burrows and whose arrival is a rift is sent out under the first cell of its own road;
        // its mechanic hides it and breaks it out a few cells in.
        private static bool BreaksOutOnItsRoad(EnemyDefinition definition) =>
            definition.Boss != null && definition.Boss.Arrival == BossArrival.Rift && definition.Boss.EntersFromTheGround;

        private Enemy SpawnUnderRoad(EnemyDefinition definition, int pathIndex) =>
            Launch(definition, _paths[pathIndex], 0f, EnemyOrigin.Ground, 0f);

        /// <summary>
        /// Sends a level's last boss on its raid (ruling 196), under the start of this road and with the bar it has in
        /// that last wave, whatever wave is under way. It calls no brood; whoever sent it takes it off the field again
        /// with <see cref="Withdraw"/>, unpaid. Until then it is a boss like any other, the base included (ruling 205).
        /// </summary>
        public Enemy SpawnRaidBoss(EnemyDefinition definition, int pathIndex, WaveDefinition finale)
        {
            float ofThisWave = WaveContinentBossHealth;
            WaveContinentBossHealth = finale.ContinentBossHealth > 0f ? finale.ContinentBossHealth : finale.HealthMultiplier;
            Enemy raider = SpawnUnderRoad(definition, pathIndex);
            WaveContinentBossHealth = ofThisWave;
            // Ruling 201: a raider comes alone; its brood walks with it in its fight only.
            if (raider.TryGetComponent(out BossAbilities powers))
            {
                powers.HoldBrood();
            }

            _raiders.Add(raider);
            return raider;
        }

        /// <summary>
        /// Asked when a wave sends a boss whose raider is still on the field (ruling 207): true when whoever runs the raid
        /// keeps that raider as the wave's boss. Unset, or false, the wave's boss is sent as always.
        /// </summary>
        public System.Func<Enemy, bool> RaiderStays { get; set; }

        // Ruling 207: a raider still up when its own wave sends it is that wave's boss. No second one comes, it keeps its
        // bar, counts for this wave and calls its brood from here on.
        private bool KeepsRaider(EnemyDefinition definition)
        {
            if (RaiderStays == null)
            {
                return false;
            }

            foreach (Enemy raider in _raiders)
            {
                if (raider.Definition != definition || !raider.IsAlive || !RaiderStays(raider))
                {
                    continue;
                }

                _raiders.Remove(raider);
                raider.SentBy(_wave);
                if (raider.TryGetComponent(out BossAbilities powers))
                {
                    powers.ReleaseBrood();
                }

                return true;
            }

            return false;
        }

        // A continent boss that answers the colony's drill comes up under the rig beside the field and makes for the road;
        // its own mechanic hides it until it breaks out. Without a rig it uses the entrance the wave names.
        private bool TrySpawnAtRig(EnemyDefinition definition)
        {
            var clearance = new StructureClearance(_context.Level);
            if (!clearance.HasColonyRig)
            {
                return false;
            }

            Vector3 start = clearance.ColonyRigPosition;
            Vector3[] route = WayToRoad(start, definition.Flies, out float progress);
            Launch(definition, route, 0f, EnemyOrigin.Ground, progress);
            return true;
        }

        // A boss that does not use the gate comes up where the level says: out of a pool or out of the ground.
        private void SpawnThroughEntrance(EnemyDefinition definition, BossEntrance entrance)
        {
            if (entrance.Kind == EntranceKind.Pool)
            {
                TerrainKind kind = _context.Level.Terrain.KindAt(entrance.Cell);
                SpawnFromPool(definition, TerrainMap.IsLiquid(kind) ? kind : TerrainKind.Water, entrance.Cell);
                return;
            }

            Vector3 start = _context.Level.Grid.CellToWorld(entrance.Cell);
            Vector3[] route = WayToRoad(start, definition.Flies, out float progress);
            Launch(definition, route, FlightHeight(definition), EnemyOrigin.Ground, progress);
        }

        // The way of a creature that starts off the road. A walker joins no road that is closed on this wave (S5,
        // RouteSchedule: a crust not broken yet, a fallen span); a flyer's way is drawn as ever, no seal stops it.
        private Vector3[] WayToRoad(Vector3 start, bool flies, out float progress) =>
            OffRoadRoute.Build(_context.Level, start, out progress, flies ? null : _context.Routes);

        // Out of the pool nearest the given cell, in open liquid, then straight for the nearest road.
        private void SpawnFromPool(EnemyDefinition definition, TerrainKind kind, Vector2Int near)
        {
            if (!_liquids.TryFindPool(kind, near, out IReadOnlyList<Vector2Int> pool))
            {
                // Without such a pool the enemy simply takes the main road, so a data slip never loses a wave.
                Spawn(definition, definition.Flies ? _firstFlightPath : 0);
                return;
            }

            Vector2Int cell = _liquids.SurfaceCell(pool, _random.Next());
            Vector3 start = _context.Level.Grid.CellToWorld(cell);
            Vector3[] route = WayToRoad(start, definition.Flies, out float progress);
            EnemyOrigin origin = kind == TerrainKind.Water ? EnemyOrigin.Water : kind == TerrainKind.Lava ? EnemyOrigin.Lava : kind == TerrainKind.Ice ? EnemyOrigin.Ice : kind == TerrainKind.Bog ? EnemyOrigin.Bog : kind == TerrainKind.Rift ? EnemyOrigin.Rift : EnemyOrigin.Quicksand;
            Launch(definition, route, FlightHeight(definition), origin, progress);
        }

        // Out of the given nest (drawn ahead, so its origin opens in time) or one of the level's nests of the creature's
        // element at random (a sinkhole only from its wave on, C2-F6), then for the nearest road. A flyer still dives at the gate nearest its way when it strikes gates.
        private void SpawnFromNest(EnemyDefinition definition, int index)
        {
            ElementNest[] nests = _context.Level.Nests;
            if (index < 0 || index >= nests.Length)
            {
                _nestBuffer.Clear();
                for (int i = 0; i < nests.Length; i++)
                {
                    if (nests[i].Element == definition.Element && nests[i].OpenOn(_wave))
                    {
                        _nestBuffer.Add(i);
                    }
                }

                if (_nestBuffer.Count == 0)
                {
                    Spawn(definition, definition.Flies ? _firstFlightPath : 0);
                    return;
                }

                index = _nestBuffer[_random.Next(_nestBuffer.Count)];
            }

            ElementNest chosen = nests[index];
            Vector3 start = _context.Level.Grid.CellToWorld(chosen.Cell);
            Vector3[] route = WayToRoad(start, definition.Flies, out float progress);
            if (definition.Flies)
            {
                route = FlightRoute(definition, route);
            }

            Launch(definition, route, FlightHeight(definition), NestOrigin(chosen.Element), progress);
            if (_surprises.NestSpawned(index, Time.time))
            {
                _context.SurpriseSpotted.Raise(start);
            }
        }

        /// <summary>How a creature leaves a nest of its element: a stone nest sits in a rift, so it claws out of the crack.</summary>
        public static EnemyOrigin NestOrigin(Element element) =>
            LevelValidator.NestTerrain(element) == TerrainKind.Rift ? EnemyOrigin.Rift : EnemyOrigin.Nest;

        private float FlightHeight(EnemyDefinition definition) =>
            definition.Flies ? AirHeight + Range(-AirHeightVariation, AirHeightVariation) : 0f;

        // What a boss laser locks onto: the nearest tower or gate in reach, or the hero when they stand closer.
        private IStructure FindLaserTarget(Vector3 origin, float range)
        {
            IStructure best = _context.Structures.FindNearest(origin, range);
            Commander hero = _context.Hero;
            if (hero == null || hero.IsDown || hero.IsFlying)
            {
                return best;
            }

            float heroSqr = (hero.transform.position - origin).sqrMagnitude;
            if (heroSqr > range * range || (best != null && (best.Position - origin).sqrMagnitude <= heroSqr))
            {
                return best;
            }

            _heroTarget ??= new HeroTarget(hero);
            return _heroTarget;
        }

        /// <summary>How far along each road what this boss sends out now may join it, for <see cref="SpawnFromCrack"/>.</summary>
        public float[] CallLimits(Enemy boss) => _calledRoads.LimitsOf(boss);

        /// <summary>
        /// A creature a boss sends up out of a crack or an egg at a point on the field, then making for the nearest road. A
        /// walker keeps to the limits its boss had when it was sent or laid (<see cref="CallLimits"/>), so it skips no gate.
        /// </summary>
        /// <param name="parent">The boss or egg it comes from: it belongs to the same wave.</param>
        public void SpawnFromCrack(EnemyDefinition definition, Vector3 point, float[] limits, Enemy parent)
        {
            if (definition == null)
            {
                return;
            }

            Vector3[] route = definition.Flies
                ? WayToRoad(point, true, out float progress)
                : OffRoadRoute.Build(_context.Level, point, out progress, _context.Routes, limits);
            Launch(definition, route, FlightHeight(definition), EnemyOrigin.Rift, progress, parent: parent);
        }

        /// <summary>
        /// Puts a creature on the field at a point and hands it back (a boss's egg in a pool): its route leads to the nearest
        /// road, but whoever placed it usually holds it there.
        /// </summary>
        /// <param name="parent">The boss that places it: it belongs to the same wave.</param>
        public Enemy SpawnAt(EnemyDefinition definition, Vector3 point, Enemy parent)
        {
            if (definition == null)
            {
                return null;
            }

            Vector3[] route = WayToRoad(point, definition.Flies, out float progress);
            route[0] = new Vector3(point.x, 0f, point.z);
            return Launch(definition, route, 0f, EnemyOrigin.Lava, progress, parent: parent);
        }

        /// <summary>
        /// Puts a creature on the field at a point and sends it along one of the level's paths from the point of that path
        /// nearest to it (a boss's shard taking its own route); a flyer at its flight height.
        /// </summary>
        /// <param name="parent">The boss it splits off from: it belongs to the same wave.</param>
        public Enemy SpawnOnPath(EnemyDefinition definition, Vector3 point, int pathIndex, Enemy parent)
        {
            if (definition == null || pathIndex < 0 || pathIndex >= _paths.Length)
            {
                return null;
            }

            Vector3[] route = RouteFrom(_paths[pathIndex], new Vector3(point.x, 0f, point.z), out float progress);
            return Launch(definition, route, FlightHeight(definition), EnemyOrigin.Gate, progress, parent: parent);
        }

        /// <summary>The world points of one of the level's paths, from its start to the base.</summary>
        public IReadOnlyList<Vector3> PathPoints(int pathIndex) => pathIndex >= 0 && pathIndex < _paths.Length ? _paths[pathIndex] : new Vector3[0];

        // From a point onto the nearest spot of a path and along the rest of it; the progress counts from the path's start.
        private static Vector3[] RouteFrom(Vector3[] path, Vector3 start, out float progress)
        {
            progress = 0f;
            if (path.Length < 2)
            {
                return new[] { start, path.Length > 0 ? path[0] : start };
            }

            int bestSegment = 0;
            Vector3 bestPoint = path[0];
            float bestSqr = float.MaxValue;
            for (int i = 1; i < path.Length; i++)
            {
                Vector3 a = new Vector3(path[i - 1].x, 0f, path[i - 1].z);
                Vector3 b = new Vector3(path[i].x, 0f, path[i].z);
                Vector3 ab = b - a;
                float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(start - a, ab) / ab.sqrMagnitude) : 0f;
                Vector3 on = a + ab * t;
                float sqr = (on - start).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    bestSegment = i;
                    bestPoint = on;
                }
            }

            var route = new List<Vector3>(path.Length - bestSegment + 2) { start, bestPoint };
            for (int i = bestSegment; i < path.Length; i++)
            {
                route.Add(path[i]);
            }

            for (int i = 1; i < bestSegment; i++)
            {
                progress += Vector3.Distance(path[i - 1], path[i]);
            }

            progress += Vector3.Distance(path[bestSegment - 1], bestPoint);
            return route.ToArray();
        }

        /// <summary>Takes a creature off the field without a reward or a hit on the base (an egg that hatched).</summary>
        public void Withdraw(Enemy enemy)
        {
            if (enemy != null && _living.Contains(enemy))
            {
                Release(enemy);
            }
        }

        // The way of a creature that comes out of a boss's body, from where the boss is: the rest of the boss's route, or,
        // for a walker while an act has the boss off its road, the road the rule of CalledRoads gives it.
        private Vector3[] RouteFromBoss(EnemyDefinition definition, Enemy boss, out float progress)
        {
            if (definition.Flies || _calledRoads.FollowsItsRoute(boss))
            {
                progress = boss.PathProgress;
                return boss.RemainingRoute();
            }

            return OffRoadRoute.Build(_context.Level, boss.Position, out progress, _context.Routes, _calledRoads.LimitsOf(boss));
        }

        /// <summary>Sends a creature out of a boss's body, down the boss's road (<see cref="CalledRoads"/>).</summary>
        public void SpawnMinion(EnemyDefinition definition, Enemy boss)
        {
            if (definition == null || boss == null)
            {
                return;
            }

            Vector3[] route = RouteFromBoss(definition, boss, out float progress);
            Vector3 scatter = new Vector3(Range(-MinionSpread, MinionSpread), 0f, Range(-MinionSpread, MinionSpread));
            route[0] += scatter;
            Launch(definition, route, FlightHeight(definition), EnemyOrigin.Gate, progress, parent: boss);
        }

        // A creature of a level boss's brood (round 88b): as tough as the ordinary creatures of the boss's own wave, whichever
        // wave is under way by now, and paying the rule's share of its bounty.
        private void SpawnEscort(EnemyDefinition definition, Enemy boss, float healthMultiplier, float bountyShare)
        {
            if (definition == null || boss == null)
            {
                return;
            }

            // Out of the boss's front, not from under its feet, and then at a run to a place of its own ahead of it
            // (round 88c): a creature as slow as its boss would otherwise walk on top of it for the whole road.
            BalanceRules rules = BalanceRules.Default;
            float cell = _context.Level.CellSize;
            float bossHalf = BodyHalf(boss.Definition);
            float ownHalf = BodyHalf(definition);
            int slot = _escortSlot;
            _escortSlot = (_escortSlot + 1) % Mathf.Max(1, rules.EscortSlots);
            float lead = ownHalf + (rules.EscortLeadCells + slot * rules.EscortSpacingCells) * cell;
            Vector3 heading = new Vector3(boss.Heading.x, 0f, boss.Heading.z);
            Vector3 scatter = new Vector3(Range(-MinionSpread, MinionSpread), 0f, Range(-MinionSpread, MinionSpread));
            Vector3[] route = RouteFromBoss(definition, boss, out float progress);
            // A creature too slow to take a place ahead of this boss (a plated walker behind a fast boss) comes out
            // behind it instead: the boss walks away from it, and neither covers the other. Judged at the creature's
            // slowest pace, so one kind always comes out the same way.
            float slowest = definition.Speed * (1f - SpeedVariation);
            if (!EscortDash.Reaches(lead, slowest, boss.GroundSpeed, rules.EscortDashFactor))
            {
                float back = bossHalf + ownHalf;
                var behind = new Vector3[route.Length + 1];
                behind[0] = route[0] - heading * back + scatter;
                System.Array.Copy(route, 0, behind, 1, route.Length);
                Launch(definition, behind, FlightHeight(definition), EnemyOrigin.Gate, progress - back, healthMultiplier, bountyShare, boss);
                return;
            }

            route[0] += heading * bossHalf + scatter;
            Enemy escort = Launch(definition, route, FlightHeight(definition), EnemyOrigin.Gate, progress + bossHalf, healthMultiplier, bountyShare, boss);
            escort.ApplyHaste(rules.EscortDashFactor, EscortDash.Seconds(lead, escort.GroundSpeed, boss.GroundSpeed, rules.EscortDashFactor));
        }

        private static float LengthOf(Vector3[] route)
        {
            float length = 0f;
            for (int i = 1; i < route.Length; i++)
            {
                float dx = route[i].x - route[i - 1].x;
                float dz = route[i].z - route[i - 1].z;
                length += Mathf.Sqrt(dx * dx + dz * dz);
            }

            return length;
        }

        // A continent boss with a multiplier of its own on this wave trades the wave's for it.
        private float ContinentBossOverWave() => WaveContinentBossHealth > 0f && WaveHealthScale > 0f ? WaveContinentBossHealth / WaveHealthScale : 1f;

        // A boss's call reaches everyone on the field but the boss itself.
        private void Rally(Enemy caller, float speedFactor, float seconds)
        {
            for (int i = 0; i < _living.Count; i++)
            {
                if (_living[i] != caller)
                {
                    _living[i].ApplyHaste(speedFactor, seconds);
                }
            }
        }

        /// <param name="escortHealth">For a creature of a level boss's brood: the health multiplier it walks in with; below zero for every other spawn.</param>
        /// <param name="parent">The creature it comes from, whose wave it belongs to; without one it is the current wave's.</param>
        private Enemy Launch(EnemyDefinition definition, Vector3[] route, float height, EnemyOrigin origin, float progress, float escortHealth = -1f, float bountyShare = 1f, Enemy parent = null)
        {
            Enemy enemy = PoolFor(definition).Get();
            DifficultyProfile difficulty = _context.Difficulty;
            float ordinary = difficulty.HealthMultiplier * _context.Level.EnemyHealthScale * WaveHealthScale;
            enemy.Initialize(
                definition,
                route,
                escortHealth >= 0f ? escortHealth : ordinary * difficulty.PlatedHealthFor(definition) * (definition.IsBoss && definition.Boss == null ? WaveBossHealthScale : 1f) * (definition.Boss != null ? difficulty.BossHealthShare * definition.Boss.HealthOn(difficulty.name) * ContinentBossOverWave() : 1f),
                definition.IsBoss ? bountyShare * WaveBossBountyShare : bountyShare,
                height,
                _context.Targets,
                _context.Structures,
                1f + Range(-SpeedVariation, SpeedVariation),
                origin,
                progress,
                difficulty.StructureDamageMultiplier,
                EscortRule.Binds(definition) ? BalanceRules.Default.BossGateShare : escortHealth >= 0f ? BalanceRules.Default.EscortGateShare : 1f);
            if (!definition.Flies && definition.GroundBody)
            {
                float half = BodyHalf(definition);
                enemy.FitBody(half > _kerb ? Mathf.Max(MinBodyFit, _kerb / half) : 1f);
            }

            enemy.SentBy(parent != null ? parent.SentByWave : _wave);
            _living.Add(enemy);
            _toughestPlated = EscortRule.Tougher(_toughestPlated, definition);
            if (definition.IsBoss)
            {
                _context.BossesAlive++;
                // A level boss walks under the escort rule; a continent boss keeps its own staged calls.
                if (EscortRule.Binds(definition) && enemy.TryGetComponent(out BossAbilities powers))
                {
                    powers.StageEscort(LengthOf(route), ordinary, definition.Flies ? null : _toughestPlated);
                }
            }

            _context.EnemySpawned.Raise(enemy);
            return enemy;
        }

        // Half its body across its heading: its data (a continent boss's own), else an estimate from its scale.
        private float BodyHalf(EnemyDefinition definition) =>
            definition.BodyHalfWidth > 0f ? definition.BodyHalfWidth
            : definition.Boss != null ? definition.Boss.BodyHalfWidth
            : definition.Scale * BodyHalfWidthPerScale * _context.Level.CellSize;

        // A flyer's route as it flies it: every corner rounded on the arc its speed and turn rate allow (FlightCurve). A
        // flyer that strikes a gate swings past it on an arc too, as long as that arc still brings it well within its
        // reach of the gate (it stops there to strike); a dive too sharp for that keeps its point at the gate.
        private Vector3[] FlightRoute(EnemyDefinition definition, Vector3[] route)
        {
            float radius = TurnRadius(definition, _context.Level.CellSize);
            if (definition.GateStrikes <= 0 || _gates.Length == 0 || route.Length < 2)
            {
                return FlightCurve.Round(route, radius);
            }

            Vector3[] swung = FlightCurve.Round(WithGateDetour(route, out Vector3 gate), radius);
            float reach = definition.AttackRange * GateSwingReachShare;
            for (int i = 0; i < swung.Length - 1; i++)
            {
                if (DistanceToSegmentSqr(gate, swung[i], swung[i + 1]) <= reach * reach)
                {
                    return swung;
                }
            }

            return WithGateDetour(FlightCurve.Round(route, radius), out _);
        }

        /// <summary>The radius a flyer rounds the corners of its route on, in world units.</summary>
        public static float TurnRadius(EnemyDefinition definition, float cellSize) =>
            FlightCurve.Radius(definition.Speed, definition.TurnRate, MinTurnRadiusCells * cellSize);

        // The gate nearest the flight route becomes a waypoint, inserted before the first point past it, so the
        // flyer dives at the gate and carries on along its route afterwards.
        private Vector3[] WithGateDetour(Vector3[] route, out Vector3 gate)
        {
            gate = Vector3.zero;
            if (_gates.Length == 0 || route.Length < 2)
            {
                return route;
            }

            int bestSegment = -1;
            Vector3 bestGate = Vector3.zero;
            float bestSqr = float.MaxValue;
            for (int g = 0; g < _gates.Length; g++)
            {
                for (int i = 0; i < route.Length - 1; i++)
                {
                    float sqr = DistanceToSegmentSqr(_gates[g], route[i], route[i + 1]);
                    if (sqr < bestSqr)
                    {
                        bestSqr = sqr;
                        bestSegment = i;
                        bestGate = _gates[g];
                    }
                }
            }

            var result = new Vector3[route.Length + 1];
            for (int i = 0; i <= bestSegment; i++)
            {
                result[i] = route[i];
            }

            gate = new Vector3(bestGate.x, 0f, bestGate.z);
            result[bestSegment + 1] = gate;
            for (int i = bestSegment + 1; i < route.Length; i++)
            {
                result[i + 1] = route[i];
            }

            return result;
        }

        private static float DistanceToSegmentSqr(Vector3 point, Vector3 a, Vector3 b)
        {
            Vector3 line = b - a;
            line.y = 0f;
            Vector3 toPoint = point - a;
            toPoint.y = 0f;
            float lengthSqr = line.sqrMagnitude;
            float t = lengthSqr > 0f ? Mathf.Clamp01(Vector3.Dot(toPoint, line) / lengthSqr) : 0f;
            Vector3 nearest = a + line * t;
            float dx = nearest.x - point.x;
            float dz = nearest.z - point.z;
            return dx * dx + dz * dz;
        }

        private float Range(float min, float max) => min + (float)_random.NextDouble() * (max - min);

        private ObjectPool<Enemy> PoolFor(EnemyDefinition definition)
        {
            if (_pools.TryGetValue(definition, out ObjectPool<Enemy> pool))
            {
                return pool;
            }

            pool = new ObjectPool<Enemy>(() => CreateEnemy(definition), e => e.gameObject.SetActive(true), e => e.gameObject.SetActive(false));
            _pools[definition] = pool;
            return pool;
        }

        private Enemy CreateEnemy(EnemyDefinition definition)
        {
            var go = new GameObject("Enemy");
            go.transform.SetParent(_parent, false);
            var enemy = go.AddComponent<Enemy>();
            var view = go.AddComponent<EnemyView>();
            view.Initialize(_deathEffects);
            EnvironmentSet environment = _context.Level.Theme != null ? _context.Level.Theme.Environment : null;
            view.Wear(environment != null ? environment.CoatOf(definition) : null);
            if (definition.Hidden.Hides)
            {
                // After the view: the window's view plays its clips on it.
                go.AddComponent<HiddenWindow>();
                go.AddComponent<HiddenWindowView>().Wear(environment != null ? environment.DiggerWake : null);
            }

            if (definition.Mend.Mends)
            {
                go.AddComponent<FrostThreads>();
                go.AddComponent<FrostThreadsView>();
            }

            if (definition.Seal.Seals)
            {
                go.AddComponent<SealedIceView>();
            }

            if (definition.Abilities.Length > 0)
            {
                var abilities = go.AddComponent<BossAbilities>();
                abilities.Initialize(_context.Structures, SpawnMinion, FindLaserTarget, Rally);
                abilities.SetDamageMultiplier(_context.Difficulty.StructureDamageMultiplier);
                abilities.SetEscortShare(_context.Difficulty.BossEscortShare);
                abilities.SetEscortRule(_escort, SpawnEscort);
                abilities.Pulsed += OnBossPulsed;
                abilities.LaserChanged += on => _context.BossLaserChanged.Raise(on);
                abilities.MinionsReleased += (centre, color) => _context.BossMinionsReleased.Raise(centre);
                abilities.Volleyed += (origin, points, color, flight) => _context.BossVolleyed.Raise(origin);
                abilities.VolleyLanded += OnVolleyLanded;
                abilities.Rallied += (centre, color) => _context.BossRallied.Raise(centre);
                go.AddComponent<BossAbilityView>();
            }

            enemy.Killed += OnKilled;
            enemy.ReachedEnd += OnReachedEnd;
            enemy.GaveUp += Withdraw;
            enemy.Attacked += OnAttacked;
            enemy.TrailDropped += Slime.Add;
            return enemy;
        }

        private void OnBossPulsed(Vector3 centre, float radius, Color color)
        {
            _context.Projectiles.PlayBurst(centre, radius, _context.Projectiles.Vfx.BossPulse, color);
            _context.BossPulsed.Raise(centre);
        }

        private void OnAttacked(Vector3 position) => _context.StructureHit.Raise(position);

        // A boss's bolt lands on a gun: a flash in the bolt's colour on the gun itself, so the player sees which gun was hit.
        private void OnVolleyLanded(Vector3 position, Color color)
        {
            _context.Projectiles.PlayBurst(position + Vector3.up * VolleyBurstHeight, VolleyBurstRadius, _context.Projectiles.Vfx.Default, color);
            _context.StructureHit.Raise(position);
        }

        private void OnKilled(Enemy enemy)
        {
            // The wave's share is taken here and nowhere else; the wallet then takes the difficulty's income.
            _context.Wallet.Earn(_bounties.Pay(enemy.SentByWave, enemy.Reward));
            // A boss goes down in a chain of blasts; any other creature in a small burst.
            if (enemy.Definition.IsBoss)
            {
                _context.Projectiles.PlayBurst(enemy.Position, BossBurstRadius, _context.Projectiles.Vfx.BossDeath);
            }
            else
            {
                _context.Projectiles.PlayBurst(enemy.Position, DeathBurstRadius);
            }
            _context.EnemyKilled.Raise(enemy);
            _context.EnemyDefeated.Raise();
            Enrage(enemy);
            Release(enemy);
        }

        // A pack avenges its dead: every pack mate close enough breaks into a run.
        private void Enrage(Enemy fallen)
        {
            EnemyDefinition definition = fallen.Definition;
            if (!definition.Rages)
            {
                return;
            }

            float radiusSqr = definition.RageRadius * definition.RageRadius;
            for (int i = 0; i < _living.Count; i++)
            {
                Enemy mate = _living[i];
                if (mate == fallen || mate.Definition != definition || !mate.IsAlive)
                {
                    continue;
                }

                if ((mate.Position - fallen.Position).sqrMagnitude <= radiusSqr)
                {
                    mate.ApplyHaste(definition.RageSpeedMultiplier, definition.RageSeconds);
                }
            }
        }

        private void OnReachedEnd(Enemy enemy)
        {
            _context.BaseHealth.TakeDamage(enemy.Definition.BaseDamage);
            Release(enemy);
        }

        private void Release(Enemy enemy)
        {
            // Only once: a creature killed in the step it reaches the base must not count off twice.
            if (!_living.Remove(enemy))
            {
                return;
            }

            _raiders.Remove(enemy);
            enemy.Deactivate();
            _pools[enemy.Definition].Release(enemy);
            if (enemy.Definition.IsBoss)
            {
                _context.BossesAlive = Mathf.Max(0, _context.BossesAlive - 1);
                // The HUD drops the boss's name the moment it is gone.
                _context.Changed.Raise();
            }
        }
    }
}
