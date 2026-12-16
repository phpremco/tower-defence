"""Round C3-F8a, Northern Crown look kit 1: four decor props and the landmarks of levels 1 to 5. Round-17 format
(env_kit2.run_assets): Exports/Env/NorthernCrown/North_<Asset>/ with FBX, the four 512 prop maps and a report; pivot
on the ground, one material each, the front on Blender's -y. Matte, layered, sharp-edged: rime and slate, no wet gloss;
the only clear faces are the deep ice of level 3.

Decor (one cell):
- Decor_SlateFin: two or three leaves of dark slate standing on edge, snow blown up their open side.
- Decor_FloePlate: ice plates shoved up by pressure, milky skin, deep blue broken edges.
- Decor_DriftHorn: a drift cut to a sickle round a dark stone; takes the place of the flat Snowdrift plate.
- Decor_RimeFlag: a slate stump with rime grown out sideways in flat feathers, all on the lee side.
- Flora_HoarThorn: a black barbed runner plant, frosted on one side, narrow seed buds with a cold violet light inside.

Landmarks (about 5 units across; placed by a level's LookSpec.Landmark, scale about 1):
- Landmark_FrozenFall (C3_01 Rimefall Landing): a wave of the lake frozen as it broke, curling over a colony lander it caught.
- Landmark_SnowRibs (C3_02 Hoarfrost Gullies): five fins of banded slate in a row, snow blown up between them.
- Landmark_GlassSpire (C3_03 Glasswater): a twisted deep-blue ice spire that broke up through the floes, a shape inside.
- Landmark_WindArch (C3_04 Howling Flats): a black slate crozier wound against the wind, a comb of white rime blades down its lee.
- Landmark_TwinFang (C3_05 Splitfang Col): two split, hooked slate peaks that bite at each other, an icefall pouring out of the gap.

Run: blender --background --factory-startup --python Tools/Blender/build_env_north_marks.py -- --preview <dir>
     [--part decor|landmarks|all] [--only Landmark_WindArch] [--norender] [--turn]
"""

import json
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import bmesh  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import common as C  # noqa: E402
import env_kit as E  # noqa: E402
import env_kit2 as K  # noqa: E402
import ice_kit as I  # noqa: E402
import s5_kit as S  # noqa: E402

CONT = K.Continent("NorthernCrown", "North", {})
ss = C.smoothstep
vn = K.vn
rz = K.rz

SNOW = np.array((0.8, 0.85, 0.92))
SNOW_SHADE = np.array((0.42, 0.52, 0.68))
RIME = np.array((0.74, 0.8, 0.88))
DEEP = np.array((0.02, 0.09, 0.17))
BODY = np.array((0.09, 0.32, 0.46))
CLEAR = np.array((0.26, 0.58, 0.7))
COLD = np.array((0.35, 0.82, 1.0))
RUST = np.array((1.0, 0.36, 0.14))
VIOLET = np.array((0.66, 0.5, 1.0))
SLATE = K.pal((0.25, 0.265, 0.32), (0.135, 0.145, 0.185), (0.035, 0.04, 0.055), (0.02, 0.022, 0.03))


# ------------------------------------------------------------------------------------------------ styles

def slate_style(seed, snow=1.0, bands=9.0, pale=0.5, tilt=(0.25, 0.1), thr=0.5):
    """Split slate: thin beds with hard pale ones between them, cracks across, snow on every step."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        bed = p[:, 2] + tilt[0] * p[:, 0] + tilt[1] * p[:, 1] + 0.08 * vn(p, 1.6, seed)
        wave = np.sin(bed * bands * 2 * math.pi / 2.4)
        hard = ss(0.62, 0.9, wave) * ss(-0.3, 0.3, vn(p, 1.3, seed + 1))
        leaf = 0.5 + 0.5 * np.sin(bed * bands * 11 + 2 * vn(p, 4, seed + 2))
        col = C.lerp3(SLATE["side"], SLATE["top"], ss(-0.1, 0.8, n[:, 2]))
        col = col * (0.78 + 0.22 * leaf + 0.22 * vn(p, 6, seed + 3))[:, None]
        col = C.lerp3(col, np.array((0.44, 0.47, 0.53)), hard * pale)
        crack = (1 - ss(0.0, 0.035, np.abs(vn(p * np.array((1, 1, 0.5)), 5, seed + 4)))) * ss(-0.1, 0.3, vn(p, 2, seed + 5))
        col = C.lerp3(col, SLATE["seam"], crack)
        lying = ss(thr, thr + 0.2, n[:, 2] + 0.16 * vn(p, 5, seed + 6)) * snow
        foot = (1 - ss(0.0, 0.3, p[:, 2] + 0.12 * vn(p, 3, seed + 7))) * min(1.0, snow) * 0.8
        dust = np.clip(lying + foot, 0, 1)
        col = C.lerp3(col, SNOW * (0.92 + 0.1 * vn(p, 18, seed + 8))[:, None], dust)
        s.albedo[idx] = col
        s.emit[idx] = 0.0
        s.disp[idx] = 0.016 * hard + 0.004 * leaf - 0.014 * crack + 0.012 * dust
        s.rough[idx] = np.clip(0.72 + 0.2 * dust, 0, 1)
        s.fam[idx] = E.FAM_ROCK
        s.flow[idx] = bed
    return style


def snow_style(seed, axis=(0.3, 1.0, 0.0), ridge=14.0):
    """Wind-packed snow: combed across the wind, blue where it turns away from the sky."""
    axis = np.asarray(axis, dtype=float)

    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        comb = 0.5 + 0.5 * np.sin(p @ axis * ridge + 2.2 * vn(p, 1.5, seed))
        under = ss(0.45, -0.5, n[:, 2])
        col = SNOW * (0.88 + 0.12 * comb)[:, None] * (1 + 0.05 * vn(p, 20, seed + 1))[:, None]
        col = C.lerp3(col, SNOW_SHADE, np.clip(under * 0.85 + 0.12 * (1 - comb), 0, 1))
        s.albedo[idx] = col
        s.emit[idx] = 0.0
        s.disp[idx] = 0.012 * comb + 0.008 * vn(p, 7, seed + 2)
        s.rough[idx] = 0.9
        s.fam[idx] = (0.0, 0.0, 0.0, 0.0)
        s.flow[idx] = p @ axis
    return style


def wave_ice(seed, glow=0.35, streak=7.0, white=0.5):
    """Water that froze while it ran: long flutes down the run, deep teal in the troughs, white rime on the crests, a
    cold light far inside a few troughs."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        q = p * np.array((1.0, 0.18, 0.14))
        flute = vn(q, streak, seed)
        fine = vn(q, streak * 3.2, seed + 1)
        deep = ss(-0.05, 0.55, -flute)
        crest = ss(0.05, 0.5, flute)
        rime = np.clip(ss(0.35, 0.85, n[:, 2]) * (0.6 + 0.5 * vn(p, 9, seed + 2)) + crest * white, 0, 1)
        col = C.lerp3(CLEAR, BODY, ss(-0.4, 0.5, vn(p, 1.4, seed + 3)))
        col = C.lerp3(col, DEEP, deep * 0.85)
        col = C.lerp3(col, RIME, ss(0.2, 0.6, fine) * 0.3)
        col = C.lerp3(col, SNOW, rime * 0.92)
        lit = deep * ss(0.0, 0.5, vn(p, 1.3, seed + 4)) * glow * (1 - rime)
        s.albedo[idx] = col
        s.emit[idx] = np.clip(COLD[None, :] * lit[:, None], 0, 1)
        s.disp[idx] = 0.045 * flute + 0.01 * fine
        s.rough[idx] = np.clip(0.34 + 0.5 * rime, 0, 1)
        s.fam[idx] = E.FAM_CRYSTAL
        s.flow[idx] = p[:, 2]
    return style


