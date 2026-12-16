using System;
using Game.Balance;
using Game.Core;

namespace Game.Combat
{
    /// <summary>
    /// What clings to a creature between hits (S5 3.3 and 3.4): the slow of a chilling hit, the film of a condition and
    /// the creature's own regrowth. One plain class a creature owns for its whole pooled life, so the three never drift
    /// apart and none of it needs a scene to be tested. The film and the regrowth run on every step of the creature
    /// (<see cref="Tick"/>); the slow keeps the clock it always had and runs down only while the creature walks
    /// (<see cref="ConsumeSlow"/>), so a creature chilled at a gate still walks on slowed when the gate falls. It knows
    /// nothing of how any of it looks: views listen to the events, which the creature passes on.
    ///
    /// Neither <see cref="Reset"/> nor <see cref="Release"/> raises an event, and a creature that dies of its film or
    /// under one gets no <see cref="ConditionEnded"/>: whatever shows a film, a chill or regrowth must clear itself
    /// when the creature is sent out (<c>Enemy.Initialized</c>) and when it is taken off the field
    /// (<c>Enemy.Deactivated</c>), or a pooled creature comes back wearing its last life's marks.
    ///
    /// The film ticks in pulses on its own rhythm (<see cref="Cadence"/>), so it does the same damage at any frame
    /// length, and is counted in whole pulses, never in seconds. Each pulse lands through <see cref="Hits.Deal"/> as an
    /// aimed hit: it follows every rule a hit follows (a ward turns it away, a boss under the ground is not burnt) and
    /// is credited to the tower that laid the film. While a film is on, the creature's <see cref="Health.HealFactor"/>
    /// is the film's heal factor (zero: nothing heals it, the film's headline), so its own regrowth and a boss's
    /// regenerating powers stop through the one door every heal passes. The arithmetic is <see cref="ConditionRule"/>,
    /// which the balance model reads as well.
    /// </summary>
    public sealed class Afflictions
    {
        /// <summary>The least a creature keeps of its speed, whatever slows it: the one floor, the creature's own speed clamp reads it too.</summary>
        public const float MinSpeedFactor = 0.1f;

        // The creature's own numbers and the rules', set once per life (Reset).
        private float _regrowShare;
        private float _regrowDelay;
        private float _pulseSeconds;
        private float _conditionedHealFactor;
        private float _filmDamageFactor = 1f;

        private float _slowFactor = 1f;
        private float _slowRemaining;
        private float _chillRemaining;

        private Condition _condition;
        private object _conditionSource;
        private int _pulsesLeft;
        private float _pulseCooldown;

        private float _sinceHit;
        private bool _regrowing;

        /// <summary>Raised when a slow takes hold on a creature that was moving freely.</summary>
        public event Action Slowed;

        /// <summary>Raised when a film takes hold on a creature that wore none.</summary>
        public event Action Conditioned;

        /// <summary>
        /// Raised when the film's last pulse has landed on a creature that lived through it, and healing works again.
        /// Not raised for a creature that dies wearing the film, nor by a reset: a view clears on the creature's own
        /// Initialized and Deactivated as well.
        /// </summary>
        public event Action ConditionEnded;

        /// <summary>
        /// Raised when the creature starts (true) or stops (false) knitting its body back. A hit that kills it raises the
        /// stop before the creature's death is announced; a reset raises nothing (see <see cref="ConditionEnded"/>).
        /// </summary>
        public event Action<bool> RegrowthChanged;

        public bool IsSlowed => _slowRemaining > 0f;

        /// <summary>True while a cold hit holds the creature (<see cref="IChillable"/>); it runs on the slow's own clock.</summary>
        public bool IsChilled => _chillRemaining > 0f;

        /// <summary>Remembers that a slow came from a cold gun. The slow itself is <see cref="ApplySlow"/>'s.</summary>
        public void NoteChill(float seconds) => _chillRemaining = _chillRemaining > seconds ? _chillRemaining : seconds;

        public bool IsConditioned => _pulsesLeft > 0;

        /// <summary>True while a pulse of the film is being dealt: the hit that lands now is the film's, not a weapon's.</summary>
        public bool IsPulsing { get; private set; }

        /// <summary>True while the body is growing back: wounded, left alone for the delay and not under a heal block.</summary>
        public bool IsRegrowing => _regrowing;

        /// <summary>True for a creature that regrows at all (the trait, whatever its state now).</summary>
        public bool Regrows => _regrowShare > 0f;

