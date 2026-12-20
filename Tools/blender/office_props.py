# Models the office set dressing: CRT monitor, keyboard, chai cup, file stack, phone,
# pen stand, tube-light fitting and ceiling fan. Real-world sizes in metres.
# Run:  blender -b --factory-startup -P Tools/blender/office_props.py
# Writes FBX files to Assets/Art/Props/Office. Material names are matched in
# Tools/unity/OfficeSetup.cs, which makes the HDRP materials.
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Art", "Props", "Office")
os.makedirs(OUT, exist_ok=True)
R = random.Random(11)

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def mat(name):
    return bpy.data.materials.get(name) or bpy.data.materials.new(name)

def assign(o, name):
    o.data.materials.clear(); o.data.materials.append(mat(name))

def finish(o, bevel=0.0, segs=2, sub=0, smooth=True, angle=40):
    bpy.context.view_layer.objects.active = o
    if bevel:
        m = o.modifiers.new("b", 'BEVEL'); m.width = bevel; m.segments = segs; m.limit_method = 'ANGLE'
    if sub:
        m = o.modifiers.new("s", 'SUBSURF'); m.levels = sub; m.render_levels = sub
    for m in list(o.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)
    if smooth:
        bpy.ops.object.shade_auto_smooth(angle=math.radians(angle))
    return o

def box(name, size, loc, m, bevel=0.0, segs=2, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    o = bpy.context.object; o.name = name; o.scale = size
    bpy.ops.object.transform_apply(scale=True)
    assign(o, m)
    return finish(o, bevel, segs)

def cyl(name, r, h, loc, m, verts=32, rot=(0, 0, 0), bevel=0.0):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=h, location=loc, rotation=rot)
    o = bpy.context.object; o.name = name; assign(o, m)
    return finish(o, bevel, 2)

def lathe(name, profile, m, steps=48, loc=(0, 0, 0)):
    """profile: list of (radius, z) from bottom centre outward and up."""
    bm = bmesh.new()
    rings = []
    for k in range(steps):
        a = 2 * math.pi * k / steps
        rings.append([bm.verts.new((r * math.cos(a), r * math.sin(a), z)) for r, z in profile])
    for k in range(steps):
        r0, r1 = rings[k], rings[(k + 1) % steps]
        for i in range(len(profile) - 1):
            try: bm.faces.new((r0[i], r1[i], r1[i + 1], r0[i + 1]))
            except ValueError: pass
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    o.location = loc; assign(o, m)
    return finish(o, 0, 0, 0, True, 60)

