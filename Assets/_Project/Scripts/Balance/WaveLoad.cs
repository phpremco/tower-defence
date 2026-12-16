using System;
using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// One group of a wave as the route-sampled kill model walks it (round 27): identical creatures on one path from one
    /// source, each with its body health and armour after the difficulty's scaling.
    /// </summary>
    public sealed class WaveGroup
    {
        public int Count;

        /// <summary>Body health and armour of one creature, scaled; <see cref="Total"/> is what a heavy weapon must deal.</summary>
        public float Health;
        public float Armour;
        public float Speed = 1f;
        public int Path;
        public int Source;

        /// <summary>The authored nest of a nest group, counted from 1 in the level's nests; 0 = drawn (<see cref="GroupSpec.Nest"/>).</summary>
        public int Nest;
        public bool IsBoss;
        public bool Flies;

        /// <summary>
        /// The layers the creature is on (<see cref="Balance.Layer"/>): what decides which guns reach it (<see cref="Balance.Layer.CanHit"/>).
        /// <see cref="Flies"/> only says which route it takes: a Wisp walks the road and is on both layers.
        /// </summary>
        public int Layer = Balance.Layer.Ground;

        /// <summary>The creature's family number (<see cref="EnemyStats.Family"/>).</summary>
        public int Family;

        /// <summary>Share of a blast that lands on it inside its pack (<see cref="HuddleRule"/>); one for a creature that never huddles.</summary>
        public float BlastFactor = 1f;

        /// <summary>The creature's element number (<see cref="EnemyStats.Element"/>).</summary>
        public int Element;

        /// <summary>Share of the route already behind the group where it joins (a boss's escorts come out mid-road); zero for a normal spawn.</summary>
        public float StartShare;

        public float Total => Health + Armour;

        /// <summary>Share of a weapon's damage that counts against this creature, by the weapon's armour factor (<see cref="ArmourMix.Share"/>).</summary>
        public float Share(float armourFactor) => Armour <= 0f || armourFactor <= 0f ? 1f : ArmourMix.ShareOf(Health, Armour, armourFactor);
    }

    /// <summary>
    /// What one wave brings, as the ledger needs it: effective health split into the ground stream, the bosses and the
    /// air, the time the towers get, how dense the streams are (for splash), the mean size of a creature (for overkill),
    /// the share of the defence each creature really meets (fronts and late joiners), and the kill money.
    /// </summary>
    public sealed class WaveLoad
    {
        /// <summary>The wave's groups for the route-sampled kill model (round 27); empty for a load built by hand.</summary>
        public readonly List<WaveGroup> Groups = new List<WaveGroup>();

        /// <summary>The wave's number in its level (<see cref="WaveSpec.Number"/>), 0 = not known.</summary>
        public int Number;

        /// <summary>Spawn source value of a boss that comes up through the level's own boss entrance.</summary>
        public const int EntranceSource = 7;

        public float StreamHealth;

        /// <summary>
        /// The part of <see cref="StreamHealth"/> that earlier waves left on the road (<see cref="KillPurse.Carried"/>). Those
        /// creatures keep their own toughness: a big hit is wasted on this wave's small creatures only
        /// (<see cref="StreamOverkill"/>).
        /// </summary>
        public float CarriedHealth;

        /// <summary>
        /// The health multiplier the wave's own creatures carry in this load over the wave as planned: the wave's own,
        /// and one for the book load the purchase is decided on (<see cref="Ledger.PlanOf"/>).
        /// </summary>
        public float OverPlan = 1f;

        /// <summary>
        /// The body of the mean creature a film lies on (S5 3.4), for <see cref="ConditionRule.Dps"/>: the wave's own
        /// mean body, and with creatures of earlier waves on the road (<see cref="CarriedHealth"/>) the planned mean
        /// body grown by as much as the stream as a whole has grown over its plan. A film takes a share of a body, so
        /// its work may grow in step with the health it is credited against and no faster. S5 M6d: read on the wave's
        /// own mean alone, the film grew with the wave's multiplier while the carried part of the stream did not, and
        /// a wave bought with sprayers (a regrower and plate in one wave is what makes the purse buy them) read
        /// lighter as its creatures grew tougher: Molten Stair Psycho wave 38 fell from 1.02 at a tenth of its health
        /// to 0.30 at three times (Round83Tests). The share of the stream the film takes is now the planned wave's,
        /// as the purchase is (round 83); without carried creatures nothing changes.
        /// </summary>
        public float FilmBody
        {
            get
            {
                if (GroundCount <= 0)
                {
                    return 0f;
                }

                float body = StreamArmour.Health / GroundCount;
                float own = StreamHealth - CarriedHealth;
                if (CarriedHealth <= 0f || own <= 0f || OverPlan <= 0f)
                {
                    return body;
                }

                float planned = own / OverPlan;
                return body / OverPlan * StreamHealth / (planned + CarriedHealth);
            }
        }

        public float BossHealth;
        public float AirHealth;

        /// <summary>
        /// The part of <see cref="StreamHealth"/> and of <see cref="BossHealth"/> whose creatures are on the air layer too
        /// (the Wisp, the Core Wisp): all of the ground a gun that only aims up can reach (round 88a's rule in the game,
        /// round 88b in the model).
        /// </summary>
        public float StreamSkyHealth;
        public float BossSkyHealth;

        /// <summary>
        /// The share of the ground stream a gun with these target layers reaches: all of it for a gun that aims at the
        /// ground, the creatures of both layers for one that only aims up (<see cref="Layer.CanHit"/>), nothing otherwise.
        /// Read on the wave's own creatures: what earlier waves left on the road (<see cref="CarriedHealth"/>) counts as the
        /// same mix, so the share does not move with the wave's health multiplier and a tougher wave can never read as
        /// lighter (Round83Tests).
        /// </summary>
        public float StreamShareFor(int targets) => ShareFor(targets, StreamSkyHealth, StreamHealth - CarriedHealth);

        /// <summary>As <see cref="StreamShareFor"/> for the bosses on the ground.</summary>
        public float BossShareFor(int targets) => ShareFor(targets, BossSkyHealth, BossHealth);

        // Health of the wave's own ground stream and of its bosses per creature family (by the family's number), for the
        // plans that read the family table. Family 0 (none) is not kept: its factor is one.
        private readonly List<float> _streamFamilies = new List<float>();
        private readonly List<float> _bossFamilies = new List<float>();

        // Health of the ground stream a blast does not reach because its pack shelters it, per family (family 0 included).
        private readonly List<float> _streamSheltered = new List<float>();

        /// <summary>
        /// What a tower's fire on the wave's ground stream is multiplied by through the creatures' families: the mean
        /// of its family factors over the stream's health (a Laser on a stream that is half Wisps: 1.25). One for a
        /// tower without family rows and for a wave without such creatures.
        /// </summary>
        public float StreamFamilyLift(TowerStats tower) => FamilyLift(tower, _streamFamilies, StreamHealth - CarriedHealth) - Sheltered(tower);

        /// <summary>As <see cref="StreamFamilyLift"/> for the wave's bosses.</summary>
        public float BossFamilyLift(TowerStats tower) => FamilyLift(tower, _bossFamilies, BossHealth);

        // The part of a blast gun's fire that the huddled packs of the stream take the sting out of; zero for every other gun.
        private float Sheltered(TowerStats tower)
        {
            float all = StreamHealth - CarriedHealth;
            if (!tower.IsBlast || all <= 0f)
            {
                return 0f;
            }

            float lost = 0f;
            for (int family = 0; family < _streamSheltered.Count; family++)
            {
                lost += Math.Min(1f, _streamSheltered[family] / all) * tower.FamilyFactor(family);
            }

            return lost;
        }

        private static float FamilyLift(TowerStats tower, List<float> families, float all)
        {
            if (tower.FamilyFactors == null || all <= 0f)
            {
                return 1f;
            }

            float lift = 1f;
            for (int family = 1; family < families.Count; family++)
            {
                lift += Math.Min(1f, families[family] / all) * (tower.FamilyFactor(family) - 1f);
            }

            return lift;
        }

        private static void AddFamily(List<float> families, int family, float health)
        {
            if (family > 0)
            {
                AddHealth(families, family, health);
            }
        }

        private static void AddHealth(List<float> families, int family, float health)
        {
            while (families.Count <= family)
            {
                families.Add(0f);
            }

            families[family] += health;
        }

        private static float ShareFor(int targets, float sky, float all)
        {
            if (Layer.CanHit(targets, Layer.Ground))
            {
                return 1f;
            }

            return Layer.CanHit(targets, Layer.Air) && all > 0f ? Math.Min(1f, sky / all) : 0f;
        }

        /// <summary>Share of the ground defence the stream and the bosses meet (1 = all of it).</summary>
        public float StreamReach = 1f;
        public float BossReach = 1f;

        /// <summary>
        /// Seconds the wave's ground stream is really coming (its spawning less the idle part of every breather,
        /// <see cref="WaveTimeline.ActiveSeconds"/>), and the seconds the gates' hold adds for guns that reach the queue.
        /// </summary>
        public float Span;
        public float GateSeconds;
        public float Window;
        public float BossWindow;

        /// <summary>Seconds of full firepower the bosses' mechanics take away (see <see cref="EnemyStats.MechanicLossSeconds"/>).</summary>
        public float BossMechanicLoss;

        /// <summary>Seconds the bosses spend on the field: the main road at their pace, plus the time a gate holds them.</summary>
        public float BossFight;

        /// <summary>Share of the fight their mechanics take the defence's firepower away (zero without a continent boss).</summary>
        public float BossMechanicShare => BossFight > 0f ? BossMechanicLoss / BossFight : 0f;
        public float AirWindow;
        public float GroundSpeed = 1f;
        public float BossSpeed = 1f;
        public float AirSpeed = 1f;
        public float GroundDensity;
        public float AirDensity;
        public float MeanHealth;
        public float MeanAirHealth;
        public int KillMoney;

        /// <summary>The part its bosses have in the bounties, before the wave's share (<see cref="WaveBounty"/>).</summary>
        public int BossKillMoney;

        // The bounties before the wave's share, which is taken off their sum, as the game does.
        private int _bounties;
        private float _bountyShare = WaveBounty.Full;

        /// <summary>This load with what its bosses pay in this wave of a level (<see cref="BossBounty"/>): a load by itself doesn't know its wave.</summary>
        public WaveLoad SentBy(int wave, int waveCount, BalanceRules rules)
        {
            int paid = (int)Math.Round(BossKillMoney * BossBounty.ShareFor(wave, waveCount, rules));
            _bounties += paid - BossKillMoney;
            BossKillMoney = paid;
            PayBounties();
            return this;
        }

        private void PayBounties() => KillMoney = (int)WaveBounty.Paid(_bounties, _bountyShare);

        public bool HasBoss;

        /// <summary>The wave asks for a counter tower (WaveSpec.CounterCheck).</summary>
        public bool CounterCheck;

        /// <summary>The wave is an air raid (WaveSpec.AirRaid).</summary>
        public bool AirRaid;

        /// <summary>Creatures of the ground stream and bosses in the wave (after the difficulty's count share), for the leak model.</summary>
        public int GroundCount;
        public int BossCount;
        public int AirCount;

        /// <summary>
        /// Structure damage per second one leaked creature does at a gate or the base (mean over the ground stream, over the bosses),
        /// and the base damage one flyer that reaches the end does (mean): what a leak costs the base (<see cref="Leak"/>).
        /// </summary>
        public float GroundStrike;
        public float BossStrike;
        public float AirBaseDamage;

        /// <summary>Round 88n: the mean seconds a flyer of the wave hovers to strike guns and a gate on its way to the base.</summary>
        public float AirHover;

        /// <summary>Structure damage per second one flyer does when it lays siege to the base (mean).</summary>
        public float AirStrike;

        /// <summary>Structure damage per second the queue hammers the trunk gates with: the walkers (up to the rules' attackers) and the bosses apart.</summary>
        public float GateStrike;
        public float BossGateStrike;

        /// <summary>Raw seconds the trunk gates hold the walkers and the bosses, before the towers' usable share.</summary>
        public float GateHold;
        public float BossGateHold;

        /// <summary>The armour of the ground stream, the bosses and the flyers beside their health: how much of a weapon's damage counts, by its armour factor.</summary>
        public readonly ArmourMix StreamArmour = new ArmourMix();
        public readonly ArmourMix BossArmour = new ArmourMix();
        public readonly ArmourMix AirArmour = new ArmourMix();

        /// <summary>
        /// The seconds a gun gets on the bosses out of the time they spend in its reach: the mechanics take away their share
        /// of the fight (a burrow can happen anywhere on the road), never more than the rules' cap (Docs/BOSSES.md).
        /// </summary>
        public float BossSeconds(float inReach, BalanceRules rules) => inReach * (1f - Math.Min(rules.MaxBossMechanicShare, BossMechanicShare));

        public float GroundPressure(float stream, float single)
        {
            float pressure = 0f;
            if (StreamHealth > 0f)
            {
                pressure += Ratio(StreamHealth, stream * StreamReach);
            }

            if (BossHealth > 0f)
            {
                pressure += Ratio(BossHealth, single * BossReach);
            }

            return pressure;
        }

        /// <summary>
        /// The share of a hit this size that lands on the stream: wasted on the wave's own creatures where it is bigger than
        /// they are, whole on what earlier waves carried in. Read on the wave's own mean alone, a wave of paper creatures
        /// between carried tanks took all firepower away, and its pressure rose as its creatures got weaker (round 83).
        /// A weapon that bypasses armour is measured against the body alone (<see cref="ArmourMix.HitCeiling"/>).
        /// </summary>
        public float StreamOverkill(float hit, float armourFactor)
        {
            if (StreamHealth <= 0f)
            {
                return 1f;
            }

            float own = Math.Max(0f, StreamHealth - CarriedHealth);
            return (own * Ledger.Overkill(hit, StreamArmour.MeanHitCeiling(MeanHealth, armourFactor)) + Math.Min(StreamHealth, CarriedHealth)) / StreamHealth;
        }

        public float AirPressure(float air) => AirHealth > 0f ? Ratio(AirHealth, air) : 0f;

        private static float Ratio(float health, float capacity) => capacity <= 0f ? float.PositiveInfinity : health / capacity;

        /// <summary>Where a boss's escorts join its road on average: halfway down the walk they are spread over.</summary>
        public const float SummonStartShare = 0.5f;

        public static WaveLoad Of(LevelInput level, WaveSpec wave, DifficultyStats difficulty, BalanceRules rules) => Of(level, wave, difficulty, rules, -1f);

        /// <summary>As above with the gates at <paramref name="gateHealth"/> each instead of the level's full gate health (the plan model's worn gates; below zero = full).</summary>
        public static WaveLoad Of(LevelInput level, WaveSpec wave, DifficultyStats difficulty, BalanceRules rules, float gateHealth) =>
            Of(level, wave, difficulty, rules, gateHealth, false);

        /// <summary>
        /// As above; with <paramref name="book"/> the creatures carry their book health (the wave's own multiplier and its
        /// boss scale count as one): the wave as a player expects it from the preview, which lists creatures and numbers
        /// and never their toughness. The ledger's player decides its purchase on that load (<see cref="Ledger"/>, round 83).
        /// </summary>
        public static WaveLoad Of(LevelInput level, WaveSpec wave, DifficultyStats difficulty, BalanceRules rules, float gateHealth, bool book)
        {
            var load = new WaveLoad();
            load.Number = wave.Number;
            load.CounterCheck = wave.CounterCheck;
            load.AirRaid = wave.AirRaid;
            float speed = 0f;
            float airSpeed = 0f;
            float bossSpeed = 0f;
            int ground = 0;
            int air = 0;
            int bosses = 0;
            float reachWeighted = 0f;
            float bossReachWeighted = 0f;
            float gateDps = 0f;
            float bossGateDps = 0f;
            float strikeSum = 0f;
            float bossStrikeSum = 0f;
            float airBaseDamage = 0f;
            float airHover = 0f;
            float airStrikeSum = 0f;
            // When the ground stream and the flyers are really coming: a breather is no time the towers can use (round 79).
            var stretches = new List<(float Start, float End)>();
            var airStretches = new List<(float Start, float End)>();
            float scale = difficulty.Health * level.HealthScale * (book ? 1f : wave.HealthMultiplier);
            float bossScale = book ? 1f : wave.BossHealthScale > 0f ? wave.BossHealthScale : 1f;
            load.OverPlan = book ? 1f : wave.HealthMultiplier;
            load._bountyShare = wave.BountyShare;

            bool mends = MendRule.Mends(wave);
            foreach (GroupSpec group in wave.Groups)
            {
                EnemyStats enemy = group.Enemy;
                if (enemy == null)
                {
                    continue;
                }

                int count = enemy.IsBoss ? group.Count : Math.Max(1, (int)Math.Ceiling(group.Count * difficulty.Count));
                // A level's boss only: a continent boss has its own health share per difficulty and never takes a wave's boss scale.
                // S5 M6c: nor its wave's multiplier where the level writes the boss its own (WaveSpec.ContinentBossHealth).
                float own = !enemy.IsBoss ? 1f : !enemy.IsContinentBoss ? bossScale : book ? 1f : wave.ContinentBossOverWave;
                // Round 88p: a plated creature that is no boss carries the difficulty's own factor on body and armour, as spawned.
                float share = difficulty.ShareFor(enemy) * difficulty.PlatedFor(enemy);
                float each = enemy.EffectiveHealth * scale * own * share;
                if (enemy.RegrowPerSecond > 0f)
                {
                    // S5 3.3: what a regrower knits back on the road between the kill zones is body the defence deals twice.
                    each += enemy.Health * scale * own * share * (RegrowFactor(level, enemy, group, rules) - 1f);
                }

                if (mends)
                {
                    // C3: what a weaver's threads give back is body the defence deals twice, as a regrower's.
                    each += enemy.Health * scale * own * share * (MendRule.BodyFactor(wave, group, difficulty, rules) - 1f);
                }

                // C2: fire at a creature that is hidden is fire lost; its body and its plate count for that much more.
                float hidden = enemy.HiddenShare > 0f ? HiddenRule.HealthFactor(enemy, rules) : 1f;
                // C3-F7: ice that lets a share of every hit through counts the same way.
                hidden *= SealRule.HealthFactor(enemy, level, rules);
                each *= hidden;
                float health = each * count;
                float armour = enemy.Armor * scale * own * share * hidden * count;
                if (enemy.IsBoss && enemy.ArmourRegrowPerSecond > 0f)
                {
                    // S5 3.4: a boss's plate that grows back is armour to strip again (a slug that bypasses it never
                    // pays, ArmourMix), unless the level sells the film that blocks healing: the counter is owned.
                    // In the plate's own scale, as the game grows it back (BossAbilities, Regrow).
                    float regrown = PlateRegrown(level, enemy, rules) * scale * own * share * count;
                    health += regrown;
                    armour += regrown;
                    each = health / count;
                }

                float start = group.Delay + group.Stagger * difficulty.Interval;
                float end = group.Delay + (group.Stagger + (count - 1) * group.Interval) * difficulty.Interval;
                int bounty = (int)Math.Round(enemy.Reward * count * level.Income);
                load._bounties += bounty;
                load.BossKillMoney += enemy.IsBoss ? bounty : 0;
                load.HasBoss |= enemy.IsBoss;
                // A flyer besieges the base at its own tempo (round 88n).
                float siegeInterval = enemy.BaseSiegeInterval > 0f ? enemy.BaseSiegeInterval : enemy.AttackInterval;
                float strike = siegeInterval > 0f ? enemy.BlockadeDamage / siegeInterval * difficulty.StructureDamage : 0f;
                float blastFactor = HuddleRule.BlastFactor(enemy, count, group.Interval * difficulty.Interval * enemy.InRangeSpeed);
                load.Groups.Add(new WaveGroup
                {
                    Count = count,
                    BlastFactor = blastFactor,
                    Health = each - armour / count,
                    Armour = armour / count,
                    Speed = enemy.InRangeSpeed,
                    Path = group.Path,
                    Source = group.Source,
                    Nest = group.Nest,
                    IsBoss = enemy.IsBoss,
                    Flies = !Layer.Has(enemy.Layer, Layer.Ground),
                    Layer = enemy.Layer,
                    Family = enemy.Family,
                    Element = enemy.Element,
                });

                if (!Layer.Has(enemy.Layer, Layer.Ground))
                {
                    load.AirHealth += health;
                    load.AirArmour.Add(health - armour, armour);
                    airStretches.Add((start, end));
                    airSpeed += enemy.InRangeSpeed * count;
                    air += count;
                    airBaseDamage += enemy.BaseDamage * count;
                    airHover += enemy.StrikeSeconds * count;
                    airStrikeSum += strike * count;
                    // Round 88b: the brood of a level boss that flies (flyers out of its body) is NOT in the load. Added to the
                    // air health it moved the ledger's purchase and with it the ground pressure of the same wave by a hair as
                    // the creatures grew tougher (Round83Tests.AWavesPressure_NeverFalls_AsItsCreaturesGrowTougher), and the
                    // air side has no stream that joins mid-road. The bots meet that brood; the paper does not.
                    continue;
                }

                float reach = Reach(level.Shape, group, rules);
                if (enemy.IsBoss)
                {
                    load.BossHealth += health;
                    AddFamily(load._bossFamilies, enemy.Family, health);
                    load.BossSkyHealth += Layer.Has(enemy.Layer, Layer.Air) ? health : 0f;
                    load.BossArmour.Add(health - armour, armour);
                    bossReachWeighted += reach * health;
                    bossSpeed += enemy.InRangeSpeed * count;
                    bosses += count;
                    bossGateDps += strike * (enemy.IsContinentBoss ? 1f : rules.BossGateShare);
                    bossStrikeSum += strike * count;
                    // Its walk down the main road is the fight its timed powers run over (the gate hold is not known yet; conservative).
                    float walk = level.Shape.MainLength / Math.Max(0.01f, enemy.InRangeSpeed);
                    load.BossMechanicLoss += (enemy.MechanicLossSeconds + enemy.WardShare * walk) * count;
                    // A continent boss's plated minion walks in as any plated creature does (round 88p); a ruled brood's
                    // health is the rule's own.
                    float summonScale = scale * (!enemy.RuledEscort && enemy.SummonArmor > 0f ? difficulty.PlatedHealth : 1f);
                    float eachSummon = (enemy.SummonHealth + enemy.SummonArmor) * summonScale;
                    // A continent boss calls at a rate; a level boss (round 88b) sends a brood worth the difficulty's share
                    // of its bar over the walk, whatever the creature, and most of it late (BalanceRules.EscortStartShare).
                    int summons = enemy.RuledEscort
                        ? (eachSummon > 0f ? (int)Math.Floor(difficulty.EscortWorth * health / eachSummon) : 0)
                        : (int)Math.Ceiling(enemy.SummonsPerSecond * difficulty.BossEscort * walk) * count;
                    float joins = enemy.RuledEscort ? rules.EscortStartShare : SummonStartShare;
                    if (summons > 0)
                    {
                        // Escorts out of its body: a stream that joins mid-road and keeps coming for the whole walk.
                        float summonArmour = enemy.SummonArmor * summonScale * summons;
                        // A level boss's brood bites a gate with its share (round 88n, BalanceRules.EscortGateShare).
                        float summonStrike = enemy.SummonAttackInterval > 0f ? enemy.SummonBlockadeDamage / enemy.SummonAttackInterval * difficulty.StructureDamage * (enemy.RuledEscort ? rules.EscortGateShare : 1f) : 0f;
                        load.Groups.Add(new WaveGroup
                        {
                            Count = summons,
                            Health = eachSummon - enemy.SummonArmor * summonScale,
                            Armour = enemy.SummonArmor * summonScale,
                            Speed = enemy.SummonSpeed,
                            Path = group.Path,
                            Source = group.Source,
                            StartShare = joins,
                        });
                        load.StreamHealth += eachSummon * summons;
                        load.StreamArmour.Add(eachSummon * summons - summonArmour, summonArmour);
                        reachWeighted += reach * joins * eachSummon * summons;
                        stretches.Add((start, end + walk));
                        speed += enemy.SummonSpeed * summons;
                        ground += summons;
                        gateDps += summonStrike * Math.Min(summons, rules.AttackersPerGate);
                        strikeSum += summonStrike * summons;
                    }

                    continue;
                }

                load.StreamHealth += health;
                AddFamily(load._streamFamilies, enemy.Family, health);
                if (blastFactor < 1f)
                {
                    AddHealth(load._streamSheltered, enemy.Family, health * (1f - blastFactor));
                }

                load.StreamSkyHealth += Layer.Has(enemy.Layer, Layer.Air) ? health : 0f;
                load.StreamArmour.Add(health - armour, armour);
                reachWeighted += reach * health;
                stretches.Add((start, end));
                speed += enemy.InRangeSpeed * count;
                ground += count;
                gateDps += strike * Math.Min(count, rules.AttackersPerGate);
                strikeSum += strike * count;
            }

            float span = WaveTimeline.ActiveSeconds(stretches, rules.Grammar.PauseCredit);
            float airSpan = WaveTimeline.ActiveSeconds(airStretches, rules.Grammar.PauseCredit);
            load.GroundCount = ground;
            load.BossCount = bosses;
            load.AirCount = air;
            load.GroundStrike = ground > 0 ? strikeSum / ground : 0f;
            load.BossStrike = bosses > 0 ? bossStrikeSum / bosses : 0f;
            load.AirBaseDamage = air > 0 ? airBaseDamage / air : 0f;
            load.AirHover = air > 0 ? airHover / air : 0f;
            load.AirStrike = air > 0 ? airStrikeSum / air : 0f;
            load.GroundSpeed = ground > 0 ? speed / ground : 1f;
            load.AirSpeed = air > 0 ? airSpeed / air : 1f;
            load.BossSpeed = bosses > 0 ? bossSpeed / bosses : 1f;
            load.MeanHealth = ground > 0 ? load.StreamHealth / ground : 0f;
            load.MeanAirHealth = air > 0 ? load.AirHealth / air : 0f;
            load.StreamReach = load.StreamHealth > 0f ? reachWeighted / load.StreamHealth : 1f;
            load.BossReach = load.BossHealth > 0f ? bossReachWeighted / load.BossHealth : 1f;
            // Creatures per cell of road: the spawn rate over the walking speed.
            load.GroundDensity = ground > 1 ? ground / Math.Max(1f, span) / load.GroundSpeed : 0f;
            load.AirDensity = air > 1 ? air / Math.Max(1f, airSpan) / load.AirSpeed : 0f;

            float gates = gateHealth < 0f ? level.GateHealth : gateHealth;
            float hold = GateHoldOf(level, gates, gateDps, rules);
            load.GateStrike = gateDps;
            load.BossGateStrike = bossGateDps;
            load.GateHold = hold;
            load.BossGateHold = GateHoldOf(level, gates, bossGateDps, rules);
            load.Span = span;
            load.GateSeconds = hold * rules.GateWindowShare;
            load.Window = span + load.GateSeconds;
            load.BossWindow = load.BossGateHold * rules.GateWindowShare;
            load.BossFight = bosses > 0 ? level.Shape.MainLength / Math.Max(0.01f, load.BossSpeed) + load.BossWindow : 0f;
            load.AirWindow = airSpan;
            load.PayBounties();
            return load;
        }

        /// <summary>
        /// The body a regrowing kind costs the defence, as a factor on its own body (S5 3.3, <see cref="ConditionRule.BodyFactor"/>):
        /// one plus what it knits back on every stretch of its road between two gates that no kill zone holds
        /// (<see cref="BalanceRules.RegrowHeldCells"/> on either side of a gate), weighed by <see cref="BalanceRules.RegrowSpreadShare"/>.
        /// With a film gun on the level's list the film it leaves a zone with holds the regrowth off for the film's
        /// seconds, and no longer: the heal block lasts as long as the film does, in the model as in the game.
        /// </summary>
        public static float RegrowFactor(LevelInput level, EnemyStats enemy, GroupSpec group, BalanceRules rules)
        {
            LevelShape.Lane lane = level.Shape.LaneFor(group.Path) ?? (level.Shape.Lanes.Count > 0 ? level.Shape.Lanes[0] : null);
            if (lane == null || enemy.RegrowPerSecond <= 0f)
            {
                return 1f;
            }

            var gates = new List<float>();
            foreach (LevelShape.Gate gate in level.Shape.Gates)
            {
                if (gate.OnTrunk || gate.PathIndex == lane.PathIndex)
                {
                    gates.Add(gate.Progress * lane.Length);
                }
            }

            gates.Sort();
            float film = FilmSeconds(level);
            float factor = 1f;
            for (int i = 1; i < gates.Count; i++)
            {
                float bare = gates[i] - gates[i - 1] - 2f * rules.RegrowHeldCells;
                float alone = bare / Math.Max(0.01f, enemy.Speed) - film;
                factor += ConditionRule.BodyFactor(enemy.RegrowPerSecond, enemy.RegrowDelay, alone, rules.RegrowSpreadShare) - 1f;
            }

            return factor;
        }

        /// <summary>The longest film a gun on the level's list lays at its first level (the counter the model's player owns); zero without one.</summary>
        public static float FilmSeconds(LevelInput level)
        {
            float seconds = 0f;
            foreach (TowerStats tower in level.Towers)
            {
                seconds = Math.Max(seconds, tower.FilmSeconds);
            }

            return seconds;
        }

        /// <summary>
        /// Armour one boss grows back over its walk down the main road (its Regrow powers), in points: its rate over the
        /// walk, at most its own plate once again (a first reading; the as-played probe measures the boss), times what
        /// healing is worth on it under a film when the level sells a film gun ("counter owned"), else whole.
        /// </summary>
        public static float PlateRegrown(LevelInput level, EnemyStats enemy, BalanceRules rules)
        {
            float walk = level.Shape.MainLength / Math.Max(0.01f, enemy.InRangeSpeed);
            float heal = FilmSeconds(level) > 0f ? enemy.HealFactorUnderFilm(rules) : 1f;
            return Math.Min(enemy.Armor, enemy.ArmourRegrowPerSecond * walk) * heal;
        }

        // The defence a group meets: all of it on the trunk, the separate front's own share off it; creatures from a nest,
        // pool or entrance only meet what lies on the road ahead of where they join.
        private static float Reach(LevelShape shape, GroupSpec group, BalanceRules rules)
        {
            float trunk;
            if (group.Source == 0)
            {
                LevelShape.Lane lane = shape.LaneFor(group.Path);
                trunk = lane != null ? lane.TrunkShare : 1f;
            }
            else if (group.Source == EntranceSource)
            {
                trunk = shape.EntranceRemaining;
            }
            else
            {
                trunk = NestRemaining(shape, group.Nest);
            }

            float share = Math.Min(1f, trunk / Math.Max(0.01f, rules.TrunkReference));
            return share + (1f - share) * rules.FrontEfficiency;
        }

        /// <summary>
        /// The share of the main road ahead of a nest group where it joins: its authored nest's (round 74), else the mean of the
        /// level's nests, as the game draws one per creature.
        /// </summary>
        public static float NestRemaining(LevelShape shape, int nest) =>
            nest > 0 && nest <= shape.NestRemaining.Count ? shape.NestRemaining[nest - 1] : Mean(shape);

        private static float Mean(LevelShape shape)
        {
            if (shape.NestRemaining.Count == 0)
            {
                return 1f;
            }

            float sum = 0f;
            foreach (float remaining in shape.NestRemaining)
            {
                sum += remaining;
            }

            return sum / shape.NestRemaining.Count;
        }

        // Seconds the gates on the main road hold the queue: each one until it breaks, at most the cap.
        private static float GateHoldOf(LevelInput level, float gateHealth, float attackDps, BalanceRules rules)
        {
            if (attackDps <= 0f || gateHealth <= 0f)
            {
                return 0f;
            }

            float total = 0f;
            foreach (LevelShape.Gate gate in level.Shape.Gates)
            {
                if (gate.OnTrunk || gate.PathIndex == (level.Shape.Lanes.Count > 0 ? level.Shape.Lanes[0].PathIndex : 0))
                {
                    total += Math.Min(rules.MaxGateHoldSeconds, gateHealth / attackDps);
                }
            }

            return total;
        }
    }
}
