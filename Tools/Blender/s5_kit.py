"""S5 helpers shared by the build_s5_*.py scripts: slab and rubble shapes, glow styles and the preview sheets
(a turnaround plus the play camera at gameplay scale). Only imports the shared modules (common, env_kit)."""

import math
import os

import bpy
import numpy as np
from mathutils import Matrix, Vector

import common as C
import env_kit as E

S5_PREVIEWS = os.path.join(C.REPO, "ArtSource", "Previews", "S5")

ORANGE = np.array((1.0, 0.42, 0.1))        # level 20 crack, level 17 crust light
LAVA = np.array((1.0, 0.82, 0.38))          # level 18 lava (yellow-hot)
ICE = np.array((0.81, 0.91, 1.0))
HAZARD = np.array((1.0, 0.82, 0.12))

ASH = dict(top=np.array((0.3, 0.29, 0.31)), side=np.array((0.15, 0.14, 0.16)), bottom=np.array((0.04, 0.04, 0.05)),
           seam=np.array((0.03, 0.025, 0.03)))
CHAR = dict(top=np.array((0.13, 0.12, 0.13)), side=np.array((0.07, 0.065, 0.07)), bottom=np.array((0.02, 0.02, 0.025)),
            seam=np.array((0.015, 0.012, 0.015)))
DUSK = dict(top=np.array((0.42, 0.37, 0.46)), side=np.array((0.22, 0.18, 0.27)), bottom=np.array((0.05, 0.04, 0.07)),
            seam=np.array((0.04, 0.03, 0.06)))
PASS = dict(top=np.array((0.4, 0.43, 0.48)), side=np.array((0.2, 0.22, 0.26)), bottom=np.array((0.05, 0.055, 0.07)),
            seam=np.array((0.04, 0.045, 0.06)))


def rz(deg):
    return Matrix.Rotation(math.radians(deg), 3, "Z")


def ry(deg):
    return Matrix.Rotation(math.radians(deg), 3, "Y")


def rx(deg):
    return Matrix.Rotation(math.radians(deg), 3, "X")


def slab(b, name, centre, radii, rot, style, seed, planes=14, depth=0.25, squash=(0.75, 1.0), segments=(24, 12),
         deform=None):
    """A hewn flat rock: a chiselled ellipsoid (or any other `deform`, e.g. env_kit.boxy for a cut block)."""
    return b.ellipsoid(name, Vector(centre), radii, rot, style=style, segments=segments,
                       deform=deform or C.chiselled(planes, seed, depth, squash=squash))


def hinged(angle_deg, hinge_radius, half_len, tilt_deg, z=0.0, yaw_jitter=0.0):
    """Centre and rotation of a slab whose outer edge rests at `hinge_radius` (direction `angle_deg`) and whose
    inner edge is lifted by `tilt_deg`. The slab's local x is radial."""
    rot = rz(angle_deg + yaw_jitter) @ ry(tilt_deg)
    centre = rz(angle_deg) @ Vector((hinge_radius, 0, 0)) + rot @ Vector((-half_len, 0, 0)) + Vector((0, 0, z))
    return centre, rot


def molten(color, seed=0, crust=0.35, crust_col=(0.05, 0.03, 0.03), scale=7.0, rough=0.5):
    """Mostly light with dark cooled skins floating on it (a lava surface, a hot core seen through cracks)."""
    color = np.asarray(color, dtype=float)
    crust_col = np.asarray(crust_col, dtype=float)

    def style(s, idx, part):
        p = s.p[idx]
        skin = C.smoothstep(1 - crust * 2, 1 - crust * 0.6, 0.5 + 0.5 * C.value_noise(p, scale, seed))
        heat = 0.75 + 0.25 * C.value_noise(p, scale * 2.3, seed + 1)
        col = C.lerp3(color * 0.8, crust_col, skin)
        s.albedo[idx] = col
        s.emit[idx] = np.clip(color[None, :] * ((1 - skin) * heat)[:, None], 0, 1)
        s.disp[idx] = 0.012 * skin
        s.rough[idx] = rough + 0.3 * skin
        s.fam[idx] = E.FAM_ROCK
        s.flow[idx] = p[:, 2]
    return style


