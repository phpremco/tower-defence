using System;
using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// What of a level's map and script makes it harder to hold than its waves alone say (round 88h): the start money
    /// estimate reads these three numbers and nothing else.
    /// </summary>
    public readonly struct StartMoneyFeatures
    {
        /// <summary>How much shorter the shortest ground road is than the main road: 0 on a level of one road, 0.6 for a side road of four tenths of it.</summary>
        public readonly float ShortRoad;

        /// <summary>The share of that shortest road a creature walks before it meets a gate: a late gate holds the queue on the doorstep.</summary>
        public readonly float GateRun;

        /// <summary>The share of the difficulty's waves that are air raids.</summary>
        public readonly float RaidShare;

        public StartMoneyFeatures(float shortRoad, float gateRun, float raidShare)
        {
            ShortRoad = shortRoad;
            GateRun = gateRun;
            RaidShare = raidShare;
        }
    }

    /// <summary>
    /// How much the three features move a level's start money: a weight per feature on the logarithm of the factor.
    /// Fitted on the measured levels (Tools/PlayTest/start_money.py --fit) and stored in
    /// Tools/PlayTest/start_money_estimate.txt, so a new fit is a data change.
    /// </summary>
    public readonly struct StartMoneyWeights
    {
        public readonly float ShortRoad;
        public readonly float GateRun;
        public readonly float RaidShare;

        public StartMoneyWeights(float shortRoad, float gateRun, float raidShare)
        {
            ShortRoad = shortRoad;
            GateRun = gateRun;
            RaidShare = raidShare;
        }
    }

    /// <summary>
    /// The start money a NEW level begins on before it is measured (round 88h, Remco: "deviations may just be the level
    /// design, and then we compensate with start money"). The shared rule's sum is multiplied by a factor read from
    /// the map and the script, so a generated level with a short second road or many air raids starts close to what
    /// the closed loop will find; the measurement then replaces the estimate (Docs/WAVE_GRAMMAR.md, "The level ladder").
    /// Pure arithmetic: the generator and the labs call it with the level's shape.
    /// </summary>
    public static class StartMoneyEstimate
    {
        /// <summary>An estimate never leaves this range of the shared rule's sum: beyond it the map or the script is the question, not the purse.</summary>
        public const float LeastFactor = 0.6f;
        public const float MostFactor = 1.6f;

        /// <summary>Start money is written in whole steps of this many coins.</summary>
        public const int Step = 10;

        /// <summary>A factor this close to one is no estimate at all: the level stays on the shared rule's sum, unrounded.</summary>
        private const float UnmovedWithin = 0.005f;

        public static StartMoneyFeatures Read(LevelShape shape, int raidWaves, int waves)
        {
            float raidShare = waves > 0 ? raidWaves / (float)waves : 0f;
            if (shape == null || shape.Lanes.Count == 0 || shape.MainLength <= 0f)
            {
                return new StartMoneyFeatures(0f, 0f, raidShare);
            }

            LevelShape.Lane shortest = shape.Lanes[0];
            foreach (LevelShape.Lane lane in shape.Lanes)
            {
                shortest = lane.Length < shortest.Length ? lane : shortest;
            }

            float shortRoad = Math.Max(0f, 1f - shortest.Length / shape.MainLength);
            return new StartMoneyFeatures(shortRoad, GateRun(shape, shortest), raidShare);
        }

        /// <summary>The share of a lane walked before its first gate; 1 when no gate stands on it.</summary>
        public static float GateRun(LevelShape shape, LevelShape.Lane lane)
        {
            float first = lane.Length;
            IReadOnlyList<LevelShape.Gate> gates = shape.Gates;
            for (int i = 0; i < gates.Count; i++)
            {
                LevelShape.Gate gate = gates[i];
                float cells;
                if (gate.OnTrunk)
                {
                    // A trunk gate is measured along the main road; every lane shares that tail to the base.
                    cells = lane.Length - (1f - gate.Progress) * shape.MainLength;
                }
                else if (gate.PathIndex == lane.PathIndex)
                {
                    cells = gate.Progress * lane.Length;
                }
                else
                {
                    continue;
                }

                first = cells >= 0f && cells < first ? cells : first;
            }

            return lane.Length > 0f ? first / lane.Length : 1f;
        }

        /// <summary>The factor on the shared rule's sum, inside <see cref="LeastFactor"/> and <see cref="MostFactor"/>.</summary>
        public static float Factor(StartMoneyFeatures features, StartMoneyWeights weights)
        {
            // The gate run only counts on the short road it belongs to: a level of one road has the same early gate everywhere.
            double log = weights.ShortRoad * features.ShortRoad
                + weights.GateRun * features.ShortRoad * features.GateRun
                + weights.RaidShare * features.RaidShare;
            return (float)Math.Max(LeastFactor, Math.Min(MostFactor, Math.Exp(log)));
        }

        /// <summary>The estimated start money, in whole steps; the shared rule's own sum where the features move nothing.</summary>
        public static int Money(int shared, StartMoneyFeatures features, StartMoneyWeights weights)
        {
            float factor = Factor(features, weights);
            return Math.Abs(factor - 1f) < UnmovedWithin ? shared : (int)Math.Round(shared * factor / Step, MidpointRounding.AwayFromZero) * Step;
        }
    }
}
