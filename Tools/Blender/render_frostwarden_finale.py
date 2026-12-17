"""Clip sheets of the FrostWarden_Finale companion: his shipped FBX (mesh, skin, maps) is imported, the companion FBX beside it,
and the companion's takes are played on his own armature: the same join as in Unity. Also compares both skeletons.

Run: blender -b --factory-startup --python Tools/Blender/render_frostwarden_finale.py -- --preview <dir> [--only Kneel] [--play] [--lod]
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import common as C  # noqa: E402
import env_kit as E  # noqa: E402
import render_c3_contact as R  # noqa: E402
import render_c3_contact3 as R3  # noqa: E402

FW, FIN = "FrostWarden", "FrostWarden_Finale"
PARTS = ("IceArmour", "Claws", "Eyes", "Teeth")
SCALE = 0.8
STRIPS = {"Submerged_Still": (0, 38, 75, 112), "Roar": (0, 14, 26, 34, 46, 58, 72, 96), "Turn_Left": (0, 12, 24, 36, 48, 60, 72, 84), "Turn_Right": (0, 12, 24, 36, 48, 60, 72, 84),
          "Strike": (0, 6, 11, 14, 16, 22, 30, 42), "Kneel": (0, 16, 28, 40, 54, 68, 86, 110)}


def short(a):
    return a.name.split("|")[-1].split(".")[0]


def warden(lod=False):
    """His own export with the companion's actions: (armature, {clip: action})."""
    tail = "_LOD1" if lod else ""
    before = set(bpy.data.actions)
    objs = E.import_fbx(os.path.join(C.EXPORTS, FW, FW + tail + ".fbx"))
    own = {short(a): a for a in bpy.data.actions if a not in before}
    arm = next(o for o in objs if o.type == "ARMATURE")
    folder = os.path.join(C.EXPORTS, FW)
    for o in objs:
        if o.type != "MESH":
            continue
        base = o.name.split(".")[0].replace("_LOD1", "")
        part = next((p for p in PARTS if base.endswith("_" + p)), None)
        names = [f"{FW}_{part}"] if part else [FW, FW + "_Ice"]
        for i, prefix in enumerate(names):
            m = C.game_material(prefix + "_Mat", R.textures(folder, prefix), 2.2, 0.3, ())
            if len(o.data.materials) > i:
                o.data.materials[i] = m
            else:
                o.data.materials.append(m)
    before = set(bpy.data.actions)
    extra = E.import_fbx(os.path.join(C.EXPORTS, FIN, FIN + tail + ".fbx"))
    new = {short(a): a for a in bpy.data.actions if a not in before}
    other = next(o for o in extra if o.type == "ARMATURE")
    a, b = {x.name: x for x in arm.data.bones}, {x.name: x for x in other.data.bones}
    worst = max((a[n].matrix_local.translation - b[n].matrix_local.translation).length + sum(abs(x - y) for r, s in zip(a[n].matrix_local.to_3x3(), b[n].matrix_local.to_3x3()) for x, y in zip(r, s))
                for n in a if n in b)
    parents = all((a[n].parent.name if a[n].parent else None) == (b[n].parent.name if b[n].parent else None) for n in a if n in b)
    C.log("JOIN", "lod" if lod else "full", "bones", len(a), len(b), "same names", set(a) == set(b), "same parents", parents, "worst rest difference", round(worst, 6),
          "objects", sorted(o.name for o in extra), "node transforms equal", max(abs(x - y) for r, s in zip(arm.matrix_world, other.matrix_world) for x, y in zip(r, s)) < 1e-5)
    for o in extra:
        bpy.data.objects.remove(o)
    own.update(new)
    return arm, own


def pose(arm, act, frame):
    arm.animation_data_create()
    for t in list(arm.animation_data.nla_tracks):
        arm.animation_data.nla_tracks.remove(t)
    C.set_action(arm, act, 0)
    bpy.context.scene.frame_set(int(frame))


def armour(arm, on):
    for o in arm.children:
        if "IceArmour" in o.name:
            o.hide_render = not on


def close(out, only):
    for clip, frames in STRIPS.items():
        if only and clip not in only:
            continue
        R.clear()
        C.preview_world((0.2, 0.22, 0.27))
        C.game_lights(key_energy=2.8)
        arm, acts = warden()
        armour(arm, clip not in ("Strike", "Kneel"))
        if clip != "Submerged_Still":
            C.ground(color=(0.2, 0.22, 0.25))
        if clip in ("Strike",):
            bpy.ops.mesh.primitive_cube_add(size=1, location=(0, -3.0 - 0.5, 0.9))
            o = bpy.context.active_object
            o.scale = (3.4, 1.0, 1.8)
            o.data.materials.append(C.principled("Wall", (0.35, 0.4, 0.46), rough=0.7))
        for f in frames:
            pose(arm, acts[clip], f)
            z = -2.0 if clip == "Submerged_Still" else 1.9
            az = {"Strike": -70, "Kneel": -20}.get(clip, -35)
            cam = C.closeup_camera(Vector((0, -0.4, z)), 15.5, azimuth=az, elevation=18, lens=50)
            C.render(cam, os.path.join(out, f"{clip}_{f:03d}.png"), 480, 360, samples=16)
            bpy.data.objects.remove(cam)


def play(out, only):
    """At the play camera, his size in the game (0.8): on the shore of the lake beside guns."""
    for clip, frames in STRIPS.items():
        if only and clip not in only:
            continue
        R.clear()
        R.level_light(20)
        under = clip == "Submerged_Still"
        if under:
            ice = R.tiled("WardenIce", 60, 60, 8, 0.0)
            nt = ice.data.materials[0].node_tree
            bsdf = nt.nodes.get("Principled BSDF")
            bsdf.inputs["Alpha"].default_value = 0.62
            try:
                ice.data.materials[0].surface_render_method = "BLENDED"
            except (AttributeError, TypeError):
                pass
            bpy.ops.mesh.primitive_plane_add(size=60, location=(0, 0, -5.5))
            bpy.context.active_object.data.materials.append(C.principled("Deep", (0.01, 0.04, 0.05), rough=0.9))
        else:
            R.tiled("LakeShingle", 60, 48, 4, 0.0)
            R.tiled("RoadWarden", 60, 4, 4, 0.01, y=0.0)
        R.place(os.path.join(C.EXPORTS, "Tower_Gun"), "Tower_Gun_T2", [(-4.0, 2.6, 0, 1.0), (4.0, 2.6, 0, 1.0)], prefix="Tower_Gun")
        arm, acts = warden()
        armour(arm, clip not in ("Strike", "Kneel"))
        holder = C.link(bpy.data.objects.new("Holder", None))
        arm.parent = holder
        holder.scale = (SCALE,) * 3
        holder.rotation_euler = (0, 0, math.radians(180 if clip == "Kneel" else 60 if clip == "Strike" else 25))
        for f in frames:
            pose(arm, acts[clip], f)
            cam = C.game_camera(Vector((0, -0.6, 1.4 if not under else -1.0)), 800 / C.GAME_PIXELS_PER_UNIT)
            C.render(cam, os.path.join(out, f"play_{clip}_{f:03d}.png"), 640, 400, samples=16)
            bpy.data.objects.remove(cam)


def main():
    out = C.preview_dir()
    args = C.cli_args()
    only = args.get("only").split(",") if args.get("only") else None
    if args.get("lod"):
        R.clear()
        warden(lod=True)
        return
    (play if args.get("play") else close)(out, only)


if __name__ == "__main__":
    main()
