# Merge notes: docs ready to drop in (2026-11-28)

Rounds 88h, 88j to 88t and S5 Pre-A, A, B, C, C2, C3, C4, C5 merged into full replacement files. Round 88i was
already in `Docs/` (uncommitted). No `rM1_*` file existed when this was finished. Nothing under `Docs/` or `Assets/`
was touched; Unity was not run.

## How to apply

Copy the five files over `Docs/` (four replacements, one new file):

    cp Tools/PlayTest/DOCS_MERGE_READY/{STATUS,LEVEL_GUIDE,COMMANDS,WAVE_GRAMMAR,PLAYTEST_2026-11-24}.md Docs/

The merge was made from these versions of `Docs/` (MD5). If a file changed since, merge again instead of copying:

| File | MD5 of the source |
| --- | --- |
| `Docs/STATUS.md` | a9eeef8610ca1b322e506531512ccf5c |
| `Docs/COMMANDS.md` | f47c5059a865fcb0763628cb3a052bc7 |
| `Docs/LEVEL_GUIDE.md` | f2927234e5e7f380a3a83faac3992b51 |
| `Docs/WAVE_GRAMMAR.md` | 6f54088acee37833a7d0b4c3b80eefd2 |

`STATUS.md`, `COMMANDS.md`, `WAVE_GRAMMAR.md` and `PLAYTEST_2026-11-24.md` are built by `_build/build_docs.py` (reads
`Docs/` and `Tools/PlayTest/`, writes this folder only; `python Tools/PlayTest/DOCS_MERGE_READY/_build/build_docs.py`
builds them again, and picks up `rM1_status_section.md` if it exists by then, appended as it is).
`LEVEL_GUIDE.md` is written by hand and is not rebuilt by the script. `_build/` is not for `Docs/`.

## Diff summary

| File | Before | After | Lines added / removed | `##` headings |
| --- | --- | --- | --- | --- |
| `STATUS.md` | 1,494,775 bytes, 16,277 lines | 1,760,104 bytes, 19,461 lines | +3187 / -3 | 196 -> 217 |
| `LEVEL_GUIDE.md` | 7,831 bytes, 95 lines | 62,476 bytes, 729 lines | +643 / -9 | 7 -> 15 |
| `COMMANDS.md` | 242,027 bytes, 2,318 lines | 262,924 bytes, 2,552 lines | +235 / -1 | 62 -> 77 |
| `WAVE_GRAMMAR.md` | 66,703 bytes, 684 lines | 82,800 bytes, 863 lines | +181 / -2 | 15 -> 18 |
| `PLAYTEST_2026-11-24.md` | new | 5,139 bytes, 72 lines | new | 5 |

Existing bytes are kept as they were (also the mixed CRLF / LF of `STATUS.md`); new text is LF.

## STATUS.md

