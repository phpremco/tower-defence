"""S5 ground variants, second batch: the looks of Crystal Plains 13-20 that had no ground layer of their own
(S5_look_variety.md table, "ground variant"). Same round-8 format as build_env_materials_s5.py
(env_kit.write_set: <Set>_Albedo/_Normal/_Mask/_Emission.png, 1024 + Low/ 512, tile = 3 world units).

- Mesa (13, Longshot Mesa): wind-scoured rose sandstone in thin overlapping sheets, pale sand in the lows, no glow.
- Hollow (14, Hollow Strata): dark teal cave floor, damp and worn smooth, round pores with violet light in them.
- Lichen (15, Lichen Terraces): grey-green flags under ringed lichen crusts, a few rims lit gold.
- Verdigris (16, Corroded Basin): pale blue-green crust in curled, cracked plates, cyan in the deepest cracks.
- Ember (17 Ember Shelf, 18 Molten Stair under a red tint): black ash crust, grey ash drifts, orange in fine cracks.
- Drillpan (20, Drillhead Prime): near-black compacted regolith, sharp gravel, hairline cracks with a trace of orange.

Level 19 (Kestrel Drop) keeps the base Ground set under its plum tint; 11 has Basalt, 12 North_Snow.

Run: blender --background --factory-startup --python Tools/Blender/build_env_materials_s5b.py -- [--only Mesa]
     [--norender] [--size 1024]
"""

import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import common as C  # noqa: E402
import env_kit as E  # noqa: E402
from env_kit import bn, ss, mix, rgb  # noqa: E402

NAMES = ("Mesa", "Hollow", "Lichen", "Verdigris", "Ember", "Drillpan")
E.TILE_WORLD.update({n: 3.0 for n in NAMES})

VIOLET = np.array((0.65, 0.42, 1.0))
GOLD = np.array((1.0, 0.78, 0.29))
CYAN = np.array((0.21, 0.88, 0.82))
ORANGE = np.array((1.0, 0.48, 0.12))
OUT = os.path.join(C.REPO, "ArtSource", "Previews", "S5", "Ground")


def mesa(n):
    d1, e, val, _ = E.voronoi(n, 4, 131, jitter=0.95, warp=0.5, stretch=(1, 3))
    step = 1 - ss(0.0, 0.05, e)
    lip = (1 - ss(0.04, 0.22, e)) * (1 - step)
    ripple = np.sin((bn(n, 2, 5, 132) * 3.0 + E.coords(n)[1] * 60.0) * 2 * np.pi) * 0.5 + 0.5
    sand = ss(0.1, 0.55, bn(n, 2, 6, 133)) * (1 - 0.7 * lip)
    grit, gv = E.grains(n, 240, 134, 0.45, radius=0.36)
    pebble, pv = E.grains(n, 46, 135, 0.22, radius=0.34)
    h = (0.022 * (val - 0.5) + 0.006 * lip - 0.012 * step + 0.0016 * ripple * (1 - sand) + 0.003 * bn(n, 4, 12, 136)
         - 0.004 * sand + 0.003 * grit + 0.009 * pebble)
    tone = 0.88 + 0.3 * (val - 0.5) + 0.07 * bn(n, 3, 9, 137)
    col = rgb((0.36, 0.235, 0.24), n) * tone[..., None]
    col = mix(col, rgb((0.3, 0.2, 0.25), n), 0.5 * ss(0.4, 0.9, ripple) * (1 - sand))
    col = mix(col, rgb((0.52, 0.38, 0.36), n), 0.65 * sand)
    col = mix(col, rgb((0.6, 0.47, 0.44), n), 0.6 * lip)
    col = mix(col, rgb((0.11, 0.06, 0.1), n), step * 0.9)
    col = mix(col, rgb((0.5, 0.4, 0.4), n) * (0.75 + 0.5 * ((gv * 17) % 1))[..., None], np.clip(grit * 1.3, 0, 1) * 0.7)
    col = mix(col, rgb((0.27, 0.17, 0.2), n) * (0.8 + 0.5 * ((pv * 13) % 1))[..., None], np.clip(pebble * 1.6, 0, 1))
    smooth = np.clip(0.1 + 0.08 * (1 - sand) - 0.06 * step, 0.03, 1)
    ao = E.cavity_ao(h, 6, 0.008)
    return dict(albedo=col, height=h, smooth=smooth, dust=np.clip(sand, 0, 1), ao=ao, emission=None)


