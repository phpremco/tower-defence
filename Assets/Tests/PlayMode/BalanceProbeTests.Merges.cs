using System.Collections.Generic;
using Game.Levels;
using Game.Towers;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// The bot's combinations (C3-F10), the play side of the planner's merge step (Game.Balance.StrategyExecutor): a strategy
    /// with a merge bias weighs two neighbouring guns against the one they become, and the missing half beside a standing
    /// gun, by the same ledger as its other steps. With the bias at zero, which every older strategy has, or on a level that
    /// offers no combination, nothing here does anything.
    /// </summary>
    public sealed partial class BalanceProbeTests
    {
        // The order in which the game looks for the partner beside the chosen gun (PlacementController).
        private static readonly Vector2Int[] BesideSteps = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        /// <summary>A step towards a merged gun: the pair that becomes one, or the half (with its cell) that a gun still needs beside it.</summary>
        private struct MergeChoice
        {
            public CombineRecipe Recipe;
            public Tower Kept;
            public Tower Partner;
            public TowerDefinition Half;
            public Vector2Int Cell;
        }

        private static bool BestMerge(LevelContext context, BuildSpots spots, List<Tower> towers, List<string> owned, LedgerView ledger, List<(string, int)> standing, int current, int purse, int reach,
            BotRun run, ref float bestValue, ref float waitValue, out MergeChoice choice)
        {
            choice = default;
            float bias = run.Strategy.Creative ? run.Strategy.Spec.MergeBias : 0f;
            if (bias <= 0f || context.Recipes.Count == 0)
            {
                return false;
            }

            float now = Cover(ledger, standing, current);
            float nowGround = Cover(ledger, standing, current, true);
            float nowAir = Cover(ledger, standing, current, false);
            var grid = new BuildGrid(context.Level);
            bool found = false;
            foreach (CombineRecipe recipe in context.Recipes)
            {
                if (ledger.Input.Merges.Find(m => m.Id == recipe.name) == null)
                {
                    continue;
                }

                foreach (Tower tower in towers)
                {
                    TowerDefinition missing = !Stands(tower) ? null : tower.Definition == recipe.First ? recipe.Second : tower.Definition == recipe.Second ? recipe.First : null;
                    if (missing == null)
                    {
                        continue;
                    }

                    Tower partner = PartnerOf(context, towers, tower, recipe);
                    var next = new List<(string, int)>(standing);
                    next.Remove((tower.Definition.Id, tower.LevelIndex));
                    if (partner != null)
                    {
                        next.Remove((partner.Definition.Id, partner.LevelIndex));
                        next.Add((recipe.Result.Id, Mathf.Min(tower.LevelIndex, partner.LevelIndex)));
                        float worth = MergeGain(ledger, next, current, (now, nowGround, nowAir), bias) / Mathf.Max(1, recipe.Cost) * SpotQuality(context, spots, tower);
                        if (recipe.Cost > purse)
                        {
                            waitValue = recipe.Cost <= reach ? Mathf.Max(waitValue, worth) : waitValue;
                        }
                        else if (worth > bestValue)
                        {
                            bestValue = worth;
                            choice = new MergeChoice { Recipe = recipe, Kept = tower, Partner = partner };
                            found = true;
                        }

                        continue;
                    }

                    if (missing.BuildCost > purse || towers.Count >= spots.Ground.Count || !owned.Contains(missing.Id) || (run.Strategy.Allowed != null && !run.Strategy.Allowed(missing))
                        || !FreeBeside(context, grid, towers, tower, out Vector2Int beside))
                    {
                        continue;
                    }

                    next.Add((recipe.Result.Id, 0));
                    float value = MergeGain(ledger, next, current, (now, nowGround, nowAir), bias) / Mathf.Max(1, missing.BuildCost + recipe.Cost) * SpotQuality(context, spots, tower);
                    if (value > bestValue)
                    {
                        bestValue = value;
                        choice = new MergeChoice { Recipe = recipe, Kept = tower, Half = missing, Cell = beside };
                        found = true;
                    }
                }
            }

            return found;
        }

        // The bot's Gain with the cover read as eagerly as the strategy combines (StrategyExecutor.Gain).
        private static float MergeGain(LedgerView ledger, List<(string, int)> next, int current, (float Now, float Ground, float Air) before, float eager)
        {
            float ground = Eager(Cover(ledger, next, current, true), eager);
            float air = Eager(Cover(ledger, next, current, false), eager);
            float gain = Mathf.Min(ground, air) - before.Now;
            return gain > 0f ? gain : Mathf.Max(Lift(ground, before.Ground), Lift(air, before.Air)) * OtherSideWeight;
        }

        private static float Eager(float cover, float eager) => cover >= NoThreatCover ? cover : cover * eager;

        private static void TakeMerge(LevelContext context, MergeChoice choice, List<Tower> towers, BotRun run)
        {
            if (choice.Half != null)
            {
                TryBuyAt(context, choice.Half, choice.Cell, towers, run);
                return;
            }

            TryMerge(context, choice.Recipe, choice.Kept, choice.Partner, towers, run);
        }

        // As the game combines (PlacementController.OnCombine), with the bot's own way of putting a gun down: both guns go, one
        // stands in the kept gun's cell at the lower of their levels and carries what both cost.
        private static bool TryMerge(LevelContext context, CombineRecipe recipe, Tower kept, Tower partner, List<Tower> towers, BotRun run)
        {
            if (kept == null || partner == null || !context.Wallet.TrySpend(recipe.Cost))
            {
                return false;
            }

            Vector2Int cell = context.Level.Grid.WorldToCell(kept.Position);
            int level = Mathf.Min(kept.LevelIndex, partner.LevelIndex);
            int inherited = kept.TotalSpent + partner.TotalSpent;
            foreach (Tower half in new[] { kept, partner })
            {
                half.Retire();
                towers.Remove(half);
                Object.Destroy(half.gameObject);
            }

            Tower merged = Put(context, recipe.Result, cell, towers);
            merged.SetLevel(level);
            merged.InheritedValue = inherited;
            run.Purchases++;
            run.Note(Game.Balance.PlanStep.Merge, recipe.name, cell);
            return true;
        }

        private static Tower Put(LevelContext context, TowerDefinition definition, Vector2Int cell, List<Tower> towers)
        {
            var go = new GameObject($"BotTower_{definition.DisplayName}");
            go.transform.position = context.Level.Grid.CellToWorld(cell);
            var tower = go.AddComponent<Tower>();
            go.AddComponent<TowerView>();
            tower.Initialize(definition, context.Targets, context.Projectiles, context.ModifiersFor(definition));
            tower.Register(context.Structures);
            towers.Add(tower);
            return tower;
        }

        private static CombineRecipe RecipeById(LevelContext context, string id)
        {
            foreach (CombineRecipe recipe in context.Recipes)
            {
                if (recipe.name == id)
                {
                    return recipe;
                }
            }

            return null;
        }

        private static Tower PartnerOf(LevelContext context, List<Tower> towers, Tower kept, CombineRecipe recipe)
        {
            if (!Stands(kept))
            {
                return null;
            }

            foreach (Vector2Int step in BesideSteps)
            {
                Tower beside = TowerAt(context, towers, context.Level.Grid.WorldToCell(kept.Position) + step);
                if (Stands(beside) && recipe.Matches(kept.Definition, beside.Definition))
                {
                    return beside;
                }
            }

            return null;
        }

        private static bool FreeBeside(LevelContext context, BuildGrid grid, List<Tower> towers, Tower tower, out Vector2Int cell)
        {
            foreach (Vector2Int step in BesideSteps)
            {
                cell = context.Level.Grid.WorldToCell(tower.Position) + step;
                if (grid.CanBuild(cell) && TowerAt(context, towers, cell) == null && !ServesSealedRoad(context, cell))
                {
                    return true;
                }
            }

            cell = default;
            return false;
        }

        private static bool Stands(Tower tower) => tower != null && tower.IsAlive && !tower.IsWrecked;
    }
}
