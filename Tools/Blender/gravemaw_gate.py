"""Round 33: Gravemaw's gate-crossing clips (Remco: "the Gravemaw animation on the gate looks very odd, the body moves
as if it stands on flat ground"). Imported by build_gravemaw_mech.py, which keys them with the other mechanic clips.

The spine rides an arch over the gate (the round-14 machinery: nodes ride a path in the forward-up plane). The spades
follow `gate_kit.FootPlan`s and the legs `gate_kit.plan_steps` on the real gate surfaces (Gate_G2 measured, see
gate_kit), in model units (the boss plays at 0.8, the gate at 1.0):

Round FB1 (Remco 2026-12-09: lying on the beam and pushing read as humping): the loop is a rear-up-and-maul.

- `Gate_Mount`: from the road in front (gate centre `MOUNT_GATE_F` ahead), it rears against the gate, braces its
  spades on the crowns' near faces, sets them on the crown tops, heaves its chest up over the beam (every leg stays on
  the near ground) and slams both spades down on the crowns: the first weight. Ends in Gate_Straddle_Loop frame 0 with
  the pivot on the gate centre.
- `Gate_Straddle_Loop` (the name stays, the game reads it): reared up against the gate, all six legs planted on the
  near ground, the chest above the beam and the belly clear of it, the spades on the crown tops. The body behind the
  shoulders stands still; two different blows per loop, each a `weight` event: at `WEIGHT[0]` both spades are raised
  high and slammed down on the crowns, at `WEIGHT[1]` the head rears back, the maw opens wide, comes down and clamps on
  the beam with a short sideways shake.
- `Gate_Dismount`: it throws its chest onto the beam (the last weight), pours head first down the far side, the spades
  catch the ground, the legs scramble over the crowns and the tail slides off the beam. Ends in the Crawl pose
  `end_offset_forward_m` past the gate centre.

Gate space: x across, up, forward with the gate's road centre at forward 0; Gate_Mount's pivot starts MOUNT_GATE_F
before it (`shift`).
"""

import math

from mathutils import Vector

import build_gravemaw as BG
import deep_kit as DK
import boss_mech_kit as M
import gate_kit as GK
from boss_mech_kit import ease, pulse
from common import G

R = math.radians
HB = GK.m(GK.BEAM_TOP)            # 1.464: the beam top in model metres
CROWN = GK.m(GK.CROWN_TOP)        # 1.5: the crown tops
CROWN_XM = 1.25                   # where a foot stands on a crown (model x; the flat top spans 1.1..1.4)
FACE = GK.m(GK.PYLON_FACE)        # 0.244: the pylons' faces along the road
MOUNT_GATE_F = 3.2                # the gate centre ahead of Gate_Mount's starting pivot (maw tip 0.2 short of the beam)
BELLY = -0.04                     # the path's apex this far below the beam top: negative, the chords over the fold
#                                   dip the belly, so the path is raised

# Feet on the gate (gate space, L side; R mirrors x).
ARM_CROWN = G(-CROWN_XM, CROWN, 0.02)     # round FB1: a spade tip standing on a crown top (the loop's rest)
CROWN_FACE = GK.m(GK.CROWN_FACE) + 0.07   # 0.36: a foot pressed on a crown's face (the face at 0.29, the foot is thick)

BASE_SAG = 0.0575                 # model metres the gate is pressed down while it leans on the crowns (burden 0.15)
PUSH_SAG = 0.2225                 # extra at a blow (0.28 in all: burden 0.73, as before round FB1)

STRADDLE_FRAMES = 96
WEIGHT = (22, 70)                 # the two blows of Gate_Straddle_Loop
MOUNT_FRAMES = 168
MOUNT_BELLY = 146                 # the first weight (both spades slam the crowns; the name is from round 33)
DISMOUNT_FRAMES = 150


def arch_path(shift=0.0, apex=None, height=1.0):
    """The surface the belly rides over the gate (forward, up), gate centre at `shift`; `height` scales it (0 = flat
    ground, while it rears up to the gate)."""
    return DK.PathFZ([(f + shift, z * height) for f, z in arch_profile(apex)], anchor="start", smooth=False)


def arch_profile(apex=None):
    """arch_path's (forward, up) samples, gate centre at 0."""
    a = HB - BELLY if apex is None else apex
    # Near side: a long ramp (the body is hauled up from behind, the tail drags); a tight fold over the beam (the
    # weight hangs on it); far side: a steep drop (the front pours down to the claws).
    pts = [(-20.0, 0.0), (-2.4, 0.0), (-1.75, 0.16), (-1.15, 0.62), (-0.55, 1.14), (-0.22, a - 0.07), (0.0, a),
           (0.2, a - 0.1), (0.5, 1.02), (0.9, 0.5), (1.35, 0.12), (2.0, 0.0), (20.0, 0.0)]
    return GK.monotone_samples(pts, step=0.05)


