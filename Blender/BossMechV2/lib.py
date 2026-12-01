import bpy, bmesh, math
from bpy_extras.io_utils import axis_conversion
from mathutils import Vector, Matrix

# ---- skeleton contract (same numbers as V1: the clips and the Unity prefab depend on them) ----
R = 1.4
LS = 1.18   # V1 legs and guns, scaled up to the bigger V2 hull
ZC = 1.87 * LS
RB = 0.965
HS = 1.22   # V2 hull is 22 % bigger than V1 (concept proportions: the body dominates, the legs are pillars)
VS = 1.15   # and stretched vertically into an upright egg
HULL_SCALE = Vector((HS, HS, HS * VS))
FRONT_LEG_LON, REAR_LEG_LON = 58.0, 122.0
HOLE_LON, HOLE_LAT = (129.0, 159.0), (30.5, 52.5)   # inside one hull cell (126..162, 28..55)
PY = Vector((0.90, 0, -0.44)) * LS
H, K, A = Vector((1.18, 0, -0.44)) * LS, Vector((1.74, 0, -0.20)) * LS, Vector((1.90, 0, -1.60)) * LS
GUN_C = Vector((1.30, 0, 0.64)) * LS
GUN_P = Vector((1.03, 0, 0.62)) * LS
NECK = Vector((0, -0.50, 0.87))
LADDER_UPPER, LADDER_LOWER, LADDER_ANGLE = 0.92, 0.92, 68.0
LADDER_NEST, LADDER_BACK = 0.02, 0.03
HEART_FLARE, SHUTTER_SLIDE = 0.0, 0.0
SHUTTER_FOLD = math.radians(92)
NOZZLE_FLARE, NOZZLE_PINCH, FLAP_OPEN, TANK_RAISE, TANK_SPREAD = 14.0, 34.0, 68.0, 80.0, 0.09

# ---- palette (sRGB hex from the concept) ----
PALETTE = [
    ('Boss_Red', '#D8241D', 0.0, 0.50, 0.0),
    ('Boss_Dark', '#2E2D32', 0.1, 0.38, 0.0),
    ('Boss_Yellow', '#FFA914', 0.0, 0.48, 0.0),
    ('Boss_Grey', '#55585F', 0.45, 0.48, 0.0),
    ('Boss_Metal', '#A4A8B0', 0.7, 0.55, 0.0),
    ('Boss_Rubber', '#1B1B1F', 0.0, 0.30, 0.0),
    ('Boss_GlowOrange', '#FFB13A', 0.0, 0.85, 6.0),
    ('Boss_GlowYellow', '#FFE27A', 0.0, 0.85, 5.0),
    ('Boss_GlowRed', '#FF3A20', 0.0, 0.85, 6.0),
    ('Boss_Cabin', '#3A3330', 0.0, 0.40, 0.0),
    ('Boss_Seat', '#7A2412', 0.0, 0.35, 0.0),
]
RED, DRK, YEL, GRY, MET, RUB, GLO, GLY, GLR, CAB, SEAT = range(len(PALETTE))
GLOWS = (GLO, GLY, GLR)
CYAN = '#46D9FF'
X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))


