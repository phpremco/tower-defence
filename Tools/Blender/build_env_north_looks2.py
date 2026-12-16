"""Northern Crown look kit 2 (ruling 271): the ground and road layers of levels 6 to 10. Same format and helpers as
build_env_north_looks.py. Each level has its own hue, value and drawing, also next to levels 1 to 5:

- CairnTundra (C3_06 ground): frozen ochre moss, sorted by frost into rings of stone.
- BlueIce (C3_07 ground): deep ultramarine glacier ice in pressed year bands, cut by dark crevasses.
- ThreadSnow (C3_08 ground): mauve hoarfrost with loose skeins of thread blown over it, dark plum peat showing through.
- VeinRock (C3_09 ground): black rock with dull rose crystal in some joints; no direction and no light (the vein lines have both).
- StormSnow (C3_10 ground): flat dirty snow, machine ruts crossing, oil and grit.
- RoadPeat (C3_08), RoadShale (C3_09), RoadPlate (C3_10: company deck plates, hazard paint).
  Levels 6 and 7 use RoadFrost and RoadGully of kit 1.

Run: blender --background --factory-startup --python Tools/Blender/build_env_north_looks2.py -- --preview <dir> [--only ..] [--norender]
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import numpy as np  # noqa: E402

import common as C  # noqa: E402
import env_kit as E  # noqa: E402
import env_kit2 as K  # noqa: E402
from build_env_north_looks import streaks  # noqa: E402
from env_kit import bn, ss, mix, rgb  # noqa: E402

CONT = K.Continent("NorthernCrown", "North", {"CairnTundra": 8.0, "BlueIce": 8.0, "ThreadSnow": 8.0, "VeinRock": 8.0, "StormSnow": 8.0,
                                              "RoadPeat": 4.0, "RoadShale": 4.0, "RoadPlate": 3.0})


def cairn_tundra(n):
    _, e, val, _ = E.voronoi(n, 6, 6011, jitter=0.9, warp=0.16)
    ring = 1 - ss(0.03, 0.11, e + 0.03 * bn(n, 10, 34, 6012))
    stone, sv = E.grains(n, 54, 6013, 0.85, radius=0.44)
    stone2, sv2 = E.grains(n, 110, 6014, 0.8, radius=0.42)
    stones = np.maximum(stone, 0.7 * stone2) * ring
    tone = np.where(stone >= 0.7 * stone2, sv, sv2)
    moss = bn(n, 2, 12, 6015)
    tuft, tv = E.grains(n, 84, 6016, 0.7, radius=0.46)
    frost = ss(0.35, 0.8, bn(n, 2, 9, 6017) + 0.25 * bn(n, 16, 50, 6018)) * (1 - stones)
    h = 0.02 * ss(0, 0.5, e) + 0.016 * stones + 0.006 * tuft * (1 - ring) + 0.001 * bn(n, 60, 220, 6019)
    col = mix(rgb((0.45, 0.36, 0.21), n), rgb((0.36, 0.24, 0.15), n), ss(-0.4, 0.5, moss))
    col = col * (0.86 + 0.16 * tuft + 0.22 * (val - 0.5) + 0.07 * bn(n, 1, 3, 6020))[..., None]
    col = mix(col, rgb((0.53, 0.48, 0.29), n), 0.22 * tuft * (tv < 0.35))
    col = mix(col, rgb((0.2, 0.16, 0.14), n), 0.75 * ring)
    col = mix(col, rgb((0.5, 0.5, 0.52), n) * (0.6 + 0.6 * tone)[..., None], np.clip(stones * 1.5, 0, 1))
    col = mix(col, rgb((0.78, 0.8, 0.83), n), 0.75 * frost)
    return dict(albedo=col, height=h, smooth=np.clip(0.12 + 0.1 * frost, 0.03, 1), dust=frost * 0.3, ao=E.cavity_ao(h, 6, 0.008))


def blue_ice(n):
    u, v = E.coords(n)
    warp = 0.6 * bn(n, 1, 4, 6021) + 0.14 * bn(n, 4, 12, 6022)
    ph = 4 * v + u + warp
    year = np.abs(np.sin(ph * math.pi * 2))
    line = np.exp(-(year / 0.13) ** 2)
    fine = 0.5 + 0.5 * np.sin(ph * 2 * math.pi * 14)
    depth = bn(n, 1, 5, 6023)
    _, e, val, _ = E.voronoi(n, 3, 6024, jitter=1.0, warp=0.2, stretch=(1, 2))
    gash = (1 - ss(0.0, 0.045, e)) * ss(0.1, 0.35, bn(n, 1, 4, 6025))
    lip = (1 - ss(0.045, 0.09, e)) * ss(0.1, 0.35, bn(n, 1, 4, 6025)) * (1 - gash)
    bub, bv = E.grains(n, 120, 6026, 0.4, radius=0.3)
    h = 0.02 * depth + 0.004 * year - 0.03 * gash + 0.01 * lip
    col = mix(rgb((0.075, 0.13, 0.235), n), rgb((0.15, 0.265, 0.39), n), ss(-0.6, 0.7, depth))
    col = col * (0.86 + 0.2 * fine * (1 - line))[..., None]
    col = mix(col, rgb((0.42, 0.57, 0.68), n), 0.3 * line)
    col = mix(col, rgb((0.74, 0.87, 0.97), n), 0.85 * lip + 0.2 * bub * (bv < 0.15))
    col = mix(col, rgb((0.014, 0.03, 0.08), n), gash)
    return dict(albedo=col, height=h, smooth=np.clip(0.7 - 0.3 * lip - 0.3 * line, 0.1, 0.85), dust=lip * 0.3, ao=E.cavity_ao(h, 6, 0.012))


def thread_snow(n):
    """Violet snow with skeins of thread blown over it: each lies on its own, winds about and frays at both ends. They never
    cross into a net, so the ground does not read as a web (ruling 274)."""
    rng = np.random.default_rng(6031)
    u, v = E.coords(n)
    thread = np.zeros((n, n))
    wob = 0.004 * bn(n, 4, 14, 6032)
    for k in range(9):
        # Its own lane over v, one gap in its run over u.
        y = (k + rng.uniform(0.3, 0.7)) / 9
        a1, a2, f1, f2 = rng.uniform(0.012, 0.03), rng.uniform(0.006, 0.016), rng.uniform(0, 6.28), rng.uniform(0, 6.28)
        lane = y + a1 * np.sin(2 * math.pi * u + f1) + a2 * np.sin(6 * math.pi * u + f2) + wob
        du = np.abs((u - rng.uniform() + 0.5) % 1 - 0.5)
        half = rng.uniform(0.16, 0.34)
        run = ss(half, half - 0.07, du)
        fray = 1 + 3.5 * ss(half - 0.14, half, du)
        d = (v - lane + 0.5) % 1 - 0.5
        for off in (-0.0075, -0.002, 0.0035, 0.0085):
            twist = 0.0022 * np.sin(2 * math.pi * 5 * u + 900 * off)
            thread = np.maximum(thread, run * np.exp(-((d - off * fray - twist) / 0.0015) ** 2))
    knot = np.zeros((n, n))
    felt = streaks(n, 6033, 60.0, (40, 160))
    bare = ss(0.2, 0.55, bn(n, 2, 8, 6034)) * (1 - ss(0.2, 0.7, knot))
    h = 0.014 * bn(n, 1, 4, 6035) + 0.008 * thread + 0.014 * knot - 0.012 * bare + 0.001 * felt
    col = rgb((0.545, 0.5, 0.575), n) * (1 + 0.07 * felt + 0.06 * bn(n, 2, 8, 6036))[..., None]
    col = mix(col, rgb((0.19, 0.1, 0.19), n), 0.88 * bare)
    col = mix(col, rgb((0.76, 0.72, 0.81), n), np.clip(thread * 0.8 + knot * 0.7, 0, 1))
    return dict(albedo=col, height=h, smooth=np.clip(0.14 + 0.3 * thread, 0.03, 1), dust=thread * 0.4, ao=E.cavity_ao(h, 6, 0.008))


def vein_rock(n):
    """Near-black rock with dull rose crystal in a joint here and there. The ground shows no direction and no light of its
    own: the level's vein lines (build_env_north_sets.py) do that, and they all run to the pit."""
    _, e, val, _ = E.voronoi(n, 9, 6044, jitter=1.0, warp=0.15, stretch=(1, 2))
    _, e2, val2, _ = E.voronoi(n, 4, 6045, jitter=1.0, warp=0.2)
    crack = 1 - ss(0.0, 0.03, e)
    vein = (1 - ss(0.01, 0.035, e)) * ss(0.42, 0.62, bn(n, 2, 6, 6050))
    frost = ss(0.5, 0.95, bn(n, 2, 8, 6046)) * (1 - vein)
    grit = bn(n, 30, 120, 6047)
    h = 0.014 * (val - 0.5) + 0.02 * (val2 - 0.5) + 0.008 * vein - 0.01 * crack * (1 - vein) + 0.0015 * grit
    col = rgb((0.08, 0.075, 0.105), n) * (0.75 + 0.5 * val + 0.2 * val2 + 0.06 * grit)[..., None]
    col = mix(col, rgb((0.02, 0.02, 0.03), n), crack)
    col = mix(col, rgb((0.3, 0.32, 0.4), n), 0.5 * frost)
    col = mix(col, rgb((0.34, 0.11, 0.25), n), vein)
    return dict(albedo=col, height=h, smooth=np.clip(0.34 + 0.3 * vein - 0.2 * frost, 0.05, 0.8), dust=frost * 0.2, ao=E.cavity_ao(h, 5, 0.008))


