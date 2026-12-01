import math
import bpy
from lib import *
from lib import fdir as sphere_dir


def fdir(x, y):
    # everything inside the red band lies on the flattened front face
    return fface(x, y)


# Front layout in the front frame (x right, y up, unit-sphere coordinates before the hull stretch VS), measured on
# ref/concept_front_main.png with the body half-width as the unit: the frame covers almost the whole front.
CY = -0.057                                   # hatch centre sits a little below the body centre
PET_A, PET_B, PET_C = 0.61, 0.49, 0.15        # petal block half-width / half-height / corner cut
PETAL_GAP = 0.012


def octo_at(ax, ay, c, oy=CY):
    return [p + Vector((0, oy, 0)) for p in octo(ax, ay, c)]


HATCH = octo_at(PET_A, PET_B, PET_C)
FRAME_IN = octo_at(PET_A + 0.016, PET_B + 0.016, PET_C + 0.006)
FRAME_OUT = [Vector(p) for p in ((0.82, -0.35, 0), (0.82, 0.22, 0), (0.52, 0.52, 0), (-0.52, 0.52, 0), (-0.82, 0.22, 0),
                                 (-0.82, -0.35, 0), (-0.52, -0.65, 0), (0.52, -0.65, 0))]


def bulge(outline, amount, n=8):
    # the concept's frame bows outward between its corner cuts
    c = Vector((0, CY, 0))
    out = []
    for k in range(len(outline)):
        a, b = outline[k], outline[(k + 1) % len(outline)]
        nrm = Vector((b.y - a.y, -(b.x - a.x), 0)).normalized()
        if nrm.dot((a + b) / 2 - c) < 0:
            nrm = -nrm
        for i in range(n):
            t = i / n
            out.append(a.lerp(b, t) + nrm * amount * math.sin(math.pi * t) * (b - a).length)
    return out


FRAME_OUT = bulge(FRAME_OUT, 0.06)


def grown(outline, k):
    out = []
    for p in outline:
        q = Vector((p.x * k, (p.y - CY) * k + CY, 0))
        while q.x * q.x + q.y * q.y > 0.96:
            q.x *= 0.98
        out.append(q)
    return out


BAND_OUT = grown(FRAME_OUT, 1.13)
COVER = grown(FRAME_OUT, 1.16)
APRON = [Vector(p) for p in ((-0.46, -0.70, 0), (0.46, -0.70, 0), (0.40, -0.84, 0), (0.24, -0.95, 0), (-0.24, -0.95, 0),
                             (-0.40, -0.84, 0))]
FRAME_BASE, FRAME_TOP = 0.96, 1.045
PETAL_BASE, PETAL_RIM, PETAL_TOP, PETAL_SHRINK = 0.97, 0.995, 1.09, 0.60
SHUTTER_Z = 0.62
CABIN_BACK = -0.22


def front_xy(d):
    return d.dot(X), d.dot(Z), -d.dot(Y)


def inside(poly2d, x, y):
    c = False
    n = len(poly2d)
    for k in range(n):
        a, b = poly2d[k], poly2d[(k + 1) % n]
        if (a.y > y) != (b.y > y) and x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x:
            c = not c
    return c


def in_cover(d):
    x, y, z = front_xy(d)
    return z > 0.15 and (inside(COVER, x, y) or inside(APRON, x, y))


def in_hatch(d):
    x, y, z = front_xy(d)
    return z > 0.2 and inside(HATCH, x, y)


EXCLUDE.append(in_cover)
HOLES.append(in_hatch)


def strip(bm, a, b, w, h, mi, r_top=FRAME_TOP, r=0.008):
    """A thin bar laid on the hull between two front-plane points."""
    a, b = Vector(a), Vector(b)
    mid2 = (a + b) / 2
    d = fdir(mid2.x, mid2.y)
    along = (fdir(b.x, b.y) - fdir(a.x, a.y))
    M = T(d * r_top) @ frame(d, along)
    rbox(bm, M, (along.length, w, h), mi, r, 2)
    return M


