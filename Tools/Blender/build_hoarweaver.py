"""Hoarweaver and Hoar Matron (round C3-F8b, ruling 271): the healer of the Northern Crown and its elder, a level boss.

Hoarweaver: a low tripod, slung between three high-kneed legs, so the tall spindle on its back stands alone: a bone shaft,
a star of five bone blades (the whorl), a fat winding of thread with a spring-green light in the gaps and an ice needle on
top. No other creature of the continent carries green, and from the play camera the star wheel and its light stand above
the pack: that is the one to shoot first. Wet dark sinews tie the spindle to the body. Two needle arms draw the thread;
a comb of spinnerets hangs where a mouth would be. Oxblood chitin, near-black belly, frost on what faces the sky.

Hoar Matron: the same animal grown old (built in the same units, then scaled): three spindles, a loom of seven uneven ribs
with slack and torn threads of light standing up behind her, a full brood sac, scythe arms.

Clips (both): Walk, Idle, Hit, Death, Strike (24 frames, impact on 10), Weave (the power: 36 frames, pulse on 18).
Files as the Shiverling: <Name>.fbx + <Name>_LOD1.fbx, maps + Low/, parts Face and Claws (hoarweaver_detail.py).

Run: blender --background --factory-startup --python Tools/Blender/build_hoarweaver.py -- [--matron] [--preview <dir>]
     [--norender] [--nodetail]
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import build_attacks36 as A36  # noqa: E402
import build_insect_gait as IG  # noqa: E402
import build_shardback as SB  # noqa: E402
import chitin as H  # noqa: E402
import common as C  # noqa: E402
import creature_kit2 as K2  # noqa: E402
import ice_kit as I  # noqa: E402
from common import G  # noqa: E402

MATRON = bool(C.cli_args().get("matron")) or os.environ.get("HOAR_MATRON") == "1"
NAME = "HoarMatron" if MATRON else "Hoarweaver"
LOD_NAME = NAME + "_LOD1"
# The Matron is built in the Hoarweaver's units and scaled as a whole at the end.
M = 2.3 if MATRON else 1.0
K = 1.5
GAME_TRIS, LOD_TRIS = (14000, 6000) if MATRON else (5200, 2200)
TEX, LOW_TEX = (2048, 1024) if MATRON else (1024, 512)
VOXEL = 0.0042 if MATRON else 0.0046
FAMILIES = ("chitin", "membrane", "crystal")
UNITY_SCALE = 0.85 if MATRON else 1.0
SPEED = 0.55 if MATRON else 1.1
GREEN = np.array((0.42, 1.0, 0.5))
PAL = H.Palette(top=(0.33, 0.12, 0.11), side=(0.17, 0.055, 0.06), belly=(0.04, 0.018, 0.024), seam=(0.03, 0.01, 0.015),
                dark=(0.065, 0.025, 0.03), glow=tuple(GREEN), eye=(0.8, 1.0, 0.55), membrane=(0.26, 0.06, 0.09),
                bone=(0.56, 0.47, 0.38))
FROST = np.array((0.46, 0.45, 0.5))
BONE, BONE_DARK = np.array((0.58, 0.49, 0.4)), np.array((0.2, 0.13, 0.11))

SIDES = (("L", -1), ("R", 1))
LEG_KEYS = (("L", 1), ("R", 1), ("B", 1))
d = math.radians
X, Yv, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
ss, vn = C.smoothstep, C.value_noise


def legs():
    out = {}
    for side, sx in SIDES:
        names = [f"Leg_{side}1_{s}" for s in ("Coxa", "Femur", "Tibia")]
        out[(side, 1)] = C.Leg(names, G(0.15 * sx, 0.25, 0.08), G(0.64 * sx, 0.0, 0.26), 0.1, 0.42, 0.62, d(34))
    names = [f"Leg_B1_{s}" for s in ("Coxa", "Femur", "Tibia")]
    out[("B", 1)] = C.Leg(names, G(0, 0.25, -0.22), G(0, 0.0, -0.78), 0.1, 0.43, 0.64, d(36))
    return out


# bone name: (base, axis, height, width)
SPINDLES = {"Spindle": (G(0, 0.31, -0.05), G(0, 1.0, -0.12).normalized(), 0.78, 1.0)}
if MATRON:
    SPINDLES = {"Spindle": (G(0, 0.31, -0.05), G(0, 1.0, -0.05).normalized(), 0.92, 1.1),
                "Spindle_L": (G(-0.13, 0.28, -0.1), G(-0.72, 1.0, -0.3).normalized(), 0.66, 0.74),
                "Spindle_R": (G(0.13, 0.28, -0.1), G(0.72, 1.0, -0.3).normalized(), 0.66, 0.74)}


def arm_points(sx):
    """Shoulder, elbow, wrist hook, point: raised like a pair of knitting needles, the points cross-eyed in front."""
    reach = 1.2 if MATRON else 1.0
    return [G(0.13 * sx, 0.25, 0.2), G(0.3 * sx, 0.43 * reach, 0.36), G(0.25 * sx, 0.36 * reach, 0.36 + 0.24 * reach),
            G(0.12 * sx, 0.2, 0.36 + 0.36 * reach)]


# ------------------------------------------------------------------------------------------------ materials

def bone_style(seed, glow=0.0, frost=0.5):
    """Old bone: brown in the grain, worn pale on the edges, frosted above; `glow` lights a seam of marrow."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        u = C.local_points(part, p) if part.axis is None else None
        t = C.tube_param(part, p)[0] if part.axis is not None else np.clip(u[:, 2], 0, 1)
        grain = vn(p * np.array((1.0, 1.0, 0.35)), 48, seed)
        col = C.lerp3(BONE_DARK, BONE, ss(-0.3, 0.6, grain + 1.1 * t - 0.4))
        col = col * (0.9 + 0.12 * vn(p, 14, seed + 1))[:, None]
        marrow = np.exp(-(vn(p * np.array((1, 1, 0.5)), 16, seed + 2) / 0.09) ** 2) * ss(0.1, 0.4, t) * glow
        rime = ss(0.35, 0.85, n[:, 2] + 0.25 * vn(p, 20, seed + 3)) * frost
        col = C.lerp3(col, FROST, rime * 0.8)
        col = C.lerp3(col, GREEN * 0.7, marrow)
        s.albedo[idx] = col
        s.emit[idx] = GREEN[None, :] * marrow[:, None]
        s.disp[idx] = 0.002 * grain + 0.002 * rime
        s.rough[idx] = np.clip(0.6 + 0.25 * rime, 0, 1)
        H.family(s, idx, chitin=0.6, flow=t)
    return style


