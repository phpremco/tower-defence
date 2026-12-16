"""Shiverling (round C3-F8a): the small swarm animal of the Northern Crown.

A tripod: two high-kneed front legs and one long hind leg in the middle. It has no head. The body ends in two cheeks
side by side, each grown into a tall, saw-edged fin of smoky ice; together they make the split V that reads from above.
The slit between the cheeks is the mouth: the halves open like a double door and shut like shears. Plum hide on a
near-black belly with matte frost on the back (darker than snow), an ember light inside the fins, the slit and two
back seams. It shivers all the time, as a pack does to keep warm.

Same file layout as the Skitter (build_skitter.py): Shiverling.fbx + Shiverling_LOD1.fbx, 1024 maps + Low/ 512, clips
Walk, Idle, Hit, Death, Strike (24 frames, impact on 10), parts Face and Claws (shiverling_detail.py).

Run: blender --background --factory-startup --python Tools/Blender/build_shiverling.py -- [--preview <dir>]
     [--norender] [--nodetail]
"""

import json
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import build_attacks36 as A36  # noqa: E402
import build_insect_gait as IG  # noqa: E402
import chitin as H  # noqa: E402
import common as C  # noqa: E402
from common import G  # noqa: E402

NAME = "Shiverling"
LOD_NAME = "Shiverling_LOD1"
K = 1.0
GAME_TRIS, LOD_TRIS = 3800, 1700
TEX, LOW_TEX = 1024, 512
FAMILIES = ("chitin", "membrane", "crystal")
MAPS = ["Albedo", "Normal", "Emission", "Mask"]
UNITY_SCALE = 0.63  # proposed EnemyDefinition scale 0.45 x the catalog's species scale 1.4, as the Skitter
SPEED = 1.6
PAL = H.Palette(top=(0.40, 0.10, 0.17), side=(0.20, 0.045, 0.10), belly=(0.045, 0.02, 0.035), seam=(0.03, 0.01, 0.02),
                dark=(0.07, 0.025, 0.05), glow=(1.0, 0.40, 0.16), eye=(1.0, 0.70, 0.32), membrane=(0.45, 0.10, 0.10),
                bone=(0.80, 0.70, 0.72))
FROST = np.array((0.50, 0.50, 0.60))
EMBER = np.array((1.0, 0.36, 0.15))

SIDES = (("L", -1), ("R", 1))
LEG_KEYS = (("L", 1), ("R", 1), ("B", 1))
d = math.radians
X, Yv, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))


def legs():
    out = {}
    for side, sx in SIDES:
        names = [f"Leg_{side}1_{s}" for s in ("Coxa", "Femur", "Tibia")]
        out[(side, 1)] = C.Leg(names, G(0.075 * sx, 0.19, 0.05), G(0.36 * sx, 0.0, 0.24), 0.06, 0.26, 0.385, d(38))
    names = [f"Leg_B1_{s}" for s in ("Coxa", "Femur", "Tibia")]
    out[("B", 1)] = C.Leg(names, G(0, 0.2, -0.2), G(0, 0.0, -0.55), 0.065, 0.27, 0.40, d(42))
    return out


def pitch(deg):
    return Matrix.Rotation(d(deg), 3, "X")


# ------------------------------------------------------------------------------------------------ the split fin

FIN_AXIS = [(0.058, 0.215, 0.215), (0.08, 0.33, 0.265), (0.128, 0.455, 0.235), (0.18, 0.56, 0.135), (0.222, 0.625, 0.0)]
FIN_N = 48


def fin_curve(sx):
    return C.catmull_rom([G(x * sx, u, f) for x, u, f in FIN_AXIS], 16)


def fin_frame(curve, t, sx):
    """Point, tangent and chord direction (towards the trailing edge: back and outward) at t along a fin."""
    i = t * (len(curve) - 1)
    a = min(int(i), len(curve) - 2)
    p = curve[a].lerp(curve[a + 1], i - a)
    lo, hi = curve[max(0, a - 2)], curve[min(len(curve) - 1, a + 3)]
    tan = (hi - lo).normalized()
    chord = G(0.62 * sx, 0.0, -0.78)
    chord = (chord - tan * chord.dot(tan)).normalized()
    return p, tan, chord


