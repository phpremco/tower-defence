"""Round C2-F8a, Ashen Reach look kit 1: three decor props and the landmarks of levels 1 to 5. Round-17 format
(env_kit2.run_assets): Exports/Env/AshenReach/Ash_<Asset>/ with FBX, the four 512 prop maps and a report; pivot on the
ground, one material each, the front on Blender's -y. Matte, layered and sharp-edged (the alien design rule): nothing
glossy or round except the obsidian's glass faces.

Decor (one cell, the PropKind each stands in for is in BlenderEnvironmentCatalog's Ashen Reach row):
- Decor_AshPillar (Column): a leaning chimney of welded ash beds, a hooked spur near the top, a dim ember throat.
- Decor_GlassShard (Spike, IceShard): a fan of curved black-glass blades with serrated spines, ash at the foot.
- Decor_Vent (Scree): a low cracked fumarole crust with three glowing mouths and a pale sulphur rim.

Landmarks (about 5 units across; placed by a level's LookSpec.Landmark, scale about 1):
- Landmark_AshChimneys (C2_01 Ashfall Landing): three tall ash chimneys and a broken stump on one mound.
- Landmark_PumiceArch (C2_02 Pumice Flats): a twisted arch of pale pitted pumice that ends in a hooked horn.
- Landmark_GlassWave (C2_03 Glassdune Pass): black glass fins breaking out of a dune like a frozen wave crest.
- Landmark_LarvaHive (C2_04 Cinderwall): a cinder cone riddled with glowing larva burrows, half-buried egg pods.
- Landmark_ObsidianSpire (C2_05 Smoke Causeway): a split black-glass monolith on a cooled lava foot, a hot seam.

Round C2-L2 adds the landmarks of levels 6 to 10 (table LANDMARKS2, --part landmarks2):
- Landmark_KilnStacks (C2_06 Kiln Run): four grown slag kilns in a row, a glowing door slit in each, frozen slag runs.
- Landmark_BrokenHearth (C2_07 Hearthbreak): a ring of basalt slabs broken open, a hot seam in the break, rime on one side.
- Landmark_DuneSails (C2_08 Shifting Sea): four raked, bone-pale stone sails with glass edges, half buried in a dune.
- Landmark_SinkRing (C2_09 Sinkhole Basin): leaning slabs and stone teeth round a dark sink, sand running in.
- Landmark_Waystones (C2_10 Ashen Crossroads): three leaning menhirs that all but touch, an ember seam each, a slag cairn.

Batch C2-L3 adds the landmarks of levels 11 to 15 (table LANDMARKS3, --part landmarks3):
- Landmark_QuotaRig (C2_11 Quota Ridge): a colony drill derrick on a rust-streaked mound, hopper, chute, ore spoil, a work lamp.
- Landmark_FurnaceCrown (C2_12 Furnace Wells): seven jagged slag fingers hooked over a glowing lava well, pale ash on them.
- Landmark_DuneRibs (C2_13 Dune Sea): serrated, spurred ribs of a huge creature arching out of a red dune, its spine half buried.
- Landmark_CraterRim (C2_14 Twin Calderas): a broken arc of layered tuff crater wall, jagged crest, hot fissures inside.
- Landmark_GlassStair (C2_15 Obsidian Steps): hexagonal black-glass columns rising as a stair, dim violet edges, ash on the treads.

Batch C2-L4 adds the landmarks of levels 16 to 19 (table LANDMARKS4, --part landmarks4):
- Landmark_AshRing (C2_16 Ash Ring): a broken henge of leaning welded-ash stones round a cracked floor, two fallen, one lintel.
- Landmark_EmberFan (C2_17 Ember Delta): ropey charcoal lava fingers fanning from a cracked vent mound, orange seams, a hot core.
- Landmark_Crucible (C2_18 Smelter's Hollow): a tipped, riveted, rusted crucible on a broken stone cradle, a frozen slag pour.
- Landmark_GlassMonolith (C2_19 Black Glass Mesa): a wide black-glass slab split into two leaning halves, red-hot inside, its top fallen.

Batch C2-L5 adds the landmark of level 20 (table LANDMARKS5, --part landmarks5):
- Landmark_BroodSpire (C2_20 Matriarch's Caldera): a hooked black-glass claw caged by curling cinder ribs, ember seams,
  a clutch of ridged leathery egg pods half sunk in a cinder mound at its foot (two split open and empty), glass and ash.

Run: blender --background --factory-startup --python Tools/Blender/build_env_ashen_marks.py -- --preview <dir>
     [--part decor|landmarks|landmarks2|landmarks3|landmarks4|landmarks5|all] [--only Decor_Vent] [--norender]
     [--turn (landmarks2/3/4/5: turnarounds + loose-part log)]
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import common as C  # noqa: E402
import env_kit as E  # noqa: E402
import env_kit2 as K  # noqa: E402
import s5_kit as S  # noqa: E402

CONT = K.Continent("AshenReach", "Ash", {})

EMBER = np.array((1.0, 0.45, 0.12))
EMBER_HOT = np.array((1.0, 0.72, 0.35))
SULPHUR = np.array((0.78, 0.74, 0.42))
PALE_GOLD = np.array((1.0, 0.86, 0.6))
ASH_CAP = (0.5, 0.48, 0.46)

ASH_TUFF = K.pal((0.48, 0.46, 0.44), (0.3, 0.28, 0.27), (0.08, 0.07, 0.07), (0.06, 0.05, 0.05))
CHARCOAL = K.pal((0.2, 0.18, 0.18), (0.11, 0.1, 0.1), (0.03, 0.03, 0.03), (0.02, 0.02, 0.02))
PUMICE = K.pal((0.66, 0.62, 0.56), (0.48, 0.44, 0.4), (0.14, 0.12, 0.11), (0.12, 0.1, 0.09))
CINDER = K.pal((0.3, 0.19, 0.17), (0.17, 0.1, 0.1), (0.04, 0.03, 0.03), (0.03, 0.02, 0.02))
VENT_CRUST = K.pal((0.36, 0.27, 0.24), (0.22, 0.15, 0.14), (0.05, 0.04, 0.04), (0.04, 0.03, 0.03))
DUNE = K.pal((0.6, 0.56, 0.5), (0.42, 0.38, 0.34), (0.12, 0.11, 0.1), (0.1, 0.09, 0.08))


def rz(deg):
    return K.rz(deg)


# ------------------------------------------------------------------------------------------------ styles

def chimney_style(seed, glow=EMBER, rings=11.0, sulphur=0.0, pal=None):
    """Ash welded in growth rings round a tube; charcoal bands; the throat glows, the very mouth is a dark hole."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        t, radius, dist = C.tube_param(part, p)
        # Uneven growth: the rings wander and thin out, so the tube reads as grown, not turned on a lathe.
        ring = 0.5 + 0.5 * np.sin(t * rings * 2 * math.pi + 3.5 * K.vn(p, 1.6, seed) + 1.2 * K.vn(p, 7, seed + 5))
        band = C.smoothstep(0.82, 0.97, ring) * C.smoothstep(-0.3, 0.4, K.vn(p, 2.5, seed + 6))
        stone = pal or ASH_TUFF
        col = C.lerp3(stone["side"], stone["top"], C.smoothstep(-0.3, 0.7, n[:, 2]))
        col = col * (0.82 + 0.25 * ring)[:, None] * (1 + 0.15 * K.vn(p, 22, seed + 1))[:, None]
        col = C.lerp3(col, CHARCOAL["side"], band * 0.5)
        stain = C.smoothstep(0.62, 0.86, t) * (1 - C.smoothstep(0.86, 0.9, t)) * C.smoothstep(-0.2, 0.4, K.vn(p, 5, seed + 7))
        col = C.lerp3(col, SULPHUR * 0.8, stain * sulphur)
        pores = 1 - C.smoothstep(0.0, 0.06, np.abs(K.vn(p, 40, seed + 2)))
        col = C.lerp3(col, CHARCOAL["bottom"], pores * 0.5)
        throat = C.smoothstep(0.86, 0.96, t) * (1 - C.smoothstep(0.975, 1.0, t))
        hole = C.smoothstep(0.98, 1.0, t)
        col = C.lerp3(col, glow * 0.55, throat)
        col = C.lerp3(col, np.array((0.02, 0.015, 0.015)), hole)
        s.albedo[idx] = col
        s.emit[idx] = np.clip(glow[None, :] * (throat * 0.8)[:, None], 0, 1)
        s.disp[idx] = 0.012 * ring - 0.006 * pores - 0.01 * band + 0.01 * K.vn(p, 9, seed + 8)
        s.rough[idx] = 0.92
        s.fam[idx] = E.FAM_ROCK
        s.flow[idx] = t * C.axis_length(part)
    return style


def spur_style(seed):
    """A hooked bone-like spur crusted in ash: pale at the root, charcoal at the barb."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        t, radius, dist = C.tube_param(part, p)
        col = C.lerp3(ASH_TUFF["top"] * 0.95, CHARCOAL["side"], C.smoothstep(0.3, 1.0, t))
        col = col * (0.85 + 0.2 * K.vn(p, 30, seed))[:, None]
        s.albedo[idx] = col
        s.emit[idx] = 0.0
        s.disp[idx] = -0.003 * (1 - C.smoothstep(0.0, 0.08, np.abs(((t * 7) % 1.0) - 0.5) - 0.4))
        s.rough[idx] = 0.85
        s.fam[idx] = E.FAM_CHITIN
        s.flow[idx] = t * C.axis_length(part)
    return style


def obsidian_style(seed, edge_glow=EMBER, edge=0.35, ash=0.6, sheen=(0.12, 0.11, 0.16)):
    """Black volcanic glass: smooth faces with a faint cold sheen, matte ash settled on the up faces and the foot,
    a hot thread along some breaks."""
    sheen = np.asarray(sheen)

    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        shell = 0.5 + 0.5 * np.sin(K.vn(p, 2.2, seed) * 14.0 + p[:, 2] * 6.0)
        col = C.lerp3(np.array((0.03, 0.028, 0.035)), sheen, C.smoothstep(0.55, 1.0, shell) * 0.8)
        crack = (1 - C.smoothstep(0.0, 0.03, np.abs(K.vn(p, 5.0, seed + 1)))) * C.smoothstep(-0.2, 0.3, K.vn(p, 1.4, seed + 2))
        hot = crack * edge
        lying = C.smoothstep(0.55, 0.9, n[:, 2] + 0.2 * K.vn(p, 6, seed + 3)) * ash
        foot = (1 - C.smoothstep(0.0, 0.35, p[:, 2])) * ash
        dust = np.clip(lying + foot, 0, 1)
        col = C.lerp3(col, edge_glow * 0.5, hot)
        col = C.lerp3(col, np.array(ASH_CAP) * (0.85 + 0.2 * K.vn(p, 25, seed + 4))[:, None], dust)
        s.albedo[idx] = col
        s.emit[idx] = np.clip(edge_glow[None, :] * (hot * (1 - dust))[:, None], 0, 1)
        s.disp[idx] = 0.002 * shell - 0.004 * crack + 0.006 * dust
        s.rough[idx] = np.clip(0.16 + 0.75 * dust + 0.1 * crack, 0.1, 1)
        s.fam[idx] = E.FAM_CRYSTAL
        s.flow[idx] = p[:, 2]
    return style


def pumice_style(seed):
    """Pale pumice: deep round pits everywhere, faint rust stains running down, ember in the deepest pits low down."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        col = C.chitin_gradient(n, PUMICE["top"], PUMICE["side"], PUMICE["bottom"])
        pit = 1 - C.smoothstep(0.0, 0.18, np.abs(K.vn(p, 26, seed)) ** 0.7)
        big = 1 - C.smoothstep(0.0, 0.22, np.abs(K.vn(p, 9, seed + 1)) ** 0.7)
        stain = C.smoothstep(0.2, 0.7, K.vn(p * np.array((3.0, 3.0, 0.4)), 4, seed + 2)) * C.smoothstep(-0.5, 0.2, -n[:, 2] + 0.3)
        col = col * (0.9 + 0.15 * K.vn(p, 14, seed + 3))[:, None]
        col = C.lerp3(col, np.array((0.42, 0.3, 0.22)), stain * 0.45)
        col = C.lerp3(col, PUMICE["seam"], np.clip(pit * 0.6 + big * 0.8, 0, 1))
        hot = big * (1 - C.smoothstep(0.1, 0.8, p[:, 2])) * C.smoothstep(0.3, 0.6, K.vn(p, 3, seed + 4))
        col = C.lerp3(col, EMBER * 0.55, hot)
        s.albedo[idx] = col
        s.emit[idx] = np.clip(EMBER[None, :] * (hot * 0.8)[:, None], 0, 1)
        s.disp[idx] = -0.008 * pit - 0.016 * big
        s.rough[idx] = 0.95
        s.fam[idx] = E.FAM_ROCK
        s.flow[idx] = p[:, 2]
    return style


