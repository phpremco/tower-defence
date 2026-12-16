using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using Game.Towers;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// Hatred of the Cold (the Cinder Matriarch, Docs/BOSSES.md): she leaves the road to hunt the towers that chill, the
    /// nearest first. A thin heat line runs to the hunted tower and it starts to glow warm; she walks between the pads round
    /// every tower and over the rock ridges (plants burn as she passes), takes a lava pool as a shortcut when one lies
    /// nearer her target, and smashes the tower into a wreck that can be rebuilt. One tower per approach, never more than
    /// about a quarter of the towers; without cold on the field she walks the road. Her trail of lava burns the towers it
    /// touches and the walkers less; from her brood phase she lays eggs in the lava pools that hatch unless shot.
    /// Round C2-F9 (the Gravemaw standard): she hunts only a cold tower the player can answer (a gun that shoots ground
    /// stands near it) and within her reach; else she takes the road on to the base. On a raid (ruling 196) she fights as
    /// above half her bar but lays no eggs, and once she has lost her share of the bar she came up with she makes for the
    /// nearest lava bank and dives away; what she lost stays lost for her fight.
    /// Round PT2 (Remco: the finale never threatened the base): in her own fight she must come a good way along the road
    /// between two hunts, and from her march phase (half her bar) she hunts no more: she roars, catches fire and marches on
    /// the base, faster and through the gates in her way, and drops her eggs in the lava of her own trail as she comes. (The walk
    /// to a pool bank took half a minute of the finale and led her back to the start of the road.)
    /// </summary>
    public sealed class HuntSignature : IBossSignature, IRaidingSignature
    {
        private const float ChooseEverySeconds = 0.5f;
        private const float BurnEverySeconds = 0.25f;
        private const float AuraIntensity = 2.6f;
        private const float SmashBurstRadius = 1.6f;
        private const float EnrageBurstRadius = 2.6f;
        private const float EggJitter = 0.35f;
        private const float ClutchRetrySeconds = 5f;
        private const float RetryUnreachableSeconds = 12f;
        private const float BodyTailShare = 0.45f;
        private const float BodyLengthPerScale = 4.6f;
        private static readonly Color Warm = new Color(1f, 0.45f, 0.12f);
        private static readonly Color Cinders = new Color(1f, 0.5f, 0.15f);

        private readonly ContinentBossBrain _brain;
        private readonly List<ColdHunt.Candidate> _candidates = new List<ColdHunt.Candidate>(32);
        private readonly List<Tower> _candidateTowers = new List<Tower>(32);
        private readonly HashSet<Tower> _unreachable = new HashSet<Tower>();
        private readonly List<float> _levelSlows = new List<float>(4);
        // The standing guns that shoot ground (no gate, no base turret, nothing cold): what answers a place she goes to.
        private readonly List<Vector3> _guns = new List<Vector3>(32);
        private RaidClock _raid;
        private bool _entered;
        private LavaTrail _trail;
        private LavaTrailView _trailView;
        private TowerAuraView _aura;
        private BroodKeeper _brood;
        private CrackLineView _heatLine;
        private Tower _hunted;
        private float _sinceSmash;
        private float _sinceChoose;
        private bool _coldWaiting;
        private float _sinceStructureLook;
        private float _sinceUnreachable;
        private float _sinceBurn;
        private float _sinceClutch;
        private float _clutchWait;
        private int _clutches;
        // Her march on the base: begun, and its roar still to come (she may be on a gate or under the lava when it begins).
        private bool _marching;
        private bool _roarDue;
        private float _leftRoadAt;
        private RageGlowView _rage;
        private int _mostTowers;

        public HuntSignature(ContinentBossBrain brain)
        {
            _brain = brain;
            _aura = TowerAuraView.Create(brain.Field.Effects, "HuntedGlow");
            _rage = RageGlowView.Create(brain.Field.Effects, "MatriarchRage");
            _brood = BroodKeeper.Create(brain.Field);
            _brood.Shot += () => _brain.Record.EggsShot++;
            _brood.Hatched += () => _brain.Record.EggsHatched++;
        }

        private BossField Field => _brain.Field;
        private Enemy Enemy => _brain.Enemy;
        private EnemyView View => _brain.View;
        private BossDefinition Boss => _brain.Boss;
        private HuntPower Hunt => _brain.Boss.Hunt;
        private Vector3 Position => _brain.transform.position;

        /// <summary>The tower she is after right now, or null.</summary>
        public Tower Hunted => _hunted;

        /// <summary>True once she has stopped hunting and marches on the base (round PT2).</summary>
        public bool Marching => _marching;

        /// <summary>Her trail of lava, for the tests.</summary>
        public LavaTrail Trail => _trail;

        // Its raid ends at its share of the bar and at nothing else (ruling 205).
        private bool RaidOver => _raid != null && _raid.IsOver(Enemy.Health.BarFraction);

        public bool LeavingRaid { get; private set; }

        public float RaidSecondsUp => _raid != null ? _raid.Up : 0f;

        public float RaidProgress => _raid != null ? _raid.Progress(Enemy.Health.BarFraction) : -1f;

        public void EndRaid() => _raid = null;

        // A raid that is over climbs down off the gate it stands on and leaves.
        // Round C2-F9: she does not sit out a gate while a cold tower her hunt may take waits (a repaired gate would hold her
        // there for good), nor once her raid is over.
        // On her march she stays until the gate breaks.
        public bool WantsOffStructure => RaidOver || _coldWaiting;

        public bool TryLeaveGate(Vector3 land) => true;

        public void Begin()
        {
            if (_trail == null || !Mathf.Approximately(_trail.Lifetime, Hunt.TrailSeconds))
            {
                _trail = new LavaTrail(Hunt.TrailSeconds, Hunt.TrailSpacing);
                if (_trailView != null)
                {
                    Object.Destroy(_trailView.gameObject);
                }

                _trailView = LavaTrailView.Create(Field.Effects, _trail, Hunt.TrailRadius);
                _trailView.ReachUnder(_brain.transform);
            }

            _trail.Clear();
            _trailView.Clear();
            _trailView.SetEmbers(true);
            _brood.Configure(Hunt.Hatchling, Hunt.HatchlingsPerEgg, Hunt.HatchSeconds);
            _unreachable.Clear();
            _hunted = null;
            _sinceSmash = Cooldown;
            _leftRoadAt = ColdHunt.NeverLeft;
            _marching = false;
            _roarDue = false;
            _rage.Hide();
            _sinceChoose = ChooseEverySeconds;
            _coldWaiting = false;
            _sinceStructureLook = 0f;
            _sinceClutch = 0f;
            _clutches = 0;
            _clutchWait = 0f;
            _mostTowers = 0;
            _raid = _brain.IsRaid ? new RaidClock(_brain.RaidShare, Enemy.Health.BarFraction) : null;
            _entered = false;
            LeavingRaid = false;
        }

        public IEnumerator Entrance() => null;

        public IEnumerator AtStructure(IStructure structure) => null;

        public void OnRoad(float deltaTime)
        {
        }

        public IEnumerator NextAct()
        {
            // The brain asks for her first act once she stands on the bank after her rise: from here a raid's seconds count.
            _entered = true;
            // A hit may have taken her past half her bar since her last step: the turn comes before anything else she would do.
            LookForTheMarch();
            if (RaidOver)
            {
                return RaidLeave();
            }

            if (_roarDue)
            {
                return Enrage();
            }

            if (BroodDue())
            {
                return LayEggs();
            }

            if (_marching)
            {
                return null;
            }

            _sinceChoose += Time.deltaTime;
            if (_sinceChoose < ChooseEverySeconds)
            {
                return null;
            }

            _sinceChoose = 0f;
            Tower target = ChooseTarget();
            return target != null ? HuntDown(target) : null;
        }

        public void Always(float deltaTime)
        {
            LookForTheMarch();
            LookForColdFromStructure(deltaTime);
            ForgetUnreachable(deltaTime);
            _sinceSmash += deltaTime;
            _sinceClutch += deltaTime;
            if (_raid != null && _entered && !_brain.Hidden)
            {
                _raid.Tick(deltaTime);
            }

            bool walking = !Enemy.IsConcealed && !_brain.OnStructure;
            if (walking)
            {
                _trail.Walk(Position - Enemy.Heading * Hunt.TrailBehind);
            }
            else
            {
                _trail.Lift();
            }

            _sinceBurn += deltaTime;
            if (_sinceBurn >= BurnEverySeconds)
            {
                Burn(_sinceBurn);
                _sinceBurn = 0f;
            }
        }

        public void End()
        {
            _aura.Hide();
            _heatLine?.Fade();
            _heatLine = null;
            _trail.Lift();
            _trailView.SetEmbers(false);
            _rage.Hide();
            _hunted = null;
        }

        // ---------------------------------------------------------------- the hunt

        // On a gate or the base she looks out for a cold tower now and then, as on the road.
        private void LookForColdFromStructure(float deltaTime)
        {
            if (!_brain.OnStructure || _brain.IsRaid || _marching)
            {
                _coldWaiting = false;
                _sinceStructureLook = 0f;
                return;
            }

            _sinceStructureLook += deltaTime;
            if (_sinceStructureLook < ChooseEverySeconds)
            {
                return;
            }

            _sinceStructureLook = 0f;
            // Round C2-F9b: only for a tower she has room to strike, or she would step off and straight back on again.
            Tower target = ChooseTarget();
            _coldWaiting = target != null && StrikeSpotFor(target, out _);
        }

        private bool StrikeSpotFor(Tower target, out Vector3 spot)
        {
            spot = Vector3.zero;
            BossClip smash = BossClip.Of(View, ModelClipRole.Smash, Boss.MechanicClipRate);
            float tail = BodyLengthPerScale * _brain.Scale * BodyTailShare;
            return smash.Exists && BossRoutes.StrikeSpot(Field, target.Position, smash.Anchor, tail, _brain.BodyHalfWidth, Position, out spot, out _);
        }

        private Tower ChooseTarget()
        {
            Field.Refresh();
            _mostTowers = Mathf.Max(_mostTowers, Field.Towers.Count);
            if (!ColdHunt.MayHunt(_brain.Record.Smashed.Count, _mostTowers, _sinceSmash, Cooldown)
                || (!_brain.IsRaid && !ColdHunt.HasAdvanced(_leftRoadAt, Enemy.PathProgress, Hunt.AdvanceCells * Field.Grid.CellSize)))
            {
                return null;
            }

            _candidates.Clear();
            _candidateTowers.Clear();
            ReadGuns();
            float cell = Field.Grid.CellSize;
            foreach (Tower tower in Field.Towers)
            {
                _candidateTowers.Add(tower);
                bool answered = ColdHunt.IsAnswered(tower.Position, _guns, Hunt.AnswerReach * cell, Hunt.MinGuns);
                _candidates.Add(new ColdHunt.Candidate(tower.Position, IsCold(tower.Definition), Huntable(tower), answered));
            }

            int pick = ColdHunt.Choose(Position, _candidates, Hunt.HuntReach * cell);
            return pick >= 0 ? _candidateTowers[pick] : null;
        }

        private bool IsCold(TowerDefinition definition)
        {
            _levelSlows.Clear();
            for (int i = 0; i <= definition.MaxLevelIndex; i++)
            {
                _levelSlows.Add(definition.GetLevel(i).SlowFactor);
            }

            return ColdHunt.IsCold(definition.SlowFactor, _levelSlows);
        }

        // Round C2-F9 (ruling 179): every standing gun that shoots ground and chills nothing, never a gate or a base turret.
        private void ReadGuns()
        {
            _guns.Clear();
            foreach (Tower tower in Field.Towers)
            {
                if (tower != null && tower.IsAlive && !tower.IsWrecked && tower.CanBeSold && (tower.Definition.Targets & TargetLayers.Ground) != 0
                    && !IsCold(tower.Definition))
                {
                    _guns.Add(tower.Position);
                }
            }
        }

        // Round C2-F9b: a tower she found no way or no room to strike is left alone for a while, not for the whole fight: she
        // looks again from elsewhere on her road, and a tower sold or a gate broken meanwhile may have opened the way.
        private void MarkUnreachable(Tower target)
        {
            _unreachable.Add(target);
            _sinceUnreachable = 0f;
        }

        private void ForgetUnreachable(float deltaTime)
        {
            if (_unreachable.Count == 0)
            {
                return;
            }

            _sinceUnreachable += deltaTime;
            if (_sinceUnreachable >= RetryUnreachableSeconds)
            {
                _unreachable.Clear();
            }
        }

        private bool Huntable(Tower tower) => tower != null && tower.IsAlive && !tower.IsUpset && !_unreachable.Contains(tower)
            && Field.Context.Structures.Contains(tower);

        // She smells it (the heat line, the warm glow), walks to it off the road (or swims there through the lava),
        // smashes it and goes back to the road.
        private IEnumerator HuntDown(Tower target)
        {
            BossClip smash = BossClip.Of(View, ModelClipRole.Smash, Boss.MechanicClipRate);
            Field.Refresh();
            if (!StrikeSpotFor(target, out Vector3 spot))
            {
                // Round C2-F9b: no room to strike it from yet; she keeps to her road and looks again later (MarkUnreachable).
                MarkUnreachable(target);
                yield break;
            }

            _brain.State = "Hunting";
            _brain.Record.Hunts++;
            _leftRoadAt = Enemy.PathProgress;
            _hunted = target;
            Enemy.SetDirected(true);
            yield return Smell(target);
            if (_brain.TryPlanDiveTowards(spot, Hunt.DiveGain, out ContinentBossBrain.DivePlan dive))
            {
                _trail.Lift();
                yield return _brain.Dive(dive, false);
                Field.Refresh();
                if (!StrikeSpotFor(target, out spot))
                {
                    MarkUnreachable(target);
                    yield return GiveUp();
                    yield break;
                }
            }

            bool arrived = false;
            View.UseMoveCycle(ModelClipRole.HuntMove);
            Enemy.SetPace(Hunt.HuntPace);
            yield return _brain.WalkTo(Field.Grid.WorldToCell(spot), true, () => !Huntable(target) || RaidOver || _marching, value => arrived = value, "Hunting");
            View.UseMoveCycle(ModelClipRole.Move);
            Enemy.SetPace(Stride);
            if (RaidOver || _marching)
            {
                // Driven off on her way, or past half her bar: she leaves or marches from here (her next act).
                yield return GiveUp();
                yield break;
            }

            if (!arrived || !Huntable(target))
            {
                if (!arrived && Huntable(target))
                {
                    MarkUnreachable(target);
                }

                yield return GiveUp();
                yield break;
            }

            yield return Smash(target, smash);
            yield return GiveUp();
        }

        // "She has smelled you": she rears and roars while a thin heat line runs to the tower and it starts to glow warm.
        private IEnumerator Smell(Tower target)
        {
            _brain.State = "Smelling";
            _aura.Show(target.Position, Warm, AuraIntensity, false);
            _heatLine?.Fade();
            var points = new List<Vector3> { Position, target.Position };
            _heatLine = CrackLineView.Create(Field.Effects, Field.Draped(points), CrackStyle.Heat);
            BossClip roar = BossClip.Of(View, ModelClipRole.Roar, Boss.MechanicClipRate);
            Enemy.Place(Position, BossGeometry.Flat(target.Position - Position));
            if (roar.Exists)
            {
                View.PlayScripted(ModelClipRole.Roar, roar.Rate);
                _brain.TellRoar();
            }

            float seconds = Mathf.Max(Hunt.HeatLineSeconds, roar.Seconds);
            float elapsed = 0f;
            while (elapsed < seconds && _brain.Alive)
            {
                elapsed += Time.deltaTime;
                _heatLine.OpenTo(_heatLine.Length * Mathf.Clamp01(elapsed / Hunt.HeatLineSeconds));
                yield return null;
            }

            View.ReleaseScript();
            // The thread of heat has told the player; it cools while she sets off.
            _heatLine.Fade();
            _heatLine = null;
            _brain.State = "Hunting";
        }

        // Facing the tower, the blow lands at the clip's moment: the tower becomes a wreck (a rebuild brings it back).
        private IEnumerator Smash(Tower target, BossClip smash)
        {
            _brain.State = "Smashing";
            Enemy.Place(_brain.OnGround(Position), BossGeometry.Flat(target.Position - Position));
            View.PlayScripted(ModelClipRole.Smash, smash.Rate, true);
            yield return _brain.Wait(smash.Moment);
            if (_brain.Alive && Huntable(target))
            {
                int towers = Mathf.Max(1, Field.Towers.Count);
                target.Smash(Position);
                _brain.Record.Smashed.Add(target);
                _brain.Record.MostFieldShare = Mathf.Max(_brain.Record.MostFieldShare, _brain.Record.Smashed.Count / (float)Mathf.Max(towers, _mostTowers));
                _brain.Impact(target.Position, SmashBurstRadius, Cinders);
                Field.Context.BossImpact.Raise(Boss.ImpactKick);
                _sinceSmash = 0f;
            }

            yield return _brain.Wait(smash.Seconds - smash.Moment);
            View.ReleaseScript();
        }

        private IEnumerator GiveUp()
        {
            Calm();
            if (!RaidOver)
            {
                yield return _brain.BackToRoad();
            }
        }

        private void Calm()
        {
            _aura.Hide();
            _heatLine?.Fade();
            _heatLine = null;
            _hunted = null;
            View.UseMoveCycle(_marching ? ModelClipRole.HuntMove : ModelClipRole.Move);
            Enemy.SetPace(Stride);
        }

        // ---------------------------------------------------------------- the march

        private float Stride => _marching ? Hunt.MarchPace : 1f;

        private float Cooldown => _brain.IsRaid ? Hunt.CooldownSeconds : Hunt.FinaleCooldownSeconds;

        // The turn is seen wherever she is, so a hunt under way ends and a gate she stands on already takes the harder blows.
        private void LookForTheMarch()
        {
            if (_marching || _brain.IsRaid || Enemy.Health.BarFraction > Hunt.MarchBelow)
            {
                return;
            }

            _marching = true;
            _roarDue = true;
            _brain.GateFactor = Hunt.MarchGateFactor;
            _brain.BaseFactor = Hunt.MarchBaseFactor;
            Enemy.SetDamageScale(Hunt.MarchDamageTaken);
            if (Hunt.MarchOpensShell && _brain.TryGetComponent(out BossAbilities powers))
            {
                powers.HoldWard();
            }

            _rage.Follow(_brain.transform, Enemy, View);
        }

        // She rears and roars where she stands, and from there on it is the road, the gates and the base.
        private IEnumerator Enrage()
        {
            _roarDue = false;
            Calm();
            Enemy.SetDirected(true);
            _brain.Impact(Position, EnrageBurstRadius, Cinders);
            Field.Context.BossImpact.Raise(Boss.ImpactKick);
            yield return _brain.Roar();
            if (_brain.Alive)
            {
                yield return _brain.BackToRoad();
            }
        }

        // ---------------------------------------------------------------- the raid's end

        // Driven off (ruling 205): to the nearest lava bank within her walk, tail to the shore, and down into the lava;
        // with no bank that near she sinks where she stands, the ground melting under her. The brain then tells whoever
        // runs the raid, who takes her off the field with what she has left.
        private IEnumerator RaidLeave()
        {
            LeavingRaid = true;
            Calm();
            _brain.State = "Leaving";
            Enemy.SetDirected(true);
            Field.Refresh();
            Vector3 heading = Enemy.Heading;
            TerrainKind kind = TerrainKind.Lava;
            float walk = Hunt.LeaveWalkCells * Field.Grid.CellSize;
            bool arrived = false;
            if (NearestBank(out TerrainKind bankKind, out Vector3 spot, out Vector3 facing, out _) && BossGeometry.FlatDistance(spot, Position) <= walk)
            {
                yield return _brain.WalkTo(Field.Grid.WorldToCell(spot), true, null, value => arrived = value, "Leaving");
                if (!arrived && _brain.Alive)
                {
                    // A gate or a tower beside her leaves no room for her body: a narrower way to the bank.
                    yield return _brain.WalkTo(Field.Grid.WorldToCell(spot), false, null, value => arrived = value, "Leaving");
                }

                if (arrived)
                {
                    // At the bank she faces away from the pool (as to lay); she turns and goes in head first.
                    heading = -facing;
                    kind = bankKind;
                }
            }

            if (!arrived && NearestLiquid(out TerrainKind near, out Vector3 liquid)
                && BossGeometry.FlatDistance(liquid, Position) <= Hunt.LeapCells * Field.Grid.CellSize)
            {
                // No way to a bank, but lava is close: she leaps at it and goes in head first. Round C2-F9b: she takes off
                // where her dive's own travel ends in the lava, so she never goes down on dry ground beside it.
                heading = BossGeometry.Flat(liquid - Position);
                kind = near;
                Vector3 takeOff = liquid - heading * _brain.DiveTravel;
                if (Vector3.Dot(takeOff - Position, heading) > 0f)
                {
                    yield return _brain.LeapTo(takeOff, heading);
                }
            }

            yield return _brain.SinkAway(heading, kind);
            if (_brain.Alive)
            {
                _brain.LeaveRaid();
            }
        }

        // ---------------------------------------------------------------- the trail

        // Every live patch burns what stands on it: structures hard, the walkers less (they are her brood's kin).
        private void Burn(float seconds)
        {
            float structureBurn = Hunt.TowerBurn * Field.Context.Difficulty.StructureDamageMultiplier * seconds;
            StructureRegistry structures = Field.Context.Structures;
            for (int i = 0; i < structures.Count; i++)
            {
                IStructure structure = structures[i];
                if (structure.IsAlive && !structure.IsBase && _trail.Touches(structure.Position, Hunt.TrailRadius))
                {
                    structure.TakeDamage(structureBurn);
                }
            }

            if (Field.Spawner == null)
            {
                return;
            }

            float walkerBurn = Hunt.WalkerBurn * seconds;
            IReadOnlyList<Enemy> living = Field.Spawner.Living;
            for (int i = living.Count - 1; i >= 0; i--)
            {
                Enemy walker = living[i];
                if (walker != Enemy && walker.IsAlive && !walker.Definition.Flies && walker.Definition != Hunt.Egg
                    && _trail.Touches(walker.Position, Hunt.TrailRadius))
                {
                    walker.TakeDamage(walkerBurn);
                }
            }
        }

        // ---------------------------------------------------------------- the brood

        // Ruling 196: her brood is her fight's support; a raider comes alone.
        private bool BroodDue() =>
            !_brain.IsRaid && Hunt.Egg != null && _clutches < Hunt.Clutches && Boss.PhaseAt(Enemy.Health.BarFraction) >= Hunt.BroodPhase
            && _sinceClutch >= _clutchWait && Field.Spawner != null;

        // To the bank of the nearest pool, tail over the liquid, and the eggs drop from her sac one by one.
        private IEnumerator LayEggs()
        {
            _sinceClutch = 0f;
            // A trip that finds no bank or no way is tried again soon; only a laid clutch counts.
            _clutchWait = ClutchRetrySeconds;
            _brain.State = "Brooding";
            Enemy.SetDirected(true);
            Field.Refresh();
            BossClip lay = BossClip.Of(View, ModelClipRole.LayEggs, Boss.MechanicClipRate);
            if (lay.Exists && _marching)
            {
                Vector3 behind = Position - Enemy.Heading * Hunt.SacBehind;
                yield return DropEggs(lay, Enemy.Heading, i => new Vector3(behind.x, Field.GroundAt(behind), behind.z) + EggSpread(Enemy.Heading, i));
                yield return _brain.BackToRoad();
                yield break;
            }

            if (!lay.Exists || !NearestBank(out TerrainKind kind, out Vector3 spot, out Vector3 facing, out Vector3 over))
            {
                yield return _brain.BackToRoad();
                yield break;
            }

            bool arrived = false;
            yield return _brain.WalkTo(Field.Grid.WorldToCell(spot), true, null, value => arrived = value, "Brooding");
            if (!arrived || !_brain.Alive)
            {
                yield return _brain.BackToRoad();
                yield break;
            }

            float surface = TerrainLiquidBuilder.SurfaceLevel(kind);
            yield return DropEggs(lay, facing, i =>
            {
                Vector3 drop = EggPoint(over, facing, i);
                return new Vector3(drop.x, surface, drop.z);
            });
            yield return _brain.BackToRoad();
        }

        // The clutch itself, where she stands: the eggs drop from her sac one by one between the clip's first and last egg.
        private IEnumerator DropEggs(BossClip lay, Vector3 facing, System.Func<int, Vector3> place)
        {
            _clutches++;
            _clutchWait = Hunt.ClutchInterval;
            _brain.State = "LayingEggs";
            Enemy.Place(_brain.OnGround(Position), facing);
            View.PlayScripted(ModelClipRole.LayEggs, lay.Rate, true);
            int eggs = Mathf.Max(1, Hunt.EggsPerClutch);
            float waited = 0f;
            for (int i = 0; i < eggs && _brain.Alive; i++)
            {
                float at = eggs > 1 ? Mathf.Lerp(lay.Cue, lay.Moment, i / (float)(eggs - 1)) : lay.Moment;
                yield return _brain.Wait(at - waited);
                waited = at;
                Vector3 drop = place(i);
                if (_brood.Lay(Hunt.Egg, Enemy, drop, facing) != null)
                {
                    _brain.Record.EggsLaid++;
                    _brain.Impact(drop, 0.5f, Cinders, false);
                }
            }

            yield return _brain.Wait(lay.Seconds - waited);
            View.ReleaseScript();
        }

        // The eggs spread a little across the pool behind her, each on a liquid cell.
        private Vector3 EggPoint(Vector3 over, Vector3 facing, int index)
        {
            Vector3 point = over + EggSpread(facing, index) - facing * EggJitter;
            return Field.Climb.KindAt(point) == SurfaceKind.Liquid ? point : over;
        }

        // How far to her side the egg of this number lies: the clutch side by side behind her.
        private Vector3 EggSpread(Vector3 facing, int index)
        {
            int count = Mathf.Max(1, Hunt.EggsPerClutch);
            float side = count > 1 ? (index / (float)(count - 1) - 0.5f) * 2f * EggJitter * 2f : 0f;
            return Vector3.Cross(Vector3.up, facing) * side;
        }

        // The nearest liquid cell of any of her pools, wherever she stands.
        private bool NearestLiquid(out TerrainKind kind, out Vector3 at)
        {
            kind = TerrainKind.Lava;
            at = Vector3.zero;
            float bestDistance = float.PositiveInfinity;
            foreach (TerrainKind candidate in PoolEntrance.KindsOf(Boss.Dive.Pools))
            {
                for (int p = 0; p < Field.Pools.Count(candidate); p++)
                {
                    foreach (Vector2Int cell in Field.Pools.Pool(candidate, p))
                    {
                        Vector3 world = Field.Grid.CellToWorld(cell);
                        float distance = BossGeometry.FlatDistance(world, Position);
                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            kind = candidate;
                            at = world;
                        }
                    }
                }
            }

            return !float.IsPositiveInfinity(bestDistance);
        }

        // The nearest bank of any of her pools where she can stand tail over the liquid. Round C2-F9: no gun need cover it
        // (ruling 179 is met on the road: what hatches walks into the guns), so the brood always comes.
        private bool NearestBank(out TerrainKind kind, out Vector3 spot, out Vector3 facing, out Vector3 over)
        {
            kind = TerrainKind.Lava;
            spot = facing = over = Vector3.zero;
            float bestDistance = float.PositiveInfinity;
            foreach (TerrainKind candidate in PoolEntrance.KindsOf(Boss.Dive.Pools))
            {
                for (int p = 0; p < Field.Pools.Count(candidate); p++)
                {
                    IReadOnlyList<Vector2Int> pool = Field.Pools.Pool(candidate, p);
                    if (!BossRoutes.BankSpot(Field, pool, Hunt.SacBehind, _brain.BodyHalfWidth, Position, out Vector3 stand, out Vector3 away, out Vector3 liquid))
                    {
                        continue;
                    }

                    float distance = BossGeometry.FlatDistance(stand, Position);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        kind = candidate;
                        spot = stand;
                        facing = away;
                        over = liquid;
                    }
                }
            }

            return !float.IsPositiveInfinity(bestDistance);
        }
    }
}
