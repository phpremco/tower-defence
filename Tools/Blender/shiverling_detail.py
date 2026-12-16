"""Round C3-F8a: the Shiverling's close-up detail, two extra skinned parts next to the body (round-46 layout).
- Shiverling_Face: three ember eyes in a row under the root of each fin (one big, two small, under chitin folds), and
  shear teeth down both lips of the slit; they open with the halves.
- Shiverling_Claws: ice-pick talons on the three feet and the hooked points of the fins' saw edge.

Run after build_shiverling.py (which calls run()):
  blender -b --factory-startup --python Tools/Blender/shiverling_detail.py -- [--blockout | --qa] [--norender]
"""

import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
from mathutils import Vector  # noqa: E402

import build_shiverling as M  # noqa: E402
import common as C  # noqa: E402
import detail_kit as D  # noqa: E402
import detail_kit_small as S  # noqa: E402
from common import G  # noqa: E402

NAME = "Shiverling"
PARTS = ("Face", "Claws")
VOXEL = 0.0016

EYE = D.Eye(lens=(0.02, 0.006, 0.004), iris=(1.0, 0.62, 0.2), rim=(0.28, 0.05, 0.02), pupil=(0.006, 0.001, 0.002),
            glow=(1.0, 0.5, 0.18), vein=(0.3, 0.04, 0.04))
LID_DARK, LID_SKIN, LID_WET = (0.03, 0.01, 0.02), (0.28, 0.07, 0.13), (0.12, 0.03, 0.04)
TOOTH = D.Keratin(root=(0.14, 0.04, 0.06), body=(0.66, 0.56, 0.58), tip=(0.92, 0.88, 0.92), glow=(1.0, 0.4, 0.16),
                  stain=(0.2, 0.06, 0.06))
CLAW = D.Keratin(root=(0.04, 0.014, 0.025), body=(0.2, 0.08, 0.12), tip=(0.84, 0.8, 0.88), glow=(1.0, 0.4, 0.16),
                 stain=(0.08, 0.02, 0.04))

# The fins' hooks stay dark: they are the outline against the snow.
HOOK = D.Keratin(root=(0.12, 0.03, 0.05), body=(0.3, 0.13, 0.19), tip=(0.46, 0.26, 0.35), glow=(1.0, 0.4, 0.16), stain=(0.08, 0.02, 0.04))

HEAD_FOCUS = G(0, 0.21, 0.26)
FIN_FOCUS = G(-0.13, 0.42, 0.18)
FOOT_FOCUS = G(-0.36, 0.04, 0.24)


def face_parts(c):
    # No fixed bones on the halves: each piece takes the skin's own weights at its root (the fins bend into the cheeks).
    b = C.PartBuilder()
    lid = S.skin_style(LID_DARK, LID_SKIN, LID_WET, seed=4)
    eyes = [D.eye_style(EYE, pupil="slit", iris_size=0.66, pupil_size=0.3, glow=0.5, seed=s) for s in range(3)]
    for k, (up, fwd, r) in enumerate(((0.212, 0.268, 0.0185), (0.216, 0.226, 0.0135), (0.21, 0.19, 0.0105))):
        look = Vector((1.0, -0.5 + 0.2 * k, 0.45)).normalized()
        p, n = c.out(G(0.05, up, fwd), look)
        n = (n * 0.55 + look * 0.45).normalized()
        for sx, side in ((1, "R"), (-1, "L")):
            S.organic_eye(b, S.flip(p - n * r * 0.25, sx), S.flip(n, sx), r, eyes[k], lid, up=Vector((0, 0, 1)),
                          bone=None, brow=(1.4, 0.7, 0.6), lower=(1.15, 0.42, 0.45), lod=k == 0,
                          segments=(18, 9), lid_segments=(12, 6))
    # Shear teeth along the slit: the two rows mesh when the halves shut.
    tooth = D.tooth_style(TOOTH, glow=0.3, seed=2)
    placed = 0
    for j in range(6):
        fwd = 0.246 + 0.0165 * j
        for row, up in enumerate((0.222 - 0.006 * j, 0.176 - 0.003 * j)):
            hit = c.hit(G(0.0015, up, fwd), Vector((1, 0, 0)), 0.06)
            if hit is None:
                continue
            p, n = hit
            placed += 1
            # Never over the midline: there the two rows would weld into one piece and tear when the halves open.
            size = min(0.031 * (1.15 - 0.09 * j), p.x * 0.95)
            if size < 0.008:
                continue
            d = (Vector((-1, 0, 0)) + Vector((0, 0.25, -0.5 if row == 0 else 0.5))).normalized()
            for sx, side in ((1, "R"), (-1, "L")):
                D.add_tooth(b, S.flip(p - d * 0.004, sx), S.flip(d, sx), 0.0075, size, tooth, hook=Vector((0, 1, 0)),
                            hook_amount=0.4, bone=None, lod=False, name="Tooth")
    C.log("slit teeth per side", placed)
    return b


