using System;
using System.Collections.Generic;
using Game.Balance;
using Game.Combat;
using Game.Core;
using Game.Economy;
using Game.Enemies;
using Game.Towers;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// The bridge between the game's definitions and the pure balance model (<c>Game.Balance</c>): turns towers,
    /// creatures, difficulty profiles, upgrades, maps and waves into the model's numbers, and builds the campaign the
    /// ledger and the wave solver judge. The generator, the tests and the BalanceLab tool all go through the same model.
    /// </summary>
    public static class BalanceLedger
    {
        // The pace under the guns where it differs from the walk (0 = the walk): a pack that rages runs faster there,
        // and a walker that stops to strike guns (round 88o) loses the time of its stops on the share of the road
        // where a gun is in its reach (BalanceRules.GroundStrikeCover).
        private static float FightSpeedOf(EnemyDefinition enemy)
        {
            float rage = enemy.Rages ? enemy.RageSpeedMultiplier : 1f;
            float stops = enemy.StopSeconds > 0f ? 1f + BalanceRules.Default.GroundStrikeCover * enemy.StopSeconds / enemy.StrikeRest : 1f;
            return enemy.Rages || stops > 1f ? enemy.AverageSpeed * rage / stops : 0f;
        }

        // A weapon's factor per creature family by the family's number, or null when every family takes the hit as it is.
        private static float[] FamilyFactorsOf(DamageProfile profile)
        {
            var families = (CreatureFamily[])System.Enum.GetValues(typeof(CreatureFamily));
            float[] factors = null;
            foreach (CreatureFamily family in families)
            {
                float factor = profile.Against(family);
                if (Mathf.Approximately(factor, 1f))
                {
                    continue;
                }

                factors = factors ?? NewFactors(families.Length);
                factors[(int)family] = factor;
            }

            return factors;
        }

        private static float[] NewFactors(int count)
        {
            var factors = new float[count];
            for (int i = 0; i < count; i++)
            {
                factors[i] = 1f;
            }

            return factors;
        }

        public static EnemyStats Stats(EnemyDefinition enemy)
        {
            var stats = new EnemyStats
            {
                Id = enemy.name,
                Layer = (int)enemy.Layer,
                Flies = enemy.Flies,
                // An ice armour that soaks part of each hit counts as that much more health to burn through.
                Health = enemy.MaxHealth * (enemy.Boss != null ? enemy.Boss.EffectiveHealthFactor() : 1f),
                Armor = enemy.Armor,
                RegrowPerSecond = enemy.RegrowPerSecond,
                RegrowDelay = enemy.RegrowDelay,
                HiddenShare = enemy.Hidden.HiddenShare,
                HiddenBlastShare = enemy.Hidden.BlastShare,
                HuddleMates = enemy.Huddle.Huddles ? enemy.Huddle.Mates : 0,
                HuddleRadius = enemy.Huddle.Radius,
                HuddleBlastShare = enemy.Huddle.Huddles ? enemy.Huddle.BlastShare : 1f,
                SealShare = enemy.Seal.Seals ? enemy.Seal.DamageShare : 1f,
                MendRadius = enemy.Mend.Mends ? enemy.Mend.Radius : 0f,
                MendThreads = enemy.Mend.Mends ? enemy.Mend.Threads : 0,
                MendSharePerSecond = enemy.Mend.Mends ? enemy.Mend.SharePerSecond : 0f,
                MendLifeShare = enemy.Mend.Mends ? enemy.Mend.LifeShare : 0f,
                MendSelfLifeShare = enemy.Mend.Mends ? enemy.Mend.SelfLifeShare : 0f,
                ArmourRegrowPerSecond = enemy.IsBoss ? ArmourRegrowOf(enemy.Abilities) : 0f,
                ConditionHealFactor = enemy.OwnConditionHealFactor,
                Speed = enemy.AverageSpeed,
                FightSpeed = FightSpeedOf(enemy),
                Reward = enemy.Reward,
                BaseDamage = enemy.BaseDamage,
                AttackDamage = enemy.AttackDamage,
                AttackInterval = enemy.AttackInterval,
                BlockadeDamage = enemy.BlockadeDamage,
                BaseSiegeInterval = enemy.Flies ? enemy.BaseSiegeInterval : 0f,
                StrikeSeconds = enemy.StrikeSeconds,
                IsBoss = enemy.IsBoss,
                Family = (int)enemy.Family,
                Element = (int)enemy.Element,
                MechanicLossSeconds = enemy.Boss != null ? enemy.Boss.FirepowerLossSeconds() : 0f,
                IsContinentBoss = enemy.Boss != null,
            };
            if (enemy.Boss != null)
            {
                AddPowers(stats, enemy.Abilities);
                stats.DifficultyHealth = DifficultyHealthOf(enemy.Boss);
            }
            else if (enemy.IsBoss)
            {
                AddEscort(stats, enemy.Abilities);
            }

            return stats;
        }

        // Armour a boss's Regrow powers give back a second while its plate is damaged: each one's armour per pulse over its interval.
        private static float ArmourRegrowOf(BossAbilityDefinition[] abilities)
        {
            float perSecond = 0f;
            foreach (BossAbilityDefinition ability in abilities)
            {
                if (ability != null && ability.Kind == BossAbilityKind.Regrow && ability.Interval > 0f)
                {
                    perSecond += ability.Damage / ability.Interval;
                }
            }

            return perSecond;
        }

        // A boss's own health factors per difficulty, or null when it lists none (so every difficulty takes the plain share).
        private static Dictionary<string, float> DifficultyHealthOf(BossDefinition boss)
        {
            BossDifficultyHealth[] entries = boss.DifficultyHealth;
            if (entries.Length == 0)
            {
                return null;
            }

            var factors = new Dictionary<string, float>(entries.Length);
            foreach (BossDifficultyHealth entry in entries)
            {
                factors[entry.Difficulty] = entry.Factor;
            }

            return factors;
        }

        // The timed powers of a continent boss as the ledger sees them: wards seal it for a share of the fight, spawn powers send
        // escorts down its road at a rate (the heaviest escort's body stands for the mix when a boss carries several).
        private static void AddPowers(EnemyStats stats, BossAbilityDefinition[] abilities)
        {
            foreach (BossAbilityDefinition ability in abilities)
            {
                if (ability == null)
                {
                    continue;
                }

                stats.WardShare = Math.Min(1f, stats.WardShare + ability.WardShare);
                float rate = ability.MinionsPerSecond;
                if (rate <= 0f)
                {
                    continue;
                }

                EnemyDefinition minion = ability.Minion;
                float body = minion.MaxHealth - minion.Armor;
                if (minion.MaxHealth >= stats.SummonHealth + stats.SummonArmor)
                {
                    stats.SummonHealth = body;
                    stats.SummonArmor = minion.Armor;
                    stats.SummonSpeed = minion.AverageSpeed;
                    stats.SummonBlockadeDamage = minion.BlockadeDamage;
                    stats.SummonAttackInterval = minion.AttackInterval;
                }

                stats.SummonsPerSecond += rate;
            }
        }

        // Round 88b: a level boss's Spawn power runs under the escort rule. The ledger takes the creature it sends; how many
        // come follows from the difficulty's escort worth and the boss's bar (WaveLoad), not from the power's count or interval.
        private static void AddEscort(EnemyStats stats, BossAbilityDefinition[] abilities)
        {
            foreach (BossAbilityDefinition ability in abilities)
            {
                if (ability == null || ability.Kind != BossAbilityKind.Spawn || ability.Minion == null)
                {
                    continue;
                }

                EnemyDefinition minion = ability.Minion;
                stats.RuledEscort = true;
                stats.SummonHealth = minion.MaxHealth;
                stats.SummonArmor = minion.Armor;
                stats.SummonSpeed = minion.AverageSpeed;
                stats.SummonBlockadeDamage = minion.BlockadeDamage;
                stats.SummonAttackInterval = minion.AttackInterval;
                return;
            }
        }

        public static TowerStats Stats(TowerDefinition tower)
        {
            var levels = new TowerLevelStats[tower.MaxLevelIndex + 1];
            for (int i = 0; i < levels.Length; i++)
            {
                TowerLevel level = tower.GetLevel(i);
                // The cap the game fires with at this level (Tower.Shoot reads the same accessor).
                levels[i] = new TowerLevelStats(level.Cost, level.Damage, level.Range, level.FireInterval, level.SlowFactor, level.HealthBonus, tower.SplashTargetsAt(i))
                {
                    ConditionShare = level.ConditionShare, ConditionSeconds = level.ConditionSeconds, ConditionCap = level.ConditionCap,
                    Jumps = tower.EffectAt(i).Jumps,
                };
            }

            ShotEffect effect = tower.EffectAt(0);
            return new TowerStats
            {
                Id = tower.Id,
                Targets = (int)tower.Targets,
                Splash = tower.SplashRadius,
                IsBlast = tower.SplashRadius > 0f && tower.Profile.IsBlast,
                AirFactor = tower.Profile.Air,
                ArmourFactor = Hits.ArmourFactorOf(tower.Profile),
                FamilyFactors = FamilyFactorsOf(tower.Profile),
                SplashTargets = tower.SplashTargetsAt(0),
                SellRefund = tower.SellRefundFraction,
                IsSupport = tower.IsSupport,
                BlocksGround = tower.BlocksGroundEnemies,
                IsBaseDefence = tower.IsBaseDefence,
                Chills = tower.SlowFactor < 1f,
                ChilledFactor = effect.ChilledFactor,
                ChillSeconds = effect.ChilledFactor > 1f ? tower.SlowSeconds : 0f,
                JumpRadius = effect.JumpRadius,
                JumpShare = effect.JumpShare,
                Levels = levels,
            };
        }

        public static DifficultyStats Stats(DifficultyProfile difficulty, int index) => new DifficultyStats
        {
            Id = difficulty.name,
            Index = index,
            Health = difficulty.HealthMultiplier,
            Count = difficulty.CountMultiplier,
            Interval = difficulty.SpawnIntervalMultiplier,
            Research = difficulty.RewardMultiplier,
            Power = difficulty.PowerCurrencyMultiplier,
            // Without the structure damage factor: the model sizes waves against the siege it was calibrated with.
            StructureDamage = difficulty.CalibratedStructureDamage,
            Income = difficulty.IncomeMultiplier,
            StartMoney = difficulty.StartingMoneyMultiplier,
            BossHealth = difficulty.BossHealthShare,
            BossEscort = difficulty.BossEscortShare,
            EscortWorth = difficulty.EscortWorth,
            PlatedHealth = difficulty.PlatedHealth,
            DroneEnergyStart = difficulty.DroneEnergyStart,
            DroneEnergyPerSecond = difficulty.DroneEnergyPerSecond,
            DroneEnergyPerWave = difficulty.DroneEnergyPerWave,
            DroneEnergyCap = difficulty.DroneEnergyCap,
        };

        public static UpgradeStats Stats(UpgradeDefinition upgrade)
        {
            var costs = new int[upgrade.MaxLevel];
            for (int i = 0; i < costs.Length; i++)
            {
                costs[i] = upgrade.CostForNextLevel(i);
            }

            return new UpgradeStats
            {
                Id = upgrade.Id,
                Kind = KindOf(upgrade.Target),
                TowerId = upgrade.TowerId,
                PaidInPower = upgrade.Currency == UpgradeCurrency.PowerCurrency,
                BonusPerLevel = upgrade.BonusPerLevel,
                Costs = costs,
                Continent = upgrade.Continent,
            };
        }

        private static UpgradeKind KindOf(UpgradeTarget target)
        {
            switch (target)
            {
                case UpgradeTarget.TowerDamage:
                    return UpgradeKind.TowerDamage;
                case UpgradeTarget.TowerRange:
                    return UpgradeKind.TowerRange;
                case UpgradeTarget.TowerFireRate:
                    return UpgradeKind.TowerFireRate;
                case UpgradeTarget.BaseHealth:
                    return UpgradeKind.BaseHealth;
                case UpgradeTarget.BaseWeapon:
                    return UpgradeKind.BaseWeapon;
                case UpgradeTarget.BlockadeHealth:
                    return UpgradeKind.GateHealth;
                case UpgradeTarget.HeroDamage:
                    return UpgradeKind.HeroDamage;
                case UpgradeTarget.HeroRegen:
                case UpgradeTarget.HeroArmour:
                    return UpgradeKind.HeroGear;
                default:
                    return UpgradeKind.Other;
            }
        }

        /// <summary>The map as the model sees it: roads, gates, nests and the boss entrance.</summary>
        public static LevelShape Shape(LevelDefinition level)
        {
            var roads = new List<RoadInput>();
            for (int i = 0; i < level.Paths.Length; i++)
            {
                if (!level.Paths[i].Flying)
                {
                    roads.Add(new RoadInput { PathIndex = i, Waypoints = Cells(level.Paths[i].Waypoints) });
                }
            }

            var gates = new List<Cell>();
            foreach (BlockadeSpot spot in level.Blockades)
            {
                gates.Add(new Cell(spot.Cell.x, spot.Cell.y));
            }

            var nests = new List<Cell>();
            foreach (ElementNest nest in level.Nests)
            {
                nests.Add(new Cell(nest.Cell.x, nest.Cell.y));
            }

            Cell? entrance = level.BossEntrance.Kind != EntranceKind.Gate ? new Cell(level.BossEntrance.Cell.x, level.BossEntrance.Cell.y) : (Cell?)null;
            return LevelShape.Build(roads, gates, nests, entrance);
        }

        /// <summary>Cells beside the road (within this many cells) a tower may stand on: the plan model's build spots.</summary>
        public const float BesideRoadCells = 2f;

        /// <summary>
        /// The map for placement: walking and flight routes, gates, the defence gate (the first on the trunk, the ledger's kill
        /// point), every buildable cell beside the road with its reach multiplier from the terrain (<see cref="TerrainBalance"/>).
        /// </summary>
        public static LevelGeometry Geometry(LevelDefinition level)
        {
            var roads = new List<RoadInput>();
            var flights = new List<RoadInput>();
            for (int i = 0; i < level.Paths.Length; i++)
            {
                (level.Paths[i].Flying ? flights : roads).Add(new RoadInput { PathIndex = i, Waypoints = Cells(level.Paths[i].Waypoints) });
            }

            var gates = new List<Cell>();
            foreach (BlockadeSpot spot in level.Blockades)
            {
                gates.Add(new Cell(spot.Cell.x, spot.Cell.y));
            }

            LevelShape shape = Shape(level);
            Cell? defence = null;
            int best = -1;
            for (int i = 0; i < shape.Gates.Count && i < level.Blockades.Length; i++)
            {
                if (shape.Gates[i].OnTrunk && (best < 0 || shape.Gates[i].Progress < shape.Gates[best].Progress))
                {
                    best = i;
                }
            }

            if (best < 0 && level.Blockades.Length > 0)
            {
                best = 0;
            }

            if (best >= 0)
            {
                defence = gates[best];
            }

            var spots = new List<Cell>();
            var grid = new BuildGrid(level);
            var road = new List<Vector2Int>(level.Road.Cells);
            for (int x = 0; x < level.GridSize.x; x++)
            {
                for (int y = 0; y < level.GridSize.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!grid.CanBuild(cell))
                    {
                        continue;
                    }

                    float nearest = float.MaxValue;
                    foreach (Vector2Int roadCell in road)
                    {
                        nearest = Mathf.Min(nearest, Vector2Int.Distance(cell, roadCell));
                    }

                    if (nearest <= BesideRoadCells)
                    {
                        spots.Add(new Cell(x, y));
                    }
                }
            }

            LevelGeometry geometry = LevelGeometry.Build(roads, flights, gates, defence, spots, level.CellSize);
            geometry.SetFronts(Fronts(shape, roads, gates));
            AddSinkholeFronts(level, geometry);
            foreach (Cell spot in spots)
            {
                float multiplier = TerrainBalance.RangeMultiplier(level, new Vector2Int(spot.X, spot.Y));
                if (multiplier != 1f)
                {
                    geometry.SetSpotRange(spot, multiplier);
                }
            }

            return geometry;
        }

        // C2-F6: a sinkhole that comes up behind a gate is a front of its own, held by the gates still ahead of it.
        private static void AddSinkholeFronts(LevelDefinition level, LevelGeometry geometry)
        {
            var cells = new List<Cell>();
            var numbers = new List<int>();
            for (int i = 0; i < level.Nests.Length; i++)
            {
                if (level.Nests[i].IsSinkhole)
                {
                    cells.Add(new Cell(level.Nests[i].Cell.x, level.Nests[i].Cell.y));
                    numbers.Add(i + 1);
                }
            }

            if (cells.Count > 0)
            {
                geometry.AddSinkholeFronts(FrontLedger.SinkholeFronts(geometry.MainRoad, geometry.Gates, cells), numbers);
                // Batch C2-L2: with sinkholes the nest a drawn creature comes up from decides its front.
                var elements = new List<int>();
                var opens = new List<int>();
                foreach (ElementNest nest in level.Nests)
                {
                    elements.Add((int)nest.Element);
                    opens.Add(nest.OpensAtWave);
                }

                geometry.SetNests(elements, opens);
            }
        }

        // Round 88j: a map with no gate on the stretch its roads share and gates of its own on every road is held front by
        // front: each road's first gate is a defence gate. Any shared gate, or a road without one, leaves the one defence gate.
        private static List<(Cell Gate, int Gates, int[] Paths)> Fronts(LevelShape shape, List<RoadInput> roads, List<Cell> gates)
        {
            var fronts = new List<(Cell Gate, int Gates, int[] Paths)>();
            if (roads.Count < 2)
            {
                return fronts;
            }

            foreach (RoadInput road in roads)
            {
                int first = -1;
                int count = 0;
                for (int i = 0; i < shape.Gates.Count && i < gates.Count; i++)
                {
                    if (shape.Gates[i].OnTrunk)
                    {
                        return new List<(Cell Gate, int Gates, int[] Paths)>();
                    }

                    if (shape.Gates[i].PathIndex != road.PathIndex)
                    {
                        continue;
                    }

                    count++;
                    first = first < 0 || shape.Gates[i].Progress < shape.Gates[first].Progress ? i : first;
                }

                if (first < 0)
                {
                    return new List<(Cell Gate, int Gates, int[] Paths)>();
                }

                fronts.Add((gates[first], count, new[] { road.PathIndex }));
            }

            return fronts;
        }

        /// <summary>The gadgets a level sells, as the plan model prices them.</summary>
        public static List<GadgetStats> Gadgets(LevelDefinition level)
        {
            var gadgets = new List<GadgetStats>();
            foreach (Game.PathObjects.PathObjectDefinition item in level.PathObjects)
            {
                if (item == null)
                {
                    continue;
                }

                gadgets.Add(new GadgetStats
                {
                    Id = item.name,
                    Kind = GadgetKindOf(item.Kind),
                    Cost = item.Cost,
                    Damage = item.Damage,
                    Radius = item.Radius,
                    SlowFactor = item.SlowFactor,
                    Lifetime = item.Lifetime,
                    Health = item.Health,
                    Burns = item.Burns,
                });
            }

            return gadgets;
        }

        private static GadgetKind GadgetKindOf(Game.PathObjects.PathObjectKind kind)
        {
            switch (kind)
            {
                case Game.PathObjects.PathObjectKind.Mine: return GadgetKind.Mine;
                case Game.PathObjects.PathObjectKind.SlowField: return GadgetKind.SlowField;
                case Game.PathObjects.PathObjectKind.Decoy: return GadgetKind.Decoy;
                default: return GadgetKind.Other;
            }
        }

        /// <summary>Seconds the level's harvester, without upgrades, takes for one load: the base to the nearest node and back. Zero without ore or drone.</summary>
        public static float HarvestTripSeconds(LevelDefinition level)
        {
            if (level.HarvestDrone == null || level.MineCells.Length == 0)
            {
                return 0f;
            }

            Vector3 home = LevelVisualBuilder.BasePosition(level);
            float nearest = float.PositiveInfinity;
            foreach (Vector2Int cell in level.MineCells)
            {
                Vector3 way = level.Grid.CellToWorld(cell) - home;
                way.y = 0f;
                nearest = Mathf.Min(nearest, way.magnitude);
            }

            return HarvestRule.TripSeconds(nearest, level.HarvestDrone.Speed, level.HarvestDrone.HarvestSeconds);
        }

        /// <summary>The drones a level offers, as the plan model prices them.</summary>
        public static List<DroneStats> Drones(LevelDefinition level)
        {
            var drones = new List<DroneStats>();
            foreach (Game.Drones.DroneDefinition drone in level.Drones)
            {
                if (drone == null)
                {
                    continue;
                }

                drones.Add(new DroneStats
                {
                    Id = drone.name,
                    Role = drone.Kind == Game.Drones.DroneKind.Harvest ? DroneRole.Harvest : drone.Kind == Game.Drones.DroneKind.Repair ? DroneRole.Repair : drone.Kind == Game.Drones.DroneKind.Attack ? DroneRole.Attack : DroneRole.Other,
                    Cost = drone.Cost,
                    EnergyCost = drone.EnergyCost,
                    Dps = drone.FireInterval > 0f ? drone.Damage / drone.FireInterval : 0f,
                    Targets = (int)drone.Targets,
                    ArmourFactor = Hits.ArmourFactorOf(drone.Profile),
                    AirFactor = drone.Profile.Air,
                    RepairPerSecond = drone.RepairPerSecond,
                });
            }

            return drones;
        }

        /// <summary>Index of the first ground path after the main road, or -1: the second road of the waves.</summary>
        public static int SecondRoad(LevelDefinition level)
        {
            for (int i = 1; i < level.Paths.Length; i++)
            {
                if (!level.Paths[i].Flying)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// The whole campaign: levels in map order, every tower, creature and upgrade they use, and the starting set, with the
        /// calibration asset's measured numbers applied (<see cref="BalanceCalibration"/>; null leaves the rules' defaults).
        /// </summary>
        public static CampaignModel Campaign(CampaignCatalog catalog, UpgradeCatalog upgrades, IEnumerable<string> startingTowers, BalanceRules rules, BalanceCalibration calibration)
        {
            CampaignModel model = Campaign(catalog, upgrades, startingTowers, rules);
            calibration?.Apply(model);
            return model;
        }

        /// <summary>The whole campaign without a calibration: every tower at efficiency one, the rules as given.</summary>
        public static CampaignModel Campaign(CampaignCatalog catalog, UpgradeCatalog upgrades, IEnumerable<string> startingTowers, BalanceRules rules)
        {
            var model = new CampaignModel { Rules = rules };
            model.StartingTowers.AddRange(startingTowers);
            for (int d = 0; d < catalog.Difficulties.Count; d++)
            {
                model.Difficulties.Add(Stats(catalog.Difficulties[d], d));
            }

            if (upgrades != null)
            {
                foreach (UpgradeDefinition upgrade in upgrades.Upgrades)
                {
                    model.Upgrades.Add(Stats(upgrade));
                }
            }

            foreach (MapNode node in catalog.Nodes)
            {
                if (node.Level != null)
                {
                    Add(model, node.Level, node.Region, catalog.Difficulties);
                }
            }

            return model;
        }

        // The share of every stored wave, or nothing when they all pay in full.
        private static float[][] BountyShares(LevelDefinition level, IReadOnlyList<DifficultyProfile> difficulties)
        {
            bool any = false;
            var shares = new float[difficulties.Count][];
            for (int d = 0; d < shares.Length; d++)
            {
                WaveDefinition[] waves = level.GetWaves(difficulties[d]) ?? Array.Empty<WaveDefinition>();
                shares[d] = new float[waves.Length];
                for (int w = 0; w < waves.Length; w++)
                {
                    shares[d][w] = waves[w].BountyShare;
                    any |= shares[d][w] != WaveBounty.Full;
                }
            }

            return any ? shares : Array.Empty<float[]>();
        }

        /// <summary>
        /// C2-F1: a level that is on no map node joins the model after the catalog's levels, read as a campaign level is
        /// (the split-base proof map, whose waves are composed as if it came after the last level of its continent).
        /// </summary>
        public static void AddLevel(CampaignModel model, LevelDefinition level, int continent, IReadOnlyList<DifficultyProfile> difficulties)
        {
            Add(model, level, continent, difficulties);
            model.Facts[model.Facts.Count - 1].OutsideCampaign = true;
        }

        // The combinations on a level's list (C3-F10); the model decides per player which of them count (CampaignModel.InputFor).
        private static List<MergeStats> Merges(LevelDefinition level)
        {
            var merges = new List<MergeStats>();
            foreach (CombineRecipe recipe in level.Recipes)
            {
                if (recipe != null && recipe.First != null && recipe.Second != null && recipe.Result != null)
                {
                    merges.Add(new MergeStats { Id = recipe.name, First = recipe.First.Id, Second = recipe.Second.Id, Result = Stats(recipe.Result), Cost = recipe.Cost });
                }
            }

            return merges;
        }

        private static void Add(CampaignModel model, LevelDefinition level, int continent, IReadOnlyList<DifficultyProfile> difficulties)
        {
            var raidStartMoney = new int[difficulties.Count];
            for (int d = 0; d < raidStartMoney.Length; d++)
            {
                raidStartMoney[d] = StartMoneyRule.BeyondBase(level, difficulties[d]);
            }

            var startEnergy = new int[difficulties.Count];
            for (int d = 0; d < startEnergy.Length; d++)
            {
                startEnergy[d] = StartEnergyRule.For(level, difficulties[d]);
            }

            var campaign = new CampaignLevel
            {
                Continent = continent,
                Key = level.name.StartsWith("Level_") ? level.name.Substring(6) : level.name,
                RewardTowerId = level.Reward.NewTower != null ? level.Reward.NewTower.Id : string.Empty,
                RewardHeroPerkId = level.Reward.HeroPerk != null ? level.Reward.HeroPerk.Id : string.Empty,
                RewardRecipeId = level.Reward.NewRecipe != null ? level.Reward.NewRecipe.name : string.Empty,
                Research = level.Reward.ResearchPoints,
                Power = level.Reward.PowerCurrency,
                TargetScale = level.BalanceTargetScale,
            };
            foreach (TowerDefinition tower in level.AvailableTowers)
            {
                campaign.TowerIds.Add(tower.Id);
                model.Towers[tower.Id] = Stats(tower);
            }

            Game.Towers.TowerDefinition blockade = level.Blockades.Length > 0 ? level.Blockades[0].Blockade : null;
            float gateHealth = blockade != null ? blockade.MaxHealth : 0f;
            model.Levels.Add(campaign);
            model.Facts.Add(new LevelFacts
            {
                Key = campaign.Key,
                StartingMoney = level.StartingMoney,
                RaidStartMoney = raidStartMoney,
                StartEnergy = startEnergy,
                BountyShares = BountyShares(level, difficulties),
                HealthScale = level.EnemyHealthScale,
                Shape = Shape(level),
                MineCount = level.MineCells.Length,
                Harvest = level.HarvestDrone != null,
                HarvestTripSeconds = HarvestTripSeconds(level),
                SecondRoad = SecondRoad(level),
                GateHealth = gateHealth,
                GateRepairCostPerHealth = blockade != null ? blockade.RepairCostPerHealth : 0f,
                GateRebuildCost = blockade != null ? blockade.BuildCost : 0,
                Gate = blockade != null ? Stats(blockade) : null,
                BaseHealth = level.BaseHealth,
                StarFractions = level.StarBaseHealthFractions,
                BaseTurret = level.BaseTurret != null ? Stats(level.BaseTurret) : null,
                BaseTurretSides = PlacementController.BaseTurretSides,
                Gadgets = Gadgets(level),
                Drones = Drones(level),
                Geometry = Geometry(level),
                Merges = Merges(level),
            });
            if (level.HarvestDrone != null)
            {
                // Round 88t: nobody pays this any more (a drone costs energy), but the wave ledger keeps taking the
                // harvester's old money worth off the ore. It now stands for the wait: the ledger opens the mines at
                // BalanceRules.MinesOpenFromWave, while the energy for a harvester is there two to six waves later, and
                // the ore missed in that wait is about this sum (Tools/PlayTest/r88t_status_section.md). Counting the ore
                // exactly means solving every wave again; the plan model (PlanEvaluator) does count it exactly.
                model.HarvesterCost = level.HarvestDrone.Cost;
            }

            if (level.Hero != null && level.Hero.Weapon != null)
            {
                model.Hero = new HeroStats
                {
                    BladeDamage = level.Hero.Damage,
                    BladeInterval = level.Hero.StrikeInterval,
                    GunDamage = level.Hero.RangedWeapon != null ? level.Hero.RangedWeapon.Damage : 0f,
                    GunInterval = level.Hero.RangedWeapon != null ? level.Hero.RangedWeapon.AttackInterval : 1f,
                    Magazine = level.Hero.RangedWeapon != null ? level.Hero.RangedWeapon.Magazine : 0,
                    ReloadSeconds = level.Hero.RangedWeapon != null ? level.Hero.RangedWeapon.ReloadSeconds : 0f,
                    MaxHealth = level.Hero.MaxHealth,
                    GuardShare = level.Hero.GuardShare,
                    Blocks = !level.Hero.Flies,
                    ReviveSeconds = level.Hero.ReviveSeconds,
                    BladeArmourFactor = Hits.ArmourFactorOf(level.Hero.Weapon.Profile),
                    GunArmourFactor = level.Hero.RangedWeapon != null ? Hits.ArmourFactorOf(level.Hero.RangedWeapon.Profile) : 1f,
                    GunAirFactor = level.Hero.RangedWeapon != null ? level.Hero.RangedWeapon.Profile.Air : 1f,
                    RegenPerSecond = level.Hero.RegenPerSecond,
                    RegenDelaySeconds = level.Hero.RegenDelaySeconds,
                };
                foreach (Game.Hero.HeroAbilityDefinition ability in level.Hero.Abilities)
                {
                    // Field Repair (S5 3.7) takes the gate repair's slot once its perk is owned: the plan model's burst.
                    if (ability != null && ability.UpgradedBy != null && ability.UpgradedTo != null && ability.UpgradedTo.Kind == Game.Hero.HeroAbilityKind.FieldRepair)
                    {
                        model.Hero.FieldRepair = new FieldRepairStats
                        {
                            PerkId = ability.UpgradedBy.Id, Fraction = ability.UpgradedTo.Fraction, Cooldown = ability.UpgradedTo.Cooldown, Cost = ability.UpgradedTo.MoneyCost,
                        };
                    }

                    // The pulse is the one ability that kills; the gate repair is the plan model's repair step.
                    if (ability != null && ability.Kind == Game.Hero.HeroAbilityKind.Shockwave && ability.RequiresPerk == null)
                    {
                        model.Hero.PulseDamage = ability.Damage;
                        model.Hero.PulseCooldown = ability.Cooldown;
                        model.Hero.PulseArmourFactor = Hits.ArmourFactorOf(ability.Profile);
                        // The Charged Slash (C2-F5) lies on the same button, held: priced once its perk is owned.
                        Game.Hero.HeroAbilityDefinition slash = ability.Held;
                        if (slash != null && slash.RequiresPerk != null && slash.Kind == Game.Hero.HeroAbilityKind.ChargedSlash)
                        {
                            float busy = slash.HoldSeconds + slash.ChargeSeconds;
                            model.Hero.SlashPerkId = slash.RequiresPerk.Id;
                            model.Hero.SlashDamage = slash.Damage;
                            model.Hero.SlashPeriod = slash.Cooldown + busy;
                            model.Hero.SlashBusySeconds = busy;
                            model.Hero.SlashArmourFactor = Hits.ArmourFactorOf(slash.Profile);
                        }
                    }
                }
                foreach (Game.Hero.HeroPerkDefinition perk in level.Hero.Perks)
                {
                    if (perk != null)
                    {
                        model.Hero.Perks.Add(new HeroPerkStats { Id = perk.Id, IntervalMultiplier = perk.RangedIntervalMultiplier, ReloadMultiplier = perk.ReloadMultiplier, MeleeTargets = perk.MeleeTargets, ExtraTargetShare = perk.ExtraTargetShare, RangedTargets = perk.RangedTargets, RangedExtraShare = perk.RangedExtraShare, RangedArmourShare = perk.RangedArmourShare, ArcTargets = perk.ArcTargets, ArcShare = perk.ArcShare });
                    }
                }
            }

            foreach (DifficultyWaves set in level.DifficultyWaves)
            {
                foreach (WaveDefinition wave in set.Waves)
                {
                    foreach (SpawnGroup group in wave.Groups)
                    {
                        if (group.Enemy != null && !model.Enemies.ContainsKey(group.Enemy.name))
                        {
                            model.Enemies[group.Enemy.name] = Stats(group.Enemy);
                        }
                    }
                }
            }
        }

        /// <summary>A stored wave as the model reads it, with the creatures from the model's own table.</summary>
        public static WaveSpec Spec(WaveDefinition wave, IDictionary<string, EnemyStats> enemies)
        {
            var spec = new WaveSpec { StartDelay = wave.StartDelay, HealthMultiplier = wave.HealthMultiplier, BossHealthScale = wave.BossHealthScale, ContinentBossHealth = wave.ContinentBossHealth, BountyShare = wave.BountyShare, CounterCheck = wave.CounterCheck, AirRaid = wave.AirRaid };
            foreach (SpawnGroup group in wave.Groups)
            {
                if (group.Enemy == null)
                {
                    continue;
                }

                if (!enemies.TryGetValue(group.Enemy.name, out EnemyStats enemy))
                {
                    enemy = Stats(group.Enemy);
                    enemies[group.Enemy.name] = enemy;
                }

                spec.Groups.Add(new GroupSpec
                {
                    Enemy = enemy,
                    Count = group.Count,
                    Path = group.PathIndex,
                    Source = (int)group.Source,
                    Interval = group.Interval,
                    Delay = group.Delay,
                    Stagger = group.Stagger,
                });
            }

            return spec;
        }

        /// <summary>The ledger of a level's waves on one difficulty, as they are stored, against the expected player.</summary>
        public static List<WaveLine> Evaluate(CampaignModel model, int levelIndex, LevelDefinition level, DifficultyProfile profile, int difficulty) =>
            Evaluate(model, levelIndex, level, profile, difficulty, null);

        /// <summary>As above; <paramref name="loads"/>, when given, receives every wave's load (see <see cref="Ledger.PressureOf"/>).</summary>
        public static List<WaveLine> Evaluate(CampaignModel model, int levelIndex, LevelDefinition level, DifficultyProfile profile, int difficulty, List<WaveLoad> loads) =>
            Evaluate(model, levelIndex, level, profile, difficulty, loads, model.Rules);

        /// <summary>As above, judged by other rules (the human lens, <see cref="BalanceRules.HumanTowersOnly"/>).</summary>
        public static List<WaveLine> Evaluate(CampaignModel model, int levelIndex, LevelDefinition level, DifficultyProfile profile, int difficulty, List<WaveLoad> loads, BalanceRules rules)
        {
            var waves = new List<WaveSpec>();
            foreach (WaveDefinition wave in level.GetWaves(profile))
            {
                WaveSpec spec = Spec(wave, model.Enemies);
                spec.Number = waves.Count + 1;
                waves.Add(spec);
            }

            return Ledger.Evaluate(model.InputFor(levelIndex, difficulty), waves, model.Difficulties[difficulty], rules, loads);
        }

        private static Cell[] Cells(UnityEngine.Vector2Int[] waypoints)
        {
            var cells = new Cell[waypoints.Length];
            for (int i = 0; i < waypoints.Length; i++)
            {
                cells[i] = new Cell(waypoints[i].x, waypoints[i].y);
            }

            return cells;
        }
    }
}
