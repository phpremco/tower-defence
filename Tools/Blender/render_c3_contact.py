"""Round C3-F8a review renders: every landmark of C3 levels 1 to 10 on its level's ground from the play camera (720
lines, orthographic, 44 degrees), beside a gun, a gate, creatures and that level's decor; a close-up, a thumbnail and
the Ashen Reach landmarks under the same light for scale and style. Reads exports only.

Run: blender -b --factory-startup --python Tools/Blender/render_c3_contact.py -- --preview <dir> [--only 1,3] [--creatures] [--bosses] [--spans] [--noalt] [--ash]
"""

import glob
import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import common as C  # noqa: E402
import env_kit as E  # noqa: E402

PX = C.GAME_PIXELS_PER_UNIT
NORTH = os.path.join(C.EXPORTS, "Env", "NorthernCrown")
ASH = os.path.join(C.EXPORTS, "Env", "AshenReach")

# landmark, ground, tile, road, road tile, decor
LEVELS = {
    1: ("FrozenFall", "SnowField", 8, "RoadFrost", 4, ("Decor_RimeFlag", "Decor_FloePlate", "Decor_DriftHorn")),
    2: ("SnowRibs", "GullySnow", 8, "RoadGully", 4, ("Decor_SlateFin", "Decor_DriftHorn", "Flora_HoarThorn")),
    3: ("GlassSpire", "FloeIce", 4, "RoadIce", 3, ("Decor_FloePlate", "Decor_IceShard", "Decor_FrozenCrystal")),
    4: ("WindArch", "Sastrugi", 8, "RoadFrost", 4, ("Decor_RimeFlag", "Decor_DriftHorn", "Flora_FrostFern")),
    5: ("TwinFang", "SlateBed", 3, "RoadScree", 4, ("Decor_SlateFin", "Decor_RimeBoulder", "Flora_HoarThorn")),
    6: ("CairnKings", "CairnTundra", 8, "RoadFrost", 4, ("Decor_CairnStone", "Decor_RimeBoulder", "Flora_HoarThorn")),
    7: ("SeracMaw", "BlueIce", 8, "RoadGully", 4, ("Decor_BlueSerac", "Decor_FloePlate", "Decor_IceShard")),
    8: ("Loom", "ThreadSnow", 8, "RoadPeat", 4, ("Flora_ThreadSpindle", "Flora_HoarThorn", "Decor_DriftHorn")),
    9: ("VeinPit", "VeinRock", 8, "RoadShale", 4, ("Decor_VeinCrystal", "Decor_SlateFin", "Decor_VeinCrystal")),
    10: ("RelayMast", "StormSnow", 8, "RoadPlate", 3, ("Decor_RelayScrap", "Decor_DriftHorn", "Decor_RimeFlag")),
}


# The second ground layer (LookSpec.AltLayer), its tile and the share of the field it covers (MossCoverage).
ALTS = {
    1: ("Sastrugi", 8, 0.2), 2: ("SlateBed", 3, 0.3), 3: ("ClearIce", 4, 0.3), 4: ("ClearIce", 4, 0.25), 5: ("GullySnow", 8, 0.35),
    6: ("SlateBed", 3, 0.2), 7: ("ClearIce", 4, 0.3), 8: ("SlateBed", 3, 0.2), 9: ("SlateBed", 3, 0.35), 10: ("Sastrugi", 8, 0.2),
}

# key colour, energy, height of the sun (degrees from overhead), softness; sky colour. A stand-in for each VisualTheme.
LIGHTS = {
    1: ((1.0, 0.86, 0.66), 2.9, 58, 2, (0.2, 0.26, 0.38)),
    2: ((0.86, 0.92, 1.0), 2.3, 46, 4, (0.13, 0.16, 0.23)),
    3: ((1.0, 0.95, 0.88), 2.6, 42, 4, (0.16, 0.18, 0.24)),
    4: ((0.95, 1.0, 1.0), 1.4, 30, 40, (0.32, 0.345, 0.36)),
    5: ((1.0, 0.9, 0.84), 2.6, 44, 4, (0.15, 0.15, 0.2)),
    6: ((1.0, 0.9, 0.74), 2.5, 52, 3, (0.15, 0.17, 0.2)),
    7: ((0.8, 0.92, 1.0), 2.5, 40, 4, (0.1, 0.17, 0.28)),
    8: ((0.94, 0.86, 1.0), 2.0, 40, 12, (0.17, 0.14, 0.2)),
    9: ((0.85, 0.85, 1.0), 1.7, 42, 5, (0.09, 0.08, 0.14)),
    10: ((1.0, 0.96, 0.9), 1.3, 28, 45, (0.3, 0.3, 0.3)),
}