def fin_width(t):
    """(leading, trailing) half chords: a narrow root, a broad belly low down, a long point; the trailing edge is cut
    into steps that hook towards the point."""
    belly = math.sin(math.pi * min(1.0, 0.16 + 0.84 * t ** 0.72)) ** 0.75
    lead = 0.012 + 0.052 * belly * (1 - 0.35 * t)
    saw = (t * 5.0) % 1.0
    trail = 0.014 + 0.088 * belly * (0.66 + 0.44 * saw)
    k = max(0.0, 1 - t) ** 0.35
    return lead * k, trail * k


def fin(b, side, sx):
    curve = fin_curve(sx)

    def surface(sign):
        def fn(u, v):
            p, tan, chord = fin_frame(curve, u, sx)
            lead, trail = fin_width(u)
            off = -lead + (lead + trail) * v
            n = tan.cross(chord).normalized()
            across = 1 - abs(2 * v - 1) ** 2.2
            thick = (0.0045 + (0.016 * (1 - u) + 0.004) * across)
            # A spine runs up the middle of the blade.
            ridge = 0.006 * math.exp(-((off - 0.004) / 0.012) ** 2) * (1 - u)
            return p + chord * off + n * sign * (thick + ridge)
        return fn
    b.slab("Fin", surface(-1), surface(1), FIN_N, 12, chain=[f"Fin_{side}"], style=fin_style(sx))


def fin_coords(p, sx):
    """(t along the fin, signed chord position -1 leading .. 1 trailing) for points near a fin."""
    curve = fin_curve(sx)
    arr = np.array([tuple(c) for c in curve])
    dist = ((p[:, None, :] - arr[None, :, :]) ** 2).sum(axis=2)
    i = dist.argmin(axis=1)
    t = i / (len(arr) - 1)
    frames = [fin_frame(curve, k / (len(arr) - 1), sx) for k in range(len(arr))]
    chords = np.array([tuple(f[2]) for f in frames])
    widths = np.array([fin_width(k / (len(arr) - 1)) for k in range(len(arr))])
    off = np.einsum("ij,ij->i", p - arr[i], chords[i])
    v = np.where(off < 0, off / np.maximum(widths[i, 0], 1e-4), off / np.maximum(widths[i, 1], 1e-4))
    return t, np.clip(v, -1.2, 1.2), off


def fin_style(sx):
    """Smoky, fractured ice on a wine-red root: long shards with hairline breaks between them, a worn, paler cutting
    edge (never near the snow's value), and an ember light that stands in the root and climbs a few of the breaks before it dies."""
    rng = np.random.default_rng(88)
    seeds = np.c_[rng.uniform(-0.1, 1.1, 46) * 2.6, rng.uniform(-1.2, 1.2, 46) * 1.5, np.zeros(46)]

    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        t, v, off = fin_coords(p, sx)
        # Mirrored noise: both fins match, as the mirrored UVs need.
        q = p * np.array((sx, 1.0, 1.0))
        cells = np.c_[t * 2.6 + v * 0.35 + 0.05 * C.value_noise(q, 20, 5), v * 1.5 + 0.06 * C.value_noise(q, 24, 6), np.zeros(len(idx))]
        edge = C.voronoi_edge(cells, seeds)
        crack = 1 - C.smoothstep(0.0, 0.03, edge)
        alive = C.smoothstep(-0.1, 0.3, C.value_noise(q, 13, 9))  # only some breaks carry the light
        dist = ((cells[:, None, :] - seeds[None, :, :]) ** 2).sum(axis=2)
        tone = rng_tone[dist.argmin(axis=1)]
        root, mid, pale = np.array((0.20, 0.025, 0.05)), np.array((0.36, 0.16, 0.24)), np.array((0.46, 0.27, 0.37))
        col = C.lerp3(root, mid, C.smoothstep(0.08, 0.6, t))
        col = col * (0.62 + 0.62 * tone)[:, None]
        col = C.lerp3(col, pale, C.smoothstep(0.55, 1.0, tone) * C.smoothstep(0.25, 0.7, t) * 0.35)
        rim = C.smoothstep(0.62, 0.95, np.abs(v)) * C.smoothstep(0.05, 0.3, t)
        col = C.lerp3(col, pale, rim * 0.85)
        col = C.lerp3(col, pale, crack * C.smoothstep(0.35, 0.65, t) * 0.5)
        climb = 1 - C.smoothstep(0.22, 0.62, t + 0.1 * C.value_noise(q, 16, 8))
        core = np.exp(-((v + 0.05) / 0.6) ** 2) * (1 - C.smoothstep(0.02, 0.36, t))
        lit = np.clip(crack * climb * alive * 0.9 + core * (0.1 + 0.55 * tone ** 2), 0, 1) * (1 - rim)
        col = C.lerp3(col, EMBER * 0.7, lit * 0.75)
        s.albedo[idx] = col
        s.emit[idx] = EMBER[None, :] * lit[:, None]
        s.disp[idx] = 0.003 * (tone - 0.5) - 0.0022 * crack + 0.001 * rim
        s.rough[idx] = np.clip(0.36 + 0.3 * rim + 0.2 * tone, 0.2, 0.9)
        H.family(s, idx, crystal=1.0, flow=off)
    rng_tone = rng.uniform(0, 1, 46)
    return style


