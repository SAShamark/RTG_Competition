import bpy, os, json, math
from lib import *
import lib
from parts.legs import PA, PB


def run(scene, out_blend):
    # V1 animation section, unchanged except: names come from lib/legs, head yaw is damped (the brow visor
    # lies on the hull, a full 16 deg swing would push its ends into the shell)
    global_ns = dict(globals())
    global_ns.update(scene=scene, OUT_BLEND=out_blend)
    exec(compile(ANIM, 'anim_v1', 'exec'), global_ns)


ANIM = r'''
FPS = 30
HEAD_YAW, HEAD_PITCH = 0.3, 0.6
scene.render.fps = FPS
OB = bpy.data.objects
REST = {o.name: o.matrix_basis.copy() for o in scene.objects}
BODY_REST = REST['Body']
Hm, Km, Am, PYm = H * R, K * R, A * R, PY * R
H0 = Hm.x - PYm.x
L1, L2 = (Km - Hm).length, (Am - Km).length
TH1R = math.atan2(Km.z - Hm.z, Km.x - Hm.x)
TH2R = math.atan2(Am.z - Km.z, Am.x - Km.x)
PA_L, PB_L = (PA - H) * R, (PB - K) * R
HOME = {tag: BODY_REST @ (ML(lon) @ Am) for tag, lon in LEGS}
LH, LU, LL = LADDER_HINGE * R, LADDER_UPPER * R, LADDER_LOWER * R
rad, sin, cos, pi = math.radians, math.sin, math.cos, math.pi


def RXr(a):
    return Matrix.Rotation(a, 4, 'X')


def RYr(a):
    return Matrix.Rotation(a, 4, 'Y')


def RZr(a):
    return Matrix.Rotation(a, 4, 'Z')


def ss(x):
    x = max(0.0, min(1.0, x))
    return x * x * (3 - 2 * x)


def seg(f, a, b):
    return ss((f - a) / (b - a))


def solve_leg(tag, lon, Bw, target_w, foot_pitch, out):
    Binv = Bw.inverted()
    t = Binv @ target_w
    py = ML(lon) @ PYm
    v = t - py
    hipB = T(py) @ RZr(math.atan2(v.y, v.x))
    dx, dz = math.hypot(v.x, v.y) - H0, v.z
    D = max(abs(L1 - L2) + 1e-3, min(L1 + L2 - 1e-3, math.hypot(dx, dz)))
    al = math.atan2(dz, dx)
    th1 = al + math.acos(max(-1.0, min(1.0, (L1 * L1 + D * D - L2 * L2) / (2 * L1 * D))))
    kx, kz = H0 + L1 * cos(th1), L1 * sin(th1)
    ax, az = H0 + D * cos(al), D * sin(al)
    th2 = math.atan2(az - kz, ax - kx)
    thighB = hipB @ T((H0, 0, 0)) @ RYr(-(th1 - TH1R))
    shinB = hipB @ T((kx, 0, kz)) @ RYr(-(th2 - TH2R))
    dw = (Bw @ hipB).to_3x3() @ X
    footW = T(Bw @ (hipB @ Vector((ax, 0, az)))) @ RZr(math.atan2(dw.y, dw.x)) @ RYr(foot_pitch)
    ycol = hipB.to_3x3() @ Y
    pa, pb = thighB @ PA_L, shinB @ PB_L
    out[f'Hip_{tag}'] = hipB
    out[f'Thigh_{tag}'] = hipB.inverted() @ thighB
    out[f'Shin_{tag}'] = thighB.inverted() @ shinB
    out[f'Foot_{tag}'] = shinB.inverted() @ (Binv @ footW)
    out[f'PistonCyl_{tag}'] = thighB.inverted() @ (T(pa) @ frame(pb - pa, ycol))
    out[f'PistonRod_{tag}'] = shinB.inverted() @ (T(pb) @ frame(pa - pb, ycol))


def base_pose():
    return dict(pos=Vector((0, 0, 0)), rot=(0.0, 0.0, 0.0), feet={tag: (Vector((0, 0, 0)), 0.0) for tag, _ in LEGS},
                head=(0.0, 0.0), gun={'L': (0.0, 0.0, 0.0), 'R': (0.0, 0.0, 0.0)}, flare=0.0, slide=0.0,
                lad=(0.0, 0.0, 0.0), hatch=0.0, flap=0.0, nozzle=0.0, tank=0.0)


def apply_pose(P):
    out = {}
    rx, ry, rz = P['rot']
    Bw = T(BODY_REST.translation + P['pos']) @ RZr(rz) @ RYr(ry) @ RXr(rx)
    out['Body'] = Bw
    for tag, lon in LEGS:
        off, pitch = P['feet'][tag]
        solve_leg(tag, lon, Bw, HOME[tag] + off, pitch, out)
    out['Head'] = REST['Head'] @ RZr(P['head'][0] * HEAD_YAW) @ RXr(P['head'][1] * HEAD_PITCH)
    for side in 'LR':
        gp, gy, rec = P['gun'][side]
        out[f'Gun_{side}'] = REST[f'Gun_{side}'] @ RYr(gy) @ RXr(gp)
        out[f'GunBarrel_{side}'] = REST[f'GunBarrel_{side}'] @ T((0, 0, -rec))
        out[f'MissileHatch_{side}'] = REST[f'MissileHatch_{side}'] @ RXr(P['hatch'])
        spread = TANK_SPREAD * R * P['tank'] * (1 if side == 'L' else -1)
        out[f'ModeTank_{side}'] = REST[f'ModeTank_{side}'] @ T((spread, 0, 0)) @ RXr(rad(TANK_RAISE) * P['tank'])
        for k in range(4):
            out[f'Nozzle_{side}_{k}'] = REST[f'Nozzle_{side}_{k}'] @ RYr(-rad(NOZZLE_FLARE + NOZZLE_PINCH) * P['nozzle'])
    for k in range(3):
        out[f'ModeFlap_{k}'] = REST[f'ModeFlap_{k}'] @ RXr(-rad(FLAP_OPEN) * P['flap'])
    for k in range(4):
        out[f'CockpitPetal_{k}'] = REST[f'CockpitPetal_{k}'] @ RXr(-P['flare'])
        out[f'CockpitShutter_{k}'] = REST[f'CockpitShutter_{k}'] @ RXr(SHUTTER_FOLD * P['slide'])
    lo, lr, le = P['lad']
    ang = rad(LADDER_ANGLE) * lr
    ladB = T(LH + Vector((0, LU * (1 - lo), 0))) @ frame(Vector((0, -cos(ang), -sin(ang))), X)
    out['Ladder'] = ladB
    lw = Bw @ ladB
    down = -(lw.to_3x3() @ Z).z
    s_min = LADDER_NEST * R
    s_ground = lw.translation.z / down - LL if down > 0.3 else s_min
    s_ground = max(s_min, min(LU - 0.12 * R, s_ground))
    out['LadderLower'] = T((0, -LADDER_BACK * R, s_min + (s_ground - s_min) * le))
    return out


ANIMATED = sorted(apply_pose(base_pose()))
for name in ANIMATED:
    OB[name].rotation_mode = 'QUATERNION'
LASTQ = {}


def key(frame, P):
    for name, M in apply_pose(P).items():
        o = OB[name]
        loc, rot, _ = M.decompose()
        prev = LASTQ.get(name)
        if prev is not None and prev.dot(rot) < 0:
            rot.negate()
        LASTQ[name] = rot.copy()
        o.location, o.rotation_quaternion = loc, rot
        o.keyframe_insert('location', frame=frame)
        o.keyframe_insert('rotation_quaternion', frame=frame)


STRIDE, DUTY, LIFT, WALK_FRAMES = 1.2, 0.62, 0.42, 54
PHASE = {'FR': 0.0, 'RL': 0.08, 'FL': 0.5, 'RR': 0.58}
# the inner shutters no longer slide (they would poke through the hull): they fold back into the cabin tunnel
CROUCH, FLARE_OPEN, SLIDE_OPEN, RECOIL = 0.28, rad(72), 1.0, 0.26
JUMP_FRAMES, JUMP_LIFTOFF, JUMP_TOUCHDOWN = 84, 25, 53


def idle(i, n):
    P = base_pose()
    w = 2 * pi * i / n
    P['pos'] = Vector((0.03 * sin(w), 0, -0.03 * (0.5 - 0.5 * cos(w))))
    P['rot'] = (rad(0.6) * sin(w), rad(0.5) * sin(2 * w), rad(0.8) * sin(w))
    P['head'] = (rad(16) * sin(w) + rad(4) * sin(3 * w), rad(3) * (0.5 - 0.5 * cos(2 * w)))
    P['gun']['L'] = (rad(2.5) * sin(w), rad(1.5) * sin(2 * w), 0.0)
    P['gun']['R'] = (rad(-2.0) * sin(2 * w), rad(1.2) * sin(w), 0.0)
    return P


def walk_cycle(stride):
  def walk(i, n):
      P = base_pose()
      u = i / n
      w = 2 * pi * u
      for tag, lon in LEGS:
          q = (u + PHASE[tag]) % 1.0
          if q < DUTY:
              fwd, lift, pitch = stride * (0.5 - q / DUTY), 0.0, 0.0
          else:
              k = (q - DUTY) / (1 - DUTY)
              fwd, lift = stride * (ss(k) - 0.5), LIFT * sin(pi * k) ** 0.8
              pitch = rad(14) * sin(2 * pi * k) * (1 - 0.3 * k) * (1 if abs(lon) < 90 else -1)
          P['feet'][tag] = (Vector((0, -fwd, lift)), pitch)
      P['pos'] = Vector((0.04 * sin(w + 0.4), 0, -0.035 + 0.03 * cos(2 * w + 2.39)))
      P['rot'] = (rad(0.8) * sin(2 * w + 1.0), rad(1.6) * sin(w + 0.4), rad(1.8) * sin(w + 0.4))
      P['head'] = (rad(-1.5) * sin(w), rad(1.0) * sin(2 * w))
      P['gun']['L'] = (rad(1.8) * sin(2 * w + 0.3), 0.0, 0.0)
      P['gun']['R'] = (rad(1.8) * sin(2 * w + 0.9), 0.0, 0.0)
      return P

  return walk


def open_state(P, crouch, flare, slide, lo, lr, le, head, gun):
    P['pos'] = Vector((0, -0.05 * crouch, -CROUCH * crouch))
    P['rot'] = (rad(2.5) * crouch, 0.0, 0.0)
    P['flare'], P['slide'], P['lad'] = FLARE_OPEN * flare, SLIDE_OPEN * slide, (lo, lr, le)
    P['head'] = (0.0, rad(12) * head)
    P['gun']['L'] = P['gun']['R'] = (rad(7) * gun, 0.0, 0.0)
    return P


def cockpit_open(f, n):
    flare = 0.15 * seg(f, 18, 26) + 0.85 * seg(f, 30, 56) + 0.05 * sin(pi * seg(f, 56, 68))
    return open_state(base_pose(), seg(f, 0, 36), flare, seg(f, 50, 72), seg(f, 62, 80), seg(f, 78, 96),
                      seg(f, 94, 110), seg(f, 36, 80), seg(f, 8, 50))


def cockpit_wait(i, n):
    P = open_state(base_pose(), 1, 1, 1, 1, 1, 1, 1, 1)
    w = 2 * pi * i / n
    P['pos'].z -= 0.012 * (0.5 - 0.5 * cos(w))
    P['head'] = (rad(9) * sin(w), rad(12))
    return P


def cockpit_close(f, n):
    flare = 1 - seg(f, 58, 84) + 0.04 * sin(pi * seg(f, 84, 92))
    return open_state(base_pose(), 1 - seg(f, 72, 110), flare, 1 - seg(f, 42, 62), 1 - seg(f, 30, 48),
                      1 - seg(f, 14, 32), 1 - seg(f, 0, 16), 1 - seg(f, 40, 90), 1 - seg(f, 60, 104))


def fire(side):
    sgn = 1 if side == 'L' else -1

    def fn(i, n):
        P = base_pose()
        rec = min(1.0, i / 2) if i <= 2 else 1 - ss((i - 2) / (n - 5))
        kick = sin(min(1.0, i / 3) * pi / 2) if i < 3 else math.exp(-(i - 3) / 4.0) * cos((i - 3) * 0.9)
        kick *= 1 - seg(i, n - 5, n)
        P['gun'][side] = (rad(-5) * kick, rad(1.5) * kick * sgn, RECOIL * max(0.0, rec))
        P['pos'] = Vector((-0.012 * sgn * kick, 0.02 * kick, 0))
        P['rot'] = (rad(-0.5) * kick, rad(0.5) * sgn * kick, 0.0)
        return P

    return fn


def hatch_open(i, n):
    P = base_pose()
    P['hatch'] = rad(5) * seg(i, 0, 4) + rad(95) * seg(i, 5, 24) + rad(4) * sin(pi * seg(i, 22, 30))
    return P


def hatch_close(i, n):
    P = base_pose()
    P['hatch'] = rad(100) * (1 - seg(i, 0, 22)) + rad(2) * sin(pi * seg(i, 22, 28))
    return P


def mode_to_water(i, n):
    P = base_pose()
    P['flap'] = seg(i, 0, 12) + 0.06 * sin(pi * seg(i, 12, 18))
    P['nozzle'] = seg(i, 6, 24) + 0.08 * sin(pi * seg(i, 24, 32))
    P['tank'] = seg(i, 14, 36) + 0.07 * sin(pi * seg(i, 36, n))
    return P


def mode_to_fire(i, n):
    P = base_pose()
    P['tank'] = 1 - seg(i, 0, 20) - 0.05 * sin(pi * seg(i, 20, 28))
    P['nozzle'] = 1 - seg(i, 10, 28) - 0.1 * sin(pi * seg(i, 28, 36))
    P['flap'] = 1 - seg(i, 22, 36) - 0.1 * sin(pi * seg(i, 36, n))
    return P


def track(i, keys):
    """Piecewise curve through (frame, value, ease) keys; ease shapes the segment that ENDS at the key."""
    if i <= keys[0][0]:
        return keys[0][1]
    for (f0, v0, _), (f1, v1, ease) in zip(keys, keys[1:]):
        if i <= f1:
            u = (i - f0) / (f1 - f0)
            if ease == 'in':
                u = u * u
            elif ease == 'out':
                u = 1 - (1 - u) * (1 - u)
            else:
                u = ss(u)
            return v0 + (v1 - v0) * u
    return keys[-1][1]


# A heavy jump, timed like a jumping spider: a slow deep load onto the rear legs, a strained hold, then the legs snap
# straight in three frames (the body leaves at the speed the flight arc starts with), trail fully stretched, tuck only
# near the apex, spread and reach before touchdown, and soak the landing in three frames with a bounce after it.
# The clip keeps the feet on the ground plane; the game adds the flight arc between JUMP_LIFTOFF and JUMP_TOUCHDOWN.
def jump(i, n):
    P = base_pose()
    L, D = JUMP_LIFTOFF, JUMP_TOUCHDOWN
    strain = 0.008 * sin(pi * i) * seg(i, 15, 18) * (1 - seg(i, L - 3, L - 2))
    z = track(i, [(0, 0.0, 'io'), (16, -0.44, 'io'), (L - 3, -0.50, 'io'), (L, 0.16, 'in'), (L + 7, 0.10, 'out'),
                  (L + 15, 0.0, 'io'), (D - 7, 0.0, 'io'), (D, 0.12, 'io'), (D + 3, -0.50, 'out'), (D + 10, -0.10, 'io'),
                  (D + 17, -0.20, 'io'), (n, 0.0, 'io')]) + strain
    back = track(i, [(0, 0.0, 'io'), (16, 0.10, 'io'), (L - 3, 0.12, 'io'), (L, -0.04, 'in'), (L + 10, 0.0, 'io'),
                     (D, 0.0, 'io'), (D + 3, -0.06, 'out'), (D + 12, 0.03, 'io'), (n, 0.0, 'io')])
    pitch = track(i, [(0, 0.0, 'io'), (16, 3.5, 'io'), (L - 3, 5.0, 'io'), (L, -6.0, 'in'), (L + 8, -3.0, 'out'),
                      (L + 16, 0.0, 'io'), (D - 6, 0.0, 'io'), (D, -2.5, 'io'), (D + 3, 6.0, 'out'), (D + 11, -1.5, 'io'),
                      (D + 18, 1.0, 'io'), (n, 0.0, 'io')])
    P['pos'] = Vector((0, back, z))
    P['rot'] = (rad(pitch), 0.0, 0.0)
    lift = track(i, [(L, 0.0, 'io'), (L + 6, 0.07, 'out'), (L + 15, 0.56, 'io'), (D - 8, 0.56, 'io'), (D, 0.0, 'in')])
    pull = track(i, [(L + 5, 0.0, 'io'), (L + 15, 0.26, 'io'), (D - 9, 0.26, 'io'), (D, -0.10, 'io'), (D + 12, -0.10, 'io'),
                     (n, 0.0, 'io')])
    toes = track(i, [(L, 0.0, 'io'), (L + 5, 26.0, 'out'), (L + 15, 14.0, 'io'), (D - 8, 10.0, 'io'), (D - 1, -12.0, 'io'),
                     (D + 2, 0.0, 'io')])
    for tag, lon in LEGS:
        d = HOME[tag].copy()
        d.z = 0
        d.normalize()
        P['feet'][tag] = (Vector((-d.x * pull, -d.y * pull, lift)), rad(toes) * (1 if abs(lon) < 90 else -1))
    # the head and guns lag behind the body: they sag on the launch kick and nod hard on the landing
    head = track(i, [(0, 0.0, 'io'), (16, -6.0, 'io'), (L - 3, -9.0, 'io'), (L + 2, 10.0, 'in'), (L + 12, -4.0, 'io'),
                     (D - 2, -8.0, 'io'), (D + 4, 16.0, 'out'), (D + 13, -5.0, 'io'), (n, 0.0, 'io')])
    gun = track(i, [(0, 0.0, 'io'), (16, 7.0, 'io'), (L - 3, 10.0, 'io'), (L + 3, 15.0, 'in'), (L + 14, -8.0, 'io'),
                    (D - 2, -11.0, 'io'), (D + 5, 18.0, 'out'), (D + 15, -4.0, 'io'), (n, 0.0, 'io')])
    P['head'] = (0.0, rad(head))
    P['gun']['L'] = P['gun']['R'] = (rad(gun), 0.0, 0.0)
    return P


CLIPS = []


def add_clip(name, start, n, fn, loop):
    for i in range(n + 1):
        key(start + i, fn(i, n))
    CLIPS.append(dict(name=name, start=start, end=start + n, loop=loop))


key(0, base_pose())
add_clip('Idle', 10, 120, idle, True)
add_clip('Walk', 140, WALK_FRAMES, walk_cycle(STRIDE), True)
add_clip('CockpitOpen', 200, 110, cockpit_open, False)
add_clip('CockpitWait', 320, 90, cockpit_wait, True)
add_clip('CockpitClose', 420, 110, cockpit_close, False)
add_clip('Fire_L', 540, 24, fire('L'), False)
add_clip('Fire_R', 570, 24, fire('R'), False)
add_clip('HatchOpen', 600, 30, hatch_open, False)
add_clip('HatchClose', 640, 30, hatch_close, False)
add_clip('WalkInPlace', 690, WALK_FRAMES, walk_cycle(0.0), True)
key(760, base_pose())
add_clip('ModeToWater', 770, 42, mode_to_water, False)
add_clip('ModeToFire', 820, 42, mode_to_fire, False)
key(880, base_pose())
add_clip('Jump', 890, JUMP_FRAMES, jump, False)
key(890 + JUMP_FRAMES + 10, base_pose())
scene.frame_start, scene.frame_end = 0, 890 + JUMP_FRAMES + 10
with open(os.path.splitext(OUT_BLEND)[0] + '_clips.json', 'w') as fh:
    json.dump(dict(fps=FPS, clips=CLIPS, walkSpeed=STRIDE / (DUTY * WALK_FRAMES / FPS), stride=STRIDE,
                   jumpLiftoff=JUMP_LIFTOFF / FPS, jumpTouchdown=JUMP_TOUCHDOWN / FPS, jumpDuration=JUMP_FRAMES / FPS,
                   animated=ANIMATED), fh, indent=1)

'''
