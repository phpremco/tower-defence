"""Northern Crown look kit 3: the landmarks of levels 11 to 20 and their signature props. Format and helpers from
build_env_north_marks.py, materials from north_styles3.py.

Landmarks (5 to 6.5 units across, scale 1, pivot on the ground, front on -y):
- Landmark_PageStone (C3_11 Gale Shelf): a rock the wind has split into leaves and blown open like a book.
- Landmark_RoostTree (C3_12 Flockfall Basin): crooked trunks with drooping shelves, the flock's sacs hanging under them.
- Landmark_SplitKiln (C3_13 Kiln Cracks): a snow-capped mound the heat has split into wedges, its heart open.
- Landmark_BrokenRing (C3_14): a standing ring of old dressed stones, a third of it fallen.
- Landmark_IceJam (C3_15 Black Ice Narrows): plates of black ice shoved up round a company crawler they have crushed.
- Landmark_LockTerraces (C3_16 Meltwater Locks): three stone basins, each spilling into the next, half thawed.
- Landmark_NightWatcher (C3_17 Long Night): hooded stones, and pale eyes in the hoods.
- Landmark_CrownStair (C3_18): worn terraces of ivory stone climbing to a crown of horns.
- Landmark_ThreeGates (C3_19): three great tusks grown together at the top; every gap between them is a gate.
- Landmark_SealLid (C3_20 Warden's Lake): a carved stone lid of the seal, tilted up out of the lake ice, split.

Props: Decor_ShelfLeaf, Decor_GaleVane (11), Flora_RoostPod, Decor_RoostStack (12), Decor_EmberRift, Decor_ScorchStone (13),
Decor_RingStone (14), Decor_BlackFloe (15), Decor_MeltBowl, Flora_DripReed (16), Decor_EyeStone, Decor_RoadLantern (17),
Decor_CrownHorn (18), Decor_WarStake (19), Decor_LakeFang (20).

Run: blender --background --factory-startup --python Tools/Blender/build_env_north_marks3.py -- --preview <dir>
     [--part decor|landmarks|all] [--only Landmark_PageStone] [--norender] [--turn]
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import build_env_north_marks as N  # noqa: E402
import common as C  # noqa: E402
import crystal_growth as G49  # noqa: E402
import env_kit as E  # noqa: E402
import ice_kit as I  # noqa: E402
import north_styles2 as T  # noqa: E402
import north_styles3 as T3  # noqa: E402
import s5_kit as S  # noqa: E402
from build_env_north_marks import drift, icicles, plate_deform, rubble, wave_ice  # noqa: E402
from build_env_north_marks2 import hazard_box, polar  # noqa: E402

rz, rx, ry = N.rz, S.rx, S.ry
Z = Vector((0, 0, 1))


def mound(b, radii, style, seed, planes=18, depth=0.24, yaw=0.0, at=(0, 0, -0.05)):
    b.ellipsoid("Mound", Vector(at), radii, rz(yaw), style=style, segments=(32, 12), deform=C.chiselled(planes, seed, depth, squash=(0.6, 1.0)))


# ------------------------------------------------------------------------------------------------ 11: Gale Shelf

def page(b, root, angle, length, width, thick, curl, seed, yaw=0.0, snow=0.9):
    """One leaf of rock: rises from `root` at `angle` (degrees over the ground, towards +x) and bends over with the wind."""
    rng = np.random.default_rng(seed)
    torn = rng.uniform(0, 1, 9)
    rot = rz(yaw)
    steps = 14

    def mid(t):
        # The angle falls off along the leaf: that is the curl.
        x = z = 0.0
        whole = int(t * steps)
        for i in range(min(steps, whole + 1)):
            f = min(1.0, t * steps - i)
            a = math.radians(angle - curl * (i / steps) ** 1.4)
            x += math.cos(a) * length / steps * f
            z += math.sin(a) * length / steps * f
        a = math.radians(angle - curl * t ** 1.4)
        return Vector((x, 0, z)), Vector((-math.sin(a), 0, math.cos(a)))

    def surf(u, v, side):
        end = 1.0 - 0.22 * float(np.interp(v * 8, range(9), torn))
        c, nrm = mid(u * end)
        w = width * (0.72 + 0.4 * math.sin(math.pi * min(1, u * 0.9 + 0.1))) * (1 - 0.25 * u ** 3)
        th = thick * (1 - 0.65 * u) * (0.35 + 0.65 * math.sin(math.pi * min(1, max(0, v))) ** 0.4)
        return Vector(root) + rot @ (c + Vector((0, (v - 0.5) * w, 0)) + nrm * th * side)
    b.slab("Page", lambda u, v: surf(u, v, 1), lambda u, v: surf(u, v, -1), 30, 12, style=T3.bedded(T3.ROSE, seed, snow, beds=15, thr=0.55, foot=0.3))
    return lambda u, v=0.5: surf(u, v, -1)


def page_stone():
    b = C.PartBuilder()
    rng = np.random.default_rng(11001)
    mound(b, (1.9, 1.15, 0.6), T3.bedded(T3.ROSE, 11002, 0.5, beds=14), 11002, yaw=6, at=(-0.7, 0.1, -0.05))
    # The spine: what is left of the boulder, on the weather side.
    for i, (x, y, r, h) in enumerate(((-1.75, 0.1, 0.62, 2.0), (-1.3, 0.35, 0.6, 2.5), (-1.45, -0.45, 0.5, 1.5))):
        b.ellipsoid("Spine", Vector((x, y, h * 0.42)), (r, r * 0.85, h * 0.6), rz(15 * i) @ ry(8), style=T3.bedded(T3.ROSE, 11010 + i, 0.8, beds=12),
                    segments=(22, 18), deform=C.chiselled(13, 11010 + i, 0.25))
    rows = ((84, 3.7, 1.5, 62), (70, 4.0, 1.75, 66), (55, 3.9, 1.6, 58), (40, 3.6, 1.8, 46), (25, 3.1, 1.6, 30), (11, 2.5, 1.45, 12))
    for i, (angle, ln, w, curl) in enumerate(rows):
        under = page(b, (-1.25 + 0.06 * i, 0.12 - 0.05 * i, 0.65 - 0.09 * i), angle, ln, w, 0.17, curl, 11030 + i, yaw=(-4, 3, -2, 5, -5, 2)[i])
        if i in (1, 2, 3):
            icicles(b, rng, [under(0.88, v) for v in (0.22, 0.42, 0.66, 0.82)], (0.25, 0.6), 0.05, 11060 + 8 * i)
    for i, (x, y, yaw) in enumerate(((1.6, -0.95, 20), (2.45, 0.35, -35), (0.5, 1.05, 50))):
        S.slab(b, "FallenLeaf", (x, y, 0.1), (0.5, 0.34, 0.1), rz(yaw) @ rx(14), T3.bedded(T3.ROSE, 11090 + i, 0.7), 11090 + i, planes=11, depth=0.3, segments=(18, 8))
    drift(b, 0.9, -0.5, 1.1, 0.45, 0.28, 8, 11100)
    return b


# ------------------------------------------------------------------------------------------------ 12: Flockfall Basin

def shelf_style(seed, c, r):
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        d = np.hypot(p[:, 0] - c.x, p[:, 1] - c.y) / r
        a = np.arctan2(p[:, 1] - c.y, p[:, 0] - c.x)
        ring = 0.5 + 0.5 * np.sin(d * 22 + 1.5 * N.vn(p, 3, seed))
        col = C.lerp3(np.array((0.24, 0.26, 0.2)), np.array((0.47, 0.5, 0.34)), ring * 0.8) * (0.9 + 0.2 * N.vn(p, 5, seed + 1))[:, None]
        col = C.lerp3(col, np.array((0.68, 0.64, 0.42)), N.ss(0.82, 1.0, d) * 0.8)
        under = N.ss(0.0, -0.5, n[:, 2])
        col = C.lerp3(col, np.array((0.13, 0.115, 0.09)), under * 0.85)
        # Droppings run down from the middle in pale streaks.
        run = N.ss(0.15, 0.5, np.sin(a * 11 + 2 * N.vn(p, 2, seed + 2)) + 0.6 * N.vn(p, 4, seed + 3) - 0.4 * d) * N.ss(0.1, 0.5, n[:, 2])
        col = C.lerp3(col, np.array((0.8, 0.8, 0.74)), run * 0.85)
        T.put(s, idx, col, 0.0, 0.02 * ring * (1 - under) + 0.01 * run, 0.8, E.FAM_MEMBRANE, d)
    return style


def roost_shelf(b, rng, c, r, tip_deg, seed, sacs):
    """A drooping shelf: thick at the trunk, its rim torn and hanging, droppings down it, sacs underneath."""
    ph = rng.uniform(0, 6.28, 3)
    rot = rz(rng.uniform(0, 360)) @ rx(tip_deg)

    def surf(u, v, over):
        a = 2 * math.pi * u
        k = 1 + 0.16 * math.sin(2 * a + ph[0]) + 0.13 * math.sin(3 * a + ph[1]) + 0.07 * math.sin(7 * a + ph[2])
        rr = r * k * v
        z = 0.34 * r * max(0.0, 1 - v) ** 1.3 - 0.36 * r * v ** 3.2 * (1 + 0.3 * math.sin(5 * a + ph[1]))
        if not over:
            z -= 0.12 * r * (1 - v ** 4) + 0.02
        return c + rot @ Vector((math.cos(a) * rr, math.sin(a) * rr, z))
    b.slab("Shelf", lambda u, v: surf(u, v, True), lambda u, v: surf(u, v, False), 36, 12, style=shelf_style(seed, c, r))
    for k in range(sacs):
        a = (k + rng.uniform(0.2, 0.8)) / sacs
        q = surf(a, 0.66, False)
        ln = rng.uniform(0.42, 0.66) * min(1.0, r)
        b.tube("SacStalk", [q + Z * 0.1, q - Z * 0.14], [0.075 * min(1, r), 0.06 * min(1, r)], sides=6, samples=2, style=T3.horn_bone(seed + 60 + k, rime=0.0))
        b.ellipsoid("Sac", q - Z * (0.06 + ln * 0.95), (0.42 * ln, 0.36 * ln, ln), rx(rng.uniform(-6, 6)), style=T3.sac_skin(seed + 80 + k),
                    segments=(12, 14), deform=lambda v: Vector((v.x * (0.75 - 0.35 * v.z), v.y * (0.75 - 0.35 * v.z), v.z)))


def stack(b, x, y, r, h, seed):
    """Droppings of a hundred winters, built up to a lumpy cone."""
    rng = np.random.default_rng(seed)
    ph = rng.uniform(0, 6.28, 4)

    def deform(v):
        a = math.atan2(v.y, v.x)
        k = max(0.0, 1 - max(0.0, v.z)) ** 0.7 * (1 + 0.16 * math.sin(3 * a + ph[0]) + 0.1 * math.sin(7 * a + ph[1] + 5 * v.z)) + 0.06
        rr = math.hypot(v.x, v.y) + 1e-6
        step = 0.06 * math.sin(v.z * 16 + ph[2])
        if rr < 1e-4:
            return Vector((0, 0, v.z if v.z > 0 else v.z * 0.15))
        return Vector((v.x / rr * (k + step), v.y / rr * (k + step), v.z if v.z > 0 else v.z * 0.15))

    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        lay = 0.5 + 0.5 * np.sin(p[:, 2] / h * 26 + 2 * N.vn(p, 4, seed))
        col = C.lerp3(np.array((0.4, 0.39, 0.31)), np.array((0.78, 0.78, 0.72)), np.clip(lay * 0.7 + 0.3 * N.ss(0.2, 0.8, n[:, 2]), 0, 1))
        col = C.lerp3(col, np.array((0.28, 0.33, 0.2)), 0.6 * N.ss(0.2, 0.6, N.vn(p, 5, seed + 1)))
        T.put(s, idx, col, 0.0, 0.014 * lay, 0.9, E.FAM_ROCK, p[:, 2])
    b.ellipsoid("Stack", Vector((x, y, -0.03)), (r, r * 0.9, h), style=style, segments=(24, 18), deform=deform)


def roost_tree():
    b = C.PartBuilder()
    rng = np.random.default_rng(12001)
    mound(b, (1.9, 1.35, 0.5), T3.bedded(T3.SAGE, 12002, 0.35), 12002)
    trunks = (((0.0, 0.2, -0.2), (-0.35, 0.3, 1.3), (0.15, 0.2, 2.7), (-0.1, 0.25, 4.1), 0.46), ((1.3, -0.2, -0.2), (1.75, -0.25, 0.9), (1.5, -0.15, 1.9), (1.9, -0.15, 2.75), 0.34),
              ((-1.45, -0.1, -0.2), (-1.8, -0.2, 0.7), (-1.65, -0.05, 1.4), (-2.0, -0.1, 2.0), 0.3))
    shelves = (((0.0, 0.25, 3.95), 1.35, -10, 6), ((-0.28, 0.28, 2.45), 1.1, 9, 4), ((1.86, -0.15, 2.65), 1.05, -12, 5), ((-1.95, -0.1, 1.95), 0.92, 10, 4))
    for i, (p0, p1, p2, p3, r) in enumerate(trunks):
        pts = [Vector(p) for p in (p0, p1, p2, p3)]
        b.tube("Trunk", pts, [r * 1.35, r * 0.8, r * 0.62, r * 0.5], sides=9, samples=7, style=T3.bedded(T3.SAGE, 12020 + i, 0.0, beds=22, tilt=(0.4, 0.3), foot=0.0))
        for k in range(4):
            d = polar(90 * k + 35 * i + 20)
            b.tube("RootToe", [pts[0] + Z * 0.55, pts[0] + d * r * 1.5 + Z * 0.3, pts[0] + d * r * 2.7 + Z * 0.02], [r * 0.5, r * 0.34, 0.03], sides=7, samples=4,
                   style=T3.bedded(T3.SAGE, 12030 + 5 * i + k, 0.2, beds=20))
    for i, (c, r, tip, sacs) in enumerate(shelves):
        roost_shelf(b, rng, Vector(c), r, tip, 12050 + 30 * i, sacs)
    # Broken spikes stand up through the crown: the perches.
    for i, (x, y, z, lean, h) in enumerate(((-0.1, 0.25, 4.1, -0.3, 0.85), (0.15, 0.2, 4.0, 0.5, 0.6), (1.9, -0.15, 2.7, 0.35, 0.6))):
        b.shard("Perch", Vector((x, y, z)), Vector((lean, 0, 1)), 0.13, h, sides=5, flute=0.2, style=T3.horn_bone(12200 + i, rime=0.3))
    for i, (x, y, r, h) in enumerate(((0.75, -0.85, 0.42, 0.55), (-0.75, -0.75, 0.34, 0.4))):
        stack(b, x, y, r, h, 12210 + i)
    return b


# ------------------------------------------------------------------------------------------------ 13: Kiln Cracks

def split_kiln():
    b = C.PartBuilder()
    rng = np.random.default_rng(13001)
    mound(b, (2.5, 1.75, 0.34), T3.char_rock(13002, 0.8, 0.25, inner=(0, 0, 0.3)), 13002, planes=24)
    b.ellipsoid("Heart", Vector((0, 0.05, 0.5)), (0.85, 0.65, 1.25), style=T3.ember_core(13003, 0.0, 1.9), segments=(26, 22), deform=C.chiselled(16, 13003, 0.3))
    # Wedges of the old dome, thrown outward: steep and dark outside, cracked with heat inside.
    for i, (deg, h, r, lean) in enumerate(((-158, 2.5, 0.8, 17), (-112, 1.45, 0.62, 25), (-38, 1.7, 0.66, 24), (14, 3.0, 0.82, 15), (66, 3.5, 0.85, 12), (124, 3.9, 0.95, 11))):
        d = polar(deg)
        d.y *= 0.8
        f = C.chiselled(12, 13010 + i, 0.28)

        def deform(v, f=f):
            v = f(v)
            t = (v.z + 1) / 2
            # Wedge: hollow towards the heart, a hooked point above.
            return Vector((v.x * (1.05 - 0.75 * max(0, t) ** 1.5) + 0.28 * t * t - 0.18 * math.sin(math.pi * t), v.y * (1.15 - 0.75 * t), v.z))
        b.ellipsoid("Wedge", d * 1.35 + Z * h * 0.44, (r * 0.62, r * 1.05, h * 0.56), rz(deg) @ ry(lean), style=T3.char_rock(13010 + i, 1.0, 1.0, inner=(0, 0.05, 0.6)),
                    segments=(20, 22), deform=deform)
        b.shard("Spall", d * 1.95 + polar(deg + 80, 0.35), d * 0.6 + Z, 0.26, h * 0.42, sides=5, flute=0.2, style=T3.char_rock(13030 + i, 0.2, 0.9))
    # Where heat met snow the melt has frozen again in curtains on the outer flanks.
    for i, (deg, r, h) in enumerate(((-135, 1.85, 1.1), (-10, 1.95, 1.3), (150, 1.95, 1.4))):
        q = polar(deg, r)
        q.y *= 0.8
        for k in range(3):
            o = q + polar(deg + 90, 0.2 * (k - 1))
            b.tube("Curtain", [o - polar(deg, 0.3) + Z * h * (1 - 0.15 * k), o + Z * h * 0.5, o + polar(deg, 0.12) - Z * 0.05], [0.08, 0.13, 0.22], sides=7, samples=4,
                   style=wave_ice(13050 + 3 * i + k, glow=0.0, white=0.6))
    rubble(b, rng, 7, 2.0, 2.8, 13080, lambda s: T3.char_rock(s, 0.0, 0.8), 0.75, (0.12, 0.24))
    return b


# ------------------------------------------------------------------------------------------------ 14: Broken Ring

def ring_block(b, c, rot, size, seed, snow=0.6):
    b.ellipsoid("Block", c, size, rot, style=T3.carved(T3.GOLD, seed, snow, glyph=3.2), segments=(20, 14), deform=E.boxy(seed, 0.2, 5, 0.22))


def broken_ring():
    b = C.PartBuilder()
    rng = np.random.default_rng(14001)
    rr, cz, yaw = 2.15, 1.75, 14
    rot = rz(yaw)
    mound(b, (2.5, 0.95, 0.42), T3.bedded(T3.GOLD, 14002, 0.7, beds=12), 14002, yaw=yaw)
    n = 15
    for i in range(n):
        a = 360.0 / n * i - 90
        if 28 < a < 95:
            continue        # the fallen third
        q = Vector((math.cos(math.radians(a)) * rr, 0, cz + math.sin(math.radians(a)) * rr))
        wide = rng.uniform(0.94, 1.1)
        ring_block(b, rot @ q + Vector((0, rng.uniform(-0.05, 0.05), 0)), rot @ ry(90 - a + rng.uniform(-4, 4)), (0.5, 0.36 * wide, 0.45 * wide), 14010 + i)
    for i, (x, y, z, yw, rl, k) in enumerate(((1.75, -1.0, 0.28, 30, 12, 1.0), (2.75, -0.35, 0.22, -25, -20, 0.95), (0.55, -1.15, 0.12, 70, 25, 0.8))):
        ring_block(b, Vector((x, y, z)), rz(yw) @ rx(rl), (0.5 * k, 0.36 * k, 0.44 * k), 14040 + i, 0.9)
    # Ice has grown on the stumps at the break like a scar.
    for i, (a, ln) in enumerate(((27, 0.8), (102, 0.95), (110, 0.6))):
        q = rot @ Vector((math.cos(math.radians(a)) * rr, 0, cz + math.sin(math.radians(a)) * rr))
        b.shard("Scar", q, Vector((0.5 if a > 50 else 0.0, 0, 1 if a < 50 else 0.35)), 0.2, ln, sides=5, flute=0.2, style=wave_ice(14060 + i, glow=0.0))
    icicles(b, rng, [rot @ Vector((x, 0.0, cz + math.sqrt(rr * rr - x * x) - 0.42)) for x in (-1.15, -0.9, -0.6, -0.3, -0.1)], (0.3, 0.8), 0.06, 14070)
    for i, (x, y, h) in enumerate(((-2.75, 0.5, 1.5), (-2.35, -0.95, 0.95), (2.6, 0.95, 1.2))):
        b.ellipsoid("Stela", Vector((x, y, h * 0.42)), (0.3, 0.22, h * 0.6), rz(20 * i) @ ry((-8, 10, 7)[i]), style=T3.carved(T3.GOLD, 14080 + i, 0.6, glyph=2.4), segments=(16, 14),
                    deform=E.boxy(14080 + i, 0.28, 6, 0.3))
    drift(b, -1.2, -0.75, 1.1, 0.45, 0.3, 12, 14090)
    return b


# ------------------------------------------------------------------------------------------------ 15: Black Ice Narrows

def ice_plate(b, x, y, z, yaw, tip, r, th, seed, tone=0, roll=0.0, glow=0.0):
    b.ellipsoid("Plate", Vector((x, y, z)), (r, r * 0.82, th), rz(yaw) @ rx(tip) @ ry(roll), style=T3.slab_ice(seed, tone, glow=glow), segments=(30, 10), deform=plate_deform(seed))


def track_style(seed):
    def style(s, idx, part):
        p = s.p[idx]
        q = C.local_points(part, p)
        lug = N.ss(-0.1, 0.3, np.sin(np.arctan2(q[:, 2], q[:, 0] * 0.4) * 22))
        col = C.lerp3(np.array((0.06, 0.06, 0.07)), np.array((0.24, 0.235, 0.24)), lug)
        col = C.lerp3(col, np.array((0.32, 0.15, 0.07)), 0.5 * N.ss(0.1, 0.6, N.vn(p, 4, seed)))
        T.put(s, idx, col, 0.0, 0.03 * lug, 0.7, E.FAM_CERAMIC, q[:, 0])
    return style


def ice_jam():
    b = C.PartBuilder()
    rng = np.random.default_rng(15001)
    mound(b, (2.5, 1.2, 0.42), T3.slab_ice(15002, 0), 15002, planes=20, yaw=-5)
    for i, (x, y, z, yaw, tip, r, roll) in enumerate((
            (-1.75, 0.45, 1.05, 18, -66, 1.45, 12), (-0.85, 0.75, 1.65, -8, -74, 1.75, -14), (0.35, 0.85, 1.75, 10, -70, 1.6, 22), (1.45, 0.6, 1.2, -20, -62, 1.45, -10),
            (-1.9, -0.35, 0.5, 30, -40, 1.0, 0), (2.05, -0.2, 0.6, -35, -44, 1.05, 8), (0.95, -0.75, 0.35, 12, -28, 0.95, -6), (-0.95, -0.85, 0.28, -14, -24, 0.85, 5))):
        ice_plate(b, x, y, z, yaw, tip, r, 0.15, 15010 + i, 0, roll)
    # The crawler: cab up, stern gone under. Orange paint, one dead headlamp.
    rot = rz(-30) @ ry(17) @ rx(6)
    c = Vector((0.05, -0.5, 1.05))
    b.ellipsoid("Hull", c, (1.3, 0.55, 0.36), rot, style=T.company_style(15040, (0.72, 0.36, 0.09), frosted=0.4), segments=(26, 16), deform=E.boxy(15040, 0.22, 4, 0.12))
    b.ellipsoid("Cab", c + rot @ Vector((-0.62, 0, 0.55)), (0.44, 0.5, 0.36), rot, style=T.company_style(15041, (0.62, 0.64, 0.66), frosted=0.5), segments=(20, 14), deform=E.boxy(15041, 0.25, 3, 0.1))
    b.ellipsoid("Glass", c + rot @ Vector((-0.74, 0, 0.62)), (0.38, 0.56, 0.15), rot, style=T3.plain((0.05, 0.07, 0.09), 0.4, E.FAM_CERAMIC), segments=(16, 10), deform=E.boxy(15042, 0.25, 0))
    b.ellipsoid("Band", c + rot @ Vector((0.35, 0, 0)), (0.16, 0.55, 0.45), rot, style=T.company_style(15043, stripe=True, frosted=0.2), segments=(16, 14), deform=E.boxy(15043, 0.22, 0))
    for side in (-1, 1):
        b.ellipsoid("Track", c + rot @ Vector((0.0, side * 0.6, -0.3)), (1.08, 0.17, 0.3), rot, style=track_style(15044 + side), segments=(30, 12), deform=E.boxy(15044 + side, 0.4, 0))
    b.ellipsoid("Lamp", c + rot @ Vector((-1.14, -0.28, 0.1)), (0.1, 0.1, 0.1), rot, style=T3.plain((0.55, 0.55, 0.5), 0.4, E.FAM_CERAMIC), segments=(10, 8))
    b.tube("Mast", [c + rot @ Vector((-0.2, 0.25, 0.7)), c + rot @ Vector((-0.15, 0.3, 1.25)), c + rot @ Vector((0.1, 0.3, 1.7))], [0.05, 0.04, 0.03], sides=6, samples=3, style=T.company_style(15047, (0.3, 0.3, 0.32)))
    icicles(b, rng, [c + rot @ Vector((x, -0.5, -0.1)) for x in (-0.9, -0.65, -0.35)], (0.25, 0.55), 0.05, 15050)
    for i, (x, y, h, lean) in enumerate(((-2.45, 0.1, 0.95, -0.4), (2.6, 0.45, 1.1, 0.45), (1.8, -0.95, 0.6, 0.3))):
        b.shard("Spur", Vector((x, y, -0.05)), Vector((lean, -0.1, 1)), 0.24, h, sides=5, flute=0.2, twist=0.3, style=T3.slab_ice(15060 + i, 0))
    return b


# ------------------------------------------------------------------------------------------------ 16: Meltwater Locks

def tufa_style(seed, relief=1.0):
    base = T3.bedded(T3.TUFA, seed, 0.25, beds=16, tilt=(0.0, 0.0), foot=0.2)

    def style(s, idx, part):
        base(s, idx, part)
        p, n = s.p[idx], s.n[idx]
        drape = N.vn(p * np.array((1, 1, 0.12)), 7, seed + 20)
        wall = N.ss(0.6, 0.2, np.abs(n[:, 2]))
        s.albedo[idx] = C.lerp3(s.albedo[idx], np.array((0.16, 0.36, 0.36)), wall * N.ss(0.0, 0.5, -drape) * 0.6)
        s.disp[idx] = (s.disp[idx] + 0.03 * drape * wall) * relief
    return style


def basin(b, c, r, depth, seed, squash=0.85, spill=-90.0, relief=1.0):
    """A stone bowl the dripping water has built: scalloped lip, drapery under it, turquoise water standing in it. The
    lip is lowest at `spill` (degrees)."""
    rng = np.random.default_rng(seed)
    ph = rng.uniform(0, 6.28, 3)
    m = min(1.0, r)                                  # lip and water level of a small bowl shrink with it

    def edge(a):
        return r * (1 + 0.07 * math.sin(3 * a + ph[0]) + 0.05 * math.sin(5 * a + ph[1]))

    def low(a):
        return math.exp(-((math.degrees(a) - spill + 180) % 360 - 180) ** 2 / 400.0)

    def surf(u, v, over):
        a = 2 * math.pi * u - math.pi
        e = edge(a)
        scallop = 0.05 * m * abs(math.sin(9 * a + ph[2]))
        if v < 0.6:
            k = v / 0.6                              # the outer flank, foot to lip: undercut, draped
            rr = e * (0.62 + 0.42 * k ** 0.7) + scallop * math.sin(math.pi * k)
            z = -depth + depth * k
        else:
            k = (v - 0.6) / 0.4                      # over the lip into the bowl
            rr, z = e * (1.04 - 0.2 * k), -0.18 * m * k
        z += 0.1 * m * (1 - low(a)) * max(0.0, 1 - abs(v - 0.6) * 4)
        p = Vector((math.cos(a) * rr, math.sin(a) * rr * squash, z))
        if not over:                                 # a solid wall: thin ones tear in the remesh
            rr = e * (0.5 + 0.3 * v)
            p = Vector((math.cos(a) * rr, math.sin(a) * rr * squash, -depth + (depth - 0.26 * m) * v))
        return c + p
    b.slab("Bowl", lambda u, v: surf(u, v, True), lambda u, v: surf(u, v, False), 54, 18, style=tufa_style(seed, relief))
    b.ellipsoid("Core", c + Vector((0, 0, -(depth + 0.2 * m) / 2)), (r * 0.78, r * 0.78 * squash, (depth - 0.2 * m) / 2), style=tufa_style(seed + 1, relief), segments=(24, 12))
    b.ellipsoid("Water", c + Vector((0, 0, -0.1 * m)), (r * 0.96, r * 0.96 * squash, 0.07 * m), style=T3.melt_water(seed + 2), segments=(36, 8))


def fall(b, a, c, width, seed, strands=4):
    """Water frozen on its way from one lip to the next bowl."""
    a, c = Vector(a), Vector(c)
    side = (c - a).cross(Z).normalized()
    for k in range(strands):
        o = side * width * (k / max(1, strands - 1) - 0.5)
        top, end = a + o * 0.8, c + o * 1.2
        mid = top.lerp(end, 0.4) + (c - a).normalized() * 0.1 + Z * 0.16
        w = min(1.0, width / 0.5)
        b.tube("Fall", [top, mid, end], [0.1 * w, 0.12 * w, 0.17 * w], sides=7, samples=5, style=wave_ice(seed + k, glow=0.12, white=0.55))


def lock_terraces():
    b = C.PartBuilder()
    rng = np.random.default_rng(16001)
    mound(b, (2.7, 1.55, 0.4), T3.bedded(T3.TUFA, 16002, 0.5), 16002)
    cs = (Vector((-1.25, 0.65, 2.15)), Vector((0.35, 0.15, 1.25)), Vector((1.75, -0.55, 0.6)))
    basin(b, cs[0], 1.05, 2.3, 16010, spill=-20)
    basin(b, cs[1], 1.2, 1.4, 16020, spill=-28)
    basin(b, cs[2], 1.15, 0.75, 16030, spill=-80)
    fall(b, cs[0] + Vector((0.95, -0.28, -0.06)), cs[1] + Vector((-0.62, 0.0, -0.06)), 0.5, 16040)
    fall(b, cs[1] + Vector((1.05, -0.42, -0.06)), cs[2] + Vector((-0.55, 0.05, -0.06)), 0.55, 16050)
    fall(b, cs[2] + Vector((0.1, -0.95, -0.06)), (1.9, -1.75, 0.0), 0.6, 16060)
    # The spring: a chimney of the same stone, its mouth open, ice down one side.
    b.tube("Spring", [Vector((-2.0, 1.0, 0.0)), Vector((-2.1, 1.05, 1.6)), Vector((-1.85, 0.95, 2.9)), Vector((-1.5, 0.85, 3.6))], [0.6, 0.42, 0.34, 0.24], sides=10, samples=7, style=tufa_style(16070))
    b.ellipsoid("Mouth", Vector((-1.43, 0.8, 3.68)), (0.27, 0.23, 0.13), ry(30), style=T3.melt_water(16071, 0.35), segments=(14, 8))
    fall(b, (-1.42, 0.7, 3.6), cs[0] + Vector((0.0, -0.1, -0.05)), 0.26, 16075, 3)
    icicles(b, rng, [cs[0] + Vector((math.cos(a) * 0.98, math.sin(a) * 0.82, -0.12)) for a in np.linspace(-2.5, -0.9, 6)], (0.3, 0.8), 0.055, 16080)
    icicles(b, rng, [cs[1] + Vector((math.cos(a) * 1.12, math.sin(a) * 0.95, -0.12)) for a in np.linspace(-2.4, -1.1, 5)], (0.25, 0.6), 0.05, 16090)
    for i, (x, y, z, yaw) in enumerate(((-0.75, -1.05, 0.16, 20), (-1.6, -0.75, 0.2, -30), (0.45, -1.5, 0.1, 60))):
        ice_plate(b, x, y, z, yaw, -32, 0.5, 0.1, 16100 + i, 1)
    return b


# ------------------------------------------------------------------------------------------------ 17: Long Night

def hooded(b, rng, x, y, h, r, yaw, seed, eyes):
    """A stone that stands like something in a hood: a bent back, an open cowl, dark inside, and eyes."""
    rot = rz(yaw)
    base = Vector((x, y, -0.1))
    teeth = rng.uniform(0, 1, 14)

    def axis(t):
        # Leans forward (-y) at the top: the hood hangs over.
        return Vector((0.06 * h * math.sin(2.2 * t), -0.34 * h * t ** 2.6 + 0.12 * h * math.sin(math.pi * t), h * (t - 0.1 * t ** 3)))

    def surf(u, v, over):
        a = math.radians(-48 + 276 * u)             # open towards -y
        prof = (1.0 - 0.35 * v + 0.42 * math.exp(-((v - 0.72) / 0.16) ** 2)) * (1 - float(N.ss(0.84, 1.02, v)) * 0.93)
        edge = min(u, 1 - u)
        torn = 1 + 0.18 * (teeth[int(v * 12.9)] - 0.5) * (edge < 0.08)
        k = r * prof * torn * (1.0 if over else 0.76)
        flare = 1.0 + 0.25 * float(N.ss(0.12, 0.0, edge)) * (v > 0.35)
        p = axis(v) + Vector((math.cos(a) * k * 0.92, math.sin(a) * k * 0.85 * flare, 0 if over else -0.06 * h * v))
        return base + rot @ p
    b.slab("Cowl", lambda u, v: surf(u, v, True), lambda u, v: surf(u, v, False), 40, 30, style=T3.bedded(T3.NIGHT, seed, 0.95, beds=16, tilt=(0.1, 0.5), thr=0.4, foot=0.5))
    # The hood runs out in a tip the wind has bent over.
    b.tube("HoodTip", [base + rot @ axis(0.84), base + rot @ (axis(0.98) + Vector((0.03 * h, 0.02 * h, 0.03 * h))), base + rot @ (axis(0.98) + Vector((0.14 * h, 0.03 * h, 0.09 * h))),
                       base + rot @ (axis(0.98) + Vector((0.24 * h, 0.03 * h, 0.07 * h)))], [r * 0.66, r * 0.42, r * 0.2, 0.01], sides=10, samples=6,
           style=T3.bedded(T3.NIGHT, seed + 1, 0.95, beds=16, tilt=(0.1, 0.5), thr=0.4, foot=0.0))
    c = base + rot @ (axis(0.6) + Vector((0, 0.02 * r, 0)))
    dark = T3.plain((0.03, 0.032, 0.07), 0.9)
    b.ellipsoid("Dark", c, (r * 0.8, r * 0.64, h * 0.22), rot, style=dark, segments=(20, 16))
    b.ellipsoid("DarkFoot", base + rot @ (axis(0.25) + Vector((0, 0.1 * r, 0))), (r * 0.82, r * 0.6, h * 0.24), rot, style=dark, segments=(18, 14))
    for ex, ez, er in eyes:
        depth = math.sqrt(max(0.05, 1 - (ex / 0.8) ** 2 - (ez / 0.22) ** 2)) * r * 0.64
        q = c + rot @ Vector((ex * r, -depth, ez * h))
        b.ellipsoid("Eye", q, (er * 1.5, er * 0.9, er), rot @ ry(18 if ex > 0 else -18), style=T3.plain((1.0, 0.95, 0.65), 0.5, E.FAM_CRYSTAL, emit=(1.0, 0.9, 0.5)), segments=(12, 8))


def night_watcher():
    b = C.PartBuilder()
    rng = np.random.default_rng(17001)
    mound(b, (2.2, 1.35, 0.42), T3.bedded(T3.NIGHT, 17002, 0.6), 17002)
    hooded(b, rng, 0.0, 0.35, 4.2, 0.95, 4, 17010, ((-0.32, 0.07, 0.1), (0.2, 0.1, 0.12), (0.42, -0.02, 0.07), (-0.08, -0.03, 0.075), (-0.42, -0.07, 0.055)))
    hooded(b, rng, -1.6, 0.05, 2.7, 0.66, -24, 17030, ((-0.25, 0.06, 0.085), (0.26, 0.04, 0.1), (0.02, -0.05, 0.06)))
    hooded(b, rng, 1.55, -0.2, 2.1, 0.56, 26, 17050, ((-0.22, 0.05, 0.08), (0.25, 0.07, 0.07)))
    # Long rime plumes blown off the hoods, all one way.
    for i, (x, y, z, ln) in enumerate(((0.35, -0.3, 3.85, 1.3), (0.75, 0.15, 3.1, 1.0), (-1.2, -0.1, 2.35, 0.7), (0.75, 0.5, 2.2, 0.8))):
        I.kite_blade(b, "Plume", [Vector((x - 0.15, y, z - 0.1)), Vector((x + ln * 0.5, y + 0.05, z + 0.12)), Vector((x + ln, y + 0.1, z + 0.02))], [0.16, 0.12, 0.01], [0.07, 0.05, 0.006],
                     (0, -0.2, -1), [None], N.rime_style(17070 + i, pale=0.75), samples=5)
    rubble(b, rng, 5, 1.9, 2.5, 17090, lambda s: T3.bedded(T3.NIGHT, s, 0.8), 0.7, (0.12, 0.22))
    return b


# ------------------------------------------------------------------------------------------------ 18: Crown Stair

def crown_stair():
    b = C.PartBuilder()
    rng = np.random.default_rng(18001)
    tiers = ((0.0, 0.1, 2.5, 1.6, 0.0, 0.5), (0.08, 0.3, 1.95, 1.28, 0.5, 0.5), (-0.05, 0.48, 1.42, 1.0, 1.0, 0.48), (0.05, 0.6, 0.95, 0.76, 1.48, 0.42))
    for i, (x, y, w, d, z, h) in enumerate(tiers):
        b.ellipsoid("Tier", Vector((x, y, z + h * 0.5 - 0.06)), (w, d, h * 0.56), rz((-2, 3, -4, 5)[i]), style=T3.carved(T3.IVORY, 18010 + i, 0.75, glyph=6 - i, metal=0.9),
                    segments=(44, 14), deform=E.boxy(18010 + i, 0.3, 9, 0.16))
    # The stair up the front, its treads worn hollow, a few gone.
    for k in range(10):
        if k in (4, 7):
            continue
        z = 0.12 + 0.18 * k
        y = -1.78 + 0.17 * k
        S.slab(b, "Step", (0.04 * math.sin(k * 2.1), y, z * 0.5), (0.52 - 0.015 * k, 0.2, z * 0.5 + 0.02), rz(rng.uniform(-3, 3)), T3.carved(T3.IVORY, 18030 + k, 0.45, glyph=0.5), 18030 + k,
               segments=(20, 10), deform=E.boxy(18030 + k, 0.22, 4, 0.14))
    # The crown: horns set in the top tier, leaning out, bronze at the points; two are stumps.
    for i, (deg, h) in enumerate(((-150, 1.2), (-105, 0.45), (-35, 1.0), (10, 1.75), (55, 2.2), (95, 2.45), (135, 2.15), (175, 0.6))):
        out = polar(deg)
        out.y *= 0.8
        o = Vector((0.05, 0.6, 1.75))
        pts = [o + out * 0.55 - Z * 0.1, o + out * 0.95 + Z * h * 0.4, o + out * 1.02 + Z * h * 0.78, o + out * 0.72 + Z * h * 1.05]
        whole = h > 0.8
        b.tube("Horn", pts if whole else pts[:3], [0.24, 0.2, 0.13, 0.015] if whole else [0.24, 0.2, 0.16], sides=8, samples=6,
               style=T3.horn_bone(18050 + i, (0.3, 0.24, 0.2), (0.76, 0.71, 0.6), tip=(0.5, 0.31, 0.11) if whole else None), cap=0.3)
    b.ellipsoid("Bowl", Vector((0.05, 0.6, 1.92)), (0.42, 0.36, 0.16), style=T3.bronze(18070), segments=(20, 10))
    for i, (x, y, yaw) in enumerate(((-1.75, -1.35, 25), (1.5, -1.55, -18), (2.45, -0.8, 50))):
        S.slab(b, "Fallen", (x, y, 0.14), (0.42, 0.26, 0.2), rz(yaw) @ rx(14), T3.carved(T3.IVORY, 18080 + i, 0.8, glyph=2), 18080 + i, segments=(16, 10), deform=E.boxy(18080 + i, 0.25, 6, 0.25))
    drift(b, -1.5, -1.25, 1.0, 0.5, 0.28, 14, 18090)
    drift(b, 1.55, -1.1, 0.95, 0.45, 0.26, -16, 18091)
    return b


# ------------------------------------------------------------------------------------------------ 19: Three Gates

def three_gates():
    b = C.PartBuilder()
    rng = np.random.default_rng(19001)
    top = Vector((0, 0.25, 3.55))
    tusk = dict(dark=(0.17, 0.06, 0.065), light=(0.6, 0.45, 0.38))
    for i, (deg, r) in enumerate(((-150, 2.45), (-30, 2.45), (90, 1.75))):
        out = polar(deg)
        foot = Vector((out.x * r, out.y * r * 0.85 + 0.25, -0.15))
        pts = [foot, foot + out * 0.28 + Z * 1.2, foot.lerp(top, 0.5) + out * 0.35 + Z * 0.85, top + out * 0.12, top - out * 0.75 + Z * 0.62]
        b.tube("Tusk", pts, [0.52, 0.44, 0.34, 0.25, 0.02], sides=10, samples=8, style=T3.horn_bone(19010 + i, **tusk, rings=15.0), cap=0.3)
        mound(b, (0.95, 0.75, 0.5), T3.bedded(T3.OXBLOOD, 19020 + i, 0.6), 19020 + i, planes=13, at=(foot.x, foot.y, -0.05))
        # Barbs on the outside, raked up: what the tusks grew against.
        crv = C.catmull_rom(pts, 8)
        for k, t in enumerate((0.2, 0.36, 0.52)):
            q = crv[int(t * (len(crv) - 1))]
            b.shard("Barb", q - out * 0.1, out * 0.8 + Z * 0.8, 0.15 - 0.02 * k, 0.75 - 0.1 * k, sides=6, flute=0.15, style=T3.horn_bone(19030 + 4 * i + k, **tusk))
        # Company shackle: a plate bolted round each front leg, hazard paint, proof that someone tried to pull it down.
        if i < 2:
            q, q2 = crv[int(0.24 * (len(crv) - 1))], crv[int(0.3 * (len(crv) - 1))]
            b.tube("Shackle", [q, q2], [0.5, 0.48], sides=12, samples=2, style=T.company_style(19050 + i, stripe=True, frosted=0.3), cap=0.05)
    b.ellipsoid("Knot", top - Z * 0.05, (0.46, 0.42, 0.42), style=T3.bedded(T3.OXBLOOD, 19060, 0.8), segments=(20, 14), deform=C.chiselled(13, 19060, 0.25))
    # What was left under it: a torn gate of the company's.
    hazard_box(b, Vector((0.35, 0.1, 0.3)), (0.7, 0.2, 0.5), rz(18) @ rx(-38), 0.1, 19070)
    S.slab(b, "Panel", (-0.75, -0.2, 0.22), (0.62, 0.42, 0.07), rz(-30) @ rx(24), T.company_style(19075, (0.62, 0.64, 0.66), frosted=0.5), 19075, segments=(20, 8), deform=E.boxy(19075, 0.2, 5, 0.2))
    for k, (x, y, ex, ey, ez) in enumerate(((-0.1, 0.2, -0.5, -0.1, 1.15), (0.7, 0.3, 1.15, 0.1, 0.9))):
        b.tube("Girder", [Vector((x, y, 0.0)), Vector(((x + ex) / 2, (y + ey) / 2, ez * 0.55)), Vector((ex, ey, ez))], [0.07] * 3, sides=4, samples=3, style=T.company_style(19080 + k, (0.5, 0.2, 0.1)), cap=0.2)
    icicles(b, rng, [top + polar(d, 0.28) - Z * 0.28 for d in (-120, -60, 10, 170)], (0.35, 0.8), 0.06, 19090)
    rubble(b, rng, 6, 2.2, 2.9, 19095, lambda s: T3.bedded(T3.OXBLOOD, s, 0.7), 0.75, (0.12, 0.24))
    return b


# ------------------------------------------------------------------------------------------------ 20: Warden's Lake

def lid_style(seed, c, inv, r):
    """The lid's face: rings cut round the middle, spokes between them, all worn; a cold jade light in the split."""
    dark, light, _, seam = (np.array(x) for x in T3.SHINGLE)
    inv = np.array(inv)

    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        q = (p - np.array(c)) @ inv.T
        d, a = np.hypot(q[:, 0], q[:, 1]) / r, np.arctan2(q[:, 1], q[:, 0])
        turn = a / (2 * math.pi)
        face = N.ss(0.4, 0.8, n @ inv[2])
        ring = np.zeros(len(idx))
        for k, w in ((0.3, 0.018), (0.52, 0.014), (0.6, 0.014), (0.86, 0.02)):
            ring = np.maximum(ring, 1 - N.ss(w, w * 1.8, np.abs(d - k)))
        cell = np.floor(turn * 36)
        ln = 0.1 + 0.12 * np.abs(np.sin(cell * 12.9898) * 43758.5 % 1.0)
        spoke = (1 - N.ss(0.16, 0.26, np.abs(turn * 36 - cell - 0.5))) * (np.abs(d - 0.73) < ln * 0.55)
        inner = (1 - N.ss(0.1, 0.18, np.abs((turn * 9) % 1 - 0.5))) * (np.abs(d - 0.41) < 0.07)
        cut = np.maximum.reduce([ring, spoke * 0.9, inner * 0.9]) * face * (0.45 + 0.55 * N.ss(0.4, -0.2, N.vn(p, 1.6, seed)))
        gold = 0.5 * N.ss(0.0, 0.5, N.vn(p, 2, seed + 1)) * face
        col = C.lerp3(dark, light, np.clip(0.55 + 0.5 * N.vn(p, 1.8, seed + 2), 0, 1)) * (0.92 + 0.12 * N.vn(p, 9, seed + 3))[:, None]
        col = C.lerp3(col, np.array((0.5, 0.41, 0.23)), gold)
        split = np.abs(q[:, 0] * 0.9 + q[:, 1] * 0.35 + 0.16 * r * N.vn(p, 1.4, seed + 4) - 0.12 * r) / r
        crack = 1 - N.ss(0.012, 0.035, split)
        hair = (1 - N.ss(0.0, 0.03, np.abs(N.vn(p, 2.2, seed + 5)))) * N.ss(0.0, 0.4, N.vn(p, 1.2, seed + 6))
        col = C.lerp3(col, seam, np.clip(cut + 0.7 * hair, 0, 1) * 0.9)
        rime = np.clip(N.ss(0.2, 0.7, N.vn(p, 2.4, seed + 7) + 0.4 * d - 0.15) * 0.55 + (1 - N.ss(0.05, 0.5, p[:, 2])) * 0.5, 0, 1) * (1 - crack)
        col = C.lerp3(col, N.RIME, rime * (1 - 0.5 * cut))
        col = C.lerp3(col, T3.JADE, crack)
        T.put(s, idx, col, T3.JADE[None, :] * (crack * (0.75 + 0.25 * N.vn(p, 5, seed + 8)))[:, None], -0.045 * cut - 0.06 * crack - 0.012 * hair, 0.78, E.FAM_ROCK, d)
    return style