def level_light(n):
    """The level's own sun and sky over the shared light rig."""
    colour, energy, tilt, soft, sky = LIGHTS[n]
    C.preview_world(sky)
    key = C.game_lights(key_energy=energy)[0]
    key.data.color = colour
    key.data.angle = math.radians(soft)
    key.rotation_euler = (math.radians(tilt), 0, math.radians(-30))


def textures(folder, prefix):
    return {k: os.path.join(folder, f"{prefix}_{k.capitalize()}.png") for k in ("albedo", "normal", "emission", "mask")}


def tiled(name, width, depth, tile, z, x=0.0, y=0.0):
    folder = os.path.join(NORTH, "Tiling", "North_" + name)
    alb = glob.glob(os.path.join(folder, "*_Albedo.png"))[0]
    prefix = os.path.basename(alb)[:-len("_Albedo.png")]
    mat = C.new_material(name + "_Tiled")
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    tex = C._image_node(nt, alb)
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    nrm = C._image_node(nt, os.path.join(folder, prefix + "_Normal.png"), non_color=True)
    nmap = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(nrm.outputs["Color"], nmap.inputs["Color"])
    nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])
    bsdf.inputs["Roughness"].default_value = 0.8
    bpy.ops.mesh.primitive_plane_add(size=1, location=(x, y, z))
    o = bpy.context.active_object
    o.name = "Tiled_" + name
    o.scale = (width, depth, 1)
    for d in o.data.uv_layers.active.data:
        d.uv = (d.uv[0] * width / tile, d.uv[1] * depth / tile)
    o.data.materials.append(mat)
    return o


def alt_layer(n):
    """The level's second ground layer in soft patches over the first, a stand-in for the terrain painter's mask."""
    name, tile, share = ALTS[n]
    o = tiled(name, 60, 48, tile, 0.004)
    nt = o.data.materials[0].node_tree
    bsdf, out = nt.nodes.get("Principled BSDF"), next(x for x in nt.nodes if x.type == "OUTPUT_MATERIAL")
    pos, noise, ramp = nt.nodes.new("ShaderNodeNewGeometry"), nt.nodes.new("ShaderNodeTexNoise"), nt.nodes.new("ShaderNodeMapRange")
    noise.inputs["Scale"].default_value, noise.inputs["Detail"].default_value = 0.22, 5.0
    # The noise is bell-shaped round 0.5: this threshold leaves about `share` of the field.
    edge = 0.5 + 0.2 * (0.5 - share)
    ramp.inputs["From Min"].default_value, ramp.inputs["From Max"].default_value = edge - 0.025, edge + 0.035
    clear, mix = nt.nodes.new("ShaderNodeBsdfTransparent"), nt.nodes.new("ShaderNodeMixShader")
    nt.links.new(pos.outputs["Position"], noise.inputs["Vector"])
    nt.links.new(noise.outputs[0], ramp.inputs["Value"])
    nt.links.new(ramp.outputs[0], mix.inputs[0])
    nt.links.new(clear.outputs[0], mix.inputs[1])
    nt.links.new(bsdf.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], out.inputs["Surface"])


def vein_run(start, pit, rim=2.1, join=None, seed=0):
    """Lays one vein line: a tip at `start`, lengths A and B in turn, the last one at the pit's rim. Returns {piece: [(x, y, yaw,
    stretch)]}. The same sum stands in IMPORT.md for the engine."""
    d = Vector(pit) - Vector(start)
    run = d.length - rim
    n = max(1, round(run / 2.0))
    d.normalize()
    out = {}
    for i in range(n):
        piece = "Vein_Tip" if i == 0 else "Vein_Join" if i == join else ("Vein_Line_A", "Vein_Line_B")[(i + seed) % 2]
        at = Vector(start) + d * run * (i + 0.5) / n
        out.setdefault(piece, []).append((at.x, at.y, math.degrees(math.atan2(d.y, d.x)), run / n / 2.0))
    return out


