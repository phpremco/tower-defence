"""S5 (level 10, Perk_WideSlash; Tools/PlayTest/S5_spec.md section 3.7): Spencer's wide-arc slash clip.

Opens ArtSource/Blend/Mercer.blend (mesh, face, LOD1, rig and every earlier clip), keys one new clip with
build_mercer's own pose language and exports to a STAGING folder, ArtSource/Exports/_staging/Mercer_S5/
(Mercer.fbx with every clip + Mercer_report.json), so the live export is not touched until the Unity round takes it.
Nothing is rebaked; mesh, maps, rig and the old clips stay as they are. Idempotent (the clip is removed first).

- Slash_Wide (28 frames, hit 11; the arc sweeps frames 9-14): from the Slash guard (frame 0 = Slash frame 0, so
  Draw_Blade and Stow_Blade chain as before) the blade is drawn far back to his right with the torso wound up, then
  swept flat at chest height through about 200 degrees to his left, the hips and shoulders driving it and the free arm
  thrown back as a counterweight; it recovers through a high follow into the guard. The plain Slash is a diagonal
  cut at one body; this one is a level scythe stroke for up to three.

Run: blender --background --factory-startup --python Tools/Blender/build_mercer_wideslash.py -- [--norender]
     (previews: TD_PREVIEW_DIR or --preview <dir>)
"""

import json
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import bpy  # noqa: E402

import build_mercer as BM  # noqa: E402
import common as C  # noqa: E402
from build_mercer import STANCE, blade_frame, ease, lerp_m, stance  # noqa: E402
from common import G  # noqa: E402

NAME = BM.NAME
CLIP = "Slash_Wide"
FRAMES, HIT, ARC = 28, 11, (9, 14)
STAGE = os.path.join(C.EXPORTS, "_staging", NAME + "_S5")


def keys():
    guard = BM.slash_keys()[0]
    wind = blade_frame(G(-0.44, 1.22, -0.04), G(-0.72, 0.12, -0.68), G(0.4, 0.1, 1.0))
    front = blade_frame(G(-0.06, 1.14, 0.47), G(-0.22, -0.02, 1.0), G(1.0, 0.0, 0.2))
    through = blade_frame(G(0.27, 1.12, 0.31), G(0.86, -0.02, 0.5), G(0.5, 0.0, -0.86))
    follow = blade_frame(G(0.3, 1.2, 0.06), G(0.78, 0.2, -0.58), G(-0.6, 0.0, -0.8))
    # (frame, socket, torso yaw, torso pitch, hip sink)
    return [(0, guard, 0.0, 0.0, 0.0), (7, wind, -52.0, -3.0, 0.5), (HIT, front, 6.0, 8.0, 1.0), (14, through, 38.0, 9.0, 1.0),
            (18, follow, 56.0, 5.0, 0.6), (FRAMES, guard, 0.0, 0.0, 0.0)]


def pose(t, f):
    ks = keys()
    for (f0, m0, y0, p0, s0), (f1, m1, y1, p1, s1) in zip(ks, ks[1:]):
        if f <= f1:
            s = (f - f0) / (f1 - f0)
            # The sweep accelerates out of the wind-up and keeps its speed through the bodies; the rest eases.
            e = s * s if f0 == 7 else (s if f0 == HIT else (1 - (1 - s) ** 2 if f0 == 14 else ease(s)))
            sock = lerp_m(m0, m1, e)
            yaw, pitch, sink = y0 + (y1 - y0) * e, p0 + (p1 - p0) * e, s0 + (s1 - s0) * e
            break
    p = stance(**{"spine1.yaw": 4 + yaw * 0.4, "spine2.yaw": 4 + yaw * 0.6, "spine1.pitch": 4 + pitch * 0.5,
                  "spine2.pitch": 5 + pitch * 0.5, "hips.yaw": -9 + yaw * 0.3,
                  "hips.loc": STANCE["hips.loc"] + G(0.03 * yaw / 56.0, -0.045 * sink, 0.03 * sink),
                  "head.yaw": -yaw * 0.55, "head.pitch": 3 + pitch * 0.3})
    p.update({"arm.R.mode": "ik", "arm.R.sock": sock, "arm.R.pole": G(-0.8, -0.6, -0.3),
              "grip.R.fingers": 0.95, "grip.R.thumb": 0.6})
    # The free arm leads the wind-up across the chest, then is thrown back and out against the sweep.
    a = math.sin(math.pi * min(1.0, f / 9.0)) if f < 9 else 0.0
    b = ease((f - 8) / 5) * (1 - ease((f - 19) / 8))
    p.update({"arm.L.swing": 6 + 34 * a - 55 * b, "arm.L.out": -21 + 22 * a + 42 * b, "arm.L.elbow": 18 + 45 * a - 6 * b,
              "grip.L.fingers": 0.8})
    return p


def write_report(actions):
    with open(os.path.join(C.EXPORTS, NAME, NAME + "_report.json"), encoding="utf-8") as fh:
        rep = json.load(fh)
    rep["actions"] = {a.name: int(round(a.frame_range[1])) for a in sorted(actions, key=lambda a: a.name)}
    rep.setdefault("events", {})[CLIP] = {"hit": HIT}
    rep["s5_wide_slash"] = {
        "clip": CLIP, "frames": FRAMES, "loop": False, "events": {"arc_start": ARC[0], "hit": HIT, "arc_end": ARC[1]},
        "weapon": "Sword_Hilt_Wide + Sword_Blade_Wide in Weapon_R (Mercer/Weapons, the forked emitter)",
        "chain": "starts and ends on Slash frame 0 (the guard), as Slash does: Draw_Blade and Stow_Blade are unchanged",
        "arc": "flat, chest height, from his right rear to his left rear (about 200 degrees); the blade points "
               "straight ahead on the hit frame",
        "staged": "ArtSource/Exports/_staging/Mercer_S5/: copy Mercer.fbx and Mercer_report.json over "
                  "ArtSource/Exports/Mercer/ in the Unity round that adds the clip"}
    path = os.path.join(STAGE, NAME + "_report.json")
    with open(path, "w", encoding="utf-8") as fh:
        json.dump(rep, fh, indent=2)
    C.log("report", path)
    return rep