def seal_lid():
    b = C.PartBuilder()
    rng = np.random.default_rng(20001)
    mound(b, (2.75, 1.5, 0.3), T3.slab_ice(20002, 2), 20002, planes=22)
    # Tilted: its far edge up, its near edge still under the ice, the face towards the camera.
    r = 2.3
    c, rot = Vector((0.0, 0.35, 1.25)), rz(-9) @ rx(43)
    ph = rng.uniform(0, 6.28, 2)
    bite = (math.radians(62), 0.32)

    def surf(u, v, over):
        a = 2 * math.pi * u
        k = 1 + 0.012 * math.sin(23 * a + ph[0]) - bite[1] * math.exp(-((a - bite[0] + math.pi) % (2 * math.pi) - math.pi) ** 2 / 0.045)
        z = 0.07 * (1 - v * v) + 0.1 * float(N.ss(0.86, 0.9, v)) * (1 - float(N.ss(0.985, 1.0, v))) if over else -0.3 * (1 - 0.35 * v ** 6)
        return c + rot @ Vector((math.cos(a) * r * v * k, math.sin(a) * r * v * k, z))
    b.slab("Lid", lambda u, v: surf(u, v, True), lambda u, v: surf(u, v, False), 72, 30, style=lid_style(20003, tuple(c), [list(row) for row in rot.transposed()], r))
    # The ice it broke through, shoved up along its foot and flanks.
    for i, (x, y, z, yaw, tip, rr) in enumerate(((-2.25, -0.35, 0.42, 48, -50, 0.85), (-1.45, -1.3, 0.22, 20, -34, 0.8), (0.1, -1.6, 0.16, -6, -26, 0.85), (1.55, -1.25, 0.26, -28, -38, 0.8),
                                                 (2.35, -0.2, 0.45, -58, -52, 0.85), (-2.3, 0.85, 0.5, 75, -55, 0.7), (2.35, 0.95, 0.5, -80, -55, 0.7))):
        ice_plate(b, x, y, z, yaw + 180, tip, rr, 0.13, 20010 + i, 2, glow=0.2)
    # Behind it: ice fangs that hold it up, so it does not float.
    for i, (x, y, h, lean) in enumerate(((-1.1, 1.55, 2.5, -0.1), (0.1, 1.75, 3.0, 0.05), (1.15, 1.5, 2.3, 0.15), (-1.9, 1.2, 1.5, -0.3), (1.95, 1.15, 1.4, 0.3))):
        b.shard("Fang", Vector((x, y, -0.1)), Vector((lean, -0.12, 1)), 0.48, h, sides=6, flute=0.18, twist=0.3, style=T3.slab_ice(20030 + i, 2, glow=0.0))
    rubble(b, rng, 6, 2.5, 3.0, 20050, lambda s: T3.slab_ice(s, 2), 0.7, (0.12, 0.24))
    return b


