"""S5 round F (spec 3.4, decision D4): the Acid Sprayer's reagent is pale yellow-white with cyan steam; acid green
stays the aliens'. VFX/Acid_Splash.png is a colourless channel flipbook (R shading, G thickness, B specular,
A alpha) that the shader tints, so the same splash is delivered twice here:

- VFX/Reagent_Splash.png: the splash pre-coloured (premultiplied RGBA, sRGB) in the reagent colours, for a plain
  alpha-blended particle material; same 6 x 6 flipbook, frame timing and pivot as Acid_Splash. The report also
  gives the two tint colours for the channel shader, if Vfx_AcidSplash keeps using Acid_Splash.png.
- VFX/Reagent_Steam.png: a 6 x 6 flipbook of a thin cyan-white steam wisp that curls up and thins out (straight
  RGBA), for the spray cone's end, the film on a conditioned creature (ConditionView) and the pools of level 16.

Pure numpy (vfx_kit, vfx_2d). Writes Exports/VFX/ (+ Low/) and VFX_S5_report.json; previews in Previews/S5/VFX.
Run: blender --background --factory-startup --python Tools/Blender/build_vfx_s5.py
"""

import json
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import vfx_2d as D  # noqa: E402
import vfx_kit as K  # noqa: E402

REAGENT_DARK = np.array((0.66, 0.55, 0.2))       # thin film, in shade: deep sulphur
REAGENT_BRIGHT = np.array((1.0, 0.94, 0.6))     # thick, lit: pale yellow-white
STEAM = np.array((0.72, 0.97, 1.0))
STEAM_CORE = np.array((0.94, 1.0, 1.0))
PREVIEWS = os.path.join(K.REPO, "ArtSource", "Previews", "S5", "VFX")


def reagent_splash():
    img, meta = D.acid_splash()
    shade, thick, spec, alpha = (img[..., i] for i in range(4))
    # The shading channel is already premultiplied by alpha.
    body = np.clip(thick * 1.4, 0, 1)[..., None]
    lit = (0.5 * alpha + 0.8 * shade)[..., None]
    col = (REAGENT_DARK[None, None] + (REAGENT_BRIGHT - REAGENT_DARK)[None, None] * body) * lit + spec[..., None] * 0.6
    out = np.concatenate([np.clip(col, 0, 1) * (alpha > 0)[..., None], alpha[..., None]], -1).astype(np.float32)
    meta = dict(meta, channels="premultiplied RGB in the reagent colours, A alpha",
                blend="Alpha blend premultiplied (One, OneMinusSrcAlpha); no tint needed (white)",
                tint="pre-coloured: pale yellow-white (1, 0.94, 0.6) to deep sulphur (0.66, 0.55, 0.2)",
                channel_shader_tints={"dark": [float(v) for v in REAGENT_DARK], "bright": [float(v) for v in REAGENT_BRIGHT],
                                      "note": "the same look from Acid_Splash.png with the existing channel shader"})
    return out, meta


def value_noise(h, w, cells, rng):
    g = rng.random((cells + 1, cells + 1))
    return K.resize(g[..., None], h, w)[..., 0]