def winding_style(seed, axis, base, height):
    """The winding: thread laid round and round, slanted one way and then the other, torn open in places; under it the
    wet core burns green. This is the light you aim at."""
    def style(s, idx, part):
        p = s.p[idx]
        u = C.local_points(part, p)
        a = np.arctan2(u[:, 1], u[:, 0])
        h = (p - np.array(base)) @ np.array(axis) / height
        coil = np.sin(h * 150 + 1.0 * a) * 0.55 + 0.5 * np.sin(h * 62 - 2.0 * a + seed)
        tear = ss(0.02, 0.32, vn(u * np.array((1.0, 1.0, 1.5)), 4.2, seed))
        cell = vn(u, 11, seed + 1)
        thread = np.clip(ss(-0.45, 0.05, coil) * (1 - 0.92 * tear) + tear * ss(0.25, 0.0, np.abs(cell)) * 0.7, 0, 1)
        col = C.lerp3(np.array((0.03, 0.1, 0.05)), np.array((0.6, 0.53, 0.47)), thread)
        col = C.lerp3(col, GREEN * 0.9, (1 - thread) * 0.6)
        s.albedo[idx] = col
        s.emit[idx] = GREEN[None, :] * np.clip((1 - thread) * (0.3 + 0.5 * tear * (0.7 + 0.5 * cell)), 0, 1)[:, None]
        s.disp[idx] = 0.006 * thread
        s.rough[idx] = 0.42
        H.family(s, idx, membrane=1.0, flow=h)
    return style


def sinew_style(seed):
    """Wet dark tissue, stretched: long fibres, a green pulse shows where it is thin."""
    def style(s, idx, part):
        p = s.p[idx]
        t, _, _ = C.tube_param(part, p)
        fibre = vn(p * np.array((1.0, 1.0, 0.25)), 60, seed)
        thin = np.exp(-((t - 0.5) / 0.22) ** 2) * ss(0.0, 0.5, vn(p, 18, seed + 1))
        col = C.lerp3(PAL.belly, PAL.membrane, 0.5 + 0.5 * fibre)
        s.albedo[idx] = C.lerp3(col, GREEN * 0.35, thin * 0.6)
        s.emit[idx] = GREEN[None, :] * (thin * 0.35)[:, None]
        s.disp[idx] = 0.003 * fibre
        s.rough[idx] = 0.28
        H.family(s, idx, membrane=1.0, flow=t)
    return style


def sac_style(seed):
    """The brood sac: wine-dark skin with folds; inside lie pale eggs, each with a green yolk."""
    centres = np.random.default_rng(seed).uniform(-1, 1, (60, 3))

    def style(s, idx, part):
        p = s.p[idx]
        u = C.local_points(part, p)
        dist = np.sqrt(((u[:, None, :] - centres[None, :, :]) ** 2).sum(axis=2)).min(axis=1)
        egg = ss(0.3, 0.2, dist) * ss(0.35, -0.2, u[:, 2])
        yolk = ss(0.16, 0.06, dist) * ss(0.35, -0.2, u[:, 2])
        fold = 0.5 + 0.5 * np.sin(u[:, 1] * 12 + 2 * vn(p, 10, seed))
        col = C.lerp3(PAL.belly * 1.2, PAL.membrane, fold)
        col = C.lerp3(col, np.array((0.42, 0.34, 0.3)), egg * 0.7)
        s.albedo[idx] = C.lerp3(col, GREEN * 0.8, yolk)
        s.emit[idx] = GREEN[None, :] * (yolk * 0.8)[:, None]
        s.disp[idx] = 0.005 * fold + 0.004 * egg
        s.rough[idx] = 0.38
        H.family(s, idx, membrane=1.0, flow=u[:, 1] * 0.1)
    return style