def bone_dune_style(seed):
    """Pale glass-dune sand: soft ripples, lee faces a little darker, black glass grit in the troughs."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        ripple = 0.5 + 0.5 * np.sin(p[:, 1] * 30 + 0.8 * np.sin(p[:, 0] * 3) + 2 * K.vn(p, 1.5, seed))
        lee = C.smoothstep(0.1, 0.6, n[:, 1])
        grit = C.smoothstep(0.55, 0.8, K.vn(p, 45, seed + 1)) * (1 - ripple)
        col = C.lerp3(DUNE["side"], DUNE["top"], C.smoothstep(-0.2, 0.8, n[:, 2]))
        col = col * (0.88 + 0.14 * ripple)[:, None] * (1 - 0.2 * lee)[:, None]
        col = C.lerp3(col, np.array((0.05, 0.045, 0.05)), grit * 0.8)
        s.albedo[idx] = col
        s.emit[idx] = 0.0
        s.disp[idx] = 0.005 * ripple * (1 - lee)
        s.rough[idx] = 0.95 - 0.5 * grit
        s.fam[idx] = E.FAM_ROCK
        s.flow[idx] = p[:, 1]
    return style


def smooth(v):
    return v


# ------------------------------------------------------------------------------------------------ decor

def ash_pillar():
    b = C.PartBuilder()
    rng = np.random.default_rng(4101)
    S.slab(b, "Foot", (0.0, 0.0, 0.05), (0.42, 0.36, 0.16), rz(20), K.rock(ASH_TUFF, 4102, cap=(ASH_CAP, 0.8, 0.4)), 4102,
           planes=12, depth=0.25, segments=(20, 10))
    pts = [Vector((0, 0, 0.0)), Vector((0.05, 0.03, 0.4)), Vector((0.02, -0.03, 0.8)), Vector((0.12, 0.0, 1.15)),
           Vector((0.22, 0.04, 1.5)), Vector((0.24, 0.0, 1.78))]
    b.tube("Chimney", pts, [0.3, 0.19, 0.23, 0.14, 0.17, 0.2], sides=11, samples=6, style=chimney_style(4110, rings=7.0), cap=0.05)
    for i, (z, deg) in enumerate(((0.45, 30), (0.9, 200), (1.3, 110))):
        a = math.radians(deg)
        out = Vector((math.cos(a), math.sin(a), 0))
        c = Vector((0.05 + 0.1 * z, 0.0, z))
        b.ellipsoid("Bed", c + out * 0.05, (0.27, 0.2, 0.07), rz(deg) @ Matrix.Rotation(math.radians(12), 3, "X"),
                    style=K.rock(ASH_TUFF, 4120 + i, cap=(ASH_CAP, 0.9, 0.3)), segments=(18, 8), deform=C.chiselled(9, 4120 + i, 0.4))
        b.tube("Spur", [c + out * 0.14, c + out * 0.36 + Vector((0, 0, 0.1)), c + out * 0.46 + Vector((0, 0, 0.34)),
                        c + out * 0.36 + Vector((0, 0, 0.46))], [0.06, 0.04, 0.024, 0.004], sides=7,
               style=spur_style(4130 + i), cap=0.2)
    return b


def glass_shard():
    b = C.PartBuilder()
    rng = np.random.default_rng(4201)
    S.slab(b, "Foot", (0.0, 0.0, 0.03), (0.34, 0.3, 0.1), rz(0), K.rock(CHARCOAL, 4202, cap=(ASH_CAP, 1.0, 0.2)), 4202,
           planes=10, depth=0.3, segments=(18, 8))
    for i in range(5):
        a = i / 5 * 2 * math.pi + rng.uniform(-0.3, 0.3)
        out = Vector((math.cos(a), math.sin(a), 0))
        h = rng.uniform(0.55, 1.0) * (1.35 if i == 0 else 1.0)
        base = out * rng.uniform(0.02, 0.12)
        b.shard("Blade", base, out * rng.uniform(0.25, 0.5) + Vector((0, 0, 1.0)), rng.uniform(0.08, 0.12), h, sides=5,
                twist=rng.uniform(-0.6, 0.6), flute=0.35, bend=out * (0.25 * h) + Vector((0, 0, -0.05 * h)),
                profile=lambda t: (1.0 - t) ** 0.9 * (0.7 + 0.3 * min(1.0, t * 6)) * (1 + 0.18 * math.sin(t * 22)),
                style=obsidian_style(4210 + i, EMBER_HOT, edge=0.4, ash=0.5))
    return b


def vent():
    b = C.PartBuilder()
    rng = np.random.default_rng(4301)
    S.slab(b, "Crust", (0.0, 0.0, 0.02), (0.48, 0.42, 0.16), rz(15),
           S.cracked(CINDER, 4302, EMBER, amount=0.45, scale=5.0, width=0.05), 4302, planes=14, depth=0.25,
           squash=(0.55, 1.0), segments=(24, 12))
    for i in range(3):
        a = i / 3 * 2 * math.pi + rng.uniform(-0.4, 0.4)
        out = Vector((math.cos(a), math.sin(a), 0))
        c = out * rng.uniform(0.12, 0.26) + Vector((0, 0, 0.1))
        h = rng.uniform(0.1, 0.2)
        lean = out * rng.uniform(0.02, 0.05)
        b.tube("Cone", [c - Vector((0, 0, 0.05)), c + lean * 0.5 + Vector((0, 0, h * 0.55)), c + lean + Vector((0, 0, h))],
               [0.2, 0.1, 0.075], sides=11, style=chimney_style(4310 + i, EMBER_HOT, rings=3.0, sulphur=0.8, pal=VENT_CRUST), cap=0.05)
    return b


# ------------------------------------------------------------------------------------------------ landmarks

def ragged_mouth(b, top, axis, radius, seed, rng, broken=False):
    """Breaks a chimney's flat cap: chiselled lumps of ash round the mouth at uneven heights, welded by the remesh
    into one torn crater edge (Remco: no square-cut ends); a broken stump keeps fewer and lower ones, open on one side."""
    axis = axis.normalized()
    side = axis.cross(Vector((0, 0, 1)) if abs(axis.z) < 0.9 else Vector((1, 0, 0))).normalized()
    other = axis.cross(side).normalized()
    count = 7 if broken else 10
    for k in range(count):
        a = 2 * math.pi * (k + rng.uniform(-0.2, 0.2)) / count
        if broken and 0.6 < a < 2.2:
            continue
        out = side * math.cos(a) + other * math.sin(a)
        # Slumped over the rim, overlapping: one torn edge, not a crown of separate stones.
        rise = rng.uniform(-0.16, 0.1) * (0.6 if broken else 1.0)
        c = top + out * radius * 0.98 + axis * rise
        size = radius * rng.uniform(0.42, 0.6)
        b.ellipsoid("Lip", c, (size, size * 0.75, size * rng.uniform(0.45, 0.7)), rz(math.degrees(a)),
                    style=K.rock(ASH_TUFF, seed + k, cap=(ASH_CAP, 0.9, 0.3)), segments=(14, 8),
                    deform=C.chiselled(10, seed + k, 0.35))


def ash_chimneys():
    b = C.PartBuilder()
    rng = np.random.default_rng(5101)
    S.slab(b, "Mound", (0.0, 0.2, 0.1), (2.3, 1.7, 0.45), rz(10), K.rock(ASH_TUFF, 5102, strata=10.0, cap=(ASH_CAP, 0.9, 0.3)),
           5102, planes=22, depth=0.25, squash=(0.6, 1.0), segments=(32, 12))
    stacks = ((-0.9, 0.4, 4.6, 0.62, (0.18, 0.06)), (0.55, 0.65, 3.7, 0.55, (-0.12, 0.08)), (1.35, -0.3, 2.6, 0.48, (0.2, -0.1)))
    for i, (x, y, h, r, lean) in enumerate(stacks):
        pts = []
        for k in range(6):
            t = k / 5
            sway = 0.08 * math.sin(t * 3 + i)
            pts.append(Vector((x + lean[0] * h * t * t + sway, y + lean[1] * h * t * t, 0.2 + h * t)))
        radii = [r * (1.15 - 0.45 * (k / 5)) * (1.0 + 0.12 * ((k + i) % 2)) for k in range(6)]
        radii[-1] = radii[-2] * 1.3
        b.tube("Chimney", pts, radii, sides=14, samples=6, style=chimney_style(5110 + i), cap=0.05)
        ragged_mouth(b, pts[-1], pts[-1] - pts[-2], radii[-1], 5180 + 10 * i, rng)
        for j in range(3):
            t = 0.35 + 0.22 * j
            c = pts[0].lerp(pts[-1], t)
            a = math.radians(rng.uniform(0, 360))
            out = Vector((math.cos(a), math.sin(a), 0))
            rr = r * (1.1 - 0.45 * t)
            b.ellipsoid("Bed", c, (rr * 1.35, rr * 1.2, 0.09), rz(rng.uniform(0, 180)),
                        style=K.rock(ASH_TUFF, 5120 + 5 * i + j, cap=(ASH_CAP, 0.9, 0.3)), segments=(20, 8),
                        deform=C.chiselled(12, 5120 + 5 * i + j, 0.3))
            if j < 2:
                hook = [c + out * rr * 0.9, c + out * (rr + 0.4) + Vector((0, 0, 0.25)), c + out * (rr + 0.55) + Vector((0, 0, 0.7)),
                        c + out * (rr + 0.4) + Vector((0, 0, 0.85))]
                b.tube("Spur", hook, [0.1, 0.07, 0.04, 0.006], sides=8, style=spur_style(5140 + 3 * i + j), cap=0.2)
    # The broken stump: a short chimney snapped off, its glow open to the sky.
    b.tube("Stump", [Vector((-0.2, -0.9, 0.1)), Vector((-0.18, -0.92, 0.7)), Vector((-0.15, -0.9, 1.05))],
           [0.5, 0.42, 0.45], sides=14, style=chimney_style(5160, rings=6.0), cap=0.05)
    ragged_mouth(b, Vector((-0.15, -0.9, 1.05)), Vector((0.03, 0.02, 0.35)), 0.45, 5230, rng, broken=True)
    for i in range(6):
        a = rng.uniform(math.pi, 2 * math.pi)
        r = rng.uniform(1.6, 2.4)
        size = rng.uniform(0.15, 0.32)
        S.slab(b, "Rubble", (math.cos(a) * r, 0.2 + math.sin(a) * r * 0.6, size * 0.35), (size, size * 0.8, size * 0.5),
               rz(rng.uniform(0, 360)), K.rock(ASH_TUFF, 5170 + i, cap=(ASH_CAP, 0.8, 0.3)), 5170 + i, planes=8, depth=0.3,
               segments=(12, 6))
    return b


def pumice_arch():
    b = C.PartBuilder()
    rng = np.random.default_rng(5201)
    for i, (x, y, rx_, ry_) in enumerate(((-1.5, 0.1, 1.0, 0.85), (1.45, 0.35, 0.9, 0.8))):
        S.slab(b, "Foot", (x, y, 0.15), (rx_, ry_, 0.45), rz(25 * i), pumice_style(5202 + i), 5202 + i, planes=16,
               depth=0.25, squash=(0.6, 1.0), segments=(26, 12))
    # The span: a thick twisting rope of pumice from one foot over to the other, then curling up into a hooked horn.
    pts = [Vector((-1.6, 0.1, 0.1)), Vector((-1.4, 0.05, 1.4)), Vector((-0.8, -0.1, 2.6)), Vector((0.1, 0.0, 3.05)),
           Vector((0.95, 0.2, 2.5)), Vector((1.4, 0.35, 1.3)), Vector((1.5, 0.35, 0.2))]
    radii = [0.78, 0.62, 0.5, 0.42, 0.48, 0.58, 0.72]
    b.tube("Span", pts, radii, sides=16, samples=7, style=pumice_style(5210), cap=0.3)
    # A second, thinner strand winds round the first: the arch was grown in a twist.
    twist = []
    for k, p in enumerate(pts):
        a = k / (len(pts) - 1) * 2.6 * math.pi
        r = radii[k] * 0.95
        twist.append(p + Vector((0.35 * r * math.cos(a), r * math.sin(a), 0.6 * r * math.cos(a))))
    b.tube("Strand", twist, [r * 0.42 for r in radii], sides=12, samples=7, style=pumice_style(5215), cap=0.3)
    horn = [Vector((0.2, 0.0, 3.3)), Vector((0.05, -0.15, 3.8)), Vector((-0.35, -0.25, 4.1)), Vector((-0.7, -0.15, 3.95)),
            Vector((-0.8, 0.0, 3.6))]
    b.tube("Horn", horn, [0.34, 0.26, 0.17, 0.09, 0.01], sides=12, samples=6, style=pumice_style(5220), cap=0.2)
    # Knots where the rope twists, and a crest of hooked pumice fins along the top: it was grown, not worn.
    for i, t in enumerate((0.18, 0.42, 0.8)):
        k = int(t * (len(pts) - 1))
        c = pts[k].lerp(pts[k + 1], (t * (len(pts) - 1)) % 1.0) + Vector((0.0, -0.25, 0.0))
        S.slab(b, "Knot", tuple(c), (0.5, 0.42, 0.45), rz(rng.uniform(0, 180)), pumice_style(5230 + i), 5230 + i,
               planes=11, depth=0.35, segments=(20, 10))
    for i, (x, z, lean) in enumerate(((-1.25, 2.0, -0.6), (-0.75, 2.75, -0.35), (-0.2, 3.1, -0.1), (0.55, 2.95, 0.3),
                                      (1.05, 2.2, 0.55))):
        b.shard("Fin", Vector((x, 0.0, z - 0.15)), Vector((lean, -0.25, 1.0)), 0.26, 1.15, sides=5, flute=0.35, twist=0.6,
                bend=Vector((lean * 0.4, 0.0, -0.1)), style=pumice_style(5235 + i))
    for i in range(8):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(1.9, 2.6)
        size = rng.uniform(0.12, 0.28)
        S.slab(b, "Crumb", (math.cos(a) * r, math.sin(a) * r * 0.65, size * 0.35), (size, size * 0.85, size * 0.6),
               rz(rng.uniform(0, 360)), pumice_style(5240 + i), 5240 + i, planes=8, depth=0.3, segments=(12, 6))
    return b


def glass_wave():
    b = C.PartBuilder()
    rng = np.random.default_rng(5301)
    # The dune it breaks out of: a long rounded drift (no straight edge anywhere), its crest behind the fins.
    b.ellipsoid("Dune", Vector((0.0, 0.2, -0.25)), (2.7, 1.55, 1.05), style=bone_dune_style(5302), segments=(56, 20), deform=smooth)
    for i, (x, y, r) in enumerate(((-1.9, -0.5, 0.9), (1.8, -0.4, 1.0))):
        b.ellipsoid("Drift", Vector((x, y, -0.15)), (r, r * 0.75, 0.48), rz(30 * (1 - 2 * i)), style=bone_dune_style(5303 + i),
                    segments=(32, 12), deform=smooth)
    # The fins: curved blades rising out of the dune's back and leaning over its front like a breaking crest.
    for i in range(7):
        u = (i + 0.5) / 7 - 0.5
        x = u * 4.0 + rng.uniform(-0.12, 0.12)
        h = (2.9 - 3.2 * u * u) * rng.uniform(0.85, 1.1)
        base = Vector((x, 0.35 + rng.uniform(-0.1, 0.15), 0.2))
        b.shard("Fin", base, Vector((rng.uniform(-0.08, 0.08), 0.15, 1.0)), rng.uniform(0.36, 0.5), h, sides=6,
                twist=rng.uniform(-0.5, 0.5), flute=0.42, bend=Vector((0, -0.55 * h, -0.08 * h)),
                profile=lambda t: (1.0 - t) ** 0.75 * (0.65 + 0.35 * min(1.0, t * 5)),
                style=obsidian_style(5310 + i, PALE_GOLD, edge=0.55, ash=0.35, sheen=(0.14, 0.15, 0.19)))
    for i in range(10):
        x = rng.uniform(-2.2, 2.2)
        y = rng.uniform(-1.2, -0.3)
        length = rng.uniform(0.3, 0.7)
        a = math.radians(rng.uniform(0, 360))
        b.shard("Splinter", Vector((x, y, 0.05)), Vector((math.cos(a) * 0.5, math.sin(a) * 0.5, 1.0)), rng.uniform(0.07, 0.12),
                length, sides=5, flute=0.3, style=obsidian_style(5330 + i, PALE_GOLD, edge=0.3, ash=0.5))
    return b


HIVE_Z = (-0.05, 0.5, 1.1, 1.65, 2.1, 2.35)
HIVE_R = (2.45, 2.0, 1.45, 0.95, 0.55, 0.38)


def hive_radius(z):
    """The cone's radius at height z (the tube runs nearly straight between its rings)."""
    return float(np.interp(z, HIVE_Z, HIVE_R))


def larva_hive():
    b = C.PartBuilder()
    rng = np.random.default_rng(5401)
    b.tube("Cone", [Vector((0, 0, z)) for z in HIVE_Z], HIVE_R, sides=28, samples=4,
           style=S.cracked(CINDER, 5402, EMBER, amount=0.35, scale=2.6, width=0.05), cap=0.2)
    S.slab(b, "Shoulder", (1.0, 0.8, 0.5), (1.1, 0.95, 0.75), rz(30), S.cracked(CINDER, 5403, EMBER, amount=0.3, scale=3.0),
           5403, planes=16, depth=0.25, segments=(26, 12))
    # Ribs: ridges that run down the cone like the seams of a shell.
    for i in range(7):
        a = math.radians(i * 51 + rng.uniform(-8, 8))
        out = Vector((math.cos(a), math.sin(a), 0))
        pts = [out * (hive_radius(z) - 0.03) + Vector((0, 0, z)) for z in (2.15, 1.5, 0.8, 0.12)]
        b.tube("Rib", pts, [0.07, 0.12, 0.13, 0.08], sides=7, style=K.rock(CINDER, 5410 + i, crack=0.8, cap=(ASH_CAP, 0.6, 0.5)),
               cap=0.3, flatten=0.6)
    # Burrow mouths between the ribs; the larvae's light inside.
    for i, (deg, z) in enumerate(((25, 0.5), (80, 1.1), (140, 0.35), (200, 0.9), (255, 0.45), (310, 1.3), (350, 0.3))):
        a = math.radians(deg)
        out = Vector((math.cos(a), math.sin(a), 0))
        c = out * hive_radius(z) + Vector((0, 0, z))
        S.slab(b, "Lip", tuple(c - out * 0.06), (0.46, 0.4, 0.22), rz(deg) @ Matrix.Rotation(math.radians(55), 3, "Y"),
               K.rock(CINDER, 5420 + i, crack=0.4), 5420 + i, planes=10, depth=0.3, segments=(16, 8))
        b.ellipsoid("Mouth", c + out * 0.16 + Vector((0, 0, 0.05)), (0.34, 0.28, 0.13),
                    rz(deg) @ Matrix.Rotation(math.radians(55), 3, "Y"),
                    style=S.molten(EMBER_HOT, 5430 + i, crust=0.4, crust_col=(0.02, 0.012, 0.01), scale=9.0), segments=(14, 8))
    # The cone's crater: a molten throat where the brood is warmest.
    b.ellipsoid("Crater", Vector((0, 0, HIVE_Z[-1] - 0.02)), (HIVE_R[-1] * 1.1, HIVE_R[-1] * 1.1, 0.1),
                style=S.molten(EMBER_HOT, 5450, crust=0.35, crust_col=(0.02, 0.012, 0.01), scale=6.0), segments=(20, 8))
    # Egg pods half-buried at the foot: ribbed, matte, a seam of light.
    for i in range(5):
        a = math.radians(rng.uniform(160, 380))
        out = Vector((math.cos(a), math.sin(a), 0))
        c = out * (hive_radius(0.0) + rng.uniform(0.05, 0.2)) + Vector((0, 0, 0.12))
        b.ellipsoid("Pod", c, (0.22, 0.2, 0.3), rz(rng.uniform(0, 360)) @ Matrix.Rotation(math.radians(rng.uniform(-30, 30)), 3, "X"),
                    style=K.rock(CINDER, 5440 + i, strata=40.0, crack_glow=0.7, crack_color=EMBER_HOT, rough=0.75),
                    segments=(18, 10), deform=C.chiselled(10, 5440 + i, 0.15))
    return b


def obsidian_spire():
    b = C.PartBuilder()
    rng = np.random.default_rng(5501)
    S.slab(b, "Foot", (0.0, 0.0, 0.05), (2.2, 1.8, 0.4), rz(5), S.cracked(CHARCOAL, 5502, EMBER, amount=0.5, scale=2.5, width=0.07),
           5502, planes=20, depth=0.25, squash=(0.55, 1.0), segments=(32, 12))
    # Two halves of one monolith, split and leaning apart, a hot seam glowing between them.
    for i, (x, lean, h) in enumerate(((-0.32, -0.12, 4.8), (0.34, 0.1, 4.1))):
        b.shard("Half", Vector((x, 0.0, 0.2)), Vector((lean, 0.03, 1.0)), 0.62, h, sides=5, twist=0.9 * (1 - 2 * i), flute=0.25,
                profile=lambda t: (1.0 - t) ** 0.55 * (0.85 + 0.15 * math.sin(t * 9)),
                style=obsidian_style(5510 + i, EMBER_HOT, edge=0.35, ash=0.45))
    b.shard("Seam", Vector((0.0, 0.05, 0.2)), Vector((0.0, 0.0, 1.0)), 0.16, 3.4, sides=6, flute=0.2,
            style=S.molten(EMBER_HOT, 5520, crust=0.5, crust_col=(0.03, 0.02, 0.02), scale=6.0))
    # Spiral blades grown off the halves: thin, curved, edges up.
    for i in range(6):
        z = rng.uniform(0.8, 3.4)
        side = -1 if i % 2 == 0 else 1
        a = math.radians(rng.uniform(-60, 60) + (180 if side < 0 else 0))
        out = Vector((math.cos(a), math.sin(a), 0))
        base = Vector((0.4 * side, 0.0, z)) + out * 0.25
        b.shard("Blade", base, out + Vector((0, 0, 0.8)), rng.uniform(0.14, 0.2), rng.uniform(0.7, 1.2), sides=4,
                twist=rng.uniform(1.0, 2.0) * side, flute=0.5, bend=Vector((0, 0, 0.3)),
                style=obsidian_style(5530 + i, EMBER_HOT, edge=0.25, ash=0.3))
    for i in range(9):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(1.2, 2.2)
        length = rng.uniform(0.3, 0.8)
        b.shard("Shard", Vector((math.cos(a) * r, math.sin(a) * r * 0.8, 0.2)),
                Vector((math.cos(a) * 0.4, math.sin(a) * 0.4, 1.0)), rng.uniform(0.08, 0.16), length, sides=5, flute=0.3,
                style=obsidian_style(5550 + i, EMBER_HOT, edge=0.3, ash=0.55))
    return b


# ------------------------------------------------------------------------------------------------ landmarks, levels 6 to 10
# Round C2-L2: Landmark_KilnStacks (C2_06 Kiln Run), Landmark_BrokenHearth (C2_07 Hearthbreak), Landmark_DuneSails
# (C2_08 Shifting Sea), Landmark_SinkRing (C2_09 Sinkhole Basin), Landmark_Waystones (C2_10 Ashen Crossroads).

SLAG = K.pal((0.21, 0.18, 0.17), (0.1, 0.085, 0.085), (0.03, 0.025, 0.025), (0.02, 0.015, 0.015))
BASALT = K.pal((0.17, 0.17, 0.2), (0.08, 0.08, 0.1), (0.025, 0.025, 0.03), (0.015, 0.015, 0.02))
BONE = K.pal((0.76, 0.7, 0.58), (0.58, 0.51, 0.41), (0.2, 0.17, 0.14), (0.16, 0.13, 0.11))
RIME = np.array((0.8, 0.88, 0.97))
RIME_SHADE = np.array((0.42, 0.56, 0.74))
GLASS = np.array((0.035, 0.035, 0.045))
ASH = np.array(ASH_CAP)


