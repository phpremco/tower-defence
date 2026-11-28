<!-- Round S5 M3: this text belongs at the end of Docs/STATUS.md (after the S5 M2 section). The agent may not write Docs/. -->

## Round S5 M3: the follow-up merge, the sprayer's numbers, the Laser's price rule, the stills (2026-11-28)

Not committed. All work in the stage, copied back once at the end. Levels 11-20 are still not generated.

### 1. The follow-up draft merged (`TowerDefenseWorkers\followup_draft`)

- 16 of the 17 base files had not moved since the draft was taken: copied as drafted. `ProjectGenerator.Damage.cs` had
  moved in M2 (the Acid row): its two hunks applied by patch, no conflict (offset 1 line). 4 new scripts, 2 new test files.
- In: the condition heal factor on `BossDefinition` and `EnemyDefinition` (-1 = the rules' value; `Enemy.Initialize` hands
  it to the afflictions), films and regrowth in `RoleMatrix` / `StreamDuel` through `RoleFight` / `RoleFighter`, the
  ledger rows (regrowth, film damage, Field Repair, counter-owned plate), `LevelDefinition._burrowSpots` with
  `BurrowSignature` (a level without spots plays as before: level 6 has none), the roller's closing-speed formula.
- `CreateCombatRules` run in the same step (`ApplyRoundM3.cs`): the Regrowing reference fight and the sprayer's two duels.
  `Lichenhide.asset` gained the serialised `_conditionHealFactor: -1`.
- The COMBAT_RULES text is `Tools/PlayTest/rM3_combat_rules_section.md` (figures regenerated from the assets).

### 2. The Acid Sprayer (the curator's ruling)

Film 4 % -> **5.5 %** a second (ceiling 30, 6 s); "Stronger reagent" 6 % -> **8 %** (ceiling 45); "Clinging film" 8 %, 10 s.
Per 100 coins a second, mean over the health ladder (`Scripts/rM3_film.cs`):

| Fight | Level 1 | Level 3 | Level 3, every upgrade, late waves |
| --- | --- | --- | --- |
| 3 Lichenhides, sprayer over the Gun Turret | **1.499** (Laser 1.56, Tesla 1.94) | **0.67** | **0.33** |
| 12 Skitters, sprayer over the Laser (own gun) | 0.41 | 0.16 | 0.19 |
| 5 Oozers, sprayer over the Tesla (own gun) | 0.48 | 0.22 | 0.24 |

- The row is held at 1.45 (measured 1.499). Both duels hold at all three moments (under 0.6).
- Crosswise at level 1 the sprayer is not under 0.6: 0.66 of the Tesla on the Skitters, 0.89 / 0.92 / 0.97 of the Gun
  Turret / Laser / Cannon on the Oozers.
- **Open, a design decision: the sprayer does not hold its own fight past level 1.** Its steps cost 160 coins for
  5.5 -> 8 % and a longer film the standing reference fight cannot see; the ceiling of 45 a second per body stands still
  while late bodies are six times as big and the permanent upgrades lift every other gun (they act on its 4-point spray,
  not on the film); at level 3 the base's turret beats it too. No ceiling alone repairs level 3 (0.70 without any
  ceiling). `Scripts/rM3_film_sweep.cs`: both later moments reach 1.15 with steps of 120 coins together, 12 % at level 3
  and a ceiling of 150, or with a ceiling that grows with the permanent damage upgrade. Not changed: the three cases are
  **dated known outliers** in `CombatRulesTests` (`KnownRoleOutliers`, `KnownHelperOutlier`); one that holds again fails
  the test.

### 3. The Laser's price rule (option B)

`Round87Tests.OnASwarmThatOverloadsIt_TheLaserCostsNoMoreThanThePriceRuleAllows` takes the Skitter's health over the
levels up to the Laser's debut: `StreamDuel.DebutNode` reads the rewards (level 1 hands the Laser out, owned from level
2 by `Progression.OwnsRewardOf`), `StreamDuel.MeanHealthScale(..., lastNode)` averages levels 1-2 (Psycho: scale about
2.26, a body of about 25 against 66 over the whole campaign). A dated, flagged comment says what the test no longer
says: on Psycho 7-10 a Skitter is a 66-health body the Laser has no edge on. Green, 17/17. No data moved.

### 4. LayoutLab

`Tools/LayoutLab/EngineStubs.cs` has `LevelEvent.BossCameo` (the real defaults 8 / 6 / 2.5). Builds against the project
with 0 warnings; `all`: the ten levels pass their checks (exit 0), `lint`: "every script keeps the rules".

### 5. Art and views

