"""rBLD batch 1: the landmarks of Crystal Plains levels that had none (1-7, 9, 10, 17). Exported as C1 kit pieces
(Exports/Env/<Name>/, no prefix), 5 to 6.5 units across at scale 1, pivot on the ground, front on -y.

Run: blender --background --factory-startup --python build_c1_marks.py -- [--only Landmark_X] [--norender]"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import rb  # noqa: E402
from rb import C, E, K, S, G, Vector, Z, np, polar, rx, ry, rz, mound, rock, rubble, blade, shard_style  # noqa: E402,F401


def pal(top, side, bottom, seam):
    return K.pal(top, side, bottom, seam)


GREY = pal((0.42, 0.43, 0.5), (0.2, 0.21, 0.27), (0.05, 0.05, 0.07), (0.03, 0.03, 0.045))
GLASSY = pal((0.16, 0.15, 0.2), (0.08, 0.075, 0.1), (0.02, 0.02, 0.03), (0.01, 0.01, 0.015))
WET = pal((0.24, 0.32, 0.33), (0.12, 0.17, 0.18), (0.03, 0.05, 0.05), (0.02, 0.03, 0.03))
DUSK = pal((0.5, 0.45, 0.5), (0.26, 0.22, 0.27), (0.06, 0.05, 0.07), (0.04, 0.03, 0.05))
FAULT = pal((0.46, 0.42, 0.4), (0.23, 0.2, 0.2), (0.05, 0.045, 0.045), (0.03, 0.025, 0.025))
CRUST = pal((0.22, 0.22, 0.3), (0.12, 0.12, 0.17), (0.03, 0.03, 0.05), (0.02, 0.02, 0.03))
ROSE = pal((0.62, 0.42, 0.42), (0.4, 0.25, 0.27), (0.09, 0.05, 0.06), (0.07, 0.035, 0.045))
STORM = pal((0.3, 0.3, 0.46), (0.14, 0.14, 0.26), (0.03, 0.03, 0.07), (0.02, 0.02, 0.05))
SLATE = pal((0.36, 0.38, 0.44), (0.16, 0.17, 0.21), (0.04, 0.04, 0.05), (0.02, 0.02, 0.03))
BASALT = pal((0.17, 0.14, 0.15), (0.09, 0.075, 0.08), (0.025, 0.02, 0.02), (0.015, 0.01, 0.01))

PINK = np.array((1.0, 0.45, 0.8))
AMBER = np.array((1.0, 0.62, 0.22))
TEAL = np.array((0.3, 1.0, 0.85))
YELLOW = np.array((1.0, 0.9, 0.4))
MOLTEN = np.array((1.0, 0.5, 0.12))


def stone(p, seed, **kw):
    return K.rock(p, seed, **kw)


# ------------------------------------------------------------------------------------------- 01 Landing Site

def burn_scar():
    """The colony's landing burn: fused glass floor, blast-lifted slabs leaning out, the first survey mast bent over,
    pink crystal already growing back through the rim."""
    b = C.PartBuilder()
    rng = np.random.default_rng(1001)
    b.ellipsoid("Floor", Vector((0, 0, -0.08)), (2.3, 2.0, 0.2), style=S.cracked(GLASSY, 1002, rb.Y.GLOW_PINK * 0.7, amount=0.25, scale=2.2, width=0.03),
                segments=(40, 12), deform=C.chiselled(26, 1002, 0.12, squash=(0.5, 1.0)))
    for k in range(15):
        a = k * 24 + rng.uniform(-7, 7)
        d = polar(a)
        h = rng.uniform(0.35, 0.8) * (1.4 if 200 < a < 320 else 1.0)
        S.slab(b, "Lip", (d.x * 2.15, d.y * 1.9, h * 0.35), (0.5, 0.2, h), rz(a + 90) @ rx(-rng.uniform(25, 45)),
               stone(GREY, 1010 + k, crack=0.8, dust=0.3, frost=0.0), 1010 + k, planes=10, depth=0.3, segments=(14, 10))
    # The mast: a lattice post the blast bent, a dish torn half off, its lamp still lit.
    steel = E.colony((0.62, 0.64, 0.68), 1030, rough=0.55, dirt=0.6, top=(0.8, 0.82, 0.86))
    hazard = E.colony((0.92, 0.74, 0.16), 1031, stripes=(0.22, (0.12, 0.12, 0.14)), dirt=0.5)
    pts = [Vector((0.55, 0.45, -0.05)), Vector((0.65, 0.5, 1.2)), Vector((0.95, 0.55, 2.3)), Vector((1.6, 0.6, 3.0))]
    b.tube("Mast", pts, [0.2, 0.17, 0.14, 0.11], sides=7, samples=6, style=steel)
    for k, t in enumerate((0.2, 0.45, 0.7)):
        c = pts[0].lerp(pts[2], t)
        b.tube("Rung", [c + Vector((-0.28, 0, 0)), c + Vector((0.28, 0.02, 0.1))], [0.035, 0.035], sides=5, samples=2, style=steel)
    b.tube("Stay", [Vector((-0.4, -0.3, 0.0)), Vector((0.7, 0.5, 1.6))], [0.025, 0.02], sides=5, samples=2, style=steel)
    S.slab(b, "Foot", (0.55, 0.45, 0.12), (0.4, 0.4, 0.18), rz(12), hazard, 1032, segments=(16, 8), deform=E.boxy(1032, 0.25, 4, 0.12))
    b.ellipsoid("Dish", Vector((1.75, 0.55, 2.95)), (0.55, 0.55, 0.12), ry(70) @ rz(20), style=steel, segments=(20, 8),
                deform=lambda v: Vector((v.x, v.y, v.z * 0.4 + 0.5 * (v.x * v.x + v.y * v.y))))
    b.ellipsoid("Lamp", Vector((1.58, 0.6, 3.12)), (0.09, 0.09, 0.09), style=E.glowing(E.COLONY_GLOW, 1.0, fam=E.FAM_METAL), segments=(12, 8))
    # Crysium taking the rim back: clusters breaking out of the lifted slabs on the far side.
    for k, (a, n, size) in enumerate(((150, 6, 1.4), (205, 5, 1.1), (40, 4, 0.9), (265, 5, 1.2), (330, 3, 0.8))):
        d = polar(a)
        base = Vector((d.x * 2.0, d.y * 1.75, 0.05))
        for j in range(n):
            lean = (d * 0.6 + polar(rng.uniform(0, 360), 0.4) + Z).normalized()
            b.shard("Crystal", base + polar(rng.uniform(0, 360), 0.2), lean, 0.09 * size * rng.uniform(0.8, 1.3),
                    size * rng.uniform(0.6, 1.4), sides=6, twist=1.5, flute=0.45, style=shard_style("pink", 1.0, 1040 + 10 * k + j))
    rubble(b, rng, 10, 0.6, 1.7, stone(GLASSY, 1090, crack=0.4), 1090)
    return b


# ------------------------------------------------------------------------------------------- 02 Glass Meadows

def glass_reeds():
    """A stand of giant glass-blade reeds on a wet hummock: flat teal blades, some snapped and leaning, light in the pith."""
    b = C.PartBuilder()
    rng = np.random.default_rng(2001)
    mound(b, (2.2, 1.6, 0.42), stone(WET, 2002, wet=(0.0, 0.18), moss=((0.12, 0.3, 0.26), 0.5), crack=0.5), 2002)
    for k in range(6):
        rock(b, "Hummock", (rng.uniform(-1.6, 1.6), rng.uniform(-1.1, 1.1), 0.1), (0.4, 0.3, 0.3), stone(WET, 2010 + k, wet=(0.0, 0.2)), 2010 + k)
    spots = [(-0.9, 0.3, 4.2), (-0.3, 0.55, 3.6), (0.35, 0.25, 4.6), (0.9, 0.6, 3.2), (1.4, 0.1, 2.4), (-1.5, -0.1, 2.6),
             (0.05, -0.35, 2.9), (-0.7, -0.5, 1.9), (0.8, -0.45, 2.1), (1.7, -0.6, 1.4), (-1.8, 0.6, 1.7)]
    for k, (x, y, h) in enumerate(spots):
        yaw = rng.uniform(0, 360)
        lean = polar(yaw, rng.uniform(0.05, 0.22)) + Z
        broken = k in (2, 6)
        if broken:
            h *= 0.6
        blade(b, "Reed", (x, y, -0.08), lean, rng.uniform(0.16, 0.24), h, 2100 + k, shard_style("teal", 0.9, 2100 + k),
              flat=rng.uniform(0.22, 0.35), bend=polar(yaw, h * 0.18) * 1.0, tip="broken" if broken else "point")
    # The snapped tops lie in the shallows.
    for k, (x, y, a) in enumerate(((1.2, -1.1, 20), (-1.2, -1.0, 160))):
        blade(b, "Fallen", (x, y, 0.08), polar(a) + Z * 0.12, 0.13, 1.4, 2200 + k, shard_style("teal", 0.6, 2200 + k), flat=0.3)
    return b


# ------------------------------------------------------------------------------------------- 03 Shard Ridge

def shard_crest():
    """One huge lilac blade thrust diagonally out of a split ridge rock, snapped near the top, splinters fanned below."""
    b = C.PartBuilder()
    rng = np.random.default_rng(3001)
    rstyle = S.sandstone(DUSK, 3002, pale=(0.62, 0.55, 0.6), layers=9.0)
    mound(b, (2.6, 1.4, 0.45), rstyle, 3002)
    for k, (x, y, r, h, yaw) in enumerate(((-1.4, 0.2, 0.9, 1.4, 20), (-0.6, 0.5, 0.8, 1.9, -10), (0.9, 0.55, 0.75, 1.3, 35), (1.7, 0.1, 0.6, 0.8, 0))):
        rock(b, "Ridge", (x, y, h * 0.4), (r, r * 0.7, h * 0.6), rstyle, 3010 + k, rot=rz(yaw) @ ry(rng.uniform(-12, 12)), planes=13)
    blade(b, "Crest", (-0.3, 0.3, 0.2), (0.75, -0.15, 0.85), 0.62, 5.0, 3020, shard_style("lilac", 1.0, 3020), flat=0.55, tip="broken")
    blade(b, "Crest2", (0.2, 0.55, 0.3), (0.35, 0.2, 1.0), 0.34, 2.8, 3021, shard_style("lilac", 0.9, 3021), flat=0.6)
    blade(b, "Crest3", (-1.0, 0.45, 0.4), (-0.6, 0.1, 0.9), 0.26, 2.0, 3022, shard_style("lilac", 0.9, 3022), flat=0.5, tip="broken")
    # The snapped top lies on the slope towards the camera.
    blade(b, "Top", (1.4, -0.75, 0.12), (1.0, -0.35, 0.15), 0.34, 1.6, 3023, shard_style("lilac", 0.8, 3023), flat=0.55)
    for k in range(9):
        a = rng.uniform(-150, -20)
        d = polar(a, rng.uniform(0.9, 2.0))
        blade(b, "Splinter", (d.x, d.y, 0.05), (d.x * 0.5, d.y * 0.5, 1.0), rng.uniform(0.05, 0.1), rng.uniform(0.25, 0.6), 3030 + k,
              shard_style("lilac", 0.8, 3030 + k), flat=0.6)
    rubble(b, rng, 8, 1.2, 2.3, rstyle, 3060)
    return b


# ------------------------------------------------------------------------------------------- 04 Fault Line

def fault_step():
    """The ground torn along the fault: the far side heaved up into a tilted block with a raw, layered face towards
    the near side, amber light in the crack at its foot, the broken edge spilled as rubble."""
    b = C.PartBuilder()
    rng = np.random.default_rng(4001)
    low = S.cracked(FAULT, 4002, AMBER, amount=0.15, scale=2.4, width=0.035, dust=0.3, top_only=True)
    face = K.rock(FAULT, 4003, strata=14.0, crack=0.8, dust=0.5, depth_glow=(0.5, -0.1, AMBER, 0.5))
    S.slab(b, "Low", (0, -0.9, -0.08), (2.8, 1.2, 0.2), rz(3), low, 4002, planes=16, depth=0.15, squash=(0.5, 1.0), segments=(32, 10))
    # The heaved block: a thick cut slab, back edge under the ground, front edge 1.4 up; a second, smaller block broke off.
    S.slab(b, "Block", (0.1, 1.0, 0.3), (2.4, 1.2, 0.7), rz(-4) @ rx(-34), face, 4004, segments=(28, 16), deform=E.boxy(4004, 0.2, 9, 0.22))
    S.slab(b, "Block2", (-2.25, 0.7, 0.2), (0.85, 0.95, 0.55), rz(16) @ rx(-30) @ ry(8), face, 4005, segments=(18, 12), deform=E.boxy(4005, 0.35, 7, 0.25))
    S.slab(b, "Block3", (2.35, 0.75, 0.15), (0.75, 0.85, 0.5), rz(-14) @ rx(-16) @ ry(-10), face, 4006, segments=(18, 12), deform=E.boxy(4006, 0.35, 7, 0.25))
    # The crack at the foot of the face: molten amber, mostly hidden.
    b.tube("Fault", [Vector((-2.8, -0.02, -0.04)), Vector((-1.2, -0.12, 0.0)), Vector((0.0, -0.06, 0.0)), Vector((1.2, -0.12, 0.0)), Vector((2.8, -0.02, -0.04))],
           [0.06, 0.15, 0.17, 0.15, 0.05], sides=8, samples=5, style=K.glow_seam(AMBER, 0.9, body=AMBER * 0.5), flatten=0.45)
    # Blades of bedrock squeezed up along the crack, leaning away from the heave: the fault's teeth.
    for k in range(9):
        x = -2.4 + k * 0.6 + rng.uniform(-0.12, 0.12)
        h = rng.uniform(0.6, 1.5) * (1.3 if k in (3, 4, 6) else 1.0)
        S.slab(b, "Tooth", (x, -0.2, h * 0.45), (0.2, 0.12, h * 0.6), rz(rng.uniform(-15, 15)) @ rx(rng.uniform(10, 25)) @ ry(rng.uniform(-12, 12)),
               face, 4040 + k, planes=9, depth=0.3, segments=(12, 12))
    for k in range(16):
        x = rng.uniform(-2.6, 2.6)
        sz = rng.uniform(0.12, 0.36)
        rock(b, "Spill", (x, rng.uniform(-0.65, -0.2), sz * 0.35), (sz, sz * 0.8, sz * 0.7), face, 4010 + k, planes=9, segments=(12, 8))
    return b


# ------------------------------------------------------------------------------------------- 05 Quartz Flats

def half_shell(b, name, centre, radius, thick, a0, a1, rot, style, seed, el0=-10.0, el1=85.0):
    rng = np.random.default_rng(seed)
    ph = rng.uniform(0, 6.28, 3)

    def surf(u, v, r):
        a = math.radians(a0 + (a1 - a0) * u)
        el = math.radians(el0 + (el1 - el0) * v)
        k = 1 + 0.08 * math.sin(5 * a + ph[0]) + 0.06 * math.sin(9 * el + ph[1])
        rr = r * k
        return Vector(centre) + rot @ Vector((math.cos(a) * math.cos(el) * rr, math.sin(a) * math.cos(el) * rr, math.sin(el) * rr * 0.85))
    b.slab(name, lambda u, v: surf(u, v, radius), lambda u, v: surf(u, v, radius - thick), 24, 12, style=style)
    return surf


def geode():
    """A geode the size of a hut, split and fallen open: dark crust outside, a lining of pale quartz teeth inside."""
    b = C.PartBuilder()
    rng = np.random.default_rng(5001)
    crust = stone(CRUST, 5002, crack=0.7, dust=0.4, strata=12.0)
    mound(b, (2.4, 1.8, 0.3), stone(CRUST, 5003, crack=0.5, dust=0.5), 5003)
    halves = (((0.0, 0.55, 0.0), 0, 180, rz(0) @ rx(-14), -10.0, 85.0, (0.0, 0.1, 0.7)),
              ((0.0, -0.35, 0.95), 180, 360, rz(0) @ rx(28), -88.0, 8.0, (0.0, -0.1, 1.3)))
    for k, (c, a0, a1, rot, el0, el1, aim) in enumerate(halves):
        surf = half_shell(b, "Crust", c, 1.4, 0.3, a0, a1, rot, crust, 5010 + k, el0, el1)
        # Quartz teeth on the inner face, pointing into the hollow.
        for j in range(34):
            u, v = rng.uniform(0.06, 0.94), rng.uniform(0.05, 0.9)
            p = surf(u, v, 1.13)
            inward = (Vector(aim) - p).normalized()
            b.shard("Tooth", p - inward * 0.08, inward + polar(rng.uniform(0, 360), 0.3), rng.uniform(0.09, 0.17), rng.uniform(0.35, 0.75),
                    sides=6, twist=0.6, flute=0.2, style=shard_style("quartz", 1.2, 5100 + 40 * k + j))
    # A cluster still standing on the floor between the halves.
    for j in range(6):
        b.shard("Core", Vector((rng.uniform(-0.9, 0.9), rng.uniform(0.1, 0.35), 0.1)), polar(rng.uniform(0, 360), 0.35) + Z,
                rng.uniform(0.1, 0.18), rng.uniform(0.6, 1.2), sides=6, twist=0.8, flute=0.25, style=shard_style("quartz", 1.1, 5200 + j))
    rubble(b, rng, 9, 1.6, 2.4, crust, 5300)
    return b


# ------------------------------------------------------------------------------------------- 06 Crysium Vein

def vein_knot():
    """A rib of bedrock burst apart on a knot of cyan Crysium; the colony has bolted a clamp and a cable to it."""
    b = C.PartBuilder()
    rng = np.random.default_rng(6001)
    rst = stone(GREY, 6002, veins=0.5, glow=rb.Y.PALETTES["cyan"][1][0], crack=0.7, dust=0.3)
    mound(b, (2.5, 1.6, 0.35), rst, 6002)
    for k, (x, lean) in enumerate(((-1.15, 22), (1.15, -22))):
        rock(b, "Rib", (x, 0.25, 1.0), (0.85, 0.75, 1.45), rst, 6010 + k, rot=rz(8 * k) @ ry(lean), planes=14)
        rock(b, "RibFoot", (x * 1.35, 0.1, 0.3), (0.6, 0.6, 0.45), rst, 6015 + k, planes=10)
    for j in range(11):
        d = (polar(rng.uniform(0, 360), 0.9) + Z * rng.uniform(0.3, 1.2)).normalized()
        b.shard("Knot", Vector((0, 0.25, 0.9)) + d * 0.15, d, rng.uniform(0.16, 0.28), rng.uniform(0.9, 1.8), sides=6, twist=1.6,
                flute=0.5, style=shard_style("cyan", 1.1, 6100 + j))
    b.ellipsoid("Heart", Vector((0, 0.25, 0.95)), (0.42, 0.4, 0.55), style=K.glow_seam(rb.Y.PALETTES["cyan"][1][0], 0.9, body=np.array((0.12, 0.4, 0.55))), segments=(16, 12),
                deform=C.chiselled(10, 6150, 0.3))
    steel = E.colony((0.3, 0.32, 0.36), 6200, rough=0.5, dirt=0.5)
    yellow = E.colony((0.78, 0.62, 0.16), 6201, stripes=(0.7, (0.12, 0.12, 0.14)), dirt=0.6)
    S.slab(b, "Clamp", (0.0, -0.25, 1.7), (0.7, 0.16, 0.13), rz(0), yellow, 6202, segments=(16, 8), deform=E.boxy(6202, 0.25, 4, 0.1))
    for x in (-0.55, 0.55):
        b.tube("Jaw", [Vector((x, -0.3, 1.75)), Vector((x * 1.4, -0.1, 1.45)), Vector((x * 1.6, 0.05, 1.1))], [0.08, 0.07, 0.06], sides=6, samples=4, style=steel)
    b.tube("Cable", [Vector((0.2, -0.35, 1.7)), Vector((0.7, -0.9, 0.9)), Vector((1.4, -1.3, 0.1)), Vector((2.2, -1.2, 0.04))], [0.05, 0.05, 0.05, 0.05],
           sides=6, samples=6, style=E.colony((0.1, 0.1, 0.12), 6203, rough=0.7, dirt=0.2))
    S.slab(b, "Box", (2.25, -1.15, 0.2), (0.3, 0.25, 0.22), rz(18), steel, 6204, segments=(14, 8), deform=E.boxy(6204, 0.25, 4, 0.1))
    b.ellipsoid("Diode", Vector((2.25, -1.42, 0.3)), (0.06, 0.03, 0.06), style=E.glowing(E.COLONY_GLOW, 1.0, fam=E.FAM_METAL), segments=(8, 6))
    rubble(b, rng, 9, 1.4, 2.4, rst, 6300)
    return b


# ------------------------------------------------------------------------------------------- 07 Whistling Narrows

def wind_pipes():
    """Rose sandstone grown into a clump of organ pipes, every one bored through by the wind: dark holes, scoured bands."""
    b = C.PartBuilder()
    rng = np.random.default_rng(7001)
    sand = S.sandstone(ROSE, 7002, pale=(0.82, 0.62, 0.6), layers=3.2, scour=0.02)
    mound(b, (2.2, 1.5, 0.4), sand, 7002)
    hole = S.ASH if False else K.pal((0.05, 0.03, 0.035), (0.03, 0.02, 0.02), (0.01, 0.01, 0.01), (0.0, 0.0, 0.0))
    dark = E.stone(hole, 7003, crack=0.0, strata=0.0, rough=0.95)
    pipes = [(-1.1, 0.3, 0.42, 3.4), (-0.4, 0.5, 0.5, 4.5), (0.35, 0.35, 0.46, 3.9), (1.05, 0.55, 0.38, 2.8), (-0.75, -0.3, 0.32, 2.2),
             (0.6, -0.35, 0.3, 1.7), (1.6, 0.0, 0.28, 1.6), (-1.65, -0.1, 0.26, 1.3)]
    for k, (x, y, r, h) in enumerate(pipes):
        lean = polar(rng.uniform(0, 360), rng.uniform(0.05, 0.18))
        pts = [Vector((x, y, -0.05)), Vector((x, y, h * 0.4)) + lean * h * 0.3, Vector((x, y, h * 0.8)) + lean * h * 0.7, Vector((x, y, h)) + lean * h]
        b.tube("Pipe", pts, [r * 1.5, r * 0.85, r * 1.1, r * 0.7], sides=9, samples=7, style=sand, cap=0.15)
        rock(b, "Burl", (pts[1].x, pts[1].y, h * 0.3), (r * 1.1, r, r * 1.3), sand, 7200 + k, planes=9, depth=0.2)
        top = pts[-1]
        b.ellipsoid("Mouth", top - Z * 0.02, (r * 0.5, r * 0.5, 0.06), style=dark, segments=(12, 6))
        # Wind holes on the windward side (towards the camera and the left).
        for j in range(int(h / 1.1)):
            z = rng.uniform(0.35, 0.85) * h
            c = Vector((x, y, z)) + lean * z
            d = polar(rng.uniform(-150, -40))
            b.ellipsoid("Hole", c + d * r * 0.62, (r * 0.3, r * 0.3, r * 0.4), rz(math.degrees(math.atan2(d.y, d.x))), style=dark, segments=(10, 8))
    rubble(b, rng, 9, 1.4, 2.3, sand, 7100)
    return b


# ------------------------------------------------------------------------------------------- 09 Sparkfield

def fulgurite(b, rng, start, d, length, seed):
    """A branching tube of fused glass the lightning left in the ground (lying, so it hugs the surface)."""
    pts = [Vector(start)]
    for k in range(4):
        d = (d + polar(rng.uniform(0, 360), 0.35)).normalized()
        pts.append(pts[-1] + Vector((d.x, d.y, 0)) * length / 4)
    pts = [Vector((p.x, p.y, 0.04)) for p in pts]
    b.tube("Fulgurite", pts, [0.14, 0.12, 0.09, 0.06, 0.035], sides=6, samples=3, style=K.rock(GLASSY, seed, crack_glow=0.9, crack_color=YELLOW, crack=0.2))
    return pts


def spark_coil():
    """A natural lightning rod: three dark crystal strands wound round each other, yellow-hot at the tips; scorched
    glass veins run out from its foot."""
    b = C.PartBuilder()
    rng = np.random.default_rng(9001)
    mound(b, (2.0, 1.7, 0.35), S.cracked(STORM, 9002, YELLOW, amount=0.22, scale=2.4, width=0.03, dust=0.2, top_only=True), 9002)
    for k in range(3):
        b.shard("Strand", Vector((0, 0.2, 0.15)), Vector((0.05, 0.03, 1)), 0.62 - 0.08 * k, 5.4 - 0.9 * k, sides=6, twist=3.5, flute=0.45,
                helix=(0.55, 0.75, k * 2.1), rings=18, style=shard_style("spark", 1.0, 9010 + k, nodes=(0.45, 0.7, 0.88)))
    for k in range(6):
        a = k * 60 + rng.uniform(-15, 15)
        d = polar(a)
        b.shard("Root", Vector((d.x * 0.6, 0.2 + d.y * 0.5, 0.15)), d * 0.8 + Z, 0.22, rng.uniform(0.8, 1.5), sides=6, twist=1.2, flute=0.4,
                style=shard_style("spark", 0.9, 9030 + k))
    for k in range(7):
        a = k * 51 + rng.uniform(-10, 10)
        d = polar(a)
        fulgurite(b, rng, (d.x * 0.9, 0.2 + d.y * 0.8, 0.0), d, rng.uniform(1.0, 1.6), 9050 + k)
    rubble(b, rng, 6, 1.0, 1.8, K.rock(STORM, 9070), 9070)
    return b


# ------------------------------------------------------------------------------------------- 10 Thousand Steps

def slate_stair():
    """Slate plates stacked into a spiral stair round a stub of bedrock, a pink seam in every tread, the top plate broken."""
    b = C.PartBuilder()
    rng = np.random.default_rng(10001)
    core = stone(SLATE, 10002, veins=0.35, glow=PINK, strata=30.0)
    mound(b, (2.3, 1.8, 0.3), stone(SLATE, 10003, strata=30.0, dust=0.3), 10003)
    rock(b, "Core", (0, 0.2, 1.55), (0.75, 0.7, 1.85), core, 10004, planes=12, depth=0.15)
    plate = lambda k: S.cracked(SLATE, 10100 + k, PINK, amount=0.18, scale=3.0, width=0.025, strata=40.0, top_only=True)  # noqa: E731
    for k in range(13):
        a = -110 + k * 31
        d = polar(a)
        z = 0.12 + k * 0.24
        r = 1.2 - 0.025 * k
        S.slab(b, "Tread", (d.x * r, 0.2 + d.y * r * 0.9, z), (0.75, 0.36, 0.09), rz(a + rng.uniform(-8, 8)) @ rx(rng.uniform(-4, 4)),
               plate(k), 10100 + k, segments=(16, 6), deform=E.boxy(10100 + k, 0.3, 5, 0.25))
        if k % 3 == 0:
            S.slab(b, "Prop", (d.x * (r + 0.25), 0.2 + d.y * (r + 0.25) * 0.9, z * 0.5), (0.16, 0.16, z * 0.5 + 0.05), rz(a), core, 10200 + k,
                   segments=(10, 8), deform=E.boxy(10200 + k, 0.3, 4, 0.2))
    for k in range(5):
        S.slab(b, "Fallen", (rng.uniform(-2, 2), rng.uniform(-1.4, -0.6), 0.06), (0.4, 0.26, 0.07), rz(rng.uniform(0, 180)) @ rx(rng.uniform(-10, 10)),
               plate(20 + k), 10300 + k, segments=(12, 6), deform=E.boxy(10300 + k, 0.3, 5, 0.25))
    return b


# ------------------------------------------------------------------------------------------- 17 Ember Shelf

def ember_ledge():
    """A shelf of black basalt jutting out over a molten pool; the heat drips off its lip in glowing strands."""
    b = C.PartBuilder()
    rng = np.random.default_rng(17001)
    bas = S.columnar(BASALT, 17002, MOLTEN, joint=1.6, lit=0.35)
    hot = K.rock(BASALT, 17003, crack_glow=0.6, crack_color=MOLTEN, crack=0.6)
    mound(b, (2.4, 1.8, 0.3), hot, 17003)
    b.ellipsoid("Pool", Vector((0.2, -0.65, 0.0)), (1.5, 0.75, 0.1), style=S.molten(MOLTEN, 17004, crust=0.45), segments=(28, 8))
    for k, (x, y, r, h) in enumerate(((-1.2, 0.7, 0.7, 2.6), (-0.2, 0.85, 0.8, 3.0), (0.9, 0.75, 0.7, 2.4), (1.7, 0.5, 0.5, 1.6))):
        b.ellipsoid("Column", Vector((x, y, h * 0.5 - 0.05)), (r, r * 0.85, h * 0.55), rz(rng.uniform(0, 60)), style=bas, segments=(6, 10),
                    deform=lambda v: Vector((v.x, v.y, max(-1.0, min(1.0, v.z * 1.3)))))
    # The shelf: a thick slab reaching out over the pool, front edge broken.
    S.slab(b, "Shelf", (0.1, -0.35, 2.35), (2.1, 1.35, 0.32), rz(-3) @ rx(6), hot, 17010, planes=16, depth=0.18, squash=(0.6, 1.0), segments=(30, 10))
    for k in range(7):
        x = -1.5 + k * 0.5 + rng.uniform(-0.1, 0.1)
        y = -1.45 + rng.uniform(-0.1, 0.1)
        ln = rng.uniform(0.9, 2.1)
        b.tube("Drip", [Vector((x, y + 0.15, 2.3)), Vector((x, y - 0.03, 2.2 - ln * 0.6)), Vector((x, y - 0.04, 2.2 - ln))], [0.09, 0.05, 0.02],
               sides=6, samples=3, style=K.glow_seam(MOLTEN, 1.0, body=MOLTEN * 0.55))
    rubble(b, rng, 8, 1.6, 2.4, hot, 17100)
    return b


LANDMARK = dict(tris=2800, voxel=0.02, k=1.0)
SHARP = dict(sharp=32, families=("crystal", "rock"))
LANDMARKS = {
    "Landmark_BurnScar": dict(fn=burn_scar, families=("crystal", "rock"), **LANDMARK),
    "Landmark_GlassReeds": dict(fn=glass_reeds, **SHARP, **LANDMARK),
    "Landmark_ShardCrest": dict(fn=shard_crest, **SHARP, **LANDMARK),
    "Landmark_FaultStep": dict(fn=fault_step, **LANDMARK),
    "Landmark_Geode": dict(fn=geode, **SHARP, tris=3200, voxel=0.018, k=1.0),
    "Landmark_VeinKnot": dict(fn=vein_knot, **SHARP, **LANDMARK),
    "Landmark_WindPipes": dict(fn=wind_pipes, **LANDMARK),
    "Landmark_SparkCoil": dict(fn=spark_coil, **SHARP, **LANDMARK),
    "Landmark_SlateStair": dict(fn=slate_stair, **LANDMARK),
    "Landmark_EmberLedge": dict(fn=ember_ledge, **LANDMARK),
}

if __name__ == "__main__":
    rb.run(rb.C1, LANDMARKS, "C1_Landmarks")