def storm_snow(n):
    u, v = E.coords(n)
    lumps = 0.7 * bn(n, 3, 16, 6061) + 0.5 * bn(n, 1, 3, 6060)
    rut, cleat = np.zeros((n, n)), np.zeros((n, n))
    # Two machine tracks, two ruts each; whole numbers of waves keep them tiling.
    for k, (a, b, off, gauge) in enumerate(((1, 0, 0.3, 0.031), (1, 1, 0.75, 0.031))):
        run = a * v + (u if b and a else 0) + (u if not a else 0) + 0.05 * np.sin(2 * math.pi * u + k) + 0.012 * bn(n, 1, 4, 6067) - off
        for side in (-1, 1):
            d = np.abs((run + side * gauge + 0.5) % 1 - 0.5)
            w = 0.0105 * (1.35 if a and b else 1)
            r = 1 - ss(w, w * 1.35, d)
            rut = np.maximum(rut, r)
            cleat = np.maximum(cleat, r * (0.5 + 0.5 * np.sign(np.sin(2 * math.pi * 70 * (u if a else v)))))
    worn = ss(-0.15, 0.4, bn(n, 2, 6, 6062))
    rut, cleat = rut * worn, cleat * worn
    oil = ss(0.62, 0.8, bn(n, 2, 9, 6063) + 0.15 * bn(n, 12, 40, 6068)) * (1 - 0.5 * rut)
    grit, gv = E.grains(n, 130, 6064, 0.4, radius=0.36)
    h = 0.012 * lumps - 0.02 * rut + 0.006 * cleat + 0.0012 * bn(n, 50, 200, 6065)
    col = rgb((0.6, 0.585, 0.55), n) * (1 + 0.1 * lumps)[..., None]
    col = mix(col, rgb((0.43, 0.41, 0.39), n), 0.75 * rut)
    col = mix(col, rgb((0.5, 0.49, 0.47), n), 0.6 * cleat)
    col = mix(col, rgb((0.13, 0.11, 0.1), n), 0.75 * oil)
    col = mix(col, rgb((0.5, 0.25, 0.1), n), grit * (gv < 0.25) * ss(0.0, 0.6, bn(n, 1, 4, 6066)) * 0.8)
    return dict(albedo=col, height=h, smooth=np.clip(0.14 + 0.4 * oil, 0.03, 1), dust=grit * 0.1, ao=E.cavity_ao(h, 6, 0.008))


