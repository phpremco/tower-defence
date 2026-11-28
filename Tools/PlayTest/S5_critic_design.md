# S5 spec – game-design critique (levels 7–20)

2026-11-27. Review of `Tools/PlayTest/S5_spec.md` against GAME_DESIGN, STORY, STORY_ROADMAP, COMBAT_RULES §3–4 and the 88l–88s lessons. Nothing was run; numbers are quoted from those documents.

**Verdict.** Unlock rhythm and teaser → answer structure are good. The weak side is *shape*: one map template, one kind of surprise, wave counts that only rise, and two new towers whose first numbers contradict their role. Settle M1–M3 before round A: 7 and 8 set the mould.

## Must-change

**M1. One-road maps put everything in one spot.** 7, 11, 15, 17 and 18 each have one group of four gates, so one kill zone (77–105 cells in 88l) holds every ground gun. That is exactly what Remco asked not to get, and 88s already recorded the result: "a one-road level is all or nothing". Only 9 (two pairs) and 13 (two legs) avoid it. Rule to add: a one-road map has at least two gate groups more than a gun's reach apart (2+2 or 3+1), or gates in series (see M2, level 11).

**M2. Too much sameness: seven maps are "two fronts, gates 3+2, meet at 91 %".** (8, 10, 12, 14, 16, 19, 20.) Base edge flip and liquid colour will not be felt as different play. Keep the forward-defence *principles* (mid-road gates, breach hurts but leaves a chance), vary the *shape*. Proposal, cheapest first:

| Level | Shape | Why it fits |
| --- | --- | --- |
| 8 Prism Causeway | River/bridges: build ground only on islands, gates on the bridgeheads | Already half there; make islands the identity, gadgets carry |
| 10 Thousand Steps | Vertical: one road zigzagging down terraces, a terrace gun sees two legs from high ground | Peak gets a silhouette of its own instead of "3+2 again" |
| 11 Basalt Gate | Single-road fortress: gates in series down one long corridor, each with a small zone (12–15 cells) | Defence in depth; you watch the first Bulwark grind gate after gate |
| 14 Hollow Strata | Three fronts (2+2+1), one per element nest, short roads | "They live in the elements" becomes the map; the wave-16 all-nests surprise lands |
| 16 Corroded Basin | Base in the middle of the crater, roads spiral in from opposite rims, second line is a ring | Only centre-base map; long walks suit acid that "keeps eating" |
| 17 Ember Shelf | Late front: a lava crust breaks at a named wave and opens a second road | Gives 17 an identity (today: reskin plus teaser) |
| 18 Molten Stair | Keep the 40-cell straight | Good as written |

Moving gates: not now (the placeable Barricade is continent 4's toy). Cost: `LayoutChecks` variants for series gates, three fronts and a centre base (Q-A).

**M3. Wave counts 18–24 are too long and only rise.** 1–6 already run 16–22. Lowering budget per wave keeps the model level, but for a person it means thinner waves for longer, and losses on these maps land in the last boss wave (88s). Losing Hard at wave 24, twice, is an evening, not "1–2 tries". Proposal: length from road length, not wave count; 14–20 waves, shaped by the beat: breathers short (11, 13: 14–15), walls short and dense (12: 16), peaks long (10, 19: 20), finale 18–20. Neighbours still differ.

**M4. Railgun versus Cannon is not solved on paper.** COMBAT_RULES §4, Armoured column, seconds per 100 coins: Cannon **17.0**, Railgun **45.3**. The spec's Railgun win (22 against 15.9 bar/s) exists only for a lone Bulwark "a blast apart", yet level 13's roster says "Bulwark columns", which is the Cannon's fight. Give the Railgun a job that is not a number: **the slug ignores plate and hits the body** (the script's own line: "Armour or not, this goes through"), so the Cannon *strips* armour for everyone and the Railgun *bypasses* it on one target. Add its second demand from the enemy side: it out-ranges the Stinger (stings from 4, Railgun reaches 6).

**M5. The Acid Sprayer's first numbers make it the best swarm gun.** 4 + 9 dps × 6 s = 58 damage per shot at 2 shots/s on fresh targets, with an aim rule that seeks fresh targets, for 120 coins. Against a Gun Turret's 14.5 dps per 50 coins it wins every stream, so the "loses clearly on swarm" test fails or forces odd caps. Make the condition a share of *maximum body* per second (weak on small bodies, strong on Tough and bosses) and let the heal block be the headline. Laser: many small bodies now. Sprayer: big bodies over a long walk. No overlap.