def vein_rays(starts, pit):
    spots = {}
    for k, (x, y, join) in enumerate(starts):
        for piece, rows in vein_run((x, y), pit, join=join, seed=k).items():
            spots.setdefault(piece, []).extend(rows)
    for piece, rows in spots.items():
        place(os.path.join(NORTH, "North_" + piece), "North_" + piece, rows, emission=2.2)


def emission(name):
    """The glow of a ground layer that has one (the engine adds the layer's Emission map)."""
    path = os.path.join(NORTH, "Tiling", "North_" + name, f"North_{name}_Emission.png")
    if os.path.exists(path):
        mat = bpy.data.objects["Tiled_" + name].data.materials[0]
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        tex = C._image_node(mat.node_tree, path)
        mat.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Emission Color"])
        bsdf.inputs["Emission Strength"].default_value = 1.6


def place(folder, asset, spots, emission=2.5, prefix=None):
    objs = E.import_fbx(os.path.join(folder, asset + ".fbx"))
    meshes = [o for o in objs if o.type == "MESH"]
    mat = C.game_material(asset + "_Mat", textures(folder, prefix or asset), emission, 0.4, ())
    for (x, y, yaw, scale) in spots:
        for src in meshes:
            o = src.copy()
            bpy.context.scene.collection.objects.link(o)
            o.data = src.data.copy()
            o.data.materials.clear()
            o.data.materials.append(mat)
            o.parent = None
            o.matrix_world = (__import__("mathutils").Matrix.Translation((x, y, 0))
                              @ __import__("mathutils").Matrix.Rotation(math.radians(yaw), 4, "Z")
                              @ __import__("mathutils").Matrix.Scale(scale, 4) @ src.matrix_world)
    for o in objs:
        bpy.data.objects.remove(o)


def creature(name, clip, frame, x, y, yaw, scale, skin=None, parts=("Face", "Claws"), emission=3.0):
    folder = os.path.join(C.EXPORTS, name)
    before = set(bpy.data.actions)
    objs = E.import_fbx(os.path.join(folder, name + ".fbx"))
    arm = next(o for o in objs if o.type == "ARMATURE")
    new = [a for a in bpy.data.actions if a not in before]
    act = next(a for a in new if a.name.split("|")[-1].split(".")[0] == clip
               or (clip == "Walk" and a.name.split("|")[-1].split(".")[0] == "Run"))
    for o in objs:
        if o.type != "MESH":
            continue
        part = next((p for p in parts if o.name.split(".")[0].endswith("_" + p)), None)
        src = folder
        prefix = name + (f"_{part}" if part else "")
        if skin:
            src = os.path.join(folder, "Skins", skin)
            prefix = f"{name}_{skin}" + (f"_{part}" if part else "")
        mat = C.game_material(prefix + "_Mat", textures(src, prefix), emission, 0.3, ())
        o.data.materials.clear()
        o.data.materials.append(mat)
    arm.animation_data_create()
    track = arm.animation_data.nla_tracks.new()
    start = 100 - frame
    strip = track.strips.new(act.name, int(start), act)
    strip.extrapolation = "HOLD"
    arm.animation_data.action = None
    holder = C.link(bpy.data.objects.new("Holder", None))
    arm.parent = holder
    holder.location, holder.rotation_euler, holder.scale = (x, y, 0), (0, 0, math.radians(yaw)), (scale,) * 3
    return holder


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    C.reset_scene()
    bpy.context.scene.frame_set(100)


def shot(path, target, width_units, w, h, samples=40):
    bpy.context.scene.frame_set(100)
    cam = C.game_camera(Vector(target), width_units)
    out = C.render(cam, path, w, h, samples=samples)
    bpy.data.objects.remove(cam)
    return out


