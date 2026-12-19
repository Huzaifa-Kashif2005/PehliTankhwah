"""Four clearly labelled dummy clips, only for checking that the video player works. Run with Blender --background --python."""
import bpy, os
out = os.path.join(os.path.dirname(__file__), '..', 'Logs', 'testclips')
s = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); cam.location = (0, 0, 10); s.collection.objects.link(cam); s.camera = cam
bpy.ops.object.text_add(location=(-3, 0, 0)); text = bpy.context.object
text.keyframe_insert('location', frame=1); text.location.x = -1; text.keyframe_insert('location', frame=90)
s.render.engine = 'BLENDER_WORKBENCH'
s.render.resolution_x, s.render.resolution_y, s.render.fps, s.frame_end = 640, 360, 30, 90
i = s.render.image_settings
if hasattr(i, 'media_type'): i.media_type = 'VIDEO'
i.file_format = 'FFMPEG'
s.render.ffmpeg.format, s.render.ffmpeg.codec = 'MPEG4', 'H264'
s.render.use_file_extension = False
for n in (1, 2, 3, 4):
    text.data.body = f'TEST CLIP {n}'
    s.render.filepath = os.path.join(out, f'{n}.mp4')
    bpy.ops.render.render(animation=True)
    open(os.path.join(out, f'{n}.txt'), 'w').write(f'Credit line for clip {n}')
