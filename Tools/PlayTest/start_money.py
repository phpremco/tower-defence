"""Start money as the compensation of a level's map (round 88h): the solver step, and the fit of the estimate.

Remco, 2026-11-23: "Deviations may just be the level design, and then we compensate with start money. That keeps it
simple and in balance. Make the level builder and the bot take this into account too."

The waves of a level are a formula and its one scalar (Docs/WAVE_GRAMMAR.md, "The solver"). What a map adds (a short
second road, a fork whose gates guard one arm, raids in a row) is not in the formula; it shows as a cell that reads
off the level ladder (level_ladder.py). This tool closes that gap with the cell's own start money
(LevelDefinition._startMoney, read by StartMoneyRule for the game, the bots and the balance model alike), not with a
shared ratio and not with a wave.

SOLVE (default). Per cell the reference rung's continuous break-even B is read against the ladder's aim T.
First pass (the prior): a defence holds health in proportion to the coins it has spent when the deciding wave walks
in, so with C the coins received before that wave (the wave where most of the rung's lost runs end;
Tools/PlayTest/r88b_economy.txt, "$before"):

    new start = start + C x (T / B - 1)

Round 88h measured that prior as two to six times too weak (coins at the start buy the guns that hold the early
waves and bosses), so from the second pass on (--previous: the earlier pass's start money and records) the new sum is
where the line through the two measured passes (start money, steps off the aim) crosses the aim, at most the passes'
own distance beyond them. A cell inside the deadband is left alone; the first pass moves a cell by at most two ladder
steps; the sum stays inside start_money_least .. start_money_most of the shared rule's sum and is rounded to 10. Pins
(Tools/PlayTest/start_money_pins.txt, "LevelKey Difficulty Money # why") are never moved.

    python -I Tools/PlayTest/start_money.py <records> [...]                 the proposal
    ... --write        also writes Tools/PlayTest/r88e_start_money_arg.txt (then: stage.sh run Round88eStartMoney.cs
                       Round88eStartMoney.Set, r88b_restamp.sh <label>, measure again)
    ... --previous <features file of the earlier pass> <its records> [...] --   the earlier pass, for the secant
    ... --levels 0,1   only these campaign nodes

FIT (--fit). Fits the three weights of StartMoneyEstimate (short road, its gate run, raid share) on the stored sums of
Tools/PlayTest/start_money_features.txt by least squares on log(stored / shared), prints the error of the fit and of
leaving each level out in turn, and with --write stores them in Tools/PlayTest/start_money_estimate.txt.

Before either: stage.sh run Round88hStartMoney.cs Round88hStartMoney.Features (the features and the sums as stored)
and, for the solve, stage.sh run Round88bEconomyLab.cs Round88bEconomyLab.Run (the coins before each wave).
Run from the stage (or project) root.
"""
import math
import os
import re
import sys
from collections import Counter, defaultdict

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import closed_loop  # noqa: E402
import level_ladder  # noqa: E402

FEATURES = "Tools/PlayTest/start_money_features.txt"
ECONOMY = "Tools/PlayTest/r88b_economy.txt"
PINS = "Tools/PlayTest/start_money_pins.txt"
ARG = "Tools/PlayTest/r88e_start_money_arg.txt"
WEIGHTS = "Tools/PlayTest/start_money_estimate.txt"
DIFFS = closed_loop.DIFFS
FROZEN = closed_loop.FROZEN
DEADBAND = FROZEN.get("start_money_deadband_steps", 0.35)
LEAST = FROZEN.get("start_money_least", 0.6)
MOST = FROZEN.get("start_money_most", 1.6)
MOST_STEPS_A_PASS = 2.0
ROUND_TO = 10
LOST_WAVE_FIELD = 7


