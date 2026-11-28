## Round S5 M4f: Remco's playtest of Ironback Pass (2026-11-28)

Not committed. Gameplay data of levels 1-10 is byte for byte the round's start (`TowerDefenseWorkers/rM4f/md5_data_*.txt`).

### 1. What changed

- **White squares round every blow (item 1).** Cause: `GlowDecal.Additive` built its cards on the stock lit shader set
  to additive. That shader mixes the scene fog INTO the pixel, so where the card's texture was black it still added the
  fog colour: a pale square the size of the card. Invisible on levels 1-10 (fog nearly black), plain on Ironback Pass
  (fog 0.35/0.41/0.47) and worse in the squall. Every additive card shared it: strike marks, shock rings, flashes, glow
  pools, the Warlord's volley and sweep marks, the liquid's glow sheet (`TerrainLiquidBuilder`), cutscene cracks.
  Fix at the root: a shader of their own, `Game/GlowAdditive` (same property names, fog only dims the glow, worked out
  per pixel), `GlowDecal.AdditiveBase()`, a shader keeper for the build (`Tools/Generate/Shader Keepers` was run: the
  Boot scene and `ShaderKeepers/GlowAdditive.mat`). The lit set-up stays as the fallback.
- **The squall and the ice lakes (item 2).** The squall is the scene fog. `Game/Liquid` and `Game/BossDecal` take the
  fog through a vertex factor that comes to nothing under the orthographic camera, so they never were fogged (their
  looks were tuned so) and showed dark through the white. They now take the squall's share of the fog
  (`SquallFog.hlsl`, global `_SquallFogShare` set by `LevelWeatherView`: 0 in clear air, so no level's look moves).
  The frozen fall was fogged all along. **The announcement existed but came a wave late**: the squall closes in over
  the wave before the first one it hides (wave 18), `Dlg_L12_Whiteout` fired at wave 19. It fires at wave 18 now.
- **No harvest cap (item 3).** `DroneDefinition.MaxActive` 0 = no limit (`Unlimited`), `HarvestDrone` is 0,
  `LevelContext.MaxDrones` gives int.MaxValue, the card reads "150   x3" (`base.drone_count_open`, added by hand to
  `en.ui_menus.txt`), the upgrade screen no longer lists "Extra drone" for it nor "At once". The upgrade asset
  `HarvestDrone_Count` stays in the catalog and in old saves, unused. Harvesters share the nodes without claims
  (each takes the nearest node with ore, the stock is one array), the ore is finite, so more drones only bring it in
  sooner; the drone energy (150 each) is the limit. The model and the bots buy one harvester and are untouched.
- **Crystal Warlord (item 4).** The sword: it had no strike clip, only the Sweep on its Pulse power every 8 s, so at a
  gate it stood with the sword at its side between sweeps. The Sweep is now also its Attack clip (art asset and
  corrupted skin by hand, `BlenderArtCatalog`); a boss already braces for every blow on a gate, gun or the base, so
  each one is a swing. The plate: `CrystalRegrowth` gave a flat 60 points per 14 s on a plate of 1780 (Medium), and
  showed a puff of sparks. It now grows in the plate's own scale (`BossAbilities`, and `WaveLoad` the same), 120 per
  pulse as defined = 13 % of the plate on every difficulty, with a crown of crystal plates closing onto the body and a
  ring (`PlateRegrowthView`). ShardVolley stands beside the sweep, it replaces nothing.
- **Decor at the gate (item 5).** The long ice lake's shore reached into gate (29, 16). The lake ends two cells
  earlier (`LiquidRect` to x 10). Three cells would break `Round88mTests` (the long road's kill zone, 69 +/- 2).
- **Basalt Gate Hard (item 6).** Start money 470 -> 360 (the level's own sum), early boss share 0.9 -> 1.4
  (`BasaltEarlyBoss`). See 3.
- Calibration re-stamped twice (after the regrowth, after the lake): inputs 8815feb9 (current).

### 2. Stills (`stage/Logs/rM4f/`)

`sheet_before_cragback.png` / `sheet_after_cragback.png` (Cragbacks striking guns, gun hits), `sheet_before_warlord.png`
/ `sheet_after_warlord.png` (the boss's volley and sweep), `whiteout_before_overview.png` / `whiteout_after_overview.png`,
`whiteout_*_fall.png`, `whiteout_*_play.png`, `sheet_boss_after_swing.png` (the sword on the gate, 6 frames apart),
`sheet_boss_after_grow.png` and `boss_after_grow_06.png` (the plate crown; plate 261 -> 388 of 953 in one pulse).

### 3. Bots (sensible, x1, seeds 1-3)

- Guard, unmoved: Shard Ridge Medium 700 x3, Hard lost/668/668, Prism Causeway Medium 782/800/782, Sparkfield Hard 900 x3.
- Ironback Pass Medium with the real regrowth: won 746 / 732 / 800 of 800.
- Basalt Gate Hard: start 400 with early boss 1.4: 900, 900 (third run lost to a worker). Last boss 1.45: refused by
  `WaveFormulaTests` (7130 over Ironback's 5375; 1.09 is the ceiling), reverted to 1.07. Start 320: 900 / LOST at wave
  21 / 900. Start 360: 900 x3. **The target (3 wins with some base loss) was not reached: this level loses whole or
  not at all for the bot.** 360 is the tightest start that wins 3/3.

### 4. Open

- Basalt Gate Hard: no base loss between "whole" and "lost". Next levers: the Bulwark procession (waves 10, 15, 16, 21
  reach 88-100 % of the road), or raising the last-boss ladder of 11-14 together.
- The plate crown is flat-shaded placeholder crystal; a Blender plate would look better.
- Remco's save may hold a bought "Extra drone" level that now buys nothing (no refund made).
- Many harvesters stack their chips up the Drones panel (38 px each); no cap on the strip.
- From M4e and still open: the causeway, Longshot Mesa's mesas, Psycho of 13 and 14, Easy of 11-14.