def throat_style(s, idx, part):
    """A wet gullet: dark rings with the light deep between them (not a lamp)."""
    u = C.local_points(part, s.p[idx])
    fold = 0.5 + 0.5 * np.sin(u[:, 1] * 11)
    s.albedo[idx] = C.lerp3(PAL.belly, PAL.membrane, fold)
    s.emit[idx] = PAL.glow[None, :] * (0.4 * (1 - fold) * C.smoothstep(0.9, 0.2, np.abs(u[:, 2])))[:, None]
    s.rough[idx] = 0.35
    H.family(s, idx, membrane=1.0, flow=u[:, 1] * 0.05)


def cheek_style(sx):
    """The cheek plate: plum chitin outside with a thick lip round the slit; the inner face is wet, lit flesh."""
    outer = H.band_plates(PAL, K, 3, height=0.005, shingle=True)

    def style(s, idx, part):
        outer(s, idx, part)
        u = C.local_points(part, s.p[idx])
        n = s.n[idx]
        inner = C.smoothstep(0.45, 0.85, -n[:, 0] * sx) * C.smoothstep(-0.9, -0.2, -u[:, 1])
        lip = C.smoothstep(0.1, 0.45, -n[:, 0] * sx) * (1 - inner)
        fold = 0.5 + 0.5 * C.value_noise(s.p[idx] * np.array((1.0, 0.35, 1.0)), 70, 12)
        col = C.lerp3(s.albedo[idx], PAL.membrane * (0.55 + 0.45 * fold)[:, None], inner)
        s.albedo[idx] = C.lerp3(col, PAL.dark, lip * 0.75)
        s.emit[idx] = PAL.glow[None, :] * (inner * (0.16 + 0.14 * fold))[:, None]
        s.rough[idx] = np.where(inner > 0.5, 0.4, s.rough[idx])
    return style


# ------------------------------------------------------------------------------------------------ model

def thorax_deform(v):
    front = max(0.0, -v.y)
    return Vector((v.x * (1 - 0.28 * front), v.y, v.z * (1 + 0.1 * front) * (0.8 if v.z < 0 else 1.0)))


def abdomen_deform(v):
    rear = max(0.0, v.y)
    return Vector((v.x * (1 - 0.55 * rear), v.y, v.z * (1 - 0.35 * rear) * (0.75 if v.z < 0 else 1.0)))


def cheek_deform(sx):
    """A shear blade of a cheek: flat on the slit side, its front drawn to a beak that hooks inward and down."""
    def deform(v):
        front = max(0.0, -v.y)
        x = v.x * sx
        if x < 0:
            x *= 0.35
        x *= 1 - 0.5 * front
        return Vector((x * sx, v.y * (1 + 0.16 * front * (1 - abs(v.z))), v.z * (1 - 0.4 * front) - 0.4 * front ** 2))
    return deform


