from lib import *
from parts.body import facet

STEP = 7.5
HATCH_LON, HATCH_LAT = (126.0, 162.0), (28.0, 55.0)   # exactly one hull cell, so nothing overlaps it
MISSILE_W = {}


def in_well(d):
    lon = math.degrees(math.atan2(d.x, -d.y))
    lat = math.degrees(math.asin(max(-1.0, min(1.0, d.z))))
    return HOLE_LON[0] < abs(lon) < HOLE_LON[1] and HOLE_LAT[0] < lat < HOLE_LAT[1]


def near(d, lon_r, lat_r, pad=4.0, both_sides=True):
    lon = math.degrees(math.atan2(d.x, -d.y))
    lat = math.degrees(math.asin(max(-1.0, min(1.0, d.z))))
    lo = abs(lon) if both_sides else (lon % 360)
    return lon_r[0] - pad < lo < lon_r[1] + pad and lat_r[0] - pad < lat < lat_r[1] + pad


HOLES.append(in_well)
EXCLUDE.append(lambda d: near(d, HATCH_LON, HATCH_LAT, -1.0))


def shell(bm, lon0, lon1, lat0, lat1, r0, r1, mi, b=1.3, soft=0.012):
    nu = max(1, round((lon1 - lon0) / STEP))
    nv = max(1, round((lat1 - lat0) / STEP))
    bs = b / math.cos(math.radians((lat0 + lat1) / 2))

    def ring(l0, l1, a0, a1, r):
        pts = []
        pts += [sdir(l0 + (l1 - l0) * i / nu, a0) * r for i in range(nu)]
        pts += [sdir(l1, a0 + (a1 - a0) * j / nv) * r for j in range(nv)]
        pts += [sdir(l1 - (l1 - l0) * i / nu, a1) * r for i in range(nu)]
        pts += [sdir(l0, a1 - (a1 - a0) * j / nv) * r for j in range(nv)]
        return pts

    tb = bmesh.new()
    base, top = ring(lon0, lon1, lat0, lat1, r0), ring(lon0 + bs, lon1 - bs, lat0 + b, lat1 - b, r1)
    vb = [tb.verts.new(p) for p in base]
    vt = [tb.verts.new(p) for p in top]
    n = len(base)
    for k in range(n):
        j = (k + 1) % n
        tb.faces.new([vb[k], vb[j], vt[j], vt[k]])
    grid = {(i, j): tb.verts.new(sdir(lon0 + bs + (lon1 - lon0 - 2 * bs) * i / nu, lat0 + b + (lat1 - lat0 - 2 * b) * j / nv) * r1)
            for i in range(1, nu) for j in range(1, nv)}

    def gv(i, j):
        if 0 < i < nu and 0 < j < nv:
            return grid[i, j]
        if j == 0:
            return vt[i]
        if i == nu:
            return vt[nu + j]
        if j == nv:
            return vt[nu + nv + (nu - i)]
        return vt[(2 * nu + nv + (nv - j)) % n]

    for i in range(nu):
        for j in range(nv):
            tb.faces.new([gv(i, j), gv(i + 1, j), gv(i + 1, j + 1), gv(i, j + 1)])
    bmesh.ops.recalc_face_normals(tb, faces=tb.faces)
    for f in tb.faces:
        f.material_index = mi
    soften(tb, soft, 2, [e for e in tb.edges if e.verts[0] in vt and e.verts[1] in vt])
    merge(bm, tb)


def well(bm, l0, l1, a0, a1, depth):
    rb = 0.99
    rf = rb - depth
    c = sdir((l0 + l1) / 2, (a0 + a1) / 2)
    nu, nv = round((l1 - l0) / STEP), round((a1 - a0) / STEP)

    def g(i, j):
        return sdir(l0 + STEP * i, a0 + STEP * j)

    ring = ([(i, 0) for i in range(nu)] + [(nu, j) for j in range(nv)] + [(i, nv) for i in range(nu, 0, -1)]
            + [(0, j) for j in range(nv, 0, -1)])
    for k in range(len(ring)):
        da, db = g(*ring[k]), g(*ring[(k + 1) % len(ring)])
        mid = (da + db) / 2 * rb
        poly(bm, [da * rb, db * rb, db * rf, da * rf], GRY, c * mid.dot(c) - mid)
    for i in range(nu):
        for j in range(nv):
            poly(bm, [g(i, j) * rf, g(i + 1, j) * rf, g(i + 1, j + 1) * rf, g(i, j + 1) * rf], DRK, c)


