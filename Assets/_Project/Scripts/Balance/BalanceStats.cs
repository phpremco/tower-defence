using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>Who a creature can be hit by, and what a gun can hit. Same bits as <c>Game.Core.TargetLayers</c>.</summary>
    public static class Layer
    {
        public const int Ground = 1;
        public const int Air = 2;

        public static bool Has(int mask, int layer) => (mask & layer) != 0;

        /// <summary>
        /// True when a weapon aimed at <paramref name="mask"/> can hit a creature on <paramref name="layer"/>: they share a
        /// layer. The game's own rule (Game.Core.TargetLayersExtensions.CanHit; this assembly cannot reference it, a test
        /// holds the two to each other): a creature on both layers (the Wisp) is a target of every gun, the air-only Flak
        /// included (round 88a). Every place of the model that asks "does this gun reach that creature" asks here.
        /// </summary>
        public static bool CanHit(int mask, int layer) => (mask & layer) != 0;
    }

    /// <summary>The numbers of one creature that matter for balance.</summary>
    public sealed class EnemyStats
    {
        public string Id = string.Empty;
        public int Layer = Balance.Layer.Ground;
        public bool Flies;
        public float Health = 1f;
        /// <summary>The armour pool in front of the body (round 24): a weapon works on it at its <see cref="TowerStats.ArmourFactor"/> before the body is hurt.</summary>
        public float Armor;
        public float Speed = 1f;

        /// <summary>
        /// What the body is made of, as the number of its <c>CreatureFamily</c> (0 = none). Only a plan that reads the
        /// combat rules' family table uses it (<see cref="LevelInput.ReadsFamilies"/>); the wave ledger does not.
        /// </summary>
        public int Family;

        /// <summary>
        /// The element the creature is born from, as the number of its <c>Element</c> (0 = none): which nests a drawn
        /// creature may come up from (Game.Levels.NestAssignment). Only a map with sinkholes reads it
        /// (<see cref="LevelGeometry.KnowsNests"/>).
        /// </summary>
        public int Element;

        /// <summary>
        /// Speed while the defence hits it, when that differs from the walk (0 = <see cref="Speed"/>): a pack that rages at
        /// every death around it crosses the towers' reach that much faster.
        /// </summary>
        public float FightSpeed;

        public float InRangeSpeed => FightSpeed > 0f ? FightSpeed : Speed;
        public int Reward;
        public int BaseDamage = 1;
        public float AttackDamage;
        public float AttackInterval = 1f;
        public float BlockadeDamage;

        /// <summary>Round 88n, a flyer: seconds between its blows on the base (0 = <see cref="AttackInterval"/>), and the seconds it hovers to strike guns and a gate on its way.</summary>
        public float BaseSiegeInterval;
        public float StrikeSeconds;
        public bool IsBoss;

        /// <summary>
        /// Seconds of the whole defence's firepower a continent boss's mechanic takes away over one fight (hidden under the
        /// ground, a thrown tower silent), from its boss data; zero for every other creature.
        /// </summary>
        public float MechanicLossSeconds;

        /// <summary>True for a continent boss: its health takes the difficulty's boss share (<see cref="DifficultyStats.BossHealth"/>).</summary>
        public bool IsContinentBoss;

        /// <summary>A continent boss's own health factor per difficulty id, on top of the boss share (BossDefinition.HealthOn); none listed is 1.</summary>
        public Dictionary<string, float> DifficultyHealth;

        /// <summary>Its own health factor on a difficulty, or 1.</summary>
        public float HealthOn(string difficulty) => DifficultyHealth != null && DifficultyHealth.TryGetValue(difficulty, out float factor) ? factor : 1f;

        /// <summary>
        /// A boss's timed powers for the ledger (round 29): the share of its fight a ward seals it (no hit lands, the field fires
        /// at nothing), and the escorts it sends out of its body per second of the fight: their count, body health and armour
        /// each, speed and gate strike. They walk the rest of the boss's road, so they join the stream from mid-road.
        /// </summary>
        public float WardShare;
        public float SummonsPerSecond;
        public float SummonHealth;
        public float SummonArmor;
        public float SummonSpeed = 1f;
        public float SummonBlockadeDamage;
        public float SummonAttackInterval = 1f;

        /// <summary>
        /// Round 88b: true for a level boss whose Spawn power runs under the escort rule. Its Summon numbers describe the
        /// escort creature; how many come follows from the difficulty's escort worth and the boss's bar, not from a rate.
        /// </summary>
        public bool RuledEscort;

        /// <summary>
        /// Share of its maximum body it regrows a second once left alone for <see cref="RegrowDelay"/> (S5 3.3,
        /// EnemyDefinition.RegrowPerSecond); zero for most. The ledger reads it through <see cref="ConditionRule.BodyFactor"/>.
        /// </summary>
        public float RegrowPerSecond;
        public float RegrowDelay;

        /// <summary>
        /// Armour a boss grows back a second while its plate is damaged (its Regrow powers: armour per pulse over the
        /// pulse's interval); zero for every creature without one. The ledger counts it over the boss's walk, at most
        /// one plate again (<see cref="WaveLoad"/>), and not at all under a film when the level sells the counter.
        /// </summary>
        public float ArmourRegrowPerSecond;

        /// <summary>
        /// Share of its walk it is hidden from every gun's aim (C2, EnemyDefinition.Hidden: hidden seconds over the
        /// whole cycle), and the share of a blast that still reaches it then; zero for most. The ledger prices it as
        /// lost fire time through <see cref="HiddenRule"/>.
        /// </summary>
        public float HiddenShare;
        public float HiddenBlastShare;

        /// <summary>
        /// How its pack shelters it from blasts (C3, EnemyDefinition.Huddle): the others of its kind it needs, the cells
        /// they must be within, and the share of a blast that then lands; no mates for most. Priced by <see cref="HuddleRule"/>.
        /// </summary>
        public int HuddleMates;
        public float HuddleRadius;
        public float HuddleBlastShare = 1f;

        /// <summary>
        /// Its threads (C3, EnemyDefinition.Mend): the cells they reach, how many it holds, the most a creature gets back from
        /// them in its life and the most the weaver gets itself, as shares of a body; no threads for most. Priced by
        /// <see cref="MendRule"/>.
        /// </summary>
        public float MendRadius;
        public int MendThreads;
        public float MendSharePerSecond;
        public float MendLifeShare;
        public float MendSelfLifeShare;

        /// <summary>Share of every hit that comes through its clear ice (C3-F7, EnemyDefinition.Seal); one for most. Priced by <see cref="SealRule"/>.</summary>
        public float SealShare = 1f;

        public bool IsSealed => SealShare > 0f && SealShare < 1f;

        public bool Huddles => HuddleMates > 0 && HuddleRadius > 0f;

        /// <summary>
        /// What its own healing is worth while a film is on it (EnemyDefinition / BossDefinition.ConditionHealFactor);
        /// below zero takes <see cref="BalanceRules.ConditionedHealFactor"/>.
        /// </summary>
        public float ConditionHealFactor = -1f;

        /// <summary>The heal factor under a film the model reads for this creature: its own, or the rules'.</summary>
        public float HealFactorUnderFilm(BalanceRules rules) => ConditionHealFactor < 0f ? rules.ConditionedHealFactor : System.Math.Min(1f, ConditionHealFactor);

        /// <summary>Health plus armour: what a heavy weapon (armour factor one) must deal to kill it; light fire pays more for the armour (<see cref="ArmourMix"/>).</summary>
        public float EffectiveHealth => Health + Armor;

        /// <summary>The same creature to change on its own (a raider with a share of its boss's bar, <see cref="BossRaidFacts"/>); its tables stay shared.</summary>
        public EnemyStats Copy() => (EnemyStats)MemberwiseClone();
    }

    /// <summary>One upgrade level of a tower.</summary>
    public struct TowerLevelStats
    {
        public int Cost;
        public float Damage;
        public float Range;
        public float Interval;
        public float Slow;

        /// <summary>Health the level adds to the structure (a gate's upgrade, TowerLevel.HealthBonus); zero for a gun.</summary>
        public float HealthBonus;

        /// <summary>
        /// Most creatures one blast hurts at this level (TowerDefinition.SplashTargetsAt, already resolved against the tower's
        /// own cap); zero takes the tower's cap, then the rules' (Ledger.SplashCap).
        /// </summary>
        public int SplashTargets;

        /// <summary>
        /// The film a hit leaves at this level (S5 3.4, TowerLevel.Condition*): share of the maximum body a second, its
        /// seconds and its ceiling in damage a second; zero for every tower but the sprayer. Set after construction.
        /// </summary>
        public float ConditionShare;
        public float ConditionSeconds;
        public float ConditionCap;

        /// <summary>Creatures a hit jumps on to at this level (C3-F3, TowerLevel.Jumps); zero for every gun that is no merged gun. Set after construction.</summary>
        public int Jumps;

        public TowerLevelStats(int cost, float damage, float range, float interval, float slow = 0f, float healthBonus = 0f, int splashTargets = 0)
        {
            Cost = cost;
            Damage = damage;
            Range = range;
            Interval = interval;
            Slow = slow;
            HealthBonus = healthBonus;
            SplashTargets = splashTargets;
            ConditionShare = 0f;
            ConditionSeconds = 0f;
            ConditionCap = 0f;
            Jumps = 0;
        }

        public float Dps => Interval > 0f ? Damage / Interval : 0f;
    }

    /// <summary>The numbers of one tower that matter for balance.</summary>
    public sealed class TowerStats
    {
        public string Id = string.Empty;
        public int Targets = Layer.Ground;
        public float Splash;

        /// <summary>True when its splash is a blast (DamageRule.Blast), which a huddled pack shelters from; false for a chain and for a single shot.</summary>
        public bool IsBlast;

        /// <summary>Share of the damage that lands on ground and on air-only creatures (a gun that also aims up may hit softer there).</summary>
        public float GroundFactor = 1f;
        public float AirFactor = 1f;

        /// <summary>Share of a hit that works on a creature's armour while it has any (TowerDefinition.ArmourFactor): one strips it point for point, light fire sits well under one, <see cref="ArmourMix.Bypass"/> for a slug that ignores the pool (S5).</summary>
        public float ArmourFactor = 1f;

        /// <summary>
        /// Absolute in-play efficiency of the ledger's capacity for this tower (realised damage over the paper capacity at one),
        /// fitted on replayed plans and kept on the BalanceCalibration asset, never on the tower (round 22).
        /// </summary>
        public float Efficiency = 1f;

        /// <summary>
        /// What a hit of this tower is multiplied by on a creature family, by the family's number (the combat rules'
        /// family table: a beam on an energy body); null for a tower whose damage type has no row.
        /// </summary>
        public float[] FamilyFactors;

        /// <summary>The factor on one family; one for a family the tower's damage type has no row for.</summary>
        public float FamilyFactor(int family) => FamilyFactors != null && family >= 0 && family < FamilyFactors.Length ? FamilyFactors[family] : 1f;

        /// <summary>
        /// Most creatures one blast of a splash gun hurts at a level that names no cap of its own (TowerLevelStats.SplashTargets);
        /// zero takes the rules' cap. Read both through Ledger.SplashCap.
        /// </summary>
        public int SplashTargets;

        /// <summary>Share of everything spent on the tower a sale gives back (TowerDefinition.SellRefundFraction).</summary>
        public float SellRefund = 0.7f;
        public bool IsSupport;
        public bool BlocksGround;
        public bool IsBaseDefence;
        public float SupportRateBonus;

        /// <summary>True for a gun whose hits chill: one half of Thermal Shock (<see cref="SealRule"/>).</summary>
        public bool Chills;

        /// <summary>The shot's own effect (C3-F3, read by <see cref="ShotEffectRule"/>): what a hit on a chilled creature is multiplied by and how long the gun's own hit chills, how far a hit jumps on and the share each jump keeps.</summary>
        public float ChilledFactor = 1f;
        public float ChillSeconds;
        public float JumpRadius;
        public float JumpShare;
        public TowerLevelStats[] Levels = new TowerLevelStats[0];

        /// <summary>True for a gun that aims up and nowhere else (the Flak Turret, the Storm Flak).</summary>
        public bool AimsUpOnly => Balance.Layer.Has(Targets, Balance.Layer.Air) && !Balance.Layer.Has(Targets, Balance.Layer.Ground);

        /// <summary>True for a gun that only a combination gives (C3-F10): nobody can buy it, a <see cref="PlanStep.Merge"/> step makes it.</summary>
        public bool Merged;

        /// <summary>The same gun as a combination's result in a level's input.</summary>
        public TowerStats AsMerged(float efficiency)
        {
            var copy = (TowerStats)MemberwiseClone();
            copy.Merged = true;
            copy.Efficiency = efficiency;
            return copy;
        }

        /// <summary>A gun the player builds: not a support mast, not a gate, not the base's own turret.</summary>
        public bool IsGun => !Merged && !IsSupport && !BlocksGround && !IsBaseDefence && Levels.Length > 0;

        /// <summary>
        /// Seconds the film of this gun's first level lasts, zero for a gun that lays none (every gun but the Acid
        /// Sprayer). The first level: what a player who has just bought the counter owns.
        /// </summary>
        public float FilmSeconds => IsGun && Levels[0].ConditionShare > 0f ? Levels[0].ConditionSeconds : 0f;
    }

    /// <summary>The commander: the blade at a gate and the blaster for whatever is out of reach.</summary>
    public sealed class HeroStats
    {
        public float BladeDamage;
        public float BladeInterval = 1f;
        public float GunDamage;

        /// <summary>How the blade and the blaster work on armour (HeroWeaponDefinition.ArmourFactor): the blade is heavy, the blaster light.</summary>
        public float BladeArmourFactor = 1f;
        public float GunArmourFactor = 1f;

        /// <summary>How the blaster works on armour with the perks he owns (Armor Piercing); its own factor without one.</summary>
        public float GunArmourWith(ICollection<string> ownedPerks)
        {
            float factor = GunArmourFactor;
            foreach (HeroPerkStats perk in Perks)
            {
                if (ownedPerks != null && perk.RangedArmourShare > factor && ownedPerks.Contains(perk.Id))
                {
                    factor = perk.RangedArmourShare;
                }
            }

            return factor;
        }

        /// <summary>Share of a blaster shot that lands on a creature in the air (the combat rules' air share of its damage type, round 67).</summary>
        public float GunAirFactor = 1f;

        /// <summary>The shockwave (round 24): damage to everything within reach every cooldown, as the bot and a player use it in a crowd or on a boss; zero without the ability.</summary>
        public float PulseDamage;
        public float PulseCooldown = 20f;
        public float PulseArmourFactor = 1f;

        /// <summary>
        /// The Charged Slash (C2-F5, priced in batch C2-L2): the perk that puts a charged cut on the held shockwave button,
        /// the cut's damage, the seconds between two cuts (its cooldown, the hold and the charge) and how it works on
        /// armour. An empty perk id is a hero without it.
        /// </summary>
        public string SlashPerkId = string.Empty;
        public float SlashDamage;
        public float SlashPeriod = 20f;
        public float SlashArmourFactor = 1f;

        /// <summary>Seconds of every period the blade is still while the cut is held and charged.</summary>
        public float SlashBusySeconds;

        /// <summary>True when the hero's data has the Charged Slash and its perk is among the owned ones.</summary>
        public bool HasSlash(ICollection<string> ownedPerks) =>
            SlashPerkId.Length > 0 && SlashPeriod > 0f && SlashDamage > 0f && ownedPerks != null && ownedPerks.Contains(SlashPerkId);

        /// <summary>
        /// The Charged Slash spread over its period, on this many creatures: the full charged cut, as a player who owns it
        /// uses it at a gate (the crowd the pulse is counted on); like the pulse it takes no permanent hero boost. Zero
        /// without the perk.
        /// </summary>
        public float SlashDps(ICollection<string> ownedPerks, float targets) =>
            HasSlash(ownedPerks) && targets > 0f ? SlashDamage * targets / SlashPeriod : 0f;

        /// <summary>The share of the time the blade swings: all of it without the Charged Slash, else what the hold and the charge leave.</summary>
        public float BladeShare(ICollection<string> ownedPerks) =>
            HasSlash(ownedPerks) ? System.Math.Max(0f, 1f - SlashBusySeconds / SlashPeriod) : 1f;

        /// <summary>Hit points a second he regains after the delay without a hit (HeroDefinition, round 24); zero never heals.</summary>
        public float RegenPerSecond;
        public float RegenDelaySeconds = 4f;

        /// <summary>Seconds between two shots of the blaster, without its reload.</summary>
        public float GunInterval = 1f;

        /// <summary>Shots before the blaster reloads; zero means it never does.</summary>
        public int Magazine;
        public float ReloadSeconds;

        /// <summary>The hero in a siege (round 22c): his health against the guard share of the hits on the gate he guards, and the seconds he is down after a fall.</summary>
        public float MaxHealth = 200f;
        public float GuardShare = 0.4f;
        public float ReviveSeconds = 120f;

        /// <summary>
        /// A hero on foot blocks the road in front of his gate (HeroTarget.BlocksGround, round 26): the creatures that reach him bite
        /// him, not the gate, so while he stands the whole hammer of the attackers lands on him; a flying hero only absorbs his
        /// <see cref="GuardShare"/> of the hits on the gate. (Round 27 tried a two-biter share with the gate taking the rest: the
        /// verdicts fell from 79 % to 77 % and the ranking from 0.77 to 0.73, so the whole hammer stays.)
        /// </summary>
        public bool Blocks;

        public float HammerShare => Blocks ? 1f : GuardShare;

        /// <summary>The perks the hero can earn that change the blaster.</summary>
        public List<HeroPerkStats> Perks = new List<HeroPerkStats>();

        /// <summary>Field Repair (S5 3.7), when the hero's data has it: the perk that brings it and its numbers; null without.</summary>
        public FieldRepairStats FieldRepair;

        /// <summary>Seconds per shot over a whole magazine and its reload, with the owned perks applied.</summary>
        public float EffectiveGunInterval(ICollection<string> ownedPerks)
        {
            float interval = GunInterval;
            float reload = ReloadSeconds;
            foreach (HeroPerkStats perk in Perks)
            {
                if (ownedPerks != null && ownedPerks.Contains(perk.Id))
                {
                    interval *= perk.IntervalMultiplier;
                    reload *= perk.ReloadMultiplier;
                }
            }

            return Magazine > 0 ? (Magazine * interval + reload) / Magazine : interval;
        }

        /// <summary>
        /// What one cut of the blade is worth in single blows with the owned perks, in a crowd of this many creatures at
        /// his gate: one, plus the share of every further creature a widened blade (Wide Slash) goes through, plus the share of
        /// those its charge then jumps to (Arc Blade). One against a creature alone, whatever he owns.
        /// </summary>
        public float BladeBodies(ICollection<string> ownedPerks, float crowd)
        {
            float bodies = 1f;
            float cut = 1f;
            foreach (HeroPerkStats perk in Perks)
            {
                if (ownedPerks != null && ownedPerks.Contains(perk.Id) && perk.MeleeTargets > 1)
                {
                    float others = System.Math.Max(0f, System.Math.Min(perk.MeleeTargets - 1, crowd - 1f));
                    bodies = System.Math.Max(bodies, 1f + others * perk.ExtraTargetShare);
                    cut = System.Math.Max(cut, 1f + others);
                }
            }

            float arcs = 0f;
            foreach (HeroPerkStats perk in Perks)
            {
                if (ownedPerks != null && perk.ArcTargets > 0 && ownedPerks.Contains(perk.Id))
                {
                    arcs = System.Math.Max(arcs, System.Math.Max(0f, System.Math.Min(perk.ArcTargets, crowd - cut)) * perk.ArcShare);
                }
            }

            return bodies + arcs;
        }

        /// <summary>
        /// What one pistol shot is worth in single shots with the owned perks, in a crowd of this many creatures: one, plus
        /// the share of every further creature a shot that passes through (Crysium Rounds) hits. As the blade, the crowd
        /// at his gate stands in for the file behind the creature he aims at. One against a creature alone.
        /// </summary>
        public float GunBodies(ICollection<string> ownedPerks, float crowd)
        {
            float bodies = 1f;
            foreach (HeroPerkStats perk in Perks)
            {
                if (ownedPerks != null && ownedPerks.Contains(perk.Id) && perk.RangedTargets > 1)
                {
                    float others = System.Math.Max(0f, System.Math.Min(perk.RangedTargets - 1, crowd - 1f));
                    bodies = System.Math.Max(bodies, 1f + others * perk.RangedExtraShare);
                }
            }

            return bodies;
        }
    }

    /// <summary>A difficulty profile: how it scales the waves and how it pays.</summary>
    public sealed class DifficultyStats
    {
        public string Id = string.Empty;
        public int Index;
        public float Health = 1f;
        public float Count = 1f;
        public float Interval = 1f;
        public float Research = 1f;
        public float Power;
        public float StructureDamage = 1f;

        /// <summary>In-level income (kill bounties and harvested ore) as a share of what the creatures and mines pay.</summary>
        public float Income = 1f;

        /// <summary>Starting money as a share of the level's own.</summary>
        public float StartMoney = 1f;

        /// <summary>Extra health share of a continent boss on this difficulty, over the plain creatures' <see cref="Health"/>.</summary>
        public float BossHealth = 1f;

        /// <summary>Share of a continent boss's escort call released on this difficulty (round 30).</summary>
        public float BossEscort = 1f;

        /// <summary>
        /// Round 88b: the brood a level boss sends over an unhindered walk from spawn to the base, as a share of the boss's
        /// bar as spawned (<see cref="BalanceRules.EscortStartWeight"/>). Zero: level bosses send no ruled escort.
        /// </summary>
        public float EscortWorth;

        /// <summary>Round 88p: the health factor of a plated creature that is no boss (<see cref="BalanceRules.PlatedHealth"/>).</summary>
        public float PlatedHealth = 1f;

        /// <summary>Round 88t: the drone energy a level starts with, gains per second and per wave out, and its cap (DifficultyProfile).</summary>
        public int DroneEnergyStart;
        public float DroneEnergyPerSecond;
        public int DroneEnergyPerWave;
        public int DroneEnergyCap;

        /// <summary>The same difficulty with another creature health (a run at a health multiple).</summary>
        public DifficultyStats WithHealth(float health)
        {
            var copy = (DifficultyStats)MemberwiseClone();
            copy.Health = health;
            return copy;
        }

        /// <summary>That factor for one creature: a plated walker or flyer of a wave takes it, a boss and bare flesh do not.</summary>
        public float PlatedFor(EnemyStats enemy) => !enemy.IsBoss && enemy.Armor > 0f ? PlatedHealth : 1f;

        /// <summary>The health factor of one creature beyond <see cref="Health"/>: the boss share times its own factor here for a continent boss, else one.</summary>
        public float ShareFor(EnemyStats enemy) => enemy.IsContinentBoss ? BossHealth * enemy.HealthOn(Id) : 1f;
    }

    /// <summary>A permanent upgrade bought with research or power between levels.</summary>
    public sealed class UpgradeStats
    {
        public string Id = string.Empty;
        public UpgradeKind Kind;
        public string TowerId = string.Empty;
        public bool PaidInPower;
        public float BonusPerLevel;
        public int[] Costs = new int[0];

        /// <summary>The continent whose research or power pays for this upgrade; -1 for a dormant upgrade outside every budget.</summary>
        public int Continent = -1;

        public int TotalCost
        {
            get
            {
                int sum = 0;
                foreach (int cost in Costs)
                {
                    sum += cost;
                }

                return sum;
            }
        }
    }

    /// <summary>What a permanent upgrade improves, as far as the balance model is concerned.</summary>
    public enum UpgradeKind
    {
        Other = 0,
        TowerDamage = 1,
        TowerRange = 2,
        TowerFireRate = 3,
        HeroDamage = 4,
        GateHealth = 5,
        BaseHealth = 6,
        BaseWeapon = 7,

        /// <summary>
        /// The hero's companion drone and armour (round 66). The model's hero neither mends faster nor takes less, so its
        /// shopper leaves them on the shelf: a player who buys them trades tower upgrades for a sturdier hero.
        /// </summary>
        HeroGear = 8,
    }

    /// <summary>One run of identical creatures inside a wave, as the game stores it.</summary>
    public struct GroupSpec
    {
        public EnemyStats Enemy;
        public int Count;
        public int Path;
        public int Source;
        public float Interval;
        public float Delay;
        public float Stagger;

        /// <summary>The authored nest of a nest group, counted from 1 in the level's nests; 0 = drawn (Game.Levels.SpawnGroup.Nest).</summary>
        public int Nest;
    }

    /// <summary>One wave as the game stores it.</summary>
    public sealed class WaveSpec
    {
        public readonly List<GroupSpec> Groups = new List<GroupSpec>();

        /// <summary>The wave's number in its level, from 1; 0 = not known (every sinkhole then counts as open).</summary>
        public int Number;
        public float StartDelay = 8f;
        public float HealthMultiplier = 1f;

        /// <summary>
        /// The health of the wave's bosses on top of <see cref="HealthMultiplier"/> (round 64). One multiplier for the whole
        /// wave made a boss as feeble as the crowd it walked in with: where the cap trimmed a crowded boss wave to a third, the
        /// boss came out at a third of its book health and fell to two guns. The calibration gives a level's boss a floor and
        /// sizes it against the player's firepower (<see cref="BalanceRules.BossOverRegular"/>).
        /// </summary>
        public float BossHealthScale = 1f;

        /// <summary>
        /// S5 M6c: the multiplier a continent boss in this wave walks in with, in place of <see cref="HealthMultiplier"/>
        /// (WaveScriptSpec.FinaleBossHealth); zero leaves it on the wave's.
        /// </summary>
        public float ContinentBossHealth;

        /// <summary>S5 M8g: the share of their bounties the creatures of this wave pay (<see cref="WaveBounty"/>).</summary>
        public float BountyShare = WaveBounty.Full;

        /// <summary>What a continent boss's health is multiplied by in this wave, relative to the wave's own multiplier.</summary>
        public float ContinentBossOverWave => ContinentBossHealth > 0f && HealthMultiplier > 0f ? ContinentBossHealth / HealthMultiplier : 1f;

        /// <summary>
        /// True for a wave whose plated troops have grown past their grace window (round 68, WaveComposer.GrowthOn): the wave
        /// that asks for the counter tower. It aims above the level's curve by its growth, so the mean of the plain waves
        /// (BalanceChecks.PlainMean) leaves it out, as it leaves a boss wave out; the cap with the hero still holds it.
        /// </summary>
        public bool CounterCheck;

        /// <summary>
        /// True for an air raid of the script (round 80b). A raid aims below the level's curve and is capped at the sky guns the
        /// player holds (BalanceRules.RaidsCappedAtHeldGuns), so the mean of the plain waves (BalanceChecks.PlainMean) leaves
        /// it out: the human calibration never answers a softer raid with tougher ground waves.
        /// </summary>
        public bool AirRaid;

        /// <summary>
        /// How the wave grammar laid the wave out (round 79): the front pattern, the clusters it was cut into and the surprise
        /// it carries. For the reports and the tests; the game reads the groups.
        /// </summary>
        public WavePattern Pattern;
        public int Beats = 1;
        public SurpriseKind Surprise;

        /// <summary>The main roads the wave's front walks in on (round 82, <see cref="WaveGrammar.RoadsOn"/>).</summary>
        public MainRoads Roads = MainRoads.First;

        /// <summary>
        /// Round 88m: the ground path the wave leans on (<see cref="WaveGrammar.LeanOn"/>), -1 for a wave dealt evenly,
        /// and the share of its walkers that path was dealt. The game stores the path so the HUD can say it before the wave.
        /// </summary>
        public int LeanPath = -1;
        public float LeanShare = WaveLean.Even;

        /// <summary>The same wave with a group list of its own.</summary>
        public WaveSpec Copy()
        {
            var copy = new WaveSpec
            {
                Number = Number,
                StartDelay = StartDelay,
                HealthMultiplier = HealthMultiplier,
                BossHealthScale = BossHealthScale,
                ContinentBossHealth = ContinentBossHealth,
                BountyShare = BountyShare,
                CounterCheck = CounterCheck,
                AirRaid = AirRaid,
                Pattern = Pattern,
                Beats = Beats,
                Surprise = Surprise,
                Roads = Roads,
                LeanPath = LeanPath,
                LeanShare = LeanShare,
            };
            copy.Groups.AddRange(Groups);
            return copy;
        }
    }
}

