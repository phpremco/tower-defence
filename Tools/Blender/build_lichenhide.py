"""Lichenhide: the regrowing grazer of Crystal Plains (S5, level 15; Tools/PlayTest/S5_spec.md section 3.3).

A low, long, six-limbed grazer with a hump over the shoulders. Its back is split down the spine: two uneven rows of
dark smoky crystal slabs lean apart (the left row is the taller one) over a trench of raw red flesh. Six rosettes of
foliose lichen (ruffled sulphur-gold fans with glowing rims, pixie-cup stalks with glowing cups) grow over the split
and the flanks. The lichen is the regrowth organ and the health read-out: every rosette is its own mesh island on
its own bone (Lichen_1..6, the shedding order, rigid), so Unity scales a bone down as the body is wounded (the red
trench shows) and back up as it regrows. Healthy = a gold-green crown; wounded = dark jagged slabs round a red wound.

Head: a long low skull carried near the ground on a thick neck, a broad rasp lip, two side-closing scraper jaws
(Jaw_L/Jaw_R), a chiselled brow plate with two back-swept crystal brow blades (the left one longer). Front limbs are
long knuckle-walking arms whose spurred elbows stand above the back; the mid and rear pairs are short pillars. A
short tail with a crystal club.

Clips: Walk (loop, a slow rear-to-front wave), Idle (loop), Hit, Death, Strike (impact 10), Regrow (the rosettes
swell back in shedding order, last shed first). Every clip keys the lichen bones' scale (1 outside Regrow).
Also exports Lichenhide_LOD1 (lichen bones kept, rigid).

Run: blender --background --factory-startup --python Tools/Blender/build_lichenhide.py -- [--preview <dir>]
     [--norender] [--nodetail]
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import chitin as H  # noqa: E402
import common as C  # noqa: E402
import creature_kit2 as K2  # noqa: E402
import creature_kit3 as K3  # noqa: E402
import crysium  # noqa: E402
import crystal_growth as G49  # noqa: E402
import uvlayout  # noqa: E402
from common import G  # noqa: E402

NAME = "Lichenhide"
K = 1.0
GAME_SCALE = 0.9  # proposal: the Bulwark's size class (300 body, speed 0.7)

# Grey-green stone hide; the light is the lichen's gold (warm, alien rule). The wound under the lichen is red.
PAL = H.Palette(top=(0.44, 0.47, 0.37), side=(0.2, 0.22, 0.17), belly=(0.05, 0.055, 0.04), seam=(0.018, 0.02, 0.016),
                dark=(0.05, 0.058, 0.045), glow=(1.0, 0.78, 0.2), eye=(1.0, 0.72, 0.22), membrane=(0.3, 0.36, 0.1),
                bone=(0.78, 0.76, 0.6))
LEGP = H.Palette(top=(0.33, 0.35, 0.28), side=(0.14, 0.155, 0.12), belly=(0.03, 0.035, 0.028), seam=PAL.seam,
                 dark=(0.04, 0.045, 0.035), glow=PAL.glow, eye=PAL.eye, membrane=PAL.membrane, bone=PAL.bone)
WOUND = H.Palette(top=PAL.top, side=PAL.side, belly=PAL.belly, seam=(0.06, 0.01, 0.01), dark=(0.1, 0.02, 0.015),
                  glow=(1.0, 0.2, 0.08), eye=PAL.eye, membrane=(0.4, 0.07, 0.05), bone=PAL.bone)
# Lichen: dark olive heart, sulphur-green blade, pale gold rim (the glow), umber underside.
L_HEART, L_BLADE, L_RIM, L_UNDER = (np.array(c) for c in ((0.1, 0.15, 0.03), (0.5, 0.62, 0.1), (1.0, 0.86, 0.3),
                                                           (0.09, 0.07, 0.035)))
L_GLOW = np.array((1.0, 0.8, 0.2))
# Smoky Crysium: the pink crystal of the plains, dulled to grey-violet by the stone it grew through; amber seams.
crysium.PALETTES["smoky"] = ((np.array((0.05, 0.04, 0.07)), np.array((0.36, 0.31, 0.46)), np.array((0.8, 0.76, 0.7))),
                             (np.array((0.9, 0.55, 0.14)), np.array((1.0, 0.85, 0.5))))

SIDES = K3.SIDES
X, Yv, Z = K3.X, K3.Yv, K3.Z

# Rosettes in shedding order: (bone, (x, fwd) on the back, size, lobes, cups). The crown over the hump goes last.
LICHEN = [("Lichen_1", (0.02, -0.34), 0.15, 5, 2),
          ("Lichen_2", (0.15, -0.17), 0.15, 5, 2),
          ("Lichen_3", (-0.16, -0.02), 0.16, 6, 2),
          ("Lichen_4", (0.14, 0.13), 0.15, 5, 3),
          ("Lichen_5", (-0.03, -0.14), 0.19, 7, 3),
          ("Lichen_6", (-0.02, 0.1), 0.21, 7, 4)]
LICHEN_NAMES = [c[0] for c in LICHEN]
CLUSTER_PARTS = ("Lobe", "Cup", "CupGlow", "LichenRoot")
# Crystal slabs along the split: (fwd, length right, length left). The left row is the taller one.
SLABS = [(0.25, 0.14, 0.2), (0.12, 0.22, 0.34), (-0.02, 0.18, 0.27), (-0.15, 0.24, 0.36), (-0.27, 0.16, 0.24),
         (-0.37, 0.11, 0.16)]
SLAB_X = 0.085
LEG_TABLE = [((0.17, 0.3, 0.2), (0.33, 0.0, 0.34), (0.25, 0.3)),
             ((0.19, 0.2, 0.0), (0.3, 0.0, 0.01), (0.13, 0.17)),
             ((0.16, 0.21, -0.25), (0.27, 0.0, -0.33), (0.14, 0.18))]
# Flank scutes (x, up, fwd), radii, yaw: slabs of hide that break the barrel into plates.
SCUTES = [((0.2, 0.3, 0.02), (0.07, 0.12, 0.045), 8), ((0.2, 0.29, -0.17), (0.07, 0.11, 0.045), -6),
          ((0.17, 0.28, -0.32), (0.06, 0.09, 0.04), 10)]
JAW = [(0.07, 0.13, 0.56), (0.105, 0.105, 0.64), (0.085, 0.075, 0.72), (0.035, 0.06, 0.755)]
TAIL = [(0.0, 0.25, -0.38), (0.0, 0.21, -0.52), (0.0, 0.19, -0.63)]
HEAD_C = (0.0, 0.2, 0.52)


def legs():
    """The arms' elbows point up and out (above the back); the pillar legs' knees point out, low."""
    out = K3.limbs(LEG_TABLE[:1], pole=(1.0, 1.3, 0.0))
    for side, sx in SIDES:
        for i in (2, 3):
            hip, foot, lengths = LEG_TABLE[i - 1]
            names = [f"Leg_{side}{i}_Upper", f"Leg_{side}{i}_Lower"]
            out[(side, i)] = C.Limb(names, K3.gp(hip, sx), K3.gp(foot, sx), lengths, K3.gp((1.0, 0.25, 0.3 if i == 2 else -0.3), sx))
    return out


def rot(yaw=0.0, pitch=0.0, roll=0.0):
    return (Matrix.Rotation(math.radians(yaw), 3, "Z") @ Matrix.Rotation(math.radians(pitch), 3, "X")
            @ Matrix.Rotation(math.radians(roll), 3, "Y"))


# --------------------------------------------------------------------------------------------------------------
# Styles
# --------------------------------------------------------------------------------------------------------------

def stone_hide(pal, k, seed=0, crust=0.5, cracks=1.0):
    """A hide like weathered stone: cracked into uneven floes, mottled, with dull crustose lichen stains on what
    faces up (no glow: the light belongs to the rosettes)."""
    def style(s, idx, part):
        p = s.p[idx]
        n = s.n[idx]
        col = C.chitin_gradient(n, pal.top, pal.side, pal.belly)
        crack = 1 - C.smoothstep(0.0, 0.07, np.abs(C.value_noise(p, 13 / k, seed)))
        crack *= C.smoothstep(-0.35, 0.2, C.value_noise(p, 4 / k, seed + 1)) * cracks
        stain = C.smoothstep(0.05, 0.3, C.value_noise(p, 9 / k, seed + 2)) * C.smoothstep(-0.1, 0.6, n[:, 2]) * crust
        col = col * H.mottle(s, idx, 0.18, 45 / k, seed + 3)
        col = C.lerp3(col, pal.membrane * 0.75, stain * 0.55)
        col = C.lerp3(col, pal.seam, crack * 0.85)
        s.albedo[idx] = col
        s.emit[idx] = 0.0
        s.disp[idx] = -0.004 * k * crack + 0.0015 * k * stain
        s.rough[idx] = 0.84 - 0.1 * crack
        H.family(s, idx, rock=0.75 * (1 - stain), chitin=0.25, membrane=stain * 0.6, flow=p[:, 2])
    return style


CUP = 1.5  # how far the rim of a lichen lobe curls up, in units of its thickness radius


def ruffle(seed):
    """A lichen lobe from a flat ellipsoid: scalloped outline, a rim that curls up and waves."""
    rng = np.random.default_rng(seed)
    n1 = int(rng.integers(4, 7))
    ph1, ph2 = rng.uniform(0, 2 * math.pi, 2)

    def deform(v):
        a = math.atan2(v.y, v.x)
        rr2 = v.x * v.x + v.y * v.y
        k = 1.0 + 0.17 * math.sin(n1 * a + ph1) + 0.07 * math.sin((2 * n1 + 1) * a + ph2)
        z = v.z + rr2 * (CUP + 0.7 * math.sin(n1 * a + ph1 + 1.1))
        return Vector((v.x * k, v.y * k, z))
    return deform


def lichen_lobe(k, glow=1.0, seed=0):
    """Foliose lichen: dark olive heart, sulphur-green blade with forked veins, a pale gold rim that glows; a dull
    umber underside. Powdery and matte."""
    def style(s, idx, part):
        L = C.local_points(part, s.p[idx])
        p = s.p[idx]
        r = np.hypot(L[:, 0], L[:, 1])
        a = np.arctan2(L[:, 1], L[:, 0])
        top = C.smoothstep(-0.5, 0.4, L[:, 2] - CUP * r * r)
        vein = 1 - C.smoothstep(0.0, 0.22, np.abs(np.sin(a * 5 + 2.5 * r + C.value_noise(p, 30 / k, seed) * 1.5)))
        vein *= C.smoothstep(0.15, 0.5, r) * (1 - C.smoothstep(0.75, 0.95, r))
        rim = C.smoothstep(0.78, 1.0, r)
        col = C.lerp3(C.lerp3(L_HEART, L_BLADE, C.smoothstep(0.1, 0.6, r)), L_RIM, rim)
        col = C.lerp3(col, L_HEART, vein * 0.6)
        col = col * (0.82 + 0.3 * C.value_noise(p, 55 / k, seed + 1))[:, None]
        col = C.lerp3(L_UNDER, col, top)
        s.albedo[idx] = col
        s.emit[idx] = L_GLOW[None, :] * (glow * (rim * (0.35 + 0.65 * top) + 0.08 * top * (1 - vein)))[:, None]
        s.disp[idx] = -0.0012 * k * vein
        s.rough[idx] = 0.9 - 0.15 * rim
        H.family(s, idx, membrane=1.0, flow=r * part.radii[0])
    return style


def lichen_root(k, seed=0):
    """The holdfast under a rosette: dark olive crust."""
    def style(s, idx, part):
        p = s.p[idx]
        s.albedo[idx] = C.lerp3(L_HEART * 0.8, L_BLADE * 0.5, C.smoothstep(-0.2, 0.4, C.value_noise(p, 40 / k, seed)))
        s.emit[idx] = 0.0
        s.disp[idx] = 0.0
        s.rough[idx] = 0.9
        H.family(s, idx, membrane=1.0, flow=p[:, 2])
    return style


def smoky(seed, strength=0.45):
    return G49.uneven_glow(crysium.shard_style("smoky", strength=strength, nodes=(0.3, 0.62), flute_glow=0.5, seed=seed),
                           seed, 0.3, 1.2)


# --------------------------------------------------------------------------------------------------------------
# Parts
# --------------------------------------------------------------------------------------------------------------

def shell_parts(b, k=K):
    """The closed volumes everything grows out of: belly, torso, hump, rump, neck and skull."""
    hide = stone_hide(PAL, k, seed=1)
    b.ellipsoid("Belly", G(0, 0.2, -0.04), (0.17, 0.36, 0.09), bone="Body", segments=(32, 14),
                style=H.glow_flesh(PAL, k, glow=0.25, flank=(0.6, 0.95), folds=9.0))
    b.ellipsoid("Torso", G(0, 0.27, -0.05), (0.21, 0.4, 0.125), bone="Body", segments=(64, 28),
                deform=C.chiselled(22, 5, depth=0.06), style=hide)
    b.ellipsoid("Hump", G(0, 0.33, 0.12), (0.2, 0.2, 0.12), rot(pitch=-8), bone="Body", segments=(48, 24),
                deform=C.chiselled(16, 9, depth=0.08), style=stone_hide(PAL, k, seed=2, crust=0.7))
    b.ellipsoid("Rump", G(0, 0.26, -0.33), (0.16, 0.14, 0.1), bone="Body", segments=(32, 16),
                deform=C.chiselled(12, 13, depth=0.08), style=stone_hide(PAL, k, seed=3))
    b.tube("Neck", [G(0, 0.29, 0.22), G(0, 0.25, 0.36), G(0, 0.21, 0.46)], [0.13, 0.11, 0.095], sides=14,
           chain=["Body", "Head"], style=stone_hide(PAL, k, seed=4, crust=0.3))
    b.ellipsoid("Head", G(*HEAD_C), (0.105, 0.17, 0.08), rot(pitch=-14), bone="Head", segments=(40, 20),
                deform=C.chiselled(22, 23, depth=0.05), style=stone_hide(PAL, k, seed=5, crust=0.2))
    # The muzzle carries the rasp lip: one wedge from the skull to the lip, no separate slab.
    b.ellipsoid("Muzzle", G(0, 0.15, 0.63), (0.088, 0.1, 0.056), rot(pitch=-20), bone="Head", segments=(32, 16),
                deform=C.chiselled(16, 29, depth=0.05), style=stone_hide(PAL, k, seed=6, crust=0.0))


class Shell:
    """Places things on the body as built (a ray finds where a line leaves the volume), as build_shardback.Shell."""

    def __init__(self):
        tmp = C.PartBuilder()
        shell_parts(tmp)
        self.tree = tmp.bvh()
        self._keep = tmp

    def exit(self, inner, d):
        d = Vector(d).normalized()
        loc, nrm, _, _ = self.tree.ray_cast(Vector(inner) + d * 0.6, -d, 1.2)
        if loc is None:
            return None, None
        return loc, (nrm if nrm.dot(d) > 0 else -nrm)

    def top(self, x, f):
        """The point and normal of the back above (x, forward)."""
        return self.exit(G(x, 0.22, f), G(0, 1, 0))


def lobe_frame(normal, out):
    z = Vector(normal).normalized()
    y = (Vector(out) - z * z.dot(out)).normalized()
    x = y.cross(z)
    return Matrix((x, y, z)).transposed()


def lichen_cluster(b, name, p, n, size, seed, lobes, cups, k=K):
    """One rosette on bone `name`: a holdfast, `lobes` ruffled fans of falling size overlapping round it (their outer
    rims raised), `cups` pixie-cup stalks with glowing cups."""
    rng = np.random.default_rng(seed)
    a_ = n.orthogonal().normalized()
    b_ = n.cross(a_)
    # The scar it grows from: raw red flesh in a torn patch, part of the body, seen only when the rosette is gone.
    saw = G49.serrated_outline(7, seed + 5, depth=0.4, jitter=0.9)
    b.ellipsoid("Scar", p - n * 0.008, (size * 0.36, size * 0.32, 0.02), n.to_track_quat("Z", "Y").to_matrix(), bone="Body",
                segments=(32, 10), style=K3.socket_floor(WOUND, k, glow=1.0, seed=seed + 2),
                deform=lambda v: Vector((v.x * saw(math.atan2(v.y, v.x)), v.y * saw(math.atan2(v.y, v.x)), v.z)))
    G49.lumpy_root(b, "LichenRoot", p + n * 0.006, n, size * 0.2, size * 0.2, seed + 1, bone=name,
                   style=lichen_root(k, seed), lobes=5, segments=(20, 10))
    b.parts[-1].chain = [name]
    start = rng.uniform(0, 2 * math.pi)
    for j in range(lobes):
        az = start + 2 * math.pi * (j + rng.uniform(-0.2, 0.2)) / lobes * (1.0 if j < lobes - 1 else 1.0)
        out = a_ * math.cos(az) + b_ * math.sin(az)
        r = size * (0.56 - 0.28 * j / max(lobes - 1, 1)) * rng.uniform(0.9, 1.12)
        lean = math.radians(rng.uniform(8, 30))
        ln = (n * math.cos(lean) - out * math.sin(lean)).normalized()
        centre = p + out * r * 0.72 + n * (0.034 + 0.007 * (j % 3))  # clear of the bake cage over the scar
        thick = max(r * 0.15, 0.0085)
        b.ellipsoid("Lobe", centre, (r * rng.uniform(0.78, 0.95), r, thick), lobe_frame(ln, out), bone=name,
                    segments=(28, 10), deform=ruffle(seed * 31 + j), style=lichen_lobe(k, glow=0.75, seed=seed + j))
        b.parts[-1].chain = [name]
    stalk = H.tube(PAL, k, L_HEART, L_RIM * 0.8, tip_glow=0.6, glow_from=0.7, rough=0.85)
    for j in range(cups):
        az = rng.uniform(0, 2 * math.pi)
        out = a_ * math.cos(az) + b_ * math.sin(az)
        base = p + out * size * rng.uniform(0.08, 0.3) - n * 0.004
        d = (n + out * rng.uniform(0.1, 0.45)).normalized()
        ln = size * rng.uniform(0.5, 0.85)
        tip = base + d * ln
        b.tube("Cup", [base, base + d * ln * 0.55 + out * 0.004, tip], [0.0095, 0.008, 0.017], sides=8, chain=[name],
               style=stalk, cap=0.3)
        b.ellipsoid("CupGlow", tip + d * 0.002, (0.015, 0.015, 0.008), lobe_frame(d, out), bone=name, segments=(12, 6),
                    style=H.inner_glow(PAL, 1.0))
        b.parts[-1].chain = [name]


def build_parts(b=None):
    b = b or C.PartBuilder()
    k = K
    rng = np.random.default_rng(15)
    shell = Shell()
    b.shell = shell
    shell_parts(b, k)
    mound = stone_hide(PAL, k, seed=30, crust=0.2)
    # The split: a trench of raw flesh along the spine between the slab rows; it shows where the lichen is gone.
    b.ellipsoid("Split", G(0, 0.395, -0.08), (0.07, 0.33, 0.045), bone="Body", segments=(28, 12),
                style=K3.socket_floor(WOUND, k, glow=0.9, seed=2))
    # Two rows of smoky crystal slabs leaning apart, uneven; each grows out of a mound of hide.
    for i, (f, len_r, len_l) in enumerate(SLABS):
        for sx, ln in ((1, len_r), (-1, len_l)):
            x = SLAB_X * sx * (1.0 + 0.25 * math.sin(i * 1.7))
            p, n = shell.top(x, f + 0.02 * sx)
            if p is None:
                continue
            d = G(0.62 * sx + rng.uniform(-0.1, 0.1), 1.0, -0.3 + rng.uniform(-0.15, 0.1)).normalized()
            radius = 0.04 + ln * 0.13
            G49.fractured_shard(b, "Slab", p - d * 0.035, d, radius, ln + 0.035, 200 + i * 2 + (sx > 0), flat=0.36,
                                tip="point" if (i + (sx > 0)) % 3 else "broken", bone="Body", chain=["Body"],
                                style=smoky(40 + i * 2 + (sx > 0)), bend=G(0.02 * sx, 0, -0.02))
            G49.lumpy_root(b, "SlabRoot", p - n * 0.012, n, radius * 1.7, radius * 0.7, 300 + i * 2 + (sx > 0),
                           bone="Body", style=mound, lobes=5, segments=(20, 10))
    # Head: brow plate, two back-swept crystal brow blades (left longer), rasp lip, throat, scraper jaws.
    b.ellipsoid("Brow", G(0, 0.262, 0.5), (0.108, 0.12, 0.036), rot(pitch=-16), bone="Head", segments=(40, 14),
                deform=C.chiselled(16, 47, depth=0.07), style=stone_hide(PAL, k, seed=7, crust=0.6))
    # A row of hooks along each brow edge, raked back, uneven.
    for j, (f, ln) in enumerate(((0.58, 0.035), (0.52, 0.05), (0.45, 0.04))):
        for sx in (1, -1):
            root = G(0.085 * sx, 0.255 - 0.03 * (f - 0.45) / 0.13, f)
            d = G(0.8 * sx, 0.6, -0.5).normalized()
            ln2 = ln * (1.25 if sx < 0 else 1.0)
            b.tube("BrowHook", [root - d * 0.02, root + d * ln2 * 0.5 + G(0, 0.006, 0), root + d * ln2 + G(0, 0.012, -0.012)],
                   [0.016, 0.011, 0.001], sides=8, chain=["Head"], style=H.hook(PAL, k, glow=0.15))
    for sx, ln in ((1, 0.13), (-1, 0.2)):
        base = G(0.075 * sx, 0.27, 0.47)
        d = G(0.5 * sx, 0.75, -0.55).normalized()
        G49.fractured_shard(b, "BrowBlade", base, d, 0.03, ln, 500 + (sx > 0), flat=0.4, tip="point", bone="Head",
                            chain=["Head"], style=smoky(60 + (sx > 0), 0.6), bend=G(0, -0.02, -0.03))
    b.ellipsoid("Lip", G(0, 0.112, 0.69), (0.098, 0.05, 0.028), rot(pitch=-10), bone="Head", segments=(32, 12),
                deform=C.chiselled(12, 61, depth=0.06), style=H.band_plates(LEGP, k, 3, height=0.003))
    b.ellipsoid("Throat", G(0, 0.1, 0.6), (0.05, 0.05, 0.02), bone="Head", style=H.inner_glow(PAL, 0.55), segments=(14, 8))
    for side, sx in SIDES:
        b.tube("Jaw", [K3.gp(q, sx) for q in JAW], [0.034, 0.03, 0.02, 0.004], sides=10, chain=[f"Jaw_{side}"],
               style=H.blade(LEGP, k, glow=0.5, teeth=5), flatten=0.5)
        # Cheek spikes raked back: the skull is a weapon too.
        root = K3.gp((0.085, 0.2, 0.47), sx)
        b.tube("CheekSpike", [root, root + K3.gp((0.05, 0.01, -0.03), sx), root + K3.gp((0.085, 0.03, -0.1), sx)],
               [0.02, 0.012, 0.001], sides=8, chain=["Head"], style=H.hook(PAL, k, glow=0.2))
    # Tail with a crystal club.
    tail = [G(*q) for q in TAIL]
    b.tube("Tail", [G(0, 0.26, -0.3)] + tail, [0.1, 0.085, 0.065, 0.05], sides=12, chain=["Body", "Tail"],
           style=stone_hide(PAL, k, seed=8, crust=0.3))
    for j, (dx, du, ln) in enumerate(((0.0, 0.7, 0.11), (0.6, 0.35, 0.08), (-0.6, 0.3, 0.09), (0.1, -0.1, 0.07))):
        d = G(dx, du, -1.0).normalized()
        G49.fractured_shard(b, "Club", tail[-1] - d * 0.03, d, 0.026, ln + 0.03, 600 + j, flat=0.6, tip="point",
                            bone="Tail", chain=["Tail"], style=smoky(70 + j, 0.5))
    for i, (q, r, yaw) in enumerate(SCUTES):
        for side, sx in SIDES:
            b.ellipsoid("Scute", K3.gp(q, sx), r, rot(yaw * sx, 4, 52 * sx), bone="Body", segments=(20, 10),
                        deform=C.chiselled(9, 110 + i * 2 + (sx > 0), depth=0.2), style=stone_hide(PAL, k, seed=50 + i, crust=0.8))
    # Lichen rosettes, each its own island on its own bone (remeshed apart from the body, see main).
    for ci, (name, (x, f), size, lobes, cups) in enumerate(LICHEN):
        p, n = shell.top(x, f)
        n = (n + G(0, 1.2, 0)).normalized()
        lichen_cluster(b, name, p, n, size, 700 + ci * 17, lobes, cups, k)
    # Limbs: long knuckle-walking arms in front (the spurred elbows stand above the back), short pillars behind.
    for (side, i), lg in legs().items():
        hip, knee, foot = lg.rest_points
        sx = -1 if side == "L" else 1
        thick = (1.15, 1.0, 1.05)[i - 1]
        hide = stone_hide(LEGP, k, seed=20 + i, crust=0.25 if i == 1 else 0.0)
        b.tube("LegUpper", [hip, hip.lerp(knee, 0.5) + Vector((0, 0, 0.015)), knee],
               [0.075 * thick, 0.066 * thick, 0.05 * thick], sides=10, chain=[lg.names[0]], style=hide)
        # A greave of hide over the upper limb, chiselled: the legs are armoured columns, not tubes.
        mid = hip.lerp(knee, 0.55)
        along = (knee - hip).normalized()
        b.ellipsoid("Greave", mid + K3.gp((0.02, 0.012, 0.0), sx), (0.062 * thick, 0.11 * thick if i == 1 else 0.07, 0.058 * thick),
                    along.to_track_quat("Y", "Z").to_matrix(), bone=lg.names[0], segments=(18, 10),
                    deform=C.chiselled(8, 140 + i * 2 + (sx > 0), depth=0.18), style=stone_hide(PAL, k, seed=60 + i, crust=0.5))
        b.ellipsoid("Knee", knee, (0.052 * thick,) * 3, bone=lg.names[0], segments=(16, 8),
                    deform=C.chiselled(8, 80 + i, depth=0.16), style=stone_hide(LEGP, k, seed=26, crust=0.5))
        b.parts[-1].chain = [lg.names[0], lg.names[1]]
        b.tube("LegLower", [knee, knee.lerp(foot, 0.5) + K3.gp((0.012, 0.0, 0.0), sx), foot + Vector((0, 0, 0.03))],
               [0.05 * thick, 0.046 * thick, 0.056 * thick], sides=10, chain=[lg.names[1]], style=hide)
        b.ellipsoid("Foot", foot + G(0, 0.022, 0.012), (0.064 * thick, 0.074 * thick, 0.03), bone=lg.names[1],
                    segments=(16, 8), style=H.band_plates(LEGP, k, 2, height=0.002))
        if i == 1:
            sd = K3.gp((0.75, 0.9, -0.3), sx).normalized()
            G49.fractured_shard(b, "Spur", knee - sd * 0.02, sd, 0.022, 0.12 if sx < 0 else 0.09, 90 + (sx > 0),
                                flat=0.5, tip="point", bone=lg.names[0], chain=[lg.names[0]], style=smoky(80 + (sx > 0), 0.6))
    return b


def bones():
    out = [("Root", G(0, 0, 0), G(0, 0, 0.12), None, True),
           ("Body", G(0, 0.27, -0.2), G(0, 0.29, 0.24), "Root", True),
           ("Head", G(0, 0.26, 0.32), G(0, 0.18, 0.6), "Body", True),
           ("Tail", G(*TAIL[0]), G(*TAIL[2]), "Body", True)]
    for side, sx in SIDES:
        out.append((f"Jaw_{side}", K3.gp(JAW[0], sx), K3.gp(JAW[3], sx), "Head", True))
    shell = Shell()
    for name, (x, f), size, lobes, cups in LICHEN:
        p, n = shell.top(x, f)
        n = (n + G(0, 1.2, 0)).normalized()
        out.append((name, p, p + n * 0.12, "Body", True))
    for lg in legs().values():
        out += lg.rest_bones("Body")
    return out


# --------------------------------------------------------------------------------------------------------------
# Animation
# --------------------------------------------------------------------------------------------------------------

def body_specs(offset=None, pitch_=0.0, roll=0.0, yaw=0.0, head=0.0, head_yaw=0.0, jaws=0.0, tail=0.0, tail_up=0.0,
               lichen=None):
    specs = {"Root": {"rot": []},
             "Body": {"rot": [(Z, yaw), (Yv, roll), (X, pitch_)], "loc": offset if offset is not None else Vector()},
             "Head": {"rot": [(Z, head_yaw), (X, head)]},
             "Tail": {"rot": [(Z, tail), (X, tail_up)]}}
    for side, sx in SIDES:
        specs[f"Jaw_{side}"] = {"rot": [(Z, -sx * jaws)]}
    for name in LICHEN_NAMES:
        specs[name] = {"rot": [], "scale": (lichen or {}).get(name, 1.0)}
    return specs


WALK_FRAMES = 36
STRIDE, LIFT, STANCE = 0.2, 0.05, 0.64
# A slow wave from the rear leg to the front one on each side, the sides half a cycle apart.
PHASES = {("L", 3): 0.0, ("L", 2): 0.17, ("L", 1): 0.34, ("R", 3): 0.5, ("R", 2): 0.67, ("R", 1): 0.84}
REST_JAW = math.radians(3)


def rest_feet(lg):
    return {key: l.foot for key, l in lg.items()}


def walk_spec(poser):
    lg = legs()

    def spec(t, f):
        w = 2 * math.pi * t
        specs = body_specs(offset=Vector((0, 0, 0.007 * math.cos(2 * w))), roll=math.radians(3) * math.sin(w),
                           yaw=math.radians(2.5) * math.sin(w + 0.6), pitch_=math.radians(1.2) * math.sin(2 * w),
                           head=math.radians(4) * math.sin(2 * w + 0.6), head_yaw=math.radians(6) * math.sin(w + 0.3),
                           jaws=REST_JAW + math.radians(5) * (0.5 + 0.5 * math.sin(2 * w)),
                           tail=math.radians(9) * math.sin(w - 0.8), tail_up=math.radians(3) * math.sin(2 * w))
        return K3.place_legs(poser, specs, lg, K3.gait_feet(lg, t, PHASES, STANCE, STRIDE, LIFT))
    return WALK_FRAMES, spec, True


def idle_spec(poser):
    lg = legs()

    def spec(t, f):
        w = 2 * math.pi * t
        # Grazing: the head dips and the jaws scrape twice per loop. Frame 0 is the neutral pose (Strike starts there).
        graze = max(0.0, math.sin(w)) ** 2
        scrape = graze * (0.5 + 0.5 * math.sin(8 * w))
        specs = body_specs(offset=Vector((0, 0, 0.004 * math.sin(w))), roll=math.radians(1.2) * math.sin(w),
                           pitch_=math.radians(2.0) * graze, head=math.radians(9) * graze,
                           head_yaw=math.radians(8) * math.sin(w) * (1 - graze), jaws=REST_JAW + math.radians(14) * scrape,
                           tail=math.radians(7) * math.sin(w), tail_up=math.radians(2) * math.sin(2 * w))
        return K3.place_legs(poser, specs, lg, rest_feet(lg))
    return 72, spec, True


def hit_spec(poser):
    lg = legs()

    def spec(t, f):
        k = K2.recoil(t)
        specs = body_specs(offset=Vector((0, 0.02 * k, 0.012 * k)), pitch_=math.radians(-5) * k, roll=math.radians(4) * k,
                           head=math.radians(-10) * k, jaws=REST_JAW + math.radians(22) * max(k, 0.0),
                           tail=math.radians(12) * k)
        return K3.place_legs(poser, specs, lg, rest_feet(lg))
    return 14, spec, False


def death_spec(poser):
    lg = legs()

    def spec(t, f):
        jerk = math.sin(math.pi * min(1.0, t / 0.18)) if t < 0.18 else 0.0
        fall = K2.ease(0.08, 0.55, t)
        twitch = math.exp(-max(0.0, t - 0.6) * 6) * math.sin(t * 50) * (1 if t > 0.6 else 0)
        # The lichen dies with it: the rosettes wither to stubs, front to back.
        lichen = {n: 1.0 - 0.75 * K2.ease(0.25 + 0.06 * i, 0.7 + 0.05 * i, t) for i, n in enumerate(LICHEN_NAMES)}
        specs = body_specs(offset=Vector((0, 0, 0.02 * jerk - 0.13 * fall)), roll=math.radians(10) * fall,
                           pitch_=math.radians(4) * fall, head=math.radians(16) * fall + math.radians(3) * twitch,
                           jaws=REST_JAW + math.radians(24) * fall, tail=math.radians(14) * fall, lichen=lichen)
        return K3.splay_feet(poser, specs, lg, fall, twitch, out=1.25, kick_keys={("L", 1), ("R", 2), ("L", 3)})
    return 44, spec, False


STRIKE_FRAMES, STRIKE_IMPACT = 24, 10


def strike_spec(poser):
    """A head butt with the brow blades: coil back, lunge down and forward, hold two frames, settle on Idle frame 0."""
    lg = legs()

    def spec(t, f):
        frame = t * STRIKE_FRAMES
        coil = K2.pulse(frame, 0.0, 5.0, STRIKE_IMPACT - 1.0)
        blow = K2.ease(6.0, STRIKE_IMPACT, frame) ** 2 * (1 - K2.ease(STRIKE_IMPACT + 2.0, 21.0, frame))
        ring = math.exp(-max(0.0, frame - STRIKE_IMPACT - 2) * 0.35) * math.sin((frame - STRIKE_IMPACT - 2) * 0.9) \
            * (frame > STRIKE_IMPACT + 2) * 0.12
        specs = body_specs(offset=Vector((0, 0.035 * coil - 0.07 * blow, 0.012 * coil - 0.015 * blow)),
                           pitch_=math.radians(-5) * coil + math.radians(7) * (blow + ring),
                           head=math.radians(-16) * coil + math.radians(24) * (blow + ring),
                           jaws=REST_JAW + math.radians(26) * coil * (1 - blow), tail=math.radians(10) * coil,
                           tail_up=math.radians(-8) * blow)
        return K3.place_legs(poser, specs, lg, rest_feet(lg))
    return STRIKE_FRAMES, spec, False


REGROW_FRAMES = 48
REGROW_FROM = 0.12  # the stub a shed rosette regrows from


def regrow_starts():
    """The frame each rosette starts to swell: the last one shed (Lichen_6) regrows first."""
    return {n: 4 + 5 * i for i, n in enumerate(reversed(LICHEN_NAMES))}


def regrow_spec(poser):
    lg = legs()
    starts = regrow_starts()

    def spec(t, f):
        frame = t * REGROW_FRAMES
        w = 2 * math.pi * t
        lichen = {}
        for name, start in starts.items():
            g = K2.ease(start, start + 12.0, frame)
            over = math.sin(math.pi * K2.ease(start + 8.0, start + 18.0, frame)) * 0.12
            lichen[name] = REGROW_FROM + (1.0 - REGROW_FROM) * g + over
        swell = K2.pulse(t, 0.0, 0.4, 1.0)
        specs = body_specs(offset=Vector((0, 0, 0.01 * swell)), pitch_=math.radians(-2.5) * swell,
                           roll=math.radians(1.5) * math.sin(3 * w) * swell, head=math.radians(-7) * swell,
                           jaws=REST_JAW + math.radians(8) * swell, tail=math.radians(8) * math.sin(2 * w) * swell,
                           lichen=lichen)
        return K3.place_legs(poser, specs, lg, rest_feet(lg))
    return REGROW_FRAMES, spec, False


CLIPS = {"Walk": walk_spec, "Idle": idle_spec, "Hit": hit_spec, "Death": death_spec, "Strike": strike_spec,
         "Regrow": regrow_spec}
CLIP_SCALES = None  # every clip keys the lichen scale (1 outside Regrow and Death)
RIGID = {"Scar", "Scute", "Greave", "Lobe", "Cup", "CupGlow", "LichenRoot", "Slab", "SlabRoot", "Brow", "BrowBlade", "Club", "Spur", "Split"}
# LOD1: jaws fold into the head, each leg is one bone; tail and lichen bones stay. 16 bones.
LOD_DROP = {"Jaw_L": "Head", "Jaw_R": "Head", **{f"Leg_{s}{i}_Lower": f"Leg_{s}{i}_Upper" for s, _ in SIDES for i in (1, 2, 3)}}
LOD_AIMS = {f"Leg_{s}{i}_Upper": (f"Leg_{s}{i}_Upper", f"Leg_{s}{i}_Lower") for s, _ in SIDES for i in (1, 2, 3)}


# --------------------------------------------------------------------------------------------------------------
# Rosettes as islands of their own (the Shardback's round-49G method, for the Lichen_n bones)
# --------------------------------------------------------------------------------------------------------------

def drop_specks_after_bake():
    import build_bulwark as BW
    plain = C.build_mesh_asset

    def build_mesh_asset(*a, **kw):
        asset = plain(*a, **kw)
        asset.specks_dropped = BW.drop_specks(asset.low, min_verts=10)
        return asset
    C.build_mesh_asset = build_mesh_asset


def separate_cluster_fuse(builder):
    """The remesh runs twice, once for the body and once for the rosettes, and the two surfaces are joined: a rosette
    passes into the back but shares no vertex with it, so scaling its bone moves nothing else."""
    import bmesh
    import bpy
    plain = C.fuse

    def part_mesh(obj, keep):
        o2 = C.link(bpy.data.objects.new(obj.name + "_split", obj.data.copy()))
        bm = bmesh.new()
        bm.from_mesh(o2.data)
        bm.faces.ensure_lookup_table()
        bmesh.ops.delete(bm, geom=[bm.faces[i] for i in np.nonzero(~keep)[0]], context="FACES")
        bm.to_mesh(o2.data)
        bm.free()
        return o2

    def fuse(obj, voxel, smooth_iterations=6):
        if len(obj.data.polygons) != len(builder.face_pid):
            return plain(obj, voxel, smooth_iterations)
        owner = np.array([builder.parts[p].chain[0] if builder.parts[p].name in CLUSTER_PARTS else "" for p in builder.face_pid])
        verts, faces = [], []
        for keep in [owner == ""] + [owner == n for n in LICHEN_NAMES]:
            o2 = part_mesh(obj, keep)
            me = plain(o2, voxel, smooth_iterations)
            data = o2.data
            bpy.data.objects.remove(o2)
            bpy.data.meshes.remove(data)
            co = np.empty(len(me.vertices) * 3)
            me.vertices.foreach_get("co", co)
            base = sum(len(v) for v in verts)
            verts.append(co.reshape(-1, 3))
            faces += [[base + i for i in p.vertices] for p in me.polygons]
            bpy.data.meshes.remove(me)
        mesh = bpy.data.meshes.new(obj.name + "_fused")
        mesh.from_pydata(np.concatenate(verts).tolist(), [], faces)
        mesh.update()
        C.log("Lichenhide rosettes remeshed apart:", len(faces), "faces")
        return mesh
    C.fuse = fuse


def cluster_weights():
    """After every skinning each mesh island is made pure: an island led by a Lichen_n bone goes wholly to it, every
    other island loses its Lichen_n weights (renormalised; Body if nothing is left)."""
    import check_floating_parts as F
    plain = C.skin

    def skin(mesh_obj, arm, builder, *a, **kw):
        out = plain(mesh_obj, arm, builder, *a, **kw)
        groups = {g.index: g.name for g in mesh_obj.vertex_groups}
        by_name = {g.name: g for g in mesh_obj.vertex_groups}
        body = by_name.get("Body") or mesh_obj.vertex_groups.new(name="Body")
        verts = mesh_obj.data.vertices
        fixed = 0
        for isl in F.islands(mesh_obj.data):
            # A rosette island is one where the lichen bones hold a real share (the body island holds almost none;
            # nearest-part skinning gives the sunk vertices of a rosette to the Body, so "dominant" is not enough).
            tally = {}
            for i in isl:
                for g in verts[int(i)].groups:
                    tally[groups[g.group]] = tally.get(groups[g.group], 0.0) + g.weight
            lich = {n: w for n, w in tally.items() if n.startswith("Lichen_")}
            own = max(lich, key=lich.get) if lich and sum(lich.values()) > 0.15 * sum(tally.values()) else None
            for i in isl:
                v = verts[int(i)]
                ws = {groups[g.group]: g.weight for g in v.groups}
                if own:
                    new = {own: 1.0}
                else:
                    new = {n: w for n, w in ws.items() if not n.startswith("Lichen_")}
                    tot = sum(new.values())
                    new = {n: w / tot for n, w in new.items()} if tot > 1e-6 else {"Body": 1.0}
                if new == ws:
                    continue
                for g in list(v.groups):
                    mesh_obj.vertex_groups[g.group].remove([v.index])
                for n, w in new.items():
                    (by_name.get(n) or body).add([v.index], w, "REPLACE")
                fixed += 1
        C.log(mesh_obj.name, "rosette weights made pure on", fixed, "vertices")
        return out
    C.skin = skin


def shed_render(arm, actions, out, scales, path, camera):
    """The creature with its rosettes at the given scales (as Unity sets them over the pose)."""
    import bpy
    muted = [fc for fc in K2.action_fcurves(actions["Idle"]) if fc.data_path.endswith(".scale")]
    for fc in muted:
        fc.mute = True
    C.set_action(arm, actions["Idle"], 0)
    for name in LICHEN_NAMES:
        s = max(scales.get(name, 1.0), 0.001)
        arm.pose.bones[name].scale = (s, s, s)
    bpy.context.view_layer.update()
    result = C.render(camera, os.path.join(out, path), 960, 720)
    for name in LICHEN_NAMES:
        arm.pose.bones[name].scale = (1.0, 1.0, 1.0)
    for fc in muted:
        fc.mute = False
    return result


def main():
    drop_specks_after_bake()
    uvlayout.SPARSE_FIX = True
    builder = build_parts()
    separate_cluster_fuse(builder)
    cluster_weights()
    norender = bool(C.cli_args().get("norender"))
    layout = [("Walk", 0, (-1.0, 0.6), 0.2), ("Walk", 10, (0.2, 0.9), -0.15), ("Regrow", 14, (1.2, 0.4), 0.3),
              ("Walk", 5, (-0.5, -0.4), 0.0), ("Walk", 20, (0.8, -0.6), -0.3), ("Idle", 20, (-1.6, -0.2), 0.4)]
    previews = dict(target=(0, 0.0, 0.3), distance=2.5, move=("Walk", 4), layout=layout,
                    strips=[("Walk", "side", range(0, WALK_FRAMES, 4)), ("Regrow", "close", range(0, REGROW_FRAMES, 6)),
                            ("Strike", "side", range(0, STRIKE_FRAMES, 3)), ("Death", "close", range(0, 45, 6))],
                    macros=[("lichen", G(0.0, 0.5, 0.0), 0.5, -50, 35), ("head", G(0.0, 0.2, 0.55), 0.45, -25, 15),
                            ("split", G(0.0, 0.45, -0.2), 0.4, -90, 60)],
                    rig_scale=1.2, power=("Regrow", 16))
    asset, arm, actions, lod = K3.run_creature(
        NAME, builder, bones(), CLIPS, tris=3950, families=("rock", "membrane", "crystal"), game_scale=GAME_SCALE,
        rigid=RIGID, blend=2, lod_drop=LOD_DROP, lod_aims=LOD_AIMS, scale_bones=LICHEN_NAMES, clip_scales=CLIP_SCALES,
        extra=H.weathering(K, scratches=0.4, dust=0.3, seed=15), specular=0.25, emission_strength=2.5,
        report={"lichen_bones_in_shed_order": LICHEN_NAMES, "regrow_start_frames": regrow_starts(),
                "regrow_stub_scale": REGROW_FROM, "strike_impact_frame": STRIKE_IMPACT,
                "walk_distance_per_loop": round(STRIDE / STANCE, 3), "pivot": "ground, body centre",
                "regrowth": "scale Lichen_n (LateUpdate, over the clip's keys): 1 = whole, 0 = shed; shed in list "
                            "order as health falls, regrow in reverse; the red trench under them is in the body maps"},
        previews=None if norender else previews, mirror=False)
    if not norender:
        out = C.preview_dir()
        cam = C.closeup_camera(Vector((0, 0.05, 0.25)), 3.4, azimuth=-38, elevation=40, lens=55)
        half = {n: 0.0 for n in LICHEN_NAMES[:3]}
        half[LICHEN_NAMES[3]] = 0.5
        paths = [shed_render(arm, actions, out, {}, "lichenhide_state_whole.png", cam),
                 shed_render(arm, actions, out, half, "lichenhide_state_half.png", cam),
                 shed_render(arm, actions, out, {n: 0.0 for n in LICHEN_NAMES}, "lichenhide_state_bare.png", cam)]
        C.contact_sheet([os.path.join(out, p) if not os.path.isabs(str(p)) else p for p in
                         ("lichenhide_state_whole.png", "lichenhide_state_half.png", "lichenhide_state_bare.png")],
                        os.path.join(out, "lichenhide_states.png"), 3, 640)
    if C.cli_args().get("nodetail"):
        return
    try:
        import lichenhide_detail
    except ImportError:
        C.log("lichenhide_detail.py not present: body only")
        return
    lichenhide_detail.run(norender=norender)


if __name__ == "__main__":
    main()