def u_at(path, f_target):
    """Arc parameter where the path reaches forward `f_target` (on its rising part from the start)."""
    lo, hi = -40.0, 60.0
    for _ in range(60):
        mid = (lo + hi) * 0.5
        if path.at(mid)[0] < f_target:
            lo = mid
        else:
            hi = mid
    return (lo + hi) * 0.5


def far_excess(path):
    """u - forward on the far flat (the arch's extra arc length)."""
    u = u_at(path, 30.0)
    return u - path.at(u)[0]


def pose(poser, pos, ups, jaw, arms, legs, arm_dirs=None, debris=None):
    """BG.assemble with the spades turned along `arm_dirs` (hooked over a crown, dug into the ground)."""
    sp = BG.assemble(poser, pos, ups, jaw, arms, legs, debris)
    if arm_dirs:
        for side, lg in BG.ARMS.items():
            if side not in arm_dirs:
                continue
            root = DK.carried(poser, sp, "Seg_1", lg.root)
            body_rot = sp["Seg_1"]["abs"].to_3x3() @ poser.rest["Seg_1"].to_3x3().inverted()
            pole = swung_pole(lg, body_rot, root, arms[side], arm_dirs[side])
            # Round 19: the spade only swings off the forearm (its roll no longer comes from the elbow plane, whose
            # normal it lay close to while it went from the crown to the far ground: 115 degree spins in three frames).
            sp.update(lg.pose(poser, root, arms[side], pole, arm_dirs[side], foot_roll="swing"))
    return sp


def swung_pole(lg, body_rot, root, foot, foot_dir):
    """The arm's pole turned with its reach: the carried rest pole swung the shortest way from the carried rest reach
    (shoulder -> wrist) onto the reach now, so it keeps its rest angle to the reach line instead of lining up with it
    when the spade reaches up over a crown and down to the far ground (the elbow then orbits the reach)."""
    wrist = foot - Vector(foot_dir).normalized() * lg.lengths[2]
    rest_reach = body_rot @ (lg.rest_points[2] - lg.rest_points[0])
    return rest_reach.rotation_difference(wrist - root) @ (body_rot @ lg.pole)


def side_x(p, side):
    """A left-side point mirrored to `side`."""
    return Vector((p.x if side == "L" else -p.x, p.y, p.z))


def fwd(p, d):
    return p + G(0, 0, d)


DIG = {"L": G(0.12, -0.75, 0.62).normalized(), "R": G(-0.12, -0.75, 0.62).normalized()}


def leg_keys():
    return list(BG.LEGS.keys())


# ---------------------------------------------------------------------------------------------------------------
# Gate_Straddle_Loop
# ---------------------------------------------------------------------------------------------------------------

SLAM_UP = (4, 18)                 # blow 1: the spades wind up over these frames, strike in the 4 before WEIGHT[0]
BITE_UP = (52, 66)                # blow 2: the head rears back and the maw opens, strikes in the 4 before WEIGHT[1]
HOLD = 10                         # frames a blow is held on the gate before the slow lift
SHOULDER_F = -1.15                # where the shoulder joints stand, forward of the gate centre (behind the beam)
MAUL_HEAD = R(4)                  # the head hangs this far down over the beam at rest
SLAM_LIFT = 0.95                  # the spade tips rise this far above the crowns
BITE_NOD = R(28)                  # the head comes down this far past its rest at the bite
BITE_DIP = 0.08                   # and the chest with it
FRONT = (1.0, 0.82, 0.38, 0.06)   # how much of a chest lift the head, the collar and the next two joints take: the
#                                   body behind them stands still (no rhythmic middle, round FB1)


def hit(a, b, f):
    """0 before a, 1 from b, accelerating in between: a blow lands at full speed (an ease would brake it)."""
    return min(max((f - a) / (b - a), 0.0), 1.0) ** 2


def blow(f, up, e, hold=HOLD, lift=16):
    """(wind-up, impact) of a blow at frame e: the wind-up rises over `up` and is spent in the strike; the impact is
    full at e, held `hold` frames and let go over `lift`."""
    strike = hit(up[1], e, f)
    return ease(up[0], up[1], f) * (1 - strike), strike * (1 - ease(e + hold, e + hold + lift, f))


def straddle_sag(f):
    """Model metres the gate is pressed down at frame f of the loop: its leaning weight, and at each blow the full
    push within three frames, let go over twenty."""
    s = BASE_SAG
    for e in WEIGHT:
        s += PUSH_SAG * hit(e - 3, e, f) * (1 - ease(e, e + 20, f))
    return s


def maul_profile(height=1.0):
    """The line its belly rides while it is reared up against the gate (forward, up), gate centre at 0: flat on the
    near road, a steep ramp up before the pylons and level high above the beam (the belly never comes near it)."""
    pts = [(-20.0, 0.0), (-3.1, 0.0), (-2.6, 0.08), (-2.1, 0.42), (-1.6, 0.9), (-1.2, 1.22), (-0.7, 1.4),
           (0.0, 1.5), (20.0, 1.5)]
    return [(f, z * height) for f, z in GK.monotone_samples(pts, step=0.05)]


