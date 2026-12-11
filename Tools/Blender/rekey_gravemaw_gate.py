"""Round FB1: keys Gravemaw's three gate clips again (gravemaw_gate.py: the loop is a rear-up-and-maul) on the boss as it
is exported now, and exports it with every clip and part it has.

build_gravemaw_mech.py is not the last step of the Gravemaw export any more: gravemaw_exposed.py (S5 round J) added the
weak point (mesh, bone, `Exposed`, `Exposed_Loop`) on top of it, and a full mech build drops those again. This script
opens ArtSource/Blend/Gravemaw.blend, replaces only `Gate_Mount`, `Gate_Straddle_Loop` and `Gate_Dismount` (full and
LOD actions; the weak point is held hidden in them like in every other clip), exports Gravemaw.fbx and
Gravemaw_LOD1.fbx with the same meshes and clip list as the live export, writes the three clips' facts and the gate
contact check into Gravemaw_report.json, saves the .blend and renders the gate strips (side and game camera).

Run: blender --background --factory-startup --python Tools/Blender/rekey_gravemaw_gate.py --
     [--preview <dir>] [--dry] [--norender] [--only Gate_Straddle_Loop] [--dense]
     (--dry: no export, no report, no save; --only: key and render one clip, implies --dry; --dense: also a strip of
     every third frame of the loop from both cameras)
"""

import json
import os
import sys
from types import SimpleNamespace

sys.path.insert(0, os.path.dirname(__file__))
import bpy  # noqa: E402

import boss_mech_kit as M  # noqa: E402
import build_gravemaw as BG  # noqa: E402
import common as C  # noqa: E402
import creature_kit3 as K3  # noqa: E402
import gate_kit as GK  # noqa: E402
import gravemaw_gate as GG  # noqa: E402
import gravemaw_maw as GMW  # noqa: E402

NAME = BG.NAME
WEAK_BONE = "WeakPoint"
WEAK_HIDDEN = 0.001
LATE_CLIPS = ("Exposed", "Exposed_Loop")        # gravemaw_exposed.py's, after the round-28 list
# (clip, maker, gate forward, sag per frame, preview centre, QA key), as build_gravemaw_mech.GATE_CLIPS.
GATE_CLIPS = (("Gate_Mount", GG.mount, GG.MOUNT_GATE_F, GG.mount_sag, GG.MOUNT_GATE_F * 0.6, "Mount"),
              ("Gate_Straddle_Loop", GG.straddle, 0.0, GG.straddle_sag, -0.9, "Straddle"),
              ("Gate_Dismount", GG.dismount, 0.0, GG.dismount_sag, 1.6, "Dismount"))
STRIPS = {"Gate_Straddle_Loop": [0, 6, 12, 18, 20, 22, 26, 32, 40, 52, 60, 66, 68, 70, 72, 74, 80, 90],
          "Gate_Mount": [0, 30, 50, 68, 90, 110, 126, 134, 142, 144, 146, 150, 160, 168],
          "Gate_Dismount": [0, 4, 8, 12, 14, 18, 24, 34, 48, 64, 84, 104, 126, 150]}


def report_path():
    return os.path.join(C.EXPORTS, NAME, NAME + "_report.json")


def repoint_images():
    """Previews only: the .blend's texture paths point at a staging folder that is gone; the maps are in the export."""
    folder = os.path.join(C.EXPORTS, NAME)
    for img in bpy.data.images:
        fn = os.path.basename(bpy.path.abspath(img.filepath)) if img.filepath else ""
        if fn and os.path.exists(os.path.join(folder, fn)):
            img.filepath = os.path.join(folder, fn)
            img.reload()


