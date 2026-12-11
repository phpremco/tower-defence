using System.Collections.Generic;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>All attackable structures of one level.</summary>
    public sealed class StructureRegistry
    {
        private readonly List<IStructure> _structures = new List<IStructure>();

        // C2-F4: what is set out to be bitten. Kept apart from the structures, so nothing that looks for a gun, a gate
        // or something to repair ever finds a lure.
        private readonly List<ILure> _lures = new List<ILure>();

        public void Add(IStructure structure) => _structures.Add(structure);

        public void Remove(IStructure structure) => _structures.Remove(structure);

        public int Count => _structures.Count;

        public IStructure this[int index] => _structures[index];

        public bool Contains(IStructure structure) => _structures.Contains(structure);

        public void AddLure(ILure lure) => _lures.Add(lure);

        public void RemoveLure(ILure lure) => _lures.Remove(lure);

        /// <summary>Returns the nearest living lure whose radius reaches the point, or null.</summary>
        public ILure FindLure(Vector3 origin)
        {
            ILure best = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < _lures.Count; i++)
            {
                ILure candidate = _lures[i];
                if (!candidate.IsAlive)
                {
                    continue;
                }

                float dx = candidate.Position.x - origin.x;
                float dz = candidate.Position.z - origin.z;
                float sqr = dx * dx + dz * dz;
                if (sqr <= candidate.LureRadius * candidate.LureRadius && sqr < bestSqr)
                {
                    best = candidate;
                    bestSqr = sqr;
                }
            }

            return best;
        }

        /// <summary>
        /// The share of every blow a gun beside the road takes (towers and base turrets; a gate, the base and the hero take
        /// the blow in full). The level sets it from its difficulty (DifficultyProfile.TowerDamageFactor).
        /// </summary>
        public float GunDamageShare { get; set; } = 1f;

        /// <summary>Returns the living structure with the lowest health share below full, or null when all are healthy.</summary>
        public IStructure FindMostDamaged()
        {
            IStructure worst = null;
            float lowest = 1f;

            for (int i = 0; i < _structures.Count; i++)
            {
                IStructure candidate = _structures[i];
                if (candidate.IsAlive && candidate.HealthFraction < lowest)
                {
                    worst = candidate;
                    lowest = candidate.HealthFraction;
                }
            }

            return worst;
        }

        /// <summary>Adds up the boosts of every support structure whose radius reaches the position.</summary>
        public void SupportAt(Vector3 position, out float rangeBonus, out float rateBonus)
        {
            rangeBonus = 0f;
            rateBonus = 0f;

            for (int i = 0; i < _structures.Count; i++)
            {
                if (!(_structures[i] is ISupportSource source) || !source.IsAlive || source.SupportRadius <= 0f)
                {
                    continue;
                }

                float dx = source.Position.x - position.x;
                float dz = source.Position.z - position.z;
                if (dx * dx + dz * dz <= source.SupportRadius * source.SupportRadius)
                {
                    rangeBonus += source.RangeBonus;
                    rateBonus += source.RateBonus;
                }
            }
        }

        /// <summary>Returns the nearest living blockade within the stopping distance, or null.</summary>
        public IStructure FindBlocker(Vector3 origin, float distance)
        {
            IStructure best = null;
            float bestSqr = distance * distance;

            for (int i = 0; i < _structures.Count; i++)
            {
                IStructure candidate = _structures[i];
                if (!candidate.BlocksGround)
                {
                    continue;
                }

                float dx = candidate.Position.x - origin.x;
                float dz = candidate.Position.z - origin.z;
                float sqr = dx * dx + dz * dz;
                if (sqr <= bestSqr)
                {
                    best = candidate;
                    bestSqr = sqr;
                }
            }

            return best;
        }

        /// <summary>
        /// How high a walker at a point climbs to pass over a bridged structure (a gate a boss stands on): the full top
        /// height on it, falling off to zero at the given reach; zero away from every bridge.
        /// </summary>
        public float BridgeLiftAt(Vector3 origin, float reach)
        {
            float lift = 0f;
            for (int i = 0; i < _structures.Count; i++)
            {
                if (!(_structures[i] is IBridgeable bridge) || !bridge.IsBridged)
                {
                    continue;
                }

                float dx = _structures[i].Position.x - origin.x;
                float dz = _structures[i].Position.z - origin.z;
                float distance = Mathf.Sqrt(dx * dx + dz * dz);
                if (distance < reach)
                {
                    float share = 1f - distance / reach;
                    lift = Mathf.Max(lift, bridge.BridgeHeight * Mathf.SmoothStep(0f, 1f, share));
                }
            }

            return lift;
        }

        /// <summary>Damages every living structure within a radius and returns how many were hit.</summary>
        public int DamageInRadius(Vector3 origin, float radius, float damage)
        {
            int hits = 0;
            float radiusSqr = radius * radius;
            for (int i = _structures.Count - 1; i >= 0; i--)
            {
                IStructure candidate = _structures[i];
                if (!candidate.IsAlive)
                {
                    continue;
                }

                float dx = candidate.Position.x - origin.x;
                float dz = candidate.Position.z - origin.z;
                if (dx * dx + dz * dz <= radiusSqr)
                {
                    candidate.TakeDamage(damage);
                    hits++;
                }
            }

            return hits;
        }

        /// <summary>
        /// Fills results with the nearest living structures within range, closest first, at most count of them. With
        /// <paramref name="openOnly"/> the ones that bar the road (gates, the base, the hero) are left out: a volley at the guns.
        /// </summary>
        public void FindNearest(Vector3 origin, float range, int count, List<IStructure> results, bool openOnly = false)
        {
            results.Clear();
            float rangeSqr = range * range;
            for (int i = 0; i < _structures.Count; i++)
            {
                IStructure candidate = _structures[i];
                if (!candidate.IsAlive || (openOnly && candidate.BlocksGround))
                {
                    continue;
                }

                float dx = candidate.Position.x - origin.x;
                float dz = candidate.Position.z - origin.z;
                float sqr = dx * dx + dz * dz;
                if (sqr > rangeSqr)
                {
                    continue;
                }

                // Insertion keeps the short list sorted; a volley never asks for more than a handful.
                int at = results.Count;
                while (at > 0 && DistanceSqr(results[at - 1], origin) > sqr)
                {
                    at--;
                }

                results.Insert(at, candidate);
                if (results.Count > count)
                {
                    results.RemoveAt(results.Count - 1);
                }
            }
        }

        private static float DistanceSqr(IStructure structure, Vector3 origin)
        {
            float dx = structure.Position.x - origin.x;
            float dz = structure.Position.z - origin.z;
            return dx * dx + dz * dz;
        }

        /// <summary>Returns the nearest living structure within range, or null.</summary>
        public IStructure FindNearest(Vector3 origin, float range) => FindNearest(origin, range, range);

        /// <summary>
        /// Returns the nearest living structure within range, or null; one that bars the road (a gate, the base, the hero)
        /// counts only within <paramref name="blockerRange"/>. An attack that carries far to the guns beside the road
        /// (round 88b) so never reaches a gate from further than the creature's own range.
        /// </summary>
        public IStructure FindNearest(Vector3 origin, float range, float blockerRange)
        {
            IStructure best = null;
            float bestSqr = range * range;
            float blockerSqr = blockerRange * blockerRange;

            for (int i = 0; i < _structures.Count; i++)
            {
                IStructure candidate = _structures[i];
                if (!candidate.IsAlive)
                {
                    continue;
                }

                float dx = candidate.Position.x - origin.x;
                float dz = candidate.Position.z - origin.z;
                float sqr = dx * dx + dz * dz;
                if (candidate.BlocksGround && sqr > blockerSqr)
                {
                    continue;
                }

                if (sqr <= bestSqr)
                {
                    best = candidate;
                    bestSqr = sqr;
                }
            }

            return best;
        }
    }
}