def kiln_style(seed):
    """A slag kiln: dark welded courses that sag as they rise, scorched rust, blisters, pale ash on the shoulders."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        t, radius, dist = C.tube_param(part, p)
        course = 0.5 + 0.5 * np.sin(p[:, 2] * 15.0 + 2.5 * K.vn(p, 1.8, seed))
        col = C.lerp3(SLAG["side"], SLAG["top"], C.smoothstep(-0.2, 0.6, n[:, 2]))
        col = col * (0.78 + 0.32 * course)[:, None] * (1 + 0.18 * K.vn(p, 20, seed + 1))[:, None]
        rust = C.smoothstep(0.1, 0.6, K.vn(p, 3.0, seed + 2)) * 0.4
        col = C.lerp3(col, np.array((0.27, 0.13, 0.09)), rust)
        ash = C.smoothstep(0.35, 0.7, n[:, 2] + 0.25 * K.vn(p, 5, seed + 3) + 0.35 * (t - 0.6))
        blister = (1 - C.smoothstep(0.0, 0.08, np.abs(K.vn(p, 28, seed + 4)))) * (1 - ash)
        col = C.lerp3(col, SLAG["seam"], blister * 0.5)
        col = C.lerp3(col, ASH * (0.9 + 0.15 * K.vn(p, 24, seed + 6))[:, None], ash)
        s.albedo[idx] = col
        s.emit[idx] = 0.0
        s.disp[idx] = 0.014 * course - 0.006 * blister + 0.012 * K.vn(p, 7, seed + 5) + 0.008 * ash
        s.rough[idx] = 0.9
        s.fam[idx] = E.FAM_ROCK
        s.flow[idx] = p[:, 2]
    return style


def slag_run_style(seed, heat=0.5):
    """A frozen slag run: ropey ridges across the flow, near black, a dull heat left in the grooves where it starts."""
    def style(s, idx, part):
        p = s.p[idx]
        t, radius, dist = C.tube_param(part, p)
        rope = 0.5 + 0.5 * np.sin(t * C.axis_length(part) * 22 + 5 * K.vn(p, 3, seed))
        col = C.lerp3(np.array((0.045, 0.035, 0.04)), np.array((0.12, 0.08, 0.075)), rope * 0.5)
        hot = C.smoothstep(0.45, 0.0, t) * (1 - rope) * heat
        col = C.lerp3(col, EMBER * 0.5, hot)
        s.albedo[idx] = col
        s.emit[idx] = np.clip(EMBER[None, :] * (hot * 0.7)[:, None], 0, 1)
        s.disp[idx] = 0.008 * rope
        s.rough[idx] = 0.55 + 0.3 * rope
        s.fam[idx] = E.FAM_ROCK
        s.flow[idx] = t * C.axis_length(part)
    return style


KILN_Z = (0.0, 0.22, 0.45, 0.66, 0.84, 0.95, 1.0)
KILN_R = (1.0, 1.08, 1.0, 0.82, 0.6, 0.46, 0.42)


def kiln_stacks():
    b = C.PartBuilder()
    rng = np.random.default_rng(5601)
    S.slab(b, "Apron", (0.0, -0.2, 0.02), (2.75, 1.8, 0.3), rz(4),
           S.cracked(CHARCOAL, 5602, EMBER, amount=0.3, scale=2.6, width=0.07), 5602, planes=22, depth=0.2,
           squash=(0.5, 1.0), segments=(36, 12))
    kilns = ((-1.75, 0.3, 0.8, 1.8, -105), (-0.55, 0.45, 1.05, 3.0, -95), (0.72, 0.35, 0.86, 2.2, -85), (1.78, 0.1, 0.68, 1.4, -72))
    for i, (x, y, r, h, door) in enumerate(kilns):
        lean = (rng.uniform(-0.05, 0.05), rng.uniform(-0.02, 0.03))
        base = Vector((x, y, 0.0))

        def axis(f, base=base, lean=lean, h=h):
            return base + Vector((lean[0] * h * f * f, lean[1] * h * f * f, -0.05 + h * f))

        def surface(deg, f, extra=0.0, axis=axis, r=r):
            a = math.radians(deg)
            return axis(f) + Vector((math.cos(a), math.sin(a), 0)) * (r * float(np.interp(f, KILN_Z, KILN_R)) + extra)

        b.tube("Kiln", [axis(f) for f in KILN_Z], [r * k for k in KILN_R], sides=20, samples=4, style=kiln_style(5610 + i), cap=0.1)
        # The flue: a short torn collar, its throat still alight.
        top = axis(1.0)
        b.tube("Flue", [axis(0.9), top, top + Vector((lean[0], lean[1], 0.2 * r + 0.12))], [r * 0.48, r * 0.42, r * 0.46],
               sides=12, style=chimney_style(5620 + i, rings=2.0, pal=SLAG), cap=0.05)
        ragged_mouth(b, top + Vector((lean[0], lean[1], 0.2 * r + 0.12)), Vector((lean[0], lean[1], 1.0)), r * 0.46, 5630 + 12 * i, rng)
        # The door: a tall pointed slot (two jambs that meet), the fire a narrow slit between them.
        a = math.radians(door)
        out = Vector((math.cos(a), math.sin(a), 0))
        tan = Vector((-math.sin(a), math.cos(a), 0))
        f_top = 0.6
        for sgn in (-1, 1):
            jamb = [surface(door, 0.0, 0.08) + tan * sgn * 0.3 * r, surface(door, 0.2, 0.07) + tan * sgn * 0.27 * r,
                    surface(door, 0.42, 0.06) + tan * sgn * 0.18 * r, surface(door, f_top, 0.04)]
            b.tube("Jamb", jamb, [0.17 * r, 0.14 * r, 0.11 * r, 0.07 * r], sides=8, style=kiln_style(5640 + 2 * i + (sgn > 0)), cap=0.3)
        mid = surface(door, 0.28, -0.02)
        b.ellipsoid("Slit", mid, (0.16, 0.085 * r + 0.03, 0.27 * h), rz(door),
                    style=S.molten(EMBER, 5650 + i, crust=0.3, crust_col=(0.03, 0.015, 0.01), scale=9.0), segments=(14, 12))
        # A slag tongue frozen where it ran out under the door.
        foot = surface(door, 0.02, 0.0)
        b.tube("Tongue", [foot + Vector((0, 0, 0.1)), foot + out * 0.45 + Vector((0, 0, 0.1)), foot + out * 0.95 + tan * 0.15 + Vector((0, 0, 0.1)),
                          foot + out * 1.15 + tan * 0.3 + Vector((0, 0, 0.04))], [0.2 * r + 0.06, 0.34, 0.36, 0.2], sides=12,
               style=slag_run_style(5660 + i, heat=0.9), cap=0.5, flatten=0.28)
        # Slag runs frozen down the sides, away from the door.
        for j in range(3):
            deg = door + 70 + j * 78 + rng.uniform(-14, 14)
            wob = rng.uniform(-10, 10)
            run = [surface(deg, 0.93, -0.03), surface(deg + wob * 0.3, 0.7, 0.0), surface(deg + wob, 0.45, 0.0),
                   surface(deg + wob * 0.6, 0.2, 0.0), surface(deg + wob * 0.8, 0.03, 0.12)]
            b.tube("Run", run, [0.06 + 0.03 * r, 0.1 * r + 0.02, 0.13 * r + 0.02, 0.14 * r + 0.02, 0.2 * r + 0.03], sides=8,
                   style=slag_run_style(5670 + 3 * i + j, heat=0.35), cap=0.4, flatten=0.55)
    for i in range(7):
        a = rng.uniform(math.pi * 1.05, math.pi * 1.95)
        rr = rng.uniform(0.75, 1.0)
        size = rng.uniform(0.14, 0.26)
        S.slab(b, "Clinker", (math.cos(a) * 2.6 * rr, -0.2 + math.sin(a) * 1.7 * rr, 0.18), (size, size * 0.8, size * 0.6),
               rz(rng.uniform(0, 360)), K.rock(SLAG, 5690 + i, cap=(ASH_CAP, 0.7, 0.4)), 5690 + i, planes=8, depth=0.35, segments=(12, 6))
    return b


def frosted(base, seed, side=-1.0, reach=0.0):
    """`base` with matte, jagged rime on the half of the piece where side * x > reach: thick on up faces and on the
    faces turned to the cold, feathered at its edge; no light survives under it."""
    def style(s, idx, part):
        base(s, idx, part)
        p, n = s.p[idx], s.n[idx]
        cold = C.smoothstep(reach - 0.2, reach + 0.7, side * p[:, 0] + 0.35 * K.vn(p, 1.3, seed))
        lie = 0.55 * n[:, 2] + 0.3 * side * n[:, 0] + 0.55 * K.vn(p, 6, seed + 1) + 0.3 * K.vn(p, 26, seed + 2)
        rime = np.clip(cold * C.smoothstep(-0.05, 0.12, lie - 0.75 * (1 - cold)), 0, 1)
        feather = 0.5 + 0.5 * np.sin(K.vn(p, 11, seed + 3) * 16.0)
        col = C.lerp3(RIME_SHADE, RIME, C.smoothstep(-0.4, 0.5, n[:, 2] + 0.5 * feather - 0.3))
        s.albedo[idx] = C.lerp3(s.albedo[idx], col, rime)
        s.emit[idx] = s.emit[idx] * (1 - rime)[:, None]
        s.disp[idx] = s.disp[idx] * (1 - rime) + 0.014 * rime * (0.4 + 0.6 * feather)
        s.rough[idx] = np.clip(s.rough[idx] * (1 - rime) + 0.92 * rime, 0, 1)
    return style


def rime_style(seed):
    """Hoarfrost needles: blue-white, matte, darker blue in the folds."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        feather = 0.5 + 0.5 * np.sin(K.vn(p, 9, seed) * 18.0)
        col = C.lerp3(RIME_SHADE, RIME, C.smoothstep(-0.5, 0.4, n[:, 2] + 0.6 * feather - 0.3))
        s.albedo[idx] = col * (0.9 + 0.1 * K.vn(p, 30, seed + 1))[:, None]
        s.emit[idx] = 0.0
        s.disp[idx] = 0.004 * feather
        s.rough[idx] = 0.9
        s.fam[idx] = E.FAM_ROCK
        s.flow[idx] = p[:, 2]
    return style


HEARTH_R = 1.85
HEARTH_GAP = -62.0


def broken_hearth():
    b = C.PartBuilder()
    rng = np.random.default_rng(5701)
    floor = S.cracked(BASALT, 5702, EMBER_HOT, amount=0.6, scale=2.4, width=0.09, top_only=True)
    S.slab(b, "Floor", (0.0, 0.0, 0.0), (2.45, 2.35, 0.32), rz(12), frosted(floor, 5703, reach=0.5), 5702, planes=24,
           depth=0.15, squash=(0.5, 1.0), segments=(40, 12))
    # The ring: seven great basalt slabs standing shoulder to shoulder, leaning in; the eighth and ninth are gone.
    tops = []
    for i in range(7):
        deg = HEARTH_GAP + 42 + i * 46.0 + rng.uniform(-4, 4)
        hz = (1.25, 1.0, 1.45, 1.15, 1.5, 1.05, 0.8)[i]
        rot = rz(deg + rng.uniform(-7, 7)) @ S.ry(-rng.uniform(5, 13)) @ S.rx(rng.uniform(-5, 5))
        a = math.radians(deg)
        out = Vector((math.cos(a), math.sin(a), 0))
        centre = out * HEARTH_R + Vector((0, 0, hz * 0.72))
        style = frosted(S.columnar(BASALT, 5710 + i, EMBER, joint=1.2, lit=0.3, width=0.035), 5720 + i, reach=0.1)
        b.ellipsoid("Slab", centre, (0.34, 0.8, hz), rot, style=style, segments=(24, 14),
                    deform=E.boxy(5710 + i, power=0.32, chips=9, chip_depth=0.28))
        tops.append((centre, rot, hz, out))
        # A kerb stone at each slab's foot, inside the ring: the hearth's inner step.
        S.slab(b, "Kerb", tuple(out * (HEARTH_R - 0.5) + Vector((0, 0, 0.26))), (0.34, 0.6, 0.2), rz(deg + rng.uniform(-10, 10)),
               frosted(K.rock(BASALT, 5730 + i, crack=0.8), 5740 + i, reach=0.2), 5730 + i, planes=9, depth=0.3, segments=(14, 8))
    # The fire that is left: a pool in the middle and a hot seam running out through the break.
    a = math.radians(HEARTH_GAP)
    gap = Vector((math.cos(a), math.sin(a), 0))
    side = Vector((-gap.y, gap.x, 0))
    hot = S.molten(EMBER_HOT, 5750, crust=0.3, crust_col=(0.03, 0.015, 0.012), scale=6.0)
    b.ellipsoid("Pool", Vector((0.1, -0.05, 0.27)), (0.75, 0.62, 0.1), rz(HEARTH_GAP), style=hot, segments=(24, 8))
    b.tube("Seam", [Vector((0.1, -0.05, 0.3)), gap * 0.9 + side * 0.12 + Vector((0, 0, 0.3)), gap * 1.7 - side * 0.1 + Vector((0, 0, 0.27)),
                    gap * 2.35 + side * 0.08 + Vector((0, 0, 0.16)), gap * 2.75 + Vector((0, 0, 0.03))], [0.3, 0.2, 0.24, 0.2, 0.1],
           sides=10, style=S.molten(EMBER_HOT, 5751, crust=0.25, crust_col=(0.03, 0.015, 0.012), scale=8.0), cap=0.4, flatten=0.4)
    # The broken slabs: one fallen outward across the break's hot side, one snapped stump on its cold side.
    for i, (along, off, radii, rot) in enumerate(((2.55, 0.85, (0.85, 0.5, 0.26), rz(HEARTH_GAP + 35) @ S.ry(-14)),
                                                 (2.05, -0.8, (0.34, 0.55, 0.5), rz(HEARTH_GAP - 40) @ S.ry(22)),
                                                 (2.75, -0.55, (0.5, 0.36, 0.22), rz(HEARTH_GAP - 80) @ S.rx(12)))):
        c = gap * along + side * off + Vector((0, 0, 0.2))
        b.ellipsoid("Fallen", c, radii, rot, style=frosted(S.columnar(BASALT, 5760 + i, EMBER, joint=1.6, lit=0.3), 5765 + i, reach=0.3),
                    segments=(20, 10), deform=E.boxy(5760 + i, power=0.32, chips=9, chip_depth=0.3))
    # Rime: needles grown on the cold side's slab crowns and shoulders, raked away from the fire.
    k = 0
    for centre, rot, hz, out in tops:
        if centre.x > -0.2:
            continue
        cold = min(1.0, (-centre.x + 0.2) / 1.6)
        for j in range(int(3 + 4 * cold)):
            u = rng.uniform(-0.7, 0.7)
            w = rng.uniform(0.35, 0.92)
            root = centre + rot @ Vector((rng.uniform(0.0, 0.22), 0.8 * u * (1 - 0.3 * w), hz * w * (1 - 0.25 * abs(u))))
            d = out * rng.uniform(0.5, 1.1) + Vector((-0.5, 0, 0)) + Vector((0, 0, rng.uniform(0.3, 1.0))) + rot @ Vector((0, u * 0.5, 0))
            b.shard("Rime", root, d, rng.uniform(0.1, 0.15), rng.uniform(0.3, 0.6) * (0.7 + 0.5 * cold), sides=4,
                    twist=rng.uniform(-0.8, 0.8), flute=0.45, rings=6, style=rime_style(5770 + k))
            k += 1
    for i in range(6):
        a = math.radians(rng.uniform(110, 250))
        r = rng.uniform(2.2, 2.55)
        c = Vector((math.cos(a) * r, math.sin(a) * r, 0.12))
        S.slab(b, "Drift", tuple(c), (0.3, 0.24, 0.2), rz(rng.uniform(0, 360)), rime_style(5790 + i), 5790 + i, planes=7, depth=0.4, segments=(12, 6))
        for j in range(2):
            b.shard("Rime", c + Vector((rng.uniform(-0.1, 0.1), rng.uniform(-0.1, 0.1), 0.0)),
                    Vector((math.cos(a) * 0.6 + rng.uniform(-0.3, 0.3), math.sin(a) * 0.6, 1.0)), 0.08, rng.uniform(0.35, 0.55), sides=4,
                    flute=0.45, rings=6, style=rime_style(5800 + 2 * i + j))
    return b


def sail(seed, lean, notch=0.14):
    """Deform for a wind-carved fin: a hewn slab drawn up to a narrow tip, its lee edge full and its windward edge
    cut straight, scalloped by the wind, the whole of it raked downwind (`lean`, in units of the slab's width)."""
    hewn = C.chiselled(10, seed, 0.18)

    def deform(v):
        u = hewn(v)
        f = min(1.0, max(0.0, 0.5 * (u.z + 1)))
        wide = (1 - 0.66 * f ** 2.2) * (1 + notch * math.sin(f * 12 + seed))
        x = u.x * wide * (1.0 if u.x > 0 else 0.55)
        return Vector((x + lean * f ** 1.6, u.y * (1 - 0.4 * f), min(u.z, 0.93)))
    return deform


def sail_style(seed, face):
    """Bone-pale bedded sandstone on the sail's two faces; its thin edges fused to dark glass with a faint gold thread."""
    base = S.sandstone(BONE, seed, pale=(0.88, 0.82, 0.68), layers=8.0, scour=0.03)
    face = np.asarray(face, dtype=float)

    def style(s, idx, part):
        base(s, idx, part)
        p, n = s.p[idx], s.n[idx]
        edge = 1 - C.smoothstep(0.5, 0.86, np.abs(n @ face) + 0.14 * K.vn(p, 7, seed + 5))
        edge = edge * C.smoothstep(0.5, 0.95, p[:, 2]) * (1 - C.smoothstep(0.45, 0.8, n[:, 2]))
        thread = edge * (1 - C.smoothstep(0.0, 0.05, np.abs(K.vn(p, 5, seed + 6))))
        col = C.lerp3(s.albedo[idx], GLASS, edge)
        s.albedo[idx] = C.lerp3(col, PALE_GOLD * 0.5, thread * 0.6)
        s.emit[idx] = np.clip(PALE_GOLD[None, :] * (thread * 0.3)[:, None], 0, 1)
        s.rough[idx] = np.clip(s.rough[idx] * (1 - edge) + 0.22 * edge, 0.1, 1)
        s.fam[idx] = np.outer(1 - edge, E.FAM_ROCK) + np.outer(edge, E.FAM_CRYSTAL)
    return style


def dune_sails():
    b = C.PartBuilder()
    rng = np.random.default_rng(5801)
    b.ellipsoid("Dune", Vector((0.1, 0.1, -0.3)), (2.6, 1.5, 0.95), rz(-6), style=bone_dune_style(5802), segments=(56, 20), deform=smooth)
    # The sails: four fins in a staggered line, the tallest upwind, all raked the same way (downwind is +x).
    sails = ((-1.85, 0.35, 4.2, 0.95, 14), (-0.85, -0.15, 3.5, 0.9, -4), (0.1, 0.4, 2.7, 0.8, 18), (0.95, -0.1, 1.9, 0.62, 4))
    for i, (x, y, h, w, yaw) in enumerate(sails):
        rot = rz(yaw)
        face = rot @ Vector((0, 1, 0))
        b.ellipsoid("Sail", Vector((x, y, h * 0.5 - 0.15)), (w, 0.17, h * 0.5), rot, style=sail_style(5810 + i, face),
                    segments=(28, 22), deform=sail(5810 + i, lean=1.15 + 0.1 * i))
        # Sand banked in the lee of each sail, and a low scour hollow's rim upwind.
        lee = rot @ Vector((1, 0, 0))
        b.ellipsoid("Lee", Vector((x, y, 0.0)) + lee * (w * 0.9) + Vector((0, 0, 0.2)), (w * 1.5, 0.5, 0.36 + 0.05 * h), rot @ S.ry(10),
                    style=bone_dune_style(5820 + i), segments=(28, 12), deform=smooth)
    for i, (x, y, r) in enumerate(((-2.1, -0.5, 0.8), (2.1, 0.2, 0.95), (0.3, -1.1, 1.0))):
        b.ellipsoid("Drift", Vector((x, y, -0.15)), (r, r * 0.7, 0.45), rz(25 * (1 - i)), style=bone_dune_style(5830 + i),
                    segments=(32, 12), deform=smooth)
    # Stumps of older sails, snapped and half buried: the same stone, the same rake.
    for i, (x, y, h, w, yaw) in enumerate(((-2.15, -0.75, 0.9, 0.42, 20), (0.15, -1.2, 0.7, 0.36, -8), (2.0, -0.35, 0.8, 0.4, 10))):
        rot = rz(yaw)
        b.ellipsoid("Stump", Vector((x, y, h * 0.5 - 0.1)), (w, 0.13, h * 0.5), rot, style=sail_style(5840 + i, rot @ Vector((0, 1, 0))),
                    segments=(18, 12), deform=sail(5840 + i, lean=0.7))
    return b