def build_parts():
    b = C.PartBuilder()
    k = K
    b.ellipsoid("Thorax", G(0, 0.205, 0.045), (0.108, 0.155, 0.078), pitch(6), bone="Thorax",
                style=H.band_plates(PAL, k, 3, height=0.007, shingle=True, glow=0.75), segments=(44, 22),
                deform=thorax_deform)
    b.ellipsoid("Throat", G(0, 0.185, 0.18), (0.034, 0.05, 0.036), bone="Head", style=throat_style)
    for side, sx in SIDES:
        b.ellipsoid("Cheek", G(0.052 * sx, 0.2, 0.235), (0.043, 0.1, 0.066), pitch(8), bone=f"Fin_{side}",
                    style=cheek_style(sx), segments=(40, 22), deform=cheek_deform(sx))
        fin(b, side, sx)
        # A row of back-swept rime hooks down each flank of the back; they give the dark outline from above.
        for fwd, x, up, size, bone in ((0.06, 0.072, 0.262, 1.0, "Thorax"), (-0.04, 0.074, 0.272, 1.15, "Thorax"),
                                       (-0.15, 0.06, 0.274, 1.0, "Abdomen_1"), (-0.25, 0.04, 0.268, 0.8, "Abdomen_2")):
            base = G(x * sx, up - 0.012, fwd)
            b.tube("Hook", [base, base + G(0.026 * sx, 0.048, -0.026) * size, base + G(0.042 * sx, 0.072, -0.088) * size],
                   [0.019 * size, 0.011 * size, 0.0012], sides=10, chain=[bone], style=H.hook(PAL, k))
    ab = b.ellipsoid("Abdomen", G(0, 0.222, -0.16), (0.086, 0.185, 0.066), pitch(-4), bone="Abdomen_1",
                     style=H.band_plates(PAL, k, 5, height=0.007, shingle=True, glow=0.5), segments=(44, 24),
                     deform=abdomen_deform)
    ab.chain = ["Abdomen_1", "Abdomen_2"]
    # The tail echoes the fin: two short needles, split.
    for side, sx in SIDES:
        base = G(0.014 * sx, 0.222, -0.31)
        b.tube("TailNeedle", [base, base + G(0.028 * sx, 0.018, -0.06), base + G(0.04 * sx, 0.05, -0.15)],
               [0.018, 0.011, 0.0012], sides=10, chain=["Abdomen_2"], style=H.hook(PAL, k, glow=0.9, glow_from=0.75))

    for (side, i), lg in legs().items():
        root, c, kn, f, yaw = lg.joints(lg.root, lg.foot)
        w = 1.25 if side == "B" else 1.0
        tip = f + (f - kn).normalized() * 0.012
        b.tube("Coxa", [root, c], [0.038 * w, 0.032 * w], sides=12, chain=[lg.names[0]], style=H.leg(PAL, k, "Coxa"))
        b.tube("Femur", [c, c.lerp(kn, 0.45) + Vector((0, 0, 0.014)), kn], [0.028 * w, 0.034 * w, 0.019 * w], sides=12,
               chain=[lg.names[1]], style=H.leg(PAL, k, "Femur", spines=4))
        kink = kn.lerp(f, 0.4) + yaw * 0.036 + Vector((0, 0, 0.012))
        b.tube("Tibia", [kn, kink, tip], [0.021 * w, 0.0165 * w, 0.002], sides=12, chain=[lg.names[2]],
               style=H.leg(PAL, k, "Tibia"))
        b.tube("Spur", [kn, kn + Vector((0, 0, 0.05)) - yaw * 0.02, kn + Vector((0, 0, 0.085)) - yaw * 0.062],
               [0.016 * w, 0.009 * w, 0.001], sides=8, chain=[lg.names[1]], style=H.hook(PAL, k))
    return b


def frost_extra(builder):
    """The weathering of every insect plus matte frost: packed on what faces the sky, grey-violet, so the animal stays
    darker than snow; thin crystals feather along its edge. Mirrored in x like the UVs."""
    weather = H.weathering(K, scratches=0.7, dust=0.15, markings=PAL.dark, marking_amount=0.5)

    ice = [p.pid for p in builder.parts if p.name in ("Fin", "Throat")]

    def extra(s, pid):
        weather(s, pid)
        p = s.p * np.array((1.0, 1.0, 1.0))
        p[:, 0] = np.abs(p[:, 0])
        up = C.smoothstep(0.25, 0.9, s.n[:, 2])
        patch = C.value_noise(p, 11, 301) + 0.5 * C.value_noise(p, 32, 302) + 0.25 * C.value_noise(p, 95, 303)
        dim = 1 - C.smoothstep(0.05, 0.2, s.emit.max(axis=1))
        high = ~np.isin(pid, ice)  # the fins are ice already
        frost = up * C.smoothstep(0.02, 0.38, patch) * dim * high
        s.albedo = C.lerp3(s.albedo, FROST * (0.9 + 0.2 * C.value_noise(p, 60, 304))[:, None], frost * 0.82)
        s.rough = np.clip(s.rough + 0.25 * frost, 0.08, 0.96)
        s.disp += 0.0016 * frost
    return extra


