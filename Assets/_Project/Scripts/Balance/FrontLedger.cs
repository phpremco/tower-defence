using System;

namespace Game.Balance
{
    /// <summary>
    /// The pressure of a wave on a split map (round 88j, <see cref="LevelGeometry.SplitFronts"/>): every front is held
    /// against the walkers of its own roads by the guns that cover it, and the defence is as good as its worst front. On
    /// a map with one defence gate the ledger's pooled pressure (<see cref="WaveLoad.GroundPressure"/>) is the same thing.
    /// </summary>
    public static class FrontLedger
    {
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

                int front = group.Source == 0 ? geometry.FrontOfPath(group.Path) : 0;
                float health = group.Count * group.Total;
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
