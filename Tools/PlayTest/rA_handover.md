# Round S5 A handover (2026-11-27)

Read `rA_status_section.md` (what changed, the task 0 table, deviations, open items) and `rA_level_guide_section.md`
(how the new shapes are written). The round was finished, not cut short.

- **State.** Stage copied back once at the end; the open editor recompiled clean. Nothing committed. The stage's
  editor and the worker clones are stopped. Remco's save untouched (MD5 7f803531a7867697e9d1ef0e204e4145).
- **Nothing to delete in the project** from this round (no file was removed or renamed; the Crystal specs were
  split by adding files).
- **Levels 7 and 8 again**: change `LevelSpecs.Crystal.07_10.cs` (or a tint in `ProjectGenerator.Tints.cs`), then
  `bash Tools/PlayTest/rA_compile.sh` and `bash Tools/PlayTest/stage.sh run ApplyRoundA.cs ApplyRoundA.Run`. It
  prints the table lines it misses; add them with `rA_table_add.py`. Then `RoundATests`, `LayoutTests`,
  `Round88mTests` (FrontGround as built), `Round88hTests` (start sums in `r88e_start_money_arg.txt`).
- **Lay a map out first** in text: `dotnet run --project Tools/LayoutLab -- map <key>` (Unity's own dotnet; delete
  `bin` and `obj` afterwards). A flipped map is drawn mirrored, as played.
- **Flip gotchas**: gates shift up to four cells along the walk; hairpins of two right turns lose two cells; a spec's
  cells are unmirrored, the layout's and the asset's are mirrored (`LayoutFlip.Across`).
- **After a data change that is in the input hash** (a new level is one): `bash Tools/PlayTest/r88b_restamp.sh <label>`
  from the stage, then delete the `r88b_<label>.log` it writes into `Tools/PlayTest` before a copy back.
- **Bots on the new levels**: `R88S_CELLS="C1_07:1:sensible"` works; the batch script's closing table lists levels 1
  to 6 only. No plan has been searched for 7 or 8 (`rPreA_search.sh "6,7" "0,1,2,3"` is round B's first step).
- **Roller King** is out of both levels until it has an attack that reaches a gun (`Round88bThreatTests`); the spec's
  bosses are in the comments beside the stand-ins.
- **Round B starts from**: both levels win 3/3 on Medium with the base (nearly) whole; start money is the
  estimator's, not measured; start energy 50 on every difficulty; Prism Causeway has one ore node.
- **Known red**: none. Ignored with a dated reason: the grace gate in `CombatRulesTests` (Pre-A).
- **Never** start the EditMode class `PlanSearchTests` by name outside a search script.
- **Not written to Docs/**: `rA_status_section.md`, `rA_level_guide_section.md` (and 88n to Pre-A before them).
- Stills: `C:\Users\remco\TowerDefenseWorkers\stage\Logs\rA\` (not in the project).
