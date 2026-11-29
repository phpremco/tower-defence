# Round S5 M6b handover (2026-11-29)

Read `rM6b_status_section.md` first, then `rM6_handover.md` for the import round it follows.

- **State.** Nothing committed, **not copied back** (a balance round follows on this stage). The stage editor is
  stopped at the end of the round. Remco's saves untouched.
- **This round**: the non-balance reds of M6's final run fixed in the spec, the generator and the views (status
  section 1), three test edits FLAGGED (section 2), the looks of 18-20 (section 3), stills, contact sheet and Delta E.
  No bot games.
- **Left for the balance round** (still red, same reasons as M6): `Round83Tests` (C1_18 scalar 0.66 < 0.7; C1_18
  Hard ground pressure falls, now at wave 31 instead of 36 since its head gates moved a cell) and
  `Round88bThreatTests` (the Gravemaw as a level boss). **Unmasked by the fixes** (the loop stopped at level 19
  before): `Round88mTests` on Drillhead Prime (Hard wave 4 heavy-front share 0.78 against 0.70 +/- 0.08; Medium
  wave 14 heavy row 220 against 267): wave composition, left for the balance round.

## Tools

`TowerDefenseWorkers/rM6b/`: `apply.sh`, `regen.sh <label>` (as rM6's, md5 against `md5_before.txt`, the data at
the start of this round), `tests.sh @b1.txt|@b2.txt|@b3.txt` (the three batches), `tests_b1..b3.out`,
`apply_a1..a5.out`, `ladder_a*.out`, `contact.py`, `c1_contact.png`, `delta_e.txt`, `overviews/` (15-20),
`stills_*.out`. In the stage: `Tools/PlayTest/Scripts/rM6b_map.cs` (LayoutLab's map inside Unity: there is no
dotnet on this machine; arg file `rM6b_map_arg.txt`, "C1_19", "C1_18 east", "C1_18 west"),
`Tools/PlayTest/rM6b_stills.sh` (rM6_stills.sh with the fallen still taken after the field is cleared),
`rM6b_north.cs` (north road open? creatures on the north span), `rM6b_cameo.sh` + `rM6b_cameo.cs` (the cameo still
timed by probing the body), `rM6b_warn.sh` + `rM6b_warnprobe.cs` (the spans' warning pools). Stills in
`stage/Logs/rM6b/`.

**Never run** `stage.sh make` before the copy-back, `PlanSearchTests`, the full generator, the full EditMode suite
or "Tools/Generate/Localisation Tables".

**Not copied back (2026-11-29): a balance round follows on this stage. Project files to delete: none.**
