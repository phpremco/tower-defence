# S5 model inventory: Crystal Plains levels 7-20

2026-11-27/28, Blender agents (sections 1-5 the first session, 6-12 the second, 13 the third, 2026-11-28; the
third session also corrected the rows and notes above it where it changed an asset). Sources: `Tools/PlayTest/S5_spec.md` (v2), `S5_decisions.md`, `S5_look_variety.md`,
`Docs/MODEL_TODO.md`, `ArtSource/README.md`, `BlenderArtCatalog.cs` (read only). Nothing under `Assets/` was touched and
Unity was not run. Everything below is uncommitted.

Status: **done** = built this session, waits for the Unity import · **exists** = already in `ArtSource/Exports` (and
mostly in the game) · **todo** = not built.

## 1. What S5 needs, by first level

| Needed by | Asset | Status | Where / note |
| --- | --- | --- | --- |
| 8 | Glass island ground (`Glass` tiling set) | **done** | `Exports/Env/Tiling/Glass/` |
| 8 | Tidebat | exists | `Bat` + skin `Tide`, catalog row `Bat_Tide` |
| 9 | Tesla | exists, in game | `Exports/Tower_Tesla/` (T1, T2, T3A, T3B); nothing to do |
| 10 | Spencer `Slash_Wide` clip (Perk_WideSlash) | **done, staged** | `Exports/_staging/Mercer_S5/` (section 3) |
| 10 | Wide blade and forked hilt | exists | `Exports/Mercer/Weapons` (`Sword_Hilt_Wide`, `Sword_Blade_Wide`) |
| 10 | Slate terrace tops (`Slate` tiling set) | **done** | `Exports/Env/Tiling/Slate/` |
| 11 | Basalt ground layer (`Basalt` tiling set) | **done** | `Exports/Env/Tiling/Basalt/` |
| 13-20 | Ground layers `Mesa` (13), `Hollow` (14), `Lichen` (15), `Verdigris` (16), `Ember` (17, 18), `Drillpan` (20) | **done** | `Exports/Env/Tiling/<Set>/` (section 9); 19 keeps `Ground` under its plum tint |
| 11 | Bulwark, 14 Stinger | exist, in game | nothing to do |
| 12 | Snow ground layer | exists | reuse `Exports/Env/NorthernCrown/Tiling/North_Snow` (same format); no new set built |
| 12 | Frozen fall landmark (north wall) | **done** | `Exports/Env/FrozenFall/` (section 8) |
| 13 | Railgun | exists, in game | `Exports/Tower_Railgun/`; nothing to do |
| 15 | **Lichenhide** | **done** | `Exports/Lichenhide/` (section 2) |
| 15 | Supply-drop pod | **done** | `Exports/Env/SupplyPod_Closed/`, `SupplyPod_Open/` (section 13) |
| 8 | Causeway bridge pieces | **done** | `Exports/Env/Causeway_Span/`, `Causeway_Head/` (section 13) |
| 11, 13-16 | Landmarks (colonnade, needle rock, sinkhole, elder tree, salt trees) | **done** | `Exports/Env/Landmark_*/` (section 13); they replace the enlarged-decor reuse |
| 15 | Field Repair weld beam | exists | `Exports/Beam_Tool`, `VFX/Beam_*`; view work only |
| 16 | **Acid Sprayer**, pale reagent (D4) | **done** (recolour) | `Exports/Tower_Acid/` (section 4) |
| 16 | Acid spray VFX in the reagent colour | **done** | `VFX/Reagent_Splash.png` (pre-coloured) and `VFX/Reagent_Steam.png`; `Acid_Splash.png` itself is colourless channels, tints in `VFX_S5_report.json` (section 10) |
| 16 | Regrow chevron / "conditioned" marks for bar and preview chip | **done** | `UI/UI_Icons_S5.png`, `UI_RegrowChevrons.png`, `UI_ConditionFilm.png` (section 10) |
| 17 | Lava crust over the sealed road (cracks brighten per wave) | **done** | `Exports/Env/LavaCrust_Sealed/`, `LavaCrust_Broken/` (section 7) |
| 18 | Lava Ball | exists, in game | `Exports/Gadget_LavaBall/` (Drop, Roll, Burst); nothing to do |
| 18 | Lava fall landmark (head of the Stair) | **done** | `Exports/Env/LavaFall/` (section 8) |
| 19 | R.A.T. and its carrier | exist (art in Unity, no data yet) | `Exports/Gadget_RAT/` (Drive 30, Fire 10, Idle 90, Land 16; sockets `Muzzle`, `Lug`), `Exports/Gadget_RATCarrier/` (Carry, Release, Fly; socket `Cargo`). `Park` clip **done, staged**: `Exports/_staging/Gadget_RAT_S5/` (section 10) |
| 19 | The span (falls in wave 14) | **done** | `Exports/Env/Span_Intact/`, `Span_Cracking/`, `Span_Collapsed/` (section 7); level 8's causeways have their own pieces (section 13) |
| 19 | Dusk sky cubemap | **done** | `Exports/Skies/Sky_C1_Dusk.png` (section 9) |
| 20 | Gravemaw weak-point window (2.5 s exposed, glowing) | **done, staged** | `Exports/_staging/Gravemaw_S5/` (section 6) |
| 20 | Surfacing rocks (marked from wave 1) | **done** | `Exports/Env/SurfaceRock_Dormant/`, `_Telegraph/`, `_Burst/`, `SurveyStake/` (section 7) |
| 20 | Boss cue marker (ring + chevrons on the spot, edge arrow) | todo | `Marker_RoadCue` / `Marker_RangeRing` may be enough to start; check in round J |
| 20 | Colony rig with hazard beacons; its fall | exists / todo | `Cutscene_Drill`, `Cutscene_Drill_Wreck` + collapse clip exist (round 31); beacon **done**: `Exports/Env/RigBeacon/` (section 8) |
| 20 | Night sky cubemap | **done** | `Exports/Skies/Sky_C1_Night.png` (section 9) |
| later | Lichenhide corrupted skin | **done** | `Exports/Lichenhide/Skins/Corrupted/` (section 13; not needed in continent 1) |