SINK_RIM_R, SINK_RIM_H, SINK_FLOOR_R, SINK_OUTER_R = 1.4, 0.55, 0.42, 2.7


def tooth_style(seed):
    """A stone tooth on the sink's lip: pale and worn at the point, stained dark where it roots."""
    def style(s, idx, part):
        p = s.p[idx]
        t, radius, dist = C.tube_param(part, p)
        col = C.lerp3(BONE["side"] * 0.6, np.array((0.9, 0.86, 0.74)), C.smoothstep(0.05, 0.6, t))
        col = col * (0.85 + 0.2 * K.vn(p, 26, seed))[:, None]
        s.albedo[idx] = col
        s.emit[idx] = 0.0
        s.disp[idx] = -0.004 * (1 - C.smoothstep(0.0, 0.08, np.abs(((t * 6) % 1.0) - 0.5) - 0.38))
        s.rough[idx] = 0.85
        s.fam[idx] = E.FAM_ROCK
        s.flow[idx] = t * C.axis_length(part)
    return style


SINK_GLOW = np.array((1.0, 0.74, 0.34))


def sink_throat(seed):
    """s5_kit.throat on dune sand, the wall driven to black sooner: pale sand lit by pale gold reads as a dish."""
    base = S.throat(DUNE, seed, SINK_GLOW, SINK_RIM_R, SINK_RIM_H, SINK_FLOOR_R, crust=0.6, strata=10.0, heat=0.8, wall=0.16, bed=0.8)

    def style(s, idx, part):
        base(s, idx, part)
        p = s.p[idx]
        r = np.hypot(p[:, 0], p[:, 1])
        dark = C.smoothstep(SINK_RIM_R * 0.98, SINK_RIM_R * 0.72, r) * (1 - C.smoothstep(SINK_FLOOR_R * 1.3, SINK_FLOOR_R * 0.6, r))
        s.albedo[idx] = s.albedo[idx] * (1 - 0.9 * dark)[:, None]
        s.emit[idx] = s.emit[idx] * (1 - 0.6 * dark)[:, None]
    return style


def sink_ring():
    b = C.PartBuilder()
    rng = np.random.default_rng(5901)
    S.pit(b, "Sink", sink_throat(5902), SINK_RIM_R, SINK_RIM_H, SINK_FLOOR_R, SINK_OUTER_R, lobes=(3, 5), wobble=0.06)
    # The ring: slabs of the old ground, tipped up at their outer ends and leaning in over the hole.
    count = 9
    spills = (75.0, 200.0)
    for i in range(count):
        deg = 20 + i * 360.0 / count + rng.uniform(-5, 5)
        a = math.radians(deg)
        out = Vector((math.cos(a), math.sin(a), 0))
        lean = rng.uniform(38, 54)
        length = rng.uniform(0.5, 0.68)
        rot = rz(deg + rng.uniform(-9, 9)) @ S.ry(-lean) @ S.rx(rng.uniform(-7, 7))
        foot = out * rng.uniform(2.0, 2.12)
        centre = foot + rot @ Vector((0, 0, length * 0.72))
        b.ellipsoid("Slab", centre, (0.19, rng.uniform(0.5, 0.62), length), rot,
                    style=K.rock(CHARCOAL, 5910 + i, strata=16.0, crack=0.8, cap=(tuple(DUNE["top"]), 0.6, 0.6)), segments=(22, 12),
                    deform=E.boxy(5910 + i, power=0.34, chips=9, chip_depth=0.3))
    # Teeth round the inner lip, all pointing at the middle: the mouth.
    teeth = 15
    for i in range(teeth):
        deg = i * 360.0 / teeth + rng.uniform(-6, 6)
        a = math.radians(deg)
        out = Vector((math.cos(a), math.sin(a), 0))
        root = out * (SINK_RIM_R * 1.02) + Vector((0, 0, SINK_RIM_H * 0.8))
        b.shard("Tooth", root, -out + Vector((0, 0, rng.uniform(-0.05, 0.3))), rng.uniform(0.17, 0.22), rng.uniform(0.7, 0.95), sides=5,
                twist=rng.uniform(-0.4, 0.4), flute=0.3, bend=Vector((0, 0, -0.16)), rings=8,
                profile=lambda t: (1.0 - t) ** 0.8 * (0.8 + 0.2 * min(1.0, t * 6)), style=tooth_style(5930 + i))
    # Sand running in between the slabs: pale tongues over the lip and down into the dark.
    for i, deg in enumerate(spills):
        a = math.radians(deg)
        out = Vector((math.cos(a), math.sin(a), 0))
        tan = Vector((-out.y, out.x, 0))
        pts = [out * 2.55 + Vector((0, 0, 0.03)), out * 1.95 + tan * 0.1 + Vector((0, 0, 0.3)), out * 1.42 + Vector((0, 0, 0.56)),
               out * 1.0 - tan * 0.06 + Vector((0, 0, 0.4)), out * 0.6 + Vector((0, 0, 0.2)), out * 0.3 + Vector((0, 0, 0.06))]
        b.tube("Spill", pts, [0.26, 0.3, 0.24, 0.17, 0.11, 0.05], sides=12, samples=5, style=bone_dune_style(5950 + i), cap=0.4, flatten=0.42)
    for i in range(6):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(2.35, 2.6)
        size = rng.uniform(0.16, 0.26)
        S.slab(b, "Chip", (math.cos(a) * r, math.sin(a) * r, size * 0.3), (size, size * 0.8, size * 0.45), rz(rng.uniform(0, 360)),
               K.rock(ASH_TUFF, 5960 + i, cap=(tuple(DUNE["top"]), 0.8, 0.4)), 5960 + i, planes=8, depth=0.3, segments=(12, 6))
    return b


def seamed(base, seed, origin, side, glow=(1.0, 0.56, 0.2)):
    """`base` with one ember seam: the stone is split along a wandering plane through `origin` (normal `side`),
    lit from inside, with a dull halo of heat in the stone beside it."""
    origin = np.asarray(origin, dtype=float)
    side = np.asarray(side, dtype=float)
    glow = np.asarray(glow, dtype=float)

    def style(s, idx, part):
        base(s, idx, part)
        p = s.p[idx]
        t, radius, dist = C.tube_param(part, p)
        d = (p - origin) @ side + 0.07 * np.sin(t * 17 + seed) + 0.05 * K.vn(p, 3, seed)
        span = C.smoothstep(0.1, 0.2, t) * C.smoothstep(0.86, 0.7, t)
        line = (1 - C.smoothstep(0.0, 0.04, np.abs(d))) * span
        halo = (1 - C.smoothstep(0.0, 0.14, np.abs(d))) * span * 0.3
        s.albedo[idx] = C.lerp3(s.albedo[idx], glow * 0.6, np.clip(line + halo, 0, 1))
        s.emit[idx] = np.clip(s.emit[idx] * (1 - line)[:, None] + glow[None, :] * (line + 0.35 * halo)[:, None], 0, 1)
        s.disp[idx] = s.disp[idx] - 0.014 * line
    return style


def waystones():
    b = C.PartBuilder()
    rng = np.random.default_rng(6001)
    S.slab(b, "Foot", (0.0, 0.0, 0.03), (2.45, 2.25, 0.34), rz(20), K.rock(ASH_TUFF, 6002, strata=9.0, cap=(ASH_CAP, 0.9, 0.3)),
           6002, planes=22, depth=0.2, squash=(0.5, 1.0), segments=(36, 12))
    # Three menhirs, one from each road, leaning in until their points all but touch.
    for i, (deg, top_z, radius) in enumerate(((95, 4.9, 0.62), (212, 4.45, 0.58), (330, 4.65, 0.6))):
        a = math.radians(deg)
        out = Vector((math.cos(a), math.sin(a), 0))
        tan = Vector((-out.y, out.x, 0))
        base = out * 1.8 + Vector((0, 0, 0.05))
        tip = out * 0.24 + tan * 0.1 + Vector((0, 0, top_z))
        bend = -out * 0.45 + Vector((0, 0, -0.1))
        run = tip - base - bend
        stone = K.rock(BASALT, 6010 + i, strata=7.0, crack=0.9, cap=(ASH_CAP, 0.95, 0.42), rough=0.78)
        b.shard("Menhir", base, run, radius, run.length, sides=5, twist=0.5 * (1 - 2 * (i % 2)), flute=0.16, bend=bend, rings=16,
                phase=a + 0.4,
                profile=lambda t: (1.0 - t) ** 0.42 * (0.82 + 0.18 * min(1.0, t * 5)) * (1 + 0.07 * math.sin(t * 13 + 1)),
                style=seamed(stone, 6020 + i, base, tan))
        # Wedge stones driven in at the foot, and a spur broken off the back.
        for j, sgn in enumerate((-1, 1)):
            c = base + tan * sgn * 0.55 + out * 0.2 + Vector((0, 0, 0.22))
            S.slab(b, "Wedge", tuple(c), (0.4, 0.3, 0.34), rz(deg + sgn * 30) @ S.ry(-sgn * 18), K.rock(BASALT, 6030 + 2 * i + j, crack=0.8,
                   cap=(ASH_CAP, 0.9, 0.4)), 6030 + 2 * i + j, planes=9, depth=0.35, segments=(14, 8))
        b.shard("Spur", base + out * 0.25 + Vector((0, 0, 0.3)), out * 0.5 + tan * 0.2 + Vector((0, 0, 1.0)), 0.3, 1.15, sides=5, flute=0.2,
                twist=0.4, style=K.rock(BASALT, 6040 + i, crack=0.8, cap=(ASH_CAP, 0.9, 0.42)))
    # The cairn: slag lumps heaped where the three roads meet, a little heat still in the heap.
    for i in range(11):
        level = (0, 0, 0, 0, 0, 0, 1, 1, 1, 2, 2)[i]
        ring = (6, 3, 2)[level]
        a = 2 * math.pi * i / ring + level * 0.9 + rng.uniform(-0.25, 0.25)
        r = (0.5, 0.26, 0.08)[level] * rng.uniform(0.85, 1.1)
        size = rng.uniform(0.28, 0.36) * (1 - 0.1 * level)
        S.slab(b, "Cairn", (math.cos(a) * r, math.sin(a) * r, 0.36 + 0.26 * level), (size, size * 0.85, size * 0.62),
               rz(rng.uniform(0, 360)) @ S.rx(rng.uniform(-15, 15)),
               K.rock(SLAG, 6050 + i, crack=0.8, crack_glow=0.6, crack_color=EMBER, cap=(ASH_CAP, 0.8, 0.5)), 6050 + i, planes=9,
               depth=0.32, segments=(14, 8))
    return b


DECOR = {
    "Decor_AshPillar": dict(fn=ash_pillar, tris=1300, voxel=0.008),
    "Decor_GlassShard": dict(fn=glass_shard, tris=1100, voxel=0.006, smoothing=1, sharp=35, families=("crystal", "rock")),
    "Decor_Vent": dict(fn=vent, tris=1100, voxel=0.007),
}

LANDMARK = dict(tris=2600, voxel=0.02, k=1.0)
LANDMARKS = {
    "Landmark_AshChimneys": dict(fn=ash_chimneys, **LANDMARK),
    "Landmark_PumiceArch": dict(fn=pumice_arch, **LANDMARK),
    "Landmark_GlassWave": dict(fn=glass_wave, sharp=32, families=("crystal", "rock"), **LANDMARK),
    "Landmark_LarvaHive": dict(fn=larva_hive, **LANDMARK),
    "Landmark_ObsidianSpire": dict(fn=obsidian_spire, sharp=32, families=("crystal", "rock"), **LANDMARK),
}

# Round C2-L2 (levels 6 to 10): its own table and its own --part, so the first five are never rebuilt by accident.
LANDMARKS2 = {
    "Landmark_KilnStacks": dict(fn=kiln_stacks, **LANDMARK),
    "Landmark_BrokenHearth": dict(fn=broken_hearth, **LANDMARK),
    "Landmark_DuneSails": dict(fn=dune_sails, sharp=32, families=("crystal", "rock"), **LANDMARK),
    "Landmark_SinkRing": dict(fn=sink_ring, **LANDMARK),
    "Landmark_Waystones": dict(fn=waystones, **LANDMARK),
}


# ------------------------------------------------------------------------------------------------ landmarks, levels 11 to 15
# Round C2-L3: Landmark_QuotaRig (C2_11 Quota Ridge), Landmark_FurnaceCrown (C2_12 Furnace Wells), Landmark_DuneRibs
# (C2_13 Dune Sea), Landmark_CraterRim (C2_14 Twin Calderas), Landmark_GlassStair (C2_15 Obsidian Steps).

STEEL = (0.3, 0.34, 0.4)
STEEL_DARK = (0.13, 0.15, 0.19)
OFF_WHITE = (0.76, 0.76, 0.72)
HAZARD_YELLOW = (0.9, 0.7, 0.15)
HAZARD_DARK = (0.06, 0.06, 0.07)
LAMP = np.array((1.0, 0.8, 0.38))
RUST = np.array((0.46, 0.21, 0.1))
RUST_ROCK = K.pal((0.4, 0.33, 0.29), (0.27, 0.21, 0.18), (0.07, 0.05, 0.05), (0.05, 0.04, 0.04))
ORE = K.pal((0.66, 0.34, 0.15), (0.47, 0.2, 0.09), (0.12, 0.05, 0.03), (0.09, 0.04, 0.03))
PALE_ASH = (0.7, 0.68, 0.64)
PALE_ASH_PAL = K.pal((0.62, 0.6, 0.57), (0.44, 0.42, 0.4), (0.12, 0.11, 0.1), (0.08, 0.07, 0.07))
RED_DUNE = K.pal((0.8, 0.47, 0.32), (0.6, 0.32, 0.22), (0.16, 0.08, 0.06), (0.12, 0.06, 0.05))
TUFF_BEDS = (np.array((0.44, 0.4, 0.36)), np.array((0.24, 0.21, 0.2)), np.array((0.4, 0.28, 0.22)))
VIOLET = np.array((0.75, 0.63, 1.0))


def rusted(base, seed):
    """`base` with rust run down its faces in long streaks from where the ore was dumped."""
    def style(s, idx, part):
        base(s, idx, part)
        p, n = s.p[idx], s.n[idx]
        streak = C.smoothstep(-0.15, 0.35, K.vn(p * np.array((4.0, 4.0, 0.35)), 3, seed)) * C.smoothstep(0.95, 0.4, n[:, 2])
        s.albedo[idx] = C.lerp3(s.albedo[idx], RUST * (0.8 + 0.3 * K.vn(p, 18, seed + 1))[:, None], streak * 0.85)
    return style


def ore_style(seed):
    return K.rock(ORE, seed, strata=30.0, crack=0.9, cap=(tuple(ORE["top"] * 1.1), 0.5, 0.4), rough=0.9)


def steel(seed, base=STEEL, dirt=0.35):
    return E.colony(base, seed, rough=0.55, dirt=dirt)


def hazard(seed, period=0.24):
    return E.colony(HAZARD_YELLOW, seed, rough=0.5, stripes=(period, HAZARD_DARK), fam=E.FAM_CERAMIC, dirt=0.2)


