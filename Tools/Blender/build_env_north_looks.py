"""Round C3-F8a, Northern Crown look kit 1: the ground and road layers of levels 1 to 5. Round-17 format
(env_kit2.write_set: Exports/Env/NorthernCrown/Tiling/North_<Set>/, 1024 + Low/ 512). The continent's old Snow set
stays as it is (C1_12 Ironback Pass wears it: blue dusk snow); these are paler, drier and each with a drawing of its own.

- SnowField (C3_01 ground): clean bright dunes, clear blue on their backs.
- GullySnow (C3_02 ground): dark blue slate in steps like map contours, snow only on the ledges.
- FloeIce (C3_03 ground): the floes: milky blue ice plates with white pressure seams.
- ClearIce (C3_03 alt or element): black-blue clear ice, white fracture sheets, frozen bubbles.
- Sastrugi (C3_04 ground): bare cold grey ice with long snow tails down the wind.
- SlateBed (C3_05 ground): near-black split slate with rust lichen.
- RoadFrost (C3_01, C3_04): near-black flagstones, snow in the joints: the dark band on a pale field.
- RoadGully (C3_02): hard trodden snow, the pale track on the gully's floor.
- RoadIce (C3_03): scored grey ice with dark grit trodden in.
- RoadScree (C3_05): broken pale stone, the light band across the black slate.

Run: blender --background --factory-startup --python Tools/Blender/build_env_north_looks.py -- --preview <dir>
     [--only SnowField,RoadFrost] [--norender] [--size 1024]
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
import numpy as np  # noqa: E402

import common as C  # noqa: E402
import env_kit as E  # noqa: E402
import env_kit2 as K  # noqa: E402
from env_kit import bn, ss, mix, rgb  # noqa: E402

CONT = K.Continent("NorthernCrown", "North", {"SnowField": 8.0, "GullySnow": 8.0, "FloeIce": 4.0, "ClearIce": 4.0,
                                              "Sastrugi": 8.0, "SlateBed": 3.0, "RoadFrost": 2.0, "RoadGully": 2.0, "RoadScree": 2.0, "RoadIce": 2.0})

BLUE = (0.3, 0.42, 0.58)
DEEP = (0.04, 0.12, 0.2)
WHITE = (0.74, 0.78, 0.84)


def streaks(n, seed, along, across):
    """Wrapped noise drawn out along u: at most `along` waves per tile that way, `across` = (lo, hi) waves over v."""
    f = np.fft.fft2(np.random.default_rng(seed).standard_normal((n, n)))
    ky, kx = np.abs(np.fft.fftfreq(n) * n)[:, None], np.abs(np.fft.fftfreq(n) * n)[None, :]
    keep = (ky >= across[0]) * (ky <= across[1]) * np.exp(-(kx / along) ** 2)
    a = np.fft.ifft2(f * keep).real
    return a / (2.2 * a.std())


def snow_field(n):
    """Clean dry snow in broad soft dunes: nearly white, the backs of the dunes in clear blue, no cracks and no grit."""
    u, v = E.coords(n)
    warp = 0.75 * bn(n, 1, 4, 4011) + 0.2 * bn(n, 5, 12, 4012)
    slow = bn(n, 1, 2, 4010)
    ph = (4 * v + u + warp) % 1.0
    dune = np.where(ph < 0.72, ss(0, 0.72, ph), 1 - ss(0.72, 1.0, ph))
    live = ss(-0.25, 0.55, bn(n, 1, 6, 4013))
    lee = ss(0.7, 0.82, ph) * (1 - ss(0.9, 1.0, ph)) * live
    comb = 0.5 + 0.5 * np.sin((v * 44 + 10 * u + 2.6 * bn(n, 1, 6, 4018)) * 2 * math.pi)
    g, gv = E.grains(n, 500, 4015, 0.5, radius=0.34)
    spark = g * (gv < 0.05)
    h = 0.05 * dune * live + 0.0015 * comb + 0.0012 * bn(n, 50, 220, 4017)
    col = rgb((0.83, 0.845, 0.865), n) * (0.95 + 0.05 * dune * live + 0.02 * comb + 0.035 * slow)[..., None]
    col = mix(col, rgb((0.6, 0.7, 0.86), n), 0.8 * lee)
    col = mix(col, rgb((0.74, 0.79, 0.87), n), 0.5 * ss(0.1, 0.9, -slow))
    col = mix(col, rgb((0.93, 0.93, 0.92), n), 0.7 * ss(0.5, 0.75, ph) * (1 - lee) * live)
    smooth = np.clip(0.12 + 0.35 * spark, 0.03, 1)
    return dict(albedo=col, height=h, smooth=smooth, dust=spark, ao=E.cavity_ao(h, 6, 0.01))


def gully_snow(n):
    """The gullies' own bedrock: dark blue slate in steps, like the lines on a map; snow lies only on the ledges."""
    u, v = E.coords(n)
    # The steps break at the joints: every block of slate sits a little higher or lower than its neighbour.
    _, e, val, _ = E.voronoi(n, 4, 4025, jitter=1.0, warp=0.1, stretch=(1, 2))
    _, e2, val2, _ = E.voronoi(n, 14, 4029, jitter=1.0, warp=0.1)
    warp = 0.35 * bn(n, 1, 3, 4021) + 0.5 * (val - 0.5) + 0.06 * (val2 - 0.5) + 0.04 * bn(n, 14, 40, 4020)
    phase = 4 * v + warp
    band = phase % 1.0
    drop = ss(0.0, 0.1, band) * (1 - ss(0.93, 1.0, band))
    # Long drifts packed against the foot of a step: they thin out and end along the ledge, with a blown, ragged lee side.
    width = 0.05 + 0.34 * bn(n, 1, 4, 4023) + 0.045 * bn(n, 10, 40, 4022) + 0.03 * bn(n, 40, 120, 4024)
    snow = ss(0.0, 0.1, band - 0.9 + width) * (1 - ss(0.9, 0.965, band)) * ss(0.0, 0.06, width)
    shadow = 1 - ss(0.0, 0.34, band)
    leaf = (phase * 9 + 0.25 * bn(n, 4, 20, 4028)) % 1.0
    leaf_edge = ss(0.7, 0.95, leaf) * (1 - snow)
    joint = np.maximum(1 - ss(0.0, 0.035, e), 0.6 * (1 - ss(0.0, 0.03, e2))) * (1 - snow)
    h = 0.05 * band * drop + 0.004 * leaf_edge + 0.01 * snow - 0.006 * joint + 0.001 * bn(n, 50, 200, 4027)
    col = rgb((0.25, 0.265, 0.31), n) * (0.86 + 0.2 * val2 + 0.1 * leaf_edge)[..., None]
    col = mix(col, rgb((0.12, 0.145, 0.21), n), 0.7 * shadow)
    col = mix(col, rgb((0.12, 0.135, 0.18), n), 0.7 * joint)
    col = mix(col, rgb((0.58, 0.585, 0.6), n), 0.92 * snow)
    smooth = np.clip(0.28 + 0.1 * leaf_edge - 0.18 * snow, 0.03, 1)
    return dict(albedo=col, height=h, smooth=smooth, dust=snow * 0.3, ao=E.cavity_ao(h, 8, 0.012))


