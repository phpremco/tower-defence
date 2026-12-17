"""Materials of Northern Crown look kit 3 (levels 11 to 20 and the continent's dressing). Every style is matte; light
sits only in narrow cracks, eyes and lamps. Used by build_env_north_marks3.py, build_env_north_dress.py and
build_env_north_lake.py."""

import math

import numpy as np

import build_env_north_marks as N
import common as C
import env_kit as E
from build_env_north_marks import RIME, SNOW
from north_styles2 import put

ss, vn = N.ss, N.vn
AMBER = np.array((1.0, 0.46, 0.1))
LAMP = np.array((1.0, 0.86, 0.6))
JADE = np.array((0.3, 0.95, 0.8))

# (dark, light, hard bed, seam) per level.
ROSE = ((0.33, 0.2, 0.215), (0.58, 0.41, 0.385), (0.75, 0.6, 0.55), (0.14, 0.085, 0.1))
SAGE = ((0.2, 0.22, 0.19), (0.43, 0.45, 0.35), (0.62, 0.65, 0.5), (0.07, 0.08, 0.07))
GOLD = ((0.31, 0.235, 0.12), (0.6, 0.48, 0.25), (0.72, 0.62, 0.38), (0.09, 0.07, 0.05))
IVORY = ((0.44, 0.4, 0.36), (0.73, 0.69, 0.6), (0.8, 0.77, 0.7), (0.17, 0.15, 0.17))
OXBLOOD = ((0.2, 0.07, 0.075), (0.42, 0.18, 0.14), (0.56, 0.31, 0.25), (0.07, 0.025, 0.03))
NIGHT = ((0.075, 0.08, 0.17), (0.2, 0.225, 0.37), (0.3, 0.36, 0.5), (0.025, 0.025, 0.07))
SHINGLE = ((0.15, 0.16, 0.185), (0.34, 0.355, 0.4), (0.48, 0.51, 0.55), (0.05, 0.055, 0.07))
TUFA = ((0.33, 0.45, 0.43), (0.6, 0.69, 0.63), (0.74, 0.81, 0.75), (0.13, 0.24, 0.24))


def bedded(pal, seed, snow=1.0, beds=9.0, tilt=(0.2, 0.1), thr=0.5, rough=0.8, foot=0.8):
    """Layered stone in a level's own colours: hard pale beds stand out, seams cut in, snow lies on the steps."""
    dark, light, hard_c, seam_c = (np.array(x) for x in pal)

    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        bed = p[:, 2] + tilt[0] * p[:, 0] + tilt[1] * p[:, 1] + 0.1 * vn(p, 1.5, seed)
        wave = np.sin(bed * beds * 2 * math.pi / 2.4)
        hard = ss(0.55, 0.9, wave) * ss(-0.35, 0.25, vn(p, 1.3, seed + 1))
        seam = ss(-0.8, -0.97, wave)
        grain = vn(p, 7, seed + 3)
        col = C.lerp3(dark, light, np.clip(0.5 + 0.55 * vn(p, 1.8, seed + 2) + 0.3 * n[:, 2], 0, 1)) * (0.92 + 0.14 * grain)[:, None]
        col = C.lerp3(col, hard_c, hard * 0.6)
        crack = (1 - ss(0.0, 0.035, np.abs(vn(p * np.array((1, 1, 0.5)), 4.5, seed + 4)))) * ss(-0.1, 0.3, vn(p, 2, seed + 5))
        col = C.lerp3(col, seam_c, np.clip(crack + 0.7 * seam, 0, 1) * 0.9)
        lying = ss(thr, thr + 0.2, n[:, 2] + 0.16 * vn(p, 5, seed + 6)) * snow
        base = (1 - ss(0.0, 0.3, p[:, 2] + 0.12 * vn(p, 3, seed + 7))) * min(1.0, snow) * foot
        dust = np.clip(lying + base, 0, 1)
        col = C.lerp3(col, SNOW * (0.92 + 0.08 * vn(p, 18, seed + 8))[:, None], dust)
        put(s, idx, col, 0.0, 0.02 * hard - 0.014 * seam - 0.014 * crack + 0.012 * dust, np.clip(rough + 0.1 * dust, 0, 1), E.FAM_ROCK, bed)
    return style


