# S5 – story text for Crystal Plains 7–20 (proposals for Remco)

2026-11-28. Nothing here is in the game unless marked **exists**. Everything else waits for Remco's yes.

Sources: `Docs/STORY.md` (the script), `Tools/PlayTest/S5_spec.md` v2, the 11–20 draft (`TowerDefenseWorkers/draft_11_20`), `ProjectGenerator.Story*.cs`, `ProjectGenerator.ScanHints.cs`, `en.data.txt`.

## How to read this

- **Status** per line: `script` = Remco's script, translated, do not change; `exists` = already generated (levels 7–10, proposed earlier); `new` = proposed here.
- **Ids** follow the generator: dialogue `Dlg_LNN_Name`, line id `Dlg_LNN_Name.01`, `.02` … (lines may only be appended). Scans are `Dlg_Scan_<Species>`, two Voss lines plus a loading tip.
- **Triggers** use the seven kinds that exist: LevelStart, WaveStart, FirstSighting, BossSpawn, BossDefeated, LevelWon, FirstUse. A script "tussenscène" is played as LevelStart, as the draft does.
- **Wave numbers are not given.** The spec (14–20 waves) and the draft (24–60 waves) disagree; each timed line names its moment and the draft's constant where one exists.
- **Length norms measured in the game**: dialogue lines median 53 characters, 90 % under 100, longest 170; loading tips at most 150; briefings 96–197. Every line below is inside those limits; draft briefings over 200 are trimmed.
- **Voices**: ORA reports, dry, no opinions. Voss is curious and thinks aloud, says "Spencer". Spencer is dry, short, says "Doc". The creatures never speak. ORA does not glitch in this continent (that starts in Ashen Reach 10).

## Story arc 7–20

Levels 7–10 are confidence: the Chrono Field works, Voss turns Crysium into a weapon that costs nothing, and the only answer the planet has is more bodies. Spencer's one question ("free lightning, what's the catch?") is left hanging. Levels 11–13 turn it: the creatures grow plate, Voss says "they are learning from us", and the Railgun answers. Level 14 is the hinge: the scans saw nothing because the creatures live inside the rock, the sand and the water, the lab gives them a name (Burrowers), and from here they hurt the guns back. In 15–16 they heal and we answer with acid; in 17–18 they walk out of lava and we roll lava back at them. Each answer is a little more borrowed from the planet itself, and Voss notices that every element has its own kind and all of them are angry at the same people. Underneath, three tremors climb: one at Ember Shelf "below sensor depth", one at Kestrel Drop "closer", both pointing at the main drill. At Drillhead Prime the thing under the drill looks at us once, then comes for the rig, not the base. Gravemaw dies as "the first giant from the deep", Voss says nothing that large lives alone down there, and the script's closing lines land with their irony intact: extraction at full capacity. The continent never says "seal" or "guarding" (those belong to continents 3 and 6); it only establishes that the fight is about the drilling and that whatever matters is below.

## Levels

### 7 – Whistling Narrows

Briefing (**exists**): "A canyon the wind sings through. Everything on the scans is fast, and the walls funnel it straight at us. Slow them at the bends."

| Id | Trigger | Status | Speaker | Line |
| --- | --- | --- | --- | --- |
| `Dlg_L07_Start` | LevelStart | exists | ORA | Fast contacts on every scan. The canyon funnels them. |
| | | exists | Spencer | Then we slow the funnel. |
| `Dlg_L07_Boss` | BossSpawn RollerKing | new | ORA | Large contact. It is rolling. |
| | | new | Spencer | Of course the big one rolls too. |
| `Dlg_L07_Won` | LevelWon | new | Spencer | Slow bugs die like any other bugs. |
| | | new | ORA | Noted. |

The rear-rift stampede is covered by the shared rear-nest warning that exists (Voss: "Wait, that reading is behind our gate…"). No level line needed.

### 8 – Prism Causeway

Briefing (**exists**): "Black water and islands of glass. Two causeways cross the lake and there is little ground to build on: every island counts, and each one holds only its own bridge."