def floe_ice(n):
    d1, e, val, _ = E.voronoi(n, 4, 4031, jitter=0.9, warp=0.2)
    seam = 1 - ss(0.0, 0.075, e)
    core = 1 - ss(0.0, 0.016, e)
    _, e2, v2, _ = E.voronoi(n, 11, 4032, jitter=0.95, warp=0.3)
    hair = (1 - ss(0.0, 0.016, e2)) * (bn(n, 1, 4, 4033) > 0.0)
    frost = ss(-0.5, 0.75, bn(n, 2, 6, 4034) + 0.5 * (val - 0.5))
    fern = ss(0.35, 0.75, bn(n, 12, 46, 4035)) * frost
    bub, bv = E.grains(n, 90, 4036, 0.35, radius=0.35)
    rubble, rv = E.grains(n, 60, 4037, 0.6, radius=0.42)
    h = (0.01 * (val - 0.5) + 0.016 * seam * (0.6 + 0.6 * rubble) - 0.012 * core - 0.002 * hair + 0.003 * fern
         + 0.006 * bn(n, 1, 3, 4038))
    col = rgb((0.42, 0.56, 0.66), n) * (0.8 + 0.36 * val)[..., None]
    col = mix(col, rgb((0.26, 0.43, 0.56), n), 0.45 * (1 - frost))
    col = mix(col, rgb((0.64, 0.73, 0.79), n), 0.5 * fern + 0.2 * frost)
    col = mix(col, rgb((0.76, 0.83, 0.87), n), np.clip(seam * (0.5 + 0.5 * rubble), 0, 1) * 0.9)
    col = mix(col, rgb((0.6, 0.72, 0.8), n), 0.6 * hair)
    col = mix(col, rgb((0.08, 0.2, 0.3), n), core * 0.85)
    col = mix(col, rgb((0.56, 0.7, 0.78), n), 0.5 * bub * (bv < 0.4) * (1 - frost))
    smooth = np.clip(0.62 - 0.45 * frost - 0.4 * seam, 0.08, 0.8)
    return dict(albedo=col, height=h, smooth=smooth, dust=fern * 0.5, ao=E.cavity_ao(h, 5, 0.008))


