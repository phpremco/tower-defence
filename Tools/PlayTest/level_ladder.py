"""The level ladder of a continent (round 88h): is each level, per difficulty, at or a little above the one before it?

Remco, 2026-11-23: "Make sure it's somewhat logical: it's not logical if level 3 is very hard and then 4 and 5 are
easy in comparison, unless in level 3 you get something, like a new weapon."

The measure is the closed loop's own: the break-even of the cell's reference rung on the ladder of health multiples
(closed_loop.py; a LOWER break-even is a HARDER level). The gate of the closed loop reads it in whole rungs (the
geometric middle of the last multiple two of three seeds hold and the first they lose). For the ladder that is too
coarse: one rung is the whole width of a gentle step. So this tool reads the same runs as a continuous number, the
mean of the break-even's distribution over all seeds and multiples (Spearman-Karber on the logarithm, with the win
shares made monotone first): three seeds on six multiples resolve about a third of a rung.

The rule (Docs/WAVE_GRAMMAR.md, "The level ladder"; the numbers are dated lines of closed_loop_thresholds.txt):
  - every level aims at its difficulty's frozen target, tilted over the continent: the first level half of
    ladder_tilt_steps softer, the last half of it harder, evenly in between (so every aim lies inside the accepted band);
  - a level reads at most ladder_slack_steps SOFTER than the level before it (the resolution of the reading) and at
    most ladder_step_most HARDER (a gentle step);
  - a level that brings a new tower into play (the level before it rewards one) may stand ladder_unlock_steps more
    above that; a level that used that allowance is not the yardstick for the next one, the level before it is.

    python -I Tools/PlayTest/level_ladder.py <records> [<records> ...] [--mixed-data]

Run from the stage (or project) root. Exit code 0 always: this is a report; ClosedLoopAcceptanceTests is the gate of
the cells, and the ladder's verdict is printed per difficulty.
"""
import glob
import math
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import closed_loop  # noqa: E402

FROZEN = closed_loop.FROZEN
STEP = closed_loop.LADDER_STEP
TILT = FROZEN.get("ladder_tilt_steps", 0.0)
SLACK = FROZEN.get("ladder_slack_steps", 0.5)
STEP_MOST = FROZEN.get("ladder_step_most", 1.0)
UNLOCK_STEPS = FROZEN.get("ladder_unlock_steps", 1.0)
LEVEL_ASSETS = "Assets/_Project/Data/Levels"
NO_ASSET = "{fileID: 0}"


def monotone(shares):
    """Pool adjacent violators: win shares that never rise with the multiple."""
    blocks = [[s, 1] for s in shares]
    i = 0
    while i < len(blocks) - 1:
        if blocks[i][0] / blocks[i][1] < blocks[i + 1][0] / blocks[i + 1][1]:
            blocks[i] = [blocks[i][0] + blocks[i + 1][0], blocks[i][1] + blocks[i + 1][1]]
            del blocks[i + 1]
            i = max(i - 1, 0)
        else:
            i += 1
    out = []
    for total, count in blocks:
        out.extend([total / count] * count)
    return out


def continuous(wins, played, level, d, rung):
    """(break-even, open end): the mean of the break-even's distribution on the log ladder; None when not played.
    Open end 'low' / 'high' when more than half the seeds lose the lowest / hold the highest multiple: a bound, not a reading."""
    multiples = sorted(m for (l, dd, r, m) in played if l == level and dd == d and r == rung)
    if len(multiples) < 2:
        return None, ""
    shares = monotone([wins[(level, d, rung, m)] / played[(level, d, rung, m)] for m in multiples])
    below = multiples[0] / (multiples[1] / multiples[0])
    above = multiples[-1] * (multiples[-1] / multiples[-2])
    points = [below] + multiples + [above]
    held = [1.0] + shares + [0.0]
    log = sum((held[i] - held[i + 1]) * (math.log(points[i]) + math.log(points[i + 1])) / 2 for i in range(len(points) - 1))
    end = "low" if shares[0] < 0.5 else "high" if shares[-1] > 0.5 else ""
    return math.exp(log), end


def reference(wins, played, level, d):
    """The reference rung's continuous reading of a cell: (rung, value, open end); on Easy the weaker of the two rungs."""
    readings = [(rung,) + continuous(wins, played, level, d, rung) for rung in closed_loop.REFERENCE[d]]
    readings = [r for r in readings if r[1] is not None]
    return min(readings, key=lambda r: r[1]) if readings else None