def hollow(n):
    d1, e, val, _ = E.voronoi(n, 3, 141, jitter=0.9, warp=0.6)
    swell = ss(0.0, 0.35, e)
    pd, pe, pv, _ = E.voronoi(n, 11, 142, jitter=0.85, warp=0.2)
    pore = (1 - ss(0.1, 0.19, pd)) * (pv > 0.8)
    rim = (1 - ss(0.17, 0.27, pd)) * (pv > 0.8) * (1 - pore)
    film = ss(-0.1, 0.5, bn(n, 2, 6, 143))
    drip = (1 - ss(0.0, 0.02, np.abs(bn(n, 3, 9, 144)))) * (bn(n, 1, 3, 145) > 0.1)
    h = (0.014 * swell + 0.006 * (val - 0.5) - 0.024 * pore + 0.006 * rim - 0.004 * drip + 0.002 * bn(n, 20, 80, 146)
         + 0.003 * bn(n, 4, 12, 147))
    tone = 0.85 + 0.3 * (val - 0.5) + 0.08 * bn(n, 3, 9, 148)
    col = rgb((0.055, 0.13, 0.14), n) * tone[..., None]
    col = mix(col, rgb((0.07, 0.2, 0.17), n), 0.6 * film)
    col = mix(col, rgb((0.16, 0.24, 0.27), n), 0.55 * rim)
    col = mix(col, rgb((0.02, 0.035, 0.05), n), np.clip(pore + drip * 0.7, 0, 1) * 0.92)
    lit = pore * ss(0.0, 0.6, 1 - pd / 0.19) * (0.4 + 0.6 * ss(-0.2, 0.4, bn(n, 2, 5, 149)))
    col = mix(col, rgb(VIOLET * 0.55, n), lit * 0.8)
    emission = rgb(VIOLET, n) * (lit * 0.9)[..., None]
    smooth = np.clip(0.3 + 0.25 * film * swell - 0.2 * pore, 0.03, 1)
    ao = E.cavity_ao(h, 6, 0.01)
    return dict(albedo=col, height=h, smooth=smooth, dust=np.clip(lit + rim * 0.3, 0, 1), ao=ao, emission=emission)


def lichen(n):
    d1, e, val, _ = E.voronoi(n, 4, 151, jitter=0.7, warp=0.2)
    joint = 1 - ss(0.0, 0.035, e)
    ld, le, lv, _ = E.voronoi(n, 7, 152, jitter=0.9, warp=0.35)
    grown = lv > 0.42
    patch = (1 - ss(0.2, 0.3, ld)) * grown
    rings = (0.5 + 0.5 * np.sin(ld * 150.0 + lv * 20.0)) * patch
    edge = (1 - ss(0.0, 0.05, np.abs(ld - 0.27))) * grown
    frill = bn(n, 30, 120, 153)
    grit, gv = E.grains(n, 200, 154, 0.45, radius=0.36)
    grit = grit * (1 - patch)
    h = (0.014 * (val - 0.5) - 0.016 * joint * (1 - patch) + 0.007 * patch + 0.003 * rings + 0.004 * edge
         + 0.0015 * frill * patch + 0.003 * grit + 0.003 * bn(n, 4, 12, 155))
    tone = 0.86 + 0.3 * (val - 0.5) + 0.07 * bn(n, 3, 9, 156)
    col = rgb((0.22, 0.25, 0.21), n) * tone[..., None]
    col = mix(col, rgb((0.04, 0.05, 0.04), n), joint * (1 - patch) * 0.9)
    crust = mix(rgb((0.3, 0.36, 0.17), n), rgb((0.5, 0.5, 0.22), n), rings) * (0.85 + 0.3 * lv)[..., None]
    col = mix(col, crust, patch * 0.92)
    col = mix(col, rgb((0.66, 0.6, 0.3), n), edge * 0.7)
    col = mix(col, rgb((0.33, 0.35, 0.3), n) * (0.8 + 0.4 * ((gv * 17) % 1))[..., None], np.clip(grit * 1.4, 0, 1))
    lit = edge * (lv > 0.8) * ss(-0.2, 0.3, bn(n, 2, 5, 157))
    col = mix(col, rgb(GOLD * 0.7, n), lit * 0.8)
    emission = rgb(GOLD, n) * (lit * 0.8)[..., None]
    smooth = np.clip(0.12 + 0.05 * (1 - patch) - 0.08 * joint + 0.2 * lit, 0.03, 1)
    ao = E.cavity_ao(h, 6, 0.008)
    return dict(albedo=col, height=h, smooth=smooth, dust=np.clip(patch * 0.6 + lit, 0, 1), ao=ao, emission=emission)