def read_features(path=FEATURES):
    """{(level key, difficulty): dict} from the lab's report."""
    cells = {}
    for line in open(path, encoding="utf-8"):
        parts = line.split()
        if len(parts) != 9 or line.startswith("#"):
            continue
        cells[(parts[0], int(parts[1]))] = {
            "short_road": float(parts[2]), "gate_run": float(parts[3]), "raid_share": float(parts[4]),
            "shared": int(parts[5]), "estimate": int(parts[6]), "stored": int(parts[7]), "own": parts[8] == "1"}
    return cells


def read_economy(path=ECONOMY):
    """{(level key, difficulty): {wave: coins received before it}} from the economy lab ("$before", the plain sum)."""
    out = {}
    current = None
    for line in open(path, encoding="utf-8"):
        head = re.match(r"(C\d+_\d+) (Easy|Medium|Hard|Psycho): start", line)
        if head:
            current = out.setdefault((head.group(1), DIFFS.index(head.group(2))), {})
            continue
        row = re.match(r"\s+(\d+) [A-Za-z+ ]+?\s+[\d.]+\s+\d+\s+\d+\s+\d+\s+\d+\s+\d+ \|\s+(\d+)", line)
        if row and current is not None:
            current[int(row.group(1))] = int(row.group(2))
        elif not line.strip():
            current = None
    return out


def read_pins(path=PINS):
    pins = {}
    try:
        for line in open(path, encoding="utf-8"):
            parts = line.split("#")[0].split()
            if len(parts) == 3:
                pins[(parts[0], DIFFS.index(parts[1]))] = int(parts[2])
    except FileNotFoundError:
        pass
    return pins


def deciding_waves(paths):
    """{(level key, difficulty, rung): the wave where most of that rung's lost runs end}."""
    lost = defaultdict(Counter)
    for path in paths:
        for line in open(path, encoding="utf-8"):
            f = line.rstrip("\n").split("|")
            if f[0] == "prun" and len(f) > 8 and f[6] == "lost":
                lost[(f[1].replace("Level_", ""), int(f[2]), f[3])][int(f[LOST_WAVE_FIELD])] += 1
    return {key: max(waves.items(), key=lambda kv: (kv[1], kv[0]))[0] for key, waves in lost.items()}


def records_after(flag):
    """The arguments between a flag and the next '--' (the earlier pass)."""
    if flag not in sys.argv:
        return []
    rest = sys.argv[sys.argv.index(flag) + 1:]
    return rest[:rest.index("--")] if "--" in rest else rest


def earlier_pass():
    """{cell: (start money then, the reference rung's reading then, its open end)} of the pass given with --previous."""
    earlier = records_after("--previous")
    if len(earlier) < 2:
        return {}
    before = read_features(earlier[0])
    wins, played = closed_loop.load(earlier[1:])
    out = {}
    for (key, d), was in before.items():
        ref = level_ladder.reference(wins, played, "Level_" + key, d)
        if ref is not None:
            out[(key, d)] = (was["stored"], ref[1], ref[2])
    return out


def secant(now, off_now, before, off_before):
    """The start money where the line through two measured passes (coins, steps off the aim) crosses the aim; None
    when the two passes do not bracket a usable slope (the coins barely moved, or the reading moved the wrong way)."""
    if abs(now - before) < ROUND_TO or (off_now - off_before) * (now - before) <= 0:
        return None
    slope = (off_now - off_before) / (now - before)
    reach = abs(now - before)
    # Inside the two passes the line is trusted; beyond them by no more than their own distance.
    return max(min(now, before) - reach, min(max(now, before) + reach, now - off_now / slope))


