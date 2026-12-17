"""The Frost Warden's clips for the Warden's Lake finale, on his existing rig, as a companion export: `FrostWarden_Finale`.

Nothing of his own is rebuilt or saved: the script opens ArtSource/Blend/FrostWarden.blend (read only), keys the new clips
on both rigs with the pose functions of build_frostwarden.py / build_frostwarden_mech.py and exports only the two
armatures (plus one hidden triangle, so the file has the same single-root layout as his own FBX) with only the new clips:

  Exports/FrostWarden_Finale/FrostWarden_Finale.fbx, FrostWarden_Finale_LOD1.fbx, FrostWarden_Finale_report.json

Every clip is keyed as "his Idle at frame 0, plus a change": with the change at zero the pose is exactly Idle frame 0.

- Submerged_Still (loop 150): the pose of Submerged_Loop frame 0, held; only the chest breathes. Surface_Burst starts there.
- Roar (96): for the cut-in. Wide stance, chest up, head thrown back, maw open 30-62, then back to Idle.
- Turn_Left, Turn_Right (84): 90 degrees on the spot about the pivot, two steps per limb, nothing slides.
- Strike (42, impact 16) and Strike_L (mirrored): an overarm hammer blow at what stands 3.1 ahead.
- Kneel (110, held) and Kneel_Loop (120): hind legs step back and go down, both fists stay planted, the head bows.

Run: blender --background --factory-startup --python Tools/Blender/build_frostwarden_finale.py -- --preview <dir>
     [--source <folder with FrostWarden.blend>]
"""

import json
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import boss_mech_kit as M  # noqa: E402
import build_frostwarden as BW  # noqa: E402
import build_frostwarden_mech as MW  # noqa: E402
import common as C  # noqa: E402
from boss_mech_kit import ease, pulse  # noqa: E402
from common import G  # noqa: E402

NAME, OUT = BW.NAME, BW.NAME + "_Finale"
R = math.radians
SIDES = BW.SIDES
LIMBS = [(k, s) for k in ("arm", "leg") for s, _ in SIDES]
SX = dict(SIDES)


def limb(key):
    return (BW.ARMS if key[0] == "arm" else BW.LEGS)[key[1]]


def rz(deg):
    return Matrix.Rotation(R(deg), 3, "Z")


# Idle at frame 0 (build_frostwarden.idle_spec with t = 0).
IDLE0 = dict(off=G(0, -0.02, 0), chest_yaw=R(2.5) * math.sin(0.4), neck=R(3) * math.sin(1.0), head=R(3) * math.sin(2.0),
             head_yaw=R(22) * math.sin(0.5))


def stance(**extra):
    """The specs of Idle frame 0 plus `extra` (angles in radians, off a vector)."""
    out = dict(IDLE0)
    for k, v in extra.items():
        out[k] = out[k] + v if k in out else v
    return BW.specs(**out)


def settle(poser, sp, feet, yaw=None, free=None, fists=None, poles=None):
    """Poses the limbs like build_frostwarden.place, with two additions: a foot may stand turned by `yaw[key]` degrees, and a
    planted foot bone takes exactly the orientation it has in Idle, turned by that yaw, so it does not twist on the ground.
    `free[key]` 0..1: how far a limb is off the ground and follows its own solution."""
    yaw, free, fists, poles = yaw or {}, free or {}, fists or {}, poles or {}
    pose = poser.solve(sp)
    for key in LIMBS:
        lm = limb(key)
        bone = "Chest" if key[0] == "arm" else "Hips"
        m = pose[bone] @ poser.rest[bone].inverted()
        turn = rz(yaw.get(key, 0.0))
        d = Vector(fists[key[1]]) if key[0] == "arm" and key[1] in fists else turn @ lm.foot_dir
        pole = poles.get(key, m.to_3x3() @ lm.pole)
        sp.update(lm.pose(poser, m @ lm.root, feet[key], pole, foot_dir=d.normalized()))
        k = free.get(key, 0.0)
        if k < 1.0 and REST:
            name = lm.names[-1]
            own = sp[name]["abs"]
            flat = (turn @ REST[key].to_3x3()).to_quaternion()
            q = flat.slerp(own.to_quaternion(), k)
            sp[name] = {"abs": Matrix.LocRotScale(own.translation, q, None)}
    sp.update(MW.plates_spec())
    return sp


REST = {}


FOOT = {}


