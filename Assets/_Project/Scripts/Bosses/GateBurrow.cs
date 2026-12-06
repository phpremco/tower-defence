using Game.Levels;

namespace Game.Bosses
{
    /// <summary>
    /// What a burrow means that comes due while the boss stands on a gate that still holds, on a level with known burrow
    /// spots (S5 M7b-3). It may climb down before the gate falls only for a burrow that really happens: one the plan
    /// allows from in front of that gate, with a line to its spot from where it climbs down. Climbing down puts it behind
    /// the gate, so leaving for anything else (a burrow the plan cancels, its roar) would carry it past a gate that holds,
    /// which only the last burrow may do (decision D6). Otherwise it stays, and the burrow stays due: it fires once, on
    /// the road, when the gate has fallen, and is planned from there. A burrow it leaves for is fired and kept here until
    /// it is off the gate, so nothing that changes meanwhile can leave it there without one. S5 P2: the cap ahead is the
    /// next STANDING gate, asked from the fight; a fallen one stops no burrow. A hunt (<see cref="HuntBurrow"/>) is never a
    /// reason to leave a gate: only a spot burrow is. Plain state without a scene.
    /// </summary>
    public sealed class GateBurrow
    {
        private readonly BurrowSpots _spots;
        private readonly BurrowLandings _landings;
        private readonly BurrowReach _reach;
        private readonly BurrowWindows _windows;
        private readonly System.Func<float, float> _nextStandingGate;
        private BurrowPlan _kept = BurrowPlan.Walk;

        /// <param name="nextStandingGate">
        /// Road covered at the first gate still standing beyond a place on the boss's road, or infinity (S5 P2).
        /// </param>
        public GateBurrow(BurrowLandings landings, BurrowSpots spots, in BurrowReach reach, BurrowWindows windows, System.Func<float, float> nextStandingGate)
        {
            _landings = landings;
            _spots = spots;
            _reach = reach;
            _windows = windows;
            _nextStandingGate = nextStandingGate;
        }

        /// <summary>How far the window used up by the last <see cref="PlanOnRoad"/> was broken, 0 to 1.</summary>
        public float LastBreak { get; private set; }

        /// <summary>Road covered at the first gate still standing beyond a place on the boss's road, or infinity.</summary>
        public float NextStandingGate(float progress) => _nextStandingGate(progress);

        /// <summary>
        /// True when it leaves the gate now for the burrow that is due. Until then nothing is fired and no window is used
        /// up, so it can be asked again and again.
        /// </summary>
        /// <param name="progress">Road it has covered, in front of the gate it stands on: that gate is still ahead.</param>
        /// <param name="hasLine">Whether a line leads to the plan's spot; only asked for a burrow that is not cancelled.</param>
        public bool TryLeave(ThresholdTracker burrows, float healthFraction, float progress, System.Func<BurrowPlan, bool> hasLine)
        {
            if (!burrows.IsDue(healthFraction))
            {
                return false;
            }

            BurrowPlan plan = Plan(progress, burrows.NextIsLast, _windows.BreakBefore);
            if (plan.Cancelled || !hasLine(plan))
            {
                return false;
            }

            burrows.TryCross(healthFraction);
            _windows.TakeBreak();
            _kept = plan;
            return true;
        }

        /// <summary>The burrow it left a gate for, once.</summary>
        public bool TryTake(out BurrowPlan plan)
        {
            plan = _kept;
            _kept = BurrowPlan.Walk;
            return !plan.Cancelled;
        }

        /// <summary>What a burrow that has just fired on the road does; it uses up the window before it.</summary>
        public BurrowPlan PlanOnRoad(float progress, bool last)
        {
            LastBreak = _windows.TakeBreak();
            return Plan(progress, last, LastBreak);
        }

        private BurrowPlan Plan(float progress, bool last, float windowBreak) =>
            BurrowTarget.Plan(_spots, progress, last, windowBreak, _landings.LastGateProgress, _reach, _windows.PassPermitted, _nextStandingGate(progress));
    }
}
