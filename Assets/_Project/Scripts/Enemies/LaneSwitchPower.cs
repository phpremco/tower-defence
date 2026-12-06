using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The numbers of a burrowing boss's lane switch (ruling 193): on a level with more than one ground road a burrow
    /// carries it to another road, where the player's guns stand. When it dives, how far a dive may carry it, what makes a
    /// landing answerable, and how it is announced.
    /// </summary>
    [Serializable]
    public sealed class LaneSwitchPower
    {
        [Tooltip("Seconds on the surface of one road after which a dive comes due without a health threshold.")]
        [SerializeField] [Min(1f)] private float _staySeconds = 40f;
        [Tooltip("No dive sooner than this many seconds after a landing, whatever its health.")]
        [SerializeField] [Min(0f)] private float _minStaySeconds = 15f;
        [Tooltip("Cells a landing may lie nearer to the base than where it dives, at the most. Inside its last cells this near the base it no longer dives.")]
        [SerializeField] [Min(0f)] private float _maxGainCells = 6f;
        [Tooltip("Cells a landing may lie further from the base than where it dives, at the most. Zero: a dive only flanks forward (ruling 198).")]
        [SerializeField] [Min(0f)] private float _maxLossCells;
        [Tooltip("Cells from a landing within which a gun that shoots ground answers it.")]
        [SerializeField] [Min(0.5f)] private float _answerReach = 4.5f;
        [Tooltip("A landing needs at least this many such guns; a gate alone is never enough.")]
        [SerializeField] [Min(1)] private int _minGuns = 1;
        [Tooltip("Cells ahead of a landing within which a standing gate adds to its score.")]
        [SerializeField] [Min(0f)] private float _gateReach = 8f;
        [Tooltip("What that gate adds to the landing's score (a gun counts 1).")]
        [SerializeField] [Min(0f)] private float _gateWorth = 2f;
        [Tooltip("Seconds before it breaks out that the place is marked on the field and at the screen's edge.")]
        [SerializeField] [Min(0.5f)] private float _warnSeconds = 3.5f;
        [Tooltip("Speed of a trip to another road against its travel speed under the ground.")]
        [SerializeField] [Min(1f)] private float _travelFactor = 1.5f;

        public float StaySeconds => _staySeconds;
        public float MinStaySeconds => _minStaySeconds;
        public float MaxGainCells => _maxGainCells;
        public float MaxLossCells => _maxLossCells;
        public float AnswerReach => _answerReach;
        public int MinGuns => _minGuns;
        public float GateReach => _gateReach;
        public float GateWorth => _gateWorth;
        public float WarnSeconds => _warnSeconds;
        public float TravelFactor => _travelFactor;

        /// <summary>Null when the numbers make sense, otherwise what is wrong (BossDefinition's validation asks).</summary>
        public string Problem()
        {
            if (_minStaySeconds > _staySeconds)
            {
                return "may not dive before its least stay, which is longer than the stay after which a dive comes due.";
            }

            if (_minGuns < 1)
            {
                return "needs no gun at a landing: a landing must be answerable.";
            }

            return null;
        }
    }
}
