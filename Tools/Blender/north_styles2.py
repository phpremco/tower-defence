"""Materials of Northern Crown look kit 2 (levels 6 to 10): gneiss with lichen, glacier ice, thread, rose vein crystal and
weather-beaten company steel. Used by build_env_north_marks2.py."""


import numpy as np

import build_env_north_marks as N
import common as C
import env_kit as E
from build_env_north_marks import RIME, SNOW

ss, vn = N.ss, N.vn
ROSE = np.array((1.0, 0.3, 0.62))
LILAC = np.array((0.72, 0.56, 1.0))


def put(s, idx, col, emit, disp, rough, fam, flow):
    s.albedo[idx] = col
    s.emit[idx] = emit
    s.disp[idx] = disp
    s.rough[idx] = rough
    s.fam[idx] = fam
    s.flow[idx] = flow


def cairn_style(seed, tone=1.0, snow=0.85):
    """Warm grey gneiss: wavy pale bands, ochre lichen in rosettes, rime on top."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        band = np.sin(p[:, 2] * 16 + 3.5 * vn(p, 1.8, seed))
        col = C.lerp3(np.array((0.2, 0.185, 0.18)), np.array((0.4, 0.375, 0.35)), ss(-0.4, 0.8, band)) * tone
        col = col * (0.88 + 0.16 * vn(p, 9, seed + 1))[:, None]
        rosette = vn(p, 5.5, seed + 2) + 0.4 * vn(p, 17, seed + 3)
        lichen = ss(0.3, 0.42, rosette) * (0.55 + 0.45 * ss(0.65, 0.45, rosette))
        col = C.lerp3(col, np.array((0.72, 0.38, 0.1)), lichen * 0.85)
        crack = 1 - ss(0.0, 0.03, np.abs(vn(p, 3, seed + 4)))
        col = C.lerp3(col, np.array((0.05, 0.045, 0.05)), crack * 0.8)
        frost = ss(0.6, 0.9, n[:, 2] + 0.2 * vn(p, 5, seed + 5))
        col = C.lerp3(col, SNOW, frost * snow)
        put(s, idx, col, 0.0, 0.008 * band - 0.014 * crack + 0.006 * lichen + 0.01 * frost, 0.85, E.FAM_ROCK, p[:, 2])
    return style


def serac_style(seed, snow=0.95):
    """Glacier ice: slanting year bands in deep blue, a white crust on top, near black where it is thick and low."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        bed = p[:, 2] + 0.35 * p[:, 0] + 0.25 * vn(p, 1.2, seed)
        year = np.abs(np.sin(bed * 5.2))
        line = np.exp(-(year / 0.16) ** 2)
        flute = vn(p * np.array((1, 1, 0.15)), 5, seed + 1)
        col = C.lerp3(np.array((0.04, 0.1, 0.23)), np.array((0.15, 0.34, 0.53)), ss(-0.3, 2.6, p[:, 2] + 0.8 * vn(p, 1.0, seed + 2)))
        col = col * (0.85 + 0.25 * flute)[:, None]
        col = C.lerp3(col, np.array((0.56, 0.8, 0.93)), line * 0.6)
        crust = ss(0.45, 0.75, n[:, 2] + 0.2 * vn(p, 4, seed + 3))
        col = C.lerp3(col, SNOW, crust * snow)
        emit = np.array((0.14, 0.4, 0.85))[None, :] * (0.13 * ss(0.2, 0.7, -flute) * (1 - crust))[:, None]
        put(s, idx, col, emit, 0.02 * flute - 0.012 * line + 0.015 * crust, np.clip(0.3 + 0.55 * crust, 0, 1), E.FAM_CRYSTAL, bed)
    return style


def black_ice(seed):
    def style(s, idx, part):
        p = s.p[idx]
        put(s, idx, np.array((0.012, 0.025, 0.07)) * (1 + 0.5 * vn(p, 4, seed))[:, None], 0.0, 0.02 * vn(p, 5, seed + 1), 0.4,
            E.FAM_CRYSTAL, p[:, 2])
    return style


def rib_style(seed, tint=(0.13, 0.085, 0.13)):
    """Black-plum bone with rings, wound with pale thread here and there (tubes)."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        t, _, _ = C.tube_param(part, p)
        run = t * C.axis_length(part)
        ring = 0.5 + 0.5 * np.sin(run * 26)
        col = np.array(tint)[None, :] * (0.7 + 0.5 * ring)[:, None] * (1 + 0.25 * vn(p, 5, seed))[:, None]
        wound = ss(0.1, 0.3, np.sin(run * 3.1 + seed)) * ss(0.12, 0.2, t)
        thread = wound * ss(0.35, 0.65, np.abs(np.sin(run * 44 + 3 * np.arctan2(n[:, 1], n[:, 0]))))
        col = C.lerp3(col, np.array((0.8, 0.76, 0.86)), thread * 0.9)
        put(s, idx, col, 0.0, 0.01 * ring + 0.012 * thread, 0.7, E.FAM_MEMBRANE, run)
    return style


def thorn_bone(seed):
    """The same bone without thread, rimed on top (any shape)."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        col = np.array((0.14, 0.09, 0.14))[None, :] * (1 + 0.3 * vn(p, 8, seed))[:, None]
        col = C.lerp3(col, RIME, ss(0.4, 0.9, n[:, 2]) * 0.7)
        put(s, idx, col, 0.0, 0.0, 0.7, E.FAM_MEMBRANE, p[:, 2])
    return style


def thread_style(seed, lit=0.0):
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        t, _, _ = C.tube_param(part, p)
        twist = 0.5 + 0.5 * np.sin(t * C.axis_length(part) * 30 + 2 * np.arctan2(n[:, 1], n[:, 0]))
        col = C.lerp3(np.array((0.55, 0.5, 0.64)), np.array((0.88, 0.86, 0.94)), twist)
        put(s, idx, col, LILAC[None, :] * (lit * (1 - twist))[:, None], 0.006 * twist, 0.6, E.FAM_MEMBRANE, t)
    return style


