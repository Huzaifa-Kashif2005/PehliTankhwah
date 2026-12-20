# Turns a Meshy-rigged character into a game-ready one for Pehli Tankhwah:
#  - renames the skeleton to the project's bone names (Hips, Spine, Chest, UpperChest, Neck, Head,
#    Left_UpperArm ... Left_IndexProximal ...), adds Left_Eye / Right_Eye bones
#  - finds the eyes and lips on the mesh from its shape and texture
#  - opens real eye sockets with separate eyeballs (EyeL / EyeR) so the eyes can turn and the lids close over them
#  - opens the lips with a mouth interior and teeth so the jaw can open for speech
#  - adds the 52 ARKit face shapes, 15 Oculus visemes and the older names the game scripts use
#  - exports an FBX for Unity and saves a .blend
#
# blender -b --factory-startup -P Tools/blender/face_rig.py -- <rigged.glb> <Name> [--masked]
#   --masked  the lower face is covered (robbers): no mouth opening, mouth shapes stay subtle
import bpy, bmesh, math, os, sys
import numpy as np
from mathutils import Vector, Matrix

argv = sys.argv[sys.argv.index('--') + 1:]
SRC, NAME = argv[0], argv[1]
MASKED = '--masked' in argv
EYE_X = next(([float(v) for v in a.split('=')[1].split(',')] for a in argv if a.startswith('--eye-x=')), None)   # left,right eye x
EYE_Y = next((float(a.split('=')[1]) for a in argv if a.startswith('--eye-y=')), None)   # eye height above the nose tip, when detection fails
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_DIR = os.path.join(ROOT, "Assets", "Art", "Characters", "Cast", NAME)
WORK = os.path.join(ROOT, "SourceArt", "Meshy", NAME)
os.makedirs(OUT_DIR, exist_ok=True)
REPORT = []
def say(*a):
    s = ' '.join(str(x) for x in a); REPORT.append(s); print('[face]', s)