def level(n, out):
    name, ground, tile, road, road_tile, decor = LEVELS[n]
    clear()
    level_light(n)
    tiled(ground, 60, 48, tile, 0.0)
    tiled(road, 60, 3, road_tile, 0.01, y=-4.0)
    if not C.cli_args().get("noalt"):
        alt_layer(n)
    emission(ground)
    if n == 9:
        vein_rays(((-11.5, -2.4, 2), (-6.2, -2.4, None), (6.4, -2.4, None), (12.5, -2.4, 3), (-12.5, 3.2, 2), (-8.0, 7.0, None), (3.0, 9.0, None),
                   (10.5, 6.2, 2), (14.5, 1.6, 4)), (0, 0.4))
    place(os.path.join(NORTH, "North_Landmark_" + name), "North_Landmark_" + name, [(0, 0.4, 0, 1.0)])
    rng = np.random.default_rng(n)
    spots = [(-7.6, 1.6), (-5.6, -1.9), (-6.4, 4.4), (5.2, 3.8), (7.9, 1.8), (9.2, 3.9), (-10.0, -0.6), (4.9, -1.9), (10.2, -0.9)]
    for k, asset in enumerate(decor):
        asset = "North_" + asset
        place(os.path.join(NORTH, asset), asset, [(x, y, rng.uniform(-40, 40), rng.uniform(1.0, 1.35)) for x, y in spots[k::3]])
    place(os.path.join(C.EXPORTS, "Tower_Gun"), "Tower_Gun_T2", [(-4.0, -1.9, 0, 1.0), (7.0, -1.9, 0, 1.0)], prefix="Tower_Gun")
    if n == 5:
        for k in range(14):
            creature("Shiverling", "Walk", (k * 11) % 42, -7.4 + 0.92 * k + rng.uniform(-0.2, 0.2), -4.0 + rng.uniform(-0.95, 0.95), 90, 0.63)
    elif n == 2:
        creature("Siftjaw", "Walk", 6, -2.0, -4.0, 90, 1.05, "Winter")
        creature("Siftjaw", "Walk", 16, 2.4, -3.7, 90, 1.05, "Winter")
    elif n in (6, 8):
        pack(-1.0 if n == 6 else 0.6, -4.0, 90)
        if n == 8:
            creature("Hoarweaver", "Walk", 20, -4.6, -3.6, 90, 1.0)
    else:
        for k, (who, s) in enumerate((("Skitter", 0.63), ("Skitter", 0.63), ("Prowler", 0.8), ("Cragback", 0.9))):
            creature(who, "Walk", 5 * k, -3.4 + 2.0 * k, -4.0 + 0.4 * (-1) ** k, 90, s)
    units = 1280 / PX
    game = shot(os.path.join(out, f"c3_{n}_game.png"), (0.6, -0.6, 0.6), units, 1280, 720)
    close = shot(os.path.join(out, f"c3_{n}_close.png"), (0, 0.2, 1.5), 9.0, 1280, 720)
    return game, close


def pack(x, y, yaw):
    """A Hoarweaver in the middle of the Prowlers and Skitters it mends."""
    creature("Hoarweaver", "Walk", 4, x, y, yaw, 1.0)
    for k, (who, dx, dy, size) in enumerate((("Prowler", 1.75, 0.6, 0.8), ("Prowler", 1.5, -0.75, 0.8), ("Prowler", -1.6, 0.5, 0.8),
                                             ("Skitter", -1.5, -0.7, 0.63), ("Skitter", 3.0, 0.0, 0.63))):
        creature(who, "Walk", 5 * k, x + dx, y + dy, yaw, size)


BOSSES = (("Floebreaker", 0.85, 6, "Ram", 22), ("HoarMatron", 0.85, 8, "Weave", 18))


