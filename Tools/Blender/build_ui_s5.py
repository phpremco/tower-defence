"""S5 round F (spec 3.3 readability, D5): the regrowth and condition marks for the health bar, the wave-preview chip
and the Codex, drawn with the round-25 icon rules (ui_art, build_ui.py: one stroke weight, white glyph tinted in
code, a soft dark rim).

- UI_Icons_S5.png (+ @2x, json): four 128 px cells in the UI_Icons format
    Regrow         two rising chevrons (the chip mark on a regrowing species; gold-green in the Codex)
    Conditioned    a plus struck out (healing blocked while the reagent film is on)
    Film           a drop with a film line under it (the Acid Sprayer's condition, for the role line / Codex)
    WeakPoint      a broken ring round a core (Gravemaw's exposed window, for BossCueView / the Codex)
- UI_RegrowChevrons.png (+ @2x): a horizontally tiling strip of rising chevrons (128 x 32, four per tile) to scroll
  upward over the refilling segment of a WorldBar.
- UI_ConditionFilm.png (+ @2x): a horizontally tiling strip of a pale film with drips (128 x 32) to lay over a
  conditioned creature's bar.

Run: blender --background --factory-startup --python Tools/Blender/build_ui_s5.py
"""

import json
import math
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ui_art as A  # noqa: E402

SW = 0.075
CELL, PAD = 256, 16
PREVIEW = os.path.join(A.REPO, "ArtSource", "Previews", "S5", "UI")


def out(name):
    os.makedirs(A.OUT, exist_ok=True)
    return os.path.join(A.OUT, name)


def chevron(y, w=0.38, rise=0.3, thick=0.19, cx=0.5):
    """A chevron pointing up whose arms end at height y."""
    return [(cx - w, y), (cx, y + rise), (cx + w, y), (cx + w, y - thick), (cx, y + rise - thick), (cx - w, y - thick)]


def icon_regrow(c):
    c.poly(chevron(0.58))
    c.poly(chevron(0.28))


def icon_conditioned(c):
    # A plus cut along its diagonal, the strike between the halves.
    upper = [(0.4, 0.86), (0.6, 0.86), (0.6, 0.75), (0.25, 0.4), (0.14, 0.4), (0.14, 0.6), (0.4, 0.6)]
    c.poly(upper)
    c.poly([(1 - u, 1 - v) for u, v in upper])
    c.capsule(0.15, 0.15, 0.85, 0.85, 0.05)


def drop_pts(cx, cy, r, tip, n=48):
    pts = [(cx, cy + tip)]
    a0 = math.radians(52)
    for i in range(n + 1):
        a = math.pi / 2 - a0 - (2 * math.pi - 2 * a0) * i / n
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def icon_film(c):
    c.poly(drop_pts(0.5, 0.5, 0.2, 0.42))
    c.capsule(0.16, 0.14, 0.84, 0.14, SW * 0.7)


def icon_weakpoint(c):
    c.circle(0.5, 0.5, 0.15)
    for k in range(3):
        a = math.radians(90 + k * 120)
        c.arc(0.5, 0.5, 0.36, a - math.radians(40), a + math.radians(40), SW * 0.72)


ICONS = [("Regrow", icon_regrow, "wave preview chip and Codex: this species regrows"),
         ("Conditioned", icon_conditioned, "health bar and Codex: healing blocked by the reagent film"),
         ("Film", icon_film, "Acid Sprayer role line / Codex: lays a film that keeps eating"),
         ("WeakPoint", icon_weakpoint, "BossCueView / Codex: the boss is exposed")]


def rimmed(cov, rgb, rim_r=3.0, rim_blur=2.2):
    glyph = np.concatenate([np.clip(rgb * 0.88, 0, 1) * cov[..., None], cov[..., None]], axis=-1)
    rim = A.solid(np.clip(A.blur(A.dilate(cov, rim_r), rim_blur) * 0.62, 0, 0.62), (0.0, 0.02, 0.05))
    return A.unpremul(A.over(rim, glyph))