def verdigris(n):
    d1, e, val, _ = E.voronoi(n, 7, 161, jitter=0.85, warp=0.25)
    crack = 1 - ss(0.0, 0.035, e)
    curl = (1 - ss(0.03, 0.16, e)) * (1 - crack)
    dish = ss(0.0, 0.45, e)
    bloom = ss(0.05, 0.5, bn(n, 2, 6, 162))
    salt, sv = E.grains(n, 150, 163, 0.4, radius=0.38)
    salt = salt * dish
    h = (0.016 * curl - 0.02 * crack - 0.006 * dish + 0.006 * (val - 0.5) + 0.002 * bn(n, 20, 90, 164) * bloom
         + 0.003 * salt + 0.003 * bn(n, 4, 12, 165))
    tone = 0.9 + 0.22 * (val - 0.5) + 0.06 * bn(n, 3, 9, 166)
    col = rgb((0.27, 0.42, 0.38), n) * tone[..., None]
    col = mix(col, rgb((0.4, 0.56, 0.5), n), 0.6 * curl)
    col = mix(col, rgb((0.34, 0.3, 0.2), n), 0.4 * bloom * dish)          # rust-brown stain in the dishes
    col = mix(col, rgb((0.6, 0.72, 0.68), n), np.clip(salt * 1.4, 0, 1) * 0.8)
    col = mix(col, rgb((0.03, 0.07, 0.07), n), crack * 0.92)
    lit = (1 - ss(0.0, 0.014, e)) * ss(0.2, 0.6, bn(n, 1, 3, 167))
    col = mix(col, rgb(CYAN * 0.6, n), lit * 0.75)
    emission = rgb(CYAN, n) * (lit * 0.75)[..., None]
    smooth = np.clip(0.1 + 0.1 * curl - 0.08 * crack + 0.25 * lit, 0.03, 1)
    ao = E.cavity_ao(h, 6, 0.008)
    return dict(albedo=col, height=h, smooth=smooth, dust=np.clip(lit + salt * 0.4, 0, 1), ao=ao, emission=emission)


def ember(n):
    d1, e, val, _ = E.voronoi(n, 5, 171, jitter=0.9, warp=0.4)
    crack = 1 - ss(0.0, 0.03, e)
    plate = ss(0.0, 0.25, e)
    _, e2, v2, _ = E.voronoi(n, 15, 172, warp=0.4)
    fine = (1 - ss(0.0, 0.02, e2)) * plate
    ropes = np.sin((bn(n, 2, 6, 173) * 2.5 + d1 * 22.0) * 2 * np.pi) * 0.5 + 0.5
    ash = ss(0.1, 0.6, bn(n, 2, 6, 174))
    grit, gv = E.grains(n, 230, 175, 0.45, radius=0.36)
    h = (0.016 * plate + 0.008 * (val - 0.5) - 0.02 * crack - 0.003 * fine + 0.003 * ropes * plate * (1 - ash)
         - 0.003 * ash + 0.003 * grit * ash + 0.003 * bn(n, 4, 12, 176))
    tone = 0.85 + 0.35 * (val - 0.5) + 0.08 * bn(n, 3, 9, 177)
    col = rgb((0.075, 0.068, 0.072), n) * tone[..., None]
    col = mix(col, rgb((0.13, 0.115, 0.12), n), 0.5 * ropes * plate)
    col = mix(col, rgb((0.3, 0.28, 0.28), n), 0.75 * ash * (0.7 + 0.3 * bn(n, 30, 120, 178)))
    col = mix(col, rgb((0.015, 0.012, 0.014), n), np.clip(crack + fine * 0.6, 0, 1) * 0.95)
    col = mix(col, rgb((0.36, 0.34, 0.34), n) * (0.8 + 0.4 * ((gv * 17) % 1))[..., None], np.clip(grit * 1.3, 0, 1) * ash)
    hot = ((1 - ss(0.0, 0.015, e)) * ss(0.05, 0.45, bn(n, 1, 3, 179)) + 0.5 * fine * (v2 < 0.2)) * (1 - 0.8 * ash)
    hot = np.clip(hot, 0, 1)
    col = mix(col, rgb(ORANGE * 0.6, n), hot * 0.8)
    emission = rgb(ORANGE, n) * (hot * 0.9)[..., None]
    smooth = np.clip(0.16 + 0.14 * plate * (1 - ash) - 0.1 * crack + 0.25 * hot, 0.03, 1)
    ao = E.cavity_ao(h, 6, 0.008)
    return dict(albedo=col, height=h, smooth=smooth, dust=np.clip(hot + ash * 0.4, 0, 1), ao=ao, emission=emission)


