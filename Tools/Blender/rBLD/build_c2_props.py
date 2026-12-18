"""rBLD batch 3: Ashen Reach dressing props (biome ash; three also lava), kit naming Ash_<Name> under
Exports/Env/AshenReach. Palettes as build_env_ashen_marks.py (tuff, charcoal, pumice, cinder, dune).

Run: blender --background --factory-startup --python build_c2_props.py -- [--only Decor_X] [--norender]"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import rb  # noqa: E402
from rb import C, E, K, S, Vector, Z, np, polar, rx, ry, rz, mound, rock, rubble, blade, shard_style  # noqa: E402,F401

EMBER = np.array((1.0, 0.45, 0.12))
EMBER_HOT = np.array((1.0, 0.72, 0.35))
SULPHUR = np.array((0.78, 0.74, 0.42))
ASH_CAP = (0.5, 0.48, 0.46)
TUFF = K.pal((0.48, 0.46, 0.44), (0.3, 0.28, 0.27), (0.08, 0.07, 0.07), (0.06, 0.05, 0.05))
CHARCOAL = K.pal((0.2, 0.18, 0.18), (0.11, 0.1, 0.1), (0.03, 0.03, 0.03), (0.02, 0.02, 0.02))
PUMICE = K.pal((0.66, 0.62, 0.56), (0.48, 0.44, 0.4), (0.14, 0.12, 0.11), (0.12, 0.1, 0.09))
CINDER = K.pal((0.3, 0.19, 0.17), (0.17, 0.1, 0.1), (0.04, 0.03, 0.03), (0.03, 0.02, 0.02))
DUNE = K.pal((0.6, 0.56, 0.5), (0.42, 0.38, 0.34), (0.12, 0.11, 0.1), (0.1, 0.09, 0.08))
RUST = (0.45, 0.2, 0.1)


def obsidian(seed, edge=0.35, ash=0.6):
    """Black volcanic glass: faint cold sheen, matte ash on up faces and the foot, a hot thread in some breaks."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        shell = 0.5 + 0.5 * np.sin(K.vn(p, 2.2, seed) * 14.0 + p[:, 2] * 6.0)
        col = C.lerp3(np.array((0.03, 0.028, 0.035)), np.array((0.12, 0.11, 0.16)), C.smoothstep(0.55, 1.0, shell) * 0.8)
        crack = (1 - C.smoothstep(0.0, 0.03, np.abs(K.vn(p, 5.0, seed + 1)))) * C.smoothstep(-0.2, 0.3, K.vn(p, 1.4, seed + 2))
        dust = np.clip(C.smoothstep(0.55, 0.9, n[:, 2] + 0.2 * K.vn(p, 6, seed + 3)) * ash + (1 - C.smoothstep(0.0, 0.3, p[:, 2])) * ash, 0, 1)
        col = C.lerp3(col, np.array(ASH_CAP), dust * 0.85)
        hot = crack * edge * (1 - dust)
        col = C.lerp3(col, EMBER * 0.5, hot)
        s.albedo[idx] = col
        s.emit[idx] = np.clip(EMBER[None, :] * hot[:, None], 0, 1)
        s.disp[idx] = -0.004 * crack + 0.006 * dust
        s.rough[idx] = np.clip(0.25 + 0.6 * dust, 0, 1)
        s.fam[idx] = E.FAM_CRYSTAL
        s.flow[idx] = p[:, 2]
    return style


def ashy(pal, seed, glow=0.0, **kw):
    return K.rock(pal, seed, crack_glow=glow, crack_color=EMBER, cap=(ASH_CAP, 0.7, 0.45), **kw)