def cracked(pal, seed, glow, amount=0.6, scale=3.2, width=0.06, strata=18.0, dust=0.0, top_only=False, rough=0.85):
    """env_kit.stone with wide glowing cracks (a web of them, `amount` of the web lit)."""
    base = E.stone(pal, seed, veins=0.0, strata=strata, dust=dust, rough=rough)
    glow = np.asarray(glow, dtype=float)

    def style(s, idx, part):
        base(s, idx, part)
        p = s.p[idx]
        n = s.n[idx]
        # A voronoi web (open, branching lines; iso-lines of a noise close into rings), a little warped.
        ext = np.sort(p.max(axis=0) - p.min(axis=0))
        count = int(np.clip(ext[1] * ext[2] * scale * scale * 0.4, 6, 70))
        rng = np.random.default_rng(seed + 40)
        seeds = rng.uniform(p.min(axis=0) - 0.05, p.max(axis=0) + 0.05, (count, 3))
        warp = np.stack([C.value_noise(p, scale * 2.0, seed + 42 + k) for k in range(3)], axis=1) * (0.12 / scale)
        line = 1 - C.smoothstep(0.0, width * 0.5, C.voronoi_edge(p + warp, seeds))
        lit = line * C.smoothstep(0.5 - amount, 0.8 - amount, C.value_noise(p, scale * 0.45, seed + 41))
        if top_only:
            lit = lit * C.smoothstep(0.2, 0.7, n[:, 2])
        s.albedo[idx] = C.lerp3(C.lerp3(s.albedo[idx], np.asarray(pal["seam"]), line * 0.7), glow * 0.6, lit)
        s.emit[idx] = np.clip(s.emit[idx] + glow[None, :] * lit[:, None], 0, 1)
        s.disp[idx] = s.disp[idx] - 0.012 * line
    return style


def icefall(seed, glow=0.3, streak=9.0):
    """Frozen falling water: pale blue-white, long vertical flutes, a cold light deep in a few of them, rime on top."""

    def style(s, idx, part):
        p = s.p[idx]
        n = s.n[idx]
        q = p * np.array((1.0, 1.0, 0.12))
        flute = C.value_noise(q, streak, seed)
        deep = C.smoothstep(0.1, 0.6, -flute)
        rime = C.smoothstep(0.3, 0.85, n[:, 2]) * (0.6 + 0.4 * C.value_noise(p, 14, seed + 1))
        col = C.lerp3(np.array((0.62, 0.78, 0.9)), np.array((0.26, 0.48, 0.68)), deep)
        col = C.lerp3(col, np.array((0.93, 0.96, 1.0)), np.clip(rime + 0.25 * C.smoothstep(0.2, 0.7, flute), 0, 1))
        lit = deep * C.smoothstep(0.0, 0.5, C.value_noise(p, 1.6, seed + 2)) * glow
        s.albedo[idx] = col
        s.emit[idx] = np.clip(ICE[None, :] * np.array((0.55, 0.85, 1.0))[None, :] * lit[:, None], 0, 1)
        s.disp[idx] = 0.02 * flute + 0.004 * C.value_noise(p, 30, seed + 3)
        s.rough[idx] = 0.3 + 0.35 * rime
        s.fam[idx] = E.FAM_CRYSTAL
        s.flow[idx] = p[:, 2] * 0.5
    return style