def spindle_style(seed, z0, half, lit=0.9):
    """The spindle: a tight winding of pale thread; in its gaps a dark wet core with a cold lilac light."""
    def style(s, idx, part):
        p = s.p[idx]
        u = C.local_points(part, p)
        a = np.arctan2(u[:, 1], u[:, 0])
        h = (p[:, 2] - z0) / half
        wind = np.sin(h * 30 + 2 * a) * 0.6 + 0.5 * np.sin(h * 13 - 3 * a)
        waist = ss(0.75, 0.1, np.abs(h))
        gap = ss(-0.15, 0.25, vn(u * np.array((1, 1, 1.6)), 2.6, seed)) * waist
        thread = ss(-0.35, 0.1, wind) * (1 - 0.75 * gap)
        col = C.lerp3(np.array((0.07, 0.035, 0.08)), np.array((0.74, 0.69, 0.8)), thread)
        glow = (gap * 0.9 + 0.25) * waist * lit * (1 - thread)
        put(s, idx, col, LILAC[None, :] * np.clip(glow, 0, 1)[:, None], 0.02 * thread * half, 0.45, E.FAM_MEMBRANE, p[:, 2])
    return style


def vein_crystal(seed, lit=0.8):
    """Rose crystal, dark at the root: light climbs the inner faults towards the point (tubes)."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        t, _, _ = C.tube_param(part, p)
        line = 1 - ss(0.0, 0.07, np.abs(vn(p * np.array((1, 1, 0.5)), 3.2, seed)))
        col = C.lerp3(np.array((0.1, 0.04, 0.1)), np.array((0.62, 0.2, 0.42)), ss(0.05, 0.75, t))
        col = col * (0.85 + 0.3 * vn(p, 2.2, seed + 1))[:, None]
        col = C.lerp3(col, np.array((1.0, 0.68, 0.84)), line * ss(0.15, 0.5, t) * 0.8)
        frost = ss(0.6, 0.95, n[:, 2] + 0.15 * vn(p, 5, seed + 2)) * (1 - ss(0.5, 0.8, t))
        col = C.lerp3(col, RIME, frost * 0.7)
        glow = np.clip(line * ss(0.1, 0.6, t) + 0.35 * ss(0.65, 1.0, t), 0, 1) * lit * (1 - frost)
        put(s, idx, col, ROSE[None, :] * glow[:, None], -0.012 * line + 0.006 * frost, np.clip(0.35 + 0.4 * frost, 0, 1), E.FAM_CRYSTAL, t)
    return style


def pit_style(seed):
    """The pit's inner wall: black rock, veins running straight down it, brighter with depth."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        a, r = np.arctan2(p[:, 1], p[:, 0]), np.hypot(p[:, 0], p[:, 1])
        ray = np.abs(np.sin(a * 5.5 + 0.35 * vn(p, 2, seed)))
        vein = np.exp(-(ray / (0.1 + 0.05 * r)) ** 2)
        deep = ss(1.35, 0.25, r)
        col = C.lerp3(np.array((0.13, 0.125, 0.16)), np.array((0.03, 0.02, 0.04)), deep) * (0.8 + 0.35 * vn(p, 5, seed + 1))[:, None]
        frost = ss(0.7, 0.95, n[:, 2] + 0.2 * vn(p, 4, seed + 2)) * ss(1.2, 1.9, r)
        col = C.lerp3(col, SNOW * 0.9, frost * 0.8)
        col = C.lerp3(col, np.array((0.85, 0.3, 0.55)), vein * (1 - frost))
        glow = np.clip(vein * (0.35 + 0.65 * deep) * (1 - frost) + 0.9 * ss(0.45, 0.1, r), 0, 1)
        put(s, idx, col, ROSE[None, :] * glow[:, None], 0.012 * vein + 0.02 * frost + 0.01 * vn(p, 7, seed + 3), 0.7, E.FAM_ROCK, r)
    return style


def company_style(seed, base=(0.62, 0.64, 0.66), stripe=False, frosted=0.5):
    """Painted company steel: rust at the seams, rime on the weather side; `stripe` adds hazard paint."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        col = np.repeat(np.array(base)[None, :], len(idx), axis=0) * (0.9 + 0.14 * vn(p, 4, seed))[:, None]
        if stripe:
            on = ((p[:, 0] + p[:, 2]) * 2.2 % 1.0) < 0.5
            col = np.where(on[:, None], np.array((0.9, 0.46, 0.06)), np.array((0.06, 0.06, 0.07)))
        rust = ss(0.25, 0.6, vn(p, 3.5, seed + 1) + 0.3 * vn(p, 12, seed + 2))
        col = C.lerp3(col, np.array((0.34, 0.14, 0.06)), rust * 0.75)
        weather = ss(0.5, 0.85, n[:, 2] + 0.25 * vn(p, 5, seed + 3)) + ss(0.2, 0.8, -n[:, 0] + 0.4 * vn(p, 4, seed + 4)) * 0.6
        frost = np.clip(weather * frosted * 1.6, 0, 1)
        col = C.lerp3(col, RIME, frost * 0.9)
        put(s, idx, col, 0.0, 0.012 * frost, np.clip(0.5 + 0.3 * frost + 0.2 * rust, 0, 1), E.FAM_CERAMIC, p[:, 2])
    return style


def lamp_style(colour):
    def style(s, idx, part):
        put(s, idx, np.array(colour), np.array(colour), 0.0, 0.3, E.FAM_CERAMIC, 0.0)
    return style


