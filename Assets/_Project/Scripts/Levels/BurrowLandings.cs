using System.Collections.Generic;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// Where a burrowing boss stands exposed, for every burrow spot of a level and for a burrow that was cut short. One
    /// rule for all: it stands on the middle of its own road, where the road passes the spot, and never nearer to a gate
    /// than its clearance. A place nearer than that, on either side of the gate, becomes the place in front of it, so
    /// where it stands never carries it past a gate (decision D6: only the plan may). The gates are the level's, not the
    /// field's: a fallen gate counts like a standing one. Nothing here depends on what the player built.
    /// </summary>
    public sealed class BurrowLandings
    {
        private readonly RoadLine _road;
        private readonly List<float> _gates = new List<float>();
        private readonly List<BurrowLanding> _all = new List<BurrowLanding>();
        private readonly float _clearance;

        /// <param name="besideRoad">Cells from the boss's road within which a spot or a gate is that road's.</param>
        /// <param name="gateClearance">Cells it keeps between where it stands and a gate.</param>
        public BurrowLandings(LevelDefinition level, float besideRoad, float gateClearance)
            : this(level, besideRoad, gateClearance, MainPath(level))
        {
        }

        /// <param name="path">Index of the ground path whose road this is (round B9: every road of a level with several).</param>
        public BurrowLandings(LevelDefinition level, float besideRoad, float gateClearance, int path)
        {
            float cell = level.CellSize;
            _clearance = gateClearance * cell;
            _road = new RoadLine(path >= 0 ? level.Road.Route(path) : new Vector3[0]);
            foreach (BlockadeSpot gate in level.Blockades)
            {
                float at = _road.Project(level.Grid.CellToWorld(gate.Cell), out float off);
                if (off <= besideRoad * cell)
                {
                    _gates.Add(at);
                }
            }

            _gates.Sort();
            for (int i = 0; i < level.BurrowSpots.Length; i++)
            {
                Vector3 spot = level.BurrowSpotAt(i);
                float at = _road.Project(spot, out float off);
                if (off <= besideRoad * cell)
                {
                    _all.Add(LandingOf(level, i, spot, StandProgress(at)));
                }
            }

            _all.Sort((a, b) => a.Progress != b.Progress ? a.Progress.CompareTo(b.Progress) : a.Spot.CompareTo(b.Spot));
        }

        /// <summary>The landings on the boss's own road, in the order the road passes them.</summary>
        public IReadOnlyList<BurrowLanding> All => _all;

        /// <summary>The boss's own road.</summary>
        public RoadLine Road => _road;

        /// <summary>Road covered at the last gate of the boss's road, or zero without one.</summary>
        public float LastGateProgress => _gates.Count > 0 ? _gates[_gates.Count - 1] : 0f;

        /// <summary>Road covered at the first gate beyond a place on the road, or infinity.</summary>
        public float NextGateAfter(float progress)
        {
            foreach (float gate in _gates)
            {
                if (gate > progress)
                {
                    return gate;
                }
            }

            return float.PositiveInfinity;
        }

        /// <summary>
        /// Where a boss that entered off the road comes back to it (S5 M7b-1b): the first landing at or past a share of the
        /// road from its start, in front of the first gate. False when none lies there.
        /// </summary>
        public bool TryReturn(float roadShare, out BurrowLanding landing)
        {
            float from = roadShare * _road.Length;
            float before = _gates.Count > 0 ? _gates[0] : float.PositiveInfinity;
            foreach (BurrowLanding each in _all)
            {
                if (each.Progress >= from && each.Progress < before)
                {
                    landing = each;
                    return true;
                }
            }

            landing = default;
            return false;
        }

        /// <summary>
        /// Where it stands after a burrow that was cut short: the place on its road nearest to where it was, between where
        /// it dived and where it would have come up, by the same rule.
        /// </summary>
        public Vector3 StandNear(Vector3 at, float from, float to, out Vector3 heading) =>
            _road.At(StandProgress(_road.Project(at, Mathf.Min(from, to), to, out _)), out heading);

        private BurrowLanding LandingOf(LevelDefinition level, int spot, Vector3 spotPoint, float progress)
        {
            Vector3 stand = _road.At(progress, out Vector3 heading);
            Vector3? rock = null;
            if (spot < level.BurrowRocks.Length)
            {
                Vector3 at = level.BurrowRockAt(spot);
                at.y = 0f;
                rock = (at - stand).magnitude <= LevelDefinition.MostBurrowRockCells * level.CellSize ? at : (Vector3?)null;
            }

            return new BurrowLanding(spot, spotPoint, progress, stand, heading, rock);
        }

        // From the last gate back, so a place moved in front of one gate is still checked against the gate before it.
        private float StandProgress(float progress)
        {
            for (int i = _gates.Count - 1; i >= 0; i--)
            {
                if (Mathf.Abs(progress - _gates[i]) < _clearance)
                {
                    progress = _gates[i] - _clearance;
                }
            }

            return Mathf.Clamp(progress, 0f, _road.Length);
        }

        // The level's first ground path, or -1 without one.
        private static int MainPath(LevelDefinition level)
        {
            for (int i = 0; i < level.Paths.Length; i++)
            {
                if (!level.Paths[i].Flying)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
