import math
from lib import *

# lat bands of the faceted hull: (lat0, lat1, cells around, lon offset in cells)
BANDS = [(-62, -32, 10, 0.0), (-32, -2, 12, 0.5), (-2, 28, 12, 0.0), (28, 55, 10, 0.5), (55, 76, 6, 0.0)]
PANEL_BASE, PANEL_TOP, SEAM = 0.95, 1.035, 0.013


def facet(bm, dirs, mi=RED, top=PANEL_TOP, gap=SEAM, r=0.018):
    mid = sum(dirs, Vector()).normalized()
    tops, bases = [], []
    for d in dirs:
        q = d * (top / d.dot(mid))
        tops.append(q + (mid * top - q).normalized() * gap)
        b = d * PANEL_BASE
        bases.append(b + (mid * PANEL_BASE - b).normalized() * gap)
    prism(bm, bases, tops, mi, r, 2, cap_bottom=False)
    return mid


def hull_cells():
    for lat0, lat1, n, off in BANDS:
        step = 360.0 / n
        for i in range(n):
            l0 = -180 + step * (i + off)
            yield l0, l0 + step, lat0, lat1


def dark_sphere(bm, r=0.99, step=7.5):
    for i in range(int(360 / step)):
        l0 = -180 + step * i
        for j in range(int(180 / step)):
            a0 = -90 + step * j
            c = sdir(l0 + step / 2, a0 + step / 2)
            if any(fn(c) for fn in HOLES):
                continue
            corners = ((l0, a0), (l0 + step, a0), (l0 + step, a0 + step), (l0, a0 + step))
            poly(bm, [sdir(l, a) * r for l, a in corners], DRK, c)


def body(bm):
    hull(bm, shell)
    legs_mounts(bm)


def shell(bm):
    dark_sphere(bm)
    for l0, l1, a0, a1 in hull_cells():
        corners = [sdir(l0, a0), sdir(l1, a0), sdir(l1, a1), sdir(l0, a1)]
        centre = sdir((l0 + l1) / 2, (a0 + a1) / 2)
        if any(fn(centre) for fn in EXCLUDE + HOLES):
            continue
        # the concept's lower half is dark: everything below the hip line
        facet(bm, corners, DRK if a1 <= -2 else RED)
    # crown: a low dark cap ring that carries the beacon
    lathe(bm, Matrix.Identity(4), [(0.30, 0.955), (0.30, 1.00), (0.25, 1.05), (0.12, 1.07), (0, 1.07)], DRK, 16)

    # belly: dark keel with lit slots, struts to the hip mounts
    rbox(bm, T((0, 0, -0.99)), (0.66, 0.66, 0.24), DRK, 0.05, 3)
    for sy in (-1, 1):
        rbox(bm, T((0, sy * 0.33, -0.99)), (0.36, 0.03, 0.10), DRK, 0.01)
        for k in (-1, 0, 1):
            box(bm, T((0.10 * k, sy * 0.345, -0.99)), (0.06, 0.012, 0.07), GLY)

    # side lamp pods between the legs (concept_side): red box, yellow frame, three glowing slats
    for s in (-1, 1):
        n = sdir(s * 90, -14)
        M = T(n * 1.035) @ frame(n, Z)
        rbox(bm, M, (0.40, 0.26, 0.10), RED, 0.04, 3)
        G = M @ T((0, 0, 0.05))
        sq_o = [Vector((x, y, 0)) for x, y in ((0.15, -0.09), (0.15, 0.09), (-0.15, 0.09), (-0.15, -0.09))]
        sq_i = [Vector((x, y, 0)) for x, y in ((0.11, -0.055), (0.11, 0.055), (-0.11, 0.055), (-0.11, -0.055))]
        ring_prism(bm, G, sq_o, sq_i, 0.03, YEL, 0.01, 2)
        rbox(bm, G, (0.23, 0.12, 0.01), DRK, 0.004, 1)
        for k in (-1, 0, 1):
            rbox(bm, G @ T((0, 0.035 * k, 0.012)), (0.18, 0.012, 0.008), GLY, 0.003, 1)
        n = sdir(s * 90, 8)
        rbox(bm, T(n * 1.045) @ frame(n, Z), (0.05, 0.05, 0.03), GLY, 0.012, 2)



def legs_mounts(bm):
    # V1 hip mounts (dark clevis with red/dark plates), scaled with the V1 legs
    tb = bmesh.new()
    for _, lon in LEGS:
        M = ML(lon)
        cbox(tb, M @ T((0.82, 0, -0.44)), (0.26, 0.50, 0.44), DRK, 0.06)
        cbox(tb, M @ T((0.90, 0, -0.145)), (0.40, 0.50, 0.07), RED, 0.025)
        cbox(tb, M @ T((0.90, 0, -0.735)), (0.40, 0.50, 0.07), DRK, 0.025)
    bmesh.ops.scale(tb, vec=Vector((LS, LS, LS)), verts=tb.verts)
    merge(bm, tb)