def clear_ice(n):
    d1, e, val, _ = E.voronoi(n, 3, 4041, jitter=0.95, warp=0.14)
    crack = 1 - ss(0.0, 0.012, e)
    # A fracture sheet leans away from its crack: white on one side, fading into the depth.
    sheet = np.exp(-e / 0.055) * ss(-0.35, 0.45, bn(n, 2, 6, 4042))
    _, e2, v2, _ = E.voronoi(n, 9, 4043, jitter=0.95, warp=0.12)
    hair = (1 - ss(0.0, 0.012, e2)) * (v2 < 0.5)
    sheet2 = np.exp(-e2 / 0.06) * (v2 < 0.22) * 0.6
    u, v = E.coords(n)
    bub, bv = E.grains(n, 54, 4044, 0.6, radius=0.3)
    string = ss(0.45, 0.8, bn(n, 2, 5, 4045))
    bub = bub * string
    depth = bn(n, 1, 4, 4046)
    h = 0.004 * bn(n, 1, 3, 4047) - 0.005 * crack - 0.0015 * hair + 0.0006 * bn(n, 60, 200, 4048)
    col = rgb((0.05, 0.16, 0.25), n) * (1.0 + 0.45 * depth)[..., None]
    col = mix(col, rgb((0.11, 0.33, 0.43), n), 0.6 * ss(0.1, 0.9, depth))
    col = mix(col, rgb((0.42, 0.62, 0.72), n), np.clip(sheet * 0.75 + sheet2 * 0.5, 0, 1) * 0.8)
    col = mix(col, rgb((0.68, 0.8, 0.86), n), np.clip(crack + hair * 0.55, 0, 1))
    col = mix(col, rgb((0.5, 0.7, 0.8), n), np.clip(bub * 1.3, 0, 1) * 0.75)
    smooth = np.clip(0.86 - 0.35 * crack - 0.2 * hair - 0.1 * sheet, 0.1, 0.9)
    return dict(albedo=col, height=h, smooth=smooth, dust=np.clip(bub, 0, 1) * 0.4, ao=E.cavity_ao(h, 4, 0.006))


def sastrugi(n):
    """Bare old ice, polished by the wind: cold grey and dull, a few long snow tails all one way, scour lines between."""
    fade = 0.6 * bn(n, 1, 5, 4056)
    long1 = streaks(n, 4051, 3.0, (3, 13))
    long2 = streaks(n, 4052, 11.0, (20, 80))
    body = long1 + 0.22 * long2 + fade
    tail = ss(0.62, 0.86, body)
    edge = ss(0.2, 0.62, body) * (1 - tail)
    scour = streaks(n, 4053, 5.0, (30, 120))
    _, e, val, _ = E.voronoi(n, 6, 4054, jitter=0.95, warp=0.15)
    crack = (1 - ss(0.0, 0.014, e)) * (1 - tail)
    sheet = np.exp(-e / 0.05) * (val < 0.5) * (1 - tail)
    depth = bn(n, 1, 4, 4055)
    h = 0.016 * tail + 0.002 * scour - 0.006 * crack + 0.004 * depth
    col = rgb((0.25, 0.29, 0.315), n) * (1 + 0.16 * depth + 0.1 * (val - 0.5) + 0.12 * scour)[..., None]
    col = mix(col, rgb((0.43, 0.49, 0.5), n), 0.5 * sheet + 0.35 * edge)
    col = mix(col, rgb((0.09, 0.12, 0.135), n), 0.8 * crack)
    col = mix(col, rgb((0.57, 0.605, 0.63), n), tail * 0.92)
    smooth = np.clip(0.66 - 0.55 * tail - 0.1 * scour, 0.05, 0.8)
    return dict(albedo=col, height=h, smooth=smooth, dust=tail * 0.4, ao=E.cavity_ao(h, 5, 0.008))