def carved(pal, seed, snow=0.6, glyph=7.0, metal=0.0):
    """Dressed stone of the old builders: chisel lines, worn cut marks in rows (no letters), a little tarnished bronze."""
    dark, light, hard_c, seam_c = (np.array(x) for x in pal)

    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        q = C.local_points(part, p)
        worn = ss(-0.2, 0.5, vn(p, 2.2, seed))
        tool = 0.5 + 0.5 * np.sin((p[:, 0] + p[:, 2] * 0.8 + p[:, 1]) * 38 + 2 * vn(p, 4, seed + 1))
        col = C.lerp3(dark, light, np.clip(0.55 + 0.5 * vn(p, 1.7, seed + 2), 0, 1)) * (0.94 + 0.06 * tool)[:, None]
        # Cut marks: short upright strokes of uneven length in a band round the middle of the block.
        u = q[:, 0] * glyph
        cell = np.floor(u)
        ln = 0.18 + 0.3 * np.abs(np.sin(cell * 12.9898 + seed) * 43758.5 % 1.0)
        on = (np.abs(np.sin(cell * 78.233 + seed) * 9631.7) % 1.0) > 0.3
        stroke = (1 - ss(0.1, 0.2, np.abs(u - cell - 0.5))) * (1 - ss(ln, ln + 0.06, np.abs(q[:, 2]))) * on * ss(0.35, 0.6, np.abs(n[:, 1]))
        stroke = stroke * (1 - 0.6 * worn)
        crack = (1 - ss(0.0, 0.03, np.abs(vn(p, 2.6, seed + 4)))) * ss(0.0, 0.4, vn(p, 1.3, seed + 5))
        col = C.lerp3(col, hard_c, 0.35 * ss(0.5, 0.9, vn(p, 6, seed + 6)))
        col = C.lerp3(col, seam_c, np.clip(0.85 * stroke + 0.8 * crack, 0, 1))
        if metal:
            col = C.lerp3(col, np.array((0.47, 0.29, 0.11)), stroke * metal)
        frost = np.clip(ss(0.5, 0.8, n[:, 2] + 0.2 * vn(p, 5, seed + 7)) * snow + (1 - ss(0.0, 0.35, p[:, 2] + 0.15 * vn(p, 3, seed + 8))) * snow * 0.6, 0, 1)
        col = C.lerp3(col, SNOW, frost)
        put(s, idx, col, 0.0, -0.03 * stroke - 0.016 * crack + 0.012 * frost, 0.78, E.FAM_ROCK, p[:, 2])
    return style


