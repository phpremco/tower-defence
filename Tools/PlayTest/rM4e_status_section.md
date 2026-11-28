## Round S5 M4e: the looks of levels 11-14, landmark glow, Basalt Gate's Hard, the causeway's last try (2026-11-28)

Not committed. **In the stage only, NOT copied back** (the open editor was in Play Mode; see the handover). Gameplay data moved in one place only: Basalt Gate's Hard waves.

### 1. What changed

- **Level 11 Basalt Gate.** Its road is basalt flagstone (`LookSpec.RoadLayer = "Basalt"`, new: the variant set's road
  layer, as `GroundLayer` is for the ground) lifted to read against the same stone as ground (`LookSpec.RoadLift` 2.4, new:
  a hex tint cannot go above 1). The palette went from blue-grey under a cold light to warm charcoal under a warm white
  light. Boulders wear no glow (`LookSpec.PlainProps`, new, `VisualTheme.IsPlain`): the pink rings are gone.
  Delta E against Thousand Steps 7.9 -> 14.4.
- **Level 14 Hollow Strata.** The sinkhole WAS drawn all along: M4's stills lost it because `EnvironmentInstancer` culls
  against the game camera in LateUpdate and the still's camera is moved for one render. In the game it shows when the
  camera is there. It is a mound with fangs and a lit throat, not a pit. It now has a violet ring round its foot
  (`GlowRing` 2.2, `GlowRadius` 4.6, strength 2.4) and its own emission at 3x. Floor up: GroundLift 1.8 -> 2.3, light 2 -> 2.3.
- **Landmarks.** The point lights are gone (`LevelLandmark.Light*` removed, `LandmarkBuilder.AddLight` removed). A landmark
  has `Glow`, `GlowStrength`, `GlowRadius`, `GlowRing` (0: a pool, `GlowDecal.PlacePool`; more: a ring,
  `GlowDecal.PlaceRing`, new) and `EmissionGain` (the piece's own emission, on a copy of its material). 11: amber pool,
  gain 1.6. 12: blue-white pool, gain 1.5. 13: warm pool, gain 1.5. 14: the ring.
- **Level 13 Longshot Mesa.** Lifted: GroundLift 2.6 -> 3.6, GroundTint #F2CFC4, Sky #D09088, light 2.6 -> 3.2, saturation
  -25 -> -15, boulders plain. It reads as lit red-rose sandstone now; still more red rock than rose evening.
- **Basalt Gate Hard.** `BasaltWalkers[Hard]` 1 -> 1.1. Only the Hard block of `Waves_C1_11.asset` changed. The sensible
  bot wins seeds 1-3 with the base whole (900 x3). 1.2 and 1.4 were tried as well: 900 x3 at each. **The walkers' share
  is not the lever that makes this Hard bite**; no base loss was reached. The calibration's input hash did not move
  (d5241613, current): no re-stamp.
- **Level 8 causeway: tried, reverted.** Two tries, view only: the deck laid over the road instead of under it (no
  visible difference from the game camera), and decks with their bridgeheads along every stretch with water on one side
  (pylons everywhere, also at road corners on the islands; still `rM4e/c108_try_waterside_decks.png`). It still reads as
  islands with roads along their shores: the map is that, most road has land on one side. `CausewayBuilder.cs` and
  `Level_C1_08.asset` are byte for byte M4's.

### 2. Stills (`stage/Logs/rM4e/`, sheet `TowerDefenseWorkers/rM4e/c1_contact.png`)

`c1NN_overview.png` for all 14 (retaken with the cull fix, so the far decor of every level is in), `c1NN_landmark.png`,
`_gate`, `_base` for 11-14, `c1NN_play.png` (game camera, HUD) and `c1NN_play_close.png` (first gate, guns, creatures)
for 11-14. Read zoomed: roads, gates and landmarks read on all four; creatures (orange) separate from every road.
The guns in the play stills are few (2 to 7, placed by a script round the first gate).

Neighbour Delta E (CIE76 on the mean Lab of the overview): 1-2 2.3, 2-3 3.1, 3-4 3.1, 4-5 3.3, 5-6 1.9, 6-7 10.4,
7-8 25.8, 8-9 21.4, 9-10 7.4, **10-11 14.4**, 11-12 18.4, 12-13 22.2, 13-14 19.8.

### 3. Checks

- Guard, sensible bot, x1, run for run rM4d's: Shard Ridge Medium 700 x3, Hard lost/668/668, Prism Causeway Medium
  782/800/782, Sparkfield Hard 900 x3. Basalt Gate Hard 900 x3.
- Data hashes: of `Assets/_Project/Data`, only `Waves_C1_11`, the four themes, the four levels (landmark block only)
  and `Environment_C1_11` differ from the round's start.
- EditMode, class by class: RoundM4eTests (new, 4), RoundM4Tests, EnvironmentArtTests, WaveFormulaTests, RoundM4b/c/d,
  GateDamageLookTests, RoundM2Tests, Round88m/n, WaveGrammarTests, RoundATests, RoundM1Tests green.
- **Red, not from this round**: `DecorClearanceTests.NoDecor_ReachesIntoTheBaseOrAGate_OnAnyCampaignLevel`, Level_C1_12:
  a flat mesh 9.2 by 2.4 (the long ice lake's shore) whose box touches gate (29, 16). The class was not in the lists of
  M4 to M4d; nothing of this round places decor on level 12. Not fixed.
- No compile warnings; the stills' consoles were clean.

### 4. Open

- Basalt Gate's Hard needs another lever than the walkers' share (scalar, boss, start money).
- The causeway: a real bridge needs a map with road over open water; no dressing gives it.
- Longshot Mesa's mesas still do not read as high ground. Level 14 stays the darkest.
- The DecorClearance red on Ironback Pass.
- The stills' cull: `rM4e_uncull.cs` is a tool fix; older still scripts still lose off-camera groups.
