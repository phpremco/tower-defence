"""Northern Crown: roads over ice that break up or freeze over (levels 15 and 20), and the finale's lake (level 20).

Ice road (2 units long along +x, 2.4 wide: a road two cells wide, pivot in the middle, water on z 0.015, ice tops under 0.08
so feet do not sink in it). Same footprint, so one state can be swapped for the next:
- IceRoad_Whole, IceRoad_Cracked (plates tilt, black slits open), IceRoad_Broken (drifting floes on black water),
  IceRoad_Head (the ragged end of the ice on the shore; +x is the way out over the ice).

Lake:
- Lake_Shore_A / _B (2 long), Lake_Shore_OuterCorner, Lake_Shore_InnerCorner: plates the lake has shoved up its own shore. Same
  rule as the banks: the shore line on y = 0, the lake on -y (corners: the lake in the -x -y quadrant / everywhere but +x +y).
- Lake_Shadow: the window he is seen through before he breaks out, 6.4 across, a black shape under clear ice.
- Lake_Hole: the hole, 8 across with its thrown-up rim, open water 6.3 across; the rim is low in front (-y), where he walks off.
- Lake_HoleSlush, Lake_HoleSkin: the hole freezing over again (laid in the hole: first floes and slush, then a black new skin).
- Lake_RoadSeal: the ridge of ice that closes the third road (along x, 3 wide, 1.2 high).

Run: blender --background --factory-startup --python Tools/Blender/build_env_north_lake.py -- --preview <dir>
     [--only IceRoad_Whole,Lake_Hole] [--norender] [--turn]
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import build_env_north_marks as N  # noqa: E402
import build_env_north_marks3 as M3  # noqa: E402
import common as C  # noqa: E402
import env_kit as E  # noqa: E402
import north_styles2 as T  # noqa: E402
import north_styles3 as T3  # noqa: E402
from build_env_north_marks import rubble  # noqa: E402

ss, vn, rz, rx, ry = C.smoothstep, C.value_noise, M3.rz, M3.rx, M3.ry
HALF_L, HALF_W = 1.0, 1.2
WATER = 0.015
SNOW = np.array((0.72, 0.8, 0.86))


# ------------------------------------------------------------------------------------------------ materials

def black_water(seed, brash=0.3):
    """Open lake water: black with a cold green cast, streaks of brash ice on it."""
    def style(s, idx, part):
        p = s.p[idx]
        swell = vn(p, 1.5, seed)
        bits = ss(0.34, 0.5, vn(p, 7, seed + 1)) * ss(0.0, 0.5, vn(p, 1.8, seed + 2)) * brash
        line = np.exp(-(np.abs(np.sin(p[:, 1] * 9 + 2.5 * vn(p, 1.7, seed + 3))) / 0.16) ** 2) * ss(-0.1, 0.5, swell)
        col = C.lerp3(np.array((0.015, 0.045, 0.055)), np.array((0.05, 0.14, 0.155)), ss(-0.5, 0.6, swell))
        col = C.lerp3(col, np.array((0.2, 0.34, 0.36)), 0.5 * line)
        col = C.lerp3(col, np.array((0.5, 0.64, 0.66)), bits)
        T.put(s, idx, col, 0.0, 0.004 * bits, np.clip(0.18 + 0.4 * bits, 0, 1), E.FAM_CRYSTAL, p[:, 0])
    return style


def road_ice(seed, worn=1.0):
    """Ice with a road on it: blue-black at the broken edge, scuffed grey-white on top, two dark ruts the traffic polished."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        top = ss(0.55, 0.85, n[:, 2])
        rut = np.exp(-((np.abs(p[:, 1] + 0.06 * vn(p, 1.2, seed)) - 0.52) / 0.2) ** 2) * worn
        scuff = vn(np.c_[p[:, 0] * 0.35, p[:, 1], p[:, 2]], 9, seed + 1)
        crack = 1 - ss(0.0, 0.03, np.abs(vn(p, 2.4, seed + 2) + 0.15 * vn(p, 9, seed + 3)))
        side = C.lerp3(np.array((0.06, 0.16, 0.2)), np.array((0.36, 0.55, 0.6)), ss(0.0, 0.06, p[:, 2]))
        face = C.lerp3(np.array((0.36, 0.45, 0.5)), np.array((0.6, 0.68, 0.72)), ss(-0.5, 0.6, scuff + 0.5 * vn(p, 2.2, seed + 4)))
        face = C.lerp3(face, np.array((0.14, 0.24, 0.29)), rut * 0.65)
        face = C.lerp3(face, np.array((0.84, 0.9, 0.93)), crack * 0.8)
        col = C.lerp3(side, face, top)
        T.put(s, idx, col, 0.0, -0.004 * crack * top - 0.003 * rut * top, np.clip(0.65 - 0.25 * rut, 0, 1), E.FAM_CRYSTAL, p[:, 0])
    return style