# ------------------------------------------------------------------------------------------------ signature props

def shelf_leaf():
    b = C.PartBuilder()
    for i, (angle, ln, w, curl) in enumerate(((78, 1.1, 0.5, 55), (55, 1.0, 0.55, 45), (30, 0.8, 0.5, 26))):
        page(b, (-0.3 + 0.03 * i, 0.03 - 0.03 * i, 0.08 - 0.02 * i), angle, ln, w, 0.055, curl, 11200 + i, yaw=(-8, 5, -3)[i])
    mound(b, (0.42, 0.3, 0.16), T3.bedded(T3.ROSE, 11210, 0.4, beds=24), 11210, 11, at=(-0.2, 0, -0.02))
    return b


def gale_vane():
    """A company wind gauge, bent over and furred with rime; its cups still hold."""
    b = C.PartBuilder()
    steel = T.company_style(11300, (0.5, 0.52, 0.55), frosted=0.35)
    top = Vector((0.5, 0.0, 1.2))
    b.tube("Pole", [Vector((0, 0, -0.05)), Vector((0.02, 0, 0.6)), Vector((0.18, 0, 1.0)), top], [0.055, 0.048, 0.042, 0.04], sides=7, samples=5, style=steel)
    for k in range(3):
        d = polar(90 * k - 60 + 25 * (k == 2))
        e = top + Vector((d.x * 0.34, d.y * 0.34, 0.02))
        b.tube("Arm", [top - d * 0.03, e], [0.028, 0.024], sides=5, samples=2, style=steel)
        b.ellipsoid("Cup", e, (0.14, 0.14, 0.13), rz(90 * k - 60 + 25 * (k == 2)) @ rx(78), style=T.company_style(11310 + k, (0.55, 0.22, 0.06), frosted=0.5), segments=(14, 10),
                    deform=lambda v: Vector((v.x, v.y, v.z if v.z < 0.05 else 0.05 - 0.75 * math.sqrt(max(0.0, 1 - min(1.0, v.x * v.x + v.y * v.y))))))
    b.ellipsoid("Box", Vector((0.0, -0.02, 0.36)), (0.15, 0.12, 0.17), rz(12), style=T.company_style(11320, (0.2, 0.3, 0.45), frosted=0.5), segments=(14, 10), deform=E.boxy(11320, 0.24, 2, 0.1))
    for k in range(3):
        d = polar(120 * k + 20)
        b.tube("Leg", [Vector((0.02, 0, 0.3)), d * 0.3 - Z * 0.03], [0.032, 0.028], sides=5, samples=2, style=steel)
    for k, z in enumerate((0.55, 0.75, 0.95)):
        I.kite_blade(b, "Rime", [Vector((0.02 + 0.1 * k, 0, z)), Vector((0.25 + 0.1 * k, 0, z + 0.03)), Vector((0.46 + 0.12 * k, 0, z - 0.02))], [0.07, 0.05, 0.006], [0.03, 0.02, 0.004], (0, 0, -1), [None],
                     N.rime_style(11330 + k), samples=4)
    drift(b, 0.05, 0, 0.4, 0.3, 0.1, 0, 11340)
    return b