def height_at(samples, f):
    """Height of a sampled profile at forward f."""
    lo, hi = 0, len(samples) - 1
    while hi - lo > 1:
        mid = (lo + hi) // 2
        if samples[mid][0] <= f:
            lo = mid
        else:
            hi = mid
    (f0, z0), (f1, z1) = samples[lo], samples[hi]
    return z0 + (z1 - z0) * min(max((f - f0) / max(f1 - f0, 1e-9), 0.0), 1.0)


def blend_path(a, b, k, shift=0.0):
    """A path k of the way from profile a to profile b (heights mixed at the same forward)."""
    grid = [-20.0] + [-4.0 + 0.05 * i for i in range(161)] + [20.0]
    return DK.PathFZ([(f + shift, height_at(a, f) * (1 - k) + height_at(b, f) * k) for f in grid], anchor="start",
                     smooth=False)


def maul_path(shift=0.0, height=1.0):
    return DK.PathFZ([(f + shift, z) for f, z in maul_profile(height)], anchor="start", smooth=False)


def d_maul(path, gate_f=0.0):
    """The travel that stands the shoulders SHOULDER_F from the gate centre on `path`."""
    lo, hi = -12.0, 6.0
    for _ in range(50):
        mid = (lo + hi) * 0.5
        pf, pz, tf, tz = path.at(BG.NODES[1][0] - 0.1 + mid)
        if pf - tz * 0.5 < gate_f + SHOULDER_F:      # the joint sits 0.5 off the belly line, along its normal
            lo = mid
        else:
            hi = mid
    return (lo + hi) * 0.5


def maul_body(path, D, lift=0.0, head=0.0, shake=0.0, tail=0.0):
    """Spine nodes reared up on `path`. lift: the chest and head raised (< 0: dropped), taken by the front joints only
    (FRONT); head: the head node turned down (> 0) about the collar; shake: the head end thrown sideways; tail: the
    tail end swung sideways."""
    pos, ups = DK.ride(path, BG.NODES, D)
    for j, wgt in enumerate(FRONT):
        pos[j] = pos[j] + Vector((shake * wgt * wgt, 0, lift * wgt))
    for j, wgt in ((6, 0.2), (7, 0.55), (8, 1.0)):
        pos[j] = pos[j] + Vector((tail * wgt, 0, 0))
    if head:
        pos[0] = GK.rot_about(pos[0], pos[1], Vector((1, 0, 0)), head)
    return pos, ups


REARED = (1,)                     # the leg pairs off the ground while it is reared up: held up as claws
CLAW = (0.22, -0.34, 0.42)        # where a raised foot hangs from its hip (out, up, forward), carried by the body


def claw_point(poser, spine, key, twitch=0.0):
    """A raised foot: carried by its segment, so it rides the chest; `twitch` flicks it forward and up."""
    lg = BG.LEGS[key]
    return DK.carried(poser, spine, BG.LEG_SEGS[key[1]][0],
                      lg.root + G(CLAW[0] * SIDE_X[key[0]], CLAW[1] + 0.1 * twitch, CLAW[2] + 0.12 * twitch))


def maul_legs(poser, path, D):
    """The planted feet of the reared pose: the two hind pairs on the near road, just ahead of their hips and a little
    wide (their hips ride the still part of the body, so the feet never move in the loop)."""
    pos, ups = maul_body(path, D)
    tmp = spine_only(poser, pos, ups)
    legs = {}
    for key, lg in BG.LEGS.items():
        if key[1] in REARED:
            continue
        hip = DK.carried(poser, tmp, BG.LEG_SEGS[key[1]][0], lg.root)
        legs[key] = G(SIDE_X[key[0]] * 1.12, 0.0, -hip.y + 0.06)
    return legs


MAUL_LEGS = {}


def maul_state(f):
    """The loop's motion at frame f: chest lift, head angle, jaw, sideways shake, tail swing, per-spade lift."""
    up1, hit1 = blow(f, SLAM_UP, WEIGHT[0])
    up2, hit2 = blow(f, BITE_UP, WEIGHT[1])
    lift = 0.3 * up1 - 0.06 * hit1 + 0.2 * up2 - BITE_DIP * hit2
    head = MAUL_HEAD - R(16) * up1 + R(9) * hit1 - R(26) * up2 + BITE_NOD * hit2
    # The maw: a snarl at the slam; wide open on the way down to the beam, shut on it at the bite.
    gape = ease(BITE_UP[0] + 2, BITE_UP[1], f) * (1 - hit(WEIGHT[1] - 2, WEIGHT[1] + 1, f))
    jaw = R(7) + R(15) * up1 + R(5) * hit1 + R(45) * gape + R(9) * hit2
    g = f - WEIGHT[1]
    shake = 0.11 * math.sin(2 * math.pi * g / 5.0) * ease(0, 1, g) * (1 - ease(6, HOLD + 2, g)) if g > 0 else 0.0
    # The tail lashes once after each blow and hangs still in between (never in time with the body).
    tail = sum(0.16 * math.sin(2 * math.pi * (f - e) / 22.0) * ease(e, e + 3, f) * (1 - ease(e + 8, e + 22, f))
               for e in WEIGHT)
    return lift, head, jaw, shake, tail, up1, hit1


