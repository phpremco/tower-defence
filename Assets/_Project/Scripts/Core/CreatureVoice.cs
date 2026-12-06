using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Every sound one species makes: how it moves, steps, cries, attacks and, for a boss, uses its powers. An
    /// enemy definition points at one voice, so a boss is simply a creature with a heavier voice asset. Any set left
    /// empty falls back to the generated sound of that kind, or stays silent where there is nothing to fall back on.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Creature Voice", fileName = "Voice")]
    public sealed class CreatureVoice : ScriptableObject
    {
        [Header("Moving")]
        [Tooltip("A seamless loop that plays while the creature travels: slime, wings, skittering legs.")]
        [SerializeField] private SoundSet _moveLoop = new SoundSet();

        [Tooltip("One-shot footsteps, one per stride. Leave empty for creatures that glide or fly.")]
        [SerializeField] private SoundSet _steps = new SoundSet();

        [Tooltip("World units travelled between two steps. Bigger creatures stride further.")]
        [SerializeField] [Min(0.1f)] private float _stepSpacing = 0.5f;

        [Tooltip("How loud this species' movement loop sits against the others at the same crowd size: a quiet hum needs more than skittering legs.")]
        [SerializeField] [Min(0f)] private float _presence = 1f;

        [Tooltip("The loop of a creature that has curled up and rolls instead of walking.")]
        [SerializeField] private SoundSet _rollLoop = new SoundSet();

        [Header("Cries")]
        [Tooltip("The cry on dying.")]
        [SerializeField] private SoundSet _screeches = new SoundSet();

        [Tooltip("Round 60: how loud this species' death cry sits next to the others: a swarm that dies by the dozen sits lower.")]
        [SerializeField] [Range(0f, 1f)] private float _deathVolume = 1f;

        [Tooltip("Round 60: seconds between two death cries of this species at least; deaths in between stay silent, so a swarm dying is a few cries, not a chatter.")]
        [SerializeField] [Min(0f)] private float _deathInterval;

        [Tooltip("A boss announces itself with this when it enters the field.")]
        [SerializeField] private SoundSet _growls = new SoundSet();

        [Tooltip("A boss's roar: one of these each time its roar clip starts. Left empty the roar is silent; nothing stands in for it.")]
        [SerializeField] private SoundSet _roars = new SoundSet();

        [Header("Attacking")]
        [Tooltip("Played on every attack: a bite, a sting, a bolt leaving the mouth.")]
        [SerializeField] private SoundSet _attacks = new SoundSet();

        [Tooltip("For ranged attacks, the sound where the shot lands, after its flight.")]
        [SerializeField] private SoundSet _impacts = new SoundSet();

        [Header("Boss powers")]
        [SerializeField] private SoundSet _pulse = new SoundSet();
        [SerializeField] private SoundSet _volleyLaunch = new SoundSet();
        [SerializeField] private SoundSet _volleyImpact = new SoundSet();
        [SerializeField] private SoundSet _rally = new SoundSet();
        [SerializeField] private SoundSet _regrow = new SoundSet();
        [SerializeField] private SoundSet _spawn = new SoundSet();
        [SerializeField] private SoundSet _laserStart = new SoundSet();

        public SoundSet MoveLoop => _moveLoop;
        public SoundSet Steps => _steps;
        public float StepSpacing => _stepSpacing;
        public float Presence => _presence;
        public SoundSet RollLoop => _rollLoop;
        public SoundSet Screeches => _screeches;
        public float DeathVolume => _deathVolume;
        public float DeathInterval => _deathInterval;
        public SoundSet Growls => _growls;
        public SoundSet Roars => _roars;
        public SoundSet Attacks => _attacks;
        public SoundSet Impacts => _impacts;
        public SoundSet Pulse => _pulse;
        public SoundSet VolleyLaunch => _volleyLaunch;
        public SoundSet VolleyImpact => _volleyImpact;
        public SoundSet Rally => _rally;
        public SoundSet Regrow => _regrow;
        public SoundSet Spawn => _spawn;
        public SoundSet LaserStart => _laserStart;

        /// <summary>Every set with its label, for the sound board and the content tests.</summary>
        public (string Label, SoundSet Set)[] Sets() => new[]
        {
            (Loc.Get("sound_set.voice.move"), _moveLoop), (Loc.Get("sound_set.voice.steps"), _steps), (Loc.Get("sound_set.voice.roll"), _rollLoop), (Loc.Get("sound_set.voice.screech"), _screeches), (Loc.Get("sound_set.voice.growl"), _growls), (Loc.Get("sound_set.voice.roar"), _roars),
            (Loc.Get("sound_set.voice.attack"), _attacks), (Loc.Get("sound_set.voice.impact"), _impacts), (Loc.Get("sound_set.voice.pulse"), _pulse), (Loc.Get("sound_set.voice.volley"), _volleyLaunch),
            (Loc.Get("sound_set.voice.volley_impact"), _volleyImpact), (Loc.Get("sound_set.voice.rally"), _rally), (Loc.Get("sound_set.voice.regrow"), _regrow), (Loc.Get("sound_set.voice.spawn"), _spawn), (Loc.Get("sound_set.voice.laser"), _laserStart),
        };
    }
}