**Merged, in date order** (each a `##` section in the log's own style):

- `r88h_docs/STATUS_append.md` -> "Round 88h", placed **before** the existing "Round 88i" (88h is 2026-11-24 morning;
  88i already quotes its Psycho 560).
- `r88j` ... `r88t`, `rPreA`, `rA`, `rB`, `rC`, `rC2`, `rC3`, `rC4`, `rC5` `_status_section.md` -> appended after
  "Round 88i", unchanged in wording.

**Rewritten / removed from the section files**

- The leading HTML comments ("this text belongs at the end of Docs/STATUS.md ... the agent may not write Docs/").
- The trailing parts written for other documents ("## For Docs/LEVEL_GUIDE.md", "## For Docs/WAVE_GRAMMAR.md",
  "## For Docs/COMMANDS.md", and round 88j's "### Commands of the round"): moved into those documents. Each such
  section ends with one line "Docs of the round: its parts for ... are merged into Docs/".
- The handovers (`r*_handover.md`) are not merged: they repeat the sections and list scratch state.

**Added**

- "## Current state (2026-11-28, through round S5 C5)" at the top, before "Where we are": where the work is, a table
  of the ten levels (waves, map, scalar, start money: read from `wave_tuning.txt`, `r88e_start_money_arg.txt` and
  the level specs, not from the round texts), the facts that replace older sections, and the known open items.
- The header line's "(updated 2026-11-02)" became "(updated 2026-11-28; a log in date order ...)".
- A "*Later rounds: ...*" line under the heading of every merged round whose facts a later round changed (88h, 88j,
  88k, 88l, 88m, 88n, 88o, 88p, 88r, 88s, 88t, Pre-A, A, B, C, C2, C3, C4). The round's own text is untouched.
  Sections that were already in `Docs/` got no such line (their text is left as it is; the digest covers them).

**Repaired**

- The file began with 237 bytes of a stray table fragment (`| "Jumps" left (33)| Behind the rim ...`) in front of the
  BOM and the title. It is in HEAD as well. The fragment is a broken copy of rows that stand whole further down (the
  salvo probe table, "5. Checks"); it was removed and the file starts with its BOM and `# STATUS.md` again.

## LEVEL_GUIDE.md

**Repaired: the damaged section.** "## Forward defence (experimental, Shard Ridge only, round 88i)" held its
introduction only; it says "the rules below" and no rule follows. Rounds 88j and 88l each wrote a full replacement
("this text REPLACES the section ... from that heading up to `## Bosses`"). The section is now "## Forward defence and
defence in depth (rounds 88i to 88s)", built from round 88l's replacement (the latest whole one, which already holds
88j's and 88k's text) with the later additions put where they belong instead of as "Round 88x additions" lists:

| Source | Where it went |
| --- | --- |
| `r88l_level_guide_section.md` | the frame of the section: The map, The waves, Bosses and gates, The model, the levels table, Tuning |
| `r88k_status_section.md` ("For Docs/LEVEL_GUIDE.md") | already in 88l's text; "the model's `FrontEfficiency` is not the wave's size" and `QueueFirst`'s reason added |
| `r88m_level_guide_section.md` | `FrontGround` and the lean under "The waves"; rough closed ground under "The map" |
| `r88n_level_guide_section.md` | new sub-part "Flight routes on a map of fronts"; it replaces 88m's "NOT BUILT" bullet, which is dropped |
| `r88o_level_guide_section.md` | new sub-part "Creatures that hurt guns"; `RaidGround` under "The waves"; start money as one difficulty's lever under "Start money" |
| `r88p_status_section.md` ("For Docs/LEVEL_GUIDE.md") | `PlatedHealth` and the strike colour under "Creatures that hurt guns" |
| `r88s_level_guide_section.md` | "Tuning such a level"; Landing Site's note under the levels table; the start-money cliff under "Start money" |
| `r88j_level_guide_section.md` | superseded by 88l's; its two details 88l had shortened are kept (the brood's bite per second, the split map's code names) |

**Merged as sections of their own**, in the order their headers ask for (each "after" the one before, starting after
"Forward defence"): "Shapes of S5 (round A)", "Levers and events of S5 (round B)", "Terraces and the family table (S5
round C)", "A level's walkers per difficulty and long levels (S5 round C2)", "Balancing a long level (S5 round C3)",
"Hard on the sensible bot, and thinning a crowd (S5 round C4)", "Lengthening a level, and the roster a cell is
measured with (S5 round C5)". `r88h_docs/LEVEL_GUIDE_append.md` -> "## Start money and the level ladder (round 88h)"
at the end (it was written as an append), with the start-money rules of 88j, 88o and 88s added to it.

**Superseded facts, updated in place**

