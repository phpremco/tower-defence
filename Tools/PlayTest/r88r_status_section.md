<!-- Round 88r: this text belongs at the end of Docs/STATUS.md (after the round 88q section). The agent may not write
     Docs/. -->

## Round 88r: drones left alone, Hard's rock a tick tougher, every attack in the look of its creature (2026-11-26, night)

Not committed. All work in the stage, copied back once at the end. Remco after Shard Ridge on Hard (88q): "better;
I miss the target rings of the bosses; still JUST a bit too easy; match the impact to the creature; the Cragbacks
attack the drones, they should not; make all attacks cool." Curator addendum: the ring takes the theme of whoever
attacks, and the effects may be bold.

### 1. No creature attacks a drone

- A drone no longer joins the level's `StructureRegistry` (`Drone.Initialize`, and after a recharge). Every path a
  creature or a boss picks a target from reads that registry (the braced blow on a gun, a boss's volley, laser and
  pulse, the continent bosses' blasts), so nothing aims at a drone, braces at it, stops for it or catches it in a
  blast. The balance model, the bots and the ledger never modelled drone damage: nothing to remove there.
- Left in place, now unreachable in play: a drone's hull, `Downed`, the recharge at home and the "Charging" state of
  the HUD strip (round 88g). Nothing damages a drone any more. Remove it or keep it for a later hazard: Remco's call.

### 2. Hard: plated walkers x1.3

- `BalanceRules.PlatedHealth` Hard 1.2 -> 1.3 (Easy, Medium, Psycho 1); `Hard.asset` restamped by `ApplyWaves`. No
  wave changed. Model = game (the ledger reads the same profile field).
- Guard run (bots, x1, seeds 1-3, strategy 4, Shard Ridge Hard): **3/3 won**, base 628, 668, 636 of 700. In 88p (x1.2)
  it was 2/3. The bot run is therefore NOT harder than 88p's; the likely reason is the drone change (the repair drone
  is never shot down any more), which was not measured apart. Whether it feels harder to Remco is open.

### 3. Boss target rings

- Cause: the Shard Ridge bosses (Core Wisp, Brood Mother) never strike a gun; they fight through powers (volley,
  pulse) and bite gates and the base. Only a braced blow on a gun laid a mark, so they never showed one.
- Now: the mark lies under every gun a boss's volley flies at (closes over the flight, snaps open on the landing),
  under the thing a boss's beam burns or is about to, round the boss while a pulse builds (the ring of its reach,
  from 1.2 s before), and under a gate or the base a boss stands at, before every blow (`Enemy.SiegeBraced`, a
  view-only event raised on arrival and after each blow; the siege itself is unchanged). The very first blow on
  arrival can land untold when the creature arrives with its cooldown spent.
- `BossAuraView` (the dull-red ground ring with chevrons) showed on every level boss probed: Core Wisp, Brood
  Mother, Pack Alpha, Slime Monarch, Crystal Warlord, Storm Matriarch, Acid Empress, Sky Sovereign, Roller King,
  Hive Queen. Unchanged.

### 4. Every attack in the theme of its creature (view only)

- Data: `EnemyDefinition.StrikeTheme` (Claw, Molten, Arc, Acid, Crystal, Ember, Frost, Spore, Dust), written with
  the style and colour by `ProjectGenerator.StrikeLooks`, which now lists every kind that can hurt anything (37).
  New colours: charge is hot magenta (Core Wisp, Wisp; never the colony's blue-white), rime violet (frost kinds),
  sand, flame. The look of a theme is one table, `StrikeLook` (what is thrown, what it sheds, sparks, chips, what
  rises, the mark that stays, the edge of the ring, the runner of a slam).
- A power that hurts (pulse, laser, volley) is drawn in the boss's strike colour and theme, not in the power's own
  colour (`BossAbilityDefinition.HurtsStructures`); the powers' `_color` is still used by spawn, rally, ward, regrow.
- The ring under the target has the edge of what is coming (`MarkEdge`, seven procedural textures): fangs, a lava
  crust with cracks, a zigzag of charge, a dripping band, slivers, tongues of flame, grains. Each creature has its
  own ring; two that aim at one gun show two.
- Thrown things (`EnemyBoltView`): acid glob that drips, lava bomb and fireball with ember tails, crystal and ice
  shards, spore pod, spine dart; a charge throws nothing: a jagged leader creeps to the target and the arc snaps
  bright and forked on the landing. The wide pale wake of a boss's volley is gone (thin streak for all).
- The blow (`StrikeImpactView`): flash, a point light for a fifth of a second (High only), a shock ring with the
  theme's edge running out to about two cells, streaks, chips or splats, smoke or steam, and a mark that stays one
  to two and a half seconds (scorch, acid pool, sliver star, claw rake, crackle). Bosses 1.8 times. Low: half the
  particles, no light.
- Slam runners: lava crack (as 88q), a surge of slime (Slime Monarch), three gouges (Bulwark).
- Sound: on a braced blow one existing clip per theme under the creature's own impact (steam for lava, fire and
  spores, the Tesla shot for charge, acid sizzle, decor smash for crystal, freeze for ice), soft, rationed. Not
  listened to.
- An ordinary creature's bite on a gate only got its chips in the theme's cell and colour; in the stills that is
  barely visible (Skitter, Wisp, Roller, Prowler at a gate show almost nothing). Open.
- Not touched: the continent bosses' own signature mechanics (dives, wards, fissures); they only got a theme for
  their bites on a gate or the base, and that was not looked at (a Frost Warden spawned outside its arena hung the probe).

