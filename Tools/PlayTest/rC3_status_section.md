<!-- Round S5 C3: this text belongs at the end of Docs/STATUS.md (after the S5 C2 section). The agent may not write Docs/. -->

## Round S5 C3: Sparkfield (26 waves) and Thousand Steps (36 waves) balanced (2026-11-27)

Not committed. All work in the stage, copied back once at the end. Bot 5, x1, seeds 1-3, the sensible bot and every
searched plan of the final data (`pressure_rC3_final_records.txt`, 117 runs on one data state).

### 1. Result per cell

| Cell | Sparkfield (26) | Verdict | Thousand Steps (36) | Verdict |
| --- | --- | --- | --- | --- |
| Easy | sensible and 5 plans 3/3, base whole | right (comfortable) | sensible and 5 plans 3/3, base whole | right (comfortable) |
| Medium | sensible 3/3 (100, 99, 99 %); plans: whole, 76-96 %, one loses every seed | right | sensible 3/3 (99, 97, 97 %); four plans whole, one loses every seed | right |
| Hard | sensible 2/3 (whole; lost wave 22); best plan 2/3 (whole; lost wave 23), the other two 1/3 (89 %) | right, on a cliff | sensible 2/3 (78, 94 %; lost wave 24); all three plans 3/3 whole | right for the plain bot, too easy for a searched plan |
| Psycho | sensible 1/3 (89 %); best plan 3/3 (98-100 %), one 2/3, two 0/3 (waves 17-18) | right (easy side for the best plan) | sensible 0/3 (waves 29-34); plans 3/3 with 88-97 % | right |

Order Easy <= Medium <= Hard <= Psycho holds for the sensible bot on both levels (seeds won 3, 3, 2, 1 and 3, 3, 2, 0).

### 2. Levers (final)

| | Scalar (`wave_tuning.txt`) | `WalkerShare` E/M/H/P | `EarlyBossShare` H/P | Start money |
| --- | --- | --- | --- | --- |
| Sparkfield | 0.8 -> **1.5** | 1 / 1 / **1.3** / **1.6** (was 1.5 / 2.4) | Core Wisp (14) **1.12** / 1.5 (was 1 / 1.5) | unchanged 250 / 320 / 250 / 520 |
| Thousand Steps | 1.25 -> **2.1** | 1 / 1 / 2.3 / **2.6** (was 2.5) | Roller King (18) **2.0** / **1.85** (was 1.6 / 1.7) | unchanged 250 / 300 / 370 / 880 |

The long levels pay more in total, so the scalar nearly doubled on both. Hard and Psycho walkers in absolute terms
(scalar x share): Sparkfield 1.2 -> 1.95 and 1.92 -> 2.4; Thousand Steps 2.875 -> 4.83 and 3.125 -> 5.46.
No start money moved (no re-stamp needed); `DifficultyScale` untouched; levels 1-8 untouched.

### 3. The steps (what each lever did)

- **Ladder** (sensible bot at the C2 data, health x1.25 to x2.5, `pressure_rC3_lad1_records.txt`): Sparkfield Medium
  held whole to x2 and lost all at x2.5; Hard flipped at x1.5-1.75; Psycho lost from x1.25. Thousand Steps Medium held
  to x1.75 (94-100 %), lost at x2; Hard held x1.25 (80-88 %), lost at x1.5; Psycho 2/3 at x1.25. Easy whole at x2.5 on both.
- **s1** scalars 1.33 / 1.8, Sparkfield walkers 1.7 / 1.5: Medium whole on both (too easy), Sparkfield Hard lost by
  every plan (too hard), Thousand Steps Hard and Psycho plans whole.
- **s2** scalars 1.5 / 2.1, Sparkfield 1.25 / 1.6, Thousand Steps 2.3 / 2.8 with the Roller King 2.0 / 2.0: both Mediums
  on their bar; Sparkfield Hard best plan whole; Thousand Steps Psycho lost by every plan in wave 22 (too hard).
- **s3** Sparkfield Hard 1.35: nothing wins. Thousand Steps Hard 2.4: sensible 0/3, plans whole; Psycho 2.45 / 1.85:
  plans 62-100 %.
- **s4** Sparkfield Hard 1.3: sensible 3/3 (96-100 %), best plan whole. Thousand Steps Hard 2.6: sensible 0/3, plans
  still whole; Psycho 2.6: plans 88-97 %, sensible 0/3.