def deep_ice(seed, glow=0.5, rime=0.45, shape=None):
    """Old lake ice: near-black blue you look into, sheets of white fracture at a slant, rime only on ridges and on top.
    `shape` (centre z, half height) paints a dark body with a warm spot inside the ice."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        ridge = np.zeros(len(idx))
        if part.axis is not None:
            _, radius, dist = C.tube_param(part, p)
            ridge = ss(0.78, 1.0, dist / np.maximum(radius, 1e-4))
        cloud = vn(p, 1.5, seed)
        col = C.lerp3(BODY * 0.8, DEEP, ss(-0.5, 0.4, cloud))
        col = C.lerp3(col, CLEAR, ss(0.3, 0.8, vn(p, 2.6, seed + 1)) * 0.5)
        plane = p[:, 2] * 1.7 + p[:, 0] * 1.1 - p[:, 1] * 0.5 + 0.35 * vn(p, 2.2, seed + 2)
        frac = plane * 1.6 % 1.0
        sheet = np.exp(-frac / 0.1) * ss(-0.15, 0.4, vn(p, 1.8, seed + 3))
        crack = (1 - ss(0.0, 0.035, np.abs(vn(p, 3.4, seed + 4)))) * ss(-0.2, 0.3, vn(p, 1.2, seed + 5))
        col = C.lerp3(col, np.array((0.55, 0.78, 0.88)), np.clip(sheet * 0.5 + crack * 0.6, 0, 1))
        top = ss(0.5, 0.95, n[:, 2] + 0.15 * vn(p, 6, seed + 6))
        foot = 1 - ss(0.0, 0.35, p[:, 2] + 0.15 * vn(p, 3, seed + 7))
        frost = np.clip(ridge * ss(-0.2, 0.4, vn(p, 4, seed + 8)) * rime * 1.5 + top * 0.8 + foot * 0.7, 0, 1)
        lit = np.clip(crack * 0.7 + sheet * 0.35, 0, 1) * ss(-0.1, 0.5, vn(p, 1.1, seed + 9)) * (1 - frost) * glow
        emit = COLD[None, :] * lit[:, None]
        if shape is not None:
            z0, half = shape
            a = np.arctan2(p[:, 1], p[:, 0] + 1e-6)
            curl = 0.5 * np.sin((p[:, 2] - z0) / half * 2.2)
            front = np.exp(-((a + math.pi * 0.62 - curl) / 0.42) ** 2)
            body = front * ss(half, half * 0.55, np.abs(p[:, 2] - z0))
            ribs = 0.5 + 0.5 * np.sin((p[:, 2] - z0) * 26 + 5 * a)
            dark = ss(0.35, 0.6, body)
            col = C.lerp3(col, np.array((0.012, 0.02, 0.035)), dark * (0.75 + 0.25 * ribs))
            emit = emit * (1 - dark)[:, None]
            eye = np.exp(-((p[:, 2] - z0 - half * 0.55) / 0.07) ** 2) * ss(0.75, 0.95, front)
            emit = emit + RUST[None, :] * (eye * 0.9)[:, None]
            col = C.lerp3(col, RUST * 0.6, eye)
            frost = frost * (1 - dark)
        col = C.lerp3(col, RIME, frost)
        s.albedo[idx] = col
        s.emit[idx] = np.clip(emit, 0, 1)
        s.disp[idx] = -0.012 * crack + 0.008 * frost
        s.rough[idx] = np.clip(0.2 + 0.6 * frost + 0.1 * crack, 0, 1)
        s.fam[idx] = E.FAM_CRYSTAL
        s.flow[idx] = p[:, 2]
    return style


def rime_style(seed, wind=(1.0, 0.0, 0.0), pale=1.0):
    """Rime: packed feathers laid down the wind, pale on the weather side, violet-blue in the lee, rough as sugar."""
    wind = np.asarray(wind, dtype=float)

    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        along = p @ wind
        across = p - along[:, None] * wind
        feather = vn(across * 7 + along[:, None] * wind * 0.9, 1.0, seed)
        scale = 0.5 + 0.5 * np.sin(along * 12 + 4 * feather)
        lee = ss(-0.2, 0.9, n @ wind)
        under = ss(0.3, -0.6, n[:, 2])
        col = C.lerp3(RIME, SNOW, ss(-0.1, 0.7, n[:, 2])) * (0.84 + 0.16 * scale)[:, None] * pale
        col = C.lerp3(col, np.array((0.36, 0.42, 0.6)), np.clip(0.45 * lee + 0.75 * under, 0, 0.9))
        groove = ss(0.15, 0.5, -feather)
        col = C.lerp3(col, np.array((0.24, 0.36, 0.52)), groove * 0.55)
        s.albedo[idx] = col
        s.emit[idx] = 0.0
        s.disp[idx] = 0.03 * feather + 0.01 * scale
        s.rough[idx] = 0.88
        s.fam[idx] = (0.0, 0.0, 0.4, 0.0)
        s.flow[idx] = along
    return style


# ------------------------------------------------------------------------------------------------ shared shapes

def icicles(b, rng, points, down=(0.2, 0.6), radius=0.05, seed=0):
    """Icicles from points on an underside, rooted inside the piece above (no icicle hangs free)."""
    for k, q in enumerate(points):
        length = rng.uniform(*down)
        q = Vector(q) + Vector((0, 0, 0.08))
        b.tube("Icicle", [q, q + Vector((0, 0, -length * 0.6)), q + Vector((0, 0, -length - 0.08))],
               [radius * rng.uniform(0.9, 1.4), radius * 0.6, 0.006], sides=6, samples=3,
               style=wave_ice(seed + k, glow=0.15, white=0.35), cap=0.2)


def fin_slab(b, name, base, yaw, w, h, thick, lean, style, seed, rake=0.0, jag=0.1, nu=22, nv=26):
    """A standing leaf of rock: local x along its width, leaning along x by `lean` and tipping sideways by `rake`, with
    a ragged top. Returns point(u, v, side), so snow and icicles can sit on it."""
    rng = np.random.default_rng(seed)
    teeth = rng.uniform(-1, 1, 12)
    rot = rz(yaw)
    base = Vector(base)

    def point(u, v, side):
        # A broken comb of points: one high horn, lower steps falling off to both sides.
        top = h * (1 - 1.15 * abs(u - 0.62) ** 0.95) + jag * float(np.interp(u * 11, range(12), teeth))
        x = (u - 0.5) * w * (1.0 - 0.45 * v ** 1.8) + lean * v ** 1.7
        edge = min(1.0, 5 * min(u, 1 - u) + 0.15) * (1 - 0.8 * v)
        return base + rot @ Vector((x, side * thick * edge + rake * v ** 2, top * v - 0.1 * (1 - v)))
    b.slab(name, lambda u, v: point(u, v, -1), lambda u, v: point(u, v, 1), nu, nv, style=style)
    return point


def snow_ramp(b, rng, point, yaw, seed, reach=0.9, climb=0.6):
    """Snow blown up the face that leans to the sky: a hollow ramp, steep against the rock and feathered at its foot,
    with a torn upper edge. The rock above it stays bare."""
    tear = rng.uniform(0.6, 1.1, 10)
    out = rz(yaw) @ Vector((0, 1, 0))

    def top(u):
        return climb * float(np.interp(u * 9, range(10), tear)) * (0.45 + 0.55 * math.sin(math.pi * min(1.0, 0.1 + 0.85 * u)))

    def surface(u, v, over):
        uu = 0.03 + 0.94 * u
        q = point(uu, v * top(uu), 1)
        if not over:
            return q - out * 0.04 * reach
        spill = reach * (0.75 + 0.25 * math.sin(u * 9 + seed)) * (1 - v) ** 1.7 * (0.4 + 0.6 * math.sin(math.pi * min(1.0, max(0.0, u))) ** 0.5)
        return q + out * (spill + 0.035 * reach * (1 - v ** 6))
    b.slab("Ramp", lambda u, v: surface(u, v, True), lambda u, v: surface(u, v, False), 22, 18, style=snow_style(seed))


def rubble(b, rng, count, r0, r1, seed, style, squash=0.7, size=(0.12, 0.28)):
    for i in range(count):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(r0, r1)
        sz = rng.uniform(*size)
        S.slab(b, "Rubble", (math.cos(a) * r, math.sin(a) * r * squash, sz * 0.3), (sz, sz * 0.8, sz * 0.6),
               rz(rng.uniform(0, 360)), style(seed + i), seed + i, planes=8, depth=0.3, segments=(12, 6))


def drift(b, x, y, rx, ry, h, yaw, seed):
    """A drift with a torn outline and a feathered skirt (no egg)."""
    ph = np.random.default_rng(seed).uniform(0, 6.28, 3)

    def deform(v):
        a = math.atan2(v.y, v.x)
        k = 1 + 0.2 * math.sin(2 * a + ph[0]) + 0.16 * math.sin(3 * a + ph[1]) + 0.1 * math.sin(7 * a + ph[2])
        return Vector((v.x * k, v.y * k, abs(v.z) ** 1.9 if v.z > 0 else v.z * 0.3))
    b.ellipsoid("Drift", Vector((x, y, -0.015)), (rx, ry, h), rz(yaw), style=snow_style(seed), segments=(36, 12), deform=deform)


def plate_deform(seed):
    """A flat plate with a broken polygon outline."""
    f = I.Facets(9, seed, 0.28)

    def deform(v):
        flat = f.deform(Vector((v.x, v.y, v.z * 0.01)))
        return Vector((flat.x, flat.y, math.copysign(min(1.0, abs(v.z) * 2.2), v.z)))
    return deform


# ------------------------------------------------------------------------------------------------ decor

def slate_fin():
    b = C.PartBuilder()
    rng = np.random.default_rng(6101)
    drift(b, 0.05, 0.05, 0.46, 0.36, 0.16, 20, 6102)
    for i, (x, y, w, h, lean, yaw) in enumerate(((-0.08, 0.1, 0.62, 1.5, 0.22, 28), (0.16, -0.1, 0.5, 1.05, 0.2, 40),
                                                 (-0.22, -0.16, 0.36, 0.62, 0.1, 18))):
        point = fin_slab(b, "Leaf", (x, y, 0), yaw, w, h, 0.075, lean, slate_style(6110 + i, bands=20, snow=1.1, thr=0.42),
                         6110 + i, rake=-0.16 * h, jag=0.1, nu=14, nv=16)
        if i < 2:
            snow_ramp(b, rng, point, yaw, 6120 + 20 * i, reach=0.34, climb=0.55)
    return b


def floe_plate():
    b = C.PartBuilder()
    drift(b, 0, 0.02, 0.42, 0.34, 0.1, 0, 6202)
    for i, (x, y, yaw, tip, r, z) in enumerate(((-0.1, 0.1, 25, -52, 0.44, 0.26), (0.18, -0.04, -35, -34, 0.36, 0.17),
                                                (-0.16, -0.2, 100, -24, 0.28, 0.1), (0.12, 0.26, 200, -60, 0.26, 0.2))):
        b.ellipsoid("Plate", Vector((x, y, z)), (r, r * 0.8, 0.065), rz(yaw) @ S.rx(tip),
                    style=deep_ice(6210 + i, glow=0.25, rime=0.5), segments=(26, 10), deform=plate_deform(6210 + i))
    return b


def drift_horn():
    """A drift the wind cut to a sickle: a sharp crest between two horns, hollow and blue inside, with the dark stone
    that made it standing in the bend."""
    b = C.PartBuilder()

    def ridge(u, v, over):
        a = math.radians(-35 + 250 * u)
        rise = math.sin(math.pi * min(1.0, max(0.0, u))) ** 0.8
        h = 0.4 * rise * (1 + 0.16 * math.sin(u * 17) + 0.1 * math.sin(u * 41 + 1)) + 0.01
        wide = 0.14 + 0.34 * rise
        # v runs from the outer foot (0) over the crest (0.62) down the hollow face (1); the crest hangs inward.
        if v < 0.62:
            k = v / 0.62
            r, z = 0.44 + wide * (1 - k) ** 1.5, h * k ** 1.7
        else:
            k = (v - 0.62) / 0.38
            r, z = 0.44 - 0.16 * k * rise - 0.04 * math.sin(math.pi * k), h * (1 - k) ** 1.3
        if not over:
            r, z = 0.44 + (r - 0.44) * 0.5, -0.05
        return Vector((math.cos(a) * r * 1.15, math.sin(a) * r * 0.85 - 0.05, z))
    b.slab("Sickle", lambda u, v: ridge(u, v, True), lambda u, v: ridge(u, v, False), 40, 22, style=snow_style(6501, ridge=24.0))
    for i, (x, y, h, lean) in enumerate(((0.02, 0.1, 0.62, 0.25), (0.2, 0.0, 0.4, 0.5), (-0.15, 0.02, 0.33, -0.3))):
        b.shard("Stone", Vector((x, y, -0.04)), Vector((lean, -0.2, 1)), 0.13, h, sides=5, flute=0.25, twist=0.4,
                style=slate_style(6510 + i, bands=24, snow=0.6))
    return b


def rime_flag():
    b = C.PartBuilder()
    rng = np.random.default_rng(6301)
    drift(b, 0.1, 0.0, 0.44, 0.28, 0.12, 0, 6302)
    b.shard("Stump", Vector((-0.1, 0, 0)), Vector((-0.12, 0.05, 1)), 0.2, 1.25, sides=5, flute=0.25, twist=0.7,
            profile=lambda t: (1 - t) ** 0.45 * (0.8 + 0.2 * math.sin(t * 13)), bend=Vector((0.16, 0, 0)),
            style=slate_style(6303, snow=0.4, bands=22))
    for i, z in enumerate((0.3, 0.48, 0.66, 0.82, 0.98, 1.1)):
        length = rng.uniform(0.34, 0.62) * (1.1 - 0.25 * abs(i - 3))
        root = Vector((-0.14 + 0.015 * i, rng.uniform(-0.04, 0.04), z))
        b.tube("Flag", [root, root + Vector((length * 0.55, rng.uniform(-0.05, 0.05), 0.05)),
                        root + Vector((length + 0.1, rng.uniform(-0.1, 0.1), -0.02))], [0.085, 0.07, 0.006], sides=8,
               samples=4, style=rime_style(6310 + i), cap=0.4, flatten=0.45)
    return b


def thorn_style(seed):
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        t, _, _ = C.tube_param(part, p)
        col = C.lerp3(np.array((0.1, 0.06, 0.075)), np.array((0.22, 0.12, 0.12)), ss(0.2, 1.0, t))
        ring = 0.5 + 0.5 * np.sin(t * 44)
        col = col * (0.8 + 0.25 * ring)[:, None]
        frost = ss(0.1, 0.75, -n[:, 0] * 0.8 + n[:, 2] * 0.6 + 0.35 * vn(p, 14, seed))
        col = C.lerp3(col, RIME, frost * 0.85)
        s.albedo[idx] = col
        s.emit[idx] = 0.0
        s.disp[idx] = 0.003 * ring + 0.004 * frost
        s.rough[idx] = 0.85
        s.fam[idx] = E.FAM_MEMBRANE
        s.flow[idx] = t * C.axis_length(part)
    return style


def bud_style(seed):
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        u = C.local_points(part, p)
        rib = 0.5 + 0.5 * np.sin(np.arctan2(u[:, 1], u[:, 0]) * 5)
        lit = ss(0.55, 0.0, rib) * ss(0.9, 0.0, np.abs(u[:, 2]))
        col = C.lerp3(np.array((0.11, 0.06, 0.13)), VIOLET * 0.75, lit)
        frost = ss(0.55, 0.95, n[:, 2])
        col = C.lerp3(col, RIME, frost * 0.8)
        s.albedo[idx] = col
        s.emit[idx] = np.clip(VIOLET[None, :] * (lit * 0.8 * (1 - frost))[:, None], 0, 1)
        s.disp[idx] = 0.008 * rib
        s.rough[idx] = 0.6
        s.fam[idx] = E.FAM_MEMBRANE
        s.flow[idx] = p[:, 2]
    return style


def hoar_thorn():
    b = C.PartBuilder()
    rng = np.random.default_rng(6401)
    b.ellipsoid("Root", Vector((0, 0, 0.02)), (0.13, 0.12, 0.07), style=slate_style(6402, bands=20), segments=(14, 8),
                deform=C.chiselled(9, 6402, 0.25))
    for i in range(5):
        a = i / 5 * 2 * math.pi + rng.uniform(-0.3, 0.3)
        out = Vector((math.cos(a), math.sin(a), 0))
        h, reach = rng.uniform(0.5, 0.85), rng.uniform(0.22, 0.36)
        pts = [out * 0.03, out * reach * 0.7 + Vector((0, 0, h * 0.4)), out * reach + Vector((0, 0, h * 0.8)),
               out * reach * 0.6 + Vector((0.04, 0, h)), out * reach * 0.25 + Vector((0.05, 0, h * 0.9))]
        b.tube("Runner", pts, [0.036, 0.03, 0.024, 0.016, 0.004], sides=8, samples=5, style=thorn_style(6410 + i))
        crv = C.catmull_rom(pts, 8)
        for k, t in enumerate((0.25, 0.42, 0.58, 0.72)):
            q = crv[int(t * (len(crv) - 1))]
            d = (out * rng.uniform(0.2, 1) + out.cross(Vector((0, 0, 1))) * (1 if k % 2 else -1) + Vector((0, 0, 0.5))).normalized()
            b.tube("Thorn", [q, q + d * 0.06, q + d * 0.11 + Vector((0, 0, 0.03))], [0.016, 0.009, 0.001], sides=6,
                   samples=3, style=thorn_style(6430 + 4 * i + k))
        if i % 2 == 0:
            b.ellipsoid("Bud", crv[int(0.8 * (len(crv) - 1))] + Vector((0, 0, -0.06)), (0.034, 0.034, 0.095),
                        style=bud_style(6460 + i), segments=(12, 10),
                        deform=lambda v: Vector((v.x * (0.55 + 0.45 * v.z), v.y * (0.55 + 0.45 * v.z), v.z)))
    return b


# ------------------------------------------------------------------------------------------------ landmarks

def lander_style(seed):
    """Colony hull: off-white plate, a navy band, a hazard belt, frost creeping up from below; one lamp still lit."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        u = C.local_points(part, p)
        a = np.arctan2(u[:, 1], u[:, 0])
        col = np.repeat(np.array((0.66, 0.69, 0.73))[None, :], len(idx), axis=0)
        seam = np.clip((1 - ss(0.0, 0.04, np.abs(((a / (2 * math.pi) * 8) % 1.0) - 0.5))) + (1 - ss(0.0, 0.03, np.abs(u[:, 2] - 0.42))), 0, 1)
        band = ss(0.3, 0.26, np.abs(u[:, 2] + 0.12))
        stripe = ((a / (2 * math.pi) * 12 + u[:, 2] * 1.4) % 1.0) < 0.5
        col = C.lerp3(col, np.array((0.08, 0.16, 0.34)), ss(0.5, 0.56, u[:, 2]) * ss(0.82, 0.76, u[:, 2]))
        belt = np.where(stripe[:, None], np.array((0.92, 0.66, 0.08)), np.array((0.05, 0.05, 0.06)))
        col = C.lerp3(col, belt, band)
        col = C.lerp3(col, np.array((0.1, 0.11, 0.13)), seam * 0.8)
        lamp = ss(0.24, 0.12, np.hypot((a + math.pi * 0.5) * 0.9, u[:, 2] - 0.3))
        frost = ss(0.0, 0.5, 0.5 - p[:, 2] + 0.4 * vn(p, 3, seed)) + ss(0.6, 0.95, n[:, 2]) * ss(-0.2, 0.3, vn(p, 4, seed + 1))
        frost = np.clip(frost, 0, 1) * (1 - lamp)
        col = C.lerp3(col, RIME, frost * 0.9)
        col = C.lerp3(col, np.array((1.0, 0.75, 0.35)), lamp)
        s.albedo[idx] = col
        s.emit[idx] = np.clip(np.array((1.0, 0.72, 0.3))[None, :] * lamp[:, None], 0, 1)
        s.disp[idx] = -0.01 * seam + 0.014 * frost
        s.rough[idx] = np.clip(0.5 + 0.35 * frost, 0, 1)
        s.fam[idx] = E.FAM_CERAMIC
        s.flow[idx] = p[:, 2]
    return style


