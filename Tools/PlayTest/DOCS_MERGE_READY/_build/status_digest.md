## Current state (2026-11-28, through round S5 C5)

The short version of where the project stands, written when rounds 88h to S5 C5 were merged into this file. Everything
below it is the log, oldest first; where a later round changed a fact, the round's section says so under its heading
("Later rounds") or here. The sections "Where we are" to "Handy facts" right below are the notes of October and are
kept as history.

**Where the work is.** S5 (Crystal Plains levels 7 to 20) is under way, defined by `Tools/PlayTest/S5_spec.md` and
`S5_decisions.md`. Rounds Pre-A, A, B, C and C2 to C5 are done: levels 7 to 10 exist, are long and are balanced. Next
is row D of the spec. Nothing from round 88h on is committed (HEAD is round 88g, 650666ff); the rounds worked in the
stage (`TowerDefenseWorkers\stage`) and were copied back into the project.

**The ten levels of Crystal Plains** (scalar: `Tools/PlayTest/wave_tuning.txt`; start money:
`Tools/PlayTest/r88e_start_money_arg.txt`, with the reason per cell in `start_money_pins.txt`; "rule" is the shared
`StartMoneyRule`'s sum):

| Level | Waves | Map | Scalar | Start money E / M / H / P |
| --- | --- | --- | --- | --- |
| 1 Landing Site | 12 | one road, old gate rule (13 / 87 / 93 %), not forward | 0.76 | 160 / 200 / 200 / 600 |
| 2 Glass Meadows | 12 | one road, one group of four gates | 0.95 | rule (176) / rule (220) / 220 / 660 |
| 3 Shard Ridge | 16 | two fronts (3 + 2 gates) | 0.85 | 192 / rule (240) / 350 / 920 |
| 4 Fault Line | 16 | two fronts (3 + 2 gates) | 1.04 | 208 / 290 / 400 / 740 |
| 5 Quartz Flats | 17 | one road, one group of four gates | 0.93 | rule (224) / 280 / 240 / 520 |
| 6 Crysium Vein | 18 | two fronts (3 + 2 gates) | 0.79 | rule (240) / 360 / 370 / 800 |
| 7 Whistling Narrows | 24 | one road in an S, base on the west edge (`Flip`), two gate groups | 1.47 | 220 / 245 / 340 / 720 |
| 8 Prism Causeway | 28 | islands, two causeways (3 + 2 gates) | 1.85 | 230 / 260 / 460 / 640 |
| 9 Sparkfield | 26 | one road, two hairpins, lightning from wave 12 | 1.5 | 250 / 320 / 250 / 520 |
| 10 Thousand Steps | 36 | one road down three steps, terraces, three gate groups, a surge at waves 28 to 30 | 2.1 | 250 / 300 / 370 / 880 |

**Facts that replace what older sections say**

- **Layout.** Every level from Glass Meadows on is a forward-defence map: gate groups at 35 to 75 % of the walk, a kill
  zone per group, a closed approach, a small second line before the base (rounds 88i to 88l; Docs/LEVEL_GUIDE.md,
  "Forward defence and defence in depth"). Landing Site is not and stays as it plays (Remco). S5 added a mirrored map,
  an island map and a terrace map (rounds S5 A and C).
- **Waves.** A formula with one scalar per level (round 87) plus the level's own levers in its spec: `WalkerShare`
  (the scalar per difficulty, S5 C2), `EarlyBossShare` (S5 B), `Crowd` (S5 C4), `AirRaidScale`, and start money.
  `DifficultyScale` is 1.23 / 1.634 / 1.074 / 1.38 and frozen for S5. Level bosses: `BossDifficulty` 0.7 / 1 / 1.22 /
  1.8 (88p). Plated walkers on Hard x1.3 (`PlatedHealth`, 88r). Levels may be long: Remco, "waves up to 60 are fine";
  a lengthened level's scalar follows the length rule (S5 C5).
- **Maps of fronts** (Shard Ridge, Fault Line, Crysium Vein, Prism Causeway): every wave comes down both roads and
  leans on one of them (`FrontLean`, 88m), raids lean on a flight route (`RaidLean`, 88n), a walker walks in at
  `SplitFrontWalkers` 0.6 / 0.6 / 0.73 / 0.6 (88s), a boss at `SplitFrontBoss` 1 / 1 / 1 / 0.85 (88l). A gate takes
  half a level boss's bite and 0.4 of its brood's (88j, 88n).
- **How a cell is judged** (bots at x1, seeds 1 to 3): Easy and Medium the sensible bot wins every seed; **Hard is set
  on the sensible bot** (wins every seed, some of the base lost; curator, S5 C4); Psycho on the searched plans (the
  best plan wins two seeds of three or more). **No cell owns the weapon its own level rewards** (S5 C5; round 22f's
  "cleared on Medium first" no longer holds for the weapon). The frozen closed-loop targets and the level ladder of
  round 88h still exist as files and tests, but no ladder of multiples has been read since round 88h's maps were
  relaid.
- **Start money** is per level and difficulty (88e, 88h); the raid purse became start money (88d) and the air-raid
  alert is gone (88m).
- **Drones cost drone energy, never money** (88t): a store per level that fills by itself (0.5 a second, 10 a wave,
  cap 250; Psycho x1.5), repair 100, harvest 150, attack 150; the harvester's load is 6 coins. Levels 7 to 10 start
  with 50 energy. No creature attacks a drone (88r). The upgrade screen's Power is a different thing and unchanged.
  This replaces "drones bought with money" of 2026-10-29 and round 88g's hull and recharge (kept in code, unreachable).
- **Attacks.** A creature that hurts a gun stops, braces, strikes and walks on (flyers 88n, walkers 88o); every attack
  has a look in the theme of its creature and a target ring (88p to 88s). The Roller King has a rolling slam and can be
  a level's boss (S5 B).
- **HUD.** The next-wave preview has a row per road with the heavy one marked (88m, 88n); the Drones panel has an
  energy bar (88t); BOSS shows on a boss's own wave only and a boss that outlives it reads "! <name> still alive"
  (S5 C5).
- **Research.** Crystal Plains' budget is 844 (S5 Pre-A); the Acid Sprayer's upgrades exist ahead of the tower and are
  not listed until it is built.
- **Bots and measurements.** Bot version 5 (88t: drones on energy; the sensible rung launches drones). The calibration
  was last re-stamped in round S5 C (rounds C2 to C5 moved no start money, so none was needed). The plan search holds more than one front (88j), reads the family table and
  writes a plan without its favourite gun where nothing holds on paper (S5 C), and caps a plan at four kinds of gun
  once five are owned (S5 Pre-A). Never start `PlanSearchTests` by name outside a search script: it rewrites
  `Tools/PlayTest/Plans`.

**Known open** (from the last handovers)

- Landing Site Hard: no bot wins it (wave 12); Remco's verdict on the level stands over the bots'. Whether it gets the
  forward-defence treatment is his call.
- Prism Causeway Hard and Sparkfield Hard keep the base whole for the sensible bot (the easy side of the bar).
- The grace gate (`CombatRulesTests.NoRowWithoutTheCounter_OutlastsItsWindow_AsPlayed`) is `[Ignore]`d since S5 Pre-A
  until the mono rows are measured again.
- The wave ledger's ore term still reckons with the harvester's old price (88t); the own-level research and hero perk
  of the Hard and Psycho reference player are still round 22f's (S5 C5).
- The copy back from the stage never deletes: obsolete project files are listed in the rounds' handovers
  (`Tools/PlayTest/r*_handover.md`; the last one names `Tools/PlayTest/Plans/Level_C1_01_2_strategy21.json`).