def slate_bed(n):
    u, v = E.coords(n)
    d1, e, val, _ = E.voronoi(n, 4, 4061, jitter=1.0, warp=0.12, stretch=(1, 2))
    crack = 1 - ss(0.0, 0.05, e)
    tilt = (val * 5).astype(int) / 5.0
    leaf = (u * 26 + 1.5 * bn(n, 1, 4, 4062) + val * 5) % 1.0
    leaf_edge = ss(0.8, 1.0, leaf)
    _, fe, fv, _ = E.voronoi(n, 13, 4063, jitter=1.0, warp=0.15)
    chip = (1 - ss(0.0, 0.04, fe)) * (fv < 0.35)
    snow = np.clip(ss(0.0, 0.4, 0.5 * crack + 0.3 * (1 - tilt) + 0.6 * bn(n, 2, 6, 4064) - 0.55), 0, 1)
    g, gv = E.grains(n, 120, 4065, 0.5, radius=0.4)
    lichen = ss(0.2, 0.6, bn(n, 3, 10, 4066)) * (0.35 + 0.65 * g) * (1 - snow)
    h = 0.02 * tilt + 0.004 * leaf_edge * (1 - snow) - 0.012 * crack * (1 - 0.7 * snow) - 0.002 * chip + 0.006 * snow \
        + 0.001 * bn(n, 50, 200, 4067)
    col = rgb((0.125, 0.125, 0.145), n) * (0.72 + 0.55 * val + 0.12 * leaf_edge)[..., None]
    col = mix(col, rgb((0.19, 0.19, 0.215), n), 0.6 * leaf_edge * (1 - crack))
    col = mix(col, rgb((0.04, 0.045, 0.06), n), np.clip(crack + 0.6 * chip, 0, 1) * 0.9)
    col = mix(col, rgb((0.36, 0.15, 0.09), n), np.clip(lichen, 0, 1) * 0.75)
    col = mix(col, rgb((0.48, 0.52, 0.6), n), snow * 0.85)
    smooth = np.clip(0.26 + 0.12 * leaf_edge - 0.16 * snow, 0.04, 1)
    return dict(albedo=col, height=h, smooth=smooth, dust=snow * g * (gv < 0.1), ao=E.cavity_ao(h, 6, 0.008))


def road_gully(n):
    """The floor of a gully: snow trodden to a hard pale track, bruised blue by claws, pressed ruts along it."""
    u, v = E.coords(n)
    tread = bn(n, 2, 8, 4091)
    dents, dv = E.grains(n, 22, 4092, 0.75, radius=0.4)
    dents2, _ = E.grains(n, 46, 4093, 0.6, radius=0.4)
    score = E.scratches(n, 90, 4094)
    grit, gv = E.grains(n, 150, 4095, 0.35, radius=0.36)
    h = 0.006 * tread - 0.012 * dents - 0.005 * dents2 - 0.003 * score + 0.0012 * bn(n, 50, 200, 4096)
    col = rgb((0.74, 0.735, 0.73), n) * (1 + 0.07 * tread)[..., None]
    col = mix(col, rgb((0.5, 0.53, 0.6), n), np.clip(0.7 * dents + 0.4 * dents2, 0, 1))
    col = mix(col, rgb((0.42, 0.44, 0.5), n), 0.6 * score)
    col = mix(col, rgb((0.2, 0.2, 0.23), n), grit * (gv < 0.4) * 0.7)
    smooth = np.clip(0.2 + 0.12 * dents, 0.04, 1)
    return dict(albedo=col, height=h, smooth=smooth, dust=grit * 0.1, ao=E.cavity_ao(h, 5, 0.008))


def road_scree(n):
    """The col's road: broken pale stone and frost trodden flat. Warm light grey, so it lies clear of the black slate."""
    _, e, val, _ = E.voronoi(n, 13, 4101, jitter=1.0, warp=0.08)
    _, e2, val2, _ = E.voronoi(n, 34, 4102, jitter=1.0, warp=0.05)
    stone = ss(0.0, 0.09, e)
    chip = ss(0.0, 0.1, e2)
    big = val > 0.45
    top = np.where(big, stone, chip * 0.6)
    tone = np.where(big, val, val2)
    frost = ss(0.1, 0.7, bn(n, 2, 7, 4103))
    score = E.scratches(n, 120, 4104)
    h = 0.012 * top + 0.004 * (tone - 0.5) + 0.0012 * bn(n, 50, 200, 4105)
    col = rgb((0.56, 0.52, 0.47), n) * (0.8 + 0.36 * tone)[..., None]
    col = mix(col, rgb((0.36, 0.33, 0.31), n), 0.75 * (1 - top))
    col = mix(col, rgb((0.7, 0.71, 0.73), n), 0.45 * frost + 0.3 * score)
    smooth = np.clip(0.16 + 0.1 * top, 0.04, 1)
    return dict(albedo=col, height=h, smooth=smooth, dust=frost * 0.2, ao=E.cavity_ao(h, 5, 0.008))


