"""Round C3-F8b: the close-up detail of the Hoarweaver and the Hoar Matron, two extra skinned parts (round-46 layout).
- Face: pale green slit eyes under chitin folds, three a side under the crest (the Matron has five), and a row of comb
  teeth over the spinnerets.
- Claws: ice-pick talons on the three feet and barbs along both needles.

Run after build_hoarweaver.py (which calls run()):
  blender -b --factory-startup --python Tools/Blender/hoarweaver_detail.py -- [--matron] [--blockout | --qa] [--norender]
"""

import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
from mathutils import Vector  # noqa: E402

import build_hoarweaver as W  # noqa: E402
import common as C  # noqa: E402
import detail_kit as D  # noqa: E402
import detail_kit_small as S  # noqa: E402
from common import G  # noqa: E402

NAME, M = W.NAME, W.M
PARTS = ("Face", "Claws")
VOXEL = 0.0024 * (1.5 if W.MATRON else 1.0)

EYE = D.Eye(lens=(0.01, 0.03, 0.012), iris=(0.72, 1.0, 0.5), rim=(0.1, 0.22, 0.06), pupil=(0.002, 0.006, 0.002), glow=(0.55, 1.0, 0.5),
            vein=(0.1, 0.2, 0.06))
LID_DARK, LID_SKIN, LID_WET = (0.025, 0.01, 0.012), (0.24, 0.085, 0.085), (0.1, 0.03, 0.035)
TOOTH = D.Keratin(root=(0.12, 0.06, 0.05), body=(0.56, 0.46, 0.38), tip=(0.8, 0.74, 0.64), glow=(0.42, 1.0, 0.5), stain=(0.16, 0.06, 0.05))
CLAW = D.Keratin(root=(0.035, 0.015, 0.015), body=(0.2, 0.1, 0.085), tip=(0.62, 0.52, 0.44), glow=(0.42, 1.0, 0.5), stain=(0.07, 0.025, 0.025))

HEAD_C = G(0, 0.2, 0.31) * M
HEAD_FOCUS = G(0, 0.2, 0.38) * M
NEEDLE_FOCUS = G(-0.25, 0.36, 0.55) * M
FOOT_FOCUS = G(-0.64, 0.05, 0.26) * M


def face_parts(c):
    b = C.PartBuilder()
    lid = S.skin_style(LID_DARK, LID_SKIN, LID_WET, seed=4)
    eyes = [D.eye_style(EYE, pupil="slit", iris_size=0.66, pupil_size=0.26, glow=0.7, seed=s) for s in range(5)]
    rows = ((0.45, 0.42, 0.024), (0.95, 0.34, 0.018), (1.5, 0.3, 0.014), (0.6, 0.85, 0.013), (1.15, 0.75, 0.011))
    for k, (side, up, r) in enumerate(rows[:5 if W.MATRON else 3]):
        look = Vector((side, -1.0, up)).normalized()
        p, n = c.out(HEAD_C, look)
        n = (n * 0.6 + look * 0.4).normalized()
        for sx in (1, -1):
            S.organic_eye(b, S.flip(p - n * r * M * 0.2, sx), S.flip(n, sx), r * M, eyes[k], lid, up=Vector((0, 0, 1)), bone="Head",
                          brow=(1.4, 0.7, 0.6), lower=(1.15, 0.42, 0.45), lod=k == 0, segments=(18, 9), lid_segments=(12, 6))
    tooth = D.tooth_style(TOOTH, glow=0.2, seed=2)
    for j in range(7):
        x = -0.105 + 0.035 * j
        p, n = c.out(HEAD_C + G(x * 0.6, 0, 0) * M, Vector((x * 5, -1.0, -0.42)))
        if p is None:
            continue
        D.add_tooth(b, p - n * 0.008 * M, (n * 0.55 + Vector((x * 1.5, -0.2, -0.8))).normalized(), 0.01 * M, 0.055 * M, tooth,
                    hook=Vector((0, 1, 0)), hook_amount=0.4, bone="Head", lod=False, name="Tooth")
    return b


def claw_parts(c):
    b = C.PartBuilder()
    claw = [D.keratin_style(CLAW, glow=0.0, seed=s, wet=0.2) for s in range(2)]
    for side, sx in W.SIDES:
        _, elbow, wrist, point = (p * M for p in W.arm_points(sx))
        crv = D.curve_points([elbow, wrist, point], 40)
        for k, t in enumerate((0.25, 0.42, 0.58, 0.73)):
            q, tan = crv[int(t * 39)], (crv[int(t * 39) + 1] - crv[int(t * 39) - 1]).normalized()
            down = Vector((0.2 * sx, 0.35, -1.0))
            out = (down - tan * down.dot(tan)).normalized()
            D.add_claw(b, q + out * 0.012 * M, (out + tan * 0.6).normalized(), 0.012 * M * (1.2 - 0.5 * t), 0.085 * M * (1.2 - 0.6 * t), claw[1],
                       hook=tan, hook_amount=0.4, bone=f"Arm_{side}_2", name="Barb", lod=k < 2)
    for lg in W.legs().values():
        bone = lg.names[2]
        knee, foot = c.head(bone), c.tail(bone)
        down = (foot - knee).normalized()
        yaw = Vector((foot.x - lg.root.x * M, foot.y - lg.root.y * M, 0)).normalized()
        cross = Vector((-yaw.y, yaw.x, 0))
        for spread in (1.0, -1.0):
            d = (down * 0.4 + cross * spread * 0.85 + yaw * 0.25).normalized()
            D.add_claw(b, foot - down * 0.05 * M + Vector((0, 0, 0.006 * M)), d, 0.0115 * M, 0.075 * M, claw[0], hook=Vector((0, 0, -1)),
                       hook_amount=0.6, bone=bone, name="Talon", lod=True)
    return b


def build(c, blockout_only=False):
    face, claws = face_parts(c), claw_parts(c)
    if blockout_only:
        return {"Face": face, "Claws": claws}
    lod0, lod1 = S.budget(c)
    specs = {"Face": (face, int(lod0 * 0.58), int(lod1 * 0.45), {"Eye": 2.2, "Tooth": 1.2}),
             "Claws": (claws, int(lod0 * 0.42), int(lod1 * 0.55), {"Barb": 1.2, "Talon": 1.2})}
    return S.build_all(c, specs, VOXEL, "slit eyes and comb teeth, barbed needles, ice-pick talons")


def shots(c):
    return S.standard_shots("Head", HEAD_FOCUS, "Arm_L_2", NEEDLE_FOCUS, "Leg_L1_Tibia", FOOT_FOCUS, 1.6 * M, face_dist=1.1 * M,
                            claw_dist=1.3 * M, foot_dist=0.8 * M)


CLIP_FOCUS = ("Head", HEAD_FOCUS, 1.8 * M)


def run(norender=False):
    S.run(NAME, PARTS, build, shots, CLIP_FOCUS, norender=norender)


if __name__ == "__main__":
    S.standard_main(NAME, PARTS, build, shots, CLIP_FOCUS)
