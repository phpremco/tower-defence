"""S5 third session (ArtSource/S5_model_inventory.md, section 13): what was still missing for Crystal Plains 8-16.
All static, env_kit pattern like build_s5_props.py: Exports/Env/<Asset>/ (FBX, Albedo/Normal/Emission/Mask, report),
pivot on the ground, one material each.

- SupplyPod_Closed / SupplyPod_Open (15, the SupplyDrop event at Spencer's post): the colony's drop pod. White
  ceramic and blue panels, yellow corner posts, four landing struts, a hazard beacon on the roof. Open: the four
  side doors folded down as ramps, the roof still on its posts, coin drums and an energy cell on the deck.
- Causeway_Span / Causeway_Head (8, Prism Causeway): the roads between the islands are bridges. Span: one 2-unit
  tile of deck on a pier, kerb stones and crystal studs; Head: the two pylons where a bridge leaves an island.
- Landmarks that replace the "enlarged decor" reuse of the look-variety brief (preview_s5_landmarks.py shows why):
  Landmark_Colonnade (11), Landmark_NeedleRock (13), Landmark_Sinkhole (14), Landmark_ElderTree (15),
  Landmark_SaltTree (16).

Run: blender -b --factory-startup --python Tools/Blender/build_s5_landmarks.py -- [--only A,B] [--norender]
     [--renderonly]
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import common as C  # noqa: E402
import env_kit as E  # noqa: E402
import s5_kit as S  # noqa: E402
from s5_kit import rx, ry, rz  # noqa: E402

OUT = os.path.join(S.S5_PREVIEWS, "Landmarks")
OUT_PROPS = os.path.join(S.S5_PREVIEWS, "Props")

# ---------------------------------------------------------------------------------------------------------------
# Level 15: supply-drop pod
# ---------------------------------------------------------------------------------------------------------------

WHITE = (0.84, 0.87, 0.92)
BLUE = (0.13, 0.31, 0.7)
YELLOW = (0.95, 0.78, 0.18)
DARK = (0.16, 0.17, 0.2)
POD_HALF = 0.4            # hinge line of a door from the pod's axis
POD_DECK, POD_ROOF = 0.32, 0.98
DOOR_HALF_H = (POD_ROOF - POD_DECK) / 2 - 0.02
DOOR_OPEN_DEG = 112.0


def door_frame(angle_deg, swing_deg):
    """Centre and rotation of a side door: local x along the pod's side, y up the door, z out of it. `swing_deg`
    turns it outwards about its bottom hinge (0 shut)."""
    a, th = math.radians(angle_deg), math.radians(swing_deg)
    radial = Vector((math.cos(a), math.sin(a), 0))
    tangent = Vector((-math.sin(a), math.cos(a), 0))
    up = Vector((0, 0, 1))
    up2 = up * math.cos(th) + radial * math.sin(th)
    out2 = radial * math.cos(th) - up * math.sin(th)
    rot = Matrix((tangent, up2, out2)).transposed()
    hinge = radial * POD_HALF + Vector((0, 0, POD_DECK + 0.02))
    return hinge + up2 * DOOR_HALF_H, rot


def supply_pod(is_open):
    b = C.PartBuilder()
    metal = E.colony(DARK, 1501, rough=0.5, dirt=0.4)
    b.ellipsoid("Deck", Vector((0, 0, POD_DECK - 0.04)), (0.45, 0.45, 0.07), style=E.colony((0.22, 0.24, 0.28), 1502, dirt=0.0),
                segments=(28, 10), deform=E.boxy(1502, 0.3, 0))
    b.ellipsoid("Roof", Vector((0, 0, POD_ROOF + 0.05)), (0.47, 0.47, 0.1),
                style=S.hull(WHITE, 1503, panel=(BLUE, 0.52, 0.52), slit=(E.COLONY_GLOW, 0.0, 0.3), dirt=0.0),
                segments=(28, 12), deform=E.boxy(1503, 0.3, 0))
    b.ellipsoid("Bell", Vector((0, 0, 0.19)), (0.2, 0.2, 0.13), style=metal, segments=(18, 10))
    for i in range(4):
        a = math.radians(45 + i * 90)
        d = Vector((math.cos(a), math.sin(a), 0))
        post = d * 0.56
        b.tube("Post", [post + Vector((0, 0, POD_DECK - 0.06)), post + Vector((0, 0, 0.65)), post + Vector((0, 0, POD_ROOF + 0.06))],
               [0.055, 0.05, 0.055], sides=8, samples=3, cap=0.3,
               style=E.colony(YELLOW, 1510 + i, rough=0.5, stripes=(0.16, DARK), fam=E.FAM_CERAMIC, dirt=0.2))
        foot = d * 0.92 + Vector((0, 0, 0.04))
        b.tube("Strut", [post + Vector((0, 0, 0.6)), d * 0.8 + Vector((0, 0, 0.42)), foot], [0.04, 0.036, 0.04], sides=7,
               samples=4, style=metal, cap=0.4)
        b.tube("Brace", [post + Vector((0, 0, POD_DECK - 0.02)), d * 0.74 + Vector((0, 0, 0.26)), foot + Vector((0, 0, 0.05))],
               [0.026, 0.024, 0.026], sides=6, samples=3, style=metal, cap=0.4)
        b.ellipsoid("Pad", foot + Vector((0, 0, -0.01)), (0.11, 0.11, 0.03), style=E.colony((0.3, 0.32, 0.36), 1520 + i, dirt=0.7),
                    segments=(14, 6))
    # Beacon: collar, mast, lamp under a cap.
    b.ellipsoid("Collar", Vector((0, 0, POD_ROOF + 0.15)), (0.16, 0.16, 0.04), style=metal, segments=(16, 6))
    b.tube("Mast", [Vector((0, 0, POD_ROOF + 0.14)), Vector((0, 0, POD_ROOF + 0.24)), Vector((0, 0, POD_ROOF + 0.33))],
           [0.04, 0.034, 0.034], sides=8, samples=3, style=E.colony(YELLOW, 1530, fam=E.FAM_CERAMIC, dirt=0.0), cap=0.3)
    b.ellipsoid("Lamp", Vector((0, 0, POD_ROOF + 0.4)), (0.085, 0.085, 0.09), style=E.glowing(S.HAZARD, 1.0, fam=E.FAM_METAL),
                segments=(16, 10))
    b.ellipsoid("Cap", Vector((0, 0, POD_ROOF + 0.5)), (0.07, 0.07, 0.022), style=metal, segments=(12, 6))
    for i in range(4):
        centre, rot = door_frame(i * 90, DOOR_OPEN_DEG if is_open else 0.0)
        b.ellipsoid("Door", centre, (0.33, DOOR_HALF_H, 0.04), rot,
                    style=S.hull(WHITE, 1540 + i, panel=(BLUE, 0.6, 0.6), slit=(E.COLONY_GLOW, 0.3, 0.36), dirt=0.0),
                    segments=(22, 12), deform=E.boxy(1540 + i, 0.22, 0))
    if not is_open:
        b.ellipsoid("Core", Vector((0, 0, (POD_DECK + POD_ROOF) / 2)), (0.36, 0.36, 0.3), style=E.colony((0.1, 0.12, 0.18), 1550, dirt=0.0),
                    segments=(20, 10), deform=E.boxy(1550, 0.3, 0))
        return b
    # What it brought: two coin drums and an energy cell, lit from the cell.
    for i, (x, y, h) in enumerate(((-0.14, 0.13, 0.36), (0.15, -0.12, 0.3))):
        b.tube("Drum", [Vector((x, y, POD_DECK)), Vector((x, y, POD_DECK + h / 2)), Vector((x, y, POD_DECK + h))], [0.12, 0.125, 0.12],
               sides=12, samples=3, cap=0.12,
               style=E.colony((0.92, 0.72, 0.16), 1560 + i, rough=0.4, stripes=(0.5, (0.98, 0.9, 0.5)), dirt=0.0))
        b.ellipsoid("Lid", Vector((x, y, POD_DECK + h + 0.015)), (0.1, 0.1, 0.02), style=metal, segments=(12, 6))
    cell = Vector((0.16, 0.17, POD_DECK + 0.2))
    b.ellipsoid("Cell", cell, (0.1, 0.1, 0.2), style=E.colony((0.14, 0.16, 0.2), 1570, dirt=0.0,
                glow_fn=lambda p, n: C.smoothstep(0.03, 0.012, np.abs(((p[:, 2] - POD_DECK) % 0.13) - 0.065))),
                segments=(16, 12), deform=E.boxy(1570, 0.3, 0))
    b.ellipsoid("CellTop", cell + Vector((0, 0, 0.2)), (0.07, 0.07, 0.03), style=E.glowing(E.COLONY_GLOW, 1.0, fam=E.FAM_METAL),
                segments=(12, 6))
    return b


# ---------------------------------------------------------------------------------------------------------------
# Level 8: causeway
# ---------------------------------------------------------------------------------------------------------------

PRISM = np.array((0.84, 0.76, 1.0))
PRISM_GLOW = np.array((0.72, 0.56, 1.0))     # the studs and lamps: violet enough to stay violet under bloom
CAUSEWAY_ALONG, CAUSEWAY_ACROSS = 2.0, 2.4


def kerb_row(b, rng, xs, y, seed, z=0.11, stud=True):
    for k, x in enumerate(xs):
        S.slab(b, "Kerb", (x, y, z), (0.3, 0.15, 0.13), rz(rng.uniform(-4, 4)),
               E.stone(E.KERB, seed + k, veins=0.3, glow=PRISM, dust=0.2), seed + k, segments=(18, 10),
               deform=E.boxy(seed + k, 0.25, 5, 0.14))
    if stud:
        # A crystal stud on the middle stone: the bridges show as two lines of light across the black water.
        b.prism("Stud", Vector((xs[len(xs) // 2], y, z + 0.1)), Vector((0, 0, 1)), 0.065, 0.12, 0.07, sides=6,
                style=E.glowing(PRISM_GLOW, 0.9, body=PRISM_GLOW * 0.6))


def causeway_span():
    """One tile of bridge along x: deck top on z = 0 (the road is drawn on it), a pier under the middle."""
    b = C.PartBuilder()
    rng = np.random.default_rng(801)
    S.slab(b, "Deck", (0, 0, -0.15), (CAUSEWAY_ALONG / 2 + 0.01, CAUSEWAY_ACROSS / 2 + 0.06, 0.15), rz(0),
           S.cracked(E.SLAB, 810, PRISM, amount=0.16, scale=2.6, width=0.035, dust=0.3, top_only=True), 810,
           segments=(36, 14), deform=E.boxy(810, 0.14, 0))
    for side in (-1.0, 1.0):
        kerb_row(b, rng, (-0.66, 0.0, 0.66), side * (CAUSEWAY_ACROSS / 2 - 0.1), 820 + int(side) * 5)
    rock = E.stone(E.BASALT, 830, veins=0.3, glow=PRISM, strata=9.0)
    S.slab(b, "Beam", (0, 0, -0.42), (0.34, CAUSEWAY_ACROSS / 2 - 0.02, 0.16), rz(0), rock, 831, segments=(20, 12),
           deform=E.boxy(831, 0.22, 4, 0.1))
    for side in (-1.0, 1.0):
        S.slab(b, "Leg", (0, side * 0.72, -1.1), (0.3, 0.3, 0.72), rz(side * 6), rock, 832 + int(side), segments=(18, 14),
               deform=E.boxy(832 + int(side), 0.25, 6, 0.14))
        S.slab(b, "Shoe", (0, side * 0.74, -1.62), (0.46, 0.42, 0.2), rz(side * 20), rock, 836 + int(side), planes=10,
               segments=(16, 8))
    return b


def causeway_head():
    """Where a bridge leaves an island: a threshold slab between two stepped pylons with a crystal lamp each. The
    bridge runs towards +x; the pivot is the road centre on the shore line."""
    b = C.PartBuilder()
    rng = np.random.default_rng(851)
    S.slab(b, "Sill", (0.0, 0, -0.13), (0.5, CAUSEWAY_ACROSS / 2 + 0.1, 0.15), rz(0),
           S.cracked(E.SLAB, 860, PRISM, amount=0.22, scale=2.6, width=0.035, dust=0.3, top_only=True), 860,
           segments=(24, 14), deform=E.boxy(860, 0.14, 0))
    for side in (-1.0, 1.0):
        y = side * (CAUSEWAY_ACROSS / 2 + 0.22)
        z = 0.0
        for k, (r, h) in enumerate(((0.36, 0.2), (0.29, 0.24), (0.23, 0.2), (0.17, 0.12))):
            S.slab(b, "Pylon", (rng.uniform(-0.02, 0.02), y + rng.uniform(-0.02, 0.02), z + h), (r, r, h),
                   rz(rng.uniform(-8, 8) + (45 if k % 2 else 0)), E.stone(E.KERB if k else E.BASALT, 870 + k + int(side) * 9,
                                                                      veins=0.35, glow=PRISM, dust=0.2),
                   870 + k + int(side) * 9, segments=(18, 12), deform=E.boxy(870 + k + int(side) * 9, 0.25, 6, 0.15))
            z += h * 1.9
        b.prism("Lamp", Vector((0, y, z - 0.03)), Vector((0.04 * side, 0, 1)), 0.1, 0.24, 0.14, sides=6, twist=0.3,
                style=E.glowing(PRISM_GLOW, 0.9, body=PRISM_GLOW * 0.6))
        kerb_row(b, rng, (-0.72, -1.3), y - side * 0.12, 890 + int(side) * 4, stud=False)
    return b


# ---------------------------------------------------------------------------------------------------------------
# Landmark 11: colonnade of giant basalt columns
# ---------------------------------------------------------------------------------------------------------------

GATE = dict(top=np.array((0.42, 0.46, 0.53)), side=np.array((0.18, 0.19, 0.22)), bottom=np.array((0.04, 0.04, 0.05)),
            seam=np.array((0.025, 0.025, 0.03)))
AMBER = np.array((1.0, 0.69, 0.29))


def colonnade():
    """Column basalt as the planet stacked it: an organ of six-sided pillars of uneven height in a shallow arc, a
    lower rank behind, one pillar fallen forward in drums. Amber light in the joints."""
    b = C.PartBuilder()
    rng = np.random.default_rng(1101)
    S.slab(b, "Plinth", (0.0, 0.25, 0.08), (2.9, 1.5, 0.22), rz(0), E.stone(GATE, 1102, strata=9.0, dust=0.4), 1102,
           planes=22, depth=0.2, squash=(0.7, 1.0), segments=(32, 10))
    front = (2.3, 3.5, 4.4, 3.1, 0.7, 2.7, 3.9, 2.9, 1.9)
    for i, h in enumerate(front):
        u = i / (len(front) - 1) - 0.5
        x = u * 4.7
        y = 0.25 + 1.3 * u * u + rng.uniform(-0.08, 0.08)
        r = rng.uniform(0.3, 0.38) * (1.15 if h > 3.4 else 1.0)
        lean = Vector((rng.uniform(-0.05, 0.05), rng.uniform(-0.04, 0.04), 1.0))
        b.prism("Column", Vector((x, y, 0.05)), lean, r, h, rng.uniform(0.02, 0.06), sides=6, twist=rng.uniform(0, 1.0),
                style=S.columnar(GATE, 1110 + i, AMBER, joint=rng.uniform(1.0, 1.5), lit=0.45), taper=0.96)
    for i in range(6):
        x = -2.0 + i * 0.8 + rng.uniform(-0.1, 0.1)
        b.prism("Rank", Vector((x, 1.0 + rng.uniform(-0.1, 0.15), 0.05)), Vector((rng.uniform(-0.04, 0.04), 0.03, 1.0)),
                rng.uniform(0.34, 0.42), rng.uniform(1.2, 2.5), 0.03, sides=6, twist=rng.uniform(0, 1.0),
                style=S.columnar(GATE, 1130 + i, AMBER, joint=1.2, lit=0.3), taper=0.97)
    # The fallen pillar: its stump stands in the front rank (0.7 high), its drums lie in front.
    x, y = 0.15, -0.55
    d = Vector((0.82, -0.55, 0.0)).normalized()
    for k in range(4):
        length = rng.uniform(0.5, 0.75)
        tilt = Vector((0, 0, rng.uniform(-0.08, 0.1)))
        b.prism("Drum", Vector((x, y, 0.3 + 0.02 * k)), d + tilt, 0.33, length, 0.03, sides=6, twist=rng.uniform(0, 1.0),
                style=S.columnar(GATE, 1140 + k, AMBER, joint=2.0, lit=0.5), taper=0.99)
        x += d.x * (length + rng.uniform(0.1, 0.22)) + rng.uniform(-0.05, 0.05)
        y += d.y * (length + rng.uniform(0.1, 0.22))
    for i in range(7):
        a = rng.uniform(math.pi, 2 * math.pi)
        r = rng.uniform(1.6, 2.7)
        size = rng.uniform(0.12, 0.24)
        S.slab(b, "Rubble", (math.cos(a) * r, 0.2 + math.sin(a) * r * 0.55, size * 0.4), (size, size * 0.8, size * 0.6),
               rz(rng.uniform(0, 360)), E.stone(GATE, 1150 + i, dust=0.4), 1150 + i, planes=8, depth=0.3, segments=(12, 6))
    return b


# ---------------------------------------------------------------------------------------------------------------
# Landmark 13: needle rock
# ---------------------------------------------------------------------------------------------------------------

MESA = dict(top=np.array((0.68, 0.47, 0.44)), side=np.array((0.46, 0.29, 0.3)), bottom=np.array((0.2, 0.13, 0.22)),
            seam=np.array((0.16, 0.09, 0.14)))
HOT_WHITE = np.array((1.0, 0.96, 0.88))


def hoodoo(b, rng, base, height, radius, lean, seed, cap=None, waist=0.45):
    """A wind-cut pillar: a stack of hard beds with soft beds eaten out between them, narrowing to a waist near the
    top; `cap` = radius of a balanced capstone. Returns the top point."""
    step = 0.36
    n = max(3, int(height / step))
    p = Vector(base)
    for i in range(n):
        t = i / (n - 1)
        hard = 1.0 if i % 2 == 0 else 0.72
        r = radius * (1 - (1 - waist) * t ** 0.8) * hard * rng.uniform(0.9, 1.1)
        p = p + Vector((lean[0] * step, lean[1] * step, step)) + Vector((rng.uniform(-0.03, 0.03), rng.uniform(-0.03, 0.03), 0))
        S.slab(b, "Bed", p, (r, r * rng.uniform(0.8, 1.0), step * (0.8 if hard == 1.0 else 0.95)), rz(rng.uniform(0, 180)),
               S.sandstone(MESA, seed + i), seed + i, planes=12, depth=0.22, squash=(0.9, 1.0), segments=(20, 10))
    if cap:
        p = p + Vector((0.05, 0.0, step * 0.9))
        S.slab(b, "Cap", p, (cap, cap * 0.8, cap * 0.42), rz(rng.uniform(0, 180)) @ rx(7), S.sandstone(MESA, seed + 40),
               seed + 40, planes=13, depth=0.25, squash=(0.8, 1.0), segments=(22, 12))
    return p


def needle_rock():
    """Three wind-cut pillars on one foot: a tall leaning needle, a shorter one under a balanced capstone, an arch
    between them with crystal in the eye, and a stump."""
    b = C.PartBuilder()
    rng = np.random.default_rng(1301)
    S.slab(b, "Foot", (0.1, 0.0, 0.12), (2.3, 1.6, 0.4), rz(12), S.sandstone(MESA, 1302, layers=16.0), 1302, planes=24,
           depth=0.25, squash=(0.6, 1.0), segments=(32, 12))
    S.slab(b, "Foot", (-0.5, 0.1, 0.5), (1.15, 1.0, 0.45), rz(-20), S.sandstone(MESA, 1303, layers=16.0), 1303, planes=18,
           depth=0.25, squash=(0.7, 1.0), segments=(24, 12))
    tall = hoodoo(b, rng, (-0.75, 0.1, 0.55), 4.1, 0.62, (0.07, -0.02), 1310, waist=0.3)
    b.shard("Tip", tall + Vector((0, 0, 0.05)), Vector((0.12, -0.03, 1.0)), 0.16, 0.7, sides=6, twist=0.4, flute=0.15,
            style=S.sandstone(MESA, 1340))
    short = hoodoo(b, rng, (1.05, 0.25, 0.3), 2.3, 0.55, (-0.04, 0.0), 1350, cap=0.62, waist=0.42)
    hoodoo(b, rng, (0.45, -1.0, 0.1), 1.0, 0.4, (0.0, 0.0), 1380, cap=0.34, waist=0.6)
    # The arch from the needle's shoulder to the short pillar, and the crystal that grew in its eye.
    a0, a1 = Vector((-0.5, 0.08, 2.45)), Vector((0.9, 0.24, 2.5))
    for k in range(5):
        t = (k + 0.5) / 5
        c = a0.lerp(a1, t) + Vector((0, 0, 0.55 * math.sin(math.pi * t)))
        S.slab(b, "Arch", c, (0.34, 0.3, 0.2), rz(8) @ ry(-50 * math.cos(math.pi * t)), S.sandstone(MESA, 1390 + k),
               1390 + k, planes=11, depth=0.22, segments=(18, 10))
    for k, (x, length) in enumerate(((0.05, 0.55), (0.3, 0.8), (0.52, 0.4))):
        b.shard("Glint", Vector((x, 0.16, 2.85 - 0.12 * abs(x - 0.25))), Vector((0.08 * (k - 1), 0.0, -1.0)), 0.075, length,
                sides=6, twist=0.4, flute=0.3, style=E.glowing(HOT_WHITE, 0.9, body=HOT_WHITE * 0.8))
    for i in range(6):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(2.0, 2.6)
        size = rng.uniform(0.14, 0.3)
        S.slab(b, "Talus", (math.cos(a) * r, math.sin(a) * r * 0.7, size * 0.4), (size, size * 0.8, size * 0.6),
               rz(rng.uniform(0, 360)), S.sandstone(MESA, 1400 + i), 1400 + i, planes=8, depth=0.3, segments=(12, 6))
    return b


# ---------------------------------------------------------------------------------------------------------------
# Landmark 14: sinkhole
# ---------------------------------------------------------------------------------------------------------------

HOLLOW = dict(top=np.array((0.17, 0.38, 0.39)), side=np.array((0.07, 0.21, 0.23)), bottom=np.array((0.02, 0.06, 0.07)),
              seam=np.array((0.02, 0.05, 0.06)))
VIOLET = np.array((0.65, 0.42, 1.0))
SINK_RIM, SINK_LIP, SINK_FLOOR = 1.75, 0.62, 1.15


def tendril(seed):
    def style(s, idx, part):
        t, radius, dist = C.tube_param(part, s.p[idx])
        tip = C.smoothstep(0.55, 1.0, t)
        col = C.lerp3(np.array((0.05, 0.1, 0.11)), VIOLET * 0.6, tip)
        s.albedo[idx] = col * (0.9 + 0.2 * C.value_noise(s.p[idx], 20, seed))[:, None]
        s.emit[idx] = np.clip(VIOLET[None, :] * (tip ** 2)[:, None], 0, 1)
        s.disp[idx] = 0.006 * np.sin(t * 60)
        s.rough[idx] = 0.6
        s.fam[idx] = E.FAM_ROCK
        s.flow[idx] = t
    return style


def sinkhole():
    """The ground fallen in on a burrow: a broken lip of strata round a black throat with violet light in the
    bottom, rock fangs leaning in over it, tendrils feeling their way out, three burrow mouths on the flank. It
    reads as a pit without a hole in the ground (s5_kit.pit)."""
    b = C.PartBuilder()
    rng = np.random.default_rng(1401)
    S.pit(b, "Throat", S.throat(HOLLOW, 1402, VIOLET, SINK_RIM, SINK_LIP, SINK_FLOOR, crust=0.6, strata=16.0, wall=0.3,
                                bed=0.45),
          rim_r=SINK_RIM, rim_h=SINK_LIP, floor_r=SINK_FLOOR, outer_r=2.75, lobes=(4, 9), wobble=0.09)
    fangs = ((20, 2.3), (62, 1.3), (108, 1.9), (150, 0.7), (196, 2.6), (243, 1.5), (287, 2.1), (330, 1.0))
    for i, (deg, length) in enumerate(fangs):
        a = math.radians(deg + rng.uniform(-6, 6))
        out = Vector((math.cos(a), math.sin(a), 0))
        base = out * (SINK_RIM + 0.28) + Vector((0, 0, 0.25))
        b.shard("Fang", base, -out * 0.5 + Vector((0, 0, 1.0)), rng.uniform(0.3, 0.4), length, sides=5,
                twist=rng.uniform(-0.5, 0.5), flute=0.18, bend=-out * (0.35 * length) + Vector((0, 0, -0.1 * length)),
                profile=lambda t: (1.0 - t) ** 0.7 * (0.8 + 0.2 * min(1.0, t * 6)),
                style=E.stone(HOLLOW, 1410 + i, veins=0.45, glow=VIOLET, strata=12.0, dust=0.2))
        S.slab(b, "Heel", out * (SINK_RIM + 0.45) + Vector((0, 0, 0.22)), (0.5, 0.42, 0.3), rz(deg),
               E.stone(HOLLOW, 1430 + i, strata=12.0, dust=0.3), 1430 + i, planes=10, depth=0.3, segments=(16, 10))
    for i in range(6):
        a = math.radians(rng.uniform(0, 360))
        out = Vector((math.cos(a), math.sin(a), 0))
        p0 = out * (SINK_FLOOR * 0.8) + Vector((0, 0, 0.05))
        p1 = out * (SINK_RIM * 0.92) + Vector((0, 0, SINK_LIP * 0.8))
        p2 = out * (SINK_RIM + 0.25) + Vector((0, 0, SINK_LIP + 0.25))
        side = Vector((-out.y, out.x, 0)) * rng.uniform(-0.5, 0.5)
        p3 = out * (SINK_RIM + 0.75) + side + Vector((0, 0, SINK_LIP + rng.uniform(0.3, 0.8)))
        b.tube("Tendril", [p0, p1, p2, p3], [0.09, 0.075, 0.06, 0.03], sides=7, samples=6, style=tendril(1450 + i), cap=1.0)
    for i, deg in enumerate((38, 170, 262)):
        a = math.radians(deg)
        c = Vector((math.cos(a) * 2.45, math.sin(a) * 2.45, 0.1))
        S.slab(b, "Burrow", c, (0.5, 0.45, 0.32), rz(deg), E.stone(HOLLOW, 1470 + i, strata=12.0, dust=0.3), 1470 + i,
               planes=11, depth=0.25, squash=(0.6, 1.0), segments=(18, 10))
        b.ellipsoid("Mouth", c + Vector((math.cos(a) * 0.12, math.sin(a) * 0.12, 0.26)), (0.21, 0.19, 0.09),
                    rz(deg) @ ry(28), style=S.molten(VIOLET, 1480 + i, crust=0.42, crust_col=(0.01, 0.01, 0.015), scale=9.0),
                    segments=(16, 8))
    return b


# ---------------------------------------------------------------------------------------------------------------
# Landmark 15: elder glow tree
# ---------------------------------------------------------------------------------------------------------------

GOLD = np.array((1.0, 0.78, 0.29))


def shelf_cap(scallops, seed):
    """Deform: a bracket cap, domed above, nearly flat below, the edge in uneven scallops."""
    rng = np.random.default_rng(seed)
    ph = rng.uniform(0, 6.28, 2)

    def deform(v):
        a = math.atan2(v.y, v.x)
        k = 1 + 0.09 * math.sin(scallops * a + ph[0]) + 0.06 * math.sin(3 * a + ph[1])
        z = v.z if v.z > 0 else v.z * 0.35
        return Vector((v.x * k, v.y * k, z))
    return deform


def cap_style(seed):
    def style(s, idx, part):
        p = s.p[idx]
        n = s.n[idx]
        loc = C.local_points(part, p)
        rad = np.hypot(loc[:, 0], loc[:, 1])
        ang = np.arctan2(loc[:, 1], loc[:, 0])
        under = C.smoothstep(0.1, -0.4, n[:, 2])
        rim = C.smoothstep(0.9, 0.99, rad) * C.smoothstep(0.75, 0.2, n[:, 2])
        ringed = 0.5 + 0.5 * np.sin(rad * 16 + C.value_noise(p, 2.0, seed) * 3.0)
        blotch = C.smoothstep(0.1, 0.5, C.value_noise(p, 3.2, seed + 1))
        top = C.lerp3(np.array((0.2, 0.27, 0.19)), np.array((0.36, 0.41, 0.25)), ringed * 0.7)
        top = C.lerp3(top, np.array((0.62, 0.52, 0.2)), blotch * 0.45 * (1 - rim))
        gill = C.smoothstep(0.2, 0.9, 0.5 + 0.5 * np.sin(ang * 34 + C.value_noise(p, 3.0, seed + 2)))
        low = C.lerp3(np.array((0.1, 0.07, 0.05)), GOLD * 0.75, gill * C.smoothstep(0.15, 0.9, rad))
        col = C.lerp3(top, low, under)
        col = C.lerp3(col, GOLD * 0.85, rim * 0.8)
        lit = np.clip(rim * 0.8 + under * gill * C.smoothstep(0.15, 0.9, rad) * 0.6, 0, 1)
        s.albedo[idx] = col
        s.emit[idx] = np.clip(GOLD[None, :] * lit[:, None], 0, 1)
        s.disp[idx] = 0.012 * ringed * (1 - under) - 0.01 * gill * under
        s.rough[idx] = 0.8 - 0.3 * rim
        s.fam[idx] = E.FAM_ROCK
        s.flow[idx] = rad
    return style


def elder_tree():
    """One old glow tree, nothing like the purple parasols round it: four braided stems on buttress roots carry
    three shelves of cap at different heights and sides, gold underneath and on the rims, lantern pods on threads."""
    b = C.PartBuilder()
    rng = np.random.default_rng(1501)
    stem = S.bark((0.1, 0.09, 0.11), (0.36, 0.38, 0.3), 1502, glow=GOLD, glow_amount=0.7)
    height = 3.9
    for k in range(4):
        pts = []
        for j in range(9):
            t = j / 8
            a = k * math.pi / 2 + t * 2.6
            r = 0.14 + 0.42 * (1 - t) ** 2.2
            pts.append(Vector((math.cos(a) * r + 0.25 * t * t, math.sin(a) * r, t * height)))
        b.tube("Stem", pts, [0.26, 0.22, 0.2, 0.18, 0.17, 0.15, 0.13, 0.11, 0.08], sides=10, samples=5, style=stem, cap=0.8)
    for i in range(7):
        a = i / 7 * 2 * math.pi + rng.uniform(-0.2, 0.2)
        out = Vector((math.cos(a), math.sin(a), 0))
        reach = rng.uniform(1.1, 1.7)
        b.tube("Root", [Vector((0, 0, 0.75)) + out * 0.25, out * 0.6 + Vector((0, 0, 0.42)), out * reach * 0.8 + Vector((0, 0, 0.1)),
                        out * reach + Vector((0, 0, -0.03))], [0.2, 0.16, 0.1, 0.04], sides=8, samples=5, flatten=0.6,
               style=stem, cap=0.6)
    shelves = (((-0.95, 0.25, 2.15), 1.1, 9), ((0.85, -0.2, 2.95), 1.45, 11), ((0.05, 0.3, 3.95), 0.95, 8))
    for i, (c, r, scallops) in enumerate(shelves):
        c = Vector(c)
        trunk = Vector((0.25 * (c.z / height) ** 2, 0, c.z - 0.55))
        b.tube("Bough", [trunk, trunk.lerp(c, 0.5) + Vector((0, 0, 0.12)), c + Vector((0, 0, -0.08))], [0.17, 0.13, 0.12],
               sides=8, samples=4, style=stem, cap=0.5)
        b.ellipsoid("Shelf", c, (r, r * 0.86, 0.22), rz(rng.uniform(0, 360)) @ rx(rng.uniform(-7, 7)), style=cap_style(1510 + i),
                    segments=(48, 16), deform=shelf_cap(scallops, 1510 + i))
        for j in range(4 if r > 1.2 else 3):
            a = rng.uniform(0, 2 * math.pi)
            rr = r * rng.uniform(0.55, 0.88)
            top = c + Vector((math.cos(a) * rr, math.sin(a) * rr * 0.86, -0.06))
            bot = top + Vector((rng.uniform(-0.05, 0.05), rng.uniform(-0.05, 0.05), -rng.uniform(0.45, 1.0)))
            b.tube("Thread", [top, top.lerp(bot, 0.5) + Vector((0.03, 0, 0)), bot], [0.03, 0.026, 0.026], sides=6, samples=3,
                   style=stem, cap=0.3)
            b.ellipsoid("Lantern", bot + Vector((0, 0, -0.08)), (0.1, 0.1, 0.13), style=E.glowing(GOLD, 1.0, body=GOLD * 0.8),
                        segments=(12, 8))
    b.shard("Crown", Vector((0.25, 0.0, height - 0.1)), Vector((0.15, 0.1, 1.0)), 0.1, 0.8, sides=6, twist=0.5, flute=0.2, style=stem)
    return b


# ---------------------------------------------------------------------------------------------------------------
# Landmark 16: the salt trees
# ---------------------------------------------------------------------------------------------------------------

CYAN = np.array((0.21, 0.88, 0.82))
CRUST = (np.array((0.3, 0.66, 0.58)), CYAN)


def salt_tree():
    """What the basin did to a stand of trees: three thick trunks bleached to bone and crusted blue-green, their
    limbs snapped to antler stubs, one fallen, salt crystal grown on the breaks and at the feet."""
    b = C.PartBuilder()
    rng = np.random.default_rng(1601)

    def wood(seed, amount=0.3):
        # `amount` as authored is the share of crust low on the trunk; the bone has to stay the main colour.
        return S.bark((0.44, 0.46, 0.42), (0.86, 0.87, 0.78), seed, glow=CYAN, glow_amount=0.25, crust=CRUST,
                      crust_amount=amount * 0.4 - 0.25, grain=7.0)

    def crystals(at, count, seed, size=0.16):
        for j in range(count):
            d = Vector((rng.uniform(-0.6, 0.6), rng.uniform(-0.6, 0.6), 1.0))
            b.prism("Salt", at + Vector((rng.uniform(-0.12, 0.12), rng.uniform(-0.12, 0.12), 0)), d, size * rng.uniform(0.35, 0.6),
                    size * rng.uniform(1.0, 2.2), size * 0.6, sides=6, twist=rng.uniform(0, 1),
                    style=E.glowing(CYAN, 0.75, body=np.array((0.62, 0.9, 0.84))))

    trunks = (((-0.9, 0.2), 4.3, 0.52, (0.1, 0.02)), ((0.8, 0.45), 3.1, 0.45, (-0.07, 0.06)), ((0.25, -0.75), 2.0, 0.4, (0.1, -0.1)))
    for i, ((x, y), h, r, lean) in enumerate(trunks):
        pts = [Vector((x + lean[0] * h * t + 0.14 * math.sin(t * 5 + i), y + lean[1] * h * t, t * h)) for t in (0, 0.2, 0.45, 0.7, 0.9, 1.0)]
        b.tube("Trunk", pts, [r * 1.25, r, r * 0.82, r * 0.68, r * 0.58, r * 0.5], sides=11, samples=6, style=wood(1610 + i),
               cap=0.25)
        # The break: a splintered crown of shards, salt grown in it.
        for j in range(4):
            a = j * math.pi / 2 + rng.uniform(-0.4, 0.4)
            base = pts[-1] + Vector((math.cos(a) * r * 0.3, math.sin(a) * r * 0.3, -0.1))
            b.shard("Splinter", base, Vector((math.cos(a) * 0.3, math.sin(a) * 0.3, 1.0)), r * 0.24, rng.uniform(0.3, 0.75),
                    sides=5, twist=0.3, flute=0.2, style=wood(1620 + i * 4 + j, 0.15))
        crystals(pts[-1] + Vector((0, 0, 0.02)), 3, 1630 + i, 0.15)
        # Snapped limbs: short stubs that turn up, like antlers.
        for j in range(3 if h > 2.5 else 2):
            t = rng.uniform(0.4, 0.85)
            at = pts[0].lerp(pts[-1], t)
            a = rng.uniform(0, 2 * math.pi)
            out = Vector((math.cos(a), math.sin(a), 0))
            reach = rng.uniform(0.6, 1.15)
            b.tube("Limb", [at, at + out * reach * 0.6 + Vector((0, 0, 0.12)), at + out * reach + Vector((0, 0, 0.55))],
                   [r * 0.42, r * 0.33, r * 0.24], sides=8, samples=4, style=wood(1640 + i * 4 + j, 0.2), cap=0.2)
            crystals(at + out * reach + Vector((0, 0, 0.56)), 2, 1650, 0.1)
        for j in range(5):
            a = j / 5 * 2 * math.pi + rng.uniform(-0.3, 0.3)
            out = Vector((math.cos(a), math.sin(a), 0))
            reach = r * rng.uniform(2.0, 3.0)
            b.tube("Root", [pts[0] + Vector((0, 0, 0.45)), pts[0] + out * reach * 0.5 + Vector((0, 0, 0.2)),
                            pts[0] + out * reach + Vector((0, 0, -0.02))], [r * 0.6, r * 0.38, 0.05], sides=8, samples=4,
                   flatten=0.7, style=wood(1660 + i, 0.4), cap=0.5)
    # The fallen one.
    b.tube("Log", [Vector((-2.0, -1.1, 0.3)), Vector((-1.0, -1.35, 0.33)), Vector((0.1, -1.6, 0.27)), Vector((0.9, -1.7, 0.2))],
           [0.36, 0.33, 0.28, 0.22], sides=10, samples=5, style=wood(1680, 0.45), cap=0.2)
    crystals(Vector((-2.15, -1.05, 0.3)), 3, 1681, 0.14)
    for i in range(5):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(1.5, 2.4)
        crystals(Vector((math.cos(a) * r, math.sin(a) * r * 0.75, 0.0)), int(rng.integers(2, 5)), 1690 + i, rng.uniform(0.12, 0.22))
    S.slab(b, "Pan", (0.0, -0.1, 0.03), (2.5, 1.9, 0.09), rz(15),
           S.cracked(dict(top=np.array((0.5, 0.68, 0.62)), side=np.array((0.3, 0.44, 0.4)), bottom=np.array((0.1, 0.16, 0.15)),
                          seam=np.array((0.08, 0.2, 0.19))), 1695, CYAN, amount=0.3, scale=2.2, width=0.04, strata=3.0),
           1695, planes=26, depth=0.15, squash=(0.6, 1.0), segments=(36, 8))
    return b


# ---------------------------------------------------------------------------------------------------------------
# Registry
# ---------------------------------------------------------------------------------------------------------------

COLONY = dict(families=("ceramic", "weave", "metal"), family_set=E.SUIT_SET)
ASSETS = {}
for _open in (False, True):
    _n = "SupplyPod_Open" if _open else "SupplyPod_Closed"
    ASSETS[_n] = dict(fn=(lambda o=_open: supply_pod(o)), tris=1500 if _open else 1200, voxel=0.007, sharp=35, span=1.9,
                      target_z=0.55, ground=(0.2, 0.23, 0.16), out=OUT_PROPS, game_scale=1.0, smoothing=1, **COLONY,
                      extra={"level": "C1_15", "role": "SupplyDrop pod at Spencer's post, state "
                                                       + ("open (after landing; doors down, cargo showing)" if _open else
                                                          "closed (falling and on touchdown)"),
                             "states": "same pivot and yaw for both; swap the mesh when the pod opens",
                             "footprint_m": "1.45 between opposite pads closed; 2.1 across the open doors",
                             "emission": "hazard-yellow beacon lamp (blink at 2 Hz while it falls and for 3 s after), "
                                         "cyan strips on doors and roof, cyan energy cell when open; all in one map",
                             "unity": "drop it under a chute or a thruster flare from above the frame, squash 0.9 on "
                                      "touchdown, dust ring; the pickup marker goes on the open pod's deck"})
for _n, _fn, _tris, _role, _place in (
        ("Causeway_Span", causeway_span, 1000, "one bridge tile between two islands",
         "x along the road, one per 2 units of bridge, pivot on the road centre line; deck top on z = 0 (the road is "
         "drawn on it, or sink the piece 0.02 under the road mesh); the pier hangs to z = -1.8 in the water; made for "
         "a 2-cell road, scale across for another"),
        ("Causeway_Head", causeway_head, 800, "bridgehead: where a bridge leaves an island",
         "pivot on the road centre at the shore line, +x points along the bridge; pylons stand 1.4 from the centre "
         "line (outside a 2-cell road and its kerbs); a gate may stand behind it on the island")):
    ASSETS[_n] = dict(fn=_fn, tris=_tris, voxel=0.011, sharp=32, snap=False, span=3.2, target_z=-0.2, elevation=22,
                      ground=(0.3, 0.29, 0.4), pit=2.9 if _n == "Causeway_Span" else 0.0, out=OUT_PROPS,
                      extra={"level": "C1_08", "role": _role, "placement": _place, "tile_along_m": CAUSEWAY_ALONG,
                             "tile_across_m": CAUSEWAY_ACROSS,
                             "emission": "violet-white (0.84, 0.76, 1.0) crystal studs and seams, strength 2-3 (level 8 "
                                         "has the continent's highest bloom)"})
if "Causeway_Head" in ASSETS:
    ASSETS["Causeway_Head"]["snap"] = True
    ASSETS["Causeway_Head"]["target_z"] = 0.4

for _n, _fn, _level, _what, _size, _glow, _ground in (
        ("Landmark_Colonnade", colonnade, "C1_11", "colonnade of giant basalt columns at the third gate", "5.6 x 3.4 x 4.6",
         "amber (1, 0.69, 0.29) in the column joints, strength 2-3", (0.09, 0.095, 0.105)),
        ("Landmark_NeedleRock", needle_rock, "C1_13", "needle rock on the west mesa", "5 x 3.6 x 5.4",
         "hot white crystal in the eye of the arch only, strength 3; the rock itself does not glow", (0.33, 0.22, 0.23)),
        ("Landmark_Sinkhole", sinkhole, "C1_14", "sinkhole with burrows", "5.8 x 5.8 x 2.6",
         "violet (0.65, 0.42, 1.0) in the throat, on the fang veins and the tendril tips, strength 2-3; a violet "
         "point light 0.4 above the floor sells the depth", (0.04, 0.11, 0.115)),
        ("Landmark_ElderTree", elder_tree, "C1_15", "the elder glow tree on the top step", "4.2 x 3.8 x 4.9",
         "gold (1, 0.78, 0.29) rims, gills, lanterns and bark seams, strength 2.5; sway is not baked", (0.2, 0.23, 0.16)),
        ("Landmark_SaltTree", salt_tree, "C1_16", "the salt trees on the crater rim", "5 x 3.8 x 4.9",
         "cyan (0.21, 0.88, 0.82) salt crystals and crust edges, strength 2", (0.24, 0.36, 0.32))):
    ASSETS[_n] = dict(fn=_fn, tris=2600, voxel=0.02, sharp=32 if _n != "Landmark_ElderTree" else None, span=5.6,
                      target_z=1.6, elevation=16, ground=_ground, out=OUT, game_scale=0.75,
                      extra={"level": _level, "role": "landmark: " + _what, "size_m": _size, "emission": _glow,
                             "placement": "one piece, scale 1 (0.9 to 1.2 is fine), any yaw; its front is -y in "
                                          "Blender (Unity +z towards the camera reads best); keep decor and build "
                                          "cells 3 units clear of the pivot",
                             "replaces": "the enlarged decor mesh of LandmarkSpec (Count and Scale no longer apply)"})


def build_one(name, spec):
    asset = E.build(name, spec["fn"](), spec["tris"], voxel=spec.get("voxel", 0.012), smoothing=spec.get("smoothing", 1),
                    sharp=spec.get("sharp"), families=spec.get("families", ("rock", "crystal")), emission=2.5,
                    tex=spec.get("tex", 512), family_set=spec.get("family_set"), ao=spec.get("ao", 0.3))
    if spec.get("snap", True):
        E.ground_snap(asset.low)
    extra = dict(spec.get("extra", {}), script="build_s5_landmarks.py")
    extra.pop("size_m", None)              # the declared size is a design note; the report measures the mesh
    S.finish(asset, extra)
    return asset


def main():
    C.reset_scene()
    E.use_env_exports()
    args = C.cli_args()
    only = args.get("only")
    names = [n for n in ASSETS if not only or n in only.split(",")]
    built = {}
    if args.get("renderonly"):
        for name in names:
            built[name] = [o for o in E.textured_import(os.path.join(E.ENV, name), name, 2.5) if o.type == "MESH"]
    else:
        for name in names:
            built[name] = [build_one(name, ASSETS[name]).low]
        C.save_blend("S5_Third_" + (only.replace(",", "_")[:40] if only else "All"))
    if args.get("norender"):
        return
    lows = [o for objs in built.values() for o in objs]
    for name, objs in built.items():
        spec = ASSETS[name]
        S.sheet(name, objs, spec["out"], spec["span"], ground=spec["ground"], target_z=spec.get("target_z", 0.2),
                others=lows, game_scale=spec.get("game_scale", 1.0), elevation=spec.get("elevation", 30),
                azimuths=spec.get("azimuths", (-30, 60, 150, 240)), pit=spec.get("pit", 0.0))


main()