def build_icons():
    A.reset()
    W, H = len(ICONS) * CELL, CELL
    A.camera(W, H)
    coll = A.layer("icons")
    for i, (name, fn, _) in enumerate(ICONS):
        fn(A.Cell(i * CELL + PAD, PAD, CELL - 2 * PAD, coll, colour=(1, 1, 1), bevel=6.0))
    raw = A.render(W, H, samples=32)
    atlas = rimmed(raw[..., 3], raw[..., :3])
    one = A.unpremul(A.resize(A.premul(atlas), H // 2, W // 2))
    A.save_png(out("UI_Icons_S5@2x.png"), atlas)
    A.save_png(out("UI_Icons_S5.png"), one)
    cell1 = CELL // 2
    sprites = {name: {"index": i, "x": i * cell1, "y": 0, "w": cell1, "h": cell1, "unity_rect": [i * cell1, 0, cell1, cell1],
                      "pivot": [0.5, 0.5], "use": use} for i, (name, _, use) in enumerate(ICONS)}
    return one, sprites


def build_strip(name, draw, tint_note):
    """A 256 x 64 (@2x) strip of four square cells; the art repeats per cell, so it tiles in U at any quarter."""
    A.reset()
    W, H = 256, 64
    A.camera(W, H)
    coll = A.layer("strip")
    for i in range(4):
        draw(A.Cell(i * 64, 0, 64, coll, colour=(1, 1, 1), bevel=1.5), i)
    raw = A.render(W, H, samples=32)
    cov = raw[..., 3]
    img = np.concatenate([np.clip(raw[..., :3] * 0.9, 0, 1), cov[..., None]], axis=-1)
    one = A.unpremul(A.resize(A.premul(img), H // 2, W // 2))
    A.save_png(out(f"{name}@2x.png"), img)
    A.save_png(out(f"{name}.png"), one)
    return one, {"size": [W // 2, H // 2], "tile_u_px": 32, "wrap": "repeat in U (and in V for the chevrons)",
                 "tint": tint_note}


def strip_chevrons(c, i):
    c.poly(chevron(0.5, w=0.36, rise=0.36, thick=0.22))


def strip_film(c, i):
    c.poly([(0.0, 0.62), (1.0, 0.62), (1.0, 1.0), (0.0, 1.0)], bevel=0.0)
    for u, length, hw in ((0.22, 0.34, 0.07), (0.6, 0.5, 0.09), (0.86, 0.22, 0.055)):
        c.capsule(u, 0.66, u, 0.62 - length, hw, bevel=0.5)


def preview(icons, chev, film):
    os.makedirs(PREVIEW, exist_ok=True)
    h = icons.shape[0]
    pad = np.zeros((h, 16, 4))

    def tinted(img, tint):
        o = img.copy()
        o[..., :3] *= np.array(tint)[None, None]
        return o
    row1 = np.concatenate([icons, pad], 1)
    tiles = np.zeros((h, 256, 4))
    tiles[8:40, :128] = tinted(chev, (0.75, 1.0, 0.35))
    tiles[8:40, 128:] = tinted(chev, (0.75, 1.0, 0.35))
    tiles[72:104, :128] = tinted(film, (1.0, 0.95, 0.7))
    tiles[72:104, 128:] = tinted(film, (1.0, 0.95, 0.7))
    sheet = np.concatenate([row1, tiles], 1)
    out_rows = []
    for bg in ((0.06, 0.07, 0.1), (0.55, 0.5, 0.45)):
        base = np.ones_like(sheet[..., :3]) * np.array(bg)[None, None]
        out_rows.append(base * (1 - sheet[..., 3:4]) + sheet[..., :3] * sheet[..., 3:4])
    img = np.concatenate(out_rows, 0)
    big = A.resize(np.concatenate([img, np.ones_like(img[..., :1])], -1), img.shape[0] * 2, img.shape[1] * 2)
    A.save_png(os.path.join(PREVIEW, "ui_s5_marks.png"), np.clip(big, 0, 1))


def main():
    icons, sprites = build_icons()
    chev, chev_meta = build_strip("UI_RegrowChevrons", strip_chevrons,
                                  "white; tint gold-green (0.75, 1, 0.35), scroll V upward ~1.5 tiles/s")
    film, film_meta = build_strip("UI_ConditionFilm", strip_film, "white; tint pale reagent (1, 0.95, 0.7) at 0.6 alpha")
    meta = {"round": "S5", "script": "Tools/Blender/build_ui_s5.py", "texture": "UI_Icons_S5.png",
            "texture_2x": "UI_Icons_S5@2x.png", "size": [len(ICONS) * CELL // 2, CELL // 2], "cell": CELL // 2,
            "format": "as UI_Icons.json: white glyphs with a soft dark rim, tint with Image.color",
            "sprites": sprites, "strips": {"UI_RegrowChevrons.png": chev_meta, "UI_ConditionFilm.png": film_meta}}
    with open(out("UI_Icons_S5.json"), "w") as fh:
        json.dump(meta, fh, indent=1)
    preview(icons, chev, film)
    print("[ui] s5 done", flush=True)


if __name__ == "__main__":
    main()