def shelf_ice(seed):
    """The frozen snow along the road's edge."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        snow = ss(0.4, 0.8, n[:, 2] + 0.3 * vn(p, 6, seed))
        col = C.lerp3(np.array((0.16, 0.32, 0.38)), np.array((0.4, 0.56, 0.6)), ss(-0.4, 0.5, vn(p, 4, seed + 1)))
        col = C.lerp3(col, SNOW, snow * 0.85)
        T.put(s, idx, col, 0.0, 0.01 * snow, 0.75, E.FAM_CRYSTAL, p[:, 0])
    return style


# ------------------------------------------------------------------------------------------------ plates

def clip(poly, a, c):
    """The part of a convex polygon nearer to a than to c."""
    mid, nrm = (a + c) / 2, c - a
    out = []
    for i, p in enumerate(poly):
        q = poly[(i + 1) % len(poly)]
        dp, dq = (p - mid) @ nrm, (q - mid) @ nrm
        if dp <= 0:
            out.append(p)
        if dp * dq < 0:
            out.append(p + (q - p) * (dp / (dp - dq)))
    return out


def cells(seeds, outline):
    seeds = [np.array(s, dtype=float) for s in seeds]
    out = []
    for i, a in enumerate(seeds):
        poly = [np.array(p, dtype=float) for p in outline]
        for j, c in enumerate(seeds):
            if i != j and poly:
                poly = clip(poly, a, c)
        if len(poly) > 2:
            out.append(poly)
    return out


def plate(b, poly, z, thick, style, seed, gap=0.012, shrink=1.0, turn=0.0, move=(0, 0), tilt=(0.0, 0.0), name="Floe", free=True):
    """A flat plate of ice with the outline of `poly`; the edge is notched, so neighbours fit like broken ice."""
    pts = np.array(poly)
    mid = pts.mean(axis=0)
    rel = pts - mid
    ang = np.arctan2(rel[:, 1], rel[:, 0])
    order = np.argsort(ang)
    rel = rel[order]
    n = len(rel)
    rng = np.random.default_rng(seed)
    notch = rng.uniform(0, 1, 60)
    rot = rz(math.degrees(turn)) @ rx(math.degrees(tilt[0])) @ ry(math.degrees(tilt[1]))

    def edge(a):
        u = np.array((math.cos(a), math.sin(a)))
        best = 1e9
        for i in range(n):
            p, q = rel[i], rel[(i + 1) % n]
            e = q - p
            nrm = np.array((e[1], -e[0]))
            den = u @ nrm
            if den > 1e-9:
                best = min(best, (p @ nrm) / den)
        return best

    def surf(u, v, top):
        a = 2 * math.pi * u
        r = max(0.02, (edge(a) - gap - (0.03 * notch[int(u * 59)] if free else 0.0)) * shrink) * v
        zz = 0.0 if top else -thick
        if top:
            zz -= 0.012 * float(ss(0.9, 1.0, v))
        q = rot @ Vector((math.cos(a) * r, math.sin(a) * r, zz))
        return Vector((mid[0] + move[0] + q.x, mid[1] + move[1] + q.y, z + q.z))
    b.slab(name, lambda u, v: surf(u, v, True), lambda u, v: surf(u, v, False), 64, 12, style=style)


def water_bed(b, seed, half_l=HALF_L, half_w=HALF_W + 0.08, brash=0.3):
    b.slab("Water", lambda u, v: Vector(((2 * u - 1) * half_l, (2 * v - 1) * half_w, WATER)),
           lambda u, v: Vector(((2 * u - 1) * half_l, (2 * v - 1) * half_w, -0.1)), 30, 30, style=black_water(seed, brash))


def road_rim(b, seed, height=1.0):
    """A low kerb of heaped ice along both sides; its ends are cut flat, so the pieces meet."""
    for side in (-1, 1):
        rng = np.random.default_rng(seed + side)
        prof = np.r_[0.5, rng.uniform(0.2, 1.0, 9), 0.5]
        wide = np.r_[0.5, rng.uniform(0.2, 1.0, 9), 0.5]

        def pt(u, v, top, prof=prof, wide=wide, side=side):
            h = float(np.interp(u, np.linspace(0, 1, 11), prof))
            w = float(np.interp(u, np.linspace(0, 1, 11), wide))
            y0, y1 = HALF_W - 0.02 - 0.14 * w, HALF_W + 0.24 + 0.1 * h
            y = y0 + (y1 - y0) * v
            z = -0.1 if not top else 0.02 + (0.05 + 0.1 * h) * height * math.sin(math.pi * min(1.0, 0.12 + v * 0.9)) ** 0.7
            return Vector(((2 * u - 1) * HALF_L, side * y, z))
        b.slab("Rim", lambda u, v, pt=pt: pt(u, v, True), lambda u, v, pt=pt: pt(u, v, False), 40, 10, style=shelf_ice(seed + 5 + side))


OUTLINE = ((-HALF_L, -HALF_W), (HALF_L, -HALF_W), (HALF_L, HALF_W), (-HALF_L, HALF_W))


def ice_road(state, seed=15500):
    b = C.PartBuilder()
    rng = np.random.default_rng(seed)
    seeds = [(-0.62, -0.75), (0.2, -0.82), (0.8, -0.35), (-0.15, -0.05), (-0.72, 0.28), (0.42, 0.5), (-0.28, 0.9), (0.82, 0.98)]
    polys = cells(seeds, OUTLINE)
    water_bed(b, seed + 1, brash=(0.1, 0.25, 0.5)[state])
    road_rim(b, seed + 20, (0.8, 1.0, 1.1)[state])
    if state == 0:
        # One sheet: the seams are drawn by a hair of height, not by gaps.
        for i, poly in enumerate(polys):
            plate(b, poly, 0.055 + 0.006 * rng.uniform(-1, 1), 0.13, road_ice(seed + 40 + i), seed + 60 + i, gap=0.004, free=False)
        return b
    for i, poly in enumerate(polys):
        if state == 1:
            plate(b, poly, 0.058, 0.12, road_ice(seed + 40 + i), seed + 60 + i, gap=0.028, tilt=tuple(rng.uniform(-0.05, 0.05, 2)), turn=rng.uniform(-0.04, 0.04))
        else:
            if i in (3, 6):
                continue        # gone under
            plate(b, poly, 0.045, 0.1, road_ice(seed + 40 + i, 0.6), seed + 60 + i, gap=0.03, shrink=rng.uniform(0.62, 0.82), turn=rng.uniform(-0.5, 0.5),
                  move=tuple(rng.uniform(-0.08, 0.08, 2)), tilt=tuple(rng.uniform(-0.13, 0.13, 2)))
    if state == 2:
        # Two plates stand up out of the water, jammed against each other.
        for i, (x, y, yaw, tip) in enumerate(((-0.12, 0.0, 25, -52), (0.14, 0.12, 10, 38))):
            b.ellipsoid("Jam", Vector((x, y, 0.06)), (0.34, 0.27, 0.045), rz(yaw) @ rx(tip), style=T3.slab_ice(seed + 90 + i, 3), segments=(24, 10), deform=N.plate_deform(seed + 90 + i))
    return b


def ice_road_head():
    b = C.PartBuilder()
    rng = np.random.default_rng(15601)
    polys = cells([(-0.1, -0.8), (0.45, -0.3), (-0.05, 0.1), (0.5, 0.55), (-0.1, 0.95)], ((-0.35, -HALF_W), (HALF_L, -HALF_W), (HALF_L, HALF_W), (-0.35, HALF_W)))
    for i, poly in enumerate(polys):
        plate(b, poly, 0.055 - 0.03 * (min(p[0] for p in poly) < -0.3), 0.12, road_ice(15610 + i), 15620 + i, gap=0.006)
    for side in (-1, 1):
        for k, (x, h, r) in enumerate(((-0.35, 0.34, 0.3), (0.1, 0.62, 0.34), (0.62, 0.42, 0.3))):
            M3.ice_plate(b, x, side * (HALF_W + 0.16 + 0.04 * k), 0.08, 90 - side * 90 + rng.uniform(-18, 18), -48 - 8 * k, r, 0.055, 15640 + k + 5 * (side > 0), 3)
    return b


# ------------------------------------------------------------------------------------------------ the shore

def shoved(b, rng, x, y, yaw, size, seed, lean=48, tone=2):
    """Two or three plates pushed over each other up the shore, the top one steepest, snow in the lee."""
    for k in range(rng.integers(2, 4)):
        back = 0.14 * k
        r = size * rng.uniform(0.75, 1.1) * (1 - 0.12 * k)
        off = rz(yaw) @ Vector((rng.uniform(-0.12, 0.12), back, 0))
        M3.ice_plate(b, x + off.x, y + off.y, 0.07 + 0.1 * k, yaw + rng.uniform(-16, 16), lean * (0.45 + 0.35 * k) + rng.uniform(-8, 8), r, 0.05, seed + k, tone if k else 3, rng.uniform(-8, 8))


def shore(seed):
    b = C.PartBuilder()
    rng = np.random.default_rng(seed)
    for i, x in enumerate((-0.86, -0.45, 0.02, 0.44, 0.84)):
        shoved(b, rng, x + rng.uniform(-0.06, 0.06), 0.06 + rng.uniform(-0.05, 0.08), 0, rng.uniform(0.34, 0.5), seed + 10 * i)

    def drift(u, v, top):
        y = -0.02 + 0.62 * v
        h = 0.13 * math.sin(math.pi * min(1.0, 0.15 + 0.85 * v)) * (0.85 + 0.25 * math.sin(2 * math.pi * u + seed))
        return Vector((2 * u - 1, y, h if top else -0.1))
    b.slab("Drift", lambda u, v: drift(u, v, True), lambda u, v: drift(u, v, False), 34, 12, style=shelf_ice(seed + 90))
    return b


def shore_corner(inner, seed):
    """Outer: land in a corner the lake wraps round. Inner: the lake in a corner of the land. The shore line runs along both
    axes to 1.04 from the pivot, where the straight pieces end, and rounds the corner with a radius of 0.55; the snow has the
    straight pieces' own cross-section, so nothing is left open between them."""
    b = C.PartBuilder()
    rng = np.random.default_rng(seed)
    r, leg = 0.55, 0.5
    sign = -1 if inner else 1
    arc = 0.5 * math.pi * r
    total = 2 * leg + arc
    c = Vector((r, r, 0)) * sign

    def line(q):
        """Point on the shore line and the direction to the land, `q` along it."""
        if q < leg:
            return Vector(((r + leg - q) * sign, 0, 0)), Vector((0, 1, 0))
        if q > leg + arc:
            return Vector((0, (r + q - leg - arc) * sign, 0)), Vector((1, 0, 0))
        a = (q - leg) / r
        out = Vector((-math.sin(a), -math.cos(a), 0)) * sign
        return c + out * r, -out * sign

    for q, size in ((0.22, 0.34), (leg + 0.1, 0.4), (leg + arc * 0.5, 0.44), (leg + arc - 0.1, 0.38), (total - 0.22, 0.35)):
        p, land = line(q)
        p = p + land * 0.06
        shoved(b, rng, p.x, p.y, math.degrees(math.atan2(land.y, land.x)) - 90, size, seed + int(q * 100))

    def drift(u, v, top):
        q = -0.04 + (total + 0.08) * u
        p, land = line(q)
        bend = min(1.0, max(0.0, min(q - leg + 0.25, leg + arc + 0.25 - q) / 0.25))
        wide = 0.62 if inner else 0.62 - 0.09 * bend          # the outer corner's snow meets in its own centre
        h = 0.13 * math.sin(math.pi * min(1.0, 0.15 + 0.85 * v)) * (1 + 0.5 * bend * (not inner) * v)
        return p + land * (-0.02 + wide * v) + Vector((0, 0, h if top else -0.1))
    b.slab("Drift", lambda u, v: drift(u, v, True), lambda u, v: drift(u, v, False), 44, 12, style=shelf_ice(seed + 90))
    if not inner:
        b.ellipsoid("Cap", c + Vector((0.02, 0.02, -0.01)), (0.3, 0.3, 0.12), style=shelf_ice(seed + 91), segments=(20, 8))
    return b