def slag_heap():
    """Clinker the colony's smelters dumped: glassy charcoal lumps fused together, a few still red inside."""
    b = C.PartBuilder()
    rng = np.random.default_rng(42001)
    b.ellipsoid("Heap", Vector((0, 0, -0.04)), (0.7, 0.55, 0.3), style=ashy(CHARCOAL, 42002, 0.5, crack=0.7), segments=(24, 12),
                deform=C.chiselled(18, 42002, 0.25, squash=(0.5, 1.0)))
    for k in range(9):
        d = polar(rng.uniform(0, 360), rng.uniform(0.1, 0.65))
        s = rng.uniform(0.1, 0.22)
        rock(b, "Lump", (d.x, d.y, 0.15 + s * 0.4 - 0.2 * d.length), (s, s * 0.85, s * 0.7), obsidian(42010 + k, 0.5, 0.5), 42010 + k, planes=8, segments=(12, 8))
    return b


def ash_cairn():
    """Someone stacked pale tuff stones here, the top one stained with sulphur; ash drifted on the windward side."""
    b = C.PartBuilder()
    rng = np.random.default_rng(42101)
    z = 0.0
    for k, (r, h) in enumerate(((0.36, 0.2), (0.3, 0.18), (0.25, 0.17), (0.18, 0.14), (0.13, 0.12))):
        st = ashy(TUFF if k % 2 == 0 else PUMICE, 42110 + k)
        rock(b, "Stone", (rng.uniform(-0.04, 0.04), rng.uniform(-0.04, 0.04), z + h), (r, r * 0.85, h), st, 42110 + k, rot=rz(rng.uniform(0, 180)) @ rx(rng.uniform(-8, 8)), planes=10)
        z += h * 1.75
    b.ellipsoid("Sulphur", Vector((0.0, 0.0, z + 0.02)), (0.09, 0.08, 0.05), style=E.glowing(SULPHUR, 0.15, body=SULPHUR * 0.8, fam=E.FAM_ROCK), segments=(10, 6))
    mound(b, (0.5, 0.42, 0.1), ashy(DUNE, 42120), 42120, 10, at=(0.1, 0.05, 0))
    return b


def cinder_whip():
    """Ash-land flora: tall whip stalks charred black, ember buds at the tips, a woody knot at the root."""
    b = C.PartBuilder()
    rng = np.random.default_rng(42201)
    bark = S.bark((0.04, 0.035, 0.035), (0.22, 0.2, 0.19), 42202, glow=EMBER, glow_amount=0.35, grain=16.0)
    b.ellipsoid("Knot", Vector((0, 0, 0.06)), (0.18, 0.16, 0.12), style=bark, segments=(14, 10), deform=C.chiselled(9, 42203, 0.2))
    for k in range(7):
        yaw = rng.uniform(0, 360)
        h = rng.uniform(0.8, 1.5)
        d = polar(yaw, h * rng.uniform(0.25, 0.45))
        tip = Vector((0, 0, h)) + d
        b.tube("Whip", [Vector((0, 0, 0.08)), Vector((0, 0, h * 0.5)) + d * 0.2, Vector((0, 0, h * 0.85)) + d * 0.65, tip], [0.035, 0.025, 0.016, 0.006],
               sides=6, samples=5, style=bark)
        b.ellipsoid("Bud", tip + Vector((d.x, d.y, 0)) * 0.03, (0.035, 0.035, 0.06), style=E.glowing(EMBER_HOT, 0.8, body=EMBER * 0.5, fam=E.FAM_MEMBRANE), segments=(8, 6))
    mound(b, (0.32, 0.28, 0.07), ashy(CINDER, 42210), 42210, 9, at=(0, 0, 0))
    return b


def ash_coral():
    """A branching growth of pale ash-coral, pores lit from inside; brittle, breaks under a boss."""
    b = C.PartBuilder()
    rng = np.random.default_rng(42301)
    coral = S.bark((0.3, 0.27, 0.25), (0.72, 0.68, 0.62), 42302, glow=EMBER, glow_amount=0.5, grain=26.0)

    def branch(start, d, length, r, depth):
        d = d.normalized()
        end = start + d * length
        b.tube("Branch", [start, start.lerp(end, 0.5) + polar(rng.uniform(0, 360), length * 0.1), end], [r, r * 0.8, r * 0.65], sides=7, samples=4, style=coral)
        if depth == 0:
            b.ellipsoid("Tip", end, (r * 0.9, r * 0.9, r * 0.9), style=coral, segments=(8, 6))
            return
        for k in range(2):
            nd = (d + polar(rng.uniform(0, 360), 0.7) + Z * 0.3).normalized()
            branch(end, nd, length * 0.7, r * 0.7, depth - 1)
    for k in range(3):
        branch(Vector((rng.uniform(-0.1, 0.1), rng.uniform(-0.1, 0.1), 0.0)), polar(k * 120, 0.4) + Z, rng.uniform(0.4, 0.55), 0.07, 2)
    mound(b, (0.35, 0.3, 0.08), ashy(DUNE, 42310), 42310, 9, at=(0, 0, 0))
    return b