def road_peat(n):
    """Trodden plum peat, frozen hard, with snapped threads pressed in."""
    _, e, val, _ = E.voronoi(n, 5, 6071, jitter=0.95, warp=0.2)
    crack = 1 - ss(0.0, 0.03, e)
    felt = streaks(n, 6072, 30.0, (20, 90))
    score = E.scratches(n, 110, 6073, length=(0.05, 0.16))
    h = 0.006 * (val - 0.5) - 0.008 * crack + 0.002 * felt + 0.003 * score
    col = rgb((0.17, 0.1, 0.165), n) * (0.85 + 0.3 * val + 0.1 * felt)[..., None]
    col = mix(col, rgb((0.05, 0.025, 0.05), n), crack * 0.9)
    col = mix(col, rgb((0.62, 0.55, 0.66), n), 0.6 * score)
    return dict(albedo=col, height=h, smooth=np.full((n, n), 0.22), dust=score * 0.2, ao=E.cavity_ao(h, 5, 0.006))


def road_shale(n):
    """Cool grey shale laid flat: clear of the black rock, calm under the veins' light."""
    _, e, val, _ = E.voronoi(n, 5, 6081, jitter=0.9, warp=0.08)
    _, e2, val2, _ = E.voronoi(n, 15, 6082, jitter=1.0, warp=0.06)
    joint = 1 - ss(0.0, 0.035, e)
    chip = (1 - ss(0.0, 0.03, e2)) * (val2 < 0.4)
    h = 0.012 * ss(0.0, 0.1, e) + 0.005 * (val - 0.5) - 0.003 * chip + 0.001 * bn(n, 50, 200, 6083)
    col = rgb((0.47, 0.49, 0.55), n) * (0.82 + 0.34 * val)[..., None]
    col = mix(col, rgb((0.3, 0.31, 0.37), n), 0.6 * chip)
    col = mix(col, rgb((0.15, 0.15, 0.2), n), 0.9 * joint)
    col = mix(col, rgb((0.66, 0.69, 0.76), n), 0.4 * ss(0.2, 0.8, bn(n, 2, 8, 6084)))
    return dict(albedo=col, height=h, smooth=np.full((n, n), 0.24), dust=joint * 0, ao=E.cavity_ao(h, 5, 0.006))