| Id | Trigger | Status | Speaker | Line |
| --- | --- | --- | --- | --- |
| `Dlg_L08_Start` | LevelStart | exists | Voss | I'm close to something, Spencer. The crystals can power more than lights. Hold this one for me. |
| `Dlg_Scan_Tidebat` | scan | exists | Voss | Those came up out of the lake itself. Thin wings, wet hide: they fly low and they fly fast. |
| | | exists | Voss | Air only, like the stone bats. A Flak Turret on the island nearest the water takes them as they rise. |
| `Dlg_L08_Won` | LevelWon | new | Voss | It works. The crystal feeds the coil and loses nothing. Nothing! |
| | | new | Spencer | You built a lightning gun out of a rock. |
| | | new | Voss | Out of their rock. I wonder if they mind. |

Reward: **Tesla**. Credit (**exists**): "Built in Dr. Voss's crystal lab". Story (**exists**): "Dr. Voss found what the crystals can power: a coil that throws lightning from one creature to the next." Source: see the source table.

### 9 – Sparkfield

Briefing (**exists**): "A plain under a storm that never moves on. They come in tight packs and they come running. The Tesla is yours: put it where they bunch. And watch the sky, it strikes down here too."

| Id | Trigger | Status | Speaker | Line |
| --- | --- | --- | --- | --- |
| `Dlg_L09_Start` | LevelStart | script | ORA | Tesla online. Power source: Crysium. Consumption: zero. |
| | | new (appended) | Spencer | Free lightning. What's the catch? |
| `Dlg_L09_Lightning` | WaveStart, first strike wave | new | ORA | Storm discharge incoming. A turret on the marked cell goes silent. |
| | | new | Voss | Unless it's a Tesla. A Tesla drinks it. |
| `Dlg_L09_Won` | LevelWon | new | Voss | Packs that run are the Tesla's. Remember that. |
| | | new | Spencer | Hard to forget. They were on fire. |

Reward: **Wide Slash**. Credit (**exists**): "Blade drill from the garrison". Story (new): "Hours of blade drill between waves. One sweep now reaches three of them."
Question: there is no garrison in the script (Spencer landed alone). Alternative credit: "Spencer's own blade drill".

### 10 – Thousand Steps

Briefing (**exists**): "Terraces cut into the mountain, and more contacts than we have ever counted. The road comes down three steps. A gun on a terrace's edge sees the step above and the step below: take the high ground."

| Id | Trigger | Status | Speaker | Line |
| --- | --- | --- | --- | --- |
| `Dlg_L10_Start` | LevelStart | exists | ORA | Contact count exceeds all previous engagements. |
| | | exists | Spencer | Good thing I sharpened the blade. |
| `Dlg_L10_Surge` | WaveStart `StepsSurgeFrom` | new | ORA | No gap before the next waves. Contacts continuous. |
| | | new | Spencer | So no coffee break. Understood. |
| `Dlg_L10_Won` | LevelWon | new | Spencer | Tell me that was all of them. |
| | | new | ORA | For this site. Yes. |
| | | new | Voss | Numbers. As if numbers were all they had. |

Voss's last line sets up 11: numbers were not all they had.

### 11 – Basalt Gate

Briefing (draft, trimmed, new): "Black basalt columns and five gates in a row, one behind the other. No gate's guns reach the next: hold them in depth. Something heavy is far back in the column."

| Id | Trigger | Status | Speaker | Line |
| --- | --- | --- | --- | --- |
| `Dlg_L11_Start` | LevelStart | new | ORA | Five gates in series. Each one holds alone. |
| | | new | Spencer | Five doors to knock on. Let them try. |
| `Dlg_L11_Armour` | FirstSighting Bulwark (also its scan) | script | Spencer | My rounds are bouncing off! What is this? |
| | | script | ORA | Analysis: natural armour, formed from stone and crystal. |
| | | new (appended) | Voss | Shells and mines still crack plate. Upgrade a Cannon and keep it on that one. |
| `Dlg_L11_Won` | LevelWon | new | Spencer | One. It took one of them to chew through my gates. |
| | | new | ORA | Projection: more will follow. |

Loading tip for `Dlg_L11_Armour` (new): "Bulwarks carry heavy plate that bullets bounce off. A Cannon's shells and Land Mines strip it."

### 12 – Ironback Pass

Briefing (draft, trimmed, new): "A pass between two rock walls, snow on the wind. They have grown plate and they come down both roads. Shells strip it, mines crack it. Hold until Voss has an answer."