def glass_blister():
    """A bubble of black glass that rose and burst as it cooled: a split dome, its broken lip, heat in the hollow."""
    b = C.PartBuilder()
    rng = np.random.default_rng(42401)
    for k in range(7):
        a = k * 51 + rng.uniform(-10, 10)
        d = polar(a, 0.32)
        S.slab(b, "Shell", (d.x, d.y, 0.18), (0.24, 0.07, 0.24), rz(a + 90) @ rx(-rng.uniform(15, 40)), obsidian(42410 + k, 0.3, 0.75), 42410 + k,
               planes=10, segments=(14, 10))
    b.ellipsoid("Hollow", Vector((0, 0, 0.04)), (0.28, 0.26, 0.08), style=K.glow_seam(EMBER, 0.6, body=EMBER * 0.35), segments=(14, 8))
    mound(b, (0.55, 0.48, 0.09), ashy(CINDER, 42420, 0.3), 42420, 10, at=(0, 0, 0))
    return b


def larva_husk():
    """Shed husks of the fire larvae: fat ringed shells split open along the back, one standing half out of the
    cinder, the others lying; a dull ember sheen inside the splits."""
    b = C.PartBuilder()
    rng = np.random.default_rng(42501)
    husk = S.bark((0.12, 0.06, 0.04), (0.46, 0.33, 0.22), 42502, glow=EMBER, glow_amount=0.25, grain=34.0, crust=(ASH_CAP, (0.0, 0.0, 0.0)), crust_amount=0.15)
    lay = ((-0.2, 0.1, 25, 0.0, 0.6), (0.3, -0.15, 140, 0.0, 0.5), (0.05, 0.3, 80, 50.0, 0.45))
    for k, (x, y, yaw, pitch, ln) in enumerate(lay):
        rot = rz(yaw) @ ry(-pitch)
        segs = 6
        for j in range(segs):
            t = j / (segs - 1)
            r = 0.12 * math.sin(math.pi * (0.2 + 0.7 * t)) + 0.04
            p = Vector((x, y, 0.08)) + rot @ Vector(((t - 0.35) * ln, 0, 0))
            b.ellipsoid("Ring", p, (r * 0.55, r, r * 0.85), rot, style=husk, segments=(12, 10),
                        deform=lambda v: Vector((v.x, v.y * (0.8 if v.z > 0.6 else 1.0), v.z if v.z < 0.7 else 0.7 + (v.z - 0.7) * 0.3)))
    mound(b, (0.55, 0.45, 0.07), ashy(CINDER, 42510), 42510, 10, at=(0, 0, 0))
    return b


def ember_mound():
    """A knee-high vent mound: crusted cinder, a glowing mouth, sulphur round the lip (ash and lava levels)."""
    b = C.PartBuilder()
    rng = np.random.default_rng(42601)
    S.pit(b, "Mound", S.throat(CINDER, 42602, EMBER, 0.22, 0.35, 0.08), 0.22, 0.35, 0.08, 0.6)
    b.ellipsoid("Mouth", Vector((0, 0, 0.2)), (0.14, 0.14, 0.06), style=K.glow_seam(EMBER_HOT, 1.0, body=EMBER * 0.6), segments=(12, 6))
    rubble(b, rng, 5, 0.45, 0.65, ashy(CINDER, 42610, 0.4), 42610, size=(0.06, 0.12))
    return b