def join(objs, name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = bpy.context.object; o.name = name
    bpy.context.scene.cursor.location = (0, 0, 0)      # pivot at the base centre (fan rotor: on its axis)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    return o

def export(name, objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True,
                             axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                             bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False)
    print("wrote", name)

# Blender -Y becomes Unity +Z (towards the boss), so fronts face -Y here.

def crt():
    reset()
    parts = []
    W, H = 0.40, 0.375
    parts.append(box("bezel", (W, 0.07, H), (0, 0, 0.065 + H / 2), "BeigePlastic", 0.014, 3))
    # tapered back shell
    bm = bmesh.new()
    f = [(-0.185, 0.03, 0.085), (0.185, 0.03, 0.085), (0.185, 0.03, 0.43), (-0.185, 0.03, 0.43)]
    b = [(-0.11, 0.37, 0.14), (0.11, 0.37, 0.14), (0.11, 0.37, 0.36), (-0.11, 0.37, 0.36)]
    vf = [bm.verts.new(p) for p in f]; vb = [bm.verts.new(p) for p in b]
    for i in range(4):
        bm.faces.new((vf[i], vf[(i + 1) % 4], vb[(i + 1) % 4], vb[i]))
    bm.faces.new(vb[::-1]); bm.faces.new(vf)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("shell"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("shell", me); bpy.context.collection.objects.link(o); assign(o, "BeigePlastic")
    parts.append(finish(o, 0.02, 3, 0, True, 50))
    for k in range(9):   # vent slots on top of the shell
        parts.append(box("vent", (0.006, 0.12, 0.004), (-0.08 + k * 0.02, 0.24, 0.40 - 0.02), "DarkPlastic", 0.001, 1))
    # curved glass, sunk into the bezel
    bm = bmesh.new(); nx, ny = 24, 18; sw, sh = 0.315, 0.245
    vs = [[bm.verts.new(((i / nx - 0.5) * sw, -0.036 - 0.012 * (1 - (2 * i / nx - 1) ** 2) * (1 - (2 * j / ny - 1) ** 2),
                         0.065 + H / 2 + 0.012 + (j / ny - 0.5) * sh)) for j in range(ny + 1)] for i in range(nx + 1)]
    uv = bm.loops.layers.uv.verify()
    for i in range(nx):
        for j in range(ny):
            fc = bm.faces.new((vs[i][j], vs[i][j + 1], vs[i + 1][j + 1], vs[i + 1][j]))
            for loop, (a, c) in zip(fc.loops, [(i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j)]):
                loop[uv].uv = (a / nx, c / ny)
    me = bpy.data.meshes.new("glass"); bm.to_mesh(me); bm.free()
    g = bpy.data.objects.new("glass", me); bpy.context.collection.objects.link(g); assign(g, "CRTScreen")
    for p in me.polygons: p.use_smooth = True
    parts.append(g)
    parts.append(box("recess", (0.335, 0.01, 0.265), (0, -0.031, 0.065 + H / 2 + 0.012), "DarkPlastic", 0.004, 2))
    parts.append(box("chin", (0.12, 0.004, 0.012), (0.12, -0.036, 0.085), "DarkPlastic", 0.002, 1))
    parts.append(cyl("led", 0.003, 0.004, (0.17, -0.037, 0.085), "LedGreen", 12, (math.pi / 2, 0, 0)))
    parts.append(cyl("knob", 0.006, 0.006, (-0.16, -0.037, 0.085), "DarkPlastic", 16, (math.pi / 2, 0, 0)))
    # swivel stand
    parts.append(lathe("stand", [(0, 0), (0.13, 0), (0.135, 0.006), (0.12, 0.02), (0.07, 0.045), (0.06, 0.065), (0, 0.065)], "BeigePlastic"))
    # cable out of the back
    bpy.ops.curve.primitive_bezier_curve_add(); c = bpy.context.object
    sp = c.data.splines[0]; sp.bezier_points[0].co = (0, 0.36, 0.2); sp.bezier_points[0].handle_right = (0, 0.45, 0.2)
    sp.bezier_points[0].handle_left = (0, 0.3, 0.2)
    sp.bezier_points[1].co = (0.08, 0.55, 0.0); sp.bezier_points[1].handle_left = (0.05, 0.5, 0.0); sp.bezier_points[1].handle_right = (0.1, 0.6, 0)
    c.data.bevel_depth = 0.0035; c.data.bevel_resolution = 2
    bpy.ops.object.convert(target='MESH'); assign(c, "DarkPlastic"); parts.append(c)
    o = join(parts, "CRT_Monitor")
    export("CRT_Monitor", [o])

def keyboard():
    reset()
    parts = [box("base", (0.455, 0.165, 0.022), (0, 0, 0.011), "BeigePlastic", 0.006, 3)]
    p = 0.0192; cap = 0.0172
    rows = [  # (y offset index, keys as widths in units)
        [1] + [0.5] + [1] * 4 + [0.5] + [1] * 4 + [0.5] + [1] * 4,
        [1] * 13 + [2],
        [1.5] + [1] * 12 + [1.5],
        [1.75] + [1] * 11 + [2.25],
        [2.25] + [1] * 10 + [2.75],
        [1.25, 1.25, 1.25, 6.25, 1.25, 1.25, 1.25, 1.25],
    ]
    x0 = -0.215
    for r, keys in enumerate(rows):
        x = x0; y = 0.062 - r * p - (0.006 if r else 0)
        for w in keys:
            if w == 0.5: x += p * 0.5; continue
            kw = p * w - (p - cap)
            k = box("k", (kw, cap, 0.009), (x + kw / 2, y, 0.026 + r * 0.0007), "Keycap", 0.0022, 2)
            parts.append(k); x += p * w
    for r in range(5):           # numpad
        for c in range(4):
            if r == 4 and c == 1: continue
            w = 2 if (r == 4 and c == 0) else 1
            kw = p * w - (p - cap)
            parts.append(box("n", (kw, cap, 0.009), (0.135 + c * p + kw / 2, 0.062 - (r + 1) * p - 0.006, 0.026), "Keycap", 0.0022, 2))
    for c in range(3):
        parts.append(box("arr", (cap, cap, 0.009), (0.075 + c * p, 0.062 - 5 * p - 0.006, 0.026), "Keycap", 0.0022, 2))
    parts.append(box("arr", (cap, cap, 0.009), (0.075 + p, 0.062 - 4 * p - 0.006, 0.026), "Keycap", 0.0022, 2))
    for c in range(3):
        parts.append(cyl("led", 0.0018, 0.002, (0.15 + c * 0.012, 0.072, 0.0225), "LedGreen", 10))
    o = join(parts, "Keyboard")
    o.rotation_euler[0] = math.radians(-4); bpy.ops.object.transform_apply(rotation=True)
    export("Keyboard", [o])

def chai():
    reset()
    saucer = lathe("saucer", [(0, 0.0), (0.045, 0.0), (0.05, 0.004), (0.065, 0.011), (0.068, 0.0135), (0.066, 0.0145),
                              (0.05, 0.0085), (0.03, 0.0065), (0, 0.0065)], "Porcelain")
    cup = lathe("cup", [(0, 0.0065), (0.024, 0.0065), (0.026, 0.0095), (0.031, 0.016), (0.039, 0.05), (0.0405, 0.067),
                        (0.0395, 0.0685), (0.037, 0.066), (0.0355, 0.05), (0.028, 0.019), (0, 0.016)], "Porcelain", 56)
    tea = cyl("tea", 0.0365, 0.001, (0, 0, 0.058), "Chai", 48)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.016, minor_radius=0.0038, major_segments=32, minor_segments=12,
                                     location=(0.046, 0, 0.042), rotation=(math.pi / 2, 0, 0))
    h = bpy.context.object; assign(h, "Porcelain")
    h.scale = (0.85, 1, 1.15); bpy.ops.object.transform_apply(scale=True)
    rim = cyl("rimline", 0.0402, 0.0016, (0, 0, 0.0625), "GoldLine", 56)
    o = join([saucer, cup, tea, h, rim], "Chai_Cup")
    export("Chai_Cup", [o])

def files():
    reset()
    parts = []
    z = 0.0
    for k in range(6):
        a = math.radians(R.uniform(-4, 4)); ox, oy = R.uniform(-0.01, 0.01), R.uniform(-0.008, 0.008)
        thick = R.uniform(0.006, 0.016)
        cover = "Manila" if k % 3 else "FileBlue"
        group = []
        group.append(box("back", (0.345, 0.25, 0.0012), (0, 0, z + 0.0006), cover, 0.0004, 1))
        group.append(box("paper", (0.33, 0.236, thick), (0.004, 0.003, z + 0.0012 + thick / 2), "Paper", 0.0008, 1))
        for s in range(3):   # loose sheets sticking out
            group.append(box("sheet", (0.32, 0.23, 0.0004),
                             (R.uniform(0.0, 0.015), R.uniform(-0.01, 0.012), z + 0.0012 + thick * (s + 1) / 4), "Paper", 0, 1,
                             (0, 0, math.radians(R.uniform(-3, 3)))))
        group.append(box("front", (0.345, 0.25, 0.0012), (0, 0, z + 0.0018 + thick + 0.0006), cover, 0.0004, 1))
        # cotton tie (fita) round the long side
        for side in (-1, 1):
            group.append(box("tie", (0.006, 0.004, thick + 0.006), (0.1725 * side * 0 + 0.0, 0.125 * side, z + thick / 2 + 0.002), "TieRed", 0.0005, 1))
        group.append(box("tietop", (0.006, 0.255, 0.0012), (0, 0, z + thick + 0.0038), "TieRed", 0.0004, 1))
        group.append(box("label", (0.12, 0.05, 0.0003), (-0.06, 0.05, z + thick + 0.0034), "Paper", 0, 1))
        g = join(group, "file"); g.rotation_euler[2] = a; g.location = (ox, oy, 0)
        bpy.ops.object.transform_apply(location=True, rotation=True)
        parts.append(g)
        z += thick + 0.0045
    o = join(parts, "File_Stack")
    export("File_Stack", [o])

def phone():
    reset()
    parts = []
    bm = bmesh.new()   # wedge body
    pts = [(-0.09, -0.11, 0), (0.09, -0.11, 0), (0.09, 0.11, 0), (-0.09, 0.11, 0),
           (-0.085, -0.1, 0.03), (0.085, -0.1, 0.03), (0.085, 0.1, 0.075), (-0.085, 0.1, 0.075)]
    v = [bm.verts.new(p) for p in pts]
    for f in [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]:
        bm.faces.new([v[i] for i in f])
    me = bpy.data.meshes.new("body"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("body", me); bpy.context.collection.objects.link(o); assign(o, "PhoneCream")
    parts.append(finish(o, 0.012, 3))
    slope = math.atan2(0.045, 0.2)
    for r in range(4):
        for c in range(3):
            y = -0.075 + r * 0.025; zz = 0.03 + (y + 0.1) * math.tan(slope) + 0.004
            parts.append(box("btn", (0.02, 0.016, 0.006), (-0.025 + c * 0.025, y, zz), "Keycap", 0.002, 2, (slope, 0, 0)))
    # cradle and handset
    parts.append(box("cradle", (0.2, 0.05, 0.02), (0, 0.075, 0.085), "PhoneCream", 0.008, 2))
    bpy.ops.curve.primitive_bezier_curve_add(); c = bpy.context.object
    sp = c.data.splines[0]
    sp.bezier_points[0].co = (-0.1, 0.075, 0.115); sp.bezier_points[0].handle_left = (-0.12, 0.075, 0.1); sp.bezier_points[0].handle_right = (-0.06, 0.075, 0.13)
    sp.bezier_points[1].co = (0.1, 0.075, 0.115); sp.bezier_points[1].handle_left = (0.06, 0.075, 0.13); sp.bezier_points[1].handle_right = (0.12, 0.075, 0.1)
    c.data.bevel_depth = 0.014; c.data.bevel_resolution = 4
    bpy.ops.object.convert(target='MESH'); assign(c, "PhoneCream"); parts.append(c)
    for s in (-1, 1):
        parts.append(cyl("cup", 0.027, 0.03, (s * 0.1, 0.075, 0.1), "PhoneCream", 32, bevel=0.006))
    # coiled cord
    pts3 = []
    for i in range(400):
        t = i / 399
        base = Vector((-0.09 - 0.05 * t, 0.06 - 0.12 * t, 0.012))
        a = t * 2 * math.pi * 30
        pts3.append(base + Vector((0, 0.007 * math.cos(a), 0.007 * math.sin(a))))
    cu = bpy.data.curves.new("cord", 'CURVE'); cu.dimensions = '3D'
    sp = cu.splines.new('POLY'); sp.points.add(len(pts3) - 1)
    for p, q in zip(sp.points, pts3): p.co = (*q, 1)
    cu.bevel_depth = 0.0018; cu.bevel_resolution = 1
    co = bpy.data.objects.new("cord", cu); bpy.context.collection.objects.link(co)
    bpy.context.view_layer.objects.active = co; co.select_set(True)
    bpy.ops.object.convert(target='MESH'); assign(co, "PhoneCream"); parts.append(co)
    o = join(parts, "Phone")
    export("Phone", [o])

def pens():
    reset()
    parts = [lathe("holder", [(0, 0), (0.035, 0), (0.036, 0.002), (0.036, 0.1), (0.033, 0.1), (0.033, 0.004), (0, 0.004)], "SteelDark", 40)]
    for k, m in enumerate(["PenBlue", "PenBlue", "PenRed", "PenBlack", "PenBlue"]):
        a = k * 2 * math.pi / 5; tilt = math.radians(R.uniform(6, 14))
        x, y = 0.017 * math.cos(a), 0.017 * math.sin(a)
        pen = cyl("pen", 0.0045, 0.145, (x, y, 0.075), "PenBody", 12)
        capp = cyl("cap", 0.005, 0.04, (x, y, 0.135), m, 12)
        g = join([pen, capp], "p")
        g.rotation_euler = (tilt * math.sin(a), -tilt * math.cos(a), 0)
        parts.append(g)
    o = join(parts, "Pen_Stand")
    export("Pen_Stand", [o])

def tube():
    reset()
    parts = [box("batten", (1.24, 0.065, 0.045), (0, 0, -0.0225), "EnamelWhite", 0.006, 2)]
    parts.append(cyl("tube", 0.0135, 1.18, (0, 0, -0.065), "TubeGlow", 24, (0, math.pi / 2, 0)))
    for s in (-1, 1):
        parts.append(box("holder", (0.02, 0.04, 0.05), (s * 0.6, 0, -0.06), "EnamelWhite", 0.004, 2))
        parts.append(cyl("cap", 0.0138, 0.02, (s * 0.582, 0, -0.065), "SteelDark", 24, (0, math.pi / 2, 0)))
    o = join(parts, "Tube_Light")
    export("Tube_Light", [o])

def fan():
    reset()
    fixed = [lathe("canopy", [(0, 0), (0.05, 0), (0.06, -0.012), (0.045, -0.06), (0.012, -0.065), (0, -0.065)], "FanCream"),
             cyl("rod", 0.011, 0.32, (0, 0, -0.22), "FanCream", 16)]
    f = join(fixed, "Fan_Mount")
    rot = [lathe("motor", [(0, 0), (0.04, 0), (0.1, -0.03), (0.115, -0.06), (0.1, -0.1), (0.05, -0.115), (0, -0.118)], "FanCream", 56)]
    rot[0].location.z = -0.37
    for k in range(3):
        a = k * 2 * math.pi / 3
        bm = bmesh.new(); L = 0.56; nx = 12
        vs = []
        for i in range(nx + 1):
            t = i / nx; wv = 0.06 + 0.045 * t; tw = math.radians(10)
            row = []
            for s in (-1, 1):
                x = 0.13 + t * L; y = s * wv / 2
                row.append(bm.verts.new((x, y * math.cos(tw), -0.42 + y * math.sin(tw))))
            vs.append(row)
        for i in range(nx):
            bm.faces.new((vs[i][0], vs[i + 1][0], vs[i + 1][1], vs[i][1]))
        me = bpy.data.meshes.new("blade"); bm.to_mesh(me); bm.free()
        b = bpy.data.objects.new("blade", me); bpy.context.collection.objects.link(b); assign(b, "FanCream")
        bpy.context.view_layer.objects.active = b
        sol = b.modifiers.new("t", 'SOLIDIFY'); sol.thickness = 0.003
        finish(b, 0, 0, 1)
        arm = box("arm", (0.14, 0.03, 0.008), (0.13, 0, -0.41), "SteelDark", 0.003, 1)
        g = join([b, arm], "bladeset"); g.rotation_euler[2] = a
        bpy.ops.object.transform_apply(rotation=True)
        rot.append(g)
    r = join(rot, "Fan_Rotor")
    export("Ceiling_Fan", [f, r])

def chair():
    reset()
    parts = []
    for k in range(5):                       # five-star base with casters
        a = k * 2 * math.pi / 5 + math.pi / 2
        arm = box("leg", (0.30, 0.045, 0.03), (0.15 * math.cos(a), 0.15 * math.sin(a), 0.085), "ChromeDark", 0.008, 2, (0, 0, a))
        cas = cyl("caster", 0.025, 0.02, (0.29 * math.cos(a), 0.29 * math.sin(a), 0.03), "DarkPlastic", 20, (math.pi / 2, 0, a))
        parts += [arm, cas]
    parts.append(cyl("hub", 0.04, 0.06, (0, 0, 0.09), "ChromeDark", 24, bevel=0.006))
    parts.append(cyl("gas", 0.022, 0.26, (0, 0, 0.24), "ChromeDark", 24))
    parts.append(box("plate", (0.2, 0.2, 0.02), (0, 0, 0.37), "DarkPlastic", 0.004))
    seat = box("seat", (0.52, 0.50, 0.09), (0, 0, 0.425), "Leather", 0.035, 4)
    parts.append(seat)
    back = box("back", (0.48, 0.10, 0.66), (0, 0.27, 0.80), "Leather", 0.045, 4, (math.radians(-10), 0, 0))
    parts.append(back)
    for r in range(3):                       # stitched roll cushions on the back
        parts.append(box("roll", (0.43, 0.025, 0.17), (0, 0.205 + r * 0.035 * math.sin(math.radians(10)), 0.62 + r * 0.19), "Leather", 0.012, 3, (math.radians(-10), 0, 0)))
    parts.append(box("head", (0.40, 0.08, 0.14), (0, 0.33, 1.18), "Leather", 0.04, 4, (math.radians(-10), 0, 0)))
    for sx in (-1, 1):
        parts.append(box("armpost", (0.03, 0.04, 0.2), (sx * 0.27, 0.05, 0.52), "ChromeDark", 0.008, 2))
        parts.append(box("armpad", (0.07, 0.30, 0.035), (sx * 0.27, 0.02, 0.63), "Leather", 0.015, 3))
    o = join(parts, "Office_Chair")
    export("Office_Chair", [o])

crt(); chair(); keyboard(); chai(); files(); phone(); pens(); tube(); fan()
print("OFFICE PROPS DONE")
