"""Dressing for the whole of the Northern Crown: small and mid-size props in five sets, to fill borders and empty ground.
One cell or less each, low enough that a road or a build cell behind it stays readable. Format and helpers from
build_env_north_marks.py, materials from north_styles2.py and north_styles3.py.

- Ice: Decor_IceBoulder (fallen serac blocks), Decor_IceTeeth (a low row of raked fangs), Decor_SnowHummock (three wind-carved waves of snow).
- Stone: Decor_FrostPillar (a waisted rock on a stalk), Decor_SlateHeap (leaves of slate slid into a heap).
- Wreckage: Decor_CrateStack, Decor_PipeWreck (burst pipe with a frozen spill), Decor_SledWreck (a company sled, nose in).
- Growth: Flora_RimeCoral (a fan of flat branches), Flora_ShardBulb (a split husk with dull shards inside), Flora_FrostTongue (low curled tongues).
- Warm, from level 13: Decor_WarmCrack (a low split, dull red light), Decor_SteamVent (a chimney of sinter; the steam is the engine's).
- Cold: Decor_RimeCrack (the same split, cold cyan-violet light; for the ice levels, where nothing may read as lava).

Run: blender --background --factory-startup --python Tools/Blender/build_env_north_dress.py -- --preview <dir> [--only Decor_IceTeeth] [--norender] [--turn]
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
import north_styles3 as T3  # noqa: E402
import s5_kit as S  # noqa: E402
from build_env_north_marks import drift, slate_style, snow_style, wave_ice  # noqa: E402
from build_env_north_marks2 import polar  # noqa: E402
from build_env_north_marks3 import mound  # noqa: E402

rz, rx, ry = N.rz, S.rx, S.ry
Z = Vector((0, 0, 1))


def ice_boulder():
    b = C.PartBuilder()
    for i, (x, y, r, sq, yaw, tip) in enumerate(((-0.1, 0.06, 0.4, 0.85, 15, 12), (0.34, -0.08, 0.24, 0.9, 70, -18), (0.02, -0.3, 0.16, 0.8, 40, 10))):
        S.slab(b, "Block", (x, y, r * sq * 0.62), (r, r * 0.82, r * sq), rz(yaw) @ rx(tip), T3.slab_ice(21000 + i, 3, rim=0.5, grain=3.2), 21000 + i, planes=11, depth=0.34, segments=(26, 16))
    drift(b, 0.05, 0.02, 0.52, 0.4, 0.12, 10, 21010)
    return b


def ice_teeth():
    b = C.PartBuilder()
    rng = np.random.default_rng(21100)
    for k in range(7):
        x = -0.6 + 0.2 * k + rng.uniform(-0.04, 0.04)
        h = (0.32, 0.5, 0.42, 0.72, 0.55, 0.38, 0.24)[k]
        b.shard("Tooth", Vector((x, 0.07 * math.sin(k * 2.2), -0.05)), Vector((0.4 + rng.uniform(-0.1, 0.12), -0.12, 1)), 0.13 + 0.06 * h, h, sides=5, flute=0.18, twist=0.3, bend=(0.1 * h, 0, 0),
                style=T3.slab_ice(21100 + k, 3, grain=3.0))
    b.ellipsoid("Sill", Vector((0.02, 0, 0.0)), (0.76, 0.2, 0.1), style=snow_style(21120), segments=(26, 8), deform=C.chiselled(14, 21120, 0.2))
    return b


def snow_hummock():
    """Three wind-carved waves of old snow, one behind the other: each climbs slowly from the windward side and breaks off in
    an overhanging, ragged lip. The cut face under the lip is blue and layered; slate is left bare at its foot."""
    b = C.PartBuilder()
    snow = snow_style(21200, ridge=10.0)

    def style(s, idx, part):
        snow(s, idx, part)
        p, n = s.p[idx], s.n[idx]
        wall = N.ss(0.45, 0.0, n[:, 2])
        layer = 0.5 + 0.5 * np.sin(p[:, 2] * 85 + 2 * N.vn(p, 4, 21201))
        groove = 0.5 + 0.5 * np.sin(p[:, 1] * 42 + 3 * N.vn(p, 3, 21202))
        top = 1 - wall
        s.albedo[idx] = C.lerp3(s.albedo[idx], np.array((0.46, 0.54, 0.66)), top * (0.25 + 0.35 * groove))
        s.albedo[idx] = C.lerp3(s.albedo[idx], C.lerp3(np.array((0.16, 0.26, 0.4)), np.array((0.42, 0.56, 0.7)), layer), wall * 0.9)
        s.disp[idx] = s.disp[idx] + 0.012 * layer * wall + 0.02 * groove * top

    def wave(x, y, yaw, length, width, height, seed):
        torn = np.random.default_rng(seed).uniform(-1, 1, 12)
        rot = rz(yaw)

        def surf(u, v, over):
            side = 2 * u - 1
            rag = 0.13 * np.interp(u * 11, range(12), torn)
            reach = (1 + rag) * (1 - 0.42 * side * side)      # the lip is furthest in the middle
            k = v * reach
            z = height * (0.3 + 0.7 * k ** 1.3) * (1 - 0.6 * side * side) * N.ss(0.0, 0.22, v) * N.ss(1.0, 0.82, abs(side))
            px = -0.5 * length + length * k
            half = width * (0.8 + 0.2 * math.sin(math.pi * min(1.0, 0.1 + 0.8 * v))) * (1 - 0.3 * N.ss(0.75, 1.0, v))
            if not over:
                cut = N.ss(0.5, 0.8, v)                        # solid at the back, undercut near the lip
                z = -0.06 + (z - 0.075 + 0.06) * cut * 0.9
                px -= 0.05 * cut
            return Vector((x, y, 0)) + rot @ Vector((px, half * side, z))
        b.slab("Wave", lambda u, v: surf(u, v, True), lambda u, v: surf(u, v, False), 30, 22, style=style)
    wave(-0.3, 0.2, 8, 0.95, 0.42, 0.62, 21210)
    wave(0.26, -0.12, -14, 0.8, 0.34, 0.45, 21211)
    wave(-0.28, -0.36, 16, 0.6, 0.24, 0.29, 21212)
    for i, (x, y, r) in enumerate(((0.62, 0.2, 0.16), (0.74, -0.06, 0.1), (0.28, -0.48, 0.12))):
        S.slab(b, "Stone", (x, y, r * 0.4), (r, r * 0.8, r * 0.7), rz(50 * i), slate_style(21220 + i, snow=0.4, bands=30), 21220 + i, planes=9, depth=0.3, segments=(12, 8))
    return b


def frost_pillar():
    b = C.PartBuilder()
    b.tube("Stalk", [Vector((0, 0, -0.06)), Vector((0.04, 0.01, 0.35)), Vector((-0.02, 0.0, 0.75))], [0.27, 0.13, 0.2], sides=9, samples=5, style=slate_style(21300, snow=0.5, bands=26), cap=0.3)
    for i, (z, r, th, dx) in enumerate(((0.72, 0.34, 0.13, 0.0), (0.92, 0.42, 0.14, 0.05), (1.12, 0.3, 0.13, -0.02))):
        S.slab(b, "Cap", (dx, 0.01 * i, z), (r, r * 0.82, th), rz(50 * i) @ rx(4), slate_style(21310 + i, snow=1.0, bands=26, thr=0.4), 21310 + i, planes=11, depth=0.24, segments=(20, 9))
    N.icicles(b, np.random.default_rng(21320), [Vector((math.cos(a) * 0.32 + 0.05, math.sin(a) * 0.26, 0.84)) for a in (-2.4, -1.9, -1.2, -0.6)], (0.14, 0.32), 0.028, 21330)
    for i, (x, y) in enumerate(((0.34, -0.18), (-0.32, 0.1))):
        S.slab(b, "Fallen", (x, y, 0.05), (0.17, 0.13, 0.08), rz(40 * i), slate_style(21340 + i, bands=30), 21340 + i, planes=9, depth=0.3, segments=(12, 8))
    return b


def slate_heap():
    b = C.PartBuilder()
    rng = np.random.default_rng(21400)
    for k in range(9):
        t = k / 8
        a = math.radians(200 * t + 40)
        r = 0.42 * (1 - 0.5 * t)
        S.slab(b, "Leaf", (math.cos(a * 2.3) * r, math.sin(a * 2.3) * r * 0.75, 0.07 + 0.3 * t), (0.34 - 0.1 * t, 0.24 - 0.05 * t, 0.045), rz(rng.uniform(0, 180)) @ rx(rng.uniform(-30, 30)) @ ry(rng.uniform(-22, 22)),
               slate_style(21400 + k, snow=0.9, bands=34, thr=0.6), 21400 + k, planes=8, depth=0.32, segments=(14, 7))
    mound(b, (0.5, 0.4, 0.3), slate_style(21420, snow=0.8, bands=30), 21420, 12, at=(0, 0, 0.0))
    return b


def crate(b, c, size, rot, seed, colour, stripe=False):
    b.ellipsoid("Crate", c, size, rot, style=T.company_style(seed, colour, stripe=stripe, frosted=0.5), segments=(18, 12), deform=E.boxy(seed, 0.16, 4, 0.12))
    for s in (-1, 1):
        b.ellipsoid("Rib", c + rot @ Vector((s * size[0] * 0.62, 0, 0)), (size[0] * 0.09, size[1] * 1.07, size[2] * 1.07), rot, style=T.company_style(seed + 5, (0.2, 0.21, 0.24), frosted=0.5), segments=(8, 12),
                    deform=E.boxy(seed + 5, 0.16, 0))


def crate_stack():
    b = C.PartBuilder()
    crate(b, Vector((-0.14, 0.06, 0.2)), (0.34, 0.24, 0.23), rz(14), 21500, (0.2, 0.3, 0.45))
    crate(b, Vector((0.0, 0.07, 0.55)), (0.26, 0.2, 0.17), rz(-18) @ rx(7), 21510, (0.72, 0.36, 0.09))
    crate(b, Vector((0.44, -0.16, 0.15)), (0.24, 0.2, 0.2), rz(48) @ rx(24), 21520, (0.58, 0.6, 0.62))
    S.slab(b, "Lid", (0.12, -0.36, 0.09), (0.22, 0.17, 0.03), rz(-20) @ rx(26), T.company_style(21530, (0.58, 0.6, 0.62), frosted=0.5), 21530, segments=(14, 8), deform=E.boxy(21530, 0.2, 3, 0.2))
    drift(b, 0.05, 0.02, 0.62, 0.42, 0.13, 8, 21540)
    return b


def pipe_wreck():
    b = C.PartBuilder()
    pipe = T.company_style(21600, (0.34, 0.37, 0.42), frosted=0.45)
    b.tube("Pipe", [Vector((-0.75, 0.1, 0.16)), Vector((-0.3, 0.05, 0.2)), Vector((0.08, 0.0, 0.34))], [0.15, 0.15, 0.15], sides=12, samples=5, style=pipe, cap=0.1)
    b.tube("PipeUp", [Vector((0.42, -0.02, -0.05)), Vector((0.45, 0.02, 0.35)), Vector((0.36, 0.06, 0.68))], [0.15, 0.15, 0.16], sides=12, samples=4, style=pipe, cap=0.1)
    for c, d in ((Vector((-0.46, 0.07, 0.18)), Vector((1, -0.08, 0.06))), (Vector((0.46, 0.0, 0.2)), Vector((0.05, 0.05, 1)))):
        d.normalize()
        b.tube("Flange", [c - d * 0.045, c + d * 0.045], [0.21, 0.21], sides=12, samples=1, style=T.company_style(21610, (0.72, 0.36, 0.09), frosted=0.3), cap=0.05)
    # What ran out of it, frozen where it fell.
    for k, (ex, ey) in enumerate(((0.16, -0.42), (0.28, -0.24), (0.02, -0.26))):
        b.tube("Spill", [Vector((0.08, 0.0, 0.34)), Vector((0.16, -0.08 - 0.05 * k, 0.28)), Vector((ex, ey, 0.0))], [0.09, 0.09, 0.15], sides=7, samples=4, style=wave_ice(21620 + k, glow=0.0, white=0.4))
    b.ellipsoid("Saddle", Vector((-0.5, 0.08, 0.05)), (0.12, 0.24, 0.12), rz(-6), style=T.company_style(21630, (0.2, 0.21, 0.24), frosted=0.4), segments=(12, 8), deform=E.boxy(21630, 0.2, 2, 0.1))
    drift(b, -0.1, 0.12, 0.8, 0.36, 0.13, 5, 21640)
    return b


def sled_wreck():
    b = C.PartBuilder()
    rot = rz(18) @ ry(24)
    c = Vector((0.0, 0.0, 0.3))
    steel = T.company_style(21700, (0.5, 0.2, 0.1), frosted=0.35)
    b.ellipsoid("Deck", c, (0.62, 0.27, 0.05), rot, style=T.company_style(21701, (0.58, 0.6, 0.62), frosted=0.5), segments=(22, 8), deform=E.boxy(21701, 0.2, 4, 0.2))
    for s in (-1, 1):
        y = 0.25 * s
        b.tube("Runner", [c + rot @ Vector((0.66, y, -0.2)), c + rot @ Vector((0.0, y, -0.2)), c + rot @ Vector((-0.6, y, -0.18)), c + rot @ Vector((-0.82, y, 0.02)), c + rot @ Vector((-0.78, y, 0.2))], [0.035] * 5, sides=5,
               samples=4, style=steel)
        for x in (-0.4, 0.3):
            b.tube("Strut", [c + rot @ Vector((x, y, -0.2)), c + rot @ Vector((x, y * 0.9, 0.0))], [0.032, 0.032], sides=5, samples=1, style=steel)
    b.ellipsoid("Drum", c + rot @ Vector((-0.1, 0.02, 0.18)), (0.17, 0.2, 0.17), rot, style=T.company_style(21710, stripe=True, frosted=0.35), segments=(16, 10), deform=E.boxy(21710, 0.4, 0))
    crate(b, c + rot @ Vector((0.28, 0, 0.16)), (0.17, 0.2, 0.14), rot, 21720, (0.2, 0.3, 0.45))
    drift(b, 0.4, 0.06, 0.5, 0.4, 0.18, 12, 21730)
    return b


def rime_coral():
    """A fan of flat forked branches, all in one plane across the wind; pale at the edges, dark bone at the root."""
    b = C.PartBuilder()
    rng = np.random.default_rng(21800)

    def branch(p, ang, ln, r, depth):
        d = Vector((math.sin(math.radians(ang)), rng.uniform(-0.12, 0.12), math.cos(math.radians(ang))))
        q = p + d * ln
        b.tube("Branch", [p - d * r * 0.6, p.lerp(q, 0.5) + Vector((0.02, rng.uniform(-0.02, 0.02), 0)), q], [r, r * 0.8, r * 0.62 if depth else 0.008], sides=6, samples=3,
               style=T3.horn_bone(21800 + len(b.parts), (0.12, 0.1, 0.16), (0.62, 0.66, 0.74), rime=0.5, rings=40.0), flatten=0.5)
        if depth:
            for da in (-rng.uniform(18, 30), rng.uniform(16, 32)):
                branch(q, ang + da, ln * rng.uniform(0.62, 0.8), r * 0.66, depth - 1)
    for x, ang in ((-0.1, -24), (0.06, 10), (0.16, 36)):
        branch(Vector((x, 0.02, -0.03)), ang, 0.4, 0.075, 2)
    mound(b, (0.32, 0.22, 0.1), slate_style(21890, snow=0.5, bands=30), 21890, 9, at=(0.02, 0, 0))
    return b


def shard_bulb():
    """A leathery husk that has split open on dull slate-blue shards: seed or trap, nobody has checked."""
    b = C.PartBuilder()
    for i, (x, y, r, lean) in enumerate(((0.0, 0.04, 0.3, 0), (0.42, -0.12, 0.18, 14))):
        c = Vector((x, y, r * 0.75))
        for k in range(4):
            a = 90 * k + 25 + 40 * i
            d = polar(a)
            pts = [Vector((x, y, -0.03)) + d * r * 0.35, c + d * r * 1.0, c + d * r * 0.95 + Z * r * 0.75, c + d * r * 1.35 + Z * r * 1.25]
            b.tube("Husk", pts, [r * 0.4, r * 0.62, r * 0.42, 0.008], sides=8, samples=5, style=T3.sac_skin(21900 + 8 * i + k, (0.36, 0.22, 0.3), (0.1, 0.06, 0.09)), flatten=0.4)
        for k in range(5):
            d = polar(72 * k + 10, 0.4 if k else 0.0)
            b.shard("Shard", c - Z * r * 0.5, d + Z, r * 0.24, r * (1.9 if k == 0 else 1.45), sides=5, flute=0.2, twist=0.3, style=T3.slab_ice(21930 + 8 * i + k, 3))
    mound(b, (0.4, 0.3, 0.1), slate_style(21960, snow=0.6, bands=30), 21960, 10, at=(0.12, 0, 0))
    return b


def frost_tongue():
    b = C.PartBuilder()
    for i, (deg, ln, lift) in enumerate(((-80, 0.62, 0.3), (-25, 0.55, 0.42), (30, 0.6, 0.34), (95, 0.5, 0.48), (150, 0.58, 0.3), (205, 0.52, 0.4))):
        d = polar(deg)
        pts = [d * 0.04 + Z * 0.02, d * ln * 0.45 + Z * lift, d * ln * 0.85 + Z * lift * 0.75, d * ln + Z * lift * 0.2, d * ln * 0.82 + Z * lift * 0.28]
        I.kite_blade(b, "Tongue", pts, [0.06, 0.12, 0.1, 0.06, 0.008], [0.05, 0.045, 0.035, 0.025, 0.005], d.cross(Z), [None], tongue_style(22000 + i), samples=5)
    mound(b, (0.2, 0.18, 0.12), slate_style(22020, snow=0.3, bands=30), 22020, 9, at=(0, 0, 0))
    return b


def tongue_style(seed):
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        t, _, _ = C.tube_param(part, p)
        rib = 0.5 + 0.5 * np.sin(t * 46)
        col = C.lerp3(np.array((0.13, 0.2, 0.25)), np.array((0.4, 0.5, 0.5)), N.ss(0.1, 0.8, t)) * (0.85 + 0.2 * rib)[:, None]
        col = C.lerp3(col, np.array((0.5, 0.2, 0.22)), 0.6 * N.ss(0.2, -0.5, n[:, 2]))
        frost = N.ss(0.4, 0.8, n[:, 2] + 0.25 * N.vn(p, 8, seed)) * 0.75
        col = C.lerp3(col, N.RIME, frost)
        T.put(s, idx, col, 0.0, 0.006 * rib, 0.78, E.FAM_MEMBRANE, t)
    return style


def warm_crack():
    """The first sign of the heat: a low dark split with melted, refrozen lips and a dull red glow far down."""
    b = C.PartBuilder()
    rng = np.random.default_rng(22100)
    b.tube("Glow", [Vector((-0.55, 0.06, -0.02)), Vector((-0.15, -0.04, 0.02)), Vector((0.25, 0.05, 0.02)), Vector((0.6, -0.04, -0.02))], [0.02, 0.07, 0.06, 0.015], sides=7, samples=5, style=T3.ember_core(22101, 0.0, 0.5, lit=0.6))
    for k in range(10):
        x = -0.6 + 0.135 * k
        side = 1 if k % 2 else -1
        h = rng.uniform(0.1, 0.2)
        S.slab(b, "Lip", (x, side * 0.14 + 0.03 * math.sin(k), h * 0.2), (0.16, 0.11, h), rz(rng.uniform(-25, 25)) @ rx(-side * 14), T3.char_rock(22110 + k, 0.5, 0.0, inner=(x, 0, 0)), 22110 + k, planes=9, depth=0.3, segments=(12, 8))
    for k in range(5):
        x = -0.5 + 0.26 * k
        side = -1 if k % 2 else 1
        b.ellipsoid("Melt", Vector((x, side * 0.3, 0.0)), (0.18, 0.12, 0.07), rz(20 * k), style=wave_ice(22130 + k, glow=0.0, white=0.5), segments=(12, 8), deform=C.chiselled(9, 22130 + k, 0.2))
    return b


def rime_core(seed, z0=0.0, h=2.0, lit=0.6):
    """Cold light deep in a split: a pale cyan heart going violet under a broken black-blue skin of ice."""
    def style(s, idx, part):
        p = s.p[idx]
        skin = N.ss(-0.15, 0.25, N.vn(p, 4.5, seed) + 0.5 * N.ss(z0 + 0.2 * h, z0 + h, p[:, 2]))
        edge = N.ss(0.5, 0.0, np.abs(skin - 0.4))
        col = C.lerp3(np.array((0.55, 0.85, 1.0)), np.array((0.035, 0.045, 0.09)), skin)
        emit = C.lerp3(np.array((0.55, 0.92, 1.0)), np.array((0.45, 0.3, 0.95)), skin) * ((1 - skin) * lit + 0.1 * edge)[:, None]
        T.put(s, idx, col, np.clip(emit, 0, 1), 0.02 * skin, 0.7, E.FAM_ROCK, p[:, 2])
    return style


def rime_crack():
    """The cold twin of the warm crack: the same low split and refrozen lips, a cold cyan-violet light far down."""
    b = C.PartBuilder()
    rng = np.random.default_rng(22300)
    b.tube("Glow", [Vector((-0.55, 0.06, -0.02)), Vector((-0.15, -0.04, 0.02)), Vector((0.25, 0.05, 0.02)), Vector((0.6, -0.04, -0.02))], [0.02, 0.07, 0.06, 0.015], sides=7, samples=5, style=rime_core(22301, 0.0, 0.5, lit=0.7))
    for k in range(10):
        x = -0.6 + 0.135 * k
        side = 1 if k % 2 else -1
        h = rng.uniform(0.1, 0.2)
        S.slab(b, "Lip", (x, side * 0.14 + 0.03 * math.sin(k), h * 0.2), (0.16, 0.11, h), rz(rng.uniform(-25, 25)) @ rx(-side * 14), T3.char_rock(22310 + k, 0.0, 0.9, inner=(x, 0, 0)), 22310 + k, planes=9, depth=0.3, segments=(12, 8))
    for k in range(5):
        x = -0.5 + 0.26 * k
        side = -1 if k % 2 else 1
        b.ellipsoid("Melt", Vector((x, side * 0.3, 0.0)), (0.18, 0.12, 0.07), rz(20 * k), style=wave_ice(22330 + k, glow=0.0, white=0.5), segments=(12, 8), deform=C.chiselled(9, 22330 + k, 0.2))
    return b


def steam_vent():
    """A chimney of grey sinter, open at the top, rust and a dull glow in the throat. The steam is an effect of the engine's."""
    b = C.PartBuilder()
    for i, (x, y, h, r, lean) in enumerate(((0.0, 0.04, 0.72, 0.25, 0.12), (0.34, -0.12, 0.4, 0.17, 0.2), (-0.27, -0.1, 0.28, 0.14, -0.2))):
        ph = np.random.default_rng(22200 + i).uniform(0, 6.28, 3)

        def surf(u, v, over, x=x, y=y, h=h, r=r, lean=lean, ph=ph):
            a = 2 * math.pi * u
            lump = 1 + 0.12 * math.sin(3 * a + ph[0]) + 0.08 * math.sin(6 * a + ph[1] + 6 * v)
            if v < 0.65:
                k = v / 0.65
                rr, z = r * (1.5 - 0.85 * k ** 0.6), h * k
            else:
                k = (v - 0.65) / 0.35
                rr, z = r * (0.65 - 0.4 * k), h * (1 - 0.45 * k)
            if not over:
                rr, z = rr * 0.55 if v < 0.65 else rr * 0.4, z * 0.75 - 0.05
            z += 0.05 * h * math.sin(2 * a + ph[2]) * min(1, v * 2)
            return Vector((x + lean * z + math.cos(a) * rr * lump, y + math.sin(a) * rr * lump, z))
        b.slab("Chimney", lambda u, v: surf(u, v, True), lambda u, v: surf(u, v, False), 26, 20, style=sinter_style(22210 + i, h))
        b.ellipsoid("Throat", Vector((x + lean * h * 0.5, y, h * 0.5)), (r * 0.42, r * 0.42, h * 0.2), style=T3.ember_core(22220 + i, 0.0, h * 3, lit=0.45), segments=(12, 8))
    mound(b, (0.56, 0.42, 0.1), sinter_style(22230, 0.2), 22230, 11, at=(0.03, 0, 0))
    return b


