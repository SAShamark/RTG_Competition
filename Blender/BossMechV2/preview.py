import bpy, os, math, sys
import numpy as np
from mathutils import Vector

def render_views(scene, views, out_png, cols, w, h, samples=24):
    cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam'))
    scene.collection.objects.link(cam)
    scene.camera = cam
    world = bpy.data.worlds.new('W')
    try:
        world.use_nodes = True
    except Exception:
        pass
    bg = next((n for n in world.node_tree.nodes if n.type == 'BACKGROUND'), None)
    bg.inputs[0].default_value = (0.80, 0.81, 0.83, 1)
    bg.inputs[1].default_value = 0.55
    scene.world = world
    lights = []
    for rot, energy in (((48, 0, -32), 3.6), ((70, 0, 150), 2.2), ((95, 0, 30), 0.8)):
        l = bpy.data.objects.new('Sun', bpy.data.lights.new('Sun', 'SUN'))
        l.data.energy, l.data.angle = energy, 0.2
        l.rotation_euler = tuple(math.radians(a) for a in rot)
        scene.collection.objects.link(l)
        lights.append(l)
    scene.render.engine = 'CYCLES'
    try:
        cp = bpy.context.preferences.addons['cycles'].preferences
        cp.compute_device_type = 'OPTIX'
        cp.get_devices()
        for d in cp.devices:
            d.use = d.type != 'CPU'
        scene.cycles.device = 'GPU'
    except Exception as e:
        print('GPU', e)
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    scene.view_settings.view_transform = 'Standard'
    scene.render.resolution_x, scene.render.resolution_y = w, h
    tiles = []
    for frame, loc, target, lens in views:
        scene.frame_set(frame)
        cam.location = loc
        cam.data.lens = lens
        cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
        path = os.path.join(os.path.dirname(out_png), f'_v{len(tiles)}.png')
        scene.render.filepath = path
        bpy.ops.render.render(write_still=True)
        img = bpy.data.images.load(path)
        tiles.append(np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4))
        bpy.data.images.remove(img)
        os.remove(path)
    rows = [np.concatenate(tiles[i:i + cols], axis=1) for i in range(0, len(tiles), cols)]
    sheet = np.concatenate(rows[::-1], axis=0)
    out = bpy.data.images.new('sheet', w * cols, h * len(rows), alpha=True)
    out.pixels.foreach_set(sheet.ravel())
    out.filepath_raw = out_png
    out.file_format = 'PNG'
    out.save()
    bpy.data.images.remove(out)
    for o in [cam] + lights:
        bpy.data.objects.remove(o)
    scene.frame_set(0)


V = Vector
VIEWS = {
    'front': (0, V((0, -16.0, 3.0)), V((0, 0, 2.15)), 62),
    'q34': (0, V((7.5, -12.5, 5.2)), V((0, 0, 2.3)), 50),
    'side': (0, V((-11.5, 6.5, 4.6)), V((0, 0, 2.2)), 50),
    'top': (0, V((4.5, -6.0, 6.6)), V((0, 0, 4.3)), 30),
    'closeup': (0, V((0, -9.5, 4.4)), V((0, 0, 3.3)), 45),
    'legs': (0, V((9.0, -9.0, 1.6)), V((1.5, -1.5, 1.3)), 50),
    'concept': (0, V((0, -19.0, 3.4)), V((0, 0, 2.55)), 58),
    'cabin': (0, V((0, 0.3, 3.55)), V((0, -3.0, 3.9)), 22),
    'cabin_side': (0, V((0, 0.3, 3.55)), V((3.0, -1.0, 3.6)), 22),
    'back': (0, V((0, 19.0, 3.4)), V((0, 0, 2.6)), 58),
    'rear': (0, V((-5.5, 7.5, 5.2)), V((0, 0, 2.7)), 45),
    'frame': (0, V((1.2, -4.6, 3.2)), V((0.4, -1.2, 2.9)), 50),
}


if __name__ == '__main__':
    # blender -b file.blend --python preview.py -- out.png frame:view [frame:view ...]
    args = sys.argv[sys.argv.index('--') + 1:]
    views = []
    for a in args[1:]:
        f, v = a.split(':')
        fr, loc, tgt, lens = VIEWS[v]
        views.append((int(f), loc, tgt, lens))
    render_views(bpy.context.scene, views, args[0], min(2, len(views)), 800, 700, 32)
