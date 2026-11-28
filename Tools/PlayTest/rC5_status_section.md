<!-- Round S5 C5: this text belongs at the end of Docs/STATUS.md (after the S5 C4 section). The agent may not write Docs/. -->

## Round S5 C5: the roster of a first-time player, the HUD's boss line, the length rule written down (2026-11-28)

Not committed. All work in the stage, copied back once at the end. Bot 5, x1, seeds 1-3, the sensible bot and every
searched plan (`pressure_rC5_final_records.txt`: levels 7-10, 234 runs; `pressure_rC5_levels_1_2_records.txt`: levels
1 and 2 on Hard and Psycho, 69 runs).

### 1. Roster: no cell owns the weapon its own level rewards

- **What was wrong.** The paper player and the bots gave a Hard or Psycho cell the level's own reward weapon (round
  22f: "a Hard player cleared the level on Medium first"). The game does not ask for that: every difficulty of an open
  level can be started at once. So Prism Causeway Hard and Psycho were searched and played with the Tesla (the reward of
  that level): the sensible bot built it in 6 of 6 runs there, the Psycho plans in 9 of 9. **Whistling Narrows never
  had it** (round C4's note said levels 7 and 8; the records show level 8 only). Levels 9 and 10 own it rightly.
- **`_availableTowers` is not the fault.** Every level lists its continent's whole roster by design
  (`ProjectGenerator.Templates`); the game filters the list by the save (`LevelBootstrapper`:
  `ProgressService.IsTowerUnlocked`, unless the developer switch "unlock all weapons" is on, which it is not). A
  first-time player cannot build an unowned weapon: on the stage's fresh save the bar of Sparkfield shows the Gun
  Turret, the Cannon and the Laser only (the HUD stills below). Nothing to change in the game or in the level data.
- **The fix, one rule in one place:** `Progression.OwnsRewardOf(rewardLevel, level)` (a reward is owned from the next
  level in campaign order on, on every difficulty). `Progression.StateAt` (the paper player, so the plan search and
  `PlanEvaluator` through `CampaignModel.InputFor`), `CounterAffordability.OwnedTowers` and
  `BalanceProbeTests.OwnedTowers` (the bots) share it. The own-level research and hero perk of the lower clears stay
  with the Hard and Psycho player (round 22f); only the weapon moved. Wave data does not depend on it (waves are
  solved for the Medium player, who never owned the reward): no asset of levels 1-6 moved, no re-stamp.
- **Levels 1-6.** The rule touches Landing Site (reward: Laser) and Glass Meadows (reward: Rocket) on Hard and Psycho.
  The bots never built the reward there; only the four searched plans of Landing Site Hard were built with the Laser
  and were searched again (three plans now). Result against round Pre-A's records: Landing Site Hard nothing wins
  (wave 12) before and after; Psycho the pick whole, a second plan 84-100 % (was 100, 100, 9); Glass Meadows Hard the
  pick whole, the sensible bot two seeds of three (was one); Psycho every plan whole. **No verdict moved.** Levels 3-6
  reward no weapon: untouched.
- **A side effect to know:** the developer switch "open all levels" does not unlock weapons. A save that jumps ahead
  with it plays the later levels with fewer guns than the balance assumes.

### 2. Levels 7-10 under the corrected roster (sensible bot / best searched plan; base left in % per seed, or the wave of the loss)

The plans of all sixteen cells were searched again; the search is deterministic, so only Prism Causeway Hard and
Psycho got new plans.

| Cell | Whistling Narrows | Prism Causeway | Sparkfield | Thousand Steps |
| --- | --- | --- | --- | --- |
| Easy | 100 100 100 / whole: **right** | 100 100 100 / whole: **right** | 100 100 100 / whole: **right** | 100 100 100 / whole: **right** |
| Medium | 100 100 100 / whole: **right**, easy side (the cliff) | 98 100 98 / no plan wins (waves 8-9): **right** | 100 99 99 / one plan whole: **right** | 95 100 96 / three plans whole: **right** |
| Hard | 98 96 98 / whole: **right** | 100 100 100 / one plan whole, three win two seeds: **right**, easy side for the bot | 100 100 100 / two plans whole, two lose: **right** (whole for the bot, as accepted) | 93 98 90 / three plans whole: **right** |
| Psycho | w16 w16 w16 / one plan whole, two win two seeds: **right** | w17 w21 w17 / one plan 89 95 93, another one seed: **right** (after the retune) | 89 w23 w23 / one plan 100 98 100: **right** | w34 w29 w29 / three plans 88-97: **right** |

- **Only Prism Causeway moved.** Hard without the Tesla: the sensible bot keeps the base whole on every seed (97, 94,
  100 with it), three of five plans lose a seed in waves 21-28. Left as it is (Hard is set on the sensible bot; whole
  is the easy side of the bar, as on Sparkfield).
- **Prism Causeway Psycho was too hard without the Tesla**: the sensible bot fell in wave 17 on every seed (65-89 %
  with it) and one plan of four won two seeds. Retuned on the level's own lever: **`WalkerShare` Psycho 1.25 -> 1.1**
  (`CausewayWalkers`). Now the sensible bot still wins no seed (Psycho is set on the plans), one searched plan wins
  every seed with 89-95 % of the base.
- Steps on that cell (each: apply, search, 15-18 runs): walkers 1.15: plans 1 seed of 12; the Roller King on 0.85:
  best plan one seed; waves 13-18 at 0.7 of their crowd: best plan two seeds; the King on 0.7: one seed; walkers 1.1
  (King 1.0, no thinning): shipped. **The King's bar and the crowd of its waves are not the lever there**: the loss
  of wave 17 is the King reaching the base behind walkers the guns cannot clear in time (the base loses 850-970 in
  that wave); Psycho's walkers are 1.55 times Hard's.
- Scalars, Hard's levers, start money and everything on levels 7, 9 and 10: unchanged. `DifficultyScale` untouched.
  Assets moved: `Level_C1_08.asset` (one number) and `Waves_C1_08.asset`.

### 3. The HUD's boss line

- BOSS shows only on the wave that brings a boss (`LevelController`: `BossWave = boss != null`). A boss that outlives
  its wave is named beside the plain wave count, in the warning colour: **"Wave 15/26  ! Core Wisp still alive"**
  (`LevelContext.LingeringBoss`, key `hud.wave_boss_alive` added by hand to `en.ui_level.txt`; the name is the
  creature's own localised name). The line returns to "Wave n/m" the moment the boss dies (`EnemySpawner` raises the
  context's change event on a boss's release).
- Stills at 1280x720 (Sparkfield Hard, the stage with a graphics device, inspected):
  `TowerDefenseWorkers/rC5/stills/hud_boss_wave.png` (wave 14: "Wave 14/26  BOSS" in red) and
  `hud_after.png` (wave 15: the count in white, "! Core Wisp still alive" in red, the boss bar under it). The longer
  line pushes the wave preview about 70 px to the right; it stays clear of the speed buttons.

### 4. The length rule

Written into `rC5_level_guide_section.md` (for `Docs/LEVEL_GUIDE.md`): first guess scalar = old x (new waves / old
waves), then the ladder, then the difficulties on the level's own levers; with the four data points.

### Checks

- Stage compiled clean (the known CS0618 only). EditMode on the stage, all green: RoundC5Tests 4/4 (new),
  ContinentEconomyTests 6/6, BalanceModelTests 16/16, CounterAffordabilityTests 5/5, BalanceLedgerTests 2/2,
  BossFrameworkTests 11/11, BossSignatureTests 14/14, BossRound4cTests 10/10, ContinentFinaleTests 6/6, Round88dTests
  6/6, Round88hTests 8/8, Round88tTests 13/13, DroneLensTests 2/2, MonocultureLedgerTests 1/1, PlayerStateParityTests
  2/2, WorldContentTests 13/13, Continent1ContentTests 11/11, Round66Tests 18/19 (1 skipped, as before),
  LocalisationTests 22/22, LevelRosterTests 4/4, HudKeepOutTests 8/8, WavePreviewTests 14/14, CampaignTests 16/16,
  ProgressTests 4/4, RoundC4Tests 3/3, RoundC2Tests 5/5, RoundCTests 12/12, RoundBTests 14/14, RoundATests 11/11,
  WaveGrammarTests 34/34, WaveFormulaTests 11/11, Round88bWaveTests 4/4, Round88mTests 7/7, Round88nTests 9/9,
  Round88bThreatTests 16/16.
- Tests changed with a dated line: `ContinentEconomyTests` and `BalanceModelTests` (the own reward is not owned on
  any difficulty; they asserted round 22f's rule).
- Bot runs: 234 + 69 + 15 + 15 + 15 + 15 + 18. Remco's save read 79247f8af6604d72dbb86397d34306a4 at the start and
  after every batch.
- `skilled_picks.txt`: Prism Causeway Hard and Psycho replaced, Landing Site Hard's candidates 4 -> 3.
  `start_money_pins.txt`: two dated lines re-describe the unchanged sums of Prism Causeway Hard and Psycho.

### Open

1. Prism Causeway Hard is whole for the sensible bot without the Tesla (the curator asked "some base loss"): the next
   step up would be its thinned stretch 0.6 -> 0.7, not health.
2. The own-level research and perk of the Hard and Psycho player are still round 22f's (a first-time Hard player has
   neither). A curator's call; it would move the expected player of every Hard and Psycho cell.
3. Landing Site Hard: nothing wins (wave 12), unchanged and known.
4. Row D.
