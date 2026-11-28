# Round S5 C2 handover (2026-11-27)

Read `rC2_status_section.md` (cause of the inversion, what each lever did, the baseline of the long levels) and
`rC2_level_guide_section.md`. **Stopped on the context budget after the curator's two changes of the wave counts: the
wave extension and the inversion fix are in, the balance of the long levels is not started beyond one baseline.**

- **State.** Stage copied back once at the end; the open editor recompiled clean. Nothing committed. The stage's
  editor and the clones are stopped. Remco's save untouched (MD5 7f803531a7867697e9d1ef0e204e4145).
- **Shipped**: Sparkfield 26 waves (Core Wisp 14, lightning from 12), Thousand Steps 36 waves (Roller King 18, surge
  28-30). Scalars 0.8 and 1.25; `WalkerShare` Sparkfield 1/1/1.5/2.4, Thousand Steps 1/1/2.3/2.5; `EarlyBossShare`
  Sparkfield Psycho 1.5, Thousand Steps Hard 1.6, Psycho 1.7 (`LevelSpecs.Crystal.07_10.cs`). Start money as round C.
- **Baseline of the long levels** (sensible, x1, seeds 1-3): everything won; whole on Easy, Medium and Sparkfield
  Hard; Thousand Steps Hard 92-96 %, Psycho 65-90 %; Sparkfield Psycho 1/3. All on the easy side: longer levels pay
  more. The plans are searched on this data, not played.
- **Next**: (1) the sensible ladder on both levels, all difficulties
  (`R88S_WORKERS=5 bash Tools/PlayTest/r88s_batch.sh <name> "C1_09 C1_10" "0 1 2 3" "1,1.25,1.5,1.75,2" "sensible"`,
  about an hour); (2) the scalar in `wave_tuning.txt` for Medium (target: wins every seed, not whole on every one);
  (3) Hard, then Psycho: walkers, the early boss, then start money (Thousand Steps Psycho 880 is untouched);
  (4) search the changed cells, play every plan; (5) `skilled_picks.txt` lines for both levels and the two pins' text.
- **Each step**: edit the spec, `bash Tools/PlayTest/rA_compile.sh`, `bash Tools/PlayTest/stage.sh run ApplyRoundC.cs
  ApplyRoundC.Run`, `rPreA_search.sh "<8|9>" "<difficulties>"` (three minutes), the batch. Start a batch with `nohup`
  and poll: a background shell is cut at ten minutes. No re-stamp for a share or a scalar (the hash does not move);
  re-stamp after start money (`r88b_restamp.sh <label>`, delete its log).
- **Known red**: none. Never start `PlanSearchTests` by name outside a search script.
- **Not usable**: `Tools/PlayTest/skip_wave.cs` (does not compile any more). For stills: `rC2_lightning.cs`,
  `rC2_surge.cs` with `r88_shots.sh` and `TD_STAGE_GRAPHICS=1`.
- **Backups outside the project**: `TowerDefenseWorkers/rC2_plans_before`, `rC2_skilled_picks_before.txt`,
  `rC2_plans_summary_before.txt`; records, traces and helper scripts (`rec.py`, `tab.py`, `tr.py`, `wavesum.py`) in
  `TowerDefenseWorkers/rC2/`.
- **Not written to Docs/**: the two section files (and 88n to C before them).
