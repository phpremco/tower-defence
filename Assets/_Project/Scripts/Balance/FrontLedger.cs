using System;
using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// The pressure of a wave on a split map (round 88j, <see cref="LevelGeometry.SplitFronts"/>): every front is held
    /// against the walkers of its own roads by the guns that cover it, and the defence is as good as its worst front. On
    /// a map with one defence gate the ledger's pooled pressure (<see cref="WaveLoad.GroundPressure"/>) is the same thing.
    /// A sinkhole behind a gate (C2-F6) is a front too: its creatures come up past that gate and are held only by the gates
    /// still ahead of them (<see cref="SinkholeFronts"/>).
    /// </summary>
    public static class FrontLedger
    {
        /// <summary>How far from the main road's walk a gate may stand and still be one of its gates, in cells.</summary>
        public const int GateOnRoadCells = 3;

        /// <summary>
        /// C2-F6: the fronts the sinkholes of a map add. A sinkhole whose creatures join the main road behind one of its
        /// gates is a front of its own, held by the first gate still ahead; sinkholes that join behind the same gates share
        /// one. A sinkhole that joins in front of every gate joins the road's own front and adds none.
        /// </summary>
        /// <param name="mainWalk">The main road cell by cell, from the spawn to the base.</param>
        /// <param name="gates">The map's gates; those off the main road are not counted.</param>
        /// <param name="sinkholes">The sinkholes' cells.</param>
        public static List<SinkholeFront> SinkholeFronts(IReadOnlyList<Cell> mainWalk, IReadOnlyList<Cell> gates, IReadOnlyList<Cell> sinkholes)
        {
            var fronts = new List<SinkholeFront>();
            if (mainWalk.Count == 0)
            {
                return fronts;
            }

            List<int> onRoad = GateIndices(mainWalk, gates, out List<Cell> gateCells);
            for (int s = 0; s < sinkholes.Count; s++)
            {
                int join = LayoutGeometry.Nearest(mainWalk, sinkholes[s], out _);
                int passed = 0;
                while (passed < onRoad.Count && onRoad[passed] < join)
                {
                    passed++;
                }

                if (passed == 0)
                {
                    continue;
                }

                SinkholeFront front = fronts.Find(f => f.GatesPassed == passed);
                if (front == null)
                {
                    front = new SinkholeFront
                    {
                        GatesPassed = passed,
                        GatesAhead = onRoad.Count - passed,
                        Gate = passed < onRoad.Count ? gateCells[passed] : (Cell?)null,
                        Join = join,
                    };
                    fronts.Add(front);
                }

                front.Join = Math.Min(front.Join, join);
                front.Sinkholes.Add(s);
            }

            fronts.Sort((a, b) => a.GatesPassed.CompareTo(b.GatesPassed));
            return fronts;
        }

        // The gates that stand on the main road, by their place along it, and their cells in the same order.
        private static List<int> GateIndices(IReadOnlyList<Cell> mainWalk, IReadOnlyList<Cell> gates, out List<Cell> cells)
        {
            var placed = new List<(int Index, Cell Cell)>();
            foreach (Cell gate in gates)
            {
                int index = LayoutGeometry.Nearest(mainWalk, gate, out int distanceSquared);
                if (distanceSquared <= GateOnRoadCells * GateOnRoadCells)
                {
                    placed.Add((index, gate));
                }
            }

            placed.Sort((a, b) => a.Index.CompareTo(b.Index));
            cells = placed.ConvertAll(p => p.Cell);
            return placed.ConvertAll(p => p.Index);
        }

        /// <summary>
        /// The walkers' and the bosses' health per front, as the wave's groups say (a nest or an entrance joins the main
        /// road's front), scaled to the load's own totals so carried creatures and mines are spread the same way.
        /// </summary>
        public static void Loads(LevelGeometry geometry, WaveLoad load, float[] stream, float[] boss)
        {
            Array.Clear(stream, 0, stream.Length);
            Array.Clear(boss, 0, boss.Length);
            float streamSum = 0f;
            float bossSum = 0f;
            foreach (WaveGroup group in load.Groups)
            {
                if (group.Flies || group.Count <= 0)
                {
                    continue;
                }

                // A creature out of a sinkhole behind a gate loads that sinkhole's front (C2-F6); any other off-road
                // creature joins the main road's. Batch C2-L2: a drawn nest group is spread over the nests the game
                // draws it from, so the part a sinkhole sends loads the sinkhole's front.
                float health = group.Count * group.Total;
                List<int> drawn = Drawn(geometry, group, load.Number);
                if (drawn != null)
                {
                    foreach (int nest in drawn)
                    {
                        int held = geometry.FrontOfNest(nest);
                        (group.IsBoss ? boss : stream)[held] += health / drawn.Count;
                    }

                    bossSum += group.IsBoss ? health : 0f;
                    streamSum += group.IsBoss ? 0f : health;
                    continue;
                }

                int front = group.Source == 0 ? geometry.FrontOfPath(group.Path) : group.Nest > 0 ? geometry.FrontOfNest(group.Nest) : 0;
                if (group.IsBoss)
                {
                    boss[front] += health;
                    bossSum += health;
                }
                else
                {
                    stream[front] += health;
                    streamSum += health;
                }
            }

            for (int f = 0; f < stream.Length; f++)
            {
                stream[f] = streamSum > 0f ? stream[f] * load.StreamHealth / streamSum : load.StreamHealth * geometry.Fronts[f].Share;
                boss[f] = bossSum > 0f ? boss[f] * load.BossHealth / bossSum : f == 0 ? load.BossHealth : 0f;
            }
        }

        /// <summary>
        /// Batch C2-L2: the nests a drawn nest group comes up from on a map that knows its nests
        /// (<see cref="LevelGeometry.KnowsNests"/>); null for any other group, and for one no nest may send.
        /// </summary>
        internal static List<int> Drawn(LevelGeometry geometry, WaveGroup group, int waveNumber)
        {
            if (!geometry.KnowsNests || group.Source != WaveComposer.NestSource || group.Nest > 0)
            {
                return null;
            }

            List<int> nests = geometry.NestsDrawnFor(group.Element, waveNumber);
            return nests.Count > 0 ? nests : null;
        }

        /// <summary>The worst front's ground pressure: each front's walkers over the stream capacity that covers it, plus its bosses over the single-target capacity.</summary>
        public static float GroundPressure(LevelGeometry geometry, WaveLoad load, float[] stream, float[] single)
        {
            var streamLoad = new float[stream.Length];
            var bossLoad = new float[stream.Length];
            Loads(geometry, load, streamLoad, bossLoad);
            float worst = 0f;
            for (int f = 0; f < stream.Length; f++)
            {
                float pressure = 0f;
                if (streamLoad[f] > 0f)
                {
                    pressure += stream[f] <= 0f ? float.PositiveInfinity : streamLoad[f] / stream[f];
                }

                if (bossLoad[f] > 0f)
                {
                    pressure += single[f] <= 0f ? float.PositiveInfinity : bossLoad[f] / single[f];
                }

                worst = Math.Max(worst, pressure);
            }

            return worst;
        }

        /// <summary>The front a gun at this spot mostly fires on (the largest of <see cref="LevelGeometry.FrontWeights"/>), or -1 when it touches none.</summary>
        public static int FrontOf(LevelGeometry geometry, Cell spot, float reach)
        {
            float[] weights = geometry.FrontWeights(spot, reach);
            int best = -1;
            for (int f = 0; f < weights.Length; f++)
            {
                if (weights[f] > 0f && (best < 0 || weights[f] > weights[best]))
                {
                    best = f;
                }
            }

            return best;
        }
    }
}