Look-variety extras from `S5_look_variety.md` D (all built in the second session, sections 8 and 9), by first level:
frozen fall (12), snow/basalt ground layer (11/12: basalt built, snow reused), lava fall (18), span (19), dusk sky
(19), rig beacons (20), night sky (20). The brief's landmarks for 11, 13, 14, 15, 16 were enlarged existing meshes
(Column, Spire, Egg, GlowTree, DeadTree); the third session rendered those reuses at the play camera, found that
none reads as a landmark, and built one for each (section 13).

## 2. Lichenhide (done)

Design: a low, long six-limbed grazer in grey-green stone hide with a shoulder hump. The back is split: two uneven
rows of smoky grey-violet crystal slabs (left row taller) lean apart over a trench of raw red flesh. Six rosettes of
foliose lichen (sulphur-gold fans, glowing rims, pixie-cup stalks) grow over the split. Long knuckle-walking arms in
front with spurred elbows, short pillar legs behind, a tail with a crystal club, a low skull with brow hooks, two
brow blades (left longer), scraper jaws, two pairs of amber slit eyes. Colour code: **gold-green crown on grey-green**
(Shardback is ice-white on violet, Cragback orange on basalt).

Regrowth read-out: each rosette is its own mesh island on its own bone, `Lichen_1..6` (shedding order, rigid,
weights pure; `check_lichenhide_islands.py` verifies it). Scale a bone to 0 and the red scar and trench show.
Whole = gold crown; wounded = dark slabs round a red wound.