def straddle_arms(f):
    """Spades: both rise high over the crowns and slam down on them at the first blow, and grip them through the
    bite."""
    sag = straddle_sag(f)
    up1, _ = blow(f, SLAM_UP, WEIGHT[0])
    arms, dirs = {}, {}
    for side in ("L", "R"):
        home = side_x(ARM_CROWN, side) - Vector((0, 0, sag))
        # Up, back towards the shoulder and a little out; the left leads by a hair so the pair is not a stamp.
        u = min(1.0, up1 * (1.06 if side == "L" else 1.0))
        arms[side] = home + side_x(G(-0.1, SLAM_LIFT, -0.3), side) * u
        dirs[side] = DIG[side].lerp(side_x(G(0.0, 0.35, 0.94), side).normalized(), u).normalized()
    return arms, dirs


def straddle_spec_at(poser, path, D_s, f):
    if not MAUL_LEGS:
        MAUL_LEGS.update(maul_legs(poser, path, D_s))
    lift, head, jaw, shake, tail, up1, hit1 = maul_state(f)
    pos, ups = maul_body(path, D_s, lift=lift, head=head, shake=shake, tail=tail)
    arms, dirs = straddle_arms(f)
    legs = dict(MAUL_LEGS)
    tmp = spine_only(poser, pos, ups)
    up2, hit2 = blow(f, BITE_UP, WEIGHT[1])
    for key in BG.LEGS:
        if key[1] in REARED:
            # The raised claws spread with the wind-up and snatch at each blow.
            legs[key] = claw_point(poser, tmp, key, twitch=0.6 * (up1 + up2) - 0.5 * (hit1 + hit2))
    return pose(poser, pos, ups, jaw, arms, legs, dirs)


def straddle():
    path = maul_path()
    D_s = d_maul(path)

    def fn(poser):
        PLANTED["Straddle"] = straddle_planted()

        def spec(t, f):
            return straddle_spec_at(poser, path, D_s, f)
        return STRADDLE_FRAMES, spec, True
    curve = [round(GK.burden_for_sag(straddle_sag(f)), 3) for f in range(STRADDLE_FRAMES + 1)]
    facts = {"loop": True, "weight_frames": list(WEIGHT), "impact_frame": WEIGHT[0],
             "pivot": "the gate's road centre on the ground (beam centre straight above it), facing over the gate",
             "end_offset_forward_m": 0.0, "end_offset_up_m": 0.0,
             "gate_burden": curve, "base_sag_model_m": BASE_SAG, "push_sag_model_m": BASE_SAG + PUSH_SAG,
             "blows": {"spades_on_crowns": WEIGHT[0], "maw_on_beam": WEIGHT[1]},
             "note": "in place, reared up against the gate (round FB1); set Tower.SetBurden(gate_burden[frame]) each "
                     "frame (TowerDisplacementView: the beam top drops 0.307 x burden world), structure hit / camera "
                     "kick at weight_frames: the first is both spades on the crowns (x +-1.0 world, crown top), the "
                     "second the maw on the middle of the beam"}
    return fn, facts


def marker_of(key):
    """IK marker bone of an arm side ('L') or a leg key (('L', 1))."""
    return f"IK_Arm_{key}" if isinstance(key, str) else f"IK_Leg_{key[0]}{key[1]}"


def straddle_planted():
    """QA: which feet stand at each loop frame (both spades are up from the wind-up to the slam of the first blow; the
    raised pair never stands; the hind pairs stand on the road all loop long)."""
    out = {marker_of(side): [not (SLAM_UP[0] < f < WEIGHT[0]) for f in range(STRADDLE_FRAMES + 1)]
           for side in ("L", "R")}
    out.update({marker_of(key): [False] * (STRADDLE_FRAMES + 1) for key in BG.LEGS if key[1] in REARED})
    return out


# ---------------------------------------------------------------------------------------------------------------
# Legs on the gate (shared by Gate_Mount and Gate_Dismount)
# ---------------------------------------------------------------------------------------------------------------

LEG_REACH = 0.8
SIDE_X = {"L": -1.0, "R": 1.0}
LEG_BIAS = {("L", 1): 0, ("R", 1): 3, ("L", 2): 2, ("R", 2): 0, ("L", 3): 1, ("R", 3): 4}
LEG_RELEASE = 6                  # frames a leg takes to let go of a hold and fold to its scrabble (round 19: was 0, a
#                                   one-frame leg flip of 60-90 degrees)


def spine_only(poser, pos, ups):
    tmp = {"Root": {"rot": []}}
    tmp.update(DK.spine_specs(poser, BG.SPINE, pos, ups))
    return tmp


