"""Northern Crown piece sets (ruling 274): the parts a level is laid with, where a landmark alone does not do it.

Level 7, Blue Crevasse: the ice spans. Same format as the Prism Causeway of C1_08 (build_s5_landmarks.py), so the existing
CausewayBuilder can lay them: +x along the bridge, deck top on z = 0, 2 units long, made for a road two cells wide.
- Causeway_Span: a slab of crevasse ice on two waisted ice legs, raked teeth for a kerb, icicles under it.
- Causeway_Head: two hooked blades of blue ice that lean over the end of the bridge.

Level 9, Veinway: vein lines that run from the roads to the pit. +x is the way the vein runs (to the pit), pivot in the
middle, 2 units long, the ends meet at y = 0. The side veins join like the arms of a river, so a line shows its direction.
- Vein_Tip (its start, at the road), Vein_Line_A / Vein_Line_B (the run), Vein_Join (a thick arm comes in from the side).

Run: blender --background --factory-startup --python Tools/Blender/build_env_north_sets.py -- --preview <dir>
     [--only Vein_Tip,Vein_Join] [--norender]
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

Z = Vector((0, 0, 1))
rz, vn, ss = N.rz, N.vn, C.smoothstep
HALF = 1.2            # half the width of the deck (CAUSEWAY_ACROSS / 2)


# ------------------------------------------------------------------------------------------------ the ice span

def span_ice(seed):
    """The crevasse's own ice: blue-black low down, year bands, a trodden white skin on what faces the sky."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        bed = p[:, 2] * 1.6 + 0.3 * p[:, 1] + 0.12 * vn(p, 2.2, seed)
        line = np.exp(-(np.abs(np.sin(bed * 5.5)) / 0.2) ** 2)
        crack = 1 - ss(0.0, 0.05, np.abs(vn(p, 2.6, seed + 1) + 0.25 * vn(p, 9, seed + 2)))
        col = C.lerp3(np.array((0.03, 0.075, 0.16)), np.array((0.17, 0.35, 0.5)), ss(-1.7, 0.25, p[:, 2] + 0.25 * vn(p, 2, seed + 3)))
        col = C.lerp3(col, np.array((0.55, 0.73, 0.83)), 0.5 * line)
        col = C.lerp3(col, np.array((0.75, 0.86, 0.94)), 0.7 * crack)
        snow = ss(0.5, 0.8, n[:, 2] + 0.25 * vn(p, 6, seed + 4))
        col = C.lerp3(col, N.SNOW * 0.92, snow * 0.85)
        T.put(s, idx, col, np.array((0.1, 0.35, 0.8))[None, :] * (0.14 * crack * (1 - snow))[:, None],
              0.015 * snow - 0.008 * line - 0.01 * crack, np.clip(0.34 + 0.5 * snow, 0, 1), E.FAM_CRYSTAL, bed)
    return style


def kerb_teeth(b, rng, xs, side, seed):
    """Raked ice teeth along one side of the road, none like the next."""
    for k, x in enumerate(xs):
        h = rng.uniform(0.2, 0.5)
        b.shard("Tooth", Vector((x + rng.uniform(-0.05, 0.05), side * (HALF + 0.02), -0.14)), Vector((rng.uniform(-0.15, 0.35), side * rng.uniform(0.3, 0.7), 1)),
                rng.uniform(0.1, 0.17), h + 0.14, sides=5, flute=0.2, twist=0.3, style=span_ice(seed + k))


def causeway_span():
    b = C.PartBuilder()
    rng = np.random.default_rng(9101)
    S.slab(b, "Deck", (0, 0, -0.17), (1.02, HALF + 0.06, 0.17), rz(0), span_ice(9110), 9110, segments=(36, 14), deform=E.boxy(9110, 0.18, 0))
    for side in (-1.0, 1.0):
        kerb_teeth(b, rng, (-0.82, -0.5, -0.12, 0.26, 0.62, 0.9), side, 9120 + int(side) * 10)
        # The leg is thin in the middle, where the melt wind has eaten it.
        b.tube("Leg", [Vector((0.0, side * 0.62, -0.2)), Vector((0.06, side * 0.6, -0.62)), Vector((0.02, side * 0.7, -1.1)), Vector((-0.05, side * 0.82, -1.85))],
               [0.5, 0.25, 0.2, 0.36], sides=9, samples=5, style=span_ice(9140 + int(side)), cap=0.3)
        N.icicles(b, rng, [Vector((x, side * (HALF - 0.04), -0.26)) for x in (-0.75, -0.45, 0.42, 0.7)], down=(0.25, 0.6), radius=0.06, seed=9150 + int(side))
    b.tube("Brace", [Vector((0.06, -0.6, -0.66)), Vector((0.0, 0.0, -0.45)), Vector((0.06, 0.6, -0.66))], [0.16, 0.13, 0.16], sides=8, samples=5, style=span_ice(9160))
    return b


def causeway_head():
    b = C.PartBuilder()
    rng = np.random.default_rng(9201)
    S.slab(b, "Sill", (0.0, 0, -0.15), (0.5, HALF + 0.12, 0.16), rz(0), span_ice(9210), 9210, segments=(24, 14), deform=E.boxy(9210, 0.2, 0))
    for side in (-1.0, 1.0):
        h = 1.9 if side > 0 else 1.55
        foot = Vector((-0.1, side * 1.5, -0.12))
        pts = [foot, foot + Vector((-0.1, side * 0.22, h * 0.45)), foot + Vector((0.05, side * 0.12, h * 0.85)), foot + Vector((0.42, -side * 0.28, h))]
        I.kite_blade(b, "Blade", pts, [0.34, 0.3, 0.2, 0.015], [0.2, 0.17, 0.11, 0.01], (1, 0, 0.2), [None], span_ice(9220 + int(side)), samples=7)
        for k, (dx, dy, hh) in enumerate(((-0.42, 0.06, 0.7), (0.3, 0.14, 0.55), (-0.75, -0.08, 0.36))):
            b.shard("Root", foot + Vector((dx, side * dy, 0.0)), Vector((dx * 0.5, side * 0.35, 1)), 0.17 - 0.03 * k, hh * rng.uniform(0.85, 1.15) + 0.1, sides=5, flute=0.2,
                    twist=0.3, style=span_ice(9240 + k + int(side) * 5))
    return b