def bones():
    out = [
        ("Root", G(0, 0, 0), G(0, 0, 0.12), None, True),
        ("Thorax", G(0, 0.2, -0.08), G(0, 0.21, 0.13), "Root", True),
        ("Head", G(0, 0.2, 0.13), G(0, 0.195, 0.26), "Thorax", True),
        ("Abdomen_1", G(0, 0.21, -0.06), G(0, 0.225, -0.21), "Thorax", True),
        ("Abdomen_2", G(0, 0.225, -0.21), G(0, 0.225, -0.36), "Abdomen_1", True),
    ]
    for side, sx in SIDES:
        out.append((f"Fin_{side}", G(0.05 * sx, 0.2, 0.14), G(0.05 * sx, 0.26, 0.28), "Head", True))
    for lg in legs().values():
        out += lg.rest_bones("Thorax")
    return out


LOD_DROP = {"Abdomen_2": "Abdomen_1", **{f"Leg_{s}{i}_Coxa": f"Leg_{s}{i}_Femur" for s, i in LEG_KEYS}}
LOD_AIMS = {f"Leg_{s}{i}_Femur": (f"Leg_{s}{i}_Coxa", f"Leg_{s}{i}_Femur") for s, i in LEG_KEYS}


# ------------------------------------------------------------------------------------------------ animation

def body_specs(offset=None, roll=0.0, yaw=0.0, thorax_pitch=0.0, sway=0.0, belly=0.0, head_pitch=0.0, head_yaw=0.0,
               gape=0.0, spread=0.0, nod=0.0, uneven=0.0):
    """gape: the halves open like a double door, spread: the fin points lean apart, nod: both fins tip forward,
    uneven: the two halves scissor past each other (fore and aft)."""
    specs = {
        "Root": {"rot": []},
        "Thorax": {"rot": [(Z, yaw), (Yv, roll), (X, thorax_pitch)], "loc": offset or Vector((0, 0, 0))},
        "Head": {"rot": [(X, head_pitch), (Z, head_yaw)]},
        "Abdomen_1": {"rot": [(Z, sway), (X, belly)]},
        "Abdomen_2": {"rot": [(Z, sway * 1.1), (X, belly * 0.7)]},
    }
    for side, sx in SIDES:
        specs[f"Fin_{side}"] = {"rot": [(Z, sx * gape), (Yv, sx * spread), (X, nod + sx * uneven)]}
    return specs


def place_legs(poser, specs, feet):
    pose = poser.solve(specs)
    thorax = pose["Thorax"] @ poser.rest["Thorax"].inverted()
    for key, lg in legs().items():
        specs.update(lg.pose(poser, thorax @ lg.root, feet[key]))
    return specs


def rest_feet():
    return {k: lg.foot for k, lg in legs().items()}


CYCLES, CYCLE_FRAMES, CYCLE_DISTANCE, DUTY, LIFT = 3, 14, 0.44, 0.62, 0.06
WALK_DISTANCE = CYCLES * CYCLE_DISTANCE


class TripodGait(IG.Gait):
    """One leg after the other (left, right, hind), overlapping on the ground; the hind leg swings straight."""

    def __init__(self):
        lg = legs()
        super().__init__(lg, {("L", 1): 0.0, ("R", 1): 0.36, ("B", 1): 0.68}, CYCLES, DUTY, LIFT, WALK_DISTANCE, 71)

    def feet(self, u):
        out = {}
        for key, lg in self.legs.items():
            fwd, up, side, _ = self.schedules[key].foot(u)
            sx = {"L": -1, "R": 1, "B": 0}[key[0]]
            shift = -0.02 if key[0] == "B" else 0.0
            out[key] = lg.foot + Vector((side * sx, -fwd - shift, up))
        return out


def shiver(u, strength=1.0, waves=14):
    """The tremor: a fast little shake whose strength comes and goes (whole waves per loop, so the seam is clean)."""
    w = 2 * math.pi * u
    return strength * math.sin(waves * w) * (0.45 + 0.55 * max(0.0, math.sin(2 * w + 0.6)) ** 2)