# ----------------------------------------------------------------------------- load
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=SRC, merge_vertices=True)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
body = max((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
for o in list(bpy.data.objects):
    if o.type == 'MESH' and o is not body: bpy.data.objects.remove(o)
arm.name = f"Rig_{NAME}"; body.name = f"Skin_{NAME}"; body.data.name = f"Skin_{NAME}"
say('mesh', len(body.data.vertices), 'verts', len(body.data.polygons), 'faces; bones', len(arm.data.bones))

# ----------------------------------------------------------------------------- bone names
def norm(n):
    n = n.lower()
    for p in ('mixamorig:', 'mixamorig_', 'armature_', 'def-', 'bip01_', 'bip_'):
        n = n.replace(p, '')
    return n.replace('_', '').replace('.', '').replace(' ', '')

BASE = {'hips': 'Hips', 'pelvis': 'Hips', 'spine': 'Spine', 'spine1': 'Chest', 'spine01': 'Chest', 'spine2': 'UpperChest',
        'spine02': 'UpperChest', 'chest': 'Chest', 'upperchest': 'UpperChest', 'neck': 'Neck', 'neck1': 'Neck',
        'head': 'Head', 'headtopend': 'HeadTop_End', 'headend': 'HeadTop_End'}
SIDE = {'shoulder': 'Shoulder', 'arm': 'UpperArm', 'upperarm': 'UpperArm', 'forearm': 'LowerArm', 'lowerarm': 'LowerArm',
        'hand': 'Hand', 'upleg': 'UpperLeg', 'thigh': 'UpperLeg', 'upperleg': 'UpperLeg', 'leg': 'LowerLeg', 'calf': 'LowerLeg',
        'lowerleg': 'LowerLeg', 'foot': 'Foot', 'toebase': 'Toes', 'toe': 'Toes', 'toes': 'Toes', 'toeend': 'ToesEnd'}
FING = {'thumb': 'Thumb', 'index': 'Index', 'middle': 'Middle', 'ring': 'Ring', 'pinky': 'Pinky', 'little': 'Pinky'}
SEG = {'1': 'Proximal', '2': 'Intermediate', '3': 'Distal', '4': 'DistalEnd', '01': 'Proximal', '02': 'Intermediate', '03': 'Distal', '04': 'DistalEnd'}

def project_name(n):
    k = norm(n)
    if k in BASE: return BASE[k]
    side = None
    for pre, s in (('left', 'Left'), ('right', 'Right'), ('l', 'Left'), ('r', 'Right')):
        if k.startswith(pre) and len(k) > len(pre):
            side, rest = s, k[len(pre):]; break
    else:
        for suf, s in (('left', 'Left'), ('right', 'Right'), ('l', 'Left'), ('r', 'Right')):
            if k.endswith(suf):
                side, rest = s, k[:-len(suf)]; break
    if not side: return None
    rest = rest.replace('hand', '', 1) if any(rest.startswith('hand' + f) for f in FING) else rest
    for f, F in FING.items():
        if rest.startswith(f):
            num = rest[len(f):].replace('finger', '')
            return f"{side}_{F}{SEG.get(num, num)}"
    return f"{side}_{SIDE[rest]}" if rest in SIDE else None

renames = {}
for b in arm.data.bones:
    new = project_name(b.name)
    if new and new not in renames.values():
        renames[b.name] = new
for old, new in renames.items():
    arm.data.bones[old].name = new          # vertex groups follow bone renames on the skinned mesh
for vg in body.vertex_groups:
    if vg.name in renames: vg.name = renames[vg.name]
say('renamed', len(renames), 'bones; unmapped:', [b.name for b in arm.data.bones if b.name not in renames.values()][:12])
if 'Head' not in arm.data.bones:
    raise SystemExit('no Head bone after renaming: ' + ', '.join(b.name for b in arm.data.bones))

# ----------------------------------------------------------------------------- face frame
M = body.matrix_world
co = np.array([M @ v.co for v in body.data.vertices])
head_b = arm.data.bones['Head']; neck_b = arm.data.bones.get('Neck')
H0 = np.array(arm.matrix_world @ head_b.head_local); H1 = np.array(arm.matrix_world @ head_b.tail_local)
up = (H1 - H0); up /= np.linalg.norm(up)
height = co[:, 2].max()
head_pts = co[(np.linalg.norm(co - (H0 + up * 0.08), axis=1) < 0.15) & (co[:, 2] > H0[2] - 0.02)]
# front: the side of the head the nose sticks out of
cands = [np.array(v) for v in ((0, -1, 0), (0, 1, 0), (1, 0, 0), (-1, 0, 0))]
c0 = head_pts.mean(0)
front = np.array((0.0, -1.0, 0.0))     # Meshy characters face -Y in Blender (hair, braids and hoods stick out further behind)
front = front - up * (front @ up); front /= np.linalg.norm(front)
left = np.cross(up, front); left /= np.linalg.norm(left)          # the character's own left
ff = (co - c0) @ front
band = (np.abs((co - c0) @ left) < 0.012) & (co[:, 2] > H0[2] + 0.03) & (co[:, 2] < H0[2] + 0.115)   # nose height, below any hood brim
nose_i = np.argmax(np.where(band, ff, -9)); NOSE = co[nose_i].copy()
say('front', front.round(2), 'nose tip at', NOSE.round(3))

def local(p):   # x: to the character's left, y: up, z: forward, origin at the nose tip
    d = p - NOSE
    return np.stack([d @ left, d @ up, d @ front], axis=-1)
def world(l):
    return NOSE + l[..., 0:1] * left + l[..., 1:2] * up + l[..., 2:3] * front
L = local(co)
facev = (L[:, 2] > -0.075) & (L[:, 1] > -0.13) & (L[:, 1] < 0.11) & (np.abs(L[:, 0]) < 0.085)

# ----------------------------------------------------------------------------- texture colours per vertex
mat = body.data.materials[0]
img = None
for n in mat.node_tree.nodes:
    if n.type == 'TEX_IMAGE' and n.image and any(l.to_socket.name == 'Base Color' for l in n.outputs[0].links):
        img = n.image
img = img or next(n.image for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image)
W_, H_ = img.size
px = np.empty(W_ * H_ * 4, np.float32); img.pixels.foreach_get(px); px = px.reshape(H_, W_, 4)[..., :3]
uvl = body.data.uv_layers.active.data
loop_v = np.empty(len(body.data.loops), np.int32); body.data.loops.foreach_get('vertex_index', loop_v)
uv = np.empty(len(body.data.loops) * 2, np.float32); uvl.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
vuv = np.zeros((len(co), 2)); vuv[loop_v] = uv
col = px[np.clip((vuv[:, 1] * (H_ - 1)).astype(int), 0, H_ - 1), np.clip((vuv[:, 0] * (W_ - 1)).astype(int), 0, W_ - 1)]
lum = col @ np.array([0.299, 0.587, 0.114]); sat = col.max(1) - col.min(1)
cheek = facev & (np.abs(np.abs(L[:, 0]) - 0.04) < 0.012) & (np.abs(L[:, 1] + 0.01) < 0.012)
if MASKED:   # the cloth covers the cheeks: read skin from the strip between the eyes and the brows
    cheek = facev & (np.abs(L[:, 0]) < 0.02) & (L[:, 1] > 0.045) & (L[:, 1] < 0.075) & (L[:, 2] > -0.06)
skin = np.median(col[cheek], axis=0) if cheek.sum() > 10 else np.median(col[facev], axis=0)
skin_l = float(skin @ np.array([0.299, 0.587, 0.114]))
diff = np.linalg.norm(col - skin, axis=1)
say('skin colour', skin.round(3))

# ----------------------------------------------------------------------------- eyes
def find_eye(sign):
    y0, y1 = (0.018, 0.08) if MASKED else (0.005, 0.065)
    if EYE_Y is not None: y0, y1 = EYE_Y - 0.008, EYE_Y + 0.008
    reg = facev & (sign * L[:, 0] > 0.012) & (sign * L[:, 0] < 0.055) & (L[:, 1] > y0) & (L[:, 1] < y1) & (L[:, 2] > -0.06)
    white = reg & (lum > skin_l + 0.10) & (sat < 0.22)
    if white.sum() < 8:   # greyish whites: much less colour than skin, not much darker
        skin_sat = float(skin.max() - skin.min())
        white = reg & (lum > skin_l - 0.08) & (sat < min(0.15, skin_sat * 0.5))
    dark = reg & (lum < skin_l - 0.18)
    eyeish = white | dark
    # brows are dark too: take the lowest dense band that contains white (sclera)
    if white.sum() >= 8:
        ys = L[white, 1]; cy = np.median(ys)
    else:
        ys = L[dark, 1]; cy = np.percentile(ys, 25) if len(ys) else 0.032
    sel = eyeish & (np.abs(L[:, 1] - cy) < 0.009)
    if sel.sum() < 6:
        say('eye', 'L' if sign > 0 else 'R', 'not found from colour, using proportions')
        return np.array([sign * 0.032, 0.033, -0.022]), 0.0135, 0.0058
    pts = L[sel]
    cx = np.median(pts[:, 0]); cy = np.median(pts[:, 1])
    hw = np.clip((np.percentile(pts[:, 0], 95) - np.percentile(pts[:, 0], 5)) / 2, 0.011, 0.017)
    hh = np.clip((np.percentile(pts[:, 1], 95) - np.percentile(pts[:, 1], 5)) / 2, 0.0045, 0.0075)
    near = reg & (np.abs(L[:, 0] - cx) < hw) & (np.abs(L[:, 1] - cy) < hh)
    cz = np.percentile(L[near, 2], 45 if EYE_Y is not None else 80) if near.sum() else -0.022
    return np.array([cx, cy, cz]), hw, hh

EYES = {}
for sign, s in ((1, 'L'), (-1, 'R')):
    c, hw, hh = find_eye(sign)
    if EYE_X is not None: c[0] = EYE_X[0] if sign > 0 else EYE_X[1]
    EYES[s] = dict(c=c, hw=hw, hh=hh, sign=sign)
    say(f'eye {s}: centre {c.round(4)} half-width {hw:.4f} half-height {hh:.4f}')
# make the pair symmetric: average the two
mx = (abs(EYES['L']['c'][0]) + abs(EYES['R']['c'][0])) / 2
for s, e in EYES.items():
    # keep each eye's own x (painted eyes are rarely perfectly mirrored); share height and depth
    e['c'] = np.array([e['c'][0], (EYES['L']['c'][1] + EYES['R']['c'][1]) / 2, (EYES['L']['c'][2] + EYES['R']['c'][2]) / 2])
    e['hw'] = (EYES['L']['hw'] + EYES['R']['hw']) / 2; e['hh'] = (EYES['L']['hh'] + EYES['R']['hh']) / 2

# ----------------------------------------------------------------------------- lips
MOUTH = None
if not MASKED:
    reg = facev & (np.abs(L[:, 0]) < 0.032) & (L[:, 1] < -0.012) & (L[:, 1] > -0.07) & (L[:, 2] > -0.035)
    reddish = col[:, 0] - (col[:, 1] + col[:, 2]) / 2
    lipv = reg & ((reddish > np.median(reddish[cheek]) + 0.03) | (lum < skin_l - 0.08))
    # The line between the lips is a crease: the deepest point between the upper and lower lip bulges.
    xs = np.linspace(-0.026, 0.026, 27); line = []
    ybins = np.arange(-0.06, -0.010, 0.0007)
    frontl = reg & (L[:, 2] > np.percentile(L[reg, 2], 25))
    for x in xs:
        colm = frontl & (np.abs(L[:, 0] - x) < 0.0018)
        if colm.sum() < 12: line.append(np.nan); continue
        prof = np.full(len(ybins), np.nan)
        yy, zz = L[colm, 1], L[colm, 2]
        for k, y0 in enumerate(ybins):
            m = np.abs(yy - y0) < 0.0006
            if m.any(): prof[k] = zz[m].max()
        ok = ~np.isnan(prof)
        if ok.sum() < 20: line.append(np.nan); continue
        prof = np.interp(ybins, ybins[ok], prof[ok])
        prof = np.convolve(prof, np.ones(3) / 3, mode='same')
        up_rng = (ybins > -0.036) & (ybins < -0.014)
        iu = np.where(up_rng)[0][np.argmax(prof[up_rng])]
        lo_rng = (ybins < ybins[iu] - 0.004) & (ybins > ybins[iu] - 0.024)
        if not lo_rng.any(): line.append(np.nan); continue
        il = np.where(lo_rng)[0][np.argmax(prof[lo_rng])]
        seg = slice(min(il, iu), max(il, iu) + 1)
        iv = seg.start + np.argmin(prof[seg])
        depth = min(prof[iu], prof[il]) - prof[iv]
        line.append(ybins[iv] if depth > 0.0004 else np.nan)
    line = np.array(line)
    lipx = L[lipv, 0]
    half = np.clip(np.percentile(np.abs(lipx), 92) if len(lipx) > 20 else 0.024, 0.019, 0.029)
    ok = ~np.isnan(line) & (np.abs(xs) < half)
    if ok.sum() >= 8:
        poly = np.polyfit(xs[ok], line[ok], 2)
    else:
        poly = np.array([0, 0, -0.033])
        say('lip line not found from colour, using proportions')
    centre_z = np.percentile(L[reg & (np.abs(L[:, 0]) < 0.004), 2], 90) if (reg & (np.abs(L[:, 0]) < 0.004)).sum() else -0.012
    MOUTH = dict(poly=poly, half=half, z=centre_z)
    say(f'mouth: half-width {half:.4f}, line at centre {np.polyval(poly, 0):.4f}, lip depth {centre_z:.4f}')
else:
    MOUTH = dict(poly=np.array([0, 0, -0.033]), half=0.024, z=-0.012)
def lipline(x): return np.polyval(MOUTH['poly'], np.clip(x, -MOUTH['half'], MOUTH['half']))

# ----------------------------------------------------------------------------- cut sockets and mouth
bpy.context.view_layer.objects.active = body
bpy.ops.object.mode_set(mode='EDIT')
bm = bmesh.from_edit_mesh(body.data); bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table()

def face_local(f):
    return local(np.array(M @ f.calc_center_median()))

kill = []
for f in bm.faces:
    p = face_local(f)
    if abs(p[0]) > 0.07 or p[1] < -0.08 or p[1] > 0.08 or p[2] < -0.06: continue
    for e in EYES.values():
        d = ((p[0] - e['c'][0]) / (e['hw'] * 0.86)) ** 2 + ((p[1] - e['c'][1]) / (e['hh'] * 0.85)) ** 2
        if d < 1 and p[2] > e['c'][2] - 0.012:
            kill.append(f); break
say('opening', len(kill), 'faces for the eyes')
bmesh.ops.delete(bm, geom=list(set(kill)), context='FACES')

if not MASKED:
    # Split the mesh along the line between the lips: cheapest edge path from corner to corner,
    # each edge costing more the further it strays from the detected lip line.
    import heapq
    bm.verts.ensure_lookup_table()
    VL = {v.index: local(np.array(M @ v.co)) for v in bm.verts}
    hm = MOUTH['half'] * 0.93
    def inreg(v):
        q = VL[v.index]
        return abs(q[0]) < hm + 0.003 and abs(q[1] - lipline(q[0])) < 0.006 and q[2] > MOUTH['z'] - 0.012
    region = [v for v in bm.verts if inreg(v)]
    def nearest(x):
        tgt = np.array([x, lipline(x)])
        return min(region, key=lambda v: np.sum((VL[v.index][:2] - tgt) ** 2) - VL[v.index][2] * 0.02)
    start, goal = nearest(-hm), nearest(hm)
    dist = {start.index: 0.0}; prev = {}; pq = [(0.0, start.index, start)]; done = set()
    while pq:
        dcur, vi, v = heapq.heappop(pq)
        if vi in done: continue
        done.add(vi)
        if v is goal: break
        for e in v.link_edges:
            w = e.other_vert(v)
            if not inreg(w) or w.index in done: continue
            mid = (VL[v.index] + VL[w.index]) / 2
            off = abs(mid[1] - lipline(mid[0]))
            cost = dcur + e.calc_length() * (1 + (off / 0.0004) ** 2)
            if cost < dist.get(w.index, 1e9):
                dist[w.index] = cost; prev[w.index] = (v, e); heapq.heappush(pq, (cost, w.index, w))
    path = []; v = goal
    while v is not start and v.index in prev:
        v, e = prev[v.index]; path.append(e)
    if path:
        MOUTH['cut_x'] = min(abs(VL[start.index][0]), abs(VL[goal.index][0]))
        MOUTH['cut_l'] = max(VL[start.index][0], VL[goal.index][0]); MOUTH['cut_r'] = min(VL[start.index][0], VL[goal.index][0])
        bmesh.ops.split_edges(bm, edges=path)
        say('lip cut along', len(path), 'edges')
    else:
        say('no lip path found; mouth stays closed')
bmesh.update_edit_mesh(body.data)
bpy.ops.object.mode_set(mode='OBJECT')

# ----------------------------------------------------------------------------- eyeballs, teeth, mouth bag
R_EYE = 0.0122
def new_mesh(name, verts, faces, mat_name, colour):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces); me.update()
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    m = bpy.data.materials.get(mat_name) or bpy.data.materials.new(mat_name)
    m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*colour, 1)
    o.data.materials.append(m)
    return o