- **s5-s7** Sparkfield Hard, the Core Wisp of wave 14 at 1.5, 1.25, 1.12 (walkers 1.3): best plan 1/3, 1/3, 2/3.
  Thousand Steps Hard back to 2.3 (the last share at which the plain bot still wins).

Findings:
- **Sparkfield Hard is a cliff** in both levers: walkers 1.3 -> 1.35 and Core Wisp 1.12 -> 1.25 each take the cell
  from "best plan wins" to "nothing wins"; runs are held whole or lost whole (waves 21-23). The shipped point is the
  one measured that has both bots at two seeds of three.
- **Thousand Steps Hard: the searched plans do not feel the walkers** (whole at 2.3, 2.4 and 2.6) while the sensible bot
  goes from two seeds to none between 2.3 and 2.4. The cell is set on the plain bot. The bar "the best plan is not
  whole on every seed" is NOT met there; the boss is at its cap (2.0). The lever left is start money (370, not tried).
- The health-multiple probe overstates what a scalar does on a level with a second boss (the probe also grows the
  bosses): Thousand Steps Hard lost at probe x1.5 but held at walkers x1.44 with the boss alone.
- A repeat of an unchanged cell gave the identical result three times (Sparkfield Psycho in s2, s3, s4): the probe is
  deterministic on these levels.

### 4. Run length (x1, sensible bot, Medium, game time; the bot never calls a wave early and never pauses)

Sparkfield **9.3 minutes** (26 waves, about 21 s a wave). Thousand Steps **18.7 minutes** (36 waves, about 31 s a wave).
The C2 baseline gave the same on Hard and Psycho within a minute.

### 5. `skip_wave.cs` and the stills in play

- `Tools/PlayTest/skip_wave.cs` compiles again: with developer mode on it raises the game's own
  `FastForwardWaveRequested`; without it, it calls `LevelController.StartNextWave` by reflection (the next wave starts
  on the real path: routes, events, HUD). `r88_shots.sh`'s `skip:<n>` works again.
- Stills (`TowerDefenseWorkers/stage/Logs/rC3/`, not in the project), both reached in play by skipping waves on Medium:
  `c109_strike_mark_hud.png` (wave 12/26: the yellow jagged ring on cell (29,7) beside the first pair of gates),
  `c109_strike_mark_close.png`, `c109_strike_land_a..d.png` (the bolt and the white-yellow flash on the ring),
  `c110_surge_w28_hud.png`, `_b.png` (wave 28/36: "SURGE 960 contacts" in amber under the wave counter; 960 because
  the skips had put 27 waves on the road). Looked at: mark, bolt and surge line all read clearly; console clean.
  Seen and not changed: the lightning has no HUD line of its own (only the ring on the ground, 2 s before the strike);
  the stage plays at 50 frames a second in these scripts (a strike is marked 300 frames after its wave starts).
  `Tools/PlayTest/rC3_strikes.cs` prints the lightning clocks (used to time the stills).

### Checks

- Stage compiled clean (the known CS0618 only); the last apply left every level, wave and calibration asset unchanged.
- EditMode on the stage: RoundC2Tests 5/5, RoundCTests 12/12, RoundBTests 14/14, RoundATests 11/11, WaveGrammarTests
  34/34, WaveFormulaTests 11/11, Round88bWaveTests 4/4, Round88hTests 8/8, WavePreviewTests 14/14,
  Continent1ContentTests 11/11.
- Bot runs: 120 (ladder) + 120 + 81 + 54 + 51 + 117 + 12 + 12 + 117 (final). Remco's save untouched
  (MD5 7f803531a7867697e9d1ef0e204e4145 after every batch).
- `skilled_picks.txt`: Sparkfield's four lines replaced, Thousand Steps' four added (a new picks file is a new bot
  stamp). `start_money_pins.txt`: Sparkfield Hard 250 and Psycho 520 re-described at the long level; Thousand Steps
  Hard 370 and Psycho 880 pinned at the estimator's sums because the cells are measured at them (all dated, marked
  not Remco's numbers).

### Open

1. Thousand Steps Hard for a searched plan (whole on every seed): start money below 370 is the untried lever.
2. Sparkfield Hard's cliff: a smoother cell would need something that hurts without ending the run (a raid on guns,
   a later second boss), not more health.
3. Sparkfield Psycho: the best plan wins every seed (98-100 %) while Hard's best wins two of three; for the plain bot
   the order holds (1/3 against 2/3).
4. C4 (levels 7-8 to 24/28 waves), then row D.
