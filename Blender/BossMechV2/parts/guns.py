from lib import *

# V1 shoulder cannons (user's choice), scaled by LS like the legs. Written in V1 units and scaled on mesh creation.
GUN_C1, GUN_P1 = GUN_C / LS, GUN_P / LS
NOZZLE_MESH = [None]


def scaled(bm):
    bmesh.ops.scale(bm, vec=Vector((LS, LS, LS)), verts=bm.verts)
    return bm


def v1(W):
    W = W.copy()
    W.translation = W.translation * LS
    return W


def body(bm):
    # gun shoulders on the hull
    tb = bmesh.new()
    for s in (-1, 1):
        tube(tb, (s * 0.72, 0, 0.56), (s * 1.0, 0, 0.62), 0.15, 10, DRK)
        cyl(tb, AX((s * 0.86, 0, 0.59)), 0.18, 0.05, 10, YEL)
    merge(bm, scaled(tb))


def objects():
    body_o = obj('Body')
    for side, mirror in (('L', False), ('R', True)):
        Fg = T(GUN_C1) @ FF
        Fo = Fg @ RZd(22.5)
        bm = bmesh.new()
        cyl(bm, AX((1.05, 0, 0.62)), 0.16, 0.09, 12, YEL)
        lathe(bm, Fo, [(0, -0.42), (0.16, -0.42), (0.2, -0.37), (0.2, -0.18), (0.245, -0.18), (0.245, 0.28),
                       (0.215, 0.31), (0, 0.31)], [DRK, DRK, DRK, RED, RED, RED, RED], 8)
        lathe(bm, Fo, [(0.2, -0.30), (0.215, -0.30), (0.215, -0.25), (0.2, -0.25)], YEL, 8)
        for ang in (0, 90):
            Fa = Fg @ RZd(ang)
            box(bm, Fa @ T((0.226, 0, 0.05)), (0.02, 0.20, 0.30), DRK)
            for zz in (-0.04, 0.05, 0.14):
                box(bm, Fa @ T((0.238, 0, zz)), (0.012, 0.14, 0.05), GLY)
        cbox(bm, T((1.12, -0.02, 0.33)), (0.26, 0.34, 0.14), YEL, 0.025)
        box(bm, T((1.12, -0.19, 0.33)), (0.20, 0.02, 0.09), DRK)
        for dx in (-0.05, 0.05):
            box(bm, T((1.12 + dx, -0.20, 0.33)), (0.06, 0.02, 0.05), GLY)
        sx = -1 if mirror else 1
        W = v1(T((sx * GUN_P1.x, GUN_P1.y, GUN_P1.z)) @ FF)
        gun = add_obj(f'Gun_{side}', make_mesh(scaled(bm), f'Gun_{side}', W, mirror), W, body_o)

        bm = bmesh.new()
        lathe(bm, Fo, [(0.15, 0.12), (0.15, 0.36), (0.215, 0.36), (0.215, 0.57), (0.25, 0.57), (0.25, 0.66),
                       (0.225, 0.69), (0.185, 0.69), (0.185, 0.56), (0.11, 0.50), (0, 0.50)],
              [DRK, RED, RED, YEL, YEL, YEL, YEL, DRK, DRK, GLO], 8)
        W = v1(T((sx * GUN_C1.x, GUN_C1.y - 0.31, GUN_C1.z)) @ FF)
        barrel = add_obj(f'GunBarrel_{side}', make_mesh(scaled(bm), f'GunBarrel_{side}', W, mirror), W, gun)

        # muzzle petals: flared burner in fire mode, pinched nozzle in water mode
        for k in range(4):
            Wp1 = T((sx * GUN_C1.x, GUN_C1.y, GUN_C1.z)) @ FF @ RZd(90 * k + 45) @ T((0.25, 0, 0.66))
            if NOZZLE_MESH[0] is None:
                pb = bmesh.new()
                cbox(pb, Wp1 @ T((0, 0, 0.085)), (0.026, 0.25, 0.17), YEL, 0.008, (1.0, 0.82))
                box(pb, Wp1 @ T((-0.016, 0, 0.09)), (0.006, 0.17, 0.12), GLO)
                box(pb, Wp1 @ T((0.016, 0, 0.05)), (0.008, 0.2, 0.03), DRK)
                cyl(pb, Wp1 @ RXd(90), 0.022, 0.26, 6, MET)
                NOZZLE_MESH[0] = make_mesh(scaled(pb), 'Nozzle', v1(Wp1))
            add_obj(f'Nozzle_{side}_{k}', NOZZLE_MESH[0], v1(Wp1) @ RYd(NOZZLE_FLARE), barrel)