def lamp(bm, x, y, size, housing, glow, hint=None, top=FRAME_TOP):
    d = fdir(x, y)
    M = T(d * (top + size[2] / 2)) @ frame(d, hint or X)
    rbox(bm, M, (size[0] + 0.04, size[1] + 0.04, size[2]), housing, 0.014, 2)
    rbox(bm, M @ T((0, 0, size[2] / 2)), (size[0], size[1], 0.014), glow, 0.005, 1)
    return M


def surface_plate(bm, outline, base, top, mi, r=0.016, n=4, flat=0.3):
    pts = densify(outline, n)
    dirs = [sphere_dir(p.x, p.y) for p in pts]
    mid = sum(dirs, Vector()).normalized()
    tops = [(d * top).lerp(f, flat) for d, f in zip(dirs, on_plane(dirs, mid, top))]
    loft(bm, [[d * base for d in dirs], tops], mi, r, 2, soft=(1,), cap_bottom=False)


def nearest_on(outline, p):
    """Point of `outline` hit by the ray from the hatch centre through p."""
    c = Vector((0, CY, 0))
    d = (p - c).normalized()
    best = None
    n = len(outline)
    for k in range(n):
        a, b = outline[k], outline[(k + 1) % n]
        e = b - a
        den = d.x * e.y - d.y * e.x
        if abs(den) < 1e-9:
            continue
        t = ((a.x - c.x) * e.y - (a.y - c.y) * e.x) / den
        u = ((a.x - c.x) * d.y - (a.y - c.y) * d.x) / den
        if t > 0 and -1e-6 <= u <= 1 + 1e-6 and (best is None or t < best):
            best = t
    return c + d * best


def body(bm):
    hull(bm, plate)
    interior(bm)
    ladder_bay(bm)


