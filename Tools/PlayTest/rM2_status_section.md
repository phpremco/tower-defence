<!-- Round S5 M2: this text belongs at the end of Docs/STATUS.md (after the S5 M1 section). The agent may not write Docs/. -->

## Round S5 M2: the content and art of levels 11-20, the looks of 8 and 10 (2026-11-28)

Not committed. All work in the stage, copied back once at the end. Levels 11-20 are still **not** in `LevelSpecs.Crystal`
and nothing of them is generated: this round built what they reward and field, and imported their art.

### 1. Data (targeted steps; `ProjectGenerator.RoundM2.cs`, `Tools/PlayTest/Scripts/ApplyRoundM2Data.cs`)

- **`Towers/AcidSprayer.asset`** (new): 120 coins, spray 4 every 0.5 s, reach 3.4, Ground, `DamageType.Acid`, role
  Corrosion, film 4 %/s for 6 s cap 30; step 1 "Stronger reagent" 6 %/s cap 45 (**70 coins, first value**), step 2
  "Clinging film" 10 s (**90 coins, first value**); health 150, colour the reagent's pale yellow; wears `Tower_Acid`.
  `WriteLevels` writes the three film fields, `Levels()` knows `TowerStep.Condition` (`Film(...)`).
- **`Enemies/Lichenhide.asset`** (new): body 300, no plate, speed 0.7, regrows 0.05/s after 1.2 s, reward 20 (from
  threat), blows as the Bulwark's class (8 on a gun, 20 on a gate; first values), a stand-in voice
  (`Voice_Lichenhide`, the heavy step and the ice beetle's cry pitched low). Not in the Codex catalog yet.
- **`Hero/Abilities/Ability_FieldRepair.asset`** (new): 25 s, 40 coins, radius 3.5, gate 0.4, guns 0.3;
  `Ability_GateRepair` names it as its upgrade by `Perk_FieldRepair` (which existed).
- **`PathObjects/GroundDrone.asset`** is the R.A.T.: 110 coins, speed 2.0, ram 10, shot 8 / 0.3 s / 3, drop 2.5 s, pace
  2.5, escort 20 s, park 20 s; its art is `Gadget_RAT` (the old wheeled drone stays built, unworn).
- **Rewards**: the unlock table holds only the starting guns; a reward hangs on its level's spec. The drafted specs
  already name them as the draft README has them (12 Railgun, 14 `Perk_FieldRepair`, 15 `AcidSprayer`, 17 `LavaBall`,
  18 `GroundDrone`); every id now resolves to an asset. Nothing to write until 11-20 are generated.
- `en.data.txt` by hand: the sprayer's four lines, the Lichenhide's two, Field Repair's two, the R.A.T.'s name and text.

### 2. Art imported (`ApplyRoundM2Art.cs`, `ApplyRoundM2Env.cs`; each a targeted rebuild)

- `ArtSource/Exports/_staging/` was copied over `Exports/Mercer`, `Exports/Gravemaw`, `Exports/Gadget_RAT` and
  `Blend/Mercer.blend`, `Blend/Gravemaw.blend` (every file verified by MD5), then **emptied and removed**.
- **Lichenhide** + corrupted skin (`BlenderArtCatalog`: `ShedBonesKey`, `Regrow` as a Power take). `ModelShedParts`
  has a size per part (0..1): `SetShed(count, stub)`, `Grow(dt, seconds)`; `EnemyView` drives it from the missing body
  of a regrowing creature without plate (one more share than parts, so a scratch costs nothing).
- **Spencer** `Slash_Wide` (`ModelClipRole.SlashWide`, upper body, event `hit`): `HeroArtView` plays it when the blade
  cuts more than one body. The wide blade and hilt meshes stay hidden parts (not swapped in).
- **Acid Sprayer** recoloured and worn (`BlenderTowerBuilder.RebuildOnly`). `Reagent_Splash` / `Reagent_Steam` are in
  Assets but in no recipe: the Acid weapon keeps M1's recipe (plasma bolt, Frost impact), tinted by the tower's yellow.
- **Gravemaw**: the `WeakPoint` part with its own material, takes `Exposed` and `Exposed_Loop`
  (`ModelClipRole.Exposed`, `ExposedLoop`, appended after the older takes). **No view listens to `WeakPointWindow`**:
  nothing raises the window at run time until round J wires `BurrowSignature`, and wiring it now would change the
  Gravemaw of level 6.
- **R.A.T.** `Park` (role Work): `PathObjectArtRig.Park()` on `PathObject.Parked`, `Fire()` on `Fired`.
- **Environment** (`BlenderEnvironmentBuilder.RebuildLandmarks`, `WriteLayers`): nine tiling sets synced (Glass, Slate,
  Basalt, Mesa, Hollow, Lichen, Verdigris, Ember, Drillpan); 21 pieces as the Crystal Plains set's `_landmarks`
  (causeway span and head, supply pod closed and open, five landmarks, frozen fall, lava fall, rig beacon, survey
  stake, lava crust x2, span x3, surfacing rock x3). `LookSpec.GroundLayer` / `AltLayer` give a level its own ground
  on its variant set: **level 8 Glass** (ground), **level 10 Slate** (second layer: terrace tops and the moss patches).
- **Causeway** (`CausewayBuilder`, after the kit): a tile per two cells where the road has liquid within two cells on
  both sides for four cells or more, a bridgehead at both ends. On Prism Causeway one stretch qualifies.
- **Supply pod**: `SupplyDropView` shows `SupplyPod_Closed` falling and `SupplyPod_Open` on the ground when the set has
  them (else the capsule).
- Skies `Sky_C1_Dusk`, `Sky_C1_Night`, the reagent sheets and the S5 UI marks (`UI_Icons_S5`, `UI_RegrowChevrons`,
  `UI_ConditionFilm`) are synced into Assets; nothing reads them yet.

### 3. Visual fixes

- Squall: `LevelWeatherView` fog x3.5 (min 0.03) -> **x1.6 (min 0.016)**, pale share 0.7 -> 0.5.
- Film overlay: amount 0.55 -> 0.22, emission 0.9 -> 0.6.
- "No scan": the chip takes the word's width and centres it.
- Chip pictures: `ModelIconRenderer` waited for the end of the frame, which never comes in the headless stage, so
  **no** chip had a picture in an off-screen still (roster or not; M1's still shows the same). It now waits one frame
  and renders itself. Same icons in the game; the stills show all eight chips with pictures.

### 4. Round87Tests (the Laser's price rule): cause found, nothing changed

The test's swarm is the Skitter at its head-weighted mean health scale over **every stored wave of the campaign**
(`StreamDuel.MeanHealthScale`). Per level on Psycho: 1.9 / 2.6 / 1.4 / 1.9 / 2.4 / 1.5 on levels 1-6, **5.8 / 3.5 / 6.8 /
15.3 on 7-10** (level 10 has 2323 of the 10844 heads). Levels 1-6 alone: mean 1.98, body 21.7, cap **145**: green. With
7-10: mean 6.0, body 66, cap **125** against the price 130. On a body of 66 the Gun Turret's swing is a small part of a
kill, so the Laser's edge shrinks (12.9 against 35.8 a second). It went red with the long levels (rounds A to C4:
the levels and their per-wave health growth). `Tools/PlayTest/rM2_laser.cs` prints the table.
Options (a balance or a rule decision, the curator's): **A** Laser 130 -> 125 (moves the sheet, the calibration and
every level's purse timing); **B** hold the rule on the swarm it names, a *light* body (the levels up to the Laser's
debut band, or a cap on the reference body): no data moves, but it no longer says that on Psycho 7-10 a "swarm" is
66-health bodies the Laser has no edge on; **C** lower Psycho's health growth on 7-10 (moves those levels).

### 5. TowerParityTests: the bypass was not taught

The model's streams are plain health ("armour costs every gun the same points"). The bypass alone would lift the
Railgun on the heavy stream by 1 / (1 - 0.72): 1.46x / 1.36x / 2.5x, above the band, while the Gun Turret and the
Laser keep full value on plate they work at 0.2 and 0.1; the boss stream has no plate, so its five outliers stay.
The fix is the armour mix for every gun, which re-derives every heavy case: a round of its own. The eight dated
outliers stay. New: a gun that lays a film is left out of the parity population (as the slow mast is).

### 6. Checks

- Stage compiles clean (no warning).
- **Wave and level assets of 1-10: MD5 identical** (`TowerDefenseWorkers/rM2/md5_before.txt` against `md5_now.txt`).
  Changed data: themes 8 and 10 (their set), the two variant sets, CrystalPlains (landmarks), the art rows rebuilt.
- **Guard batch** (x1, seeds 1-3, sensible; `pressure_rM2_guard_records.txt`): Shard Ridge Medium 700 700 700, Hard
  w16 668 668; Prism Causeway Medium 782 800 782; Sparkfield Hard 900 900 900: run for run M1's.
- EditMode, 53 classes one by one (the ones that read towers, creatures, art, levels, looks and rules): all green but `Round87Tests` (16/17, the known one). `RoundM2Tests` 7 new.
  Test edits: `TowerParityTests` (film guns out), `TowerRolesTests` (the sprayer's steps, an exception as the Cryo's),
  `EnvironmentArtTests` (a level may wear its variant), `Round88rTests` (the Lichenhide's theme).
- Remco's save: MD5 79247f8af6604d72dbb86397d34306a4 at the start and after the batches.

### Open

1. **Rosettes**: the probe reads five of six shed at 20 % (bones at zero) and a bare back shows in the sprayer still,
   but the three Lichenhides hurt directly kept their crown in the stills. The put-back scale was fixed after those
   stills (the walking take does not key the bones). Shedding and growing back need a look in a windowed editor.
2. Not taken: stills of the wide slash, the supply pod, the Gravemaw's weak point; the causeway after the deck was sunk.
3. The causeway reads as pylons and kerbs in a close-up, not as a bridge at the overview: the roads of level 8 have dry
   shoulders now. Level 10: the low moss patches are slate too.
4. Not built: `WeakPointView` (round J), the regrow chevrons and film on the bar and the chip (D5), the reagent sheets
   in a recipe, the wide blade mesh, the Codex row and scan line of the Lichenhide, the surfacing rocks / crust / span
   / landmark placement (their levels), the dusk and night skies on a theme.
5. The sprayer's step prices (70, 90) and the Lichenhide's blows are first values.