def bone_arch():
    """Two pairs of ribs of a long-dead giant rising out of the dune and nearly meeting overhead, ash on their backs."""
    b = C.PartBuilder()
    import north_styles3 as T3
    style = T3.horn_bone(42701, dark=(0.22, 0.17, 0.14), light=(0.76, 0.7, 0.6), rime=0.0, rings=9.0)
    for k, (x, h, lean) in enumerate(((-0.28, 1.6, 0.0), (0.25, 1.3, 0.1))):
        for side in (-1, 1):
            pts = [Vector((x, side * 0.6, -0.05)), Vector((x, side * 0.62, h * 0.45)), Vector((x + lean, side * 0.38, h * 0.88)), Vector((x + lean, side * 0.08, h))]
            b.tube("Rib", pts, [0.085, 0.07, 0.045, 0.006], sides=8, samples=6, style=style)
    b.tube("Spine", [Vector((-0.7, 0.0, 0.0)), Vector((-0.2, 0.0, 0.12)), Vector((0.3, 0.02, 0.1)), Vector((0.75, 0.0, -0.02))], [0.08, 0.1, 0.09, 0.05],
           sides=8, samples=5, style=style)
    mound(b, (0.85, 0.75, 0.14), ashy(DUNE, 42710), 42710, 12, at=(0, 0, 0))
    return b


def pumice(seed):
    """Pale pumice full of holes: the pores are dark pits in colour and relief, ash in the bigger ones."""
    base = K.rock(PUMICE, seed, crack=0.25, cap=(ASH_CAP, 0.4, 0.55), strata=5.0)

    def style(s, idx, part):
        base(s, idx, part)
        p = s.p[idx]
        pore = C.smoothstep(0.55, 0.8, K.vn(p, 16, seed + 1)) + 0.7 * C.smoothstep(0.6, 0.85, K.vn(p, 38, seed + 2))
        pore = np.clip(pore, 0, 1)
        s.albedo[idx] = C.lerp3(s.albedo[idx], np.array((0.16, 0.14, 0.12)), pore * 0.85)
        s.disp[idx] = s.disp[idx] - 0.03 * pore
    return style


def pumice_boulder():
    """Two pumice boulders fused where they fell, light enough to float, riddled with pores (a boss climbs it)."""
    b = C.PartBuilder()
    b.ellipsoid("Boulder", Vector((0, 0, 0.3)), (0.55, 0.45, 0.4), rz(20), style=pumice(42801), segments=(22, 14), deform=C.chiselled(16, 42801, 0.2))
    b.ellipsoid("Boulder2", Vector((0.45, -0.25, 0.18)), (0.3, 0.27, 0.24), rz(60), style=pumice(42802), segments=(16, 12), deform=C.chiselled(12, 42802, 0.22))
    mound(b, (0.7, 0.55, 0.08), ashy(DUNE, 42803), 42803, 10, at=(0.1, 0, 0))
    return b


def rust_marker():
    """A colony claim marker gone to rust: a tall post, a dented sign, a dead lamp, ash heaped on its foot."""
    b = C.PartBuilder()
    import north_styles2 as T
    steel = T.company_style(42901, RUST, frosted=0.0)
    paint = T.company_style(42902, stripe=True, frosted=0.0)
    b.tube("Post", [Vector((0, 0, -0.05)), Vector((0.02, 0, 0.8)), Vector((0.06, 0.01, 1.5))], [0.045, 0.04, 0.035], sides=6, samples=4, style=steel)
    S.slab(b, "Sign", (0.2, -0.03, 1.2), (0.22, 0.025, 0.15), rz(0) @ ry(-8), paint, 42903, segments=(12, 6), deform=E.boxy(42903, 0.25, 3, 0.15))
    b.ellipsoid("Lamp", Vector((0.06, 0.01, 1.56)), (0.06, 0.06, 0.05), style=E.glowing(EMBER_HOT, 0.25, body=np.array((0.25, 0.2, 0.15)), fam=E.FAM_METAL), segments=(10, 6))
    mound(b, (0.32, 0.28, 0.12), ashy(DUNE, 42910), 42910, 10, at=(0, 0, 0))
    return b