def drillpan(n):
    d1, e, val, _ = E.voronoi(n, 3, 181, jitter=0.95, warp=0.5)
    crack = (1 - ss(0.0, 0.016, e)) * (bn(n, 1, 3, 182) > -0.1)
    gd, ge, gval, _ = E.voronoi(n, 26, 183, jitter=0.9)
    stone = (1 - ss(0.16, 0.24, gd)) * (gval > 0.55)
    facet = ss(0.0, 0.2, ge) * stone
    grit, gv = E.grains(n, 300, 184, 0.55, radius=0.36)
    dust = ss(0.15, 0.6, bn(n, 2, 6, 185))
    h = (0.006 * (val - 0.5) - 0.012 * crack + 0.01 * stone + 0.003 * facet * (gval - 0.7) + 0.003 * grit
         + 0.0015 * bn(n, 40, 180, 186) + 0.003 * bn(n, 4, 12, 187))
    tone = 0.85 + 0.3 * (val - 0.5) + 0.08 * bn(n, 3, 9, 188)
    # Lifted about a stop (third session): the first version was only readable under the floodlights. Still the
    # darkest ground of the continent, a cold blue-grey, with the dust and gravel carrying the contrast.
    col = rgb((0.092, 0.094, 0.106), n) * tone[..., None]
    col = mix(col, rgb((0.185, 0.188, 0.21), n), 0.65 * dust)
    col = mix(col, rgb((0.23, 0.235, 0.26), n) * (0.6 + 0.8 * gval)[..., None], stone * 0.9)
    col = mix(col, rgb((0.27, 0.275, 0.3), n) * (0.8 + 0.4 * ((gv * 17) % 1))[..., None], np.clip(grit * 1.3, 0, 1) * 0.7)
    col = mix(col, rgb((0.018, 0.018, 0.022), n), crack * 0.95)
    hot = (1 - ss(0.0, 0.007, e)) * ss(0.3, 0.6, bn(n, 1, 3, 189)) * (bn(n, 1, 3, 182) > -0.1)
    col = mix(col, rgb(ORANGE * 0.5, n), hot * 0.6)
    emission = rgb(ORANGE, n) * (hot * 0.6)[..., None]
    smooth = np.clip(0.1 + 0.1 * stone - 0.06 * crack + 0.2 * hot, 0.03, 1)
    ao = E.cavity_ao(h, 6, 0.008)
    return dict(albedo=col, height=h, smooth=smooth, dust=np.clip(dust * 0.5 + hot, 0, 1), ao=ao, emission=emission)


SETS = {"Mesa": mesa, "Hollow": hollow, "Lichen": lichen, "Verdigris": verdigris, "Ember": ember, "Drillpan": drillpan}


def tiling_render(name, out):
    """A 3 x 3 tiling test from above and at the game angle, with a cool and a warm unit block (as the first batch)."""
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    E.level_world((0.03, 0.03, 0.05), 1.0)
    tile = E.TILE_WORLD[name]
    mat = E.tiling_material(name + "_Tiling", name, tile_scale=3.0, emission_strength=2.0)
    size = tile * 3
    E.plane("Test", size, size, mat, uv_scale=1.0)
    for i, (colour, x) in enumerate((((0.75, 0.85, 1.0), -1.0), ((1.0, 0.4, 0.12), 1.0))):
        bpy.ops.mesh.primitive_cube_add(size=0.6, location=(x, 0.0, 0.3))
        cube = bpy.context.active_object
        cube.data.materials.append(C.principled(f"Unit{i}", color=colour, rough=0.6))
    E.level_lights(key=3.0, rim=0.8)
    paths = []
    for tag, pitch, scale in (("top", 70, size * 1.02), ("game", C.GAME_PITCH, size * 0.75)):
        cam = C.game_camera(Vector((0, 0, 0)), scale, pitch=pitch, yaw=0 if tag == "top" else C.GAME_YAW)
        path = os.path.join(out, f"env_tiling_{name.lower()}_{tag}.png")
        C.render(cam, path, 900, 900 if tag == "top" else 506)
        paths.append(path)
    return paths


def main():
    C.reset_scene()
    args = C.cli_args()
    os.makedirs(OUT, exist_ok=True)
    n = int(args.get("size", 1024))
    only = args.get("only")
    renders = []
    for name, fn in SETS.items():
        if only and name not in only.split(","):
            continue
        maps = fn(n)
        E.write_set(name, maps["albedo"], maps["height"], maps["smooth"], maps["dust"], maps["ao"], maps.get("emission"))
        if not args.get("norender"):
            renders += tiling_render(name, OUT)
    if renders:
        C.contact_sheet(renders, os.path.join(OUT, "sheet_env_tiling_s5b.png"), 4, 600)


main()
