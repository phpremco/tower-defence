"""S5 round J: Gravemaw's weak point (Tools/PlayTest/S5_spec.md 3.8, WeakPointWindow in the mechanics draft).

After each surfacing the Gravemaw is exposed for `_exposedSeconds` (2.5 s; a mine stun extends it) and only damage
taken in that window breaks its next burrow. The art gives the window one readable target:

- `Gravemaw_WeakPoint` (`Gravemaw_WeakPoint_Mat`, own 512 maps, Low 256): a vent gland on the nape, between the
  collar and the crystal crest. A swollen amber sac with a white-hot crown and dark veins sits in a dark keratin
  collar with six hooked guard spines that fold open round it: a hot yellow bullseye on a pink-and-plum animal.
  Its own material, so Unity can pulse the emission on its own.
- Bone `WeakPoint` (child of `Seg_1`, a scale bone as the debris): 0.001 in every other clip (the gland is a point
  inside the chest), 1 in `Exposed`.
- `Exposed` (88 frames): 0-10 the front slumps, the chest humps up and the gland swells out with an overshoot;
  10-76 held, three heaves of 22 frames (the gland beats with them, the maw hangs half open and pants); 76-88 the
  gland is drawn in and the body returns to the rest pose. `Exposed_Loop` (66 frames, loop) is the held part alone,
  for a window that is extended.

Nothing in the live export is touched: the result goes to ArtSource/Exports/_staging/Gravemaw_S5/ (FBX + LOD1 with
every clip, the weak point's maps, a merged report, the .blend).

Run: blender -b --factory-startup --threads 8 --python Tools/Blender/gravemaw_exposed.py -- [--blockout] [--norender]
     [--dry]   (--blockout: flat part on the rig, renders only; --dry: no export, no save)
"""

import json
import math
import os
import shutil
import sys

sys.path.insert(0, os.path.dirname(__file__))
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402

import boss_mech_kit as M  # noqa: E402
import build_gravemaw as BG  # noqa: E402
import common as C  # noqa: E402
import creature_kit2 as K2  # noqa: E402
import creature_kit3 as K3  # noqa: E402
import deep_kit as DK  # noqa: E402
import detail_kit_b as D  # noqa: E402
import gravemaw_maw as GMW  # noqa: E402

NAME = BG.NAME
PART = NAME + "_WeakPoint"
BONE = "WeakPoint"
PARENT = "Seg_1"
R = math.radians
ease, pulse = K2.ease, K2.pulse
STAGING = os.path.join(C.EXPORTS, "_staging", "Gravemaw_S5")
PREVIEWS = os.path.join(C.REPO, "ArtSource", "Previews", "S5", "Gravemaw_WeakPoint")
HIDDEN = 0.001
FORWARD = 1.2                    # where on the nape the gland sits (forward of the pivot)
SAC_R = 0.33
TEX, LOW_TEX = 512, 256

EXPOSED_FRAMES = 88
OPEN_END, HOLD_END = 10, 76
HEAVE = 22
LOOP_FRAMES = HOLD_END - OPEN_END   # 66 = three heaves

AMBER_DEEP = np.array((0.42, 0.12, 0.03))
AMBER = np.array((1.0, 0.62, 0.12))
HOT = np.array((1.0, 0.95, 0.72))
VEIN_DARK = np.array((0.16, 0.03, 0.03))
KER_ROOT, KER_BODY, KER_TIP = (0.05, 0.03, 0.035), (0.2, 0.14, 0.15), (0.92, 0.86, 0.8)
LID_DARK, LID_RIM = (0.1, 0.055, 0.07), (0.46, 0.29, 0.31)


# ------------------------------------------------------------------------------------------------------------
# The part
# ------------------------------------------------------------------------------------------------------------