def lavaflow(seed, color=LAVA, cool=ORANGE, crust=0.25, streak=7.0):
    """Falling or running lava: yellow-hot in the middle of the stream, orange and skinned dark towards the edges."""
    color = np.asarray(color, dtype=float)
    cool = np.asarray(cool, dtype=float)

    def style(s, idx, part):
        p = s.p[idx]
        q = p * np.array((1.0, 1.0, 0.18))
        band = 0.5 + 0.5 * C.value_noise(q, streak, seed)
        skin = C.smoothstep(1 - crust * 2, 1 - crust * 0.5, 0.5 + 0.5 * C.value_noise(q, streak * 1.7, seed + 1))
        hot = C.lerp3(cool, color, C.smoothstep(0.25, 0.75, band))
        s.albedo[idx] = C.lerp3(hot * 0.8, np.array((0.06, 0.03, 0.03)), skin)
        s.emit[idx] = np.clip(hot * (1 - skin)[:, None], 0, 1)
        s.disp[idx] = 0.015 * skin + 0.01 * band
        s.rough[idx] = 0.45 + 0.35 * skin
        s.fam[idx] = E.FAM_ROCK
        s.flow[idx] = p[:, 2]
    return style


# ---------------------------------------------------------------------------------------------------------------
# Third session: glacier ice, pits that need no hole in the ground, columns, sandstone, bark, colony hull
# ---------------------------------------------------------------------------------------------------------------

def web(p, seed, scale, width, warp=0.12):
    """A voronoi web over the points' own bounds: 1 on a line, 0 inside a cell."""
    ext = np.sort(p.max(axis=0) - p.min(axis=0))
    count = int(np.clip(ext[1] * ext[2] * scale * scale * 0.4, 6, 70))
    rng = np.random.default_rng(seed)
    seeds = rng.uniform(p.min(axis=0) - 0.05, p.max(axis=0) + 0.05, (count, 3))
    w = np.stack([C.value_noise(p, scale * 2.0, seed + 2 + k) for k in range(3)], axis=1) * (warp / scale)
    return 1 - C.smoothstep(0.0, width * 0.5, C.voronoi_edge(p + w, seeds))


def glacier(seed, glow=0.5, layers=24.0, tone=1.0):
    """Layered, fractured ice: thin warped annual layers, milky and clear blocks, white internal fracture planes,
    deep blue under overhangs, rime on top. Nothing runs straight down, so it cannot read as a pipe."""

    def style(s, idx, part):
        p = s.p[idx]
        n = s.n[idx]
        band = np.sin(p[:, 2] * layers + C.value_noise(p, 2.2, seed) * 5.0 + p[:, 0] * 2.0)
        thin = C.smoothstep(0.7, 0.98, band) * C.smoothstep(-0.2, 0.4, C.value_noise(p, 1.1, seed + 6))
        block = np.floor((0.5 + 0.5 * C.value_noise(p, 1.3, seed + 1)) * 4.0) / 3.0     # milky / clear blocks
        deep = np.clip(C.smoothstep(0.1, -0.6, n[:, 2]) + 0.5 * C.smoothstep(0.0, 0.6, -C.value_noise(p, 3.0, seed + 2)), 0, 1)
        crack = web(p, seed + 10, 2.6, 0.035)
        rime = C.smoothstep(0.35, 0.85, n[:, 2]) * (0.65 + 0.35 * C.value_noise(p, 12, seed + 3))
        col = C.lerp3(np.array((0.5, 0.71, 0.88)), np.array((0.74, 0.86, 0.95)), np.clip(block, 0, 1))
        col = C.lerp3(col, np.array((0.14, 0.34, 0.6)), deep * 0.85)
        col = C.lerp3(col, np.array((0.36, 0.58, 0.8)), thin * 0.4)
        col = C.lerp3(col, np.array((0.9, 0.96, 1.0)), np.clip(crack * 0.8 + rime, 0, 1))
        lit = (deep * C.smoothstep(-0.1, 0.5, C.value_noise(p, 1.4, seed + 4)) * 0.8 + crack * 0.25) * glow
        s.albedo[idx] = col * tone
        s.emit[idx] = np.clip(np.array((0.45, 0.78, 1.0))[None, :] * lit[:, None], 0, 1)
        s.disp[idx] = -0.008 * thin - 0.012 * crack + 0.006 * C.value_noise(p, 9, seed + 5)
        s.rough[idx] = 0.28 + 0.4 * rime + 0.15 * crack
        s.fam[idx] = E.FAM_CRYSTAL
        s.flow[idx] = p[:, 2] * 0.5
    return style


