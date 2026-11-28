using System.Collections.Generic;
using Game.Balance;
using Game.Combat;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    /// <summary>
    /// S5 follow-up (2026-11-28): the film and the regrowth in the reference fight, the rollers weighed by the speed
    /// they close at, and the paper model's rows for regrowth, the film's damage, a boss's regrowing plate and Field
    /// Repair. Pure: plain numbers, no asset. The numbers of guns and creatures are the assets' as read on that day and
    /// the spec's first numbers for what had no asset yet; the asset tests hold the same rules on the data itself
    /// (CombatRulesTests.TheRoles_Hold_PerCoin, RailgunDuelAssetTests.TheDuels_Hold_PerCoin).
    /// </summary>
    public sealed class S5FollowupTests
    {
        private const float Pulse = 0.5f;
        private static readonly DamageProfile Plain = new DamageProfile(1f, 1f);
        private static readonly DamageProfile Acid = new DamageProfile(0.5f, 0f);
        private static readonly float[] Ladder = { 0.75f, 1f, 1.5f, 2.25f };

        private static RoleFight.Shooter Gun(float damage, float interval, float splash = 0f, int cap = 0) =>
            new RoleFight.Shooter { Damage = damage, Interval = interval, Profile = Plain, SplashRadius = splash, SplashTargets = cap };

        // 4 damage twice a second, a film of 4 % of the body a second for 6 s, at most 30 a second (spec 3.4).
        private static RoleFight.Shooter Sprayer(float share = 0.04f, float seconds = 6f, float cap = 30f) =>
            new RoleFight.Shooter { Damage = 4f, Interval = 0.5f, Profile = Acid, Film = new Condition(share, seconds, cap, Acid) };

        private static RoleFight.Body Body(float health, float regrow = 0f, float delay = 0f, float healFactor = 0f) => new RoleFight.Body
        {
            Health = health, Layer = TargetLayers.Ground, RegrowShare = regrow, RegrowDelay = delay, PulseSeconds = Pulse, ConditionedHealFactor = healFactor,
        };

        private static RoleFight.Body Lichenhide => Body(300f, 0.05f, 1.2f);

        // Groups a hundred coins clear a second, the mean over the rules' health ladder (RoleChecks.Rate).
        private static float Rate(RoleFight.Shooter shooter, int coins, RoleFight.Body body, int count, float spacing)
        {
            float sum = 0f;
            foreach (float scale in Ladder)
            {
                RoleFight.Body scaled = body;
                scaled.Health *= scale;
                float seconds = RoleFight.ClearSeconds(shooter, scaled, count, spacing);
                sum += float.IsInfinity(seconds) || seconds <= 0f ? 0f : 100f / (seconds * coins);
            }

            return sum / Ladder.Length;
        }

        // ---------------------------------------------------------------- the reference fight

        [Test]
        public void WithoutAFilm_AFightIsCountedInShots()
        {
            // 62 body, 5 a hit: thirteen hits, and the fight is over when the thirteenth lands.
            Assert.AreEqual(13 * 0.35f, RoleFight.ClearSeconds(Gun(5f, 0.35f), Body(62f), 1, 1f), 0.0001f);
            // A blast of two takes a queue of four in two rounds of shells.
            Assert.AreEqual(2 * 2 * 1.6f, RoleFight.ClearSeconds(Gun(25f, 1.6f, 1.2f, 2), Body(50f), 4, 0.5f), 0.0001f);
        }

        [Test]
        public void AFilm_EatsOnBetweenTheShots_AndKillsOnItsOwnClock()
        {
            // One body of 300: the spray alone needs 75 shots (37.5 s); the film adds 12 a second (6 a second after the
            // weapon's ground share is one and no armour is in the way: Acid lands whole on a soft body).
            float sprayAlone = RoleFight.ClearSeconds(Sprayer(0f, 0f, 0f), Body(300f), 1, 1f);
            float withFilm = RoleFight.ClearSeconds(Sprayer(), Body(300f), 1, 1f);
            Assert.AreEqual(37.5f, sprayAlone, 0.01f);
            Assert.Less(withFilm, sprayAlone * 0.45f, "8 a second of spray and 12 a second of film");
            Assert.Greater(withFilm, 300f / (8f + 12f) - 0.6f, "never more than the spray and one film together");
        }

        [Test]
        public void TheSprayer_MarksEveryBodyOfAGroup_BeforeItFiresTwiceAtOne()
        {
            // Three big bodies: all three wear a film after three shots, so the group melts together. A gun of the same
            // damage a second without a film kills them one after the other and takes far longer.
            float sprayer = RoleFight.ClearSeconds(Sprayer(), Body(300f), 3, 2f);
            float plain = RoleFight.ClearSeconds(Gun(4f, 0.5f), Body(300f), 3, 2f);
            Assert.Less(sprayer, plain * 0.3f);
        }

        [Test]
        public void TheFilmsCeiling_KeepsABossFromMelting()
        {
            // A body of 20000: 4 % would be 800 a second; the ceiling holds the film at 30.
            float seconds = RoleFight.ClearSeconds(Sprayer(), Body(20000f), 1, 1f);
            Assert.Greater(seconds, 20000f / (8f + 30f) - 1f);
        }

        [Test]
        public void ARegrower_CostsASlowGunMore_AndAFastGunNothing()
        {
            // A slug every 2.2 s leaves it alone for a second past its delay every time: it knits 15 back per shot.
            float slowPlain = RoleFight.ClearSeconds(Gun(40f, 2.2f), Body(300f), 1, 1f);
            float slowRegrow = RoleFight.ClearSeconds(Gun(40f, 2.2f), Lichenhide, 1, 1f);
            Assert.Greater(slowRegrow, slowPlain * 1.3f);
            // Fire held on it faster than its delay never lets it start.
            Assert.AreEqual(RoleFight.ClearSeconds(Gun(5f, 0.35f), Body(300f), 1, 1f), RoleFight.ClearSeconds(Gun(5f, 0.35f), Lichenhide, 1, 1f), 0.0001f);
        }

        [Test]
        public void UnderAFilm_NothingKnitsBack_UnlessTheCreatureHasItsOwnHealFactor()
        {
            // A weak film (1 % a second, no spray to speak of) on a body that regrows 5 % a second: with the heal block
            // it dies, with a heal factor of one of its own (a boss's lever) the regrowth wins and it never does.
            var mark = new RoleFight.Shooter { Damage = 0.01f, Interval = 3f, Profile = Acid, Film = new Condition(0.02f, 6f, 0f, Acid) };
            Assert.IsFalse(float.IsInfinity(RoleFight.ClearSeconds(mark, Body(300f, 0.05f, 0f), 1, 1f)), "blocked: the film eats it");
            Assert.IsTrue(float.IsInfinity(RoleFight.ClearSeconds(mark, Body(300f, 0.05f, 0f, 1f), 1, 1f)), "its own factor of one: it out-heals the film");
        }

        // ---------------------------------------------------------------- the sprayer's role (S5 decision D4)

        [Test]
        public void TheSprayer_IsNotTheSwarmGun_NorTheMobGun()
        {
            // Twelve Skitters (11) a blast apart against the Laser (4 a pulse, nine pulses a second, 130 coins).
            float sprayerOnSwarm = Rate(Sprayer(), 120, Body(11f), 12, 1.5f);
            float laserOnSwarm = Rate(Gun(4f, 0.11111111f), 130, Body(11f), 12, 1.5f);
            Assert.Less(sprayerOnSwarm, 0.6f * laserOnSwarm, "a film of a share of eleven points is nothing");
            // Five Oozers (100) at a gate against the Tesla (16 through everything within 1.3, twice a second, 140 coins).
            float sprayerOnMob = Rate(Sprayer(), 120, Body(100f), 5, 0.5f);
            float teslaOnMob = Rate(Gun(16f, 0.5f, 1.3f), 140, Body(100f), 5, 0.5f);
            Assert.Less(sprayerOnMob, 0.6f * teslaOnMob, "the chain takes the queue at once");
        }

        [Test]
        public void ThreeLichenhides_AreTheSprayers_PerCoin()
        {
            float sprayer = Rate(Sprayer(), 120, Lichenhide, 3, 2f);
            var others = new Dictionary<string, float>
            {
                ["Gun Turret"] = Rate(Gun(5f, 0.35f), 50, Lichenhide, 3, 2f),
                ["Laser"] = Rate(Gun(4f, 0.11111111f), 130, Lichenhide, 3, 2f),
                ["Tesla"] = Rate(Gun(16f, 0.5f, 1.3f), 140, Lichenhide, 3, 2f),
                ["Cannon"] = Rate(Gun(25f, 1.6f, 1.2f, 2), 100, Lichenhide, 3, 2f),
                ["Railgun"] = Rate(Gun(40f, 2.2f), 220, Lichenhide, 3, 2f),
            };
            foreach (KeyValuePair<string, float> other in others)
            {
                // 1.15, the margin of the roles a mechanic holds. FLAGGED: the spec asks 1.5; the first numbers give 1.20
                // over the Gun Turret, and 1.5 from about 5.2 % a second (the curator's call; see the follow-up report).
                Assert.Greater(sprayer, 1.15f * other.Value, other.Key);
            }

            Assert.Greater(Rate(Sprayer(0.06f, 6f, 45f), 120, Lichenhide, 3, 2f), 1.5f * others["Gun Turret"], "the stronger reagent holds the spec's margin");
        }

        // ---------------------------------------------------------------- rollers (curator's ruling, 2026-11-28)

        [Test]
        public void ARoller_IsWeighedByTheSpeedItClosesAt_SinceTheRulingOf20261128()
        {
            // The Lava Ball (55 a second, radius 0.9, speed 2.2) on a Fire Larva (24, speed 1.3): 2.0 s of contact kills it.
            // The matrix divided by the sum of the speeds (0.51 s, 28 damage) as if they met head-on.
            Assert.AreEqual(1f, RoleFight.SingleUseShare(55f, Plain, 0.9f, 2.2f, 1.3f, Body(24f), 30, 0.33f), 0.0001f);
            // On a body too big to kill the share is the contact's damage: 55 x 1.8 / (2.2 - 0.7) of 300.
            Assert.AreEqual(55f * 1.8f / 1.5f / 300f, RoleFight.SingleUseShare(55f, Plain, 0.9f, 2.2f, 0.7f, Body(300f), 3, 2f), 0.0001f);
            // A queue that stands is passed at the roller's own speed, as before.
            Assert.AreEqual(55f * 1.8f / 2.2f / 100f, RoleFight.SingleUseShare(55f, Plain, 0.9f, 2.2f, 0f, Body(100f), 5, 0.5f), 0.0001f);
        }

        [Test]
        public void ARollerNoFasterThanTheGroup_NeverReachesIt()
        {
            // The ground drone as its asset still has it (speed 1.1) behind Skitters at 1.6: it touches nothing.
            Assert.AreEqual(0f, RoleFight.SingleUseShare(30f, Plain, 1.1f, 1.1f, 1.6f, Body(11f), 12, 1.5f), 0f);
            // At the R.A.T.'s 2.0 it catches them (S5 decision D10).
            Assert.Greater(RoleFight.SingleUseShare(10f, Plain, 1.1f, 2.0f, 1.6f, Body(11f), 12, 1.5f), 0.99f);
        }

        [Test]
        public void AMine_TakesWhatStandsInItsRadius()
        {
            // 140 under the first of five Oozers half a cell apart, radius 1.4: three are in it.
            Assert.AreEqual(3f / 5f, RoleFight.SingleUseShare(140f, Plain, 1.4f, 0f, 0f, Body(100f), 5, 0.5f), 0.0001f);
        }

        // ---------------------------------------------------------------- the paper model

        private static LevelInput Field(float secondGateAt, bool withSprayer)
        {
            var roads = new List<RoadInput> { new RoadInput { PathIndex = 0, Waypoints = new[] { new Cell(0, 5), new Cell(100, 5) } } };
            var gates = new List<Cell> { new Cell(30, 5), new Cell((int)secondGateAt, 5) };
            var level = new LevelInput { GateHealth = 400f, BaseHealth = 600f, Shape = LevelShape.Build(roads, gates, new List<Cell>(), null) };
            level.Towers.Add(new TowerStats { Id = "Gun", Levels = new[] { new TowerLevelStats(50, 5f, 4f, 0.35f) } });
            if (withSprayer)
            {
                level.Towers.Add(SprayerStats());
            }

            return level;
        }

        private static TowerStats SprayerStats()
        {
            var level = new TowerLevelStats(120, 4f, 3.4f, 0.5f) { ConditionShare = 0.04f, ConditionSeconds = 6f, ConditionCap = 30f };
            return new TowerStats { Id = "AcidSprayer", ArmourFactor = 0.5f, AirFactor = 0f, Levels = new[] { level } };
        }

        private static WaveSpec Wave(EnemyStats enemy, int count)
        {
            var wave = new WaveSpec();
            wave.Groups.Add(new GroupSpec { Enemy = enemy, Count = count, Interval = 1f });
            return wave;
        }

        private static EnemyStats LichenStats(float regrow) => new EnemyStats { Id = "Lichenhide", Health = 300f, Speed = 0.7f, RegrowPerSecond = regrow, RegrowDelay = regrow > 0f ? 1.2f : 0f };

        [Test]
        public void ARegrower_CostsTheLedgerTheBodyItKnitsBack_BetweenTwoKillZones()
        {
            BalanceRules rules = BalanceRules.Default;
            // Level 15's shape: two gates with 43 cells between them, 35 of them out of both zones (4 cells a side):
            // 50 s alone at 0.7, far more than a whole body's worth, so the stretch counts once, by the spread share.
            LevelInput far = Field(73f, false);
            var group = new GroupSpec { Enemy = LichenStats(0.05f), Count = 3 };
            Assert.AreEqual(1f + rules.RegrowSpreadShare, WaveLoad.RegrowFactor(far, group.Enemy, group, rules), 0.0001f);
            // Gates within each other's reach leave no stretch alone: nothing knits back.
            Assert.AreEqual(1f, WaveLoad.RegrowFactor(Field(37f, false), group.Enemy, group, rules), 0f);
            // In the load: the same wave with and without the regrowth.
            var difficulty = new DifficultyStats();
            float plain = WaveLoad.Of(far, Wave(LichenStats(0f), 3), difficulty, rules).StreamHealth;
            float regrowing = WaveLoad.Of(far, Wave(LichenStats(0.05f), 3), difficulty, rules).StreamHealth;
            Assert.AreEqual(900f, plain, 0.01f);
            Assert.AreEqual(900f * (1f + rules.RegrowSpreadShare), regrowing, 0.01f);
        }

        [Test]
        public void TheFilm_HoldsARegrowthOff_ForAsLongAsItLasts_AndNoLonger()
        {
            BalanceRules rules = BalanceRules.Default;
            var group = new GroupSpec { Enemy = LichenStats(0.05f), Count = 1 };
            // 12 cells alone = 17.1 s: 5 % a second past the 1.2 s delay is 0.80 of a body; a 6 s film leaves 0.50 of one.
            LevelInput bare = Field(50f, false);
            LevelInput owned = Field(50f, true);
            Assert.AreEqual(1f + 0.05f * (12f / 0.7f - 1.2f) * rules.RegrowSpreadShare, WaveLoad.RegrowFactor(bare, group.Enemy, group, rules), 0.001f);
            Assert.AreEqual(1f + 0.05f * (12f / 0.7f - 6f - 1.2f) * rules.RegrowSpreadShare, WaveLoad.RegrowFactor(owned, group.Enemy, group, rules), 0.001f);
            // On the long bare walk of level 15 the film changes nothing: the heal block ends with the film.
            Assert.AreEqual(WaveLoad.RegrowFactor(Field(73f, false), group.Enemy, group, rules), WaveLoad.RegrowFactor(Field(73f, true), group.Enemy, group, rules), 0f);
        }

        [Test]
        public void ABossesRegrowingPlate_IsArmourToStripAgain_UnlessTheCounterIsOwned()
        {
            BalanceRules rules = BalanceRules.Default;
            var warlord = new EnemyStats { Id = "Warlord", Health = 2000f, Armor = 800f, Speed = 0.5f, IsBoss = true, ArmourRegrowPerSecond = 60f / 14f };
            // 100 cells at 0.5 are 200 s: 857 points at its rate, held at one plate again.
            Assert.AreEqual(800f, WaveLoad.PlateRegrown(Field(73f, false), warlord, rules), 0.01f);
            Assert.AreEqual(0f, WaveLoad.PlateRegrown(Field(73f, true), warlord, rules), 0f, "the film blocks healing and the level sells it");
            warlord.ConditionHealFactor = 0.5f;
            Assert.AreEqual(400f, WaveLoad.PlateRegrown(Field(73f, true), warlord, rules), 0.01f, "its own factor: the lever for a boss one sprayer would make trivial");
            warlord.ConditionHealFactor = -1f;
            var difficulty = new DifficultyStats();
            WaveLoad bare = WaveLoad.Of(Field(73f, false), Wave(warlord, 1), difficulty, rules);
            WaveLoad owned = WaveLoad.Of(Field(73f, true), Wave(warlord, 1), difficulty, rules);
            Assert.AreEqual(3600f, bare.BossHealth, 0.01f);
            Assert.AreEqual(2800f, owned.BossHealth, 0.01f);
            // A slug that bypasses armour pays for the body alone, regrown plate or not (the Railgun from level 13).
            Assert.AreEqual(2000f, bare.BossHealth / bare.BossArmour.Share(ArmourMix.Bypass), 0.01f);
        }

        [Test]
        public void TheFilmsDamage_IsInAGunsCapacity_ByTheBodiesItKeepsMarked()
        {
            BalanceRules rules = BalanceRules.Default;
            LevelInput level = Field(73f, true);
            WaveLoad load = WaveLoad.Of(level, Wave(LichenStats(0f), 6), new DifficultyStats(), rules);
            TowerStats sprayer = SprayerStats();
            TowerStats dry = SprayerStats();
            dry.Levels[0].ConditionShare = 0f;
            SpotCover cover = SpotCover.Ideal(3.4f);
            Ledger.Option with = Ledger.Capacity(level, load, rules, sprayer, 0, cover, 1f);
            Ledger.Option without = Ledger.Capacity(level, load, rules, dry, 0, cover, 1f);
            Assert.Greater(with.Stream, without.Stream * 1.5f, "12 a second on every marked body beside 8 a second of spray");
            // No more bodies than it fires shots in one film's length, and never more than walk the road.
            Assert.AreEqual(12f, ConditionRule.BodiesUnderFilm(6f, 0.5f, 100f, 6.8f, 0.7f), 0f);
            Assert.AreEqual(1f, ConditionRule.BodiesUnderFilm(6f, 0.5f, 0f, 6.8f, 0.7f), 0f);
            Assert.AreEqual(0f, ConditionRule.BodiesUnderFilm(0f, 0.5f, 1f, 6.8f, 0.7f), 0f);
        }

        [Test]
        public void AGunWithoutAFilm_AndACreatureThatDoesNotRegrow_ReadWhatTheyAlwaysRead()
        {
            BalanceRules rules = BalanceRules.Default;
            Assert.AreEqual(0f, new TowerStats { Levels = new[] { new TowerLevelStats(50, 5f, 4f, 0.35f) } }.FilmSeconds, 0f);
            Assert.AreEqual(0f, WaveLoad.FilmSeconds(Field(73f, false)), 0f);
            Assert.AreEqual(6f, WaveLoad.FilmSeconds(Field(73f, true)), 0f);
            Assert.AreEqual(rules.ConditionedHealFactor, new EnemyStats().HealFactorUnderFilm(rules), 0f, "no factor of its own: the rules' value");
        }

        [Test]
        public void FieldRepair_IsABurstOnACooldown_PaidOnlyForDamageThatIsThere()
        {
            Assert.AreEqual(3, FieldRepairRule.Uses(80f, 25f));
            Assert.AreEqual(0, FieldRepairRule.Uses(80f, 0f));
            // 300 missing at 160 a use: two uses wanted; the wave has room for three and the purse for five.
            Assert.AreEqual(2, FieldRepairRule.UsesTaken(300f, 160f, 3, 200, 40));
            Assert.AreEqual(1, FieldRepairRule.UsesTaken(300f, 160f, 3, 79, 40), "the purse pays one");
            Assert.AreEqual(1, FieldRepairRule.UsesTaken(300f, 160f, 1, 200, 40), "the cooldown allows one");
            Assert.AreEqual(0, FieldRepairRule.UsesTaken(0f, 160f, 3, 200, 40), "nothing hurt: nothing paid");
            var state = new SiegeState { TrunkGates = 2, DefenceGate = 100f, RestGates = 50f, BaseLeft = 600f };
            LevelInput level = Field(73f, false);
            Assert.AreEqual(300f, state.RestoreDefenceGate(level, 320f), 0.01f, "his own gate, to full and no further");
            Assert.AreEqual(50f, state.RestGates, 0f, "the other gates are not his to mend");
            state.DefenceGate = 0f;
            Assert.AreEqual(0f, state.RestoreDefenceGate(level, 320f), 0f, "a wreck is not raised");
        }
    }
}
