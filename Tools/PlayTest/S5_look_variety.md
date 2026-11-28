# S5 – Look variety for Crystal Plains, levels 11–20

2026-11-27. Design brief, nothing built. Based on `ProjectGenerator.Tints.cs`, `VisualTheme`, `EnvironmentSet` (`CrystalPlains.asset`), `Theme_C1_01/07.asset`, the S5 spec and the overview stills of levels 7–10 (`stage/Logs/rA`, `rC2`). Levels 1–6 were read from their tints only, not from stills.

## 1. Diagnosis: why the levels look alike

**What varies per level today** (all through `CampaignLevelSpec.Tint` -> `Palette` -> `VisualTheme`): background, light colour/intensity, sun pitch/yaw (7, 9, 10 only), sky, fog colour/density, bloom, vein strength, water colour, rift colour, the six-slot `Props` list, ambient mote rate/rise, `GroundLift`; and through the layout: lakes, rifts, islands (8), terraces (10), raised ground.

**What every level shares:**

| Shared | Effect in the stills |
| --- | --- |
| One `EnvironmentSet` (ground, alt, road, plaza, cliff, element textures) | Same violet-black ground with magenta moss patches and the same lilac cobble road on 7, 8, 9 and 10. `theme.GroundColor` cancels out of the painted tint (`EnvironmentSurface`: `_PaintReference`); only `GroundLift` gets through. |
| Decor materials baked in Blender | Crystals glow pink and spires are black with pink veins on every level, also on Sparkfield whose accent is yellow. `AccentColor`/`PlantColor` reach only the procedural props, which a level with a set does not use. |
| Props list drawn from 6 of 16 kinds | Rock, Boulder, Crystal, Spire, Scree, Frond. The set already holds Column, Spike, Mushroom, GlowTree, Tendril, Egg, IceShard, Snowdrift, DeadTree, Reed, unused in C1. |
| Grading identical | Contrast 12, saturation 8, shadow/highlight tints near white on every theme. |
| One sky cubemap, one `Mist_CrystalPlains`, one liquid set, 3 silhouettes, no landmarks (`_landmarks: []`) | Same horizon, same mist colour, nothing to recognise a level by. |
| Only Water and Rift as terrain | Lava, Ice, Bog and Quicksand exist (`LayoutTerrain`: Fire, Ice, Bog, Sand) with origins in the set, unused. |

So: shapes differ, but hue, decor colour, road and horizon are constant. Seen as thumbnails, 7–10 are four violet rectangles with pink dots; only 8 (black water) is recognisable.

## 2. Look table

Units keep the colour rule (colony cool, creatures warm). Where terrain goes warm (17, 18) or cold-bright (12, 16) the road stays a neutral mid-grey and the ground beside it stays dark or pale enough for both sides to read; verify with a creature still.

Sun = pitch/yaw. Fog = density. 1–10 as built (hex from the tint table).