def string_style(s, idx, part):
    s.albedo[idx] = np.array((0.55, 0.85, 0.6))
    s.emit[idx] = GREEN * 0.55
    s.disp[idx] = 0.0
    s.rough[idx] = 0.4
    H.family(s, idx, membrane=1.0, flow=0.0)


# ------------------------------------------------------------------------------------------------ model

def spindle(b, name, seed):
    base, axis, h, w = SPINDLES[name]
    side = axis.cross(Vector((0, 1, 0))).normalized()
    fwd = side.cross(axis).normalized()

    def at(t, a=0.0, r=0.0):
        return base + axis * (h * t) + (side * math.cos(a) + fwd * math.sin(a)) * r
    b.shard("Shaft", at(-0.12), axis, 0.062 * w, h * 0.9, sides=8, twist=0.5, flute=0.18,
            profile=lambda t: 0.85 - 0.45 * t, style=bone_style(seed, 0.5), chain=[name])
    # The whorl: five hooked blades round the shaft, all turned the same way. From above it is a star.
    for i in range(5):
        a = math.pi / 2 + 2 * math.pi * i / 5
        r = 0.3 * w
        pts = [at(0.2, a, 0.02), at(0.215, a + 0.16, r * 0.55), at(0.25, a + 0.42, r * 0.95), at(0.31, a + 0.8, r * 1.15)]
        I.kite_blade(b, "Whorl", pts, [0.05 * w, 0.068 * w, 0.05 * w, 0.004], [0.026 * w, 0.024 * w, 0.016 * w, 0.004],
                     at(0, a + 1.2, 1.0) - base, [name], bone_style(seed + 3 + i, 0.22), samples=5)
    c = at(0.56)

    def drawn(v):
        rr = math.hypot(v.x, v.y)
        if rr < 1e-5:
            return Vector((0, 0, v.z))
        k = (1 - abs(v.z)) ** 0.7 * 1.2
        return Vector((v.x / rr * k, v.y / rr * k, v.z))
    b.ellipsoid("Winding", c, (0.128 * w, 0.128 * w, h * 0.32), axis.to_track_quat("Z", "Y").to_matrix(), bone=name,
                style=winding_style(seed + 11, axis, base, h), segments=(26, 24), deform=drawn)
    b.shard("Needle", at(0.76), (axis + fwd * 0.06).normalized(), 0.046 * w, h * 0.42, sides=6, twist=0.7, flute=0.25,
            style=bone_style(seed + 12, 0.9, 1.0), chain=[name])


def arms(b):
    for side, sx in SIDES:
        s0, elbow, wrist, point = arm_points(sx)
        w = 1.35 if MATRON else 1.0
        b.tube("ArmUpper", [s0, s0.lerp(elbow, 0.5) + Vector((0.02 * sx, 0, 0.03)), elbow], [0.048 * w, 0.042 * w, 0.028 * w], sides=10,
               chain=[f"Arm_{side}_1"], style=H.leg(PAL, K, "Femur", spines=3))
        # The needle: a flat bone blade from the elbow to the point; the Matron's is a scythe.
        I.kite_blade(b, "Needle", [elbow, wrist, point], [0.04 * w, 0.052 * w ** 2, 0.004], [0.025 * w, 0.022 * w, 0.004],
                     (0.25 * sx, 0.35, 1.0), [f"Arm_{side}_2"], bone_style(70 + (sx > 0), 0.15, 0.3), samples=8)
        # The drawn thread: from the elbow's spur straight to the point, like a bow string.
        spur = elbow + Vector((0.025 * sx, 0.03, 0.085 * w))
        b.tube("Spur", [elbow, elbow.lerp(spur, 0.6), spur], [0.026 * w, 0.016 * w, 0.005], sides=8, chain=[f"Arm_{side}_2"], style=H.hook(PAL, K))
        b.tube("String", [spur.lerp(elbow, 0.15), spur.lerp(point, 0.5), point.lerp(wrist, 0.12)], [0.0085 * w] * 3, sides=6,
               chain=[f"Arm_{side}_2"], style=string_style)


