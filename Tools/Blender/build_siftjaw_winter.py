"""Round C3-F8a: the Siftjaw's winter skin (texture only: same mesh, same UVs, a material swap in Unity).

The digger of the Ashen Reach on the ice: its sand-coloured plates turn a dark wine-slate, so it stays darker than the
snow it walks on; matte frost sits on whatever faces the sky and packs in the joints; hoar stripes cross the back where
it pushes through the snow; its own light stays where it was and turns ember. Like build_corrupted_skins.py it paints
over the shipped maps from baked rest positions, and never writes Siftjaw's own files or its .blend.

Writes Exports/Siftjaw/Skins/Winter/Siftjaw_Winter_*.png (+ Low/), and the same for the parts Face and Claws
(Siftjaw_Winter_Face_*, Siftjaw_Winter_Claws_*), so teeth and talons can match when the catalog supports part skins.

Run: blender --background --factory-startup --python Tools/Blender/build_siftjaw_winter.py -- [--preview <dir>]
     [--norender]
"""

import json
import os
import shutil
import sys

sys.path.insert(0, os.path.dirname(__file__))
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import build_corrupted_skins as K  # noqa: E402
import common as C  # noqa: E402

NAME, SKIN = "Siftjaw", "Winter"
smooth = K.smooth
BODY = np.array((0.27, 0.165, 0.205))
DARK = np.array((0.045, 0.028, 0.045))
FROST = np.array((0.60, 0.68, 0.80))
EMBER = np.array((1.0, 0.38, 0.14))


def up_facing(pos, covered):
    """World-up share of the surface per texel, from the position map's own derivatives (islands' rims fade out)."""
    du = np.zeros_like(pos)
    dv = np.zeros_like(pos)
    du[:, 1:-1] = pos[:, 2:] - pos[:, :-2]
    dv[1:-1] = pos[2:] - pos[:-2]
    n = np.cross(du, dv)
    length = np.linalg.norm(n, axis=2, keepdims=True)
    n = n / np.maximum(length, 1e-12)
    ok = covered.copy()
    for axis, step in ((0, 1), (0, -1), (1, 1), (1, -1)):
        ok &= np.roll(covered, step, axis=axis)
    jump = np.maximum(np.linalg.norm(du, axis=2), np.linalg.norm(dv, axis=2))
    ok &= jump < np.median(jump[covered]) * 6
    return n[..., 2], ok