def strut_style(seed):
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        frost = ss(0.1, 0.8, n[:, 2] + 0.3 * vn(p, 6, seed))
        s.albedo[idx] = C.lerp3(np.array((0.15, 0.17, 0.22)), RIME, frost * 0.8)
        s.emit[idx] = 0.0
        s.disp[idx] = 0.0
        s.rough[idx] = 0.6
        s.fam[idx] = E.FAM_CERAMIC
        s.flow[idx] = p[:, 2]
    return style


def lander(b, hull, rot, seed):
    """A small colony lander (hull, hatch collar, mast, three legs with pads), all parts overlapping."""
    b.ellipsoid("Lander", hull, (0.74, 0.74, 0.82), rot, style=lander_style(seed), segments=(36, 20),
                deform=E.boxy(seed, 0.5, 2, 0.05))
    b.tube("Hatch", [hull + rot @ Vector((0, 0, 0.7)), hull + rot @ Vector((0, 0, 0.98))], [0.36, 0.3], sides=12, samples=2,
           style=strut_style(seed + 1), cap=0.3)
    b.tube("Mast", [hull + rot @ Vector((0.1, 0, 0.9)), hull + rot @ Vector((0.12, 0, 1.55))], [0.045, 0.03], sides=6,
           samples=2, style=strut_style(seed + 2))
    for i, a in enumerate((-100, -20, 60)):
        out = rot @ Vector((math.cos(math.radians(a)), math.sin(math.radians(a)), -0.35))
        foot = hull + out * 1.45
        foot.z = max(foot.z, 0.04)
        b.tube("Leg", [hull + out * 0.55, hull + out * 1.0 + Vector((0, 0, 0.05)), foot], [0.08, 0.065, 0.06], sides=7,
               samples=3, style=strut_style(seed + 4 + i))
        b.ellipsoid("Pad", foot, (0.19, 0.19, 0.07), style=strut_style(seed + 7 + i), segments=(12, 6))