def build_parts():
    b = C.PartBuilder()
    k = K
    b.ellipsoid("Thorax", G(0, 0.255, 0.04), (0.19, 0.235, 0.105), Matrix.Rotation(d(5), 3, "X"), bone="Body",
                style=H.band_plates(PAL, k, 4, height=0.012, shingle=True, glow=0.25), segments=(56, 26), deform=C.chiselled(26, 11, depth=0.08))
    sac = (0.2, 0.28, 0.16) if MATRON else (0.14, 0.2, 0.105)
    b.ellipsoid("Sac", G(0, 0.225 if not MATRON else 0.25, -0.26), sac, bone="Sac", style=sac_style(21), segments=(40, 24))
    b.ellipsoid("Head", G(0, 0.205, 0.31), (0.155, 0.13, 0.075), Matrix.Rotation(d(14), 3, "X"), bone="Head",
                style=H.band_plates(PAL, k, 2, height=0.008, glow=0.0), segments=(44, 24), deform=C.chiselled(16, 13, depth=0.14))
    # The crest over the eyes: five raked thorns, longest outside (no face at first glance, a crown of splinters).
    for j, x in enumerate((-0.13, -0.07, 0.0, 0.07, 0.13)):
        ln = 0.11 + 0.75 * abs(x)
        base = G(x, 0.245 - 0.12 * abs(x), 0.33)
        b.tube("Crest", [base, base + G(x * 0.5, 0.045, 0.02), base + G(x * 1.1, 0.06 + ln * 0.35, -ln * 0.75)], [0.024, 0.016, 0.0015], sides=8,
               chain=["Head"], style=H.hook(PAL, k, glow=0.5, glow_from=0.75))
    # Spinnerets: four fingers under the head, wet, a bead of light at each tip.
    for j, x in enumerate((-0.075, -0.027, 0.027, 0.075)):
        root = G(x, 0.17, 0.38)
        b.tube("Spinneret", [root, root + G(x * 0.25, -0.035, 0.055), root + G(-x * 0.2, -0.085, 0.06)], [0.022, 0.016, 0.006], sides=8,
               chain=["Head"], style=H.hook(PAL, k, glow=1.0, glow_from=0.6))
    for i, name in enumerate(SPINDLES):
        spindle(b, name, 31 + 20 * i)
    base, axis, h, _ = SPINDLES["Spindle"]
    for i, (x, f) in enumerate(((-0.14, 0.12), (0.14, 0.12), (-0.12, -0.17), (0.12, -0.17))):
        root, top = G(x, 0.3, f), base + axis * h * 0.24
        b.tube("Sinew", [root - Z * 0.02, root.lerp(top, 0.5) - Z * 0.015 + Vector((x * 0.18, 0, 0)), top], [0.034, 0.015, 0.024], sides=8,
               chain=["Body"], style=sinew_style(81 + i))
    b.ellipsoid("Socket", base + Z * 0.0, (0.1, 0.1, 0.05), bone="Body", style=sinew_free(90), segments=(24, 12), deform=C.chiselled(12, 15, depth=0.18))
    arms(b)
    if MATRON:
        loom(b)
    for (side, i), lg in legs().items():
        root, c, kn, f, yaw = lg.joints(lg.root, lg.foot)
        w = 1.25 if MATRON else 1.0
        tip = f + (f - kn).normalized() * 0.018
        b.tube("Coxa", [root, c], [0.062 * w, 0.052 * w], sides=12, chain=[lg.names[0]], style=H.leg(PAL, k, "Coxa"))
        b.tube("Femur", [c, c.lerp(kn, 0.45) + Z * 0.022, kn], [0.046 * w, 0.052 * w, 0.03 * w], sides=12, chain=[lg.names[1]],
               style=H.leg(PAL, k, "Femur", spines=4))
        b.tube("Tibia", [kn, kn.lerp(f, 0.4) + yaw * 0.055 + Z * 0.02, tip], [0.034 * w, 0.026 * w, 0.003], sides=12, chain=[lg.names[2]],
               style=H.leg(PAL, k, "Tibia"))
        for j, (up, back) in enumerate(((0.13, 0.085), (0.07, 0.11))):
            b.tube("KneeSpur", [kn, kn + Z * up * 0.55 - yaw * back * 0.35, kn + Z * up - yaw * back], [0.024 * w, 0.013 * w, 0.0015], sides=8,
                   chain=[lg.names[1]], style=H.hook(PAL, k))
    return b


def sinew_free(seed):
    """The sinew's wet tissue on a lump instead of a tube."""
    def style(s, idx, part):
        p = s.p[idx]
        fibre = vn(p, 30, seed)
        s.albedo[idx] = C.lerp3(PAL.belly, PAL.membrane, 0.5 + 0.5 * fibre)
        s.emit[idx] = GREEN[None, :] * (0.25 * ss(0.2, 0.6, fibre))[:, None]
        s.disp[idx] = 0.004 * fibre
        s.rough[idx] = 0.3
        H.family(s, idx, membrane=1.0, flow=p[:, 2])
    return style


LOOM_RIBS = ((-84, 0.82), (-55, 1.02), (-31, 0.6), (-4, 1.1), (19, 0.9), (51, 0.68), (78, 0.95))