def leg_candidates(gf):
    """Where a leg may stand near a gate centred at forward `gf` (model units), nearest to its natural spot first:
    the ground clear of every tier's pylon foot, the pylon and crown faces, the crown top."""
    def cands(key, hip, nat):
        sx = SIDE_X[key[0]]
        rel = -hip.y - gf
        nf = -nat.y
        out = []
        ahead = nf + 0.12
        if ahead < gf - 0.72 or ahead > gf + 0.72:
            out.append(G(sx * 1.18, 0.0, ahead))
        if rel < 0.05:
            out.append(G(sx * 1.25, min(max(hip.z - 0.3, 0.6), 1.0), gf - (FACE + 0.03)))
            out.append(G(sx * 1.25, 1.3, gf - CROWN_FACE))
        out.append(G(sx * CROWN_XM, CROWN, gf + min(max(rel, -0.12), 0.12)))
        if rel > -0.05:
            out.append(G(sx * 1.25, 1.3, gf + CROWN_FACE))
            out.append(G(sx * 1.25, min(max(hip.z - 0.3, 0.6), 1.0), gf + FACE + 0.03))
        out.sort(key=lambda c: (c - nat).length)
        return out
    return cands


def gate_sagged(points, sag_fn):
    """Feet standing on the gate (above 0.4) go down with the beam."""
    out = {}
    for k, seq in points.items():
        res = []
        for f, (p, planted) in enumerate(seq):
            if p.z > 0.4:
                p = p - Vector((0, 0, sag_fn(f)))
            res.append((p, planted))
        out[k] = res
    return out


def leg_track(poser, frames, body_fn):
    """Hips, natural feet and tucked feet per (leg, frame) for a body motion `body_fn(f) -> (pos, ups)`."""
    hips, nats, tucks = {}, {}, {}
    for f in range(frames + 1):
        pos, ups = body_fn(f)
        tmp = spine_only(poser, pos, ups)
        for key, lg in BG.LEGS.items():
            seg = BG.LEG_SEGS[key[1]][0]
            sx = SIDE_X[key[0]]
            hips[(key, f)] = DK.carried(poser, tmp, seg, lg.root)
            nats[(key, f)] = DK.carried(poser, tmp, seg, lg.foot)
            # Scrabbling: a quick paddle while nothing is in reach.
            ph = 2 * math.pi * (f / 12.0 + 0.3 * key[1] + (0.5 if key[0] == "R" else 0.0))
            tucks[(key, f)] = DK.carried(poser, tmp, seg, lg.root + G(0.3 * sx, -0.32 + 0.1 * math.sin(ph),
                                                                       0.05 + 0.16 * math.cos(ph)))
    return hips, nats, tucks


# ---------------------------------------------------------------------------------------------------------------
# Gate_Mount
# ---------------------------------------------------------------------------------------------------------------

M_RISE = (6, 44)          # the ramp rises under the front (it rears against the gate)
M_LEAN = (16, 58)         # the head pushes over the gate
M_HAUL = (62, 126)        # the chest is pushed up to its full height by the spades on the crowns
M_BACK = 0.05             # travel left for that push after the lean (the spades must reach the crowns from the lean)
M_LOW = 0.15              # how far the chest still hangs before the push
M_ROAR = (84, 98, 120)    # up on the gate it throws its head back and roars at what is behind it
M_SLAM = (128, 142)       # the spades wind up for the first blow (it lands at MOUNT_BELLY)
M_ARMS = {"L": (36, 62), "R": (42, 68)}   # braced on the crown's near face, set on the crown top
BRACE = G(-1.25, 1.05, -0.33)    # gate space, L: a spade braced on the crown's near face while it rears


def mount_sag(f):
    """Its leaning weight comes on as the spades take the crowns; the first blow as in the loop."""
    s = BASE_SAG * ease(M_ARMS["L"][1], M_ARMS["R"][1] + 14, f)
    return s + PUSH_SAG * hit(MOUNT_BELLY - 3, MOUNT_BELLY, f) * (1 - ease(MOUNT_BELLY, MOUNT_BELLY + 20, f))


