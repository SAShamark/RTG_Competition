from lib import *

# the brow visor (Head) lies on the hull above the hatch frame; outlines in the front frame (measured on the concept)
SOCKET = [Vector((x, y, 0)) for x, y in ((-0.47, 0.645), (0.47, 0.645), (0.52, 0.715), (0.40, 0.795), (0.07, 0.755),
                                         (-0.07, 0.755), (-0.40, 0.795), (-0.52, 0.715))]
BROW_BASE, BROW_TOP, SOCKET_TOP = 0.975, 1.10, 1.05


def soft_plate(bm, outline, base, top, mi, r=0.016, n=3, flat=0.4):
    pts = densify(outline, n)
    dirs = [fdir(p.x, p.y) for p in pts]
    mid = sum(dirs, Vector()).normalized()
    tops = [(d * top).lerp(f, flat) for d, f in zip(dirs, on_plane(dirs, mid, top))]
    loft(bm, [[d * base for d in dirs], tops], mi, r, 2, soft=(1,))


def bar_on_front(bm, a, b, w, r, mi, h=0.02):
    a, b = Vector(a), Vector(b)
    m = (a + b) / 2
    d = fdir(m.x, m.y)
    along = fdir(b.x, b.y) - fdir(a.x, a.y)
    rbox(bm, T(d * r) @ frame(d, along), (along.length, w, h), mi, min(w, h) * 0.4, 2)


def build_head():
    bm = bmesh.new()
    # brow: red visor shell in two facets meeting on the centre line
    for half in (-1, 1):
        outline = [Vector((half * 0.60, 0.585, 0)), Vector((half * 0.52, 0.80, 0)), Vector((half * 0.22, 0.955, 0)),
                   Vector((0.0, 0.955, 0)), Vector((0.0, 0.585, 0))]
        if half < 0:
            outline.reverse()
        soft_plate(bm, outline, BROW_BASE, BROW_TOP - 0.03, RED, 0.018, 3, 0.15)
    # eye socket: dark band with a notch in the middle
    soft_plate(bm, SOCKET, BROW_TOP - 0.06, BROW_TOP - 0.02, DRK, 0.012, 3, 0.15)
    # big angry eyes: outer ends higher
    for s in (-1, 1):
        bar_on_front(bm, (s * 0.45, 0.742), (s * 0.10, 0.69), 0.09, BROW_TOP - 0.012, GLO, 0.02)
    # glowing slit at the crown, under the beacon
    bar_on_front(bm, (-0.09, 0.93), (0.09, 0.93), 0.032, BROW_TOP - 0.02, GLO, 0.016)
    # pivot collar under the visor
    rcyl(bm, T(NECK + Vector((0, 0.04, -0.02))), 0.16, 0.05, 16, GRY, 0.01)
    return bm


def objects():
    body = obj('Body')
    W = T(NECK)
    hb = build_head()
    hscale(hb)
    add_obj('Head', make_mesh(hb, 'Head', W), W, body)

    bm = bmesh.new()
    lathe(bm, Matrix.Identity(4), [(0.115, 1.06), (0.115, 1.10)], DRK, 16)
    rcyl(bm, T((0, 0, 1.115)), 0.105, 0.03, 16, DRK, 0.008)
    lathe(bm, Matrix.Identity(4), [(0.085, 1.13), (0.085, 1.20), (0.07, 1.235), (0.04, 1.25), (0, 1.252)], GLO, 16)
    hscale(bm)
    W = hs_matrix(T((0, 0, 1.10)))
    add_obj('Beacon', make_mesh(bm, 'Beacon', W), W, body)

    for side, sx in (('L', 1), ('R', -1)):
        Wt = hs_matrix(T((sx * 0.29, 0.0, TANK_Z))) @ frame(Y, X)
        bm = bmesh.new()
        lathe(bm, Wt, [(0, 0), (0.045, 0), (0.066, 0.025), (0.066, 0.11), (0.07, 0.11), (0.07, 0.19), (0.066, 0.19),
                       (0.066, 0.30), (0.05, 0.335), (0.02, 0.345), (0.02, 0.38), (0, 0.38)],
              [DRK, GRY, GRY, YEL, GLY, YEL, GRY, GRY, DRK, MET, MET], 12)
        rbox(bm, Wt @ T((0, 0.07, 0.03)), (0.10, 0.05, 0.06), DRK, 0.012)
        add_obj(f'ModeTank_{side}', make_mesh(bm, f'ModeTank_{side}', Wt), Wt, body)


TANK_Z = 1.04      # the tanks lie in saddles on the crown (they floated above it before)


def body(bm):
    hull(bm, antennas)
    hull(bm, saddles)


def saddles(bm):
    for sx in (-1, 1):
        for y in (0.07, 0.29):
            n = Vector((sx * 0.29, y, 0.0))
            n.z = math.sqrt(max(0.0, 1 - n.x * n.x - n.y * n.y))
            rbox(bm, T((sx * 0.29, y, n.z * 1.0 + 0.03)), (0.15, 0.06, 0.12), DRK, 0.015, 2)


def antennas(bm):
    # antennas: thin dark rods with orange tips, leaning out
    for s in (-1, 1):
        base = sdir(s * 90, 60) * 1.0
        tip = base + Vector((s * 0.07, 0.03, 0.42))
        rcyl(bm, T(base) @ frame(sdir(s * 90, 60)), 0.05, 0.08, 10, DRK, 0.012)
        tube(bm, base, tip, 0.014, 8, DRK)
        rcyl(bm, T(tip) @ frame(tip - base), 0.026, 0.07, 10, GLO, 0.008)