namespace Game.Balance
{
    /// <summary>What a path object does, as far as the plan model is concerned.</summary>
    public enum GadgetKind
    {
        Other = 0,
        Mine = 1,
        SlowField = 2,

        /// <summary>The Decoy Beacon (C2-F4): a stall beside the road, priced by <see cref="DecoyRule"/>.</summary>
        Decoy = 3,
    }

    /// <summary>A gadget the player lays on the road: its price and its one-wave effect.</summary>
    public sealed class GadgetStats
    {
        public string Id = string.Empty;
        public GadgetKind Kind;
        public int Cost;
        public float Damage;
        public float Radius;

        /// <summary>Speed share creatures in a slow field are held to (1 = no slow).</summary>
        public float SlowFactor = 1f;

        /// <summary>Seconds it stays on the road once laid (PathObjectDefinition.Lifetime); zero stays until it is used up.</summary>
        public float Lifetime;

        /// <summary>True for one that burns what it rolls over (PathObjectDefinition.Burns): the other half of Thermal Shock.</summary>
        public bool Burns;

        /// <summary>Hit points of a decoy (PathObjectDefinition.Health); zero for every other gadget.</summary>
        public float Health;
    }

    /// <summary>What a drone does, as far as the plan model is concerned.</summary>
    public enum DroneRole
    {
        Other = 0,
        Harvest = 1,
        Repair = 2,
        Attack = 3,
    }

    /// <summary>A drone the level offers: its price and, for an attack drone, its fire.</summary>
    public sealed class DroneStats
    {
        public string Id = string.Empty;
        public DroneRole Role;

        /// <summary>The drone's worth in money on the sheets (role matrix); nobody pays it since round 88t.</summary>
        public int Cost;

        /// <summary>Round 88t: what the drone costs in drone energy, the only price a plan pays for it.</summary>
        public int EnergyCost;
        public float Dps;
        public int Targets = Layer.Ground;

        /// <summary>Share of an attack drone's shot that works on armour (DroneDefinition.ArmourFactor); its shots ignored armour until round 64.</summary>
        public float ArmourFactor = 1f;

        /// <summary>Share of an attack drone's shot that lands on a creature in the air (the combat rules' air share of its damage type, round 67).</summary>
        public float AirFactor = 1f;

        /// <summary>Hit points a repair drone restores per second while it works on a structure (DroneDefinition.RepairPerSecond).</summary>
        public float RepairPerSecond;
    }
}
