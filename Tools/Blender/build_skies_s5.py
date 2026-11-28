"""S5 look variety D14: two more reflection / ambient skies in the round-26 format (build_skies.py, imported):

- Sky_C1_Dusk (level 19, Kestrel Drop): the sun just down in the west (azimuth -90, as the theme's sun yaw), a wide
  amber band along that horizon cooling through rose to a plum zenith, thin lit cloud streaks over it, first stars.
- Sky_C1_Night (level 20, Drillhead Prime): a black night, the densest stars of the set, a thin violet nebula, no
  sun; the only warmth is the rig's floodlight haze and the orange of the cracks low on the ground side.

Writes ArtSource/Exports/Skies/Sky_C1_Dusk.png, Sky_C1_Night.png (+ Low/) and Skies_S5_report.json (the round-26
report is left as it is). Run:
  blender --background --factory-startup --python Tools/Blender/build_skies_s5.py -- [--renders <dir>]
"""

import json
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_skies as BS  # noqa: E402
import planet_kit as K  # noqa: E402
from build_skies import lin  # noqa: E402
from planet_kit import smooth  # noqa: E402

NEW = {
    "C1_Dusk": dict(
        theme="Theme_C1_19 (S5_look_variety: purple #3A2A55, amber #FFA040, sun 15/-90, amber haze)",
        zenith=lin(0.05, 0.035, 0.1), sky=lin(0.2, 0.12, 0.26), horizon=lin(0.62, 0.36, 0.3),
        horizon_width=11.0, ground=lin(0.07, 0.05, 0.1), ground_glow=lin(0.7, 0.4, 0.2), ground_glow_width=7.0,
        nebula=[(lin(0.55, 0.3, 0.6), 0.6), (lin(0.8, 0.45, 0.35), 0.4)], nebula_strength=0.2,
        stars=0.45, sun=(-90.0, 3.0, lin(1.0, 0.6, 0.24), 16.0, 0.95), streaks=0.6, exposure=1.3),
    "C1_Night": dict(
        theme="Theme_C1_20 (S5_look_variety: near-black #0C0C0E, floodlight white, hazard #FFD21E, crack #FF6A1A)",
        zenith=lin(0.008, 0.008, 0.014), sky=lin(0.02, 0.02, 0.034), horizon=lin(0.1, 0.1, 0.14),
        horizon_width=6.0, ground=lin(0.02, 0.018, 0.018), ground_glow=lin(0.85, 0.42, 0.12), ground_glow_width=5.0,
        nebula=[(lin(0.4, 0.3, 0.7), 0.6), (lin(0.25, 0.3, 0.6), 0.4)], nebula_strength=0.12,
        stars=1.5, sun=(0.0, 6.0, lin(0.9, 0.93, 1.0), 14.0, 0.22), exposure=1.5),
}


def streaks(rgb, p, P, lat, lon, seed):
    """Thin cloud bands low over the sunset, lit from below on the sun's side, dark against it elsewhere."""
    flat = rgb.reshape(-1, 3)
    slon = p["sun"][0]
    band = smooth(0.52, 0.72, K.fbm(K.warp(P, 0.08, 2.0, 2, seed + 30), 2.2, 5, seed + 31, stretch=(1.0, 1.0, 9.0)) * 0.5 + 0.5)
    band = band * np.exp(-((lat - 14.0) / 11.0) ** 2) * smooth(1.0, 6.0, lat)
    toward = 0.5 + 0.5 * np.cos(np.radians(lon - slon))
    lit = p["sun"][2][None] * (0.55 * toward ** 2)[:, None] + p["sky"][None] * 0.25
    out = K.mix(flat, lit, (band * p["streaks"])[:, None])
    return out.reshape(rgb.shape)


def main():
    out = BS.OUT
    renders = BS.RENDERS
    BS.SKIES.update(NEW)
    G, P, lat, lon = BS.directions()
    os.makedirs(os.path.join(out, "Low"), exist_ok=True)
    report = {"round": "S5", "format": "as Skies_report.json (round 26): equirectangular sRGB, multiply by exposure",
              "size": [BS.W, BS.H], "low_size": [BS.W // 4, BS.H // 4], "skies": {}}
    sheet = []
    for name, p in NEW.items():
        rgb = BS.build_sky(name, p, G, P, lat, lon)
        if p.get("streaks"):
            rgb = streaks(rgb, p, P, lat, lon, 4000)
        png = BS.encode(rgb)
        K.write_png(os.path.join(out, f"Sky_{name}.png"), png)
        K.write_png(os.path.join(out, "Low", f"Sky_{name}.png"), BS.encode(K.box_down(rgb, 4)))
        flat = rgb.reshape(-1, 3)
        peak = np.unravel_index(np.argmax(rgb.sum(-1)), rgb.shape[:2])
        report["skies"][name] = {
            "file": f"Sky_{name}.png", "theme": p["theme"], "exposure": p["exposure"],
            "ambient_trilight_srgb": BS.ambient(rgb * p["exposure"], G.lat1),
            "mean_linear": [round(float(v), 4) for v in flat.mean(0)],
            "brightest_direction": {"azimuth_degrees": round(float(G.lon1[peak[1]]), 1),
                                    "elevation_degrees": round(float(G.lat1[peak[0]]), 1)}}
        if renders:
            os.makedirs(renders, exist_ok=True)
            BS.preview(rgb, p["exposure"], os.path.join(renders, f"sky_{name}_spheres.png"))
            sheet.append(K.box_down(png, 4)[::-1])
    with open(os.path.join(out, "Skies_S5_report.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(report, f, indent=1)
    if renders and sheet:
        K.write_png(os.path.join(renders, "skies_s5_contact.png"), K.contact(sheet, 1)[::-1])
    BS.log("s5 done")


if __name__ == "__main__":
    main()