def loom(b):
    """The Matron's loom: seven uneven ribs behind the spindles and the threads she has on them. No thread runs round from rib
    to rib: they hang slack down to the feet of the spindles, and torn ones trail free."""
    ribs = []
    for j, (deg, ln) in enumerate(LOOM_RIBS):
        a = d(deg)
        root = G(0.13 * math.sin(a), 0.3, -0.2)
        out = G(math.sin(a), math.cos(a), -0.35 - 0.2 * (j % 2)).normalized()
        crook = G(0.1 * math.cos(a), 0.0, 0.0) * (1 if j % 2 else -1)
        pts = [root - out * 0.05, root + out * ln * 0.4 + G(0, 0, -0.06) + crook * 0.6, root + out * ln * 0.8 + crook, root + out * ln + G(0.05 * math.sin(a), -0.04, 0.14)]
        b.tube("LoomRib", pts, [0.046, 0.034, 0.024, 0.002], sides=9, samples=6, chain=["Body"], style=bone_style(110 + j, 0.5, 0.7))
        ribs.append(C.catmull_rom(pts, 8))

    def on(j, t):
        return ribs[j][int(t * (len(ribs[j]) - 1))]
    # Slack threads, rib to the foot of a spindle (the foot does not move when the spindle turns).
    for j, t, name, sag in ((0, 0.8, "Spindle_L", 0.12), (1, 0.9, "Spindle_L", 0.2), (3, 0.88, "Spindle", 0.16), (4, 0.75, "Spindle_R", 0.22), (6, 0.85, "Spindle_R", 0.1)):
        base, axis, h, _ = SPINDLES[name]
        p, q = on(j, t), base + axis * h * 0.12 + G(0, 0, -0.05)
        b.tube("LoomThread", [p, p.lerp(q, 0.3) - Z * sag, p.lerp(q, 0.7) - Z * sag * 0.75, q], [0.0105, 0.0085, 0.0085, 0.0105], sides=6, samples=5, chain=["Body"], style=string_style)
    # Torn threads: they hang from a rib and end in the air.
    for j, t, ln in ((1, 0.68, 0.3), (2, 0.92, 0.36), (3, 0.64, 0.24), (5, 0.9, 0.42), (6, 0.6, 0.26), (0, 0.55, 0.22)):
        p = on(j, t)
        b.tube("LoomThread", [p, p + G(0.02, -0.4 * ln, -0.03), p + G(-0.03, -0.75 * ln, -0.1), p + G(0.01, -ln, -0.2)], [0.0105, 0.009, 0.008, 0.005], sides=6, samples=4,
               chain=["Body"], style=string_style)


def frost_extra(builder):
    """The weathering of every insect plus matte frost on what faces the sky; spindles and threads keep their own."""
    weather = H.weathering(K, scratches=0.7, dust=0.15, markings=PAL.dark, marking_amount=0.45)
    own = [p.pid for p in builder.parts if p.name in ("Winding", "Whorl", "Shaft", "Needle", "String", "LoomRib", "LoomThread", "Sac")]

    def extra(s, pid):
        weather(s, pid)
        up = ss(0.3, 0.9, s.n[:, 2])
        patch = vn(s.p, 7, 301) + 0.5 * vn(s.p, 22, 302) + 0.25 * vn(s.p, 70, 303)
        frost = up * ss(0.15, 0.5, patch) * (1 - ss(0.05, 0.2, s.emit.max(axis=1))) * ~np.isin(pid, own)
        s.albedo = C.lerp3(s.albedo, FROST * (0.9 + 0.2 * vn(s.p, 50, 304))[:, None], frost * 0.7)
        s.rough = np.clip(s.rough + 0.25 * frost, 0.08, 0.96)
        s.disp += 0.002 * frost
    return extra


def bones():
    out = [("Root", G(0, 0, 0), G(0, 0, 0.15), None, True),
           ("Body", G(0, 0.25, -0.14), G(0, 0.26, 0.2), "Root", True),
           ("Head", G(0, 0.21, 0.2), G(0, 0.2, 0.42), "Body", True),
           ("Sac", G(0, 0.25, -0.12), G(0, 0.22, -0.44), "Body", True)]
    for name, (base, axis, h, _) in SPINDLES.items():
        out.append((name, base, base + axis * h, "Body", True))
    for side, sx in SIDES:
        s0, elbow, _, point = arm_points(sx)
        out += [(f"Arm_{side}_1", s0, elbow, "Body", True), (f"Arm_{side}_2", elbow, point, f"Arm_{side}_1", True)]
    for lg in legs().values():
        out += lg.rest_bones("Body")
    return out


RIGID = {"Shaft", "Whorl", "Winding", "Needle", "String", "Spur", "LoomRib", "LoomThread"}
LOD_DROP = {f"Leg_{s}{i}_Coxa": f"Leg_{s}{i}_Femur" for s, i in LEG_KEYS}
LOD_AIMS = {f"Leg_{s}{i}_Femur": (f"Leg_{s}{i}_Coxa", f"Leg_{s}{i}_Femur") for s, i in LEG_KEYS}


# ------------------------------------------------------------------------------------------------ animation

def body_specs(offset=None, roll=0.0, yaw=0.0, pitch=0.0, head=0.0, head_yaw=0.0, sac=0.0, twist=0.0, lean=0.0, sway=0.0,
               lift=(0.0, 0.0), draw=(0.0, 0.0)):
    """twist turns the spindles about their own axes; lift raises an arm (left, right), draw pulls its needle back."""
    specs = {"Root": {"rot": []},
             "Body": {"rot": [(Z, yaw), (Yv, roll), (X, pitch)], "loc": offset or Vector((0, 0, 0))},
             "Head": {"rot": [(X, head), (Z, head_yaw)]},
             "Sac": {"rot": [(X, sac), (Z, -yaw * 1.5)]}}
    for j, (name, (_, axis, _, _)) in enumerate(SPINDLES.items()):
        specs[name] = {"rot": [(axis, twist * (1 if j == 0 else -0.8)), (X, lean), (Yv, sway * (1 if j == 0 else 0.6))]}
    for j, (side, sx) in enumerate(SIDES):
        specs[f"Arm_{side}_1"] = {"rot": [(X, -lift[j]), (Z, sx * draw[j] * 0.35)]}
        specs[f"Arm_{side}_2"] = {"rot": [(X, -draw[j]), (Z, sx * draw[j] * 0.2)]}
    return specs


