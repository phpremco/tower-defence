"""S5 landmark review (third session): the look-variety brief gives levels 11, 13, 14, 15 and 16 a landmark made of
an existing decor mesh, enlarged (`LandmarkSpec`: mesh, scale, count). This renders each of those reuses at the play
camera beside the same mesh at decor scale, to judge whether it reads as a landmark or as big decor. With `--built`
it renders the landmark that replaced a failed reuse beside the reuse, same camera.

Reads exports only; writes ArtSource/Previews/S5/Landmarks/. Nothing is exported.
Run: blender -b --factory-startup --python Tools/Blender/preview_s5_landmarks.py -- [--only 11,13] [--built]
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

OUT = os.path.join(C.REPO, "ArtSource", "Previews", "S5", "Landmarks")
PX = C.GAME_PIXELS_PER_UNIT

# level: (name, folder under Exports/Env, asset, scale, count, ground colour of the level, built replacement)
REUSE = {
    "11": ("Colonnade", "Decor_Column", "Decor_Column", 3.5, 4, (0.09, 0.095, 0.105), "Landmark_Colonnade"),
    "13": ("NeedleRock", "Decor_Spire", "Decor_Spire", 3.5, 3, (0.33, 0.22, 0.23), "Landmark_NeedleRock"),
    "14": ("Sinkhole", "Egg_Cluster", "Egg_Cluster", 3.0, 5, (0.04, 0.11, 0.115), "Landmark_Sinkhole"),
    "15": ("GlowGrove", "Flora_GlowTree", "Flora_GlowTree", 3.5, 4, (0.2, 0.23, 0.16), "Landmark_ElderTree"),
    "16": ("DeadStand", os.path.join("Mirewood", "Mire_Flora_DeadTree"), "Mire_Flora_DeadTree", 3.0, 5,
           (0.24, 0.36, 0.32), "Landmark_SaltTree"),
}


def instances(folder, asset, placements, emission=2.5):
    objs = [o for o in E.textured_import(os.path.join(E.ENV, folder), asset, emission) if o.type == "MESH"]
    src = objs[0]
    out = []
    for (x, y, yaw, scale) in placements:
        o = src.copy()
        bpy.context.scene.collection.objects.link(o)
        o.location = (x, y, 0)
        o.rotation_euler = (0, 0, math.radians(yaw))
        o.scale = (scale, scale, scale)
        out.append(o)
    for o in objs:
        bpy.data.objects.remove(o)
    return out


def cluster(count, scale, spread, seed):
    """`count` copies in a tight group (what a LandmarkSpec with Count means), scales within 15 %."""
    rng = np.random.default_rng(seed)
    out = []
    for i in range(count):
        a = 2 * math.pi * i / count + rng.uniform(-0.3, 0.3)
        r = spread * (0.0 if count == 1 else rng.uniform(0.7, 1.0))
        out.append((math.cos(a) * r, math.sin(a) * r, rng.uniform(0, 360), scale * rng.uniform(0.85, 1.0)))
    return out


def decor(seed, n=7, inner=4.5, outer=8.5):
    rng = np.random.default_rng(seed)
    out = []
    for i in range(n):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(inner, outer)
        out.append((math.cos(a) * r, math.sin(a) * r * 0.6, rng.uniform(0, 360), rng.uniform(0.9, 1.3)))
    return out


def shot(path, ground, width=960, height=540, target=(0, 0, 0.6), px=PX):
    for o in list(bpy.data.objects):
        if o.type in ("LIGHT", "CAMERA") or o.name.startswith(("Ground", "UnitBlock")):
            bpy.data.objects.remove(o)
    C.preview_world((0.02, 0.02, 0.035))
    g = C.ground(color=ground)
    lights = C.game_lights(key_energy=3.0)
    for i, (colour, x, size) in enumerate((((0.75, 0.85, 1.0), -3.2, 0.7), ((1.0, 0.4, 0.12), 3.2, 0.5))):
        bpy.ops.mesh.primitive_cube_add(size=size, location=(x, -2.6, size / 2))
        cube = bpy.context.active_object
        cube.name = f"UnitBlock{i}"
        cube.data.materials.append(C.principled(f"UnitBlock{i}", color=colour, rough=0.6))
    cam = C.game_camera(Vector(target), width / px)
    out = C.render(cam, path, width, height, samples=32)
    for o in lights + [cam, g]:
        bpy.data.objects.remove(o)
    return out


def clear_meshes():
    for o in list(bpy.data.objects):
        if o.type == "MESH":
            bpy.data.objects.remove(o)


def main():
    C.reset_scene()
    args = C.cli_args()
    os.makedirs(OUT, exist_ok=True)
    only = args.get("only")
    sheets = []
    for level, (name, folder, asset, scale, count, ground, built) in REUSE.items():
        if only and level not in only.split(","):
            continue
        clear_meshes()
        size = None
        instances(folder, asset, cluster(count, scale, 0.45 * scale, int(level)))
        instances(folder, asset, decor(int(level) + 50))
        reuse = shot(os.path.join(OUT, f"c1{level}_{name}_reuse_game.png"), ground)
        # Half zoom: about what the level overview shows.
        far = shot(os.path.join(OUT, f"c1{level}_{name}_reuse_far.png"), ground, px=PX * 0.5)
        row = [reuse, far]
        if args.get("built") and os.path.exists(os.path.join(E.ENV, built, built + ".fbx")):
            clear_meshes()
            instances(built, built, [(0, 0, 0, 1.0)])
            instances(folder, asset, decor(int(level) + 50))
            row.append(shot(os.path.join(OUT, f"c1{level}_{built}_game.png"), ground))
            row.append(shot(os.path.join(OUT, f"c1{level}_{built}_far.png"), ground, px=PX * 0.5))
        sheets += row
    if sheets:
        tag = "built" if args.get("built") else "reuse"
        C.contact_sheet(sheets, os.path.join(OUT, f"sheet_landmarks_{tag}.png"), 4 if args.get("built") else 2, 960)


main()