def iris_colour():
    e = EYES['L']
    reg = facev & (np.abs(L[:, 0] - e['c'][0]) < e['hw'] * 0.5) & (np.abs(L[:, 1] - e['c'][1]) < e['hh'] * 0.9)
    d = reg & (lum < skin_l - 0.12)
    return np.clip(np.median(col[d], 0) * 1.1, 0.03, 0.6) if d.sum() > 3 else np.array([0.20, 0.12, 0.07])

def eye_texture(path, iris):
    S = 512; y, x = np.mgrid[0:S, 0:S] / (S - 1) * 2 - 1; r = np.hypot(x, y)
    a = np.ones((S, S, 4)); sclera = np.array([0.86, 0.84, 0.80])
    a[..., :3] = sclera * (1 - 0.06 * r[..., None] ** 2)
    th = np.arctan2(y, x)
    vein = (np.abs(np.sin(th * 23 + r * 9)) > 0.985) & (r > 0.62)
    a[vein, :3] = a[vein, :3] * 0.8 + np.array([0.6, 0.2, 0.2]) * 0.2
    ir = 0.47
    fibres = 0.75 + 0.25 * np.sin(th * 61) * np.sin(th * 17 + r * 30)
    irisc = iris[None, None, :] * fibres[..., None] * (1.15 - 0.6 * (r[..., None] / ir))
    m = r < ir
    a[m, :3] = irisc[m]
    limbal = (r > ir - 0.04) & (r < ir + 0.02)
    a[limbal, :3] *= 0.45
    a[r < 0.17, :3] = 0.015
    im = bpy.data.images.new(os.path.basename(path), S, S); im.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel())
    im.filepath_raw = path; im.file_format = 'PNG'; im.save()
    return im

