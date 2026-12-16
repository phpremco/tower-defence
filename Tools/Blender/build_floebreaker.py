"""Floebreaker (round C3-F8b, ruling 271): the Shardback's elder, a level boss of the Northern Crown.

The Shardback (build_shardback.py: its body, shard clusters, legs and clips reused) that has pushed through lake ice for
a lifetime: its brow has grown into an icebreaker's bow, two raked plates that meet in a forward keel, ragged along the
cutting edge, scarred white, with ember light in the breaks. The bow dips in the middle, so the amber eyes glare over it.
Two slabs of floe ice still ride on its shoulders, and the clusters on its back have grown to a ridge. Black-brown shell,
ember cracks, old blue-white ice. Built in Shardback units, then scaled as a whole.

Clips: Walk, Idle, Hit, Death, Shatter (the clusters burst off in order, as on the Shardback), Strike (24, impact 10) and
Ram (the power: 40 frames, impact on 18: it crouches, throws the bow forward and heaves it up).

Run: blender --background --factory-startup --python Tools/Blender/build_floebreaker.py -- [--preview <dir>] [--norender]
     [--nodetail]
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import build_attacks36 as A36  # noqa: E402
import build_insect_gait as IG  # noqa: E402
import build_shardback as B  # noqa: E402
import chitin as H  # noqa: E402
import common as C  # noqa: E402
import creature_kit2 as K2  # noqa: E402
import creature_kit3 as K3  # noqa: E402
import uvlayout  # noqa: E402
from common import G  # noqa: E402

NAME = "Floebreaker"
LOD_NAME = NAME + "_LOD1"
M = 2.5
GAME_SCALE = 0.85
GAME_TRIS, LOD_TRIS = 14000, 6000
TEX, LOW_TEX = 2048, 1024
SPEED = 0.45
EMBER = np.array((1.0, 0.42, 0.1))

# The shell: black-brown where the Shardback is slate-violet, the light hotter.
B.PAL = H.Palette(top=(0.23, 0.16, 0.14), side=(0.095, 0.065, 0.06), belly=(0.035, 0.022, 0.02), seam=(0.025, 0.015, 0.012),
                  dark=(0.055, 0.035, 0.03), glow=tuple(EMBER), eye=(1.0, 0.66, 0.22), membrane=(0.42, 0.13, 0.03), bone=(0.78, 0.82, 0.88))
B.LEGP = H.Palette(top=(0.17, 0.115, 0.1), side=(0.08, 0.05, 0.045), belly=(0.03, 0.02, 0.018), seam=(0.022, 0.014, 0.012),
                   dark=(0.045, 0.028, 0.025), glow=B.PAL.glow, eye=B.PAL.eye, bone=B.PAL.bone)
B.CLUSTER_SIZE = {"Shard_1": 0.34, "Shard_2": 0.35, "Shard_3": 0.32, "Shard_4": 0.56, "Shard_5": 0.38, "Shard_6": 0.36}
PAL = B.PAL
ss, vn, d = C.smoothstep, C.value_noise, math.radians
_glow_flesh, _armour_plate = H.glow_flesh, K2.armour_plate


def scabbed_flesh(*args, **kwargs):
    """The glowing belly under a crust: light only in the breaks between dark scabs, not one orange sheet."""
    inner = _glow_flesh(*args, **kwargs)

    def style(s, idx, part):
        inner(s, idx, part)
        p = s.p[idx]
        gap = 1 - ss(0.0, 0.2, np.abs(vn(p, 13, 521) + 0.35 * vn(p, 37, 522)))
        s.emit[idx] = s.emit[idx] * (0.04 + 0.8 * gap)[:, None]
        s.albedo[idx] = C.lerp3(s.albedo[idx], np.array((0.05, 0.03, 0.026)), (1 - gap) * 0.85)
        s.disp[idx] = s.disp[idx] + 0.004 * (1 - gap)
    return style


def dim_plate(*args, rim_glow=0.0, **kwargs):
    """The Shardback's plates with a third of the rim light: on a body this size the full rim is a band of orange."""
    return _armour_plate(*args, rim_glow=rim_glow * 0.35, **kwargs)


# Only this process: the Shardback keeps its own flesh and plates.
H.glow_flesh, K2.armour_plate = scabbed_flesh, dim_plate


# ------------------------------------------------------------------------------------------------ the bow