def walk_spec(poser):
    gait = TripodGait()

    def spec(t, f):
        w, clip = 2 * math.pi * CYCLES * t, 2 * math.pi * t
        # A lurching three-beat run: the body drops on the hind leg's beat and rolls onto the standing front leg.
        offset = Vector((0.008 * math.sin(w + 0.4), -0.008 * math.sin(w - 1.2), 0.008 * math.sin(w + 2.2) - 0.004))
        snap = max(0.0, math.sin(2 * clip + 0.9)) ** 8
        specs = body_specs(offset=offset, roll=d(3.4) * math.sin(w + 0.3), yaw=-d(3.0) * math.sin(w - 0.2),
                           thorax_pitch=d(5) + d(2.2) * math.sin(w + 1.6), sway=-d(5.5) * math.sin(w - 1.0),
                           belly=d(3) * math.cos(w - 1.5), head_yaw=d(2) * math.sin(w - 0.2) + d(3) * math.sin(clip),
                           head_pitch=-d(3) + d(1.6) * math.sin(w + 2.6), gape=d(3) + d(11) * snap,
                           spread=d(1.5) + d(2.5) * math.sin(w - 0.8), nod=d(2.5) * math.sin(w + 0.9) - d(3),
                           uneven=d(3) * math.sin(w - 0.4) + shiver(t, d(0.8), 17))
        return place_legs(poser, specs, gait.feet(t))
    return CYCLES * CYCLE_FRAMES, spec, True


def idle_spec(poser):
    def spec(t, f):
        w = 2 * math.pi * t
        sh = shiver(t)
        snap = max(0.0, math.sin(2 * w - 0.8)) ** 6
        specs = body_specs(offset=Vector((0.0035 * sh, 0, 0.004 * math.sin(w) - 0.004)), roll=d(1.6) * sh + d(1.5) * math.sin(w),
                           thorax_pitch=d(1.2) * math.sin(2 * w), sway=d(4) * math.sin(w + 1.0) - d(2.0) * sh,
                           belly=d(3) * math.sin(2 * w + 0.5), head_yaw=d(9) * math.sin(w) * math.cos(w * 0.5) ** 2,
                           head_pitch=d(3) * math.sin(2 * w + 1.2), gape=d(2) + d(17) * snap,
                           spread=d(2) * math.sin(w + 0.5) + d(5) * snap, nod=-d(4) * snap + d(2) * math.sin(w),
                           uneven=d(1.8) * sh + d(3) * math.sin(3 * w) * (1 - snap))
        return place_legs(poser, specs, rest_feet())
    return 60, spec, True


def hit_spec(poser):
    def spec(t, f):
        k = math.sin(math.pi * min(1.0, t / 0.35)) if t < 0.35 else math.exp(-(t - 0.35) * 7) * math.cos((t - 0.35) * 14) * 0.4
        if t >= 1:
            k = 0.0
        specs = body_specs(offset=Vector((0, 0.035 * k, 0.014 * k)), thorax_pitch=-d(11) * k, head_pitch=-d(12) * k,
                           belly=d(10) * k, gape=d(20) * max(k, 0), spread=d(13) * k, nod=-d(14) * k,
                           uneven=d(5) * k * math.sin(t * 22))
        return place_legs(poser, specs, rest_feet())
    return 12, spec, False


