using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.Drones
{
    /// <summary>
    /// Hands repair jobs to repair drones so they work like a crew instead of a swarm. Every damaged structure is
    /// scored by how badly it needs help against how long the drone would fly to reach it, each structure is
    /// claimed by one drone at a time, and a drone keeps its job until the structure is whole unless something
    /// far more urgent appears. The work has an order: what the player marked (<see cref="IRepairFocus"/>, round 88g), then
    /// standing towers and gates, then the base, and last a wreck the crew can raise (a base turret), which is left the
    /// moment anything else is damaged; the work put into it stays. A job another drone holds does not count in that
    /// order: the second drone takes the next thing down the list instead of waiting.
    /// Round FB1, the repair pause: a structure that was struck less than the drone's pause ago (<see cref="IStruck"/>) is
    /// under fire and cannot be welded. While any quiet work is left for a drone it takes that, by the same order and
    /// score, and gives up a job that came under fire for it; with nothing quiet left it keeps or takes the best job
    /// under fire and waits over it, so the weld starts the moment the blows stop. A quiet job is still finished first.
    /// One dispatcher per level, shared by every repair drone. Pure logic.
    /// </summary>
    public sealed class RepairDispatcher
    {
        /// <summary>Structures with this share of health or less count as critical and pull drones off other work.</summary>
        public const float CriticalFraction = 0.3f;

        /// <summary>A new job must beat the current one by this factor before a drone abandons work in progress.</summary>
        public const float SwitchFactor = 2.2f;

        private const float CriticalWeight = 3f;
        private const float BlockerWeight = 1.6f;
        private const float TravelWeight = 1f;

        private const int FocusRank = 0;
        private const int FieldRank = 1;
        private const int BaseRank = 2;
        private const int WreckRank = 3;

        private readonly StructureRegistry _structures;
        private readonly Dictionary<IStructure, object> _claims = new Dictionary<IStructure, object>();

        public RepairDispatcher(StructureRegistry structures)
        {
            _structures = structures;
        }

        /// <summary>
        /// The structure the worker should repair next: its current job while that still needs work, or the best
        /// unclaimed damaged structure, scored by need over travel time. Null when nothing needs repair.
        /// </summary>
        /// <param name="strikePause">Seconds after its last blow a structure cannot be welded (DroneDefinition.RepairPauseSeconds); zero for no pause.</param>
        public IStructure Assign(object worker, Vector3 position, float speed, IStructure current, float strikePause = 0f)
        {
            // A structure that left the field (sold, scrapped, a drone gone home to recharge) is no job any more: it still reads
            // as damaged, and a drone that kept it would fly to where it stood for ever (round 62: a tower sold under repair).
            if (current != null && (!NeedsWork(current) || !_structures.Contains(current)))
            {
                Release(worker, current);
                current = null;
            }

            // What the player marked first (round 88g), then standing towers and gates, then the base, and a wreck to raise
            // last (round 88e): a job of a later rank is taken, and kept, only while nothing of an earlier rank is left
            // for this worker. What another drone already holds is not left: one claim per structure stays.
            // Round FB1: quiet work first. Only with none left does the crew go and wait over what is under fire.
            bool quietOnly = HasQuietWork(worker, strikePause);
            if (current != null && quietOnly && UnderFire(current, strikePause))
            {
                Release(worker, current);
                current = null;
            }

            int urgent = MostUrgentRank(worker, quietOnly, strikePause);
            if (current != null && Rank(current) > urgent)
            {
                Release(worker, current);
                current = null;
            }

            float currentScore = current != null ? Score(current, position, speed) : 0f;
            IStructure best = null;
            float bestScore = 0f;
            for (int i = 0; i < _structures.Count; i++)
            {
                IStructure candidate = _structures[i];
                if (candidate == current || !NeedsWork(candidate) || IsClaimedByOther(candidate, worker) || Rank(candidate) > urgent
                    || (quietOnly && UnderFire(candidate, strikePause)))
                {
                    continue;
                }

                float score = Score(candidate, position, speed);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            if (current != null)
            {
                // Finish what is under way, unless the newcomer is critical and clearly more pressing.
                bool pressing = best != null && best.HealthFraction <= CriticalFraction && bestScore > currentScore * SwitchFactor;
                if (!pressing || current.HealthFraction <= CriticalFraction)
                {
                    return current;
                }

                Release(worker, current);
            }

            if (best != null)
            {
                _claims[best] = worker;
            }

            return best;
        }

        /// <summary>Gives a job back, when the drone is lost or done.</summary>
        public void Release(object worker, IStructure structure)
        {
            if (structure != null && _claims.TryGetValue(structure, out object owner) && owner == worker)
            {
                _claims.Remove(structure);
            }
        }

        public bool IsClaimed(IStructure structure) => structure != null && _claims.ContainsKey(structure);

        private bool IsClaimedByOther(IStructure structure, object worker)
        {
            return _claims.TryGetValue(structure, out object owner) && owner != worker;
        }

        /// <summary>
        /// True for a structure a repair crew has work on: a standing one that is damaged, or a wreck the crew can raise
        /// (<see cref="ICrewRaisable"/>, a base turret). Any other wreck is the player's to rebuild or scrap.
        /// </summary>
        public static bool NeedsWork(IStructure structure) =>
            structure.IsAlive ? structure.HealthFraction < 1f : structure is ICrewRaisable wreck && wreck.AwaitsCrew;

        /// <summary>
        /// True while the structure was struck less than <paramref name="strikePause"/> seconds ago (round FB1): a repair
        /// drone does not weld it. A structure that keeps no record of its blows is never under fire.
        /// </summary>
        public static bool UnderFire(IStructure structure, float strikePause) =>
            strikePause > 0f && structure is IStruck struck && struck.SecondsSinceStruck < strikePause;

        private bool HasQuietWork(object worker, float strikePause)
        {
            if (strikePause <= 0f)
            {
                return false;
            }

            for (int i = 0; i < _structures.Count; i++)
            {
                IStructure candidate = _structures[i];
                if (NeedsWork(candidate) && !IsClaimedByOther(candidate, worker) && !UnderFire(candidate, strikePause))
                {
                    return true;
                }
            }

            return false;
        }

        // The order the crew works in: what the player marked (whatever it is: a gun, a gate, a base turret to raise), then
        // what stands in the field and still fights or blocks, then the base, then a wreck it can raise (a base turret:
        // half a minute of work that must not cost a damaged gun or gate its repair unless the player says so).
        private static int Rank(IStructure structure) =>
            structure is IRepairFocus marked && marked.RepairFocus ? FocusRank : !structure.IsAlive ? WreckRank : structure.IsBase ? BaseRank : FieldRank;

        private int MostUrgentRank(object worker, bool quietOnly, float strikePause)
        {
            int urgent = int.MaxValue;
            for (int i = 0; i < _structures.Count; i++)
            {
                if (NeedsWork(_structures[i]) && !IsClaimedByOther(_structures[i], worker) && !(quietOnly && UnderFire(_structures[i], strikePause)))
                {
                    urgent = Mathf.Min(urgent, Rank(_structures[i]));
                }
            }

            return urgent;
        }

        // Need grows with the missing share of health, jumps for critical structures and for gates and the base,
        // and is divided by the seconds of flight so nearby work wins over a far one that is only slightly worse.
        private static float Score(IStructure structure, Vector3 position, float speed)
        {
            float missing = 1f - structure.HealthFraction;
            float need = missing * (structure.HealthFraction <= CriticalFraction ? CriticalWeight : 1f) * (structure.BlocksGround ? BlockerWeight : 1f);
            Vector3 delta = structure.Position - position;
            delta.y = 0f;
            float seconds = delta.magnitude / Mathf.Max(0.1f, speed);
            return need / (1f + seconds * TravelWeight);
        }
    }
}