TEETH = np.random.default_rng(91).uniform(0, 1, 23)


def bow_point(u, v, side):
    """u 0..1 from the left end over the keel (0.5) to the right end, v 0 at the cutting edge, 1 at the top."""
    a = 2 * u - 1
    k = abs(a)
    tooth = float(np.interp(u * 22, range(23), TEETH))
    x = 0.36 * math.copysign(k ** 0.92, a)
    # The top edge is high at the ends and dips in the middle, under the eyes; the foot runs out like a share.
    top = 0.185 + 0.2 * k ** 1.5 - 0.05 * max(0.0, (k - 0.8) / 0.2)
    low = 0.03 + 0.035 * tooth + 0.05 * k ** 2
    up = low + (top - low) * v
    fwd = 0.64 - 0.24 * k ** 1.15 + 0.085 * (1 - v) ** 1.6 - 0.035 * math.sin(math.pi * v) + 0.05 * v * k
    thick = 0.006 + 0.03 * min(1.0, 4 * v) * min(1.0, 5 * (1 - v) + 0.35) * (1 - 0.4 * k)
    return G(x, up, fwd - (thick * 2 if side < 0 else 0.0))


def bow_style(s, idx, part):
    """Plate that has ground against ice for years: dark horn, pale scour lines up the face, white at the cutting edge,
    ember in the deep breaks."""
    p, n = s.p[idx], s.n[idx]
    x, f, up = p[:, 0], -p[:, 1], p[:, 2]
    scour = vn(np.c_[x * 1.0, f * 0.15, up * 0.12] * 1.0, 85, 501)
    plate = vn(p, 9, 502)
    crack = 1 - ss(0.0, 0.032, np.abs(vn(p, 7.5, 503) + 0.2 * vn(p, 24, 504)))
    crack = crack * ss(-0.25, 0.15, vn(p, 4, 505))
    face = ss(-0.1, 0.5, -n[:, 1])
    edge = ss(0.115, 0.05, up + 0.012 * vn(p, 30, 506))
    keel = np.exp(-(x / 0.03) ** 2) * face
    col = C.lerp3(np.array((0.1, 0.07, 0.065)), np.array((0.26, 0.19, 0.165)), ss(-0.5, 0.6, plate))
    col = C.lerp3(col, np.array((0.58, 0.58, 0.62)), ss(0.15, 0.7, scour) * face * 0.6)
    col = C.lerp3(col, np.array((0.78, 0.83, 0.9)), np.clip(edge * 0.85 + keel * 0.35, 0, 1))
    col = C.lerp3(col, EMBER * 0.8, crack * (1 - edge))
    s.albedo[idx] = col
    s.emit[idx] = EMBER[None, :] * (crack * (1 - edge) * (0.35 + 0.65 * face))[:, None]
    s.disp[idx] = 0.004 * plate - 0.006 * crack + 0.0025 * scour * face
    s.rough[idx] = np.clip(0.62 - 0.15 * edge, 0, 1)
    H.family(s, idx, chitin=1.0, flow=up)


