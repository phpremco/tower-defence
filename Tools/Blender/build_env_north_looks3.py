"""Northern Crown look kit 3: the ground and road layers of levels 11 to 20. Same format and helpers as
build_env_north_looks.py. Every level has its own hue, value and drawing, also next to levels 1 to 10:

- RoseShelf (C3_11): wind-planed rose granite in thin leaves, snow only in the lee of the steps.
- SageFrost (C3_12): broad quiet fields of grey-green lichen on cold silt, a few pale streaks.
- KilnSnow (C3_13): snow fields split by scorched cracks; amber heat deep in the widest (Emission map).
- RingStone (C3_14): old-gold dressed stone, worn joints that run in arcs, frost in the seams.
- BlackIce (C3_15): smoke-black ice, white fracture sheets, bubbles in strings.
- LockIce, LockSlush, MeltGravel (C3_16): the three steps of the thaw: shut ice, broken slush, bare wet gravel (build ground).
- NightSnow (C3_17): indigo snow with a thin green-teal sheen on the dune backs.
- StairStone (C3_18): ivory cut stone in long treads with bronze seams.
- IronSilt (C3_19): oxblood iron silt, frozen in plates, trampled.
- LakeShingle, WardenIce (C3_20): silver-rimed black shingle of the shore; green-black lake ice with long pale fractures.
- RoadGale (11), RoadAsh (13), RoadCobble (14), RoadRime (15, 19), RoadSilt (16), RoadLamp (17, the brightest), RoadStair (18), RoadWarden (20).
  Level 12 uses RoadShale of kit 2. Every road is light enough for the darkest runner.

Run: blender --background --factory-startup --python Tools/Blender/build_env_north_looks3.py -- --preview <dir> [--only ..] [--norender]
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

TILES = {"RoseShelf": 8.0, "SageFrost": 8.0, "KilnSnow": 8.0, "RingStone": 6.0, "BlackIce": 8.0, "LockIce": 6.0, "LockSlush": 6.0,
         "MeltGravel": 4.0, "NightSnow": 8.0, "StairStone": 6.0, "IronSilt": 8.0, "LakeShingle": 4.0, "WardenIce": 8.0,
         "RoadAsh": 4.0, "RoadCobble": 3.0, "RoadRime": 4.0, "RoadLamp": 4.0, "RoadWarden": 4.0,
         "RoadGale": 4.0, "RoadSilt": 4.0, "RoadStair": 4.0, "KilnAsh": 4.0}
CONT = K.Continent("NorthernCrown", "North", TILES)


def rose_shelf(n):
    u, v = E.coords(n)
    _, e, val, _ = E.voronoi(n, 4, 7011, jitter=1.0, warp=0.14, stretch=(1, 2))
    phase = 5 * v + u + 0.45 * bn(n, 1, 4, 7012) + 0.4 * (val - 0.5)
    band = phase % 1.0
    step = ss(0.0, 0.08, band) * (1 - ss(0.94, 1.0, band))
    leaf = 0.5 + 0.5 * np.sin(phase * 2 * math.pi * 7 + 1.5 * bn(n, 3, 14, 7013))
    joint = (1 - ss(0.0, 0.03, e))
    width = 0.02 + 0.24 * bn(n, 1, 5, 7014) + 0.05 * bn(n, 14, 60, 7015)
    snow = ss(0.0, 0.09, band - 0.93 + width) * (1 - ss(0.92, 0.975, band)) * ss(0.0, 0.05, width)
    fleck, fv = E.grains(n, 170, 7016, 0.5, radius=0.36)
    h = 0.035 * band * step + 0.003 * leaf + 0.01 * snow - 0.007 * joint
    col = mix(rgb((0.4, 0.265, 0.262), n), rgb((0.495, 0.36, 0.335), n), ss(-0.5, 0.6, bn(n, 1, 5, 7017) + 0.5 * (val - 0.5)))
    col = col * (0.9 + 0.12 * leaf)[..., None]
    col = mix(col, rgb((0.3, 0.2, 0.235), n), 0.65 * (1 - ss(0.0, 0.22, band)) + 0.6 * joint)
    col = mix(col, rgb((0.24, 0.17, 0.19), n), fleck * (fv < 0.22) * 0.6)
    col = mix(col, rgb((0.7, 0.69, 0.73), n), 0.9 * snow)
    return dict(albedo=col, height=h, smooth=np.clip(0.2 - 0.1 * snow + 0.06 * leaf, 0.03, 1), dust=snow * 0.3, ao=E.cavity_ao(h, 7, 0.01))


def sage_frost(n):
    """Quiet on purpose: broad fields of one lichen colour on cold silt, a soft change between them. Detail is fine and low in
    contrast, so guns and creatures carry the picture (the first version had small hard patches: camouflage)."""
    field = ss(-0.5, 0.5, bn(n, 1, 3, 7021) + 0.12 * bn(n, 5, 16, 7022))
    nap = 0.5 + 0.5 * bn(n, 30, 110, 7023)
    frond, fv = E.grains(n, 34, 7031, 0.8, radius=0.46)
    crust = ss(0.1, 0.5, bn(n, 8, 34, 7032)) * (0.35 + 0.65 * field)
    _, e, val, _ = E.voronoi(n, 3, 7024, jitter=1.0, warp=0.3)
    seam = (1 - ss(0.0, 0.012, e + 0.006 * bn(n, 14, 50, 7025))) * ss(0.0, 0.5, bn(n, 1, 4, 7026))
    tuft, tv = E.grains(n, 70, 7027, 0.6, radius=0.4)
    drop = ss(1.05, 1.3, streaks(n, 7028, 9.0, (14, 70)) + 0.9 * bn(n, 1, 4, 7029) - 0.1)
    h = 0.012 * field + 0.004 * nap + 0.006 * tuft * field + 0.006 * frond * crust - 0.008 * seam
    col = mix(rgb((0.272, 0.287, 0.258), n), rgb((0.318, 0.35, 0.256), n), field)
    col = col * (0.9 + 0.14 * nap + 0.05 * bn(n, 2, 7, 7030) + 0.16 * crust * (frond - 0.35) * (0.5 + fv))[..., None]
    col = mix(col, rgb((0.41, 0.45, 0.33), n), 0.35 * tuft * (tv > 0.6) * field)
    col = mix(col, rgb((0.2, 0.215, 0.19), n), 0.45 * seam)
    col = mix(col, rgb((0.58, 0.6, 0.55), n), 0.4 * drop)
    return dict(albedo=col, height=h, smooth=np.full((n, n), 0.14), dust=drop * 0.1, ao=E.cavity_ao(h, 6, 0.008))


def kiln_snow(n):
    _, e, val, _ = E.voronoi(n, 3, 7031, jitter=1.0, warp=0.3)
    _, e2, v2, _ = E.voronoi(n, 9, 7032, jitter=1.0, warp=0.2)
    wide = 0.5 + 0.5 * ss(-0.5, 0.5, bn(n, 1, 4, 7033))
    ragged = e + 0.018 * bn(n, 10, 60, 7034)
    crack = 1 - ss(0.0, 0.026 * 1.0, ragged / wide)
    char = 1 - ss(0.03, 0.17, ragged / wide + 0.05 * bn(n, 4, 14, 7035))
    melt = (1 - ss(0.17, 0.27, ragged / wide + 0.05 * bn(n, 4, 14, 7035))) * (1 - char)
    hair = (1 - ss(0.0, 0.03, e2)) * char
    hot = ss(0.1, 0.5, bn(n, 1, 3, 7036)) * (1 - ss(0.0, 0.016, ragged / wide))
    h = 0.02 * ss(0.1, 0.3, e) + 0.004 * bn(n, 3, 12, 7037) - 0.035 * crack - 0.004 * hair
    col = rgb((0.555, 0.555, 0.565), n) * (1 + 0.07 * bn(n, 2, 8, 7038) + 0.03 * bn(n, 40, 160, 7039))[..., None]
    col = mix(col, rgb((0.46, 0.45, 0.47), n), 0.8 * melt)
    col = mix(col, rgb((0.15, 0.125, 0.12), n) * (0.8 + 0.5 * v2)[..., None], char * 0.96)
    col = mix(col, rgb((0.05, 0.035, 0.03), n), np.clip(hair * 0.7 + crack, 0, 1))
    col = mix(col, rgb((1.0, 0.5, 0.14), n), hot)
    emit = rgb((1.0, 0.45, 0.1), n) * (hot * 0.85 + 0.10 * ss(0.1, 0.5, bn(n, 1, 3, 7036)) * crack)[..., None]
    return dict(albedo=col, height=h, smooth=np.clip(0.15 + 0.25 * melt, 0.03, 1), dust=melt * 0, ao=E.cavity_ao(h, 6, 0.012), emission=np.clip(emit, 0, 1))


def ring_stone(n):
    """Dressed blocks in courses that bend: cut to lie in a ring far larger than the tile."""
    u, v = E.coords(n)
    bend = 0.03 * np.sin(2 * math.pi * u) + 0.006 * bn(n, 2, 10, 7041)
    # Courses of unequal height.
    vv = (v + bend) % 1.0
    cuts = np.array((0.0, 0.21, 0.36, 0.5, 0.71, 0.83, 1.0))
    rid = np.clip(np.searchsorted(cuts, vv, side="right") - 1, 0, 5)
    row = (vv - cuts[rid]) / (cuts[rid + 1] - cuts[rid])
    rng = np.random.default_rng(7042)
    off, cnt = rng.uniform(0, 1, 6)[rid], np.array([3, 4, 3, 5, 4, 3])[rid]
    cu = (u + off) * cnt
    cid = (np.floor(cu).astype(int) % cnt) + rid * 7
    tone = rng.uniform(0, 1, 60)[cid]
    fr, fc = row % 1, cu % 1
    edge = np.minimum(np.minimum(fr, 1 - fr) / 6, np.minimum(fc, 1 - fc) / cnt) + 0.006 * bn(n, 12, 60, 7043)
    # Silt and time have closed whole stretches of the joints: the courses come and go.
    silt = ss(0.0, 0.45, bn(n, 2, 7, 7051) + 0.25 * bn(n, 14, 50, 7052))
    split = (1 - ss(0.0, 0.035, np.abs(bn(n, 3, 12, 7053)))) * ss(0.0, 0.4, bn(n, 1, 4, 7054))
    joint = np.maximum((1 - ss(0.002, 0.011, edge)) * (1 - 0.85 * silt), 0.8 * split)
    bevel = ss(0.008, 0.035, edge)
    worn = ss(0.0, 0.5, bn(n, 1, 6, 7044) + 0.8 * (tone - 0.55))
    pit, pv = E.grains(n, 120, 7045, 0.6, radius=0.36)
    tool = 0.5 + 0.5 * np.sin((u * 90 + v * 40 * (tone > 0.5) + 2 * bn(n, 2, 8, 7046)) * 2 * math.pi)
    frost = ss(0.25, 0.75, 0.6 * joint + 0.5 * bn(n, 2, 8, 7047) + 0.15 * bn(n, 20, 80, 7050) - 0.25)
    h = 0.016 * bevel + 0.012 * (tone - 0.5) - 0.004 * worn + 0.001 * tool * (1 - worn) - 0.003 * pit * (pv < 0.3)
    col = mix(rgb((0.4, 0.325, 0.2), n), rgb((0.57, 0.48, 0.31), n), tone) * (0.94 + 0.07 * tool + 0.09 * bn(n, 3, 14, 7048))[..., None]
    col = mix(col, rgb((0.27, 0.225, 0.155), n), 0.6 * worn + 0.4 * pit * (pv < 0.3))
    col = mix(col, rgb((0.36, 0.305, 0.2), n), 0.6 * silt)
    col = mix(col, rgb((0.11, 0.09, 0.07), n), 0.9 * joint * (1 - frost))
    col = mix(col, rgb((0.7, 0.71, 0.7), n), 0.8 * frost)
    return dict(albedo=col, height=h, smooth=np.clip(0.24 - 0.12 * frost, 0.03, 1), dust=frost * 0.2, ao=E.cavity_ao(h, 6, 0.01))


def black_ice(n):
    _, e, val, _ = E.voronoi(n, 3, 7051, jitter=1.0, warp=0.16, stretch=(1, 2))
    crack = 1 - ss(0.0, 0.01, e)
    sheet = np.exp(-e / 0.05) * ss(-0.1, 0.5, bn(n, 2, 6, 7052))
    _, e2, v2, _ = E.voronoi(n, 10, 7053, jitter=1.0, warp=0.14)
    hair = (1 - ss(0.0, 0.013, e2)) * (v2 < 0.4)
    star = np.exp(-e2 / 0.06) * (v2 < 0.12)
    bub, bv = E.grains(n, 60, 7054, 0.6, radius=0.28)
    bub = bub * ss(0.3, 0.7, bn(n, 2, 5, 7055))
    smoke = bn(n, 1, 5, 7056)
    rime = ss(0.55, 0.9, bn(n, 1, 6, 7057) + 0.3 * streaks(n, 7058, 8.0, (12, 60)))
    h = 0.004 * smoke - 0.005 * crack - 0.002 * hair + 0.004 * rime
    col = rgb((0.095, 0.105, 0.13), n) * (1 + 0.4 * smoke)[..., None]
    col = mix(col, rgb((0.16, 0.185, 0.22), n), 0.6 * ss(0.1, 0.9, smoke))
    col = mix(col, rgb((0.5, 0.55, 0.6), n), np.clip(0.7 * sheet + 0.45 * star, 0, 1) * 0.75)
    col = mix(col, rgb((0.83, 0.87, 0.9), n), np.clip(crack + 0.6 * hair, 0, 1))
    col = mix(col, rgb((0.55, 0.6, 0.65), n), 0.7 * bub)
    col = mix(col, rgb((0.44, 0.48, 0.53), n), 0.75 * rime)
    return dict(albedo=col, height=h, smooth=np.clip(0.74 - 0.5 * rime - 0.3 * crack, 0.08, 0.8), dust=bub * 0.2, ao=E.cavity_ao(h, 4, 0.006))


def lock_ice(n):
    """Step 1: shut. Milky turquoise lid ice, rings where the water sank and froze again."""
    _, e, val, d = E.voronoi(n, 2, 7061, jitter=0.9, warp=0.25)
    rings = np.abs(np.sin((e * 9 + 0.5 * bn(n, 2, 8, 7062)) * math.pi))
    ring = np.exp(-(rings / 0.16) ** 2) * ss(0.02, 0.1, e)
    _, e2, v2, _ = E.voronoi(n, 5, 7063, jitter=1.0, warp=0.15)
    crack = 1 - ss(0.0, 0.014, e2)
    milk = ss(-0.6, 0.6, bn(n, 1, 6, 7064))
    h = 0.006 * milk + 0.004 * ring - 0.005 * crack
    col = mix(rgb((0.158, 0.35, 0.36), n), rgb((0.32, 0.505, 0.485), n), milk)
    col = mix(col, rgb((0.66, 0.8, 0.77), n), 0.26 * ring)
    col = mix(col, rgb((0.82, 0.9, 0.88), n), 0.8 * crack)
    return dict(albedo=col, height=h, smooth=np.clip(0.5 - 0.25 * milk, 0.05, 0.8), dust=ring * 0.2, ao=E.cavity_ao(h, 5, 0.006))


def lock_slush(n):
    """Step 2: broken. Pans of rotten ice in open turquoise water."""
    _, e, val, _ = E.voronoi(n, 6, 7071, jitter=1.0, warp=0.12)
    pan = ss(0.07, 0.12, e + 0.02 * bn(n, 16, 60, 7072)) * (val > 0.18)
    rim = pan * (1 - ss(0.12, 0.2, e))
    brash, bv = E.grains(n, 46, 7073, 0.6, radius=0.42)
    brash = brash * (1 - pan)
    ripple = 0.5 + 0.5 * np.sin(bn(n, 4, 16, 7074) * 9)
    h = 0.02 * pan + 0.006 * rim + 0.009 * brash + 0.001 * ripple * (1 - pan)
    col = mix(rgb((0.04, 0.29, 0.31), n), rgb((0.1, 0.44, 0.43), n), ripple)
    col = mix(col, rgb((0.45, 0.62, 0.6), n) * (0.85 + 0.3 * val)[..., None], pan)
    col = mix(col, rgb((0.78, 0.88, 0.86), n), np.clip(0.8 * rim + 0.7 * brash, 0, 1))
    return dict(albedo=col, height=h, smooth=np.clip(0.86 - 0.55 * pan - 0.4 * brash, 0.1, 0.9), dust=rim * 0.2, ao=E.cavity_ao(h, 5, 0.01))


def melt_gravel(n):
    """Step 3: drained. Wet teal-grey gravel, flat and calm enough to build on, with a few threads of melt water."""
    g, gv = E.grains(n, 34, 7081, 0.95, radius=0.48)
    g2, gv2 = E.grains(n, 70, 7082, 0.95, radius=0.47)
    stone = np.maximum(g, 0.6 * g2)
    tone = np.where(g >= 0.6 * g2, gv, gv2)
    rill = np.exp(-(np.abs(bn(n, 1, 5, 7083) + 0.1 * bn(n, 8, 24, 7084)) / 0.05) ** 2)
    h = 0.01 * stone * (1 - 0.8 * rill) - 0.006 * rill
    col = mix(rgb((0.19, 0.25, 0.255), n), rgb((0.4, 0.46, 0.44), n), tone) * (0.62 + 0.42 * stone)[..., None]
    col = mix(col, rgb((0.09, 0.44, 0.43), n), 0.85 * rill)
    return dict(albedo=col, height=h, smooth=np.clip(0.34 + 0.45 * rill, 0.05, 0.85), dust=rill * 0, ao=E.cavity_ao(h, 4, 0.006))


def night_snow(n):
    u, v = E.coords(n)
    warp = 0.7 * bn(n, 1, 4, 7091) + 0.15 * bn(n, 5, 14, 7092)
    ph = (4 * v - u + warp) % 1.0
    dune = np.where(ph < 0.7, ss(0, 0.7, ph), 1 - ss(0.7, 1.0, ph))
    lee = ss(0.68, 0.82, ph) * (1 - ss(0.9, 1.0, ph))
    crest = np.exp(-((ph - 0.68) / 0.05) ** 2) * ss(-0.2, 0.4, bn(n, 1, 6, 7093))
    veil = ss(0.0, 0.8, bn(n, 1, 3, 7094) + 0.25 * streaks(n, 7095, 4.0, (4, 18)))
    comb = 0.5 + 0.5 * np.sin((v * 40 - 8 * u + 2.4 * bn(n, 1, 6, 7096)) * 2 * math.pi)
    g, gv = E.grains(n, 420, 7097, 0.5, radius=0.34)
    spark = g * (gv < 0.04)
    h = 0.04 * dune + 0.0015 * comb
    col = rgb((0.235, 0.255, 0.40), n) * (0.88 + 0.24 * dune + 0.08 * comb)[..., None]
    col = mix(col, rgb((0.18, 0.40, 0.42), n), 0.3 * veil * dune)
    col = mix(col, rgb((0.115, 0.115, 0.24), n), 0.6 * lee)
    col = mix(col, rgb((0.42, 0.62, 0.66), n), 0.16 * crest + 0.5 * spark)
    return dict(albedo=col, height=h, smooth=np.clip(0.16 + 0.3 * spark, 0.03, 1), dust=spark, ao=E.cavity_ao(h, 6, 0.01))


def stair_stone(n):
    """Long ivory treads, one course above the next, a bronze seam let into some of them; worn hollow in the middle."""
    u, v = E.coords(n)
    rows = 3
    row = v * rows + 0.05 * np.sin(2 * math.pi * u + 1) + 0.03 * bn(n, 2, 12, 7101)
    rid = np.floor(row).astype(int) % rows
    fr = row % 1
    rng = np.random.default_rng(7102)
    cu = (u + rng.uniform(0, 1, rows)[rid]) * 2
    cid = (np.floor(cu).astype(int) % 2) + rid * 2
    tone = rng.uniform(0, 1, 8)[cid]
    fc = cu % 1
    nose = ss(0.9, 0.97, fr)
    riser = 1 - ss(0.0, 0.07, fr)
    joint = 1 - ss(0.002, 0.012, np.minimum(fc, 1 - fc) + 0.002 * bn(n, 20, 80, 7103))
    seam = np.exp(-((fr - 0.8) / 0.016) ** 4) * ((rid % 2) == 0) * ss(-0.5, -0.1, bn(n, 5, 20, 7104))
    worn = ss(0.0, 0.6, bn(n, 1, 5, 7105))
    crack = (1 - ss(0.0, 0.03, np.abs(bn(n, 3, 12, 7106)))) * ss(0.2, 0.6, bn(n, 1, 4, 7107))
    broken = ss(0.25, 0.4, bn(n, 2, 9, 7110) + 0.2 * bn(n, 14, 60, 7111)) * ss(0.45, 0.85, fr)
    snow = ss(0.2, 0.6, (1 - ss(0.0, 0.55, fr)) * 0.9 + 0.75 * bn(n, 1, 6, 7108) + 0.15 * bn(n, 14, 50, 7112) - 0.2) * (1 - 0.8 * riser)
    h = 0.03 * fr + 0.006 * nose - 0.016 * broken - 0.006 * joint - 0.004 * worn * fr - 0.005 * crack + 0.005 * snow
    col = mix(rgb((0.435, 0.405, 0.345), n), rgb((0.52, 0.485, 0.41), n), tone) * (1 + 0.06 * bn(n, 6, 30, 7109))[..., None]
    col = mix(col, rgb((0.47, 0.43, 0.38), n), 0.5 * worn)
    col = mix(col, rgb((0.2, 0.18, 0.2), n), np.clip(0.85 * riser + 0.7 * joint + 0.6 * crack, 0, 1))
    col = mix(col, rgb((0.36, 0.32, 0.3), n), 0.8 * broken)
    col = mix(col, rgb((0.5, 0.29, 0.1), n), 0.9 * seam * (1 - broken))
    col = mix(col, rgb((0.68, 0.71, 0.77), n), 0.75 * snow)
    return dict(albedo=col, height=h, smooth=np.clip(0.24 + 0.25 * seam - 0.1 * snow, 0.03, 1), dust=snow * 0.2, ao=E.cavity_ao(h, 6, 0.01))


def iron_silt(n):
    _, e, val, _ = E.voronoi(n, 5, 7111, jitter=1.0, warp=0.2)
    _, e2, v2, _ = E.voronoi(n, 16, 7112, jitter=1.0, warp=0.15)
    crack = 1 - ss(0.0, 0.03, e)
    curl = ss(0.0, 0.16, e)
    small = (1 - ss(0.0, 0.035, e2)) * (val > 0.5)
    claw = E.scratches(n, 130, 7113, length=(0.04, 0.12))
    frost = ss(0.35, 0.85, bn(n, 2, 8, 7114) + 0.2 * bn(n, 20, 70, 7115)) * (1 - crack)
    rust = ss(0.0, 0.7, bn(n, 2, 10, 7116))
    h = 0.012 * (1 - curl) * (1 - crack) + 0.01 * (val - 0.5) - 0.018 * crack - 0.004 * small - 0.004 * claw
    col = mix(rgb((0.29, 0.105, 0.1), n), rgb((0.4, 0.165, 0.125), n), rust) * (0.82 + 0.34 * val)[..., None]
    col = mix(col, rgb((0.5, 0.27, 0.22), n), 0.45 * (1 - ss(0.03, 0.1, e)) * (1 - crack))
    col = mix(col, rgb((0.1, 0.04, 0.05), n), np.clip(crack + 0.55 * small + 0.5 * claw, 0, 1) * 0.9)
    col = mix(col, rgb((0.62, 0.57, 0.6), n), 0.5 * frost)
    return dict(albedo=col, height=h, smooth=np.clip(0.2 - 0.08 * frost, 0.03, 1), dust=frost * 0.2, ao=E.cavity_ao(h, 6, 0.01))


def lake_shingle(n):
    g, gv = E.grains(n, 20, 7121, 0.95, radius=0.48)
    g2, gv2 = E.grains(n, 44, 7122, 0.95, radius=0.47)
    stone = np.maximum(g, 0.65 * g2)
    tone = np.where(g >= 0.65 * g2, gv, gv2)
    rime = ss(-0.2, 0.6, bn(n, 2, 7, 7123) + 0.35 * bn(n, 14, 50, 7124))
    cap = ss(0.55, 0.9, stone) * rime
    h = 0.02 * stone + 0.003 * cap
    col = mix(rgb((0.27, 0.285, 0.315), n), rgb((0.4, 0.415, 0.45), n), tone) * (0.64 + 0.4 * stone)[..., None]
    col = mix(col, rgb((0.66, 0.69, 0.74), n), 0.42 * cap)
    return dict(albedo=col, height=h, smooth=np.clip(0.3 - 0.12 * cap, 0.03, 1), dust=cap * 0.3, ao=E.cavity_ao(h, 5, 0.01))


def warden_ice(n):
    """The lake: thick green-black ice, long pale fractures that cross at shallow angles, cold light far down in a few."""
    _, e, val, _ = E.voronoi(n, 2, 7131, jitter=1.0, warp=0.1, stretch=(1, 2))
    crack = 1 - ss(0.0, 0.009, e)
    sheet = np.exp(-e / 0.06) * ss(-0.2, 0.5, bn(n, 1, 5, 7132))
    _, e2, v2, _ = E.voronoi(n, 6, 7133, jitter=1.0, warp=0.12, stretch=(1, 2))
    hair = (1 - ss(0.0, 0.012, e2)) * (v2 < 0.45)
    depth = bn(n, 1, 4, 7134)
    feather = ss(0.35, 0.9, bn(n, 10, 40, 7135)) * ss(0.2, 0.7, bn(n, 1, 4, 7136))
    bub, bv = E.grains(n, 46, 7137, 0.6, radius=0.3)
    bub = bub * ss(0.35, 0.75, bn(n, 2, 5, 7138))
    h = 0.004 * depth - 0.005 * crack - 0.0015 * hair + 0.002 * feather
    col = rgb((0.035, 0.12, 0.125), n) * (1 + 0.5 * depth)[..., None]
    col = mix(col, rgb((0.06, 0.28, 0.27), n), 0.65 * ss(0.0, 0.9, depth))
    col = mix(col, rgb((0.3, 0.55, 0.53), n), 0.7 * np.clip(sheet, 0, 1))
    col = mix(col, rgb((0.72, 0.86, 0.85), n), np.clip(crack + 0.55 * hair, 0, 1))
    col = mix(col, rgb((0.5, 0.66, 0.67), n), np.clip(0.4 * feather + 0.6 * bub, 0, 1))
    return dict(albedo=col, height=h, smooth=np.clip(0.8 - 0.3 * feather - 0.3 * crack, 0.1, 0.85), dust=bub * 0.2, ao=E.cavity_ao(h, 4, 0.006))


def road_ash(n):
    """Fired clay: the heat has baked the road to pale bisque slabs, soot only in the joints. Was black clinker, on which
    the dark runners vanished."""
    _, e, val, _ = E.voronoi(n, 5, 7201, jitter=0.9, warp=0.14)
    _, e2, v2, _ = E.voronoi(n, 16, 7202, jitter=1.0, warp=0.1)
    joint = 1 - ss(0.0, 0.026, e)
    craze = (1 - ss(0.0, 0.02, e2)) * (val > 0.45)
    ash = ss(0.0, 0.7, bn(n, 2, 8, 7204))
    h = 0.01 * ss(0.0, 0.08, e) + 0.003 * (v2 - 0.5) - 0.002 * craze
    col = rgb((0.5, 0.43, 0.365), n) * (0.88 + 0.2 * val + 0.05 * v2)[..., None]
    col = mix(col, rgb((0.57, 0.53, 0.49), n), 0.5 * ash)
    col = mix(col, rgb((0.26, 0.17, 0.13), n), np.clip(0.85 * joint + 0.4 * craze, 0, 1))
    return dict(albedo=col, height=h, smooth=np.full((n, n), 0.15), dust=ash * 0.2, ao=E.cavity_ao(h, 5, 0.008))


def kiln_ash(n):
    """Level 13's second ground layer: scorched clinker, warm black-brown against the snow fields (never a road)."""
    _, e, val, _ = E.voronoi(n, 6, 7401, jitter=1.0, warp=0.16)
    _, e2, v2, _ = E.voronoi(n, 20, 7402, jitter=1.0, warp=0.1)
    joint = 1 - ss(0.0, 0.035, e)
    hole, hv = E.grains(n, 90, 7403, 0.5, radius=0.34)
    ash = ss(0.1, 0.7, bn(n, 2, 8, 7404))
    h = 0.01 * ss(0.0, 0.1, e) + 0.004 * (v2 - 0.5) - 0.003 * hole
    col = rgb((0.155, 0.125, 0.115), n) * (0.8 + 0.3 * val + 0.2 * v2)[..., None]
    col = mix(col, rgb((0.33, 0.3, 0.29), n), 0.5 * ash)
    col = mix(col, rgb((0.05, 0.035, 0.03), n), np.clip(joint + 0.5 * hole, 0, 1) * 0.85)
    return dict(albedo=col, height=h, smooth=np.full((n, n), 0.18), dust=ash * 0.2, ao=E.cavity_ao(h, 5, 0.008))


