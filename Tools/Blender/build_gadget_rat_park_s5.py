"""S5 round H (spec 3.6): the R.A.T. parks at the base ring as a turret for `_parkSeconds` (20 s). `Park` is the
one-shot that sells the change of job: it brakes (nose dips, the hull drops on its suspension and rocks back), the
turret snaps through a scan to both sides with the gun raised, and everything settles on Idle's first frame, so
Idle and Fire follow without a pop. 36 frames; the wheels turn the last quarter turn into the stop.

Rebuilds Gadget_RAT with build_gadgets2.py (same meshes, maps, rig and the four existing clips; only the clip is
added) into ArtSource/Exports/_staging/Gadget_RAT_S5/Gadget_RAT/. The live Exports/Gadget_RAT and Gadgets2.blend
are not touched.

Run: blender --background --factory-startup --python Tools/Blender/build_gadget_rat_park_s5.py -- [--norender]
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import bpy  # noqa: E402

import base_kit as bk  # noqa: E402
import build_gadgets2 as G2  # noqa: E402
import common as C  # noqa: E402
import tower_kit as tk  # noqa: E402

V = G2.V
PARK_FRAMES = 36
STAGING = os.path.join(C.EXPORTS, "_staging", "Gadget_RAT_S5")
PREVIEWS = os.path.join(C.REPO, "ArtSource", "Previews", "S5", "RAT_Park")


def ease(a, b, x):
    t = min(max((x - a) / (b - a), 0.0), 1.0)
    return t * t * (3 - 2 * t)


def bump(x, a, p, b):
    return ease(a, p, x) * (1 - ease(p, b, x))


def park(self, t, f):
    brake = bump(f, 0, 5, 13)
    rebound = bump(f, 9, 14, 22)
    scan = math.sin(2 * math.pi * ease(10, 30, f)) * (1 - 0.15 * ease(10, 30, f))
    raised = bump(f, 9, 18, 31)
    spec = {"Body": {"loc": V(0, 0, -0.014 * brake + 0.005 * rebound),
                     "rot": (G2.XAX, math.radians(3.2) * brake - math.radians(1.4) * rebound)},
            "Turret": {"rot": (G2.UP, math.radians(48) * scan)},
            "Gun": {"rot": (G2.XAX, -math.radians(9) * raised)}}
    roll = 0.5 * math.pi * (1 - (1 - ease(0, 8, f)))   # a quarter turn while it brakes, then still
    for n in self.WHEELS:
        spec[n] = {"rot": (G2.XAX, roll - 0.5 * math.pi)}
    return spec


def patch():
    base_clips = G2.RAT.clips

    def clips(self, arm):
        acts = base_clips(self, arm)
        acts.append(bk.clip(arm, "Park", PARK_FRAMES, lambda t, f: park(self, t, f)))
        return acts
    G2.RAT.clips = clips


def main():
    C.reset_scene()
    args = C.cli_args()
    patch()
    C.EXPORTS = STAGING
    C.preview_world()
    tk.metal_detail_map()
    spec = G2.RAT()
    kit, mat = G2.build(spec, bake=True)
    path = os.path.join(STAGING, kit.name, kit.name + "_report.json")
    report = tk.read_json(path) if hasattr(tk, "read_json") else __import__("json").load(open(path, encoding="utf-8"))
    report["park"] = {"clip": "Park", "frames": PARK_FRAMES, "loop": False,
                      "beats": {"brake_dip": 5, "rock_back": 14, "scan": [10, 30], "settled": 36},
                      "note": "ends on Idle frame 0; play once when PathObject.Parked fires, then Idle + Fire",
                      "staged": "copy the folder over ArtSource/Exports/Gadget_RAT (only the FBX and report differ "
                                "in content; the maps are re-baked from the same source)"}
    tk.write_json(path, report)
    C.log("staged", path, report["clips"])
    if args.get("norender"):
        return
    os.makedirs(PREVIEWS, exist_ok=True)
    objs = G2.place(spec, kit, mat, V(0, 0, 0), yaw=0)
    arm = objs[0]
    acts = spec.clips(arm)
    act = [a for a in acts if a.name.startswith("Park")][0]
    C.ground(color=(0.05, 0.05, 0.065))
    C.light_rig(scale=1.0)
    cells = []
    for i, f in enumerate((0, 3, 5, 9, 14, 17, 20, 24, 28, 32, 36)):
        C.set_action(arm, act, f)
        bpy.context.view_layer.update()
        cam = C.closeup_camera(V(0, 0, 0.15), 1.9, azimuth=-35, elevation=28, lens=60)
        cells.append(C.render(cam, os.path.join(PREVIEWS, "_cells", f"park_{f:02d}.png"), 420, 320, samples=16))
        bpy.data.objects.remove(cam)
    for f in (5, 17):
        C.set_action(arm, act, f)
        bpy.context.view_layer.update()
        cam = C.game_camera(V(0, 0, 0.1), 640 / C.GAME_PIXELS_PER_UNIT / 3.0)
        cells.append(C.render(cam, os.path.join(PREVIEWS, "_cells", f"park_game_{f:02d}.png"), 420, 320, samples=16))
        bpy.data.objects.remove(cam)
    C.contact_sheet(cells, os.path.join(PREVIEWS, "rat_park_strip.png"), 7, 420)


if __name__ == "__main__":
    main()
