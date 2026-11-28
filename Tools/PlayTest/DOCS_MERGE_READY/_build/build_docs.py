"""Builds the merged STATUS.md, COMMANDS.md, WAVE_GRAMMAR.md and PLAYTEST_2026-11-24.md into DOCS_MERGE_READY.
Reads Docs/ and Tools/PlayTest/ only; writes DOCS_MERGE_READY only. Safe to run again."""
import os, re, sys

ROOT = r"C:\Users\remco\Tower defense"
DOCS = os.path.join(ROOT, "Docs")
PT = os.path.join(ROOT, "Tools", "PlayTest")
OUT = os.path.join(PT, "DOCS_MERGE_READY")
BOM = b"\xef\xbb\xbf"


def rb(path):
    with open(path, "rb") as f:
        return f.read()


def text(path):
    """A section file as LF text without BOM."""
    return rb(path).replace(BOM, b"").decode("utf-8").replace("\r\n", "\n")


def strip_comment(t):
    """Drops the leading HTML comment that says where the text belongs."""
    return re.sub(r"\A\s*<!--.*?-->\s*", "", t, flags=re.S)


def split_embedded(t):
    """Body of the round's own '## Round' section, and the '## For Docs/...' parts after it, by target."""
    parts = re.split(r"(?m)^(?=## )", t)
    body = parts[0] + (parts[1] if len(parts) > 1 else "")
    if not parts[0].strip():
        body = parts[1]
    embedded = {}
    for p in parts[2:]:
        head = p.split("\n", 1)[0]
        m = re.search(r"Docs/(\w+)\.md", head)
        assert m, head
        embedded.setdefault(m.group(1), []).append(p)
    body = re.sub(r"\n---\s*\Z", "\n", body.rstrip() + "\n")
    return body.rstrip() + "\n", embedded


def bullets(part):
    """An embedded part without its heading line."""
    return part.split("\n", 1)[1].strip("\n") + "\n"


def replace_once(data, old, new):
    assert data.count(old) == 1, (old[:60], data.count(old))
    return data.replace(old, new)


# ---------------------------------------------------------------------------------------------- sources
ROUNDS = ["r88j", "r88k", "r88l", "r88m", "r88n", "r88o", "r88p", "r88q", "r88r", "r88s", "r88t",
          "rPreA", "rA", "rB", "rC", "rC2", "rC3", "rC4", "rC5"]
if os.path.exists(os.path.join(PT, "rM1_status_section.md")):
    ROUNDS.append("rM1")

bodies, embedded = {}, {}
for r in ROUNDS:
    t = strip_comment(text(os.path.join(PT, r + "_status_section.md")))
    bodies[r], embedded[r] = split_embedded(t)

# round 88j keeps its commands as a ### subsection of the status text
m = re.search(r"(?ms)^### Commands of the round \(for Docs/COMMANDS\.md\)\n\n(.*)\Z", bodies["r88j"])
assert m
embedded["r88j"].setdefault("COMMANDS", []).append("## x\n\n" + m.group(1))
bodies["r88j"] = bodies["r88j"][:m.start()].rstrip() + "\n"

