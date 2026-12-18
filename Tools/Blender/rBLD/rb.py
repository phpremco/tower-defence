"""rBLD shared helpers: puts Tools/Blender on the path (exports land in ArtSource/Exports/Env), the three continents, extra crystal palettes, crumb removal and
the run loop (env_kit2.run_assets: remesh, decimate, bake four 512 maps, FBX, report)."""

import json
import math
import os
import sys

STAGE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, STAGE)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import common as C  # noqa: E402
import crysium as Y  # noqa: E402
import crystal_growth as G  # noqa: E402
import env_kit as E  # noqa: E402
import env_kit2 as K  # noqa: E402
import s5_kit as S  # noqa: E402

Z = Vector((0, 0, 1))
rz, rx, ry = S.rz, S.rx, S.ry
vn, ss = K.vn, K.ss


def polar(deg, r=1.0):
    a = math.radians(deg)
    return Vector((math.cos(a) * r, math.sin(a) * r, 0))


# Crystal colours per level accent (C1 themes): same shard shader as the kit's Crysium, other light.
Y.PALETTES.update({
    "teal": ((np.array((0.04, 0.16, 0.17)), np.array((0.25, 0.78, 0.7)), np.array((0.8, 1.0, 0.95))),
             (np.array((0.3, 1.0, 0.85)), np.array((0.8, 1.0, 0.95)))),
    "lilac": ((np.array((0.17, 0.08, 0.26)), np.array((0.72, 0.56, 0.98)), np.array((0.95, 0.9, 1.0))),
              (np.array((0.78, 0.58, 1.0)), np.array((0.95, 0.9, 1.0)))),
    "cyan": ((np.array((0.03, 0.1, 0.2)), np.array((0.3, 0.78, 1.0)), np.array((0.85, 0.97, 1.0))),
             (np.array((0.35, 0.85, 1.0)), np.array((0.85, 0.97, 1.0)))),
    "quartz": ((np.array((0.12, 0.16, 0.26)), np.array((0.62, 0.74, 0.9)), np.array((0.93, 0.96, 1.0))),
               (np.array((0.45, 0.65, 1.0)), np.array((0.85, 0.92, 1.0)))),
    "spark": ((np.array((0.07, 0.07, 0.16)), np.array((0.22, 0.22, 0.42)), np.array((1.0, 0.94, 0.6))),
              (np.array((0.4, 0.4, 0.9)), np.array((1.0, 0.92, 0.45)))),
    "frost": ((np.array((0.12, 0.2, 0.32)), np.array((0.55, 0.75, 0.92)), np.array((0.92, 0.97, 1.0))),
              (np.array((0.35, 0.65, 1.0)), np.array((0.8, 0.92, 1.0)))),
    "aurora": ((np.array((0.08, 0.12, 0.25)), np.array((0.35, 0.75, 0.8)), np.array((0.8, 0.7, 1.0))),
               (np.array((0.3, 0.95, 0.75)), np.array((0.75, 0.55, 1.0)))),
})


def shard_style(pal, strength=1.0, seed=0, nodes=(0.32, 0.58, 0.8)):
    return G.uneven_glow(Y.shard_style(pal, strength, nodes=nodes, seed=seed), seed)


class Plains(K.Continent):
    """Crystal Plains (C1): no prefix, the pieces straight under Exports/Env (as Landmark_NeedleRock)."""

    def __init__(self):
        super().__init__("CrystalPlains", "", {})
        self.dir = E.ENV

    def name(self, short):
        return short


C1 = Plains()
C2 = K.Continent("AshenReach", "Ash", {})
C3 = K.Continent("NorthernCrown", "North", {})


def pieces(bm):
    seen, out = set(), []
    for start in bm.verts:
        if start in seen:
            continue
        seen.add(start)
        stack, piece = [start], [start]
        while stack:
            for e in stack.pop().link_edges:
                for o in e.verts:
                    if o not in seen:
                        seen.add(o)
                        stack.append(o)
                        piece.append(o)
        out.append(piece)
    return out


