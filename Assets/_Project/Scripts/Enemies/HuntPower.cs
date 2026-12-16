using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The numbers of a boss that hunts one kind of tower off the road (the Cinder Matriarch, Docs/BOSSES.md "Hatred of
    /// the Cold"): how often it sets out, how its heat line warns, its trail of lava, and the brood it lays in the pools.
    /// </summary>
    [Serializable]
    public sealed class HuntPower
    {
        [Tooltip("Seconds it walks the road after a smash before it sets out again: one tower per approach.")]
        [SerializeField] [Min(0f)] private float _cooldownSeconds = 14f;
        [Tooltip("Seconds the heat line takes to run from it to the hunted tower.")]
        [SerializeField] [Min(0.2f)] private float _heatLineSeconds = 1.5f;
        [Tooltip("Speed factor of its hunting stride off the road.")]
        [SerializeField] [Min(0.5f)] private float _huntPace = 1.25f;
        [Tooltip("A lava pool is a shortcut when it lets it come up at least this much nearer its target (world units).")]
        [SerializeField] [Min(0f)] private float _diveGain = 4f;
        [Tooltip("Round C2-F9 (ruling 179): cells from a cold tower within which a gun that shoots ground answers it. She hunts only a cold tower the player can answer.")]
        [SerializeField] [Min(0.5f)] private float _answerReach = 4.5f;
        [Tooltip("A hunted tower (and a bank she lays eggs from) needs at least this many such guns; the cold tower itself and the gates never count.")]
        [SerializeField] [Min(1)] private int _minGuns = 1;
        [Tooltip("Cells from where she stands within which she sets out for a cold tower; one further off waits until she has come nearer along her road.")]
        [SerializeField] [Min(1f)] private float _huntReach = 14f;
        [Tooltip("Cells she walks to a lava bank to dive away when her raid is over; with no bank that near she sinks into the ground where she stands.")]
        [SerializeField] [Min(0f)] private float _leaveWalkCells = 12f;
        [Tooltip("Round C2-F9: driven off with no way to a bank, she still goes head first into lava this near (cells, to the liquid behind the bank); farther, she sinks where she stands.")]
        [SerializeField] [Min(0f)] private float _leapCells = 4f;
        [Tooltip("Seconds a smashed tower is out until the player has rebuilt it, for the balance ledger.")]
        [SerializeField] [Min(0f)] private float _rebuildSeconds = 12f;

        [Header("The finale (round PT2)")]
        [Tooltip("Seconds after a smash before she sets out again in her own fight; the raid keeps the cooldown above.")]
        [SerializeField] [Min(0f)] private float _finaleCooldownSeconds = 22f;
        [Tooltip("Cells she must have come along the road since she last left it before she hunts again in her own fight: never two hunts on one spot.")]
        [SerializeField] [Min(0f)] private float _advanceCells = 12f;
        [Tooltip("Share of her bar at which she stops hunting and marches on the base, enraged, through the gates in her way (never on a raid).")]
        [SerializeField] [Range(0f, 1f)] private float _marchBelow = 0.5f;
        [Tooltip("Speed factor of her enraged march.")]
        [SerializeField] [Min(1f)] private float _marchPace = 1.4f;
        [Tooltip("Factor on what her weight and blows do to a gate while she marches.")]
        [SerializeField] [Min(1f)] private float _marchGateFactor = 1.5f;
        [Tooltip("Factor on what her weight and blows do to the base while she marches.")]
        [SerializeField] [Min(0f)] private float _marchBaseFactor = 0.8f;
        [Tooltip("Her shell stays open while she marches: no more molten moments in which nothing hurts her.")]
        [SerializeField] private bool _marchOpensShell = true;
        [Tooltip("Share of every hit that lands while she marches: above one for the price of her rage.")]
        [SerializeField] [Min(1f)] private float _marchDamageTaken = 1.5f;

        [Header("Lava trail")]
        [Tooltip("Seconds a patch of its trail glows and burns.")]
        [SerializeField] [Min(0f)] private float _trailSeconds = 6f;
        [SerializeField] [Min(0.1f)] private float _trailSpacing = 0.6f;
        [SerializeField] [Min(0.1f)] private float _trailRadius = 0.7f;
        [Tooltip("World units behind the pivot where the trail drips from its sac.")]
        [SerializeField] [Min(0f)] private float _trailBehind = 1.6f;
        [Tooltip("Damage per second to a structure a patch touches.")]
        [SerializeField] [Min(0f)] private float _towerBurn = 14f;
        [Tooltip("Damage per second to a walker on a patch: less than to the towers.")]
        [SerializeField] [Min(0f)] private float _walkerBurn = 4f;

        [Header("Brood")]
        [Tooltip("The phase from which it lays eggs (Brood, below half its health).")]
        [SerializeField] [Min(0)] private int _broodPhase = 1;
        [SerializeField] private EnemyDefinition _egg;
        [SerializeField] private EnemyDefinition _hatchling;
        [SerializeField] [Min(1)] private int _eggsPerClutch = 3;
        [SerializeField] [Min(1)] private int _hatchlingsPerEgg = 2;
        [Tooltip("Seconds until an egg nobody shot hatches.")]
        [SerializeField] [Min(1f)] private float _hatchSeconds = 10f;
        [SerializeField] [Min(0)] private int _clutches = 2;
        [Tooltip("Seconds between two clutches.")]
        [SerializeField] [Min(1f)] private float _clutchInterval = 30f;
        [Tooltip("World units behind the pivot where the eggs leave its sac (README round 28: the tip is ~2.8 model units back).")]
        [SerializeField] [Min(0f)] private float _sacBehind = 2.2f;

        public float CooldownSeconds => _cooldownSeconds;
        public float HeatLineSeconds => _heatLineSeconds;
        public float HuntPace => _huntPace;
        public float DiveGain => _diveGain;
        public float AnswerReach => _answerReach;
        public int MinGuns => _minGuns;
        public float HuntReach => _huntReach;
        public float LeaveWalkCells => _leaveWalkCells;
        public float LeapCells => _leapCells;
        public float RebuildSeconds => _rebuildSeconds;
        public float FinaleCooldownSeconds => _finaleCooldownSeconds;
        public float AdvanceCells => _advanceCells;
        public float MarchBelow => _marchBelow;
        public float MarchPace => _marchPace;
        public float MarchGateFactor => _marchGateFactor;
        public float MarchBaseFactor => _marchBaseFactor;
        public bool MarchOpensShell => _marchOpensShell;
        public float MarchDamageTaken => _marchDamageTaken;
        public float TrailSeconds => _trailSeconds;
        public float TrailSpacing => _trailSpacing;
        public float TrailRadius => _trailRadius;
        public float TrailBehind => _trailBehind;
        public float TowerBurn => _towerBurn;
        public float WalkerBurn => _walkerBurn;
        public int BroodPhase => _broodPhase;
        public EnemyDefinition Egg => _egg;
        public EnemyDefinition Hatchling => _hatchling;
        public int EggsPerClutch => _eggsPerClutch;
        public int HatchlingsPerEgg => _hatchlingsPerEgg;
        public float HatchSeconds => _hatchSeconds;
        public int Clutches => _clutches;
        public float ClutchInterval => _clutchInterval;
        public float SacBehind => _sacBehind;
    }
}