def plate(bm):
    # thick dark octagonal frame wrapping the front; the outer ring is sampled on the same rays as the inner one
    fi = densify(FRAME_IN, 6)
    fo = [nearest_on(FRAME_OUT, p) for p in fi]
    rings = [[fdir(p.x, p.y) * FRAME_BASE for p in fi], [fdir(p.x, p.y) * FRAME_TOP for p in fi],
             [fdir(p.x, p.y) * FRAME_TOP for p in fo], [fdir(p.x, p.y) * FRAME_BASE for p in fo]]
    loft(bm, rings + [rings[0]], DRK, 0.026, 3, soft=(1, 2), cap_top=False, cap_bottom=False)
    # dark floor between the petals and the frame
    hz = [nearest_on(HATCH, p) for p in fi]
    loft(bm, [[fdir(p.x, p.y) * 0.965 for p in hz], [fdir(p.x, p.y) * 0.965 for p in fi]], DRK, cap_top=False,
         cap_bottom=False)
    # red band hugging the frame, so the faceted hull meets a clean edge all around
    bo = [nearest_on(BAND_OUT, p) for p in fi]
    band = [[fdir(p.x, p.y) * 0.95 for p in fo], [fdir(p.x, p.y) * 1.03 for p in fo],
            [sphere_dir(p.x, p.y) * 1.03 for p in bo], [sphere_dir(p.x, p.y) * 0.95 for p in bo]]
    loft(bm, band + [band[0]], RED, 0.02, 2, soft=(2,), cap_top=False, cap_bottom=False)

    # dark lower apron around the chin
    surface_plate(bm, APRON, 0.95, 1.04, DRK, 0.02, 4, 0.2)

    # yellow trim over the frame top with the orange bar, yellow strips on the lower chamfers
    strip(bm, (-0.50, 0.545), (0.50, 0.545), 0.05, 0.035, YEL, FRAME_TOP - 0.01)
    for s in (-1, 1):
        strip(bm, (s * 0.50, 0.545), (s * 0.80, 0.255), 0.05, 0.035, YEL, FRAME_TOP - 0.01)
        strip(bm, (s * 0.85, -0.37), (s * 0.56, -0.67), 0.045, 0.035, YEL, FRAME_TOP - 0.02)
    M = strip(bm, (-0.15, 0.515), (0.15, 0.515), 0.07, 0.05, DRK, FRAME_TOP + 0.005)
    rbox(bm, M @ T((0, 0, 0.026)), (0.26, 0.036, 0.014), GLO, 0.006, 1)
    strip(bm, (-0.18, -0.675), (0.18, -0.675), 0.035, 0.03, YEL, FRAME_TOP - 0.005)

    # frame lamps: two yellow boxes on each side, cyan markers in the upper corner cuts
    for s in (-1, 1):
        for y in (0.26, -0.32):
            lamp(bm, s * 0.72, y, (0.06, 0.12, 0.03), DRK, GLY, Z)
        d = fdir(s * 0.505, 0.425)
        BLUE.append((T(d * (FRAME_TOP + 0.01)) @ frame(d, FF_ROT @ Vector((1, -s, 0))), (0.13, 0.034, 0.016)))

    # chin: dark grille housing with three slots, yellow lip, cyan markers either side
    d = sphere_dir(0, -0.82)
    chin = T(d * 1.05) @ frame(d, X)
    rbox(bm, chin, (0.46, 0.22, 0.09), DRK, 0.035, 3, taper=(0.82, 1.0))
    for k in (-1, 0, 1):
        rbox(bm, chin @ T((0.085 * k, 0.005, 0.045)), (0.05, 0.14, 0.014), GLO, 0.01, 1)
    d = sphere_dir(0, -0.945)
    rbox(bm, T(d * 1.04) @ frame(d, X), (0.44, 0.09, 0.07), YEL, 0.025, 2, taper=(0.8, 1.0))
    for s in (-1, 1):
        d = sphere_dir(s * 0.42, -0.80)
        BLUE.append((T(d * 1.045) @ frame(d, FF_ROT @ Vector((1, s, 0))), (0.13, 0.03, 0.016)))

    # right: side lamp pod, as on the concept
    d = sphere_dir(0.86, -0.10)
    pod = T(d * 1.0) @ frame(d, Z)
    rbox(bm, pod, (0.30, 0.22, 0.16), RED, 0.045, 3)
    rbox(bm, pod @ T((0, 0, 0.08)), (0.17, 0.12, 0.03), DRK, 0.015, 2)
    rbox(bm, pod @ T((0, 0, 0.098)), (0.07, 0.09, 0.012), GLO, 0.004, 1)

    # hatch tunnel and cabin (the PilotRig in the prefab sits in this volume)
    hz = densify(HATCH, 3)
    tunnel = [[fdir(p.x, p.y) * 0.975 for p in hz], [FF @ Vector((p.x, p.y, SHUTTER_Z - 0.04)) for p in hz]]
    inside = FF @ Vector((0, CY, 0.2))
    loft(bm, tunnel, DRK, cap_top=False, cap_bottom=False, face_to=inside)
    cab = [FF @ Vector((p.x * 1.06, p.y * 1.06, SHUTTER_Z - 0.04)) for p in hz]
    back = [FF @ Vector((p.x * 1.06, p.y * 1.06, CABIN_BACK)) for p in hz]
    loft(bm, [tunnel[1], cab], CAB, cap_top=False, cap_bottom=False, face_to=inside)
    loft(bm, [cab, back], CAB, cap_top=True, cap_bottom=False, face_to=inside)


