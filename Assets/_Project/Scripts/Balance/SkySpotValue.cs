using System;
using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// What a sky gun's spot is worth to a flight route (round rHUM): the seconds a flyer spends in its reach. That is the
    /// flight in reach over the flyer's speed plus the time it stands still there: flyers stop at a gate under their route to
    /// bite it, and at the base. So a spot beside the base or beside a gate on a route beats one in mid-flight, Remco's own
    /// rule for anti-air ("the first one next to the base, later ones where a route passes a gate").
    /// </summary>
    public static class SkySpotValue
    {
        /// <summary>A gate counts as under a route when a route cell lies within this many cells of it.</summary>
        public const float UnderRouteCells = 1.5f;

        /// <summary>Seconds a flyer of this speed spends in reach of a gun at the spot on this route, stops included.</summary>
        public static float Seconds(LevelGeometry geometry, Cell spot, float range, LevelGeometry.Route route, float flyerSpeed, HumanStyle style)
        {
            if (route == null || route.Cells.Count == 0)
            {
                return 0f;
            }

            int cells = geometry.InReach(spot, range, route).Length;
            float flight = flyerSpeed > 0f ? cells * geometry.CellSize / flyerSpeed : 0f;
            return flight + Dwell(geometry, spot, range, route, style);
        }

        /// <summary>The stop time in reach: every gate under the route in reach, and the route's end (the base) in reach.</summary>
        public static float Dwell(LevelGeometry geometry, Cell spot, float range, LevelGeometry.Route route, HumanStyle style)
        {
            float reach = geometry.ReachAt(spot, range) / geometry.CellSize;
            float seconds = 0f;
            foreach (Cell gate in geometry.Gates)
            {
                if (Distance(spot, gate) <= reach && UnderRoute(gate, route))
                {
                    seconds += style.GateDwellSeconds;
                }
            }

            Cell end = route.Cells[route.Cells.Count - 1];
            return seconds + (Distance(spot, end) <= reach ? style.BaseDwellSeconds : 0f);
        }

        /// <summary>Distance in cells from a spot to where the flyers strike the base: the nearest end of a flight route.</summary>
        public static float BaseDistance(LevelGeometry geometry, Cell spot) => BaseDistance(geometry, spot, geometry.AirRoutes);

        /// <summary>
        /// Distance in cells from a spot to the nearest end of the given flight routes (round rJDG). Not to the nearest door: on a
        /// split base the flyers strike one door, and a spot beside another door never sees them stop. Only with no route end
        /// to measure from does the nearest doorstep cell stand in.
        /// </summary>
        public static float BaseDistance(LevelGeometry geometry, Cell spot, IEnumerable<LevelGeometry.Route> flown)
        {
            float best = float.MaxValue;
            foreach (LevelGeometry.Route route in flown)
            {
                if (route != null && route.Cells.Count > 0)
                {
                    best = Math.Min(best, Distance(spot, route.Cells[route.Cells.Count - 1]));
                }
            }

            if (best < float.MaxValue)
            {
                return best;
            }

            foreach (Cell door in geometry.Doorstep())
            {
                best = Math.Min(best, Distance(spot, door));
            }

            return best;
        }

        /// <summary>Whether a gun at the spot reaches the end of one of the given flight routes: the flyers' stop at the base.</summary>
        public static bool ReachesStrike(LevelGeometry geometry, Cell spot, float range, IEnumerable<LevelGeometry.Route> flown)
        {
            float reach = geometry.ReachAt(spot, range) / geometry.CellSize;
            foreach (LevelGeometry.Route route in flown)
            {
                if (route != null && route.Cells.Count > 0 && Distance(spot, route.Cells[route.Cells.Count - 1]) <= reach)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The share of the level's flying health per flight route and its health-weighted mean speed.</summary>
        public static Dictionary<LevelGeometry.Route, (float Share, float Speed)> Flights(LevelGeometry geometry, IReadOnlyList<WaveSpec> waves)
        {
            var health = new Dictionary<LevelGeometry.Route, (float Health, float SpeedHealth)>();
            float total = 0f;
            foreach (WaveSpec wave in waves)
            {
                foreach (GroupSpec group in wave.Groups)
                {
                    if (group.Enemy == null || !Layer.Has(group.Enemy.Layer, Layer.Air))
                    {
                        continue;
                    }

                    LevelGeometry.Route route = geometry.AirRouteFor(group.Path);
                    if (route == null)
                    {
                        continue;
                    }

                    float part = group.Count * group.Enemy.EffectiveHealth * wave.HealthMultiplier;
                    health.TryGetValue(route, out (float Health, float SpeedHealth) known);
                    health[route] = (known.Health + part, known.SpeedHealth + part * group.Enemy.Speed);
                    total += part;
                }
            }

            var flights = new Dictionary<LevelGeometry.Route, (float, float)>();
            foreach (KeyValuePair<LevelGeometry.Route, (float Health, float SpeedHealth)> pair in health)
            {
                if (pair.Value.Health > 0f)
                {
                    flights[pair.Key] = (pair.Value.Health / total, pair.Value.SpeedHealth / pair.Value.Health);
                }
            }

            return flights;
        }

        /// <summary>
        /// Where a route's flyers stop to bite a target (round rJDG2): the first cell of the route within the standoff of it, as a
        /// flyer stops once the target is in its bite reach. The target itself when the route never comes that close.
        /// </summary>
        public static Cell StopCell(LevelGeometry.Route route, Cell target, float standoffCells)
        {
            foreach (Cell cell in route.Cells)
            {
                if (Distance(cell, target) <= standoffCells)
                {
                    return cell;
                }
            }

            return target;
        }

        /// <summary>Whether a gate lies under a flight route (<see cref="UnderRouteCells"/>).</summary>
        public static bool IsUnderRoute(Cell gate, LevelGeometry.Route route) => UnderRoute(gate, route);

        private static bool UnderRoute(Cell gate, LevelGeometry.Route route)
        {
            foreach (Cell cell in route.Cells)
            {
                if (Distance(gate, cell) <= UnderRouteCells)
                {
                    return true;
                }
            }

            return false;
        }

        private static float Distance(Cell a, Cell b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