def roost_pod():
    b = C.PartBuilder()
    rng = np.random.default_rng(12301)
    pts = [Vector((0, 0.03, -0.05)), Vector((-0.12, 0.05, 0.45)), Vector((0.04, 0.02, 0.9)), Vector((0.02, 0.02, 1.12))]
    b.tube("Stem", pts, [0.11, 0.075, 0.06, 0.05], sides=8, samples=6, style=T3.bedded(T3.SAGE, 12302, 0.0, beds=40, foot=0.0))
    roost_shelf(b, rng, Vector((0.03, 0.02, 1.08)), 0.52, -9, 12310, 3)
    b.shard("Perch", Vector((0.02, 0.02, 1.15)), Vector((-0.3, 0, 1)), 0.05, 0.3, sides=5, style=T3.horn_bone(12340, rime=0.3))
    for k in range(4):
        d = polar(90 * k + 20)
        b.tube("Toe", [Vector((0, 0.03, 0.2)), d * 0.18 + Z * 0.1, d * 0.34], [0.07, 0.05, 0.01], sides=6, samples=3, style=T3.bedded(T3.SAGE, 12350 + k, 0.2, beds=30))
    return b


def roost_stack():
    b = C.PartBuilder()
    for i, (x, y, r, h) in enumerate(((0, 0.04, 0.34, 0.72), (0.34, -0.1, 0.22, 0.4), (-0.28, -0.14, 0.2, 0.3))):
        stack(b, x, y, r, h, 12400 + i)
    for i, (x, y, yaw, ln) in enumerate(((0.12, -0.3, 20, 0.42), (-0.1, 0.3, -40, 0.36))):
        d = polar(yaw)
        b.tube("OldBone", [Vector((x, y, 0.0)) - d * ln * 0.5, Vector((x, y, 0.16)), Vector((x, y, 0.02)) + d * ln * 0.5], [0.035, 0.028, 0.012], sides=6, samples=4, style=T3.horn_bone(12420 + i, rime=0.3))
    return b


