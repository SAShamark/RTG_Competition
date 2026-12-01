import bpy, os, math
import numpy as np
from lib import *

TEX = 2048
AO_DISTANCE, AO_FLOOR, BEVEL_RADIUS = 0.30, 0.62, 0.012


def unwrap(scene):
    uniq = {}
    for o in scene.objects:
        if o.type == 'MESH' and not (o.data.materials and o.data.materials[0].name == 'Boss_GlowBlue'):
            uniq.setdefault(o.data.name, o)
    objs = list(uniq.values())
    for o in scene.objects:
        o.select_set(False)
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(55), island_margin=0.0)
    bpy.ops.uv.select_all(action='SELECT')
    bpy.ops.uv.average_islands_scale()
    try:
        bpy.ops.uv.pack_islands(rotate=True, margin_method='FRACTION', margin=0.002, shape_method='CONCAVE')
    except Exception as e:
        print('PACK_FALLBACK', e)
        bpy.ops.uv.pack_islands(margin=0.002)
    bpy.ops.object.mode_set(mode='OBJECT')
    return objs


def build_source(mat, entry, mode, image):
    name, hexstr, metal, smooth, emission = entry
    nt = mat.node_tree
    nt.nodes.clear()
    N, L = nt.nodes.new, nt.links.new
    tex = N('ShaderNodeTexImage')
    tex.image = image
    nt.nodes.active = tex
    out = N('ShaderNodeOutputMaterial')
    glow = emission > 0
    if mode == 'normal':
        bsdf = N('ShaderNodeBsdfPrincipled')
        if not glow:
            bev = N('ShaderNodeBevel')
            bev.samples = 8
            bev.inputs['Radius'].default_value = BEVEL_RADIUS
            L(bev.outputs[0], bsdf.inputs['Normal'])
        L(bsdf.outputs[0], out.inputs['Surface'])
        return
    em = N('ShaderNodeEmission')
    L(em.outputs[0], out.inputs['Surface'])
    rgb = N('ShaderNodeRGB')
    L(rgb.outputs[0], em.inputs['Color'])
    col = lin(hexstr)
    if mode == 'emission':
        rgb.outputs[0].default_value = (1, 1, 1, 1) if glow else (0, 0, 0, 1)
        return
    if mode == 'ms':
        rgb.outputs[0].default_value = (metal, smooth, 0, 1)
        return
    # albedo: flat paint colour darkened by a short-range AO only (clean glossy look, no wear)
    if glow:
        rgb.outputs[0].default_value = (*[c * 0.35 for c in col], 1)
        return
    rgb.outputs[0].default_value = (*col, 1)
    ao = N('ShaderNodeAmbientOcclusion')
    ao.only_local, ao.samples = True, 16
    ao.inputs['Distance'].default_value = AO_DISTANCE
    mr = N('ShaderNodeMapRange')
    L(ao.outputs['AO'], mr.inputs[0])
    mr.inputs[3].default_value, mr.inputs[4].default_value = AO_FLOOR, 1.0
    mul = N('ShaderNodeVectorMath')
    mul.operation = 'SCALE'
    L(rgb.outputs[0], mul.inputs[0])
    L(mr.outputs[0], mul.inputs[3])
    L(mul.outputs[0], em.inputs['Color'])


def save_image(img, tex_dir, name):
    img.filepath_raw = os.path.join(tex_dir, name)
    img.file_format = 'PNG'
    img.save()


def run(scene, tex_dir):
    objs = unwrap(scene)
    scene.render.engine = 'CYCLES'
    try:
        cp = bpy.context.preferences.addons['cycles'].preferences
        cp.compute_device_type = 'OPTIX'
        cp.get_devices()
        for d in cp.devices:
            d.use = d.type != 'CPU'
        scene.cycles.device = 'GPU'
    except Exception as e:
        print('GPU_SETUP_FAILED', e)
    os.makedirs(tex_dir, exist_ok=True)
    mats = STATE['MATS']
    passes = (('albedo', 'EMIT', 64, 'sRGB', (0.05, 0.04, 0.04, 1)), ('emission', 'EMIT', 1, 'sRGB', (0, 0, 0, 1)),
              ('ms', 'EMIT', 1, 'Non-Color', (0, 0.5, 0, 1)), ('normal', 'NORMAL', 16, 'Non-Color', (0.5, 0.5, 1, 1)))
    img = {}
    for o in scene.objects:
        o.select_set(False)
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    for mode, btype, samples, cspace, fill in passes:
        im = bpy.data.images.new(f'BossMech_{mode}', TEX, TEX, alpha=False)
        im.colorspace_settings.name = cspace
        im.generated_color = fill
        img[mode] = im
        for m, entry in zip(mats, PALETTE):
            build_source(m, entry, mode, im)
        scene.cycles.samples = samples
        bpy.ops.object.bake(type=btype, margin=8, use_clear=False)
        print('BAKED', mode)
    save_image(img['albedo'], tex_dir, 'BossMech_Albedo.png')
    save_image(img['emission'], tex_dir, 'BossMech_Emission.png')
    save_image(img['normal'], tex_dir, 'BossMech_Normal.png')
    px = np.array(img['ms'].pixels[:], dtype=np.float32).reshape(-1, 4)
    msa = np.stack([px[:, 0], px[:, 0], px[:, 0], px[:, 1]], axis=1)
    ms = bpy.data.images.new('BossMech_MetallicSmoothness', TEX, TEX, alpha=True)
    ms.colorspace_settings.name = 'Non-Color'
    ms.alpha_mode = 'CHANNEL_PACKED'
    ms.pixels.foreach_set(msa.ravel())
    save_image(ms, tex_dir, 'BossMech_MetallicSmoothness.png')
    bpy.data.images.remove(img.pop('ms'))

    fin = bpy.data.materials.new('BossMech')
    try:
        fin.use_nodes = True
    except Exception:
        pass
    nt = fin.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')

    def tex_node(im):
        n = nt.nodes.new('ShaderNodeTexImage')
        n.image = im
        return n

    t_alb, t_emi, t_nrm, t_ms = tex_node(img['albedo']), tex_node(img['emission']), tex_node(img['normal']), tex_node(ms)
    nt.links.new(t_alb.outputs['Color'], bsdf.inputs['Base Color'])
    tint = nt.nodes.new('ShaderNodeMix')
    tint.data_type, tint.blend_type = 'RGBA', 'MULTIPLY'
    tint.inputs[0].default_value = 1.0
    tint.inputs[7].default_value = (1.0, 0.55, 0.12, 1)
    nt.links.new(t_emi.outputs['Color'], tint.inputs[6])
    nt.links.new(tint.outputs[2], bsdf.inputs['Emission Color'])
    bsdf.inputs['Emission Strength'].default_value = 3.0
    nt.links.new(t_ms.outputs['Color'], bsdf.inputs['Metallic'])
    inv = nt.nodes.new('ShaderNodeMath')
    inv.operation = 'SUBTRACT'
    inv.inputs[0].default_value = 1.0
    nt.links.new(t_ms.outputs['Alpha'], inv.inputs[1])
    nt.links.new(inv.outputs[0], bsdf.inputs['Roughness'])
    nmap = nt.nodes.new('ShaderNodeNormalMap')
    nt.links.new(t_nrm.outputs['Color'], nmap.inputs['Color'])
    nt.links.new(nmap.outputs[0], bsdf.inputs['Normal'])
    for o in objs:
        o.data.materials.clear()
        o.data.materials.append(fin)
        o.data.polygons.foreach_set('material_index', [0] * len(o.data.polygons))
        o.data.update()
    for m in mats:
        bpy.data.materials.remove(m)
