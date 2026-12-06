using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The numbers of a burrowing boss (Gravemaw, Docs/BOSSES.md): when it dives, how fast its crack line runs, how long
    /// the target is warned, what the throw costs the tower, what a mine on the line does, and its rage.
    /// </summary>
    [Serializable]
    public sealed class BurrowPower
    {
        [Tooltip("Health shares at which it dives under, highest first.")]
        [SerializeField] private float[] _thresholds = { 0.75f, 0.5f, 0.25f };
        [Tooltip("World units per second under the ground, along the crack line.")]
        [SerializeField] [Min(0.2f)] private float _travelSpeed = 2.6f;
        [Tooltip("Speed factor through quicksand: its shortcut.")]
        [SerializeField] [Min(1f)] private float _quicksandFactor = 2f;
        [Tooltip("Seconds the target tower is ringed red before the boss breaks out beside it.")]
        [SerializeField] [Min(0.5f)] private float _telegraphSeconds = 3f;
        [Tooltip("Share of its full health a thrown tower loses (it is never wrecked by the throw).")]
        [SerializeField] [Range(0f, 0.9f)] private float _throwHealthShare = 0.4f;
        [Tooltip("Seconds a thrown tower lies tilted after it lands, before it rights itself.")]
        [SerializeField] [Min(0f)] private float _upsetSeconds = 4f;
        [Tooltip("Seconds the tower is in the air before it lands.")]
        [SerializeField] [Min(0.1f)] private float _airSeconds = 1.1f;
        [Tooltip("Seconds the boss stands dazed on the surface when a mine went off on it while it burrowed.")]
        [SerializeField] [Min(0f)] private float _stunSeconds = 4f;
        [Tooltip("Speed factor once enraged (below the last threshold).")]
        [SerializeField] [Min(1f)] private float _enragedSpeed = 1.35f;
        [Tooltip("What climbs out of an enraged crack line.")]
        [SerializeField] private EnemyDefinition _crackMinion;
        [SerializeField] [Min(0)] private int _minionsPerCrack = 4;
        [Tooltip("After its entrance it burrows back to this share of the main road from its start, so the fight runs the road.")]
        [SerializeField] [Range(0f, 0.5f)] private float _returnToRoadShare = 0.08f;
        [Tooltip("Cells from the first cell of its road where it breaks out at its entrance (an entrance at the road's start, ruling 196).")]
        [SerializeField] [Min(0f)] private float _entranceRoadCells = 3f;
        [Tooltip("Speed factor of that trip back to the road under the ground.")]
        [SerializeField] [Min(1f)] private float _returnSpeedFactor = 2.5f;
        [Header("Known surfacing spots and the weak point (S5 decision D6)")]
        [Tooltip("It surfaces only on the level's rocks and cracks, at least this many cells ahead on its own road.")]
        [SerializeField] [Min(0f)] private float _minAhead = 6f;
        [Tooltip("And at most this many cells ahead, while its weak point was left alone.")]
        [SerializeField] [Min(0f)] private float _maxAhead = 22f;
        [Tooltip("Seconds it stands exposed after each surfacing, its weak point glowing.")]
        [SerializeField] [Min(0f)] private float _exposedSeconds = 2.5f;
        [Tooltip("Share of its full bar that, taken within one window, breaks the weak point: the next burrow is cancelled and it walks.")]
        [SerializeField] [Range(0.005f, 0.5f)] private float _windowBreakShare = 0.04f;
        [Tooltip("Steps in which damage in the window shortens the next burrow's reach, from the most to the least, before it breaks.")]
        [SerializeField] [Min(1)] private int _breakSteps = 4;
        [Tooltip("The last burrow comes up beyond the last gate, on the rock at the head of the second line, unless the window before it was hit.")]
        [SerializeField] private bool _lastSurfacesPastGates = true;
        [Tooltip("Seconds that last surfacing is announced (crack line drawn the whole way, alarm, the rock pulsing): twice the others.")]
        [SerializeField] [Min(0.5f)] private float _lastTelegraphSeconds = 6f;
        [Tooltip("Cells from its road within which a rock or crack of the level counts as a spot on that road.")]
        [SerializeField] [Min(0.5f)] private float _spotBesideRoad = 3f;
        [Tooltip("Cells from a known spot within which the nearest gun is thrown as it comes up there (the combat rules' boss reach or more).")]
        [SerializeField] [Min(0f)] private float _spotThrowReach = 4f;

        [Header("Where it stands exposed (S5 M7b)")]
        [Tooltip("Cells it keeps between where it stands after a burrow and any gate of its road, standing or fallen: its own length, a gate and the reach in which it starts to climb one (2.6).")]
        [SerializeField] [Min(0f)] private float _gateClearance = 3f;
        [Tooltip("Seconds it takes from where its clip leaves it to where it stands, turning onto its road: the first part of its window.")]
        [SerializeField] [Min(0.1f)] private float _ontoRoadSeconds = 0.9f;
        [Tooltip("The fastest it walks there, in world units per second: a way too long for those seconds is walked before the window opens.")]
        [SerializeField] [Min(0.5f)] private float _ontoRoadSpeed = 3f;

        [Header("A burrow is a lane switch (ruling 193), on a level with more than one ground road")]
        [SerializeField] private LaneSwitchPower _lanes = new LaneSwitchPower();

        [Tooltip("Expected seconds under the ground per burrow, for the balance ledger.")]
        [SerializeField] [Min(0f)] private float _expectedHiddenSeconds = 6f;

        public float[] Thresholds => _thresholds;
        public float TravelSpeed => _travelSpeed;
        public float QuicksandFactor => _quicksandFactor;
        public float TelegraphSeconds => _telegraphSeconds;
        public float ThrowHealthShare => _throwHealthShare;
        public float UpsetSeconds => _upsetSeconds;
        public float AirSeconds => _airSeconds;
        public float StunSeconds => _stunSeconds;
        public float EnragedSpeed => _enragedSpeed;
        public EnemyDefinition CrackMinion => _crackMinion;
        public int MinionsPerCrack => _minionsPerCrack;
        public float ExpectedHiddenSeconds => _expectedHiddenSeconds;
        public float ReturnToRoadShare => _returnToRoadShare;
        public float ReturnSpeedFactor => _returnSpeedFactor;
        public float EntranceRoadCells => _entranceRoadCells;

        public float MinAhead => _minAhead;
        public float MaxAhead => _maxAhead;
        public float ExposedSeconds => _exposedSeconds;
        public float WindowBreakShare => _windowBreakShare;
        public int BreakSteps => _breakSteps;
        public bool LastSurfacesPastGates => _lastSurfacesPastGates;
        public float LastTelegraphSeconds => _lastTelegraphSeconds;
        public float SpotBesideRoad => _spotBesideRoad;
        public float SpotThrowReach => _spotThrowReach;
        public float GateClearance => _gateClearance;
        public float OntoRoadSeconds => _ontoRoadSeconds;
        public float OntoRoadSpeed => _ontoRoadSpeed;
        public LaneSwitchPower Lanes => _lanes ?? (_lanes = new LaneSwitchPower());

        /// <summary>Null when the surfacing numbers make sense, otherwise what is wrong (BossDefinition's validation asks).</summary>
        public string SurfacingProblem()
        {
            if (_maxAhead < _minAhead)
            {
                return "may surface at most nearer than at least: the most cells ahead is under the least.";
            }

            if (_lastSurfacesPastGates && _lastTelegraphSeconds < _telegraphSeconds)
            {
                return "announces the burrow that passes the gates shorter than the others: that one needs the long telegraph.";
            }

            return Lanes.Problem();
        }

        /// <summary>A thrown tower is silent from the throw until it stands again.</summary>
        public float ThrowSilenceSeconds => _airSeconds + _upsetSeconds;
    }
}
