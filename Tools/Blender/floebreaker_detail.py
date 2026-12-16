"""Round C3-F8b: the Floebreaker's close-up detail, two extra skinned parts (round-46 layout): Face (four amber slit eyes
under lid folds, glaring over the dip in the bow, and horn teeth along the bow's cutting edge), Claws (hooked talons).

Run after build_floebreaker.py (which calls run()):
  blender -b --factory-startup --python Tools/Blender/floebreaker_detail.py -- [--blockout | --qa] [--norender]
"""

import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
from mathutils import Vector  # noqa: E402

import build_floebreaker as F  # noqa: E402
import common as C  # noqa: E402
import detail_kit as D  # noqa: E402
import detail_kit_small as S  # noqa: E402
import shardback_detail as SD  # noqa: E402
from common import G  # noqa: E402

NAME, M = F.NAME, F.M
PARTS = ("Face", "Claws")
VOXEL = 0.0035
LID_DARK, LID_SKIN, LID_WET = (0.03, 0.02, 0.016), (0.2, 0.13, 0.11), (0.12, 0.05, 0.03)
HORN = D.Keratin(root=(0.08, 0.05, 0.045), body=(0.5, 0.5, 0.54), tip=(0.85, 0.9, 0.96), glow=(1.0, 0.42, 0.1), stain=(0.1, 0.07, 0.06))
TALON = D.Keratin(root=(0.03, 0.02, 0.018), body=(0.14, 0.09, 0.08), tip=(0.72, 0.74, 0.8), glow=(1.0, 0.42, 0.1), stain=(0.05, 0.03, 0.03))
HEAD_FOCUS = G(0, 0.2, 0.52) * M


def face_parts(c):
    b = C.PartBuilder()
    lid = S.skin_style(LID_DARK, LID_SKIN, LID_WET, seed=13)
    eyes = [D.eye_style(SD.EYE, pupil="slit", iris_size=0.62, pupil_size=0.26, glow=0.9, seed=s) for s in range(2)]
    head_c = G(0, 0.2, 0.36)
    for k, (p, r) in enumerate((((0.066, 0.246, 0.45), 0.026), ((0.125, 0.24, 0.43), 0.019))):
        bead = G(*p)
        n = ((bead - head_c).normalized() + G(0, 0.25, 0.7)).normalized()
        for sx in (1, -1):
            S.organic_eye(b, S.flip(bead, sx) * M, S.flip(n, sx), r * M, eyes[k], lid, up=Vector((0, 0, 1)), bone="Head", lod=k == 0,
                          brow=(1.3, 0.65, 0.55), lower=(1.1, 0.4, 0.45), segments=(22, 12), lid_segments=(14, 7))
    tooth = D.tooth_style(HORN, glow=0.0, seed=6)
    for i in range(15):
        u = 0.07 + 0.86 * i / 14
        q = (F.bow_point(u, 0.07, 1) + F.bow_point(u, 0.07, -1)) / 2 * M
        a = 2 * u - 1
        D.add_tooth(b, q + Vector((0, 0.01 * M, 0.01 * M)), G(0.35 * a, -0.35, 1.0).normalized(), 0.016 * M, (0.075 + 0.02 * ((i * 7) % 3)) * M, tooth,
                    hook=Vector((0, 0, 1)), hook_amount=0.3, bone="Head", lod=i % 2 == 0, name="Tooth")
    return b


def claw_parts(c):
    b = C.PartBuilder()
    talon = [D.keratin_style(TALON, glow=0.3, glow_from=0.85, seed=s, wet=0.3) for s in range(2)]
    for i in (1, 2, 3):
        knee, foot = c.head(f"Leg_R{i}_Lower"), c.tail(f"Leg_R{i}_Lower")
        down = (foot - knee).normalized()
        out = Vector((down.x, down.y, 0)).normalized()
        base = foot - down * 0.02 * M + Vector((0, 0, 0.006 * M))
        for k, spread in enumerate((1.0, 0.0, -1.0)):
            direction = (out * 0.7 + G(0, 0, spread * 0.8) + Vector((0, 0, -0.1))).normalized()
            for side, sx in SD.SIDES:
                D.add_claw(b, S.flip(base, sx), S.flip(direction, sx), 0.013 * M, 0.06 * M, talon[k % 2], hook=Vector((0, 0, -1)), hook_amount=0.6,
                           bone=f"Leg_{side}{i}_Lower", name="Talon", lod=k != 1)
    return b


def build(c, blockout_only=False):
    face, claws = face_parts(c), claw_parts(c)
    if blockout_only:
        return {"Face": face, "Claws": claws}
    lod0, lod1 = S.budget(c)
    specs = {"Face": (face, int(lod0 * 0.57), int(lod1 * 0.5), {"Eye": 2.2, "Tooth": 1.2}),
             "Claws": (claws, int(lod0 * 0.39), int(lod1 * 0.47), {"Talon": 1.2})}
    return S.build_all(c, specs, VOXEL, "amber slit eyes over the bow, horn teeth on its edge, talons")


def shots(c):
    foot = c.tail("Leg_L1_Lower")
    return S.standard_shots("Head", HEAD_FOCUS, "Leg_L1_Lower", foot, "Leg_L2_Lower", c.tail("Leg_L2_Lower"), 1.4 * M, face_dist=1.1 * M,
                            claw_dist=0.6 * M, foot_dist=0.6 * M)


CLIP_FOCUS = ("Head", HEAD_FOCUS, 1.5 * M)


def run(norender=False):
    S.run(NAME, PARTS, build, shots, CLIP_FOCUS, norender=norender)


if __name__ == "__main__":
    S.standard_main(NAME, PARTS, build, shots, CLIP_FOCUS)
