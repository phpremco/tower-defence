<!-- Round S5 M5c: belongs at the end of Docs/STATUS.md. The agent may not write Docs/. -->

## Round S5 M5c: looks of levels 15-17, Psycho ladder of 15-17 (2026-11-28)

Not committed. Copy-back: see the last lines of `rM5c_handover.md`. The round was done by two agents: the first
stalled at 15:26 in its test batch (every Unity process on the machine went down at that minute and the Hub came back
at 15:27; `Round65Tests` itself is not a hang, it passes in 23 s), the second finished the tests, these notes and the
copy-back and changed no game file.

### 1. Looks (view and theme data only)

- **Lichen Terraces (15)**: the first still read amber brown, Delta E 10.8 from Basalt Gate. Light `#F2F0B4` at 1.5
  (was `#FFE2B0` at 1.35), mist `#C4D04A` (was `#E0B040`), `GroundLift` 1.9 (was 1.5): yellow green lichen.
- **Ember Shelf (17)**: the first still was black on black, the open road could not be told from the shelf. Ground
  `#40282A`, light `#E8C0A0` at 1.5, sky `#80581E`, fog thinner (0.008), `GroundLift` 3, saturation 15, road tint
  `#C4B4A8` with `RoadLift` 2.2, mist `#E0901C` at 0.8. The road is pale ash on dark red slag; lava and crust stay
  the only bright things.
- **Corroded Basin (16)**: theme untouched.
- **Steam over pools** (`LiquidLifeBuilder`, every level with a liquid): the puff stands on the surface (renderer
  pivot half a puff up; centred, the ground cut its lower half in a straight line: pale boxes over the pools of 15
  and 16), less white in it (0.4, was 0.65) and alpha 0.3 (was 0.4).
- Regenerated for 15-17: terrain albedo and emission, `Theme_C1_15/17`, `Mist_C1_15/17`, the three level assets.
  The dialogue assets were re-saved by the apply (61 files differ from the project; their text was not edited by
  this round).
- **Delta E between neighbours** (`TowerDefenseWorkers/rM5c/delta_e.txt`): 14 -> 15 20.2, 15 -> 16 17.1, 16 -> 17
  25.9. Nearest of all: 15 to Basalt Gate 12.4, 16 to Basalt Gate 15.5, 17 to Longshot Mesa 9.2 (the weakest pair
  of the three; both are warm rock levels).
- **Stills** (`stage/Logs/rM5c/`, contact sheet `TowerDefenseWorkers/rM5c/c1_contact.png`): overview, landmark, gate,
  base and a play still per level; Ember Shelf's crust on Hard sealed (wave 1), hot (wave 12) and broken (wave 13 /
  14), each wide and close; the mining node of level 15 with a harvester at work (`c115_mine*.png`). The second
  agent looked at `c115_overview`, `c115_play_close` and `c117_crust_hot`: 15 is yellow green with a readable stone
  road, on 17 the open road is pale and the crust road glows yellow against red slag. Console 0 errors and 0
  warnings in every still session.
- **Not confirmed in a still by either agent's notes**: the regrow chevrons and the acid film on the bar and the chip
  (M3 view items), and that no `_Half` / `_Empty` piece shows on the vein. The stills exist; nobody wrote the verdict
  down. No code of those views changed this round.

### 2. Psycho ladder of 15-17 (curator: raise the Psycho last bosses of 16 and 17 so the ladder opens, then the walkers)

- `BasinLastBoss` Psycho 1.59 -> **2.02**, `EmberLastBoss` Psycho 1.53 -> **1.94**: both follow Lichen Terraces'
  Psycho floor (19046). Ladder now (`rM5/ladder_c9.out`): 14 14955, 15 19052, 16 19161, 17 19270. The bars:
  Acid Empress on 16 16287, Sky Sovereign on 17 9828 (front 0.85).
- `LichenWalkers` Psycho 1.45 -> **1.85**. Sensible bot, Psycho, seed 1, x1 (`pressure_rM5c_p*_records.txt`):

| Walkers | Level 15 Psycho seed 1 |
| --- | --- |
| 1.45 (M5b) | won 1000 of 1000 |
| 1.7 | won 1000 of 1000 |
| 1.8 | won 1000 of 1000 |
| **1.85** | **lost on wave 30 of 32** |
| 1.9 | lost on wave 27 of 32 |

  Another cliff: a sweep at 1.8, dead at 1.85. 1.85 is the rung that dies latest. One seed only.
- **Side effect, FLAGGED**: Ember Shelf Psycho seed 1 was "won, 149 left" in M5b and is now **lost on the last wave
  (34 of 34)** with the last boss at 1.94 (same result in all five runs of this round). Corroded Basin Psycho is
  unchanged: lost on wave 28 of 38.
- Start money untouched (15 Psycho 800, 17 Hard 600 still in the assets and in `r88e_start_money_arg.txt`).
- `Waves_C1_15/16/17.asset` changed; levels 1-14 not touched by this round.

### 3. Guard, sensible x1 (`pressure_rM5c_final_records.txt`): unchanged against M5b

Shard Ridge Medium 700 / 700 / 700, Shard Ridge Hard lost w16 / 668 / 668, Prism Causeway Medium 800 / 800 / 800,
Sparkfield Hard 900 / 900 / 900.

### 4. Curator ruling applied

`RoundATests`: the Ember Shelf skip reads "Curator-approved 2026-11-28 (S5 M5b)" (comment only).

### 5. Tests

123 classes one by one (`TowerDefenseWorkers/rM5c/tests_final.out`): **1215 passed, 0 failed, 53 skipped** of 1268.
The skips are the known ones (`TowerParityTests` 51, `Round66Tests` 1, `CombatRulesTests` 1); `RoundM3Tests` holds
0 tests, as before. No pin was edited. Stage console after the tests: 0 errors; the warnings are `OnValidate`
messages of assets the tests build in memory. No compile warning.
Classes up to `Round64Tests` ran before the stall (15:23-15:26), `Round65Tests` and the 61 after it at 22:27-22:31,
on the same files (the stage was not edited in between, except `S5_decisions.md`, see the handover).