def ember_rift():
    """A short split in the ground: lips of scorched rock pushed up, the light deep between them."""
    b = C.PartBuilder()
    rng = np.random.default_rng(13301)
    b.tube("Glow", [Vector((-0.6, 0.02, 0.0)), Vector((-0.2, -0.05, 0.05)), Vector((0.2, 0.04, 0.05)), Vector((0.62, -0.03, 0.0))], [0.03, 0.1, 0.1, 0.02], sides=8, samples=5, style=T3.ember_core(13302, 0.0, 0.6))
    for k in range(9):
        x = -0.56 + 0.14 * k + rng.uniform(-0.03, 0.03)
        side = 1 if k % 2 else -1
        h = 0.2 + 0.24 * math.sin(math.pi * (k + 0.8) / 9.6) * rng.uniform(0.75, 1.3)
        S.slab(b, "Lip", (x, side * 0.17, h * 0.3), (0.17, 0.12, h * 0.75), rz(rng.uniform(-20, 20)) @ rx(-side * 24), T3.char_rock(13310 + k, 0.7, 0.8, inner=(x, 0, 0.0)), 13310 + k, planes=9, depth=0.3, segments=(12, 10))
    return b


def scorch_stone():
    b = C.PartBuilder()
    for i, (x, y, r, h, lean) in enumerate(((0.0, 0.05, 0.3, 1.0, 8), (0.3, -0.1, 0.22, 0.62, 20), (-0.3, -0.06, 0.2, 0.5, -18))):
        f = C.chiselled(10, 13400 + i, 0.28)

        def deform(v, f=f):
            v = f(v)
            k = 1.05 - 0.2 * (v.z + 1)
            return Vector((v.x * k, v.y * k, v.z))
        b.ellipsoid("Stone", Vector((x, y, h * 0.4)), (r, r * 0.85, h * 0.6), rz(40 * i) @ ry(lean), style=T3.char_rock(13400 + i, 0.75, 1.0), segments=(16, 14), deform=deform)
    mound(b, (0.5, 0.4, 0.1), T3.char_rock(13410, 0.5, 0.3), 13410, 10, at=(0, 0, 0))
    return b