def interior(bm):
    box(bm, FF @ T((0, -0.45, 0.16)), (0.80, 0.06, 0.70), MET)
    for k in range(5):
        box(bm, FF @ T((0, -0.418, -0.08 + 0.12 * k)), (0.50, 0.012, 0.04), DRK)
    cbox(bm, FF @ T((0, -0.33, 0.10)), (0.26, 0.20, 0.30), DRK, 0.03)
    cbox(bm, FF @ T((0, -0.20, 0.13)), (0.42, 0.07, 0.44), DRK, 0.02)
    cbox(bm, FF @ T((0, -0.15, 0.15)), (0.34, 0.07, 0.36), SEAT, 0.025)
    SB = FF @ T((0, 0.12, -0.07)) @ RXd(-8)
    cbox(bm, SB, (0.44, 0.62, 0.08), DRK, 0.03)
    cbox(bm, SB @ T((0, -0.04, 0.05)), (0.32, 0.44, 0.07), SEAT, 0.025)
    cbox(bm, SB @ T((0, 0.30, 0.05)), (0.22, 0.13, 0.08), SEAT, 0.025)
    for sx in (-1, 1):
        cbox(bm, SB @ T((sx * 0.19, -0.04, 0.07)), (0.07, 0.46, 0.10), DRK, 0.02)
        cbox(bm, FF @ T((sx * 0.25, -0.08, 0.16)), (0.07, 0.05, 0.36), DRK, 0.015)
        tube(bm, FF @ Vector((sx * 0.25, -0.06, 0.30)), FF @ Vector((sx * 0.25, 0.04, 0.32)), 0.014, 6, MET)
        cyl(bm, FF @ T((sx * 0.25, 0.05, 0.32)) @ RXd(90), 0.024, 0.04, 6, GLR)
        cbox(bm, FF @ T((sx * 0.45, -0.14, 0.20)), (0.14, 0.30, 0.40), DRK, 0.02)
        for k in range(3):
            box(bm, FF @ T((sx * 0.376, -0.06, 0.07 + 0.13 * k)), (0.012, 0.10, 0.10), GLY)
        box(bm, FF @ T((sx * 0.23, 0.525, 0.18)), (0.12, 0.03, 0.34), GLY)
        box(bm, FF @ T((sx * 0.50, 0, 0.50)), (0.012, 0.22, 0.05), GLY)
    cbox(bm, FF @ T((0, 0.10, -0.17)), (0.70, 0.60, 0.05), DRK, 0.02)
    box(bm, FF @ T((0, 0.46, -0.14)), (0.30, 0.05, 0.02), GLO)


def ladder_bay(bm):
    # the ladder slides out of a slot in the bottom of the frame
    h = FF.inverted() @ LADDER_HINGE
    rbox(bm, FF @ T((0, h.y, h.z - 0.16)), (0.50, 0.16, 0.40), DRK, 0.02, 2)


# ---------------- petals (hatch doors) ----------------
def quadrant(sx, sy):
    g, a, b, c = PETAL_GAP, PET_A, PET_B, PET_C
    pts = [(g, g), (a, g), (a, b - c), (a - c, b), (g, b)]
    pts = [Vector((sx * x, sy * y + CY, 0)) for x, y in pts]
    return pts if sx * sy > 0 else list(reversed(pts))


def hinge_frame(sx, sy, r):
    a, b, c = PET_A, PET_B, PET_C
    p0, p1 = Vector((sx * a, sy * (b - c) + CY, 0)), Vector((sx * (a - c), sy * b + CY, 0))
    m = (p0 + p1) / 2
    pos = fdir(m.x, m.y) * r
    out = FF_ROT @ Vector((sx, sy, 0)).normalized()
    fwd = FF_ROT @ Vector((0, 0, 1))
    xa = out.cross(fwd).normalized()
    return Matrix((xa, out, fwd)).transposed().to_4x4(), pos