def mount_body(f, D_m):
    G0 = MOUNT_GATE_F
    h = ease(M_RISE[0], M_RISE[1], f)
    D = -G0 + (D_m - M_BACK + G0) * ease(M_LEAN[0], M_LEAN[1], f) + M_BACK * ease(M_HAUL[0], M_HAUL[1], f)
    path = maul_path(G0, height=max(h, 1e-3))
    up, imp = blow(f, M_SLAM, MOUNT_BELLY, hold=6, lift=14)
    rear = 0.3 * pulse(f, M_RISE[0], 34, M_HAUL[0] + 20) - 0.08 * pulse(f, 0, 6, 14)
    settle = ease(M_HAUL[1] - 30, M_HAUL[1], f)
    roar = pulse(f, *M_ROAR)
    head = -R(14) * pulse(f, 10, 30, 60) + MAUL_HEAD * settle - R(20) * roar - R(16) * up + R(9) * imp
    low = M_LOW * h * (1 - ease(M_HAUL[0], M_HAUL[1], f))
    pos, ups = maul_body(path, D + G0, lift=rear - low + 0.1 * roar + 0.3 * up - 0.06 * imp, head=head)
    # It snakes a little while it climbs, and stands still once it is up.
    sway = 0.03 * (1 - h * 0.5) * (1 - ease(60, M_HAUL[1], f))
    if sway:
        for j in range(len(pos)):
            pos[j] = pos[j] + Vector((sway * math.sin(2 * math.pi * 3 * f / MOUNT_FRAMES - j * 0.6), 0, 0))
    return pos, ups


def mount_arms():
    """The spades: as it rears they brace on the crowns' near faces, then reach up and stand on the crown tops, where
    they carry the chest while it is heaved up (the slam of the first blow is added in `mount_arm_at`)."""
    G0 = MOUNT_GATE_F
    plans = {}
    for side, (lift_at, top_at) in M_ARMS.items():
        rest = side_x(G(-1.2, 0.0, 2.3), side)
        brace = fwd(side_x(BRACE, side), G0)
        top = fwd(side_x(ARM_CROWN, side), G0)
        plans[side] = GK.FootPlan([(lift_at - 18, rest), (lift_at, brace), (lift_at + 8, brace), (top_at, top)],
                                  swing=[0, 18, 0, top_at - lift_at - 8], lift=0.3)
    return plans


def mount_arm_at(plans, side, f):
    """(spade tip, direction, planted) at frame f."""
    lift_at, top_at = M_ARMS[side]
    p, planted = plans[side].at(f)
    on_top = ease(top_at - 4, top_at, f)
    up, _ = blow(f, M_SLAM, MOUNT_BELLY)
    u = min(1.0, up * (1.06 if side == "L" else 1.0))
    p = p - Vector((0, 0, mount_sag(f) * on_top)) + side_x(G(-0.1, SLAM_LIFT, -0.3), side) * u
    rest = BG.ARMS[side].foot_dir.normalized()
    d = rest.lerp(DIG[side], ease(lift_at + 8, top_at, f))
    d = d.lerp(side_x(G(0.0, 0.35, 0.94), side).normalized(), u).normalized()
    return p, d, planted and not (M_SLAM[0] < f < MOUNT_BELLY)


def mount_legs(poser, D_m):
    G0 = MOUNT_GATE_F
    hips, nats, tucks = leg_track(poser, MOUNT_FRAMES, lambda f: mount_body(f, D_m))
    end = {key: fwd(p, G0) for key, p in maul_legs(poser, maul_path(), D_m).items()}
    claws = {}
    for f in range(MOUNT_FRAMES + 1):
        tmp = spine_only(poser, *mount_body(f, D_m))
        for key in BG.LEGS:
            claws[(key, f)] = claw_point(poser, tmp, key)

    def forced(key, f):
        return end.get(key) if f >= MOUNT_FRAMES - 44 else None

    def ground(key, hip, nat):
        # Every leg stays on the near road: a foot just ahead of its hip, clear of the pylon feet.
        return [G(SIDE_X[key[0]] * 1.12, 0.0, min(-hip.y + 0.06, G0 - 0.8))]

    def tuck(key, f):
        # A foot lifted off the road by the rearing chest scrabbles, then is held up as a claw.
        return tucks[(key, f)].lerp(claws[(key, f)], ease(70, 110, f))
    feet, log = GK.plan_steps(MOUNT_FRAMES, list(BG.LEGS.keys()), lambda k, f: hips[(k, f)],
                              lambda k, f: nats[(k, f)], ground, LEG_REACH, stride=0.42, swing=8,
                              lift=0.2, forced=forced, tuck=tuck, bias=LEG_BIAS, release=LEG_RELEASE)
    return feet, log


MOUNT_LOG = []
PLANTED = {}              # QA: {clip: {marker: [planted per frame]}}