def learn_rest(arm):
    """The four foot bones and contacts in the shipped Idle at frame 0, read from the action itself: every clip stands on them."""
    pose = keyed(arm, bpy.data.actions["Idle"], 0)
    for key in LIMBS:
        name = limb(key).names[-1]
        REST[key] = pose[name].copy()
        FOOT[key] = pose[name] @ (arm.data.bones[name].matrix_local.inverted() @ limb(key).foot)
    C.log("FOOT", {f"{k[0]}_{k[1]}": [round(x, 3) for x in (FOOT[k] - limb(k).foot)] for k in LIMBS})


def planted():
    return {k: FOOT[k].copy() for k in LIMBS}


# ------------------------------------------------------------------------------------------------------------ clips

def still_clip(ad, depth):
    def fn(poser):
        def spec(t, f):
            sp = M.submerged_pose(ad, poser, 0.0, depth)
            b = 0.5 - 0.5 * math.cos(2 * math.pi * t)                 # 0 at the seam: frame 0 is Submerged_Loop frame 0
            for bone, deg in (("Spine", -1.1), ("Neck", 1.4), ("Jaw", 2.5)):
                sp[bone] = dict(sp[bone], rot=list(sp[bone]["rot"]) + [(BW.X, R(deg) * b)])
            return sp
        return 150, spec, True
    return fn


ROAR = 96


def roar_spec(poser):
    """One deep breath with the head low (0-18) while the fists walk out to a wide stance, then the chest comes up and the head
    goes back (18-30); held to 62 with a tremor while the head swings across; the fists walk in again and he settles."""
    def spec(t, f):
        low = pulse(f, 2, 16, 27)
        up = ease(18, 31, f) * (1 - ease(62, 88, f))
        shake = math.sin(f * 2.2) * pulse(f, 27, 36, 66)
        sweep = math.sin(math.pi * (f - 30) / 34) if 30 < f < 64 else 0.0
        sp = stance(off=G(0, -0.34 * low + 0.26 * up, -0.22 * low - 0.1 * up), pitch=R(7) * low - R(17) * up + R(0.7) * shake,
                    spine=R(5) * low - R(7) * up, chest=R(7) * low - R(12) * up, chest_yaw=R(5) * sweep,
                    neck=R(10) * low - R(12) * up, head=R(6) * low - R(17) * up + R(1.3) * shake, head_yaw=R(16) * sweep - IDLE0["head_yaw"] * up,
                    jaw=R(43) * ease(25, 32, f) * (1 - ease(58, 70, f)) + R(2) * shake)
        feet, free = planted(), {}
        for side, (a0, b0) in (("L", (5, 17)), ("R", (10, 22))):
            sx = SX[side]
            wide = feet[("arm", side)] + G(0.42 * sx, 0, 0.1)
            a1, b1 = (a0 + 64, b0 + 64) if side == "L" else (a0 + 66, b0 + 66)
            if f < 45:
                s = (f - a0) / (b0 - a0)
                p = BW.arc(feet[("arm", side)], wide, s, 0.34)
            else:
                s = (f - a1) / (b1 - a1)
                p = BW.arc(wide, feet[("arm", side)], s, 0.34)
            feet[("arm", side)] = p
            free[("arm", side)] = 0.0
        return settle(poser, sp, feet, free=free)
    return ROAR, spec, False


TURN, STEP = 84, 15
# Lift-off frame of each limb's two steps; a pair that lifts together stands diagonally.
ORDER = {("arm", "lead"): (3, 41), ("leg", "trail"): (9, 47), ("arm", "trail"): (21, 59), ("leg", "lead"): (27, 65)}


def turn_clip(sign):
    """90 degrees about the pivot: the limbs step round in two goes of 45 and the body follows over them. `sign` +1 turns him to
    his own left (counter-clockwise from above)."""
    lead = "R" if sign > 0 else "L"                                    # the x > 0 side is his own left hand: it opens the turn

    def fn(poser):
        def spec(t, f):
            body = 90.0 * ease(4, 76, f)
            feet, yaw, bump, roll = {}, {}, 0.0, 0.0
            for key in LIMBS:
                role = "lead" if key[1] == lead else "trail"
                a, lift = 0.0, 0.0
                for start in ORDER[(key[0], role)]:
                    s = min(max((f - start) / STEP, 0.0), 1.0)
                    a += 45.0 * (0.5 - 0.5 * math.cos(math.pi * s))
                    lift += (0.36 if key[0] == "arm" else 0.24) * math.sin(math.pi * s)
                    if key[0] == "arm":
                        bump += pulse(f, start + STEP - 2, start + STEP + 2, start + STEP + 11)
                        roll += (1 if SX[key[1]] > 0 else -1) * math.sin(math.pi * s)
                yaw[key] = a * sign
                feet[key] = rz(a * sign) @ FOOT[key] + G(0, lift, 0)
            ahead = math.sin(math.pi * ease(0, 80, f))
            sp = stance(off=G(0, -0.07 * bump - 0.05 * ahead, 0), roll=R(2.6) * roll, chest_yaw=R(7) * ahead * sign, spine=R(1.5) * bump,
                        neck=R(5) * ahead, head_yaw=R(24) * ahead * sign)
            sp["Root"] = {"rot": [(BW.Z, R(body * sign))]}
            return settle(poser, sp, feet, yaw=yaw)
        return TURN, spec, False
    return fn