def frozen_fall():
    b = C.PartBuilder()
    rng = np.random.default_rng(7101)
    S.slab(b, "Shelf", (0.0, 0.75, 0.05), (2.5, 1.35, 0.42), rz(-6), slate_style(7102, bands=14), 7102, planes=18,
           depth=0.25, squash=(0.6, 1.0), segments=(34, 12))
    # The wave: a thick sheet whose section rises from behind, throws its crest forward and breaks into fingers.
    sec = C.catmull_rom([Vector((0, 1.45, -0.1)), Vector((0, 1.5, 1.2)), Vector((0, 1.15, 2.5)), Vector((0, 0.35, 3.35)),
                         Vector((0, -0.6, 3.3)), Vector((0, -1.1, 2.65)), Vector((0, -1.12, 2.1))], 8)
    last = len(sec) - 1
    teeth = rng.uniform(0.0, 1.0, 14)

    def height(u):
        return 0.42 + 0.63 * math.exp(-((u - 0.4) / 0.3) ** 2)

    def reach(u):
        tooth = float(np.interp(u * 13, range(14), teeth))
        return min(1.0, 0.52 + 0.4 * math.exp(-((u - 0.42) / 0.27) ** 2) + 0.13 * (tooth - 0.3))

    def sheet(u, v, side):
        t = v * reach(u)
        i = min(int(t * last), last - 1)
        c = sec[i].lerp(sec[i + 1], t * last - i)
        d = (sec[i + 1] - sec[i]).normalized()
        k = height(u)
        th = (0.46 * (1 - 0.8 * v) + 0.05) * (0.45 + 0.55 * min(1.0, 6 * min(u, 1 - u)))
        ripple = 0.1 * math.sin(u * 31 + 2.5 * v) + 0.07 * math.sin(u * 57 + 1.0)
        x = (u - 0.5) * 4.9 * (1 + 0.06 * v) + 0.35 * v * v
        y = 0.35 + (c.y - 0.35) * (0.6 + 0.4 * k) + 0.55 * (2 * u - 0.85) ** 2
        return Vector((x, y, c.z * k)) + Vector((0, -d.z, d.y)) * (side * th * 0.5 + ripple * (1 - 0.4 * v))
    b.slab("Wave", lambda u, v: sheet(u, v, 1), lambda u, v: sheet(u, v, -1), 84, 46,
           style=wave_ice(7110, glow=0.5, streak=4.5, white=0.45))
    # Fingers thrown off the crest, hooked back down; icicles under the lip between them.
    for i, u in enumerate((0.16, 0.25, 0.33, 0.4, 0.47, 0.54, 0.62, 0.7, 0.8)):
        q, q0 = sheet(u, 0.97, 0), sheet(u, 0.8, 0)
        d = (q - q0).normalized()
        w = 0.55 + 0.75 * math.exp(-((u - 0.43) / 0.2) ** 2)
        side = Vector((0.5 * (u - 0.4), 0, 0))
        b.tube("Finger", [q0, q, q + d * 0.3 * w + side * 0.4 + Vector((0, -0.14, 0.04)),
                          q + d * 0.42 * w + side + Vector((0, 0.02, -0.42 * w))], [0.2, 0.19 * w, 0.12 * w, 0.008], sides=8,
               samples=5, style=wave_ice(7120 + i, glow=0.2, streak=6, white=0.6), cap=0.3)
    icicles(b, rng, [sheet(u, 0.86, -0.6) for u in (0.2, 0.29, 0.36, 0.44, 0.5, 0.58, 0.66, 0.74)], (0.35, 0.95), 0.06, 7150)
    # Spray frozen at the crest's back: barbs torn off against the run.
    for i, u in enumerate((0.22, 0.34, 0.42, 0.52, 0.64)):
        b.shard("Barb", sheet(u, 0.62, 0), Vector((rng.uniform(-0.3, 0.3), 0.35, 1.0)), 0.16, rng.uniform(0.7, 1.15), sides=5,
                flute=0.35, bend=Vector((0, 0.35, -0.1)), style=wave_ice(7170 + i, glow=0.2, white=0.7))
    # The lander it caught: tipped on its side under the crest, half sunk in the foot of the wave.
    lander(b, Vector((0.25, -0.75, 0.62)), rz(24) @ S.ry(-26) @ S.rx(18), 7180)
    for i, (x, y, z, r, yaw) in enumerate(((0.75, 0.0, 0.25, (0.95, 0.65, 0.5), 15), (-0.65, -0.1, 0.2, (0.8, 0.55, 0.42), -25))):
        b.ellipsoid("Grip", Vector((x, y, z)), r, rz(yaw), style=wave_ice(7190 + i, glow=0.3, white=0.4), segments=(26, 12),
                    deform=C.chiselled(14, 7190 + i, 0.25))
    rubble(b, rng, 8, 1.7, 2.5, 7195, lambda s_: deep_ice(s_, glow=0.1), 0.7, (0.12, 0.28))
    return b