- **Lichenhide rosettes: fixed.** Its takes key the six rosette bones, and the clip graph writes the pose between
  Update and LateUpdate, so the shed sizes written in Update were overwritten every frame: the crown never left.
  `EnemyView.LateUpdate` applies the shed parts now. (M2's "the bones read zero" was the headless stage: with no view
  drawing, the animators were culled and nothing overwrote the write.) Stills at play zoom: at 20 % body one rosette
  is left on a glowing orange trench, the crown grows back one by one as the body knits.
- **Stills in the stage need the animators awake**: `rM3_stills.sh` switches `ModelClipPlayer.AlwaysAnimate` on
  (`rM3_animate.cs`), or a still shows poses the game never shows.
- **Wide blade**: with Wide Slash, `HeroArtView` wears `Sword_Hilt_Wide` / `Sword_Blade_Wide` in place of the plain pair
  (`HeroArtDefinition._wideBladeParts` / `_plainBladeParts`, written by `BlenderStoryBuilder` and by `ApplyRoundM3.cs`).
- Not done: the reagent sheets in the acid weapon's recipe (two sheets of a kind the catalog has no row for, an impact
  recipe and a library rebuild that rewrites 32 effect materials: not small).

### 6. Stills (`TowerDefenseWorkers/rM3/*.png`, sources in the stage's `Logs/rM3`)

| Still | Verdict |
| --- | --- |
| Lichenhide shedding and regrowing (`lichen_play_sheet`, `lichen_close_sheet`) | Good after the fix: reads at play zoom. |
| Spencer's wide slash (`slash_sheet`) | Good: a flat sweep, a broad arc of light, three Prowlers flash and lose health together. The wide hilt and blade were put on by the scene script (the perk is given after the view is built there); the view's own path is not covered by a still. |
| Supply pod (`pod_sheet`) | The open pod on the ground reads well (white and blue, four petals). The falling pod was not caught in frame (only the ground mark at 1.5 s; the 2.8 s still was not looked at). |
| Gravemaw weak point (`Logs/rM3/gravemaw_art.png`, art only, two models) | Weak: a small amber gland behind the head, hard to tell from the walking model at play zoom. It needs the view (glow, pulse, marker) of round J. |
| Level 8 causeway (`l8_sheet`) | Does **not** read as a bridge: kerbs with small lights and four lit posts on a road with dry shoulders, one stretch of six cells. Pylon pairs along the crossing were tried and taken out again (the stretch is too short for one). It needs water against the road on that stretch (the level's terrain) or a taller piece (arches, a parapet). |
| Acid film after the cut (`acid_sheet`) | Good: a pale yellow wash, the creature's own colours still show. |

### 7. Checks

- Stage compiles with **no warning** (an obsolete call in `BalanceProbeTests` fixed).
- Calibration: the input hash had moved (549c3789 -> bc99df3b, the film gun and the regrower are in the model now):
  **re-stamped** (`r88b_restamp.sh`), waves solved again: **wave and level assets of 1-10 MD5 identical**.
- **Guard batch** (x1, seeds 1-3, sensible; `pressure_rM3_guard_records.txt`): Shard Ridge Medium 700 700 700, Hard lost
  at 16 / 668 / 668, Prism Causeway Medium 782 800 782, Sparkfield Hard 900 900 900: run for run M2's. Run after the
  merge and the sprayer's numbers; the later edits are views, tests and tools.
- EditMode, targeted classes one by one: all green (`TowerParityTests` 51 known skips, `Round66Tests` and
  `CombatRulesTests` 1 skip each, as in M1). Fixed on the way: `PreATests` (counted the sprayer as a tower without an
  asset; red since M2 built it), `RoundM2Tests` (the film's share).
- `PlanSearchTests` is a tool, not a check: it rewrites `Tools/PlayTest/Plans`. It was started by mistake, stopped after
  15 minutes, and the stage's `Plans` put back from the project (identical again).
- Remco's save: MD5 79247f8af6604d72dbb86397d34306a4 at the start and at the end.

### Open

1. The sprayer past level 1 (section 2): step prices, ceiling, what its permanent upgrades act on.
2. The causeway of level 8 and the Gravemaw's weak point do not read (section 6).
3. `Gravemaw.fbx.meta` / `_LOD1`: the project had `Exposed_Loop` not looping, the catalog says it loops; the stage's
   (looping) went back.
4. Still open from M2: `WeakPointView`, the regrow chevrons and film on bar and chip, the reagent sheets, the Codex row
   of the Lichenhide, the sprayer's step prices and the Lichenhide's blows as first values.