STRIKE, HIT = 42, 16
REACH = 3.1


def strike_clip(side):
    """An overarm blow with one fist: the shoulder winds back (0-11), the whole body goes into it (11-16), the fist stays on the
    target while he leans on it (16-22) and is drawn home (22-40). The other three limbs stand."""
    sx = SX[side]

    def fn(poser):
        def spec(t, f):
            wind = ease(0, 11, f) * (1 - ease(11, HIT, f))
            blow = ease(11, HIT, f) * (1 - ease(23, 40, f))
            jar = math.sin((f - HIT) * 2.4) * pulse(f, HIT - 1, HIT + 1, HIT + 9)
            sp = stance(off=G(-0.16 * sx * wind, 0.14 * wind - 0.12 * blow, -0.24 * wind + 0.42 * blow), pitch=-R(9) * wind + R(10) * blow + R(0.8) * jar,
                        roll=R(4) * sx * wind, spine=-R(4) * wind + R(4) * blow, chest=-R(5) * wind + R(6) * blow,
                        chest_yaw=sx * (R(16) * wind - R(15) * blow), neck=-R(3) * wind - R(4) * blow, head=-R(6) * wind - R(6) * blow,
                        head_yaw=sx * (-R(10) * wind + R(9) * blow), jaw=R(26) * pulse(f, 6, HIT, 30))
            feet, fists = planted(), {}
            rest = feet[("arm", side)].copy()
            top, hit = G(1.95 * sx, 4.55, 0.35), G(0.75 * sx, 1.15, REACH)
            d0, up, at_hit = BW.gdir(BW.FIST_DIR, sx), BW.gdir((-0.3 * sx, 1.0, -0.45)), BW.gdir((-0.1 * sx, -0.7, 1.0))
            if f <= 11:
                k = ease(0, 11, f)
                p, d = BW.arc(rest, top, k, 0.6) + G(0.35 * sx * math.sin(math.pi * k), 0, 0.25 * math.sin(math.pi * k)), BW.turn(d0, up, k, BW.FIST_OVER)
            elif f <= HIT:
                k = ((f - 11) / (HIT - 11)) ** 1.2
                p, d = top.lerp(hit, k) + G(0, 0.55 * math.sin(math.pi * k), 0.35 * math.sin(math.pi * k)), BW.turn(up, at_hit, k, BW.FIST_OVER)
            else:
                k = ease(22, 39, f)
                p, d = hit.lerp(rest, k) + G(0.12 * sx * math.sin(math.pi * k), 0.25 * math.sin(math.pi * k), 0), BW.turn(at_hit, d0, k)
            feet[("arm", side)], fists[side] = p, d
            off_ground = ease(0, 5, f) * (1 - ease(34, 40, f))
            return settle(poser, sp, feet, free={("arm", side): off_ground}, fists=fists)
        return STRIKE, spec, False
    return fn


KNEEL = 110