def solve():
    flags_with_value = ("--levels",)
    earlier = set(records_after("--previous"))
    paths = [a for i, a in enumerate(sys.argv[1:], 1) if not a.startswith("--") and sys.argv[i - 1] not in flags_with_value and a not in earlier]
    if not paths:
        sys.exit(__doc__)
    wins, played = closed_loop.load(paths)
    features = read_features()
    economy = read_economy()
    pins = read_pins()
    waves = deciding_waves(paths)
    levels = [l for l in level_ladder.campaign_levels() if any(k[0] == l for k in played)]
    nodes = closed_loop.option("--levels", "")
    wanted = levels if not nodes else [levels[int(n)] for n in nodes.split(",")]
    readings = {}
    for level in levels:
        for d in range(len(DIFFS)):
            ref = level_ladder.reference(wins, played, level, d)
            if ref is not None:
                readings[(level.replace("Level_", ""), d)] = ref
    earlier = earlier_pass()

    print("| Cell | Reads (continuous) | Aim | Off, steps | Deciding wave, coins before it | Earlier pass: start money, off | Start money: shared rule | now | proposed | Note |")
    print("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |")
    proposal = {}
    for level in levels:
        key = level.replace("Level_", "")
        continent = [l for l in levels if l.split("_")[1] == level.split("_")[1]]
        for d in range(len(DIFFS)):
            cell = (key, d)
            name = f"{closed_loop.LEVELS.get(level, level)} {DIFFS[d]}"
            info = features.get(cell)
            ref = readings.get(cell)
            if info is None:
                continue
            now = info["stored"]
            proposal[cell] = now
            if ref is None or level not in wanted:
                print(f"| {name} | not measured | | | | | {info['shared']} | {now} | {now} | |")
                continue
            rung, value, end = ref
            target = level_ladder.aim(d, continent.index(level), len(continent))
            off = closed_loop.steps(value / target)
            wave = waves.get((key, d, rung))
            if wave is None and economy.get(cell):
                # The rung lost no run on its whole ladder: the level's last wave stands in as the deciding one.
                wave = max(economy[cell])
            coins = economy.get(cell, {}).get(wave) if wave is not None else None
            was = earlier.get(cell)
            off_before = closed_loop.steps(was[1] / target) if was else None
            crossing = secant(now, off, was[0], off_before) if was else None
            note = ""
            new = now
            if cell in pins:
                new = pins[cell]
                note = "pinned"
            elif abs(off) <= DEADBAND:
                note = "inside the deadband"
            elif (end == "high" and off < 0) or (end == "low" and off > 0):
                note = "a bound on the right side of its aim: left alone"
            elif coins is None:
                note = "no coins read for the deciding wave (run Round88bEconomyLab.Run): left alone"
            else:
                move = max(-MOST_STEPS_A_PASS, min(MOST_STEPS_A_PASS, -off))
                raw = crossing if crossing is not None else now + coins * (closed_loop.LADDER_STEP ** move - 1.0)
                least, most = info["shared"] * LEAST, info["shared"] * MOST
                new = int(round(max(least, min(most, raw)) / ROUND_TO) * ROUND_TO)
                note = "on its bound: look at the map or the script" if not least < raw < most else ""
                if end:
                    note = (note + "; " if note else "") + "the reading is a bound"
            proposal[cell] = new
            bound = " (bound)" if end else ""
            wave_text = "-" if wave is None else f"{wave}, {coins if coins is not None else '?'}"
            print(f"| {name} | {rung} x{value:.2f}{bound} | x{target:.2f} | {off:+.1f} | {wave_text} | {'-' if was is None else f'{was[0]}, {off_before:+.1f}'}{'' if crossing is not None else ' (prior)'} | {info['shared']} | {now} | {new} | {note} |")

    if "--write" in sys.argv:
        lines = ["# A level's own start money per difficulty (LevelDefinition._startMoney; Round88eStartMoney.Set writes it to the assets).",
                 "# Written by Tools/PlayTest/start_money.py (round 88h) from a measurement against the level ladder; pins are",
                 "# Tools/PlayTest/start_money_pins.txt. A cell on the shared rule's sum carries -1 (no entry of its own)."]
        for (key, d), money in sorted(proposal.items()):
            info = features[(key, d)]
            if money != info["shared"] or (key, d) in pins:
                lines.append(f"{key} {DIFFS[d]} {money}")
            elif info["own"]:
                lines.append(f"{key} {DIFFS[d]} -1")
        open(ARG, "w", encoding="utf-8", newline="\n").write("\n".join(lines) + "\n")
        print(f"\nwritten {ARG}; now Round88eStartMoney.Set, the re-stamp, and measure again")