# ------------------------------------------------------------------------------------------------ the vein lines

def vein_line(seed, lit=0.85):
    """Rose crystal in a crack: a bright thread in the middle, dark faceted flanks (any shape)."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        fault = 1 - ss(0.0, 0.1, np.abs(vn(p * np.array((0.5, 1.4, 1.4)), 7, seed)))
        top = ss(0.45, 0.95, n[:, 2])
        col = C.lerp3(np.array((0.13, 0.045, 0.11)), np.array((0.6, 0.18, 0.4)), top) * (0.8 + 0.3 * vn(p, 6, seed + 1))[:, None]
        light = np.clip(0.45 * top ** 3 + 0.65 * fault * ss(0.1, 0.5, n[:, 2]), 0, 1)
        col = C.lerp3(col, np.array((1.0, 0.62, 0.8)), light * 0.75)
        T.put(s, idx, col, T.ROSE[None, :] * (light * lit)[:, None], 0.01 * fault, 0.4, E.FAM_CRYSTAL, p[:, 0])
    return style


def vein_piece(seed, start=0.12, join=False):
    """One length of vein in its crack. `start` is the radius at -x (0 for a tip); the far end is always 0.12 at y = 0."""
    b = C.PartBuilder()
    rng = np.random.default_rng(seed)
    bend = rng.uniform(0.08, 0.15) * rng.choice((-1, 1))

    def path(x):
        return bend * math.sin(math.pi * x) * math.cos(math.pi * x / 2) ** 2 * 1.6
    xs = np.linspace(-1.02, 1.02, 9)
    radii = [0.006 + 0.114 * min(1.0, (i / 5)) if not start else 0.12 * (1 + 0.28 * rng.uniform(-1, 1) * (0 < i < 8)) for i in range(9)]
    b.tube("Vein", [Vector((x, path(x), 0.015)) for x in xs], radii, sides=8, samples=2, style=vein_line(seed), cap=0.2)
    # Side veins come in from behind, as the arms of a river do: they point the way the vein runs.
    arms = [(-0.15, 1, 0.75), (0.25, -1, 0.6), (0.75, 1, 0.5), (0.6, -1, 0.35)] if start else [(0.45, 1, 0.55), (0.8, -1, 0.45)]
    if join:
        arms = [(0.45, 1, 1.75)] + arms[1:2]
    for k, (x, side, ln) in enumerate(arms):
        thick = 0.1 if ln > 1 else 0.05
        end = Vector((x, path(x), 0.012))
        pts = [end, end + Vector((-ln * 0.3, side * ln * 0.2, 0)), end + Vector((-ln * 0.55, side * ln * 0.5, 0)), end + Vector((-ln * 0.95, side * ln * 0.72, -0.01))]
        b.tube("Arm", pts, [thick, thick * 0.85, thick * 0.6, 0.004], sides=7, samples=4, style=vein_line(seed + 10 + k), cap=0.2)
    # Rock pushed up along the crack, and a few points of crystal that lean with it.
    for k in range(5 if start else 3):
        x = -0.85 + 0.42 * k + rng.uniform(-0.1, 0.1) if start else 0.1 + 0.36 * k
        side = 1 if k % 2 else -1
        S.slab(b, "Lip", (x, path(x) + side * 0.17, 0.0), (rng.uniform(0.13, 0.22), 0.085, rng.uniform(0.05, 0.085)), rz(rng.uniform(-14, 14)),
               N.slate_style(seed + 20 + k, snow=0.5, bands=20), seed + 20 + k, planes=8, depth=0.28, segments=(12, 7))
    for k, x in enumerate(rng.uniform(-0.7 if start else 0.1, 0.8, 3 if start else 2)):
        side = 1 if k % 2 else -1
        b.shard("Point", Vector((x, path(x) + side * 0.07, -0.02)), Vector((0.75, side * 0.2, 0.8)), 0.04, rng.uniform(0.16, 0.28), sides=5, flute=0.2, style=vein_line(seed + 40 + k))
    return b


SPAN = dict(voxel=0.013, smoothing=1, sharp=34, families=("crystal", "rock"))
VEIN = dict(voxel=0.008, smoothing=1, sharp=34, families=("crystal", "rock"), tex=256)
SETS = {
    "Causeway_Span": dict(fn=causeway_span, tris=1100, **SPAN),
    "Causeway_Head": dict(fn=causeway_head, tris=900, **SPAN),
    "Vein_Tip": dict(fn=lambda: vein_piece(9301, start=0.0), tris=360, **VEIN),
    "Vein_Line_A": dict(fn=lambda: vein_piece(9302), tris=560, **VEIN),
    "Vein_Line_B": dict(fn=lambda: vein_piece(9303), tris=560, **VEIN),
    "Vein_Join": dict(fn=lambda: vein_piece(9304, join=True), tris=640, **VEIN),
}


def main():
    args = C.cli_args()
    out = args.get("preview") or os.path.join(C.REPO, "ArtSource", "Previews", "C3F8c", "Sets")
    os.makedirs(out, exist_ok=True)
    N.run_part(SETS, out, args.get("only"), not args.get("norender"), False, "C3F8c_Sets")


if __name__ == "__main__":
    main()