def ring_stone_prop():
    """Two blocks of a lesser ring still standing on each other, a third fallen."""
    b = C.PartBuilder()
    ring_block(b, Vector((-0.12, 0.03, 0.26)), rz(12) @ ry(80), (0.34, 0.2, 0.25), 14300, 0.5)
    ring_block(b, Vector((-0.03, 0.03, 0.78)), rz(14) @ ry(64), (0.3, 0.19, 0.23), 14301, 0.5)
    ring_block(b, Vector((0.22, 0.02, 1.14)), rz(10) @ ry(36), (0.28, 0.18, 0.21), 14302, 0.8)
    ring_block(b, Vector((0.48, -0.16, 0.13)), rz(50) @ rx(16), (0.26, 0.17, 0.2), 14303, 0.9)
    drift(b, 0.05, 0, 0.5, 0.32, 0.09, 10, 14310)
    return b


def black_floe():
    b = C.PartBuilder()
    for i, (x, y, z, yaw, tip, r) in enumerate(((-0.12, 0.12, 0.42, 14, -66, 0.6), (0.2, 0.02, 0.3, -26, -52, 0.48), (-0.25, -0.16, 0.16, 40, -34, 0.38), (0.3, -0.25, 0.1, -8, -24, 0.32))):
        ice_plate(b, x, y, z, yaw, tip, r, 0.075, 15200 + i, 0)
    mound(b, (0.46, 0.34, 0.12), T3.slab_ice(15210, 0), 15210, 10, at=(0, 0, 0))
    return b