def death_spec(poser):
    """The legs lose their hold one by one and splay, the body drops on its belly and tips, and the two fins fall open
    flat on the snow like a broken pair of shears; one last shiver."""
    def spec(t, f):
        jerk = math.sin(math.pi * min(1.0, t / 0.2)) if t < 0.2 else 0.0
        fall = C.smoothstep(0.14, 0.5, np.array([t]))[0] ** 1.4
        flat = C.smoothstep(0.26, 0.66, np.array([t]))[0]
        bounce = math.exp(-max(0.0, t - 0.5) * 11) * abs(math.sin((t - 0.5) * 24)) if t > 0.5 else 0.0
        twitch = math.exp(-max(0.0, t - 0.6) * 6) * math.sin(t * 60) if t > 0.6 else 0.0
        specs = body_specs(offset=Vector((0, 0.02 * jerk, 0.03 * jerk - 0.118 * fall + 0.02 * bounce)),
                           roll=d(11) * fall, thorax_pitch=-d(8) * jerk + d(4) * fall, belly=-d(10) * fall,
                           sway=d(14) * fall, head_pitch=d(6) * fall, gape=d(26) * flat + d(3) * twitch,
                           spread=d(8) * jerk + d(50) * flat + d(3) * twitch, nod=-d(10) * jerk + d(22) * flat)
        feet = {}
        for i, (key, lg) in enumerate(legs().items()):
            let_go = C.smoothstep(0.1 + 0.07 * i, 0.5 + 0.07 * i, np.array([t]))[0]
            out = Vector((lg.foot.x - lg.root.x, lg.foot.y - lg.root.y, 0)).normalized()
            side = Vector((-out.y, out.x, 0)) * (0.12 if i != 1 else -0.2)
            lift = 0.05 * math.sin(math.pi * let_go)
            feet[key] = lg.foot + out * 0.27 * let_go + side * let_go + Vector((0, 0, lift + 0.006 * abs(twitch)))
        return place_legs(poser, specs, feet)
    return 36, spec, False


def strike_spec(poser):
    """The shears: it rocks back on the hind leg with the halves wide open, throws itself forward and shuts them on the
    impact frame. Starts and ends on Idle's first frame."""
    bt = A36.Beat()
    idle = idle_spec(poser)[1]
    base = poser.solve(idle(0.0, 0))

    def spec(t, f):
        r, c, k, s = bt.r(f), bt.coil(f), bt.contact(f), bt.snap(f)
        e = max(0.0, r)
        specs = body_specs(offset=Vector((0, -0.07 * r + 0.018 * c, -0.012 * e + 0.012 * c)),
                           thorax_pitch=d(9) * e - d(9) * c, head_pitch=d(8) * e - d(6) * c, belly=-d(7) * e + d(6) * c,
                           gape=d(34) * s + d(6) * c - d(3) * k, spread=d(17) * s - d(4) * k,
                           nod=d(26) * e - d(14) * c, uneven=d(7) * k)
        attack = poser.solve(place_legs(poser, specs, rest_feet()))
        pose = A36.blend_poses(poser, base, attack, bt.envelope(f))
        return {n: {"abs": m} for n, m in pose.items()}
    return 24, spec, False


CLIPS = {"Walk": walk_spec, "Idle": idle_spec, "Hit": hit_spec, "Death": death_spec, "Strike": strike_spec}


# ------------------------------------------------------------------------------------------------ checks and previews

def foot_slide(poser):
    """The planted feet over the walk: how far each moves over the ground while its schedule says it stands (model
    units, should be about zero), and the highest planted foot."""
    gait, spec = TripodGait(), walk_spec(poser)[1]
    worst, high, steps = 0.0, 0.0, 420
    last = {}
    for i in range(steps + 1):
        u = i / steps
        pose = poser.solve(spec(u, 0))
        for key, lg in legs().items():
            bone = lg.names[2]
            p = pose[bone] @ poser.rest[bone].inverted() @ poser.tail[bone]
            ground = Vector((p.x, p.y - WALK_DISTANCE * u, p.z))
            if gait.planted(key, u % 1.0):
                start = last.setdefault(key, ground)
                worst, high = max(worst, (ground - start).length), max(high, abs(p.z))
            else:
                last.pop(key, None)
    return round(worst, 4), round(high, 4)


def strike_facts(poser):
    spec = strike_spec(poser)[1]
    pos = [poser.solve(spec(f / 24, f))["Thorax"].translation.copy() for f in range(25)]
    trav = pos[10] - pos[0]
    return {"frames": 24, "loop": False, "impact_frame": 10, "anticipation_frames": [0, 5], "contact_frames": [10, 12],
            "settled_by_frame": 23, "starts_and_ends_on": "Idle frame 0", "body_bone": "Thorax",
            "body_travel_at_impact": {"forward": round(-trav.y, 3), "up": round(trav.z, 3)}, "root_moves": False,
            "feet_planted": True, "unity": 'catalog row BlenderClipSpec("Strike", ModelClipRole.Attack, 10)'}