# what later rounds changed, one line under the heading of the round that is no longer the last word
LATER = {
    "r88h": "Shard Ridge Psycho went back to Remco's 920 in round 88i and Medium to the shared rule's 240 in round 88j; "
            "the maps of levels 2 to 6 were laid out again in rounds 88i to 88l and the drones went to energy in round 88t, "
            "so the readings, the ladder and the per-cell sums of this section are a record of 2026-11-24. The sums as they "
            "stand are in `Tools/PlayTest/r88e_start_money_arg.txt`.",
    "r88j": "the second line grew to 19 cells with a block on the stretch to the base (88l); the walkers' share became "
            "`SplitFrontWalkers` 0.6 (88k), per difficulty (88m), Hard 0.73 (88s); the level scalar went 0.76 -> 0.70 (88k) "
            "-> 0.85 (88m); a brood's bite on a gate got its own share (88n). The other levels (task 6) were built in round 88l.",
    "r88k": "the level scalar is 0.85 since round 88m; the second line and Psycho were settled in round 88l; the proposal of "
            "a base gun from the start was not approved (88l); the flank surprises left the leaning difficulties in round 88m.",
    "r88l": "Hard's start money on Shard Ridge is 350 (Remco's pin, round 88m on); the level scalars moved in rounds 88m and "
            "88s (`wave_tuning.txt`); the flight routes were written in round 88n.",
    "r88m": "step 3 (positional raids) was built in round 88n; `SplitFrontWalkers` Hard is 0.73 since round 88s; "
            "`ClosedRubble` 4 and `ClosedShards` 0.4 since round 88n.",
    "r88n": "the stop-and-brace rule for walkers and the poses were built in round 88o; a leaning raid's ground became a "
            "share per difficulty (`RaidGround`, 88o).",
    "r88o": "the looks of a blow were redone in rounds 88p to 88s; Hard's bosses and plated walkers got tougher in rounds "
            "88p and 88r.",
    "r88p": "`PlatedHealth` Hard is 1.3 since round 88r; the look of a blow was fixed in round 88q and themed per creature "
            "in round 88r.",
    "r88r": "drones cost drone energy instead of money since round 88t.",
    "r88s": "Fault Line Hard stands at 400 since round S5 A (the cliff moved with the drone energy); Glass Meadows Hard was "
            "tried at 290 (S5 A) and is back at 220 with an early-boss share of 0.8 (S5 B); bot version 5 since round 88t.",
    "r88t": "by the game's own wave clock the first repair drone comes a wave later than this section says (wave 5 or 6 on "
            "Medium, round S5 Pre-A); levels 7 to 10 start with 50 energy (rounds S5 A and C).",
    "rPreA": "the two start-money steps it proposed were taken in round S5 A; the plan search writes a fourth plan "
             "without the favourite gun and reads the family table since round S5 C; no cell owns its own level's reward "
             "weapon since round S5 C5.",
    "rA": "levels 7 and 8 were balanced in round S5 B and made long in round S5 C4 (24 and 28 waves, were 15 and 17); "
          "their bosses are the Pack Alpha and the Roller King since round S5 B made the Roller King a level boss; "
          "Whistling Narrows Medium starts at 245 (S5 C); Glass Meadows Hard went back to 220 (S5 B).",
    "rB": "the early-boss shares, scalars and wave counts of levels 7 and 8 are round S5 C4's (Whistling Narrows 1.47, "
          "Pack Alpha 0.8 / 1.25; Prism Causeway 1.85, Roller King 0.7 / 1); Glass Meadows Hard got a winning plan in "
          "round S5 C; Prism Causeway's Hard and Psycho cells had been played with the Tesla (S5 C5).",
    "rC": "both levels were made long in round S5 C2 (26 and 36 waves, were 16 and 20) and balanced in rounds S5 C3 and "
          "C4; the events moved with the length (lightning from wave 12, the surge at 28 to 30).",
    "rC2": "the balance it left open was done in round S5 C3, and Hard was set again on the sensible bot in round S5 C4.",
    "rC3": "Hard on both levels and Thousand Steps Medium were retuned in round S5 C4 after Remco's play (Sparkfield Hard "
           "walkers 1.0, Core Wisp 1.0, waves 19-22 thinned; Thousand Steps Hard 1.5, Roller King 1.6, Medium 1.08).",
    "rC4": "the length rule it proposes was accepted and written down in round S5 C5; the Tesla had been offered to the "
           "bots on level 8 only, not on levels 7 and 8, and Prism Causeway Psycho's walkers went 1.25 -> 1.1 (S5 C5); "
           "the HUD reads BOSS on a boss's own wave only since round S5 C5.",
}

MERGED_TARGETS = {"LEVEL_GUIDE": "LEVEL_GUIDE", "WAVE_GRAMMAR": "WAVE_GRAMMAR", "COMMANDS": "COMMANDS"}
COMMANDS_NAME = {
    "r88j": "Round 88j", "r88k": "Round 88k", "r88l": "Round 88l", "r88m": "Round 88m", "r88o": "Round 88o",
    "r88p": "Round 88p", "r88r": "Round 88r", "r88s": "Round 88s", "r88t": "Round 88t", "rPreA": "Round S5 Pre-A",
    "rA": "Round S5 A", "rB": "Round S5 B", "rC": "Round S5 C",
}


def with_later(key, body):
    if key not in LATER:
        return body
    head, rest = body.split("\n", 1)
    import textwrap
    note = textwrap.fill("*Later rounds: " + LATER[key] + "*", width=118, break_long_words=False, break_on_hyphens=False)
    return head + "\n\n" + note + "\n" + rest


def docs_line(r):
    e = embedded[r]
    if not e:
        return ""
    names = []
    for k in ("LEVEL_GUIDE", "WAVE_GRAMMAR", "COMMANDS"):
        if k in e:
            names.append(k + (' ("' + COMMANDS_NAME[r] + '")' if k == "COMMANDS" else ""))
    return "\nDocs of the round: its parts for " + ", ".join(names) + " are merged into Docs/ (" + (
        "that document" if len(names) == 1 else "those documents") + ").\n"


