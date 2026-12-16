using Game.Enemies;
using Game.Levels;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// The raid of a level (ruling 196): on the wave the level names, its last boss breaks out once before its fight.
    /// This tells the alarm at the start of that wave, sends the boss a moment later, and when it has dived away takes it
    /// off the field: no kill, no bounty. Until then it is a boss on the road like any other. What it left with is kept for its fight
    /// (<see cref="LevelContext.BossCarry"/>). A level without a raid wave or without a last boss has none.
    /// </summary>
    public sealed class BossRaid
    {
        private readonly LevelContext _context;
        private readonly EnemySpawner _spawner;
        private readonly BossRaidSpot _spot;
        private readonly EnemyDefinition _boss;
        private readonly WaveDefinition _finale;
        private float _alarmLeft;
        private bool _alarmed;

        public BossRaid(LevelContext context, EnemySpawner spawner, WaveDefinition[] waves)
        {
            _context = context;
            _spawner = spawner;
            _spot = context.Level.BossRaid;
            _boss = _spot.Exists ? BossRaidSpot.FinaleBoss(waves) : null;
            _finale = _boss != null ? waves[waves.Length - 1] : null;
        }

        /// <summary>True in the moment the raid's boss is being sent: whoever hands it its brain marks it a raider.</summary>
        public bool Sending { get; private set; }

        /// <summary>True from the moment the raid's boss is on the field until it has left it.</summary>
        public bool Underway { get; private set; }

        /// <summary>How many raids have ended with the boss leaving alive (for tests and probes).</summary>
        public int Left { get; private set; }

        /// <summary>How many raids ended with the boss staying on as its own wave's boss (for tests and probes).</summary>
        public int Kept { get; private set; }

        /// <summary>A wave has started: on the raid's wave the boss alarm goes, as for the boss's own wave.</summary>
        public void OnWaveStarted()
        {
            if (_boss == null || _alarmed || _context.WaveNumber != _spot.Wave)
            {
                return;
            }

            _alarmed = true;
            _alarmLeft = _boss.Boss.Raid.AlarmSeconds;
            _context.ComingBoss = _boss;
            _context.BossApproach = BossApproach.Of(_context.Level, _boss, SpawnSource.Gate, _spot.PathIndex);
            _context.BossWave = true;
            _context.Changed.Raise();
            _context.BossWaveStarted.Raise();
        }

        public void Tick(float deltaTime)
        {
            if (!_alarmed || Underway || Left > 0 || Kept > 0)
            {
                return;
            }

            _alarmLeft -= deltaTime;
            if (_alarmLeft <= 0f)
            {
                Send();
            }
        }

        /// <summary>A boss has its brain: a raider is followed until it leaves.</summary>
        public void Follow(ContinentBossBrain brain)
        {
            brain.RaidLeft -= OnLeft;
            if (brain.IsRaid)
            {
                brain.RaidLeft += OnLeft;
            }
        }

        /// <summary>
        /// Ruling 207: the raider is still up when its own wave starts. It is that wave's boss from here on: the raid is
        /// over without a leave, and nothing is carried, as the bar it has is the bar it fights with.
        /// </summary>
        public void KeepForItsFight(ContinentBossBrain brain)
        {
            brain.RaidLeft -= OnLeft;
            brain.IsRaid = false;
            Underway = false;
            Kept++;
        }

        private void Send()
        {
            Underway = true;
            Sending = true;
            _spawner.SpawnRaidBoss(_boss, _spot.PathIndex, _finale);
            Sending = false;
        }

        private void OnLeft(ContinentBossBrain brain)
        {
            brain.RaidLeft -= OnLeft;
            Enemy raider = brain.Enemy;
            Vector3 at = raider.Position;
            _context.BossCarry.Leave(raider.Definition, raider.Health.Current, raider.Health.Armor);
            _spawner.Withdraw(raider);
            Underway = false;
            Left++;
            // The alarm is over unless another boss still walks: the wave reads as an ordinary one again.
            if (_context.BossesAlive == 0 && _context.ComingBoss == _boss)
            {
                _context.ComingBoss = null;
                _context.BossWave = false;
            }

            _context.Changed.Raise();
            _context.BossRaidEnded.Raise(at);
        }
    }
}