def kneel_pose(poser, f, breath=0.0):
    """The knees go down one after the other (the hind feet step back), the fists stay where they are and take the weight, and
    last of all the head bows between them."""
    give = pulse(f, 0, 8, 20)
    first, second, bow = ease(10, 36, f), ease(34, 62, f), ease(58, 100, f)
    down = 0.45 * first + 0.55 * second
    land = pulse(f, 33, 37, 48) + pulse(f, 59, 63, 76)
    sp = stance(off=G(0.1 * (first - second), -0.46 * down - 0.04 * bow - 0.05 * land - 0.08 * give + 0.02 * breath, -0.18 * down), pitch=R(6) * give + R(4) * down + R(3) * bow,
                roll=R(5) * (first - second), spine=R(4) * down + R(6) * bow - R(1.4) * breath, chest=R(6) * down + R(14) * bow + R(0.8) * breath,
                chest_yaw=-IDLE0["chest_yaw"] * bow, neck=R(4) * give + R(8) * bow, head=R(5) * bow + R(1.0) * breath, head_yaw=-IDLE0["head_yaw"] * bow,
                jaw=R(12) * pulse(f, 4, 14, 40) + R(7) * pulse(f, 66, 80, 104))
    feet, poles, free = planted(), {}, {}
    for side, (a, b) in (("L", (12, 32)), ("R", (36, 58))):
        sx = SX[side]
        key = ("leg", side)
        s = (f - a) / (b - a)
        feet[key] = BW.arc(feet[key], feet[key] + G(0.08 * sx, 0, -0.92), s, 0.16)
        pole = Vector(limb(key).pole)
        poles[key] = pole.lerp(G(0.3 * sx, -0.25, 1.0), ease(a, b, f))
    return settle(poser, sp, feet, free=free, poles=poles if f > 0 else None)


def kneel_clip(poser):
    return KNEEL, lambda t, f: kneel_pose(poser, f), False


def kneel_loop(poser):
    return 120, lambda t, f: kneel_pose(poser, KNEEL, 0.5 - 0.5 * math.cos(2 * math.pi * t)), True


# ------------------------------------------------------------------------------------------------------------ checks

def keyed(arm, act, frame):
    C.set_action(arm, act, frame)
    bpy.context.scene.frame_set(frame)
    bpy.context.view_layer.update()
    return {pb.name: pb.matrix.copy() for pb in arm.pose.bones}


def measure(boss, clips):
    """Read back from the keyed actions, as the FBX will carry them: how far a contact on the ground moves between two frames
    (a foot counts as on the ground below 5 mm), how far each end of a clip is from the shipped Idle frame 0 (and from Submerged_Loop
    frame 0 for Submerged_Still, from Idle turned 90 degrees for the end of a turn), the largest turn of a bone between two frames
    and the lowest point of the skin."""
    arm = boss.arm
    idle = keyed(arm, bpy.data.actions["Idle"], 0)
    sub = keyed(arm, bpy.data.actions["Submerged_Loop"], 0)
    contact = {k: arm.data.bones[limb(k).names[-1]].matrix_local.inverted() @ limb(k).foot for k in LIMBS}
    facts = {}
    last_kneel = keyed(arm, boss.new["Kneel"], boss.frames["Kneel"])
    for clip in clips:
        act = boss.new[clip]
        frames = boss.frames[clip]
        poses = [keyed(arm, act, f) for f in range(frames + 1)]
        slide = 0.0
        for k in LIMBS:
            name = limb(k).names[-1]
            tips = [p[name] @ contact[k] for p in poses]
            for f in range(frames):
                if tips[f].z < 0.005 and tips[f + 1].z < 0.005:
                    slide = max(slide, (tips[f + 1] - tips[f]).length)
        step, where = 0.0, None
        for f in range(frames):
            for b in poses[f]:
                if b.startswith(("Armour_", "Icicle_")):
                    continue                                           # plates: their own turn is the parent's, read on the parent
                a = math.degrees(poses[f][b].to_quaternion().rotation_difference(poses[f + 1][b].to_quaternion()).angle)
                if min(a, 360 - a) > step:
                    step, where = min(a, 360 - a), (b, f)
        ref0 = sub if clip == "Submerged_Still" else last_kneel if clip == "Kneel_Loop" else idle
        ref1 = ref0
        if clip.startswith("Turn"):
            m = Matrix.Rotation(R(90 if clip == "Turn_Left" else -90), 4, "Z")
            ref1 = {b: m @ q for b, q in idle.items()}

        def off(p, ref):
            worst = max(ref, key=lambda b: (p[b].translation - ref[b].translation).length)
            return round((p[worst].translation - ref[worst].translation).length, 4), worst
        low, deep = 9.0, None
        for f in range(0, frames + 1, 5):
            C.set_action(arm, act, f)
            bpy.context.scene.frame_set(f)
            ev = boss.mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
            co = np.empty(len(ev.data.vertices) * 3)
            ev.data.vertices.foreach_get("co", co)
            co = co.reshape(-1, 3)
            if co[:, 2].min() < low:
                i = int(co[:, 2].argmin())
                groups = sorted(((g.weight, boss.mesh.vertex_groups[g.group].name) for g in boss.mesh.data.vertices[i].groups), reverse=True)
                low, deep = float(co[:, 2].min()), (f, [round(float(x), 2) for x in co[i]], groups[0][1] if groups else None)
        facts[clip] = {"slide_per_frame": round(slide, 4), "largest_bone_turn_deg": round(step, 1), "start_off_join": off(poses[0], ref0),
                       "end_off_join": off(poses[-1], ref1) if not clip.startswith("Kneel") else None, "lowest_skin": round(low, 3), "lowest_at": deep, "largest_turn_at": where}
        C.log("MEASURE", clip, json.dumps(facts[clip]))
    return facts