def place_legs(poser, specs, feet):
    pose = poser.solve(specs)
    body = pose["Body"] @ poser.rest["Body"].inverted()
    for key, lg in legs().items():
        specs.update(lg.pose(poser, body @ lg.root, feet[key]))
    return specs


def rest_feet():
    return {k: lg.foot for k, lg in legs().items()}


CYCLES, CYCLE_FRAMES, CYCLE_DISTANCE, DUTY, LIFT = 2, (30 if MATRON else 24), 0.5, 0.68, 0.09
WALK_DISTANCE = CYCLES * CYCLE_DISTANCE


class TripodGait(IG.Gait):
    """One leg after the other with long stands: it never hurries, it keeps the spindle level."""

    def __init__(self):
        super().__init__(legs(), {("L", 1): 0.0, ("R", 1): 0.35, ("B", 1): 0.68}, CYCLES, DUTY, LIFT, WALK_DISTANCE, 71)

    def feet(self, u):
        out = {}
        for key, lg in self.legs.items():
            fwd, up, side, _ = self.schedules[key].foot(u)
            sx = {"L": -1, "R": 1, "B": 0}[key[0]]
            out[key] = lg.foot + Vector((side * sx, -fwd, up))
        return out


def knit(w, phase=0.0):
    """The needles' little work: one lifts while the other draws."""
    return (d(7) * math.sin(w + phase), -d(7) * math.sin(w + phase)), (d(9) * (0.5 + 0.5 * math.sin(w + phase + 1.2)), d(9) * (0.5 - 0.5 * math.sin(w + phase + 1.2)))


def walk_spec(poser):
    gait = TripodGait()

    def spec(t, f):
        w, clip = 2 * math.pi * CYCLES * t, 2 * math.pi * t
        lift, draw = knit(2 * clip)
        specs = body_specs(offset=Vector((0.014 * math.sin(w + 0.4), -0.01 * math.sin(w - 1.2), 0.014 * math.sin(w + 2.2) - 0.006)),
                           roll=d(3.2) * math.sin(w + 0.3), yaw=-d(2.5) * math.sin(w - 0.2), pitch=d(1.8) * math.sin(w + 1.6),
                           head=d(3) * math.sin(w + 2.6), head_yaw=d(4) * math.sin(clip), sac=d(5) * math.sin(w - 1.4),
                           twist=d(26) * math.sin(clip), lean=d(3.5) * math.sin(w + 0.6), sway=-d(4.5) * math.sin(w - 0.1), lift=lift, draw=draw)
        return place_legs(poser, specs, gait.feet(t))
    return CYCLES * CYCLE_FRAMES, spec, True


def idle_spec(poser):
    def spec(t, f):
        w = 2 * math.pi * t
        lift, draw = knit(3 * w)
        specs = body_specs(offset=Vector((0, 0, 0.009 * math.sin(w) - 0.004)), roll=d(1.5) * math.sin(w), pitch=d(1.2) * math.sin(2 * w),
                           head=d(4) * math.sin(2 * w + 1), head_yaw=d(11) * math.sin(w), sac=d(5) * math.sin(2 * w), twist=d(34) * math.sin(w),
                           lean=d(2.5) * math.sin(w + 1), sway=d(2.5) * math.sin(w + 0.4), lift=lift, draw=draw)
        return place_legs(poser, specs, rest_feet())
    return 72, spec, True


def hit_spec(poser):
    def spec(t, f):
        k = 0.0 if t >= 1 else K2.recoil(t)
        specs = body_specs(offset=Vector((0, 0.035 * k, 0.012 * k)), pitch=-d(8) * k, head=-d(13) * k, sac=d(9) * k, lean=d(13) * k,
                           sway=d(6) * k, twist=d(14) * k, lift=(d(16) * k, d(10) * k), draw=(d(20) * k, d(26) * k))
        return place_legs(poser, specs, rest_feet())
    return 12, spec, False


def death_spec(poser):
    """The hind leg gives way, the body sits down, the front legs slide apart and the spindle topples over backwards."""
    def spec(t, f):
        jerk = math.sin(math.pi * min(1.0, t / 0.18)) if t < 0.18 else 0.0
        fall = K2.ease(0.12, 0.5, t)
        topple = K2.ease(0.3, 0.72, t) ** 1.5
        bounce = math.exp(-max(0.0, t - 0.72) * 14) * math.sin((t - 0.72) * 40) if t > 0.72 else 0.0
        twitch = math.exp(-max(0.0, t - 0.6) * 6) * math.sin(t * 55) if t > 0.6 else 0.0
        specs = body_specs(offset=Vector((0, 0.03 * jerk, 0.025 * jerk - 0.135 * fall)), pitch=-d(7) * jerk + d(5) * fall, roll=d(7) * fall,
                           head=d(13) * fall + d(3) * twitch, sac=-d(8) * fall, lean=-d(8) * jerk + (d(38) if not MATRON else d(22)) * topple + d(4) * bounce,
                           sway=d(24) * topple, twist=d(55) * topple, lift=(-d(34) * fall, -d(26) * fall),
                           draw=(d(20) * fall + d(4) * twitch, d(12) * fall))
        feet = {}
        for i, (key, lg) in enumerate(legs().items()):
            let_go = K2.ease(0.08 + 0.06 * (2 - i), 0.5 + 0.06 * (2 - i), t)
            out = Vector((lg.foot.x - lg.root.x, lg.foot.y - lg.root.y, 0)).normalized()
            feet[key] = lg.foot + out * 0.2 * let_go + Vector((0, 0, 0.05 * math.sin(math.pi * let_go)))
        return place_legs(poser, specs, feet)
    return 40, spec, False


