"""S5 level props for Crystal Plains 12-20 (Tools/PlayTest/S5_spec.md, S5_look_variety.md, ArtSource/S5_model_inventory.md).
All static, env_kit pattern: Exports/Env/<Asset>/ (FBX, 512 Albedo/Normal/Emission/Mask, report), pivot on the ground.

Level 20, Drillhead Prime (Gravemaw's known surfacing spots, BurrowSpots in the mechanics draft):
- SurfaceRock_Dormant: seven ash-grey slabs closed like an iris over a hot core, thin orange seams (on the map from
  wave 1). SurfaceRock_Telegraph: the same slabs heaved up and apart over the bulging core, the keystone lifted
  (the 3 s / 6 s telegraph; Unity adds dust and pulses the emission). SurfaceRock_Burst: the slabs thrown open into
  a standing crown round a churned, cooling mouth, the keystone in pieces (after it has surfaced there).
- SurveyStake: the colony's hazard stake (yellow lamp) that marks a spot; optional, three round a rock.
- RigBeacon: a hazard beacon mast for the colony rig (D12).

Level 17, Ember Shelf (RouteSchedule: the sealed road opens):
- LavaCrust_Sealed: a road-wide slab of black crust plates over lava, the cracks lit (Unity raises the emission per
  wave). LavaCrust_Broken: the same plates shoved to both kerbs, the road between them clear.

Level 19, Kestrel Drop (RouteSchedule: the north span closes):
- Span_Intact / Span_Cracking / Span_Collapsed: a basalt slab bridge over the ravine.

Landmarks: FrozenFall (12, north wall), LavaFall (18, head of the Stair).

Run: blender -b --factory-startup --python Tools/Blender/build_s5_props.py -- [--only A,B] [--norender]
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import common as C  # noqa: E402
import env_kit as E  # noqa: E402
import s5_kit as S  # noqa: E402
from s5_kit import rx, ry, rz  # noqa: E402

OUT = os.path.join(S.S5_PREVIEWS, "Props")


# ---------------------------------------------------------------------------------------------------------------
# Level 20: surfacing rocks
# ---------------------------------------------------------------------------------------------------------------

ROCK_SLABS = 7
ROCK_HINGE = 1.5
ROCK_STATES = {"Dormant": 0.0, "Telegraph": 0.45, "Burst": 1.0}
BURST_RIM, BURST_LIP, BURST_FLOOR = 1.2, 0.56, 0.74       # the burst mouth: lip radius and height, floor radius


def surface_rock(o):
    """`o`: 0 closed, 0.45 heaving, 1 burst. The same seeds in every state, so the slabs stay recognisable."""
    b = C.PartBuilder()
    rng = np.random.default_rng(2001)
    jit = rng.uniform(-1, 1, (ROCK_SLABS, 4))
    burst = o > 0.9
    for i in range(ROCK_SLABS):
        a = i * 360.0 / ROCK_SLABS + 7 * jit[i, 0]
        half = 0.6 + 0.05 * jit[i, 1]
        tilt = 10 + o * (46 + 12 * jit[i, 2])
        centre, rot = S.hinged(a, ROCK_HINGE + 0.25 * o, half, tilt, z=0.12 - 0.16 * o, yaw_jitter=10 * o * jit[i, 3])
        style = S.cracked(S.ASH, 2010 + i, S.ORANGE, amount=0.26 + 0.2 * o, scale=1.7, width=0.03, dust=0.5)
        S.slab(b, "Slab", centre, (half, 0.5 + 0.04 * jit[i, 3], 0.24), rot, style, 2010 + i, planes=11, depth=0.3,
               squash=(0.85, 1.0))
    if not burst:
        # The keystone: flush when dormant, lifted and tipped on the bulge when it heaves.
        S.slab(b, "Keystone", (0.08 * o, -0.05 * o, 0.3 + 0.55 * o), (0.56, 0.5, 0.25), rz(25) @ rx(44 * o) @ ry(20 * o),
               S.cracked(S.ASH, 2030, S.ORANGE, amount=0.3 + 0.3 * o, scale=1.7, width=0.03, dust=0.5), 2030,
               planes=11, depth=0.3, squash=(0.85, 1.0))
        # What pushes from below: a dark crusted swell when dormant (thin lit seams), split and hot when it heaves.
        b.ellipsoid("Core", Vector((0, 0, -0.03)), (1.4 + 0.2 * o, 1.4 + 0.2 * o, 0.2 + 0.75 * o),
                    style=S.molten(S.ORANGE, 2031, crust=0.5 - 0.5 * o, scale=4.0), segments=(40, 14),
                    deform=C.chiselled(30, 2031, 0.1 + 0.2 * o, squash=(0.5, 1.0)))
    else:
        # The mouth it left. Third session: it has to read as a pit, not a mound, and without a hole in the ground
        # (s5_kit.pit): a churned lip round a black throat lit from the bottom; the slabs stand as a crown outside
        # the lip and the keystone lies in pieces on it.
        S.pit(b, "Mouth", S.throat(S.CHAR, 2032, S.ORANGE, BURST_RIM, BURST_LIP, BURST_FLOOR, crust=0.62, strata=6.0),
              rim_r=BURST_RIM, rim_h=BURST_LIP, floor_r=BURST_FLOOR, outer_r=2.05)
        for i in range(9):
            a = rng.uniform(0, 2 * math.pi)
            r = rng.uniform(BURST_RIM * 1.0, BURST_RIM * 1.15) if i < 3 else rng.uniform(2.2, 2.6)
            size = rng.uniform(0.14, 0.26)
            S.slab(b, "Rubble", (math.cos(a) * r, math.sin(a) * r, size * 0.45 + (BURST_LIP * 0.8 if i < 3 else 0.0)),
                   (size, size * rng.uniform(0.6, 0.9), size * rng.uniform(0.45, 0.7)),
                   rz(rng.uniform(0, 360)) @ rx(rng.uniform(-25, 25)),
                   S.cracked(S.ASH, 2040 + i, S.ORANGE, amount=0.3, scale=6.0, width=0.06), 2040 + i,
                   planes=9, depth=0.3, segments=(14, 8))
    return b


def survey_stake():
    b = C.PartBuilder()
    metal = E.colony((0.2, 0.22, 0.26), 2101, rough=0.5, stripes=(0.09, (0.95, 0.78, 0.18)), dirt=0.3)
    b.tube("Post", [Vector((0, 0, -0.02)), Vector((0, 0, 0.3)), Vector((0, 0, 0.62))], [0.045, 0.04, 0.035], sides=8,
           samples=3, style=metal, cap=0.3)
    for i in range(3):
        a = math.radians(90 + i * 120)
        foot = Vector((math.cos(a) * 0.2, math.sin(a) * 0.2, 0.0))
        b.tube("Foot", [Vector((0, 0, 0.2)), foot * 0.6 + Vector((0, 0, 0.08)), foot], [0.022, 0.022, 0.028], sides=6,
               samples=3, style=E.colony((0.16, 0.17, 0.2), 2102 + i, rough=0.55, dirt=0.6), cap=0.5)
    b.ellipsoid("Cage", Vector((0, 0, 0.66)), (0.07, 0.07, 0.03), style=E.colony((0.14, 0.15, 0.18), 2106), segments=(14, 6))
    b.ellipsoid("Lamp", Vector((0, 0, 0.74)), (0.075, 0.075, 0.085), style=E.glowing(S.HAZARD, 1.0, fam=E.FAM_METAL),
                segments=(16, 10))
    return b


def rig_beacon():
    """A hazard beacon mast: tripod, pole, a caged lamp and two strobes on a crossbar."""
    b = C.PartBuilder()
    dark = (0.17, 0.18, 0.21)
    b.tube("Pole", [Vector((0, 0, 0.0)), Vector((0, 0, 0.8)), Vector((0, 0, 1.55))], [0.06, 0.05, 0.045], sides=8, samples=3,
           style=E.colony((0.24, 0.26, 0.3), 2201, rough=0.5, stripes=(0.16, (0.95, 0.78, 0.18)), dirt=0.3), cap=0.3)
    for i in range(3):
        a = math.radians(90 + i * 120)
        foot = Vector((math.cos(a) * 0.42, math.sin(a) * 0.42, 0.0))
        b.tube("Leg", [Vector((0, 0, 0.55)), foot * 0.55 + Vector((0, 0, 0.22)), foot], [0.03, 0.03, 0.04], sides=6,
               samples=3, style=E.colony(dark, 2202 + i, rough=0.55, dirt=0.6), cap=0.5)
    b.ellipsoid("Base", Vector((0, 0, 1.58)), (0.15, 0.15, 0.05), style=E.colony(dark, 2206), segments=(16, 6))
    b.ellipsoid("Lamp", Vector((0, 0, 1.72)), (0.13, 0.13, 0.14), style=E.glowing(S.HAZARD, 1.0, fam=E.FAM_METAL),
                segments=(18, 10))
    b.ellipsoid("Cap", Vector((0, 0, 1.87)), (0.1, 0.1, 0.03), style=E.colony(dark, 2207), segments=(14, 6))
    for i in range(4):
        a = math.radians(45 + i * 90)
        x, y = math.cos(a) * 0.14, math.sin(a) * 0.14
        b.tube("Cage", [Vector((x, y, 1.6)), Vector((x * 1.05, y * 1.05, 1.73)), Vector((x * 0.7, y * 0.7, 1.86))],
               [0.014, 0.014, 0.014], sides=5, samples=3, style=E.colony(dark, 2208 + i), cap=0.3)
    b.tube("Bar", [Vector((-0.34, 0, 1.18)), Vector((0, 0, 1.2)), Vector((0.34, 0, 1.18))], [0.028, 0.03, 0.028], sides=6,
           samples=3, style=E.colony(dark, 2212), cap=0.5)
    for sx in (-1, 1):
        b.ellipsoid("Strobe", Vector((0.34 * sx, 0, 1.25)), (0.06, 0.06, 0.07),
                    style=E.glowing((0.86, 0.92, 1.0), 1.0, fam=E.FAM_METAL), segments=(12, 8))
    return b


# ---------------------------------------------------------------------------------------------------------------
# Level 17: the lava crust over the sealed road
# ---------------------------------------------------------------------------------------------------------------

CRUST_ALONG, CRUST_ACROSS = 2.0, 2.4
# Plate centres (x along the road, y across) and half sizes, laid out as an irregular pavement of one tile.
CRUST_PLATES = [(-0.62, -0.78, 0.44, 0.42), (0.3, -0.84, 0.5, 0.36), (-0.2, -0.1, 0.5, 0.4), (0.66, -0.2, 0.36, 0.42),
                (-0.72, 0.42, 0.34, 0.4), (0.22, 0.6, 0.52, 0.38), (-0.3, 0.98, 0.42, 0.26), (0.72, 0.9, 0.3, 0.3)]


def lava_crust(broken):
    b = C.PartBuilder()
    rng = np.random.default_rng(1701)
    for i, (x, y, hx, hy) in enumerate(CRUST_PLATES):
        style = S.cracked(S.CHAR, 1710 + i, S.ORANGE, amount=0.3, scale=5.0, width=0.06, strata=5.0, rough=0.9)
        yaw = rng.uniform(-18, 18)
        if not broken:
            S.slab(b, "Plate", (x, y, 0.07 + 0.02 * rng.uniform(-1, 1)), (hx * 0.8, hy * 0.8, 0.075),
                   rz(yaw) @ rx(rng.uniform(-4, 4)) @ ry(rng.uniform(-4, 4)), style, 1710 + i, planes=12, depth=0.25,
                   squash=(0.9, 1.0))
        else:
            # Shoved to the kerbs: every plate leans on its outer edge, the inner edge thrown up.
            side = 1.0 if y >= 0 else -1.0
            tilt = rng.uniform(24, 58)
            rot = rz(yaw * 2) @ rx(-side * tilt)
            centre = Vector((x + rng.uniform(-0.12, 0.12), side * (CRUST_ACROSS / 2 + 0.05 + 0.25 * rng.uniform(0, 1)), 0.0))
            centre.z = 0.06 + hy * math.sin(math.radians(tilt)) * 0.8
            S.slab(b, "Plate", centre, (hx, hy, 0.085), rot, style, 1710 + i, planes=12, depth=0.25, squash=(0.9, 1.0))
    if not broken:
        # The crust itself: one skin over the road, split by a web of cracks (the light the waves turn up); the
        # plates above are its thicker rafts.
        b.ellipsoid("Skin", Vector((0, 0, 0.0)), (CRUST_ALONG / 2 + 0.04, CRUST_ACROSS / 2 + 0.03, 0.1),
                    style=S.cracked(S.CHAR, 1730, S.ORANGE, amount=0.62, scale=2.6, width=0.035, strata=5.0, rough=0.9),
                    segments=(40, 12), deform=E.boxy(1730, 0.14, 0))
    else:
        for side in (-1.0, 1.0):
            b.ellipsoid("Spill", Vector((0, side * (CRUST_ACROSS / 2 + 0.12), 0.0)), (CRUST_ALONG / 2 + 0.05, 0.3, 0.06),
                        style=S.molten(S.ORANGE, 1731, crust=0.6, scale=7.0), segments=(28, 8), deform=E.boxy(1731, 0.4, 0))
            for j in range(4):
                size = rng.uniform(0.07, 0.13)
                S.slab(b, "Chip", (rng.uniform(-0.9, 0.9), side * rng.uniform(0.85, 1.1), size * 0.4),
                       (size, size * 0.8, size * 0.5), rz(rng.uniform(0, 360)),
                       S.cracked(S.CHAR, 1740 + j, S.ORANGE, amount=0.3, scale=8.0), 1740 + j, planes=8, segments=(12, 6))
    return b


# ---------------------------------------------------------------------------------------------------------------
# Level 19: the span
# ---------------------------------------------------------------------------------------------------------------

SPAN_LEN, SPAN_WIDTH, SPAN_SLABS = 6.0, 2.4, 5
SPAN_STATES = ("Intact", "Cracking", "Collapsed")
AMBER = np.array((1.0, 0.63, 0.25))


def span(state):
    """A basalt slab bridge along x: five deck slabs on two arch ribs between two abutments. The deck top is the
    ground level (z = 0); everything else hangs in the ravine."""
    b = C.PartBuilder()
    rng = np.random.default_rng(1901)
    cracking, collapsed = state == "Cracking", state == "Collapsed"
    seg = SPAN_LEN / SPAN_SLABS
    for i in range(SPAN_SLABS):
        x = -SPAN_LEN / 2 + seg * (i + 0.5)
        u = 1 - abs(x) / (SPAN_LEN / 2)                       # 0 at the abutments, 1 mid-span
        side_x = 1.0 if x > 0 else -1.0
        z, pitch, roll, dx = -0.16, 0.0, 0.0, 0.0
        if cracking:
            z -= 0.3 * u * u + 0.03 * rng.uniform(0, 1)
            pitch = -side_x * 9.0 * u if abs(x) > 0.1 else 3.0
            roll = rng.uniform(-5, 5) * u
            dx = 0.07 * side_x * u
        if collapsed:
            if i == 2:
                continue
            if i in (1, 3):
                # What is left of the next slab: a broken half, dropped against the face of the abutment.
                z, pitch, dx = -0.95, -side_x * 74.0, side_x * 1.98 - x
                roll = 7.0 if i == 1 else -5.0
            else:
                z, pitch = -0.2, -side_x * 7.0
        deck = S.cracked(E.SLAB, 1910 + i, AMBER, amount=0.1 + (0.22 if cracking else 0.0), scale=2.6,
                         width=0.04 + (0.03 if cracking else 0.0), dust=0.5, top_only=True)
        hx = seg / 2 - (0.03 if not collapsed or i in (0, 4) else 0.2)
        S.slab(b, "Deck", (x + dx, 0.0, z), (hx, SPAN_WIDTH / 2, 0.17), ry(pitch) @ rx(roll), deck, 1910 + i,
               segments=(32, 14), deform=E.boxy(1910 + i, power=0.16, chips=0))
        # Kerb stones on both edges (a few knocked off as it fails).
        for side in (-1.0, 1.0):
            for k in range(2):
                gone = (cracking and rng.uniform() < 0.3 * (0.5 + u)) or (collapsed and i in (1, 3))
                jx = rng.uniform(-0.05, 0.05)
                if gone:
                    continue
                kx = x + dx + (k - 0.5) * seg * 0.5 + jx
                S.slab(b, "Kerb", (kx, side * (SPAN_WIDTH / 2 - 0.12), z + 0.25 - abs(pitch) * 0.004),
                       (0.22, 0.13, 0.11), ry(pitch) @ rz(rng.uniform(-8, 8)),
                       E.stone(E.KERB, 1930 + i * 4 + k, veins=0.25, glow=AMBER, dust=0.3), 1930 + i * 4 + k, planes=9,
                       segments=(12, 8))
    # Abutments and ribs.
    rock = E.stone(E.BASALT, 1950, veins=0.35, glow=AMBER, strata=9.0)
    for sx in (-1.0, 1.0):
        S.slab(b, "Abutment", (sx * (SPAN_LEN / 2 - 0.25), 0.0, -1.05), (0.55, SPAN_WIDTH / 2 + 0.15, 0.85), rz(0), rock,
               1951 + int(sx), segments=(24, 14), deform=E.boxy(1951 + int(sx), power=0.25, chips=8, chip_depth=0.16))
    for side in (-0.75, 0.75):
        pts = [Vector((x, side, zz)) for x, zz in ((-2.75, -1.5), (-1.7, -0.78), (0.0, -0.45), (1.7, -0.78), (2.75, -1.5))]
        radii = [0.24, 0.2, 0.17, 0.2, 0.24]
        if not (cracking or collapsed):
            b.tube("Rib", pts, radii, sides=8, samples=5, style=rock, cap=0.4)
            continue
        # Broken ribs: a stub from each abutment; when cracking one rib still meets, sagged.
        sag = Vector((0, 0, -0.28))
        if cracking and side > 0:
            b.tube("Rib", [pts[0], pts[1] + sag * 0.4, pts[2] + sag, pts[3] + sag * 0.4, pts[4]], radii, sides=8,
                   samples=5, style=rock, cap=0.4)
            continue
        reach = 0.75 if cracking else 0.45
        for a, c in ((pts[0], pts[1]), (pts[4], pts[3])):
            mid = a.lerp(c, reach) + sag * (0.3 if cracking else 0.9)
            b.tube("RibStub", [a, a.lerp(mid, 0.5), mid], [0.24, 0.2, 0.15], sides=8, samples=4, style=rock, cap=0.6)
    return b


# ---------------------------------------------------------------------------------------------------------------
# Landmarks: frozen fall (12), lava fall (18)
# ---------------------------------------------------------------------------------------------------------------

def fall_frame(b, pal, seed, width, height, glow, lip_y=0.55):
    """The rock both falls hang in: two flanking buttresses, a back wall and an overhanging lip, open towards -y."""
    for sx in (-1.0, 1.0):
        S.slab(b, "Flank", (sx * (width / 2 + 0.25), 0.55, height * 0.46), (0.55, 0.75, height * 0.52), rz(sx * 12),
               E.stone(pal, seed + int(sx), veins=0.25, glow=glow, strata=7.0), seed + int(sx) + 5, planes=11, depth=0.45,
               squash=(1.0, 1.0), segments=(24, 16))
        S.slab(b, "Foot", (sx * (width / 2 + 0.75), -0.25, 0.3), (0.5, 0.45, 0.42), rz(sx * 30),
               E.stone(pal, seed + int(sx) + 20, veins=0.25, glow=glow, strata=7.0), seed + int(sx) + 25, planes=10,
               depth=0.4, segments=(18, 12))
    S.slab(b, "Back", (0.0, 1.0, height * 0.45), (width / 2 + 0.3, 0.5, height * 0.5), rz(0),
           E.stone(pal, seed + 2, veins=0.2, glow=glow, strata=7.0), seed + 7, planes=18, depth=0.2, squash=(1.0, 1.0),
           segments=(28, 16))
    S.slab(b, "Lip", (0.0, lip_y, height - 0.1), (width / 2 + 0.2, 0.55, 0.3), rx(-8),
           E.stone(pal, seed + 3, veins=0.2, glow=glow, strata=7.0, dust=0.3), seed + 9, planes=14, depth=0.22,
           segments=(28, 12))


def frozen_fall():
    """Third session: the first curtain was nine smooth tubes and read as pipes. Now it is ice the way a fall
    freezes: a faceted back sheet, three shelves of lumpy cascade that step forward as they come down, each with
    its own ragged fringe of icicles, one bay sheared off (blue inside, its blocks at the foot)."""
    b = C.PartBuilder()
    rng = np.random.default_rng(1201)
    width, height = 3.0, 3.1
    fall_frame(b, S.PASS, 1210, width, height, S.ICE)
    # The sheet behind everything: what shows where a bay has broken away.
    S.slab(b, "Sheet", (0.0, 0.42, height * 0.47), (width / 2 + 0.05, 0.3, height * 0.5), rz(0),
           S.glacier(1215, glow=0.9, tone=0.8), 1215, planes=30, depth=0.3, squash=(1.0, 1.0), segments=(36, 24))
    # Shelves (z of the shelf top, how far it stands out, lobe height); the sheared bay is skipped on the middle one.
    tiers = ((height - 0.35, 0.12, 0.7), (height * 0.64, -0.2, 0.72), (height * 0.37, -0.5, 0.62))
    for t, (z, y, drop) in enumerate(tiers):
        # The shelf the drapes hang from (the rock lip for the top one), broken off over the sheared bay.
        for sx0, sx1 in (() if t == 0 else ((-1.5, 0.4), (1.1, 1.5)) if t == 1 else ((-1.5, 1.5),)):
            S.slab(b, "Shelf", ((sx0 + sx1) / 2, y + 0.1, z + 0.02), ((sx1 - sx0) / 2 + 0.08, 0.42, 0.15),
                   rz(rng.uniform(-4, 4)), S.glacier(1216 + t, glow=0.3), 1216 + t + int(sx0 * 10), planes=22, depth=0.2,
                   squash=(0.8, 1.0), segments=(28, 12))
        x = -width / 2 + 0.1
        k = 0
        while x < width / 2 - 0.05:
            w = rng.uniform(0.17, 0.4)
            cx = x + w
            x += w * rng.uniform(0.95, 1.35)
            k += 1
            if t == 1 and 0.35 < cx < 1.15:
                continue
            h = drop * rng.uniform(0.65, 1.3)
            cy = y + rng.uniform(-0.1, 0.1)
            cz = z - h * 0.35 + rng.uniform(-0.06, 0.06)
            S.slab(b, "Lobe", (cx, cy, cz), (w * rng.uniform(1.0, 1.25), rng.uniform(0.24, 0.36), h),
                   rz(rng.uniform(-14, 14)) @ rx(rng.uniform(-8, 4)) @ ry(rng.uniform(-6, 6)),
                   S.glacier(1220 + t * 20 + k, glow=0.6), 1220 + t * 20 + k, segments=(22, 16),
                   deform=S.draped(int(rng.integers(20, 30)), 1220 + t * 20 + k, 0.1, rng.uniform(0.08, 0.3)))
            # The fringe under the lobe: a ragged row, lengths all different, some broken short.
            for j in range(int(rng.integers(0, 3))):
                ix = cx + rng.uniform(-w, w) * 0.8
                length = rng.uniform(0.25, 0.95) * (0.45 if rng.uniform() < 0.3 else 1.0)
                b.shard("Icicle", Vector((ix, cy - rng.uniform(0.05, 0.2), cz - h * rng.uniform(0.3, 0.8))),
                        Vector((0.1 * rng.uniform(-1, 1), 0.06 * rng.uniform(-1, 1), -1.0)), rng.uniform(0.06, 0.12),
                        length, sides=5, twist=rng.uniform(-0.6, 0.6), flute=0.25,
                        style=S.icefall(1300 + t * 30 + k * 3 + j, glow=0.5, streak=12.0))
    # The fracture face of the sheared bay and what fell out of it.
    S.slab(b, "Scar", (0.75, 0.1, height * 0.5), (0.42, 0.2, 0.5), rz(8) @ rx(6), S.glacier(1290, glow=1.0, tone=0.62),
           1290, planes=7, depth=0.5, squash=(1.0, 1.0), deform=E.boxy(1290, 0.3, 6, 0.3), segments=(18, 12))
    for i, (x, y, size, tilt) in enumerate(((0.95, -1.15, 0.3, 28), (0.5, -1.45, 0.22, -40), (1.45, -1.3, 0.2, 55),
                                            (1.15, -1.7, 0.14, 15), (-1.3, -1.25, 0.17, -25))):
        S.slab(b, "Block", (x, y, size * 0.55), (size, size * 0.75, size * 0.6), rz(tilt) @ rx(tilt * 0.6) @ ry(18),
               S.glacier(1280 + i, glow=0.6), 1280 + i, deform=E.boxy(1280 + i, 0.3, 7, 0.3), segments=(16, 10))
    # The frozen splash at the foot, built up in two uneven steps, and the shards thrown up round it.
    S.slab(b, "Splash", (-0.15, -0.72, 0.18), (width / 2 + 0.15, 0.8, 0.34), rz(4), S.glacier(1240, glow=0.3, layers=40.0),
           1240, planes=22, depth=0.25, squash=(0.6, 1.0), segments=(30, 12))
    S.slab(b, "Splash", (-0.55, -0.45, 0.42), (0.75, 0.5, 0.3), rz(-12), S.glacier(1241, glow=0.3, layers=40.0), 1241,
           planes=14, depth=0.3, squash=(0.6, 1.0), segments=(22, 10))
    for i in range(7):
        x = rng.uniform(-width / 2, width / 2)
        y = rng.uniform(-1.4, -0.8)
        d = Vector((x * 0.25, y + 0.5, 1.0))
        b.shard("Shard", Vector((x, y, 0.1)), d, rng.uniform(0.08, 0.13), rng.uniform(0.35, 0.7), sides=6, twist=0.5,
                flute=0.25, style=S.icefall(1250 + i, glow=0.6, streak=14.0))
    return b


def lava_fall():
    b = C.PartBuilder()
    rng = np.random.default_rng(1801)
    width, height = 3.0, 3.2
    fall_frame(b, S.CHAR, 1810, width, height, S.ORANGE)
    # Three streams over the lip, the middle one heavy; they join in a basin walled with cooled rock.
    for i, (x, r) in enumerate(((-0.85, 0.16), (0.05, 0.3), (0.95, 0.13))):
        top = Vector((x, 0.45, height + 0.12))
        over = Vector((x * 1.02, -0.02, height - 0.15))
        mid = Vector((x * 1.05 + 0.05 * rng.uniform(-1, 1), -0.22, height * 0.5))
        foot = Vector((x * 1.08, -0.35, 0.05))
        b.tube("Stream", [top, over, mid, foot], [r * 0.9, r, r * 0.7, r * 1.7], sides=10, samples=6, flatten=0.5,
               style=S.lavaflow(1820 + i, color=(1.0, 0.72, 0.26), cool=(1.0, 0.3, 0.05), crust=0.36 + 0.12 * (i != 1),
                                streak=5.0), cap=0.6)
    b.ellipsoid("Pool", Vector((0.0, -0.95, 0.03)), (width / 2 + 0.1, 0.95, 0.12),
                style=S.molten((1.0, 0.62, 0.2), 1830, crust=0.36, crust_col=(0.1, 0.03, 0.02), scale=3.0),
                segments=(36, 10))
    for i in range(7):
        a = math.pi + math.pi * (i + 0.5 + 0.3 * rng.uniform(-1, 1)) / 7
        c = Vector((math.cos(a) * (width / 2 + 0.25), -0.95 + math.sin(a) * 1.05, 0.14))
        size = rng.uniform(0.28, 0.55)
        S.slab(b, "Wall", c, (size, size * 0.8, size * rng.uniform(0.6, 0.95)), rz(rng.uniform(0, 360)),
               S.cracked(S.CHAR, 1840 + i, S.ORANGE, amount=0.3, scale=5.0, width=0.06), 1840 + i, planes=10, depth=0.3,
               segments=(14, 8))
    return b


# ---------------------------------------------------------------------------------------------------------------
# Registry
# ---------------------------------------------------------------------------------------------------------------

def rock_entry(state):
    o = ROCK_STATES[state]
    return dict(fn=lambda: surface_rock(o), tris=1500 if o < 0.9 else 2300, voxel=0.016, sharp=32,
                span=4.2, ground=(0.02, 0.02, 0.024), target_z=0.3,
                extra={"level": "C1_20", "role": f"Gravemaw surfacing spot, state {state}",
                       "footprint_radius_m": round(ROCK_HINGE + 0.25 * o + 0.1, 2),
                       "states": "Dormant (from wave 1) -> Telegraph (SurfaceAnnounced) -> Burst (after it surfaced); "
                                 "same pivot and yaw for all three",
                       "emission": "orange (1, 0.42, 0.1) baked; strength ~1 dormant, pulse 2-5 in the telegraph, "
                                   "~1.5 cooling to 0.5 after the burst"})


ASSETS = {f"SurfaceRock_{s}": rock_entry(s) for s in ROCK_STATES}
ASSETS["SurveyStake"] = dict(fn=survey_stake, tris=320, voxel=0.006, sharp=None, tex=256, families=("ceramic", "weave", "metal"),
                             family_set=E.SUIT_SET, span=0.9, ground=(0.02, 0.02, 0.024), target_z=0.35, game_scale=1.0,
                             extra={"level": "C1_20", "role": "colony hazard stake marking a surfacing spot (optional; "
                                                              "three round a SurfaceRock at radius 2.1)",
                                    "emission": "hazard yellow lamp; blink in Unity"})

COLONY = dict(families=("ceramic", "weave", "metal"), family_set=E.SUIT_SET)
ASSETS["RigBeacon"] = dict(fn=rig_beacon, tris=700, voxel=0.007, tex=256, span=1.8, target_z=0.9, **COLONY,
                           ground=(0.02, 0.02, 0.024),
                           extra={"level": "C1_20", "role": "hazard beacon mast for the colony rig (three or four "
                                                            "round the enlarged Cutscene_Drill)",
                                  "emission": "yellow lamp and two white strobes in one map: pulse the whole emission "
                                              "at 1 Hz, or add a Unity point light per beacon",
                                  "height_m": 1.9})
for _broken in (False, True):
    _n = "LavaCrust_Broken" if _broken else "LavaCrust_Sealed"
    ASSETS[_n] = dict(fn=(lambda broken=_broken: lava_crust(broken)), tris=1300 if _broken else 1100, voxel=0.011,
                      sharp=32, span=3.2, target_z=0.1, ground=(0.03, 0.025, 0.025),
                      extra={"level": "C1_17", "role": "RouteSchedule view of the sealed road: " + (
                          "after it opens (plates shoved to both kerbs, the road between y = -1.0 and 1.0 clear)"
                          if _broken else "sealed (wave 1 to the opening)"),
                             "tile_along_m": CRUST_ALONG, "tile_across_m": CRUST_ACROSS,
                             "placement": "one per 2 units of road, x along the road, pivot on the road centre line; "
                                          "alternate yaw 0 / 180; made for a 2-cell road, scale across for others",
                             "emission": "orange; sealed: raise the strength each wave (0.6 -> 4), flash on opening; "
                                         "broken: 2 cooling to 0.6"})
for _st in SPAN_STATES:
    ASSETS[f"Span_{_st}"] = dict(fn=(lambda st=_st: span(st)), tris=2200 if _st != "Collapsed" else 1900, voxel=0.018,
                                 sharp=32, snap=False, span=6.6, target_z=-0.3, ground=(0.13, 0.1, 0.16), elevation=24,
                                 pit=5.4,
                                 extra={"level": "C1_19", "role": f"the north span, state {_st}",
                                        "length_m": SPAN_LEN, "width_m": SPAN_WIDTH,
                                        "placement": "x along the road, pivot mid-span on the deck top (z = 0 is the "
                                                     "ground); abutments and ribs hang to z = -1.9 in the ravine",
                                        "states": "Intact -> Cracking (wave 11, groans) -> Collapsed (wave 14)"})
ASSETS["FrozenFall"] = dict(fn=frozen_fall, tris=3000, voxel=0.018, sharp=None, span=4.6, target_z=1.4, elevation=18,
                            azimuths=(-30, 20, 60, 0), ground=(0.2, 0.22, 0.26),
                            extra={"level": "C1_12", "role": "landmark on the north pass wall (look variety D12)",
                                   "placement": "back (+y in Blender) against the wall, open side towards the camera; "
                                                "about 3.6 wide, 3.4 high, 2.4 deep",
                                   "emission": "cold blue-white deep in the flutes, strength ~1.5"})
ASSETS["LavaFall"] = dict(fn=lava_fall, tris=2600, voxel=0.02, sharp=None, span=4.6, target_z=1.4, elevation=18,
                          azimuths=(-30, 20, 60, 0), ground=(0.05, 0.02, 0.02),
                          extra={"level": "C1_18", "role": "landmark at the head of the Stair (look variety D12)",
                                 "placement": "back (+y in Blender) against the rock, the basin towards the camera; "
                                              "about 3.6 wide, 3.4 high, 3 deep",
                                 "emission": "yellow-hot streams and basin, strength 3-4 with a slow flicker; add a "
                                             "warm point light and rising embers in Unity"})


def build_one(name, spec):
    asset = E.build(name, spec["fn"](), spec["tris"], voxel=spec.get("voxel", 0.012), smoothing=spec.get("smoothing", 1),
                    sharp=spec.get("sharp"), families=spec.get("families", ("rock", "crystal")), emission=2.5,
                    tex=spec.get("tex", 512), family_set=spec.get("family_set"), ao=spec.get("ao", 0.3))
    if spec.get("snap", True):
        E.ground_snap(asset.low)
    S.finish(asset, dict(spec.get("extra", {}), script="build_s5_props.py"))
    return asset


def main():
    C.reset_scene()
    E.use_env_exports()
    args = C.cli_args()
    only = args.get("only")
    names = [n for n in ASSETS if not only or n in only.split(",")]
    built = {}
    if args.get("renderonly"):
        # Looks at what is on disk (the exported FBX and maps), without rebuilding.
        for name in names:
            objs = [o for o in E.textured_import(os.path.join(E.ENV, name), name, 2.5) if o.type == "MESH"]
            built[name] = objs
    else:
        for name in names:
            built[name] = [build_one(name, ASSETS[name]).low]
        C.save_blend("S5_Props_" + (only.replace(",", "_")[:40] if only else "All"))
    if args.get("norender"):
        return
    lows = [o for objs in built.values() for o in objs]
    sheets = []
    for name, objs in built.items():
        spec = ASSETS[name]
        turn, game = S.sheet(name, objs, OUT, spec["span"], ground=spec.get("ground", (0.035, 0.035, 0.045)),
                             target_z=spec.get("target_z", 0.2), others=lows, game_scale=spec.get("game_scale", 1.0),
                             elevation=spec.get("elevation", 30), blocks=spec.get("blocks", True),
                             azimuths=spec.get("azimuths", (-30, 60, 150, 240)), pit=spec.get("pit", 0.0))
        sheets += [turn, game]
    if len(sheets) > 2:
        C.contact_sheet(sheets[1::2], os.path.join(OUT, "sheet_" + names[0].split("_")[0].lower() + "_game.png"), 3, 640)


main()