def bosses(out):
    """Weaver and both level bosses on their level's ground and on the brightest snow, at play size and 2.2x."""
    for name, size, n, power, frame in BOSSES:
        for ground, tile, tag, light in ((LEVELS[n][1], 8, "home", n), ("SnowField", 8, "snow", 1)):
            clear()
            level_light(light)
            tiled(ground, 60, 48, tile, 0.0)
            tiled(LEVELS[light][3], 60, 3.4, 4, 0.01, y=-0.6)
            emission(ground)
            place(os.path.join(C.EXPORTS, "Tower_Gun"), "Tower_Gun_T2", [(-4.6, 1.9, 0, 1.0), (5.0, 1.9, 0, 1.0)], prefix="Tower_Gun")
            creature(name, "Walk", 4, -3.6, -0.6, 62, size)
            creature(name, power, frame, 3.4, -0.6, 30, size)
            for k, (who, x, y, s) in enumerate((("Prowler", -0.6, -0.1, 0.8), ("Prowler", -0.2, -1.2, 0.8), ("Skitter", 0.5, -0.4, 0.63), ("Shardback", 7.2, -0.6, 0.8),
                                                ("Hoarweaver", -7.2, -0.6, 1.0))):
                creature(who, "Walk", 5 * k, x, y, 75, s)
            shot(os.path.join(out, f"boss_{name}_{tag}.png"), (0, 0.2, 0.4), 1280 / PX, 1280, 720)
            if tag == "home":
                shot(os.path.join(out, f"boss_{name}_zoom.png"), (0, -0.2, 0.6), 1280 / PX / 1.7, 1280, 720)


def packs(out):
    """Does the weaver read as the one to shoot first? The pack at 2.2x play size, on level 8's road and on bare snow."""
    for tag, ground, light in (("pack", "ThreadSnow", 8), ("pack_snow", "SnowField", 1)):
        clear()
        level_light(light)
        tiled(ground, 60, 48, 8, 0.0)
        if tag == "pack":
            tiled(LEVELS[light][3], 60, 3.4, 4, 0.01)
        pack(0.0, 0.0, 70)
        shot(os.path.join(out, tag + ".png"), (0.6, 0.0, 0.4), 1280 / PX / 2.2, 1280, 720)


def spans(out):
    """Level 7's crossing: the road over the crevasse on Causeway_Span and Causeway_Head, laid as CausewayBuilder does it."""
    clear()
    level_light(7)
    gap = 4.0
    for sx in (-1, 1):
        o = tiled("BlueIce", 24, 48, 8, 0.0, x=sx * (gap + 12))
        o.name = "Bank"
        wall = tiled("BlueIce", 48, 4, 8, -2.0, x=sx * gap)
        wall.rotation_euler = (math.radians(90), 0, math.radians(90))
        tiled("RoadGully", 24, 2.4, 4, 0.08, x=sx * (gap + 12))
    deep = bpy.data.objects["Bank"].data.materials[0].copy()
    deep.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value = (0.004, 0.012, 0.035, 1)
    for link in list(deep.node_tree.links):
        if link.to_socket.name == "Base Color":
            deep.node_tree.links.remove(link)
    bpy.ops.mesh.primitive_plane_add(size=60, location=(0, 0, -3.2))
    bpy.context.active_object.data.materials.append(deep)
    tiled("RoadGully", 2 * gap, 2.4, 4, 0.08)  # CausewayBuilder sinks the deck 0.07 under the road
    folder = os.path.join(NORTH, "North_Causeway_Span")
    place(folder, "North_Causeway_Span", [(x, 0, 0, 1.0) for x in (-3, -1, 1, 3)])
    place(os.path.join(NORTH, "North_Causeway_Head"), "North_Causeway_Head", [(-gap, 0, 0, 1.0), (gap, 0, 180, 1.0)])
    place(os.path.join(NORTH, "North_Landmark_SeracMaw"), "North_Landmark_SeracMaw", [(-8.6, 5.0, 0, 1.0)])
    place(os.path.join(NORTH, "North_Decor_BlueSerac"), "North_Decor_BlueSerac", [(6.4, 3.6, 20, 1.3), (8.8, -3.4, 70, 1.1), (-7.4, -3.2, -30, 1.2)])
    place(os.path.join(C.EXPORTS, "Tower_Gun"), "Tower_Gun_T2", [(-6.0, 2.2, 0, 1.0), (6.0, -2.2, 0, 1.0)], prefix="Tower_Gun")
    for k, (who, s) in enumerate((("Skitter", 0.63), ("Prowler", 0.8), ("Cragback", 0.9))):
        creature(who, "Walk", 5 * k, -3.0 + 2.6 * k, 0.2 * (-1) ** k, 90, s)
    shot(os.path.join(out, "span_game.png"), (0, 0, 0), 1280 / PX, 1280, 720)
    shot(os.path.join(out, "span_close.png"), (0.6, 0, -0.2), 11.0, 1280, 720)