def road_gale(n):
    """Level 11: cream sandstone planed by the wind, long faint leaves across it. Light against the rose ground."""
    u, v = E.coords(n)
    grain = 0.5 + 0.5 * np.sin((v * 9 + 0.6 * bn(n, 1, 5, 7301)) * 2 * math.pi)
    _, e, val, _ = E.voronoi(n, 3, 7302, jitter=1.0, warp=0.15, stretch=(1, 2))
    joint = 1 - ss(0.0, 0.016, e)
    pit, pv = E.grains(n, 110, 7303, 0.4, radius=0.36)
    h = 0.01 * ss(0.0, 0.06, e) + 0.002 * grain - 0.002 * pit * (pv < 0.3)
    col = mix(rgb((0.5, 0.455, 0.39), n), rgb((0.6, 0.555, 0.48), n), np.clip(0.5 * val + 0.5 * grain, 0, 1))
    col = mix(col, rgb((0.74, 0.74, 0.74), n), 0.35 * ss(0.2, 0.8, bn(n, 1, 6, 7304)))
    col = mix(col, rgb((0.36, 0.29, 0.26), n), np.clip(0.8 * joint + 0.4 * pit * (pv < 0.3), 0, 1))
    return dict(albedo=col, height=h, smooth=np.full((n, n), 0.16), dust=grain * 0.1, ao=E.cavity_ao(h, 5, 0.008))


