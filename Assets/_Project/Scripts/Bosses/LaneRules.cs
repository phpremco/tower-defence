namespace Game.Bosses
{
    /// <summary>
    /// The numbers <see cref="LaneSwitch"/> picks a landing with, in world units, read once per fight from the boss's data
    /// (<c>Game.Enemies.LaneSwitchPower</c>).
    /// </summary>
    public readonly struct LaneRules
    {
        public LaneRules(float maxGain, float maxLoss, float answerReach, int minGuns, float gateReach, float gateWorth)
        {
            MaxGain = maxGain;
            MaxLoss = maxLoss;
            AnswerReach = answerReach;
            MinGuns = minGuns < 1 ? 1 : minGuns;
            GateReach = gateReach;
            GateWorth = gateWorth;
        }

        /// <summary>The most a landing may lie nearer to the base than where it dives; nearer the base than this it no longer dives.</summary>
        public float MaxGain { get; }

        /// <summary>The most a landing may lie further from the base than where it dives.</summary>
        public float MaxLoss { get; }

        /// <summary>How far from a landing a gun still answers it.</summary>
        public float AnswerReach { get; }

        /// <summary>The fewest guns in reach a landing needs: never less than one.</summary>
        public int MinGuns { get; }

        /// <summary>How far ahead of a landing a standing gate still adds to its score.</summary>
        public float GateReach { get; }

        /// <summary>What that gate adds (a gun adds 1).</summary>
        public float GateWorth { get; }
    }
}
