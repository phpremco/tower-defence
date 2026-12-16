"""Round C3-F8a: does a new swarm animal move the way the shipped ones do? Samples every clip of the creatures'
.blend files on the skinned mesh and prints the same numbers for each side by side: how far the body, the feet and the
whole skin travel, the largest step between two frames (a snap), the loop seam, the planted feet's slide over the
ground at the walk's own speed, and the strike's reach and impact frame. Then renders the new creature's loose-part
sheet: every separate piece of body, Face and Claws in its own colour, in rest and in the widest poses.

Run: blender -b --factory-startup --python Tools/Blender/check_swarm_motion.py -- --only Shiverling,Skitter [--preview <dir>] [--sheets]
"""

import colorsys
import json
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import common as C  # noqa: E402
from check_floating_parts import islands  # noqa: E402


def sample(mesh, arm, act, step=1):
    C.set_action(arm, act, 0)
    frames = int(act.frame_range[1])
    out, bones = [], []
    for f in range(0, frames + 1, step):
        bpy.context.scene.frame_set(f)
        ev = mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
        co = np.empty(len(ev.data.vertices) * 3)
        ev.data.vertices.foreach_get("co", co)
        out.append(co.reshape(-1, 3).copy())
        bones.append({b.name: np.array(b.tail) for b in arm.pose.bones})
    return np.array(out), bones


def facts(name):
    bpy.ops.wm.open_mainfile(filepath=os.path.join(C.BLEND, name + ".blend"))
    mesh, arm = bpy.data.objects[name], bpy.data.objects[name + "_Rig"]
    with open(os.path.join(C.EXPORTS, name, name + "_report.json"), encoding="utf-8") as f:
        rep = json.load(f)
    feet = [b.name for b in arm.data.bones if b.name.endswith("_Tibia")]
    out = {}
    for clip in ("Walk", "Idle", "Hit", "Death", "Strike"):
        co, bones = sample(mesh, arm, bpy.data.actions[clip])
        n = len(co) - 1
        steps = np.linalg.norm(np.diff(co, axis=0), axis=2)
        thorax = np.array([b["Thorax"] for b in bones])
        r = {"frames": n, "thorax range": round(float(np.ptp(thorax, axis=0).max()), 3),
             "skin travel (median)": round(float(np.median(np.ptp(co, axis=0).max(axis=1))), 3),
             "largest step": round(float(steps.max()), 3), "lowest point": round(float(co[..., 2].min()), 3)}
        if clip in ("Walk", "Idle"):
            r["loop seam"] = round(float(np.linalg.norm(co[-1] - co[0], axis=1).max()), 5)
        if clip == "Walk":
            dist = rep["walk_distance_per_loop"]
            slide, lifted = 0.0, []
            for b in feet:
                p = np.array([x[b] for x in bones])
                world = p[:, 1] - dist * np.arange(n + 1) / n
                down = p[:, 2] < 0.004
                for i in range(n):
                    if down[i] and down[i + 1]:
                        slide = max(slide, abs(world[i + 1] - world[i]))
                lifted.append(p[:, 2].max())
            r["distance per loop"], r["slide per frame"], r["foot lift"] = dist, round(slide, 4), round(float(max(lifted)), 3)
        if clip == "Strike":
            fwd = -(co[..., 1] - co[0][..., 1])
            r["body forward at 10"] = round(float(-(thorax[10] - thorax[0])[1]), 3)
            r["front tip reach at 10"] = round(float(-co[10][..., 1].min() + co[0][..., 1].min()), 3)
            r["end equals start"] = round(float(np.linalg.norm(co[-1] - co[0], axis=1).max()), 4)
            r["furthest skin forward"] = round(float(fwd.max()), 3)
        out[clip] = r
    return out


def loose_sheet(name, out):
    bpy.ops.wm.open_mainfile(filepath=os.path.join(C.BLEND, name + ".blend"))
    arm = bpy.data.objects[name + "_Rig"]
    count = 0
    for o in list(bpy.data.objects):
        if o.type == "MESH":
            o.hide_render = o.name not in (name, f"{name}_Face", f"{name}_Claws")
            if o.hide_render:
                continue
            o.data.materials.clear()
            polys = np.empty(len(o.data.polygons), dtype=np.int32)
            owner = {}
            for i, isl in enumerate(islands(o.data)):
                for v in isl:
                    owner[int(v)] = i
            for p in o.data.polygons:
                polys[p.index] = owner[p.vertices[0]]
            for i in range(polys.max() + 1):
                base = o.name == name
                rgb = (0.35, 0.35, 0.38) if base and i == 0 else colorsys.hsv_to_rgb((count * 0.381) % 1, 0.85, 0.9)
                o.data.materials.append(C.principled(f"Loose{count}", rgb, rough=0.7))
                count += 1
            o.data.polygons.foreach_set("material_index", polys)
            o.data.update()
    for o in list(bpy.data.objects):
        if o.type in ("LIGHT", "CAMERA") or o.name.startswith("Ground"):
            bpy.data.objects.remove(o)
    C.preview_world((0.2, 0.2, 0.22))
    body = bpy.data.objects[name]
    size = max((body.matrix_world @ Vector(c)).z for c in body.bound_box)
    k = max(1.0, size / 0.62)
    C.light_rig(scale=k)
    C.ground(color=(0.2, 0.2, 0.22))
    cells = []
    for clip, frame, az, el in (("Idle", 0, -38, 24), ("Idle", 0, -155, 35), ("Strike", 8, -20, 20), ("Death", 36, -38, 40)):
        C.set_action(arm, bpy.data.actions[clip], frame)
        cam = C.closeup_camera(Vector((0, -0.05, 0.25)) * k, 2.0 * k, azimuth=az, elevation=el, lens=55)
        cells.append(C.render(cam, os.path.join(out, f"loose_{name.lower()}_{clip}_{az}.png"), 960, 540))
    C.log("loose pieces", name, count)
    return C.contact_sheet(cells, os.path.join(out, f"loose_{name.lower()}.png"), 2, 800)


def main():
    out = C.preview_dir()
    names = (C.cli_args().get("only") or "Shiverling,Skitter").split(",")
    if C.cli_args().get("sheets"):
        for n in names:
            loose_sheet(n, out)
        return
    table = {n: facts(n) for n in names}
    for clip in ("Walk", "Idle", "Hit", "Death", "Strike"):
        for key in table[names[0]][clip]:
            C.log("motion", clip.ljust(7), key.ljust(24), *(f"{n} {table[n][clip].get(key)}" for n in names))
    with open(os.path.join(out, "motion.json"), "w", encoding="utf-8") as f:
        json.dump(table, f, indent=2)
    loose_sheet(names[0], out)


if __name__ == "__main__":
    main()