def road_frost(n):
    d1, edge, val, _ = E.voronoi(n, 3, 4071, jitter=0.85, warp=0.12)
    joint = 1 - ss(0.0, 0.03, edge)
    bevel = ss(0.02, 0.1, edge)
    _, e2, _, _ = E.voronoi(n, 10, 4072, warp=0.25)
    crack = (1 - ss(0.0, 0.018, e2)) * (bn(n, 1, 4, 4073) > 0.25) * bevel
    leaf = 0.5 + 0.5 * np.sin((E.coords(n)[1] * 15 + 1.1 * bn(n, 1, 4, 4074) + val * 3) * 2 * math.pi)
    scuff = E.scratches(n, 60, 4075)
    blown = ss(0.0, 0.5, (1 - ss(0.0, 0.11, edge)) + 0.35 * bn(n, 3, 9, 4076) - 0.25) * (0.28 + 0.72 * ss(-0.05, 0.4, bn(n, 1, 3, 4069)))
    g, gv = E.grains(n, 300, 4077, 0.5, radius=0.38)
    rime = g * ss(0.35, 0.8, bn(n, 2, 6, 4078)) * 0.6
    h = (0.011 * bevel + 0.004 * (val - 0.5) - 0.01 * joint - 0.003 * crack + 0.0012 * leaf + 0.003 * blown
         + 0.0012 * bn(n, 40, 160, 4079))
    col = rgb((0.125, 0.14, 0.175), n) * (0.85 + 0.35 * (val - 0.5) + 0.1 * leaf)[..., None]
    col = mix(col, rgb((0.05, 0.055, 0.07), n), 0.8 * crack)
    col = mix(col, rgb((0.24, 0.26, 0.31), n), 0.45 * scuff)
    col = mix(col, rgb((0.42, 0.48, 0.56), n), rime)
    col = mix(col, rgb((0.45, 0.5, 0.58), n), np.clip(blown, 0, 1) * 0.85)
    smooth = np.clip(0.34 - 0.2 * blown + 0.14 * scuff, 0.05, 1)
    return dict(albedo=col, height=h, smooth=smooth, dust=blown * 0.3, ao=E.cavity_ao(h, 5, 0.006))


def road_ice(n):
    u, v = E.coords(n)
    d1, edge, val, _ = E.voronoi(n, 3, 4081, jitter=0.9, warp=0.2)
    crack = 1 - ss(0.0, 0.016, edge)
    rim = (1 - ss(0.016, 0.07, edge))
    score = E.scratches(n, 220, 4082)
    grit, gv = E.grains(n, 130, 4083, 0.7, radius=0.4)
    trod = ss(-0.25, 0.55, bn(n, 2, 8, 4084))
    frost = ss(0.2, 0.8, bn(n, 3, 12, 4085)) * (1 - trod * 0.6)
    h = 0.004 * (val - 0.5) - 0.008 * crack + 0.005 * rim - 0.002 * score + 0.004 * grit * trod + 0.004 * bn(n, 1, 4, 4086)
    col = rgb((0.2, 0.24, 0.29), n) * (0.88 + 0.28 * val)[..., None]
    col = mix(col, rgb((0.13, 0.14, 0.17), n), 0.6 * trod)
    col = mix(col, rgb((0.05, 0.055, 0.07), n) * (0.7 + 0.9 * gv)[..., None], grit * trod * 0.85)
    col = mix(col, rgb((0.45, 0.53, 0.6), n), np.clip(score * 0.7 + frost * 0.5, 0, 1))
    col = mix(col, rgb((0.54, 0.63, 0.7), n), rim * 0.7)
    col = mix(col, rgb((0.03, 0.08, 0.13), n), crack)
    smooth = np.clip(0.5 - 0.3 * trod - 0.2 * frost + 0.08 * score, 0.06, 0.8)
    return dict(albedo=col, height=h, smooth=smooth, dust=frost * 0.3, ao=E.cavity_ao(h, 5, 0.006))


SETS = {"SnowField": snow_field, "GullySnow": gully_snow, "FloeIce": floe_ice, "ClearIce": clear_ice,
        "Sastrugi": sastrugi, "SlateBed": slate_bed, "RoadFrost": road_frost, "RoadGully": road_gully, "RoadScree": road_scree, "RoadIce": road_ice}


def main():
    C.reset_scene()
    args = C.cli_args()
    out = args.get("preview") or os.path.join(C.REPO, "ArtSource", "Previews", "C3F8a", "Tiling")
    os.makedirs(out, exist_ok=True)
    K.run_materials(CONT, SETS, out, size=int(args.get("size", 1024)), only=args.get("only"),
                    render=not args.get("norender"), world=(0.03, 0.035, 0.045))


if __name__ == "__main__":
    main()