**M6. Regrowth is not readable as specified.** Wounds knitting on a small creature under a fixed orthographic camera will not be seen. Put it on the health bar: a regrowing bar refills visibly with a gold-green leading edge and upward chevrons; a conditioned bar shows a pale film and a struck-out plus; the wave preview icon matches. State the lesson in one Voss line: *what leaves your kill zone wounded arrives at the next one whole.* Guns focus the creature nearest its goal, so regrowth bites between gate groups, not inside one: build 15–16 around two zones (M1).

**M7. Gravemaw's scripted breach needs counterplay.** A third burrow that always passes the gate group is a loss the player cannot influence, and it throws the player's best gun. Keep the breach as the default, but: (a) surfacing spots are the visible rocks from wave 1, so building "where it comes up" (the script's answer) is a plan; (b) it surfaces exposed for 2–3 s with a glowing weak point; enough damage in that window (or the existing mine stun) shortens the next burrow, so a prepared player makes burrow three come up *inside* the zone; (c) the rig's fall costs no base health. Also show it earlier: a cameo at wave 10 (surfaces, roars, dives) instead of three quakes only. Big, slow, glowing, announced: yes.

**M8. Drones are missing from the spec.** They now run on their own energy currency; §1.2 says only "research and power unchanged". State energy per level and difficulty for 7–20, and what Field Repair does that the repair drone does not (instant burst at Spencer's post versus slow sustained), or the level-15 reward is redundant.

## Should-change

**S1. Nine surprises are "a nest opens behind the gates"** (7, 9, 10, 11, 12, 13, 14, 16, 17). By 10 it is a tax paid with the second line. Keep it for 7 and 14; elsewhere: a boss arriving early (12), a wave in reverse order, tanks before escort (13), two waves with no pause (10), a raid-free level (11, 18), the late road (17), lightning that overcharges coils or silences a gun for 3 s with a ground cue (9), headwind that slows flyers and gusts that speed Rollers (7), a supply drop as a *good* surprise (15).

**S2. Level 10's peak is only "largest numbers".** Give it one image: waves 14–16 as one unbroken surge with a visible contact counter, on the terrace map.

**S3. Gun wear stacks from 14 on:** Stingers, raids on every level, the "wear wave" (15), "air heavy" (17), plus Psycho's factor. Remco: air should not wreck too much. Rule: a raid alone never wrecks a gun (damage only), and at most one wear source leans per wave.

**S4. Count the bosses.** Three per level on Psycho everywhere reverses the Shard Ridge lesson (two). Default two; three only on 10, 19, 20.

**S5. Level 12, "no counter exists", risks Cannon rows.** Keep the Skitter escort heavy enough that a Cannon-only build drowns, and let mines strip plate so gadgets matter.

**S6. Tesla.** Mob 11.0 against the Cannon's 14.9 is a thin edge; lean on "hits runners" (Prowler packs). Arc at half on energy bodies (Q6): agree.

**S7. R.A.T.** At speed 0.9 driving with the creatures it cannot catch a leaker. Make it fast, let it chase the leaders and park at the base ring as a turret until it expires: a mobile second line, distinct from the Lava Ball.

## Ideas

- A quake teaser in 17–19 that cracks decor, so the finale is foreshadowed.

## Landing Site relayout

Agree with option B, lighter: one road, a group of **three** gates, a small second line; it is the first level anyone sees and today a breach is the base in ten seconds. It does not block S5. Remco said "leave it", so ask once, after he has played Hard there.

## Blocking questions

| Question | Truly blocks? | Default |
| --- | --- | --- |
| Q1 armour story | No | Heavy plate, lines as written; ricochet effect on Bulwarks only |
| Q2 Landing Site | No | B-light, on his yes |
| Q3 R.A.T. direction | No | To the base, per S7 |
| Q4 Gravemaw's last burrow | Yes, before round J | Yes, with M7's counterplay |
| **Q-A (new) layout shapes outside the template** | **Yes, before round A** | Bridges (8) and split one-road groups now; fortress, three fronts, centre base in rounds E–G |
| **Q-B (new) wave counts and session length** | **Yes, before round A** | 14–20, per M3 |
| **Q-C (new) Railgun bypasses plate** | Yes, before round D | Yes |
| Q-D (new) drone energy for 7–20 | Before round B | Same rule as 1–6, stated per level |
