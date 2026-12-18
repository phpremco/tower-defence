"""rBLD batch 2: Crystal Plains dressing props (one cell, 0.4 to 1.6 units), C1 kit naming (Exports/Env/<Name>/).
Each belongs to a biome (REPORT.md); flora sways (vertex-colour sway mask, as the kit's Flora_ pieces).

Run: blender --background --factory-startup --python build_c1_props.py -- [--only Decor_X] [--norender]"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import rb  # noqa: E402
from rb import C, E, K, S, Vector, Z, np, polar, rx, ry, rz, mound, rock, rubble, blade, shard_style  # noqa: E402,F401
import build_c1_marks as M  # noqa: E402


def lander_scrap():
    """A torn, scorched hull plate of the landing craft half buried on edge, a bent strut, loose plates, dust over it."""
    b = C.PartBuilder()
    rng = np.random.default_rng(31001)
    hull = S.hull((0.62, 0.64, 0.68), 31002, panel=((0.13, 0.31, 0.7), 0.18, 0.75), dirt=0.9)
    burnt = K.rock(M.GLASSY, 31004, crack=0.3, dust=0.5)
    steel = E.colony((0.3, 0.32, 0.35), 31003, rough=0.6, dirt=0.8)
    torn = np.random.default_rng(31005).uniform(0, 1, 9)

    def panel(u, v, side):
        a = math.radians(-35 + 70 * u)
        top = 0.62 - 0.28 * float(np.interp(u * 8, range(9), torn))
        return Vector((math.sin(a) * 0.55, math.cos(a) * 0.22 - 0.1 + side * 0.035, -0.12 + top * v + 0.04 * math.sin(9 * u + 4 * v)))
    b.slab("Panel", lambda u, v: panel(u, v, 1), lambda u, v: panel(u, v, -1), 16, 8, style=hull, transform=lambda q: rz(12) @ ry(-14) @ q)
    b.tube("Strut", [Vector((0.38, 0.25, -0.05)), Vector((0.42, 0.22, 0.35)), Vector((0.2, 0.1, 0.55))], [0.045, 0.04, 0.035], sides=6, samples=4, style=steel)
    for k in range(4):
        S.slab(b, "Plate", (rng.uniform(-0.55, 0.55), rng.uniform(-0.5, -0.1), 0.02), (0.13, 0.1, 0.02), rz(rng.uniform(0, 180)) @ rx(rng.uniform(-12, 12)),
               hull if k % 2 else burnt, 31010 + k, segments=(10, 6), deform=E.boxy(31010 + k, 0.3, 3, 0.2))
    mound(b, (0.7, 0.5, 0.12), K.rock(M.GREY, 31020, dust=0.6), 31020, 10, at=(0, 0.05, 0))
    return b


def scorch_glass():
    """A splash of black glass where something burned the ground: flat lobes, a raised rim, pink cracks in it."""
    b = C.PartBuilder()
    rng = np.random.default_rng(31101)
    glass = S.cracked(M.GLASSY, 31102, rb.Y.GLOW_PINK * 0.8, amount=0.35, scale=5.0, width=0.03)
    b.ellipsoid("Splash", Vector((0, 0, -0.02)), (0.7, 0.6, 0.08), style=glass, segments=(28, 8), deform=C.chiselled(14, 31102, 0.15, squash=(0.4, 1.0)))
    for k in range(8):
        a = k * 45 + rng.uniform(-12, 12)
        d = polar(a, rng.uniform(0.55, 0.75))
        S.slab(b, "Rim", (d.x, d.y, 0.06), (0.16, 0.08, 0.1), rz(a + 90) @ rx(-30), glass, 31110 + k, planes=8, segments=(10, 8))
    return b


def glass_reed():
    b = C.PartBuilder()
    rng = np.random.default_rng(31201)
    mound(b, (0.4, 0.34, 0.12), K.rock(M.WET, 31202, wet=(0.0, 0.1)), 31202, 10, at=(0, 0, 0))
    for k in range(5):
        yaw = rng.uniform(0, 360)
        h = rng.uniform(0.7, 1.5)
        blade(b, "Reed", (rng.uniform(-0.15, 0.15), rng.uniform(-0.12, 0.12), 0.05), polar(yaw, 0.15) + Z, rng.uniform(0.06, 0.09), h, 31210 + k,
              shard_style("teal", 0.85, 31210 + k), flat=0.3, bend=polar(yaw, h * 0.2))
    return b


def bell_cap():
    """Marsh flora of the glass meadows: a tall ribbed stalk, a hooded bell, teal feelers hanging out of it."""
    b = C.PartBuilder()
    rng = np.random.default_rng(31301)
    stem = S.bark((0.08, 0.14, 0.15), (0.3, 0.45, 0.42), 31302, glow=M.TEAL, glow_amount=0.4, grain=12.0)
    skin = S.bark((0.06, 0.1, 0.12), (0.35, 0.5, 0.5), 31303, glow=M.TEAL, glow_amount=0.25, grain=20.0)
    for k, (x, y, h, yaw) in enumerate(((0.0, 0.0, 1.35, 20), (0.28, -0.12, 0.9, 140), (-0.22, 0.1, 0.7, 260))):
        d = polar(yaw, 0.25 * h)
        top = Vector((x, y, h)) + d
        b.tube("Stalk", [Vector((x, y, -0.03)), Vector((x, y, h * 0.5)) + d * 0.3, top], [0.06 * h, 0.045 * h, 0.035 * h], sides=7, samples=5, style=stem)
        b.ellipsoid("Bell", top + Vector((d.x * 0.4, d.y * 0.4, -0.05)), (0.2 * h, 0.2 * h, 0.17 * h), rx(20) @ rz(yaw), style=skin, segments=(16, 10),
                    deform=lambda v: Vector((v.x * (1 + 0.2 * max(0, -v.z)), v.y * (1 + 0.2 * max(0, -v.z)), max(v.z, -0.25) + 0.1 * math.sin(8 * math.atan2(v.y, v.x)) * max(0, -v.z))))
        for j in range(4):
            a = rng.uniform(0, 360)
            c = top + Vector((d.x * 0.4, d.y * 0.4, 0.0)) + polar(a, 0.08 * h)
            ln = rng.uniform(0.2, 0.45) * h
            b.tube("Feeler", [c + Z * 0.05, c + Vector((0, 0, -ln * 0.6)), c + polar(a, 0.05) + Vector((0, 0, -ln))], [0.018, 0.014, 0.008], sides=5, samples=3,
                   style=E.glowing(M.TEAL, 0.8, body=M.TEAL * 0.4, fam=E.FAM_MEMBRANE))
    mound(b, (0.4, 0.34, 0.1), K.rock(M.WET, 31310, wet=(0.0, 0.1), moss=((0.12, 0.3, 0.26), 0.6)), 31310, 10, at=(0, 0, 0))
    return b


def shard_tilt():
    b = C.PartBuilder()
    rstyle = S.sandstone(M.DUSK, 31402, pale=(0.62, 0.55, 0.6))
    rock(b, "Rock", (0, 0.05, 0.18), (0.5, 0.38, 0.3), rstyle, 31402, planes=11)
    blade(b, "Blade", (-0.1, 0.05, 0.15), (0.6, -0.1, 1.0), 0.17, 1.4, 31410, shard_style("lilac", 1.0, 31410), flat=0.55, tip="broken")
    blade(b, "Blade2", (0.15, 0.1, 0.12), (-0.35, 0.2, 1.0), 0.11, 0.85, 31411, shard_style("lilac", 0.9, 31411), flat=0.6)
    blade(b, "Chip", (0.45, -0.3, 0.03), (0.9, -0.3, 0.2), 0.06, 0.4, 31412, shard_style("lilac", 0.8, 31412), flat=0.6)
    return b


def fault_lip():
    """A low tongue of ground pushed up along a crack, amber light under its lip."""
    b = C.PartBuilder()
    rng = np.random.default_rng(31501)
    high = S.cracked(M.FAULT, 31502, M.AMBER, amount=0.1, scale=4.0, width=0.03, dust=0.4)
    S.slab(b, "Lip", (0, 0.12, 0.1), (0.75, 0.42, 0.16), rz(4) @ rx(-20), high, 31502, planes=12, segments=(20, 10))
    b.tube("Glow", [Vector((-0.7, -0.15, -0.03)), Vector((0, -0.24, -0.01)), Vector((0.7, -0.15, -0.03))], [0.04, 0.07, 0.04], sides=7, samples=4,
           style=K.glow_seam(M.AMBER, 0.85, body=M.AMBER * 0.5), flatten=0.5)
    for k in range(5):
        s = rng.uniform(0.07, 0.15)
        rock(b, "Grit", (rng.uniform(-0.6, 0.6), rng.uniform(-0.45, -0.25), s * 0.3), (s, s * 0.8, s * 0.6), high, 31510 + k, planes=8, segments=(10, 8))
    return b


def small_geode():
    """A knee-high geode cracked open towards the viewer: a dark crust cup tipped back, its quartz lining showing."""
    b = C.PartBuilder()
    rng = np.random.default_rng(31601)
    crust = K.rock(M.CRUST, 31602, crack=0.7, dust=0.4)
    surf = M.half_shell(b, "Crust", (0, 0.12, 0.0), 0.45, 0.1, 0, 180, rx(-28), crust, 31602, -10.0, 80.0)
    for j in range(16):
        u, v = rng.uniform(0.06, 0.94), rng.uniform(0.05, 0.85)
        p = surf(u, v, 0.37)
        inward = (Vector((0, -0.1, 0.25)) - p).normalized()
        b.shard("Tooth", p - inward * 0.04, inward, rng.uniform(0.04, 0.07), rng.uniform(0.15, 0.28), sides=6, twist=0.6, flute=0.2,
                style=shard_style("quartz", 1.2, 31610 + j))
    mound(b, (0.5, 0.42, 0.07), crust, 31640, 9, at=(0, 0, 0))
    rubble(b, rng, 4, 0.4, 0.6, crust, 31650, size=(0.05, 0.1))
    return b


def crysium_clamp():
    b = C.PartBuilder()
    rng = np.random.default_rng(31701)
    rst = K.rock(M.GREY, 31702, veins=0.5, glow=rb.Y.PALETTES["cyan"][1][0], crack=0.6)
    rock(b, "Rock", (0, 0.05, 0.2), (0.48, 0.4, 0.32), rst, 31702, planes=12)
    for j in range(5):
        d = (polar(rng.uniform(0, 360), 0.6) + Z).normalized()
        b.shard("Crystal", Vector((0.05, 0.05, 0.4)) + d * 0.05, d, rng.uniform(0.06, 0.1), rng.uniform(0.35, 0.7), sides=6, twist=1.4, flute=0.5,
                style=shard_style("cyan", 1.0, 31710 + j))
    yellow = E.colony((0.78, 0.62, 0.16), 31720, stripes=(0.25, (0.12, 0.12, 0.14)), dirt=0.6)
    steel = E.colony((0.3, 0.32, 0.36), 31721, rough=0.5, dirt=0.5)
    b.ring("Band", Vector((0.0, 0.05, 0.3)), Z, 0.46, 0.035, arcs=3, sides=6, style=yellow)
    b.tube("Cable", [Vector((0.4, -0.2, 0.3)), Vector((0.6, -0.4, 0.08)), Vector((0.75, -0.35, 0.03))], [0.025, 0.025, 0.025], sides=5, samples=4, style=steel)
    b.ellipsoid("Tag", Vector((0.42, -0.28, 0.36)), (0.05, 0.02, 0.04), style=E.glowing(E.COLONY_GLOW, 1.0, fam=E.FAM_METAL), segments=(8, 6))
    return b


def wind_hole():
    """A rose sandstone block the wind has bored through: one window right through it, scoured pockets around."""
    b = C.PartBuilder()
    rng = np.random.default_rng(31801)
    sand = S.sandstone(M.ROSE, 31802, pale=(0.82, 0.62, 0.6), layers=6.0, scour=0.03)
    # Two legs and a lintel grown together leave the window between them.
    rock(b, "LegL", (-0.3, 0.05, 0.4), (0.24, 0.26, 0.45), sand, 31803, rot=rz(10) @ ry(6), planes=11, depth=0.2)
    rock(b, "LegR", (0.3, 0.02, 0.35), (0.22, 0.24, 0.4), sand, 31804, rot=rz(-8) @ ry(-8), planes=11, depth=0.2)
    rock(b, "Lintel", (0.0, 0.04, 0.85), (0.55, 0.28, 0.22), sand, 31805, rot=rz(4) @ ry(3), planes=12, depth=0.2)
    hole = E.stone(K.pal((0.08, 0.04, 0.045), (0.05, 0.03, 0.03), (0.02, 0.01, 0.01), (0.0, 0.0, 0.0)), 31806, crack=0.0, strata=0.0, rough=0.95)
    for k in range(4):
        x, z = rng.uniform(-0.4, 0.4), rng.uniform(0.3, 0.95)
        b.ellipsoid("Pocket", Vector((x, -0.2, z)), (0.06, 0.05, 0.07), style=hole, segments=(8, 6))
    mound(b, (0.6, 0.42, 0.09), sand, 31807, 10, at=(0, 0, 0))
    return b


def spark_rod():
    b = C.PartBuilder()
    rng = np.random.default_rng(31901)
    mound(b, (0.45, 0.4, 0.1), S.cracked(M.STORM, 31902, M.YELLOW, amount=0.25, scale=6.0, width=0.03, top_only=True), 31902, 10, at=(0, 0, 0))
    b.shard("Rod", Vector((0, 0, 0.05)), Vector((0.08, 0.04, 1)), 0.11, 1.5, sides=6, twist=3.0, flute=0.5, helix=(0.06, 1.2, 0.0), rings=14,
            style=shard_style("spark", 1.0, 31910, nodes=(0.5, 0.75, 0.9)))
    for k in range(3):
        b.shard("Spur", Vector((0.02, 0.0, 0.3 + 0.3 * k)), polar(120 * k + 30, 0.9) + Z, 0.04, 0.3, sides=6, twist=1.0, flute=0.3,
                style=shard_style("spark", 1.0, 31920 + k))
    for k in range(3):
        M.fulgurite(b, rng, (0, 0, 0), polar(120 * k + 80), 0.6, 31930 + k)
    return b


def slate_stack():
    b = C.PartBuilder()
    rng = np.random.default_rng(32001)
    for k in range(4):
        S.slab(b, "Plate", (rng.uniform(-0.06, 0.06), rng.uniform(-0.06, 0.06), 0.06 + k * 0.13), (0.5 - 0.07 * k, 0.34 - 0.04 * k, 0.065),
               rz(rng.uniform(0, 90)) @ rx(rng.uniform(-5, 5)), S.cracked(M.SLATE, 32010 + k, M.PINK, amount=0.15, scale=6.0, width=0.02, strata=40.0, top_only=True),
               32010 + k, segments=(14, 6), deform=E.boxy(32010 + k, 0.3, 5, 0.25))
    S.slab(b, "Leaner", (0.5, -0.05, 0.2), (0.3, 0.2, 0.05), rz(70) @ ry(60), K.rock(M.SLATE, 32020, strata=40.0), 32020, segments=(12, 6),
           deform=E.boxy(32020, 0.3, 5, 0.25))
    return b


def basalt_drip():
    b = C.PartBuilder()
    rng = np.random.default_rng(32101)
    hot = K.rock(M.BASALT, 32102, crack_glow=0.7, crack_color=M.MOLTEN, crack=0.6)
    bas = S.columnar(M.BASALT, 32103, M.MOLTEN, joint=4.0, lit=0.4)
    for k, (x, y, r, h) in enumerate(((0, 0.05, 0.22, 1.0), (0.3, -0.05, 0.17, 0.65), (-0.26, -0.02, 0.15, 0.5))):
        b.ellipsoid("Column", Vector((x, y, h * 0.5 - 0.03)), (r, r * 0.9, h * 0.55), rz(rng.uniform(0, 60)), style=bas, segments=(6, 8),
                    deform=lambda v: Vector((v.x, v.y, max(-1.0, min(1.0, v.z * 1.3)))))
    b.ellipsoid("Pool", Vector((0.05, -0.3, 0.0)), (0.4, 0.22, 0.05), style=S.molten(M.MOLTEN, 32104, crust=0.45), segments=(16, 6))
    mound(b, (0.6, 0.45, 0.1), hot, 32105, 10, at=(0, 0, 0))
    return b


def crystal_stump():
    """The stump of a big Crysium crystal something snapped off: a jagged hexagonal stub, its broken top facing up,
    splinters thrown round it."""
    b = C.PartBuilder()
    rng = np.random.default_rng(32201)
    rock(b, "Root", (0, 0, 0.06), (0.42, 0.38, 0.14), K.rock(M.GREY, 32202, veins=0.5, dust=0.4), 32202, planes=11)
    for k, (x, y, r, h, lean) in enumerate(((0.0, 0.0, 0.15, 0.62, (0.1, 0.0)), (0.12, 0.08, 0.12, 0.5, (0.3, 0.2)), (0.2, -0.12, 0.09, 0.35, (0.6, -0.3)),
                                            (-0.18, 0.08, 0.08, 0.3, (-0.5, 0.2)), (-0.08, -0.15, 0.07, 0.22, (-0.3, -0.6)))):
        rb.G.fractured_shard(b, "Stump", Vector((x, y, 0.04)), Vector((lean[0], lean[1], 1)), r, h, 32210 + k, sides=6, flat=0.7, tip="broken" if k < 2 else "point", steps=2, chips=3,
                             style=shard_style("pink", 0.6, 32210 + k))
    for k in range(7):
        d = polar(rng.uniform(0, 360), rng.uniform(0.35, 0.6))
        blade(b, "Splinter", (d.x, d.y, -0.02), (d.x, d.y, 0.3), rng.uniform(0.03, 0.05), rng.uniform(0.15, 0.3), 32220 + k, shard_style("pink", 0.6, 32220 + k), flat=0.6)
    return b


def spine_fan():
    """Alien flora: a fan of curved black spines from one woody knot, each spine ending in a small pink bulb."""
    b = C.PartBuilder()
    rng = np.random.default_rng(32301)
    spine = S.bark((0.05, 0.04, 0.07), (0.28, 0.22, 0.32), 32302, glow=M.PINK, glow_amount=0.3, grain=14.0)
    b.ellipsoid("Knot", Vector((0, 0, 0.1)), (0.2, 0.18, 0.16), style=spine, segments=(14, 10), deform=C.chiselled(9, 32303, 0.2))
    for k in range(9):
        a = -70 + k * 17 + rng.uniform(-5, 5)
        d = polar(a + 90)
        h = rng.uniform(0.7, 1.25)
        tip = Vector((0, 0, 0.1)) + d * h * 0.55 + Z * h
        b.tube("Spine", [Vector((0, 0, 0.12)), Vector((0, 0, 0.12)) + d * h * 0.15 + Z * h * 0.55, tip], [0.04, 0.03, 0.012], sides=6, samples=5, style=spine)
        b.ellipsoid("Bulb", tip + Z * 0.02, (0.04, 0.04, 0.055), style=E.glowing(M.PINK, 0.8, body=M.PINK * 0.45, fam=E.FAM_MEMBRANE), segments=(8, 6))
    mound(b, (0.35, 0.3, 0.08), K.rock(M.GREY, 32310, dust=0.4), 32310, 9, at=(0, 0, 0))
    return b


def burrow_mound():
    """A heap of dug-out earth over an alien burrow: two dark mouths in its slope, spoil thrown round it, shell fragments."""
    b = C.PartBuilder()
    rng = np.random.default_rng(32401)
    earth = K.rock(M.FAULT, 32402, crack=0.4, dust=0.6)
    b.ellipsoid("Heap", Vector((0, 0.08, -0.12)), (0.62, 0.52, 0.55), style=earth, segments=(24, 14), deform=C.chiselled(18, 32402, 0.14))
    hole = E.glowing(np.array((1.0, 0.45, 0.2)), 0.1, body=np.array((0.012, 0.008, 0.008)), fam=E.FAM_ROCK)
    for k, (x, z) in enumerate(((-0.2, 0.2), (0.22, 0.12))):
        b.ellipsoid("Mouth", Vector((x, -0.36 + 0.06 * k, z)), (0.13, 0.08, 0.1), rx(-40), style=hole, segments=(12, 8))
        b.ring("Lip", Vector((x, -0.38 + 0.06 * k, z)), Vector((0, -0.8, 0.6)), 0.14, 0.035, arcs=3, sides=6, style=earth)
    for k in range(6):
        d = polar(rng.uniform(0, 360), rng.uniform(0.55, 0.75))
        s = rng.uniform(0.06, 0.12)
        rock(b, "Spoil", (d.x, d.y, s * 0.3), (s, s * 0.8, s * 0.6), earth, 32430 + k, planes=8, segments=(10, 8))
    shell = S.bark((0.25, 0.12, 0.06), (0.65, 0.45, 0.3), 32410, grain=20.0)
    for k in range(5):
        a = rng.uniform(-170, -10)
        d = polar(a, rng.uniform(0.55, 0.8))
        S.slab(b, "Shell", (d.x, d.y, 0.03), (0.09, 0.06, 0.025), rz(a) @ rx(rng.uniform(-30, 30)), shell, 32420 + k, planes=8, segments=(10, 6))
    return b


def survey_wreck():
    """A colony survey stake knocked flat: its tripod bent, the head cracked, the lamp flickering on the ground."""
    b = C.PartBuilder()
    steel = E.colony((0.62, 0.64, 0.68), 32501, rough=0.55, dirt=0.6)
    yellow = E.colony((0.92, 0.74, 0.16), 32502, stripes=(0.12, (0.12, 0.12, 0.14)), dirt=0.5)
    b.tube("Pole", [Vector((-0.6, 0.05, 0.05)), Vector((0.0, 0.0, 0.08)), Vector((0.45, -0.05, 0.1))], [0.04, 0.04, 0.035], sides=6, samples=3, style=yellow)
    for k, (a, bend) in enumerate(((60, 0.2), (180, -0.1), (300, 0.35))):
        d = polar(a, 0.4)
        b.tube("Leg", [Vector((-0.55, 0.05, 0.08)), Vector((-0.55, 0.05, 0.08)) + d * 0.5 + Z * bend, Vector((-0.55, 0.05, 0.02)) + d], [0.025, 0.022, 0.02],
               sides=5, samples=3, style=steel)
    S.slab(b, "Head", (0.55, -0.05, 0.12), (0.16, 0.12, 0.1), rz(20) @ rx(30), S.hull((0.8, 0.82, 0.86), 32503, panel=((0.13, 0.31, 0.7), 0.5, 0.6), dirt=0.6),
           32503, segments=(12, 8), deform=E.boxy(32503, 0.3, 4, 0.15))
    b.ellipsoid("Lamp", Vector((0.68, -0.12, 0.1)), (0.05, 0.05, 0.05), style=E.glowing(E.COLONY_GLOW, 0.8, fam=E.FAM_METAL), segments=(8, 6))
    mound(b, (0.8, 0.4, 0.06), K.rock(M.GREY, 32510, dust=0.6), 32510, 10, at=(0, 0, 0))
    return b


PROP = dict(tris=1100, voxel=0.009, smoothing=1)
CRY = dict(families=("crystal", "rock"), sharp=34)
FLORA = dict(families=("membrane", "rock"))
PROPS = {
    "Decor_LanderScrap": dict(fn=lander_scrap, **PROP),
    "Decor_ScorchGlass": dict(fn=scorch_glass, **PROP),
    "Flora_GlassReed": dict(fn=glass_reed, sway=1.4, **CRY, **PROP),
    "Flora_BellCap": dict(fn=bell_cap, sway=1.3, **FLORA, **PROP),
    "Decor_ShardTilt": dict(fn=shard_tilt, **CRY, **PROP),
    "Decor_FaultLip": dict(fn=fault_lip, **PROP),
    "Decor_Geode": dict(fn=small_geode, **CRY, **PROP),
    "Decor_CrysiumClamp": dict(fn=crysium_clamp, **CRY, **PROP),
    "Decor_WindHole": dict(fn=wind_hole, **PROP),
    "Decor_SparkRod": dict(fn=spark_rod, **CRY, **PROP),
    "Decor_SlateStack": dict(fn=slate_stack, **PROP),
    "Decor_BasaltDrip": dict(fn=basalt_drip, **PROP),
    "Decor_CrystalStump": dict(fn=crystal_stump, **CRY, **PROP),
    "Flora_SpineFan": dict(fn=spine_fan, sway=1.2, **FLORA, **PROP),
    "Decor_BurrowMound": dict(fn=burrow_mound, **PROP),
    "Decor_SurveyWreck": dict(fn=survey_wreck, **PROP),
}

if __name__ == "__main__":
    rb.run(rb.C1, PROPS, "C1_Props")