def char_rock(seed, heat=0.0, snow=0.9, inner=None):
    """Scorched rock: charcoal, crazed, rust where it met water; snow only on the cold top. `heat` lights its cracks
    amber, strongest near the ground and on faces turned to `inner` (a point)."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        craze = np.abs(vn(p, 3.2, seed)) + 0.25 * np.abs(vn(p, 9, seed + 1))
        crack = 1 - ss(0.0, 0.07, craze)
        col = C.lerp3(np.array((0.075, 0.06, 0.06)), np.array((0.235, 0.2, 0.19)), ss(-0.5, 0.7, vn(p, 2.4, seed + 2)))
        col = C.lerp3(col, np.array((0.36, 0.17, 0.09)), 0.45 * ss(0.2, 0.7, vn(p, 4, seed + 3)))
        near = ss(2.2, 0.2, p[:, 2])
        if inner is not None:
            d = np.asarray(inner) - p
            d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-6)
            near = np.clip(0.25 * near + ss(0.2, 0.8, (n * d).sum(axis=1)) * ss(3.4, 0.4, p[:, 2]), 0, 1)
        lit = crack * near * heat
        frost = ss(0.5, 0.8, n[:, 2] + 0.2 * vn(p, 4, seed + 4)) * snow * (1 - np.clip(lit * 2, 0, 1)) * ss(0.3, 0.8, p[:, 2] + 0.4)
        col = C.lerp3(col, np.array((0.03, 0.02, 0.02)), crack * 0.8)
        col = C.lerp3(col, AMBER, np.clip(lit, 0, 1))
        col = C.lerp3(col, SNOW, frost)
        put(s, idx, col, AMBER[None, :] * np.clip(lit, 0, 1)[:, None], -0.02 * crack + 0.014 * frost, 0.86, E.FAM_ROCK, p[:, 2])
    return style


def ember_core(seed, z0=0.0, h=2.0, lit=0.95):
    """The heat itself: an orange heart under a broken black skin, darker towards the top."""
    def style(s, idx, part):
        p = s.p[idx]
        skin = ss(-0.15, 0.25, vn(p, 4.5, seed) + 0.5 * ss(z0 + 0.2 * h, z0 + h, p[:, 2]))
        edge = ss(0.5, 0.0, np.abs(skin - 0.4))
        col = C.lerp3(AMBER, np.array((0.09, 0.05, 0.04)), skin)
        emit = C.lerp3(np.array((1.0, 0.6, 0.18)), np.array((0.9, 0.22, 0.03)), skin) * ((1 - skin) * lit + 0.1 * edge)[:, None]
        put(s, idx, col, np.clip(emit, 0, 1), 0.02 * skin, 0.7, E.FAM_ROCK, p[:, 2])
    return style


def slab_ice(seed, tone=0, rim=1.0, glow=0.0, grain=1.0):
    """A thick plate of lake ice: dark clear body, white where it broke (edges), rime on what faces up.
    tone 0: smoke black (15), 1: turquoise (16), 2: green-black (20), 3: the continent's blue. `grain` > 1 for small props:
    finer cracks and clouds."""
    deep, body, edge = (((0.055, 0.065, 0.085), (0.2, 0.235, 0.28), (0.74, 0.8, 0.86)),
                        ((0.05, 0.27, 0.29), (0.25, 0.53, 0.52), (0.8, 0.9, 0.87)),
                        ((0.025, 0.085, 0.09), (0.09, 0.28, 0.27), (0.7, 0.85, 0.84)),
                        ((0.04, 0.12, 0.21), (0.16, 0.36, 0.49), (0.76, 0.85, 0.93)))[tone]
    deep, body, edge = np.array(deep), np.array(body), np.array(edge)

    def style(s, idx, part):
        p, n = s.p[idx] * grain, s.n[idx]
        q = C.local_points(part, s.p[idx])
        plate = part.kind == "ellipsoid"
        side = ss(0.75, 0.35, np.abs(q[:, 2])) if plate else np.zeros(len(idx))
        layer = 0.5 + 0.5 * np.sin(q[:, 2] * 9 + 2 * vn(p, 3, seed)) if plate else np.ones(len(idx))
        cloud = vn(p, 1.6, seed + 1)
        col = C.lerp3(deep, body, ss(-0.3, 0.7, cloud))
        crack = (1 - ss(0.0, 0.04, np.abs(vn(p, 2.3, seed + 2)))) * ss(-0.35, 0.1, vn(p, 1.2, seed + 3))
        sheet = np.exp(-np.abs(vn(p, 1.7, seed + 4)) / 0.07) * ss(0.0, 0.5, vn(p, 2.4, seed + 5))
        col = C.lerp3(col, edge, np.clip(side * (0.3 + 0.5 * layer) * rim + 0.75 * crack + 0.4 * sheet, 0, 1))
        frost = ss(0.55, 0.95, n[:, 2] + 0.25 * vn(p, 4, seed + 6)) * 0.75 + (1 - ss(0.0, 0.25, s.p[idx][:, 2] + 0.12 * vn(p, 3, seed + 7))) * 0.6
        frost = np.clip(frost, 0, 1)
        col = C.lerp3(col, RIME, frost)
        emit = JADE[None, :] * (crack * ss(0.0, 0.4, vn(p, 1.1, seed + 8)) * glow * (1 - frost))[:, None]
        put(s, idx, col, emit, (0.01 * layer * side - 0.01 * crack + 0.008 * frost) / grain ** 0.5, np.clip(0.4 + 0.45 * frost, 0, 1), E.FAM_CRYSTAL, p[:, 2])
    return style


def melt_water(seed, glow=0.16):
    """Standing melt water: turquoise, darker in the middle, a skin of new ice creeping in from the rim."""
    def style(s, idx, part):
        p = s.p[idx]
        q = C.local_points(part, p)
        r = np.hypot(q[:, 0], q[:, 1])
        skin = ss(0.62, 0.8, r + 0.12 * vn(p, 5, seed))
        col = C.lerp3(np.array((0.04, 0.34, 0.36)), np.array((0.14, 0.6, 0.56)), ss(-0.2, 0.75, r - 0.2 + 0.3 * vn(p, 2.5, seed + 1)))
        col = C.lerp3(col, np.array((0.76, 0.88, 0.85)), skin * 0.8)
        put(s, idx, col, np.array((0.08, 0.6, 0.55))[None, :] * ((1 - skin) * glow)[:, None], 0.006 * skin, np.clip(0.2 + 0.5 * skin, 0, 1), E.FAM_CRYSTAL, r)
    return style


def horn_bone(seed, dark=(0.2, 0.15, 0.14), light=(0.72, 0.66, 0.56), tip=None, rime=0.6, rings=22.0):
    """Grown horn: ringed, dark at the root, pale and split towards the point (tubes and shards)."""
    dark, light = np.array(dark), np.array(light)

    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        t, _, _ = C.tube_param(part, p)
        run = t * C.axis_length(part)
        ring = 0.5 + 0.5 * np.sin(run * rings + 1.2 * vn(p, 3, seed))
        split = (1 - ss(0.0, 0.05, np.abs(vn(p * np.array((2.4, 2.4, 0.5)), 2.2, seed + 1)))) * ss(0.2, 0.6, t)
        col = C.lerp3(dark, light, ss(0.05, 0.75, t + 0.12 * vn(p, 3, seed + 2))) * (0.82 + 0.2 * ring)[:, None]
        if tip is not None:
            col = C.lerp3(col, np.array(tip), ss(0.72, 0.8, t))
        col = C.lerp3(col, dark * 0.4, split * 0.8)
        frost = ss(0.45, 0.9, n[:, 2] + 0.2 * vn(p, 5, seed + 3)) * rime
        col = C.lerp3(col, RIME, frost)
        put(s, idx, col, 0.0, 0.014 * ring - 0.012 * split, 0.72, E.FAM_MEMBRANE, run)
    return style


def bronze(seed, frosted=0.4):
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        col = C.lerp3(np.array((0.2, 0.12, 0.06)), np.array((0.52, 0.33, 0.13)), ss(-0.5, 0.5, vn(p, 3, seed)))
        col = C.lerp3(col, np.array((0.24, 0.42, 0.36)), 0.6 * ss(0.2, 0.6, vn(p, 4.5, seed + 1)))
        frost = ss(0.5, 0.9, n[:, 2] + 0.2 * vn(p, 5, seed + 2)) * frosted
        col = C.lerp3(col, RIME, frost)
        put(s, idx, col, 0.0, 0.006 * vn(p, 8, seed + 3), 0.62, E.FAM_CERAMIC, p[:, 2])
    return style


def sac_skin(seed, belly=(0.46, 0.4, 0.27), dark=(0.11, 0.1, 0.085)):
    """A roost sac: folded leather shut round a sleeper, veins, dull."""
    belly, dark = np.array(belly), np.array(dark)

    def style(s, idx, part):
        p = s.p[idx]
        q = C.local_points(part, p)
        a = np.arctan2(q[:, 1], q[:, 0])
        fold = 0.5 + 0.5 * np.sin(a * 5 + q[:, 2] * 2.5 + 0.8 * vn(p, 4, seed))
        vein = 1 - ss(0.0, 0.05, np.abs(vn(p, 6, seed + 1)))
        col = C.lerp3(dark, belly, fold ** 1.5 * 0.9) * (0.9 + 0.2 * vn(p, 9, seed + 2))[:, None]
        col = C.lerp3(col, np.array((0.33, 0.1, 0.09)), vein * 0.6 * fold)
        put(s, idx, col, 0.0, 0.01 * fold + 0.004 * vein, 0.66, E.FAM_MEMBRANE, q[:, 2])
    return style


def plain(colour, rough=0.8, fam=E.FAM_ROCK, emit=None):
    def style(s, idx, part):
        put(s, idx, np.array(colour), np.array(emit) if emit is not None else 0.0, 0.0, rough, fam, 0.0)
    return style