def sinter_style(seed, h):
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        run = N.vn(p * np.array((1, 1, 0.2)), 9, seed)
        lay = 0.5 + 0.5 * np.sin(p[:, 2] * 60 + 2 * N.vn(p, 5, seed + 1))
        col = C.lerp3(np.array((0.3, 0.28, 0.27)), np.array((0.58, 0.55, 0.51)), np.clip(0.4 + 0.35 * lay + 0.3 * run, 0, 1))
        col = C.lerp3(col, np.array((0.5, 0.25, 0.1)), 0.75 * N.ss(0.45, 1.0, p[:, 2] / h + 0.25 * run))
        col = C.lerp3(col, np.array((0.12, 0.08, 0.07)), N.ss(0.15, 0.6, -run) * 0.5)
        T.put(s, idx, col, 0.0, 0.01 * lay + 0.008 * run, 0.86, E.FAM_ROCK, p[:, 2])
    return style


ICE = dict(voxel=0.01, smoothing=1, sharp=36, families=("crystal", "rock"))
STONE = dict(voxel=0.01, smoothing=1)
STEEL = dict(voxel=0.009, smoothing=1, families=("crystal", "rock"))
GROWTH = dict(voxel=0.008, smoothing=1, families=("membrane", "rock"))
DRESS = {
    "Decor_IceBoulder": dict(fn=ice_boulder, tris=700, **ICE),
    "Decor_IceTeeth": dict(fn=ice_teeth, tris=700, **ICE),
    "Decor_SnowHummock": dict(fn=snow_hummock, tris=900, **STONE),
    "Decor_FrostPillar": dict(fn=frost_pillar, tris=900, **STONE),
    "Decor_SlateHeap": dict(fn=slate_heap, tris=900, **STONE),
    "Decor_CrateStack": dict(fn=crate_stack, tris=1000, **STEEL),
    "Decor_PipeWreck": dict(fn=pipe_wreck, tris=1000, **STEEL),
    "Decor_SledWreck": dict(fn=sled_wreck, tris=1100, **STEEL),
    "Flora_RimeCoral": dict(fn=rime_coral, tris=1000, sway=0.9, **GROWTH),
    "Flora_ShardBulb": dict(fn=shard_bulb, tris=1000, **GROWTH),
    "Flora_FrostTongue": dict(fn=frost_tongue, tris=800, sway=0.5, **GROWTH),
    "Decor_WarmCrack": dict(fn=warm_crack, tris=900, **STONE),
    "Decor_SteamVent": dict(fn=steam_vent, tris=900, **STONE),
    "Decor_RimeCrack": dict(fn=rime_crack, tris=900, **STONE),
}


def main():
    args = C.cli_args()
    out = args.get("preview") or os.path.join(C.REPO, "ArtSource", "Previews", "C3F8d", "Dress")
    os.makedirs(out, exist_ok=True)
    N.run_part(DRESS, out, args.get("only"), not args.get("norender"), bool(args.get("turn")), "C3F8d_Dress")


if __name__ == "__main__":
    main()