def drop_floaters(cont, asset, short, limit=12, ground=0.06):
    """Removes decimate crumbs and anything hanging clear of the ground (the loose-part rule), rewrites FBX and report."""
    bm = bmesh.new()
    bm.from_mesh(asset.low.data)
    doomed, kept, floating = [], 0, []
    for piece in pieces(bm):
        faces = {f for v in piece for f in v.link_faces}
        lowest = min(v.co.z for v in piece)
        if len(faces) < limit or lowest > ground:
            floating.append((len(faces), round(lowest, 3)))
            doomed += piece
        else:
            kept += 1
    if doomed:
        bmesh.ops.delete(bm, geom=doomed, context="VERTS")
        bm.to_mesh(asset.low.data)
        asset.low.data.update()
    bm.free()
    name = cont.name(short)
    folder = os.path.join(cont.dir, name)
    if doomed:
        C.export_fbx(os.path.join(folder, name + ".fbx"), [asset.low], animated=False)
    path = os.path.join(folder, name + "_report.json")
    with open(path, encoding="utf-8") as f:
        report = json.load(f)
    report["game_tris"] = C.tri_count(asset.low)
    report["loose_pieces"] = {"grounded": kept, "dropped": floating}
    with open(path, "w", encoding="utf-8") as f:
        json.dump(report, f, indent=2)
    C.log("pieces", short, "kept", kept, "dropped", floating, "tris", report["game_tris"])


def play_previews(cont, built, out, tag):
    """Close preview per piece (the kit's own) plus one view at roughly the play camera's angle and zoom."""
    K.asset_previews(cont, built, out, tag)
    C.preview_world((0.02, 0.02, 0.035))
    ground = C.ground(color=(0.12, 0.12, 0.15))
    rig = C.light_rig(scale=1.5)
    paths = []
    for short, asset in built.items():
        for other in built.values():
            other.low.hide_render = other is not asset
        cam = C.closeup_camera(Vector((0, 0, 0.6)), 14.0, azimuth=0, elevation=50, lens=50)
        paths.append(C.render(cam, os.path.join(out, f"play_{cont.key.lower()}_{short.lower()}.png"), 480, 320))
        bpy.data.objects.remove(cam)
    if paths:
        C.contact_sheet(paths, os.path.join(out, f"play_sheet_{tag.lower()}.png"), 4, 320)
    C.hide_lights(rig, True)
    bpy.data.objects.remove(ground)
    for asset in built.values():
        asset.low.hide_render = False


def run(cont, table, tag):
    args = C.cli_args()
    only = args.get("only")
    out = args.get("preview") or os.path.join(C.REPO, "ArtSource", "Previews", "rBLD", tag)
    os.makedirs(out, exist_ok=True)
    C.reset_scene()
    built = {}
    for short, spec in table.items():
        if only and short not in only.split(","):
            continue
        try:
            done, _ = K.run_assets(cont, {short: spec}, out, None, False, "rBLD_" + tag)
        except Exception as error:  # one broken piece must not stop the batch
            import traceback
            traceback.print_exc()
            C.log("FAILED", short, error)
            continue
        for name, asset in done.items():
            drop_floaters(cont, asset, name)
            built[name] = asset
    if built and not args.get("norender"):
        play_previews(cont, built, out, tag)


# ------------------------------------------------------------------------------------------- shape helpers

def mound(b, radii, style, seed, planes=18, depth=0.24, yaw=0.0, at=(0, 0, -0.05)):
    b.ellipsoid("Mound", Vector(at), radii, rz(yaw), style=style, segments=(32, 12),
                deform=C.chiselled(planes, seed, depth, squash=(0.6, 1.0)))


def rock(b, name, centre, radii, style, seed, rot=None, planes=12, depth=0.28, segments=(18, 12)):
    b.ellipsoid(name, Vector(centre), radii, rot or rz(seed * 37 % 360), style=style, segments=segments,
                deform=C.chiselled(planes, seed, depth))


def rubble(b, rng, count, r0, r1, style, seed, size=(0.1, 0.26), centre=(0, 0)):
    for k in range(count):
        a = rng.uniform(0, 360)
        d = polar(a, rng.uniform(r0, r1))
        s = rng.uniform(*size)
        rock(b, "Rubble", (centre[0] + d.x, centre[1] + d.y, s * 0.3), (s, s * 0.8, s * 0.6), style, seed + k, planes=9, segments=(12, 8))


def blade(b, name, base, direction, radius, length, seed, style, flat=0.35, bend=(0, 0, 0), tip="point"):
    G.fractured_shard(b, name, Vector(base), Vector(direction), radius, length, seed, flat=flat, tip=tip, steps=2, chips=2,
                      bend=Vector(bend), style=style)