def reagent_steam(frames=36, size=128):
    """A wisp: a soft column that rises, leans, breaks into curls and thins out."""
    rng = np.random.default_rng(1604)
    px, py = D.px_grid(size, size)
    big = sum(value_noise(size * 3, size, c, rng) * a for c, a in ((3, 0.5), (6, 0.3), (12, 0.2)))
    fine = sum(value_noise(size * 3, size, c, rng) * a for c, a in ((9, 0.6), (18, 0.4)))
    out = []
    for f in range(frames):
        t = f / (frames - 1)
        rise = int(t * size * 1.3)
        n1 = big[rise:rise + size]
        n2 = fine[int(rise * 1.6) % (size * 2):][:size]
        cy = 0.8 - 0.34 * t
        lean = 0.07 * np.sin(t * 3.0) + 0.1 * (n1 - 0.5)
        # Third session: wider and fuller (the first wisp was thin and needed scaling up in the particle).
        width = 0.13 + 0.17 * t
        height = 0.17 + 0.2 * t
        body = np.exp(-(((px - 0.5 - lean * (0.86 - py) * 2.2) / width) ** 2) - ((py - cy) / height) ** 2)
        curls = K.smoothstep(0.3 + 0.2 * t, 0.56 + 0.12 * t, n1 * 0.55 + n2 * 0.45 + 0.16 * body)
        dens = body * (0.26 + 1.2 * curls)
        fade = K.smoothstep(0.0, 0.1, t) * (1 - K.smoothstep(0.6, 1.0, t))
        # Keep the cell edges empty, so the fuller wisp never shows its quad.
        edge = (K.smoothstep(0.0, 0.2, px) * K.smoothstep(0.0, 0.2, 1 - px) * K.smoothstep(0.0, 0.2, py)
                * K.smoothstep(0.0, 0.08, 1 - py))
        a = np.clip(dens * fade * edge * 0.95, 0, 0.92)
        core = K.smoothstep(0.5, 1.0, dens)
        col = STEAM[None, None] + (STEAM_CORE - STEAM)[None, None] * core[..., None]
        out.append(np.concatenate([col * np.ones_like(a)[..., None], a[..., None]], -1).astype(np.float32))
    return K.atlas(out, 6, 6), dict(
        kind="flipbook", rows=6, cols=6, frames=frames, fps=30, loop=False, cell=[size, size], lifetime=1.2,
        pivot=[0.5, 0.14], channels="RGB steam colour (straight, cyan-white), A density",
        blend="Alpha blend (soft particles) or additive at 0.5 for a hot look", tint="pre-coloured cyan-white; white tint",
        notes="Camera-facing, random flip in U, start size 0.7-1.0 world units; pivot = where it leaves the surface.")


def preview(img, meta, path, bg=(0.07, 0.06, 0.08), premultiplied=False):
    rows, cols = meta["rows"], meta["cols"]
    ch, cw = img.shape[0] // rows, img.shape[1] // cols
    picks = [0, 3, 6, 10, 15, 21, 28, 35]
    tiles = []
    for i in picks:
        r, q = divmod(i, cols)
        cell = img[r * ch:(r + 1) * ch, q * cw:(q + 1) * cw]
        a = cell[..., 3:4]
        base = np.array(bg)[None, None] * np.ones_like(cell[..., :3])
        tiles.append(base * (1 - a) + (cell[..., :3] if premultiplied else cell[..., :3] * a))
    sheet = np.concatenate(tiles, 1)
    K.save_png(path, np.concatenate([np.clip(sheet, 0, 1), np.ones_like(sheet[..., :1])], -1).astype(np.float32))


def main():
    os.makedirs(PREVIEWS, exist_ok=True)
    report = {}
    img, meta = reagent_splash()
    K.save_set("Reagent_Splash", img, report, meta)
    preview(img, meta, os.path.join(PREVIEWS, "reagent_splash_frames.png"), premultiplied=True)
    preview(img, meta, os.path.join(PREVIEWS, "reagent_splash_frames_on_verdigris.png"), bg=(0.3, 0.44, 0.4),
            premultiplied=True)
    img, meta = reagent_steam()
    K.save_set("Reagent_Steam", img, report, meta)
    preview(img, meta, os.path.join(PREVIEWS, "reagent_steam_frames.png"))
    with open(os.path.join(K.OUT, "VFX_S5_report.json"), "w", encoding="utf-8") as fh:
        json.dump({"round": "S5", "script": "Tools/Blender/build_vfx_s5.py", "textures": report}, fh, indent=1)
    print("[vfx] s5 done", flush=True)


if __name__ == "__main__":
    main()