def snow_ribs():
    b = C.PartBuilder()
    rng = np.random.default_rng(7201)
    S.slab(b, "Bed", (0.0, 0.1, -0.02), (2.75, 1.35, 0.3), rz(-8), slate_style(7202, bands=14, snow=1.2), 7202, planes=20,
           depth=0.22, squash=(0.6, 1.0), segments=(36, 12))
    fins = ((-2.0, 0.45, 1.9, 1.75, 0.45), (-1.05, 0.3, 2.35, 2.9, 0.75), (0.0, 0.1, 2.6, 3.9, 1.0), (1.05, -0.05, 2.3, 3.1, 0.8),
            (1.95, -0.2, 1.75, 1.95, 0.5))
    yaws = [58, 64, 61, 66, 57]
    for i, (x, y, w, h, lean) in enumerate(fins):
        # Each leaf stands across the row, so from the camera the dark face and its white top alternate.
        point = fin_slab(b, "Rib", (x - 0.2, y, 0), yaws[i], w, h, 0.26, lean,
                         slate_style(7210 + i, bands=9, pale=0.9, snow=1.2, tilt=(0.1, 0.45), thr=0.42), 7210 + i, rake=-0.24 * h, jag=0.3)
        snow_ramp(b, rng, point, yaws[i], 7230 + 20 * i, reach=0.85 + 0.08 * h, climb=0.62)
        drift(b, x + 0.35, y - 0.35, 0.62, 0.85, 0.3 + 0.05 * h, -20, 7360 + i)
    rubble(b, rng, 8, 2.0, 2.7, 7390, lambda s_: slate_style(s_, bands=18), 0.6, (0.12, 0.26))
    return b