# ------------------------------------------------------------------------------------------------ the hole

HOLE = 3.15            # he is 6 wide


def disc(b, name, r, z, style, seed, bite=0.0, thick=0.12, segments=(72, 26)):
    rng = np.random.default_rng(seed)
    ph = rng.uniform(0, 6.28, 4)

    def surf(u, v, top):
        a = 2 * math.pi * u
        k = 1 + bite * (0.5 * math.sin(5 * a + ph[0]) + 0.35 * math.sin(9 * a + ph[1]) + 0.3 * math.sin(17 * a + ph[2]))
        return Vector((math.cos(a) * r * k * v, math.sin(a) * r * k * v, z if top else z - thick))
    b.slab(name, lambda u, v: surf(u, v, True), lambda u, v: surf(u, v, False), *segments, style=style)


def lake_hole():
    b = C.PartBuilder()
    rng = np.random.default_rng(20501)
    disc(b, "Water", HOLE + 0.15, WATER, black_water(20502, 0.35), 20502, 0.03)
    for i in range(15):
        a = 2 * math.pi * (i + rng.uniform(-0.25, 0.25)) / 15
        front = max(0.0, -math.sin(a))                     # 1 at the near side, where he walks off
        r = rng.uniform(0.62, 0.92) * (1 - 0.35 * front)
        tip = rng.uniform(36, 60) * (1 - 0.72 * front)
        q = Vector((math.cos(a), math.sin(a), 0)) * (HOLE + 0.1 + 0.12 * front)
        # Thrown outwards: the inner edge stands up, the outer edge lies on the ice.
        M3.ice_plate(b, q.x, q.y, 0.1 + 0.4 * r * math.sin(math.radians(tip)), math.degrees(a) + 90 + rng.uniform(-14, 14), tip, r, 0.12, 20510 + i, 2, rng.uniform(-10, 10))
    for i in range(9):
        a = math.radians(-65 + 310 * i / 8 + rng.uniform(-6, 6) + 60)
        if math.sin(a) < -0.55:
            continue
        q = Vector((math.cos(a), math.sin(a), 0)) * (HOLE + 0.12)
        b.shard("Fang", q + Vector((0, 0, -0.05)), Vector((math.cos(a) * 0.55, math.sin(a) * 0.55, 1)), rng.uniform(0.12, 0.2), rng.uniform(0.7, 1.25), sides=6, flute=0.2,
                twist=0.3, style=T3.slab_ice(20540 + i, 2))
    for i, (x, y, r, t) in enumerate(((-1.3, 0.7, 0.55, 0.12), (0.9, 1.2, 0.45, -0.1), (1.5, -0.6, 0.38, 0.1), (-0.6, -1.4, 0.34, -0.08))):
        M3.ice_plate(b, x, y, 0.03, 40 * i, math.degrees(t), r, 0.07, 20560 + i, 2)
    return b