def melt_bowl():
    b = C.PartBuilder()
    basin(b, Vector((-0.05, 0.05, 0.55)), 0.48, 0.6, 16200, spill=-60, relief=0.3)
    basin(b, Vector((0.34, -0.3, 0.26)), 0.32, 0.3, 16210, spill=-60, relief=0.3)
    fall(b, (0.17, -0.28, 0.5), (0.3, -0.34, 0.22), 0.16, 16220, 2)
    return b


def drip_reed():
    """A thaw plant: bent dull stalks, each with a heavy dark bulb and a drop of melt light under it."""
    b = C.PartBuilder()
    for i, (x, y, h, lean, yaw) in enumerate(((0.0, 0.05, 1.15, 0.42, 0), (0.1, -0.06, 0.85, 0.4, 130), (-0.1, -0.02, 0.95, 0.36, 215), (0.02, 0.1, 0.6, 0.3, 60))):
        d = polar(yaw)
        top = Vector((x, y, h)) + d * lean
        pts = [Vector((x, y, -0.04)), Vector((x, y, h * 0.55)) + d * lean * 0.12, Vector((x, y, h * 1.02)) + d * lean * 0.6, top]
        b.tube("Stalk", pts, [0.04, 0.03, 0.024, 0.02], sides=7, samples=6, style=T3.horn_bone(16300 + i, (0.07, 0.16, 0.17), (0.3, 0.5, 0.46), rime=0.35))
        b.ellipsoid("Bulb", top - Z * 0.1, (0.09, 0.09, 0.15), style=T3.sac_skin(16310 + i, (0.2, 0.47, 0.43), (0.03, 0.1, 0.11)), segments=(12, 10))
        b.ellipsoid("Drop", top - Z * 0.26, (0.04, 0.04, 0.06), style=T3.plain((0.4, 0.95, 0.85), 0.5, E.FAM_CRYSTAL, emit=(0.1, 0.5, 0.45)), segments=(10, 8))
    mound(b, (0.3, 0.26, 0.1), T3.bedded(T3.TUFA, 16330, 0.3, beds=30), 16330, 9, at=(0, 0, 0))
    return b


def eye_stone():
    b = C.PartBuilder()
    rng = np.random.default_rng(17201)
    hooded(b, rng, 0.0, 0.05, 1.25, 0.32, 8, 17210, ((-0.25, 0.06, 0.045), (0.28, 0.04, 0.055), (0.0, -0.05, 0.03)))
    hooded(b, rng, 0.42, -0.1, 0.7, 0.2, 35, 17220, ((-0.1, 0.05, 0.04),))
    mound(b, (0.55, 0.38, 0.12), T3.bedded(T3.NIGHT, 17230, 0.7, beds=30), 17230, 10, at=(0.12, 0, 0))
    return b


