<!-- Round S5 M7a: belongs at the end of Docs/STATUS.md, after round M6d. The agent may not write Docs/. -->

## Round S5 M7a: moments, rocks beside the road, acid that shows, level 18 and 19 looks, the play log (2026-11-29)

Not committed. Remco's feedback on levels 18 to 20. No balance number, wave, or burrow point, timing or reach was
changed. The one layout change is 16 closed build cells on level 20 (under two rocks).

### 1. A moment that holds the game (`FocusDirector`, `FocusTimeline`, `FocusMomentView`)

The camera glides to what must be seen, the game stands still, a Skip button (Cancel) cuts it short, and everything
comes back as it was. Two moments use it: the Gravemaw's cameo (level 20, wave 29) and the fall of the north span
(level 19, wave 35). Their words come right after. The cameo takes **6.1 s** in real time (measured with the game
running free). It may look up to 4 units past the field's edge (`CameraPanZoom.MayLeaveField`), so the body stands
mid-picture. Bots and tools never get one: `FocusDirector` is only made for a level with its briefing. The cameo is up for
2.5 s again, as before (2.0 in the first half of the round), so a bot's level plays as it did.

Runs on level 20, wave 29 (real Play Mode, console 0/0): normal at x1 and x3 with a repair and a harvest drone out, at x2,
Escape, B on a gamepad, a real mouse click on Skip, the pause menu, a gamepad that drops out, leaving through
the pause menu. Game time, countdown, money, energy, creatures, drones, hero and cursor were identical before and
after. A lost window focus cannot be run: the editor skips it on purpose. It calls the same `PauseForInterruption`
as the lost gamepad.

### 2. Burrow rocks beside the road

`LevelDefinition.BurrowRocks` places the rocks; the boss is **shown** rising at its rock and walking onto the road
(`EnemyView.Displace`). Its position, concealment and health do not know about it. Measured with
`rM7a_boss.sh` (same session seed): the game state on every frame equals the code before the round, 2527 frames
without guns and 1693 with 10 guns. While it is drawn away from its place guns aim at the road point: 2.0 s of the
rise (3.6 and 4.2 units off) and about 0.7 s of walking on (0.8 at most) that it can be hit. Shots visibly miss for about 2 s.
`Displace` is put back on `Deactivated` too (tested).

### 3. Acid damage numbers

`FilmTally` and `FilmNumbersView`: one "-75" a second per creature, at most 12 at once, heaviest first, and now only one per
patch of 1.1 units (except for bosses), so a pack stays visible. The coat at 0.34 and more painted every creature the
same yellow-green; it is now 0.16 to 0.26 (bosses 0.10 to 0.20) in the acid's colour. No allocations: 60 frames of
the numbers and of 28 coated creatures count 0, where a control counts 3.

### 4. Level 19

A real hole, pylons with lamps, parapets and cables (`ChasmView`, `SpanRigging`), a first crack with dust, a kick and the
"ALERT!" marker, and a fall (`SpanCollapse`). Corrected at the end:

- **`Dlg_L19_SpanFalls` had never played for anyone, nor had `Dlg_L17_Crust`.** `ProjectGenerator.WriteTriggers`
  did not save a story trigger's road, so both waited for path 0, which never changes. It is saved now; levels 17 and 19
  have path 3 (`RoundM7aTests.WordsAboutARoad_...`). In the fall run `Dlg_L19_SpanFalls` comes right after the fall
  and `Dlg_L17_Larva` after it.
- The "brown blocks behind the bridge" were the hole's far wall, as light as the rocks on the ground. The walls are
  in shadow now.
- The "grey block" was the flat end of a far `Silhouette_Ridge` (24 units long) pointing at the camera. It is older
  than this round, and the same piece lies like that on **18 levels** (all of C1 but 13 and 20). A long silhouette that
  would lie end-on is now turned a quarter. It is no formation (`DecorContact.None`). Seen on levels 3, 17 and 19.
- Light, measured on the prowlers' own pixels against what lies behind them (`rM7a_dark.sh`, the same frame with and
  without them): contrast ratio **3.91 -> 4.34** (level 7 2.28, level 17 3.68, level 18 5.10). The whole picture's
  median luminance **1.6 -> 13.1** (level 7 13.9, level 17 8.7). 95 percent of the picture stays at or under 90 of 255,
  so the road does not burn out (its 99.5th percentile is 134).

### 5. Level 18's fall