def anchor(arm):
    """One tiny triangle under the pivot: an FBX with only an armature gets another node layout in Unity."""
    me = bpy.data.meshes.new(OUT + "_Anchor")
    me.from_pydata([(0, 0, -0.01), (0.001, 0, -0.01), (0, 0.001, -0.01)], [], [(0, 1, 2)])
    me.uv_layers.new(name="UVMap")
    o = C.link(bpy.data.objects.new(OUT + "_Anchor", me))
    o.vertex_groups.new(name="Root").add([0, 1, 2], 1.0, "REPLACE")
    o.parent = arm
    o.modifiers.new("Armature", "ARMATURE").object = arm
    return o


def main():
    args = C.cli_args()
    home = C.BLEND
    C.BLEND = args.get("source") or "C:/Users/remco/Tower defense/ArtSource/Blend"
    M.Boss._forget_round28 = lambda self: setattr(self, "markers", [])
    boss = M.Boss(NAME, list(BW.CLIPS), scale_bones=[])
    C.BLEND = home
    boss.scale_bones = [f"Armour_{i + 1}" for i in range(len(MW.PLATES))] + [f"Icicle_{i + 1}" for i in range(MW.ICICLES)]
    with open(os.path.join(C.EXPORTS, NAME, NAME + "_report.json"), encoding="utf-8") as fh:
        depth = json.load(fh)["round28"]["submerged_depth_m"]
    learn_rest(boss.arm)
    ad = MW.adapter()
    clips = {"Submerged_Still": still_clip(ad, depth), "Roar": roar_spec, "Turn_Left": turn_clip(1), "Turn_Right": turn_clip(-1),
             "Strike": strike_clip("R"), "Strike_L": strike_clip("L"), "Kneel": kneel_clip, "Kneel_Loop": kneel_loop}
    info = {"Submerged_Still": {"depth_m": depth, "note": "pivot on the ice surface; frame 0 is Submerged_Loop frame 0, where Surface_Burst starts"},
            "Roar": {"impact_frame": 31, "note": "maw open from 31 to 60; starts and ends on Idle frame 0"},
            "Turn_Left": {"turn_degrees": 90, "note": "to his own left, about the pivot; turn the transform by it on the last frame and go on with Idle or Walk"},
            "Turn_Right": {"turn_degrees": -90, "note": "to his own right, the mirror of Turn_Left"},
            "Strike": {"impact_frame": HIT, "target_forward_m": REACH, "note": "fist 1.15 up at the hit; starts and ends on Idle frame 0, so it repeats"},
            "Strike_L": {"impact_frame": HIT, "target_forward_m": REACH, "note": "the other fist"},
            "Kneel": {"impact_frame": 36, "note": "knees land on 36 and 62; hold the last frame or go on with Kneel_Loop"},
            "Kneel_Loop": {"note": "breathing on the last pose of Kneel"}}
    for clip, fn in clips.items():
        boss.key(clip, fn, info[clip])
    facts = measure(boss, clips)
    folder = os.path.join(C.EXPORTS, OUT)
    M.export_rig(os.path.join(folder, OUT + ".fbx"), boss.arm, [anchor(boss.arm)], boss.new)
    M.export_rig(os.path.join(folder, OUT + "_LOD1.fbx"), boss.lod_arm, [anchor(boss.lod_arm)], boss.new_lod)
    with open(os.path.join(folder, OUT + "_report.json"), "w", encoding="utf-8") as fh:
        json.dump({"asset": OUT, "rig_of": NAME, "actions": boss.frames, "bones": len(boss.arm.data.bones), "lod1": {"bones": len(boss.lod_arm.data.bones)},
                   "checks": facts, "round28": {"clips": boss.info}}, fh, indent=2)
    C.log("exported", folder)


if __name__ == "__main__":
    main()