eye_png = os.path.join(OUT_DIR, f"{NAME}_Eye.png")
eye_img = eye_texture(eye_png, iris_colour())
eye_mat = bpy.data.materials.new(f"{NAME}_Eye"); eye_mat.use_nodes = True
tn = eye_mat.node_tree.nodes.new('ShaderNodeTexImage'); tn.image = eye_img
eye_mat.node_tree.links.new(tn.outputs[0], eye_mat.node_tree.nodes['Principled BSDF'].inputs['Base Color'])
eye_mat.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = 0.05

eye_objs = {}
for s, e in EYES.items():
    # eyeball sits so its front is 1 mm behind the lid opening
    centre = e['c'].copy(); centre[2] = e['c'][2] - R_EYE + (-0.0006 if EYE_Y is not None else 0.0016)
    e['centre'] = centre
    bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=32, radius=R_EYE)
    o = bpy.context.object; o.name = f"Eye{s}"
    # aim the sphere's pole at the front and project UVs from the front
    me = o.data
    rot = Matrix((Vector(left), Vector(up), Vector(front))).transposed()     # local x,y,z -> world
    for v in me.vertices:
        v.co = rot @ Vector((v.co.x, v.co.z, v.co.y))
    uvd = me.uv_layers.active.data if me.uv_layers else me.uv_layers.new().data
    for poly in me.polygons:
        for li in poly.loop_indices:
            p = me.vertices[me.loops[li].vertex_index].co
            q = np.array([p.dot(Vector(left)), p.dot(Vector(up))]) / R_EYE
            uvd[li].uv = (0.5 + q[0] * 0.5, 0.5 + q[1] * 0.5)
        poly.use_smooth = True
    o.location = Vector(world(centre))
    o.data.materials.clear(); o.data.materials.append(eye_mat)
    eye_objs[s] = o

# eye bones, children of Head, at the eyeball centres, pointing forward
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='EDIT')
eb = arm.data.edit_bones
AWI = arm.matrix_world.inverted()
for s, side in (('L', 'Left'), ('R', 'Right')):
    b = eb.get(f"{side}_Eye") or eb.new(f"{side}_Eye")
    c = Vector(world(EYES[s]['centre']))
    b.head = AWI @ c; b.tail = AWI @ (c + Vector(front) * 0.02); b.parent = eb['Head']; b.use_deform = False
bpy.ops.object.mode_set(mode='OBJECT')
for s, side in (('L', 'Left'), ('R', 'Right')):
    o = eye_objs[s]; mw = o.matrix_world.copy()
    o.parent = arm; o.parent_type = 'BONE'; o.parent_bone = f"{side}_Eye"; o.matrix_world = mw