def strike_spec(poser):
    """Both needles up and back, then down through the target together, the body thrown after them."""
    bt = A36.Beat()
    base = poser.solve(idle_spec(poser)[1](0.0, 0))

    def spec(t, f):
        r, c = bt.r(f), bt.coil(f)
        e = max(0.0, r)
        specs = body_specs(offset=Vector((0, -0.11 * r + 0.03 * c, 0.03 * c - 0.02 * e)), pitch=d(8) * e - d(8) * c, head=d(8) * e - d(9) * c,
                           sac=-d(6) * e + d(6) * c, lean=-d(10) * e + d(9) * c, lift=(d(48) * c - d(24) * e, d(40) * c - d(26) * e),
                           draw=(d(26) * c - d(20) * e, d(30) * c - d(16) * e))
        pose = A36.blend_poses(poser, base, poser.solve(place_legs(poser, specs, rest_feet())), bt.envelope(f))
        return {n: {"abs": m} for n, m in pose.items()}
    return 24, spec, False


WEAVE_FRAMES, WEAVE_PULSE = 36, 18


def weave_spec(poser):
    """The power: it plants itself, rears the spindle up, winds it back and lets it whip round on the pulse frame while
    both arms fling wide. Starts and ends on Idle's first frame."""
    base = poser.solve(idle_spec(poser)[1](0.0, 0))

    def spec(t, f):
        wind = K2.ease(0.0, 0.42, t) * (1 - K2.ease(0.42, 0.52, t))
        burst = K2.ease(0.42, 0.52, t) * (1 - K2.ease(0.6, 1.0, t))
        ring = math.exp(-max(0.0, t - 0.5) * 9) * math.sin((t - 0.5) * 46) if t > 0.5 else 0.0
        specs = body_specs(offset=Vector((0, 0.0, -0.045 * wind + 0.055 * burst)), pitch=d(5) * wind - d(7) * burst, head=d(9) * wind - d(16) * burst,
                           sac=d(9) * wind - d(9) * burst, twist=-d(80) * wind + d(75) * burst + d(8) * ring, lean=d(7) * wind - d(4) * burst + d(3) * ring,
                           lift=(d(12) * wind + d(44) * burst,) * 2, draw=(-d(18) * wind + d(34) * burst + d(4) * ring,) * 2)
        pose = A36.blend_poses(poser, base, poser.solve(place_legs(poser, specs, rest_feet())), K2.ease(0.0, 0.12, t) * (1 - K2.ease(0.86, 1.0, t)))
        return {n: {"abs": m} for n, m in pose.items()}
    return WEAVE_FRAMES, spec, False


CLIPS = {"Walk": walk_spec, "Idle": idle_spec, "Hit": hit_spec, "Death": death_spec, "Strike": strike_spec, "Weave": weave_spec}


# ------------------------------------------------------------------------------------------------ checks and previews

def foot_slide(poser):
    """How far a planted foot moves over the ground during the walk (model units before scaling)."""
    gait, spec = TripodGait(), walk_spec(poser)[1]
    worst, last = 0.0, {}
    for i in range(361):
        u = i / 360
        pose = poser.solve(spec(u, 0))
        for key, lg in legs().items():
            p = pose[lg.names[2]] @ poser.rest[lg.names[2]].inverted() @ poser.tail[lg.names[2]]
            ground = Vector((p.x, p.y - WALK_DISTANCE * u, p.z))
            if gait.planted(key, u % 1.0):
                worst = max(worst, (ground - last.setdefault(key, ground)).length)
            else:
                last.pop(key, None)
    return round(worst, 4)