def quota_rig():
    b = C.PartBuilder()
    rng = np.random.default_rng(6101)
    S.slab(b, "Mound", (0.0, 0.15, 0.05), (2.45, 1.75, 0.6), rz(8),
           rusted(K.rock(RUST_ROCK, 6102, strata=9.0, crack=0.8, cap=(ASH_CAP, 0.7, 0.4)), 6103), 6102, planes=22, depth=0.25,
           squash=(0.6, 1.0), segments=(36, 14))
    # The derrick: four splayed legs to a crown block, braced in bays.
    feet = [Vector((sx * 1.0, sy * 0.8 + 0.1, 0.3)) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    heads = [Vector((sx * 0.22, sy * 0.18 + 0.1, 4.3)) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]

    def leg(i, f):
        return feet[i].lerp(heads[i], f)

    for i in range(4):
        b.tube("Leg", [leg(i, 0.0), leg(i, 0.5), leg(i, 1.0)], [0.1, 0.08, 0.065], sides=6, samples=2, style=steel(6110 + i), cap=0.2)
        S.slab(b, "Footing", tuple(feet[i] + Vector((0, 0, 0.02))), (0.22, 0.22, 0.16), rz(10 * i),
               E.colony(OFF_WHITE, 6115 + i, rough=0.7, fam=E.FAM_CERAMIC, dirt=0.6), 6115 + i, planes=8, depth=0.15,
               segments=(12, 6), deform=E.boxy(6115 + i, power=0.3, chips=4, chip_depth=0.15))
    bays = (0.08, 0.32, 0.56, 0.8)
    for k, f in enumerate(bays[1:]):
        for i in range(4):
            j = (i + 1) % 4
            b.tube("Girt", [leg(i, f), leg(j, f)], [0.05, 0.05], sides=5, samples=1, style=steel(6120 + 4 * k + i), cap=0.2)
    for k in range(len(bays) - 1):
        for i in range(4):
            j = (i + 1) % 4
            a, c = (leg(i, bays[k]), leg(j, bays[k + 1])) if (i + k) % 2 == 0 else (leg(j, bays[k]), leg(i, bays[k + 1]))
            b.tube("Brace", [a, c], [0.04, 0.04], sides=5, samples=1, style=steel(6140 + 4 * k + i, STEEL_DARK), cap=0.2)
    # Crown block, sheave and the warm work lamp facing the play camera.
    b.ellipsoid("Crown", Vector((0.0, 0.1, 4.42)), (0.4, 0.34, 0.17), style=E.colony(OFF_WHITE, 6160, rough=0.6, fam=E.FAM_CERAMIC,
                top=HAZARD_YELLOW, dirt=0.0), segments=(16, 8), deform=E.boxy(6160, power=0.3, chips=3, chip_depth=0.1))
    b.tube("Mast", [Vector((0.0, 0.1, 4.45)), Vector((0.0, 0.1, 4.9))], [0.07, 0.05], sides=6, samples=1, style=steel(6161), cap=0.3)
    b.ellipsoid("Sheave", Vector((0.0, 0.1, 4.85)), (0.24, 0.06, 0.24), style=steel(6162, STEEL_DARK, 0.0), segments=(14, 8))
    b.ellipsoid("LampHood", Vector((0.0, -0.22, 4.43)), (0.2, 0.12, 0.13), style=steel(6163, STEEL_DARK, 0.0), segments=(12, 8),
                deform=E.boxy(6163, power=0.3, chips=2, chip_depth=0.08))
    b.ellipsoid("Lamp", Vector((0.0, -0.31, 4.42)), (0.15, 0.06, 0.09), style=E.glowing(LAMP, 1.0, fam=E.FAM_ROCK), segments=(12, 8),
                deform=E.boxy(6164, power=0.35, chips=1, chip_depth=0.05))
    # Drill string down the middle into a hazard-banded collar over the shaft.
    b.tube("String", [Vector((0.0, 0.1, 4.3)), Vector((0.0, 0.1, 2.4)), Vector((0.0, 0.1, 0.6))], [0.07, 0.07, 0.07], sides=6, samples=2,
           style=steel(6165, STEEL_DARK), cap=0.2)
    b.tube("Collar", [Vector((0.0, 0.1, 0.35)), Vector((0.0, 0.1, 0.62)), Vector((0.0, 0.1, 0.9))], [0.42, 0.4, 0.36], sides=12,
           samples=2, style=hazard(6166), cap=0.15)
    b.tube("Kelly", [Vector((0.0, 0.1, 0.9)), Vector((0.0, 0.1, 1.35))], [0.16, 0.13], sides=8, samples=1, style=steel(6167), cap=0.4)
    # Hopper on its own frame, the ore chute down to the spoil heap.
    hop = Vector((1.75, 0.45, 0.0))
    for i, (dx, dy) in enumerate(((-0.3, -0.25), (0.3, -0.25), (0.3, 0.25), (-0.3, 0.25))):
        b.tube("HopperLeg", [hop + Vector((dx * 1.2, dy * 1.2, 0.15)), hop + Vector((dx, dy, 1.55))], [0.06, 0.05], sides=5, samples=1,
               style=steel(6170 + i), cap=0.2)
    b.ellipsoid("Hopper", hop + Vector((0, 0, 1.85)), (0.48, 0.42, 0.4), style=E.colony(OFF_WHITE, 6175, rough=0.65, fam=E.FAM_CERAMIC,
                dirt=0.0), segments=(16, 10), deform=lambda v: E.boxy(6175, power=0.35, chips=3, chip_depth=0.1)(
                Vector((v.x * (0.6 + 0.4 * max(0.0, v.z) + 0.4), v.y * (0.6 + 0.4 * max(0.0, v.z) + 0.4), v.z))))
    b.ellipsoid("HopperBand", hop + Vector((0, 0, 2.17)), (0.52, 0.46, 0.08), style=hazard(6176, 0.18), segments=(16, 6),
                deform=E.boxy(6176, power=0.3, chips=2, chip_depth=0.05))
    chute = [hop + Vector((0.0, -0.2, 1.5)), hop + Vector((0.25, -0.75, 1.05)), hop + Vector((0.4, -1.3, 0.55))]
    b.tube("Chute", chute, [0.16, 0.15, 0.17], sides=8, samples=3, style=steel(6177, STEEL_DARK), cap=0.3, flatten=0.55)
    spoil = hop + Vector((0.45, -1.55, 0.0))
    S.slab(b, "Spoil", tuple(spoil + Vector((0, 0, 0.05))), (0.85, 0.7, 0.62), rz(30), ore_style(6178), 6178, planes=14, depth=0.3,
           squash=(0.5, 1.0), segments=(22, 12))
    for i in range(7):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(0.6, 0.95)
        size = rng.uniform(0.13, 0.24)
        S.slab(b, "Lump", (spoil.x + math.cos(a) * r, spoil.y + math.sin(a) * r * 0.8, size * 0.4), (size, size * 0.85, size * 0.7),
               rz(rng.uniform(0, 360)), ore_style(6180 + i), 6180 + i, planes=8, depth=0.3, segments=(12, 6))
    # The engine skid: an off-white housing with a blue-grey roof and a short exhaust.
    S.slab(b, "Skid", (-1.55, -0.45, 0.5), (0.62, 0.42, 0.36), rz(-8), E.colony(OFF_WHITE, 6190, rough=0.65, fam=E.FAM_CERAMIC,
           top=STEEL, dirt=0.5), 6190, segments=(16, 10), deform=E.boxy(6190, power=0.25, chips=4, chip_depth=0.1))
    b.tube("Exhaust", [Vector((-1.85, -0.3, 0.7)), Vector((-1.87, -0.3, 1.25)), Vector((-1.8, -0.3, 1.4))], [0.08, 0.07, 0.08],
           sides=6, samples=2, style=steel(6191, STEEL_DARK), cap=0.1)
    b.tube("Hose", [Vector((-1.0, -0.4, 0.6)), Vector((-0.55, -0.2, 0.45)), Vector((-0.3, 0.0, 0.6))], [0.06, 0.06, 0.06], sides=6,
           samples=3, style=steel(6192, HAZARD_DARK), cap=0.3)
    return b


def finger_profile(seed):
    """A jagged slag finger: thick at the root, stepped notches up its length, a hooked point."""
    rng = np.random.default_rng(seed)
    steps = rng.uniform(5.0, 8.0)

    def profile(t):
        return (1.0 - t) ** 0.6 * (0.78 + 0.22 * ((t * steps) % 1.0)) * (0.8 + 0.2 * min(1.0, t * 6))
    return profile


def furnace_crown():
    b = C.PartBuilder()
    rng = np.random.default_rng(6201)
    rim_r, rim_h, floor_r = 0.82, 0.55, 0.5
    S.pit(b, "Well", S.throat(PALE_ASH_PAL, 6202, EMBER_HOT, rim_r, rim_h, floor_r, crust=0.4, heat=1.0, wall=0.5, bed=0.9),
          rim_r, rim_h, floor_r, 2.0, lobes=(3, 7), wobble=0.09)
    b.ellipsoid("Melt", Vector((0.0, 0.0, 0.03)), (floor_r * 1.15, floor_r * 1.15, 0.12),
                style=S.molten(EMBER_HOT, 6203, crust=0.35, crust_col=(0.03, 0.015, 0.012), scale=6.0), segments=(20, 8))
    # The crown: slag fingers rooted on the well's lip, leaning out, their points hooking back over the glow.
    count = 7
    for i in range(count):
        deg = 90 + i * 360.0 / count + rng.uniform(-10, 10)
        a = math.radians(deg)
        out = Vector((math.cos(a), math.sin(a), 0))
        tan = Vector((-out.y, out.x, 0))
        length = (4.3, 3.4, 2.7, 3.1, 2.6, 3.5, 3.9)[i] * rng.uniform(0.92, 1.05)
        base = out * rng.uniform(0.95, 1.08) + Vector((0, 0, 0.1))
        style = K.rock(SLAG, 6210 + i, strata=12.0, crack=0.9, crack_glow=0.55, crack_color=EMBER, cap=(PALE_ASH, 1.0, 0.22), rough=0.85)
        b.shard("Finger", base, out * 0.5 + tan * rng.uniform(-0.12, 0.12) + Vector((0, 0, 1.0)), rng.uniform(0.4, 0.46), length,
                sides=5, twist=rng.uniform(-0.7, 0.7), flute=0.3, rings=14, bend=-out * (0.5 * length) + Vector((0, 0, -0.06 * length)),
                profile=finger_profile(6210 + i), style=style)
        # A buttress of slag at each root, and a barb grown off the finger's back.
        S.slab(b, "Root", tuple(out * 1.15 + Vector((0, 0, 0.25))), (0.55, 0.45, 0.38), rz(deg),
               K.rock(SLAG, 6220 + i, crack=0.8, crack_glow=0.4, crack_color=EMBER, cap=(PALE_ASH, 1.0, 0.3)), 6220 + i, planes=10,
               depth=0.3, segments=(14, 8))
        if i % 2 == 0:
            t = 0.4
            root = base + (out * 0.5 + Vector((0, 0, 1.0))).normalized() * length * t - out * 0.5 * length * t * t
            b.shard("Barb", root + out * 0.05, out + Vector((0, 0, 0.35)), 0.11, 0.55, sides=4, flute=0.3, twist=0.4,
                    bend=Vector((0, 0, 0.12)), style=K.rock(SLAG, 6230 + i, crack=0.9, cap=(PALE_ASH, 1.0, 0.3)))
    for i in range(6):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(1.6, 1.95)
        size = rng.uniform(0.14, 0.24)
        S.slab(b, "Clinker", (math.cos(a) * r, math.sin(a) * r, size * 0.35), (size, size * 0.8, size * 0.55), rz(rng.uniform(0, 360)),
               K.rock(SLAG, 6240 + i, crack_glow=0.5, crack_color=EMBER, cap=(PALE_ASH, 0.9, 0.35)), 6240 + i, planes=8, depth=0.35,
               segments=(12, 6))
    return b


def bone_style(seed):
    """Bone-pale, weathered: growth lines, dark pits eaten into it, stained apricot where the sand lay on it."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        col = C.chitin_gradient(n, BONE["top"] * 1.08, BONE["side"], BONE["bottom"])
        grain = 0.5 + 0.5 * np.sin(K.vn(p, 1.6, seed) * 9.0 + (p[:, 0] + p[:, 2]) * 7.0)
        col = col * (0.86 + 0.16 * grain)[:, None] * (1 + 0.12 * K.vn(p, 20, seed + 1))[:, None]
        pit = 1 - C.smoothstep(0.0, 0.16, np.abs(K.vn(p, 16, seed + 2)) ** 0.7)
        crack = (1 - C.smoothstep(0.0, 0.035, np.abs(K.vn(p, 4.0, seed + 3)))) * C.smoothstep(-0.1, 0.4, K.vn(p, 1.5, seed + 4))
        sand = (1 - C.smoothstep(0.0, 0.9, p[:, 2])) * 0.6
        col = C.lerp3(col, RED_DUNE["side"], sand)
        col = C.lerp3(col, BONE["seam"] * 0.6, np.clip(pit * 0.75 + crack * 0.8, 0, 1))
        s.albedo[idx] = col
        s.emit[idx] = 0.0
        s.disp[idx] = 0.006 * grain - 0.012 * pit - 0.01 * crack
        s.rough[idx] = 0.88
        s.fam[idx] = E.FAM_CHITIN
        s.flow[idx] = p[:, 2]
    return style


def red_dune_style(seed):
    """Red-apricot dune sand: ripples across the wind, darker lee faces, dark grit in the troughs."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        ripple = 0.5 + 0.5 * np.sin(p[:, 0] * 26 + 0.9 * np.sin(p[:, 1] * 3) + 2 * K.vn(p, 1.5, seed))
        lee = C.smoothstep(0.1, 0.6, -n[:, 0])
        grit = C.smoothstep(0.55, 0.8, K.vn(p, 40, seed + 1)) * (1 - ripple)
        col = C.lerp3(RED_DUNE["side"], RED_DUNE["top"], C.smoothstep(-0.2, 0.8, n[:, 2]))
        col = col * (0.88 + 0.14 * ripple)[:, None] * (1 - 0.22 * lee)[:, None]
        col = C.lerp3(col, np.array((0.14, 0.06, 0.05)), grit * 0.6)
        s.albedo[idx] = col
        s.emit[idx] = 0.0
        s.disp[idx] = 0.005 * ripple * (1 - lee)
        s.rough[idx] = 0.95
        s.fam[idx] = E.FAM_ROCK
        s.flow[idx] = p[:, 0]
    return style


RIB_DUNE = (Vector((0.0, 0.35, -0.4)), (2.75, 1.65, 1.05))


def rib_dune_z(x, y):
    c, r = RIB_DUNE
    q = 1 - ((x - c.x) / r[0]) ** 2 - ((y - c.y) / r[1]) ** 2
    return c.z + r[2] * math.sqrt(max(q, 0.0))


def dune_ribs():
    b = C.PartBuilder()
    rng = np.random.default_rng(6301)
    b.ellipsoid("Dune", RIB_DUNE[0], RIB_DUNE[1], rz(-4), style=red_dune_style(6302), segments=(56, 20), deform=smooth)
    for i, (x, y, r) in enumerate(((-2.2, -0.7, 0.85), (2.15, -0.45, 0.9), (0.4, -1.15, 1.0))):
        b.ellipsoid("Drift", Vector((x, y, -0.12)), (r * 1.15, r * 0.75, 0.32), rz(25 * (1 - i)), style=red_dune_style(6303 + i),
                    segments=(32, 12), deform=smooth)
    # The spine: vertebrae half buried along the dune's back, each with a hooked dorsal blade.
    spine_y = 1.0
    xs = np.linspace(-2.4, 2.3, 10)
    pts = [Vector((x, spine_y, rib_dune_z(x, spine_y) - 0.08)) for x in xs]
    b.tube("Spine", pts, [0.12] * len(pts), sides=8, samples=2, style=bone_style(6304), cap=0.4)
    for i, c in enumerate(pts):
        size = 0.27 - 0.06 * abs(i - 4) / 5
        b.ellipsoid("Vertebra", c, (size * 0.8, size, size * 0.75), rz(rng.uniform(-10, 10)), style=bone_style(6310 + i),
                    segments=(14, 8), deform=C.chiselled(9, 6310 + i, 0.25))
        b.shard("Dorsal", c + Vector((0, 0.05, size * 0.4)), Vector((-0.4, 0.5, 1.0)), size * 0.45, size * 2.4, sides=4, flute=0.25,
                bend=Vector((-0.25 * size, 0.1, -0.1)), style=bone_style(6320 + i))
    # The ribs: blade-flat arcs out of the spine, arching over towards the front; two still reach the sand.
    scales = (0.72, 0.92, 1.0, 0.95, 0.8, 0.62)
    for i, s_ in enumerate(scales):
        x = -2.0 + i * 0.8 + rng.uniform(-0.06, 0.06)
        sweep = 0.12 * (i - 2.5) / 2.5
        z0 = rib_dune_z(x, 0.9) - 0.3
        arch = i in (1, 4)
        pts = [Vector((x, 0.9, z0)), Vector((x + 0.04, 0.7, z0 + 1.3 * s_)), Vector((x + sweep, 0.2, z0 + 2.6 * s_)),
               Vector((x + sweep * 1.5, -0.5, z0 + 3.25 * s_)), Vector((x + sweep * 1.8, -1.1, z0 + 3.2 * s_))]
        if arch:
            pts += [Vector((x + sweep * 1.8, -1.5, 2.0 * s_)), Vector((x + sweep * 1.6, -1.6, 0.8)), Vector((x + sweep * 1.5, -1.55, -0.12))]
            radii = [0.25, 0.23, 0.2, 0.18, 0.16, 0.15, 0.16, 0.18]
        else:
            pts += [Vector((x + sweep * 2.0, -1.5, z0 + 2.6 * s_))]
            radii = [0.25, 0.23, 0.2, 0.17, 0.12, 0.04]
        radii = [r * (0.75 + 0.25 * s_) for r in radii]
        b.tube("Rib", pts, radii, sides=8, samples=4, style=bone_style(6330 + i), cap=0.5, flatten=0.55)
        # Serrations on the inner edge, pointing into the cage, and a branching spur off the back.
        centre = Vector((x, -0.3, z0 + 1.3 * s_))
        for j, t in enumerate((0.3, 0.45, 0.58, 0.72)):
            k = t * (len(pts) - 1)
            q = pts[int(k)].lerp(pts[min(int(k) + 1, len(pts) - 1)], k % 1.0)
            inward = (centre - q).normalized()
            b.shard("Serration", q + inward * 0.06, inward + Vector((rng.uniform(-0.2, 0.2), 0, 0)), 0.07, 0.32 * (0.7 + 0.3 * s_), sides=4,
                    flute=0.2, style=bone_style(6340 + 4 * i + j))
        q = pts[2]
        outward = (q - centre).normalized()
        b.shard("Spur", q, outward + Vector((0.35 * (1 if i % 2 else -1), 0, 0.4)), 0.1, 0.8 * s_, sides=5, flute=0.25, twist=0.5,
                bend=Vector((0.0, 0.0, 0.25 * s_)), style=bone_style(6370 + i))
        if i % 2 == 0:
            b.shard("Fork", q + outward * 0.35 + Vector((0, 0, 0.15)), outward + Vector((0, 0, 1.2)), 0.06, 0.4 * s_, sides=4, flute=0.2,
                    style=bone_style(6380 + i))
    for i in range(5):
        x = rng.uniform(-2.3, 2.3)
        y = rng.uniform(-1.35, -0.9)
        b.shard("Shard", Vector((x, y, -0.02)), Vector((rng.uniform(-0.6, 0.6), rng.uniform(-0.4, 0.2), 1.0)), rng.uniform(0.06, 0.09),
                rng.uniform(0.25, 0.45), sides=5, flute=0.2, style=bone_style(6390 + i))
    return b


def tuff_wall_style(seed, centre):
    """Layered tuff: buff, charcoal and rust beds in relief, grey ash on top, hot fissures only on the faces turned
    in towards the caldera."""
    centre = np.asarray(centre, dtype=float)

    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        zq = p[:, 2] * 3.2 + 0.6 * K.vn(p, 1.4, seed) + 0.25 * np.hypot(p[:, 0] - centre[0], p[:, 1] - centre[1])
        bed = np.floor(zq).astype(int) % 3
        col = np.stack([TUFF_BEDS[0], TUFF_BEDS[1], TUFF_BEDS[2]])[bed]
        edge = 1 - C.smoothstep(0.0, 0.08, np.abs((zq % 1.0) - 0.5) - 0.42)
        col = col * (0.85 + 0.2 * K.vn(p, 14, seed + 1))[:, None] * (0.75 + 0.25 * C.smoothstep(-0.6, 0.6, n[:, 2]))[:, None]
        col = C.lerp3(col, np.array((0.05, 0.045, 0.045)), edge * 0.35)
        d = centre[None, :2] - p[:, :2]
        d = d / np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-6)
        inward = C.smoothstep(0.15, 0.6, np.sum(n[:, :2] * d, axis=1))
        q = p * np.array((1.0, 1.0, 0.35))
        line = (1 - C.smoothstep(0.0, 0.07, np.abs(K.vn(q, 3.5, seed + 2)))) * C.smoothstep(-0.35, 0.15, K.vn(p, 1.3, seed + 3))
        lit = line * inward * C.smoothstep(3.0, 0.8, p[:, 2])
        ash = C.smoothstep(0.55, 0.85, n[:, 2] + 0.2 * K.vn(p, 5, seed + 4))
        col = C.lerp3(col, EMBER * 0.6, lit)
        col = C.lerp3(col, np.array(ASH_CAP) * (0.9 + 0.15 * K.vn(p, 22, seed + 5))[:, None], ash)
        s.albedo[idx] = col
        s.emit[idx] = np.clip(EMBER_HOT[None, :] * (lit * (1 - ash))[:, None], 0, 1)
        s.disp[idx] = 0.012 * (bed == 1) - 0.016 * line + 0.008 * ash + 0.006 * K.vn(p, 9, seed + 6)
        s.rough[idx] = 0.92
        s.fam[idx] = E.FAM_ROCK
        s.flow[idx] = p[:, 2]
    return style


CRATER_C = (0.0, -0.7)
CRATER_R = 1.7
CRATER_ARC = (22.0, 158.0)
CRATER_OUT, CRATER_IN, CRATER_CREST_S = 1.25, -0.5, 0.64


def crater_crest(t):
    """The crest height along the arc: highest left of centre, a bite out of it on the right, broken low at both ends."""
    body = 3.1 * math.sin(math.pi * (0.06 + 0.88 * t)) ** 0.7
    bite = 1.2 * math.exp(-((t - 0.7) / 0.06) ** 2)
    jag = 0.22 * abs(math.sin(t * 41.0)) + 0.12 * math.sin(t * 97.0)
    return max(0.6, body - bite + jag)


def crater_profile(t, s):
    """Cross-section: a long outer slope up to the crest, a steep inner cliff down to the caldera floor."""
    d = CRATER_OUT + (CRATER_IN - CRATER_OUT) * s
    h = crater_crest(t)
    if s < CRATER_CREST_S:
        z = h * (s / CRATER_CREST_S) ** 1.15
    else:
        z = h * (1 - ((s - CRATER_CREST_S) / (1 - CRATER_CREST_S)) ** 2.6)
    return d, z - 0.05