def tuff_fin():
    """A fin of layered tuff the wind has cut thin, sharp crest, a hole low down."""
    b = C.PartBuilder()
    st = S.sandstone(TUFF, 43001, pale=(0.62, 0.58, 0.52), layers=18.0, scour=0.04)
    b.ellipsoid("Fin", Vector((0, 0, 0.55)), (0.6, 0.14, 0.7), rz(10), style=st, segments=(22, 16),
                deform=lambda v: Vector((v.x * (1 - 0.3 * v.z), v.y * (1 - 0.6 * max(v.z, 0)), v.z + 0.15 * math.sin(4 * v.x) * max(v.z, 0))))
    mound(b, (0.6, 0.3, 0.1), ashy(DUNE, 43002), 43002, 10, at=(0, 0, 0))
    return b


def sand_skull():
    """The skull of something huge, half drowned in the dune: a long snout, two swept horns, empty sockets."""
    b = C.PartBuilder()
    import north_styles3 as T3
    style = T3.horn_bone(43101, dark=(0.2, 0.16, 0.13), light=(0.76, 0.7, 0.6), rime=0.0, rings=18.0)
    skull = S.bark((0.3, 0.26, 0.22), (0.72, 0.67, 0.58), 43102, grain=8.0)
    b.ellipsoid("Cranium", Vector((0, 0.15, 0.12)), (0.38, 0.45, 0.3), rx(-10), style=skull, segments=(20, 14), deform=C.chiselled(14, 43102, 0.12))
    b.ellipsoid("Snout", Vector((0, -0.35, 0.06)), (0.2, 0.4, 0.15), rx(8), style=skull, segments=(16, 12), deform=C.chiselled(12, 43103, 0.15))
    dark = E.stone(K.pal((0.05, 0.04, 0.035), (0.03, 0.025, 0.02), (0.01, 0.01, 0.01), (0.0, 0.0, 0.0)), 43104, crack=0.0, strata=0.0)
    for x in (-0.18, 0.18):
        b.ellipsoid("Socket", Vector((x, -0.08, 0.24)), (0.09, 0.07, 0.07), style=dark, segments=(10, 8))
        b.tube("Horn", [Vector((x * 1.3, 0.3, 0.25)), Vector((x * 2.6, 0.55, 0.45)), Vector((x * 3.4, 0.9, 0.55)), Vector((x * 3.2, 1.15, 0.4))],
               [0.08, 0.06, 0.035, 0.005], sides=8, samples=5, style=style)
    mound(b, (0.75, 0.75, 0.14), ashy(DUNE, 43110), 43110, 12, at=(0, 0.2, 0))
    return b


PROP = dict(tris=1100, voxel=0.009, smoothing=1)
GLASS = dict(families=("crystal", "rock"), sharp=34)
FLORA = dict(families=("membrane", "rock"))
PROPS = {
    "Decor_SlagHeap": dict(fn=slag_heap, **GLASS, **PROP),
    "Decor_AshCairn": dict(fn=ash_cairn, **PROP),
    "Flora_CinderWhip": dict(fn=cinder_whip, sway=1.4, **FLORA, **PROP),
    "Flora_AshCoral": dict(fn=ash_coral, sway=0.9, **FLORA, **PROP),
    "Decor_GlassBlister": dict(fn=glass_blister, **GLASS, **PROP),
    "Decor_LarvaHusk": dict(fn=larva_husk, **FLORA, **PROP),
    "Decor_EmberMound": dict(fn=ember_mound, **PROP),
    "Decor_BoneArch": dict(fn=bone_arch, **FLORA, **PROP),
    "Decor_PumiceBoulder": dict(fn=pumice_boulder, **PROP),
    "Decor_RustMarker": dict(fn=rust_marker, **PROP),
    "Decor_TuffFin": dict(fn=tuff_fin, **PROP),
    "Decor_SandSkull": dict(fn=sand_skull, **FLORA, **PROP),
}

if __name__ == "__main__":
    rb.run(rb.C2, PROPS, "C2_Props")