def wells(bm):
    for side, sgn in (('L', 1), ('R', -1)):
        l0, l1 = (HOLE_LON[0], HOLE_LON[1]) if sgn > 0 else (-HOLE_LON[1], -HOLE_LON[0])
        well(bm, l0, l1, HOLE_LAT[0], HOLE_LAT[1], 0.33)
        lc, k = (l0 + l1) / 2, 0
        for dlat in (-7.5, 0.0, 7.5):
            for dlon in (-7.0, 7.0):
                n = sdir(lc + dlon, (HOLE_LAT[0] + HOLE_LAT[1]) / 2 + dlat)
                F = frame(n, Z)
                rcyl(bm, T(n * 0.665) @ F, 0.052, 0.07, 12, DRK, 0.01)
                rcyl(bm, T(n * 0.705) @ F, 0.058, 0.012, 12, YEL, 0.004, 1)
                MISSILE_W[f'Missile_{side}_{k}'] = T(n * 0.64) @ F
                k += 1
        # hatch hinge pads
        for lon in (lc - 12, lc + 12):
            n = sdir(lon, 19)
            rcyl(bm, T(n * 1.0) @ frame(Vector((math.cos(math.radians(lon)), math.sin(math.radians(lon)), 0))),
                 0.03, 0.11, 10, GRY, 0.008, 1)


# ---------------- rear face (ref/concept_rear.png, measured on a grid; y already divided by VS) ----------------
BF = frame(Y, -X)                 # x to the viewer's right when looking at the back, y up, z backwards
BF_ROT = BF.to_3x3()
REAR_PLATE = [Vector(p) for p in ((0.86, -0.12, 0), (0.86, 0.12, 0), (0.68, 0.32, 0), (-0.68, 0.32, 0), (-0.86, 0.12, 0),
                                  (-0.86, -0.12, 0), (-0.70, -0.30, 0), (0.70, -0.30, 0))]
MOUTH_PLATE = [Vector(p) for p in ((0.62, -0.29, 0), (0.50, -0.56, 0), (0.34, -0.66, 0), (-0.34, -0.66, 0),
                                   (-0.50, -0.56, 0), (-0.62, -0.29, 0))]
TOP_BOX = [Vector(p) for p in ((0.30, 0.48, 0), (0.22, 0.80, 0), (-0.22, 0.80, 0), (-0.30, 0.48, 0))]
MOUTH_Y = -0.45
FLAP_LATS = tuple(math.degrees(math.asin(MOUTH_Y + dy)) for dy in (-0.045, 0.0, 0.045))
REAR_TOP = 1.05


def rdir(x, y):
    return BF_ROT @ Vector((x, y, math.sqrt(max(1e-6, 1 - x * x - y * y))))


def back_xy(d):
    return d.dot(-X), d.dot(Z), d.dot(Y)


def inside(poly2d, x, y):
    c = False
    for k in range(len(poly2d)):
        a, b = poly2d[k], poly2d[(k + 1) % len(poly2d)]
        if (a.y > y) != (b.y > y) and x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x:
            c = not c
    return c


def in_rear(d):
    x, y, z = back_xy(d)
    return z > 0.15 and any(inside([p * 1.04 for p in o], x, y) for o in (REAR_PLATE, MOUTH_PLATE, TOP_BOX))


EXCLUDE.append(in_rear)


def rear_plate(bm, outline, base, top, mi, r=0.02, n=5, flat=0.25):
    pts = densify(outline, n)
    dirs = [rdir(p.x, p.y) for p in pts]
    mid = sum(dirs, Vector()).normalized()
    tops = [(d * top).lerp(f, flat) for d, f in zip(dirs, on_plane(dirs, mid, top))]
    loft(bm, [[d * base for d in dirs], tops], mi, r, 2, soft=(1,), cap_bottom=False)


def on_back(x, y, r, hint=None):
    d = rdir(x, y)
    return T(d * r) @ frame(d, hint or (BF_ROT @ X))