def crater_jitter(t, s, d, z):
    """Tuff beds as ledges in the slope, and a torn, uneven surface."""
    ledge = 0.09 * math.sin(z * 2 * math.pi * 2.1 + 1.3 * math.sin(t * 9))
    dd = ledge + 0.07 * math.sin(t * 29 + s * 7) * math.sin(s * math.pi)
    dz = 0.05 * math.sin(t * 53 + s * 11) * math.sin(s * math.pi)
    return dd, dz


def crater_rim():
    b = C.PartBuilder()
    rng = np.random.default_rng(6401)
    c0 = Vector((CRATER_C[0], CRATER_C[1], 0.0))
    S.slab(b, "Floor", (0.0, -0.55, 0.0), (1.7, 1.15, 0.18), rz(0), S.cracked(CHARCOAL, 6402, EMBER_HOT, amount=0.65, scale=2.6,
           width=0.1, top_only=True), 6402, planes=18, depth=0.15, squash=(0.5, 1.0), segments=(30, 10))
    path = K.arc_path(CRATER_C, CRATER_R, CRATER_ARC[0], CRATER_ARC[1], False)
    E.sweep(b, "Wall", path, crater_profile, lambda t, s: (CRATER_OUT + (CRATER_IN - CRATER_OUT) * s, -0.25), 96, 36,
            tuff_wall_style(6410, c0), jitter=crater_jitter)
    # A jagged crest: torn spikes leaning a little in over the caldera.
    for k in range(13):
        t = 0.04 + 0.92 * k / 12 + rng.uniform(-0.02, 0.02)
        point, normal = path(t)
        out = Vector((normal[0], normal[1], 0))
        d, z = crater_profile(t, CRATER_CREST_S)
        top = Vector((point[0], point[1], 0)) + out * (d + 0.05) + Vector((0, 0, z - 0.3))
        b.shard("Crest", top, -out * rng.uniform(0.2, 0.5) + Vector((0, 0, 1.0)), rng.uniform(0.22, 0.3), rng.uniform(0.5, 0.9),
                sides=5, twist=rng.uniform(-0.5, 0.5), flute=0.25, style=tuff_wall_style(6500 + k, c0))
    # Ledges of harder beds standing out of the outer slope.
    for k in range(9):
        t = rng.uniform(0.1, 0.9)
        s_ = rng.uniform(0.2, 0.5)
        point, normal = path(t)
        out = Vector((normal[0], normal[1], 0))
        d, z = crater_profile(t, s_)
        c = Vector((point[0], point[1], 0)) + out * (d + 0.08) + Vector((0, 0, z))
        S.slab(b, "Ledge", tuple(c), (0.32, 0.6, 0.14), rz(math.degrees(math.atan2(out.y, out.x))) @ S.ry(16),
               tuff_wall_style(6520 + k, c0), 6520 + k, segments=(14, 8), deform=E.boxy(6520 + k, power=0.3, chips=5, chip_depth=0.25))
    # The broken ends: blocks tumbled off the arc.
    for i in range(7):
        side = -1 if i % 2 else 1
        a = math.radians((CRATER_ARC[0] - 10) if side > 0 else (CRATER_ARC[1] + 10)) + rng.uniform(-0.15, 0.15)
        r = CRATER_R + rng.uniform(-0.1, 0.9)
        size = rng.uniform(0.2, 0.36)
        c = c0 + Vector((math.cos(a) * r, math.sin(a) * r, size * 0.4))
        S.slab(b, "Block", tuple(c), (size, size * 0.85, size * 0.65), rz(rng.uniform(0, 360)), tuff_wall_style(6540 + i, c0), 6540 + i,
               planes=9, depth=0.3, segments=(12, 8))
    return b


def glass_column_style(seed, edges=True):
    """Black glass columns: conchoidal ripples, a dim violet light along the broken top edges, ash drifted in patches
    on the treads and at the foot."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        shell = 0.5 + 0.5 * np.sin(K.vn(p, 2.4, seed) * 14.0 + p[:, 2] * 5.0)
        col = C.lerp3(GLASS, np.array((0.1, 0.085, 0.15)), C.smoothstep(0.5, 1.0, shell) * 0.85)
        joint = 1 - C.smoothstep(0.0, 0.025, np.abs(((p[:, 2] * 1.7 + 0.3 * K.vn(p, 2, seed + 1)) % 1.0) - 0.5) - 0.47)
        joint = joint * C.smoothstep(0.6, 0.2, np.abs(n[:, 2]))
        bevel = C.smoothstep(0.35, 0.55, n[:, 2]) * C.smoothstep(0.9, 0.75, n[:, 2]) * C.smoothstep(0.25, 0.5, p[:, 2]) * float(edges)
        tread = C.smoothstep(0.78, 0.95, n[:, 2])
        drift = tread * C.smoothstep(-0.45, -0.1, K.vn(p, 2.3, seed + 2) + 0.25 * K.vn(p, 8, seed + 3))
        foot = (1 - C.smoothstep(0.0, 0.3, p[:, 2])) * C.smoothstep(0.0, 0.4, K.vn(p, 3, seed + 4) + 0.3)
        dust = np.clip(drift + foot, 0, 1)
        glow = bevel * (1 - dust) * (0.7 + 0.3 * K.vn(p, 6, seed + 5))
        col = C.lerp3(col, np.array((0.02, 0.018, 0.024)), joint * 0.8)
        col = C.lerp3(col, VIOLET * 0.45, glow * 0.6)
        col = C.lerp3(col, np.array((0.6, 0.58, 0.56)) * (0.88 + 0.15 * K.vn(p, 24, seed + 6))[:, None], dust)
        s.albedo[idx] = col
        s.emit[idx] = np.clip(VIOLET[None, :] * (glow * 0.45)[:, None], 0, 1)
        s.disp[idx] = 0.002 * shell - 0.008 * joint + 0.008 * dust
        s.rough[idx] = np.clip(0.14 + 0.8 * dust + 0.3 * joint, 0.1, 1)
        s.fam[idx] = np.outer(1 - dust, E.FAM_CRYSTAL) + np.outer(dust, E.FAM_ROCK)
        s.flow[idx] = p[:, 2]
    return style


def hex_column(seed, aspect, chips=4, depth=0.22):
    """Deform for PartBuilder.ellipsoid (12 around): a hexagonal column with flat ends, its top edge broken off in
    a few conchoidal chips (cut in the scaled shape, so a tall column's chips stay chips)."""
    rng = np.random.default_rng(seed)
    dirs = rng.normal(size=(chips, 3))
    dirs[:, 2] = np.abs(dirs[:, 2]) * 0.7 + 0.5
    dirs /= np.linalg.norm(dirs, axis=1, keepdims=True)
    frac = 1.0 - rng.uniform(0.06, depth, chips)
    scale = np.array((1.0, 1.0, aspect))
    extent = np.hypot(dirs[:, 0], dirs[:, 1]) + dirs[:, 2] * aspect
    planes = extent * frac

    def deform(v):
        rho = math.hypot(v.x, v.y)
        a = math.atan2(v.y, v.x)
        k = math.cos(math.pi / 6) / math.cos(((a - math.pi / 6) % (math.pi / 3)) - math.pi / 6)
        side = min(1.0, rho * 3.5)
        u = np.array(((v.x / rho) * k * side if rho > 1e-6 else 0.0, (v.y / rho) * k * side if rho > 1e-6 else 0.0,
                      max(-1.0, min(1.0, v.z / 0.92))))
        q = u * scale
        dots = dirs @ q
        ok = dots > 1e-3
        r = float(np.min(planes[ok] / dots[ok])) if ok.any() else 1.0
        q = q * min(r, 1.0)
        return Vector(q / scale)
    return deform


def glass_stair():
    b = C.PartBuilder()
    rng = np.random.default_rng(6601)
    S.slab(b, "Apron", (0.0, 0.0, -0.05), (2.75, 2.0, 0.22), rz(6),
           K.rock(PALE_ASH_PAL, 6602, strata=6.0, crack=0.4, cap=(PALE_ASH, 0.6, 0.4), rough=0.95), 6602, planes=20, depth=0.12,
           squash=(0.5, 1.0), segments=(32, 10))
    d = 0.75
    rad = 0.405
    k = 0
    for r_ in range(-3, 4):
        for q_ in range(-5, 5):
            x = d * (q_ + 0.5 * r_)
            y = d * 0.866 * r_
            if (x / 2.45) ** 2 + (y / 1.75) ** 2 > 1.0:
                continue
            if rng.uniform() < 0.08:
                continue
            # One hex row is one step, climbing away from the play camera and a little to the right.
            h = 0.3 + 0.55 * (r_ + 3) + 0.07 * (x + 2.4) + rng.uniform(-0.03, 0.03)
            seed = 6610 + k
            tilt = rz(rng.uniform(0, 360)) @ S.rx(rng.uniform(0, 3))
            b.ellipsoid("Column", Vector((x, y, h / 2 - 0.08)), (rad, rad, h / 2 + 0.08),
                        tilt if h < 1.6 else Matrix.Identity(3),
                        style=glass_column_style(seed), segments=(12, 10), deform=hex_column(seed, (h / 2 + 0.08) / rad, chips=2, depth=0.14))
            k += 1
    # Fallen drums at the foot of the stair: columns snapped and toppled forward.
    for i, (x, y, yaw, length) in enumerate(((-1.6, -1.75, 20, 0.55), (0.5, -1.85, -35, 0.45), (1.9, -1.2, 70, 0.4))):
        b.ellipsoid("Drum", Vector((x, y, rad * 0.8)), (rad * 0.9, rad * 0.9, length), rz(yaw) @ S.rx(90) @ rz(rng.uniform(0, 60)),
                    style=glass_column_style(6700 + i, edges=False), segments=(12, 10), deform=hex_column(6700 + i, length / (rad * 0.9)))
    for i in range(6):
        a = rng.uniform(math.pi * 1.1, math.pi * 1.9)
        r = rng.uniform(1.9, 2.4)
        b.shard("Splinter", Vector((math.cos(a) * r * 1.1, math.sin(a) * r * 0.85, 0.0)),
                Vector((rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.2), 1.0)), rng.uniform(0.07, 0.11), rng.uniform(0.3, 0.5), sides=5,
                flute=0.3, style=glass_column_style(6720 + i))
    return b


# Round C2-L3 (levels 11 to 15): its own table and its own --part.
LANDMARKS3 = {
    "Landmark_QuotaRig": dict(fn=quota_rig, **LANDMARK),
    "Landmark_FurnaceCrown": dict(fn=furnace_crown, **LANDMARK),
    "Landmark_DuneRibs": dict(fn=dune_ribs, **LANDMARK),
    "Landmark_CraterRim": dict(fn=crater_rim, **LANDMARK),
    "Landmark_GlassStair": dict(fn=glass_stair, sharp=32, families=("crystal", "rock"), **LANDMARK),
}


# ------------------------------------------------------------------------------------------------ landmarks, levels 16 to 19
# Batch C2-L4: Landmark_AshRing (C2_16 Ash Ring), Landmark_EmberFan (C2_17 Ember Delta), Landmark_Crucible
# (C2_18 Smelter's Hollow), Landmark_GlassMonolith (C2_19 Black Glass Mesa).

ASH_OLIVE = K.pal((0.6, 0.6, 0.52), (0.44, 0.44, 0.38), (0.12, 0.12, 0.1), (0.08, 0.08, 0.07))
ASH_BEDS = (np.array((0.62, 0.62, 0.54)), np.array((0.4, 0.41, 0.35)), np.array((0.53, 0.52, 0.44)))
RED_HOT = np.array((1.0, 0.2, 0.06))


def welded_ash_style(seed, ember=0.0):
    """Welded ash beds: pale grey-olive courses in relief, the joints between them cut dark and deep, pores, and
    (`ember`) a faint warm seam left in a few low cracks."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        zq = p[:, 2] * 3.6 + 0.55 * K.vn(p, 1.3, seed) + 0.12 * p[:, 0]
        bed = np.floor(zq).astype(int) % 3
        col = np.stack(ASH_BEDS)[bed]
        joint = C.smoothstep(0.43, 0.49, np.abs((zq % 1.0) - 0.5))
        col = col * (0.84 + 0.22 * K.vn(p, 14, seed + 1))[:, None] * (0.72 + 0.28 * C.smoothstep(-0.6, 0.6, n[:, 2]))[:, None]
        col = C.lerp3(col, ASH_OLIVE["seam"], joint * 0.6)
        pores = 1 - C.smoothstep(0.0, 0.05, np.abs(K.vn(p, 38, seed + 2)))
        col = C.lerp3(col, ASH_OLIVE["bottom"], pores * 0.4)
        line = (1 - C.smoothstep(0.0, 0.035, np.abs(K.vn(p * np.array((1.0, 1.0, 0.4)), 4.0, seed + 3))))
        lit = line * C.smoothstep(-0.1, 0.35, K.vn(p, 1.2, seed + 4)) * C.smoothstep(2.0, 0.4, p[:, 2]) * ember
        col = C.lerp3(col, EMBER * 0.55, lit)
        s.albedo[idx] = col
        s.emit[idx] = np.clip(EMBER_HOT[None, :] * (lit * 0.8)[:, None], 0, 1)
        s.disp[idx] = 0.012 * (bed == 0) - 0.02 * joint - 0.005 * pores - 0.012 * line + 0.006 * K.vn(p, 9, seed + 5)
        s.rough[idx] = 0.93
        s.fam[idx] = E.FAM_ROCK
        s.flow[idx] = p[:, 2]
    return style


RING_R = 1.8


def ash_ring():
    b = C.PartBuilder()
    rng = np.random.default_rng(6801)
    S.slab(b, "Floor", (0.0, 0.0, -0.04), (2.45, 2.35, 0.2), rz(14),
           S.cracked(ASH_OLIVE, 6802, EMBER, amount=0.1, scale=2.4, width=0.06, top_only=True), 6802, planes=24, depth=0.12,
           squash=(0.5, 1.0), segments=(40, 10))
    # Eight stations round the ring; two of the stones have fallen sideways along it, a snapped stump where they stood.
    # The back pair (0, 1) stand straight and still carry the lintel; the front ones are lower so the camera sees in.
    heights = (3.2, 3.2, 2.75, 0.0, 2.05, 2.35, 0.0, 2.9)
    leans = (0.0, 0.0, 9.0, 0.0, -7.0, 11.0, 0.0, -10.0)
    tops = {}
    for i, h in enumerate(heights):
        deg = 67.5 + i * 45.0 + (0.0 if i < 2 else rng.uniform(-5, 5))
        a = math.radians(deg)
        out = Vector((math.cos(a), math.sin(a), 0))
        ember = 0.9 if i in (2, 5) else 0.0
        if h == 0.0:
            # The fallen stone lies along the ring on its face; the stump of it still stands at its station.
            S.slab(b, "Stump", tuple(out * RING_R + Vector((0, 0, 0.3))), (0.32, 0.5, 0.45), rz(deg + rng.uniform(-8, 8)),
                   welded_ash_style(6810 + i), 6810 + i, segments=(18, 12), deform=E.boxy(6810 + i, power=0.3, chips=10, chip_depth=0.4))
            tan = Vector((-out.y, out.x, 0)) * (1 if i == 3 else -1)
            length = 1.05
            rot = rz(deg + 90 * (1 if i == 3 else -1) + rng.uniform(-10, 10)) @ S.ry(84) @ rz(rng.uniform(-8, 8))
            b.ellipsoid("Fallen", out * (RING_R + 0.1) + tan * 1.25 + Vector((0, 0, 0.24)), (0.3, 0.5, length), rot,
                        style=welded_ash_style(6820 + i, ember=0.6), segments=(20, 16),
                        deform=E.boxy(6820 + i, power=0.3, chips=11, chip_depth=0.34))
            continue
        rot = rz(deg + rng.uniform(-6, 6)) @ S.ry(leans[i]) @ S.rx(rng.uniform(-3, 3))
        centre = out * RING_R + Vector((0, 0, h * 0.5 - 0.12))
        b.ellipsoid("Stone", centre, (0.3, 0.52, h * 0.5), rot, style=welded_ash_style(6830 + i, ember), segments=(22, 18),
                    deform=E.boxy(6830 + i, power=0.3, chips=11, chip_depth=0.3))
        tops[i] = centre + rot @ Vector((0, 0, h * 0.5))
        # Harder welded beds standing out of the stone as sharp ledges: the stone reads as layered from far off.
        for j, f in enumerate((-0.45, 0.05, 0.5)[: 2 + (h > 2.6)]):
            c = centre + rot @ Vector((0, 0, h * 0.5 * f))
            S.slab(b, "Bed", tuple(c), (0.4, 0.62, 0.075), rot @ rz(rng.uniform(-12, 12)), welded_ash_style(6840 + 3 * i + j),
                   6840 + 3 * i + j, planes=11, depth=0.4, squash=(0.9, 1.0), segments=(18, 8))
        # A chipped spur on the outer face of the taller stones.
        if h > 2.5:
            root = centre + rot @ Vector((0.2, 0.15, h * 0.25))
            b.shard("Spur", root, out * 0.6 + Vector((0, 0, 1.0)), 0.14, 0.7, sides=4, flute=0.25, twist=0.5,
                    style=welded_ash_style(6870 + i))
    # The lintel: one great block still bridging the back pair.
    mid = (tops[0] + tops[1]) * 0.5
    b.ellipsoid("Lintel", mid + Vector((0, 0, 0.12)), (0.34, 1.0, 0.24), rz(90 + rng.uniform(-3, 3)) @ S.rx(2),
                style=welded_ash_style(6880), segments=(24, 12), deform=E.boxy(6880, power=0.28, chips=10, chip_depth=0.3))
    for i in range(7):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(2.15, 2.5)
        size = rng.uniform(0.14, 0.26)
        S.slab(b, "Chip", (math.cos(a) * r, math.sin(a) * r, size * 0.3), (size, size * 0.8, size * 0.5), rz(rng.uniform(0, 360)),
               welded_ash_style(6890 + i), 6890 + i, planes=8, depth=0.35, segments=(12, 6))
    return b


def lava_finger_style(seed, heat=1.0):
    """Cooled pahoehoe: charcoal ropes bowed downstream across the flow, the crust broken into plates whose seams
    still glow orange near the vent and die out towards the toe, grey ash settling on the far end."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        t, radius, dist = C.tube_param(part, p)
        length = C.axis_length(part)
        rope = 0.5 + 0.5 * np.sin(t * length * 15.0 - 7.0 * (dist / np.maximum(radius, 1e-3)) ** 2 + 3.0 * K.vn(p, 2.5, seed))
        col = C.lerp3(CHARCOAL["bottom"], CHARCOAL["side"] * 1.25, rope) * (0.85 + 0.25 * K.vn(p, 22, seed + 1))[:, None]
        q = p * np.array((1.0, 1.0, 2.0))
        plate = (1 - C.smoothstep(0.0, 0.045, np.abs(K.vn(q, 3.4, seed + 2)))) * C.smoothstep(-0.35, 0.15, K.vn(p, 1.4, seed + 3))
        warm = C.smoothstep(0.95, 0.05, t) * heat
        groove = (1 - rope) * C.smoothstep(0.45, 0.0, t) * heat * 0.45
        lit = np.clip(plate * (0.45 + 0.55 * warm) + groove, 0, 1) * C.smoothstep(-0.4, 0.3, n[:, 2])
        ash = C.smoothstep(0.55, 0.95, t) * C.smoothstep(0.5, 0.9, n[:, 2] + 0.3 * K.vn(p, 6, seed + 4)) * 0.6
        col = C.lerp3(col, EMBER * 0.6, lit)
        col = C.lerp3(col, np.array(ASH_CAP) * 0.9, ash * (1 - lit))
        s.albedo[idx] = col
        s.emit[idx] = np.clip(EMBER_HOT[None, :] * (lit * (1 - ash))[:, None], 0, 1)
        s.disp[idx] = 0.012 * rope - 0.016 * plate + 0.004 * ash
        s.rough[idx] = 0.72 + 0.2 * rope
        s.fam[idx] = E.FAM_ROCK
        s.flow[idx] = t * length
    return style