def glass_spire():
    b = C.PartBuilder()
    rng = np.random.default_rng(7301)
    b.shard("Spire", Vector((0.1, 0.2, -0.1)), Vector((0.07, 0.0, 1.0)), 1.02, 5.3, sides=10, rings=22, twist=2.2, flute=0.34,
            profile=lambda t: (1 - t) ** 0.8 * (0.72 + 0.28 * math.cos(min(1.0, t * 2.4) * math.pi * 1.1) ** 2 + 0.1 * math.sin(t * 17)),
            bend=Vector((-0.45, 0.1, 0)), style=deep_ice(7302, glow=0.7, rime=0.55, shape=(1.75, 0.95)))
    # Three crescents grown round it the other way, each with a saw of needles on its outer edge.
    for i, (deg, h, r) in enumerate(((205, 3.5, 1.15), (330, 2.8, 1.2), (85, 3.1, 1.05))):
        a = math.radians(deg)
        pts = []
        for k in range(6):
            t = k / 5
            aa = a - 1.35 * t
            rr = r * (1.0 + 0.4 * math.sin(math.pi * t) - 0.25 * t)
            pts.append(Vector((0.1 + math.cos(aa) * rr, 0.2 + math.sin(aa) * rr, h * t - 0.1)))
        out = Vector((math.cos(a - 0.6), math.sin(a - 0.6), 0))
        I.kite_blade(b, "Crescent", pts, [0.42, 0.46, 0.38, 0.28, 0.16, 0.02], [0.2, 0.17, 0.13, 0.1, 0.06, 0.01], out, [None],
                     deep_ice(7310 + i, glow=0.6, rime=0.9), samples=6)
        crv = C.catmull_rom(pts, 6)
        for j, t in enumerate((0.3, 0.45, 0.6, 0.74)):
            q = crv[int(t * (len(crv) - 1))]
            b.shard("Needle", q + out * 0.12, out + Vector((0, 0, 0.9)), 0.09, 0.62 - 0.22 * t, sides=5, flute=0.3,
                    style=deep_ice(7330 + 5 * i + j, glow=0.5, rime=0.9))
    # The floes it came up through: slabs thrown outward, hinged on the ice, white on top and blue in the break.
    for i in range(8):
        half = rng.uniform(0.5, 0.72)
        c, rot = S.hinged(i * 45 + rng.uniform(-9, 9), rng.uniform(2.25, 2.6), half, rng.uniform(24, 46), z=0.03)
        b.ellipsoid("Floe", c, (half, half * rng.uniform(0.75, 1.0), 0.14), rot, style=deep_ice(7350 + i, glow=0.45, rime=0.5),
                    segments=(26, 10), deform=plate_deform(7350 + i))
    b.ellipsoid("Root", Vector((0.1, 0.2, -0.05)), (1.75, 1.6, 0.34), style=deep_ice(7370, glow=0.6, rime=0.3), segments=(30, 10),
                deform=C.chiselled(16, 7370, 0.25))
    rubble(b, rng, 8, 2.1, 2.7, 7380, lambda s_: deep_ice(s_, glow=0.2), 0.9, (0.1, 0.22))
    return b