def floe_style(seed):
    """Old lake ice: layered, dark blue inside, a milky snow rind, white fracture planes, silt and something black frozen
    in. At the root the shell has crept up over it: a dark crust with ember in its cracks."""
    def style(s, idx, part):
        p, n = s.p[idx], s.n[idx]
        u = C.local_points(part, p)
        rind = ss(0.3, 0.8, np.abs(u[:, 2]) + 0.3 * vn(p, 16, seed + 3))
        layer = 0.5 + 0.5 * np.sin(u[:, 2] * 9 + 1.5 * vn(p, 7, seed + 4))
        web = 1 - ss(0.0, 0.05, np.abs(vn(p, 8, seed) + 0.25 * vn(p, 27, seed + 5)))
        silt = ss(0.15, 0.5, vn(p, 11, seed + 6))
        snow = ss(0.35, 0.8, n[:, 2] + 0.25 * vn(p, 18, seed + 7))
        col = C.lerp3(np.array((0.045, 0.12, 0.22)), np.array((0.12, 0.31, 0.43)), np.clip(0.5 * layer + 0.5 * ss(-0.4, 0.5, vn(p, 6, seed + 1)), 0, 1))
        col = C.lerp3(col, np.array((0.36, 0.48, 0.56)), rind * 0.6)
        col = C.lerp3(col, np.array((0.05, 0.07, 0.09)), silt * 0.45)
        col = C.lerp3(col, np.array((0.74, 0.83, 0.9)), np.clip(web * 0.75 + snow * 0.55, 0, 1))
        creep = ss(0.1, -0.12, u[:, 1] + 0.45 + 0.32 * vn(p, 9, seed + 8) + 0.1 * vn(p, 30, seed + 9))
        crust = C.lerp3(np.array((0.05, 0.032, 0.028)), np.array((0.15, 0.1, 0.09)), ss(-0.4, 0.5, vn(p, 22, seed + 10)))
        col = C.lerp3(col, crust, creep)
        ember = creep * (1 - ss(0.0, 0.05, np.abs(vn(p, 12, seed + 11))))
        col = C.lerp3(col, EMBER * 0.8, ember)
        s.albedo[idx] = col
        s.emit[idx] = EMBER[None, :] * (ember * 0.9)[:, None]
        s.disp[idx] = -0.005 * web * (1 - creep) + 0.004 * rind + creep * (0.012 + 0.006 * vn(p, 22, seed + 10)) - 0.006 * ember
        s.rough[idx] = np.clip(0.35 + 0.35 * np.maximum(rind, creep), 0, 1)
        H.family(s, idx, crystal=1.0, flow=p[:, 2])
    return style


def build_parts():
    b = B.build_parts()
    b.slab("Bow", lambda u, v: bow_point(u, v, 1), lambda u, v: bow_point(u, v, -1), 66, 22, chain=["Head"], style=bow_style)
    # The bow stands on four struts of horn from the head and brow: it is grown, not bolted on.
    for x0, x1, up0, up1, f1 in ((-0.1, -0.2, 0.2, 0.17, 0.45), (0.1, 0.2, 0.2, 0.17, 0.45), (-0.05, -0.07, 0.17, 0.11, 0.535), (0.05, 0.07, 0.17, 0.11, 0.535)):
        b.tube("Strut", [G(x0, up0, 0.36), G((x0 + x1) / 2, (up0 + up1) / 2 + 0.01, (0.36 + f1) / 2), G(x1, up1, f1)], [0.05, 0.04, 0.044], sides=10,
               chain=["Head"], style=H.leg(B.LEGP, 1.0, "Coxa"))
    # Teeth of broken horn raked up off the bow's top edge, longest at the ends.
    for i, u in enumerate((0.02, 0.11, 0.2, 0.29, 0.71, 0.8, 0.89, 0.98)):
        q = (bow_point(u, 0.95, 1) + bow_point(u, 0.95, -1)) / 2
        a = 2 * u - 1
        ln = 0.06 + 0.1 * abs(a) ** 2
        b.tube("BowHorn", [q - G(0, 0.02, 0), q + G(0.02 * a, ln * 0.5, -0.01), q + G(0.06 * a, ln, 0.035)], [0.024, 0.016, 0.0015], sides=8,
               chain=["Head"], style=H.hook(PAL, 1.0, glow=0.4, glow_from=0.8))
    # Two slabs of floe ice frozen onto the shoulders, tilted out, sunk into the carapace.
    import ice_kit as I
    for side, sx in B.SIDES:
        facets = I.Facets(7, 612 + (sx > 0), 0.42)

        def deform(v, facets=facets):
            flat = facets.deform(Vector((v.x, v.y, v.z * 0.01)))
            return Vector((flat.x, flat.y, math.copysign(min(1.0, abs(v.z) * 2.2), v.z)))
        tilt = (K3.gp((1.0, 0.75, 0.15), sx)).normalized()
        # Local +y runs up along the slab, its -y end is the root inside the shell.
        rise = (G(0.42 * sx, 1.0, -0.28) - tilt * G(0.42 * sx, 1.0, -0.28).dot(tilt)).normalized()
        from mathutils import Matrix
        rot = Matrix((rise.cross(tilt), rise, tilt)).transposed()
        b.ellipsoid("Floe", G(0.235 * sx, 0.385, 0.15), (0.15, 0.185, 0.05), rot, bone="Body", style=floe_style(620 + (sx > 0)), segments=(30, 12), deform=deform)
    return b


# ------------------------------------------------------------------------------------------------ animation