| # | Name / tint | Palette | Light, time | Fog | Ground variant | Terrain feature | Landmark | Decor family | Ambient |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | Landing Site / Crystal | #262938, #999EFF | white-blue, 42/-35 | 0.010 | base | open plain | none | rock, crystal, frond | motes 10 |
| 2 | Glass Meadows / Wood | #1F2B2E, #66F2D9 | same | 0.010 | base | lake | none | frond, glow tree, mushroom | forest 18 |
| 3 | Shard Ridge / Sand | #332E33, #E6C7FF, sand #9E8C70 | same | 0.010 | base | sand flats | none | boulder, spire | motes 10 |
| 4 | Fault Line / Stone | #2B292B, amber #FFB373 | same | 0.010 | base, veins 0.65 | amber rifts | none | boulder, scree | motes 10 |
| 5 | Quartz Flats / Water | #212939, #66CCFF | same | 0.010 | base | pools | none | frond, reed | motes 10 |
| 6 | Crysium Vein / Vein | #1F1F33, #8CE6FF | same, bloom 1.6 | 0.010 | veins 0.7 | vein field | none | crystal, spire | motes 16 |
| 7 | Whistling Narrows / Canyon | #3B262E, #DB9EF5 | warm, low side 26/-68 | 0.014 | lift 1.25 | hairpins, 2 rifts | none | boulder, spire, scree | wind dust 24 |
| 8 | Prism Causeway / Prism | #575478, water #080A21 | cool white 1.7, bloom 1.9 | 0.010 | lift 2.2 | islands in black water | none | crystal, spire | motes 14 |
| 9 | Sparkfield / Storm | #1A1F57, #FFF29E | electric, high 58/24 | 0.012 | lift 1.35, veins 0.9 | plain | none | spire, crystal | sparks 26, rise 0.5 |
| 10 | Thousand Steps / Terrace | #334054, #73F2FF | cold white 40/18 | 0.012 | lift 1.35 | three terraces | none | boulder, scree | wind 12 |
| 11 | Basalt Gate / Basalt | charcoal #2A2C30, steel #9FB4D0, amber #FFB04A | steel-blue noon, 60/0, hard | 0.008 clear | lift 0.8, ground tint grey, no moss (alt 0.9) | raised basalt blocks between 5 gates | colonnade of giant columns at gate 3 | **Column**, boulder, scree; no crystal | still air, motes 5 |
| 12 | Ironback Pass / Pass | snow-grey #8E98A6, ice #CFE8FF, rock #4A505A | white-blue, low 30/150 (from behind), rim 0.9 | 0.020 pale #5A6878 | lift 2.0, tint cold white | **Ice** sheets, two pass walls | frozen fall on the north wall | **Snowdrift, IceShard**, boulder | snow falling, rate 30, rise -0.3, Blizzard |
| 13 | Longshot Mesa / Mesa | rose #B07A78, shadow violet #5A4690, hot white #FFF4E0 | evening, 16/80, longest shadows | 0.006 clear | lift 1.7, tint rose, moss 0.8 | central mesa plateau | needle rock on the mesa (spire x3) | boulder, scree, sparse spire | rare dust 4 |
| 14 | Hollow Strata / Hollow | teal #0E2A2E, violet #A66BFF | dim teal 0.9, overhead 72/-35, flat | 0.022 teal #0A2024 | lift 0.9, tint teal, moss 0.3 (dense) | rift + quicksand + pool, one per front | sinkhole: ring of rifts with burrows | **Mushroom, Tendril, Egg** | spores rising 22, rise 0.25, Hive |
| 15 | Lichen Terraces / Lichen | grey-green #5F6B4E, gold #FFC84A | warm morning #FFE2B0, 34/-120 | 0.018 warm #3A3020 | lift 1.5, tint olive, moss 0.35 gold-green | terraces + **Bog** pools | giant glow-tree grove on the top step | **GlowTree, Frond, Reed** | gold pollen 16, drifting, Marsh |
| 16 | Corroded Basin / Verdigris | crust #7FB5A6, pool cyan #35E0D0, steam white | overcast neutral #E4F0EA, 64/40, soft | 0.016 pale green #2A3A36 | lift 2.0, tint blue-green, veins 0.2 | crater rim ring, cyan bog pools | the crater itself + dead-tree stand at the rim | **DeadTree**, reed, rock | steam columns over pools, 12 |
| 17 | Ember Shelf / Ember | black #121012, orange #FF7A1E, ash grey #6A6460 | dim 0.8, orange rim 1.0 from below, 50/-35 | 0.020 smoke #1A0C08 | lift 0.7, tint black, veins 0.85 orange | sealed lava crust with thin cracks | the crust road (cracks brighten per wave) | **Spike**, scree, boulder | ash falling 20, rise -0.15, Lava |
| 18 | Molten Stair / Molten | red-black #3A0C10, lava #FFD060 | warm #FFB090 1.2, 38/-90 down the stair, bloom 2.0 | 0.012 red #200608 | lift 1.1, tint dark red | open **Lava** channels beside the 40-cell straight | lava fall at the head of the Stair | spike, **Column**, amber crystal | embers rising 28, rise 0.8 |
| 19 | Kestrel Drop / Dusk | purple #3A2A55, amber #FFA040, floodlight #DCEBFF | dusk, 15/-90, highlights amber, shadows purple | 0.014 amber haze #3A2418 | lift 1.2, tint plum | ravine (long rift) under two spans | the north span (falls in wave 14) | boulder, frond, few crystals | slow dust in floodlight cones 8 |
| 20 | Drillhead Prime / Drill | near-black #0C0C0E, white #F4F8FF, hazard #FFD21E, crack #FF6A1A | night: sun 0.5 at 75/0, floodlights carry it, contrast 30 | 0.008 black | lift 0.6, tint neutral black, no moss | surfacing rocks and orange cracks | colony rig, enlarged, with hazard beacons | rock, scree only | drill dust plume, sparks 10, rise 0.6 |

Check of the rule: every neighbour pair in 10–20 differs on palette, light, ground, feature, landmark and decor (17/18, the closest pair, differ on palette black-orange vs red-yellow, crust vs open channels, ash down vs embers up, spike vs column, lift 0.7 vs 1.1). No palette + feature pair repeats in 11–20.

## 3. Implementation path, cheapest first