extra = []
if not MASKED:
    # teeth: two thin arcs just behind the lips
    def arc(y0, y1, z_front, rad, name, colour):
        vs, fs = [], []
        n = 14
        for i in range(n + 1):
            a = math.radians(-62 + 124 * i / n)
            x = math.sin(a) * rad; z = z_front - rad * (1 - math.cos(a))
            for yy in (y0, y1):
                for dz in (0, -0.0035):
                    vs.append(world(np.array([x, yy, z + dz])))
        for i in range(n):
            b0 = i * 4; b1 = b0 + 4
            fs += [(b0, b1, b1 + 1, b0 + 1), (b0 + 2, b0 + 3, b1 + 3, b1 + 2), (b0, b0 + 2, b1 + 2, b1), (b0 + 1, b1 + 1, b1 + 3, b0 + 3)]
        return new_mesh(name, vs, fs, "Teeth", colour)
    lz = MOUTH['z'] - 0.0055; ly = lipline(0)
    upper = arc(ly + 0.0105, ly + 0.0005, lz, 0.023, "TeethUpper", (0.86, 0.83, 0.74))
    lower = arc(ly - 0.0005, ly - 0.0095, lz - 0.001, 0.021, "TeethLower", (0.84, 0.80, 0.72))
    # mouth bag: a dark inward-facing ellipsoid behind the lips
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=16, radius=1)
    bag = bpy.context.object; bag.name = "MouthBag"
    for v in bag.data.vertices:
        p = np.array([v.co.x * 0.024, v.co.z * 0.016, v.co.y * 0.024])
        v.co = Vector(world(p + np.array([0, ly - 0.002, MOUTH['z'] - 0.028])))
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.flip_normals(); bpy.ops.object.mode_set(mode='OBJECT')
    m = bpy.data.materials.new("MouthInside"); m.use_nodes = True
    m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.09, 0.025, 0.025, 1)
    bag.data.materials.append(m)
    extra = [upper, lower, bag]
    from mathutils.kdtree import KDTree
    sk = np.where(facev & (np.abs(L[:, 0]) < 0.06) & (np.abs(L[:, 1] - ly) < 0.05))[0]
    kd = KDTree(len(sk))
    for j, i in enumerate(sk): kd.insert((L[i, 0], L[i, 1], 0), j)
    kd.balance()
    for o, margin in ((upper, 0.0045), (lower, 0.0045), (bag, 0.0025)):
        for v in o.data.vertices:
            q = local(np.array(o.matrix_world @ v.co))
            hits = kd.find_n((q[0], q[1], 0), 6)
            front_z = min(L[sk[j], 2] for _, j, _ in hits)
            if q[2] > front_z - margin:
                q[2] = front_z - margin
                v.co = o.matrix_world.inverted() @ Vector(world(q))
    for o in extra:   # follow the head
        vg = o.vertex_groups.new(name='Head'); vg.add(list(range(len(o.data.vertices))), 1.0, 'REPLACE')
    bpy.ops.object.select_all(action='DESELECT')
    for o in extra: o.select_set(True)
    body.select_set(True); bpy.context.view_layer.objects.active = body
    bpy.ops.object.join()
    say('added teeth and mouth interior')

# ----------------------------------------------------------------------------- shape keys
co = np.array([M @ v.co for v in body.data.vertices]); L = local(co)
n = len(co)
facev = (L[:, 2] > -0.075) & (L[:, 1] > -0.13) & (L[:, 1] < 0.11) & (np.abs(L[:, 0]) < 0.085)
mat_names = [m.name for m in body.data.materials]
vmat = np.zeros(n, int)
for p in body.data.polygons:
    for vi in p.vertices: vmat[vi] = p.material_index
is_lower_teeth = np.zeros(n, bool)
# Vertices on the lip cut exist twice at the same spot; their faces tell upper lip from lower.
acc = np.zeros((n, 3)); cnt = np.zeros(n)
pc = np.array([M @ p.center for p in body.data.polygons]); pcl = local(pc)
for p, c in zip(body.data.polygons, pcl):
    acc[list(p.vertices)] += c; cnt[list(p.vertices)] += 1
Lside = np.where(cnt[:, None] > 0, acc / np.maximum(cnt, 1)[:, None], L)
if not MASKED:
    # Flood the upper lip from a seed above the cut without crossing it: what it reaches is upper lip.
    from collections import deque
    ev = np.empty(len(body.data.edges) * 2, np.int32); body.data.edges.foreach_get('vertices', ev); ev = ev.reshape(-1, 2)
    hm = MOUTH.get('cut_x', MOUTH['half'] * 0.93) - 0.0015
    zone = facev & ~np.isin(vmat, [mat_names.index(x) for x in ('Teeth', 'MouthInside') if x in mat_names]) & (np.abs(L[:, 0]) < hm) & (np.abs(L[:, 1] - lipline(L[:, 0])) < 0.012)
    nb = [[] for _ in range(n)]
    for a, b in ev:
        if zone[a] and zone[b]: nb[a].append(b); nb[b].append(a)
    seeds = np.where(zone & (L[:, 1] > lipline(L[:, 0]) + 0.006))[0]
    upper_set = np.zeros(n, bool); upper_set[seeds] = True; q = deque(seeds)
    while q:
        a = q.popleft()
        for b in nb[a]:
            if not upper_set[b]: upper_set[b] = True; q.append(b)
    Lside[zone, 1] = np.where(upper_set[zone], lipline(L[zone, 0]) + 0.001, lipline(L[zone, 0]) - 0.001)
    say('lip flood:', int(upper_set[zone].sum()), 'upper /', int((~upper_set[zone]).sum()), 'lower vertices near the cut')
if not MASKED:
    lt = mat_names.index('Teeth') if 'Teeth' in mat_names else -1
    is_lower_teeth = (vmat == lt) & (L[:, 1] < lipline(0) - 0.0003)
inner = np.isin(vmat, [mat_names.index(x) for x in ('Teeth', 'MouthInside') if x in mat_names])
skinface = facev & ~inner

