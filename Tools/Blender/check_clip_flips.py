"""Round FB1: the largest turn of any bone between two frames of the named clips of an exported FBX (what
CreatureArtTests.AssertArtClipsSmooth measures in Unity: world rotation of every bone, frame to frame).

Run: blender -b --factory-startup --python Tools/Blender/check_clip_flips.py -- --fbx <file> --clips A,B --limit 45
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import bpy  # noqa: E402

import common as C  # noqa: E402


def main():
    args = C.cli_args()
    limit = float(args.get("limit", 45))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=args["fbx"])
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    if arm.animation_data is None:
        arm.animation_data_create()
    for want in args["clips"].split(","):
        act = next((a for a in bpy.data.actions if a.name.split("|")[-1] == want), None)
        if act is None:
            print("[flip] no clip", want)
            continue
        arm.animation_data.action = act
        if hasattr(arm.animation_data, "action_slot") and act.slots:
            arm.animation_data.action_slot = act.slots[0]
        f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
        prev, worst = None, {}
        for f in range(f0, f1 + 1):
            bpy.context.scene.frame_set(f)
            bpy.context.view_layer.update()
            cur = {b.name: ((arm.matrix_world @ b.matrix).to_quaternion(), b.matrix.to_scale().length) for b in arm.pose.bones}
            if prev:
                for n, (q, s) in cur.items():
                    if s < 0.17 or prev[n][1] < 0.17:
                        continue
                    a = math.degrees(q.rotation_difference(prev[n][0]).angle)
                    a = min(a, 360 - a)
                    if a > worst.get(n, (0, 0))[0]:
                        worst[n] = (a, f - f0)
            prev = cur
        top = sorted(worst.items(), key=lambda kv: -kv[1][0])[:10]
        print("[flip]", want, "frames", f1 - f0, "worst", [(n, round(a, 1), f) for n, (a, f) in top],
              "OVER" if top and top[0][1][0] > limit else "ok")


main()
