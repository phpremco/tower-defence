"""The ice a gun is frozen in by the Frost Warden's cold ring (5 s), in two states, as static props:

- `Gun_IceShell`: a collar of grown ice gripping the pad and a cage of leaning spikes over the gun, gaps between them so the
  gun, its stars and its colour still read; a frost apron on the ground.
- `Gun_IceShell_Cracked`: the same ice in the last second, split: every piece pushed out and tipped away, two spikes fallen,
  the cracks lit. On release the engine hides it with the ice shard burst it already has (Debris_Shards tinted ice).

Made for a unit pad (guns are 0.74 across, 0.46 to 1.10 tall); height 1.0, inner clear radius 0.42, 1.36 across with the apron.
Scale it per gun as IceBlockView does the gate block: y by the gun's height x 1.08, x and z by its footprint, clamped.
Material as Gate_IceBlock: transparent, the Albedo alpha is the opacity (0.25 in clear ice up to 0.9 in white fractures).

Run: blender --background --factory-startup --python Tools/Blender/build_gun_iceshell.py -- --preview <dir> [--norender]
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import boss_mech_kit as M  # noqa: E402
import build_bosses29_props as P  # noqa: E402
import common as C  # noqa: E402
import env_kit as E  # noqa: E402
import env_kit2 as K  # noqa: E402
import ice_kit as IK  # noqa: E402
import s5_kit as S  # noqa: E402

NAMES = ("Gun_IceShell", "Gun_IceShell_Cracked")
INNER = 0.42


def tip_out(v, centre, k):
    """A point of a piece pushed out from the axis and tipped away about its foot (the cracked state)."""
    out = Vector((centre.x, centre.y, 0))
    if out.length < 1e-6:
        return v
    out.normalize()
    axis = Vector((0, 0, 1)).cross(out).normalized()
    foot = Vector((centre.x, centre.y, 0))
    return foot + Matrix.Rotation(math.radians(13 * k), 3, axis) @ (v - foot) + out * 0.075 * k


def shell(cracked):
    b = C.PartBuilder()
    rng = np.random.default_rng(3301)
    glow = 0.9 if cracked else 0.32
    k = 1.0 if cracked else 0.0
    # The collar: chunks grown round the pad.
    for i in range(9):
        a = 2 * math.pi * (i + rng.uniform(-0.2, 0.2)) / 9
        r = INNER + 0.08 + rng.uniform(0.0, 0.05)
        c = Vector((math.cos(a) * r, math.sin(a) * r, 0.17 + rng.uniform(0, 0.08)))
        if cracked:
            c = tip_out(c, c, k)
        f = IK.Facets(10, 3310 + i, 0.3)
        b.ellipsoid("Collar", c, (0.17, 0.12 + rng.uniform(0, 0.04), 0.2 + rng.uniform(0, 0.08)), K.rz(math.degrees(a) + 90) @ S.rx(rng.uniform(-8, 8) - 10 * k),
                    bone="Root", style=P.ice_style(3310 + i, glow, facets=f), segments=(18, 12), deform=f.deform)
    # The cage: spikes from the collar leaning in over the gun.
    fallen = (2, 6) if cracked else ()
    for i in range(8):
        a = 2 * math.pi * (i + 0.5 + rng.uniform(-0.15, 0.15)) / 8
        base = Vector((math.cos(a) * (INNER + 0.06), math.sin(a) * (INNER + 0.06), 0.22))
        top = Vector((math.cos(a) * 0.2, math.sin(a) * 0.2, 0.78 + rng.uniform(0, 0.2)))
        length = (top - base).length
        d = (top - base).normalized()
        if i in fallen:
            # Down on the apron, broken off at the collar.
            base = Vector((math.cos(a) * 0.62, math.sin(a) * 0.62, 0.05))
            d = Vector((-math.sin(a), math.cos(a), 0.06)).normalized()
            length *= 0.6
        elif cracked:
            centre = base.copy()
            tip = tip_out(base + d * length, centre, k * 1.6)
            base = tip_out(base, centre, k)
            d = (tip - base).normalized()
        b.prism("Spike", base, d, rng.uniform(0.06, 0.085), length, rng.uniform(0.14, 0.22), sides=5, twist=rng.uniform(0, 1), bone="Root",
                style=P.ice_style(3330 + i, glow + 0.15), taper=0.75)
    # Rime and an apron of frost on the ground; in the cracked state the apron is split.
    f = IK.Facets(12, 3350, 0.2)
    b.ellipsoid("Apron", Vector((0, 0, 0.0)), (0.68, 0.66, 0.05), bone="Root", style=P.ice_style(3350, 0.15 + 0.4 * k, facets=f), segments=(30, 8), deform=f.deform)
    for i in range(5 if not cracked else 9):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(0.5, 0.66)
        b.prism("Frost", Vector((math.cos(a) * r, math.sin(a) * r, 0.0)), Vector((math.cos(a) * 0.6, math.sin(a) * 0.6, 1.0)), 0.03, rng.uniform(0.08, 0.16), 0.06, sides=5,
                bone="Root", style=P.ice_style(3360 + i, glow), taper=0.7)
    return b


def build(name, cracked):
    asset = M.static_asset(name, shell(cracked), 1600, families=("crystal", "rock"), voxel=0.006, ao=0.1, extrusion=0.02, ray=0.05, emission=2.0, k=1.0,
                           mirror=False, tex=512, low=256)
    low = asset.low
    low.data.set_sharp_from_angle(angle=math.radians(38))
    P.ICE = name
    P.alpha_from_cracks(os.path.join(C.EXPORTS, name))
    M.export_static(os.path.join(C.EXPORTS, name, name + ".fbx"), [low])
    C.write_report(name, {
        "asset": name, "game_tris": C.tri_count(low), "source_tris": asset.high_tris, "size_m": [round(d, 3) for d in low.dimensions],
        "texture_size": 512, "low_texture_size": 256, "material": f"{name}_Mat", "maps": ["Albedo (RGBA: alpha = opacity)", "Normal", "Emission", "Mask"],
        "pivot": "the gun's centre on the ground", "inner_clear_radius_m": INNER, "height_m": 1.0,
        "fit": "x and z: the gun's footprint (0.74 for every gun pad) / 0.74, y: gun height x 1.08; clamp 0.55-1.6 as Gate_IceBlock",
        "material_note": "as Gate_IceBlock: alpha blend, depth write on, drawn after the gun; emission x 1.2",
        "use": "Gun_IceShell while a gun is frozen (snap in from 0.9 scale in 0.3 s); swap to Gun_IceShell_Cracked for the last 0.8 s; then the ice shard burst"})
    return low


def preview(out, lows):
    """Both states over several guns at the play camera, and close."""
    import render_c3_contact3  # noqa: F401  (fills the level 11-20 tables of render_c3_contact)
    import render_c3_contact as R
    main_exports = "C:/Users/remco/Tower defense/ArtSource/Exports"   # the guns are read from the project, read-only
    R.clear()
    R.level_light(20)
    R.tiled("LakeShingle", 60, 48, 4, 0.0)
    guns = (("Tower_Gun", "Tower_Gun_T2", 1.0), ("Tower_Cannon", "Tower_Cannon_T3B", 1.0), ("Tower_Tesla", "Tower_Tesla_T3A", 1.0), ("Tower_Railgun", "Tower_Railgun_T3B", 1.0))
    for row, name in enumerate((None,) + NAMES):
        for i, (folder, asset, _) in enumerate(guns):
            x, y = -4.5 + 3.0 * i, 3.0 - 3.0 * row
            R.place(os.path.join(main_exports, folder), asset, [(x, y, 30, 1.0)], prefix=folder)
            if name is None:
                continue
            top = {"Tower_Gun_T2": 0.53, "Tower_Cannon_T3B": 0.46, "Tower_Tesla_T3A": 1.01, "Tower_Railgun_T3B": 0.61}[asset]
            objs = E.import_fbx(os.path.join(C.EXPORTS, name, name + ".fbx"))
            for o in objs:
                o.data.materials.clear()
                o.data.materials.append(C.game_material(name + "_Mat", R.textures(os.path.join(C.EXPORTS, name), name), 1.6, 0.5, ()))
                P.preview_alpha(o)
                o.matrix_world = Matrix.Translation((x, y, 0)) @ Matrix.Diagonal((1.0, 1.0, min(1.6, max(0.55, top * 1.08)), 1.0)) @ o.matrix_world
    for tag, width in (("play", 1280 / C.GAME_PIXELS_PER_UNIT), ("close", 12.0)):
        cam = C.game_camera(Vector((0, 0, 0.3)), width)
        C.render(cam, os.path.join(out, f"iceshell_{tag}.png"), 1280, 720, samples=24)
        bpy.data.objects.remove(cam)


def main():
    out = C.preview_dir()
    lows = [build(n, n.endswith("Cracked")) for n in NAMES]
    if not C.cli_args().get("norender"):
        preview(out, lows)


if __name__ == "__main__":
    main()