def outward_sign(mesh, pos, up, ok):
    """Mirrored or flipped islands turn the derivative normal inside out: fix the sign per texel with the nearest face."""
    from mathutils.bvhtree import BVHTree
    me = mesh.data
    tree = BVHTree.FromPolygons([v.co.copy() for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
    out = np.zeros(pos.shape[:2], dtype=np.float32)
    step = 4
    for y in range(0, pos.shape[0], step):
        for x in range(0, pos.shape[1], step):
            block = ok[y:y + step, x:x + step]
            if not block.any():
                continue
            j, i = np.argwhere(block)[0]
            hit = tree.find_nearest(Vector(pos[y + j, x + i].tolist()))
            out[y:y + step, x:x + step] = hit[1].z if hit[0] is not None else 0.0
    return out


def blur(a, r):
    for axis in (0, 1):
        acc = np.zeros_like(a)
        for k in range(-r, r + 1):
            acc += np.roll(a, k, axis=axis)
        a = acc / (2 * r + 1)
    return a


def paint(mesh, prefix, out_prefix, out_dir, arm, frost_amount):
    src = os.path.join(C.EXPORTS, NAME)
    maps = {k: C.image_to_array(os.path.join(src, f"{prefix}_{k}.png")) for k in ("Albedo", "Emission", "Mask")}
    size = maps["Albedo"].shape[0]
    K.SIZE = size
    pos, covered, span = K.bake_positions(mesh, arm)
    up, ok = up_facing(pos, covered)
    nz = blur(outward_sign(mesh, pos, up, ok), 3)
    p = pos.reshape(-1, 3).astype(np.float64).copy()
    p[:, 0] = np.abs(p[:, 0])
    k = 1.0 / span
    noise = lambda f, s: C.value_noise(p, f * k, s).reshape(size, size)  # noqa: E731
    alb = maps["Albedo"]
    lum = (alb[..., :3] @ np.array((0.3, 0.59, 0.11)))
    lit = maps["Emission"][..., :3].max(axis=2)
    ref = np.percentile(lum[covered], 92)
    tone = np.clip(lum / max(ref, 1e-3), 0, 1.25)
    col = DARK + (BODY - DARK) * (tone ** 1.25)[..., None]
    hue = alb[..., :3] - lum[..., None]
    col = col + hue * 0.1
    # Frost: thick on top, feathered by noise, kept out of the deep grooves; stripes across the back.
    top = smooth(0.2, 0.85, nz)
    patch = noise(12, 611) + 0.55 * noise(34, 612) + 0.4 * noise(95, 613) + 0.2 * noise(210, 616)
    stripe = 0.5 + 0.5 * np.sin(p[:, 1].reshape(size, size) * k * 46 + 2.2 * noise(9, 614))
    frost = top * np.clip(smooth(0.22, 0.42, patch + 0.5 * (stripe - 0.5)), 0, 1) * smooth(0.15, 0.5, tone)
    frost = frost * (1 - smooth(0.1, 0.4, lit)) * frost_amount
    col = col + (FROST * (0.86 + 0.22 * noise(120, 615))[..., None] - col) * (frost * 0.85)[..., None]
    alb[..., :3] = np.clip(col, 0, 1)
    emi = maps["Emission"]
    e = lit[..., None]
    emi[..., :3] = np.clip(e * EMBER + smooth(0.75, 1.0, e) * np.array((0.0, 0.2, 0.08)), 0, 1)
    mask = maps["Mask"]
    mask[..., 1] = np.clip(mask[..., 1] * (1 - 0.6 * frost), 0, 1)  # smoothness: frost is matte
    os.makedirs(os.path.join(out_dir, "Low"), exist_ok=True)
    paths = {}
    for key, space in (("Albedo", "sRGB"), ("Emission", "sRGB"), ("Mask", "Non-Color"), ("Normal", "Non-Color")):
        path = os.path.join(out_dir, f"{out_prefix}_{key}.png")
        low = os.path.join(out_dir, "Low", f"{out_prefix}_{key}.png")
        if key == "Normal":
            shutil.copyfile(os.path.join(src, f"{prefix}_Normal.png"), path)
            shutil.copyfile(os.path.join(src, "Low", f"{prefix}_Normal.png"), low)
        else:
            C.array_to_image(maps[key], path, colorspace=space)
            C.array_to_image(C.downsample(maps[key], 2), low, colorspace=space)
        paths[key.lower()] = path
    C.log("winter", out_prefix, "frost share", round(float(frost[covered].mean()), 3), "mean value",
          round(float(alb[..., :3][covered].mean()), 3))
    return paths


def main():
    out = C.preview_dir()
    mesh, arm = K.load_species(NAME)
    parts = [bpy.data.objects[f"{NAME}_{p}"] for p in ("Face", "Claws")]
    out_dir = os.path.join(C.EXPORTS, NAME, "Skins", SKIN)
    sets = [(mesh, paint(mesh, NAME, f"{NAME}_{SKIN}", out_dir, arm, 1.0))]
    for obj, part in zip(parts, ("Face", "Claws")):
        sets.append((obj, paint(obj, f"{NAME}_{part}", f"{NAME}_{SKIN}_{part}", out_dir, arm, 0.35)))
    with open(os.path.join(out_dir, f"{NAME}_{SKIN}_report.json"), "w", encoding="utf-8") as f:
        json.dump({"skin": f"{NAME} {SKIN}", "mesh": "unchanged (Siftjaw.fbx, same UVs)", "texture_size": 1024,
                   "low_texture_size": 512, "parts": ["Face", "Claws"], "glow": EMBER.tolist()}, f, indent=2)
    if C.cli_args().get("norender"):
        return
    for o in bpy.context.scene.objects:
        o.hide_render = o is not mesh and o not in parts
    K.pose_for_render(arm)
    C.preview_world()
    C.light_rig(scale=1.0)
    C.ground(color=(0.42, 0.46, 0.55))
    ev = mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
    pts = np.array([tuple(mesh.matrix_world @ v.co) for v in ev.data.vertices])
    lo, hi = pts.min(axis=0), pts.max(axis=0)
    target, size = Vector(((lo + hi) * 0.5).tolist()), float(np.linalg.norm(hi - lo))
    cells = []
    for label in ("shipped", "winter"):
        if label == "winter":
            for obj, tex in sets:
                obj.data.materials.clear()
                obj.data.materials.append(C.game_material(obj.name + "_Winter", tex, 2.5, 0.3, ()))
        for az, el, tag in ((-38, 26, "front"), (-150, 46, "back")):
            cam = C.closeup_camera(target, size * 1.5, azimuth=az, elevation=el, lens=55)
            cells.append(C.render(cam, os.path.join(out, f"siftjaw_{label}_{tag}.png"), 960, 540))
    C.contact_sheet(cells, os.path.join(out, "sheet_siftjaw_winter.png"), 2, 800)


if __name__ == "__main__":
    main()