def sac_style(seed, heat=1.0):
    """A taut glowing membrane: deep amber at the root, white-hot at the crown, dark veins that thin out upward."""

    def style(s, idx, part):
        p = s.p[idx]
        lz = C.local_points(part, p)[:, 2]
        hot = C.smoothstep(-0.1, 0.9, lz)
        crown = C.smoothstep(0.45, 1.0, lz)
        vein = (1 - C.smoothstep(0.0, 0.09, np.abs(C.value_noise(p, 13, seed)))) * (1 - 0.75 * crown)
        cell = C.smoothstep(-0.2, 0.5, C.value_noise(p, 30, seed + 1))
        col = C.lerp3(AMBER_DEEP, AMBER, hot)
        col = C.lerp3(col, HOT, crown * 0.85)
        col = col * (0.86 + 0.14 * cell)[:, None]
        col = C.lerp3(col, VEIN_DARK, vein * 0.75)
        glow = C.lerp3(AMBER * 0.55, HOT, crown) * (0.35 + 0.65 * hot)[:, None] * heat
        s.albedo[idx] = col
        s.emit[idx] = np.clip(glow * (1 - 0.8 * vein)[:, None], 0, 1)
        s.disp[idx] = 0.006 * C.value_noise(p, 20, seed + 2) - 0.008 * vein
        s.rough[idx] = 0.42 + 0.2 * vein
        s.fam[idx] = (0.0, 1.0, 0.0, 0.0)
        s.flow[idx] = lz * 0.2
    return style


def surface_z(mesh, forward, x=0.0):
    """Top of the body's rest surface at a forward position (the mesh data is the rest pose)."""
    bm_tree = BVHTree.FromPolygons([tuple(v.co) for v in mesh.data.vertices],
                                   [tuple(p.vertices) for p in mesh.data.polygons])
    hit = bm_tree.ray_cast(Vector((x, -forward, 5.0)), Vector((0, 0, -1)))
    if hit[0] is None:
        raise RuntimeError("no body surface under the weak point")
    return hit[0].z


def weak_parts(top):
    """`top`: height of the body surface at FORWARD. Everything is on bone WeakPoint and symmetric in x."""
    b = C.PartBuilder()
    c = Vector((0.0, -FORWARD, top))
    spine = D.keratin_style(KER_ROOT, KER_BODY, KER_TIP, glow=tuple(AMBER), glow_at="tip", glow_k=0.7, seed=61,
                            wet=0.3, bands=8)
    lid = D.lid_style(LID_DARK, LID_RIM, wet=(0.5, 0.16, 0.05), seed=62)
    # The collar the gland pushes through, a touch sunk into the back.
    b.ring("Collar", c + Vector((0, 0, 0.0)), Vector((0, 0, 1)), SAC_R * 1.08, 0.07, arcs=4, sides=10, chain=[BONE],
           style=lid, ref=Vector((1, 0, 0)), start=math.pi / 4)
    # The gland: a main sac and three lobes crowding the collar (one behind, a pair in front).
    b.ellipsoid("Sac", c + Vector((0, 0.01, 0.07)), (SAC_R * 0.9, SAC_R * 0.95, SAC_R * 0.8), bone=BONE,
                style=sac_style(63), segments=(28, 14))
    for i, (dx, dy, r) in enumerate(((0.0, 0.19, 0.11), (0.15, -0.14, 0.1), (-0.15, -0.14, 0.1))):
        b.ellipsoid("Lobe", c + Vector((dx, dy, 0.07)), (r, r, r * 0.9), bone=BONE, style=sac_style(64 + i, 0.85),
                    segments=(18, 10))
    # Six guard spines folded open: they point up and out, hooking back over the gland.
    for i in range(6):
        a = math.pi / 6 + i * math.pi / 3
        out = Vector((math.cos(a), math.sin(a), 0.0))
        base = c + out * (SAC_R * 1.12) + Vector((0, 0, 0.02))
        D.claw(b, "Guard", base, (out * 0.75 + Vector((0, 0, 1.0))).normalized(), 0.06, 0.42, BONE, spine,
               hook=-out, hook_k=0.5, both=False)
    return b, c