def blade_rime(seed, root=0.16):
    """A rime blade: hard, combed ice laid down the wind (+x). White along its edge and on top, a blue belly, and a dark
    root where it grips the rock, so every blade reads by itself."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        t, _, _ = C.tube_param(part, p)
        comb = 0.5 + 0.5 * np.sin(p[:, 2] * 34 + 2.5 * vn(p * np.array((0.4, 1, 1)), 3, seed))
        col = C.lerp3(np.array((0.62, 0.74, 0.84)), SNOW * 1.06, ss(-0.4, 0.2, n[:, 2]))
        col = col * (0.84 + 0.16 * comb)[:, None]
        col = C.lerp3(col, np.array((0.16, 0.27, 0.42)), ss(-0.3, -0.8, n[:, 2]) * 0.7)
        col = C.lerp3(col, DEEP * 1.4, 1 - ss(root, root + 0.14, t + 0.05 * vn(p, 7, seed + 1)))
        s.albedo[idx] = col
        s.emit[idx] = 0.0
        s.disp[idx] = 0.012 * comb
        s.rough[idx] = 0.75
        s.fam[idx] = (0.0, 0.0, 0.4, 0.0)
        s.flow[idx] = p[:, 0]
    return style


def wind_arch():
    """The Howler: a black crozier of split slate, wound in on itself against the wind, with a comb of long rime blades
    streaming off its back. Dark core, white blades: two values that read at any size."""
    b = C.PartBuilder()
    rng = np.random.default_rng(7401)
    S.slab(b, "Bed", (-0.1, 0.1, 0.0), (1.9, 1.15, 0.36), rz(4), slate_style(7402, bands=14, snow=0.5), 7402, planes=18, depth=0.25,
           squash=(0.6, 1.0), segments=(30, 12))
    path = [(-0.55, 0.15, -0.2), (-1.25, 0.1, 0.9), (-1.5, 0.05, 2.2), (-1.1, 0.0, 3.5), (0.0, 0.0, 4.25), (1.05, 0.0, 3.75),
            (1.3, 0.0, 2.75), (0.75, -0.05, 2.0), (-0.05, -0.1, 2.1), (-0.25, -0.15, 2.7), (0.2, -0.2, 2.95)]
    radii = [0.98, 0.78, 0.7, 0.62, 0.55, 0.47, 0.4, 0.33, 0.25, 0.16, 0.02]
    core = slate_style(7410, bands=7.0, pale=0.3, snow=0.35, tilt=(0.5, 0.1), thr=0.72)
    def black(s, idx, part):
        core(s, idx, part)
        s.albedo[idx] = s.albedo[idx] * np.where(s.albedo[idx].mean(axis=1) > 0.45, 1.0, 0.5)[:, None]
    b.tube("Crozier", path, ledged(radii, 7411, 56, 15.0, 0.2), sides=7, samples=8, style=black, cap=0.3, flatten=0.82)
    crv = C.catmull_rom([Vector(p) for p in path], 8)
    last = len(crv) - 1

    def at(t):
        k = min(int(t * last), last - 1)
        tan = (crv[k + 1] - crv[max(k - 1, 0)]).normalized()
        return crv[k], Vector((-tan.z, 0, tan.x)), tan, float(np.interp(t, np.linspace(0, 1, len(radii)), radii))
    # Thorns of slate on the outer back, pointing into the wind.
    for i, t in enumerate((0.07, 0.14, 0.21, 0.28, 0.35)):
        q, out, tan, r = at(t)
        b.shard("Thorn", q + out * r * 0.5, out + tan * 0.7, 0.26, 0.75 + 0.5 * r, sides=5, flute=0.25, bend=tan * 0.25,
                style=slate_style(7430 + i, bands=15, snow=0.3, thr=0.7))
    # The comb: knife-flat blades off the lee side, longest at the crown, every second one shorter.
    for i in range(13):
        t = 0.1 + 0.5 * i / 12
        q, _, _, r = at(t)
        z = q.z / 4.3
        length = (0.95 + 1.75 * z ** 1.5) * (1.0 if i % 2 == 0 else 0.68) * rng.uniform(0.92, 1.08)
        y = (-0.28 if i % 2 == 0 else 0.22) * r * 1.6
        start = q + Vector((r * 0.35, y, 0))
        end = start + Vector((r * 0.5 + length, y * 0.7, -0.12 * length))
        mid = start.lerp(end, 0.5) + Vector((0, 0, 0.1 * length))
        I.kite_blade(b, "Blade", [start, mid, end], [0.2, 0.24 + 0.06 * z, 0.015], [0.085, 0.07, 0.01], (0, -0.35, 1), [None],
                     blade_rime(7440 + i), samples=6)
    # Two low stones with their own short combs carry the wind's line to the ground.
    for i, (x, y, h) in enumerate(((-1.75, -0.65, 1.15), (1.5, 0.6, 1.0))):
        b.shard("Stone", Vector((x, y, -0.05)), Vector((-0.3, 0.1, 1)), 0.4, h, sides=5, flute=0.2, twist=0.5,
                style=slate_style(7480 + i, bands=16, snow=0.5))
        for j in range(3):
            q = Vector((x - 0.05 - 0.06 * j, y, h * (0.35 + 0.2 * j)))
            I.kite_blade(b, "Blade", [q, q + Vector((0.4, 0, 0.05)), q + Vector((0.85 - 0.1 * j, 0, -0.05))], [0.1, 0.12, 0.01],
                         [0.06, 0.05, 0.01], (0, -0.35, 1), [None], blade_rime(7485 + 3 * i + j), samples=4)
    drift(b, 0.9, -0.1, 1.5, 0.5, 0.3, 2, 7470)
    return b


def fang_profile(seed):
    """Stepped like cleaved slate: each ledge a little wider than the face above it."""
    steps = np.random.default_rng(seed).uniform(-1, 1, 12)

    def profile(t):
        ledge = (t * 6.5) % 1.0
        return (1 - t) ** 0.72 * (0.82 + 0.2 * (1 - ledge) + 0.05 * float(np.interp(t * 11, range(12), steps)))
    return profile


def ledged(radii, seed, count=30, steps=7.0, depth=0.17):
    """Tube radii cut into cleaved ledges: each face steps in and juts out again at the next bed."""
    r = np.interp(np.linspace(0, 1, count), np.linspace(0, 1, len(radii)), radii)
    t = np.linspace(0, 1, count)
    jut = np.random.default_rng(seed).uniform(0.6, 1.2, count)
    return list(r * (1 + depth * (1 - 2 * ((t * steps) % 1.0)) * jut * (1 - t) ** 0.4))


def twin_fang():
    """Two hooked peaks that bite at each other over the col, each split near the top; an icefall pours out between."""
    b = C.PartBuilder()
    rng = np.random.default_rng(7501)
    S.slab(b, "Saddle", (0.0, 0.35, 0.1), (2.75, 1.45, 0.5), rz(5), slate_style(7502, bands=12), 7502, planes=20, depth=0.25,
           squash=(0.6, 1.0), segments=(36, 14))
    fangs = (
        ([(-1.75, 0.45, -0.2), (-2.2, 0.35, 1.3), (-2.1, 0.2, 2.9), (-1.35, 0.0, 4.25), (-0.3, -0.2, 4.75), (0.35, -0.3, 4.45)],
         [1.25, 1.0, 0.82, 0.62, 0.36, 0.015], [(-2.1, 0.3, 2.3), (-2.55, 0.35, 3.5), (-2.35, 0.4, 4.6), (-1.75, 0.35, 5.35)], 1),
        ([(1.75, 0.2, -0.2), (2.15, 0.1, 1.0), (2.05, -0.05, 2.15), (1.5, -0.25, 3.05), (0.8, -0.4, 3.35), (0.3, -0.45, 3.05)],
         [1.15, 0.92, 0.74, 0.55, 0.3, 0.015], [(2.05, 0.05, 1.7), (2.5, 0.1, 2.6), (2.4, 0.15, 3.5), (1.95, 0.1, 4.1)], -1))
    for i, (pts, radii, fork, sx) in enumerate(fangs):
        st = slate_style(7510 + i, bands=6.0, pale=0.75, snow=1.15, tilt=(0.3 * sx, 0.12), thr=0.3)
        b.tube("Fang", pts, ledged(radii, 7510 + i), sides=9, samples=9, style=st, cap=0.3, flatten=0.8)
        b.tube("Fork", fork, ledged([radii[2] * 0.75, radii[2] * 0.62, radii[2] * 0.36, 0.012], 7515 + i, 20, 5.0), sides=8,
               samples=8, style=st, cap=0.3, flatten=0.75)
        # Teeth down the inner edge of the bite.
        crv = C.catmull_rom([Vector(p) for p in pts], 9)
        for j, t in enumerate((0.26, 0.4, 0.53, 0.66, 0.78)):
            k = int(t * (len(crv) - 1))
            tan = (crv[k + 1] - crv[k - 1]).normalized()
            inward = Vector((tan.z * sx, 0, -tan.x * sx)).normalized()
            r = float(np.interp(t, np.linspace(0, 1, len(radii)), radii))
            b.shard("Tooth", crv[k] + inward * r * 0.55, inward + tan * 0.45 + Vector((0, -0.2, 0)), 0.24 * (1.2 - t * 0.7),
                    0.5 + r * 0.75, sides=5, flute=0.2, bend=tan * 0.12, style=slate_style(7530 + 6 * i + j, bands=14, snow=0.5))
        icicles(b, rng, [crv[int(t * (len(crv) - 1))] + Vector((0, 0.0, -0.1)) for t in (0.72, 0.8, 0.88)], (0.5, 0.95), 0.07,
                7600 + 4 * i)
        for j, deg in enumerate((195, 250, 305) if sx > 0 else (235, 290, 345)):
            a = math.radians(deg)
            b.shard("Root", Vector((pts[0][0] + math.cos(a) * 1.0, pts[0][1] + math.sin(a) * 0.95, -0.1)),
                    Vector((-math.cos(a) * 0.45, -math.sin(a) * 0.45, 1.0)), 0.5, rng.uniform(1.1, 1.9), sides=5, rings=10,
                    flute=0.2, profile=fang_profile(7550 + 3 * i + j), style=slate_style(7550 + 3 * i + j, bands=11, snow=1.0))
    # The icefall: over a lip high in the gap, broken by two steps, fanning out at the foot.
    sec = C.catmull_rom([Vector((0, 1.35, 1.0)), Vector((0, 0.95, 2.15)), Vector((0, 0.35, 2.1)), Vector((0, 0.05, 1.45)),
                         Vector((0, -0.4, 1.15)), Vector((0, -0.62, 0.55)), Vector((0, -1.15, 0.3)), Vector((0, -1.75, 0.02))], 7)
    last = len(sec) - 1
    teeth = rng.uniform(0.72, 1.0, 12)

    def sheet(u, v, side):
        t = v * float(np.interp(u * 11, range(12), teeth))
        i = min(int(t * last), last - 1)
        c = sec[i].lerp(sec[i + 1], t * last - i)
        d = (sec[i + 1] - sec[i]).normalized()
        wide = 1.75 + 1.1 * t ** 2
        ripple = 0.1 * math.sin(u * 26 + 1.5 * v) + 0.06 * math.sin(u * 49)
        th = 0.26 * (1 - 0.6 * v) * (0.4 + 0.6 * min(1.0, 6 * min(u, 1 - u)))
        sag = 0.35 * (2 * u - 1) ** 2
        return Vector(((u - 0.5) * wide - 0.05, c.y, max(0.0, c.z - sag * (1 - t)))) + Vector((0, -d.z, d.y)) * (side * th + ripple)
    b.slab("Fall", lambda u, v: sheet(u, v, 1), lambda u, v: sheet(u, v, -1), 48, 44, style=wave_ice(7570, glow=0.4, streak=5.0, white=0.45))
    S.slab(b, "Plug", (0.0, 0.95, 0.8), (1.25, 0.7, 1.05), rz(0), slate_style(7575, bands=10), 7575, planes=14, depth=0.25,
           segments=(24, 12))
    icicles(b, rng, [sheet(u, 0.36, -1) for u in (0.2, 0.35, 0.5, 0.65, 0.8)], (0.35, 0.7), 0.07, 7580)
    rubble(b, rng, 8, 2.2, 2.9, 7595, lambda s_: slate_style(s_, bands=16), 0.65, (0.14, 0.3))
    return b


# ------------------------------------------------------------------------------------------------ tables, checks, previews

DECOR = {
    "Decor_SlateFin": dict(fn=slate_fin, tris=1200, voxel=0.011, smoothing=1),
    "Decor_FloePlate": dict(fn=floe_plate, tris=900, voxel=0.01, smoothing=1, sharp=38, families=("crystal", "rock")),
    "Decor_DriftHorn": dict(fn=drift_horn, tris=900, voxel=0.01, smoothing=2),
    "Decor_RimeFlag": dict(fn=rime_flag, tris=1200, voxel=0.01, smoothing=1),
    "Flora_HoarThorn": dict(fn=hoar_thorn, tris=1300, voxel=0.0055, smoothing=1, families=("membrane", "rock"), sway=0.85),
}

LANDMARK = dict(tris=2600, voxel=0.02, k=1.0)
LANDMARKS = {
    "Landmark_FrozenFall": dict(fn=frozen_fall, families=("crystal", "rock"), **LANDMARK),
    "Landmark_SnowRibs": dict(fn=snow_ribs, **LANDMARK),
    "Landmark_GlassSpire": dict(fn=glass_spire, sharp=32, families=("crystal", "rock"), **LANDMARK),
    "Landmark_WindArch": dict(fn=wind_arch, **LANDMARK),
    "Landmark_TwinFang": dict(fn=twin_fang, sharp=40, families=("rock", "crystal"), **LANDMARK),
}


def pieces(bm):
    """The mesh's separate pieces as vertex lists."""
    seen, out = set(), []
    for start in bm.verts:
        if start in seen:
            continue
        seen.add(start)
        stack, piece = [start], [start]
        while stack:
            for e in stack.pop().link_edges:
                for o in e.verts:
                    if o not in seen:
                        seen.add(o)
                        stack.append(o)
                        piece.append(o)
        out.append(piece)
    return out