def strike_spec(poser):
    """The bow goes down, then up and forward through the target."""
    bt = A36.Beat()
    lg = B.legs()
    base = poser.solve(B.idle_spec(poser)[1](0.0, 0))

    def spec(t, f):
        r, c = bt.r(f), bt.coil(f)
        e = max(0.0, r)
        specs = B.body_specs(offset=Vector((0, -0.09 * r, -0.02 * c + 0.012 * e)), pitch_=d(5) * c - d(5) * e, head=d(12) * c - d(17) * e, jaws=d(14) * e)
        pose = A36.blend_poses(poser, base, poser.solve(K3.place_legs(poser, specs, lg, {k: l.foot for k, l in lg.items()})), bt.envelope(f))
        return {n: {"abs": m} for n, m in pose.items()}
    return 24, spec, False


RAM_FRAMES, RAM_IMPACT = 40, 18


def ram_spec(poser):
    """The power: a long crouch with the bow on the ice, a shudder, the throw, and the heave that lifts whatever it hit."""
    lg = B.legs()
    base = poser.solve(B.idle_spec(poser)[1](0.0, 0))

    def spec(t, f):
        frame = t * RAM_FRAMES
        coil = K2.ease(0, 11, frame) * (1 - K2.ease(13, RAM_IMPACT, frame))
        throw = K2.ease(13, RAM_IMPACT, frame) * (1 - K2.ease(27, 39, frame))
        heave = K2.ease(RAM_IMPACT, RAM_IMPACT + 4, frame) * (1 - K2.ease(25, 38, frame))
        shake = coil * math.sin(frame * 2.1) * 0.5 + math.exp(-max(0.0, frame - RAM_IMPACT) * 0.35) * math.sin(frame * 2.6) * (frame >= RAM_IMPACT)
        specs = B.body_specs(offset=Vector((0.004 * shake, 0.085 * coil - 0.12 * throw, -0.045 * coil + 0.03 * heave)), pitch_=d(7) * coil - d(9) * heave,
                             roll=d(1.5) * shake, head=d(8) * coil + d(5) * throw - d(27) * heave, jaws=d(18) * heave)
        pose = A36.blend_poses(poser, base, poser.solve(K3.place_legs(poser, specs, lg, {k: l.foot for k, l in lg.items()})),
                               K2.ease(0, 4, frame) * (1 - K2.ease(34, 40, frame)))
        return {n: {"abs": m} for n, m in pose.items()}
    return RAM_FRAMES, spec, False


GAIT = dict(cycles=2, frames_per_cycle=36, cycle_distance=0.32, duty=0.68, lift=0.05, wave=0.025, seed=23)
WALK_FRAMES, WALK_DISTANCE = GAIT["cycles"] * GAIT["frames_per_cycle"], GAIT["cycles"] * GAIT["cycle_distance"]


def walk_spec(poser):
    """The Shardback's shipped gait (round 39, alternating tripod), half as slow again and longer on its feet."""
    phases = IG.group_phases(IG.SPECIES["Shardback"]["groups"], GAIT["wave"])
    gait = IG.Gait(B.legs(), phases, GAIT["cycles"], GAIT["duty"], GAIT["lift"], WALK_DISTANCE, GAIT["seed"], {1: -0.01, 3: 0.02})
    IG.poser_holder["poser"] = poser
    return WALK_FRAMES, IG.shardback_walk(B, GAIT, gait), True


CLIPS = dict(B.CLIPS)
CLIPS["Walk"] = walk_spec
CLIPS["Strike"] = strike_spec
CLIPS["Ram"] = ram_spec


def previews(arm, mesh, actions, lod, out):
    C.preview_world()
    C.light_rig(scale=1.2 * M)
    C.ground()
    lod[0].hide_render = lod[1].hide_render = True
    target = Vector((0, -0.08, 0.3)) * M

    def shot(cam, clip, frame, name, w=1280, h=720, samples=48):
        C.set_action(arm, actions[clip], frame)
        return C.render(cam, os.path.join(out, f"floebreaker_{name}.png"), w, h, samples=samples)
    close, side, front, back = (C.closeup_camera(target, 2.9 * M, azimuth=a, elevation=e, lens=55) for a, e in ((-38, 24), (-90, 8), (-10, 14), (-155, 40)))
    paths = [shot(close, "Idle", 15, "close"), shot(side, "Walk", 4, "side"), shot(front, "Idle", 20, "front"), shot(back, "Walk", 10, "back"),
             shot(close, "Ram", RAM_IMPACT + 4, "ram"), shot(close, "Death", 40, "dead")]
    C.contact_sheet(paths, os.path.join(out, "sheet_floebreaker.png"), 2, 800)
    for clip, frames, cam in (("Walk", range(0, 72, 9), side), ("Strike", (0, 3, 5, 7, 9, 10, 12, 16), side), ("Ram", (0, 6, 12, 15, 18, 22, 28, 36), side),
                              ("Death", (0, 4, 10, 16, 20, 25, 30, 40), close)):
        cells = [shot(cam, clip, f, f"_{clip}_{f}", 640, 360, 20) for f in frames]
        C.contact_sheet(cells, os.path.join(out, f"floebreaker_{clip.lower()}_strip.png"), 4, 480)
        for c in cells:
            os.remove(c)