def add_bone(arm, lod_arm, head, tail):
    for rig in (arm, lod_arm):
        if BONE in rig.data.bones:
            raise RuntimeError(f"{rig.name} already has {BONE}: start from the live .blend")
        C.activate(rig)
        bpy.ops.object.mode_set(mode="EDIT")
        eb = rig.data.edit_bones
        bone = eb.new(BONE)
        bone.head, bone.tail = Vector(head), Vector(tail)
        bone.roll = 0.0
        bone.use_deform = True
        bone.parent = eb[PARENT]
        bone.use_connect = False
        bpy.ops.object.mode_set(mode="OBJECT")
        for pb in rig.pose.bones:
            pb.rotation_mode = "QUATERNION"


def bind(obj, rig):
    for vg in list(obj.vertex_groups):
        obj.vertex_groups.remove(vg)
    vg = obj.vertex_groups.new(name=BONE)
    vg.add(list(range(len(obj.data.vertices))), 1.0, "REPLACE")
    for m in list(obj.modifiers):
        if m.type == "ARMATURE":
            obj.modifiers.remove(m)
    obj.parent = rig
    mod = obj.modifiers.new("Armature", "ARMATURE")
    mod.object = rig


def build_part(arm, lod_arm, mesh, blockout=False):
    top = surface_z(mesh, FORWARD)
    builder, centre = weak_parts(top)
    add_bone(arm, lod_arm, centre + Vector((0, 0, -0.22)), centre + Vector((0, 0, 0.08)))
    if blockout:
        raw = builder.to_object(PART + "_Block")
        raw.data.materials.append(C.principled("BlockWeak", tuple(AMBER), rough=0.4, emission=tuple(AMBER), strength=1.5))
        bind(raw, arm)
        return raw, None, {"surface_top": round(top, 3)}
    folder = os.path.join(STAGING, "_parts")
    asset = DK.build_mesh_asset_dk(PART, builder, voxel=0.006, target_tris=640, tex_size=TEX, ao_distance=0.08,
                                   extrusion=0.015, ray=0.04, emission_strength=3.0, specular=0.5, k=1.2,
                                   families=("membrane", "chitin"), low_size=LOW_TEX, out_dir=folder,
                                   smooth_iterations=1)
    high = bpy.data.objects.get(PART + "_High")
    if high is not None:
        bpy.data.objects.remove(high)
    obj = asset.low
    bind(obj, arm)
    lod_mesh = C.decimate(obj.data.copy(), 260, PART + "_LOD1", symmetric=True)
    C.shade_smooth(lod_mesh)
    lod = C.link(bpy.data.objects.new(PART + "_LOD1", lod_mesh))
    lod.data.materials.clear()
    lod.data.materials.append(obj.data.materials[0])
    bind(lod, lod_arm)
    facts = {"object": PART, "material": PART + "_Mat", "maps": f"{PART}_*.png ({TEX}, Low {LOW_TEX})",
             "tris": C.tri_count(obj), "lod1_object": lod.name, "lod1_tris": C.tri_count(lod),
             "source_tris": asset.high_tris, "uv": asset.uv_stats, "detail": asset.details,
             "bone": BONE, "bone_parent": PARENT, "surface_top": round(top, 3),
             "centre_blender": [round(v, 3) for v in centre], "radius_m": round(SAC_R * 1.4, 3),
             "emission_colour_srgb": [round(float(v), 3) for v in AMBER]}
    return obj, lod, facts


# ------------------------------------------------------------------------------------------------------------
# Clips
# ------------------------------------------------------------------------------------------------------------

LIFT = [-0.11, 0.07, 0.11, 0.05]       # head tip droops, the chest humps up under the gland
HEAVE_W = [0.3, 1.0, 1.0, 0.5]