def previews(arm, mesh, actions, lod, out):
    C.preview_world()
    C.light_rig(scale=1.5 * M)
    C.ground()
    lod[0].hide_render = lod[1].hide_render = True
    target = Vector((0, -0.02, 0.5)) * M
    tag = NAME.lower()

    def shot(cam, clip, frame, name, w=1280, h=720, samples=48):
        C.set_action(arm, actions[clip], frame)
        return C.render(cam, os.path.join(out, f"{tag}_{name}.png"), w, h, samples=samples)
    close, side, front, back = (C.closeup_camera(target, 3.9 * M, azimuth=a, elevation=e, lens=55) for a, e in ((-38, 24), (-90, 8), (-8, 14), (-155, 40)))
    paths = [shot(close, "Idle", 10, "close"), shot(side, "Walk", 4, "side"), shot(front, "Idle", 30, "front"), shot(back, "Walk", 10, "back"),
             shot(close, "Weave", WEAVE_PULSE, "weave"), shot(close, "Death", 40, "dead")]
    C.contact_sheet(paths, os.path.join(out, f"sheet_{tag}.png"), 2, 800)
    for clip, frames, cam in (("Walk", range(0, CYCLE_FRAMES, CYCLE_FRAMES // 8), side), ("Strike", (0, 3, 5, 7, 9, 10, 12, 16), side),
                              ("Weave", (0, 6, 12, 16, 18, 21, 26, 34), close), ("Death", (0, 4, 10, 16, 20, 25, 30, 40), close)):
        cells = [shot(cam, clip, f, f"_{clip}_{f}", 640, 360, 20) for f in frames][:8]
        C.contact_sheet(cells, os.path.join(out, f"{tag}_{clip.lower()}_strip.png"), 4, 480)
        for c in cells:
            os.remove(c)


def flatten_folds(obj, rounds=12):
    """The decimation folds a triangle over itself on the smooth spindle now and then: a dark notch in the light. Pulls
    the vertices of such a fold to the middle of their neighbours; blades and tips, which are sharp on purpose, stay."""
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    top = max(v.co.z for v in bm.verts)
    axis = [v.co for v in bm.verts if v.co.z > 0.97 * top][0].xy.copy()
    total = 0
    for _ in range(rounds):
        bm.normal_update()
        bad = {v for e in bm.edges if len(e.link_faces) == 2 and e.link_faces[0].normal.dot(e.link_faces[1].normal) < 0.0 for v in e.verts
               if 0.6 * top < v.co.z < 0.86 * top and (v.co.xy - axis).length < 0.14 * top}
        if not bad:
            break
        total += len(bad)
        for v in bad:
            v.co = sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges)
    bm.to_mesh(obj.data)
    bm.free()
    C.log("spindle folds flattened", total, "left", len(bad))


def main():
    SB.drop_specks_after_bake()
    C.reset_scene()
    builder = build_parts()
    asset = C.build_mesh_asset(NAME, builder, voxel=VOXEL, target_tris=GAME_TRIS, tex_size=TEX, ao_distance=0.1, extrusion=0.016, ray=0.05,
                               emission_strength=2.5, extra=frost_extra(builder), specular=0.3, mirror=False, k=K, families=FAMILIES,
                               low_size=LOW_TEX)
    if not MATRON:
        flatten_folds(asset.low)
    arm = C.build_armature(NAME + "_Rig", bones())
    C.skin(asset.low, arm, builder, rigid=RIGID, blend=2)
    poser = C.Poser(arm)
    actions = C.key_clips(poser, CLIPS)
    lod = C.build_lod(NAME, LOD_NAME, asset, builder, bones(), CLIPS, poser, actions, LOD_TRIS, LOD_DROP, LOD_AIMS)
    frames = {n: CLIPS[n](poser)[0] for n in CLIPS}
    slide = foot_slide(poser)
    K2.scale_rig(arm, [asset.low], actions.values(), M)
    K2.scale_rig(lod[0], [lod[1]], lod[2].values(), M)
    arm.animation_data.action = actions["Idle"]
    K2.export_rig(os.path.join(C.EXPORTS, NAME, NAME + ".fbx"), arm, asset.low, actions)
    K2.export_rig(os.path.join(C.EXPORTS, NAME, LOD_NAME + ".fbx"), lod[0], lod[1], lod[2])
    rate = SPEED / (WALK_DISTANCE * M * UNITY_SCALE) * CYCLES * CYCLE_FRAMES / 30
    C.log("foot slide", slide, "unity rate", round(rate, 2))
    C.write_report(NAME, {
        "asset": NAME, "game_tris": asset.low_tris, "source_tris": asset.high_tris, "bones": len(arm.data.bones), "texture_size": TEX,
        "low_texture_size": LOW_TEX, "maps": ["Albedo", "Normal", "Emission", "Mask"], "uv": asset.uv_stats, "detail": asset.details,
        "actions": frames, "strike_impact_frame": 10, "weave_pulse_frame": WEAVE_PULSE, "model_scale": M,
        "lod1": {"fbx": LOD_NAME + ".fbx", "tris": C.tri_count(lod[1]), "bones": len(lod[0].data.bones)},
        "walk_distance_per_loop": round(WALK_DISTANCE * M, 3),
        "gait": {"gait": "tripod, one leg after the other", "duty_factor": DUTY, "cycles_per_loop": CYCLES, "frames_per_cycle": CYCLE_FRAMES,
                 "enemy_speed_assumed": SPEED, "unity_model_scale": UNITY_SCALE, "unity_rate_wanted": round(rate, 2), "foot_slide_model_max": slide}})
    C.save_blend(NAME)
    if not C.cli_args().get("norender"):
        previews(arm, asset.low, actions, lod, C.preview_dir())
    if not C.cli_args().get("nodetail"):
        import hoarweaver_detail
        hoarweaver_detail.run(norender=bool(C.cli_args().get("norender")))


if __name__ == "__main__":
    main()