def road_lantern():
    """The company's road lamp: a leaning post on a frozen block, hooded lamp, warm light."""
    b = C.PartBuilder()
    steel = T.company_style(17300, (0.3, 0.31, 0.34), frosted=0.4)
    b.tube("Post", [Vector((-0.1, 0, -0.05)), Vector((-0.05, 0, 0.8)), Vector((0.02, 0, 1.35)), Vector((0.2, -0.04, 1.5)), Vector((0.36, -0.06, 1.45))], [0.06, 0.05, 0.045, 0.04, 0.04], sides=7, samples=5, style=steel)
    b.ellipsoid("Hood", Vector((0.4, -0.07, 1.42)), (0.2, 0.16, 0.09), ry(10), style=T.company_style(17310, (0.86, 0.42, 0.07), frosted=0.45), segments=(16, 10), deform=E.boxy(17310, 0.45, 0))
    b.ellipsoid("Lamp", Vector((0.4, -0.07, 1.32)), (0.14, 0.115, 0.1), style=T3.plain(T3.LAMP, 0.4, E.FAM_CERAMIC, emit=T3.LAMP), segments=(14, 10))
    b.ellipsoid("Foot", Vector((-0.1, 0, 0.1)), (0.22, 0.2, 0.17), rz(20), style=T.company_style(17320, stripe=True, frosted=0.4), segments=(16, 10), deform=E.boxy(17320, 0.22, 3, 0.12))
    for k, x in enumerate((0.1, 0.22)):
        b.tube("Icicle", [Vector((x, -0.03, 1.47)), Vector((x, -0.03, 1.2 - 0.08 * k))], [0.03, 0.005], sides=5, samples=2, style=wave_ice(17330 + k, glow=0.0))
    drift(b, -0.06, 0, 0.36, 0.28, 0.1, 0, 17340)
    return b


def crown_horn():
    b = C.PartBuilder()
    for i, (x, y, h, deg, r) in enumerate(((-0.05, 0.06, 1.35, 70, 0.12), (0.2, -0.04, 0.9, 5, 0.1), (-0.25, -0.05, 0.75, 175, 0.09))):
        d = polar(deg)
        b.tube("Horn", [Vector((x, y, -0.05)), Vector((x, y, h * 0.45)) + d * 0.2, Vector((x, y, h * 0.85)) + d * 0.24, Vector((x, y, h * 1.05)) + d * 0.06], [r, r * 0.85, r * 0.5, 0.008], sides=8, samples=6,
               style=T3.horn_bone(18200 + i, (0.3, 0.24, 0.2), (0.76, 0.71, 0.6), tip=(0.5, 0.31, 0.11), rings=44.0))
    S.slab(b, "Plinth", (0, 0, 0.08), (0.46, 0.34, 0.15), rz(8), T3.carved(T3.IVORY, 18210, 0.6, glyph=4, metal=0.9), 18210, segments=(20, 10), deform=E.boxy(18210, 0.25, 5, 0.2))
    return b


def war_stake():
    """What is left of a line that held here once: broken tusks and company girders driven in against the road."""
    b = C.PartBuilder()
    for i, (x, y, ln, yaw, r) in enumerate(((-0.35, 0.05, 1.15, -100, 0.1), (0.05, 0.1, 1.35, -80, 0.12), (0.42, 0.04, 1.0, -66, 0.1))):
        d = polar(yaw) * 0.55
        b.tube("Tusk", [Vector((x, y, -0.06)), Vector((x, y, 0.42 * ln)) + d * 0.35 * ln, Vector((x, y, 0.82 * ln)) + d * 0.95 * ln], [r, r * 0.75, 0.008], sides=8, samples=6,
               style=T3.horn_bone(19200 + i, (0.17, 0.06, 0.065), (0.6, 0.45, 0.38), rings=40.0))
    steel = T.company_style(19210, (0.5, 0.2, 0.1), frosted=0.3)
    b.tube("Girder", [Vector((-0.66, 0.02, 0.2)), Vector((0.0, -0.06, 0.34)), Vector((0.66, 0.04, 0.26))], [0.055] * 3, sides=4, samples=3, style=steel)
    S.slab(b, "Plate", (0.14, -0.14, 0.2), (0.28, 0.05, 0.2), rz(-8) @ rx(-20), T.company_style(19215, stripe=True, frosted=0.3), 19215, segments=(16, 10), deform=E.boxy(19215, 0.2, 5, 0.25))
    mound(b, (0.7, 0.32, 0.14), T3.bedded(T3.OXBLOOD, 19220, 0.6, beds=26), 19220, 12, at=(0, 0.02, 0))
    return b


def lake_fang():
    b = C.PartBuilder()
    for i, (x, y, h, lean, r) in enumerate(((0.0, 0.06, 1.3, 0.22, 0.2), (0.26, -0.06, 0.85, 0.45, 0.15), (-0.24, -0.02, 0.7, -0.12, 0.14), (0.06, -0.2, 0.45, 0.2, 0.1))):
        G49.fractured_shard(b, "Fang", Vector((x, y, -0.05)), Vector((lean, -0.05, 1)), r * 1.15, h, 20200 + i, flat=0.6, tip="broken" if i == 1 else "point", steps=3, chips=4,
                            bend=(0.16 * h, 0, 0), style=T3.slab_ice(20200 + i, 2, grain=2.2))
    mound(b, (0.5, 0.38, 0.14), T3.bedded(T3.SHINGLE, 20210, 0.6, beds=30), 20210, 12, at=(0, 0, 0))
    return b


DECOR = {
    "Decor_ShelfLeaf": dict(fn=shelf_leaf, tris=900, voxel=0.01, smoothing=1),
    "Decor_GaleVane": dict(fn=gale_vane, tris=1100, voxel=0.008, smoothing=1, families=("crystal", "rock")),
    "Flora_RoostPod": dict(fn=roost_pod, tris=1200, voxel=0.009, smoothing=1, families=("membrane", "rock"), sway=1.1),
    "Decor_RoostStack": dict(fn=roost_stack, tris=800, voxel=0.01, smoothing=1),
    "Decor_EmberRift": dict(fn=ember_rift, tris=1100, voxel=0.01, smoothing=1),
    "Decor_ScorchStone": dict(fn=scorch_stone, tris=800, voxel=0.01, smoothing=1, sharp=40),
    "Decor_RingStone": dict(fn=ring_stone_prop, tris=900, voxel=0.01, smoothing=1),
    "Decor_BlackFloe": dict(fn=black_floe, tris=800, voxel=0.01, smoothing=1, sharp=36, families=("crystal", "rock")),
    "Decor_MeltBowl": dict(fn=melt_bowl, tris=1400, voxel=0.01, smoothing=1, families=("crystal", "rock")),
    "Flora_DripReed": dict(fn=drip_reed, tris=1100, voxel=0.006, smoothing=1, families=("membrane", "rock"), sway=1.0),
    "Decor_EyeStone": dict(fn=eye_stone, tris=1100, voxel=0.009, smoothing=1),
    "Decor_RoadLantern": dict(fn=road_lantern, tris=1000, voxel=0.008, smoothing=1, families=("crystal", "rock")),
    "Decor_CrownHorn": dict(fn=crown_horn, tris=900, voxel=0.009, smoothing=1, families=("membrane", "rock")),
    "Decor_WarStake": dict(fn=war_stake, tris=1100, voxel=0.009, smoothing=1, families=("membrane", "rock")),
    "Decor_LakeFang": dict(fn=lake_fang, tris=900, voxel=0.01, smoothing=1, sharp=36, families=("crystal", "rock")),
}
LANDMARK = dict(tris=2600, voxel=0.02, k=1.0)
LANDMARKS = {
    "Landmark_PageStone": dict(fn=page_stone, **LANDMARK),
    "Landmark_RoostTree": dict(fn=roost_tree, families=("membrane", "rock"), tris=3200, voxel=0.02, k=1.0),
    "Landmark_SplitKiln": dict(fn=split_kiln, **LANDMARK),
    "Landmark_BrokenRing": dict(fn=broken_ring, **LANDMARK),
    "Landmark_IceJam": dict(fn=ice_jam, sharp=36, families=("crystal", "rock"), tris=3000, voxel=0.02, k=1.0),
    "Landmark_LockTerraces": dict(fn=lock_terraces, families=("crystal", "rock"), tris=3200, voxel=0.02, k=1.0),
    "Landmark_NightWatcher": dict(fn=night_watcher, **LANDMARK),
    "Landmark_CrownStair": dict(fn=crown_stair, families=("membrane", "rock"), tris=3200, voxel=0.02, k=1.0),
    "Landmark_ThreeGates": dict(fn=three_gates, families=("membrane", "rock"), tris=3000, voxel=0.02, k=1.0),
    "Landmark_SealLid": dict(fn=seal_lid, families=("crystal", "rock"), tris=3200, voxel=0.02, k=1.0),
}


def short_blend_names():
    """`--only` with many names makes a .blend path Windows cannot open: cut it."""
    plain = C.save_blend
    C.save_blend = lambda name: plain(name if len(name) < 70 else name[:60] + f"_{sum(map(ord, name)) % 9973}")


def main():
    short_blend_names()
    args = C.cli_args()
    part = args.get("part", "all")
    out = args.get("preview") or os.path.join(C.REPO, "ArtSource", "Previews", "C3F8d", "Marks")
    os.makedirs(out, exist_ok=True)
    for key, table, tag in (("decor", DECOR, "C3F8d_Decor"), ("landmarks", LANDMARKS, "C3F8d_Landmarks")):
        if part in (key, "all"):
            N.run_part(table, out, args.get("only"), not args.get("norender"), bool(args.get("turn")), tag)


if __name__ == "__main__":
    main()