def ash(out, names=("GlassMonolith", "DuneRibs", "PumiceArch", "ObsidianSpire", "KilnStacks")):
    """The Ashen Reach landmarks in one row with the five new ones, same light, same scale."""
    clear()
    C.preview_world((0.16, 0.18, 0.24))
    C.game_lights(key_energy=2.6)
    C.ground(color=(0.2, 0.22, 0.27))
    for i, (n, v) in enumerate(sorted(LEVELS.items())):
        asset = "North_Landmark_" + v[0]
        place(os.path.join(NORTH, asset), asset, [(-13 + 6.5 * i, -4.2, 0, 1.0)])
    for i, a in enumerate(names):
        asset = "Ash_Landmark_" + a
        place(os.path.join(ASH, asset), asset, [(-13 + 6.5 * i, 4.6, 0, 1.0)])
    return shot(os.path.join(out, "c3_scale_row.png"), (0, 0, 1.0), 33.0, 1600, 900)


def creatures(out):
    """The Shiverling beside the Skitter and the Prowler: on snow, on slate with a pack, close, and the winter Siftjaw."""
    paths = []

    def stage(ground, tile):
        clear()
        C.preview_world((0.16, 0.18, 0.24))
        C.game_lights(key_energy=2.6)
        tiled(ground, 50, 40, tile, 0.0)
    rng = np.random.default_rng(3)
    stage("SnowField", 8)
    for k in range(14):
        creature("Shiverling", "Walk", (k * 11) % 42, -4.6 + 0.62 * (k % 7) + rng.uniform(-0.12, 0.12), 1.0 - 0.8 * (k // 7), rng.uniform(-14, 14), 0.63)
    for k in range(7):
        creature("Skitter", "Walk", (k * 11) % 42, 1.0 + 0.65 * k, 0.6 + 0.35 * (-1) ** k, rng.uniform(-14, 14), 0.63)
    creature("Prowler", "Walk", 5, -2.0, -2.4, 0, 0.8)
    creature("Siftjaw", "Walk", 5, 1.0, -2.6, 0, 1.05, "Winter")
    creature("Siftjaw", "Walk", 12, 4.0, -2.6, 0, 1.05)
    paths.append(shot(os.path.join(out, "cr_play.png"), (0.2, -0.6, 0.2), 1280 / PX, 1280, 720))
    paths.append(shot(os.path.join(out, "cr_zoom.png"), (0.2, -0.6, 0.2), 1280 / PX / 2.2, 1280, 720))
    stage("SnowField", 8)
    creature("Shiverling", "Walk", 4, -0.95, 0, 12, 1.0)
    creature("Skitter", "Walk", 4, 0.0, 0, 12, 1.0)
    creature("Prowler", "Walk", 4, 1.1, 0, 12, 1.0)
    cam = C.closeup_camera(Vector((0, 0, 0.2)), 4.2, azimuth=-20, elevation=30, lens=55)
    bpy.context.scene.frame_set(100)
    paths.append(C.render(cam, os.path.join(out, "cr_side_by_side.png"), 1280, 720))
    return paths


def main():
    out = C.preview_dir()
    if C.cli_args().get("creatures"):
        creatures(out)
        return
    if C.cli_args().get("bosses"):
        bosses(out)
        packs(out)
        return
    if C.cli_args().get("spans"):
        spans(out)
        return
    only = C.cli_args().get("only")
    pick = [int(x) for x in only.split(",")] if only else sorted(LEVELS)
    for n in pick:
        level(n, out)
    if C.cli_args().get("ash"):
        ash(out)


if __name__ == "__main__":
    main()