def sm(e0, e1, v):
    t = np.clip((v - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t)
def blob(cx, cy, rx, ry, cz=None, rz=0.03):
    d = ((L[:, 0] - cx) / rx) ** 2 + ((L[:, 1] - cy) / ry) ** 2
    w = np.exp(-d * 2.2)
    if cz is not None: w *= np.exp(-((L[:, 2] - cz) / rz) ** 2)
    return w * skinface

KEYS = {}
def put(name, dl):
    """dl: n x 3 displacement in face-local axes (x left, y up, z forward)."""
    KEYS[name] = dl

def zero(): return np.zeros((n, 3))

# --- eyelids
for s, sign in (('L', 1), ('R', -1)):
    e = EYES[s]; c = e['c']; ctr = e['centre']; hw, hh = e['hw'], e['hh']
    u = (L[:, 0] - c[0]) / (hw * 1.35)
    across = np.clip(1 - u ** 4, 0, 1)                         # 1 in the middle of the eye, 0 past the corners
    top = c[1] + hh * np.sqrt(np.clip(1 - ((L[:, 0] - c[0]) / hw) ** 2, 0, 1))
    bot = c[1] - hh * np.sqrt(np.clip(1 - ((L[:, 0] - c[0]) / hw) ** 2, 0, 1))
    upper_lid = skinface & (L[:, 1] >= c[1] - 0.001) & (np.abs(L[:, 0] - c[0]) < hw * 1.4) & (L[:, 1] < c[1] + 0.016)
    lower_lid = skinface & (L[:, 1] < c[1] + 0.001) & (np.abs(L[:, 0] - c[0]) < hw * 1.4) & (L[:, 1] > c[1] - 0.012)
    wu = upper_lid * across * sm(0.014, 0.0, L[:, 1] - top)          # strongest at the lid margin
    wl = lower_lid * across * sm(0.010, 0.0, bot - L[:, 1])
    meet = c[1] - hh * 0.25                                           # lids meet a little below centre
    def onball(dl, mask):
        # keep the moved lid skin just outside the eyeball
        p = L + dl; d = p - ctr; r = np.linalg.norm(d, axis=1)
        need = mask & (r < R_EYE + 0.0012)
        p[need] = ctr + d[need] / r[need, None] * (R_EYE + 0.0012)
        return p - L
    blink = zero()
    blink[:, 1] += wu * (meet - hh * 0.08 - np.minimum(L[:, 1], top))          # upper lid slightly past the meeting line
    blink[:, 1] -= wu * np.clip(L[:, 1] - top, 0, None) * 0.55
    blink[:, 1] += wl * (meet - np.maximum(L[:, 1], bot))                       # lower lid margin up to it
    blink = onball(blink, (wu + wl) > 0.01)
    put(f'eyeBlink_{s}', blink)
    wide = zero(); wide[:, 1] += wu * 0.0028; wide[:, 1] -= wl * 0.001; put(f'eyeWide_{s}', onball(wide, wu > 0.01))
    sq = zero(); sq[:, 1] += wl * 0.0026 + blob(c[0], c[1] - 0.018, 0.02, 0.012) * 0.0014; sq[:, 1] -= wu * 0.0012
    put(f'eyeSquint_{s}', onball(sq, (wu + wl) > 0.01))
    for nm, dx, dy in (('LookUp', 0, 1), ('LookDown', 0, -1), ('LookIn', -sign, 0), ('LookOut', sign, 0)):
        d = zero(); d[:, 1] += (wu + wl * 0.5) * dy * 0.0016; d[:, 0] += (wu + wl) * dx * 0.0006
        put(f'eye{nm}_{s}', onball(d, (wu + wl) > 0.01))
    # brows
    bx_in, bx_out = c[0] - sign * hw * 0.6, c[0] + sign * hw * 0.9
    brow_in = blob(bx_in, c[1] + 0.017, 0.014, 0.011); brow_out = blob(bx_out, c[1] + 0.016, 0.016, 0.011)
    d = zero(); d[:, 1] -= (brow_in + brow_out) * 0.0032; d[:, 0] -= sign * brow_in * 0.0012; put(f'browDown_{s}', d)
    d = zero(); d[:, 1] += brow_out * 0.0035; put(f'browOuterUp_{s}', d)
    # cheeks, nose
    ck = blob(sign * 0.035, -0.018, 0.022, 0.018)
    d = zero(); d[:, 1] += ck * 0.0026; d[:, 2] += ck * 0.0008; put(f'cheekSquint_{s}', d)
    ns = blob(sign * 0.012, -0.004, 0.009, 0.009)
    d = zero(); d[:, 1] += ns * 0.0028; d[:, 0] += sign * ns * 0.0006; put(f'noseSneer_{s}', d)

bi = blob(0.012, EYES['L']['c'][1] + 0.018, 0.012, 0.012) + blob(-0.012, EYES['L']['c'][1] + 0.018, 0.012, 0.012)
d = zero(); d[:, 1] += bi * 0.0042; put('browInnerUp', d)
d = zero()
for sign in (1, -1):
    ck = blob(sign * 0.04, -0.035, 0.022, 0.022); d[:, 0] += sign * ck * 0.0035; d[:, 2] += ck * 0.003
put('cheekPuff', d)

# --- jaw and mouth
ly0 = lipline(0)
below = (Lside[:, 1] < lipline(L[:, 0]))
jawreg = (skinface | is_lower_teeth) & below & (L[:, 2] > -0.11)
wj = np.where(is_lower_teeth, 1.0, jawreg * sm(ly0 - 0.065, ly0 - 0.035, L[:, 1]) * 0 + jawreg * 1.0)
wj *= np.where(is_lower_teeth, 1.0, sm(-0.10, -0.05, L[:, 2]))                  # back of the jaw moves less
wj *= np.where(is_lower_teeth, 1.0, np.clip(1 - sm(0.035, 0.06, np.abs(L[:, 0])) * 0.7, 0, 1))
neckfade = sm(ly0 - 0.11, ly0 - 0.07, L[:, 1]); wj *= np.where(is_lower_teeth, 1.0, neckfade)
cx_ = MOUTH.get('cut_x', MOUTH['half'] * 0.9)
near = np.exp(-((L[:, 1] - lipline(L[:, 0])) / 0.009) ** 2)                   # close to the lip line
side_end = np.where(L[:, 0] >= 0, MOUTH.get('cut_l', cx_), -MOUTH.get('cut_r', -cx_))
lens = np.sqrt(np.clip(1 - (L[:, 0] / np.maximum(side_end, 0.005)) ** 2, 0, 1))                       # 1 mid-mouth, 0 at the corners
wj *= np.where(is_lower_teeth, 1.0, (1 - near) + near * lens)
pivot = np.array([0, ly0 + 0.03, -0.085])
def rot_about_x(p, ang):
    d = p - pivot; ca, sa = math.cos(ang), math.sin(ang)
    return pivot + np.stack([d[:, 0], d[:, 1] * ca - d[:, 2] * sa, d[:, 1] * sa + d[:, 2] * ca], axis=1)
jaw_open = (rot_about_x(L, math.radians(18)) - L) * wj[:, None]
put('jawOpen', jaw_open)
d = zero(); d[:, 2] += wj * 0.004; put('jawForward', d)
d = zero(); d[:, 0] += wj * 0.005; put('jawLeft', d)
d = zero(); d[:, 0] -= wj * 0.005; put('jawRight', d)

hw_m = MOUTH['half']
mouthreg = skinface & (np.abs(L[:, 0]) < hw_m * 1.6) & (np.abs(L[:, 1] - lipline(L[:, 0])) < 0.022)
lipU = skinface & (np.abs(L[:, 0]) < hw_m * 1.15) & (Lside[:, 1] >= lipline(L[:, 0])) & (L[:, 1] < lipline(L[:, 0]) + 0.013)
lipD = skinface & (np.abs(L[:, 0]) < hw_m * 1.15) & (Lside[:, 1] < lipline(L[:, 0])) & (L[:, 1] > lipline(L[:, 0]) - 0.014)
fU = lipU * sm(0.016, 0.0, L[:, 1] - lipline(L[:, 0])) * sm(hw_m * 1.15, hw_m * 0.5, np.abs(L[:, 0]))
fD = lipD * sm(0.016, 0.0, lipline(L[:, 0]) - L[:, 1]) * sm(hw_m * 1.15, hw_m * 0.5, np.abs(L[:, 0]))
mw = mouthreg * np.exp(-((L[:, 1] - ly0) / 0.018) ** 2) * sm(hw_m * 1.6, hw_m * 0.6, np.abs(L[:, 0]))
# lips together against an open jaw
d = -jaw_open * (fD * 0.9)[:, None]; d[:, 1] -= fU * 0.0005; put('mouthClose', d)
d = zero(); d[:, 2] += (fU + fD) * 0.0045; d[:, 1] += fU * 0.0016 - fD * 0.0016; d[:, 0] -= np.sign(L[:, 0]) * mw * 0.0028; put('mouthFunnel', d)
d = zero(); d[:, 2] += (fU + fD) * 0.0055; d[:, 0] -= np.sign(L[:, 0]) * mw * 0.0055; d[:, 1] += -fU * 0.0006 + fD * 0.0006; put('mouthPucker', d)
d = zero(); d[:, 0] += mw * 0.006; put('mouthLeft', d)
d = zero(); d[:, 0] -= mw * 0.006; put('mouthRight', d)
d = zero(); d[:, 2] -= fD * 0.0028; d[:, 1] += fD * 0.0012; put('mouthRollLower', d)
d = zero(); d[:, 2] -= fU * 0.0028; d[:, 1] -= fU * 0.0012; put('mouthRollUpper', d)
d = zero(); d[:, 1] += fD * 0.003; d[:, 2] += fD * 0.0012; put('mouthShrugLower', d)
d = zero(); d[:, 1] += fU * 0.002; put('mouthShrugUpper', d)
d = zero(); d[:, 1] += fU * 0.0 + 0; put('tongueOut', d)
for s, sign in (('L', 1), ('R', -1)):
    corner = blob(sign * hw_m, ly0, 0.014, 0.013) * (mouthreg | skinface)
    half_ = sm(-0.004, 0.006, sign * L[:, 0])
    d = zero(); d[:, 1] += corner * 0.0075; d[:, 0] += sign * corner * 0.0042; d[:, 2] -= corner * 0.0024
    d[:, 1] += blob(sign * 0.032, -0.02, 0.022, 0.018) * 0.0028; d[:, 2] += blob(sign * 0.032, -0.02, 0.022, 0.018) * 0.0012; put(f'mouthSmile_{s}', d)
    d = zero(); d[:, 1] -= corner * 0.0038; d[:, 0] += sign * corner * 0.0006; put(f'mouthFrown_{s}', d)
    d = zero(); d[:, 2] -= corner * 0.0028; d[:, 0] += sign * corner * 0.0016; put(f'mouthDimple_{s}', d)
    d = zero(); d[:, 0] += sign * corner * 0.0042; d[:, 1] -= corner * 0.0016; put(f'mouthStretch_{s}', d)
    d = zero(); d[:, 1] += (-fU * 0.0009 + fD * 0.0009) * half_; d[:, 2] -= (fU + fD) * 0.0007 * half_; put(f'mouthPress_{s}', d)
    d = zero(); d[:, 1] -= fD * 0.0036 * half_; put(f'mouthLowerDown_{s}', d)
    d = zero(); d[:, 1] += fU * 0.0032 * half_; put(f'mouthUpperUp_{s}', d)

ARKIT = ['eyeBlink_L', 'eyeLookDown_L', 'eyeLookIn_L', 'eyeLookOut_L', 'eyeLookUp_L', 'eyeSquint_L', 'eyeWide_L',
         'eyeBlink_R', 'eyeLookDown_R', 'eyeLookIn_R', 'eyeLookOut_R', 'eyeLookUp_R', 'eyeSquint_R', 'eyeWide_R',
         'jawForward', 'jawLeft', 'jawRight', 'jawOpen', 'mouthClose', 'mouthFunnel', 'mouthPucker', 'mouthLeft', 'mouthRight',
         'mouthSmile_L', 'mouthSmile_R', 'mouthFrown_L', 'mouthFrown_R', 'mouthDimple_L', 'mouthDimple_R', 'mouthStretch_L',
         'mouthStretch_R', 'mouthRollLower', 'mouthRollUpper', 'mouthShrugLower', 'mouthShrugUpper', 'mouthPress_L',
         'mouthPress_R', 'mouthLowerDown_L', 'mouthLowerDown_R', 'mouthUpperUp_L', 'mouthUpperUp_R', 'browDown_L',
         'browDown_R', 'browInnerUp', 'browOuterUp_L', 'browOuterUp_R', 'cheekPuff', 'cheekSquint_L', 'cheekSquint_R',
         'noseSneer_L', 'noseSneer_R', 'tongueOut']
assert all(k in KEYS for k in ARKIT), [k for k in ARKIT if k not in KEYS]
if MASKED:   # cloth over the mouth: keep the mouth shapes faint so the mask only shifts a little
    for k in ARKIT:
        if k.startswith(('mouth', 'jaw', 'cheekPuff')): KEYS[k] = KEYS[k] * 0.35

def mix(**w): return sum(KEYS[k] * v for k, v in w.items())
VISEMES = {
    'viseme_sil': {}, 'viseme_PP': dict(mouthClose=0.3, mouthPress_L=0.8, mouthPress_R=0.8, jawOpen=0.05),
    'viseme_FF': dict(mouthRollLower=0.7, mouthUpperUp_L=0.3, mouthUpperUp_R=0.3, jawOpen=0.1),
    'viseme_TH': dict(jawOpen=0.18, mouthLowerDown_L=0.2, mouthLowerDown_R=0.2),
    'viseme_DD': dict(jawOpen=0.25, mouthStretch_L=0.2, mouthStretch_R=0.2),
    'viseme_kk': dict(jawOpen=0.32, mouthStretch_L=0.22, mouthStretch_R=0.22),
    'viseme_CH': dict(mouthFunnel=0.55, jawOpen=0.2, mouthUpperUp_L=0.2, mouthUpperUp_R=0.2),
    'viseme_SS': dict(jawOpen=0.1, mouthStretch_L=0.4, mouthStretch_R=0.4, mouthSmile_L=0.15, mouthSmile_R=0.15),
    'viseme_nn': dict(jawOpen=0.16, mouthClose=0.05),
    'viseme_RR': dict(mouthFunnel=0.45, jawOpen=0.16),
    'viseme_aa': dict(jawOpen=0.72, mouthLowerDown_L=0.3, mouthLowerDown_R=0.3),
    'viseme_E': dict(jawOpen=0.36, mouthStretch_L=0.4, mouthStretch_R=0.4, mouthSmile_L=0.2, mouthSmile_R=0.2),
    'viseme_I': dict(jawOpen=0.25, mouthSmile_L=0.3, mouthSmile_R=0.3, mouthStretch_L=0.2, mouthStretch_R=0.2),
    'viseme_O': dict(jawOpen=0.45, mouthFunnel=0.6),
    'viseme_U': dict(mouthPucker=0.85, jawOpen=0.2),
}
LEGACY = {   # names CastPerformance and the gaze scripts already use
    'BlinkL': dict(eyeBlink_L=1), 'BlinkR': dict(eyeBlink_R=1),
    'Smile_L': dict(mouthSmile_L=1, cheekSquint_L=0.5), 'Smile_R': dict(mouthSmile_R=1, cheekSquint_R=0.5),
    'Concern': dict(browInnerUp=1, browDown_L=0.25, browDown_R=0.25, mouthFrown_L=0.2, mouthFrown_R=0.2),
    'BrowRaise_L': dict(browOuterUp_L=1, browInnerUp=0.5), 'BrowRaise_R': dict(browOuterUp_R=1, browInnerUp=0.5),
    'Squint_L': dict(eyeSquint_L=1), 'Squint_R': dict(eyeSquint_R=1),
    'LipPress': dict(mouthPress_L=1, mouthPress_R=1), 'JawLower': dict(jawOpen=1), 'Pucker': dict(mouthPucker=1),
    'LipCornerDown_L': dict(mouthFrown_L=1), 'LipCornerDown_R': dict(mouthFrown_R=1),
    'UpperLipLift': dict(mouthUpperUp_L=1, mouthUpperUp_R=1), 'LowerLipDrop': dict(mouthLowerDown_L=1, mouthLowerDown_R=1),
}

# local displacement -> object space
Rl = np.stack([left, up, front], axis=0)                    # rows: world direction of each local axis
Minv = np.array(M.inverted().to_3x3())
base = np.array([v.co for v in body.data.vertices])
body.shape_key_add(name='Basis', from_mix=False)
def add_key(name, dl):
    dw = dl @ Rl                                             # world displacement
    do = dw @ Minv.T
    k = body.shape_key_add(name=name, from_mix=False)
    k.data.foreach_set('co', (base + do).astype(np.float32).ravel())
for k in ARKIT: add_key(k, KEYS[k])
for k, w in VISEMES.items(): add_key(k, mix(**w) if w else zero())
for k, w in LEGACY.items(): add_key(k, mix(**w))
for kb_ in body.data.shape_keys.key_blocks: kb_.value = 0.0
say('shape keys:', len(body.data.shape_keys.key_blocks) - 1)

# ----------------------------------------------------------------------------- textures next to the FBX, export
for m in body.data.materials:
    for nd in (m.node_tree.nodes if m.use_nodes else []):
        if nd.type == 'TEX_IMAGE' and nd.image and nd.image.packed_file:
            p = os.path.join(OUT_DIR, f"{NAME}_{nd.image.name.split('.')[0]}.png")
            nd.image.filepath_raw = p; nd.image.file_format = 'PNG'; nd.image.save()
for o in bpy.data.objects:
    o.select_set(o in (arm, body, eye_objs['L'], eye_objs['R']))
bpy.context.view_layer.objects.active = arm
fbx = os.path.join(OUT_DIR, f"{NAME}.fbx")
bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                         add_leaf_bones=False, use_armature_deform_only=False, bake_anim=True, bake_anim_use_all_actions=True,
                         path_mode='STRIP', embed_textures=False, mesh_smooth_type='FACE', use_tspace=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(WORK, f"{NAME}_Rigged.blend"))
open(os.path.join(WORK, "face_rig_report.txt"), "w").write("\n".join(REPORT))
say('wrote', fbx)
