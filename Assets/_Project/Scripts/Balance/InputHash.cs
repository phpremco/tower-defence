using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Game.Balance
{
    /// <summary>
    /// A fingerprint of everything the balance model reads (towers, creatures, difficulties, upgrades, levels with their
    /// maps, gadgets and drones, the rules). The calibration stores the hash of the inputs it was fitted on; every stage
    /// compares it with the current one and reports a stale calibration instead of reusing it silently (round 22).
    /// Waves are left out on purpose: the builder re-solves them against a frozen calibration.
    /// </summary>
    public static class InputHash
    {
        private const uint Offset = 2166136261;
        private const uint Prime = 16777619;

        // The families that existed before the hash knew any (energy, fire) stay out of it, so no stored hash moves; every
        // later one is written where a wave sends it, with what each gun is worth on it.
        private const int LastUnhashedFamily = 2;

        public static string Of(CampaignModel model)
        {
            var text = new StringBuilder();
            bool clings = false;
            bool hides = false;
            var families = new SortedSet<int>();
            foreach (KeyValuePair<string, TowerStats> pair in Sorted(model.Towers))
            {
                TowerStats t = pair.Value;
                text.Append(t.Id).Append(t.Targets).Append(F(t.Splash)).Append(t.SplashTargets).Append(F(t.GroundFactor)).Append(F(t.AirFactor)).Append(F(t.ArmourFactor)).Append(F(t.SellRefund)).Append(t.IsSupport).Append(t.BlocksGround).Append(t.IsBaseDefence);
                foreach (TowerLevelStats level in t.Levels)
                {
                    text.Append(level.Cost).Append(F(level.Damage)).Append(F(level.Range)).Append(F(level.Interval)).Append(F(level.Slow));
                    // Only a level that names a cap enters the text, so the hash of every tower without one stands (round 88b).
                    if (level.SplashTargets > 0)
                    {
                        text.Append("b").Append(level.SplashTargets);
                    }

                    // S5: only a level that lays a film adds it, so no stored hash moves.
                    if (level.ConditionShare > 0f)
                    {
                        text.Append("c").Append(F(level.ConditionShare)).Append(F(level.ConditionSeconds)).Append(F(level.ConditionCap));
                        clings = true;
                    }
                }
            }

            foreach (KeyValuePair<string, EnemyStats> pair in Sorted(model.Enemies))
            {
                EnemyStats e = pair.Value;
                text.Append(e.Id).Append(e.Layer).Append(F(e.Health)).Append(F(e.Armor)).Append(F(e.Speed)).Append(F(e.FightSpeed)).Append(e.Reward).Append(F(e.BlockadeDamage)).Append(F(e.AttackInterval)).Append(e.IsBoss).Append(F(e.MechanicLossSeconds)).Append(F(e.WardShare)).Append(F(e.SummonsPerSecond)).Append(F(e.SummonHealth)).Append(F(e.SummonArmor)).Append(F(e.BaseSiegeInterval)).Append(F(e.StrikeSeconds));
                // S5: only a creature that regrows adds its regrowth, so no stored hash moves.
                if (e.RegrowPerSecond > 0f)
                {
                    text.Append("g").Append(F(e.RegrowPerSecond)).Append(F(e.RegrowDelay));
                    clings = true;
                }

                // S5 follow-up: a boss's regrowing plate and its own heal factor under a film, only where it has them.
                if (e.ArmourRegrowPerSecond > 0f)
                {
                    text.Append("p").Append(F(e.ArmourRegrowPerSecond)).Append(F(e.ConditionHealFactor));
                    clings = true;
                }

                // C2: only a creature that hides adds its window, so no stored hash moves.
                if (e.HiddenShare > 0f)
                {
                    text.Append("h").Append(F(e.HiddenShare)).Append(F(e.HiddenBlastShare));
                    hides = true;
                }

                // C3: only a creature that huddles, or of a family younger than the hash, adds it.
                // C3-B1: only a creature that mends adds its threads.
                if (e.MendThreads > 0)
                {
                    text.Append("m").Append(e.MendThreads).Append(F(e.MendRadius)).Append(F(e.MendSharePerSecond)).Append(F(e.MendLifeShare)).Append(F(e.MendSelfLifeShare)).Append(F(model.Rules.MendTakenShare));
                }

                // C3-F7: only a creature in clear ice adds it, with what the model makes of it.
                if (e.IsSealed)
                {
                    text.Append("i").Append(F(e.SealShare)).Append(F(model.Rules.SealTakenShare));
                }

                if (e.Huddles)
                {
                    text.Append("u").Append(e.HuddleMates).Append(F(e.HuddleRadius)).Append(F(e.HuddleBlastShare));
                }

                if (e.Family > LastUnhashedFamily)
                {
                    text.Append("k").Append(e.Family);
                    families.Add(e.Family);
                }

                // Only a boss with its own difficulty factors adds them, so every hash made before them stands.
                if (e.DifficultyHealth != null)
                {
                    foreach (KeyValuePair<string, float> factor in Sorted(e.DifficultyHealth))
                    {
                        text.Append(factor.Key).Append(F(factor.Value));
                    }
                }
            }

            foreach (int family in families)
            {
                foreach (KeyValuePair<string, TowerStats> pair in Sorted(model.Towers))
                {
                    text.Append("k").Append(family).Append(pair.Key).Append(F(pair.Value.FamilyFactor(family)));
                }
            }

            foreach (DifficultyStats d in model.Difficulties)
            {
                text.Append(d.Id).Append(F(d.Health)).Append(F(d.Count)).Append(F(d.Interval)).Append(F(d.StructureDamage)).Append(F(d.Income)).Append(F(d.StartMoney)).Append(F(d.BossHealth)).Append(F(d.BossEscort));
            }

            foreach (UpgradeStats u in model.Upgrades)
            {
                text.Append(u.Id).Append(u.Kind).Append(u.TowerId).Append(F(u.BonusPerLevel)).Append(u.Costs.Length);
            }

            text.Append(F(model.Hero.BladeDamage)).Append(F(model.Hero.BladeInterval)).Append(F(model.Hero.GunDamage)).Append(F(model.Hero.GunInterval)).Append(model.Hero.Magazine).Append(F(model.Hero.ReloadSeconds)).Append(F(model.Hero.MaxHealth)).Append(F(model.Hero.GuardShare)).Append(model.Hero.Blocks).Append(F(model.Hero.ReviveSeconds));
            text.Append(F(model.Hero.BladeArmourFactor)).Append(F(model.Hero.GunArmourFactor)).Append(F(model.Hero.GunAirFactor)).Append(F(model.Hero.PulseDamage)).Append(F(model.Hero.PulseCooldown)).Append(F(model.Hero.PulseArmourFactor)).Append(F(model.Hero.RegenPerSecond)).Append(F(model.Hero.RegenDelaySeconds));
            // S5 round B: a perk that widens the blade counts only once it does, so no stored hash moved when the fields came.
            foreach (HeroPerkStats perk in model.Hero.Perks)
            {
                if (perk.MeleeTargets > 1)
                {
                    text.Append(perk.Id).Append(perk.MeleeTargets).Append(F(perk.ExtraTargetShare));
                }

                // C3-B1: the same for a cut whose charge jumps.
                if (perk.ArcTargets > 0 && Granted(model, perk.Id))
                {
                    text.Append(perk.Id).Append('j').Append(perk.ArcTargets).Append(F(perk.ArcShare));
                }

                // C3-F5a: the same for rounds that work on armour.
                if (perk.RangedArmourShare > 0f && Granted(model, perk.Id))
                {
                    text.Append(perk.Id).Append('a').Append(F(perk.RangedArmourShare));
                }

                // Round C2-F1: a shot that passes through counts once a level grants it, so the hero listing the perk
                // before its continent's levels exist moved no stored hash.
                if (perk.RangedTargets > 1 && Granted(model, perk.Id))
                {
                    text.Append(perk.Id).Append('s').Append(perk.RangedTargets).Append(F(perk.RangedExtraShare));
                }
            }
            foreach (LevelFacts facts in model.Facts)
            {
                text.Append(facts.Key).Append(facts.StartingMoney);
                foreach (int coins in facts.RaidStartMoney)
                {
                    text.Append('r').Append(coins);
                }

                // A level's own start energy (S5 Pre-A) is hashed only where one is set, so the levels without keep their stamp.
                for (int d = 0; d < facts.StartEnergy.Length; d++)
                {
                    if (d >= model.Difficulties.Count || facts.StartEnergy[d] != model.Difficulties[d].DroneEnergyStart)
                    {
                        text.Append('e').Append(d).Append(':').Append(facts.StartEnergy[d]);
                    }
                }

                // S5 M8g: a wave's bounty share is an income setting like the start money, so what was measured or searched
                // before it is stale. Only a share below one is hashed, so the stamps from before the field stand.
                for (int d = 0; d < facts.BountyShares.Length; d++)
                {
                    for (int w = 0; w < facts.BountyShares[d].Length; w++)
                    {
                        if (facts.BountyShares[d][w] != WaveBounty.Full)
                        {
                            text.Append("bounty").Append(d).Append(':').Append(w + 1).Append(':').Append(F(facts.BountyShares[d][w])).Append(';');
                        }
                    }
                }

                text.Append(F(facts.HealthScale)).Append(facts.MineCount).Append(facts.Harvest).Append(F(facts.GateHealth)).Append(F(facts.BaseHealth)).Append(F(facts.GateRepairCostPerHealth)).Append(facts.GateRebuildCost);
                text.Append(F(facts.Shape.MainLength)).Append(facts.Shape.Lanes.Count).Append(facts.Shape.Gates.Count);
                if (facts.BaseTurret != null)
                {
                    text.Append(facts.BaseTurret.Id).Append(facts.BaseTurretSides).Append(facts.BaseTurret.Targets);
                    foreach (TowerLevelStats level in facts.BaseTurret.Levels)
                    {
                        text.Append(F(level.Damage)).Append(F(level.Range)).Append(F(level.Interval));
                    }
                }

                // C3-F10: only a level that offers combinations adds them.
                foreach (MergeStats merge in facts.Merges)
                {
                    text.Append("merge").Append(merge.Id).Append(merge.First).Append(merge.Second).Append(merge.Result.Id).Append(merge.Cost);
                    foreach (TowerLevelStats level in merge.Result.Levels)
                    {
                        text.Append(level.Cost).Append(F(level.Damage)).Append(F(level.Range)).Append(F(level.Interval)).Append(level.Jumps);
                    }

                    text.Append(F(merge.Result.ChilledFactor)).Append(F(merge.Result.ChillSeconds)).Append(F(merge.Result.JumpRadius)).Append(F(merge.Result.JumpShare));
                    // C3-F5: a merged gun for the sky is an input through its air share too; only a level that offers one adds it.
                    if (merge.Result.AimsUpOnly)
                    {
                        text.Append("sky").Append(F(merge.Result.AirFactor)).Append(F(merge.Result.ArmourFactor));
                    }
                }

                foreach (GadgetStats g in facts.Gadgets)
                {
                    text.Append(g.Id).Append(g.Kind).Append(g.Cost).Append(F(g.Damage)).Append(F(g.Radius)).Append(F(g.SlowFactor)).Append(F(g.Lifetime));
                    // C2-F4: a decoy's health is its whole worth; written for a decoy only, so every level without one keeps its hash.
                    if (g.Kind == GadgetKind.Decoy)
                    {
                        text.Append(F(g.Health));
                    }
                }

                foreach (DroneStats d in facts.Drones)
                {
                    // A drone's price is a plan input, not a capacity input (round 22d: the repair drone is priced from the fit's own busy share).
                    text.Append(d.Id).Append(d.Role).Append(F(d.Dps)).Append(d.Targets).Append(F(d.RepairPerSecond)).Append(F(d.ArmourFactor)).Append(F(d.AirFactor));
                }

                if (facts.Geometry != null)
                {
                    text.Append(facts.Geometry.GroundSamples).Append(facts.Geometry.Spots.Count).Append(F(facts.Geometry.CellSize));
                    foreach (Cell spot in facts.Geometry.Spots)
                    {
                        text.Append(spot.X).Append(',').Append(spot.Y).Append(F(facts.Geometry.SpotRange(spot))).Append(';');
                    }
                }
            }

            BalanceRules r = model.Rules;
            // S5 follow-up: the rules of the film and the regrowth are read by the ledger only where a film, a regrower
            // or a regrowing plate exists, so they enter the hash only then and no hash stored before them moves.
            if (clings)
            {
                text.Append("cling").Append(F(r.RegrowSpreadShare)).Append(F(r.RegrowHeldCells)).Append(F(r.ConditionPulseSeconds)).Append(F(r.ConditionedHealFactor)).Append(F(r.FilmUpgradeShare)).Append(F(r.BossFilmDamageFactor));
            }

            if (hides)
            {
                text.Append("hidden").Append(F(r.HiddenSplashCredit));
            }

            if (model.Hero != null && model.Hero.FieldRepair != null)
            {
                FieldRepairStats burst = model.Hero.FieldRepair;
                text.Append("fieldrepair").Append(burst.PerkId).Append(F(burst.Fraction)).Append(F(burst.Cooldown)).Append(burst.Cost);
            }

            // Batch C2-L2: the Charged Slash counts once a level grants it (the pattern of Crysium Rounds above).
            if (model.Hero != null && model.Hero.SlashPerkId.Length > 0 && Granted(model, model.Hero.SlashPerkId))
            {
                text.Append("slash").Append(model.Hero.SlashPerkId).Append(F(model.Hero.SlashDamage)).Append(F(model.Hero.SlashPeriod)).Append(F(model.Hero.SlashBusySeconds)).Append(F(model.Hero.SlashArmourFactor));
            }

            text.Append(F(r.Utilisation)).Append(F(r.HumanUtilisation)).Append(F(r.MaxSplashTargets)).Append(F(r.HeroShare)).Append(F(r.GateWindowShare)).Append(F(r.MaxGateHoldSeconds)).Append(F(r.BossGateShare)).Append(F(r.EscortGateShare)).Append(F(r.AirHoverCover)).Append(F(r.GroundStrikeCover)).Append(F(r.CarriedShare)).Append(F(r.FrontEfficiency)).Append(string.Join(",", System.Array.ConvertAll(r.SplitFrontWalkers, F))).Append(string.Join(",", System.Array.ConvertAll(r.SplitFrontBoss, F))).Append(F(r.TrunkReference)).Append(r.AttackersPerGate).Append(F(r.BossWaveCap)).Append(r.ShockwaveCrowd).Append(F(r.ArmorThreatShare));
            text.Append(F(r.HumanBossUtilisation));
            foreach (float over in r.BossOverRegular)
            {
                text.Append(F(over));
            }

            text.Append(F(r.BossWaveShare));
            // Round 88b: the escort rule of a level boss.
            text.Append("escort").Append(F(r.EscortStartWeight)).Append(F(r.EscortEndWeight)).Append(F(r.EscortHeavyShare)).Append(F(r.EscortMostOfWorth)).Append(F(r.EscortBountyShare));
            foreach (DifficultyStats d in model.Difficulties)
            {
                text.Append(F(d.EscortWorth));
            }

            // Round 88p: the plated creatures' own health factor per difficulty (the ledger's loads carry it).
            text.Append("plated");
            foreach (DifficultyStats d in model.Difficulties)
            {
                text.Append(F(d.PlatedHealth));
            }

            foreach (KeyValuePair<string, EnemyStats> pair in Sorted(model.Enemies))
            {
                if (pair.Value.RuledEscort)
                {
                    text.Append(pair.Key).Append(F(pair.Value.SummonHealth)).Append(F(pair.Value.SummonArmor)).Append(F(pair.Value.SummonSpeed));
                }
            }
            // Round 87: the health formula and the boss formula (the waves follow from them at every solve).
            text.Append(F(r.RampStart)).Append(F(r.RampEnd)).Append(F(r.RushFactor)).Append(F(r.HeavyFactor)).Append(F(r.AirFactor)).Append(F(r.AfterBossFactor)).Append(F(r.BossCrowdFactor)).Append(F(r.PeakFactor)).Append(r.LongLevelWaves).Append(F(r.LongLevelPeakPhase)).Append(r.PeakOnARushBetweenRaids ? 1 : 0);
            // Round 88c: the wave ceiling, the air-raid start money (the purse of 88c) and warning, where a brood comes out.
            text.Append("r88c").Append(F(r.WaveCeiling)).Append(F(r.EscortLeadCells)).Append(F(r.EscortSpacingCells)).Append(r.EscortSlots).Append(F(r.EscortDashFactor));
            foreach (float guns in r.RaidStartGuns)
            {
                text.Append(F(guns));
            }

            // S5 M7b: the length lift. The harvest rule's RichOre and DeepLoad stay out, as every ore rule before
            // them did (MineYield, MineDepletionShare, HarvestLoad).
            text.Append("m7b").Append(r.RampLengthWaves);
            foreach (float power in r.RampLengthPower)
            {
                text.Append(F(power));
            }

            text.Append(F(r.BossBase)).Append(F(r.BossLevelGrowth)).Append(F(r.BossEarlyShare)).Append(F(r.FlyingBossShare));
            foreach (float[] values in new[] { r.PeakPhases, r.BossDifficulty })
            {
                foreach (float value in values)
                {
                    text.Append(F(value));
                }
            }

            return Fnv(text.ToString());
        }

        private static string Fnv(string text)
        {
            uint hash = Offset;
            foreach (char c in text)
            {
                hash ^= c;
                hash *= Prime;
            }

            return hash.ToString("x8", CultureInfo.InvariantCulture);
        }

        // True when some level of the campaign grants the perk as its reward.
        private static bool Granted(CampaignModel model, string perkId) => model.Levels.Exists(level => level.RewardHeroPerkId == perkId);

        private static string F(float value) => value.ToString("R", CultureInfo.InvariantCulture);

        private static SortedDictionary<string, T> Sorted<T>(Dictionary<string, T> source) => new SortedDictionary<string, T>(source, System.StringComparer.Ordinal);
    }
}