FAN_VENT = Vector((0.1, 1.05, 0.0))


def ember_fan():
    b = C.PartBuilder()
    rng = np.random.default_rng(6901)
    v = FAN_VENT
    S.slab(b, "Mound", (v.x, v.y, -0.1), (1.25, 1.05, 1.25), rz(-12),
           S.cracked(CHARCOAL, 6902, EMBER, amount=0.35, scale=2.6, width=0.08), 6902, planes=18, depth=0.25,
           squash=(0.6, 1.0), segments=(30, 14))
    # The vent: a torn crust lip round a small molten core.
    top = v + Vector((0, 0, 0.98))
    b.ellipsoid("Core", top + Vector((0, 0, 0.02)), (0.42, 0.36, 0.16), style=S.molten(EMBER, 6903, crust=0.3,
                crust_col=(0.03, 0.015, 0.012), scale=7.0), segments=(20, 10))
    for k in range(9):
        a = 2 * math.pi * (k + rng.uniform(-0.2, 0.2)) / 9
        out = Vector((math.cos(a), math.sin(a), 0))
        size = rng.uniform(0.2, 0.28)
        b.ellipsoid("Lip", top + out * 0.48 + Vector((0, 0, rng.uniform(-0.06, 0.08))), (size, size * 0.75, size * 0.7),
                    rz(math.degrees(a)) @ S.ry(-25), style=S.cracked(CHARCOAL, 6905 + k, EMBER_HOT, amount=0.5, scale=4.0, width=0.07),
                    segments=(14, 8), deform=C.chiselled(10, 6905 + k, 0.35))
    # The fingers: ropey tongues pouring off the mound and fanning out over the ground towards the play camera.
    fingers = ((-165, 2.75, 0.4), (-140, 2.85, 0.46), (-115, 2.95, 0.5), (-92, 2.95, 0.52), (-68, 2.9, 0.5), (-42, 2.7, 0.46),
               (-15, 2.35, 0.4), (160, 1.75, 0.34), (20, 1.7, 0.32))
    for i, (deg, reach, w) in enumerate(fingers):
        a = math.radians(deg + rng.uniform(-4, 4))
        out = Vector((math.cos(a), math.sin(a), 0))
        tan = Vector((-out.y, out.x, 0))
        wob = rng.uniform(-0.25, 0.25)
        pts = [v + out * 0.45 + Vector((0, 0, 0.85)), v + out * 0.95 + Vector((0, 0, 0.4)), v + out * 1.4 + tan * wob * 0.4 + Vector((0, 0, 0.12)),
               v + out * (reach * 0.72) + tan * wob + Vector((0, 0, 0.09)), v + out * reach + tan * wob * 0.6 + Vector((0, 0, 0.06))]
        swell = rng.uniform(0.8, 1.35)
        b.tube("Finger", pts, [w * 0.6, w * 0.8 * swell, w, w * 1.1 * (2.0 - swell), w * 0.7 * swell], sides=12, samples=5, style=lava_finger_style(6910 + i),
               cap=0.6, flatten=0.3)
        # The toe: a bulbous lobe, its crust split open on the front with the last of the glow.
        toe = pts[-1] - out * 0.02
        b.ellipsoid("Toe", toe + Vector((0, 0, 0.03)), (w * 0.8, w * 0.65, 0.12), rz(deg), style=S.cracked(CHARCOAL, 6920 + i, EMBER,
                    amount=0.35, scale=5.0, width=0.07, top_only=True), segments=(16, 8), deform=C.chiselled(9, 6920 + i, 0.2))
        # A side lobe breaking out of the longer fingers.
        if reach > 2.6 and i % 2 == 0:
            root = v + out * (reach * 0.6) + tan * wob * 0.8
            side = tan * (1 if i % 4 == 0 else -1)
            b.tube("Lobe", [root + Vector((0, 0, 0.09)), root + side * 0.45 + out * 0.3 + Vector((0, 0, 0.07)),
                            root + side * 0.7 + out * 0.6 + Vector((0, 0, 0.05))], [w * 0.6, w * 0.55, w * 0.38], sides=10, samples=4,
                   style=lava_finger_style(6930 + i, heat=0.6), cap=0.6, flatten=0.32)
        # A breakout: the crust split open on the finger's back, fresh melt welling out.
        if i % 3 == 1:
            c = pts[2].lerp(pts[3], 0.5)
            b.ellipsoid("Breakout", c + Vector((0, 0, 0.1)), (w * 0.55, w * 0.38, 0.06), rz(deg + rng.uniform(-20, 20)),
                        style=S.molten(EMBER, 6935 + i, crust=0.3, crust_col=(0.03, 0.015, 0.012), scale=8.0), segments=(14, 6))
    # Rafted crust plates: broken slabs of the old skin tipped up on the flow near the vent, glowing at the breaks.
    for k in range(8):
        a = math.radians(rng.uniform(-170, -10))
        out = Vector((math.cos(a), math.sin(a), 0))
        r = rng.uniform(1.15, 1.9)
        size = rng.uniform(0.24, 0.36)
        c = v + out * r + Vector((0, 0, 0.12))
        S.slab(b, "Plate", tuple(c), (size, size * 0.8, 0.07), rz(math.degrees(a) + rng.uniform(-30, 30)) @ S.ry(rng.uniform(-28, 28)),
               S.cracked(CHARCOAL, 6940 + k, EMBER_HOT, amount=0.45, scale=6.0, width=0.06), 6940 + k, planes=9, depth=0.35,
               squash=(0.9, 1.0), segments=(14, 6))
    # Cinder blocks tumbled at the fan's edges.
    for k in range(9):
        side = 1 if k % 2 else -1
        a = math.radians(rng.uniform(-150, -100) if side < 0 else rng.uniform(-80, -30))
        r = rng.uniform(2.6, 3.1)
        size = rng.uniform(0.16, 0.3)
        c = v + Vector((math.cos(a) * r * 0.95, math.sin(a) * r * 0.85, size * 0.35))
        S.slab(b, "Cinder", tuple(c), (size, size * 0.85, size * 0.65), rz(rng.uniform(0, 360)),
               K.rock(CINDER, 6960 + k, crack=0.8, crack_glow=0.35, crack_color=EMBER, cap=(ASH_CAP, 0.7, 0.45)), 6960 + k,
               planes=9, depth=0.35, segments=(12, 6))
    return b


def corroded(seed, base=STEEL_DARK, amount=0.7):
    """Company steel left to the ash: blotches of rust eating the plate, long streaks run down the sides."""
    metal = steel(seed, base, dirt=0.5)

    def style(s, idx, part):
        metal(s, idx, part)
        p, n = s.p[idx], s.n[idx]
        blotch = C.smoothstep(-0.25, 0.3, K.vn(p, 2.2, seed + 1) + 0.45 * K.vn(p, 9, seed + 2)) * amount
        streak = C.smoothstep(-0.15, 0.35, K.vn(p * np.array((4.0, 4.0, 0.35)), 3, seed + 3)) * C.smoothstep(0.95, 0.4, n[:, 2])
        rr = np.clip(blotch + 0.6 * streak * amount, 0, 1)
        s.albedo[idx] = C.lerp3(s.albedo[idx], RUST * (0.7 + 0.4 * K.vn(p, 20, seed + 4))[:, None], rr)
        s.disp[idx] = s.disp[idx] + 0.006 * rr * K.vn(p, 30, seed + 5)
        s.rough[idx] = np.clip(0.62 + 0.3 * rr, 0, 1)
    return style


CRU_CENTRE = Vector((0.0, 0.35, 1.5))
CRU_TILT = 32.0


def crucible():
    b = C.PartBuilder()
    rng = np.random.default_rng(7001)
    S.slab(b, "Ground", (0.0, -0.1, -0.08), (2.4, 2.0, 0.22), rz(-6),
           rusted(S.cracked(SLAG, 7002, EMBER, amount=0.15, scale=2.4, width=0.07, top_only=True), 7003), 7002, planes=20, depth=0.12,
           squash=(0.5, 1.0), segments=(32, 10))
    # The vessel: a squat riveted bucket tipped forward on its trunnions, its mouth to the play camera.
    t = math.radians(CRU_TILT)
    axis = Vector((0, -math.sin(t), math.cos(t)))
    down = Vector((0, -math.cos(t), -math.sin(t)))
    c = CRU_CENTRE
    body = [c - axis * 0.85, c - axis * 0.45, c, c + axis * 0.45, c + axis * 0.78]
    radii = [0.62, 0.86, 0.95, 1.0, 1.04]
    b.tube("Vessel", body, radii, sides=22, samples=4, style=corroded(7010), cap=0.02)
    mouth = c + axis * 0.8
    lip = [mouth + (Vector((math.cos(a), 0, 0)) + down * -math.sin(a)) * 1.08 for a in np.linspace(0, 2 * math.pi, 17)]
    b.tube("Lip", lip, [0.11] * len(lip), sides=8, samples=3, style=corroded(7011, STEEL), cap=0.1)
    b.ellipsoid("Melt", mouth - axis * 0.05, (0.9, 0.9, 0.07), Matrix.Rotation(t, 3, "X"),
                style=S.molten(EMBER, 7012, crust=0.5, crust_col=(0.035, 0.02, 0.018), scale=5.0), segments=(22, 8))
    # Riveted hoops round the body.
    for j, f in enumerate((-0.55, 0.1, 0.6)):
        cc = c + axis * f
        r = float(np.interp(f, (-0.85, -0.45, 0.0, 0.45, 0.78), radii)) + 0.03
        ring = [cc + (Vector((math.cos(a), 0, 0)) + down * -math.sin(a)) * r for a in np.linspace(0, 2 * math.pi, 15)]
        b.tube("Hoop", ring, [0.075] * len(ring), sides=6, samples=3, style=corroded(7020 + j, STEEL), cap=0.1, flatten=0.6)
        for k in range(10):
            a = 2 * math.pi * k / 10 + 0.3 * j
            b.ellipsoid("Rivet", cc + (Vector((math.cos(a), 0, 0)) + down * -math.sin(a)) * (r + 0.05), (0.055, 0.055, 0.055),
                        style=corroded(7025 + j, STEEL), segments=(8, 6))
    # Trunnions on a rusted A-frame each side, the A-frames set on broken stone cradle blocks.
    for i, sx in enumerate((-1, 1)):
        pin = Vector((sx * 1.05, c.y, c.z))
        b.tube("Trunnion", [pin - Vector((sx * 0.25, 0, 0)), pin + Vector((sx * 0.32, 0, 0))], [0.17, 0.15], sides=10, samples=1,
               style=corroded(7030 + i, STEEL), cap=0.2)
        block = Vector((sx * 1.3, c.y + 0.05, 0.32))
        S.slab(b, "Cradle", tuple(block), (0.42, 0.72, 0.42), rz(sx * 6 + rng.uniform(-4, 4)),
               K.rock(RUST_ROCK, 7035 + i, strata=10.0, crack=0.9, cap=(ASH_CAP, 0.8, 0.4)), 7035 + i, segments=(18, 10),
               deform=E.boxy(7035 + i, power=0.3, chips=10, chip_depth=0.35))
        top = pin + Vector((sx * 0.3, 0, 0.12))
        for k, dy in enumerate((-0.5, 0.5)):
            b.tube("Frame", [block + Vector((0, dy, 0.3)), top.lerp(block + Vector((0, dy, 0.3)), 0.5), top], [0.1, 0.09, 0.09], sides=6,
                   samples=1, style=corroded(7040 + 2 * i + k, STEEL_DARK), cap=0.2)
        b.ellipsoid("Bearing", top, (0.2, 0.24, 0.2), style=corroded(7045 + i, STEEL), segments=(12, 8),
                    deform=E.boxy(7045 + i, power=0.3, chips=3, chip_depth=0.1))
    # A hazard-banded tie beam behind, gone to rust like the rest.
    b.tube("Tie", [Vector((-1.3, c.y + 0.75, 0.75)), Vector((1.3, c.y + 0.75, 0.75))], [0.1, 0.1], sides=6, samples=1,
           style=rusted(hazard(7050, 0.3), 7051), cap=0.2)
    # The middle cradle stone the vessel's foot sits on, broken in two.
    for k, sx in enumerate((-1, 1)):
        S.slab(b, "Seat", (sx * 0.32, c.y + 0.6, 0.3), (0.36, 0.42, 0.36), rz(sx * 14) @ S.ry(sx * 8),
               K.rock(RUST_ROCK, 7055 + k, crack=0.9, cap=(ASH_CAP, 0.8, 0.4)), 7055 + k, segments=(16, 10),
               deform=E.boxy(7055 + k, power=0.3, chips=8, chip_depth=0.35))
    # The pour: slag frozen running out over the lip and down to the ground, spreading into a cooled tongue.
    spout = mouth + down * 1.0
    pour = [spout + axis * 0.02, spout + Vector((0, -0.18, -0.45)), Vector((0.05, spout.y - 0.4, 0.35)), Vector((0.12, spout.y - 0.7, 0.1)),
            Vector((0.3, spout.y - 1.2, 0.06)), Vector((0.5, spout.y - 1.6, 0.04))]
    b.tube("Pour", pour, [0.24, 0.22, 0.28, 0.42, 0.5, 0.36], sides=12, samples=5, style=slag_run_style(7060, heat=0.3), cap=0.5,
           flatten=0.55)
    b.tube("Spill", [pour[3], pour[3] + Vector((-0.6, -0.35, -0.03)), pour[3] + Vector((-1.0, -0.8, -0.05))], [0.32, 0.3, 0.2], sides=10,
           samples=4, style=slag_run_style(7061, heat=0.4), cap=0.5, flatten=0.3)
    # Slag ingots: cast bars dropped round the hollow.
    for k in range(7):
        a = rng.uniform(math.pi * 0.9, math.pi * 2.1)
        r = rng.uniform(1.9, 2.4)
        cc = Vector((math.cos(a) * r, math.sin(a) * r * 0.85 - 0.1, 0.11))
        b.ellipsoid("Ingot", cc, (0.3, 0.15, 0.13), rz(rng.uniform(0, 180)) @ S.rx(rng.uniform(-6, 6)),
                    style=K.rock(SLAG, 7070 + k, crack=0.8, crack_glow=0.2, crack_color=EMBER, cap=(ASH_CAP, 0.6, 0.5)),
                    segments=(14, 8), deform=E.boxy(7070 + k, power=0.22, chips=3, chip_depth=0.12))
    return b


def split_glass_style(seed, split=(0.0, 0.0), side=1.0, heat=1.0, ash=0.85):
    """Black glass split open: conchoidal scallops on the faces, matte pale ash on the up faces and the foot, and the
    faces that look into the split lit deep red from inside, the light threading out along a few cracks."""
    split = np.asarray(split, dtype=float)

    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        shell = 0.5 + 0.5 * np.sin(K.vn(p, 2.0, seed) * 16.0 + p[:, 2] * 4.0 + 2.0 * K.vn(p, 6, seed + 1))
        col = C.lerp3(GLASS, np.array((0.1, 0.08, 0.1)), C.smoothstep(0.55, 1.0, shell) * 0.8)
        facing = C.smoothstep(0.15, 0.7, -side * n[:, 0])
        near = C.smoothstep(0.75, 0.05, np.abs(p[:, 0] - split[0]))
        crack = (1 - C.smoothstep(0.0, 0.03, np.abs(K.vn(p, 4.5, seed + 2)))) * C.smoothstep(-0.15, 0.35, K.vn(p, 1.3, seed + 3))
        lit = np.clip(facing * near * (0.45 + 0.55 * crack) + crack * near * 0.6, 0, 1) * C.smoothstep(3.6, 1.2, p[:, 2]) * heat
        lying = C.smoothstep(0.55, 0.9, n[:, 2] + 0.2 * K.vn(p, 6, seed + 4))
        foot = 1 - C.smoothstep(0.02, 0.4, p[:, 2] + 0.15 * K.vn(p, 4, seed + 5))
        dust = np.clip(lying + foot, 0, 1) * ash
        col = C.lerp3(col, RED_HOT * 0.45, lit)
        col = C.lerp3(col, np.array(PALE_ASH) * (0.85 + 0.2 * K.vn(p, 25, seed + 6))[:, None], dust)
        s.albedo[idx] = col
        s.emit[idx] = np.clip(RED_HOT[None, :] * (lit * (1 - dust))[:, None], 0, 1)
        s.disp[idx] = 0.008 * shell - 0.008 * crack + 0.008 * dust
        s.rough[idx] = np.clip(0.32 + 0.6 * dust + 0.1 * crack, 0.1, 1)
        s.fam[idx] = np.outer(1 - dust, E.FAM_CRYSTAL) + np.outer(dust, E.FAM_ROCK)
        s.flow[idx] = p[:, 2]
    return style


def glass_half(seed, side, drop=0.4):
    """Deform for PartBuilder.ellipsoid: one half of a split slab of glass, flat-faced with conchoidal chips cut out,
    its top snapped off in a jagged line that falls away towards the split (side -1: left half, +1: right half)."""
    box = E.boxy(seed, power=0.18, chips=12, chip_depth=0.3)

    def deform(v):
        u = box(v)
        inner = max(0.0, -side * u.x)
        top = 0.95 - drop * inner + 0.08 * math.sin(u.x * 19 + seed) + 0.05 * math.sin(u.y * 11 + seed * 2)
        return Vector((u.x, u.y, min(u.z, top)))
    return deform