def exposed_pose(poser, k, swell, ph):
    """k: 0 rest .. 1 slumped and open; swell: the gland's scale before the beat; ph: heave phase (radians)."""
    pos, ups = BG.rest_nodes()
    breath = math.sin(ph)
    for j in range(4):
        pos[j] = pos[j] + Vector((0, 0, k * (LIFT[j] + 0.03 * breath * HEAVE_W[j])))
    pos[0] = BG.rotate_about(pos[0], pos[1], BG.Z, k * (R(-13) + R(2.0) * math.sin(ph * 0.5)))
    head_dir = (pos[0] - pos[1]).normalized()
    ups[0] = Matrix.Rotation(k * R(11), 3, head_dir) @ ups[0]
    jaws = {}
    for i, (name, ang) in enumerate(BG.PETALS):
        hang = R(34) if abs(ang) > 100 else R(22)          # the lower petals hang further
        jaws[name] = max(0.0, k * (hang + R(7) * math.sin(ph + 0.9 * i)))
    arms, legs = BG.world_feet()
    for side, lg in BG.ARMS.items():
        sx = -1 if side == "L" else 1
        arms[side] = lg.foot + C.G(0.14 * sx * k, 0.0, -0.1 * k)
    specs = BG.assemble(poser, pos, ups, jaws, arms, legs)
    beat = 1.0 + 0.09 * math.sin(ph + 0.7) + 0.03 * math.sin(2 * ph)
    specs[BONE] = {"rot": [], "scale": max(HIDDEN, swell * beat)}
    return specs


def exposed_spec(poser):
    def spec(t, f):
        k = ease(0, OPEN_END, f) * (1 - ease(HOLD_END, EXPOSED_FRAMES, f))
        swell = ease(1, OPEN_END - 1, f) * (1 + 0.16 * pulse(f, 5, 9, 15)) * (1 - ease(HOLD_END - 2, HOLD_END + 8, f))
        ph = 2 * math.pi * (f - OPEN_END) / HEAVE
        return exposed_pose(poser, k, swell, ph * min(1.0, k * 2))
    return EXPOSED_FRAMES, spec, False


def loop_spec(poser):
    def spec(t, f):
        return exposed_pose(poser, 1.0, 1.0, 2 * math.pi * f / HEAVE)
    return LOOP_FRAMES, spec, True


NEW_CLIPS = {"Exposed": exposed_spec, "Exposed_Loop": loop_spec}


def live_clips():
    return list(BG.CLIPS) + [c for c in GMW.round28_clips() if c not in BG.CLIPS]


def key_clips(arm, lod_arm):
    lod_names = {b.name for b in lod_arm.data.bones}
    scale = list(BG.DEBRIS_NAMES) + [BONE]
    full = K3.ClipPoser(arm, scale)
    lod = K3.ClipPoser(lod_arm, [b for b in scale if b in lod_names])
    for clip in live_clips():
        for n in (clip, clip + "_LOD"):
            M.hold_scale(bpy.data.actions[n], {BONE: HIDDEN})
    out, out_lod = {}, {}
    for clip, fn in NEW_CLIPS.items():
        frames, spec, loop = fn(full)
        full.use(clip)
        out[clip] = full.action(clip, frames, spec, loop=loop)
        lod.use(clip)
        out_lod[clip] = C.lod_action(full, lod, clip + "_LOD", frames, spec, loop, BG.LOD_AIMS)
        C.log("keyed", clip, frames)
    return out, out_lod


# ------------------------------------------------------------------------------------------------------------
# Renders
# ------------------------------------------------------------------------------------------------------------

STRIP = [0, 4, 8, 10, 16, 21, 32, 54, 76, 80, 84, 88]
HEADINGS = [("toward", 0.0), ("side", 90.0), ("away", 180.0), ("quarter", 135.0)]


def scene_setup():
    for o in list(bpy.data.objects):
        if o.type in ("LIGHT", "CAMERA") or o.name.startswith(("Ground", "LightTurn")):
            bpy.data.objects.remove(o)
    C.preview_world()
    turn = C.link(bpy.data.objects.new("LightTurn", None))
    for o in C.light_rig(scale=2.0):
        o.parent = turn
    C.ground(color=(0.07, 0.065, 0.08))
    for m in bpy.data.materials:
        m.use_backface_culling = True
    return turn


