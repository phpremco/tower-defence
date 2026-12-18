"""rBLD batch 4: Northern Crown dressing props (biome ice only), kit naming North_<Name> under Exports/Env/NorthernCrown.
Styles from north_styles3 / build_env_north_marks (bedded rock under snow, lake ice, horn, company steel, drifts).

Run: blender --background --factory-startup --python build_c3_props.py -- [--only Decor_X] [--norender]"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import rb  # noqa: E402
from rb import C, E, K, S, G, Vector, Z, np, polar, rx, ry, rz, mound, rock, rubble, blade, shard_style  # noqa: E402,F401
import build_env_north_marks as N  # noqa: E402
import north_styles2 as T  # noqa: E402
import north_styles3 as T3  # noqa: E402

drift = N.drift


def frost_cairn():
    """A cairn of slate stones under rime, a strip of frozen cloth on a stick at the top: someone marked a route."""
    b = C.PartBuilder()
    rng = np.random.default_rng(53001)
    z = 0.0
    for k, (r, h) in enumerate(((0.36, 0.17), (0.3, 0.16), (0.24, 0.15), (0.17, 0.13))):
        rock(b, "Stone", (rng.uniform(-0.04, 0.04), rng.uniform(-0.04, 0.04), z + h), (r, r * 0.8, h), T3.bedded(T3.SHINGLE, 53010 + k, 0.9), 53010 + k,
             rot=rz(rng.uniform(0, 180)) @ rx(rng.uniform(-8, 8)), planes=10)
        z += h * 1.8
    b.tube("Stick", [Vector((0, 0, z - 0.1)), Vector((0.02, 0, z + 0.45))], [0.02, 0.015], sides=5, samples=2, style=T3.horn_bone(53020, rime=0.5))

    def cloth(u, v, side):
        return Vector((0.02 + 0.32 * u, side * 0.008, z + 0.42 - 0.16 * v - 0.08 * u * u + 0.02 * math.sin(9 * u)))
    b.slab("Cloth", lambda u, v: cloth(u, v, 1), lambda u, v: cloth(u, v, -1), 8, 3, style=T.company_style(53021, (0.7, 0.18, 0.12), frosted=0.6))
    drift(b, 0.1, 0.05, 0.5, 0.4, 0.14, 20, 53030)
    return b


def ice_bloom():
    """Frost flora: a crown of stiff translucent petals round a pale core, frost feathers on the stalks; sways a little."""
    b = C.PartBuilder()
    rng = np.random.default_rng(53101)
    for k, (x, y, h) in enumerate(((0.0, 0.0, 0.75), (0.25, -0.12, 0.5), (-0.2, 0.08, 0.4))):
        stalk = T3.horn_bone(53110 + k, (0.08, 0.14, 0.2), (0.5, 0.62, 0.72), rime=0.6)
        top = Vector((x + rng.uniform(-0.05, 0.05), y, h))
        b.tube("Stalk", [Vector((x, y, -0.03)), Vector((x, y, h * 0.5)), top], [0.03, 0.024, 0.02], sides=6, samples=4, style=stalk)
        for j in range(6):
            a = j * 60 + rng.uniform(-10, 10)
            d = polar(a)
            blade(b, "Petal", top, d * 0.9 + Z * 0.7, 0.05 * (h + 0.3), 0.22 * (h + 0.4), 53120 + 10 * k + j, shard_style("frost", 0.8, 53120 + 10 * k + j), flat=0.25,
                  bend=d * 0.04 - Z * 0.02)
        b.ellipsoid("Core", top + Z * 0.02, (0.04, 0.04, 0.05), style=E.glowing(np.array((0.7, 0.9, 1.0)), 0.7, fam=E.FAM_MEMBRANE), segments=(8, 6))
    drift(b, 0.0, 0.0, 0.42, 0.36, 0.1, 0, 53150)
    return b


def frozen_husk():
    """A dead insect caught in a block of ice: its legs and a mandible stick out of the block, the body dark inside."""
    b = C.PartBuilder()
    rng = np.random.default_rng(53201)
    chitin = S.bark((0.12, 0.05, 0.04), (0.45, 0.22, 0.12), 53202, grain=18.0)
    b.ellipsoid("Body", Vector((0, 0.05, 0.25)), (0.32, 0.2, 0.16), rz(15), style=chitin, segments=(16, 10))
    b.ellipsoid("Block", Vector((0, 0.05, 0.25)), (0.5, 0.38, 0.32), rz(10), style=T3.slab_ice(53203, 3, grain=2.0), segments=(16, 10),
                deform=C.chiselled(12, 53203, 0.18))
    for k in range(4):
        side = 1 if k % 2 else -1
        x = -0.15 + 0.12 * k
        b.tube("Leg", [Vector((x, 0.05 + side * 0.25, 0.25)), Vector((x + 0.05, 0.05 + side * 0.5, 0.42)), Vector((x + 0.1, 0.05 + side * 0.62, 0.05))],
               [0.05, 0.035, 0.01], sides=6, samples=4, style=chitin)
    b.ellipsoid("Head", Vector((0.4, 0.0, 0.3)), (0.13, 0.11, 0.1), rz(15), style=chitin, segments=(12, 8))
    b.tube("Mandible", [Vector((0.42, 0.0, 0.32)), Vector((0.58, -0.08, 0.4)), Vector((0.66, -0.02, 0.3))], [0.045, 0.03, 0.006], sides=6, samples=4, style=chitin)
    drift(b, -0.1, 0.1, 0.55, 0.42, 0.12, 30, 53210)
    return b


def rime_needle():
    """Rime grown sideways into the wind off a rock: a comb of white needles all pointing one way."""
    b = C.PartBuilder()
    rng = np.random.default_rng(53301)
    rock(b, "Rock", (0, 0.05, 0.22), (0.35, 0.3, 0.3), T3.bedded(T3.SHINGLE, 53302, 0.6), 53302, planes=10)
    for k in range(12):
        z = rng.uniform(0.15, 0.5)
        y = rng.uniform(-0.2, 0.25)
        blade(b, "Needle", (0.2, y, z), (1.0, rng.uniform(-0.2, 0.2), rng.uniform(-0.05, 0.15)), rng.uniform(0.03, 0.06), rng.uniform(0.25, 0.55), 53310 + k,
              T3.slab_ice(53310 + k, 3, grain=2.5), flat=0.5)
    drift(b, -0.15, 0.0, 0.45, 0.35, 0.1, 0, 53340)
    return b


def snow_crater():
    """A shallow crater in the snow where something heavy fell: a torn white rim, black ice at the bottom."""
    b = C.PartBuilder()
    rng = np.random.default_rng(53401)
    b.ellipsoid("Floor", Vector((0, 0, -0.02)), (0.5, 0.45, 0.04), style=T3.slab_ice(53402, 0, grain=2.0), segments=(20, 6))
    for k in range(9):
        a = k * 40 + rng.uniform(-10, 10)
        d = polar(a, 0.6)
        drift(b, d.x, d.y, 0.26, 0.16, rng.uniform(0.1, 0.2), a + 90, 53410 + k)
    return b


def ice_rib():
    """Three ribs of blue ice arching out of the snow like the bones of something buried."""
    b = C.PartBuilder()
    for k, (x, h, w) in enumerate(((-0.3, 1.1, 0.55), (0.05, 1.35, 0.65), (0.4, 0.9, 0.5))):
        pts = [Vector((x, -w, -0.05)), Vector((x, -w * 0.8, h * 0.75)), Vector((x + 0.04, 0, h)), Vector((x, w * 0.75, h * 0.6)), Vector((x - 0.03, w, -0.05))]
        b.tube("Rib", pts, [0.09, 0.07, 0.06, 0.07, 0.09], sides=7, samples=6, style=T3.slab_ice(53510 + k, 3, grain=1.6), flatten=0.6)
    drift(b, 0.05, 0.0, 0.75, 0.75, 0.13, 0, 53520)
    return b


def frost_kelp():
    """Long ribbon fronds frozen stiff in mid-sway, pale beads of frost along their edges."""
    b = C.PartBuilder()
    rng = np.random.default_rng(53601)
    for k in range(6):
        yaw = rng.uniform(0, 360)
        h = rng.uniform(0.7, 1.4)
        d = polar(yaw)
        base = Vector((rng.uniform(-0.15, 0.15), rng.uniform(-0.12, 0.12), -0.03))

        def surf(u, v, side, base=base, d=d, h=h, k=k):
            w = 0.07 * (1 - 0.7 * u)
            side_v = Vector((-d.y, d.x, 0))
            c = base + Z * h * u + d * (0.25 * h * u * u + 0.04 * math.sin(6 * u + k))
            return c + side_v * (v - 0.5) * 2 * w + d * side * 0.01
        b.slab("Frond", lambda u, v: surf(u, v, 1), lambda u, v: surf(u, v, -1), 14, 3,
               style=S.bark((0.05, 0.14, 0.18), (0.45, 0.66, 0.7), 53610 + k, grain=30.0, crust=((0.85, 0.92, 0.97), (0.2, 0.35, 0.5)), crust_amount=0.3))
    drift(b, 0.0, 0.0, 0.4, 0.34, 0.1, 0, 53650)
    return b


def core_drill():
    """A company ice-core rig left behind: a frosted tripod over the borehole, the drill pipe, core samples laid out."""
    b = C.PartBuilder()
    steel = T.company_style(53701, frosted=0.6)
    paint = T.company_style(53702, stripe=True, frosted=0.6)
    top = Vector((0.0, 0.05, 1.25))
    for k in range(3):
        d = polar(90 + 120 * k, 0.5)
        b.tube("Leg", [Vector((d.x, 0.05 + d.y, -0.03)), top], [0.03, 0.025], sides=6, samples=2, style=steel)
    S.slab(b, "Head", (0.0, 0.05, 1.2), (0.12, 0.12, 0.1), rz(15), paint, 53703, segments=(12, 8), deform=E.boxy(53703, 0.25, 4, 0.12))
    b.tube("Pipe", [Vector((0.0, 0.05, 1.1)), Vector((0.0, 0.05, -0.05))], [0.035, 0.035], sides=6, samples=2, style=steel)
    for k in range(3):
        x = 0.35 + 0.0 * k
        b.tube("Core", [Vector((x - 0.25, -0.35 - 0.1 * k, 0.04)), Vector((x + 0.2, -0.33 - 0.1 * k, 0.04))], [0.04, 0.04], sides=8, samples=2, cap=0.2,
               style=T3.slab_ice(53710 + k, 3, grain=2.5))
    b.ellipsoid("Lamp", Vector((0.1, 0.0, 1.22)), (0.04, 0.04, 0.04), style=E.glowing(np.array((1.0, 0.25, 0.15)), 0.8, fam=E.FAM_METAL), segments=(8, 6))
    drift(b, -0.1, 0.25, 0.6, 0.4, 0.12, 5, 53720)
    return b


def glacier_boulder():
    """An erratic boulder the ice dropped here: dark bedded rock, a cap of old blue ice, snow round the foot."""
    b = C.PartBuilder()
    b.ellipsoid("Boulder", Vector((0, 0, 0.32)), (0.55, 0.45, 0.42), rz(15), style=T3.bedded(T3.SHINGLE, 53801, 0.4), segments=(22, 14),
                deform=C.chiselled(16, 53801, 0.2))
    b.ellipsoid("Cap", Vector((0.05, 0.02, 0.62)), (0.38, 0.32, 0.16), rz(20), style=T3.slab_ice(53802, 3, grain=1.8), segments=(16, 8),
                deform=C.chiselled(10, 53802, 0.2))
    drift(b, 0.0, 0.0, 0.7, 0.6, 0.12, 0, 53810)
    return b


def aurora_shard():
    """Crystal that drank the night sky: teal at the root, violet at the tips, standing in a snow hollow."""
    b = C.PartBuilder()
    rng = np.random.default_rng(53901)
    for k in range(5):
        d = polar(rng.uniform(0, 360), rng.uniform(0.1, 0.45)) + Z
        G.fractured_shard(b, "Shard", Vector((rng.uniform(-0.12, 0.12), rng.uniform(-0.1, 0.1), -0.03)), d, rng.uniform(0.08, 0.14), rng.uniform(0.5, 1.1),
                          53910 + k, flat=0.75, tip="point" if k else "broken", steps=2, chips=2, style=shard_style("aurora", 0.9, 53910 + k))
    drift(b, 0.0, 0.0, 0.45, 0.38, 0.1, 0, 53940)
    return b


def frozen_nest():
    """A clutch of alien eggs that froze before they hatched: ridged shells, two cracked, frost over all of it."""
    b = C.PartBuilder()
    rng = np.random.default_rng(54001)
    shell = S.bark((0.16, 0.06, 0.05), (0.55, 0.3, 0.22), 54002, grain=24.0, crust=((0.8, 0.88, 0.95), (0.25, 0.4, 0.6)), crust_amount=0.12)
    for k in range(6):
        d = polar(k * 60 + rng.uniform(-15, 15), rng.uniform(0.1, 0.32))
        s = rng.uniform(0.1, 0.15)
        cracked = k in (1, 4)
        b.ellipsoid("Egg", Vector((d.x, d.y, s * 0.9)), (s, s, s * 1.3), rz(rng.uniform(0, 180)) @ rx(rng.uniform(-15, 15)), style=shell, segments=(14, 10),
                    deform=(lambda v: Vector((v.x, v.y, min(v.z, 0.45)))) if cracked else None)
    drift(b, 0.0, 0.0, 0.55, 0.48, 0.12, 0, 54020)
    return b


def wind_ice():
    """Wind-cut ice: three low, overlapping blades of old blue ice swept the same way, sharp lee edges, snow in their lee."""
    b = C.PartBuilder()
    for k, (x, y, ln, h, yaw) in enumerate(((-0.25, 0.15, 0.8, 0.35, 8), (0.15, -0.1, 0.65, 0.28, 2), (0.45, 0.2, 0.45, 0.2, 14))):
        def surf(u, v, side, x=x, y=y, ln=ln, h=h):
            # Profile: a long windward ramp rising to a sharp crest, a short steep lee face.
            prof = (u / 0.75) ** 1.3 if u < 0.75 else (1 - (u - 0.75) / 0.25) ** 0.6
            z = prof * h * (0.15 + 0.85 * (1 - abs(v - 0.5) * 2) ** 0.7) - 0.03 if side else -0.05
            return Vector((x + (u - 0.5) * ln, y + (v - 0.5) * 0.36, z))
        b.slab("Blade", lambda u, v: surf(u, v, 1), lambda u, v: surf(u, v, 0), 16, 6, style=T3.slab_ice(54101 + k, 3, grain=1.8),
               transform=lambda q, yaw=yaw: rz(yaw) @ q)
    drift(b, 0.55, 0.05, 0.35, 0.25, 0.1, 10, 54110)
    return b


PROP = dict(tris=1100, voxel=0.009, smoothing=1)
ICE = dict(families=("crystal", "rock"), sharp=34)
FLORA = dict(families=("membrane", "rock"))
PROPS = {
    "Decor_FrostCairn": dict(fn=frost_cairn, **PROP),
    "Flora_IceBloom": dict(fn=ice_bloom, sway=0.8, **ICE, **PROP),
    "Decor_FrozenHusk": dict(fn=frozen_husk, **ICE, **PROP),
    "Decor_RimeNeedle": dict(fn=rime_needle, **ICE, **PROP),
    "Decor_SnowCrater": dict(fn=snow_crater, **ICE, **PROP),
    "Decor_IceRib": dict(fn=ice_rib, **ICE, **PROP),
    "Flora_FrostKelp": dict(fn=frost_kelp, sway=1.2, **FLORA, **PROP),
    "Decor_CoreDrill": dict(fn=core_drill, **PROP),
    "Decor_GlacierBoulder": dict(fn=glacier_boulder, **ICE, **PROP),
    "Decor_AuroraShard": dict(fn=aurora_shard, **ICE, **PROP),
    "Decor_FrozenNest": dict(fn=frozen_nest, **FLORA, **PROP),
    "Decor_WindIce": dict(fn=wind_ice, **ICE, **PROP),
}

if __name__ == "__main__":
    rb.run(rb.C3, PROPS, "C3_Props")
