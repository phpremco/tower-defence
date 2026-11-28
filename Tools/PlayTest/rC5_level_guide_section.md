<!-- S5 round C5: this text belongs in Docs/LEVEL_GUIDE.md, after "Hard on the sensible bot, and thinning a crowd (S5 round C4)". The agent may not write Docs/. -->

## Lengthening a level, and the roster a cell is measured with (S5 round C5)

### The length rule (accepted by the curator, 2026-11-27)

When a level gets more waves, its level scalar (`wave_tuning.txt`, the level's line; `WaveScriptSpec.TargetScale`) moves
with the wave count. A longer level pays more kill money in total, so the same scalar plays easier.

1. **First guess: new scalar = old scalar x (new waves / old waves).** Write it, apply the level (`ApplyRoundA` /
   `ApplyRoundC`, never the full generator), leave `WalkerShare`, `EarlyBossShare`, `Crowd` and start money as they were.
2. **Then the ladder, always.** Sensible bot, seeds 1-3, the multiples x1 / 1.25 / 1.5 / 1.75 / 2 on every difficulty
   (`r88s_batch.sh <name> "<key>" "0 1 2 3" "1 1.25 1.5 1.75 2" sensible`). The first guess is a starting point, never a
   number to ship unmeasured: the four levels it comes from landed at 0.71, 0.93, 1.07 and 1.15 of it.
3. **Read the ladder per difficulty.** Medium: the scalar is where the sensible bot still wins every seed with nearly all
   of the base (the multiple one step under its first loss tells how far the scalar may go). A level that loses a seed
   one small step above "whole" is a cliff (Whistling Narrows): stop there and take base loss from raids
   (`AirRaidScale`), not from more walker health.
4. **Then the difficulties on the level's own levers**, in this order: `WalkerShare` (Hard on the sensible bot: wins
   every seed, some base lost; Psycho on the searched plans: the best plan wins two seeds of three or more),
   `EarlyBossShare` (a cell that is all or nothing on the second boss), `Crowd` over a stretch of waves, start money
   last (it needs a new pin line). `DifficultyScale` stays frozen.
5. **Re-search the plans of every cell whose data moved** (`rPreA_search.sh "<nodes>" "<difficulties>"` after backing
   up `Plans` and `skilled_picks.txt` outside the project) before reading "the plans".

The four data points (round C4, section 5 of its status text):

| Level | Waves | Scalar shipped | Shipped over the first guess |
| --- | --- | --- | --- |
| Whistling Narrows | 15 -> 24 | 1.3 -> 1.47 | 0.71 (a cliff map; its short scalar was never a measured Medium point) |
| Prism Causeway | 17 -> 28 | 1.05 -> 1.85 | 1.07 |
| Sparkfield | 16 -> 26 | 0.8 -> 1.5 | 1.15 |
| Thousand Steps | 20 -> 36 | 1.25 -> 2.1 | 0.93 |

### The roster of a cell: a first-time player's

- **No cell owns the weapon its own level rewards**, on any difficulty: `Progression.OwnsRewardOf` (a reward is owned
  from the next level in campaign order on). The paper player (`Progression.StateAt`, so the plan search and
  `PlanEvaluator` through `CampaignModel.InputFor`), the counter table (`CounterAffordability.OwnedTowers`) and the bots
  (`BalanceProbeTests.OwnedTowers`) share it. Until round C5 a Hard or Psycho cell owned its level's reward (round 22f:
  "cleared on Medium first"); the game lets anyone start a level on Hard, so the cell must hold without it.
- **`_availableTowers` is the continent's whole roster on every level, by design** (`ProjectGenerator.Templates`): the
  game filters it by the save (`LevelBootstrapper`: `ProgressService.IsTowerUnlocked`), so the bar never shows a weapon
  the player has not been handed. Seeing the reward weapon in a level's list is therefore not a bug; a bot building it is.
- **Consequence for a level that hands out a weapon**: its Hard and Psycho cells are measured without that weapon. A
  level whose own reward is its answer to something (a sky gun on a level with raids) must offer another answer.
- The own-level research and hero perk of the lower clears are still part of the Hard and Psycho player (round 22f);
  only the weapon changed.
- The developer switch "open all levels" does not unlock weapons: a save that skips ahead plays later levels with
  fewer guns than the balance assumes.

### The HUD's boss line

BOSS shows only on the wave that brings a boss (`LevelContext.BossWave`). A boss that outlives its wave is named beside
the plain wave count, in the warning colour ("Wave 21/26  ! Core Wisp still alive", `LevelContext.LingeringBoss`,
`hud.wave_boss_alive`), until it dies. So "a boss on wave N" in a play report is now reliable; "X still alive" several
waves on is the signal to lower `EarlyBossShare`.