def previews(arm, mesh, actions, lod, out, rig_scale=1.0):
    C.preview_world()
    rig = C.light_rig(scale=rig_scale)
    C.ground()
    lod[0].hide_render = lod[1].hide_render = True
    target = Vector((0, -0.02, 0.26))
    paths = []

    def shot(cam, clip, frame, name, w=1280, h=720, samples=48):
        C.set_action(arm, actions[clip], frame)
        return C.render(cam, os.path.join(out, f"shiverling_{name}.png"), w, h, samples=samples)
    close = C.closeup_camera(target, 2.0, azimuth=-38, elevation=24, lens=55)
    side = C.closeup_camera(target, 2.0, azimuth=-90, elevation=8, lens=55)
    front = C.closeup_camera(target, 1.7, azimuth=-6, elevation=16, lens=55)
    back = C.closeup_camera(target, 2.1, azimuth=-155, elevation=42, lens=55)
    paths += [shot(close, "Idle", 10, "close"), shot(side, "Walk", 4, "side"), shot(front, "Idle", 30, "front"),
              shot(back, "Walk", 10, "back"), shot(front, "Strike", 8, "strike"), shot(close, "Death", 36, "dead")]
    C.contact_sheet(paths, os.path.join(out, "sheet_shiverling.png"), 2, 800)
    for clip, frames, cam in (("Walk", range(0, 14, 2), side), ("Strike", (0, 3, 5, 7, 9, 10, 12, 16), side),
                              ("Death", (0, 4, 9, 14, 18, 22, 28, 36), close)):
        cells = [shot(cam, clip, f, f"_{clip}_{f}", 640, 360, 20) for f in frames]
        C.contact_sheet(cells, os.path.join(out, f"shiverling_{clip.lower()}_strip.png"), 4, 480)
        for c in cells:
            os.remove(c)


def main():
    C.reset_scene()
    out = C.preview_dir()
    builder = build_parts()
    asset = C.build_mesh_asset(NAME, builder, voxel=0.0032, target_tris=GAME_TRIS, tex_size=TEX, ao_distance=0.08,
                               extrusion=0.012, ray=0.04, emission_strength=2.5, extra=frost_extra(builder), specular=0.3,
                               mirror=True, k=K, families=FAMILIES, low_size=LOW_TEX)
    arm = C.build_armature(NAME + "_Rig", bones())
    C.skin(asset.low, arm, builder)
    poser = C.Poser(arm)
    actions = C.key_clips(poser, CLIPS)
    arm.animation_data.action = actions["Idle"]
    C.export_fbx(os.path.join(C.EXPORTS, NAME, NAME + ".fbx"), [arm, asset.low], animated=True)
    lod = C.build_lod(NAME, LOD_NAME, asset, builder, bones(), CLIPS, poser, actions, LOD_TRIS, LOD_DROP, LOD_AIMS)
    slide, high = foot_slide(poser)
    frames = CYCLES * CYCLE_FRAMES
    rate = SPEED / (WALK_DISTANCE * UNITY_SCALE) * frames / 30
    C.log("foot slide", slide, "planted height", high, "unity rate", round(rate, 2))
    C.write_report(NAME, {
        "asset": NAME, "game_tris": asset.low_tris, "source_tris": asset.high_tris, "bones": len(arm.data.bones),
        "texture_size": TEX, "low_texture_size": LOW_TEX, "maps": MAPS, "uv": asset.uv_stats, "detail": asset.details,
        "actions": {n: CLIPS[n](poser)[0] for n in CLIPS},
        "lod1": {"fbx": LOD_NAME + ".fbx", "tris": C.tri_count(lod[1]), "bones": len(lod[0].data.bones)},
        "round36": {"Strike": strike_facts(poser)}, "walk_distance_per_loop": WALK_DISTANCE,
        "gait": {"gait": "tripod run, one leg after the other: left, right, hind", "duty_factor": DUTY,
                 "cycles_per_loop": CYCLES, "frames_per_cycle": CYCLE_FRAMES, "distance_per_cycle_model": CYCLE_DISTANCE,
                 "enemy_speed_assumed": SPEED, "unity_model_scale": UNITY_SCALE, "unity_rate_wanted": round(rate, 2),
                 "foot_slide_model_max": slide, "max_planted_foot_height_model": high}})
    C.save_blend(NAME)
    if not C.cli_args().get("norender"):
        previews(arm, asset.low, actions, lod, out)
    if not C.cli_args().get("nodetail"):
        import shiverling_detail
        shiverling_detail.run(norender=bool(C.cli_args().get("norender")))


if __name__ == "__main__":
    main()