        /// <summary>Pulses the film still has to land; zero without one.</summary>
        public int PulsesLeft => _pulsesLeft;

        /// <summary>
        /// What healing is worth on the creature while a film is on it: the combat rules' value, or a boss's own
        /// (BossDefinition.ConditionHealFactor), set after <see cref="Reset"/>. Takes hold with the next film.
        /// </summary>
        public float ConditionedHealFactor
        {
            get => _conditionedHealFactor;
            set => _conditionedHealFactor = value < 0f ? 0f : value;
        }

        /// <summary>
        /// What a film's damage is worth on the creature: one, or the combat rules' factor on a boss, set after
        /// <see cref="Reset"/>. It leaves the heal block alone.
        /// </summary>
        public float FilmDamageFactor
        {
            get => _filmDamageFactor;
            set => _filmDamageFactor = value < 0f ? 0f : value;
        }

        /// <summary>
        /// A new life (a pooled creature sent out again): nothing clings to it, and it has its kind's regrowth. Raises
        /// no event: whoever shows the creature starts afresh with it.
        /// </summary>
        /// <param name="regrowShare">Share of the maximum body it knits back a second; zero for a creature that does not regrow.</param>
        /// <param name="regrowDelay">Seconds without a hit before the regrowth starts.</param>
        /// <param name="pulseSeconds">Seconds between two pulses of a film (the combat rules).</param>
        /// <param name="conditionedHealFactor">What healing is worth under a film (the combat rules; zero blocks it).</param>
        public void Reset(float regrowShare, float regrowDelay, float pulseSeconds, float conditionedHealFactor)
        {
            _regrowShare = regrowShare > 0f ? regrowShare : 0f;
            _regrowDelay = regrowDelay > 0f ? regrowDelay : 0f;
            _pulseSeconds = pulseSeconds > 0f ? pulseSeconds : 0f;
            ConditionedHealFactor = conditionedHealFactor;
            FilmDamageFactor = 1f;
            _slowFactor = 1f;
            _slowRemaining = 0f;
            _chillRemaining = 0f;
            _condition = Condition.None;
            _conditionSource = null;
            _pulsesLeft = 0;
            _pulseCooldown = 0f;
            _sinceHit = 0f;
            _regrowing = false;
        }

        /// <summary>
        /// The creature is taken off the field (dead, at the base or pooled): the film goes with it and lets go of the
        /// tower that laid it, so nothing holds a sold tower through a pooled creature. Raises no event.
        /// </summary>
        public void Release()
        {
            _condition = Condition.None;
            _conditionSource = null;
            _pulsesLeft = 0;
            _regrowing = false;
        }

        /// <summary>Slows the creature to a share of its speed for a while. The strongest slow wins, and a weaker one never shortens a stronger one that is still running.</summary>
        public void ApplySlow(float speedFactor, float seconds)
        {
            if (seconds <= 0f)
            {
                return;
            }

            bool fresh = _slowRemaining <= 0f;
            if (fresh || speedFactor <= _slowFactor)
            {
                _slowFactor = speedFactor < MinSpeedFactor ? MinSpeedFactor : speedFactor > 1f ? 1f : speedFactor;
            }

            _slowRemaining = _slowRemaining > seconds ? _slowRemaining : seconds;
            if (fresh)
            {
                Slowed?.Invoke();
            }
        }

        /// <summary>
        /// Lays a film on the creature or renews it: the film that does the most on this body wins, the timer starts
        /// again at the longer of the two, and nothing stacks. The first pulse lands one pulse length later.
        /// </summary>
        public void ApplyCondition(Condition condition, object source, Health health)
        {
            int pulses = ConditionRule.Pulses(condition.Seconds, _pulseSeconds);
            if (condition.IsNone || pulses <= 0 || health == null || health.IsDead)
            {
                return;
            }

            bool fresh = _pulsesLeft <= 0;
            if (fresh || ConditionRule.Replaces(condition.Share, condition.Cap, _condition.Share, _condition.Cap, health.Max))
            {
                _condition = condition;
                _conditionSource = source;
            }

            _pulsesLeft = _pulsesLeft > pulses ? _pulsesLeft : pulses;
            if (!fresh)
            {
                return;
            }

            _pulseCooldown = _pulseSeconds;
            health.HealFactor = _conditionedHealFactor;
            SetRegrowing(false);
            Conditioned?.Invoke();
        }