def aim(d, index, count):
    """The ladder's aim for level `index` of `count`: the frozen target, tilted over the continent."""
    share = 0.5 - index / (count - 1) if count > 1 else 0.0
    return closed_loop.TARGET[d] * STEP ** (TILT * share)


def new_tower_levels(levels):
    """The levels (keys like Level_C1_03) that bring a new tower into play: the level before rewards one."""
    brings = set()
    for i, level in enumerate(levels):
        if i == 0:
            continue
        path = os.path.join(LEVEL_ASSETS, levels[i - 1] + ".asset")
        try:
            text = open(path, encoding="utf-8").read()
        except FileNotFoundError:
            continue
        match = re.search(r"NewTower: (\{[^}]*\})", text)
        if match and match.group(1) != NO_ASSET:
            brings.add(level)
    return brings


def campaign_levels():
    return sorted(os.path.splitext(os.path.basename(p))[0] for p in glob.glob(os.path.join(LEVEL_ASSETS, "Level_C*_*.asset")))


def ladder(wins, played, levels, d, brings):
    """Per level: (level, reading tuple, aim, steps harder than the yardstick, allowed most, verdict)."""
    rows = []
    yardstick = None
    for i, level in enumerate(levels):
        reading = reference(wins, played, level, d)
        target = aim(d, i, len(levels))
        if reading is None:
            rows.append((level, None, target, None, None, "not played"))
            continue
        value = reading[1]
        if yardstick is None:
            rows.append((level, reading, target, None, None, "first"))
            yardstick = value
            continue
        harder = closed_loop.steps(yardstick / value)
        most = STEP_MOST + (UNLOCK_STEPS if level in brings else 0.0)
        if harder < -SLACK:
            verdict = "SOFTER than the level before"
        elif harder > most:
            verdict = "a STEEP step"
        elif harder > STEP_MOST:
            verdict = "a step, by its new tower"
        else:
            verdict = "holds"
        rows.append((level, reading, target, harder, most, verdict))
        # A level that stands on its new tower's allowance is not the yardstick for the next one.
        if not (level in brings and harder > STEP_MOST):
            yardstick = value
    return rows


def main():
    paths = [a for a in sys.argv[1:] if not a.startswith("--")]
    if not paths:
        sys.exit(__doc__)
    wins, played = closed_loop.load(paths)
    levels = [l for l in campaign_levels() if any(k[0] == l for k in played)]
    continents = sorted({l.split("_")[1] for l in levels})
    print(f"# The level ladder ({', '.join(paths)})\n")
    print(f"Tilt {TILT:g} steps over a continent, slack {SLACK:g}, a step at most {STEP_MOST:g} (+{UNLOCK_STEPS:g} with a new tower); one step is x{STEP:g}.\n")
    broken = 0
    for continent in continents:
        mine = [l for l in levels if l.split("_")[1] == continent]
        brings = new_tower_levels(mine)
        for d, name in enumerate(closed_loop.DIFFS):
            print(f"## {continent} {name} (target x{closed_loop.TARGET[d]:.2f}, rung {' / '.join(closed_loop.REFERENCE[d])})\n")
            print("| Level | New tower | Reads (continuous) | Gate reading | Aim | Off its aim, steps | Harder than the level before, steps | Verdict |")
            print("| --- | --- | --- | --- | --- | --- | --- | --- |")
            for level, reading, target, harder, most, verdict in ladder(wins, played, mine, d, brings):
                name_ = closed_loop.LEVELS.get(level, level)
                if reading is None:
                    print(f"| {name_} | | not played | | x{target:.2f} | | | |")
                    continue
                rung, value, end = reading
                gate = closed_loop.reference(wins, played, level, d)
                off = closed_loop.steps(value / target)
                bound = " (bound)" if end else ""
                harder_text = "" if harder is None else f"{harder:+.1f} (most {most:g})"
                broken += 0 if verdict in ("holds", "first", "a step, by its new tower") else 1
                print(f"| {name_} | {'yes' if level in brings else ''} | {rung} x{value:.2f}{bound} | {closed_loop.text(gate[1:])} | x{target:.2f} | {off:+.1f} | {harder_text} | {verdict} |")
            print()
    print(f"Ladder: {'holds on every difficulty' if broken == 0 else str(broken) + ' place(s) where it does not hold'}.")


if __name__ == "__main__":
    main()