def road_silt(n):
    """Level 16: the dried bed of an old canal, pale lilac-grey silt cracked in broad plates; damp in the cracks."""
    _, e, val, _ = E.voronoi(n, 5, 7311, jitter=0.85, warp=0.07)
    _, e2, v2, _ = E.voronoi(n, 12, 7312, jitter=1.0, warp=0.14)
    crack = 1 - ss(0.0, 0.022, e)
    small = (1 - ss(0.0, 0.02, e2)) * (val > 0.6)
    curl = np.exp(-e / 0.03) * (1 - crack)
    damp = ss(0.2, 0.8, bn(n, 1, 5, 7313))
    h = 0.008 * curl + 0.003 * (val - 0.5) - 0.012 * crack - 0.003 * small
    col = rgb((0.49, 0.46, 0.5), n) * (0.9 + 0.16 * val + 0.04 * bn(n, 30, 120, 7314))[..., None]
    col = mix(col, rgb((0.58, 0.55, 0.59), n), 0.35 * curl)
    col = mix(col, rgb((0.42, 0.4, 0.46), n), 0.4 * damp)
    col = mix(col, rgb((0.2, 0.19, 0.25), n), np.clip(0.85 * crack + 0.45 * small, 0, 1))
    return dict(albedo=col, height=h, smooth=np.clip(0.15 + 0.15 * damp, 0.03, 1), dust=curl * 0.1, ao=E.cavity_ao(h, 5, 0.008))


