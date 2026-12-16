using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Stats, skills and look of one enemy species.</summary>
    [CreateAssetMenu(menuName = "Game/Enemy Definition", fileName = "EnemyDefinition")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        [Header("Body")]
        [SerializeField] private string _displayName = "Enemy";
        [SerializeField] private TargetLayers _layer = TargetLayers.Ground;
        [SerializeField] private bool _flies;
        [SerializeField] [Min(1f)] private float _maxHealth = 20f;
        /// <summary>
        /// The armour pool in front of the hit points (the blue line over the health bar): heavy weapons strip it point for
        /// point, light fire only chips it at the weapon's armour factor, and nothing hurts the body while it lasts (round 24).
        /// </summary>
        [SerializeField] [Min(0f)] private float _armor;

        [SerializeField] [Min(0.1f)] private float _speed = 2f;
        [SerializeField] [Min(0)] private int _reward = 5;
        [SerializeField] [Min(1)] private int _baseDamage = 1;
        [SerializeField] private Element _element;
        [Tooltip("What its body is made of, where the combat rules have a row for it (an energy body is overloaded by beams). None for flesh, shell and stone.")]
        [SerializeField] private CreatureFamily _family;

        [Header("Regrowth (S5): the body knits back when it is left alone")]
        [Tooltip("Share of its maximum body it regrows a second (0.05 is five percent). Body only, never armour. Zero: it does not regrow. Any value makes it a Regrowing creature in the combat rules.")]
        [SerializeField] [Range(0f, 1f)] private float _regrowPerSecond;
        [Tooltip("Seconds without a hit before the regrowth starts.")]
        [SerializeField] [Min(0f)] private float _regrowDelay;

        [Header("Hidden window (C2): it goes out of every gun's aim for a set time")]
        [Tooltip("Open, telegraph and hidden seconds, the share of a blast that still reaches it, and the stagger inside a pack. All zero: it never hides. Any hidden time makes it a Hidden creature in the balance ledger (lost fire time).")]
        [SerializeField] private HiddenWindowSpec _hidden;

        [Header("Huddle (C3): its pack shelters it from blasts")]
        [Tooltip("The radius in which its own kind counts, how many of them it takes, and the share of a blast that still lands. All zero: it never huddles.")]
        [SerializeField] private HuddleSpec _huddle;

        [Header("Threads (C3): it mends the creatures beside it")]
        [Tooltip("Reach, threads at a time, the share of its body a tied creature gets back a second and the most it ever gets, and the weaver's own share per thread. All zero: it mends nobody. Bosses take no thread; a film blocks it.")]
        [SerializeField] private MendSpec _mend;

        [Header("Sealed ice (C3): only a share of every hit comes through")]
        [Tooltip("The share that lands while the ice holds, and how many times longer a cold hit counts as a chill on it. Fire on the chilled creature breaks the ice for good. All zero: it has no ice.")]
        [SerializeField] private SealSpec _seal;

        [Header("Fire walker (C2)")]
        [Tooltip("Seconds its burning trail glows behind it. A view only: the trail hurts nothing. Zero: no trail.")]
        [SerializeField] [Min(0f)] private float _burnTrailSeconds;
        [Tooltip("Width of its burning trail as a share of the Cinder Matriarch's lava trail.")]
        [SerializeField] [Range(0.1f, 1f)] private float _burnTrailWidth = 0.35f;
        [Tooltip("Lava neither stops nor hurts it: a level may lead its way through lava cells, and it lays no trail there (the lava is its trail).")]
        [SerializeField] private bool _wadesLava;

        [Header("Attack")]
        [SerializeField] private AttackStyle _attackStyle;
        [SerializeField] [Min(0f)] private float _attackDamage;
        [SerializeField] [Min(0f)] private float _blockadeDamage = 4f;
        [SerializeField] [Min(0.5f)] private float _attackRange = 2.5f;
        [SerializeField] [Min(0.1f)] private float _attackInterval = 1.2f;
        [SerializeField] [Min(0)] private int _gateStrikes;

        [Header("One target at a time (rounds 88n, 88o)")]
        [Tooltip("Blows on the guns beside its way. A flyer has them for its whole flight: it hovers at a gun while it strikes and with none left it flies on. A walker has them per stop: it stands still at one gun for them, then walks on for its rest. Zero: a flyer never strikes a gun; a walker with attack damage strikes once per stop.")]
        [SerializeField] [Min(0)] private int _gunStrikes;
        [Tooltip("Damage of one blow on a gun (a tower, a base turret). Zero takes the attack damage.")]
        [SerializeField] [Min(0f)] private float _gunDamage;
        [Tooltip("Seconds between two blows on a gun. Zero takes the attack interval.")]
        [SerializeField] [Min(0f)] private float _gunStrikeInterval;
        [Tooltip("Seconds a creature braces and aims before a blow on a gun lands (it stands or hovers still). Zero takes half the time between its blows; the rest of that time is the recovery.")]
        [SerializeField] [Min(0f)] private float _strikeWindUp;
        [Tooltip("Seconds between its blows on the base, once it is there. Zero takes the attack interval.")]
        [SerializeField] [Min(0f)] private float _baseSiegeInterval;
        [Tooltip("Seconds a walker walks on after a stop at a gun before it may brace again. Zero takes the time of one stop times the default rest share. A flyer never rests: its blows are counted over its flight.")]
        [SerializeField] [Min(0f)] private float _strikeRest;

        [Tooltip("The one rule table (Data/Balance/CombatRules): how far the attack style reaches to a tower beside the road comes from there, nothing is typed here (round 88b).")]
        [SerializeField] private CombatRules _rules;

        // The rules version the reach was read at, plus one: zero is "not read yet" (as ProfileCache does for weapons).
        [System.NonSerialized] private int _reachStamp;
        [System.NonSerialized] private float _structureReach;

        [Header("Flight")]
        [Tooltip("How fast a flyer can change its heading, in degrees per second: it rounds every corner of its route on the arc its speed and this rate allow (speed 1.5 at 60 degrees a second turns on 1.4 cells). Zero turns on the spot.")]
        [SerializeField] [Min(0f)] private float _turnRate = 60f;
        [Tooltip("How far a flyer rolls into a turn at its full turn rate, in degrees.")]
        [SerializeField] [Range(0f, 60f)] private float _bankDegrees = 28f;

        [Header("Skills")]
        [SerializeField] [Min(0f)] private float _walkSeconds;
        [SerializeField] [Min(0f)] private float _rollSeconds;
        [SerializeField] [Min(1f)] private float _rollSpeedMultiplier = 2.5f;
        [SerializeField] [Min(0f)] private float _trailSeconds;
        [SerializeField] [Min(1f)] private float _trailHaste = 1.4f;
        [SerializeField] [Min(0f)] private float _trailDamagePerSecond;
        [Tooltip("Never hurried by any slime trail, whoever laid it (the slugs: slime is the ground they crawl on).")]
        [SerializeField] private bool _slimeImmune;
        [Tooltip("Seconds between two hit flinches (0: the shared default, longer for bosses), so rapid fire never jitters it.")]
        [SerializeField] [Min(0f)] private float _hitCooldown;
        [SerializeField] [Min(0f)] private float _rageSeconds;
        [SerializeField] [Min(1f)] private float _rageSpeedMultiplier = 1.5f;
        [SerializeField] [Min(0f)] private float _rageRadius = 3f;
        [SerializeField] private bool _isBoss;
        [SerializeField] private BossAbilityDefinition[] _abilities = new BossAbilityDefinition[0];
        [Tooltip("A continent boss: its phases, signature mechanic, climbing, diving and Codex text. Empty for every other boss.")]
        [SerializeField] private BossDefinition _boss;
        [Tooltip("A level boss (no continent boss data): what its own healing (regrowing plates) is worth while a film is on it. 0 nothing, 1 as if there were no film, -1 the combat rules' value. A continent boss names its own on its boss data.")]
        [SerializeField] [Range(-1f, 1f)] private float _conditionHealFactor = BossDefinition.RulesHealFactor;

        [Header("Look")]
        [SerializeField] private Color _color = new Color(0.9f, 0.3f, 0.15f);
        [SerializeField] private Color _eyeColor = new Color(1f, 0.9f, 0.35f);
        [SerializeField] private Color _accentColor = new Color(0.4f, 1f, 0.9f);
        [Tooltip("Round 88p: the colour of its blow on a gun (the mark on the ground under the gun, the glow of its body over the wind-up, the sparks). Warm, as everything alien is: amber, acid green, hot red. Never teal or blue, which are the colony's.")]
        [ColorUsage(false)] [SerializeField] private Color _strikeColor = new Color(1f, 0.55f, 0.12f);
        [Tooltip("Round 88p: how its blow on a gun looks. Views read it, logic does not.")]
        [SerializeField] private StrikeStyle _strikeStyle;
        [Tooltip("Round 88r: what its attack is made of (lava, charge, acid, crystal, fire, ice, spores, grit, or teeth and claws): what flies from it and what it leaves on the thing it hit. Views read it, logic does not.")]
        [SerializeField] private StrikeTheme _strikeTheme;
        [SerializeField] private Color _bloodColor = new Color(0.6f, 1f, 0.3f);
        [SerializeField] [Min(0.1f)] private float _scale = 0.6f;
        [Tooltip("Half the width of its body across its heading, legs included (m); 0 estimates it from its scale. The spawner keeps the body this far inside the road's edge stones.")]
        [SerializeField] [Min(0f)] private float _bodyHalfWidth;
        [Tooltip("Its body lies on the ground (a slug's foot): where the road is narrower than the body the view narrows it to fit between the edge stones, so they never show through it.")]
        [SerializeField] private bool _groundBody;
        [SerializeField] private EnemyShape _shape;
        [SerializeField] private DeathStyle _deathStyle;
        [Tooltip("The imported (Blender) model this species wears, with its clips. Empty: the procedural body of its shape.")]
        [SerializeField] private ModelArtDefinition _art;

        [Header("Sound")]
        [Tooltip("Every sound this species makes. Empty: the generic generated sounds.")]
        [SerializeField] private CreatureVoice _voice;
        [SerializeField] [TextArea] private string _description = string.Empty;

        public string DisplayName => Loc.Get(_displayName);

        /// <summary>Which towers may shoot this creature: ground guns, air guns or both.</summary>
        public TargetLayers Layer => _layer;

        /// <summary>True for creatures that travel through the air: they take flight routes and pass over gates.</summary>
        public bool Flies => _flies;

        public float MaxHealth => _maxHealth;

        /// <summary>Hit points of the armour plates in front of the body; zero for soft creatures.</summary>
        public float Armor => _armor;

        public bool HasArmor => _armor > 0f;

        public float Speed => _speed;
        public int Reward => _reward;
        public int BaseDamage => _baseDamage;

        /// <summary>The element this creature is born from, or None. Element creatures come up out of nests.</summary>
        public Element Element => _element;

        /// <summary>What the body is made of, as the combat rules' family table reads it (CombatRules.FamilyFactor); None for most.</summary>
        public CreatureFamily Family => _family;

        /// <summary>Share of its maximum body it regrows a second once it has been left alone for <see cref="RegrowDelay"/>; zero for most.</summary>
        public float RegrowPerSecond => _regrowPerSecond;

        /// <summary>Seconds without a hit before its regrowth starts.</summary>
        public float RegrowDelay => _regrowDelay;

        /// <summary>Its hidden window (open, telegraph, hidden); <see cref="HiddenWindowSpec.Hides"/> is false for most.</summary>
        public HiddenWindowSpec Hidden => _hidden;

        /// <summary>How its pack shelters it from blasts; <see cref="HuddleSpec.Huddles"/> is false for most.</summary>
        public HuddleSpec Huddle => _huddle;

        /// <summary>How it mends the creatures beside it; <see cref="MendSpec.Mends"/> is false for most.</summary>
        public MendSpec Mend => _mend;

        /// <summary>The clear ice it is sealed in; <see cref="SealSpec.Seals"/> is false for most.</summary>
        public SealSpec Seal => _seal;

        /// <summary>Seconds its burning trail glows behind it (a view, it hurts nothing); zero for most.</summary>
        public float BurnTrailSeconds => _burnTrailSeconds;

        /// <summary>Width of the burning trail as a share of the Cinder Matriarch's.</summary>
        public float BurnTrailWidth => _burnTrailWidth;

        /// <summary>True for a creature lava neither stops nor hurts.</summary>
        public bool WadesLava => _wadesLava;

        /// <summary>The rule table this creature reads (its reach, and what a film is worth on it).</summary>
        public CombatRules Rules => _rules;

        /// <summary>How the attack looks; audio and views read it, logic does not.</summary>
        public AttackStyle AttackStyle => _attackStyle;

        /// <summary>Damage of a blow on a gun beside its way. Zero means this enemy leaves the guns alone.</summary>
        public float AttackDamage => _attackDamage;

        /// <summary>Damage per attack to a blockade that holds this enemy up. Only ground enemies meet blockades.</summary>
        public float BlockadeDamage => _blockadeDamage;
        public float AttackRange => _attackRange;

        /// <summary>
        /// How far its attack reaches to a structure that does not bar the road (a tower, a turret, a drone):
        /// its style's reach from the rule table, and never less than its own range. Gates, the base and the hero are met
        /// at <see cref="AttackRange"/> as before. A creature without rules (a fixture built in memory) keeps its own range.
        /// </summary>
        public float StructureReach
        {
            get
            {
                if (_reachStamp != CombatRules.Version + 1)
                {
                    float styled = _rules != null ? _rules.StructureReach(_attackStyle.ToString()) : 0f;
                    _structureReach = Mathf.Max(_attackRange, styled);
                    _reachStamp = CombatRules.Version + 1;
                }

                return _structureReach;
            }
        }
        public float AttackInterval => _attackInterval;

        /// <summary>How many times a flyer stops to hit a gate it passes. Zero means it flies straight on.</summary>
        public int GateStrikes => _gateStrikes;

        /// <summary>
        /// Round 88n (Remco: "when they attack the tower, that costs time, and at that moment they can't attack the
        /// base; now it all goes in one go"): the blows a flyer has for the guns beside its route, over its whole
        /// flight. It hovers at a gun in reach while it strikes, one gun at a time, and flies on when they are spent.
        /// Round 88o: a walker has them per stop, and one with attack damage and none written strikes once per stop, so
        /// no creature ever fires in passing.
        /// </summary>
        public int GunStrikes => _flies || _gunStrikes > 0 || _attackDamage <= 0f ? _gunStrikes : 1;

        /// <summary>Damage of one of a flyer's blows on a gun.</summary>
        public float GunDamage => _gunDamage > 0f ? _gunDamage : _attackDamage;

        /// <summary>Seconds between a flyer's blows on a gun.</summary>
        public float GunStrikeInterval => _gunStrikeInterval > 0f ? _gunStrikeInterval : _attackInterval;

        /// <summary>
        /// Seconds from the moment a creature stops at a gun (or has recovered from its last blow) until the next blow
        /// lands: the brace the player can read and react to. Never longer than the time between two blows.
        /// </summary>
        public float StrikeWindUp => Mathf.Min(GunStrikeInterval, _strikeWindUp > 0f ? _strikeWindUp : GunStrikeInterval * DefaultWindUpShare);

        // A creature without a wind-up of its own braces for half the time between its blows.
        private const float DefaultWindUpShare = 0.5f;

        /// <summary>Seconds between its blows on the base: the base has a tempo of its own, apart from the guns and the gates.</summary>
        public float BaseSiegeInterval => _baseSiegeInterval > 0f ? _baseSiegeInterval : _attackInterval;

        /// <summary>
        /// Round 88o: seconds a walker stands on after the last blow of a stop before it walks again, the rest of the
        /// time between two blows after the wind-up. A flyer has none: it flies on with the blow.
        /// </summary>
        public float StrikeRecovery => _flies ? 0f : GunStrikeInterval - StrikeWindUp;

        /// <summary>Round 88o: seconds one stop at a gun costs a walker (wind-up, its blows, the recovery); zero for a flyer or a creature that strikes no gun.</summary>
        public float StopSeconds => !_flies && GunStrikes > 0 && GunDamage > 0f ? GunStrikes * GunStrikeInterval : 0f;

        /// <summary>Round 88o: seconds a walker walks on after a stop before it may brace again.</summary>
        public float StrikeRest => _flies ? 0f : _strikeRest > 0f ? _strikeRest : StopSeconds * DefaultRestShare;

        // A walker without a rest of its own walks two and a half times as long as its stop took.
        private const float DefaultRestShare = 2.5f;

        /// <summary>
        /// Round 88o: the share of its walking pace a walker keeps along a stretch where a gun is always in its reach
        /// (it walks its rest, then stands for a stop); one for a flyer or a creature that strikes no gun.
        /// </summary>
        public float StrikingPace => StopSeconds > 0f ? StrikeRest / (StrikeRest + StopSeconds) : 1f;

        /// <summary>Seconds a flyer spends hovering at guns and at a gate on its way, if it lives to spend every blow: time under the guns that it is not at the base.</summary>
        public float StrikeSeconds => _flies ? GunStrikeSeconds + _gateStrikes * _attackInterval : 0f;

        /// <summary>Seconds a creature stands still to spend all its blows on guns: a wind-up, then a blow every interval.</summary>
        public float GunStrikeSeconds => _gunStrikes > 0 ? StrikeWindUp + (_gunStrikes - 1) * GunStrikeInterval : 0f;

        /// <summary>Degrees per second a flyer can turn; its route's corners are rounded to fit (FlightCurve).</summary>
        public float TurnRate => _turnRate;

        /// <summary>Degrees a flyer rolls into a turn at its full turn rate.</summary>
        public float BankDegrees => _bankDegrees;

        /// <summary>Seconds of walking between two rolls. Only rollers (a roll time above zero) use it.</summary>
        public float WalkSeconds => _walkSeconds;

        /// <summary>Seconds the creature stays curled up and rolling; zero for creatures that never roll.</summary>
        public float RollSeconds => _rollSeconds;

        /// <summary>How much faster the creature moves while it rolls.</summary>
        public float RollSpeedMultiplier => _rollSpeedMultiplier;

        public bool Rolls => _rollSeconds > 0f;

        /// <summary>Speed over a whole walk-and-roll cycle: the walking speed for a creature that never rolls.</summary>
        public float AverageSpeed => Rolls ? _speed * (_walkSeconds + _rollSeconds * _rollSpeedMultiplier) / (_walkSeconds + _rollSeconds) : _speed;

        /// <summary>How long each patch of the trail this creature leaves stays on the road; zero for no trail.</summary>
        public float TrailSeconds => _trailSeconds;

        /// <summary>Speed factor for creatures of other species that cross the trail.</summary>
        public float TrailHaste => _trailHaste;

        /// <summary>Damage per second the trail does to the hero and to gates that stand in it.</summary>
        public float TrailDamagePerSecond => _trailDamagePerSecond;

        public bool LeavesTrail => _trailSeconds > 0f;

        /// <summary>True for the slugs: no slime trail hurries it, its own species' or another's.</summary>
        public bool SlimeImmune => _slimeImmune;

        /// <summary>Seconds between two hit flinches; zero takes the shared default (<see cref="HitReaction"/>).</summary>
        public float HitCooldown => _hitCooldown;

        /// <summary>How long pack mates run faster after one of their kind dies nearby; zero for loners.</summary>
        public float RageSeconds => _rageSeconds;

        public float RageSpeedMultiplier => _rageSpeedMultiplier;

        /// <summary>How close a pack mate must be to a death to feel the rage.</summary>
        public float RageRadius => _rageRadius;

        public bool Rages => _rageSeconds > 0f;

        /// <summary>Bosses announce themselves and fall with more weight. Audio and effects read this, logic does not.</summary>
        public bool IsBoss => _isBoss;

        /// <summary>
        /// True for a creature a Decoy Beacon draws off the road (C2-F4): whatever walks and bites. A flyer passes over
        /// it, a boss is too set on the base to be fooled, and a creature without a bite would only stand there.
        /// </summary>
        public bool FollowsLures => !_flies && !_isBoss && _blockadeDamage > 0f;

        /// <summary>The special powers of a boss; empty for ordinary enemies.</summary>
        public BossAbilityDefinition[] Abilities => _abilities;

        /// <summary>The continent boss data, or null for every other creature.</summary>
        public BossDefinition Boss => _boss;

        /// <summary>
        /// What healing is worth on this creature while a film is on it (S5 3.4): a continent boss's own factor
        /// (<see cref="BossDefinition.ConditionHealFactorOr"/>), else this creature's own, else the rules' value handed in.
        /// </summary>
        public float ConditionHealFactorOr(float rulesValue) =>
            _boss != null ? _boss.ConditionHealFactorOr(rulesValue) : BossDefinition.HealFactorOr(_conditionHealFactor, rulesValue);

        /// <summary>What a film's damage is worth on this creature (round PT2): the combat rules' factor on a boss, in full on every other.</summary>
        public float FilmDamageFactor
        {
            get
            {
                if (!IsBoss)
                {
                    return 1f;
                }

                CombatRules rules = Rules;
                return rules != null ? rules.BossFilmDamageFactor : CombatRules.DefaultBossFilmDamageFactor;
            }
        }

        /// <summary>The raw field, for the balance model (BalanceLedger): below zero is "the rules' value".</summary>
        public float OwnConditionHealFactor => _boss != null ? _boss.ConditionHealFactorOr(BossDefinition.RulesHealFactor) : _conditionHealFactor;

        public Color Color => _color;
        public Color EyeColor => _eyeColor;

        /// <summary>The second glow of the creature: plates, blades, bolts and veins. Views read it, logic does not.</summary>
        public Color AccentColor => _accentColor;

        /// <summary>The colour of its blow on a gun: warm, never the colony's teal or blue. Views read it, logic does not.</summary>
        public Color StrikeColor => _strikeColor;

        /// <summary>How its blow on a gun looks. Views read it, logic does not.</summary>
        public StrikeStyle StrikeStyle => _strikeStyle;

        /// <summary>What its attack is made of (round 88r). Views read it, logic does not.</summary>
        public StrikeTheme StrikeTheme => _strikeTheme;

        /// <summary>True for a creature that can hurt anything the colony built: a gate or the base, a gun, or through a boss power.</summary>
        public bool Attacks
        {
            get
            {
                if (_blockadeDamage > 0f || _attackDamage > 0f || _gunDamage > 0f)
                {
                    return true;
                }

                for (int i = 0; i < _abilities.Length; i++)
                {
                    if (_abilities[i] != null && _abilities[i].HurtsStructures)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        // The hues between green-cyan and violet are the colony's (towers, drones, Spencer).
        private const float CoolHueFrom = 0.42f;
        private const float CoolHueTo = 0.78f;
        private const float GreySaturation = 0.25f;

        /// <summary>True for a colour the aliens may strike in: saturated, and not in the colony's cool hues.</summary>
        public static bool IsAlienWarm(Color colour)
        {
            Color.RGBToHSV(colour, out float hue, out float saturation, out _);
            return saturation >= GreySaturation && (hue < CoolHueFrom || hue > CoolHueTo);
        }

        /// <summary>What the creature bleeds: venom, goo, sparks. Views read it, logic does not.</summary>
        public Color BloodColor => _bloodColor;
        public float Scale => _scale;

        /// <summary>Half its body width across its heading in metres, or 0 when only its scale says.</summary>
        public float BodyHalfWidth => _bodyHalfWidth;

        /// <summary>True when its body lies on the ground (fitted between the edge stones, never under them).</summary>
        public bool GroundBody => _groundBody;

        /// <summary>The procedural creature this enemy wears, or None for the placeholder.</summary>
        public EnemyShape Shape => _shape;

        public DeathStyle DeathStyle => _deathStyle;

        /// <summary>The imported, animated model of this species, or null for the procedural body.</summary>
        public ModelArtDefinition Art => _art;

        /// <summary>The sounds of this species, or null for the generic ones.</summary>
        public CreatureVoice Voice => _voice;

        /// <summary>What the codex says about this creature: its habit and how to answer it.</summary>
        public string Description => Loc.Get(_description);

        private void OnValidate()
        {
            _reachStamp = 0;
            if (_layer == 0)
            {
                Debug.LogWarning($"EnemyDefinition '{name}' can be hit by nothing: set Ground, Air or both.", this);
            }

            if (_flies && (_layer & TargetLayers.Air) == 0)
            {
                Debug.LogWarning($"EnemyDefinition '{name}' flies but air defence cannot hit it.", this);
            }

            string sceneProblem = _boss != null && _art != null ? _boss.Scene.Problem(_art, _scale * _art.Scale) : null;
            if (sceneProblem != null)
            {
                Debug.LogWarning($"EnemyDefinition '{name}' gets no scene for a rise: {sceneProblem}.", this);
            }

            string healProblem = BossDefinition.HealFactorProblem(_conditionHealFactor);
            if (healProblem != null)
            {
                Debug.LogWarning($"EnemyDefinition '{name}': {healProblem}", this);
            }

            if (_regrowPerSecond <= 0f && _regrowDelay > 0f)
            {
                Debug.LogWarning($"EnemyDefinition '{name}' has a regrowth delay but regrows nothing.", this);
            }

            if (_huddle.Huddles != (_huddle.Mates > 0 || _huddle.Radius > 0f || _huddle.BlastShare > 0f))
            {
                Debug.LogWarning($"EnemyDefinition '{name}' has a huddle that never forms: it needs a radius and a number of mates.", this);
            }

            if (!_mend.Mends && (_mend.Radius > 0f || _mend.Threads > 0 || _mend.SharePerSecond > 0f))
            {
                Debug.LogWarning($"EnemyDefinition '{name}' has threads that mend nothing: they need a reach, a number, a share a second and a life share.", this);
            }

            if (!_seal.Seals && _seal.ChillFactor > 1f)
            {
                Debug.LogWarning($"EnemyDefinition '{name}' has sealed ice that stops nothing: its damage share must lie between 0 and 1.", this);
            }

            if (!_hidden.Hides && (_hidden.OpenSeconds > 0f || _hidden.WarnSeconds > 0f))
            {
                Debug.LogWarning($"EnemyDefinition '{name}' has a hidden window that never hides: set its hidden seconds.", this);
            }

            if (_hidden.Hides && _hidden.OpenSeconds <= 0f)
            {
                Debug.LogWarning($"EnemyDefinition '{name}' hides but is never in the open: no gun could ever aim at it.", this);
            }

            if (_rollSeconds > 0f && _walkSeconds <= 0f)
            {
                Debug.LogWarning($"EnemyDefinition '{name}' rolls but never walks: set a walk time.", this);
            }

            if (!IsAlienWarm(_strikeColor))
            {
                Debug.LogWarning($"EnemyDefinition '{name}' strikes in a cool or grey colour: teal and blue are the colony's.", this);
            }
        }
    }
}