def pit(b, name, style, rim_r, rim_h, floor_r, outer_r, lobes=(3, 7), wobble=0.07, skirt=-0.25, nu=128, nv=56):
    """A crater that reads as a hole without a hole in the ground: a raised lip round a throat whose floor lies on
    z = 0. The style paints the throat black with light in the bottom; the near lip hides the near wall at the
    play camera, the far wall shows lit from below, which is what a pit looks like in an orthographic view."""
    def z_top(r, a):
        w = 1 + wobble * math.sin(lobes[0] * a + 0.7) + wobble * 0.6 * math.sin(lobes[1] * a + 1.9)
        rr, fr = rim_r * w, floor_r * w
        h = rim_h * (1 + 1.6 * wobble * math.sin(lobes[1] * a + 0.3) + 2.2 * wobble * math.sin(lobes[0] * a * 2 + 2.1))
        if r < fr:
            return 0.02
        if r < rr:
            t = (r - fr) / (rr - fr)
            return 0.02 + (h - 0.02) * t ** 0.55                # a steep wall, steepest at the bottom
        t = min((r - rr) / max(outer_r - rr, 1e-6), 1.0)
        return h * (1 - t) ** 1.7

    def top(u, v):
        a = 2 * math.pi * u
        r = outer_r * v
        return Vector((r * math.cos(a), r * math.sin(a), z_top(r, a)))

    def bottom(u, v):
        a = 2 * math.pi * u
        r = outer_r * v
        return Vector((r * math.cos(a), r * math.sin(a), skirt))
    return b.slab(name, top, bottom, nu, nv, style=style)


def throat(pal, seed, glow, rim_r, rim_h, floor_r, crust=0.55, strata=14.0, heat=1.0, wall=0.3, bed=0.45):
    """Style for `pit`: stone outside the lip; inside it the wall falls into black, lit from the bottom, and the
    floor is a dark skin over the light."""
    base = E.stone(pal, seed, veins=0.0, strata=strata, dust=0.3, rough=0.9)
    glow = np.asarray(glow, dtype=float)

    def style(s, idx, part):
        base(s, idx, part)
        p = s.p[idx]
        r = np.hypot(p[:, 0], p[:, 1])
        inside = C.smoothstep(rim_r * 1.02, rim_r * 0.9, r)
        depth = inside * C.smoothstep(rim_h * 0.95, rim_h * 0.15, p[:, 2])       # 0 at the lip, 1 at the bottom
        floor = C.smoothstep(floor_r * 1.1, floor_r * 0.85, r)
        skin = C.smoothstep(1 - crust * 2, 1 - crust * 0.6, 0.5 + 0.5 * C.value_noise(p, 5.0, seed + 20))
        gaps = web(p, seed + 21, 3.0, 0.05) * floor
        col = C.lerp3(s.albedo[idx], np.array((0.006, 0.005, 0.006)), np.clip(depth * 1.9, 0, 1))
        # Light only as a dim wash low on the wall and a few gaps in the middle of the bed: a bright floor or a
        # bright ring at the foot of the wall flattens the pit into a dish.
        lit_wall = (C.smoothstep(0.25, 1.0, depth) ** 2 * (1 - floor)) * (0.5 + 0.5 * C.value_noise(p, 4.0, seed + 22))
        lit_floor = floor * np.clip((1 - skin) * 0.2 + gaps, 0, 1) * C.smoothstep(floor_r * 0.9, 0.0, r)
        lit = np.clip(lit_wall * wall + lit_floor * bed, 0, 1) * heat
        s.albedo[idx] = C.lerp3(col, glow * 0.5, lit * 0.8)
        s.emit[idx] = np.clip(s.emit[idx] * (1 - inside)[:, None] + glow[None, :] * lit[:, None], 0, 1)
        s.disp[idx] = s.disp[idx] * (1 - floor) + 0.01 * skin * floor
        s.rough[idx] = np.clip(s.rough[idx] - 0.3 * lit, 0.2, 1)
    return style


