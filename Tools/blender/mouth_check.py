# Close-up of the mouth at rest and open, with the lip cut drawn in red.
import bpy, sys, os, bmesh, numpy as np
from mathutils import Vector
out = sys.argv[sys.argv.index('--') + 1]
body = next(o for o in bpy.data.objects if o.name.startswith('Skin_'))
eyeL = bpy.data.objects['EyeL'].matrix_world.translation; eyeR = bpy.data.objects['EyeR'].matrix_world.translation
mid = (eyeL + eyeR) / 2; tgt = mid + Vector((0, -0.03, -0.065))
s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 12; s.render.resolution_x = 640; s.render.resolution_y = 400
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); s.collection.objects.link(cam); s.camera = cam; cam.data.lens = 85
cam.location = tgt + Vector((0, -0.28, 0.02)); cam.rotation_euler = (tgt - cam.location).to_track_quat('-Z', 'Y').to_euler()
w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[1].default_value = 0.8
kb = body.data.shape_keys.key_blocks
for name, vals in (('rest', {}), ('aa', {'viseme_aa': 1})):
    for k in kb: k.value = 0
    for k, v in vals.items(): kb[k].value = v
    s.render.filepath = out.replace('.png', f'_{name}.png'); bpy.ops.render.render(write_still=True)