def lin(hexstr):
    c = [int(hexstr[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return tuple(v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4 for v in c)


def make_mat(name, hexstr, metal, smooth, emission):
    m = bpy.data.materials.new(name)
    try:
        m.use_nodes = True
    except Exception:
        pass
    col = lin(hexstr)
    bsdf = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Base Color'].default_value = (*col, 1)
    bsdf.inputs['Metallic'].default_value = metal
    bsdf.inputs['Roughness'].default_value = 1 - smooth
    if emission:
        bsdf.inputs['Emission Color'].default_value = (*col, 1)
        bsdf.inputs['Emission Strength'].default_value = emission
    m.diffuse_color = (*col, 1)
    return m


# ---- math ----
def T(v):
    return Matrix.Translation(Vector(v))


def RXd(a):
    return Matrix.Rotation(math.radians(a), 4, 'X')


def RYd(a):
    return Matrix.Rotation(math.radians(a), 4, 'Y')


def RZd(a):
    return Matrix.Rotation(math.radians(a), 4, 'Z')


def S(x, y=None, z=None):
    return Matrix.Diagonal(Vector((x, x if y is None else y, x if z is None else z, 1)))


def AY(p):
    return T(p) @ RXd(90)


def AX(p):
    return T(p) @ RYd(90)


def axis(M, i):
    return M.to_3x3().col[i].copy()


def frame(z, x_hint=None):
    z = Vector(z).normalized()
    x = None
    for h in (x_hint, X, Y, Z):
        if h is None:
            continue
        x = Vector(h) - Vector(h).dot(z) * z
        if x.length > 1e-4:
            break
    x.normalize()
    y = z.cross(x)
    return Matrix((x, y, z)).transposed().to_4x4()


def sdir(lon, lat):
    lo, la = math.radians(lon), math.radians(lat)
    return Vector((math.sin(lo) * math.cos(la), -math.cos(lo) * math.cos(la), math.sin(la)))


def ML(lon):
    return RZd(lon - 90)


FF = frame(-Y, X)
FF_ROT = FF.to_3x3()
LEGS = (('FL', FRONT_LEG_LON), ('FR', -FRONT_LEG_LON), ('RL', REAR_LEG_LON), ('RR', -REAR_LEG_LON))
LADDER_HINGE = FF @ Vector((0, -0.82, 1.14))


def fdir(x, y):
    """Unit direction on the front of the hull: x right, y up in the front frame."""
    return FF_ROT @ Vector((x, y, math.sqrt(max(1e-6, 1 - x * x - y * y))))


FACE_K = 0.55


def fface(x, y):
    """Point on the flattened front face (the concept's front is a raised, almost flat disc, not the sphere)."""
    return FF_ROT @ Vector((x, y, math.sqrt(max(1e-6, 1 - FACE_K * (x * x + y * y)))))


def on_front(d, r, x_hint):
    return T(d * r) @ frame(d, x_hint)


# ---- raw primitives (V1) ----
def set_mat(verts, mi):
    for f in {f for v in verts for f in v.link_faces}:
        f.material_index = mi


def poly(bm, pts, mi, hint):
    uniq = []
    for p in pts:
        if not any((p - q).length < 1e-6 for q in uniq):
            uniq.append(p)
    if len(uniq) < 3:
        return None
    f = bm.faces.new([bm.verts.new(p) for p in uniq])
    f.normal_update()
    if f.normal.dot(hint) < 0:
        f.normal_flip()
    f.material_index = mi
    return f


def box(bm, M, size, mi):
    r = bmesh.ops.create_cube(bm, size=1.0, matrix=M @ Matrix.Diagonal(Vector((*size, 1))))
    set_mat(r['verts'], mi)


def cyl(bm, M, r, depth, segs, mi, r2=None):
    res = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r,
                                radius2=r if r2 is None else r2, depth=depth, matrix=M)
    set_mat(res['verts'], mi)


def tube(bm, p0, p1, r, segs, mi):
    p0, p1 = Vector(p0), Vector(p1)
    cyl(bm, T((p0 + p1) / 2) @ frame(p1 - p0), r, (p1 - p0).length, segs, mi)


def lathe(bm, M, profile, mats, segs, a0=0.0, a1=360.0):
    rot = M.to_3x3()
    for s in range(len(profile) - 1):
        (r0, z0), (r1, z1) = profile[s], profile[s + 1]
        nr, nz = (z1 - z0), -(r1 - r0)
        mi = mats if isinstance(mats, int) else mats[s]
        for k in range(segs):
            b0 = math.radians(a0 + (a1 - a0) * k / segs)
            b1 = math.radians(a0 + (a1 - a0) * (k + 1) / segs)
            bmid = (b0 + b1) / 2
            pts = [M @ Vector((r * math.cos(a), r * math.sin(a), z))
                   for r, z, a in ((r0, z0, b0), (r0, z0, b1), (r1, z1, b1), (r1, z1, b0))]
            poly(bm, pts, mi, rot @ Vector((nr * math.cos(bmid), nr * math.sin(bmid), nz)))


def sector(bm, M, r0, r1, a0, a1, z0, z1, mi, segs):
    lathe(bm, M, [(r0, z0), (r1, z0), (r1, z1), (r0, z1), (r0, z0)], mi, segs, a0, a1)
    rot = M.to_3x3()
    for a, s in ((a0, -1), (a1, 1)):
        c, sn = math.cos(math.radians(a)), math.sin(math.radians(a))
        pts = [M @ Vector((r * c, r * sn, z)) for r, z in ((r0, z0), (r1, z0), (r1, z1), (r0, z1))]
        poly(bm, pts, mi, rot @ Vector((-sn * s, c * s, 0)))


def cbox(bm, M, size, mi, ch=0.03, taper=(1.0, 1.0)):
    """V1 chamfered box, kept for the cabin interior."""
    h = [s / 2 for s in size]
    ch = min(ch, min(h) * 0.6)
    centre = M @ Vector((0, 0, 0))

    def vert(s, a):
        p = [s[i] * (h[i] - (ch if i != a else 0)) for i in range(3)]
        t = (p[2] / h[2] + 1) / 2
        p[0] *= 1 + (taper[0] - 1) * t
        p[1] *= 1 + (taper[1] - 1) * t
        return M @ Vector(p)

    def face(pts):
        poly(bm, pts, mi, sum(pts, Vector()) / len(pts) - centre)

    for a in range(3):
        b, c = (a + 1) % 3, (a + 2) % 3
        for sa in (-1, 1):
            pts = []
            for sb, sc in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                s = [0, 0, 0]
                s[a], s[b], s[c] = sa, sb, sc
                pts.append(vert(s, a))
            face(pts)
    for a, b, c in ((0, 1, 2), (1, 2, 0), (2, 0, 1)):
        for sa in (-1, 1):
            for sb in (-1, 1):
                lo, hi = [0, 0, 0], [0, 0, 0]
                lo[a], lo[b], lo[c] = sa, sb, -1
                hi[a], hi[b], hi[c] = sa, sb, 1
                face([vert(lo, a), vert(hi, a), vert(hi, b), vert(lo, b)])
    for sx in (-1, 1):
        for sy in (-1, 1):
            for sz in (-1, 1):
                s = [sx, sy, sz]
                face([vert(s, 0), vert(s, 1), vert(s, 2)])


# ---- soft primitives: each piece is built and bevelled in its own bmesh, then merged ----
def merge(dst, src):
    src.verts.index_update()
    vm = [dst.verts.new(v.co) for v in src.verts]
    for f in src.faces:
        try:
            nf = dst.faces.new([vm[v.index] for v in f.verts])
        except ValueError:
            continue
        nf.material_index = f.material_index
    src.free()


def soften(tb, r, segs, edges=None):
    if r <= 0:
        return
    edges = list(tb.edges) if edges is None else edges
    # material=-1: bevel faces take the material of the faces they join (the op's default is slot 0)
    bmesh.ops.bevel(tb, geom=edges, offset=r, offset_type='OFFSET', segments=segs, profile=0.5,
                    affect='EDGES', clamp_overlap=True, material=-1)


def prism(bm, bottom, top, mi, r=0.0, segs=2, cap_bottom=True, soft='top', top_mi=None):
    """Closed prism between two matching rings (bottom on the hull, top outside); bevels the top rim."""
    tb = bmesh.new()
    vb = [tb.verts.new(p) for p in bottom]
    vt = [tb.verts.new(p) for p in top]
    n = len(bottom)
    ftop = tb.faces.new(vt)
    if cap_bottom:
        tb.faces.new(list(reversed(vb)))
    for k in range(n):
        j = (k + 1) % n
        tb.faces.new([vb[k], vb[j], vt[j], vt[k]])
    bmesh.ops.recalc_face_normals(tb, faces=tb.faces)
    for f in tb.faces:
        f.material_index = mi
    if top_mi is not None:
        ftop.material_index = top_mi
    if soft == 'top':
        edges = [e for e in tb.edges if all(v in vt for v in e.verts)]
    elif soft == 'all':
        edges = list(tb.edges)
    else:
        edges = []
    if edges:
        soften(tb, r, segs, edges)
    merge(bm, tb)


def rbox(bm, M, size, mi, r=0.02, segs=2, taper=(1.0, 1.0)):
    tb = bmesh.new()
    res = bmesh.ops.create_cube(tb, size=1.0)
    for v in res['verts']:
        p = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
        t = (v.co.z + 0.5)
        p.x *= 1 + (taper[0] - 1) * t
        p.y *= 1 + (taper[1] - 1) * t
        v.co = p
    soften(tb, min(r, min(size) * 0.45), segs)
    bmesh.ops.transform(tb, matrix=M, verts=tb.verts)
    for f in tb.faces:
        f.material_index = mi
    merge(bm, tb)


def rcyl(bm, M, r, depth, segs, mi, bev=0.015, bsegs=2, r2=None):
    tb = bmesh.new()
    bmesh.ops.create_cone(tb, cap_ends=True, cap_tris=False, segments=segs, radius1=r,
                          radius2=r if r2 is None else r2, depth=depth)
    if bev > 0:
        rim = [e for e in tb.edges if abs(e.verts[0].co.z - e.verts[1].co.z) < 1e-6
               and abs(abs(e.verts[0].co.z) - depth / 2) < 1e-6]
        soften(tb, min(bev, depth * 0.45), bsegs, rim)
    bmesh.ops.transform(tb, matrix=M, verts=tb.verts)
    for f in tb.faces:
        f.material_index = mi
    merge(bm, tb)


def ngon(n, rad, rot=0.0, sx=1.0, sy=1.0):
    return [Vector((rad * sx * math.cos(math.radians(rot + 360 * k / n)),
                    rad * sy * math.sin(math.radians(rot + 360 * k / n)), 0)) for k in range(n)]


def outline_prism(bm, M, pts2d, depth, mi, r=0.02, segs=2, z0=0.0):
    """Extrude a planar outline (local XY) along local Z from z0 to z0+depth, soft on both rims."""
    bottom = [M @ Vector((p.x, p.y, z0)) for p in pts2d]
    top = [M @ Vector((p.x, p.y, z0 + depth)) for p in pts2d]
    prism(bm, bottom, top, mi, r, segs, soft='all')


def ring_prism(bm, M, outer, inner, depth, mi, r=0.015, segs=2, z0=0.0, inner_mi=None):
    """Frame between two matching planar outlines, extruded along local Z."""
    tb = bmesh.new()
    n = len(outer)

    def ring(pts, z):
        return [tb.verts.new(M @ Vector((p.x, p.y, z))) for p in pts]

    ob, ot, ib, it = ring(outer, z0), ring(outer, z0 + depth), ring(inner, z0), ring(inner, z0 + depth)
    faces = []
    for k in range(n):
        j = (k + 1) % n
        faces.append((tb.faces.new([ot[k], ot[j], it[j], it[k]]), mi))
        faces.append((tb.faces.new([ob[j], ob[k], ib[k], ib[j]]), mi))
        faces.append((tb.faces.new([ob[k], ob[j], ot[j], ot[k]]), mi))
        faces.append((tb.faces.new([ib[j], ib[k], it[k], it[j]]), mi if inner_mi is None else inner_mi))
    bmesh.ops.recalc_face_normals(tb, faces=tb.faces)
    for f, m in faces:
        f.material_index = m
    soften(tb, r, segs, [e for e in tb.edges if all(v in ot or v in it for v in e.verts)])
    merge(bm, tb)


EXCLUDE = []  # predicates(direction): no hull facet here (another part covers it)
HOLES = []    # predicates(direction): open hole, no facet and no dark under-sphere
BLUE = []     # (matrix, size) of the cyan marker lights, hull space -> FrontLights object


def loft(bm, rings, mi, r=0.0, segs=2, soft=(), cap_bottom=True, cap_top=True, mats=None, top_mi=None, face_to=None):
    """Closed solid through matching rings (first = bottom); bevels the loop edges of the rings in `soft`."""
    tb = bmesh.new()
    vr = [[tb.verts.new(p) for p in ring] for ring in rings]
    n = len(rings[0])
    faces = []
    for i in range(len(rings) - 1):
        for k in range(n):
            j = (k + 1) % n
            faces.append((tb.faces.new([vr[i][k], vr[i][j], vr[i + 1][j], vr[i + 1][k]]),
                          mi if mats is None else mats[i]))
    if cap_top:
        faces.append((tb.faces.new(vr[-1]), mi if top_mi is None else top_mi))
    if cap_bottom:
        faces.append((tb.faces.new(list(reversed(vr[0]))), mi))
    bmesh.ops.recalc_face_normals(tb, faces=tb.faces)
    for f, m in faces:
        f.material_index = m
        # interiors seen from inside (single-sided in Unity): turn every face towards that point
        if face_to is not None:
            f.normal_update()
            if f.normal.dot(face_to - f.calc_center_median()) < 0:
                f.normal_flip()
    if r > 0 and soft:
        edges = []
        for i in soft:
            ring = set(vr[i])
            edges += [e for e in tb.edges if e.verts[0] in ring and e.verts[1] in ring]
        soften(tb, r, segs, edges)
    merge(bm, tb)


def octo(ax, ay, c):
    return [Vector((*p, 0)) for p in ((ax, -ay + c), (ax, ay - c), (ax - c, ay), (-ax + c, ay), (-ax, ay - c), (-ax, -ay + c),
                                (-ax + c, -ay), (ax - c, -ay))]


def densify(pts, n, closed=True):
    out = []
    m = len(pts) if closed else len(pts) - 1
    for k in range(m):
        a, b = pts[k], pts[(k + 1) % len(pts)]
        for i in range(n):
            out.append(a.lerp(b, i / n))
    if not closed:
        out.append(pts[-1])
    return out


def on_sphere(pts2d, r, oy=0.0):
    return [fdir(p.x, p.y + oy) * r for p in pts2d]


def on_plane(dirs, mid, dist):
    return [d * (dist / d.dot(mid)) for d in dirs]


def hull(bm, build):
    """Run build(tmp) and merge it scaled by HS (everything laid on the hull sphere)."""
    tb = bmesh.new()
    build(tb)
    hscale(tb)
    merge(bm, tb)


def hscale(bm):
    bmesh.ops.scale(bm, vec=HULL_SCALE, verts=bm.verts)
    return bm


def hs_matrix(W):
    W = W.copy()
    W.translation = Vector([a * b for a, b in zip(W.translation, HULL_SCALE)])
    return W


# ---- scene / objects ----
STATE = dict(scene=None, OBJ_W={}, TRIS=[0], MATS=[], root=None, rig=None)
OBJ_W = STATE['OBJ_W']


def init():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.data.scenes[0] if bpy.data.scenes else bpy.data.scenes.new('Scene')
    bpy.context.window.scene = scene
    STATE['scene'] = scene
    STATE['MATS'][:] = [make_mat(*p) for p in PALETTE]
    axis_m = axis_conversion(to_forward='-Z', to_up='Y').to_4x4()
    root = bpy.data.objects.new('BossMech', None)
    scene.collection.objects.link(root)
    root.matrix_basis = axis_m.inverted()
    rig = bpy.data.objects.new('Rig', None)
    scene.collection.objects.link(rig)
    rig.parent = root
    rig.matrix_basis = axis_m
    OBJ_W.clear()
    OBJ_W['Rig'] = Matrix.Identity(4)
    STATE['root'], STATE['rig'] = root, rig
    return scene


SHARP_ANGLE = math.radians(55)


def make_mesh(bm, name, W=None, mirror=False, flat=False):
    W = W or Matrix.Identity(4)
    if mirror:
        bmesh.ops.scale(bm, vec=Vector((-1, 1, 1)), verts=bm.verts)
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    inv = W.inverted()
    for v in bm.verts:
        v.co = (inv @ v.co) * R
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    for f in bm.faces:
        f.smooth = True
    for e in bm.edges:
        fs = e.link_faces
        e.smooth = (not flat and len(fs) == 2 and fs[0].material_index == fs[1].material_index
                    and e.calc_face_angle(3.14) < SHARP_ANGLE)
    used = sorted({f.material_index for f in bm.faces})
    for f in bm.faces:
        f.material_index = used.index(f.material_index)
    mesh = bpy.data.meshes.new(name + '_raw')
    bm.to_mesh(mesh)
    bm.free()
    for mi in used:
        mesh.materials.append(STATE['MATS'][mi])
    # weighted normals keep big flat panels flat while the bevel strips stay round
    scene = STATE['scene']
    tmp = bpy.data.objects.new('_wn', mesh)
    scene.collection.objects.link(tmp)
    mod = tmp.modifiers.new('wn', 'WEIGHTED_NORMAL')
    mod.mode, mod.keep_sharp, mod.weight = 'FACE_AREA', True, 50
    dg = bpy.context.evaluated_depsgraph_get()
    out = bpy.data.meshes.new_from_object(tmp.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
    bpy.data.objects.remove(tmp)
    bpy.data.meshes.remove(mesh)
    out.name = name
    return out


def add_obj(name, mesh, W, parent):
    scene = STATE['scene']
    Wm = W.copy()
    Wm.translation = W.translation * R + Vector((0, 0, ZC * R))
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)
    OBJ_W[name] = Wm
    obj.parent = parent
    obj.matrix_basis = OBJ_W[parent.name].inverted() @ Wm
    if mesh:
        STATE['TRIS'][0] += sum(len(p.vertices) - 2 for p in mesh.polygons)
    return obj


def obj(name):
    return bpy.data.objects[name]
