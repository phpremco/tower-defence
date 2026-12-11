"""Round C2-F8a, Ashen Reach look kit 1: the ground and road layers of the continent's four looks (PLAN_C2 risk "C2 looks
like C1_17/18": pale ash and dunes first, black glass and cinder after, lava only in a few levels). Same round-17 format
as build_env_ashenreach.py (env_kit2.write_set: Exports/Env/AshenReach/Tiling/Ash_<Set>/, 1024 + Low/ 512).

- AshPlain (Ash look, levels 1-2): pale fallen ash in soft wind combs, a thin crust that cracks into plates, charcoal
  flakes and pumice crumbs, a few ember pinpoints. The palest ground of the game so far (value about 0.3).
- Dune (Dune look, level 3): bone-pale glass-dune sand, cooler than the rust Sand set: long ripples, black and smoky
  glass grit in the troughs, wind-polished glass flakes that glint (mask A), no glow.
- Cinder (Cinder look, level 4): loose cinder gravel, rounded vesicular clasts in plum-brown and rust, grey ash
  settled between them; ember only inside a few clasts. A grain, not a crust (C1's Ember set is a cracked crust).
- Obsidian (Obsidian look, level 5): black volcanic glass in conchoidal sheets (curved ridges), smooth enough to
  mirror the sky, pale ash in the lows; thin ember threads only along a few breaks.
- RoadSlate (the road on the pale grounds): dark charcoal flagstones with pale ash in the joints, so the road reads
  as the darker band on a light plain (the reverse of every C1 level).

Run: blender --background --factory-startup --python Tools/Blender/build_env_ashen_looks.py -- --preview <dir>
     [--only AshPlain,Dune] [--norender] [--size 1024]
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import numpy as np  # noqa: E402

import common as C  # noqa: E402
import env_kit as E  # noqa: E402
import env_kit2 as K  # noqa: E402
from env_kit import bn, ss, mix, rgb  # noqa: E402

CONT = K.Continent("AshenReach", "Ash", {"AshPlain": 3.0, "Dune": 3.0, "Cinder": 3.0, "Obsidian": 3.0, "RoadSlate": 2.0})

EMBER = np.array((1.0, 0.45, 0.12))
EMBER_HOT = np.array((1.0, 0.72, 0.35))


def ash_plain(n):
    u, v = E.coords(n)
    comb = 0.5 + 0.5 * np.sin((v * 11 + u * 3 + 0.35 * bn(n, 1, 4, 3011)) * 2 * math.pi)
    swell = bn(n, 1, 3, 3012)
    d1, e, val, _ = E.voronoi(n, 5, 3013, jitter=0.9, warp=0.35)
    crust = ss(0.1, 0.6, bn(n, 1, 4, 3014))
    crack = (1 - ss(0.0, 0.022, e)) * crust
    lift = (1 - ss(0.02, 0.12, e)) * crust * (1 - crack)
    _, fe, fv, _ = E.voronoi(n, 24, 3015, jitter=0.9, stretch=(1, 3))
    flake = (1 - ss(0.0, 0.07, fe)) * (fv < 0.12)
    crumb, cv = E.grains(n, 60, 3016, 0.4, radius=0.4)
    fine, fgv = E.grains(n, 280, 3017, 0.45, radius=0.35)
    pin = fine * (fgv < 0.02)
    h = (0.016 * swell + 0.002 * comb + 0.004 * lift - 0.006 * crack + 0.007 * crumb + 0.001 * fine
         + 0.0012 * bn(n, 40, 200, 3018))
    tone = 0.92 + 0.1 * (val - 0.5) * crust + 0.06 * swell + 0.04 * comb
    col = rgb((0.42, 0.405, 0.39), n) * tone[..., None]
    col = mix(col, rgb((0.5, 0.485, 0.465), n), 0.45 * ss(0.2, 0.9, swell))
    col = mix(col, rgb((0.33, 0.315, 0.3), n), 0.35 * (1 - comb) * (1 - crust))
    col = mix(col, rgb((0.53, 0.51, 0.49), n), 0.5 * lift)
    col = mix(col, rgb((0.12, 0.1, 0.095), n), crack * 0.85)
    col = mix(col, rgb((0.07, 0.06, 0.06), n), flake * 0.9)
    col = mix(col, rgb((0.24, 0.2, 0.19), n) * (0.8 + 0.4 * ((cv * 17) % 1))[..., None], np.clip(crumb * 1.4, 0, 1))
    col = mix(col, rgb(EMBER * 0.7, n), pin)
    smooth = np.clip(0.05 + 0.04 * flake + 0.03 * crust, 0.02, 1)
    emission = rgb(EMBER, n) * np.clip(pin * 0.9 + crack * (val < 0.08) * 0.25, 0, 1)[..., None]
    ao = E.cavity_ao(h, 5, 0.005)
    return dict(albedo=col, height=h, smooth=smooth, dust=np.clip(flake + pin, 0, 1), ao=ao, emission=emission)


def dune(n):
    u, v = E.coords(n)
    warp = 0.08 * bn(n, 1, 3, 3021)
    phase = (v * 10 + u * 2 + warp * 10 + 0.3 * bn(n, 2, 5, 3022)) % 1.0
    ripple = np.where(phase < 0.72, phase / 0.72, (1 - phase) / 0.28)
    trough = 1 - ss(0.0, 0.28, ripple)
    crest = ss(0.75, 1.0, ripple)
    body = bn(n, 1, 3, 3023)
    g, gv = E.grains(n, 360, 3024, 0.6, radius=0.4)
    glass = g * (gv < 0.18) * (0.4 + 0.6 * trough)
    _, fe, fv, _ = E.voronoi(n, 30, 3025, jitter=0.95)
    flake = (1 - ss(0.0, 0.09, fe)) * (fv < 0.05)
    h = 0.026 * body + 0.006 * ripple + 0.0012 * bn(n, 60, 220, 3026) + 0.0016 * g * trough + 0.002 * flake
    col = rgb((0.5, 0.465, 0.41), n) * (0.9 + 0.09 * ripple + 0.07 * body)[..., None]
    col = mix(col, rgb((0.6, 0.57, 0.52), n), 0.4 * crest)
    col = mix(col, rgb((0.38, 0.35, 0.32), n), 0.45 * trough)
    col = mix(col, rgb((0.05, 0.045, 0.05), n), glass * 0.85)
    col = mix(col, rgb((0.2, 0.19, 0.2), n), flake * 0.7)
    smooth = np.clip(0.07 + 0.6 * glass + 0.7 * flake, 0.02, 1)
    ao = E.cavity_ao(h, 4, 0.004)
    return dict(albedo=col, height=h, smooth=smooth, dust=np.clip(glass * 0.6 + flake, 0, 1), ao=ao, emission=None)


def cinder(n):
    d1, e, val, _ = E.voronoi(n, 22, 3031, jitter=0.95, warp=0.08)
    clast = ss(0.0, 0.14, e)
    dome = np.clip(1 - d1 * 2.6, 0, 1) ** 0.6
    pores = E.D.pits(n, 420, 3032, 0.5, radius=0.3)
    big, bv = E.grains(n, 7, 3033, 0.5, radius=0.38)
    ash = ss(0.15, 0.7, bn(n, 2, 6, 3034)) * (1 - clast * 0.6)
    h = 0.012 * dome * clast + 0.02 * big - 0.004 * pores * clast + 0.004 * bn(n, 3, 9, 3035) - 0.003 * ash
    hue = (val * 7.3) % 1.0
    plum = rgb((0.22, 0.15, 0.16), n)
    rust = rgb((0.3, 0.17, 0.12), n)
    dark = rgb((0.1, 0.08, 0.085), n)
    col = mix(mix(plum, rust, hue > 0.55), dark, hue < 0.15)
    col = col * (0.75 + 0.45 * dome)[..., None]
    col = mix(col, rgb((0.06, 0.045, 0.045), n), (1 - clast) * 0.85)
    col = mix(col, rgb((0.05, 0.035, 0.035), n), pores * clast * 0.6)
    col = mix(col, rgb((0.34, 0.3, 0.29), n), ash * 0.7)
    col = mix(col, rgb((0.18, 0.12, 0.11), n) * (0.8 + 0.4 * bv)[..., None], np.clip(big * 1.5, 0, 1) * 0.8)
    hot = pores * clast * (val > 0.93) * (1 - ash)
    col = mix(col, rgb(EMBER * 0.6, n), hot * 0.7)
    smooth = np.clip(0.1 + 0.08 * dome - 0.06 * pores, 0.03, 1)
    emission = rgb(EMBER, n) * (hot * 0.8)[..., None]
    ao = E.cavity_ao(h, 4, 0.006)
    return dict(albedo=col, height=h, smooth=smooth, dust=np.clip(hot + ash * 0.2, 0, 1), ao=ao, emission=emission)


def obsidian(n):
    d1, e, val, _ = E.voronoi(n, 4, 3041, jitter=0.9, warp=0.45)
    break_ = 1 - ss(0.0, 0.02, e)
    # Conchoidal fracture: ridges in rings round a point on each sheet, fading towards its edge.
    shell = 0.5 + 0.5 * np.sin(d1 * 38.0 + val * 9.0)
    shell = shell * ss(0.0, 0.3, e)
    _, e2, v2, _ = E.voronoi(n, 13, 3042, jitter=0.9, warp=0.3)
    chip = (1 - ss(0.0, 0.03, e2)) * (v2 < 0.35) * (1 - break_)
    ash = ss(0.25, 0.75, bn(n, 2, 6, 3043)) * ss(0.0, 0.5, 1 - ss(0.0, 0.25, e))
    ash = np.clip(ash + (1 - ss(0.0, 0.06, e)) * 0.6, 0, 1)
    g, gv = E.grains(n, 200, 3044, 0.35, radius=0.35)
    h = (0.012 * ss(0.0, 0.35, e) + 0.0025 * shell - 0.01 * break_ - 0.002 * chip + 0.004 * bn(n, 2, 6, 3045)
         - 0.003 * ash + 0.002 * g * ash)
    tone = 0.85 + 0.35 * shell + 0.15 * (val - 0.5)
    col = rgb((0.05, 0.048, 0.06), n) * tone[..., None]
    col = mix(col, rgb((0.11, 0.1, 0.13), n), 0.5 * ss(0.6, 1.0, shell))
    col = mix(col, rgb((0.015, 0.012, 0.016), n), np.clip(break_ + chip * 0.6, 0, 1) * 0.9)
    col = mix(col, rgb((0.36, 0.34, 0.33), n) * (0.85 + 0.3 * bn(n, 20, 80, 3046))[..., None], ash * 0.85)
    col = mix(col, rgb((0.45, 0.43, 0.42), n), np.clip(g * 1.3, 0, 1) * ash * 0.6)
    hot = (1 - ss(0.0, 0.009, e)) * ss(0.35, 0.7, bn(n, 1, 3, 3047)) * (1 - ash)
    col = mix(col, rgb(EMBER * 0.55, n), hot * 0.7)
    smooth = np.clip(0.78 - 0.6 * ash - 0.3 * break_ - 0.2 * chip, 0.04, 0.92)
    emission = rgb(EMBER_HOT, n) * (hot * 0.7)[..., None]
    ao = E.cavity_ao(h, 6, 0.008)
    return dict(albedo=col, height=h, smooth=smooth, dust=np.clip((1 - ash) * shell * 0.5 + hot, 0, 1), ao=ao,
                emission=emission)


def road_slate(n):
    d1, edge, val, _ = E.voronoi(n, 3, 3051, jitter=0.8, warp=0.1, stretch=(1, 1))
    joint = 1 - ss(0.0, 0.035, edge)
    bevel = ss(0.02, 0.12, edge)
    _, e2, _, _ = E.voronoi(n, 10, 3052, warp=0.25)
    crack = (1 - ss(0.0, 0.018, e2)) * (bn(n, 1, 4, 3053) > 0.3) * bevel
    scuff = E.scratches(n, 70, 3054)
    pits = E.D.pits(n, 120, 3055, 0.3, radius=0.3)
    layers = 0.5 + 0.5 * np.sin((E.coords(n)[0] * 13 + 0.8 * bn(n, 1, 4, 3056)) * 2 * math.pi)
    ash_fill = (1 - ss(0.02, 0.09, edge))
    h = (0.01 * bevel + 0.003 * (val - 0.5) - 0.012 * joint - 0.003 * crack + 0.0015 * bn(n, 40, 160, 3057)
         - 0.002 * pits + 0.001 * layers)
    tone = 0.88 + 0.22 * (val - 0.5) + 0.06 * bn(n, 3, 10, 3058)
    col = rgb((0.17, 0.16, 0.16), n) * tone[..., None] * (0.95 + 0.08 * layers)[..., None]
    col = mix(col, rgb((0.1, 0.09, 0.09), n), 0.6 * crack)
    col = mix(col, rgb((0.14, 0.13, 0.13), n), 0.5 * pits)
    col = mix(col, rgb((0.3, 0.29, 0.28), n), 0.4 * scuff)
    col = mix(col, rgb((0.46, 0.44, 0.42), n), ash_fill * 0.85)
    smooth = np.clip(0.32 - 0.25 * ash_fill - 0.1 * crack + 0.1 * scuff, 0.05, 1)
    ao = E.cavity_ao(h, 5, 0.006)
    return dict(albedo=col, height=h, smooth=smooth, dust=ash_fill * 0.3, ao=ao)


SETS = {"AshPlain": ash_plain, "Dune": dune, "Cinder": cinder, "Obsidian": obsidian, "RoadSlate": road_slate}


def main():
    C.reset_scene()
    args = C.cli_args()
    out = args.get("preview") or os.path.join(C.REPO, "ArtSource", "Previews", "C2F8a", "Tiling")
    os.makedirs(out, exist_ok=True)
    K.run_materials(CONT, SETS, out, size=int(args.get("size", 1024)), only=args.get("only"),
                    render=not args.get("norender"), world=(0.035, 0.028, 0.025))


main()