def columnar(pal, seed, glow, joint=1.3, lit=0.4, width=0.03):
    """Column basalt: flat faces, horizontal joints where the drums parted, light in some of the joints."""
    base = E.stone(pal, seed, veins=0.0, strata=0.0, crack=0.35, dust=0.35, rough=0.85)
    glow = np.asarray(glow, dtype=float)

    def style(s, idx, part):
        base(s, idx, part)
        p = s.p[idx]
        n = s.n[idx]
        rng = np.random.default_rng(seed)
        phase = rng.uniform(0, 1)
        zq = p[:, 2] * joint + phase + 0.05 * C.value_noise(p, 3.0, seed + 1)
        line = (1 - C.smoothstep(0.0, width, np.abs((zq % 1.0) - 0.5))) * C.smoothstep(0.6, 0.2, np.abs(n[:, 2]))
        which = np.floor(zq)
        on = ((np.sin(which * 12.9898 + seed * 3.7) * 43758.5453) % 1.0) < lit
        hot = line * on * (0.6 + 0.4 * C.value_noise(p, 6.0, seed + 2))
        s.albedo[idx] = C.lerp3(C.lerp3(s.albedo[idx], np.asarray(pal["seam"]), line * 0.85), glow * 0.6, hot)
        s.emit[idx] = np.clip(s.emit[idx] + glow[None, :] * hot[:, None], 0, 1)
        s.disp[idx] = s.disp[idx] - 0.02 * line
    return style


def sandstone(pal, seed, pale=(0.74, 0.57, 0.52), layers=11.0, scour=0.035):
    """Wind-scoured sandstone: hard and soft layers in real relief, alternating rose and pale, sand on the ledges."""
    base = E.stone(pal, seed, veins=0.0, strata=38.0, crack=0.3, rough=0.92)
    pale = np.asarray(pale, dtype=float)

    def style(s, idx, part):
        base(s, idx, part)
        p = s.p[idx]
        n = s.n[idx]
        band = np.sin(p[:, 2] * layers + C.value_noise(p, 1.5, seed + 1) * 2.0 + 0.6 * p[:, 0])
        soft = C.smoothstep(0.0, 0.7, band)
        side = C.smoothstep(0.75, 0.3, np.abs(n[:, 2]))
        ledge = C.smoothstep(0.55, 0.9, n[:, 2]) * C.smoothstep(-0.2, 0.4, C.value_noise(p, 3.0, seed + 2))
        shade = (0.55 + 0.45 * np.clip(n[:, 2] * 0.5 + 0.7, 0, 1))[:, None]
        col = C.lerp3(s.albedo[idx], pale[None, :] * shade, soft * 0.5)
        s.albedo[idx] = C.lerp3(col, pale, ledge * 0.7)
        s.disp[idx] = s.disp[idx] - scour * soft * side
    return style


def bark(dark, light, seed, glow=None, glow_amount=0.0, grain=9.0, crust=None, crust_amount=0.0, rough=0.85):
    """A trunk: long ribs running up it, light on the ribs and the tops; optional light in a few grooves and a
    mineral or lichen crust (colour, glow colour) in patches."""
    dark, light = np.asarray(dark, dtype=float), np.asarray(light, dtype=float)

    def style(s, idx, part):
        p = s.p[idx]
        n = s.n[idx]
        q = p * np.array((1.0, 1.0, 0.16))
        rib = C.value_noise(q, grain, seed)
        ridge = C.smoothstep(-0.25, 0.35, rib)
        col = C.lerp3(dark, light, np.clip(ridge * 0.6 + 0.5 * C.smoothstep(0.1, 0.9, n[:, 2]), 0, 1))
        col = col * (0.9 + 0.2 * C.value_noise(p, 14, seed + 1))[:, None]
        col = C.lerp3(col, dark * 0.35, C.smoothstep(-0.3, -0.9, n[:, 2]) * 0.8)
        emit = np.zeros((len(idx), 3))
        disp = 0.012 * rib
        if glow is not None and glow_amount:
            g = (1 - C.smoothstep(0.0, 0.08, np.abs(rib + 0.3))) * C.smoothstep(0.1, 0.5, C.value_noise(p, 1.2, seed + 2))
            g = g * glow_amount
            col = C.lerp3(col, np.asarray(glow) * 0.6, g)
            emit += np.asarray(glow)[None, :] * g[:, None]
        if crust is not None and crust_amount:
            ccol, cglow = crust
            c = C.smoothstep(0.55 - crust_amount, 0.75 - crust_amount,
                             0.5 + 0.5 * C.value_noise(p, 2.6, seed + 3) + 0.25 * n[:, 2])
            grainy = 0.75 + 0.5 * (0.5 + 0.5 * C.value_noise(p, 30, seed + 4))
            col = C.lerp3(col, np.asarray(ccol)[None, :] * grainy[:, None], c)
            edge = c * (1 - c) * 4 * C.smoothstep(0.0, 0.5, C.value_noise(p, 1.7, seed + 5))
            emit += np.asarray(cglow)[None, :] * (edge * 0.8)[:, None]
            disp = disp + 0.012 * c
        s.albedo[idx] = np.clip(col, 0, 1)
        s.emit[idx] = np.clip(emit, 0, 1)
        s.disp[idx] = disp
        s.rough[idx] = rough
        s.fam[idx] = E.FAM_ROCK
        s.flow[idx] = p[:, 2]
    return style