        /// <summary>Something hurt the creature: its regrowth waits out the delay again.</summary>
        public void NoteHit()
        {
            _sinceHit = 0f;
            SetRegrowing(false);
        }

        /// <summary>
        /// The share of its speed the slow leaves the creature for a stretch it walks, and that stretch off the slow's
        /// clock. Called only while the creature walks, as the creature itself did when it kept the clock: a slow does
        /// not run down while it is held at a gate, strikes a structure or is moved by a boss mechanic. The step in
        /// which a slow runs out is still slowed. One when nothing holds it back.
        /// </summary>
        public float ConsumeSlow(float deltaTime)
        {
            if (_chillRemaining > 0f)
            {
                _chillRemaining -= deltaTime;
            }

            if (_slowRemaining <= 0f)
            {
                return 1f;
            }

            _slowRemaining -= deltaTime;
            return _slowFactor;
        }

        /// <summary>
        /// One step, whatever the creature does: the film lands the pulses that are due on <paramref name="owner"/>,
        /// and a body left alone grows back. Nothing clings to the dead. The slow is not ticked here
        /// (<see cref="ConsumeSlow"/>).
        /// </summary>
        /// <param name="owner">The creature itself, as the target the film's pulses are dealt to.</param>
        public void Tick(float deltaTime, Health health, ITargetable owner)
        {
            if (health == null || health.IsDead)
            {
                return;
            }

            // The pulses are dealt before the regrowth is looked at: a pulse is a hit, so it holds the regrowth off too.
            _sinceHit += deltaTime;
            TickCondition(deltaTime, health, owner);
            if (!health.IsDead)
            {
                TickRegrowth(deltaTime, health);
            }
        }

        private void TickCondition(float deltaTime, Health health, ITargetable owner)
        {
            if (_pulsesLeft <= 0)
            {
                return;
            }

            _pulseCooldown -= deltaTime;
            for (int done = 0; _pulsesLeft > 0 && Cadence.Due(_pulseCooldown, done); done++)
            {
                _pulsesLeft--;
                _pulseCooldown = Cadence.Rearm(_pulseCooldown, _pulseSeconds);
                float damage = ConditionRule.PulseDamage(_condition.Share, _condition.Cap, health.Max, _pulseSeconds, _filmDamageFactor);
                IsPulsing = true;
                Hits.Deal(owner, damage, _condition.Profile, LivingSource(), false);
                IsPulsing = false;
                if (health.IsDead)
                {
                    // Dead of the film: its owner is taken off the field and clears what it showed. The film ends here
                    // without an event and lets go of its tower.
                    Release();
                    return;
                }
            }

            if (_pulsesLeft > 0)
            {
                _pulseCooldown = Cadence.Idle(_pulseCooldown);
                return;
            }

            _condition = Condition.None;
            _conditionSource = null;
            health.HealFactor = 1f;
            ConditionEnded?.Invoke();
        }

        // The tower a pulse is credited to, while it stands. A film outlives a shot by seconds, so the tower may have
        // been sold or scrapped since: the film goes on (it is on the creature), but its damage is then nobody's, and
        // no tally (a boss that answers the gun that hurt it most) is handed a tower that is gone. Unity's own null
        // test is what tells a destroyed object from a living one.
        private object LivingSource()
        {
            if (_conditionSource is UnityEngine.Object engineObject && engineObject == null)
            {
                _conditionSource = null;
            }

            return _conditionSource;
        }

        private void TickRegrowth(float deltaTime, Health health)
        {
            if (_regrowShare <= 0f)
            {
                return;
            }

            float past = _sinceHit - _regrowDelay;
            bool regrowing = past > 0f && health.Current < health.Max && health.HealFactor > 0f;
            if (regrowing)
            {
                // Only the part of the step after the delay grows anything, so the frame length does not move the total.
                // The heal factor is Health's own to apply: every heal goes through that one door.
                health.Heal(ConditionRule.RegrowPerSecond(_regrowShare, health.Max, 1f) * (past < deltaTime ? past : deltaTime));
                regrowing = health.Current < health.Max;
            }

            SetRegrowing(regrowing);
        }

        private void SetRegrowing(bool regrowing)
        {
            if (regrowing == _regrowing)
            {
                return;
            }

            _regrowing = regrowing;
            RegrowthChanged?.Invoke(regrowing);
        }
    }
}