| Id | Trigger | Status | Speaker | Line |
| --- | --- | --- | --- | --- |
| `Dlg_L12_Start` | LevelStart | new | ORA | Armoured contacts on both roads. Count: rising. |
| | | new | Spencer | Any answer yet, Doc? |
| | | new | Voss | Not yet. Shells and mines. Buy me time. |
| `Dlg_L12_Whiteout` | WaveStart, first whiteout wave | new | ORA | Snow squall. Forward scans blind. Wave preview unavailable. |
| | | new | Spencer | Then we listen for the heavy ones. |
| `Dlg_L12_Boss` | BossSpawn CrystalWarlord | new | ORA | Large armoured contact. Its plate regrows. |
| | | new | Spencer | A king. With a sword. Sure, why not. |
| `Dlg_L12_Won` | LevelWon | script | Voss | They have grown armour. They are learning from us. Give me a moment, I'll find an answer. |

Reward: **Railgun**. Credit (new, the draft repeats the Tesla's): "Dr. Voss's answer to the plate". Story (draft): "Dr. Voss found the answer to the plate: a slug at a fraction of light speed. Armour or not, it goes through."

### 13 – Longshot Mesa

Briefing (draft, trimmed, new): "Two mesas and a road in long straight legs round them. The Railgun is yours: from a mesa it sees a leg on either side. They walk apart now, so every slug has to count."

| Id | Trigger | Status | Speaker | Line |
| --- | --- | --- | --- | --- |
| `Dlg_L13_Start` | LevelStart | script | Voss | Railgun. A slug at a fraction of light speed. Armour or not, this goes through. |
| | | new (appended) | Spencer | Point it at the heavy ones. Got it. |
| `Dlg_L13_Plug` | WaveStart, the reversed wave | new | ORA | Formation reversed. Armour leads, swarm stacked behind. |
| | | new | Voss | Break the plug early, Spencer, or the swarm arrives all at once. |
| `Dlg_L13_Won` | LevelWon | new | Spencer | Straight through. Doc, I could kiss that gun. |
| | | new | Voss | Please don't. It's still warm. |

Loading tip for `Dlg_L13_Start` (new): "The Railgun's slug ignores armour and reaches far. It is slow: aim it at the heavy ones, not the swarm."

### 14 – Hollow Strata

Briefing (draft, trimmed, new): "A cave-plain with a hole in every wall. Three roads: out of the rock, the sand and the pool. Our money opens two fronts; hold the third yourself. The ones with the sting shoot back."

| Id | Trigger | Status | Speaker | Line |
| --- | --- | --- | --- | --- |
| `Dlg_L14_Between` | LevelStart | script | Voss | The AI found the pattern. They live IN the elements. Under the ground, in the rock. That is why our scans saw nothing. |
| | | new (appended) | Spencer | So they were here all along. Right under the scan. |
| | | new (appended) | Voss | Burrowers. That's what the lab calls them now. |
| `Dlg_L14_Stinger` | FirstSighting Stinger (also its scan) | new | Spencer | That one's shooting back at my guns! |
| | | new | Voss | Acid tail, armoured plates. It stings every turret it walks past. |
| | | new | Voss | The Railgun ignores the plate and out-reaches the sting. Keep a repair drone flying. |
| `Dlg_Scan_Dustbat` | scan | new | Voss | Bats out of the sand now. One kind for every element, it seems. |
| | | new | Voss | Air only. A Flak Turret beside the sand nest takes them as they rise. |
| `Dlg_L14_Nests` | WaveStart, every nest opens | new | ORA | Warning: every nest is opening. Contacts on both sides of all gates. |
| | | new | Spencer | Everybody out of the pool. Great. |
| `Dlg_L14_Boss` | BossSpawn AcidEmpress | new | ORA | Large contact. Acid discharge over the turrets. Its plates regrow. |
| | | new | Spencer | It rains acid now. Doc, my guns are melting. |
| `Dlg_L14_Won` | LevelWon | new | Voss | Your guns took a beating, Spencer. Engineering has a field kit for you. |
| | | new | Spencer | A welder. I get a welder. |
| | | new | Voss | A very good welder. |

Loading tips (new): `Dlg_L14_Stinger`: "Stingers sting every turret they pass. The Railgun ignores their plate from beyond the sting's reach." `Dlg_Scan_Dustbat`: "Dustbats rise out of sand nests and spit at turrets. A Flak Turret beside the nest takes them as they rise."

Two things to decide here:
1. **"Burrowers"** is the script's working name and is nowhere in the game's text yet. This is the natural place to introduce it. If Remco prefers another moment, drop the two appended lines.
2. "Out-reaches the sting" is only true if the Stinger's sting range goes to 4.5 (spec open question 3). If it stays 2.6, the third line becomes: "The Railgun ignores the plate. And keep a repair drone flying."

Reward: **Field Repair**. Credit (draft: "Field kit from the colony's engineers"; proposed, to match level 4's "Field upgrade from engineering"): "Field kit from engineering". Story (new): "Engineering packed Spencer a field kit: one press mends his gate and every turret within reach."

### 15 – Lichen Terraces

Briefing (draft, trimmed, new): "Old steps under gold lichen, bog in every hollow. Two pairs of gates with a long bare road between. The stingers will hurt our guns here: Field Repair is yours, use it where you stand."

| Id | Trigger | Status | Speaker | Line |
| --- | --- | --- | --- | --- |
| `Dlg_L15_Start` | LevelStart | new | ORA | Field Repair loaded. It mends the gate and every turret within reach of Spencer. |
| | | new | Voss | Same button as your gate repair. It only costs you when something is actually hurt. |
| | | new | Spencer | Gun, blade, welder. I should ask for a raise. |
| `Dlg_L15_Supply` | WaveStart, the wave after the wear wave (SupplyDrop) | new | ORA | Supply pod inbound. Coins and energy, at Spencer's post. |
| | | new | Spencer | Finally, a surprise I like. |
| `Dlg_L15_Regrow` | FirstSighting Lichenhide (also its scan) | script | Spencer | I just hit that one, and now it's whole again? |
| | | script | ORA | Confirmed. Tissue regrowth while moving. |
| | | spec | Voss | What leaves your kill zone wounded arrives at the next one whole. |
| `Dlg_L15_Won` | LevelWon | new | Voss | They heal while they walk. So the damage has to walk with them. |
| | | new | Spencer | You've got that look again, Doc. |

Loading tip for `Dlg_L15_Regrow` (new): "Lichenhides regrow while they walk. Finish them inside one kill zone, or coat them with the Acid Sprayer."
The scan in 15 names no tower on purpose: the sprayer is not owned yet, the advice is "finish it in one zone". The tip names the sprayer; if tips can show before level 16, cut the second half.

The Mossbat's scan exists, but its text assumes the first one is shed by a big flyer ("That big flyer is shedding bats"). If a player can first meet one here, out of the grove, it reads wrong. Neutral alternative (new): "Bats again, moss on their wings this time. Same species as the stone ones, I think." / "Air only as well. Keep a Flak Turret in reach of where they rise."

Reward: **Acid Sprayer**. Credit (draft): "Mixed in Dr. Voss's crystal lab". Story (draft, shortened): "If they keep healing, the damage has to stay. Dr. Voss mixed an acid that keeps eating, all the way down the road."

### 16 – Corroded Basin

Briefing (draft, trimmed, new): "A crater of pale crust and steaming pools, our base in the middle. One road winds in from each rim. The walk is long and they heal on it: the Acid Sprayer makes the damage stay."

| Id | Trigger | Status | Speaker | Line |
| --- | --- | --- | --- | --- |
| `Dlg_L16_Start` | LevelStart | script | Voss | If they keep healing, we make the damage stay. An acid that keeps eating, all the way down the road. |
| | | new (appended) | ORA | Acid Sprayer online. Coated targets cannot regrow. |
| `Dlg_L16_Feint` | WaveStart, the feint wave | new | ORA | Herd signature on the west rim. |
| | | new | Voss | Half of that is echo off the crater wall. Watch the east rim too! |
| `Dlg_L16_Won` | LevelWon | new | Spencer | They stopped healing. They looked almost surprised. |
| | | new | Voss | So was I. |

Loading tip for `Dlg_L16_Start` (new): "The Acid Sprayer's film stops a creature healing and keeps eating as it walks. Spray regrowers early on a long road."

Option for `Dlg_L16_Won`, only if the sprayer's source becomes alien tech (see the source table): Voss: "So was I. That reagent began as a sample from a Stinger's tail."

### 17 – Ember Shelf

Briefing (draft, trimmed, new): "Black rock with fire under it. One road is open. The other lies under a crust of cooled lava, and its cracks glow brighter every wave: it will break. And watch the sky."

| Id | Trigger | Status | Speaker | Line |
| --- | --- | --- | --- | --- |
| `Dlg_L17_Between` | LevelStart | script | Voss | They even survive in lava. What are these creatures? |
| | | new (appended) | ORA | Second road sealed under a lava crust. Crust integrity: falling. |
| `Dlg_Scan_Emberbat` | scan | new | Voss | And there are the fire bats. They nest in the vent itself. |
| | | new | Voss | Air only. A Flak Turret near the vent catches them as they rise. |
| `Dlg_L17_Crust` | WaveStart `EmberCrustBreaks` | new | ORA | Crust failure. Second road open. |
| | | new | Spencer | There's the other front. Guns are waiting. |
| `Dlg_L17_Larva` | FirstSighting FireLarva (also its scan) | new | Spencer | That's not a wave. That's a conveyor belt. |
| | | new | Voss | Fire larvae. Small, quick, nose to tail, straight out of the lava. |
| | | new | Voss | A Laser Turret keeps up with a file like that. I'd love something that rolls right through it. |
| `Dlg_L17_Quake` | WaveStart, the quake wave | new | ORA | Seismic event. Origin: below sensor depth. |
| | | new | Spencer | That wasn't the lava. |
| | | new | Voss | No. That was deeper. |

Loading tips (new): `Dlg_L17_Larva`: "Fire Larvae come in long files, nose to tail. A Laser Turret keeps up; a Lava Ball rolls through the whole file." `Dlg_Scan_Emberbat`: "Emberbats rise out of lava vents and spit at turrets. A Flak Turret near the vent catches them as they rise."

Reward: **Lava Ball**. Credit (draft): "Drawn from the shelf's own vents". Story (draft, shortened): "If they use lava, so do we. Dr. Voss caught the shelf's fire in a ball that rolls down the road with them."

### 18 – Molten Stair

Briefing (draft, trimmed, new): "A stair of red rock, lava running down both sides. They come in files, nose to tail. Gates at the head of the Stair and at its foot, nothing to build on between: that stretch is the ball's."

| Id | Trigger | Status | Speaker | Line |
| --- | --- | --- | --- | --- |
| `Dlg_L18_Start` | LevelStart | script | Voss | If they use lava, so do we. |
| | | new (appended) | Spencer | Bowling. You built me bowling. |
| `Dlg_L18_Ball` | FirstUse LavaBall | new | ORA | Lava Ball released. It rolls to the base and burns what it touches. |
| | | new | Voss | One ball through a full file pays for itself. Wait until they line up. |
| `Dlg_L18_Rollers` | WaveStart, the Roller wave | new | ORA | Twelve fast contacts at the head of the Stair. Rolling. |
| | | new | Spencer | Downhill. Naturally. |
| `Dlg_L18_Won` | LevelWon | new | Voss | Stone, sand, water, wood, fire. Every element has its own kind. |
| | | new | Spencer | And all of them angry at the same people. |
| | | new | Voss | Yes. That's the part I can't explain. |

Reward: **R.A.T.** Credit (draft: "Dropped from the colony ship"; the script and the cutscene say mothership): "Dropped from the mothership". Story (draft, corrected): "The mothership had one more crate for us: the R.A.T., a tracked gun that drives the road and shoots what gets through."

### 19 – Kestrel Drop

Briefing (draft, trimmed, new): "Dusk over the ravine. Two roads cross it, each on its own span, and everything we have met comes down them. The north span is old. If it goes, all of it comes south."

| Id | Trigger | Status | Speaker | Line |
| --- | --- | --- | --- | --- |
| `Dlg_L19_Start` | LevelStart | script | ORA | R.A.T. ready for drop. |
| | | script | Spencer | Finally some help on the ground. |
| `Dlg_L19_Rat` | FirstUse GroundDrone | new | ORA | R.A.T. on the road. It paces their leaders, then holds at the base. |
| | | new | Spencer | Good dog. |
| `Dlg_L19_Span` | WaveStart `KestrelSpanGroans` | new | ORA | Structural warning: north span. |
| | | new | Voss | It won't take many more crossings. When it falls, all of it comes south. |
| `Dlg_L19_SpanFalls` | WaveStart, the span falls | new | ORA | North span down. All contacts rerouting south. |
| | | new | Spencer | Move the guns. R.A.T., you're up. |
| `Dlg_L19_Quake` | WaveStart, the quake wave | new | ORA | Seismic event. Same origin as before. Correction: closer. |
| | | new | Voss | Closer to what? |
| | | new | ORA | To the main drill. |
| `Dlg_L19_Boss` | BossSpawn HiveQueen | new | ORA | Large contact. Its pulses shake the field. It breeds as it walks. |
| | | new | Spencer | A queen. So who was everyone else working for? |
| `Dlg_L19_Won` | LevelWon | new | Spencer | Everything they have, and the line held. |
| | | new | ORA | One site remains on this continent: the main drill. |
| | | new | Voss | Every tremor we logged is centred under it, Spencer. |

### 20 – Drillhead Prime (finale)

Briefing (new; the draft ended on "Something under the rig is awake", too close to the slogan Remco rejected): "The main drill, at night, under our own floodlights. Two roads. The rocks and cracks on the map are where the ground has already moved: build where it comes up, and keep a second line."

The finale in order:

| # | Id | Trigger | Status | Speaker | Line |
| --- | --- | --- | --- | --- | --- |
| 1 | `Dlg_L20_Start` | LevelStart | new | ORA | Main drill at full depth. Yield: highest on record. |
| | | | new | Voss | And every tremor points here. Build near the cracks, Spencer. Keep a second line. |
| | | | new | Spencer | You think it comes up inside the wire. |
| | | | new | Voss | I think it comes up wherever it wants. |
| 2 | `Dlg_L20_Tremor` | WaveStart `DrillFirstQuake` | spec | ORA | Seismic activity under the main drill. |
| | | | new (appended) | Spencer | ORA, tell me that's the drill. |
| | | | new (appended) | ORA | It is not the drill. |
| 3 | `Dlg_L20_Cameo` | WaveStart, the cameo wave, after it dives | new | Spencer | What was THAT?! |
| | | | new | ORA | Subterranean contact. Scale: exceeds all records. |
| | | | new | Voss | It took our fire and went back down. It wasn't attacking. It was looking. |
| 4 | `Dlg_L20_Quake2` | WaveStart, the second quake | new | ORA | Seismic activity rising. The rig's footing is failing. |
| | | | new | Voss | It's circling the drill. |
| 5 | `Intro_Gravemaw` hero line | boss intro, the rig smash | exists | Spencer | That's... that's our drill. That WAS our drill. |
| | `Dlg_Intro_Gravemaw` | boss intro answer | **changed** | ORA | It surfaces only at the rocks and cracks. Hit the glowing core when it comes up. |
| | | | exists | Voss | It went straight for the drill. Spencer, I think it heard us digging. |
| 6 | bark, rig falls | new moment | new | Spencer | There goes the rig. |
| 7 | bark, Burrow | exists | exists | Spencer | Where'd it go? ...I hate it when they go quiet. |
| 8 | bark, weak point exposed | new moment | new | Spencer | It's open! Hit the glow! |
| 9 | bark, burrow cancelled | new moment | new | Spencer | It's stuck up top! Pour it on! |
| 10 | bark, Throw | exists | exists | Spencer | Did it just THROW my turret?! |
| 11 | last-burrow warning (spec §3.8 asks for an ORA line) | new moment | new | ORA | Warning: deep burrow. Projected surfacing: behind the gates. |
| | | | new | Spencer | Second line, wake up! |
| 12 | bark, enraged (below a quarter) | new moment | new | Spencer | Now it's angry. |
| 13 | `Dlg_L20_Down` | BossDefeated Gravemaw | new | Spencer | It's down. Tell me it's down. |
| | | | new | ORA | Contact terminated. Seismic activity: falling. Not zero. |
| | | | new | Voss | It came from far below our deepest scan. Nothing that size lives alone down there. |
| 14 | `Dlg_L20_Won` | LevelWon | script | ORA | Crystal Plains secured. Extraction at full capacity. |
| | | | script | Spencer | Five more continents, Doc. |
| | | | script | Voss | I know. And they are different there. |

Notes on the finale:
- **`Dlg_L20_Boss`** (the draft's BossSpawn trigger) should not be written: the boss intro (`Intro_Gravemaw` + `Dlg_Intro_Gravemaw`) already plays at that moment, and two boxes would stack. Drop the trigger from the level spec.
- **ORA's intro line changes** because the old one ("It tracks the turret hurting it most. Spread your fire.") describes the old fight; the S5 fight is about known surfacing spots and the weak-point window. If the tower-hunting stays as well, keep the old line as a repeat bark: "It's back. Keep the guns apart." (exists).
- Repeat barks (exist, keep): "Oh good. The drill-eater's back." / "It's back. Keep the guns apart."
- Row 13's "Not zero" is the one forward hook to the continents below. Remove those two words if the ending should be clean.
- Codex text of the boss (`data.boss.GravemawBoss.signatureText`, `counterText`, `telegraphText`) describes the old mechanics and needs a rewrite when §3.8 is built; not drafted here because the numbers are not final.

## Unlocks and their source

The result screen shows the credit in place of the source text; the source still decides the icon and the group.

| Reward of | Unlock | Credit | Source in spec/draft | Proposal |
| --- | --- | --- | --- | --- |
| 8 | Tesla | Built in Dr. Voss's crystal lab (exists) | HomePlanetIntel | **StolenAlienTech**: it runs on the planet's own crystal |
| 9 | Wide Slash | Blade drill from the garrison (exists) | None | None |
| 12 | Railgun | Dr. Voss's answer to the plate | HomePlanetIntel | HomePlanetIntel: a human design, built here |
| 14 | Field Repair | Field kit from engineering | None | None |
| 15 | Acid Sprayer | Mixed in Dr. Voss's crystal lab | HomePlanetIntel | Remco's call: HomePlanetIntel (the script: Voss mixes it), or StolenAlienTech with the Stinger-sample line in 16 |
| 17 | Lava Ball | Drawn from the shelf's own vents | StolenAlienTech | StolenAlienTech |
| 18 | R.A.T. | Dropped from the mothership | HomePlanetIntel | HomePlanetIntel |

Why the Tesla matters: if the Crysium weapons count as taken from the planet, the result screens of this continent already tell the larger story (we are arming ourselves with what we dig up), without a word of dialogue.

## Scan hints for new species

Format as the existing scans: two Voss lines (what the scan found, then the counter), or a level sighting dialogue that doubles as the scan (`ScanOn`, as the Cragback uses `Dlg_L01_Stone`). Counters follow the spec's roles.

| Species | First level | Scan | Counter named | Role in the spec |
| --- | --- | --- | --- | --- |
| Tidebat | 8 | `Dlg_Scan_Tidebat` (exists) | Flak Turret | air only |
| Bulwark | 11 | `ScanOn` `Dlg_L11_Armour` + Voss line | Cannon, Land Mine (Railgun from 13, via `Dlg_L13_Start`) | heavy plate: Cannon strips, Railgun bypasses |
| Stinger | 14 | `ScanOn` `Dlg_L14_Stinger` | Railgun, repair drone | plated, wears guns |
| Dustbat | 14 | `Dlg_Scan_Dustbat` | Flak Turret | air only |
| Lichenhide | 15 | `ScanOn` `Dlg_L15_Regrow` | one kill zone in 15; Acid Sprayer from 16 (`Dlg_L16_Start`) | Regrowing, answered by Corrosion |
| Emberbat | 17 | `Dlg_Scan_Emberbat` | Flak Turret | air only |
| Fire Larva | 17 | `ScanOn` `Dlg_L17_Larva` | Laser Turret; Lava Ball from 18 | files |

Codex descriptions that are missing or wrong for this continent (new):
- `data.enemy.Lichenhide.description`: "Low six-legged grazer with a split crystal back under glowing lichen. Regrows its body while it walks; acid film stops the healing."
- `data.enemy.FireLarva.description` (today: "hatched from the Cinder Matriarch's eggs", which spoils continent 2 and is untrue at Ember Shelf): "Fire bug out of the lava: small, quick and hot. They walk nose to tail in long files."
- `data.pathObject.GroundDrone.displayName`: "R.A.T."; description: "Remote Assault Tank. Dropped by drone, it drives the road, paces the leading creatures and shoots them, then holds at the base."
- `data.tower.AcidSprayer.roleLine` (from the spec): "Stops them healing. The film keeps eating."
- `data.heroPerk.Perk_FieldRepair.description`: "One press mends the gate Spencer guards and every standing turret around him."

## Lines that need hooks that do not exist yet

1. **Enemy and tower assets**: `Lichenhide`, `AcidSprayer`, and the R.A.T. display name. The story step throws on a FirstSighting or scan that names a missing creature, so `Dlg_L15_Regrow`'s trigger and the Lichenhide scan wait for round F.
2. **Scan list**: `GenerateScanHints` covers levels 1–8. New rows: `ScanOn` Bulwark, Stinger, Lichenhide, FireLarva; `Scan` Dustbat, Emberbat. New `LoadingTipTexts` rows for each tip above.
3. **Appended lines on script dialogues** (`Dlg_L09_Start`, `L11_Armour`, `L13_Start`, `L14_Between`, `L15_Regrow`, `L16_Start`, `L17_Between`, `L18_Start`, `L20_Tremor`): no code needed, but they extend Remco's script. Each stands or falls alone.
4. **Event-timed lines** (`Dlg_L09_Lightning`, `L10_Surge`, `L12_Whiteout`, `L13_Plug`, `L14_Nests`, `L15_Supply`, `L16_Feint`, `L17_Crust`, `L17_Quake`, `L18_Rollers`, `L19_Span`, `L19_SpanFalls`, `L19_Quake`, `L20_Cameo`, `L20_Quake2`): playable today as WaveStart, which shows the box before the wave moves. Better would be a trigger on the event itself (`LevelEvent` fired, `RouteChanged`), so the line lands with the lightning ring, the pod, the span or the dive. `Dlg_L20_Cameo` in particular reads wrong before the creature has shown itself: it needs "cameo ended", or it must be cut to ORA's line alone.
5. **A dialogue box holds the clock.** Short mid-wave lines (`L17_Crust`, `L18_Rollers`, `L19_SpanFalls`, the supply pod) would be better as a non-blocking radio line. Barks exist only inside `BossIntroDefinition`; a level-wide bark would be a small new piece.
6. **New `BossMoment` values** (appended after `OnBase = 11`): rig falls, weak point exposed, burrow cancelled, last burrow announced, enraged. The last-burrow warning is ORA's, and barks are Spencer-only today: it needs either a speaker on `BossBark` or its own short dialogue fired from `SurfaceAnnounced`.
7. **`Dlg_Intro_Gravemaw` changes text.** Saves that met Gravemaw at Crysium Vein already carry its first-seen flag, so those players would get only the repeat bark at Drillhead Prime. Either clear that one flag in the save migration of round K or accept it.
8. **`Dlg_L15_Start` mentions "same button as your gate repair"**: true only once `_upgradedBy` swaps the ability in the same slot (spec §3.7). There is no FirstUse trigger for hero abilities, which is why the explanation sits at LevelStart.
9. **`Dlg_L09_Lightning`'s second line** needs the Tesla overcharge of the Lightning event; if only the silence is built, cut Voss's line.
10. **`Dlg_L12_Whiteout`** assumes the wave preview and the lean call go blank; **`Dlg_L15_Supply`** assumes the pod carries energy as well as coins (the draft's event has one amount field).
11. **Result-screen reward story for hero perks** (9, 14): check that `RewardStory` is shown when the reward is a perk and not a tower.
12. **Levels 11–20 have no map names in the catalog yet** ("Crystal Plains 11" …); the briefings above use the draft's names.

## Open questions for Remco

1. "Burrowers" introduced in 14: yes or no.
2. Tesla (and Acid Sprayer) as alien tech or home-planet intel.
3. "Garrison" in the Wide Slash credit.
4. The "Not zero" hook after Gravemaw.
5. Lore: the script says fire creatures of Ashen Reach walk through lava unharmed and the Lava Ball fails on them, while here the ball burns Fire Larvae (spec §3.5). The lines above never say *why* the ball works. If a reason is wanted, Voss in `Dlg_L18_Ball`: "It isn't the heat that stops them. It's the weight."