| | |
| --- | --- |
| Files | `Exports/Lichenhide/Lichenhide.fbx`, `Lichenhide_LOD1.fbx`, `Lichenhide_{Albedo,Normal,Emission,Mask}.png`, `Lichenhide_Face_*.png`, `Lichenhide_Claws_*.png`, `Low/` (512), `Lichenhide_report.json`; `Blend/Lichenhide.blend` |
| Budget | body 3,920 tris + Face 288 + Claws 244; LOD1 1,700 + 158; 24 bones (LOD1 16); 1024 maps, Low 512; body UVs not mirrored (asymmetric, as the Shardback) |
| Clips | `Lichenhide_Rig\|` Walk 36 (loop), Idle 72 (loop, grazing), Hit 14, Death 44 (rosettes wither), Strike 24 (impact 10), Regrow 48 (rosettes swell back, Lichen_6 first at frame 4, then every 5 frames) |
| Scale bones | `Lichen_1..6`: every clip keys their scale (1 outside Regrow and Death) |
| Materials | body (mask B rock, A membrane), `Lichenhide_Face_Mat`, `Lichenhide_Claws_Mat` (ExtraParts Face + Claws, as every small species) |
| Report keys | `lichen_bones_in_shed_order`, `regrow_start_frames`, `regrow_stub_scale` 0.12, `strike_impact_frame` 10, `walk_distance_per_loop` 0.312, `unity_scale` 0.9 (proposal; Bulwark's class) |
| Scripts | `Tools/Blender/build_lichenhide.py` (calls `lichenhide_detail.py`), `check_lichenhide_islands.py` |
| Renders | `Previews/S5/Lichenhide/`: `sheet_lichenhide.png`, `lichenhide_states.png` (whole / half / bare), `strips_lichenhide.png`, `lichenhide_game*.png`, macros, UV; face and claws: `Previews/QA/r46_lichenhide_after*.png` (the detail kit's fixed file names) |

Unity import (round F):
- Catalog: add `"Lichenhide"` to the species list and the id map, and a row
  `new BlenderArtEntry("Lichenhide", "Lichenhide") { ExtraParts = FaceClaws, ShedBonesKey = "lichen_bones_in_shed_order", Clips = new[] { new BlenderClipSpec("Regrow", ModelClipRole.Power, 16, "Regrow", "Lichen_6"), strike } }`.
  Import settings as the round-15 species (Generic, root `Root`, **"Remove constant scale curves" off**). Emission 2.5.
- Regrowth view: `ModelShedParts` already scales shed bones to 0 in LateUpdate. The Lichenhide has no armour, so
  drive `SetShed` from the missing body health (suggestion: `floor(missing share x 7)`, capped at 6, so a scratch
  costs nothing and the last rosette goes near death). For a visible *regrow*, the view needs a per-bone scale
  between 0 and 1 instead of the on/off switch (small extension of `ModelShedParts`: a target count and a lerp);
  `regrow_stub_scale` is the stub a rosette starts from. The `Regrow` clip is the one-shot version of the same
  motion (all six), for the first sighting or the Codex.
- Death keys the rosettes down to 0.25 itself.
- Walk rate: `speed / (0.312 x scale)` loops per second; at speed 0.7 and scale 0.9 that is about 2.1x playback of
  the 36-frame clip, inside the clamp.

Known weak points: the rosettes are about 100 vertices each, so the fans are angular in a close-up (fine at play
zoom); one small dark fleck stays near the front scar when fully bare; the hide is plain between the scutes in
macro shots.

## 3. Spencer `Slash_Wide` (done, staged)

`Tools/Blender/build_mercer_wideslash.py` opens `Blend/Mercer.blend`, checks that it holds every clip of the live
export, keys one clip and exports to **`Exports/_staging/Mercer_S5/`** (`Mercer.fbx` with 30 clips,
`Mercer_report.json`, `blend/Mercer.blend`). The live `Exports/Mercer/` is untouched.

- `Slash_Wide`: 28 frames, event `hit` 11 (arc sweeps frames 9-14), starts and ends on `Slash` frame 0, so
  `Draw_Blade` / `Stow_Blade` chain as before. A flat sweep from his right rear through the front to his left rear.
- Weapon: `Sword_Hilt_Wide` + `Sword_Blade_Wide` in `Weapon_R` (already exported).
- Renders: `Previews/S5/WideSlash/` (front, top, game camera both facings, the plain Slash from the top to compare).
- Unity: copy the two staged files over `Exports/Mercer/`, re-import, add the clip role and `EventKeys` (`hit` 11).
  Checked with `inspect_fbx.py` on both files: the staged FBX lists the same meshes and the same takes as the live
  one plus `Slash_Wide` (the only other difference is the order of two mesh objects).
- Weak point: the sweep covers its arc in about five frames; if it reads too fast in game, slow the clip rate
  rather than re-key.

## 4. Acid Sprayer recolour (done)

`Tools/Blender/build_tower_acid_s5.py` runs `build_towers2.py --only Acid` with the accent swapped from acid green to
a pale sulphur yellow (1.0, 0.9, 0.42). Same meshes, rig (`Slosh`, `Muzzle_1`), clips and file names; Albedo and
Emission changed (the FBX files were re-exported, geometry as before). Renders: `Previews/S5/Tower_Acid/`.
Unity: re-import `Tower_Acid`; set the tower's data colour and spray VFX to the same pale yellow. The round-18 hybrid
Corrosive Blast keeps its green (later continent; decide then). `Blend/Towers2_Acid.blend` is new.

## 5. Ground variants (done)

`Tools/Blender/build_env_materials_s5.py` writes three sets in the round-8 format (`<Set>_Albedo/_Normal/_Mask/
_Emission.png`, 1024 + `Low/` 512, tile = 3 world units, report per set) in `Exports/Env/Tiling/`:

| Set | For | Look |
| --- | --- | --- |
| `Glass` | 8, island tops | pale lilac fused plates, frosted patches, violet-white lit seams |
| `Slate` | 10, terrace tops | blue-black slate in long cleavage sheets, pale step edges, rare cyan lines |
| `Basalt` | 11 (17, 18 tinted) | charcoal near-hexagonal column tops, amber heat in a few joints |

Renders: `Previews/S5/Ground/sheet_env_tiling_s5.png` (3 x 3 tiling from above and at the game angle, with a cool
and a warm block to judge unit contrast). Unity: these are ground-layer swaps for a per-level `EnvironmentSet`
variant (look variety B6); the shader channels are as `Ground`. Weak points: `Glass` reads as pale flagstone more
than glass until the shader's smoothness and bloom work on it; all three show their repeat in a bare 3 x 3 field
and rely on the alt layer and decor to break it, as `Ground` does.

## 6. Gravemaw weak point (done, staged)

`Tools/Blender/gravemaw_exposed.py` opens `Blend/Gravemaw.blend` and writes to **`Exports/_staging/Gravemaw_S5/`**
(`Gravemaw.fbx`, `Gravemaw_LOD1.fbx`, `Gravemaw_WeakPoint_{Albedo,Normal,Emission,Mask}.png` + `Low/`,
`Gravemaw_report.json` merged, `blend/Gravemaw.blend` 40 MB). The live `Exports/Gravemaw/` and the live .blend are
untouched. Checked with `inspect_fbx.py`: the staged FBX equals the live one plus one bone, one mesh and two takes.

- **Part** `Gravemaw_WeakPoint` (`Gravemaw_WeakPoint_Mat`, own 512 maps, Low 256; 644 tris, LOD1 260): a vent gland
  on the nape between the collar and the crest. An amber sac with a white-hot crown and dark veins in a dark keratin
  collar, six hooked guard spines round it. Amber-yellow on a pink-and-plum animal, so it is the one thing on the
  boss in that colour. Own material on purpose: Unity pulses its emission alone (emission colour 1, 0.62, 0.12).
- **Bone** `WeakPoint` (child of `Seg_1`, a scale bone like the debris; rest centre Blender (0, -1.2, 1.09), radius
  about 0.46 m). Every existing clip keys it at scale 0.001 (constant), so the gland is a point inside the chest
  outside the window.
- **Clips**: `Exposed` 88 frames (0-10 the front slumps, the chest humps and the gland swells out with an overshoot;
  10-76 held in three heaves of 22 frames, the gland beats, the maw hangs half open and pants; 76-88 drawn in, back
  to the rest pose). `Exposed_Loop` 66 frames (loop): the held part alone, for a window a mine stun extends.
  At 30 fps the gland is out from frame 9 to 84, which is the 2.5 s window.
- **Renders**: `Previews/S5/Gravemaw_WeakPoint/`: `final_exposed_play_scale.png` (51 px per unit, four headings,
  hidden against shown), `final_exposed_strips.png`, `final_weakpoint_turnaround.png`, `final_exposed_loop.png`.

Unity import (round J):
- Copy the staged FBX files, maps and report over `Exports/Gravemaw/`, re-import (scale curves kept: "Remove
  constant scale curves" off, as for the debris). Add `WeakPoint` as an ExtraPart of the Gravemaw entry
  (`Gravemaw_WeakPoint_Mat`, emission 3) and the two clips.
- `WeakPointWindow.Opened` -> play `Exposed` to frame 76 and hold on `Exposed_Loop` while the window is open (or
  just loop `Exposed_Loop` after a 0.3 s cross-fade); `Closed` -> `Exposed` 76-88. `Extended` needs nothing: the
  loop goes on. `Broken` -> a flash on the part's emission.
- Pulse the part's emission (2 to 5, about 1.4 Hz to match the 22-frame heave); a point light on the bone is cheap
  and reads from every heading.
- The skinned renderer's bounds come from the bind pose, where the gland is full size: nothing to do.
- Aim point for hit VFX: the `WeakPoint` bone.
- Weak points: from straight ahead at play zoom the top jaw petal covers part of the collar; the glow still shows.
  The first crest spine stands just behind the gland and crosses it in a view from behind.

## 7. Level props with states (done)

`Tools/Blender/build_s5_props.py` (helpers in `s5_kit.py`), env_kit pattern: `Exports/Env/<Asset>/` with FBX, 512
Albedo / Normal / Emission / Mask and a report (placement and emission notes in each report). Static meshes, pivot on
the ground, one material each. `--only A,B` builds a subset, `--renderonly` re-renders from the exports.
Renders: `Previews/S5/Props/<Asset>_turnaround.png` and `<Asset>_game.png` (play camera, 51 px per unit, a gun-sized
cool block and a creature-sized warm block for scale), sheets `sheet_surfacerock_game.png`, `sheet_lavacrust_game.png`.

| Asset | Tris | Size (m) | What |
| --- | --- | --- | --- |
| `SurfaceRock_Dormant` | 1,500 | 2.9 x 2.8 x 0.6 | seven ash-grey slabs closed like an iris over a crusted core, orange seams (on the map from wave 1) |
| `SurfaceRock_Telegraph` | 1,500 | 3.1 x 3.1 x 0.9 | the same slabs heaved apart over the hot bulging core, keystone tipped |
| `SurfaceRock_Burst` | 2,300 | 4.7 x 4.6 x 1.1 | slabs thrown open into a crown round a pit: a churned lip (0.56 high, radius 1.2) round a black throat with a few dim cracks in the bottom; rubble (rebuilt in the third session) |
| `SurveyStake` | 320 (256 maps) | 0.85 high | colony hazard stake, yellow lamp; optional, three round a rock at radius 2.1 |
| `LavaCrust_Sealed` | 1,100 | 2.1 x 2.5 x 0.2 | one road tile of black crust, a web of cracks lit orange, thicker rafts on top |
| `LavaCrust_Broken` | 1,300 | 2.1 x 3.6 x 0.7 | the rafts shoved to both kerbs, the road between y = -1 and 1 clear |
| `Span_Intact` | 2,200 | 6.6 x 2.7 x 2.1 | five basalt deck slabs with kerb stones on two arch ribs between abutments |
| `Span_Cracking` | 2,200 | same | the middle sagging, slabs pitched and parted, kerbs gone, one rib broken, amber in the cracks |
| `Span_Collapsed` | 1,900 | same | the end slabs tipped on their abutments, a broken half against each face, rib stubs |

Unity (rounds H to K):
- **Surfacing rocks**: one per `BurrowSpots` cell, same position and yaw for the three states; swap the mesh on
  `SurfaceAnnounced` (Telegraph) and on the breakout (Burst). The Burst now reads as a pit by itself and needs no
  hole in the ground: its floor lies on z = 0 and the depth is a raised lip plus paint (`s5_kit.pit`), so it sits
  on any ground mesh; do not add `Gravemaw_Hole` under it. Emission: Dormant ~1, Telegraph pulsing 2-5 with dust
  particles, Burst 1.5 cooling to 0.5. Footprint radius about 1.6 (2.4 for the burst rubble): keep decor and build
  cells clear. The second-line rock can pulse its Dormant emission for the 6 s telegraph.
- **Lava crust**: one `LavaCrust_Sealed` per 2 units of sealed road (x along the road, alternate yaw 0 / 180),
  made for a 2-cell road (scale across for another width). Raise the emission with the wave (0.6 to 4), flash and
  swap to `LavaCrust_Broken` on `RouteChanged`. The tile edges are straight but not seamless: overlap by 0.05.
- **Span**: x along the road, pivot mid-span on the deck top (z = 0 is the ground, the rest hangs to -1.9). 6 m
  between the abutment backs: fits a ravine 4 to 5 cells wide; scale x for another. Swap on wave 11 and wave 14;
  the fall itself is Unity particles and a shake. The deck is slab-grey like the road set, not the plum ground.
- Weak points: the three rock states are separate meshes, so the swap is a cut (cover it with dust); the Burst
  slabs stand slightly sunk rather than hinged; the Burst pit is painted depth, so a camera much lower than the
  play camera would show its floor at ground level; the crust and span cracks are a voronoi web and look alike.

## 8. Landmarks (done)

Same script and format. The other five landmarks (11, 13, 14, 15, 16) are in section 13.

| Asset | Tris | Size (m) | What |
| --- | --- | --- | --- |
| `FrozenFall` (12) | 3,000 | 5.3 x 3.3 x 3.3 | rebuilt in the third session: three snow-topped ice shelves stepping forward between two buttresses, each with a ragged fringe of tapered drapes and icicles, one bay sheared off (blue fracture face, its blocks at the foot), a frozen splash and shards; cold light in the undersides and fracture lines |
| `LavaFall` (18) | 2,600 | 5.2 x 3.9 x 3.5 | three streams over a black lip into a half-crusted basin walled with cooled rock |
| `RigBeacon` (20) | 700 (256 maps) | 1.9 high | tripod mast, caged yellow lamp, two white strobes |

Unity: both falls stand with their back (+y in Blender) against a wall or raised block and open towards the camera;
`LandmarkSpec` (look variety C10) with scale 1 to 1.4. The lava does not flow (unique UVs): flicker the emission
(3-4), add a warm point light, embers and heat haze. The ice wants emission ~1.5 and the level's snow particles.
`RigBeacon`: three or four round the enlarged `Cutscene_Drill`; lamp and strobes share one emission map, so pulse
the whole material at 1 Hz or add a point light.
Weak points: the buttresses of both falls are plain boulders; the frozen fall is 400 triangles over the 2,600 of
its sibling (the icicles need them); its smallest icicles are slivers in a close-up. (The first frozen fall's
columns read as pipes; fixed, see the table.)

## 9. Ground layers and skies (done)

`Tools/Blender/build_env_materials_s5b.py`: six more tiling sets in the round-8 format, `Exports/Env/Tiling/<Set>/`
(1024 + `Low/` 512, tile = 3 units, report per set). Sheet: `Previews/S5/Ground/sheet_env_tiling_s5b.png`.

| Set | Level | Look |
| --- | --- | --- |
| `Mesa` | 13 | rose sandstone in thin wind-scoured sheets, pale sand in the lows (no Emission map) |
| `Hollow` | 14 | dark teal cave floor, worn smooth, sparse pores with violet light |
| `Lichen` | 15 | grey-green flags under ringed lichen crusts, a few rims lit gold |
| `Verdigris` | 16 | pale blue-green crust in curled cracked plates, cyan deep in the cracks |
| `Ember` | 17, 18 (red tint) | black ash crust, grey ash drifts, orange in fine cracks |
| `Drillpan` | 20 | very dark cold-grey compacted regolith with sharp gravel, a trace of orange in hairline cracks (albedo lifted in the third session: mean sRGB 0.11, was about 0.07) |

With `Basalt` (11), `North_Snow` (12), `Glass` (8) and `Slate` (10) every look of the table has a layer except 19,
which keeps `Ground` under its plum tint. Weak points: `Lichen`'s crusts read as spots from far away; `Drillpan` is
still the darkest set (readable without the floodlights now, see `env_tiling_drillpan_game.png`); all show their repeat on a bare field, as the earlier sets.

`Tools/Blender/build_skies_s5.py` (imports `build_skies.py`): `Exports/Skies/Sky_C1_Dusk.png` (19: sun just down
at azimuth -90, amber band, plum zenith, lit cloud streaks) and `Sky_C1_Night.png` (20: black, dense stars, an
orange line of crack light on the ground side, a pale floodlight haze), 2048 x 1024 + `Low/`, with
`Skies_S5_report.json` (exposure, trilight ambient). The round-26 `Skies_report.json` is untouched.
Previews: `Previews/S5/Skies/`. Import as the other skies (cube, latitude-longitude).

## 10. Small items (done)

- **Reagent VFX** (`build_vfx_s5.py`): `Exports/VFX/Reagent_Splash.png` (6 x 6 flipbook, premultiplied, pale
  yellow-white; frames, timing and pivot as `Acid_Splash`) and `Reagent_Steam.png` (6 x 6, 128 px cells, cyan-white
  wisp, straight alpha), `Low/` copies, `VFX_S5_report.json`. `Acid_Splash.png` is colourless channels: the report
  also gives the two tints (dark 0.66, 0.55, 0.2; bright 1, 0.94, 0.6) if `Vfx_AcidSplash` keeps the channel
  shader. Previews: `Previews/S5/VFX/`. The steam was redrawn in the third session: a wider, denser wisp that fills
  about two thirds of its cell (start size 0.7-1.0 world units); same file, layout and timing.
- **UI marks** (`build_ui_s5.py`): `Exports/UI/UI_Icons_S5.png` (+ `@2x`, json; cells `Regrow`, `Conditioned`,
  `Film`, `WeakPoint` in the `UI_Icons` format: white, soft dark rim, tint in code), `UI_RegrowChevrons.png` and
  `UI_ConditionFilm.png` (128 x 32 strips that tile in U, for `WorldBar`). Preview: `Previews/S5/UI/ui_s5_marks.png`.
  Either add the four cells to `IconType` or load the sheet beside `UI_Icons`.
- **R.A.T. `Park`** (`build_gadget_rat_park_s5.py`, staged in `Exports/_staging/Gadget_RAT_S5/Gadget_RAT/`): 36
  frames, brake dip (5), rock back (14), turret scan to both sides with the gun raised (10-30), ends on Idle frame
  0. Same meshes and rig; the maps were re-baked from the same source. Copy over `Exports/Gadget_RAT`, add the clip
  to the roller's view on `PathObject.Parked`. No stabiliser geometry was added. Strip: `Previews/S5/RAT_Park/`.

## 11. Not built

1. Boss cue marker (ring + chevrons, edge arrow): `Marker_RoadCue` / `Marker_RangeRing` are expected to do; check in J.
2. Stabilisers on the R.A.T., a flowing-lava UV strip for the lava fall, an animated collapse of the span.

## 12. Notes for whoever continues

- New scripts this session: `gravemaw_exposed.py`, `s5_kit.py`, `build_s5_props.py`, `build_env_materials_s5b.py`,
  `build_skies_s5.py`, `build_vfx_s5.py`, `build_ui_s5.py`, `build_gadget_rat_park_s5.py`. **No shared module was
  edited**; none of the scripts is in `build_all.py`. Nothing under `Assets/` was touched, Unity was not run,
  nothing is committed.
- `Exports/_staging/` now holds `Mercer_S5`, `Gravemaw_S5` (67 MB with its .blend) and `Gadget_RAT_S5`. It is
  **not** gitignored: commit, ignore, or delete after the copy.
- `Blend/S5_Props_*.blend` are per-batch saves of `build_s5_props.py` (the file name lists the batch); the scripts
  are the source, the blends can go.
- Earlier notes still hold: Lichenhide is not in `README.md` / `DESIGN_NOTES.md` / `MODEL_TODO.md` (nor is anything
  of this session); `Exports/_backup_r46/Lichenhide/`; the stray `C:\ArtSource\Previews\S5\Lichenhide\` outside the
  repo is still there (delete by hand).
- Runner: one Blender at a time, BelowNormal, `TD_PREVIEW_DIR` absolute. The new scripts write their previews to
  fixed repo paths under `ArtSource/Previews/S5/`. Times: a 512 prop about 1 minute, the Gravemaw add-on 2
  minutes, six ground sets 3 minutes, skies 1 minute.
- `s5_kit.cracked` draws cracks as a voronoi web; iso-lines of a noise close into rings and read as glyphs.

## 13. Third session (2026-11-28): fixes, missing pieces, landmarks

Scripts: `Tools/Blender/build_s5_landmarks.py` (new assets), `preview_s5_landmarks.py` (the landmark review),
additions to `s5_kit.py` (`glacier`, `draped`, `pit` + `throat`, `columnar`, `sandstone`, `bark`, `hull`, `web`);
edits in `build_s5_props.py` (FrozenFall, SurfaceRock_Burst), `build_env_materials_s5b.py` (Drillpan) and
`build_vfx_s5.py` (steam). No shared module was edited. Nothing under `Assets/`, Unity not run, nothing committed.

### Fixed weak points

| What | Change | Render |
| --- | --- | --- |
| `FrozenFall` | nine smooth tubes became shelves, drapes, a sheared bay (section 8 table); same folder, pivot, size and placement | `Previews/S5/Props/FrozenFall_turnaround.png`, `_game.png` |
| `SurfaceRock_Burst` | a pit instead of a mound, with no hole in the ground needed (section 7) | `Previews/S5/Props/SurfaceRock_Burst_*.png`, `sheet_surfacerock_game.png` |
| `Drillpan` | albedo lifted about a stop, still the darkest set; Normal, Mask, Emission as before | `Previews/S5/Ground/env_tiling_drillpan_*.png` |
| `Reagent_Steam` | wider and denser wisp, edges of the cell kept empty | `Previews/S5/VFX/reagent_steam_frames.png` |

Re-import these four in Unity if an earlier copy was imported; file names did not change.

### New pieces

| Asset | Tris | Size (m) | What |
| --- | --- | --- | --- |
| `SupplyPod_Closed` (15) | 1,200 | 1.5 x 1.5 x 1.5 | drop pod: white ceramic box with blue door panels and cyan light strips, yellow corner posts, four landing struts with pads, hazard-yellow beacon on the roof |
| `SupplyPod_Open` (15) | 1,500 | 2.0 x 2.0 x 1.5 | the same pod, the four doors folded down as ramps, roof on its posts, two yellow coin drums and a cyan energy cell on the deck |
| `Causeway_Span` (8) | 1,000 | 2.0 x 2.5 x 2.2 | one bridge tile: deck slab (top on z = 0), three kerb stones a side with a violet crystal stud, a two-legged pier to z = -1.8 |
| `Causeway_Head` (8) | 800 | 2.1 x 3.6 x 1.8 | bridgehead: a sill between two stepped pylons, a violet crystal lamp on each, wing kerbs on the island side |
| Lichenhide corrupted skin | texture only | 1024 + Low 512 | `Exports/Lichenhide/Skins/Corrupted/Lichenhide_Corrupted_{Albedo,Normal,Emission,Mask}.png`, made by the stock `build_corrupted_skins.py --only Lichenhide` (vein coverage 0.026, in the range of the other species); the rosettes turn violet and still stand out from the body; Face and Claws keep their shipped maps, as on every species |

All `Exports/Env/<Asset>/` with FBX, 512 Albedo / Normal / Emission / Mask and a report (placement and emission
notes in each report); colony pieces use the suit detail families (ceramic, metal), as `RigBeacon`.
Renders: `Previews/S5/Props/SupplyPod_*`, `Causeway_*` (turnaround + play camera),
`Previews/S5/Lichenhide_Corrupted/sheet_corrupted_pairs.png`.

Level 8 does use bridges: `Islands` in the level guide ("the roads between islands are bridges"), and the still
`stage/Logs/rA/c108_overview.png` shows them as bare road strips on the water, which is what the two pieces dress.

Unity import:
- **Supply pod** (`LevelEventKind.SupplyDrop`, level 15 wave 19, at Spencer's post): spawn `SupplyPod_Closed` above
  the frame, drop it (chute or thruster flare are Unity effects), blink the emission at 2 Hz, swap to
  `SupplyPod_Open` on touchdown (same pivot and yaw, footprint 1.45 between pads, 2.1 across the open doors) and
  put the pickup on its deck. Beacon, strips and cell share one emission map (strength 2.5); a yellow point light
  on the lamp (z = 1.4) is the cheap way to make only the beacon blink. `Cutscene_Capsule` is no longer needed here.
- **Causeway**: `Causeway_Span` every 2 units along a bridge (x along the road, pivot on the centre line, made for
  a 2-cell road: scale across for another). The deck top is the road level: either let the road mesh draw over it
  or sink the piece 0.02. `Causeway_Head` at each shore end, +x pointing along the bridge; its pylons stand 1.4
  from the centre line, so a gate on the bridgehead still fits behind it. The pier needs 1.8 of depth under the
  road: if the lake bed is shallower, the legs go through it unseen. Emission violet (0.72, 0.56, 1.0), 2 to 3.
- **Corrupted skin**: add Lichenhide to wherever the corrupted material sets are generated (the same four maps as
  the other species, emission as theirs).

### Landmark review (11, 13, 14, 15, 16)

`preview_s5_landmarks.py` renders each `LandmarkSpec` reuse (mesh, scale, count from
`draft_11_20/.../LevelSpecs.Crystal.*.cs`) at the play camera (51 px per unit) and at half zoom, with the same mesh
at decor scale round it: `Previews/S5/Landmarks/sheet_landmarks_reuse.png`. Verdicts:

| Level | Reuse | Verdict |
| --- | --- | --- |
| 11 | `Decor_Column` x 4 at 3.5 | fails: a pile of pink-banded cairns, the decor's own silhouette, not columns, not amber |
| 13 | `Decor_Spire` x 3 at 3.5 | fails: 10 m of the black pink-veined spire every level since 1 has, and it leaves the frame |
| 14 | `Egg_Cluster` x 5 at 3 | fails: a big egg heap, warm orange (reads as an enemy nest), no sinkhole |
| 15 | `Flora_GlowTree` x 4 at 3.5 | nearest to passing (big and readable) but it is the decor tree's silhouette in purple, not the gold the look asks |
| 16 | `Mire_Flora_DeadTree` x 5 at 3 | fails: a black tangle with no shape at either zoom |

So one landmark was built for each (`build_s5_landmarks.py`), 2,600 triangles and 512 maps as the falls:

| Asset | Size (m) | What |
| --- | --- | --- |
| `Landmark_Colonnade` (11) | 5.3 x 4.0 x 4.5 | an organ of six-sided charcoal basalt pillars of uneven height in a shallow arc, a lower rank behind, one fallen forward in drums; amber light in some joints |
| `Landmark_NeedleRock` (13) | 4.2 x 2.8 x 5.2 | rose sandstone cut by wind into stacked beds: a tall leaning needle, a shorter pillar under a balanced capstone, an arch between them with hot-white crystal in its eye, a stump |
| `Landmark_Sinkhole` (14) | 5.6 x 5.6 x 2.3 | a broken teal lip round a black throat with violet light in the bottom, eight rock fangs leaning in over it, tendrils with violet tips, three burrow mouths on the flank; a pit by paint, no hole in the ground needed |
| `Landmark_ElderTree` (15) | 4.5 x 3.1 x 4.6 | four braided dark stems on buttress roots carry three scalloped cap shelves at different heights and sides, moss-green above, gold gills and rims, gold lantern pods on threads |
| `Landmark_SaltTree` (16) | 4.5 x 3.5 x 4.8 | three thick bone-pale trunks with snapped antler limbs and splintered tops, one fallen, blue-green crust in patches and cyan salt crystals on the breaks and at the feet, on a cracked salt pan |

Renders: `Previews/S5/Landmarks/<Asset>_turnaround.png`, `_game.png`, and
`sheet_landmarks_built.png` (per level: reuse at play zoom, reuse at half zoom, the built landmark at both, the
decor mesh round each for comparison).

Unity import: add the five as landmarks of the level's `EnvironmentSet` variant and change each `LandmarkSpec` to
`Mesh = "Landmark_<Name>"`, `Scale = 1` (0.9 to 1.2 is fine), `Count = 1`; cells as drafted. Front is Blender -y.
Keep decor and build cells 3 units clear. The glow is baked per landmark in the level's accent (amber, hot white,
violet, gold, cyan), so `DecorGlow` must not retint them; emission 2 to 3. A point light in the accent colour at
each (in the sinkhole's throat, under the elder tree's shelves) is the cheap extra. The level 14 draft names the
landmark "ring of rifts with burrows": the sinkhole is one piece and replaces that ring.

Weak points: the needle rock is rose on rose ground, so at half zoom it reads by silhouette and shadow more than by
colour (a darker or paler `RockColor` under it would help); the sinkhole is dark on dark teal at half zoom and
leans on its violet; its tendrils are stiff; the colonnade's pillar faces are plain between the joints in a
close-up; the elder tree's lanterns do not sway (no sway mask was written); the pod's hazard stripes on the corner
posts did not survive the bake (the posts are plain yellow).

### Notes for whoever continues

- `Blend/S5_Third_*.blend` and `S5_Props_FrozenFall.blend`, `S5_Props_SurfaceRock_Burst.blend` are per-batch saves
  of this session; the scripts are the source, the blends can go.
- `build_s5_props.py` and `build_s5_landmarks.py` with `--only` on several names: the first writes a contact sheet
  named after the first asset (`sheet_<first>_game.png`), so run single assets or the usual groups.
- `build_env_materials_s5b.py --only <Set>` overwrites the six-set contact sheet with one set; run it without
  `--only` (3 minutes) to keep the sheet whole.
- Times this session: a landmark about 1 minute, a pod 40 seconds, the corrupted skin 1 minute.
