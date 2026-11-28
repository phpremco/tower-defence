"""S5 QA: every mesh island of the Lichenhide body must be wholly on one Lichen_n bone or carry no Lichen_n weight
(Unity scales those bones to shed and regrow the rosettes). Opens ArtSource/Blend/Lichenhide.blend, prints one line
per offending island and a summary; exits 1 when an island mixes.

Run: blender -b --factory-startup --python Tools/Blender/check_lichenhide_islands.py
"""

import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import bpy  # noqa: E402

import check_floating_parts as F  # noqa: E402
import common as C  # noqa: E402


def main():
    bpy.ops.wm.open_mainfile(filepath=os.path.join(C.BLEND, "Lichenhide.blend"))
    bad = 0
    for name in ("Lichenhide", "Lichenhide_LOD1"):
        obj = bpy.data.objects[name]
        groups = {g.index: g.name for g in obj.vertex_groups}
        per_bone = {}
        isles = F.islands(obj.data)
        for isl in isles:
            lichen, other = {}, 0.0
            for i in isl:
                for g in obj.data.vertices[int(i)].groups:
                    n = groups[g.group]
                    if n.startswith("Lichen_"):
                        lichen[n] = lichen.get(n, 0.0) + g.weight
                    else:
                        other += g.weight
            if lichen and (other > 1e-4 or len(lichen) > 1):
                bad += 1
                print("MIXED", name, len(isl), "verts", {k: round(v, 1) for k, v in lichen.items()}, "other", round(other, 1))
            for n in lichen:
                per_bone[n] = per_bone.get(n, 0) + len(isl)
        print(name, "islands", len(isles), "verts per lichen bone", dict(sorted(per_bone.items())))
    print("RESULT", "FAIL" if bad else "OK", bad)
    sys.exit(1 if bad else 0)


if __name__ == "__main__":
    main()
