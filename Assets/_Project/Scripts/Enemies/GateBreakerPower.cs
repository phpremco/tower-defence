using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The numbers of a boss that freezes the gates and breaks through them (the Frost Warden, Docs/BOSSES.md "Gate
    /// Breaker"): the ice block, the warning, the rage that grows with each broken gate, and its ice armour.
    /// </summary>
    [Serializable]
    public sealed class GateBreakerPower
    {
        [Tooltip("Seconds a gate stays an ice block before the boss breaks through it.")]
        [SerializeField] [Min(1f)] private float _freezeSeconds = 8f;
        [Tooltip("How far ahead along the road a gate gets its blue haze and crack sound (world units).")]
        [SerializeField] [Min(1f)] private float _warnDistance = 7f;
        [Tooltip("Seconds before it may freeze a gate the hero thawed again.")]
        [SerializeField] [Min(0f)] private float _refreezeSeconds = 12f;

        [Header("Rage")]
        [Tooltip("Speed factor it gains per broken gate.")]
        [SerializeField] [Min(0f)] private float _ragePerGate = 0.15f;
        [SerializeField] [Min(1)] private int _maxRage = 4;
        [Tooltip("Bones that grow with its rage (README round 28: Icicle_1..5).")]
        [SerializeField] private string[] _rageBones = { "Icicle_1", "Icicle_2", "Icicle_3", "Icicle_4", "Icicle_5" };
        [Tooltip("Scale of the rage bones calm (x) and at full rage (y).")]
        [SerializeField] private Vector2 _rageScale = new Vector2(0.2f, 1f);

        [Header("Ice armour")]
        [Tooltip("The model's armour object, shown while it is armoured.")]
        [SerializeField] private string _armourPart = string.Empty;
        [Tooltip("Share of each hit that lands while the armour holds: resistance, never immunity.")]
        [SerializeField] [Range(0.2f, 1f)] private float _armourSoak = 0.5f;
        [Tooltip("Damage factor while fire has cracked the armour.")]
        [SerializeField] [Min(1f)] private float _crackedFactor = 2f;
        [Tooltip("Seconds the cracked armour lets the damage through.")]
        [SerializeField] [Min(0.5f)] private float _crackSeconds = 5f;
        [Tooltip("The phase in which the armour is gone for good and it runs (Exposed, below 40%).")]
        [SerializeField] [Min(0)] private int _exposedPhase = 1;
        [Tooltip("Speed factor once exposed.")]
        [SerializeField] [Min(1f)] private float _exposedPace = 1.35f;

        [Header("Balance ledger")]
        [Tooltip("Gates it is expected to freeze in one fight.")]
        [SerializeField] [Min(0)] private int _expectedGates = 3;

        // Round F9 (the Frost Warden's finale, rC3P4 DESIGNS.md): zero means off, so every other appearance stays as it was.
        // They act only in the fight of a wave that writes the boss its own bar (its level's finale), never on its raid.
        [Header("Finale: freeze ring (zero = off)")]
        [Tooltip("Seconds between two freeze rings in its finale.")]
        [SerializeField] [Min(0f)] private float _ringSeconds;
        [Tooltip("Seconds the blue haze runs out from it before the guns freeze.")]
        [SerializeField] [Min(0f)] private float _ringWarnSeconds;
        [Tooltip("Cells from its body within which a gun can be frozen.")]
        [SerializeField] [Min(0f)] private float _ringReachCells;
        [Tooltip("Share of the guns in reach one ring freezes (rounded down, at least one), the nearest first.")]
        [SerializeField] [Range(0f, 1f)] private float _ringShare;
        [Tooltip("The most guns one ring freezes.")]
        [SerializeField] [Min(0)] private int _ringCap;
        [Tooltip("Seconds a gun stays frozen.")]
        [SerializeField] [Min(0f)] private float _ringFreezeSeconds;

        [Header("Finale: pace and march (zero = off)")]
        [Tooltip("Pace at the start of its exposed phase; it rises linearly to this from x1 at a full bar, and stays there below.")]
        [SerializeField] [Min(0f)] private float _paceLow;
        [Tooltip("Share of its bar below which it marches on the base.")]
        [SerializeField] [Range(0f, 1f)] private float _marchBelow;
        [Tooltip("Pace factor of the march, on top of the pace by health and the rage.")]
        [SerializeField] [Min(0f)] private float _marchPace;
        [Tooltip("Beaten in its finale, it kneels where it falls and stays there until the level ends.")]
        [SerializeField] private bool _kneelOnDeath;

        public float FreezeSeconds => _freezeSeconds;
        public float WarnDistance => _warnDistance;
        public float RefreezeSeconds => _refreezeSeconds;
        public float RagePerGate => _ragePerGate;
        public int MaxRage => _maxRage;
        public string[] RageBones => _rageBones;
        public Vector2 RageScale => _rageScale;
        public string ArmourPart => _armourPart;
        public float ArmourSoak => _armourSoak;
        public float CrackedFactor => _crackedFactor;
        public float CrackSeconds => _crackSeconds;
        public int ExposedPhase => _exposedPhase;
        public float ExposedPace => _exposedPace;
        public int ExpectedGates => _expectedGates;
        public float RingSeconds => _ringSeconds;
        public float RingWarnSeconds => _ringWarnSeconds;
        public float RingReachCells => _ringReachCells;
        public float RingShare => _ringShare;
        public int RingCap => _ringCap;
        public float RingFreezeSeconds => _ringFreezeSeconds;
        public float PaceLow => _paceLow;
        public float MarchBelow => _marchBelow;
        public float MarchPace => _marchPace;
        public bool KneelOnDeath => _kneelOnDeath;

        /// <summary>True when its finale freezes guns: every ring number set.</summary>
        public bool HasRing => _ringSeconds > 0f && _ringReachCells > 0f && _ringShare > 0f && _ringCap > 0 && _ringFreezeSeconds > 0f;
    }
}