The streams move (`LandmarkFlowView`): 54 to 63 percent of their pixels change within 45 frames, against 0 to 2 percent on
the cliff, the roads and the gate. The pale patch was the landmark's own flat glow decal, which lay on the pit's
floor and was cut off by the bank. A landmark that flows does not get it any more; its splash pools light its feet.
Hot froth runs along the front of each foot.

### 6. The slabs on level 18's road (Remco's screenshot 53)

They were bridge tiles of `CausewayBuilder`. They now need liquid against the road on both sides somewhere along the
crossing. Over every level (`rM7a_tiles.cs`): level 8 keeps exactly the same 6 pieces at the same places, level 18 loses
all 12, and no other level has any.

### 7. Play log, editor only

`Scripts/Editor/PlayLog`: one JSONL file per game in `<project>/Logs/Playtests`. Checked with real games: won, lost, left
by stopping and left through the pause menu. The last one had no end line at first, because its towers were gone
with the scene; they are now read beforehand. Every handler is guarded. The files hold the level, difficulty, waves with
times and money by source (harvest too), guns with level and cell, bosses with spawn and death, and the base.
**Only the main editor can confirm that it starts by itself** in an ordinary game: the stage is a batch editor, where it is
off unless `TD_PLAYLOG=1`.

### What reaches the game

- **16 closed cells on level 20.** The sensible bot on Medium, seed 1, builds its first gun on (8,20) instead of
  (8,19): 60/60, base 800/800 and 3 stars in both, 1217.2 -> 1216.4 s, 6654 -> 6618 coins left. With the old level 20 asset under
  the new code **every measured field and the whole trace are identical to the old code**, cameo and Gravemaw included (seed 1). In that game the
  rocks lie on the road, as before; the rocks beside the road are covered by the frame logs of section 2.
- **The ledger of level 20 moves a little with those cells** (`balance_ledger.txt` and `monoculture_ledger.txt`, which the tests
  rewrite; no other level moves): Hard wave 60 pressure 1.53 -> 1.57, wave 37 0.82 -> 0.84; Psycho wave 60 2.39 -> 2.35,
  and waves 48 and 53, already over the 1.40 cap, 1.41 -> 1.46 and 1.92 -> 1.93. The bands stay green.
- **Level 19, the same bot:** result, time, money and the trace are identical; 7 of 24 damage sums differ in the fourth
  decimal. Running the old code twice gives identical results (only the wall-clock field differs).
- **The random stream.** A falling span, the first crack's kick and the crack line drawn to a rock take nothing from
  `UnityEngine.Random` (`RandomHold`; tested for the fall); the crack's dust is its own particle system, not a pooled
  burst. Left: the old crack line to a known spot did draw, so after the Gravemaw's first dive to a spot the stream differs
  from the old code's. In the seeded games above it changed nothing. Only `Drone.NearestNode` reads the stream for the game.
- **Boss ground.** Level 19: the 37 formations, the climb layer and the ground equal the old code's (the span zones are
  smaller now), and no boss there uses them (`HiveQueen` has no `BossDefinition`). Level 20: two breakable pieces are gone,
  (10,6) and (8,5), both under or against rock 0; those two cells are `Open` instead of `Fragile` (walk 1.3 -> 1, crack
  1.5 -> 1). Nothing else differs. No boss route moved in the two logged fights.
- **Story.** Two dialogues play for the first time (above). The cameo's words moved from wave 30 to right after it.

Flag: `DialogueDefinition.Id` is the asset's name, so a save that has seen `Dlg_L20_Cameo` gets the moment without
the words. It was left like that.

### Tests

The full list (`classes.txt`, 127 classes, in two batches, one class per call): **1248 passed, 0 failed, 53 known skips**
(TowerParityTests 51, Round66Tests 1, CombatRulesTests 1), the M6d baseline exactly. `RoundM7aTests` 19 of 19. Nine
more classes that this round could touch (EnvironmentFootprint, InputGate, DialoguePlayer, CrackPath, OverviewFraming,
ColonyRig, OpeningField, HudKeepOut, DefaultBinding): 37 of 37.

**One existing test was edited (FLAG):** `EnvironmentArtTests.Layout_PutsAKerbOnEveryOpenRoadSide_...` fell in the
full run (276 kerbs for 288 sides on level 19). Its two bridges have parapets over a hole and no kerb any more:
three rungs each, 12 sides. The test now leaves out exactly the rungs of a bridge, as it did those of a gate, and still
demands an exact count. After that edit, the only change after the full run, EnvironmentArtTests (8 of 8), RoundM7aTests and
DecorClearanceTests were run again.