def shot(arm, clip, f, cam, path, w, h, samples=16):
    C.set_action(arm, bpy.data.actions[clip], f)
    bpy.context.view_layer.update()
    C.render(cam, path, w, h, samples=samples)
    bpy.data.objects.remove(cam)
    return path


def renders(arm, tag):
    os.makedirs(PREVIEWS, exist_ok=True)
    cells = os.path.join(PREVIEWS, "_cells")
    os.makedirs(cells, exist_ok=True)
    turn = scene_setup()
    paths = []
    for label, yaw in HEADINGS[:3]:
        turn.rotation_euler.z = -R(yaw)
        for f in STRIP:
            cam = C.game_camera(Vector((0, -0.6, 0.8)), 7.5, yaw=C.GAME_YAW - yaw)
            paths.append(shot(arm, "Exposed", f, cam, os.path.join(cells, f"{tag}_{label}_{f:03d}.png"), 480, 300))
    C.contact_sheet(paths, os.path.join(PREVIEWS, f"{tag}_exposed_strips.png"), len(STRIP), 320)
    # Gameplay scale (51 px per unit, the 720p play view), four headings, hidden against shown.
    play = []
    for f in (0, 32):
        for label, yaw in HEADINGS:
            turn.rotation_euler.z = -R(yaw)
            cam = C.game_camera(Vector((0, 0, 0.5)), 640 / C.GAME_PIXELS_PER_UNIT, yaw=C.GAME_YAW - yaw)
            play.append(shot(arm, "Exposed", f, cam, os.path.join(cells, f"{tag}_play_{label}_{f:03d}.png"), 640, 360,
                             samples=32))
    C.contact_sheet(play, os.path.join(PREVIEWS, f"{tag}_exposed_play_scale.png"), 4, 640)
    turn.rotation_euler.z = 0.0
    close = []
    for az, el in ((-35, 38), (40, 25), (150, 40), (0, 80)):
        cam = C.closeup_camera(Vector((0, -FORWARD, 1.0)), 4.2, azimuth=az, elevation=el, lens=60)
        close.append(shot(arm, "Exposed", 32, cam, os.path.join(cells, f"{tag}_close_{az}_{el}.png"), 640, 480,
                          samples=32))
    C.contact_sheet(close, os.path.join(PREVIEWS, f"{tag}_weakpoint_turnaround.png"), 4, 640)
    loop = []
    for f in range(0, LOOP_FRAMES + 1, 6):
        cam = C.closeup_camera(Vector((0, -FORWARD, 0.9)), 6.0, azimuth=-40, elevation=35, lens=55)
        loop.append(shot(arm, "Exposed_Loop", f, cam, os.path.join(cells, f"{tag}_loop_{f:03d}.png"), 400, 300))
    C.contact_sheet(loop, os.path.join(PREVIEWS, f"{tag}_exposed_loop.png"), 6, 320)


# ------------------------------------------------------------------------------------------------------------
# Export
# ------------------------------------------------------------------------------------------------------------

def hide_lod(lod_arm, objs):
    for o in [lod_arm] + objs:
        o.hide_render = True