def road_stair(n):
    """Level 18: blue ice-ground flagstones, the cold way up between the ivory treads. Told apart by hue, not by darkness."""
    u, v = E.coords(n)
    rng = np.random.default_rng(7321)
    rows = 4
    row = v * rows + 0.03 * bn(n, 2, 8, 7322)
    rid = np.floor(row).astype(int) % rows
    cu = (u + rng.uniform(0, 1, rows)[rid]) * 3
    tone = rng.uniform(0, 1, 12)[(np.floor(cu).astype(int) % 3) + rid * 3]
    fr, fc = row % 1, cu % 1
    edge = np.minimum(np.minimum(fr, 1 - fr) / rows, np.minimum(fc, 1 - fc) / 3) + 0.004 * bn(n, 10, 50, 7323)
    joint = 1 - ss(0.002, 0.012, edge)
    frost = ss(0.0, 0.7, bn(n, 2, 8, 7324))
    scuff = E.scratches(n, 60, 7325)
    h = 0.01 * ss(0.004, 0.03, edge) + 0.004 * (tone - 0.5) - 0.002 * scuff
    col = mix(rgb((0.38, 0.425, 0.485), n), rgb((0.48, 0.525, 0.585), n), tone)
    col = mix(col, rgb((0.61, 0.655, 0.71), n), 0.5 * frost + 0.25 * scuff)
    col = mix(col, rgb((0.17, 0.2, 0.28), n), 0.85 * joint)
    return dict(albedo=col, height=h, smooth=np.full((n, n), 0.24), dust=frost * 0.1, ao=E.cavity_ao(h, 5, 0.008))


