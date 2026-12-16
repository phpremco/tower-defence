using System;
using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// The build orders of a player who thinks in batteries: a mixed row of guns at the mouth of every road, raised star by
    /// star, sky guns in time for the raids the preview shows, then a second battery at the gates. Built by rule from the
    /// level's roads, waves and prices. The paper cannot tell a battery at a road's mouth from one at its gate (it counts road
    /// in reach, not how close together the creatures still walk there), so these go to the replay beside the searched ones.
    /// </summary>
    public static class BatteryPlans
    {
        /// <summary>The family name of these plans.</summary>
        public const string Family = "battery";

        private const int SpotsPerRoad = 12;
        private const int GateSpotsPerRoad = 6;
        private const int KindsPerBattery = 4;
        private const int MoreBatteries = 4;
        private const int MaxStars = 3;

        /// <summary>Waves before a raid in which the sky guns for it are bought.</summary>
        private const int RaidLead = 2;

        /// <summary>The share of the standing sky guns' strength a raid may ask: above it another sky gun goes first.</summary>
        private const float RaidCeiling = 0.8f;

        /// <summary>Sky guns on one flight before the first of them takes a star.</summary>
        private const int GunsBeforeStars = 2;

        /// <summary>The share of the paper's kill money these plans count on when they date a step.</summary>
        private const float IncomeShare = 0.9f;

        private sealed class Wish
        {
            public string Kind;
            public int Tower;
            public Cell Cell;
            public int Cost;
        }

        /// <summary>One plan per leading gun, the best value first; each leads every battery with another kind.</summary>
        public static List<PlanSpec> For(PlanSearchInput input, int count)
        {
            var plans = new List<PlanSpec>();
            if (input.Level.Geometry == null)
            {
                return plans;
            }

            List<WaveLoad> loads = Loads(input);
            List<int> kinds = RankedKinds(input, loads);
            for (int lead = 0; lead < Math.Min(count, kinds.Count); lead++)
            {
                var order = new List<int>(kinds);
                int first = order[lead];
                order.RemoveAt(lead);
                order.Insert(0, first);
                plans.Add(Plan(input, loads, Mixed(input.Level, order), lead + 1));
            }

            return plans;
        }

        private static List<WaveLoad> Loads(PlanSearchInput input)
        {
            var loads = new List<WaveLoad>();
            foreach (WaveSpec wave in input.Waves)
            {
                loads.Add(WaveLoad.Of(input.Level, wave, input.Stats, input.Judge).SentBy(loads.Count + 1, input.Waves.Count, input.Judge));
            }

            return loads;
        }

        // The ground guns by what a full-grown one takes off the level's waves from a spot of its usual cover, per coin.
        private static List<int> RankedKinds(PlanSearchInput input, List<WaveLoad> loads)
        {
            LevelInput level = input.Level.WithFamilies(true);
            var scored = new List<(int Tower, float Worth)>();
            for (int t = 0; t < level.Towers.Count; t++)
            {
                TowerStats tower = level.Towers[t];
                if (!tower.IsGun || !Layer.Has(tower.Targets, Layer.Ground))
                {
                    continue;
                }

                int top = tower.Levels.Length - 1;
                SpotCover cover = level.Geometry.TypicalCover(tower.Levels[0].Range, false, tower.Splash > 0f, GateSpotsPerRoad);
                float worth = 0f;
                foreach (WaveLoad load in loads)
                {
                    Ledger.Option option = Ledger.Capacity(level, load, input.Judge, t, top, cover);
                    float asked = load.StreamHealth + load.BossHealth;
                    worth += asked > 0f ? Math.Min(1f, (option.Stream + option.Single) / asked) : 0f;
                }

                scored.Add((t, worth / CostTo(tower, top)));
            }

            scored.Sort((a, b) => b.Worth.CompareTo(a.Worth));
            return scored.ConvertAll(s => s.Tower);
        }

        // The battery's kinds in order, with a gun that hits several at once among the first two (a crowd comes out of the
        // mouth packed) and one that slows beside the others: what it chills, a boss too, stays longer under the battery's fire.
        private static List<int> Mixed(LevelInput level, List<int> order)
        {
            bool Crowd(int t) => level.Towers[t].Splash > 0f || level.Towers[t].Levels[0].Jumps > 0;
            var mixed = new List<int>(order);
            if (mixed.Count > 2 && Crowd(mixed[0]) == Crowd(mixed[1]))
            {
                int other = mixed.FindIndex(t => Crowd(t) != Crowd(mixed[0]));
                if (other > 0)
                {
                    int tower = mixed[other];
                    mixed.RemoveAt(other);
                    mixed.Insert(1, tower);
                }
            }

            List<int> battery = mixed.GetRange(0, Math.Min(KindsPerBattery, mixed.Count));
            int slowing = mixed.FindIndex(t => level.Towers[t].Levels[0].Slow > 0f);
            if (slowing >= KindsPerBattery)
            {
                battery.Add(mixed[slowing]);
            }

            return battery;
        }

        private static PlanSpec Plan(PlanSearchInput input, List<WaveLoad> loads, List<int> kinds, int number)
        {
            LevelInput level = input.Level;
            var wishes = new Queue<Wish>(GroundWishes(input, kinds));
            var steps = new List<PlanStep>();
            var sky = new List<(int Tower, int Level, Cell Cell)>();
            float purse = level.StartingMoney;
            foreach (DroneStats drone in level.Drones)
            {
                steps.Add(new PlanStep { Kind = PlanStep.Drone, Item = drone.Id });
            }

            for (int w = 0; w < loads.Count; w++)
            {
                purse += w > 0 ? loads[w - 1].KillMoney * IncomeShare : 0f;
                if (w > 0)
                {
                    steps.Add(new PlanStep { Kind = PlanStep.Repair, Item = PlanStep.Gates, Wave = w + 1 });
                }

                bool saving = !ArmSky(input, loads, sky, w, steps, ref purse);
                while (!saving && wishes.Count > 0 && wishes.Peek().Cost <= purse)
                {
                    Wish wish = wishes.Dequeue();
                    purse -= wish.Cost;
                    steps.Add(new PlanStep { Kind = wish.Kind, Item = wish.Kind == PlanStep.Build ? level.Towers[wish.Tower].Id : string.Empty, X = wish.Cell.X, Y = wish.Cell.Y, Wave = w + 1 });
                }
            }

            foreach (Wish wish in wishes)
            {
                steps.Add(new PlanStep { Kind = wish.Kind, Item = wish.Kind == PlanStep.Build ? level.Towers[wish.Tower].Id : string.Empty, X = wish.Cell.X, Y = wish.Cell.Y, Wave = loads.Count });
            }

            return new PlanSpec { Level = input.LevelKey, Difficulty = input.Difficulty, Name = $"{Family}{number}", Family = Family, Steps = steps.ToArray(), SpendsAhead = true };
        }

        // Every purchase for the ground in order. First breadth: one gun of every kind at every mouth, the leading two a star
        // higher, then a battery at the gates, which meets what comes past the mouths (a boss walks on under their fire).
        // After that stars, row by row, and more batteries, each raised to the top before the next.
        private static List<Wish> GroundWishes(PlanSearchInput input, List<int> kinds)
        {
            LevelInput level = input.Level;
            var wishes = new List<Wish>();
            var used = new HashSet<(int, int)>();
            List<(int Tower, Cell Cell)> mouths = Battery(input, kinds, false, used, wishes);
            Raise(level, mouths.GetRange(0, mouths.Count / 2), 1, wishes);
            List<(int Tower, Cell Cell)> gates = Battery(input, kinds, true, used, wishes);
            for (int star = 1; star < MaxStars; star++)
            {
                Raise(level, mouths, star, wishes);
                Raise(level, gates, star, wishes);
            }

            for (int battery = 0; battery < MoreBatteries; battery++)
            {
                List<(int Tower, Cell Cell)> row = Battery(input, kinds, battery % 2 == 0, used, wishes);
                for (int star = 1; star < MaxStars; star++)
                {
                    Raise(level, row, star, wishes);
                }
            }

            return wishes;
        }

        // One gun of every kind per road: at the mouths, or on the best spots by the whole road (the gates and their queues first).
        private static List<(int Tower, Cell Cell)> Battery(PlanSearchInput input, List<int> kinds, bool gate, HashSet<(int, int)> used, List<Wish> wishes)
        {
            LevelInput level = input.Level;
            var row = new List<(int Tower, Cell Cell)>();
            int roads = Math.Max(1, level.Geometry.EntranceSpots(level.Towers[kinds[0]].Levels[0].Range, 1).Count);
            foreach (int kind in kinds)
            {
                for (int road = 0; road < roads; road++)
                {
                    if (gate ? Gate(input, kind, used, out Cell cell) : Mouth(level, kind, road, used, out cell))
                    {
                        row.Add((kind, cell));
                        wishes.Add(Build(level, kind, cell));
                    }
                }
            }

            return row;
        }

        private static Wish Build(LevelInput level, int tower, Cell cell) => new Wish { Kind = PlanStep.Build, Tower = tower, Cell = cell, Cost = level.Towers[tower].Levels[0].Cost };

        // Raises every gun of the row to this level (0-based) unless an earlier wish already did.
        private static void Raise(LevelInput level, List<(int Tower, Cell Cell)> row, int to, List<Wish> wishes)
        {
            foreach ((int tower, Cell cell) in row)
            {
                int raised = wishes.FindAll(w => w.Kind == PlanStep.Upgrade && w.Cell.X == cell.X && w.Cell.Y == cell.Y).Count;
                if (raised < to && to < level.Towers[tower].Levels.Length)
                {
                    wishes.Add(new Wish { Kind = PlanStep.Upgrade, Tower = tower, Cell = cell, Cost = level.Towers[tower].Levels[to].Cost });
                }
            }
        }

        private static bool Mouth(LevelInput level, int tower, int road, HashSet<(int, int)> used, out Cell cell)
        {
            List<List<Cell>> mouths = level.Geometry.EntranceSpots(level.Towers[tower].Levels[0].Range, SpotsPerRoad);
            return Free(road < mouths.Count ? mouths[road] : new List<Cell>(), used, out cell);
        }

        private static bool Gate(PlanSearchInput input, int tower, HashSet<(int, int)> used, out Cell cell) =>
            Free(StrategyExecutor.RankedSpots(input.Level, input.Level.Towers[tower], GateSpotsPerRoad * 2), used, out cell);

        private static bool Free(List<Cell> spots, HashSet<(int, int)> used, out Cell cell)
        {
            foreach (Cell spot in spots)
            {
                if (used.Add((spot.X, spot.Y)))
                {
                    cell = spot;
                    return true;
                }
            }

            cell = default;
            return false;
        }

        // Before a raid the standing sky guns cannot hold: more sky fire on the flight it comes over, until they can; false
        // while the purse is short of it, so the ground waits. Judged per flight route: a gun beside one does nothing for the other, and the base pays for the open one.
        private static bool ArmSky(PlanSearchInput input, List<WaveLoad> loads, List<(int Tower, int Level, Cell Cell)> sky, int wave, List<PlanStep> steps, ref float purse)
        {
            LevelInput level = input.Level;
            List<int> guns = Indices(level, t => Layer.Has(t.Targets, Layer.Air) && !Layer.Has(t.Targets, Layer.Ground));
            for (int ahead = wave; guns.Count > 0 && ahead <= wave + RaidLead && ahead < loads.Count; ahead++)
            {
                foreach ((LevelGeometry.Route route, float share) in Flights(level, input.Waves[ahead]))
                {
                    while (StrategyExecutor.Pressure(level, loads[ahead], input.Judge, sky.FindAll(s => Holds(level, s.Tower, s.Cell, route)), guns).Air * share > RaidCeiling)
                    {
                        if (!ArmOnce(level, guns, sky, route, wave, steps, ref purse, out bool full))
                        {
                            if (full)
                            {
                                break;
                            }

                            return false;
                        }
                    }
                }
            }

            return true;
        }

        // The flight routes a wave's flyers take and the share of its flying health on each.
        private static List<(LevelGeometry.Route Route, float Share)> Flights(LevelInput level, WaveSpec wave)
        {
            var health = new Dictionary<LevelGeometry.Route, float>();
            float total = 0f;
            foreach (GroupSpec group in wave.Groups)
            {
                LevelGeometry.Route route = group.Enemy != null && Layer.Has(group.Enemy.Layer, Layer.Air) ? level.Geometry.AirRouteFor(group.Path) : null;
                if (route != null)
                {
                    health.TryGetValue(route, out float known);
                    health[route] = known + group.Count * group.Enemy.EffectiveHealth;
                    total += group.Count * group.Enemy.EffectiveHealth;
                }
            }

            var flights = new List<(LevelGeometry.Route, float)>();
            foreach (LevelGeometry.Route route in level.Geometry.AirRoutes)
            {
                if (health.TryGetValue(route, out float part) && part > 0f)
                {
                    flights.Add((route, part / total));
                }
            }

            return flights;
        }

        private static bool Holds(LevelInput level, int tower, Cell cell, LevelGeometry.Route route) =>
            level.Geometry.InReach(cell, level.Towers[tower].Levels[0].Range, route).Length > 0;

        // Another gun until two stand on the flight, then the lowest of them a star higher, then another gun; full when no spot is left.
        private static bool ArmOnce(LevelInput level, List<int> guns, List<(int Tower, int Level, Cell Cell)> sky, LevelGeometry.Route route, int wave, List<PlanStep> steps, ref float purse, out bool full)
        {
            full = false;
            int raise = -1;
            int standing = 0;
            for (int i = 0; i < sky.Count; i++)
            {
                if (!Holds(level, sky[i].Tower, sky[i].Cell, route))
                {
                    continue;
                }

                standing++;
                if (sky[i].Level + 1 < level.Towers[sky[i].Tower].Levels.Length && (raise < 0 || sky[i].Level < sky[raise].Level))
                {
                    raise = i;
                }
            }

            if (raise >= 0 && standing >= GunsBeforeStars)
            {
                (int tower, int star, Cell cell) = sky[raise];
                int cost = level.Towers[tower].Levels[star + 1].Cost;
                if (cost > purse)
                {
                    return false;
                }

                purse -= cost;
                sky[raise] = (tower, star + 1, cell);
                steps.Add(new PlanStep { Kind = PlanStep.Upgrade, X = cell.X, Y = cell.Y, Wave = wave + 1 });
                return true;
            }

            int gun = guns[0];
            foreach (int candidate in guns)
            {
                gun = level.Towers[candidate].Levels[0].Cost < level.Towers[gun].Levels[0].Cost ? candidate : gun;
            }

            int price = level.Towers[gun].Levels[0].Cost;
            full = !FlightSpot(level, gun, route, sky, out Cell spot);
            if (full || price > purse)
            {
                return false;
            }

            purse -= price;
            sky.Add((gun, 0, spot));
            steps.Add(new PlanStep { Kind = PlanStep.Build, Item = level.Towers[gun].Id, X = spot.X, Y = spot.Y, Wave = wave + 1 });
            return true;
        }

        // The free spot with the most of the flight in reach; of equals the first in the spot list (the nearest to the gate).
        private static bool FlightSpot(LevelInput level, int gun, LevelGeometry.Route route, List<(int Tower, int Level, Cell Cell)> sky, out Cell best)
        {
            int most = 0;
            best = default;
            foreach (Cell spot in level.Geometry.Spots)
            {
                int held = level.Geometry.InReach(spot, level.Towers[gun].Levels[0].Range, route).Length;
                if (held > most && !sky.Exists(s => s.Cell.X == spot.X && s.Cell.Y == spot.Y))
                {
                    most = held;
                    best = spot;
                }
            }

            return most > 0;
        }

        private static List<int> Indices(LevelInput level, Predicate<TowerStats> which)
        {
            var found = new List<int>();
            for (int t = 0; t < level.Towers.Count; t++)
            {
                if (level.Towers[t].IsGun && which(level.Towers[t]))
                {
                    found.Add(t);
                }
            }

            return found;
        }

        private static int CostTo(TowerStats tower, int level)
        {
            int cost = 0;
            for (int l = 0; l <= level; l++)
            {
                cost += tower.Levels[l].Cost;
            }

            return Math.Max(1, cost);
        }
    }
}