def rear_face(bm):
    # big dark visor across the back with two grille lamps ("eyes")
    rear_plate(bm, REAR_PLATE, 0.95, REAR_TOP, DRK, 0.03, 6, 0.06)
    for sx in (-1, 1):
        M = on_back(sx * 0.38, 0.02, REAR_TOP + 0.02)
        rbox(bm, M, (0.50, 0.34, 0.07), DRK, 0.05, 3)
        rbox(bm, M @ T((0, 0, 0.03)), (0.40, 0.25, 0.02), RUB, 0.01, 1)
        for k in (-1, 0, 1):
            rbox(bm, M @ T((0, 0.075 * k, 0.045)), (0.36, 0.04, 0.016), GLO, 0.008, 1)
    # red plate with the mouth slot; the ModeFlap louvres close over its glowing slats in water mode
    rear_plate(bm, MOUTH_PLATE, 0.95, REAR_TOP - 0.005, RED, 0.025, 5, 0.12)
    M = on_back(0, MOUTH_Y, REAR_TOP - 0.02)
    rbox(bm, M, (0.66, 0.15, 0.04), DRK, 0.02, 2)
    for dy in (-0.045, 0.0, 0.045):
        rbox(bm, on_back(0, MOUTH_Y + dy, REAR_TOP), (0.56, 0.018, 0.01), GLY, 0.004, 1)
    # dark lower apron: yellow lip and cyan markers
    M = on_back(0, -0.83, 1.035)
    rbox(bm, M, (0.44, 0.13, 0.07), YEL, 0.025, 2, taper=(0.82, 1.0))
    for sx in (-1, 1):
        d = rdir(sx * 0.50, -0.75)
        BLUE.append((T(d * 1.045) @ frame(d, BF_ROT @ Vector((1, -sx, 0))), (0.14, 0.032, 0.016)))
    # dark louvred box on the crown
    rear_plate(bm, TOP_BOX, 0.95, REAR_TOP, DRK, 0.025, 4, 0.3)
    for k in range(4):
        rbox(bm, on_back(0, 0.70 - 0.04 * k, REAR_TOP + 0.005), (0.34 - 0.03 * k, 0.022, 0.02), GRY, 0.006, 1)


def body(bm):
    hull(bm, wells)
    hull(bm, rear_face)


def objects():
    body_o = obj('Body')
    for side, sgn in (('L', 1), ('R', -1)):
        l0, l1 = HATCH_LON if sgn > 0 else (-HATCH_LON[1], -HATCH_LON[0])
        bm = bmesh.new()
        # four hull-style facets, so the closed hatch reads as part of the faceted shell
        lm, am = (l0 + l1) / 2, (HATCH_LAT[0] + HATCH_LAT[1]) / 2
        facet(bm, [sdir(l0, HATCH_LAT[0]), sdir(l1, HATCH_LAT[0]), sdir(l1, HATCH_LAT[1]), sdir(l0, HATCH_LAT[1])])
        lc = (l0 + l1) / 2
        for dl in (-11, 11):
            n = sdir(lc + dl * 0.9, HATCH_LAT[1] - 6)
            rbox(bm, T(n * 1.06) @ frame(n, Z), (0.045, 0.15, 0.03), YEL, 0.01, 2)
        n = sdir(lc, HATCH_LAT[0] + 6)
        rbox(bm, T(n * 1.065) @ frame(n, X), (0.22, 0.07, 0.03), DRK, 0.012, 2)
        rbox(bm, T(n * 1.08) @ frame(n, X), (0.16, 0.034, 0.008), GLO, 0.003, 1)
        n = sdir(lc, HATCH_LAT[0])
        east = Vector((math.cos(math.radians(lc)), math.sin(math.radians(lc)), 0))
        rcyl(bm, T(n * 1.0) @ frame(east), 0.024, 0.5, 10, GRY, 0.006, 1)
        Fh = Matrix((east, n.cross(east), n)).transposed().to_4x4()
        hscale(bm)
        W = hs_matrix(T(n * 1.0) @ Fh)
        add_obj(f'MissileHatch_{side}', make_mesh(bm, f'MissileHatch_{side}', W), W, body_o)

    bm = bmesh.new()
    lathe(bm, Matrix.Identity(4), [(0, 0), (0.030, 0), (0.042, 0.025), (0.042, 0.17), (0.042, 0.20), (0.042, 0.23),
                                   (0.028, 0.29), (0, 0.32)], [DRK, DRK, DRK, YEL, RED, RED, RED], 12)
    for k in range(4):
        rbox(bm, RZd(90 * k + 22.5) @ T((0.055, 0, 0.045)), (0.04, 0.008, 0.07), YEL, 0.003, 1)
    missile = make_mesh(bm, 'Missile')
    for name, W in MISSILE_W.items():
        add_obj(name, missile, hs_matrix(W), body_o)

    flap = None
    for k, lat in enumerate(FLAP_LATS):
        n = sdir(180, lat)
        Wf = T(n * (REAR_TOP + 0.012)) @ frame(n, X) @ T((0, -0.025, 0))
        if flap is None:
            bm = bmesh.new()
            rbox(bm, Wf @ T((0, 0.025, 0)), (0.60, 0.05, 0.016), RED, 0.006, 1)
            rbox(bm, Wf @ T((0, 0.044, 0.009)), (0.54, 0.008, 0.005), YEL, 0.002, 1)
            rcyl(bm, Wf @ RYd(90), 0.01, 0.62, 8, GRY, 0.003, 1)
            hscale(bm)
            flap = make_mesh(bm, 'ModeFlap', hs_matrix(Wf))
        add_obj(f'ModeFlap_{k}', flap, hs_matrix(Wf @ RXd(FLAP_OPEN)), body_o)
