"""Round FB1: proof that rekey_gravemaw_gate.py changed only the three gate clips. Imports <new>/Gravemaw.fbx and
Gravemaw_LOD1.fbx and the same two of a base folder and compares the objects (name, vertices, polygons, materials), the
bones, the clip list and lengths, and every fcurve key of every clip that is not a gate clip (largest difference).

Run: blender -b --factory-startup --python Tools/Blender/check_gate_rekey_parity.py -- --new <dir> --base <dir> --out <json>
"""
import json
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import bpy  # noqa: E402

import common as C  # noqa: E402

GATE = ("Gate_Mount", "Gate_Straddle_Loop", "Gate_Dismount")


def facts(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    objs = {o.name: [len(o.data.vertices), len(o.data.polygons), [m.name for m in o.data.materials if m]]
            for o in bpy.data.objects if o.type == "MESH"}
    bones = sorted({b.name for o in bpy.data.objects if o.type == "ARMATURE" for b in o.data.bones})
    clips, keys = {}, {}
    for act in bpy.data.actions:
        name = act.name.split("|")[-1]
        clips[name] = int(round(act.frame_range[1] - act.frame_range[0]))
        curves = {}
        for layer in act.layers:
            for strip in layer.strips:
                for bag in strip.channelbags:
                    for fc in bag.fcurves:
                        curves[(fc.data_path, fc.array_index)] = [(round(k.co[0], 3), k.co[1]) for k in fc.keyframe_points]
        keys[name] = curves
    return {"objects": objs, "bones": bones, "clips": clips}, keys


def main():
    args = C.cli_args()
    out = {}
    for fn in ("Gravemaw.fbx", "Gravemaw_LOD1.fbx"):
        a, ka = facts(os.path.join(args["base"], fn))
        b, kb = facts(os.path.join(args["new"], fn))
        worst = {}
        for clip in ka:
            if clip in GATE or clip not in kb:
                continue
            d = 0.0
            same = set(ka[clip]) == set(kb[clip])
            for c in ka[clip]:
                x, y = ka[clip][c], kb[clip].get(c, [])
                if len(x) != len(y):
                    same = False
                    continue
                for (fa, va), (fb, vb) in zip(x, y):
                    d = max(d, abs(va - vb), abs(fa - fb))
            worst[clip] = {"same_curves": same, "max_key_difference": round(d, 6)}
        out[fn] = {"objects_equal": a["objects"] == b["objects"], "bones_equal": a["bones"] == b["bones"],
                   "clips_base": a["clips"], "clips_new": b["clips"], "clip_list_equal": a["clips"] == b["clips"],
                   "objects_base": a["objects"], "objects_new": b["objects"], "other_clips": worst}
        C.log("parity", fn, "objects", out[fn]["objects_equal"], "bones", out[fn]["bones_equal"], "clips",
              out[fn]["clip_list_equal"], "other clips same curves", all(w["same_curves"] for w in worst.values()),
              "max key difference", max([w["max_key_difference"] for w in worst.values()] or [0.0]))
    with open(args["out"], "w", encoding="utf-8") as fh:
        json.dump(out, fh, indent=1)


if __name__ == "__main__":
    main()
