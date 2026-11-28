# Round S5 M5b handover (2026-11-28)

Read `rM5b_status_section.md` first (what changed and why, the guard, the balance table), then `rM5_handover.md`
for the import of levels 15-17 itself.

- **State.** See the last lines of this file for copy-back and calibration. Nothing committed. The stage editor is
  stopped (it ran without graphics this round). Remco's save was never written (MD5s in
  `TowerDefenseWorkers/rM5b/saves_md5_*.txt`).
- **This round**: the harvest correction (cap back at 2, no ore stock, `BalanceRules.MineYield`), the curator's
  rulings on M5, `WaveGrammar.OffARouteFront` (no raid lean on a sealed road), the Fire Larva's stats in the wave
  solve (Ember Shelf's files exist now), three test fixes, a balance replay of 15-17, the guard before and after,
  the re-stamp.
- **Hand-edited assets** (the full generator would write the same from the code beside them, except the two start
  sums, which only the asset and `r88e_start_money_arg.txt` hold): `HarvestDrone.asset` (`_maxActive` 2),
  `Level_C1_15.asset` (Psycho start money 800), `Level_C1_17.asset` (Hard start money 600). Both sums survive
  `ApplyRoundM5` (checked over several applies).
- **Open for the curator**: the FLAGGED skip of Ember Shelf in `RoundATests` (status section, 3); level 15 Psycho
  is too easy and its lever is capped by the boss ladder (status section, 4); levels 15 and 16 are a step easy on
  Medium and Hard because Hard is a cliff there; the harvest pace in the models is still a proxy (status section, 1);
  the nearest ore node is now the only one that is mined much.
- **One line for later**: the ledger misprices packs that regrow (the Lichenhide herd, out of level 16 for now): its
  pressure fell as their health rose (`Scripts/rM5_pressure_lab.cs`).

## Next round (looks of 15-17; nothing of this was started)

1. **Stills of levels 15, 16 and 17**, the contact sheet and Delta E against 1-14: `rM4e_stills.sh` +
   `rM4e_uncull.cs` + `TowerDefenseWorkers/rM4e/contact.py` with three more names. Start the stage with
   `TD_STAGE_GRAPHICS=1`. Each level must look distinct (Remco, 2026-11-27).
2. **The crust still**: Ember Shelf's `RouteCrustView` (`LavaCrust_Sealed` along the closed road, brighter every
   wave, `LavaCrust_Broken` after the break) has never been seen in a still. Take one sealed (early wave), one in
   the countdown, one after the break (Medium breaks at wave 17, Hard and Psycho at 13).
3. **The mining node** after this round: the vein always shows its `_Full` mesh; check one still that no `_Half` or
   `_Empty` piece shows.
4. **M3 view items**: the regrow chevrons, the film on the bar and on the chip (art in `Art/Models/Blender/UI/`).
5. Text leftovers of M5: the Fire Larva's description still names the Cinder Matriarch; `Dlg_L15_Start` is without
   Voss's "same button" line and `Dlg_L16_Surge` is a new text (both accepted by the curator, 2026-11-28).
6. Docs (the curator): `Docs/STATUS.md` 538-539 and `Docs/BALANCE.md` 592 still describe the ore stock.

## Tools

`TowerDefenseWorkers/rM5b/`: `h1_harvest.py`, `h2_tests.py`, `l1_lean.py`, `f1_larva.py`, `b1_comments.py` (the
exact edits, through `rM4f/sub.py`), `play.sh <name> <units>` (records in `pressure_rM5b_<name>_records.txt`),
`tests.sh @classes.txt` (124 classes, `RoundM5Tests` added), `units_guard.txt` (the guard: nodes 2, 7, 8),
`play_*.res`, `tests_final.out`, `restamp.out`, `scripts_before_h1/` (the Scripts folder before the harvest edits).
`rM5/regen.sh <label>` still regenerates 15-17 and dumps the ladder; its md5 check lists `HarvestDrone.asset` and
`en.ui_menus.txt` as changed, which is this round's revert.

**Never run** `stage.sh make` before the copy-back is confirmed below, `PlanSearchTests`, the full generator, the
full EditMode suite or "Tools/Generate/Localisation Tables".

**Tests**: 124 classes run one by one, all green except the known skips (`TowerParityTests` 51, `Round66Tests` 1, `CombatRulesTests` 1); console clean. **Copied back to the project on 2026-11-28 (the open editor was stopped). Project files to delete: none.** Calibration inputs 92f06edb (current).
