using System;
using System.Collections.Generic;
using Game.Balance;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// One wave: groups of enemies and how long to wait before it begins. Stored inline in a <see cref="LevelWaves"/>
    /// asset rather than as an asset of its own, so a campaign of many levels and waves stays a handful of files.
    /// </summary>
    [Serializable]
    public sealed class WaveDefinition
    {
        public const float DefaultStartDelay = 8f;
        public const float DefaultSpawnJitter = 0.45f;

        /// <summary><see cref="LeanPath"/> of a wave that is dealt evenly over its roads.</summary>
        public const int NoLean = -1;

        [SerializeField] [Min(0f)] private float _startDelay = DefaultStartDelay;
        [SerializeField] [Range(0f, 1f)] private float _spawnJitter = DefaultSpawnJitter;
        [SerializeField] private List<SpawnGroup> _groups = new List<SpawnGroup>();
        [SerializeField] [Min(0.1f)] private float _healthMultiplier = 1f;
        [SerializeField] [Min(0.1f)] private float _bossHealthScale = 1f;

        [Tooltip("The health multiplier a continent boss in this wave walks in with, in place of the wave's; 0 leaves it on the wave's (the boss arena).")]
        [SerializeField] [Min(0f)] private float _continentBossHealth;

        [Tooltip("The wave asks for a counter tower: its plated troops have grown past their grace window. For the balance checks only; the game does not read it.")]
        [SerializeField] private bool _counterCheck;

        [Tooltip("The wave is an air raid of the level's script. For the balance checks only; the game does not read it.")]
        [SerializeField] private bool _airRaid;

        [Tooltip("The ground path this wave leans on, counted from 1 (a map of fronts: that road gets the larger share of the walkers); 0 for a wave dealt evenly. The HUD says it before the wave.")]
        [SerializeField] [Min(0)] private int _leanRoad;

        [Tooltip("The share of their bounties the creatures this wave sends pay, and the creatures those send out in turn. 1 pays in full.")]
        [SerializeField] [Range(0f, WaveBounty.Full)] private float _bountyShare = WaveBounty.Full;

        /// <summary>Unity's serializer builds waves through this constructor, so the field defaults apply.</summary>
        public WaveDefinition()
        {
        }

        /// <summary>A wave built in code, for tests and tools; the generator writes waves through serialized properties.</summary>
        public WaveDefinition(IEnumerable<SpawnGroup> groups, float spawnJitter = DefaultSpawnJitter, float startDelay = DefaultStartDelay, float healthMultiplier = 1f, float bossHealthScale = 1f, bool airRaid = false, int leanPath = NoLean, float bountyShare = WaveBounty.Full)
        {
            _bountyShare = bountyShare;
            _leanRoad = leanPath + 1;
            _airRaid = airRaid;
            _healthMultiplier = healthMultiplier;
            _bossHealthScale = bossHealthScale;
            _groups.AddRange(groups);
            _spawnJitter = spawnJitter;
            _startDelay = startDelay;
        }

        /// <summary>Seconds between the previous wave finishing its spawns and this wave starting.</summary>
        public float StartDelay => _startDelay;

        /// <summary>
        /// Scales the health (and armour) of everything this wave sends, on top of the difficulty. Later waves carry
        /// more than one, so creatures keep growing tougher while the player's towers grow stronger.
        /// </summary>
        public float HealthMultiplier => _healthMultiplier;

        /// <summary>
        /// The health of this wave's boss on top of <see cref="HealthMultiplier"/>: the solver sizes a boss on its own, so it
        /// is not as feeble as a crowded wave's creatures have to be (round 64). One for a wave without a boss.
        /// </summary>
        public float BossHealthScale => _bossHealthScale;

        /// <summary>
        /// S5 M6c: the multiplier a continent boss in this wave walks in with, in place of <see cref="HealthMultiplier"/>:
        /// the walkers' multiplier grows with a level's length and scalar, a finale boss has its own per difficulty
        /// (WaveScriptSpec.FinaleBossHealth). Zero leaves the boss on the wave's multiplier.
        /// </summary>
        public float ContinentBossHealth => _continentBossHealth;

        /// <summary>
        /// True for a wave whose plated troops have grown past their grace window (round 68): the balance checks leave it out
        /// of the mean of the plain waves, as they leave a boss wave out. The game itself does not read it.
        /// </summary>
        public bool CounterCheck => _counterCheck;

        /// <summary>
        /// True for an air raid (round 80b): sized against the sky guns the player holds and aimed below the level's curve, so
        /// the balance checks leave it out of the mean of the plain waves, as they leave a boss wave out. The game itself does
        /// not read it.
        /// </summary>
        public bool AirRaid => _airRaid;

        /// <summary>
        /// The index of the ground path this wave leans on (round 88m): on a map of fronts that road gets the larger
        /// share of the walkers for a few waves in a row, then the lean swings to the other. <see cref="NoLean"/> for a
        /// wave dealt evenly. Stored from 1 so a wave written before the field existed reads as even.
        /// </summary>
        public int LeanPath => _leanRoad - 1;

        /// <summary>
        /// The share of their bounties the creatures of this wave pay, whichever wave they fall in (S5 M8g,
        /// <see cref="WaveBounty"/>). One for a wave written before the field existed: the serializer keeps the default
        /// of a field its data doesn't have.
        /// </summary>
        public float BountyShare => _bountyShare;

        /// <summary>
        /// How far each spawn may drift from its scheduled moment, as a share of its group's interval. Zero spawns
        /// like clockwork; higher values make a stream feel like a crowd rather than a queue.
        /// </summary>
        public float SpawnJitter => _spawnJitter;

        public IReadOnlyList<SpawnGroup> Groups => _groups;
    }
}