def mount():
    path = maul_path()
    D_m = d_maul(path)

    def fn(poser):
        legs_plan, log = mount_legs(poser, D_m)
        MOUNT_LOG[:] = log
        PLANTED["Mount"] = {marker_of(k): [pl for _, pl in seq] for k, seq in legs_plan.items()}
        arm_plans = mount_arms()
        PLANTED["Mount"].update({marker_of(s): [mount_arm_at(arm_plans, s, f)[2] for f in range(MOUNT_FRAMES + 1)]
                                 for s in ("L", "R")})
        end_sp = M.shift(poser, straddle_spec_at(poser, path, D_m, 0), MOUNT_GATE_F)

        def spec(t, f):
            pos, ups = mount_body(f, D_m)
            at = {s: mount_arm_at(arm_plans, s, f) for s in ("L", "R")}
            arms = {s: at[s][0] for s in at}
            dirs = {s: at[s][1] for s in at}
            legs = {k: legs_plan[k][f][0] for k in BG.LEGS}
            up, imp = blow(f, M_SLAM, MOUNT_BELLY, hold=6, lift=14)
            jaw = (R(5) + R(30) * pulse(f, 16, 30, 46) + R(2) * ease(M_HAUL[1] - 30, M_HAUL[1], f)
                   + R(42) * pulse(f, *M_ROAR) + R(15) * up + R(5) * imp)
            sp = pose(poser, pos, ups, jaw, arms, legs, dirs)
            if f > MOUNT_FRAMES - 10:
                sp = M.blend_specs(poser, sp, end_sp, ease(MOUNT_FRAMES - 10, MOUNT_FRAMES, f))
            return sp
        return MOUNT_FRAMES, spec, False
    curve = [round(GK.burden_for_sag(mount_sag(f)), 3) for f in range(MOUNT_FRAMES + 1)]
    facts = {"gate_forward_m": MOUNT_GATE_F, "end_offset_forward_m": MOUNT_GATE_F, "end_offset_up_m": 0.0,
             "hook_frames": [M_ARMS["L"][1], M_ARMS["R"][1]], "weight_frames": [MOUNT_BELLY],
             "impact_frame": MOUNT_BELLY, "gate_burden": curve,
             "note": "authored with the pivot fixed, the gate's road centre gate_forward_m ahead at the start; at the "
                     "last frame move the transform onto the gate centre (end offset, on the ground) and loop "
                     "Gate_Straddle_Loop; burden from gate_burden[frame]; hook_frames: the spades take the crown "
                     "tops (sparks, a clank); weight_frames: both spades slam down on the crowns (round FB1: it no "
                     "longer lies on the beam; structure hit, camera kick)"}
    return fn, facts


# ---------------------------------------------------------------------------------------------------------------
# Gate_Dismount
# ---------------------------------------------------------------------------------------------------------------

D_SHOVE = 14              # it throws its chest onto the beam (the last weight)
D_DROP = (2, 16)          # the reared line folds down into the arch over the beam
D_LUNGE = (5, 15, 1.25)   # it throws its chest this far forward onto the beam, landing at the weight frame
D_POUR = (20, 126)        # then the body pours over and down the far side
D_END_F = 5.0             # the pivot's forward offset at the end (the tail clear of the far ramp)
ARM_REACH = 1.42
DISMOUNT_LOG = []
_DISMOUNT_PATHS = {}


def dismount_sag(f):
    s = BASE_SAG + PUSH_SAG * pulse(f, 2, D_SHOVE, D_SHOVE + 14)
    return s * (1 - ease(70, 112, f))


def dismount_path(f):
    """From the loop's reared line to the arch it pours over (round FB1)."""
    if f not in _DISMOUNT_PATHS:
        skim = 0.1 * ease(D_DROP[0] + 2, D_DROP[1], f) * (1 - ease(70, 92, f))
        _DISMOUNT_PATHS[f] = blend_path(maul_profile(), arch_profile(HB - BELLY + skim), ease(D_DROP[0], D_DROP[1], f))
    return _DISMOUNT_PATHS[f]


def dismount_body(f, D_s, D_e):
    path = dismount_path(f)
    go = ease(D_POUR[0], D_POUR[1], f) ** 1.15
    lunge = D_LUNGE[2] * hit(D_LUNGE[0], D_LUNGE[1], f)
    D = D_s + lunge + (D_e - D_s - D_LUNGE[2]) * go
    gather = pulse(f, 0, 6, D_SHOVE)
    loose = ease(D_DROP[0], 40, f)
    head = (MAUL_HEAD * (1 - loose) + R(10) * loose + R(18) * pulse(f, 6, 30, 70)
            - R(10) * ease(90, DISMOUNT_FRAMES, f))
    pos, ups = maul_body(path, D - 0.08 * gather, lift=0.18 * gather - 0.1 * pulse(f, 20, 40, 70), head=head)
    press = dismount_sag(f)
    sway = 0.04 * ease(D_POUR[0], 48, f) * (1 - ease(100, DISMOUNT_FRAMES, f))
    for j, p in enumerate(pos):
        # The nodes on the beam go down with it in full, the ends stay where they are.
        k = (1.0 - ease(0.7, 2.2, abs(-p.y))) * loose
        pos[j] = p + Vector((sway * math.sin(2 * math.pi * 2.5 * f / DISMOUNT_FRAMES - j * 0.6), 0, -press * k))
    return pos, ups


def end_feet(P):
    arms = {s: fwd(lg.foot, P) for s, lg in BG.ARMS.items()}
    legs = {k: fwd(lg.foot, P) for k, lg in BG.LEGS.items()}
    return arms, legs


