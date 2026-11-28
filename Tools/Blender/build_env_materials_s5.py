"""S5 ground variants for Crystal Plains levels 7-20 (Tools/PlayTest/S5_spec.md section 2, S5_look_variety.md D13):
three more seamless tiling sets in the round-8 format (build_env_materials.py, env_kit.write_set), so a level's
VisualTheme / EnvironmentSet variant can swap the ground layer instead of only tinting it.

- Glass (level 8, Prism Causeway: the island tops): fused pale lilac glass in big conchoidal plates, frosted
  patches, violet veils inside, hairline seams that glow violet-white. Pale but not white, so cool guns and warm
  creatures both still read on it.
- Slate (level 10, Thousand Steps: the terrace tops): blue-grey slate split along one cleavage into long sheets
  with stepped pale edges, a few thin cyan mineral lines along the cleavage.
- Basalt (level 11, Basalt Gate; also 17-18 under a tint): charcoal column tops, near-hexagonal, slightly domed
  and pitted, dark joints, amber heat deep in a few joints.

Snow (level 12) is not rebuilt: Env/NorthernCrown/Tiling/North_Snow is a finished snow set in the same format.

Output: ArtSource/Exports/Env/Tiling/<Set>/ (+ Low/), a 3 x 3 tiling test per set and a sheet.
Run: blender --background --factory-startup --python Tools/Blender/build_env_materials_s5.py -- [--only Glass]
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

E.TILE_WORLD.update({"Glass": 3.0, "Slate": 3.0, "Basalt": 3.0})

VIOLET = np.array((0.74, 0.5, 1.0))
GLOW_VIOLET = np.array((0.82, 0.62, 1.0))
CYAN = np.array((0.45, 0.95, 1.0))
AMBER = np.array((1.0, 0.6, 0.28))


def glass(n):
    """Fused pale glass plates: a few per cell, smooth and domed, frosted in patches, lit hairline seams."""
    d1, e, val, _ = E.voronoi(n, 5, 81, jitter=0.9, warp=0.35)
    seam = 1 - ss(0.0, 0.028, e)
    bevel = ss(0.01, 0.16, e)
    _, e2, v2, _ = E.voronoi(n, 13, 82, warp=0.4)
    # Conchoidal chips along the seams and veils (internal fractures) across the plates.
    chip = (1 - ss(0.0, 0.05, e2)) * (1 - ss(0.05, 0.22, e)) * (v2 > 0.45)
    veil = (1 - ss(0.0, 0.05, np.abs(bn(n, 3, 9, 83)))) * ss(-0.2, 0.3, bn(n, 1, 4, 84)) * bevel
    frost = ss(0.0, 0.45, bn(n, 2, 7, 85)) * (0.6 + 0.4 * bn(n, 30, 120, 86))
    grit, gv = E.grains(n, 260, 87, 0.5, radius=0.36)
    grit = grit * (1 - ss(0.015, 0.07, e))
    h = (0.012 * bevel + 0.004 * (val - 0.5) - 0.014 * seam - 0.006 * chip + 0.0012 * frost * bn(n, 60, 240, 88)
         + 0.003 * bn(n, 3, 9, 89) + 0.003 * grit)
    tone = 0.92 + 0.22 * (val - 0.5) + 0.05 * bn(n, 3, 10, 90)
    col = rgb((0.5, 0.48, 0.64), n) * tone[..., None]
    col = mix(col, rgb((0.66, 0.66, 0.78), n), 0.55 * frost)
    col = mix(col, rgb(VIOLET * 0.6, n), 0.45 * veil)
    col = mix(col, rgb((0.3, 0.26, 0.42), n), 0.5 * chip)
    col = mix(col, rgb((0.16, 0.13, 0.26), n), seam * 0.85)
    col = mix(col, rgb((0.8, 0.74, 0.95), n), np.clip(grit * 1.4, 0, 1) * 0.8)
    lit = seam * (0.35 + 0.65 * ss(-0.1, 0.5, bn(n, 2, 6, 91)))
    emission = rgb(GLOW_VIOLET, n) * (0.75 * lit + 0.25 * veil * ss(0.2, 0.7, bn(n, 2, 5, 92)))[..., None]
    smooth = np.clip(0.55 * bevel * (1 - 0.75 * frost) + 0.12 - 0.1 * seam + 0.3 * grit, 0.03, 1)
    ao = E.cavity_ao(h, 6, 0.008)
    return dict(albedo=col, height=h, smooth=smooth, dust=np.clip(grit + veil * 0.5, 0, 1), ao=ao, emission=emission)


def slate(n):
    """Slate split along one cleavage: long sheets with stepped edges, worn pale on the steps."""
    d1, e, val, _ = E.voronoi(n, 3, 61, jitter=0.95, warp=0.45, stretch=(1, 4))
    step = 1 - ss(0.0, 0.05, e)
    lip = (1 - ss(0.04, 0.2, e)) * (1 - step)
    _, e2, v2, _ = E.voronoi(n, 5, 62, jitter=0.9, warp=0.5, stretch=(1, 5))
    hair = (1 - ss(0.0, 0.02, e2)) * (1 - step)
    cross = (1 - ss(0.0, 0.012, np.abs(bn(n, 2, 6, 63)))) * (bn(n, 1, 3, 64) > 0.15)
    grain = bn(n, 40, 200, 65)
    chips, cv = E.grains(n, 90, 66, 0.3, radius=0.4)
    chips = chips * np.clip(step * 2 + lip, 0, 1)
    h = (0.028 * (val - 0.5) + 0.006 * lip - 0.012 * step - 0.003 * hair - 0.006 * cross + 0.0012 * grain
         + 0.003 * bn(n, 4, 12, 67) + 0.006 * chips)
    tone = 0.86 + 0.34 * (val - 0.5) + 0.08 * bn(n, 3, 9, 68)
    col = rgb((0.2, 0.245, 0.33), n) * tone[..., None]
    col = mix(col, rgb((0.3, 0.33, 0.4), n), 0.45 * ss(0.1, 0.7, bn(n, 2, 6, 69)))
    col = mix(col, rgb((0.46, 0.5, 0.58), n), 0.7 * lip)
    col = mix(col, rgb((0.05, 0.06, 0.09), n), np.clip(step + cross * 0.8, 0, 1) * 0.92)
    col = mix(col, rgb((0.11, 0.13, 0.18), n), hair * 0.6)
    col = mix(col, rgb((0.36, 0.4, 0.48), n) * (0.8 + 0.4 * ((cv * 17) % 1))[..., None], np.clip(chips * 1.5, 0, 1))
    # A few cyan mineral lines along the cleavage (thin: the rails carry the level's cyan, not the ground).
    line = hair * (v2 < 0.16) * ss(-0.1, 0.4, bn(n, 2, 5, 70))
    col = mix(col, rgb(CYAN * 0.7, n), line * 0.8)
    emission = rgb(CYAN, n) * (line * 0.7)[..., None]
    smooth = np.clip(0.2 + 0.14 * (1 - lip) * ss(0.2, 0.8, bn(n, 3, 8, 71)) - 0.12 * step + 0.3 * line, 0.03, 1)
    ao = E.cavity_ao(h, 6, 0.008)
    return dict(albedo=col, height=h, smooth=smooth, dust=np.clip(line + chips * 0.3, 0, 1), ao=ao, emission=emission)


def basalt(n):
    """Basalt column tops: near-hexagonal, domed and pitted, dark joints, amber heat deep in a few of them."""
    d1, e, val, cid = E.voronoi(n, 6, 51, jitter=0.45, warp=0.08)
    joint = 1 - ss(0.0, 0.04, e)
    dome = ss(0.0, 0.3, e)
    pits = E.D.pits(n, 60, 52, 0.45, radius=0.32)
    _, e2, _, _ = E.voronoi(n, 17, 53, warp=0.3)
    crack = (1 - ss(0.0, 0.02, e2)) * dome * (bn(n, 1, 4, 54) > 0.1)
    grit, gv = E.grains(n, 220, 55, 0.5, radius=0.38)
    grit = grit * (1 - ss(0.02, 0.09, e))
    h = (0.02 * (val - 0.5) + 0.01 * dome - 0.02 * joint - 0.003 * pits - 0.003 * crack + 0.0015 * bn(n, 40, 180, 56)
         + 0.004 * grit)
    tone = 0.84 + 0.36 * (val - 0.5) + 0.07 * bn(n, 3, 9, 57)
    col = rgb((0.165, 0.17, 0.19), n) * tone[..., None]
    col = mix(col, rgb((0.25, 0.26, 0.3), n), 0.5 * ss(0.5, 1.0, dome) * ss(0.0, 0.6, bn(n, 2, 6, 58)))
    col = mix(col, rgb((0.03, 0.03, 0.04), n), np.clip(joint + crack * 0.7, 0, 1) * 0.95)
    col = col * (1 - 0.25 * pits)[..., None]
    col = mix(col, rgb((0.24, 0.24, 0.27), n) * (0.8 + 0.4 * ((gv * 17) % 1))[..., None], np.clip(grit * 1.4, 0, 1))
    hot = (1 - ss(0.0, 0.016, e)) * ss(0.25, 0.6, bn(n, 1, 3, 59))
    col = mix(col, rgb(AMBER * 0.6, n), hot * 0.7)
    emission = rgb(AMBER, n) * (hot * 0.8)[..., None]
    smooth = np.clip(0.14 + 0.1 * dome * ss(0.3, 0.8, bn(n, 3, 8, 60)) - 0.1 * joint + 0.25 * hot, 0.03, 1)
    ao = E.cavity_ao(h, 6, 0.008)
    return dict(albedo=col, height=h, smooth=smooth, dust=np.clip(hot + grit * 0.2, 0, 1), ao=ao, emission=emission)


SETS = {"Glass": glass, "Slate": slate, "Basalt": basalt}


def tiling_render(name, out):
    """A 3 x 3 tiling test (seams and repetition show here), lit like a level, with a gun-sized and a creature-sized
    block on it in the two colour codes (cool white-blue, warm orange) to judge whether units read on the ground."""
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
    out = C.preview_dir()
    n = int(args.get("size", 1024))
    only = args.get("only")
    renders = []
    for name, fn in SETS.items():
        if only and name != only:
            continue
        maps = fn(n)
        E.write_set(name, maps["albedo"], maps["height"], maps["smooth"], maps["dust"], maps["ao"], maps.get("emission"))
        if not args.get("norender"):
            renders += tiling_render(name, out)
    if renders:
        C.contact_sheet(renders, os.path.join(out, "sheet_env_tiling_s5.png"), 2, 700)


main()
