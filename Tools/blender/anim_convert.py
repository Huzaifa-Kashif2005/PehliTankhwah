# Converts Meshy animation GLBs (played on Bilal's rig) to FBX clips with the project's bone names,
# so Unity's Humanoid retargeting can play them on any cast member.
# blender -b --factory-startup -P Tools/blender/anim_convert.py -- <in.glb> <out.fbx> [ClipName]
import bpy, sys, os
sys.path.insert(0, os.path.dirname(__file__))
from bone_names import project_name
a = sys.argv[sys.argv.index('--') + 1:]
src, out = a[0], a[1]; single = a[2] if len(a) > 2 else None
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
for o in [o for o in bpy.data.objects if o.type == 'MESH']: bpy.data.objects.remove(o)
ren = {}
for b in arm.data.bones:
    n = project_name(b.name)
    if n and n not in ren.values(): ren[b.name] = n
for k, v in ren.items(): arm.data.bones[k].name = v
acts = list(bpy.data.actions)
for act in acts:            # fcurve paths follow bone renames, but make sure
    curves = list(getattr(act, 'fcurves', []) or [])
    for layer in getattr(act, 'layers', []):           # Blender 5: layered actions keep curves in channel bags
        for strip in layer.strips:
            for cb in getattr(strip, 'channelbags', []):
                curves += list(cb.fcurves)
    for fc in curves:
        for k, v in ren.items():
            if f'"{k}"' in fc.data_path:
                fc.data_path = fc.data_path.replace(f'"{k}"', f'"{v}"'); break
    if single and len(acts) == 1:
        act.name = single
        ad = arm.animation_data
        for t in (ad.nla_tracks if ad else []):
            t.name = single
            for st in t.strips: st.name = single
    act.use_fake_user = True
print('actions', [x.name for x in acts], 'frames', [tuple(x.frame_range) for x in acts])
for o in bpy.data.objects: o.select_set(o is arm)
bpy.context.view_layer.objects.active = arm
os.makedirs(os.path.dirname(out), exist_ok=True)
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                         add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                         bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0)
print('wrote', out)