# ---------------------------------------------------------------------------------------------- STATUS
status = rb(os.path.join(DOCS, "STATUS.md"))
i = status.find(BOM)
assert 0 < i < 400 and status[i + 3:i + 14] == b"# STATUS.md", "the stray prefix is not where it was"
stray = status[:i]
assert b"Axis turn max (deg/s) per capsule | 106, 77, 131, 146, 110;" in status[i:], "the stray line is not kept elsewhere"
status = status[i:]

status = replace_once(status, b"(updated 2026-11-02)",
                      b"(updated 2026-11-28; a log in date order, the newest round at the end; \"Current state\" below is the short version)")

DIGEST = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "status_digest.md"), encoding="utf-8").read().replace("\r\n", "\n")
status = replace_once(status, b"\n## Where we are\n", ("\n" + DIGEST.strip("\n") + "\n\n## Where we are\n").encode("utf-8"))

r88h = with_later("r88h", text(os.path.join(PT, "r88h_docs", "STATUS_append.md")).strip("\n") + "\n")
k = status.find(b"## Round 88i: forward defence on Shard Ridge")
assert k > 0
status = status[:k] + (r88h + "\n").encode("utf-8") + status[k:]

status = status.rstrip(b"\r\n") + b"\n"
for r in ROUNDS:
    status += ("\n" + with_later(r, bodies[r]).rstrip("\n") + "\n" + docs_line(r)).encode("utf-8")

# ---------------------------------------------------------------------------------------------- COMMANDS
commands = rb(os.path.join(DOCS, "COMMANDS.md"))
k = commands.find(b"## Round 88i: one level's map again")
assert k > 0
r88h_cmd = text(os.path.join(PT, "r88h_docs", "COMMANDS_append.md")).strip("\n") + "\n"
commands = commands[:k] + (r88h_cmd + "\n").encode("utf-8") + commands[k:]
commands = replace_once(
    commands,
    b"  between the two fronts), played with `PR_POLICIES=\"strategy7\"` in `pressure.sh` (round 88f's recipe). The plan search\n"
    b"  itself knows one defence gate and puts every gun there.\n",
    b"  between the two fronts), played with `PR_POLICIES=\"strategy7\"` in `pressure.sh` (round 88f's recipe). The plan search\n"
    b"  itself knows one defence gate and puts every gun there. (Round 88j: the model, the search and the bots hold more than\n"
    b"  one front now, and the `strategy7` files are obsolete: they were written for round 88i's map.)\n")

CMD_TITLES = {
    "r88j": ("Round 88j: a split map's numbers, the waves of one rule change, one level's plan search and bot batch", "2026-11-25"),
    "r88k": ("Round 88k: a boss wave read from the trace, one level's terrain again, the waves as text", "2026-11-25"),
    "r88l": ("Round 88l: one level's bot batch on two clones, the plan search without the hang, stills at any view", "2026-11-25"),
    "r88m": ("Round 88m: one level's scalar, an eval as text, the waves per front, HUD stills on a countdown", "2026-11-25"),
    "r88o": ("Round 88o: the blows on guns without the generator, a creature mid-wind-up, start money for one cell, picks on a short ladder", "2026-11-26"),
    "r88p": ("Round 88p: boss scales after a rule change, a strike as a run of stills, a guard run of chosen cells", "2026-11-26"),
    "r88r": ("Round 88r: stills of a volley, a pulse or a bite, one row per creature, EditMode on the stage", "2026-11-26"),
    "r88s": ("Round 88s: one bot batch over several levels, a line per cell, a proven plan kept beside a new search", "2026-11-27"),
    "r88t": ("Round 88t: drone energy into the data, a boss that walks on under its volley, the Drones panel", "2026-11-27"),
    "rPreA": ("Round S5 Pre-A: the upgrades and research without the generator, the plan search of chosen cells", "2026-11-27"),
    "rA": ("Round S5 A: levels 7 and 8 from their specs, the layout lab outside Unity, a stored wave's groups", "2026-11-27"),
    "rB": ("Round S5 B: the Roller King's slam, the role table per 100 coins, stills of one effect", "2026-11-27"),
    "rC": ("Round S5 C: levels 9 and 10 from their specs, a batch with every plan, stopping a batch", "2026-11-27"),
}
CMD_NOTES = {
    "r88j": "- Later rounds wrap these: the plan search of a node is `r88l_search.sh` (round 88l) or `rPreA_search.sh` (round S5\n"
            "  Pre-A; never start `PlanSearchTests` by name outside a search script), a level's bot batch is `r88l_batch.sh` or\n"
            "  `r88s_batch.sh`, and the waves are solved without the full generator by `ApplyWaves.cs` (round 88p).\n",
    "r88o": "- `r88o_brace_stills.sh` was removed in round S5 Pre-A; `r88p_strike_stills.sh` (round 88p) and\n"
            "  `r88r_strike_stills.sh` (round 88r) take the same `SHOTS` and replace it.\n",
}
cmd_out = ""
for r in ROUNDS:
    parts = embedded[r].get("COMMANDS")
    if not parts:
        continue
    title, date = CMD_TITLES[r]
    cmd_out += "\n## %s (added %s)\n\n" % (title, date)
    cmd_out += "".join(bullets(p) for p in parts)
    cmd_out += CMD_NOTES.get(r, "")