def road_plate(n):
    """Company deck plates: dark steel, raised tread bars, a worn orange stripe on some, snow in the seams."""
    u, v = E.coords(n)
    cu, cv = u * 3, v * 3 + 0.5 * (np.floor(u * 3) % 2)
    fu, fv = cu % 1, cv % 1
    edge = np.minimum(np.minimum(fu, 1 - fu), np.minimum(fv, 1 - fv))
    seam = 1 - ss(0.0, 0.025, edge)
    rng = np.random.default_rng(6091)
    ids = (np.floor(cu).astype(int) % 3) * 3 + (np.floor(cv).astype(int) % 3)
    tone, paint = rng.uniform(0, 1, 9)[ids], np.array([0, 0, 1, 0, 0, 0, 1, 0, 0])[ids]
    bars = np.maximum(ss(0.6, 0.8, np.sin((u + v) * 2 * math.pi * 24)) * (np.sin((u - v) * 2 * math.pi * 12) > 0),
                      ss(0.6, 0.8, np.sin((u - v) * 2 * math.pi * 24)) * (np.sin((u - v) * 2 * math.pi * 12) <= 0)) * (edge > 0.06)
    stripe = paint * ss(0.06, 0.08, fv) * (1 - ss(0.2, 0.22, fv)) * ss(-0.4, 0.2, bn(n, 6, 24, 6092))
    rust = ss(0.3, 0.8, bn(n, 3, 10, 6093) + 0.5 * seam - 0.1)
    bolt = np.exp(-(np.hypot(np.minimum(fu, 1 - fu) - 0.08, np.minimum(fv, 1 - fv) - 0.08) / 0.018) ** 4)
    snow = ss(0.2, 0.7, 0.9 * seam + 0.5 * bn(n, 2, 8, 6094) - 0.2)
    h = 0.004 * bars + 0.006 * bolt - 0.012 * seam * (1 - snow) + 0.004 * snow
    col = rgb((0.17, 0.185, 0.21), n) * (0.85 + 0.35 * tone + 0.35 * bars)[..., None]
    col = mix(col, rgb((0.86, 0.42, 0.06), n), 0.85 * stripe)
    col = mix(col, rgb((0.3, 0.15, 0.09), n), 0.6 * rust)
    col = mix(col, rgb((0.63, 0.63, 0.62), n), 0.85 * snow)
    return dict(albedo=col, height=h, smooth=np.clip(0.45 - 0.3 * snow - 0.2 * rust, 0.05, 1), dust=snow * 0.2, ao=E.cavity_ao(h, 5, 0.006))


SETS = {"CairnTundra": cairn_tundra, "BlueIce": blue_ice, "ThreadSnow": thread_snow, "VeinRock": vein_rock, "StormSnow": storm_snow,
        "RoadPeat": road_peat, "RoadShale": road_shale, "RoadPlate": road_plate}


def main():
    C.reset_scene()
    args = C.cli_args()
    out = args.get("preview") or os.path.join(C.REPO, "ArtSource", "Previews", "C3F8b", "Tiling")
    os.makedirs(out, exist_ok=True)
    K.run_materials(CONT, SETS, out, size=int(args.get("size", 1024)), only=args.get("only"),
                    render=not args.get("norender"), world=(0.03, 0.035, 0.045))


if __name__ == "__main__":
    main()