def hull(base, seed, panel=None, slit=None, stripe=None, rough=0.45, fam=E.FAM_CERAMIC, dirt=0.3):
    """Colony hull plate on an ellipsoid part, painted in the part's own frame (so a door looks the same shut and
    open). `panel` = (colour, half u, half v): an inset panel on the two broad faces; `slit` = (glow colour, v, half
    length): a light strip across it; `stripe` = (colour, period): hazard stripes outside the panel."""
    base = np.asarray(base, dtype=float)

    def style(s, idx, part):
        p = s.p[idx]
        loc = C.local_points(part, p)
        col = np.repeat(base[None, :], len(idx), axis=0) * (1 + 0.05 * C.value_noise(p, 12, seed))[:, None]
        emit = np.zeros((len(idx), 3))
        inset = np.zeros(len(idx))
        if stripe is not None:
            scol, period = stripe
            st = C.smoothstep(0.42, 0.5, ((loc[:, 0] + loc[:, 1]) / period) % 1.0)
            col = C.lerp3(col, np.asarray(scol), st)
        if panel is not None:
            pcol, hu, hv = panel
            inset = C.smoothstep(hu + 0.04, hu, np.abs(loc[:, 0])) * C.smoothstep(hv + 0.04, hv, np.abs(loc[:, 1]))
            core = C.smoothstep(hu - 0.1, hu - 0.16, np.abs(loc[:, 0])) * C.smoothstep(hv - 0.1, hv - 0.16, np.abs(loc[:, 1]))
            col = C.lerp3(col, np.asarray(pcol), inset)
            col = C.lerp3(col, np.asarray(pcol) * 0.45, inset * (1 - core) * 0.6)
        if slit is not None:
            gcol, v, half = slit
            g = C.smoothstep(0.075, 0.035, np.abs(loc[:, 1] - v)) * C.smoothstep(half + 0.04, half, np.abs(loc[:, 0]))
            col = C.lerp3(col, np.asarray(gcol), g)
            emit += np.asarray(gcol)[None, :] * g[:, None]
        foot = 1 - C.smoothstep(0.0, 0.08, p[:, 2])
        col = C.lerp3(col, np.array((0.2, 0.19, 0.23)), foot * dirt)
        scratch = ((1 - C.smoothstep(0.0, 0.03, np.abs(C.value_noise(p, 40, seed + 1))))
                   * C.smoothstep(0.2, 0.6, C.value_noise(p, 4, seed + 2)))
        col = C.lerp3(col, np.minimum(col * 1.5 + 0.06, 1), scratch * 0.4)
        s.albedo[idx] = col
        s.emit[idx] = np.clip(emit, 0, 1)
        s.disp[idx] = -0.006 * inset
        s.rough[idx] = rough - 0.1 * scratch
        s.fam[idx] = fam
        s.flow[idx] = p[:, 2]
    return style