def road_cobble(n):
    """Pale setts with worn crowns: the ring builders' own road, bone grey against the gold."""
    _, e, val, _ = E.voronoi(n, 8, 7211, jitter=0.55, warp=0.05)
    joint = 1 - ss(0.0, 0.06, e)
    crown = ss(0.02, 0.24, e)
    frost = ss(0.1, 0.6, joint * 0.8 + 0.5 * bn(n, 2, 7, 7212) - 0.3)
    h = 0.018 * crown + 0.005 * (val - 0.5)
    col = rgb((0.47, 0.45, 0.42), n) * (0.75 + 0.45 * val + 0.15 * crown)[..., None]
    col = mix(col, rgb((0.17, 0.15, 0.14), n), 0.8 * joint)
    col = mix(col, rgb((0.66, 0.68, 0.7), n), 0.5 * frost)
    return dict(albedo=col, height=h, smooth=np.clip(0.2 + 0.2 * crown, 0.03, 1), dust=frost * 0.2, ao=E.cavity_ao(h, 5, 0.01))


def road_rime(n):
    """Pale rime beaten to a crust over black ice: light enough to show every creature."""
    tread = bn(n, 2, 8, 7221)
    _, e, val, _ = E.voronoi(n, 4, 7222, jitter=1.0, warp=0.2)
    crack = 1 - ss(0.0, 0.014, e)
    dent, dv = E.grains(n, 26, 7223, 0.7, radius=0.4)
    bare = ss(0.62, 0.95, bn(n, 2, 9, 7224) + 0.1 * bn(n, 20, 80, 7225))
    score = E.scratches(n, 110, 7226)
    h = 0.006 * tread - 0.008 * dent - 0.01 * bare - 0.004 * crack - 0.003 * score
    col = rgb((0.62, 0.65, 0.69), n) * (1 + 0.07 * tread + 0.1 * (val - 0.5))[..., None]
    col = mix(col, rgb((0.42, 0.46, 0.52), n), 0.55 * dent + 0.35 * score)
    col = mix(col, rgb((0.2, 0.23, 0.28), n), 0.75 * bare)
    col = mix(col, rgb((0.13, 0.15, 0.2), n), 0.8 * crack)
    return dict(albedo=col, height=h, smooth=np.clip(0.2 + 0.4 * bare, 0.04, 1), dust=dent * 0.1, ao=E.cavity_ao(h, 5, 0.008))