def glass_monolith():
    b = C.PartBuilder()
    rng = np.random.default_rng(7101)
    S.slab(b, "Apron", (0.0, 0.0, -0.06), (2.5, 1.9, 0.24), rz(-8),
           K.rock(PALE_ASH_PAL, 7102, strata=6.0, crack=0.4, cap=(PALE_ASH, 0.7, 0.35), rough=0.95), 7102, planes=20, depth=0.12,
           squash=(0.5, 1.0), segments=(32, 10))
    # One wide slab split down the middle, the halves leaning apart; the left still stands to full height, the
    # right lost its top (it lies in front), and the split between them is red-hot inside.
    halves = ((-1, Vector((-1.08, 0.05, 1.95)), (0.9, 0.42, 2.05), -7.0, 0.5), (1, Vector((1.06, -0.04, 1.62)), (0.86, 0.4, 1.72), 8.0, 0.7))
    for i, (side, centre, radii, lean, drop) in enumerate(halves):
        b.ellipsoid("Half", centre, radii, rz(6) @ S.ry(lean) @ S.rx(rng.uniform(-3, 3)),
                    style=split_glass_style(7110 + i, side=side), segments=(30, 26), deform=glass_half(7110 + i, side, drop))
    b.ellipsoid("Seam", Vector((0.0, 0.0, 1.15)), (0.22, 0.3, 1.25), rz(6), style=S.molten(RED_HOT, 7115, crust=0.4,
                crust_col=(0.03, 0.01, 0.01), scale=5.0), segments=(14, 16), deform=C.chiselled(12, 7115, 0.25))
    # The fallen top of the right half, lying on its face in front, its broken edge still warm.
    b.ellipsoid("Fallen", Vector((1.45, -1.3, 0.26)), (0.62, 0.32, 0.82), rz(-62) @ S.rx(-82),
                style=split_glass_style(7120, split=(1.45, 0.0), side=1.0, heat=0.5, ash=0.3), segments=(24, 18), deform=glass_half(7120, 1, 0.3))
    # Conchoidal flakes struck off the faces, leaning against the foot.
    for k, (x, y, deg) in enumerate(((-1.75, -0.35, -150), (-0.4, -0.55, -100), (0.45, -0.5, -80), (1.75, 0.3, -10), (-1.5, 0.55, 140))):
        b.ellipsoid("Flake", Vector((x, y, 0.32)), (0.36, 0.08, 0.42), rz(deg + 90) @ S.rx(rng.uniform(15, 30) * (1 if y < 0 else -1)),
                    style=split_glass_style(7125 + k, heat=0.0), segments=(14, 10), deform=E.boxy(7125 + k, power=0.25, chips=5, chip_depth=0.3))
    # The skirt: black glass shards fanned out round the foot, half drowned in pale ash drifts.
    for k in range(12):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(1.25, 2.2)
        base = Vector((math.cos(a) * r * 1.05, math.sin(a) * r * 0.8, 0.02))
        b.shard("Shard", base, Vector((math.cos(a) * 0.55, math.sin(a) * 0.55, 1.0)), rng.uniform(0.08, 0.15), rng.uniform(0.35, 0.85),
                sides=5, flute=0.3, twist=rng.uniform(-0.4, 0.4), style=obsidian_style(7130 + k, RED_HOT, edge=0.2, ash=0.55))
    for k, (x, y, rx_, ry_) in enumerate(((-1.25, -0.6, 0.9, 0.55), (0.35, -0.65, 0.85, 0.5), (1.4, 0.55, 0.8, 0.55), (-1.1, 0.75, 0.8, 0.5))):
        b.ellipsoid("Drift", Vector((x, y, -0.05)), (rx_, ry_, 0.34), rz(rng.uniform(-30, 30)),
                    style=K.rock(PALE_ASH_PAL, 7150 + k, strata=4.0, crack=0.2, cap=(PALE_ASH, 0.8, 0.3), rough=0.95), segments=(24, 10),
                    deform=smooth)
    return b


# Batch C2-L4 (levels 16 to 19): its own table and its own --part.
LANDMARKS4 = {
    "Landmark_AshRing": dict(fn=ash_ring, **LANDMARK),
    "Landmark_EmberFan": dict(fn=ember_fan, **LANDMARK),
    "Landmark_Crucible": dict(fn=crucible, **LANDMARK),
    "Landmark_GlassMonolith": dict(fn=glass_monolith, sharp=32, families=("crystal", "rock"), **LANDMARK),
}


# ------------------------------------------------------------------------------------------------ landmark, level 20
# Batch C2-L5: Landmark_BroodSpire (C2_20 Matriarch's Caldera).

EGG = K.pal((0.3, 0.15, 0.12), (0.19, 0.085, 0.07), (0.05, 0.025, 0.02), (0.03, 0.012, 0.01))
BROOD_C = Vector((0.0, 0.45, 0.0))
# The claw hooks sideways and a little forward, so the play camera (from the front, above) sees the hook in profile.
SPIRE_DIR = Vector((-0.3, 0.1, 1.0))
SPIRE_BEND = Vector((2.3, -0.7, -1.3))


def claw_profile(seed):
    """finger_profile kept thick far up, so the hook still has body where it turns."""
    rng = np.random.default_rng(seed)
    steps = rng.uniform(5.0, 8.0)

    def profile(t):
        return (1.0 - t) ** 0.55 * (0.8 + 0.2 * ((t * steps) % 1.0)) * (0.8 + 0.2 * min(1.0, t * 6))
    return profile


def pod_shape(seed, ridges=7, depth=0.1, cut=None):
    """Deform for PartBuilder.ellipsoid: a leathery egg pod, pointed at the top, with sharp creased ridges running
    pole to pole; `cut` slices the top off in a torn, jagged rim (an egg split open and empty)."""
    rng = np.random.default_rng(seed)
    phase = rng.uniform(0, 2 * math.pi)

    def deform(v):
        a = math.atan2(v.y, v.x) + 0.35 * v.z
        r = (1 - depth * abs(math.sin(ridges * a * 0.5))) * (1 - 0.28 * max(0.0, v.z)) * (1 + 0.04 * math.sin(v.z * 9 + phase))
        z = v.z
        if cut is not None:
            z = min(z, cut + 0.09 * math.sin(a * 5 + phase) + 0.06 * math.sin(a * 11 + 2 * phase))
        return Vector((v.x * r, v.y * r, z))
    return deform


def egg_style(seed, cut=None):
    """Leathery egg skin: dark oxblood with paler ridge crests and fine wrinkles, a web of splits glowing ember from
    inside; an opened egg's cavity is charred black with only a dull glow left at the bottom."""
    skin = S.cracked(EGG, seed, EMBER, amount=0.4 if cut is None else 0.15, scale=7.0, width=0.07, rough=0.9)

    def style(s, idx, part):
        skin(s, idx, part)
        p, n = s.p[idx], s.n[idx]
        q = C.local_points(part, p)
        a = np.arctan2(q[:, 1], q[:, 0]) + 0.35 * q[:, 2]
        crest = C.smoothstep(0.7, 0.98, np.cos(7 * a))
        wrinkle = 0.5 + 0.5 * np.sin(q[:, 2] * 38 + 3 * K.vn(p, 4, seed + 1))
        s.albedo[idx] = C.lerp3(s.albedo[idx] * (0.85 + 0.2 * wrinkle)[:, None], EGG["top"] * 1.3, crest * 0.4)
        s.disp[idx] = s.disp[idx] + 0.006 * wrinkle + 0.006 * crest
        s.fam[idx] = E.FAM_CHITIN
        if cut is not None:
            hollow = C.smoothstep(cut - 0.25, cut - 0.05, q[:, 2]) * C.smoothstep(0.4, 0.8, n[:, 2])
            ember = hollow * C.smoothstep(0.3, 0.0, np.hypot(q[:, 0], q[:, 1])) * 0.5
            s.albedo[idx] = C.lerp3(s.albedo[idx], np.array((0.02, 0.012, 0.01)), hollow)
            s.albedo[idx] = C.lerp3(s.albedo[idx], RED_HOT * 0.4, ember)
            s.emit[idx] = s.emit[idx] * (1 - hollow)[:, None] + RED_HOT[None, :] * ember[:, None]
    return style


def cinder_rib_style(seed):
    """A charcoal cinder rib: rough clinker, ember seams in its cracks, pale ash on the up faces."""
    return K.rock(CHARCOAL, seed, strata=14.0, crack=0.9, crack_glow=0.9, crack_color=EMBER, cap=(ASH_CAP, 0.35, 0.55), rough=0.9)


def brood_spire():
    b = C.PartBuilder()
    rng = np.random.default_rng(7201)
    c = BROOD_C
    S.slab(b, "Mound", (0.0, 0.15, -0.25), (2.3, 1.9, 0.85), rz(-10),
           S.cracked(CINDER, 7202, EMBER, amount=0.02, scale=4.5, width=0.05), 7202, planes=20, depth=0.22,
           squash=(0.5, 1.0), segments=(36, 12))
    # The spire: one great claw of black glass, rising and hooking forward over the clutch, a broken twin beside it.
    b.shard("Spire", c + Vector((-0.35, 0.1, 0.05)), SPIRE_DIR, 0.8, 4.8, sides=5, twist=0.9, flute=0.3, rings=18,
            bend=SPIRE_BEND, profile=claw_profile(7203), style=obsidian_style(7203, EMBER_HOT, edge=0.4, ash=0.4))
    b.shard("Twin", c + Vector((0.6, 0.15, 0.05)), Vector((0.3, 0.1, 1.0)), 0.42, 2.2, sides=5, twist=-0.7, flute=0.3, rings=12,
            bend=Vector((-0.7, -0.3, -0.25)), profile=finger_profile(7204), style=obsidian_style(7204, EMBER_HOT, edge=0.4, ash=0.4))
    # Barbs off the claw's back.
    for k, t in enumerate((0.35, 0.55, 0.72)):
        root = c + Vector((-0.35, 0.1, 0.05)) + SPIRE_DIR.normalized() * 4.8 * t + SPIRE_BEND * t * t
        b.shard("Barb", root + Vector((-0.15, 0, 0)), Vector((-1.0, rng.uniform(-0.3, 0.3), 0.7)), 0.13, 0.55 - 0.1 * k, sides=4, flute=0.3,
                twist=0.4, bend=Vector((0, 0, 0.15)), style=obsidian_style(7205 + k, EMBER_HOT, edge=0.3, ash=0.3))
    # The ribs: charcoal cinder ribs rooted round the back and sides, curling up and in towards the claw like a cage.
    for i, (deg, s_) in enumerate(((8, 0.6), (45, 0.75), (90, 0.82), (135, 0.75), (172, 0.6))):
        a = math.radians(deg + rng.uniform(-5, 5))
        out = Vector((math.cos(a), math.sin(a), 0))
        pts = [c + out * 1.55 + Vector((0, 0, 0.05)), c + out * 1.78 + Vector((0, 0, 0.9 * s_)), c + out * 1.55 + Vector((0, 0, 1.75 * s_)),
               c + out * 0.95 + Vector((0, 0, 2.2 * s_)), c + out * 0.55 + Vector((0, 0, 2.05 * s_))]
        b.tube("Rib", pts, [0.3, 0.26, 0.2, 0.12, 0.03], sides=8, samples=4, style=cinder_rib_style(7210 + i), cap=0.6, flatten=0.55)
        for j, t in enumerate((0.35, 0.6)):
            q = pts[1].lerp(pts[2], t * 2) if t < 0.5 else pts[2].lerp(pts[3], (t - 0.5) * 2)
            inward = (c + Vector((0, 0, q.z)) - q).normalized()
            b.shard("Thorn", q + inward * 0.08, inward + Vector((0, 0, 0.5)), 0.08, 0.38, sides=4, flute=0.2,
                    style=cinder_rib_style(7220 + 2 * i + j))
    # Two snapped rib stumps in front, low, so the camera sees the clutch.
    for k, deg in enumerate((-35, -150)):
        a = math.radians(deg)
        out = Vector((math.cos(a), math.sin(a), 0))
        b.shard("Stump", c + out * 1.6 + Vector((0, 0, 0.0)), out * 0.3 + Vector((0, 0, 1.0)), 0.2, 0.8 + 0.25 * k, sides=5, flute=0.3,
                twist=0.6, bend=-out * 0.25, profile=finger_profile(7235 + k), style=cinder_rib_style(7235 + k))
    # The clutch: leathery pods half sunk in the cinder at the claw's foot; two are split open and empty.
    pods = ((-0.95, -0.6, 0.5, None), (-0.25, -1.05, 0.56, None), (0.6, -0.85, 0.48, 0.25), (1.1, -0.25, 0.46, None),
            (-1.25, 0.1, 0.44, 0.15))
    for k, (x, y, h, cut) in enumerate(pods):
        rot = rz(rng.uniform(0, 360)) @ S.rx(rng.uniform(-14, 14)) @ S.ry(rng.uniform(-14, 14))
        b.ellipsoid("Pod", Vector((x, y, 0.12 + 0.35 * h)), (h * 0.62, h * 0.6, h), rot, style=egg_style(7240 + k, cut),
                    segments=(24, 14), deform=pod_shape(7240 + k, cut=cut))
        if cut is not None:
            # Torn shell flaps peeled back from the opened rim.
            for j in range(3):
                aa = rng.uniform(0, 2 * math.pi)
                out = Vector((math.cos(aa), math.sin(aa), 0))
                b.shard("Flap", Vector((x, y, 0.12 + 0.35 * h)) + out * h * 0.42 + Vector((0, 0, h * 0.05)), out * 0.6 + Vector((0, 0, 1.0)),
                        h * 0.24, h * 0.6, sides=4, flute=0.15, bend=out * 0.08 + Vector((0, 0, -0.08)), style=egg_style(7250 + 3 * k + j))
    # Black glass shards and pale ash drifts round the foot.
    for k in range(10):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(1.6, 2.25)
        base = Vector((math.cos(a) * r * 1.05, 0.1 + math.sin(a) * r * 0.85, 0.02))
        b.shard("Shard", base, Vector((math.cos(a) * 0.5, math.sin(a) * 0.5, 1.0)), rng.uniform(0.08, 0.14), rng.uniform(0.3, 0.75),
                sides=5, flute=0.3, twist=rng.uniform(-0.4, 0.4), style=obsidian_style(7270 + k, EMBER_HOT, edge=0.25, ash=0.5))
    for k, (x, y, rx_, ry_) in enumerate(((-1.75, -0.95, 0.55, 0.35), (1.7, -0.95, 0.5, 0.32), (1.85, 0.95, 0.45, 0.3))):
        b.ellipsoid("Drift", Vector((x, y, -0.08)), (rx_, ry_, 0.14), rz(rng.uniform(-30, 30)),
                    style=K.rock(ASH_TUFF, 7290 + k, strata=4.0, crack=0.2, cap=(ASH_CAP, 0.3, 0.5), rough=0.95), segments=(24, 10),
                    deform=smooth)
    return b


# Batch C2-L5 (level 20): its own table and its own --part.
LANDMARKS5 = {
    "Landmark_BroodSpire": dict(fn=brood_spire, sharp=32, families=("crystal", "rock"), **LANDMARK),
}


def loose_parts(obj):
    """The mesh's separate pieces as (triangles, lowest z, highest z), largest first: a piece whose lowest point is
    above the ground floats (the fuse welds everything that overlaps, so a floater is a part that touches nothing)."""
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    seen = set()
    out = []
    for start in bm.verts:
        if start.index in seen:
            continue
        stack = [start]
        seen.add(start.index)
        faces = set()
        lo, hi = start.co.z, start.co.z
        while stack:
            v = stack.pop()
            lo, hi = min(lo, v.co.z), max(hi, v.co.z)
            faces.update(f.index for f in v.link_faces)
            for e in v.link_edges:
                o = e.other_vert(v)
                if o.index not in seen:
                    seen.add(o.index)
                    stack.append(o)
        out.append((len(faces), round(lo, 3), round(hi, 3)))
    bm.free()
    return sorted(out, reverse=True)


def drop_crumbs(asset, short, limit=12):
    """The decimate can tear a needle's tip off as a two-triangle crumb hanging in the air (the loose-part lesson).
    Deletes loose pieces under `limit` triangles from the game mesh and writes the FBX and the report's count again;
    the bake is untouched (the remaining faces keep their UVs)."""
    import bmesh
    import json
    mesh = asset.low.data
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bm.verts.ensure_lookup_table()
    seen, doomed = set(), []
    for start in bm.verts:
        if start.index in seen:
            continue
        stack, piece, faces = [start], [start], set()
        seen.add(start.index)
        while stack:
            v = stack.pop()
            faces.update(v.link_faces)
            for e in v.link_edges:
                o = e.other_vert(v)
                if o.index not in seen:
                    seen.add(o.index)
                    stack.append(o)
                    piece.append(o)
        if len(faces) < limit:
            doomed.extend(piece)
    if doomed:
        bmesh.ops.delete(bm, geom=doomed, context="VERTS")
        bm.to_mesh(mesh)
        mesh.update()
    bm.free()
    if not doomed:
        return
    name = CONT.name(short)
    folder = os.path.join(CONT.dir, name)
    C.export_fbx(os.path.join(folder, name + ".fbx"), [asset.low], animated=False)
    path = os.path.join(folder, name + "_report.json")
    with open(path, encoding="utf-8") as f:
        report = json.load(f)
    report["game_tris"] = C.tri_count(asset.low)
    with open(path, "w", encoding="utf-8") as f:
        json.dump(report, f, indent=2)
    C.log("crumbs", short, "removed", len(doomed), "vertices; game_tris", report["game_tris"])


def inspect(built, out):
    """Per landmark: the loose-part list in the log, and a four-angle turnaround plus a play-camera still."""
    for short, asset in built.items():
        parts = loose_parts(asset.low)
        C.log("loose", short, len(parts), "pieces", "FLOATING" if any(lo > 0.06 for _, lo, _ in parts) else "all grounded", parts[:12])
    for short, asset in built.items():
        dims = asset.low.dimensions
        S.sheet(CONT.key.lower() + "_" + short.lower(), [asset.low], os.path.join(out, "turn"), max(dims.x, dims.y, dims.z),
                others=[a.low for a in built.values()], target_z=dims.z * 0.4, elevation=38)


def main():
    args = C.cli_args()
    part = args.get("part", "all")
    only = args.get("only")
    out = args.get("preview") or os.path.join(C.REPO, "ArtSource", "Previews", "C2F8a", "Marks")
    os.makedirs(out, exist_ok=True)
    render = not args.get("norender")
    if part in ("decor", "all"):
        C.reset_scene()
        K.run_assets(CONT, DECOR, out, only, render, "C2F8a_Decor")
    if part in ("landmarks", "all"):
        C.reset_scene()
        K.run_assets(CONT, LANDMARKS, out, only, render, "C2F8a_Landmarks")
    if part in ("landmarks2", "all"):
        C.reset_scene()
        built, _ = K.run_assets(CONT, LANDMARKS2, out, only, False, "C2L2_Landmarks")
        for short, asset in built.items():
            drop_crumbs(asset, short)
        if render and built:
            K.asset_previews(CONT, built, out, "C2L2_Landmarks")
        if render and args.get("turn"):
            inspect(built, out)
    if part in ("landmarks3", "all"):
        C.reset_scene()
        built, _ = K.run_assets(CONT, LANDMARKS3, out, only, False, "C2L3_Landmarks")
        for short, asset in built.items():
            drop_crumbs(asset, short)
        if render and built:
            K.asset_previews(CONT, built, out, "C2L3_Landmarks")
        if render and args.get("turn"):
            inspect(built, out)
    if part in ("landmarks4", "all"):
        C.reset_scene()
        built, _ = K.run_assets(CONT, LANDMARKS4, out, only, False, "C2L4_Landmarks")
        for short, asset in built.items():
            drop_crumbs(asset, short)
        if render and built:
            K.asset_previews(CONT, built, out, "C2L4_Landmarks")
        if render and args.get("turn"):
            inspect(built, out)
    if part in ("landmarks5", "all"):
        C.reset_scene()
        built, _ = K.run_assets(CONT, LANDMARKS5, out, only, False, "C2L5_Landmarks")
        for short, asset in built.items():
            drop_crumbs(asset, short)
        if render and built:
            K.asset_previews(CONT, built, out, "C2L5_Landmarks")
        if render and args.get("turn"):
            inspect(built, out)


main()