def previews(arm, act):
    import mercer_previews as MP
    import spencer_previews5  # noqa: F401  (patches MP.Rig for the face and visor meshes)
    from mathutils import Vector
    out = C.preview_dir()
    # The .blend was last saved from a staging folder: point every image whose file is gone at the live export.
    for img in bpy.data.images:
        if img.source == "FILE" and not os.path.exists(bpy.path.abspath(img.filepath)):
            base = os.path.basename(img.filepath.replace("\\", "/"))
            for folder in (os.path.join(C.EXPORTS, NAME), os.path.join(C.EXPORTS, NAME, "Weapons")):
                if os.path.exists(os.path.join(folder, base)):
                    img.filepath = os.path.join(folder, base)
                    img.reload()
                    break
    MP.SOCKET_OF["hand_sword_wide"] = ("Weapon_R", ["Sword_Hilt_Wide", "Sword_Blade_Wide"])
    MP.MODES["sword_wide"] = ("hand_sword_wide", "holster_pistol")
    MP.WEAPON_OF[CLIP] = "sword_wide"
    mesh, lod = bpy.data.objects[NAME], bpy.data.objects[BM.LOD_NAME]
    names = ("Pistol", "Pistol_Mag", "Pistol_Mag_Quick", "Sword_Hilt", "Sword_Blade", "Sword_Hilt_Wide", "Sword_Blade_Wide")
    weapons = {n: bpy.data.objects[n] for n in names}
    keep = {mesh.name, "Mercer_Face", "Mercer_Visor", *names}
    for o in bpy.data.objects:
        if o.type == "MESH" and o.name not in keep:
            o.hide_render = True
    lod.hide_render = True
    C.preview_world()
    lights = C.light_rig(scale=1.7)
    C.ground()
    base = MP.Rig(arm, mesh, weapons)
    for o in weapons.values():
        o.hide_render = True
    frames = [0, 4, 7, 9, 11, 13, 15, 18, 22, 28]
    front = C.closeup_camera(Vector((0, 0, 0.9)), 4.6, azimuth=-14, elevation=4, lens=35)
    top = C.closeup_camera(Vector((0, 0, 0.9)), 5.0, azimuth=0, elevation=80, lens=35)
    paths = [MP.strip(base, act, front, out, "mercer_slash_wide_front", frames, columns=5, mode="sword_wide"),
             MP.strip(base, act, top, out, "mercer_slash_wide_top", frames, columns=5, mode="sword_wide")]
    for tag, yaw in (("game", -0.55), ("game_away", 2.5)):
        shots = [MP.game_scene(base, [(act, f, (0, 0, 0), yaw)], os.path.join(out, f"mercer_slash_wide_{tag}_{i}.png"), 2.6,
                               close_lights=lights, target=(0, 0, 0.75)) for i, f in enumerate(frames)]
        sheet = os.path.join(out, f"mercer_slash_wide_{tag}_strip.png")
        C.contact_sheet(shots, sheet, 5, 480)
        for s in shots:
            os.remove(s)
        paths.append(sheet)
    # The plain Slash beside it, same cameras, for the difference in arc.
    paths.append(MP.strip(base, bpy.data.actions["Slash"], top, out, "mercer_slash_plain_top", [0, 3, 6, 8, 10, 12, 14, 17, 20, 22],
                          columns=5, mode="sword"))
    C.log("previews", paths)


def main():
    args = C.cli_args()
    bpy.ops.wm.open_mainfile(filepath=os.path.join(C.BLEND, NAME + ".blend"))
    with open(os.path.join(C.EXPORTS, NAME, NAME + "_report.json"), encoding="utf-8") as fh:
        expected = set(json.load(fh)["actions"]) - {CLIP}
    have = {a.name for a in bpy.data.actions}
    missing = sorted(expected - have)
    if missing:
        raise SystemExit(f"Mercer.blend lacks clips the live export has: {missing}; not exporting")
    old = bpy.data.actions.get(CLIP)
    if old is not None:
        bpy.data.actions.remove(old)
    arm = bpy.data.objects[NAME + "_Rig"]
    before = {a.name for a in bpy.data.actions}
    new = C.key_clips(C.Poser(arm), {CLIP: BM.clip(FRAMES, pose)})
    os.makedirs(STAGE, exist_ok=True)
    import build_mercer_acting as MA
    MA.export(STAGE)
    rep = write_report([a for a in bpy.data.actions if a.name in before or a.name == CLIP])
    C.log("staged", STAGE, "clips", len(rep["actions"]))
    bpy.context.preferences.filepaths.save_version = 0
    os.makedirs(os.path.join(STAGE, "blend"), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(STAGE, "blend", NAME + ".blend"), compress=True)
    if not args.get("norender"):
        plain = C.render

        def render(*a, **kw):
            # A preview PNG now and then fails to save while another process holds the folder: try again.
            for attempt in range(4):
                try:
                    return plain(*a, **kw)
                except RuntimeError as exc:
                    C.log("render retry", attempt, str(exc)[:80])
            return plain(*a, **kw)
        C.render = render
        previews(arm, new[CLIP])


if __name__ == "__main__":
    main()
