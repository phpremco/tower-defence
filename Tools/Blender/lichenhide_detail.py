"""The Lichenhide's close-up detail (the round-46 convention: every small enemy has a Face and a Claws part).

Two extra skinned parts (detail_kit / detail_kit_small), exported in Lichenhide.fbx and Lichenhide_LOD1.fbx:
- Lichenhide_Face (Lichenhide_Face_Mat): two pairs of wet amber slit eyes under stone lid folds on the sides of the
  skull (a grazer watches its flanks), and a rasp of short hooked teeth along the front of the lip.
- Lichenhide_Claws (Lichenhide_Claws_Mat): three blunt digging claws on every foot (six feet), dark roots, pale
  worn points.
No bone, clip or event changes; the actions are exported again as they are.

Run after build_lichenhide.py (which calls run() itself at the end of a rebuild):
  blender -b --factory-startup --python Tools/Blender/lichenhide_detail.py -- [--blockout | --qa] [--norender]
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
from mathutils import Matrix, Vector  # noqa: E402

import common as C  # noqa: E402
import detail_kit as D  # noqa: E402
import detail_kit_small as S  # noqa: E402
from common import G  # noqa: E402

NAME = "Lichenhide"
PARTS = ("Face", "Claws")
VOXEL = 0.002

SIDES = (("L", -1), ("R", 1))
# Eyes: (ray origin beside the skull, radius); the ray runs inwards to the skull and the lens sits where it lands.
EYES = (((0.4, 0.21, 0.6), 0.03), ((0.4, 0.235, 0.5), 0.023))

EYE = D.Eye(lens=(0.03, 0.016, 0.004), iris=(1.0, 0.74, 0.2), rim=(0.3, 0.14, 0.02), pupil=(0.006, 0.002, 0.0),
            glow=(1.0, 0.7, 0.2), vein=(0.3, 0.14, 0.03))
LID_DARK, LID_SKIN, LID_WET = (0.05, 0.055, 0.04), (0.36, 0.38, 0.3), (0.14, 0.1, 0.04)
TOOTH = D.Keratin(root=(0.07, 0.07, 0.05), body=(0.5, 0.48, 0.36), tip=(0.92, 0.9, 0.74), glow=(1.0, 0.78, 0.2),
                  stain=(0.2, 0.24, 0.06))

HEAD_FOCUS = G(0, 0.2, 0.58)


def gp(p, sx):
    return G(p[0] * sx, p[1], p[2])


def face_parts(c):
    b = C.PartBuilder()
    lid = S.skin_style(LID_DARK, LID_SKIN, LID_WET, seed=15, rough=0.6)
    eyes = [D.eye_style(EYE, pupil="slit", iris_size=0.6, pupil_size=0.27, glow=0.85, seed=s) for s in range(2)]
    for k, (origin, r) in enumerate(EYES):
        hit = c.hit(gp(origin, 1), Vector((-1, 0, 0)))
        if hit is None:
            C.log("eye skipped", origin)
            continue
        p, n = hit
        look = (n + G(0.0, 0.25, 0.35)).normalized()
        for sx in (1, -1):
            S.organic_eye(b, S.flip(p + n * 0.002, sx), S.flip(look, sx), r, eyes[k], lid, up=Vector((0, 0, 1)),
                          bone="Head", lod=k == 0, squash=(1.45, 0.75, 0.7), brow=(1.2, 0.66, 0.62),
                          lower=(1.05, 0.4, 0.45), segments=(20, 10), lid_segments=(12, 6))
    tooth = [D.tooth_style(TOOTH, glow=0.2, seed=s) for s in range(3)]
    # The rasp: teeth along the front edge of the lip, pointing down and forward.
    for k, (x, ln) in enumerate(((0.012, 0.03), (0.036, 0.034), (0.06, 0.028), (0.08, 0.022))):
        hit = c.hit(G(x, 0.1, 1.0), Vector((0, 1, 0)))
        if hit is None:
            C.log("rasp tooth skipped", x)
            continue
        p, n = hit
        for sx in (1, -1):
            D.add_tooth(b, S.flip(p, sx) + Vector((0, 0.006, 0)), S.flip(G(0, -1.0, 0.45).normalized(), sx), 0.0075, ln,
                        tooth[k % 3], hook=G(0, -0.2, -0.5), hook_amount=0.3, bone="Head", lod=k == 1, name="Rasp")
    return b


def claw_parts(c):
    b = C.PartBuilder()
    point = [D.keratin_style(TOOTH, glow=0.15, glow_from=0.85, seed=s, wet=0.1) for s in range(3)]
    for i in (1, 2, 3):
        foot = c.tail(f"Leg_R{i}_Lower")
        for j, a in enumerate((-38, 0, 38)):
            d = Matrix.Rotation(math.radians(a - 14), 3, "Z") @ gp((0.2, 0.0, 1.0), 1).normalized()
            base = foot + d * 0.03 + Vector((0, 0, 0.014))
            for side, sx in SIDES:
                D.add_claw(b, S.flip(base, sx), S.flip((d + Vector((0, 0, 0.15))).normalized(), sx), 0.02, 0.07,
                           point[j], hook=Vector((0, 0, -1)), hook_amount=0.55, bone=f"Leg_{side}{i}_Lower",
                           name="Digger", lod=j == 1)
    return b


def build(c, blockout_only=False):
    face, claws = face_parts(c), claw_parts(c)
    if blockout_only:
        return {"Face": face, "Claws": claws}
    lod0, lod1 = S.budget(c)
    specs = {"Face": (face, int(lod0 * 0.5), int(lod1 * 0.45), {"Eye": 2.2, "Rasp": 1.2}),
             "Claws": (claws, int(lod0 * 0.46), int(lod1 * 0.5), {"Digger": 1.2})}
    return S.build_all(c, specs, VOXEL, "S5: two pairs of wet amber eyes under stone lids, a rasp of lip teeth, three "
                                        "digging claws per foot; no bone, clip or event changes",
                       body_maps="unchanged")


def shots(c):
    foot = c.tail("Leg_L1_Lower")
    return S.standard_shots("Head", HEAD_FOCUS, "Leg_L1_Lower", foot, "Leg_L2_Lower", c.tail("Leg_L2_Lower"), 1.3,
                            face_dist=0.9, claw_dist=0.45, foot_dist=0.4)


CLIP_FOCUS = ("Head", HEAD_FOCUS, 0.9)


def run(norender=False):
    """build_lichenhide.py hook (and the default run)."""
    S.run(NAME, PARTS, build, shots, CLIP_FOCUS, norender=norender)


if __name__ == "__main__":
    S.standard_main(NAME, PARTS, build, shots, CLIP_FOCUS)