cmd_out += ("\n## Rounds S5 C2 to C5: no new commands (added 2026-11-28)\n\n"
            "- The recipes of these rounds are written where the rules are, in Docs/LEVEL_GUIDE.md: the sensible bot's health\n"
            "  ladder of a new map (\"`WalkerShare`\"), stills of an event in play with `skip_wave.cs` (\"Balancing a long level\"),\n"
            "  the step scripts in `TowerDefenseWorkers/rC4/` (\"Hard on the sensible bot, and thinning a crowd\") and the\n"
            "  five steps of lengthening a level (\"The length rule\").\n"
            "- Round S5 C5's step scripts are in `TowerDefenseWorkers/rC5/` (`sb.sh`, `apply.sh`, `tests.sh`, `wg.sh` for a\n"
            "  wave's groups, `boss_scale.cs`); they are outside the project.\n")
commands = commands.rstrip(b"\r\n") + b"\n" + cmd_out.encode("utf-8")

# ---------------------------------------------------------------------------------------------- WAVE_GRAMMAR
wg = rb(os.path.join(DOCS, "WAVE_GRAMMAR.md"))
wg = replace_once(
    wg, b"   - `DifficultyScale` (1.5 / 1.7 / 1.36 / 2.08): the multiplier of a level's middle wave per difficulty.\n",
    b"   - `DifficultyScale` (1.5 / 1.7 / 1.36 / 2.08 in round 87; 1.23 / 1.634 / 1.074 / 1.38 in code since round 88c, frozen\n"
    b"     for S5 by `PreATests.DifficultyScale_IsFrozenForS5`): the multiplier of a level's middle wave per difficulty.\n")
wg = replace_once(
    wg, b"`BossDifficulty` 0.7 / 1 / 1.15 / 1.8 (never falling)",
    b"`BossDifficulty` 0.7 / 1 / 1.15 / 1.8 (never falling; Hard 1.09 in round 88c and 1.22 since round 88p)")
wg = replace_once(
    wg, b"## Which roads a wave uses (round 82)\n",
    b"## Which roads a wave uses (round 82)\n\n"
    b"(Since round 88j the three forked levels are maps of fronts: every wave comes down both roads and leans on one of\n"
    b"them. The rule below still holds for a forked level that is no map of fronts; see \"Maps of fronts\" near the end.)\n")
wg_tail = "\n" + text(os.path.join(PT, "r88h_docs", "WAVE_GRAMMAR_append.md")).strip("\n") + "\n"
wg_tail += "\n" + open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "wave_grammar_fronts.md"), encoding="utf-8").read().replace("\r\n", "\n").strip("\n") + "\n"
wg = wg.rstrip(b"\r\n") + b"\n" + wg_tail.encode("utf-8")

# ---------------------------------------------------------------------------------------------- write
os.makedirs(OUT, exist_ok=True)
for name, data in (("STATUS.md", status), ("COMMANDS.md", commands), ("WAVE_GRAMMAR.md", wg),
                   ("PLAYTEST_2026-11-24.md", rb(os.path.join(PT, "r88h_docs", "PLAYTEST_2026-11-24.md")))):
    with open(os.path.join(OUT, name), "wb") as f:
        f.write(data)
    src = os.path.join(DOCS, name)
    before = os.path.getsize(src) if os.path.exists(src) else 0
    print("%-24s %9d -> %9d bytes" % (name, before, len(data)))
print("stray prefix removed from STATUS.md: %d bytes" % len(stray))
print("rounds:", " ".join(ROUNDS))
for r in ROUNDS:
    print(r, {k: len(v) for k, v in embedded[r].items()})
