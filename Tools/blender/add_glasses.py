# Adds thin rectangular metal reading glasses to a rigged cast member, fitted to its eyeballs,
# parented to the Head bone, and re-exports the character FBX.
# blender -b SourceArt/Meshy/Boss/Boss_Rigged.blend -P Tools/blender/add_glasses.py -- Boss
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix
NAME = sys.argv[sys.argv.index('--') + 1]
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
arm = bpy.data.objects[f"Rig_{NAME}"]; body = bpy.data.objects[f"Skin_{NAME}"]
eL = bpy.data.objects['EyeL'].matrix_world.translation.copy(); eR = bpy.data.objects['EyeR'].matrix_world.translation.copy()
for o in [o for o in bpy.data.objects if o.name.startswith('Glasses')]: bpy.data.objects.remove(o)
fwd = Vector((0, -1, 0)); up = Vector((0, 0, 1)); left = up.cross(fwd).normalized()
R = 0.0122
mid = (eL + eR) / 2

def mat(name, col, alpha=1.0, rough=0.25, metal=1.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Roughness'].default_value = rough
    b.inputs['Metallic'].default_value = metal; b.inputs['Alpha'].default_value = alpha
    return m
frame_m = mat("GlassesFrame", (0.55, 0.50, 0.42), rough=0.3, metal=1.0)
lens_m = mat("GlassesLens", (0.9, 0.92, 0.95), alpha=0.12, rough=0.02, metal=0.0)

def rrect(cx, w, h, r, n=8):
    """Rounded rectangle outline in the lens plane (x along left, y along up)."""
    pts = []
    for (sx, sy, a0) in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)):
        c = Vector((cx + sx * (w / 2 - r), sy * (h / 2 - r)))
        for i in range(n + 1):
            a = math.radians(a0 + 90 * i / n)
            pts.append(c + Vector((math.cos(a), math.sin(a))) * r)
    return pts

plane_z = -(R * 1.0) - 0.0145            # lens plane, in front of each eyeball's centre
def to_world(p2, depth, side_x):
    return mid + left * p2.x + up * (p2.y - 0.002) + fwd * (R + 0.0145 + depth)

curves = []
def tube(points3, radius, name):
    cu = bpy.data.curves.new(name, 'CURVE'); cu.dimensions = '3D'
    sp = cu.splines.new('POLY'); sp.points.add(len(points3) - 1)
    for p, q in zip(sp.points, points3): p.co = (*q, 1)
    sp.use_cyclic_u = name.startswith('rim')
    cu.bevel_depth = radius; cu.bevel_resolution = 2
    o = bpy.data.objects.new(name, cu); bpy.context.collection.objects.link(o); o.data.materials.append(frame_m)
    curves.append(o); return o

half = (eL - eR).length / 2
W, H = 0.050, 0.033
lens_objs = []
for side in (1, -1):
    cx = side * half
    outline = rrect(cx, W, H, 0.007)
    pts3 = [to_world(p, 0.002 * ((p.x - cx) / (W / 2)) ** 2 * -1, side) for p in outline]   # slight wrap
    tube(pts3, 0.0011, f"rim{side}")
    bm = bmesh.new(); vs = [bm.verts.new(p) for p in pts3]; bm.faces.new(vs)
    me = bpy.data.meshes.new(f"lens{side}"); bm.to_mesh(me); bm.free()
    lo = bpy.data.objects.new(f"lens{side}", me); bpy.context.collection.objects.link(lo); me.materials.append(lens_m)
    lens_objs.append(lo)
# bridge and temple arms
b0 = to_world(Vector((half - W / 2, H * 0.18)), 0, 1); b1 = to_world(Vector((-half + W / 2, H * 0.18)), 0, -1)
bm_mid = (b0 + b1) / 2 + up * 0.004 - fwd * 0.002
tube([b0, bm_mid, b1], 0.0012, "bridge")
for side in (1, -1):
    hinge = to_world(Vector((side * (half + W / 2), H * 0.32)), 0, side)
    ear = hinge - fwd * 0.10 + left * side * 0.012 - up * 0.006
    bend = ear - fwd * 0.012 - up * 0.022
    tube([hinge, hinge - fwd * 0.004 + left * side * 0.004, ear, bend], 0.0011, f"temple{side}")

bpy.ops.object.select_all(action='DESELECT')
for o in curves: o.select_set(True)
bpy.context.view_layer.objects.active = curves[0]
bpy.ops.object.convert(target='MESH')
for o in lens_objs: o.select_set(True)
bpy.ops.object.join()
g = bpy.context.object; g.name = "Glasses"
bpy.context.scene.cursor.location = mid; bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
mw = g.matrix_world.copy(); g.parent = arm; g.parent_type = 'BONE'; g.parent_bone = 'Head'; g.matrix_world = mw

out = os.path.join(ROOT, "Assets", "Art", "Characters", "Cast", NAME, f"{NAME}.fbx")
for o in bpy.data.objects: o.select_set(o.name in (arm.name, body.name, 'EyeL', 'EyeR', 'Glasses'))
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                         add_leaf_bones=False, use_armature_deform_only=False, bake_anim=True, bake_anim_use_all_actions=True,
                         path_mode='STRIP', embed_textures=False, mesh_smooth_type='FACE', use_tspace=True)
bpy.ops.wm.save_mainfile()
print('glasses added and exported', out)