def main():
    args = C.cli_args()
    only = args.get("only")
    dry = bool(args.get("dry")) or bool(only)
    out = C.preview_dir()
    with open(report_path(), encoding="utf-8") as fh:
        rep = json.load(fh)
    bpy.ops.wm.open_mainfile(filepath=os.path.join(C.BLEND, NAME + ".blend"))
    get = bpy.data.objects.get
    arm, mesh = bpy.data.objects[NAME + "_Rig"], bpy.data.objects[NAME]
    lod_arm, lod_mesh = bpy.data.objects[NAME + "_LOD1_Rig"], bpy.data.objects[NAME + "_LOD1"]
    lod_names = {b.name for b in lod_arm.data.bones}
    scale = [b for b in rep.get("scale_bones", list(BG.DEBRIS_NAMES)) if b in arm.data.bones]
    full = K3.ClipPoser(arm, scale)
    lod = K3.ClipPoser(lod_arm, [b for b in scale if b in lod_names])
    hidden = {WEAK_BONE: WEAK_HIDDEN} if WEAK_BONE in arm.data.bones else {}
    boss = SimpleNamespace(arm=arm, mesh=mesh, lod_arm=lod_arm, lod_mesh=lod_mesh, new={}, frames={},
                           markers=list(rep["round28"]["markers"]))
    facts_of = {}
    for clip, make, *_ in GATE_CLIPS:
        if only and clip != only:
            continue
        for n in (clip, clip + "_LOD"):
            act = bpy.data.actions.get(n)
            if act is not None:
                bpy.data.actions.remove(act)
        fn, facts = make()
        frames, spec, loop = fn(full)
        full.use(clip)
        act = full.action(clip, frames, spec, loop=loop)
        lod.use(clip)
        lod_act = C.lod_action(full, lod, clip + "_LOD", frames, spec, loop, BG.LOD_AIMS)
        if hidden:
            M.hold_scale(act, hidden)
            M.hold_scale(lod_act, {b: v for b, v in hidden.items() if b in lod_names})
        boss.new[clip], boss.frames[clip] = act, frames
        facts_of[clip] = dict(facts, frames=frames, loop=loop)
        C.log(NAME, "keyed", clip, frames)
    if only:
        for f in (0, 18, 22, 66, 70):
            C.set_action(arm, boss.new[only], f)
            bpy.context.view_layer.update()
            C.log("pose", f, {n: tuple(round(v, 2) for v in M.at(0, 0, 0) * 0 + (arm.matrix_world @ arm.pose.bones[n].head))
                              for n in ("Seg_1", "Arm_L_Upper", "Leg_L1_Upper", "Leg_L2_Upper", "Leg_L3_Upper", "Socket_Throw", "IK_Arm_L")})
    C.log("mount steps", GG.MOUNT_LOG)
    C.log("dismount steps", GG.DISMOUNT_LOG)
    if not dry:
        clips = [c for c in list(BG.CLIPS) + [c for c in rep["round28"]["clips"] if c not in BG.CLIPS] + list(LATE_CLIPS)
                 if c in bpy.data.actions]
        names = {n: bpy.data.actions[n] for n in clips}
        lods = {n: bpy.data.actions[n + "_LOD"] for n in clips if (n + "_LOD") in bpy.data.actions}
        meshes = [o for o in (mesh, get(GMW.MAW), get(NAME + "_Eyes"), get(NAME + "_Claws"), get(NAME + "_WeakPoint")) if o]
        lod_meshes = [o for o in (lod_mesh, get(GMW.MAW_LOD), get(NAME + "_Eyes_LOD1"), get(NAME + "_Claws_LOD1"),
                                  get(NAME + "_WeakPoint_LOD1")) if o]
        folder = os.path.join(C.EXPORTS, NAME)
        M.export_rig(os.path.join(folder, NAME + ".fbx"), arm, meshes, names)
        # The round-14 LOD clips (Crawl, Idle, Hit, Death, Dive) do not key the IK_* marker bones, and the FBX exporter
        # bakes an unkeyed bone with the pose the rig was left in: leave it where gravemaw_exposed.py left it (the end
        # of its last clip), so those clips come out as they were.
        last = bpy.data.actions.get(LATE_CLIPS[-1] + "_LOD")
        if last is not None:
            C.set_action(lod_arm, last, int(round(last.frame_range[1])))
            bpy.context.view_layer.update()
        M.export_rig(os.path.join(folder, NAME + "_LOD1.fbx"), lod_arm, lod_meshes, lods)
        C.log("exported", len(names), "clips", [o.name for o in meshes], len(lods), "lod clips", [o.name for o in lod_meshes])
        for clip, facts in facts_of.items():
            rep["round28"]["clips"][clip] = facts
        rep["round28"]["gate"] = dict(rep["round28"].get("gate", {}), usage=GK.USAGE, round_fb1=(
            "Gate_Straddle_Loop is a rear-up-and-maul (rekey_gravemaw_gate.py): reared against the gate, legs on the "
            "near road, spades on the crowns, two different blows per loop at the same weight frames"))
        with open(report_path(), "w", encoding="utf-8") as fh:
            json.dump(rep, fh, indent=2)
        bpy.context.preferences.filepaths.save_version = 0
        C.save_blend(NAME)
    if args.get("norender"):
        return
    repoint_images()
    for o in bpy.data.objects:
        if o.name.endswith("_LOD1") or o.name.endswith("_LOD1_Rig"):
            o.hide_render = True
    M.preview_scene()
    todo = [(c, gf, sag, centre, key) for c, _, gf, sag, centre, key in GATE_CLIPS if c in boss.new]
    checks = GK.previews_and_check(boss, NAME, todo, GG.PLANTED, out, strips=STRIPS)
    if args.get("dense") and "Gate_Straddle_Loop" in boss.new:
        if not any(o.name.startswith("Ground") and o.type == "MESH" for o in bpy.data.objects):
            C.ground()
        roots, _ = GK.import_gate("G2", 0.0)
        for view in ("side", "game", "front"):
            GK.gate_strip(NAME, arm, boss.new["Gate_Straddle_Loop"], out, "Maul_dense", list(range(0, 96, 3)), roots, 0.0,
                          GG.straddle_sag, view=view, target=(0, 0.9, 0.9), distance=12.0, columns=8, ortho=9.0)
    C.log("gate check", json.dumps(checks))
    if not dry:
        GK.write_check(NAME, checks)


if __name__ == "__main__":
    main()