def export(arm, lod_arm, full_new, lod_new, weak, weak_lod, facts):
    get = bpy.data.objects.get
    clips = live_clips()
    full = {n: bpy.data.actions[n] for n in clips}
    full.update(full_new)
    lod = {n: bpy.data.actions[n + "_LOD"] for n in clips if (n + "_LOD") in bpy.data.actions}
    lod.update(lod_new)
    meshes = [get(NAME), get(GMW.MAW), get(NAME + "_Eyes"), get(NAME + "_Claws"), weak]
    lods = [get(NAME + "_LOD1"), get(GMW.MAW_LOD), get(NAME + "_Eyes_LOD1"), get(NAME + "_Claws_LOD1"), weak_lod]
    os.makedirs(STAGING, exist_ok=True)
    M.export_rig(os.path.join(STAGING, NAME + ".fbx"), arm, meshes, full)
    M.export_rig(os.path.join(STAGING, NAME + "_LOD1.fbx"), lod_arm, lods, lod)
    parts = os.path.join(STAGING, "_parts")
    for root, _, files in os.walk(parts):
        for fn in files:
            rel = os.path.relpath(root, parts)
            dst = os.path.join(STAGING, rel) if rel != "." else STAGING
            os.makedirs(dst, exist_ok=True)
            shutil.copy2(os.path.join(root, fn), os.path.join(dst, fn))
    # The preview material was built on the files in _parts: point it at their final place.
    for img in bpy.data.images:
        if img.filepath and os.path.normpath(bpy.path.abspath(img.filepath)).startswith(os.path.normpath(parts)):
            rel = os.path.relpath(os.path.normpath(bpy.path.abspath(img.filepath)), parts)
            img.filepath = os.path.join(STAGING, rel)
            img.reload()
    shutil.rmtree(parts, ignore_errors=True)
    with open(os.path.join(C.EXPORTS, NAME, NAME + "_report.json"), encoding="utf-8") as fh:
        rep = json.load(fh)
    rep["actions"] = dict(rep.get("actions", {}), Exposed=EXPOSED_FRAMES, Exposed_Loop=LOOP_FRAMES)
    rep["bones"] = len(arm.data.bones)
    if "lod1" in rep:
        rep["lod1"]["bones"] = len(lod_arm.data.bones)
    rep["scale_bones"] = list(BG.DEBRIS_NAMES) + [BONE]
    rep["weak_point"] = dict(facts, hidden_scale=HIDDEN, clips={
        "Exposed": {"frames": EXPOSED_FRAMES, "loop": False, "open": [0, OPEN_END], "hold": [OPEN_END, HOLD_END],
                    "close": [HOLD_END, EXPOSED_FRAMES], "gland_fully_out_frame": OPEN_END - 1,
                    "gland_gone_frame": HOLD_END + 8, "heave_frames": HEAVE,
                    "note": "2.93 s at 30 fps; the 2.5 s window is frames 9-84 (the gland is out); starts and ends "
                            "on the rest pose (Idle frame 0 without the breath)"},
        "Exposed_Loop": {"frames": LOOP_FRAMES, "loop": True,
                         "note": "the held part alone (three heaves); for an extended window play Exposed to frame "
                                 "76, loop this, then Exposed 76-88, or simply hold Exposed_Loop"}},
        every_other_clip=f"keys {BONE} scale {HIDDEN} (constant)",
        staged="ArtSource/Exports/_staging/Gravemaw_S5 (copy over Exports/Gravemaw for the import)")
    with open(os.path.join(STAGING, NAME + "_report.json"), "w", encoding="utf-8") as fh:
        json.dump(rep, fh, indent=2)
    blend_dir = os.path.join(STAGING, "blend")
    os.makedirs(blend_dir, exist_ok=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(blend_dir, NAME + ".blend"), compress=True, copy=True)
    C.log("staged", STAGING, "clips", len(full))
    return list(full)


def main():
    D.use_gpu()
    args = C.cli_args()
    bpy.ops.wm.open_mainfile(filepath=os.path.join(C.BLEND, NAME + ".blend"))
    arm = bpy.data.objects[NAME + "_Rig"]
    mesh = bpy.data.objects[NAME]
    lod_arm = bpy.data.objects[NAME + "_LOD1_Rig"]
    hide_lod(lod_arm, [o for o in bpy.data.objects if o.name.endswith("_LOD1")])
    blockout = bool(args.get("blockout"))
    weak, weak_lod, facts = build_part(arm, lod_arm, mesh, blockout)
    C.log("weak point", json.dumps({k: v for k, v in facts.items() if k not in ("uv", "detail")}))
    if weak_lod is not None:
        weak_lod.hide_render = True
    full_new, lod_new = key_clips(arm, lod_arm)
    if not blockout and not args.get("dry"):
        export(arm, lod_arm, full_new, lod_new, weak, weak_lod, facts)
    if not args.get("norender"):
        renders(arm, "blockout" if blockout else "final")


if __name__ == "__main__":
    main()