def claw_parts(c):
    b = C.PartBuilder()
    claw = [D.keratin_style(CLAW, glow=0.0, seed=s, wet=0.2) for s in range(2)]
    saw = D.keratin_style(HOOK, glow=0.0, seed=9, wet=0.2)
    for side, sx in M.SIDES:
        curve = M.fin_curve(sx)
        for t in (0.19, 0.39, 0.59, 0.78):
            p, tan, chord = M.fin_frame(curve, t, sx)
            lead, trail = M.fin_width(t)
            base = p + chord * (trail * 0.8)
            D.add_claw(b, base, (chord + tan * 0.5).normalized(), 0.0085 * (1.15 - 0.6 * t), 0.052 * (1.2 - 0.6 * t), saw, hook=tan,
                       hook_amount=0.5, bone=None, name="FinHook", lod=t < 0.5)
    for (side, i), lg in M.legs().items():
        bone = lg.names[2]
        knee, foot = c.head(bone), c.tail(bone)
        down = (foot - knee).normalized()
        yaw = Vector((foot.x - lg.root.x, foot.y - lg.root.y, 0)).normalized()
        cross = Vector((-yaw.y, yaw.x, 0))
        base = foot - down * 0.032 + Vector((0, 0, 0.004))
        # Two talons either side of the pick: they spread the load on thin ice.
        for k, spread in enumerate((1.0, -1.0)):
            d = (down * 0.4 + cross * spread * 0.85 + yaw * 0.25).normalized()
            D.add_claw(b, base, d, 0.0072, 0.05, claw[0], hook=Vector((0, 0, -1)), hook_amount=0.6, bone=bone, name="Talon",
                       lod=True)
    return b


def build(c, blockout_only=False):
    face, claws = face_parts(c), claw_parts(c)
    if blockout_only:
        return {"Face": face, "Claws": claws}
    lod0, lod1 = S.budget(c)
    specs = {"Face": (face, int(lod0 * 0.6), int(lod1 * 0.45), {"Eye": 2.2, "Tooth": 1.2}),
             "Claws": (claws, int(lod0 * 0.4), int(lod1 * 0.55), {"FinHook": 1.2, "Talon": 1.2})}
    return S.build_all(c, specs, VOXEL, "ember eyes and shear teeth on the two halves, hooks on the fins' saw edge, "
                                        "ice-pick talons")


def shots(c):
    return S.standard_shots("Head", HEAD_FOCUS, "Fin_L", FIN_FOCUS, "Leg_L1_Tibia", FOOT_FOCUS, 1.0,
                            face_dist=0.8, claw_dist=1.0, foot_dist=0.55)


CLIP_FOCUS = ("Head", HEAD_FOCUS, 1.1)


def run(norender=False):
    S.run(NAME, PARTS, build, shots, CLIP_FOCUS, norender=norender)


if __name__ == "__main__":
    S.standard_main(NAME, PARTS, build, shots, CLIP_FOCUS)
