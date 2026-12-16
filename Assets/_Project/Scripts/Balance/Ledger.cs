using System;
using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>Permanent upgrades of one tower type, as multipliers.</summary>
    public struct TowerBoost
    {
        public float Damage;
        public float Rate;
        public float Range;

        public static TowerBoost None => new TowerBoost { Damage = 1f, Rate = 1f, Range = 1f };

        /// <summary>The upgrades a merged gun carries: the mean of its two parents' (ruling 267).</summary>
        public static TowerBoost Mean(TowerBoost a, TowerBoost b) => new TowerBoost { Damage = (a.Damage + b.Damage) * 0.5f, Rate = (a.Rate + b.Rate) * 0.5f, Range = (a.Range + b.Range) * 0.5f };
    }

    /// <summary>Everything the ledger needs to know about one level as the player meets it.</summary>
    public sealed class LevelInput
    {
        public string Key = string.Empty;
        /// <summary>Starting money on this difficulty (the level's own times the difficulty's share).</summary>
        public int StartingMoney;

        /// <summary>What a bounty or a load of ore really pays on this difficulty, as a share (<see cref="DifficultyStats.Income"/>).</summary>
        public float Income = 1f;

        /// <summary>Drone energy in store when the level starts on this difficulty (the level's own figure or the difficulty's).</summary>
        public int StartEnergy;
        public float HealthScale = 1f;
        public LevelShape Shape = new LevelShape();
        public int MineCount;

        /// <summary>False when this level offers no harvest drone yet: the ore stays in the ground.</summary>
        public bool Harvest = true;
        public int HarvesterCost;

        /// <summary>Seconds a harvester without upgrades takes for one load, from the base to the nearest node and back; zero without ore.</summary>
        public float HarvestTripSeconds;

        /// <summary>The guns the player owns at this point of the campaign and this level sells.</summary>
        public List<TowerStats> Towers = new List<TowerStats>();

        /// <summary>The same level for a player who owns these towers only (everything else shared, nothing copied).</summary>
        public LevelInput WithTowers(List<TowerStats> towers)
        {
            var copy = (LevelInput)MemberwiseClone();
            copy.Towers = towers;
            return copy;
        }

        /// <summary>
        /// True for a plan that reads the combat rules' family table when it prices a gun (S5 round C): a tower's fire
        /// counts with its family factor on the wave's creatures (<see cref="WaveLoad.StreamFamilyLift"/>). False for
        /// the wave ledger and every plan written before: the waves are solved without it, so no stored wave moves.
        /// </summary>
        public bool ReadsFamilies;

        /// <summary>The same level read with or without the family table (everything else shared, nothing copied).</summary>
        public LevelInput WithFamilies(bool reads)
        {
            if (reads == ReadsFamilies)
            {
                return this;
            }

            var copy = (LevelInput)MemberwiseClone();
            copy.ReadsFamilies = reads;
            return copy;
        }

        /// <summary>
        /// The combinations this player can make here (C3-F10): known, offered by the level and with both guns in
        /// <see cref="Towers"/>. Empty on every level without combinations. The wave ledger never merges (a merged gun is no
        /// <see cref="TowerStats.IsGun"/>), so a level is sized for the player who does not; the plans may.
        /// </summary>
        public List<MergeStats> Merges = new List<MergeStats>();

        /// <summary>The same level for a player who makes no combination (everything else shared, nothing copied).</summary>
        public LevelInput WithoutMerges()
        {
            if (Merges.Count == 0)
            {
                return this;
            }

            var copy = (LevelInput)MemberwiseClone();
            copy.Merges = new List<MergeStats>();
            return copy;
        }

        public Dictionary<string, TowerBoost> Boosts = new Dictionary<string, TowerBoost>();
        public HeroStats Hero;
        public float HeroDamage = 1f;

        /// <summary>The base's own turret (the permanent base weapon upgrade): how many stand at the doorstep and at which level; null or zero without the upgrade.</summary>
        public TowerStats BaseTurret;
        public int BaseTurrets;
        public int BaseTurretLevel;

        /// <summary>The hero perks the player has unlocked by this level.</summary>
        public HashSet<string> HeroPerks = new HashSet<string>();

        /// <summary>Health of one gate with the permanent gate upgrades.</summary>
        public float GateHealth;

        /// <summary>Coins one gate hit point costs to repair by hand, and what a wrecked gate costs to rebuild (the Blockade definition).</summary>
        public float GateRepairCostPerHealth;
        public int GateRebuildCost;

        /// <summary>
        /// The gate as a tower (round 26): level 0 is the plain gate, each level above it a gun at the queue (Damage, Interval, Range)
        /// and extra health (HealthBonus), bought in the level like a tower upgrade. Null without gates. <see cref="GateCell"/> is the
        /// defence gate's cell, where its gun stands.
        /// </summary>
        public TowerStats Gate;
        public Cell? GateCell;

        /// <summary>True when the defence gate can be upgraded in the level (a gate with upgrade levels and a known cell).</summary>
        public bool HasGateUpgrades => Gate != null && Gate.Levels.Length > 1 && GateCell.HasValue && GateHealth > 0f;

        /// <summary>Health of the base with the permanent base upgrades, and the base shares that earn the second and third star.</summary>
        public float BaseHealth;
        public float[] StarFractions = { 0.5f, 0.9f };

        /// <summary>The gadgets this level sells (mines, slow fields) and the drones it offers, for the plan model.</summary>
        public List<GadgetStats> Gadgets = new List<GadgetStats>();
        public List<DroneStats> Drones = new List<DroneStats>();

        /// <summary>The map's routes and build spots, for placement; null makes every tower count as ideally placed.</summary>
        public LevelGeometry Geometry;

        public TowerBoost BoostOf(string towerId) => Boosts.TryGetValue(towerId, out TowerBoost boost) ? boost : TowerBoost.None;
    }

    /// <summary>One wave as the ledger sees it.</summary>
    public struct WaveLine
    {
        public int Wave;
        public bool Boss;

        /// <summary>The wave asks for a counter tower (WaveSpec.CounterCheck): no plain wave.</summary>
        public bool CounterCheck;

        /// <summary>The wave is an air raid (WaveSpec.AirRaid): no plain wave.</summary>
        public bool AirRaid;
        public int Money;
        public int Towers;
        public float GroundHealth;
        public float AirHealth;
        public float Window;
        public float GroundPressure;
        public float AirPressure;
        public int KillMoney;

        /// <summary>The ledger's purchase for the wave as "type:level x count" pairs (round 22d), so a scan can see a flip.</summary>
        public string Purchase;

        /// <summary>The worse of ground and air: what the player must survive.</summary>
        public float Pressure => Math.Max(GroundPressure, AirPressure);

        public override string ToString() =>
            $"w{Wave,-2}{(Boss ? "B" : " ")} money {Money,5} towers {Towers,2} hp {GroundHealth,6:0}/{AirHealth,5:0} window {Window,4:0}s pressure {GroundPressure:0.00}/{AirPressure:0.00}";
    }

    /// <summary>
    /// A paper model of a level's balance, wave by wave. For every wave it works out the money the player can have had
    /// (start, the kills of earlier waves, the mines), the best defence that money buys from the towers the player owns
    /// (building and upgrading tower by tower), and how much of the wave's effective health that defence can deal with in
    /// the time it gets: the spawn span plus each tower's own time in range, the hold of the gates on the way, the hero.
    /// Splash counts by how dense the stream is, overkill wastes big hits on small creatures, a boss is a single target,
    /// and a second front or a nest that joins late only meets part of the defence. Pressure is health over capacity:
    /// below one the towers alone hold. A model, not the game: no placement, drones, path objects or boss powers.
    /// </summary>
    public static class Ledger
    {
        /// <summary>Every wave of a level on one difficulty, in order, with money carried from wave to wave.</summary>
        public static List<WaveLine> Evaluate(LevelInput level, IReadOnlyList<WaveSpec> waves, DifficultyStats difficulty, BalanceRules rules) =>
            Evaluate(level, waves, difficulty, rules, null);

        /// <summary>
        /// As <see cref="Evaluate(LevelInput, IReadOnlyList{WaveSpec}, DifficultyStats, BalanceRules)"/>; <paramref name="loads"/>,
        /// when given, receives each wave's load with the carried health of earlier waves folded in, for
        /// <see cref="PressureOf"/>.
        /// </summary>
        public static List<WaveLine> Evaluate(LevelInput level, IReadOnlyList<WaveSpec> waves, DifficultyStats difficulty, BalanceRules rules, List<WaveLoad> loads)
        {
            var lines = new List<WaveLine>(waves.Count);
            var purse = new KillPurse(level, difficulty, rules);
            var held = new AirHoldings();
            for (int i = 0; i < waves.Count; i++)
            {
                purse.Begin(waves[i]);
                var next = new AirHoldings();
                float carried = purse.Carried(waves[i]);
                WaveLoad load = LoadOf(level, waves[i], difficulty, rules, carried).SentBy(i + 1, waves.Count, rules);
                loads?.Add(load);
                WaveLine line = EvaluateLoad(level, load, PlanOf(level, waves[i], difficulty, rules, carried), purse.Money(i, waves.Count), rules, held, next);
                held = next;
                line.Wave = i + 1;
                lines.Add(line);
                purse.Add(waves[i], line);
            }

            return lines;
        }

        /// <summary>Money available before a wave: start, the kills paid so far (see <see cref="KillPurse"/>) and the mines, less one harvester.</summary>
        public static int MoneyAt(LevelInput level, int waveIndex, int waveCount, float kills, BalanceRules rules) =>
            level.StartingMoney + (int)kills + MineIncome(level, waveIndex, waveCount, rules);

        /// <summary>One wave against the defence a purse of money buys.</summary>
        public static WaveLine EvaluateWave(LevelInput level, WaveSpec wave, DifficultyStats difficulty, int money, BalanceRules rules) =>
            EvaluateWave(level, wave, difficulty, money, rules, null, null);

        /// <summary>
        /// One wave against the defence a purse buys, on top of the air guns bought for earlier waves (<paramref name="held"/>:
        /// they stay on the map and their price is gone from the purse). <paramref name="next"/>, when given, receives the air
        /// guns standing after this wave. <paramref name="carried"/> is the ground health of earlier waves that reaches the
        /// defence at the same time (<see cref="KillPurse.Carried"/>); the towers share their window with it.
        /// <paramref name="plan"/> is the wave the purchase is decided on (null: this wave): a part of a wave, such as its
        /// boss alone, is judged against the defence bought for the whole wave.
        /// </summary>
        public static WaveLine EvaluateWave(LevelInput level, WaveSpec wave, DifficultyStats difficulty, int money, BalanceRules rules, AirHoldings held, AirHoldings next, float carried = 0f, WaveSpec plan = null) =>
            EvaluateLoad(level, LoadOf(level, wave, difficulty, rules, carried), PlanOf(level, plan ?? wave, difficulty, rules, carried), money, rules, held, next);

        /// <summary>
        /// The wave as the player plans for it (round 83): its creatures and their numbers at book health, with what earlier
        /// waves left on the road. The purchase is decided on this load and never on the wave's own health multiplier, so
        /// the pressure of a wave only rises with its creatures' health: one multiplier meets a target, and a plain
        /// bisection finds it. Before, the player re-bought its defence for every trial multiplier, and a raid met its target
        /// twice or more (a sky gun's next step bought in between).
        /// </summary>
        internal static WaveLoad PlanOf(LevelInput level, WaveSpec wave, DifficultyStats difficulty, BalanceRules rules, float carried)
        {
            WaveLoad plan = WaveLoad.Of(level, wave, difficulty, rules, -1f, true);
            plan.CarriedHealth = carried * rules.CarriedShare;
            plan.StreamHealth += plan.CarriedHealth;
            return plan;
        }

        /// <summary>
        /// Ground and air pressure of one wave against towers that already stand (tower id and level index), with the hero,
        /// on the same scale as <see cref="WaveLine"/>: below one they hold. The PlayMode probe bot judges its own defence
        /// with it the way the ledger judges the expected player's. Towers the level input does not sell count for nothing.
        /// </summary>
        public static (float Ground, float Air) PressureOf(LevelInput level, WaveLoad load, BalanceRules rules, IEnumerable<(string TowerId, int Level)> standing)
        {
            List<Option> options = Options(level, load, rules);
            var defence = new Defence();
            foreach ((string towerId, int towerLevel) in standing)
            {
                // The defence gate's gun (round 26) stands at the gate, not on a typical spot.
                if (level.Gate != null && towerId == level.Gate.Id)
                {
                    Option gate = GateCapacity(level, load, rules, towerLevel);
                    defence.Stream += gate.Stream;
                    defence.Single += gate.Single;
                    continue;
                }

                int index = level.Towers.FindIndex(t => t.Id == towerId);
                // A merged gun is on nobody's price list, so it is not among the purchase's options (C3-F10).
                Option option = index < 0 ? null : level.Towers[index].Merged ? TypicalOption(level, load, rules, index, towerLevel) : Find(options, index, towerLevel);
                if (option != null)
                {
                    defence.Stream += option.Stream;
                    defence.Single += option.Single;
                    defence.Air += option.Air;
                }
            }

            return (load.GroundPressure(defence.Stream + HeroStream(level, load, rules), defence.Single + HeroSingle(level, load, rules)), load.AirPressure(defence.Air));
        }

        internal static WaveLoad LoadOf(LevelInput level, WaveSpec wave, DifficultyStats difficulty, BalanceRules rules, float carried, float gateHealth = -1f)
        {
            WaveLoad load = WaveLoad.Of(level, wave, difficulty, rules, gateHealth);
            load.CarriedHealth = carried * rules.CarriedShare;
            load.StreamHealth += load.CarriedHealth;
            return load;
        }

        private static WaveLine EvaluateLoad(LevelInput level, WaveLoad load, WaveLoad plan, int money, BalanceRules rules, AirHoldings held, AirHoldings next)
        {
            // Bought for the wave as planned, standing against the wave as it comes.
            Dictionary<(int, int), int> built = Buy(Options(level, plan, rules), plan, rules, money - (held?.Cost ?? 0), Cap(level, rules), held, next, out string purchase);
            Defence defence = Standing(built, Options(level, load, rules));
            defence.Purchase = purchase;
            return new WaveLine
            {
                Purchase = defence.Purchase,
                Boss = load.HasBoss,
                CounterCheck = load.CounterCheck,
                AirRaid = load.AirRaid,
                Money = money,
                Towers = defence.Towers,
                GroundHealth = load.StreamHealth + load.BossHealth,
                AirHealth = load.AirHealth,
                Window = load.Window,
                GroundPressure = load.GroundPressure(defence.Stream + HeroStream(level, load, rules), defence.Single + HeroSingle(level, load, rules)),
                AirPressure = load.AirPressure(defence.Air),
                KillMoney = load.KillMoney,
            };
        }

        private static int Cap(LevelInput level, BalanceRules rules) => rules.TowersPerFront * Math.Max(1, level.Shape.GroundFronts(rules.TrunkReference));

        // Only a level that offers a harvest drone mines its nodes (drones arrive one kind a level since 2026-11-05).
        private static int MineIncome(LevelInput level, int waveIndex, int waveCount, BalanceRules rules)
        {
            if (!level.Harvest || level.MineCount == 0 || waveIndex < rules.MinesOpenFromWave)
            {
                return 0;
            }

            // Remco 2026-11-28: harvest drone keeps its cap; harvested money has no limit.
            // Not HarvestRule yet: this money sets the Easy raid floor, so a change of it changes solved waves
            // (BalanceRules.MineYield).
            float progress = (waveIndex - rules.MinesOpenFromWave) / Math.Max(1f, waveCount * rules.MineDepletionShare);
            return Math.Max(0, (int)Math.Round(level.MineCount * rules.MineYield * progress * level.Income) - level.HarvesterCost);
        }

        // The blade at a gate and half the blaster for the lulls, over half the window.
        /// <summary>The hero's blade and blaster against soft creatures, without the pulse (the report's plain number).</summary>
        internal static float HeroDps(LevelInput level) => HeroDps(level, null, 0f);

        /// <summary>
        /// The hero's damage per second against a group of this armour (null: soft): the blade and half the blaster, each at the
        /// share its armour factor lands and each through the file an owned perk lets it pass (Wide Slash, Crysium Rounds), plus
        /// the shockwave on <paramref name="pulseTargets"/> creatures every cooldown (round 24: the bot fires it at a crowd of
        /// <see cref="BalanceRules.ShockwaveCrowd"/> or at a boss, so a plan counts it).
        /// </summary>
        internal static float HeroDps(LevelInput level, ArmourMix armour, float pulseTargets)
        {
            if (level.Hero == null)
            {
                return 0f;
            }

            // Batch C2-L2: with the Charged Slash owned the blade is still while a cut charges, and the cut lands on the crowd.
            return HeroBladeDps(level) * level.Hero.BladeShare(level.HeroPerks) * level.Hero.BladeBodies(level.HeroPerks, pulseTargets) * Share(armour, level.Hero.BladeArmourFactor)
                + HeroGunDps(level) * level.Hero.GunBodies(level.HeroPerks, pulseTargets) * Share(armour, level.Hero.GunArmourWith(level.HeroPerks))
                + HeroPulseDps(level, pulseTargets) * Share(armour, level.Hero.PulseArmourFactor)
                + level.Hero.SlashDps(level.HeroPerks, pulseTargets) * Share(armour, level.Hero.SlashArmourFactor);
        }

        internal static float HeroBladeDps(LevelInput level) =>
            level.Hero != null && level.Hero.BladeInterval > 0f ? level.Hero.BladeDamage * level.HeroDamage / level.Hero.BladeInterval : 0f;

        /// <summary>Half the blaster: what the hero fires between blade strikes, and all he has against flyers.</summary>
        internal static float HeroGunDps(LevelInput level)
        {
            if (level.Hero == null)
            {
                return 0f;
            }

            float interval = level.Hero.EffectiveGunInterval(level.HeroPerks);
            return interval > 0f ? level.Hero.GunDamage * level.HeroDamage / interval * 0.5f : 0f;
        }

        /// <summary>The shockwave spread over its cooldown, on this many creatures; the ability's damage takes no permanent hero boost (HeroAbilityEffects).</summary>
        internal static float HeroPulseDps(LevelInput level, float targets) =>
            level.Hero != null && level.Hero.PulseCooldown > 0f && targets > 0f ? level.Hero.PulseDamage * targets / level.Hero.PulseCooldown : 0f;

        private static float Share(ArmourMix armour, float factor) => armour == null ? 1f : armour.Share(factor);

        /// <summary>Creatures the pulse catches in a wave's stream: the bot's crowd, or fewer when the wave has fewer.</summary>
        internal static float PulseCrowd(WaveLoad load, BalanceRules rules) => Math.Min(rules.ShockwaveCrowd, load.GroundCount);

        internal static float HeroStream(LevelInput level, WaveLoad load, BalanceRules rules) =>
            HeroDps(level, load.StreamArmour, PulseCrowd(load, rules)) * load.Window * rules.HeroShare;

        internal static float HeroSingle(LevelInput level, WaveLoad load, BalanceRules rules) =>
            HeroDps(level, load.BossArmour, load.BossCount) * load.BossSeconds(load.BossWindow, rules) * rules.HeroShare;

        // ---- Buying ------------------------------------------------------------------------------------------------

        /// <summary>
        /// The air guns standing from earlier waves. A gun that only aims at the sky does nothing for a ground wave, and the
        /// player cannot sell it back at full price, so its cost stays out of the purse for the rest of the level. Without
        /// this the ledger re-spent the Flak money on the ground every wave after a raid (Crysium Vein: about a quarter of
        /// the purse at wave 9). Ground guns are still re-chosen every wave: they all serve the ground.
        /// </summary>
        public sealed class AirHoldings
        {
            internal readonly Dictionary<(int Tower, int Level), int> Steps = new Dictionary<(int, int), int>();

            /// <summary>What the standing air guns cost, every step up to their level.</summary>
            public int Cost { get; private set; }

            internal void Keep(Dictionary<(int, int), int> built, List<Option> options)
            {
                foreach (KeyValuePair<(int Tower, int Level), int> step in built)
                {
                    Option option = Find(options, step.Key.Tower, step.Key.Level);
                    if (option == null || !option.AirOnly || step.Value <= 0)
                    {
                        continue;
                    }

                    Steps[step.Key] = step.Value;
                    for (int level = 0; level <= step.Key.Level; level++)
                    {
                        Cost += (Find(options, step.Key.Tower, level)?.Cost ?? 0) * step.Value;
                    }
                }
            }
        }

        /// <summary>One tower type at one level: what a single instance contributes against this wave (hit points it can take).</summary>
        public sealed class Option
        {
            public int Tower;
            public int Level;
            public int Cost;
            public bool AirOnly;
            public float Stream;
            public float Single;
            public float Air;
        }

        private struct Defence
        {
            public float Stream;
            public float Single;
            public float Air;
            public int Towers;

            /// <summary>What was bought, for the lens: "Cannon:1x2 Flak:0x1" (type:level x count).</summary>
            public string Purchase;
        }

        /// <summary>
        /// What one tower at one level contributes against a wave from a spot that covers <paramref name="cover"/>: hit points
        /// of the stream, of the bosses and of the flyers it can take in the time it gets. The time is the spawn span plus its
        /// own pass (route in reach over the creatures' speed) and, when the gate's queue is in reach, the gate's hold, where a
        /// splash gun's blast meets its cap. <paramref name="efficiency"/> below zero takes the tower's calibrated value.
        /// </summary>
        public static Option Capacity(LevelInput level, WaveLoad load, BalanceRules rules, int towerIndex, int towerLevel, SpotCover cover, float efficiency = -1f)
        {
            Option option = Capacity(level, load, rules, level.Towers[towerIndex], towerLevel, cover, efficiency);
            option.Tower = towerIndex;
            return option;
        }

        /// <summary>The defence gate's gun at its level (round 26), from the gate's cell; nothing at level zero or without gate upgrades.</summary>
        public static Option GateCapacity(LevelInput level, WaveLoad load, BalanceRules rules, int gateLevel)
        {
            if (!level.HasGateUpgrades || gateLevel <= 0 || gateLevel >= level.Gate.Levels.Length)
            {
                return new Option { Tower = -1, Level = gateLevel };
            }

            return Capacity(level, load, rules, level.Gate, gateLevel, PlanEvaluator.CoverOf(level, level.GateCell.Value, level.Gate.Levels[gateLevel].Range));
        }

        /// <summary>As <see cref="Capacity(LevelInput, WaveLoad, BalanceRules, int, int, SpotCover, float)"/> for a tower outside the level's list (the gate's gun).</summary>
        public static Option Capacity(LevelInput level, WaveLoad load, BalanceRules rules, TowerStats tower, int towerLevel, SpotCover cover, float efficiency = -1f)
        {
            TowerLevelStats stats = tower.Levels[towerLevel];
            TowerBoost boost = level.BoostOf(tower.Id);
            bool ground = Layer.Has(tower.Targets, Layer.Ground);
            bool air = Layer.Has(tower.Targets, Layer.Air);
            float damage = stats.Damage * boost.Damage;
            float dps = stats.Interval > 0f ? damage * boost.Rate / stats.Interval : 0f;
            // A gun's layer share and the creatures' plating both work per hit, so they scale its damage per layer; the tower's
            // calibrated in-play efficiency scales everything it deals.
            float groundHit = damage * tower.GroundFactor;
            float airHit = damage * tower.AirFactor;
            float landed = dps * (efficiency >= 0f ? efficiency : tower.Efficiency);
            float field = landed * rules.Utilisation;
            float stream = field * tower.GroundFactor * load.StreamArmour.Share(tower.ArmourFactor);
            // A boss is one slow body: a gun in its reach loses nothing to gaps in a stream (BalanceRules.BossUtilisation).
            // Without a boss the number is read by the purchase alone (Gain, while the ground is still open) and stays what
            // it was, so the defence bought for a plain wave does not move with the rule.
            float single = landed * (load.BossHealth > 0f ? rules.BossFire : rules.Utilisation) * tower.GroundFactor * load.BossArmour.Share(tower.ArmourFactor);
            if (level.ReadsFamilies)
            {
                stream *= load.StreamFamilyLift(tower);
                single *= load.BossFamilyLift(tower);
            }

            float sky = field * tower.AirFactor * load.AirArmour.Share(tower.ArmourFactor);
            // C3-F10: a merged gun's own effect; every factor is one for every other gun.
            float period = stats.Interval / Math.Max(0.01f, boost.Rate);
            stream *= ShotEffectRule.Break(tower, period, groundHit * load.StreamArmour.Share(tower.ArmourFactor), load.MeanHealth);
            single *= ShotEffectRule.Break(tower, period, groundHit * load.BossArmour.Share(tower.ArmourFactor), load.BossHealth / Math.Max(1, load.BossCount));
            sky *= ShotEffectRule.Break(tower, period, airHit * load.AirArmour.Share(tower.ArmourFactor), load.MeanAirHealth);
            float cap = SplashCap(tower, towerLevel, rules);
            // What of the ground the gun reaches at all: everything for a gun that aims at the ground, the creatures of both
            // layers for one that only aims up (WaveLoad.StreamShareFor, the game's CanHit).
            float streamShare = load.StreamShareFor(tower.Targets);
            float bossShare = load.BossShareFor(tower.Targets);
            // C3-F5: a shot runs on only to what its gun can hit, so on the ground an air gun's chain counts the share it reaches.
            float chain = ShotEffectRule.Chain(tower, towerLevel, load.GroundDensity * streamShare, load.GroundCount * streamShare);
            float queueChain = ShotEffectRule.Chain(tower, towerLevel, float.PositiveInfinity, load.GroundCount * streamShare);
            float skyChain = ShotEffectRule.Chain(tower, towerLevel, load.AirDensity, load.AirCount);
            float pass = cover.GroundPass / Math.Max(0.01f, load.GroundSpeed);
            float queue = cover.Gate ? load.GateSeconds : 0f;
            float bossQueue = cover.Gate ? load.BossWindow : 0f;
            float filmStream = 0f;
            float filmSingle = 0f;
            if (stats.ConditionShare > 0f && ground)
            {
                // S5 3.4, the film's damage: a share of each marked body a second with its ceiling, on as many bodies as
                // the gun keeps marked, for the seconds its shots are counted. No blast, no overkill: a film eats what is there.
                float worth = (efficiency >= 0f ? efficiency : tower.Efficiency) * tower.GroundFactor;
                float interval = stats.Interval / Math.Max(0.01f, boost.Rate);
                float bodies = Math.Min(load.GroundCount, ConditionRule.BodiesUnderFilm(stats.ConditionSeconds, interval / ConditionRule.BodiesPerShot(tower.Splash, load.GroundDensity, cap), load.GroundDensity, cover.GroundPass, load.GroundSpeed));
                // With carried creatures on the road the film's share of the stream is the planned wave's (S5 M6d, WaveLoad.FilmBody).
                float body = load.FilmBody;
                float bossBody = load.BossCount > 0 ? load.BossArmour.Health / load.BossCount : 0f;
                filmStream = streamShare * worth * rules.Utilisation * bodies * ConditionRule.Dps(stats.ConditionShare * ConditionRule.UpgradeFactor(boost.Damage, rules.FilmUpgradeShare), stats.ConditionCap, body) * load.StreamArmour.Share(tower.ArmourFactor) * (load.Span + pass + queue);
                filmSingle = bossShare * worth * (load.BossHealth > 0f ? rules.BossFire : rules.Utilisation) * ConditionRule.BossDps(stats.ConditionShare * ConditionRule.UpgradeFactor(boost.Damage, rules.FilmUpgradeShare), stats.ConditionCap, bossBody, rules.BossFilmDamageFactor) * load.BossArmour.Share(tower.ArmourFactor) * load.BossSeconds(bossQueue + cover.GroundPass / Math.Max(0.01f, load.BossSpeed), rules);
            }

            return new Option
            {
                Tower = -1,
                Level = towerLevel,
                Cost = stats.Cost,
                AirOnly = air && !ground,
                Stream = (streamShare > 0f ? streamShare * stream * load.StreamOverkill(groundHit, tower.ArmourFactor) * ((load.Span + pass) * Splash(tower.Splash, load.GroundDensity, cap) * chain + queue * (tower.Splash > 0f ? cap : 1f) * queueChain) : 0f) + filmStream,
                Single = (bossShare > 0f ? bossShare * single * load.BossSeconds(bossQueue + cover.GroundPass / Math.Max(0.01f, load.BossSpeed), rules) : 0f) + filmSingle,
                Air = air ? sky * Overkill(airHit, load.AirArmour.MeanHitCeiling(load.MeanAirHealth, tower.ArmourFactor)) * Splash(tower.Splash, load.AirDensity, cap) * skyChain * (load.AirWindow + cover.AirPass / Math.Max(0.01f, load.AirSpeed) + (cover.AirPass > 0f ? load.AirHover * rules.AirHoverCover : 0f)) : 0f,
            };
        }

        /// <summary>Spots a competent player has for one tower type: the ledger's typical cover is their mean (LevelGeometry.TypicalCover).</summary>
        public const int TypicalSpots = 6;

        /// <summary>Every tower and level the player owns, each from a typical good spot of its map (ideal without a map): the purse model buys from these.</summary>
        internal static List<Option> Options(LevelInput level, WaveLoad load, BalanceRules rules)
        {
            var options = new List<Option>();
            for (int t = 0; t < level.Towers.Count; t++)
            {
                TowerStats tower = level.Towers[t];
                if (!tower.IsGun)
                {
                    continue;
                }

                for (int l = 0; l < tower.Levels.Length; l++)
                {
                    options.Add(TypicalOption(level, load, rules, t, l));
                }
            }

            return options;
        }

        private static Option TypicalOption(LevelInput level, WaveLoad load, BalanceRules rules, int towerIndex, int towerLevel)
        {
            TowerStats tower = level.Towers[towerIndex];
            float range = tower.Levels[towerLevel].Range * level.BoostOf(tower.Id).Range;
            bool airOnly = Layer.Has(tower.Targets, Layer.Air) && !Layer.Has(tower.Targets, Layer.Ground);
            SpotCover cover = level.Geometry != null ? level.Geometry.TypicalCover(range, airOnly, tower.Splash > 0f, TypicalSpots) : SpotCover.Ideal(range);
            return Capacity(level, load, rules, towerIndex, towerLevel, cover);
        }

        /// <summary>Most creatures one of this tower's blasts hurts at a level: the level's cap, else the tower's, else the rules'.</summary>
        public static float SplashCap(TowerStats tower, int towerLevel, BalanceRules rules)
        {
            int own = towerLevel >= 0 && towerLevel < tower.Levels.Length ? tower.Levels[towerLevel].SplashTargets : 0;
            if (own > 0)
            {
                return own;
            }

            return tower.SplashTargets > 0 ? tower.SplashTargets : rules.MaxSplashTargets;
        }

        // A hit bigger than the creature is partly wasted.
        public static float Overkill(float damage, float meanHealth) => meanHealth <= 0f || damage <= meanHealth ? 1f : meanHealth / damage;

        // A splash hit catches more creatures the closer they walk: one plus those inside its diameter, capped.
        public static float Splash(float radius, float perUnit, float cap) =>
            radius <= 0f ? 1f : Math.Min(cap, 1f + 2f * radius * perUnit);

        // Greedy purchase, step by step: build a new tower or raise one already built by a level, whichever lowers the
        // wave's worse pressure most per coin. Raising needs a tower at the level below, so steps are never bought alone.
        private static Dictionary<(int, int), int> Buy(List<Option> options, WaveLoad load, BalanceRules rules, int money, int cap, AirHoldings held, AirHoldings after, out string purchase)
        {
            var built = new Dictionary<(int, int), int>();
            var defence = new Defence();
            if (held != null)
            {
                foreach (KeyValuePair<(int Tower, int Level), int> step in held.Steps)
                {
                    Option owned = Find(options, step.Key.Tower, step.Key.Level);
                    if (owned == null)
                    {
                        continue;
                    }

                    built[step.Key] = step.Value;
                    defence.Stream += owned.Stream * step.Value;
                    defence.Single += owned.Single * step.Value;
                    defence.Air += owned.Air * step.Value;
                    defence.Towers += step.Value;
                }
            }

            Dictionary<(int, int), int> kept = StandSkyGun(options, load, rules, ref money, built, held?.Steps, ref defence);
            Fill(options, load, rules, ref money, cap, built, ref defence);
            Improve(options, load, rules, ref money, cap, built, kept, ref defence);
            after?.Keep(built, options);
            purchase = Describe(built, options);
            return built;
        }

        // What the towers bought (type and level, how many) can take of a load.
        private static Defence Standing(Dictionary<(int, int), int> built, List<Option> options)
        {
            var defence = new Defence();
            foreach (KeyValuePair<(int Tower, int Level), int> step in built)
            {
                Option option = Find(options, step.Key.Tower, step.Key.Level);
                if (option == null || step.Value <= 0)
                {
                    continue;
                }

                defence.Stream += option.Stream * step.Value;
                defence.Single += option.Single * step.Value;
                defence.Air += option.Air * step.Value;
                defence.Towers += step.Value;
            }

            return defence;
        }

        // BalanceRules.SkyGunForFlyers: when flyers come and no gun made for the sky stands yet, the cheapest one the purse
        // affords is built before anything else. Returns the towers the improvement pass must leave standing: the held ones
        // and this one (a swap that trades the sky gun for ground guns would bring the row of all-round guns back).
        private static Dictionary<(int, int), int> StandSkyGun(List<Option> options, WaveLoad load, BalanceRules rules, ref int money, Dictionary<(int, int), int> built, Dictionary<(int, int), int> held, ref Defence defence)
        {
            if (!rules.SkyGunForFlyers || load.AirHealth <= 0f || AirCost(built, options) > 0)
            {
                return held;
            }

            Option cheapest = null;
            foreach (Option option in options)
            {
                if (option.AirOnly && option.Level == 0 && option.Air > 0f && option.Cost > 0 && option.Cost <= money && (cheapest == null || option.Cost < cheapest.Cost))
                {
                    cheapest = option;
                }
            }

            if (cheapest == null)
            {
                return held;
            }

            money -= cheapest.Cost;
            defence = Add(defence, options, cheapest);
            defence.Towers++;
            built[(cheapest.Tower, 0)] = 1;
            var kept = held != null ? new Dictionary<(int, int), int>(held) : new Dictionary<(int, int), int>();
            kept[(cheapest.Tower, 0)] = 1;
            return kept;
        }

        // Round 22d, the purchase flip: the greedy's path can leave a better defence unbought when two steps score within a
        // hair of each other (Quartz Flats Easy wave 8: an 80-coin sky-gun upgrade against a fourth ground gun), and the sky
        // guns it keeps (AirHoldings) carry that hair into every later wave's purse, so the plain mean jumped 0.74 -> 0.79 between
        // health scales 0.99 and 1.00 and the solver could not land on its target. After the greedy, every built tower is tried
        // taken away with the greedy spending its refund again (a step on another tower, or a different tower); the trial that
        // lowers the worse pressure most is taken, a tie goes to the cheaper sky spend. The purchase is then a local optimum, not a path.
        private const int SwapPasses = 6;
        private const float SwapGain = 1e-4f;

        private static void Improve(List<Option> options, WaveLoad load, BalanceRules rules, ref int money, int cap, Dictionary<(int, int), int> built, Dictionary<(int, int), int> held, ref Defence defence)
        {
            for (int pass = 0; pass < SwapPasses; pass++)
            {
                float bestWorst = Worst(load, defence);
                int bestAir = AirCost(built, options);
                Dictionary<(int, int), int> bestBuilt = null;
                Defence bestDefence = defence;
                int bestMoney = money;
                foreach (KeyValuePair<(int Tower, int Level), int> step in built)
                {
                    int fixedCount = held != null && held.TryGetValue(step.Key, out int kept) ? kept : 0;
                    Option gone = Find(options, step.Key.Tower, step.Key.Level);
                    if (step.Value <= fixedCount || gone == null)
                    {
                        continue;
                    }

                    // Take this tower away, refund what it cost, and let the greedy spend again: it may now afford a step on another tower.
                    var trial = new Dictionary<(int, int), int>(built);
                    trial[step.Key]--;
                    Defence without = Remove(defence, gone);
                    int purse = money + Price(options, step.Key.Tower, step.Key.Level);
                    Fill(options, load, rules, ref purse, cap, trial, ref without);
                    float worst = Worst(load, without);
                    int air = AirCost(trial, options);
                    if (worst < bestWorst - SwapGain || (worst <= bestWorst + SwapGain && air < bestAir))
                    {
                        bestWorst = worst;
                        bestAir = air;
                        bestBuilt = trial;
                        bestDefence = without;
                        bestMoney = purse;
                    }
                }

                if (bestBuilt == null)
                {
                    return;
                }

                built.Clear();
                foreach (KeyValuePair<(int, int), int> pair in bestBuilt)
                {
                    built[pair.Key] = pair.Value;
                }

                defence = bestDefence;
                money = bestMoney;
            }
        }

        // The greedy's steps (a new tower or one level on a built tower), as the main loop takes them, on what is standing.
        private static void Fill(List<Option> options, WaveLoad load, BalanceRules rules, ref int money, int cap, Dictionary<(int, int), int> built, ref Defence defence)
        {
            while (true)
            {
                float current = Worst(load, defence);
                Option best = null;
                float bestScore = 0f;
                foreach (Option option in options)
                {
                    int cost = option.Cost;
                    if (cost <= 0 || cost > money)
                    {
                        continue;
                    }

                    bool build = option.Level == 0;
                    if (build ? defence.Towers >= cap : !built.TryGetValue((option.Tower, option.Level - 1), out int below) || below <= 0)
                    {
                        continue;
                    }

                    // Sky guns only until the flyers are held (BalanceRules.SkyHoldPressure): a sky gun does nothing for the ground, its
                    // price stays out of every later purse (AirHoldings), and buying one more on a hair starved the waves after (round 22d).
                    if (option.AirOnly && load.AirPressure(defence.Air) <= rules.SkyHoldPressure)
                    {
                        continue;
                    }

                    Defence next = Add(defence, options, option);
                    float score = Score(load, defence, next, current) / cost;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = option;
                    }
                }

                if (best == null)
                {
                    return;
                }

                money -= best.Cost;
                defence = Add(defence, options, best);
                built[(best.Tower, best.Level)] = (built.TryGetValue((best.Tower, best.Level), out int count) ? count : 0) + 1;
                if (best.Level > 0)
                {
                    built[(best.Tower, best.Level - 1)]--;
                }
                else
                {
                    defence.Towers++;
                }
            }
        }

        // What a tower at a level has cost in all: its build and every step up to that level.
        private static int Price(List<Option> options, int tower, int level)
        {
            int price = 0;
            for (int l = 0; l <= level; l++)
            {
                Option step = Find(options, tower, l);
                if (step == null)
                {
                    return 0;
                }

                price += step.Cost;
            }

            return price;
        }

        private static int AirCost(Dictionary<(int, int), int> built, List<Option> options)
        {
            int cost = 0;
            foreach (KeyValuePair<(int Tower, int Level), int> step in built)
            {
                Option option = Find(options, step.Key.Tower, step.Key.Level);
                if (option != null && option.AirOnly && step.Value > 0)
                {
                    cost += Price(options, step.Key.Tower, step.Key.Level) * step.Value;
                }
            }

            return cost;
        }

        // A whole tower at its level taken away (not a step down to the level below).
        private static Defence Remove(Defence defence, Option option)
        {
            defence.Stream -= option.Stream;
            defence.Single -= option.Single;
            defence.Air -= option.Air;
            defence.Towers--;
            return defence;
        }

        private static Defence Add(Defence defence, List<Option> options, Option option)
        {
            Option below = option.Level > 0 ? Find(options, option.Tower, option.Level - 1) : null;
            defence.Stream += option.Stream - (below?.Stream ?? 0f);
            defence.Single += option.Single - (below?.Single ?? 0f);
            defence.Air += option.Air - (below?.Air ?? 0f);
            return defence;
        }

        private static string Describe(Dictionary<(int, int), int> built, List<Option> options)
        {
            var parts = new List<string>();
            foreach (KeyValuePair<(int Tower, int Level), int> step in built)
            {
                if (step.Value > 0)
                {
                    parts.Add(step.Key.Tower.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + step.Key.Level.ToString(System.Globalization.CultureInfo.InvariantCulture) + "x" + step.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
                }
            }

            parts.Sort(StringComparer.Ordinal);
            return string.Join(" ", parts);
        }

        private static Option Find(List<Option> options, int tower, int level)
        {
            foreach (Option option in options)
            {
                if (option.Tower == tower && option.Level == level)
                {
                    return option;
                }
            }

            return null;
        }

        private static float Worst(WaveLoad load, Defence defence) =>
            Math.Max(load.GroundPressure(defence.Stream, defence.Single), load.AirPressure(defence.Air));

        // How much a step helps: the drop of the worse pressure; while a side has no defence at all, its new capacity.
        private static float Score(WaveLoad load, Defence before, Defence after, float current)
        {
            if (float.IsInfinity(current))
            {
                bool groundOpen = float.IsInfinity(load.GroundPressure(before.Stream, before.Single));
                bool airOpen = float.IsInfinity(load.AirPressure(before.Air));
                float gain = 0f;
                if (groundOpen)
                {
                    gain += (after.Stream - before.Stream) + (after.Single - before.Single);
                }

                if (airOpen)
                {
                    gain += after.Air - before.Air;
                }

                return gain;
            }

            float next = Worst(load, after);
            if (next < current)
            {
                return current - next;
            }

            // The bottleneck did not move (the other side is worse): still prefer steps that help some side.
            float ground = load.GroundPressure(before.Stream, before.Single) - load.GroundPressure(after.Stream, after.Single);
            float air = load.AirPressure(before.Air) - load.AirPressure(after.Air);
            return Math.Max(0f, Math.Max(ground, air)) * 0.01f;
        }

        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