def drop_floaters(asset, short, limit=12, ground=0.06):
    """Deletes crumbs (the decimate tears needle tips off) and any piece hanging clear of the ground, and writes the FBX
    and the report's counts again."""
    bm = bmesh.new()
    bm.from_mesh(asset.low.data)
    doomed, kept = [], 0
    for piece in pieces(bm):
        faces = {f for v in piece for f in v.link_faces}
        lowest = min(v.co.z for v in piece)
        if len(faces) < limit or lowest > ground:
            C.log("piece dropped", short, len(faces), "tris, lowest", round(lowest, 3))
            doomed += piece
        else:
            kept += 1
    if doomed:
        bmesh.ops.delete(bm, geom=doomed, context="VERTS")
        bm.to_mesh(asset.low.data)
        asset.low.data.update()
    bm.free()
    name = CONT.name(short)
    folder = os.path.join(CONT.dir, name)
    if doomed:
        C.export_fbx(os.path.join(folder, name + ".fbx"), [asset.low], animated=False)
    path = os.path.join(folder, name + "_report.json")
    with open(path, encoding="utf-8") as f:
        report = json.load(f)
    report["game_tris"] = C.tri_count(asset.low)
    report["loose_pieces"] = {"grounded": kept, "floating": 0}
    with open(path, "w", encoding="utf-8") as f:
        json.dump(report, f, indent=2)
    C.log("pieces", short, "kept", kept, "dropped verts", len(doomed), "tris", report["game_tris"])


def run_part(table, out, only, render, turn, tag):
    C.reset_scene()
    built, _ = K.run_assets(CONT, table, out, only, False, tag)
    for short, asset in built.items():
        drop_floaters(asset, short)
    if render and turn:
        for short, asset in built.items():
            dims = asset.low.dimensions
            S.sheet(CONT.key.lower() + "_" + short.lower(), [asset.low], os.path.join(out, "turn"), max(dims),
                    others=[a.low for a in built.values()], target_z=dims.z * 0.4, elevation=38, ground=(0.3, 0.33, 0.38))
    elif render and built:
        K.asset_previews(CONT, built, out, tag)


def main():
    args = C.cli_args()
    part = args.get("part", "all")
    out = args.get("preview") or os.path.join(C.REPO, "ArtSource", "Previews", "C3F8a", "Marks")
    os.makedirs(out, exist_ok=True)
    for key, table, tag in (("decor", DECOR, "C3F8a_Decor"), ("landmarks", LANDMARKS, "C3F8a_Landmarks")):
        if part in (key, "all"):
            run_part(table, out, args.get("only"), not args.get("norender"), bool(args.get("turn")), tag)


if __name__ == "__main__":
    main()
