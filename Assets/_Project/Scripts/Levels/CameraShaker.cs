using Game.Combat;
using Game.Core;
using Game.Economy;
using Game.Enemies;
using Game.Hero;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// Turns heavy moments (big blasts, the base taking a hit, a boss falling) into a short kick of the camera, never a
    /// lasting shake: kicks die out within half a second, blasts from a busy battery kick at most once per interval,
    /// and a besieged base only now and then. How hard a blast kicks is part of its impact look (most hits do not).
    /// View only.
    /// </summary>
    public sealed class CameraShaker : MonoBehaviour
    {
        private const float BaseHit = 0.7f;
        private const float BaseHitMinInterval = 4f;
        private const float BlastMinInterval = 1.2f;
        private const float BigBlast = 0.6f;
        private const float Shockwave = 0.45f;
        // C2-F5b: a fully charged slash shakes like a shockwave; a quick one barely stirs the camera.
        private const float ChargedSlashMin = 0.12f;
        private const float StructureWreck = 0.65f;
        private const float HeroDown = 0.4f;
        private const float BaseDestroyed = 1f;
        private const float BossWaveQuake = 0.5f;
        private const float BossGroundEntrance = 0.9f;
        private const float BossEntrance = 0.4f;
        // S5: the rumble before a level's quake kicks at this share of the jolt, this often, until the jolt comes.
        private const float QuakeRumbleShare = 0.3f;
        private const float QuakeRumbleInterval = 0.45f;

        private FixedCameraRig _rig;
        private LevelContext _context;
        private float _lastBaseHealth;
        private float _nextBaseShake;
        private float _nextBlastShake;
        private LevelEventSchedule _events;
        private float _rumble;
        private float _rumbleLeft;
        private float _nextRumble;

        public void Initialize(FixedCameraRig rig, LevelContext context)
        {
            _rig = rig;
            _context = context;
            _events = context.Events;
            if (_events != null)
            {
                _events.Marked += OnEventMarked;
                _events.Landed += OnEventLanded;
            }

            _lastBaseHealth = context.BaseHealth.Current;
            context.Projectiles.Exploded += OnExploded;
            context.Projectiles.Burst += OnBurst;
            context.BaseHealth.Changed += OnBaseChanged;
            context.BaseHealth.Died += OnBaseDied;
            context.StructureWrecked.Subscribe(OnStructureWrecked);
            context.BossWaveStarted.Subscribe(OnBossWave);
            context.EnemySpawned.Subscribe(OnEnemySpawned);
            context.BossImpact.Subscribe(OnBossImpact);
            if (context.Hero != null)
            {
                context.Hero.AbilityUsed += OnAbilityUsed;
                context.Hero.ChargeReleased += OnChargeReleased;
                context.Hero.Downed += OnHeroDown;
            }
        }

        // Every kick goes through the player's screen-shake option (Options, 0 to 100%).
        private void Kick(float strength)
        {
            float scale = Services.TryGet(out SettingsService settings) ? settings.ScreenShakeScale : 1f;
            if (scale > 0f)
            {
                _rig.Shake(strength * scale);
            }
        }

        private void OnBossWave() => Kick(BossWaveQuake);

        // A quake of the level's own (LevelEventKind.Quake): small kicks for the seconds of its rumble, then the jolt.
        private void OnEventMarked(LevelEvent levelEvent, Vector2Int cell, float seconds)
        {
            if (levelEvent.Kind == LevelEventKind.Quake)
            {
                _rumble = levelEvent.Strength * QuakeRumbleShare;
                _rumbleLeft = seconds;
                _nextRumble = 0f;
            }
        }

        private void OnEventLanded(LevelEvent levelEvent, Vector2Int cell)
        {
            if (levelEvent.Kind == LevelEventKind.Quake)
            {
                _rumbleLeft = 0f;
                Kick(levelEvent.Strength);
            }
        }

        private void Update()
        {
            if (_rumbleLeft <= 0f)
            {
                return;
            }

            // The schedule drops a quake when the level ends; so does its rumble (no kick over the result screen).
            if (_context.Outcome != LevelOutcome.Running)
            {
                _rumbleLeft = 0f;
                return;
            }

            _rumbleLeft -= Time.deltaTime;
            _nextRumble -= Time.deltaTime;
            if (_nextRumble <= 0f)
            {
                _nextRumble = QuakeRumbleInterval;
                Kick(_rumble);
            }
        }

        // A boss breaking out of the ground shakes harder than one stepping through the gate.
        private void OnEnemySpawned(Enemy enemy)
        {
            // A boss that breaks out somewhere of its own kicks the camera itself, at the moment it breaks out.
            BossDefinition boss = enemy.Definition.Boss;
            if (enemy.Definition.IsBoss && (boss == null || boss.Arrival == BossArrival.Wave))
            {
                Kick(enemy.Origin == EnemyOrigin.Ground ? BossGroundEntrance : BossEntrance);
            }
        }

        // One kick per real impact of a continent boss; its own data says how hard.
        private void OnBossImpact(float strength) => Kick(strength);

        private void OnHeroDown() => Kick(HeroDown);

        private void OnBaseDied() => Kick(BaseDestroyed);

        private void OnStructureWrecked(Vector3 position) => Kick(StructureWreck);

        private void OnDestroy()
        {
            if (_context == null)
            {
                return;
            }

            if (_events != null)
            {
                _events.Marked -= OnEventMarked;
                _events.Landed -= OnEventLanded;
            }

            _context.Projectiles.Exploded -= OnExploded;
            _context.Projectiles.Burst -= OnBurst;
            _context.BaseHealth.Changed -= OnBaseChanged;
            _context.BaseHealth.Died -= OnBaseDied;
            _context.StructureWrecked.Unsubscribe(OnStructureWrecked);
            _context.BossWaveStarted.Unsubscribe(OnBossWave);
            _context.EnemySpawned.Unsubscribe(OnEnemySpawned);
            _context.BossImpact.Unsubscribe(OnBossImpact);
            if (_context.Hero != null)
            {
                _context.Hero.AbilityUsed -= OnAbilityUsed;
                _context.Hero.ChargeReleased -= OnChargeReleased;
                _context.Hero.Downed -= OnHeroDown;
            }
        }

        // How hard a blast kicks is part of its look, so it comes from the impact definition.
        private void OnExploded(Vector3 position, float radius, ProjectileStyle style) => Blast(_context.Projectiles.Vfx.For(style).ShakeFor(radius));

        // A boss going down kicks through its own chain-blast look, like every other burst.
        private void OnBurst(Vector3 position, float radius, ImpactVfxDefinition vfx) => Blast(vfx.ShakeFor(radius));

        private void Blast(float strength)
        {
            // A big one (a boss going down) always kicks; everyday blasts wait their turn.
            if (strength <= 0f || (strength < BigBlast && Time.unscaledTime < _nextBlastShake))
            {
                return;
            }

            Kick(strength);
            _nextBlastShake = Time.unscaledTime + BlastMinInterval;
        }

        private void OnBaseChanged(float current)
        {
            // A besieged base is hit every second by every attacker; a kick every so often is enough.
            if (current < _lastBaseHealth && Time.unscaledTime >= _nextBaseShake)
            {
                Kick(BaseHit);
                _nextBaseShake = Time.unscaledTime + BaseHitMinInterval;
            }

            _lastBaseHealth = current;
        }

        private void OnAbilityUsed(int slot, HeroAbilityDefinition ability, Vector3 position)
        {
            if (ability.Kind == HeroAbilityKind.Shockwave)
            {
                Kick(Shockwave);
            }
        }

        private void OnChargeReleased(HeroAbilityDefinition ability, float share, int struck)
        {
            Kick(Mathf.Lerp(ChargedSlashMin, Shockwave, share));
        }
    }
}