# ---------------------------------------------------------------------------------------------------------------
# Previews
# ---------------------------------------------------------------------------------------------------------------

def unit_blocks(x=1.6, y=-1.2):
    """A gun-sized cool block and a creature-sized warm one, to judge scale and colour against the prop."""
    out = []
    for i, (colour, dx, size) in enumerate((((0.75, 0.85, 1.0), -x, 0.7), ((1.0, 0.4, 0.12), x, 0.5))):
        bpy.ops.mesh.primitive_cube_add(size=size, location=(dx, y, size / 2))
        cube = bpy.context.active_object
        cube.name = f"UnitBlock{i}"
        cube.data.materials.append(C.principled(f"UnitBlock{i}", color=colour, rough=0.6))
        out.append(cube)
    return out


def sheet(name, objs, folder, span, ground=(0.035, 0.035, 0.045), target_z=0.2, blocks=True, others=(),
          azimuths=(-30, 60, 150, 240), elevation=30, world=(0.02, 0.02, 0.035), game_scale=1.0, key=3.0,
          pit=0.0):
    """`<folder>/<name>_turnaround.png` (four close views) and `<name>_game.png` (play camera, 51 px per unit at
    `game_scale` 1, with the unit blocks). `others`: objects to hide while this one is rendered."""
    os.makedirs(folder, exist_ok=True)
    for o in list(bpy.data.objects):
        if o.type in ("LIGHT", "CAMERA") or o.name.startswith(("Ground", "UnitBlock")):
            bpy.data.objects.remove(o)
    for o in others:
        o.hide_render = True
    for o in objs:
        o.hide_render = False
    C.preview_world(world)
    g = C.ground(color=tuple(c * 0.25 for c in ground) if pit else ground, z=-2.2 if pit else 0.0)
    banks = []
    if pit:
        for sx in (-1, 1):
            bpy.ops.mesh.primitive_cube_add(size=1.0, location=(sx * (pit / 2 + 20), 0, -1.1))
            bank = bpy.context.active_object
            bank.name = "GroundBank"
            bank.scale = (40, 60, 2.2)
            bank.data.materials.append(C.principled("GroundBank", color=ground, rough=0.9))
            banks.append(bank)
    rig = C.light_rig(scale=max(1.0, span * 0.6))
    cells = []
    target = Vector((0, 0, target_z))
    for az in azimuths:
        cam = C.closeup_camera(target, span * 2.4, azimuth=az, elevation=elevation, lens=55)
        cells.append(C.render(cam, os.path.join(folder, "_cells", f"{name}_{az}.png"), 640, 480, samples=24))
        bpy.data.objects.remove(cam)
    turn = os.path.join(folder, f"{name}_turnaround.png")
    C.contact_sheet(cells, turn, 4, 640)
    C.hide_lights(rig, True)
    lights = C.game_lights(key_energy=key)
    extra = unit_blocks(x=span * 0.5 + 0.8, y=-span * 0.35) if blocks else []
    cam = C.game_camera(target, 640 / C.GAME_PIXELS_PER_UNIT / game_scale)
    game = C.render(cam, os.path.join(folder, f"{name}_game.png"), 640, 360, samples=32)
    for o in lights + rig + extra + banks + [cam, g]:
        bpy.data.objects.remove(o)
    return turn, game


def finish(asset, extra):
    """env_kit.finish plus the object left at the origin, hidden from later renders until asked for."""
    rep = E.finish(asset, extra)
    asset.high.hide_render = True
    return rep


def draped(count, seed, depth=0.1, taper=0.15, top=0.35):
    """Deform for an ice drape: a lumpy body cut flat at the top (it hangs from a shelf) and drawn down to a blunt
    point, as water that froze while it ran."""
    hewn = C.chiselled(count, seed, depth)

    def deform(v):
        u = hewn(v)
        k = taper + (1 - taper) * float(C.smoothstep(-1.0, 0.5, np.array(u.z))) ** 1.3
        return Vector((u.x * k, u.y * k, min(u.z, top)))
    return deform