**A. Data only (tint table and level spec; do for all ten).**
1. Ten entries in `ContinentTints` with the hex above: Background, Rock, Accent, Water/Lava/Ice/Bog, Rift, Light, LightIntensity, SunPitch (15–80), SunYaw, Sky, Rim, Fog, FogDensity, Bloom, Vein, GroundLift, AmbientRate/Rise, Ambience.
2. **Grading, unused so far**: set `Contrast`, `Saturation`, `ShadowTint`, `HighlightTint` per tint (fields exist in `Palette`). Suggested: 12 saturation -10; 13 shadows #B49CFF; 17 shadows #FFB090, saturation 0; 19 shadows #B090FF + highlights #FFD0A0; 20 contrast 30, saturation -5. This alone shifts the whole frame off violet.
3. **Props from the unused ten kinds** (bold in the table). The meshes are already in `CrystalPlains.asset`.
4. **Liquids**: `TerrainShare("Ice"/"Bog"/"Fire"/"Sand")` and `IslandLiquid` per level; nest species already follow terrain.
5. Negative `AmbientRise` for snow and ash (the field has no minimum; verify the emitter box).

**B. Generated data assets (generator copies, no runtime code).**
6. Variant `EnvironmentSet` per look, copied from CrystalPlains by the generator with other scalars: `_altCoverage` (moss amount), `_sparkleColour`, `_sparkle`, `_veinChance`, `_scatterChance`, `_silhouetteCount`, silhouette list (Mesa only for 13, Ridge only for 11/12, none for 20). Theme points at its variant.
7. Variant `MistDefinition` per look (colour, glow): white for 12, teal for 14, gold for 15, steam for 16, smoke for 17, none for 13 and 20.

**C. Small code (two fields and a shader multiply; highest value per line).**
8. **`VisualTheme.GroundTint` + `RoadTint`** multiplied onto the ground/alt and road layer albedo in `EnvironmentGround.shader`. Today the ground hue cannot change at all; this is what the "ground variant" column needs.
9. **`VisualTheme.DecorGlow` (default: none)**: `PropScatterBuilder` already copies materials for far decor; copy once more per theme and replace the emission hue (and optionally multiply albedo by `RockColor`). Ends "pink crystals everywhere".
10. **`LandmarkSpec` in the level spec** (mesh name from the set, cell, scale, glow): one enlarged existing piece or formation off the road, with decor clearance. Covers 11, 13, 14, 15, 16 with existing meshes; 17, 19 are the `RouteSchedule` views the spec already asks for.
11. Ambient drift: an x/z wind velocity per theme in `AmbientParticlesBuilder` (now 0, 0).

**D. Blender, optional, only after Remco has seen A–C on a contact sheet.**
12. Unique landmarks: frozen fall (12), lava fall (18), span (19), rig beacons (20).
13. One extra ground layer pair (snow, basalt slab) if the tint in C8 reads as "same ground, other colour".
14. A dusk and a night sky cubemap (19, 20).

Suggested order: A on 11 and 12 with the next map round, C8 + C9 before 13, then the rest follows the table.

## 4. Checklist per level

1. Tint entry exists with every field of the table row; the spec names it.
2. Sun pitch/yaw differ from both neighbours by 15 degrees or more on one axis.
3. Grading set (not the 12 / 8 / white defaults) where the row names it.
4. `Props` holds the bold kind at least twice in six slots; no kind list equals a neighbour's.
5. Terrain shares name the row's liquid; pool colour set in the tint.
6. Environment and mist variant assigned (B6, B7); moss coverage as in the row.
7. Ground tint and decor glow set (C8, C9) once available.
8. One landmark placed, visible in the overview, outside every kill zone and decor clearance.
9. Ambient rate/rise/drift and `Ambience` set; Low profile still shows the level's hue (it drops mist and particles).
10. Readability stills at a gate: a Gun Turret, Spencer, a warm creature and a flyer shadow all separate from the ground; road reads as road. Fail = darken or desaturate the ground, never recolour units.
11. `DecorClearanceTests` and the level validator pass; no new warnings.

**Side-by-side check (once per round).** Take `c1NN_overview` clean (no HUD, wave 0) for all 20 with the existing shots script, scale to 480 x 270, paste in a 5 x 4 sheet `Logs/<round>/c1_contact.png`. Pass when:
- at 25 % zoom every level 11–20 can be named without the caption;
- mean colour of the field (downscale each still to 8 x 8, average, convert to Lab): neighbours differ by Delta E 12 or more, every pair in 11–20 by 8 or more;
- no two adjacent stills share both the dominant decor silhouette and the liquid kind;
- Remco gets the sheet with one question: "which two look most alike?" and that pair gets the next tweak.