def lake_slush():
    b = C.PartBuilder()
    rng = np.random.default_rng(20601)
    disc(b, "Water", HOLE, 0.03, black_water(20602, 0.9), 20602, 0.02)
    seeds = [tuple(rng.uniform(-HOLE, HOLE, 2)) for _ in range(60)]
    seeds = [s for s in seeds if math.hypot(*s) < HOLE - 0.15]
    ring = [(math.cos(2 * math.pi * k / 24) * (HOLE - 0.08), math.sin(2 * math.pi * k / 24) * (HOLE - 0.08)) for k in range(24)]
    for i, poly in enumerate(cells(seeds, ring)):
        far = float(np.hypot(*np.mean(poly, axis=0))) / HOLE
        if far < 0.4 and i % 2:
            continue
        plate(b, poly, 0.075, 0.1, T3.slab_ice(20620 + i, 2), 20640 + i, gap=0.04, shrink=0.55 + 0.38 * far, tilt=tuple(rng.uniform(-0.05, 0.05, 2)), turn=rng.uniform(-0.15, 0.15))
    return b


def young_ice(seed):
    """Ice of one night: black and smooth, a white star of stress lines, frost flowers near the rim."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        r = np.hypot(p[:, 0], p[:, 1]) / HOLE
        a = np.arctan2(p[:, 1], p[:, 0])
        ray = np.exp(-(np.abs(np.sin(a * 3.5 + 1.1 * vn(p, 1.1, seed) + 0.4)) / (0.02 + 0.02 / np.maximum(r, 0.15))) ** 2) * ss(0.03, 0.12, r)
        rings = np.exp(-(np.abs(np.sin(r * 11 + 1.6 * vn(p, 1.4, seed + 1))) / 0.07) ** 2) * ss(-0.1, 0.4, vn(p, 1.3, seed + 2))
        flower = ss(0.3, 0.5, vn(p, 5, seed + 3)) * ss(0.45, 0.95, r)
        bubble = ss(0.45, 0.6, vn(p, 11, seed + 4)) * ss(0.0, 0.5, vn(p, 2, seed + 5))
        col = C.lerp3(np.array((0.03, 0.085, 0.1)), np.array((0.1, 0.24, 0.25)), ss(-0.3, 0.6, vn(p, 1.5, seed + 6)) * 0.6 + 0.5 * r ** 2)
        col = C.lerp3(col, np.array((0.36, 0.5, 0.52)), 0.5 * bubble)
        col = C.lerp3(col, np.array((0.78, 0.88, 0.9)), np.clip(0.85 * ray + 0.6 * rings + 0.75 * flower, 0, 1))
        T.put(s, idx, col, 0.0, 0.006 * flower - 0.005 * ray, np.clip(0.22 + 0.5 * flower, 0, 1), E.FAM_CRYSTAL, r)
    return style


def lake_skin():
    b = C.PartBuilder()
    disc(b, "Skin", HOLE, 0.06, young_ice(20702), 20702, 0.015)
    return b


def blob(p, x, y, rx_, ry_, turn=0.0):
    """1 inside an ellipse, fading over its rim."""
    c, s_ = math.cos(turn), math.sin(turn)
    u, v = p[:, 0] - x, p[:, 1] - y
    q = np.hypot((u * c + v * s_) / rx_, (-u * s_ + v * c) / ry_)
    return ss(1.25, 0.8, q)


def shadow_ice(seed):
    """Clear lake ice with him under it: hump, head and the two great fists forward, blurred by depth; three dull eyes."""
    def style(s, idx, part):
        p = s.p[idx]
        r = np.hypot(p[:, 0], p[:, 1]) / 3.2
        w = p + 0.1 * np.c_[vn(p, 1.6, seed), vn(p, 1.6, seed + 1), np.zeros(len(p))]
        body = np.maximum.reduce([blob(w, 0, 0.55, 1.45, 1.25), blob(w, 0, -0.62, 0.62, 0.8), blob(w, -1.2, 0.05, 0.85, 0.75), blob(w, 1.2, 0.05, 0.85, 0.75)])
        # What lies deeper is paler: arms and hind legs sink away into the water.
        limbs = np.maximum.reduce([blob(w, -1.55, -0.75, 0.48, 0.95, 0.12), blob(w, 1.55, -0.75, 0.48, 0.95, -0.12), blob(w, -1.5, -1.55, 0.6, 0.46), blob(w, 1.5, -1.55, 0.6, 0.46),
                                   blob(w, -0.85, 1.7, 0.5, 0.6), blob(w, 0.85, 1.7, 0.5, 0.6)])
        shape = np.maximum(body, 0.8 * limbs)
        ridge = np.maximum.reduce([blob(w, 0, 0.75, 0.3, 0.8), blob(w, -0.45, 0.5, 0.16, 0.5, 0.3), blob(w, 0.45, 0.5, 0.16, 0.5, -0.3)])
        clear = C.lerp3(np.array((0.13, 0.31, 0.33)), np.array((0.27, 0.49, 0.5)), ss(-0.5, 0.6, vn(p, 1.2, seed + 2)))
        col = C.lerp3(clear, np.array((0.012, 0.03, 0.036)), shape * 0.94)
        col = C.lerp3(col, np.array((0.09, 0.2, 0.21)), ridge * 0.5)
        crack = 1 - ss(0.0, 0.022, np.abs(vn(p, 0.9, seed + 3) + 0.12 * vn(p, 5, seed + 4)))
        bubble = ss(0.42, 0.58, vn(p, 9, seed + 5)) * ss(0.0, 0.5, vn(p, 1.6, seed + 6))
        rim = ss(0.82, 0.99, r + 0.1 * vn(p, 2.5, seed + 7))
        col = C.lerp3(col, np.array((0.5, 0.66, 0.68)), 0.4 * bubble)
        col = C.lerp3(col, np.array((0.8, 0.89, 0.91)), np.clip(0.75 * crack + 0.9 * rim, 0, 1))
        emit = np.zeros((len(idx), 3))
        for x, y, k in ((-0.22, -0.98, 1.0), (0.22, -0.98, 1.0), (0.0, -0.72, 0.7)):
            g = np.exp(-((p[:, 0] - x) ** 2 + (p[:, 1] - y) ** 2) / 0.011) * k
            emit += np.array((1.0, 0.52, 0.14))[None, :] * (0.8 * g)[:, None]
            col = C.lerp3(col, np.array((0.85, 0.45, 0.13)), np.clip(g, 0, 1) * 0.8)
        T.put(s, idx, col, emit, -0.005 * crack + 0.01 * rim, np.clip(0.2 + 0.5 * rim, 0, 1), E.FAM_CRYSTAL, r)
    return style


def lake_shadow():
    b = C.PartBuilder()
    disc(b, "Window", 3.2, 0.045, shadow_ice(20802), 20802, 0.02)
    return b


def road_seal():
    b = C.PartBuilder()
    rng = np.random.default_rng(20901)
    for i in range(9):
        x = -1.5 + 3.0 * i / 8
        h = (0.75 + 0.45 * math.sin(math.pi * i / 8)) * rng.uniform(0.85, 1.15)
        M3.ice_plate(b, x + rng.uniform(-0.06, 0.06), rng.uniform(-0.1, 0.16), h * 0.42, rng.uniform(-18, 18), rng.uniform(-86, -62), h * 0.66, 0.14, 20910 + i, (2, 1, 3)[i % 3], rng.uniform(-18, 18))
    for i in range(6):
        x = -1.35 + 2.7 * i / 5
        M3.ice_plate(b, x, -0.42 + rng.uniform(-0.05, 0.05), 0.16, rng.uniform(-25, 25), rng.uniform(-42, -24), rng.uniform(0.34, 0.48), 0.09, 20930 + i, 3, rng.uniform(-10, 10))
    for i, (x, h) in enumerate(((-0.95, 1.2), (0.05, 1.5), (0.85, 1.25))):
        b.shard("Fang", Vector((x, 0.12, -0.05)), Vector((rng.uniform(-0.15, 0.15), -0.1, 1)), 0.2, h, sides=6, flute=0.2, twist=0.3, style=T3.slab_ice(20950 + i, 2))
    rubble(b, rng, 5, 0.5, 1.3, 20960, lambda s: T3.slab_ice(s, 2), 0.5, (0.07, 0.13))
    return b


FAM = dict(families=("crystal", "rock"), smoothing=1)
ICE = dict(tris=1000, voxel=0.012, sharp=36, **FAM)
SHORE = dict(tris=800, voxel=0.011, sharp=36, **FAM)
BIG = dict(voxel=0.026, k=1.0, sharp=36, families=("crystal", "rock"))
SETS = {
    "IceRoad_Whole": dict(fn=lambda: ice_road(0), **{**ICE, "tris": 700}),
    "IceRoad_Cracked": dict(fn=lambda: ice_road(1), **ICE),
    "IceRoad_Broken": dict(fn=lambda: ice_road(2), **ICE),
    "IceRoad_Head": dict(fn=ice_road_head, **ICE),
    "Lake_Shore_A": dict(fn=lambda: shore(20301), **SHORE),
    "Lake_Shore_B": dict(fn=lambda: shore(20361), **SHORE),
    "Lake_Shore_OuterCorner": dict(fn=lambda: shore_corner(False, 20401), **{**SHORE, "tris": 800}),
    "Lake_Shore_InnerCorner": dict(fn=lambda: shore_corner(True, 20451), **{**SHORE, "tris": 800}),
    "Lake_Hole": dict(fn=lake_hole, tris=2800, **BIG),
    "Lake_HoleSlush": dict(fn=lake_slush, tris=1500, **BIG),
    "Lake_HoleSkin": dict(fn=lake_skin, tris=220, **BIG),
    "Lake_Shadow": dict(fn=lake_shadow, tris=260, **BIG),
    "Lake_RoadSeal": dict(fn=road_seal, tris=1400, voxel=0.014, sharp=36, **FAM),
}


def main():
    M3.short_blend_names()
    args = C.cli_args()
    out = args.get("preview") or os.path.join(C.REPO, "ArtSource", "Previews", "C3F8e", "Lake")
    os.makedirs(out, exist_ok=True)
    N.run_part(SETS, out, args.get("only"), not args.get("norender"), bool(args.get("turn")), "C3F8e_Lake")


if __name__ == "__main__":
    main()