### Stills (stage, `Logs/r88r/`, 1920x1080, zoom 2.2-2.6: closer than play)

- `group_walkers.png`, `group_bats1.png`, `group_bats2.png`, `group_bosses.png`, `group_claws.png` (gun strikes),
  `group_volleys.png`, `group_powers.png`, `group_arc.png`, `cw_pulse_sheet.png`, `bm_gate_sheet.png` (boss powers
  and a gate), `group_gates.png` (ordinary bites). Some sheets predate the last tuning (flash, pulse, claw rake).
- Lava (Cragback, Shalebat): crusted amber ring, the crack to the gun, yellow flash that lights the road, a wobbly
  crust ring running out, embers, a yellow-orange scorch star under the gun. Reads as lava.
- Charge (Core Wisp, Storm Matriarch): magenta (amber for the Matriarch) zigzag rings on every target and round
  the boss, pale jagged leaders from the boss to the guns, star burns after. Reads as lightning. The bright forked
  arc of the landing itself was never caught in a still. The pulse is very bright at the boss for a blink (toned
  down after the still, not looked at again).
- Acid (Skyray, Stinger, Tidebat, Slime Monarch, Acid Empress, Brood Mother, Sky Sovereign's beam): drip-edged
  ring, a glob with drops falling off it, green splats on the gun, a drip-edged shock ring. The Slime Monarch's
  pool covers the foot of the gun for about two seconds.
- Crystal (Shardback, Crystal Warlord) and ice (Frostbat): sliver rings, thin shards, a burst of bright splinters,
  a sliver star; the Frostbat's in pale violet.
- Fire (Emberbat): a fireball with an ember tail, a ring of flame tongues, a lick of embers rising off the gun.
- Spores (Mossbat) and grit (Dustbat, Roller King): rings of grains, a green cloud or a sandy puff. The plainest two.
- Claws (Bulwark, Pack Alpha, Hive Queen): fang ring, red gouges along the ground for the Bulwark's slam, three
  small red slashes across the gun. A first version drew the rake huge and white over the gun; fixed and looked at again.
- Not stilled at all: Mirebat, Mireleech, Oozer, Fire Larva, Shard Crawler and Runner, the six continent bosses.
- Not judged: motion, sound, the Low profile, gameplay zoom, a crowd of strikers on one gun.

### Checks

- Compile clean in the stage (the known CS0618 warning). EditMode, targeted, on the stage's editor: Round88rTests
  9/9, Round88pTests 7/7, 88o 7, 88n 9, 88nFlyer 3, 88m 7, 88l 7, 88k 3, 88j 8, 88i 8, 88h 8, 88g 23, 88f 6, 88d 6,
  88c 10, 88a 7, 88aFeel 9, EnemyBehaviour 19, RepairDispatcher 11, DroneIntro 4, DroneLens 2, CreatureArt 32,
  MarkerArt 11, VfxArt 7, BossFxArt 7, ParticleMaterial 5, Audio 3, AudioContent 5, Layout 47, ElementCoverage 4,
  ContinentFinale 6; CombatRulesTests 20/21 (the known stale grace gate). No full suite, no PlayMode test.
- The level validator was not run on its own this round (no level asset changed; LayoutTests 47/47 uses it).

### Open

1. Does Hard feel a notch harder to Remco (the bot guard got easier, see 2)?
2. Ordinary gate bites are still nearly invisible.
3. The drone hull and recharge code is unreachable now (see 1).
4. A Core Wisp's first volley after it appears found no target in the probe and retried two seconds later; not
   looked into (not this round's code).
5. Calibration stale (PlatedHealth is in the input hash).

### Files

New: `Scripts/Core/MarkEdge.cs`; `Scripts/Enemies/` StrikeTheme, StrikeLook, StrikeDecal, StrikeRunner,
StrikeImpactView, StrikeMarkView; `Tests/EditMode/Round88rTests.cs`; `Tools/PlayTest/` r88r_strike_stills.sh,
r88r_probe.cs, r88r_sheet.py, r88r_group.py, r88r_zoom.py, r88r_editmode.sh, pressure_r88r_guard*.txt, r88r_*.md.
Changed code: `Drones/Drone`; `Balance/BalanceRules`; `Core/GlowDecal`; `Enemies/` Enemy, EnemyDefinition,
BossAbilityDefinition, BossAbilities (LaserColor removed), BossAbilityView, EnemyView, EnemyBraceView, EnemyBoltView
(rewritten), BoltBurst (emptied); `Boot/CreatureChorus`; `Editor/ProjectGenerator.Bestiary`; test Round88pTests.
Changed data: `Difficulty/Hard.asset`, every enemy asset (`_strikeTheme`, some `_strikeColor`, `_strikeStyle`).
Obsolete: `Scripts/Enemies/BoltBurst.cs` (+ .meta): an empty component, delete it.

## For Docs/COMMANDS.md (round 88r)

- `SHOTS="cw:CoreWisp:0:0.3:2.2:volley" SEQ="10 12 11 3 6 14" OUT=Logs/r88r bash Tools/PlayTest/r88r_strike_stills.sh 2 2`:
  the last field is a wind-up share (a braced blow, as r88p) or `volley`, `pulse`, `laser`, `gate`, `base`.
- `python -I Tools/PlayTest/r88r_group.py out.png "0 2 4 5" 560 400 Logs/r88r/crag Logs/r88r/shard`: one row per creature.
- `bash Tools/PlayTest/r88r_editmode.sh <Class> ...`: EditMode classes on the stage's editor.