def least_squares(rows, targets):
    """Solves the normal equations of a small system (Gauss with pivoting); rows of equal length."""
    n = len(rows[0])
    a = [[sum(r[i] * r[j] for r in rows) + (1e-9 if i == j else 0.0) for j in range(n)] + [sum(r[i] * t for r, t in zip(rows, targets))] for i in range(n)]
    for col in range(n):
        pivot = max(range(col, n), key=lambda r: abs(a[r][col]))
        a[col], a[pivot] = a[pivot], a[col]
        for r in range(n):
            if r != col and abs(a[col][col]) > 1e-12:
                f = a[r][col] / a[col][col]
                a[r] = [x - f * y for x, y in zip(a[r], a[col])]
    return [a[i][n] / a[i][i] if abs(a[i][i]) > 1e-12 else 0.0 for i in range(n)]


def row_of(info):
    # The same three terms as StartMoneyEstimate.Factor.
    return [info["short_road"], info["short_road"] * info["gate_run"], info["raid_share"]]


def predict(weights, info):
    log = sum(w * x for w, x in zip(weights, row_of(info)))
    return info["shared"] * max(LEAST, min(MOST, math.exp(log)))


def fit():
    features = read_features()
    cells = sorted(features)
    rows = [row_of(features[c]) for c in cells]
    targets = [math.log(features[c]["stored"] / features[c]["shared"]) for c in cells]
    weights = least_squares(rows, targets)
    print(f"weights: short_road {weights[0]:.3f}, gate_run {weights[1]:.3f}, raid_share {weights[2]:.3f} (on the logarithm of the factor)\n")
    print("| Cell | Shared rule | Stored | Estimate (fit on all) | Error | Estimate with its level left out | Error |")
    print("| --- | --- | --- | --- | --- | --- | --- |")
    errors, left_out_errors, plain_errors = [], [], []
    for cell in cells:
        info = features[cell]
        others = [c for c in cells if c[0] != cell[0]]
        w_out = least_squares([row_of(features[c]) for c in others], [math.log(features[c]["stored"] / features[c]["shared"]) for c in others])
        all_in = predict(weights, info)
        out = predict(w_out, info)
        errors.append(abs(all_in / info["stored"] - 1.0))
        left_out_errors.append(abs(out / info["stored"] - 1.0))
        plain_errors.append(abs(info["shared"] / info["stored"] - 1.0))
        print(f"| {cell[0]} {DIFFS[cell[1]]} | {info['shared']} | {info['stored']} | {all_in:.0f} | {all_in / info['stored'] - 1.0:+.0%} | {out:.0f} | {out / info['stored'] - 1.0:+.0%} |")
    mean = lambda xs: sum(xs) / len(xs)
    print(f"\nMean absolute error: the shared rule alone {mean(plain_errors):.1%} (worst {max(plain_errors):.0%}); the fit {mean(errors):.1%} (worst {max(errors):.0%}); "
          f"with the level left out {mean(left_out_errors):.1%} (worst {max(left_out_errors):.0%}).")
    if "--write" in sys.argv:
        text = ("# The weights of the start money estimate for a NEW level (StartMoneyEstimate, StartMoneyEstimator; round 88h).\n"
                "# Fitted by Tools/PlayTest/start_money.py --fit --write on the measured levels: a weight per feature on the\n"
                "# logarithm of the factor on the shared rule's sum.\n"
                f"short_road {weights[0]:.3f}\ngate_run {weights[1]:.3f}\nraid_share {weights[2]:.3f}\n")
        open(WEIGHTS, "w", encoding="utf-8", newline="\n").write(text)
        print(f"written {WEIGHTS}")


if __name__ == "__main__":
    fit() if "--fit" in sys.argv else solve()
