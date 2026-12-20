# Renders face close-ups of a rigged cast member in a few expressions, side by side.
# blender -b SourceArt/Meshy/<Name>/<Name>_Rigged.blend -P Tools/blender/face_check.py -- <out.png>
import bpy, sys, os, numpy as np
from mathutils import Vector
out = sys.argv[sys.argv.index('--') + 1]
body = next(o for o in bpy.data.objects if o.name.startswith('Skin_'))
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
head = arm.matrix_world @ arm.data.bones['Head'].head_local
eyeL = bpy.data.objects['EyeL'].matrix_world.translation; eyeR = bpy.data.objects['EyeR'].matrix_world.translation
mid = (eyeL + eyeR) / 2
fwd = Vector((0, -1, 0))
s = bpy.context.scene
s.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'CYCLES'
if s.render.engine == 'CYCLES': s.cycles.samples = 16
s.render.resolution_x = 512; s.render.resolution_y = 640
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); s.collection.objects.link(cam); s.camera = cam
cam.data.lens = 85
target = mid + Vector((0, 0, -0.03))
cam.location = target + fwd * 0.55 + Vector((0.08, 0, 0.02))
cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs[1].default_value = 0.25
for i, (loc, e) in enumerate((((0.6, -1.2, 1.9), 110), ((-1, -0.8, 1.6), 35))):
    l = bpy.data.objects.new(f'l{i}', bpy.data.lights.new(f'l{i}', 'AREA')); l.data.energy = e; l.data.size = 1
    s.collection.objects.link(l); l.location = Vector(loc); l.rotation_euler = (Vector((0, 0, 1.6)) - l.location).to_track_quat('-Z', 'Y').to_euler()
kb = body.data.shape_keys.key_blocks
states = [('neutral', {}), ('blink', {'eyeBlink_L': 1, 'eyeBlink_R': 1}), ('aa', {'viseme_aa': 1}),
          ('smile', {'mouthSmile_L': 1, 'mouthSmile_R': 1, 'cheekSquint_L': .5, 'cheekSquint_R': .5}),
          ('O', {'viseme_O': 1}), ('worry', {'Concern': 1, 'browInnerUp': .5})]
tiles = []
for name, vals in states:
    for k in kb: k.value = 0
    for k, v in vals.items(): kb[k].value = v
    p = os.path.join(os.path.dirname(out), f'_tile_{os.path.basename(out)}_{name}.png'); s.render.filepath = p
    bpy.ops.render.render(write_still=True); tiles.append(p)
imgs = [bpy.data.images.load(p) for p in tiles]
W, H = imgs[0].size; cols = 3; rows = 2
canvas = np.zeros((H * rows, W * cols, 4), np.float32)
for i, im in enumerate(imgs):
    a = np.array(im.pixels[:], np.float32).reshape(H, W, 4); r, c = divmod(i, cols)
    canvas[(rows - 1 - r) * H:(rows - r) * H, c * W:(c + 1) * W] = a
o = bpy.data.images.new('sheet', W * cols, H * rows); o.pixels.foreach_set(canvas.ravel()); o.filepath_raw = out; o.file_format = 'PNG'; o.save()
for p in tiles: os.remove(p)
print('sheet', out)