def dismount_plan(poser, D_s, D_e):
    hips, nats, tucks = leg_track(poser, DISMOUNT_FRAMES, lambda f: dismount_body(f, D_s, D_e))
    arms_end, legs_end = end_feet(D_END_F)

    def forced(key, f):
        return legs_end[key] if f >= DISMOUNT_FRAMES - 20 else None
    start_arms, _ = straddle_arms(0)
    start_legs = maul_legs(poser, maul_path(), D_s)
    claws = {key: claw_point(poser, spine_only(poser, *dismount_body(0, D_s, D_e)), key) for key in BG.LEGS}

    def tuck(key, f):
        # The raised pair comes out of its claw pose into the scrabble.
        return claws[key].lerp(tucks[(key, f)], ease(0, 12, f))
    legs, log = GK.plan_steps(DISMOUNT_FRAMES, list(BG.LEGS.keys()), lambda k, f: hips[(k, f)],
                              lambda k, f: nats[(k, f)], leg_candidates(0.0), LEG_REACH, stride=0.42, swing=12,
                              lift=0.32, forced=forced, tuck=tuck,
                              start={k: p.copy() for k, p in start_legs.items()}, hold=12,
                              bias=LEG_BIAS, release=LEG_RELEASE, low_arc=True)
    # The spades let go of the crowns when the chest has gone over, and walk on the far ground.
    sh, an = {}, {}
    for f in range(DISMOUNT_FRAMES + 1):
        pos, ups = dismount_body(f, D_s, D_e)
        tmp = spine_only(poser, pos, ups)
        for s, lg in BG.ARMS.items():
            sh[(s, f)] = DK.carried(poser, tmp, "Seg_1", lg.root)
            an[(s, f)] = DK.carried(poser, tmp, "Seg_1", lg.foot)

    def ground(key, hip, nat):
        return [G(nat.x, 0.0, max(-nat.y + 0.15, 1.0))]

    def forced_arm(key, f):
        return arms_end[key] if f >= DISMOUNT_FRAMES - 20 else None
    arms, alog = GK.plan_steps(DISMOUNT_FRAMES, ["L", "R"], lambda k, f: sh[(k, f)], lambda k, f: an[(k, f)],
                               ground, ARM_REACH, stride=0.55, swing=14, lift=0.3, forced=forced_arm,
                               start={s: start_arms[s] + Vector((0, 0, BASE_SAG)) for s in ("L", "R")}, gap=6,
                               hold=D_SHOVE, bias={"L": 0, "R": 4}, release=LEG_RELEASE, low_arc=True)
    return gate_sagged(legs, dismount_sag), gate_sagged(arms, dismount_sag), log + alog


def dismount():
    path = maul_path()
    D_s = d_maul(path)
    arch = arch_path()
    D_e = D_END_F + far_excess(arch)

    def fn(poser):
        legs_plan, arms_plan, log = dismount_plan(poser, D_s, D_e)
        DISMOUNT_LOG[:] = log
        PLANTED["Dismount"] = {marker_of(k): [pl for _, pl in seq] for k, seq in legs_plan.items()}
        PLANTED["Dismount"].update({marker_of(k): [pl for _, pl in seq] for k, seq in arms_plan.items()})
        start_sp = straddle_spec_at(poser, path, D_s, 0)
        end_sp = M.shift(poser, BG.crawl_spec(poser)[1](0.0, 0), D_END_F)

        def spec(t, f):
            pos, ups = dismount_body(f, D_s, D_e)
            arms = {s: arms_plan[s][f][0] for s in ("L", "R")}
            dig = 1 - ease(D_SHOVE, 40, f)
            dirs = {s: DIG[s].lerp(BG.ARMS[s].foot_dir.normalized(), 1 - dig).normalized() for s in ("L", "R")}
            legs = {k: legs_plan[k][f][0] for k in BG.LEGS}
            jaw = R(7) + R(26) * pulse(f, 4, D_SHOVE, 30)
            sp = pose(poser, pos, ups, jaw, arms, legs, dirs)
            if f < 6:
                sp = M.blend_specs(poser, start_sp, sp, ease(0, 6, f))
            if f > DISMOUNT_FRAMES - 12:
                sp = M.blend_specs(poser, sp, end_sp, ease(DISMOUNT_FRAMES - 12, DISMOUNT_FRAMES, f))
            return sp
        return DISMOUNT_FRAMES, spec, False
    curve = [round(GK.burden_for_sag(dismount_sag(f)), 3) for f in range(DISMOUNT_FRAMES + 1)]
    facts = {"end_offset_forward_m": D_END_F, "end_offset_up_m": 0.0, "weight_frames": [D_SHOVE],
             "impact_frame": D_SHOVE, "gate_burden": curve, "off_gate_frame": 112,
             "note": "starts in Gate_Straddle_Loop's pose (pivot on the gate centre); it throws its chest onto the "
                     "beam at weight_frames, pours head first down the far side, the spades catch the ground, the "
                     "legs scramble over the crowns and the tail slides off the beam (burden 0 from off_gate_frame); "
                     "at the last frame move the transform by end_offset_forward_m and go on with Crawl"}
    return fn, facts