| Fact | Was | Now (source) |
| --- | --- | --- |
| Forward defence | "experimental, Shard Ridge only ... do not copy to another level" | every level from Glass Meadows on; Landing Site is not (88l, 88s, S5 A). Levels table extended with levels 7 to 10 |
| `SplitFrontWalkers` | 0.6, "one number for every difficulty" (88l) | per difficulty 0.6 / 0.6 / 0.73 / 0.6 (88m, 88s; checked in `BalanceRules.cs`) |
| `PlatedHealth` Hard | 1.2 (88p) | 1.3 (88r; checked in code) |
| Flight routes | "NOT BUILT; the rule as approved" (88m) | built and held by `CheckFlightRoutes` (88n) |
| Air-raid alert | implied by older rounds | gone (88m), said under "The waves" |
| Drones | not in the guide | new "Drone energy and a level's start energy": energy not money (88t), `StartEnergyRule` (Pre-A), 50 on levels 7 to 10 (A, C); the first repair drone without start energy comes in wave 5 or 6 (Pre-A corrects 88t's "wave 4 or 5") |
| `EarlyBossShare` "set today" | Glass Meadows, Narrows, Causeway Hard 0.8 (round B) | Narrows 0.8 / 1.25, Causeway 0.7 / 1, Sparkfield 1.0 / 1.5, Thousand Steps 1.6 / 1.85 (C4; checked in `LevelSpecs.Crystal.07_10.cs`) |
| Wave counts | levels 7 to 10 at 15, 17, 16, 20; "a long level (26, 36 waves)" | 24, 28, 26, 36; "waves up to 60 are fine" (C2, C4). Events: lightning from wave 12, surge at 28 to 30 (the spec's constants), where rounds B and C said 9 and 14 to 16 |
| Length of a level and its scalar | C3: "two levels, not yet a rule", first guess from the ladder; C4: "proposal only" | the accepted length rule of C5; C3's and C4's bullets now point to it (their data is in its table) |
| Hard's bar | C3: "ship the point where the best plan wins two seeds of three" | Hard on the sensible bot: wins every seed, some base lost; Psycho on the plans (C4). Checklist item 6 |
| Roster of a cell | Hard and Psycho own the level's reward (round 22f) | no cell owns its own level's reward weapon (C5) |
| The HUD's BOSS | C4: "reads BOSS while any boss is alive" | BOSS on a boss's own wave only, "! <name> still alive" after (C5); C4's bullet folded into C5's section as the history |
| Causeway Psycho walkers | 1.25 (C4) | 1.1 (C5); the lever table under C4's section shows the shipped values |
| Tints | `Canyon`, `Prism` "new" | plus `Storm`, `Terrace` (C) |

**Small additions to the old sections** (old text kept): the intro names the S5 spec files; "Roads and spawns" says
which levels still follow the junction rule; "Bosses" gained the boss count on forward maps and one bullet of
pointers with `BossDifficulty` 0.7 / 1 / 1.22 / 1.8; "Waves" gained a bullet on the formula, the level's levers and
the wave counts (12 to 18 on levels 1 to 6, from the specs), the roster pointer and the split-map reading; the
checklist gained the forward checks under item 1 and items 5 (88h), 6 (the bars) and 7 (the first repair drone).

## COMMANDS.md

- `r88h_docs/COMMANDS_append.md` -> "Round 88h", placed before the existing "Round 88i".
- Thirteen new sections after "Round 88i", in the file's "## Round N: topic (added date)" style, from the "For
  Docs/COMMANDS.md" parts of the status sections: 88j, 88k, 88l, 88m, 88o, 88p, 88r, 88s, 88t, S5 Pre-A, S5 A, S5 B,
  S5 C. Rounds 88k and 88l named their own title; the other titles are mine, from the bullets. Rounds 88n and 88q
  wrote no commands.
- "Rounds S5 C2 to C5: no new commands": four lines that point to where those rounds' recipes are (LEVEL_GUIDE) and
  to the step scripts outside the project. Mine, not from a section file.
- Superseded, noted where it stands: round 88i's bullet on the hand strategy ("the plan search knows one defence
  gate") got a sentence that round 88j changed that and the `strategy7` files are obsolete; round 88j's section ends
  with the wrappers later rounds use instead (`r88l_search.sh`, `rPreA_search.sh`, `r88l_batch.sh`, `r88s_batch.sh`,
  `ApplyWaves.cs`); round 88o's with the note that `r88o_brace_stills.sh` was removed in Pre-A and what replaces it.

## WAVE_GRAMMAR.md

Round sections target it explicitly (88h's own append file; "For Docs/WAVE_GRAMMAR.md" in 88k, 88m, 88o, 88p).

- `r88h_docs/WAVE_GRAMMAR_append.md` -> "The level ladder, and start money as a level's compensation", appended as written.
- New "## Maps of fronts: the split, the deal, the lean, positional raids (rounds 88j to 88s)": 88k's and 88o's
  bullets, and, because 88m says "the rule as in section 2 above" and 88o says "of round 88n, still to be written
  there: `RaidLean`, `SwarmLean`, the deal by threat", those rules written out from the status sections of 88j, 88m
  and 88n. Also the alert's removal (88m) and Hard's factors (88p, 88r).
- New "## A level's own levers and the bars of S5": ten lines that point to LEVEL_GUIDE, so "How to balance a new
  level" is not read alone. Mine; no S5 section asks for it.
- In place: `DifficultyScale` now gives the values in code (1.23 / 1.634 / 1.074 / 1.38, frozen) beside round 87's;
  `BossDifficulty` gives Hard's 1.09 and 1.22 beside 1.15; "Which roads a wave uses" got two lines that send a
  reader of the forked levels to the new section.

## PLAYTEST_2026-11-24.md

`r88h_docs/PLAYTEST_2026-11-24.md`, byte for byte; round 88h's section names it as `Docs/PLAYTEST_2026-11-24.md`. It
is a dated note like its three neighbours: its start sums are those of that morning, not today's.

## Contradictions, and how each was resolved

1. **Round 88h says "the caller put them in Docs/"; they are not there.** No "Round 88h" in any `Docs/` file. Merged
   now, in its place before 88i.
2. **Shard Ridge Psycho 560 (88h) against 920 (88i and on).** Date order: 88h set 560, Remco could not beat it, 88i
   went back to his 920. Both sections stand; 88h carries a "Later rounds" line.
3. **How Hard is judged.** 88h and WAVE_GRAMMAR: the sensible rung's break-even on a ladder of multiples against a
   frozen target (x0.85). Pre-A: "Hard skilled wins at least half". C4, the curator's ruling: the sensible bot wins
   every seed at x1 with some base lost. The latest ruling is written as the rule (LEVEL_GUIDE checklist item 6, the
   digest), and both documents say that the frozen targets file was not changed and that no ladder has been read
   since the maps were relaid. **Not resolved by me:** whether `closed_loop_thresholds.txt` and
   `ClosedLoopAcceptanceTests` should follow the ruling.
4. **Level scalars above 1.4.** WAVE_GRAMMAR step 6, `BalanceRules.LevelScalarMost` (1.4) and
   `Round83Tests.ALevelsScalar_LiesNearOne` bound a level's scalar at 0.7 to 1.4; `wave_tuning.txt` has levels 7 to
   10 at 1.47, 1.85, 1.5 and 2.1. No S5 section mentions the bound or lists `Round83Tests` among its checks, and the
   last handover says "Known red: none". Written into WAVE_GRAMMAR as open. **Worth a look: that test reads every
   line of `wave_tuning.txt` and would fail as the files stand.** I did not run it.
5. **First repair drone.** 88t: "during wave 4 or 5". Pre-A, by the game's own wave clock: wave 5 or 6 on Medium
   without start energy. Pre-A's is used; 88t carries a "Later rounds" line.
6. **Which levels the bots played with the Tesla.** C4: "levels 7 and 8". C5, from the records: level 8 only. C5's
   is used; C4 carries a "Later rounds" line.
7. **Prism Causeway's and Whistling Narrows' bosses.** Round A built them with other bosses than the spec (the
   Roller King could not be a level boss); round B gave it the slam and C4's tables name the Pack Alpha and the
   Roller King on both. Noted under round A's heading.
8. **Glass Meadows Hard start money.** 290 (S5 A) against 220 (S5 B, "back to 220"). The file
   `r88e_start_money_arg.txt` says 220; used.
9. **"Drones bought with money"** (2026-10-29, round 88g's hull and recharge) against 88r and 88t. The digest says
   what holds now; the old sections are left as the log.
10. **The Flak and the Rocket.** 88h's text names "the Flak" as the sky gun Shard Ridge brings; C5 names the Rocket as
    Glass Meadows' reward. Both left as written; I did not check which name the game uses today.

## Not done

- No fact was checked in the editor. Values were checked against `BalanceRules.cs`, `WaveGrammarRules.cs`,
  `LevelSpecs.Crystal.*.cs`, `wave_tuning.txt` and `r88e_start_money_arg.txt` where the notes above say so.
- `S5_spec.md`, `S5_decisions.md` and the other `S5_*` files were read for context only, as asked.
- Sections of `STATUS.md` older than round 88h were not annotated, and `Docs/BALANCE.md`, `COMBAT_RULES.md` and
  `GAME_DESIGN.md` were not touched: no round section targets them. (`GAME_DESIGN.md` may still describe drones
  bought with money; I did not read it.)