def road_lamp(n):
    """The lit road of the long night: pale salt-white slabs, the cracks between them filled with grit. No light of its
    own: white is enough under a night sky."""
    _, e, val, _ = E.voronoi(n, 4, 7231, jitter=0.8, warp=0.1)
    joint = 1 - ss(0.0, 0.03, e)
    scuff = E.scratches(n, 70, 7232)
    worn = ss(0.1, 0.8, bn(n, 2, 8, 7233))
    grit, gv = E.grains(n, 150, 7234, 0.35, radius=0.36)
    h = 0.012 * ss(0.0, 0.1, e) + 0.004 * (val - 0.5) - 0.002 * scuff
    col = rgb((0.86, 0.87, 0.82), n) * (0.88 + 0.18 * val)[..., None]
    col = mix(col, rgb((0.67, 0.69, 0.68), n), 0.5 * worn + 0.4 * scuff)
    col = mix(col, rgb((0.3, 0.32, 0.4), n), np.clip(0.85 * joint + 0.5 * grit * (gv < 0.2), 0, 1))
    return dict(albedo=col, height=h, smooth=np.full((n, n), 0.22), dust=grit * 0.1, ao=E.cavity_ao(h, 5, 0.008))


def road_warden(n):
    """The way to the lake: frost-grey lake stones set by something very large, deep prints pressed into them."""
    _, e, val, _ = E.voronoi(n, 3, 7241, jitter=0.9, warp=0.12)
    joint = 1 - ss(0.0, 0.028, e)
    print_, pv = E.grains(n, 5, 7242, 0.5, radius=0.4)
    claw = E.scratches(n, 40, 7243, length=(0.08, 0.2), width=(0.002, 0.004))
    frost = ss(0.0, 0.7, bn(n, 2, 8, 7244))
    h = 0.014 * ss(0.0, 0.08, e) - 0.012 * print_ - 0.006 * claw + 0.0012 * bn(n, 40, 160, 7245)
    col = rgb((0.5, 0.54, 0.58), n) * (0.85 + 0.28 * val)[..., None]
    col = mix(col, rgb((0.69, 0.74, 0.79), n), 0.5 * frost)
    col = mix(col, rgb((0.33, 0.38, 0.43), n), np.clip(0.55 * print_ + 0.7 * claw, 0, 1))
    col = mix(col, rgb((0.12, 0.17, 0.2), n), 0.9 * joint)
    return dict(albedo=col, height=h, smooth=np.full((n, n), 0.26), dust=frost * 0.15, ao=E.cavity_ao(h, 5, 0.008))


SETS = {"RoseShelf": rose_shelf, "SageFrost": sage_frost, "KilnSnow": kiln_snow, "RingStone": ring_stone, "BlackIce": black_ice,
        "LockIce": lock_ice, "LockSlush": lock_slush, "MeltGravel": melt_gravel, "NightSnow": night_snow, "StairStone": stair_stone,
        "IronSilt": iron_silt, "LakeShingle": lake_shingle, "WardenIce": warden_ice, "RoadAsh": road_ash, "RoadCobble": road_cobble,
        "RoadRime": road_rime, "RoadLamp": road_lamp, "RoadWarden": road_warden,
        "RoadGale": road_gale, "RoadSilt": road_silt, "RoadStair": road_stair, "KilnAsh": kiln_ash}


def main():
    C.reset_scene()
    args = C.cli_args()
    out = args.get("preview") or os.path.join(C.REPO, "ArtSource", "Previews", "C3F8d", "Tiling")
    os.makedirs(out, exist_ok=True)
    K.run_materials(CONT, SETS, out, size=int(args.get("size", 1024)), only=args.get("only"),
                    render=not args.get("norender"), world=(0.03, 0.035, 0.045))


if __name__ == "__main__":
    main()