def build_petal(sx, sy):
    """A faceted pillow: flat top, wide planar bevels down to the rim (a truncated pyramid), crisp edges."""
    pb = bmesh.new()
    outline = quadrant(sx, sy)
    c2 = sum(outline, Vector()) / len(outline)
    dirs = [fdir(p.x, p.y) for p in outline]
    # tops face mostly forward so the four panels read as one faceted front, like the concept
    mid = (fdir(c2.x, c2.y) + FF_ROT @ Vector((0, 0, 1.4))).normalized()
    top2d = [c2 + (p - c2) * PETAL_SHRINK for p in outline]
    tdirs = [fdir(p.x, p.y) for p in top2d]
    loft(pb, [[d * PETAL_BASE for d in dirs], [d * PETAL_RIM for d in dirs], on_plane(tdirs, mid, PETAL_TOP)],
         RED, 0.008, 1, soft=(1, 2))
    # a quarter of the centre badge (elongated hexagon with a glowing bar)
    badge = [(0.003, 0.003), (0.17, 0.003), (0.125, 0.058), (0.003, 0.058)]
    badge = [Vector((sx * x, sy * y + CY, 0)) for x, y in badge]
    bd = [fdir(p.x, p.y) for p in badge]
    loft(pb, [on_plane(bd, mid, PETAL_TOP - 0.03), on_plane(bd, mid, PETAL_TOP + 0.03)], DRK, 0.008, 1, soft=(1,))
    glow = [Vector((sx * x, sy * y + CY, 0)) for x, y in ((0.0, 0.0), (0.115, 0.0), (0.10, 0.026), (0.0, 0.026))]
    gd = [fdir(p.x, p.y) for p in glow]
    loft(pb, [on_plane(gd, mid, PETAL_TOP + 0.022), on_plane(gd, mid, PETAL_TOP + 0.036)], GLY)
    HM, pos = hinge_frame(sx, sy, PETAL_RIM - 0.01)
    for dx in (-0.07, 0.07):
        rcyl(pb, T(pos) @ HM @ T((dx, 0, 0)) @ RYd(90), 0.022, 0.07, 10, GRY, 0.006, 1)
    return pb, T(pos) @ HM


def build_shutter(sx, sy):
    sb = bmesh.new()
    outline = densify(quadrant(sx, sy), 2)
    pts = [FF @ Vector((p.x, p.y, SHUTTER_Z)) for p in outline]
    back = [FF @ Vector((p.x, p.y, SHUTTER_Z - 0.025)) for p in outline]
    loft(sb, [back, pts], DRK, 0.006, 1, soft=(1,))
    c2 = sum(outline, Vector()) / len(outline)
    rbox(sb, FF @ T((c2.x, c2.y, SHUTTER_Z + 0.008)), (0.18, 0.18, 0.012), DRK, 0.004, 1)
    HM, _ = hinge_frame(sx, sy, 1.0)
    a, b, c = PET_A, PET_B, PET_C
    m = Vector((sx * (a - c / 2), sy * (b - c / 2) + CY, SHUTTER_Z - 0.012))
    return sb, T(FF @ m) @ HM


QUADS = ((1, 1), (-1, 1), (-1, -1), (1, -1))


def objects():
    body = obj('Body')
    for k, (sx, sy) in enumerate(QUADS):
        pb, W = build_petal(sx, sy)
        hscale(pb)
        W = hs_matrix(W)
        add_obj(f'CockpitPetal_{k}', make_mesh(pb, f'CockpitPetal_{k}', W, flat=True), W, body)
        sb, Ws = build_shutter(sx, sy)
        hscale(sb)
        Ws = hs_matrix(Ws)
        add_obj(f'CockpitShutter_{k}', make_mesh(sb, f'CockpitShutter_{k}', Ws), Ws, body)
    front_lights(body)


def front_lights(body):
    # marker lights keep their own colour: the shared atlas material's emission is tinted by the weapon mode
    blue = bpy.data.materials.new('Boss_GlowBlue')
    try:
        blue.use_nodes = True
        bsdf = next(n for n in blue.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
        bsdf.inputs['Base Color'].default_value = (*lin(CYAN), 1)
        bsdf.inputs['Emission Color'].default_value = (*lin(CYAN), 1)
        bsdf.inputs['Emission Strength'].default_value = 6.0
    except Exception:
        pass
    blue.diffuse_color = (*lin(CYAN), 1)
    bm = bmesh.new()
    for M, size in BLUE:
        rbox(bm, M, size, 0, 0.006, 1)
    for v in bm.verts:
        v.co = Vector([a * b for a, b in zip(v.co, HULL_SCALE)]) * R
    mesh = bpy.data.meshes.new('FrontLights')
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.append(blue)
    add_obj('FrontLights', mesh, Matrix.Identity(4), body)
