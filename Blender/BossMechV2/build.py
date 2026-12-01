import bpy, bmesh, sys, os, math, importlib, time
import numpy as np
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import lib
from lib import *

ARGS = sys.argv[sys.argv.index('--') + 1:]
OUT_BLEND, OUT_PNG, TEX_DIR, OUT_FBX = ARGS[:4]
OPTS = ARGS[4:]
PREVIEW = '--preview' in OPTS
PART_NAMES = ['body', 'front', 'top', 'guns', 'legs', 'rear', 'ladder']
if PREVIEW and OPTS.index('--preview') + 1 < len(OPTS):
    sel = OPTS[OPTS.index('--preview') + 1].split(',')
    PART_NAMES = [p for p in PART_NAMES if p in sel or 'all' in sel]
VIEWSET = OPTS[OPTS.index('--views') + 1] if '--views' in OPTS else 'sheet'
t0 = time.time()

scene = init()
parts = [importlib.import_module('parts.' + n) for n in PART_NAMES]

bm = bmesh.new()
for p in parts:
    if hasattr(p, 'body'):
        p.body(bm)
body_mesh = make_mesh(bm, 'Body') if len(bm.verts) else None
if body_mesh is None:
    bm.free()
add_obj('Body', body_mesh, Matrix.Identity(4), STATE['rig'])
for p in parts:
    if hasattr(p, 'objects'):
        p.objects()
print('GEOMETRY', round(time.time() - t0, 1), 's TRIS', STATE['TRIS'][0])

if not PREVIEW:
    import bake, anim
    bake.run(scene, TEX_DIR)
    anim.run(scene, OUT_BLEND)


# ================= Check renders =================
from preview import render_views, VIEWS
if VIEWSET == 'sheet':
    render_views(scene, [VIEWS[k] for k in ('front', 'q34', 'side', 'top')], OUT_PNG, 2, 640, 560, 24 if PREVIEW else 48)
elif VIEWSET != 'none':
    keys = VIEWSET.split(',')
    render_views(scene, [VIEWS[k] for k in keys], OUT_PNG, min(2, len(keys)), 800, 700, 24 if PREVIEW else 48)

if not PREVIEW or '--save' in OPTS:
    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
if not PREVIEW and OUT_FBX != '-':
    bpy.ops.export_scene.fbx(filepath=OUT_FBX, object_types={'MESH', 'EMPTY'}, use_selection=False,
                             apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=False, mesh_smooth_type='OFF', use_custom_props=False,
                             add_leaf_bones=False, bake_anim=True, bake_anim_use_all_bones=False,
                             bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False,
                             bake_anim_force_startend_keying=True, bake_anim_step=1.0,
                             bake_anim_simplify_factor=0.0, path_mode='STRIP')
print('DONE', round(time.time() - t0, 1), 's TRIS', STATE['TRIS'][0])
