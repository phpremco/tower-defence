"""Northern Crown levels 11-20: reads every new environment export back and prints what an import would stumble over:
tris, size, pivot (lowest point, middle), closed pieces that are inside out, pieces that hang clear of the ground, loose maps.

Run: blender -b --factory-startup --python Tools/Blender/check_north_exports.py -- --names a,b,c [--preview <dir>]
"""
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import bmesh  # noqa: E402
import bpy  # noqa: E402

import build_env_north_dress as D3  # noqa: E402
import build_env_north_lake as L3  # noqa: E402
import build_env_north_marks as N  # noqa: E402
import build_env_north_marks3 as M3  # noqa: E402
import common as C  # noqa: E402
import env_kit as E  # noqa: E402

BUDGET = {"Landmark": 3300, "Decor": 1500, "Flora": 1500, "IceRoad": 1100, "Lake": 3000}


def volume(faces):
    return sum(f.verts[0].co.dot(f.verts[1].co.cross(f.verts[2].co)) / 6 for f in faces)


def main():
    table = {**M3.LANDMARKS, **M3.DECOR, **getattr(D3, "DRESS", getattr(D3, "DECOR", {})), **L3.SETS}
    bad = 0
    for short in table:
        name = "North_" + short
        folder = os.path.join(N.CONT.dir, name)
        path = os.path.join(folder, name + ".fbx")
        notes = []
        if not os.path.exists(path):
            C.log("CHECK", short, "no export")
            bad += 1
            continue
        for k in ("Albedo", "Normal", "Emission", "Mask"):
            for sub in ("", "Low"):
                if not os.path.exists(os.path.join(folder, sub, f"{name}_{k}.png")):
                    notes.append(f"no {sub} {k}")
        objs = [o for o in E.import_fbx(path) if o.type == "MESH"]
        o = objs[0]
        bm = bmesh.new()
        bm.from_mesh(o.data)
        bm.transform(o.matrix_world)
        bmesh.ops.triangulate(bm, faces=bm.faces)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        tris = len(bm.faces)
        lo = [min(v.co[i] for v in bm.verts) for i in range(3)]
        hi = [max(v.co[i] for v in bm.verts) for i in range(3)]
        inside, hanging, pieces = 0, 0, 0
        for piece in N.pieces(bm):
            pieces += 1
            faces = list({f for v in piece for f in v.link_faces})
            if volume(faces) < -1e-5:
                inside += 1
            if min(v.co.z for v in piece) > 0.08:
                hanging += 1
        if tris > BUDGET[short.split("_")[0]]:
            notes.append("over budget")
        if inside:
            notes.append(f"{inside} inside out")
        if hanging:
            notes.append(f"{hanging} hanging")
        if lo[2] > 0.02 or lo[2] < -0.45:
            notes.append("pivot height")
        if max(abs(lo[0] + hi[0]), abs(lo[1] + hi[1])) / 2 > 0.28 * max(hi[0] - lo[0], hi[1] - lo[1]):
            notes.append("pivot off centre")
        bad += bool(notes)
        C.log("CHECK", short.ljust(24), tris, "tris", pieces, "pieces", "size", *(round(h - l, 2) for h, l in zip(hi, lo)), "lowest", round(lo[2], 2), "|", "; ".join(notes) or "ok")
        for x in list(bpy.data.objects):
            bpy.data.objects.remove(x)
        bm.free()
    C.log("CHECK done,", len(table), "assets,", bad, "with notes")


if __name__ == "__main__":
    main()