def main():
    C.reset_scene()
    B.drop_specks_after_bake()
    uvlayout.SPARSE_FIX = True
    builder = build_parts()
    B.separate_cluster_fuse(builder)
    B.cluster_weights()
    C.reset_scene()
    asset = C.build_mesh_asset(NAME, builder, voxel=0.0031, target_tris=GAME_TRIS, tex_size=TEX, ao_distance=0.08, extrusion=0.012, ray=0.04,
                               emission_strength=2.5, extra=H.weathering(1.0, markings=PAL.dark, marking_amount=0.4, dust=0.3, seed=71), specular=0.35,
                               mirror=False, symmetric=False, k=1.0, families=("chitin", "crystal", "membrane"), low_size=LOW_TEX)
    bone_list = B.bones()
    arm = C.build_armature(NAME + "_Rig", bone_list)
    rigid = B.RIGID | {"Bow", "Strut", "BowHorn", "Floe"}
    C.skin(asset.low, arm, builder, rigid=rigid, blend=2)
    poser = K3.ClipPoser(arm, B.SHARD_NAMES, B.CLIP_SCALES)
    actions = K3.key_clips(poser, CLIPS)
    lod = K3.build_lod(NAME, LOD_NAME, asset, builder, bone_list, CLIPS, poser, actions, LOD_TRIS, B.LOD_DROP, B.LOD_AIMS, rigid=rigid,
                       scale_bones=B.SHARD_NAMES, clip_scales=B.CLIP_SCALES)
    frames = {n: CLIPS[n](poser)[0] for n in CLIPS}
    K2.scale_rig(arm, [asset.low], actions.values(), M)
    K2.scale_rig(lod[0], [lod[1]], lod[2].values(), M)
    arm.animation_data.action = actions["Idle"]
    K2.export_rig(os.path.join(C.EXPORTS, NAME, NAME + ".fbx"), arm, asset.low, actions)
    K2.export_rig(os.path.join(C.EXPORTS, NAME, LOD_NAME + ".fbx"), lod[0], lod[1], lod[2])
    walk = WALK_DISTANCE * M
    C.write_report(NAME, {
        "asset": NAME, "base_species": "Shardback", "game_tris": asset.low_tris, "source_tris": asset.high_tris, "bones": len(arm.data.bones),
        "texture_size": TEX, "low_texture_size": LOW_TEX, "maps": ["Albedo", "Normal", "Emission", "Mask"], "uv": asset.uv_stats,
        "detail": asset.details, "actions": frames, "unity_scale": GAME_SCALE, "model_scale": M, "scale_keyed_bones": list(B.SHARD_NAMES), "shard_bones_in_shed_order": list(B.SHARD_NAMES),
        "strike_impact_frame": 10, "ram_impact_frame": RAM_IMPACT, "shatter_burst_frames": B.shatter_frames(),
        "walk_distance_per_loop": round(walk, 3), "unity_rate_wanted": round(SPEED / (walk * GAME_SCALE) * WALK_FRAMES / 30, 2),
        "lod1": {"fbx": LOD_NAME + ".fbx", "tris": C.tri_count(lod[1]), "bones": len(lod[0].data.bones)}})
    C.save_blend(NAME)
    if not C.cli_args().get("norender"):
        previews(arm, asset.low, actions, lod, C.preview_dir())
    if not C.cli_args().get("nodetail"):
        import floebreaker_detail
        floebreaker_detail.run(norender=bool(C.cli_args().get("norender")))


if __name__ == "__main__":
    main()
