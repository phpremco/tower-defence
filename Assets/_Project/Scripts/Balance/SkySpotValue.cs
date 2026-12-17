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

        /// <summary>Distance in cells from a spot to the base: the nearest doorstep cell or end of a flight route.</summary>
        public static float BaseDistance(LevelGeometry geometry, Cell spot)
        {
            float best = float.MaxValue;
            foreach (Cell door in geometry.Doorstep())
            {
                best = Math.Min(best, Distance(spot, door));
            }

            foreach (LevelGeometry.Route route in geometry.AirRoutes)
            {
                if (route.Cells.Count > 0)
                {
                    best = Math.Min(best, Distance(spot, route.Cells[route.Cells.Count - 1]));
                }
            }

            return best;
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
