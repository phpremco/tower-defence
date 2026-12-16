"""Northern Crown look kit 2 (ruling 271): the landmarks of levels 6 to 10 and one decor prop for each. Format and helpers
from build_env_north_marks.py, materials from north_styles2.py.

Landmarks (about 5 units across, scale 1, pivot on the ground, front on -y):
- Landmark_CairnKings (C3_06 Cairnfield): three cairns stacked the wrong way up, widest at the top, with a hole for an eye.
- Landmark_SeracMaw (C3_07 Blue Crevasse): two leaning walls of blue ice with a black, toothed cleft between them.
- Landmark_Loom (C3_08 Weaver's Hollow): six black ribs bent outward, a wound spindle in the middle, its threads slack or torn.
- Landmark_VeinPit (C3_09 Veinway): a hole ringed by crystal claws that all bend over and point down into it.
- Landmark_RelayMast (C3_10 Relay Nine): the company's mast, snapped and iced in, dish down, one red lamp alive.

Decor: Decor_CairnStone (6), Decor_BlueSerac (7), Flora_ThreadSpindle (8), Decor_VeinCrystal (9), Decor_RelayScrap (10).

Run: blender --background --factory-startup --python Tools/Blender/build_env_north_marks2.py -- --preview <dir>
     [--part decor|landmarks|all] [--only Landmark_Loom] [--norender] [--turn]
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import build_env_north_marks as N  # noqa: E402
import common as C  # noqa: E402
import env_kit as E  # noqa: E402
import ice_kit as I  # noqa: E402
import north_styles2 as T  # noqa: E402
import s5_kit as S  # noqa: E402
from build_env_north_marks import drift, icicles, rubble, slate_style, wave_ice  # noqa: E402

rz = N.rz
Z = Vector((0, 0, 1))


def polar(deg, r=1.0, z=0.0):
    a = math.radians(deg)
    return Vector((math.cos(a) * r, math.sin(a) * r, z))


# ------------------------------------------------------------------------------------------------ 6: Cairnfield

def king(b, rng, x, y, h, count, seed, lean=(0.0, 0.0), eye=None, k=1.0):
    """One upside-down cairn: every stone wider than the one below, each bedded into its neighbour. Returns its top."""
    z = -0.1
    for i in range(count):
        t = i / max(1, count - 1)
        r = k * (0.42 - 0.1 * math.sin(math.pi * min(1.0, t * 1.6)) + 0.72 * t ** 1.9) * rng.uniform(0.94, 1.08)
        th = h / count * rng.uniform(0.95, 1.1)
        c = Vector((x + lean[0] * t * t * h * 0.2 + rng.uniform(-0.05, 0.05), y + lean[1] * t * t * h * 0.2, z + th * 0.5))
        if eye == i:
            # The ring stone: the gap the wind sings in.
            pts = [c + Vector((math.cos(q) * r * 0.75, 0.0, 0.1 + math.sin(q) * 0.5 * k)) for q in np.linspace(-math.pi / 2, 1.5 * math.pi, 11)]
            b.tube("RingStone", pts, [0.24 * k, 0.28 * k, 0.22 * k, 0.26 * k, 0.24 * k], sides=8, samples=4, style=T.cairn_style(seed + i), cap=0.5)
            z += 0.92 * k
            continue
        S.slab(b, "Stone", c, (r, r * 0.8, th * 0.62), rz(rng.uniform(0, 180)) @ S.rx(rng.uniform(-5, 5)),
               T.cairn_style(seed + i, rng.uniform(0.8, 1.15)), seed + i, planes=13, depth=0.22, squash=(0.5, 1.0), segments=(20, 10))
        z += th * 0.9
    return z


def cairn_kings():
    b = C.PartBuilder()
    rng = np.random.default_rng(8101)
    S.slab(b, "Bed", (0.0, 0.1, -0.02), (2.1, 1.05, 0.3), rz(6), T.cairn_style(8102, 0.85, 0.25), 8102, planes=20, depth=0.22,
           squash=(0.6, 1.0), segments=(34, 12))
    for i, (x, y, h, count, lean, eye, k, drops) in enumerate((
            (0.05, 0.1, 3.9, 7, (0.25, -0.1), 3, 1.12, 6), (-1.75, 0.35, 2.7, 6, (-0.5, 0.0), None, 0.88, 4),
            (1.75, -0.25, 1.9, 5, (0.6, 0.0), None, 0.78, 0))):
        top = king(b, rng, x, y, h, count, 8110 + 20 * i, lean, eye, k)
        if drops:
            hang = Vector((x + lean[0] * h * 0.2, y, top - 0.32 * k))
            icicles(b, rng, [hang + Vector((math.cos(a) * 0.72 * k, math.sin(a) * 0.5 * k, 0)) for a in np.linspace(-2.6, -0.4, drops)],
                    (0.3 * k, 0.7 * k), 0.06, 8180 + 10 * i)
    for i, (x, y, yaw) in enumerate(((-0.85, -0.85, 20), (1.1, 0.9, -30), (2.3, -0.75, 60))):
        S.slab(b, "Fallen", (x, y, 0.12), (0.42, 0.32, 0.16), rz(yaw) @ S.rx(12), T.cairn_style(8210 + i), 8210 + i, planes=12,
               depth=0.25, segments=(18, 8))
    drift(b, -0.9, 0.75, 0.9, 0.5, 0.25, 10, 8220)
    rubble(b, rng, 7, 1.9, 2.6, 8230, T.cairn_style, 0.65, (0.1, 0.22))
    return b


# ------------------------------------------------------------------------------------------------ 7: Blue Crevasse

def serac_maw():
    b = C.PartBuilder()
    rng = np.random.default_rng(8301)
    S.slab(b, "Bed", (0.0, 0.2, -0.04), (2.5, 1.15, 0.3), rz(-5), T.serac_style(8302, 0.35), 8302, planes=20, depth=0.25,
           squash=(0.6, 1.0), segments=(34, 12))
    for sx in (-1, 1):
        for i, h in enumerate((4.3, 3.5, 2.5) if sx < 0 else (3.6, 3.1, 1.9)):
            # Tall towers split off a wall: they lean over the cleft, the highest closest to it.
            facets = I.Facets(11, 8310 + 5 * i + sx, 0.3)

            def deform(v, facets=facets, i=i, sx=sx):
                v = facets.deform(v)
                t = (v.z + 1) / 2
                notch = 0.14 * math.sin(v.z * 7 + i * 2 + sx)
                return Vector((v.x * (1.12 - 0.35 * t) + notch * (1 if v.x > 0 else 0.4), v.y * (1.1 - 0.4 * t), v.z + 0.22 * v.x * sx * t ** 3))
            b.ellipsoid("Serac", Vector((sx * (0.95 + 0.72 * i), 0.25 + 0.12 * i, h * 0.46)), (0.62 - 0.05 * i, 0.7 - 0.06 * i, h * 0.54),
                        rz(sx * (10 + 8 * i)) @ S.ry(-sx * (13 - 9 * i)), style=T.serac_style(8310 + 5 * i + sx), segments=(22, 22), deform=deform)
        # Teeth of broken ice along the cleft, pointing at each other.
        for j in range(5):
            z = 0.75 + 0.62 * j
            b.shard("Tooth", Vector((sx * (0.82 - 0.16 * z), -0.12 + 0.08 * (j % 2), z)), Vector((-sx, -0.35, -0.35)), 0.17,
                    0.62 - 0.05 * j, sides=5, flute=0.25, style=T.serac_style(8340 + 6 * j + sx))
    # The dark: a black throat of old ice set back in the cleft.
    S.slab(b, "Throat", (0.0, 0.55, 1.2), (0.95, 0.5, 1.5), rz(0), T.black_ice(8360), 8360, planes=14, depth=0.2, segments=(22, 14))
    for i, (x, y, r, yaw) in enumerate(((-0.75, -0.95, 0.42, 20), (0.5, -1.1, 0.5, -25), (1.7, -0.85, 0.36, 50), (-1.95, -0.75, 0.34, 70))):
        S.slab(b, "Block", (x, y, r * 0.45), (r, r * 0.8, r * 0.8), rz(yaw) @ S.rx(14), T.serac_style(8380 + i), 8380 + i, planes=10,
               depth=0.3, segments=(18, 10))
    rubble(b, rng, 6, 2.0, 2.7, 8390, T.serac_style, 0.6, (0.1, 0.22))
    return b


# ------------------------------------------------------------------------------------------------ 8: Weaver's Hollow

def spin(v):
    """A sphere drawn out to a spindle: fat waist, two long points."""
    rr = math.hypot(v.x, v.y)
    if rr < 1e-5:
        return Vector((0, 0, v.z))
    k = (1 - abs(v.z)) ** 0.75 * 1.25
    return Vector((v.x / rr * k, v.y / rr * k, v.z))


def loom():
    b = C.PartBuilder()
    b.ellipsoid("Mound", Vector((0, 0, -0.05)), (1.5, 1.3, 0.55), style=slate_style(8402, bands=14, snow=0.9), segments=(30, 12),
                deform=C.chiselled(16, 8402, 0.25))
    z0, half = 1.95, 1.55
    b.ellipsoid("Spindle", Vector((0, 0, z0)), (0.62, 0.62, half), style=T.spindle_style(8403, z0, half), segments=(28, 34), deform=spin)
    b.shard("SpindleTip", Vector((0, 0, z0 + half * 0.8)), Vector((0.12, 0, 1)), 0.16, 1.15, sides=6, flute=0.2, style=T.thorn_bone(8404))
    tips = []
    for i, deg in enumerate((-158, -100, -42, 20, 82, 140)):
        h = (2.7, 2.0, 2.5, 3.0, 3.5, 3.2)[i]
        out = polar(deg)
        out.y *= 0.82
        pts = [out * 0.9 - Z * 0.1, out * 1.45 + Z * h * 0.35, out * 1.75 + Z * h * 0.75, out * 2.2 + Z * h, out * 2.65 + Z * h * 0.98]
        b.tube("Rib", pts, [0.3, 0.22, 0.17, 0.12, 0.02], sides=8, samples=6, style=T.rib_style(8410 + i), cap=0.3)
        crv = C.catmull_rom(pts, 8)
        for j, t in enumerate((0.35, 0.55, 0.72)):
            b.shard("Barb", crv[int(t * (len(crv) - 1))], out + Z * 0.7, 0.08, 0.4, sides=5, style=T.thorn_bone(8430 + 4 * i + j))
        tips.append((crv[int(0.9 * (len(crv) - 1))], crv[int(0.62 * (len(crv) - 1))]))
    # What is left of the threads: nothing runs round from rib to rib, so it never reads as a spider's web. Three slack strands
    # still hold the spindle, two run down into the ground, and torn ends trail from the rib tips down the wind (+x).
    foot = Vector((0, 0, z0 - half * 0.55))
    for i, end_z, sag, w in ((0, 1.0, 0.75, 0.06), (3, 0.35, 0.95, 0.07), (4, -0.5, 0.5, 0.05)):
        q, end = tips[i][0], Vector((tips[i][0].x * 0.14, tips[i][0].y * 0.14, z0 + end_z))
        b.tube("Thread", [q, q.lerp(end, 0.35) - Z * sag, q.lerp(end, 0.75) - Z * sag * 0.8, end], [w, w * 0.75, w * 0.8, w], sides=6, samples=5, style=T.thread_style(8450 + i, 0.25), cap=0.3)
    for i, deg, r in ((0, -75, 1.5), (1, 40, 1.45)):
        root = polar(deg, r, -0.05)
        b.tube("Root", [foot, foot.lerp(root, 0.45) - Z * 0.25 + polar(deg + 80, 0.2), root], [0.1, 0.06, 0.09], sides=7, samples=6, style=T.thread_style(8460 + i, 0.3), cap=0.3)
    for i, (ln, lift) in enumerate(((1.0, 0.1), (1.35, 0.3), (0.8, 0.05), (1.1, 0.2), (0.7, 0.35), (1.25, 0.1))):
        q = tips[i][0 if i % 2 == 0 else 1]
        b.tube("TornThread", [q, q + Vector((0.1 * ln, 0.03, -0.35 * ln)), q + Vector((0.3 * ln, -0.04, -0.7 * ln)), q + Vector(((0.45 + lift) * ln, 0.02, -0.95 * ln))],
               [0.05, 0.04, 0.032, 0.006], sides=6, samples=4, style=T.thread_style(8470 + i, 0.1), cap=0.3)
    for i, k in enumerate((0, 2, 4)):
        # Wrapped bundles hang from three ribs.
        c = tips[k][1] - Z * 0.5
        b.ellipsoid("Bundle", c, (0.17, 0.17, 0.5), style=T.spindle_style(8490 + i, c.z, 0.5, 0.0), segments=(14, 14))
    return b


# ------------------------------------------------------------------------------------------------ 9: Veinway

def vein_pit():
    b = C.PartBuilder()
    rng = np.random.default_rng(8501)
    wob = rng.uniform(-1, 1, 13)
    wob[12] = wob[0]

    def rim(u, v, over):
        a = 2 * math.pi * u
        w = float(np.interp(u * 12, range(13), wob))
        # v: 0 outer foot, 0.5 rim, 1 the pit's floor.
        if v < 0.5:
            k = v / 0.5
            r, z = 2.5 - 1.05 * k + 0.16 * w * (1 - k), 0.62 * k ** 0.8 * (1 + 0.25 * w)
        else:
            k = (v - 0.5) / 0.5
            r, z = 1.45 * (1 - k) + 0.04, 0.62 * (1 + 0.25 * w * (1 - k)) * (1 - k) ** 0.6 + 0.05
        return Vector((math.cos(a) * r, math.sin(a) * r * 0.82, z if over else -0.1))
    b.slab("Rim", lambda u, v: rim(u, v, True), lambda u, v: rim(u, v, False), 64, 30, style=T.pit_style(8502))
    # The claws: every crystal on the rim has grown over and points down the hole.
    for i, deg in enumerate((-145, -95, -35, 15, 62, 105, 160)):
        h = (2.1, 1.5, 2.3, 2.9, 3.7, 3.3, 2.7)[i]
        out = polar(deg)
        out.y *= 0.85
        pts = [out * 1.75 - Z * 0.05, out * 2.0 + Z * h * 0.5, out * 1.62 + Z * h * 0.92, out * 0.95 + Z * h * 0.95, out * 0.52 + Z * h * 0.55]
        I.kite_blade(b, "Claw", pts, [0.4, 0.42, 0.34, 0.22, 0.02], [0.3, 0.28, 0.2, 0.13, 0.015], out + Z * 0.2, [None],
                     T.vein_crystal(8510 + i), samples=7)
        side = polar(deg + 24)
        b.shard("Root", side * 1.85 + Z * 0.1, side * 0.5 + Z, 0.22, 0.75 * rng.uniform(0.8, 1.2), sides=6, flute=0.2,
                style=slate_style(8530 + i, bands=16, snow=0.8))
    rubble(b, rng, 6, 2.2, 2.8, 8590, lambda seed: slate_style(seed, bands=16), 0.85, (0.1, 0.22))
    return b


# ------------------------------------------------------------------------------------------------ 10: Relay Nine

def lattice(b, base, top, w0, w1, levels, seed, skip=()):
    """Four legs and crossed braces between two square ends; every brace runs into the legs."""
    base, top = Vector(base), Vector(top)
    axis = (top - base).normalized()
    side = axis.cross(Vector((0, 1, 0.01))).normalized()
    depth = axis.cross(side).normalized()

    def leg(k, t):
        sx, sy = ((1, 1), (1, -1), (-1, -1), (-1, 1))[k % 4]
        w = w0 + (w1 - w0) * t
        return base.lerp(top, t) + side * sx * w + depth * sy * w
    steel = T.company_style(seed, (0.5, 0.2, 0.1))
    for k in range(4):
        b.tube("Leg", [leg(k, 0), leg(k, 0.5), leg(k, 1)], [0.075, 0.07, 0.06], sides=6, samples=3, style=steel, cap=0.2)
    for i in range(levels):
        t0, t1 = i / levels, (i + 1) / levels
        for k in range(4):
            if (i, k) in skip:
                continue
            a, c = (leg(k, t0), leg(k + 1, t1)) if (i + k) % 2 else (leg(k + 1, t0), leg(k, t1))
            for p, q in ((a, c), (leg(k, t1), leg(k + 1, t1))):
                b.tube("Brace", [p, p.lerp(q, 0.5), q], [0.045] * 3, sides=5, samples=2, style=steel, cap=0.2)


def hazard_box(b, centre, radii, rot, band_z, seed):
    """A company container with a hazard band round it."""
    b.ellipsoid("Box", centre, radii, rot, style=T.company_style(seed, (0.2, 0.3, 0.45), frosted=0.55), segments=(24, 14),
                deform=E.boxy(seed, 0.22, 2, 0.08))
    b.ellipsoid("Band", centre + Vector((0, 0, band_z)), (radii[0] * 1.05, radii[1] * 1.06, radii[2] * 0.25), rot,
                style=T.company_style(seed + 1, stripe=True, frosted=0.2), segments=(24, 8), deform=E.boxy(seed + 1, 0.22, 2, 0.08))


def relay_mast():
    b = C.PartBuilder()
    rng = np.random.default_rng(8601)
    b.ellipsoid("Pad", Vector((-0.7, 0.35, 0.0)), (1.35, 1.05, 0.26), style=T.company_style(8602, (0.33, 0.34, 0.36)), segments=(24, 10),
                deform=E.boxy(8602, 0.25, 2, 0.08))
    lattice(b, (-0.7, 0.35, 0.1), (-0.45, 0.3, 3.5), 0.62, 0.36, 4, 8610, skip=((3, 1),))
    # Above the break the mast hangs over, still held by its last legs; the dish has come down beside it.
    lattice(b, (-0.45, 0.3, 3.35), (1.75, -0.05, 2.35), 0.34, 0.2, 3, 8620, skip=((0, 2),))
    b.tube("Antenna", [Vector((1.5, -0.01, 2.46)), Vector((2.1, -0.1, 2.1)), Vector((2.45, -0.15, 1.55))], [0.16, 0.07, 0.03], sides=6,
           samples=4, style=T.company_style(8630))
    icicles(b, rng, [Vector((x, -0.1, 3.02 - 0.45 * (x + 0.1))) for x in np.linspace(0.0, 1.6, 7)], (0.45, 1.05), 0.07, 8640)
    b.tube("LampPost", [Vector((-0.15, -0.05, 3.3)), Vector((-0.3, 0.0, 3.8))], [0.08, 0.07], sides=6, samples=2, style=T.company_style(8641))
    b.ellipsoid("Lamp", Vector((-0.31, 0.0, 3.92)), (0.17, 0.17, 0.22), style=T.lamp_style((1.0, 0.12, 0.06)), segments=(14, 10))
    # The dish: a shallow bowl on its edge, bitten, face to the camera.
    c, rot = Vector((1.35, -0.6, 0.78)), rz(-22) @ S.rx(62)

    def dish(u, v, side):
        a = 2 * math.pi * u
        r = 1.05 * v * (1 - 0.3 * max(0.0, 1 - abs(u - 0.08) / 0.035) - 0.14 * max(0.0, 1 - abs(u - 0.13) / 0.03) + 0.015 * math.sin(u * 91))
        return c + rot @ Vector((math.cos(a) * r, math.sin(a) * r, 0.42 * v * v + side * 0.045))
    b.slab("Dish", lambda u, v: dish(u, v, 1), lambda u, v: dish(u, v, -1), 40, 12, style=T.company_style(8650, (0.7, 0.71, 0.7), frosted=0.35))
    for k in range(3):
        a = 2 * math.pi * k / 3 + 0.4
        b.tube("Strut", [c + rot @ Vector((math.cos(a) * 0.8, math.sin(a) * 0.8, 0.2)), c + rot @ Vector((0, 0, 0.85))], [0.05, 0.05], sides=5,
               samples=2, style=T.company_style(8655 + k, (0.3, 0.3, 0.32)))
    b.ellipsoid("Horn", c + rot @ Vector((0, 0, 0.85)), (0.14, 0.14, 0.18), rot, style=T.company_style(8660, (0.9, 0.46, 0.06)), segments=(12, 8))
    hazard_box(b, Vector((-1.85, -0.4, 0.5)), (0.66, 0.5, 0.56), rz(14), 0.12, 8665)
    drift(b, -1.2, -0.75, 1.05, 0.5, 0.35, 8, 8670)
    drift(b, 1.4, -0.35, 1.0, 0.5, 0.3, -12, 8671)
    for i, (x, y, h) in enumerate(((-0.1, 0.0, 1.2), (-1.2, 0.65, 0.95))):
        b.shard("IceFoot", Vector((x, y, 0.0)), Vector((-0.35, 0.1, 1)), 0.4, h, sides=6, flute=0.25, style=wave_ice(8680 + i, glow=0.1))
    return b


# ------------------------------------------------------------------------------------------------ decor

def cairn_stone():
    b = C.PartBuilder()
    king(b, np.random.default_rng(8701), 0, 0, 1.05, 5, 8710, (0.4, 0), k=0.36)
    for i, (x, y) in enumerate(((0.32, -0.16), (-0.3, 0.12))):
        S.slab(b, "Fallen", (x, y, 0.05), (0.16, 0.12, 0.07), rz(40 * i), T.cairn_style(8730 + i), 8730 + i, planes=10, depth=0.25, segments=(14, 8))
    return b


def blue_serac():
    b = C.PartBuilder()
    for i, (x, y, h, lean) in enumerate(((0.0, 0.05, 1.25, 0.14), (0.27, -0.05, 0.8, 0.3), (-0.26, -0.05, 0.6, -0.25))):
        b.shard("Serac", Vector((x, y, -0.05)), Vector((lean, 0.05, 1)), 0.25 - 0.04 * i, h, sides=5, flute=0.15, twist=0.3,
                profile=lambda t: (0.95 - 0.4 * t) if t < 0.85 else 0.61 * (1 - t) / 0.15, style=T.serac_style(8740 + i))
    drift(b, 0.05, 0.0, 0.42, 0.32, 0.1, 0, 8750)
    return b


def thread_spindle():
    b = C.PartBuilder()
    for i, (x, y, h, lean) in enumerate(((0.0, 0.05, 1.05, 0.1), (0.2, -0.1, 0.7, 0.35), (-0.2, -0.04, 0.55, -0.4))):
        root, top = Vector((x, y, -0.04)), Vector((x + lean * h * 0.5, y, h))
        b.tube("Stalk", [root, root.lerp(top, 0.5), top], [0.035, 0.026, 0.004], sides=7, samples=5, style=T.rib_style(8760 + i))
        c, half = root.lerp(top, 0.62), 0.22 * h + 0.06
        b.ellipsoid("Cocoon", c, (0.085, 0.085, half), style=T.spindle_style(8770 + i, c.z, half, 0.8), segments=(14, 14))
    b.ellipsoid("Root", Vector((0, 0, 0.0)), (0.3, 0.24, 0.1), style=slate_style(8780, bands=20, snow=0.35), segments=(16, 8), deform=C.chiselled(9, 8780, 0.25))
    return b


def vein_crystal_decor():
    b = C.PartBuilder()
    # All lean the same way: the level's veins and crystals agree on a direction (+x).
    for i, (x, y, h, r) in enumerate(((-0.12, 0.05, 1.0, 0.13), (0.1, -0.1, 0.68, 0.1), (-0.3, -0.1, 0.5, 0.085), (0.22, 0.12, 0.45, 0.075))):
        pts = [Vector((x, y, -0.05)), Vector((x - 0.03, y, h * 0.5)), Vector((x + 0.12 * h, y, h * 0.9)), Vector((x + 0.48 * h, y, h * 0.78))]
        I.kite_blade(b, "Claw", pts, [r, r, r * 0.75, 0.008], [r * 0.7, r * 0.65, r * 0.45, 0.006], (-1, 0, 0.3), [None],
                     T.vein_crystal(8790 + i), samples=6)
    b.ellipsoid("Root", Vector((0, 0, 0.0)), (0.42, 0.32, 0.13), style=slate_style(8799, bands=20, snow=0.3), segments=(16, 8), deform=C.chiselled(9, 8799, 0.25))
    return b


def relay_scrap():
    b = C.PartBuilder()
    hazard_box(b, Vector((-0.14, 0.05, 0.2)), (0.28, 0.22, 0.22), rz(18) @ S.rx(9), 0.04, 8800)
    steel = T.company_style(8802, (0.5, 0.2, 0.1))
    b.tube("Girder", [Vector((0.02, -0.12, 0.02)), Vector((0.26, -0.02, 0.42)), Vector((0.5, 0.08, 0.86))], [0.045, 0.045, 0.04], sides=4, samples=3, style=steel)
    b.tube("Cross", [Vector((0.16, -0.06, 0.28)), Vector((0.36, 0.2, 0.3)), Vector((0.5, 0.36, 0.02))], [0.03] * 3, sides=4, samples=3, style=steel)
    drift(b, 0.05, 0.0, 0.5, 0.34, 0.1, 10, 8810)
    return b


DECOR = {
    "Decor_CairnStone": dict(fn=cairn_stone, tris=1000, voxel=0.011, smoothing=1),
    "Decor_BlueSerac": dict(fn=blue_serac, tris=900, voxel=0.01, smoothing=1, sharp=36, families=("crystal", "rock")),
    "Flora_ThreadSpindle": dict(fn=thread_spindle, tris=1100, voxel=0.006, smoothing=1, families=("membrane", "rock"), sway=1.0),
    "Decor_VeinCrystal": dict(fn=vein_crystal_decor, tris=900, voxel=0.008, smoothing=1, sharp=32, families=("crystal", "rock")),
    "Decor_RelayScrap": dict(fn=relay_scrap, tris=1000, voxel=0.009, smoothing=1, families=("crystal", "rock")),
}
LANDMARK = dict(tris=2600, voxel=0.02, k=1.0)
LANDMARKS = {
    "Landmark_CairnKings": dict(fn=cairn_kings, **LANDMARK),
    "Landmark_SeracMaw": dict(fn=serac_maw, sharp=36, families=("crystal", "rock"), **LANDMARK),
    "Landmark_Loom": dict(fn=loom, families=("membrane", "rock"), **LANDMARK),
    "Landmark_VeinPit": dict(fn=vein_pit, sharp=36, families=("crystal", "rock"), **LANDMARK),
    "Landmark_RelayMast": dict(fn=relay_mast, families=("crystal", "rock"), tris=3200, voxel=0.018, k=1.0),
}


def main():
    args = C.cli_args()
    part = args.get("part", "all")
    out = args.get("preview") or os.path.join(C.REPO, "ArtSource", "Previews", "C3F8b", "Marks")
    os.makedirs(out, exist_ok=True)
    for key, table, tag in (("decor", DECOR, "C3F8b_Decor"), ("landmarks", LANDMARKS, "C3F8b_Landmarks")):
        if part in (key, "all"):
            N.run_part(table, out, args.get("only"), not args.get("norender"), bool(args.get("turn")), tag)


if __name__ == "__main__":
    main()
