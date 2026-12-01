from lib import *

# V1 legs (user's choice after the V2 pillars clipped into the hull), scaled by LS around the body centre so they
# fit the bigger V2 hull. Geometry is written in V1 units (the *1 points) and scaled when the mesh is made.
H1, K1, A1, PY1 = H / LS, K / LS, A / LS, PY / LS
d = K1 - H1
Ft = frame(d, Y)
UP = axis(Ft, 1)
d2 = A1 - K1
DN = d2.normalized()
Fs = frame(d2, Y)
OUT = axis(Fs, 1)
PA1 = H1 + d * 0.5 - UP * 0.17
PB1 = K1 + DN * 0.95 - OUT * 0.27
PN = (PB1 - PA1).normalized()
PLEN = (PB1 - PA1).length
PA, PB = PA1 * LS, PB1 * LS
PISTON_W = T(PA) @ frame(PN, Y)
ROD_W = T(PB) @ frame(-PN, Y)


def v1_mesh(bm, name, W):
    bmesh.ops.scale(bm, vec=Vector((LS, LS, LS)), verts=bm.verts)
    return make_mesh(bm, name, W)


def thigh_mesh():
    bm = bmesh.new()
    cyl(bm, AY(H1), 0.20, 0.46, 16, DRK)
    cyl(bm, AY(H1), 0.225, 0.12, 16, YEL)
    cyl(bm, AY(H1), 0.08, 0.50, 10, MET)
    cbox(bm, T(H1 + d * 0.5 + UP * 0.03) @ Ft, (0.40, 0.34, d.length + 0.06), RED, 0.06)
    cbox(bm, T(H1 + d * 0.5 + UP * 0.21) @ Ft, (0.46, 0.08, d.length * 0.75), RED, 0.025)
    box(bm, T(H1 + d * 0.5 + UP * 0.25) @ Ft, (0.30, 0.02, d.length * 0.45), DRK)
    return v1_mesh(bm, 'Thigh', T(H))


def shin_mesh():
    bm = bmesh.new()
    cyl(bm, AY(K1), 0.23, 0.68, 16, DRK)
    cyl(bm, AY(K1), 0.255, 0.14, 16, YEL)
    cyl(bm, AY(K1), 0.09, 0.72, 10, MET)
    cbox(bm, T(K1 + DN * 0.24 + OUT * 0.12) @ Fs, (0.62, 0.50, 0.68), RED, 0.08, (0.85, 0.8))
    cbox(bm, T(K1 + DN * 0.26 + OUT * 0.36) @ Fs, (0.40, 0.05, 0.42), RED, 0.02)
    box(bm, T(K1 + DN * 0.12 + OUT * 0.385) @ Fs, (0.26, 0.03, 0.07), DRK)
    for sx in (-1, 1):
        for dz in (0.10, 0.42):
            cyl(bm, T(K1 + DN * dz + OUT * 0.385 + Y * (sx * 0.16)) @ frame(OUT), 0.018, 0.014, 8, MET)
    cbox(bm, T(K1 + DN * 0.90 + OUT * 0.06) @ Fs, (0.50, 0.40, 0.80), RED, 0.06, (0.8, 0.8))
    box(bm, T(K1 + DN * 0.90 + OUT * 0.245) @ Fs, (0.12, 0.04, 0.46), YEL)
    box(bm, T(K1 + DN * 0.61 + OUT * 0.30) @ Fs, (0.50, 0.04, 0.05), YEL)
    cbox(bm, T(K1 + DN * 0.72 - OUT * 0.10) @ Fs, (0.30, 0.30, 1.25), DRK, 0.03)
    cbox(bm, T(K1 + DN * 1.27) @ Fs, (0.32, 0.32, 0.24), DRK, 0.04)
    return v1_mesh(bm, 'Shin', T(K))


def foot_mesh():
    bm = bmesh.new()
    cyl(bm, AY(A1), 0.15, 0.46, 12, DRK)
    cyl(bm, AY(A1), 0.07, 0.50, 10, YEL)
    gz = A1.z - 0.06
    cbox(bm, T((A1.x, 0, gz)), (0.40, 0.38, 0.18), DRK, 0.04)
    cbox(bm, T((A1.x + 0.03, 0, gz - 0.065)), (0.84, 0.70, 0.15), YEL, 0.03, (0.6, 0.65))
    cbox(bm, T((A1.x + 0.03, 0, gz - 0.175)), (0.90, 0.76, 0.07), DRK, 0.02)
    for sy in (-1, 1):
        cbox(bm, T((A1.x + 0.47, sy * 0.20, gz - 0.14)), (0.18, 0.22, 0.14), DRK, 0.03)
        box(bm, T((A1.x + 0.03, sy * 0.30, gz - 0.065)) @ RXd(-sy * 28), (0.30, 0.02, 0.09), DRK)
    cbox(bm, T((A1.x - 0.41, 0, gz - 0.14)), (0.14, 0.36, 0.14), DRK, 0.03)
    return v1_mesh(bm, 'Foot', T(A))


def hip_mesh():
    bm = bmesh.new()
    cyl(bm, T(PY1), 0.21, 0.52, 16, MET)
    cyl(bm, T(PY1), 0.24, 0.16, 16, YEL)
    cbox(bm, T((1.04, 0, -0.44)), (0.34, 0.36, 0.36), DRK, 0.05)
    return v1_mesh(bm, 'Hip', T(PY))


def piston_meshes():
    bm = bmesh.new()
    cyl(bm, AY(PA1), 0.06, 0.20, 10, DRK)
    tube(bm, PA1 + PN * 0.03, PA1 + PN * PLEN * 0.62, 0.07, 10, YEL)
    tube(bm, PA1 + PN * PLEN * 0.58, PA1 + PN * PLEN * 0.64, 0.082, 10, DRK)
    cyl_m = v1_mesh(bm, 'PistonCyl', PISTON_W)
    bm = bmesh.new()
    cyl(bm, AY(PB1), 0.06, 0.20, 10, DRK)
    tube(bm, PB1, PB1 - PN * PLEN * 0.6, 0.035, 8, MET)
    return cyl_m, v1_mesh(bm, 'PistonRod', ROD_W)


def objects():
    body = obj('Body')
    hm, tm, sm, fm = hip_mesh(), thigh_mesh(), shin_mesh(), foot_mesh()
    pc, pr = piston_meshes()
    for tag, lon in LEGS:
        M = ML(lon)
        hip = add_obj(f'Hip_{tag}', hm, M @ T(PY), body)
        thigh = add_obj(f'Thigh_{tag}', tm, M @ T(H), hip)
        shin = add_obj(f'Shin_{tag}', sm, M @ T(K), thigh)
        add_obj(f'Foot_{tag}', fm, M @ T(A), shin)
        add_obj(f'PistonCyl_{tag}', pc, M @ PISTON_W, thigh)
        add_obj(f'PistonRod_{tag}', pr, M @ ROD_W, shin)
