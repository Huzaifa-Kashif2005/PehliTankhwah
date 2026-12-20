# Builds the salary cash and envelope for the office scenes.
# Run:  blender -b --factory-startup -P Tools/blender/cash.py
# Writes textures and FBX files to Assets/Art/Props/Cash.
#
# The notes follow the colours, sizes and layout of Pakistani Rs 5000 and Rs 1000
# notes so they read as real money on screen, but the artwork is drawn here from
# scratch (generic portrait, simplified buildings, no security features), so they
# are clearly props and not copies of real banknotes.
import bpy, bmesh, math, os, random
import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Art", "Props", "Cash")
TEX = os.path.join(OUT, "Textures")
os.makedirs(TEX, exist_ok=True)
FONTS = "C:/Windows/Fonts/"
RES = 2048
rng = np.random.default_rng(7)

# --------------------------------------------------------------------------- Urdu
# Blender draws text left to right with no Arabic shaping, so shape here:
# pick each letter's joined form from the Presentation Forms blocks, then reverse.
FORMS = {  # letter: (isolated, final, initial, medial); 2-tuple = joins on the right only
    'ا': (0xFE8D, 0xFE8E), 'آ': (0xFE81, 0xFE82), 'د': (0xFEA9, 0xFEAA), 'ذ': (0xFEAB, 0xFEAC),
    'ر': (0xFEAD, 0xFEAE), 'ز': (0xFEAF, 0xFEB0), 'و': (0xFEED, 0xFEEE), 'ے': (0xFBAE, 0xFBAF),
    'ب': (0xFE8F, 0xFE90, 0xFE91, 0xFE92), 'پ': (0xFB56, 0xFB57, 0xFB58, 0xFB59),
    'ت': (0xFE95, 0xFE96, 0xFE97, 0xFE98), 'ٹ': (0xFB66, 0xFB67, 0xFB68, 0xFB69),
    'ج': (0xFE9D, 0xFE9E, 0xFE9F, 0xFEA0), 'چ': (0xFB7A, 0xFB7B, 0xFB7C, 0xFB7D),
    'ح': (0xFEA1, 0xFEA2, 0xFEA3, 0xFEA4), 'س': (0xFEB1, 0xFEB2, 0xFEB3, 0xFEB4),
    'ص': (0xFEB9, 0xFEBA, 0xFEBB, 0xFEBC), 'ط': (0xFEC1, 0xFEC2, 0xFEC3, 0xFEC4),
    'ع': (0xFEC9, 0xFECA, 0xFECB, 0xFECC), 'ف': (0xFED1, 0xFED2, 0xFED3, 0xFED4),
    'ق': (0xFED5, 0xFED6, 0xFED7, 0xFED8), 'ک': (0xFB8E, 0xFB8F, 0xFB90, 0xFB91),
    'گ': (0xFB92, 0xFB93, 0xFB94, 0xFB95), 'ل': (0xFEDD, 0xFEDE, 0xFEDF, 0xFEE0),
    'م': (0xFEE1, 0xFEE2, 0xFEE3, 0xFEE4), 'ن': (0xFEE5, 0xFEE6, 0xFEE7, 0xFEE8),
    'ہ': (0xFBA6, 0xFBA7, 0xFBA8, 0xFBA9), 'ھ': (0xFBAA, 0xFBAB, 0xFBAC, 0xFBAD),
    'ی': (0xFBFC, 0xFBFD, 0xFBFE, 0xFBFF),
}

def urdu(text):
    out = []
    for word in text.split(' '):
        if all(c in '۰۱۲۳۴۵۶۷۸۹' for c in word):
            out.append(word[::-1]); continue           # digits stay left to right
        glyphs, i = [], 0
        while i < len(word):
            c = word[i]
            prev_joins = bool(glyphs) and len(FORMS.get(word[i - 1], ())) == 4
            if c == 'ل' and i + 1 < len(word) and word[i + 1] == 'ا':   # lam-alif ligature
                glyphs.append(chr(0xFEFC if prev_joins else 0xFEFB)); i += 2; continue
            f = FORMS[c]
            next_ok = i + 1 < len(word) and word[i + 1] in FORMS
            if len(f) == 2:
                g = f[1] if prev_joins else f[0]
            else:
                g = (f[3] if next_ok else f[1]) if prev_joins else (f[2] if next_ok else f[0])
            glyphs.append(chr(g)); i += 1
        out.append(''.join(glyphs)[::-1])
    return ' '.join(out[::-1])

# --------------------------------------------------------------------------- 2D art helpers
def grid(w_mm, h_mm):
    h = round(RES * h_mm / w_mm)
    x = (np.arange(RES) + 0.5) * w_mm / RES
    y = (np.arange(h) + 0.5) * h_mm / h
    return np.meshgrid(x, y)  # row 0 is the bottom, as Blender images expect

def ink(img, a, col):
    a = np.clip(a, 0, 1)[..., None]
    img[..., :3] = img[..., :3] * (1 - a) + np.array(col) * a

def smooth(e0, e1, v):
    t = np.clip((v - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)

def hatch(X, Y, dark, angle=35, spacing=0.32):
    c = (X * math.cos(math.radians(angle)) + Y * math.sin(math.radians(angle))) / spacing
    f = np.abs(np.mod(c, 1) - 0.5) * 2               # 0 at line centre, 1 between lines
    return smooth(dark + 0.08, dark - 0.08, f)

def ellipse(X, Y, cx, cy, rx, ry, p=2):
    return (np.abs((X - cx) / rx) ** p + np.abs((Y - cy) / ry) ** p) < 1

def guilloche_band(X, Y, w, h, inner, outer):
    d = np.minimum.reduce([X, Y, w - X, h - Y])
    band = (d > inner) & (d < outer)
    t = X + Y * 1.7
    pat = np.sin(t * 2.1 + 3 * np.sin(d * 2.4)) * np.sin(t * 1.3 - 2 * np.cos(d * 3.1))
    return band * smooth(0.55, 0.8, np.abs(pat))

def rosette(X, Y, cx, cy, r, n=14):
    dx, dy = X - cx, Y - cy
    rr = np.hypot(dx, dy); th = np.arctan2(dy, dx)
    pat = np.abs(np.sin(n * th + 4 * np.sin(rr * 1.9))) * np.abs(np.cos(n * 0.5 * th - rr * 1.3))
    return (rr < r) * smooth(0.82, 0.95, pat) * smooth(r, r * 0.8, rr)

def signature(X, Y, x0, y0, scale, seed):
    r = random.Random(seed)
    t = np.linspace(0, 1, 260)
    px = x0 + scale * (t * 9 + 0.9 * np.sin(t * 31 + r.random()) + 0.4 * np.sin(t * 67))
    py = y0 + scale * (1.2 * np.sin(t * 23 + r.random() * 3) * (1 - t * 0.6) + 0.6 * np.cos(t * 41))
    m = (X > px.min() - 1) & (X < px.max() + 1) & (Y > py.min() - 1) & (Y < py.max() + 1)
    d = np.full(X.shape, 9.0)
    xs, ys = X[m], Y[m]
    dm = np.min(np.hypot(xs[:, None] - px[None], ys[:, None] - py[None]), axis=1)
    d[m] = dm
    return smooth(0.22, 0.1, d)

def paper(X, Y, base, noise=0.035):
    img = np.ones(X.shape + (4,))
    img[..., :3] = base
    n = rng.normal(0, noise, X.shape)
    fib = 0.02 * np.sin(X * 7.3 + np.sin(Y * 5.1) * 3) * np.sin(Y * 11.7)
    img[..., :3] *= (1 + n + fib)[..., None]
    return img

# --------------------------------------------------------------------------- notes
NOTES = {
    5000: dict(w=163, h=73, paper=(0.86, 0.78, 0.50), ink=(0.33, 0.24, 0.10), deep=(0.20, 0.13, 0.05),
               accent=(0.70, 0.30, 0.12), tint=(0.80, 0.62, 0.24), words="FIVE THOUSAND RUPEES",
               ur="پانچ ہزار روپیہ", urnum="۵۰۰۰", serial="BK 4719263", building="mosque"),
    1000: dict(w=155, h=73, paper=(0.70, 0.76, 0.86), ink=(0.13, 0.21, 0.40), deep=(0.06, 0.10, 0.24),
               accent=(0.55, 0.20, 0.30), tint=(0.36, 0.48, 0.70), words="ONE THOUSAND RUPEES",
               ur="ایک ہزار روپیہ", urnum="۱۰۰۰", serial="AH 2085471", building="college"),
}

def portrait(X, Y, cx, cy, img, n):
    frame = ellipse(X, Y, cx, cy, 19, 27)
    ring = frame & ~ellipse(X, Y, cx, cy, 17.6, 25.6)
    ink(img, ring * 0.9, n['ink'])
    inside = ellipse(X, Y, cx, cy, 17.6, 25.6)
    ink(img, inside * hatch(X, Y, 0.18, 0, 0.45), n['ink'])           # sky lines
    dark = np.zeros(X.shape)
    coat = ellipse(X, Y, cx, cy - 22, 17, 13) & inside
    neck = (np.abs(X - cx) < 3.4) & (Y > cy - 10) & (Y < cy - 1)
    head = ellipse(X, Y, cx, cy + 4, 6.3, 8.4)
    cap = ellipse(X, Y, cx, cy + 11.5, 7.6, 4.6, 4) & (Y > cy + 9.2)
    ear = ellipse(X, Y, cx + 6.2, cy + 3.5, 1.3, 2.4)
    dark = np.where(coat, 0.62 + 0.15 * smooth(cx - 10, cx + 14, X), dark)
    collar = coat & (np.abs(X - cx) < (cy - 9 - Y) * 0.45 + 2.2) & (Y > cy - 16)
    dark = np.where(collar, 0.12, dark)
    dark = np.where(neck | ear, 0.30 + 0.15 * smooth(cx - 3, cx + 4, X), dark)
    dark = np.where(head, 0.16 + 0.34 * smooth(cx - 6, cx + 6.5, X), dark)
    karakul = 0.7 + 0.15 * np.sin(X * 9) * np.sin(Y * 8.3)
    dark = np.where(cap, karakul, dark)
    for ex in (-2.4, 2.4):
        dark = np.where(ellipse(X, Y, cx + ex, cy + 5.4, 1.05, 0.5), 0.85, dark)
        dark = np.where(ellipse(X, Y, cx + ex, cy + 6.9, 1.6, 0.32), 0.75, dark)   # brows
    dark = np.where((np.abs(X - cx - 0.4) < 0.25) & (Y > cy + 1.6) & (Y < cy + 4.8), 0.5, dark)
    dark = np.where(ellipse(X, Y, cx, cy + 0.4, 1.9, 0.3), 0.7, dark)
    dark = np.where(ellipse(X, Y, cx, cy - 1.8, 4.5, 1.6) & head, dark + 0.12, dark)  # cheeks/jaw
    for b in range(3):
        dark = np.where(ellipse(X, Y, cx + 0.2, cy - 15 - b * 4, 0.55, 0.55) & coat, 0.95, dark)
    a = np.maximum(hatch(X, Y, dark, 35, 0.28), hatch(X, Y, dark - 0.35, -40, 0.28))
    shape = coat | neck | head | cap | ear
    ink(img, shape * inside * a, n['deep'])

def building(X, Y, x0, img, n, kind):
    dark = np.zeros(X.shape); m = np.zeros(X.shape, bool)
    if kind == "mosque":
        dx = np.abs(X - x0)
        tent = (Y > 14) & (Y < 14 + 24 * np.clip(1 - dx / 21, 0, 1) ** 2.3)
        hall = (dx < 25) & (Y > 14) & (Y < 18.5)
        m = tent | hall
        dark = np.where(tent, 0.35 + 0.3 * (X > x0) + 0.1 * np.sin((Y - 14) * 2.5) ** 2, dark)
        dark = np.where(hall, 0.7, dark)
        for mx in (-32, -26, 26, 32):
            shaft = (np.abs(X - x0 - mx) < 0.9) & (Y > 14) & (Y < 50)
            tip = (Y >= 50) & (Y < 55) & (np.abs(X - x0 - mx) < 0.9 * (55 - Y) / 5)
            band = (np.abs(X - x0 - mx) < 1.5) & (np.abs(Y - 40) < 0.6)
            m |= shaft | tip | band
            dark = np.where(shaft | tip | band, 0.8, dark)
    else:
        dx = np.abs(X - x0)
        block = (dx < 26) & (Y > 14) & (Y < 29)
        drum = (dx < 6.5) & (Y >= 29) & (Y < 33)
        dome = ellipse(X, Y, x0, 33, 7, 7.5) & (Y >= 33)
        towers = (dx > 19) & (dx < 24) & (Y > 14) & (Y < 38)
        sdome = (ellipse(X, Y, x0 - 21.5, 38, 2.8, 3.6) | ellipse(X, Y, x0 + 21.5, 38, 2.8, 3.6)) & (Y >= 38)
        m = block | drum | dome | towers | sdome
        dark = np.where(block | towers, 0.45 + 0.2 * (X > x0), dark)
        dark = np.where(dome | sdome, 0.3 + 0.4 * smooth(x0 - 7, x0 + 7, X), dark)
        dark = np.where(drum, 0.75, dark)
        for k in range(-4, 5):                                           # arches
            arch = (np.abs(X - x0 - k * 4.4) < 1.3) & (Y > 16) & (Y < 21 + 1.3 * np.sqrt(np.clip(1 - ((X - x0 - k * 4.4) / 1.3) ** 2, 0, 1)))
            dark = np.where(arch & block, 0.92, dark)
            win = (np.abs(X - x0 - k * 4.4) < 0.9) & (Y > 23.5) & (Y < 27)
            dark = np.where(win & block, 0.88, dark)
    ground = (np.abs(X - x0) < 40) & (Y > 11) & (Y < 14)
    ink(img, ground * hatch(X, Y, 0.5, 0, 0.35), n['ink'])
    a = np.maximum(hatch(X, Y, dark, 0, 0.3), hatch(X, Y, dark - 0.4, 90, 0.3))
    ink(img, m * a, n['deep'])

def note_side(den, side):
    n = NOTES[den]; W, H = n['w'], n['h']
    X, Y = grid(W, H)
    img = paper(X, Y, n['paper'])
    # soft colour fields and background lines
    ink(img, 0.35 * smooth(W * 0.2, W * 0.9, X) * (0.6 + 0.4 * np.sin(Y / H * math.pi)), n['tint'])
    waves = np.abs(np.sin(2 * math.pi * (Y / 0.9 + 1.6 * np.sin(X / 8.5) + 0.8 * np.sin(X / 3.1 + Y / 6))))
    ink(img, 0.30 * smooth(0.93, 0.99, waves), n['ink'])
    waves2 = np.abs(np.sin(2 * math.pi * (X / 1.1 + 1.2 * np.sin(Y / 6.5))))
    ink(img, 0.16 * smooth(0.95, 0.995, waves2) * smooth(W * 0.15, W * 0.6, X), n['accent'])
    ink(img, guilloche_band(X, Y, W, H, 1.6, 5.2) * 0.75, n['ink'])
    ink(img, (np.minimum.reduce([X, Y, W - X, H - Y]) < 1.6) * 0.15, n['tint'])
    if side == 'front':
        wm = ellipse(X, Y, 30, 30, 15, 20)                               # blank watermark window
        img[..., :3] = np.where(wm[..., None], img[..., :3] * 0.25 + np.array(n['paper']) * 0.85, img[..., :3])
        crescent = ellipse(X, Y, 30, 30, 8, 8) & ~ellipse(X, Y, 32.6, 31.2, 6.8, 6.8)
        ink(img, crescent * 0.10, n['ink'])
        ink(img, rosette(X, Y, 70, 36, 15), n['ink'])
        ink(img, rosette(X, Y, 70, 36, 6, 9) * 0.8, n['accent'])
        thread = (np.abs(X - 90) < 0.42) * (np.mod(Y, 7) < 4.5)
        ink(img, thread * 0.75, (0.28, 0.26, 0.24))
        portrait(X, Y, W - 35, 37, img, n)
        ink(img, signature(X, Y, 60, 13, 1.0, den), n['deep'])
        ink(img, rosette(X, Y, W - 8, 12, 5, 7) * 0.7, n['accent'])
    else:
        panel = (np.abs(X - W * 0.48) < 44) & (Y > 11) & (Y < 58)
        ink(img, panel * 0.18, (1, 1, 1))
        ink(img, panel * hatch(X, Y, 0.12, 0, 0.5) * smooth(58, 30, Y), n['tint'])
        building(X, Y, W * 0.48, img, n, n['building'])
        ink(img, rosette(X, Y, 15, H / 2, 11), n['ink'])
        ink(img, rosette(X, Y, W - 15, H / 2, 11), n['ink'])
    return img, W, H

# --------------------------------------------------------------------------- render text over art
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.render.engine = 'CYCLES'; s.cycles.samples = 8; s.cycles.device = 'CPU'
    s.view_settings.view_transform = 'Standard'; s.view_settings.look = 'None'
    s.render.film_transparent = False
    return s

def emit_mat(name, img=None, col=(0, 0, 0)):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputMaterial'); em = nt.nodes.new('ShaderNodeEmission')
    if img:
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = img; t.interpolation = 'Cubic'
        nt.links.new(t.outputs[0], em.inputs[0])
    else:
        em.inputs[0].default_value = (*[c ** 2.2 for c in col], 1)
    nt.links.new(em.outputs[0], out.inputs[0])
    return m

def plane(name, w, h, mat, z=0.0, cx=None, cy=None):
    bpy.ops.mesh.primitive_plane_add(size=1, location=(w / 2 if cx is None else cx, h / 2 if cy is None else cy, z))
    o = bpy.context.object; o.name = name; o.scale = (w, h, 1); o.data.materials.append(mat)
    return o

def text(body, x, y, size, col, font, align='CENTER', rot=0.0, spacing=1.0):
    cu = bpy.data.curves.new('t', 'FONT'); cu.body = body
    cu.font = bpy.data.fonts.load(FONTS + font, check_existing=True)
    cu.size = size; cu.align_x = align; cu.align_y = 'CENTER'; cu.space_character = spacing
    o = bpy.data.objects.new('t', cu); bpy.context.collection.objects.link(o)
    o.location = (x, y, 0.5); o.rotation_euler[2] = math.radians(rot)
    o.data.materials.append(emit_mat('ink', col=col))
    return o

def render(art, W, H, texts, path):
    s = reset()
    img = bpy.data.images.new('art', art.shape[1], art.shape[0], float_buffer=True)
    lin = np.clip(art, 0, 1).copy(); lin[..., :3] = lin[..., :3] ** 2.2      # art is sRGB; image is linear
    img.pixels.foreach_set(lin.astype(np.float32).ravel())
    plane('bg', W, H, emit_mat('bg', img))
    for t in texts: text(*t)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    s.collection.objects.link(cam); s.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = W
    cam.location = (W / 2, H / 2, 10)
    s.render.resolution_x = art.shape[1]; s.render.resolution_y = art.shape[0]
    s.render.resolution_percentage = 100
    s.render.image_settings.file_format = 'PNG'; s.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print('wrote', path)

def build_note_textures(den):
    n = NOTES[den]; W, H = n['w'], n['h']
    big = str(den)
    art, _, _ = note_side(den, 'front')
    tf = [
        (urdu("اسٹیٹ بینک آف پاکستان"), 70, H - 10.5, 6.4, n['deep'], 'timesbd.ttf'),
        (big, 22, H - 12.5, 12, n['deep'], 'timesbd.ttf'),
        (n['urnum'], W - 64, 10, 9, n['accent'], 'timesbd.ttf'),
        (urdu(n['ur']), 70, 37, 6.2, n['deep'], 'timesbd.ttf'),
        (urdu("حامل ہذا کو مطالبہ پر ادا کرے گا"), 70, 26.5, 3.3, n['ink'], 'times.ttf'),
        (urdu("گورنر"), 66, 7.5, 2.6, n['ink'], 'times.ttf'),
        (n['serial'], W - 25, H - 6.5, 3.6, (0.62, 0.08, 0.06), 'timesbd.ttf'),
        (n['serial'], 24, 6.5, 3.6, (0.62, 0.08, 0.06), 'timesbd.ttf'),
        (big, W - 12, H - 15, 4.2, n['ink'], 'timesbd.ttf', 'CENTER', 90),
    ]
    render(art, W, H, tf, os.path.join(TEX, f"Note{den}_Front.png"))
    art, _, _ = note_side(den, 'back')
    tb = [
        ("STATE BANK OF PAKISTAN", W * 0.48, H - 8.5, 5.6, n['deep'], 'timesbd.ttf', 'CENTER', 0, 1.05),
        (n['words'], W * 0.48, 6.2, 4.0, n['deep'], 'timesbd.ttf', 'CENTER', 0, 1.1),
        (big, W - 22, H - 13, 12, n['deep'], 'timesbd.ttf'),
        (big, 19, 9, 7, n['ink'], 'timesbd.ttf'),
        (urdu("حصول رزق حلال عین عبادت ہے"), W * 0.48, 11.8, 3.2, n['ink'], 'times.ttf'),
        ("2026", W - 14, 6, 2.6, n['ink'], 'times.ttf'),
    ]
    render(art, W, H, tb, os.path.join(TEX, f"Note{den}_Back.png"))

# --------------------------------------------------------------------------- envelope textures
ENV_W, ENV_H, FLAP_H = 230.0, 110.0, 48.0

def build_envelope_texture():
    # Atlas 2048 x 2048 (mm space 230 x 230):
    #   front body  u 0..1,  v 0.50..0.978  (230 x 110)
    #   back body   u 0..1,  v 0.0..0.478
    #   flap        u 0..1,  v 0.978..1 is too small, so the flap reuses the back's lower strip
    S = 230.0
    X, Y = grid(S, S)
    img = paper(X, Y, (0.62, 0.45, 0.27), 0.05)
    fib = np.abs(np.sin(X * 3.1 + 2 * np.sin(Y * 0.7))) * np.abs(np.sin(Y * 2.3 + X * 0.4))
    ink(img, 0.08 * smooth(0.9, 1.0, fib), (0.30, 0.20, 0.10))
    blot = np.sin(X * 0.11 + 1) * np.sin(Y * 0.09) + 0.5 * np.sin(X * 0.31 + Y * 0.22)
    ink(img, 0.06 * smooth(0.6, 1.4, blot), (0.35, 0.23, 0.12))      # handling marks
    # seams on the back (diagonal glued flaps)
    by = Y.copy(); bx = X
    seam = (by < 110) & ((np.abs(by - bx * 110 / 115 * 0.55) < 0.5) | (np.abs(by - (S - bx) * 110 / 115 * 0.55) < 0.5))
    ink(img, seam * 0.35, (0.30, 0.20, 0.10))
    ink(img, (by < 110) * (by < 2) * 0.2, (0.3, 0.2, 0.1))
    # rubber stamp ring on the front
    rr = np.hypot((X - 52) / 1.0, (Y - 175) / 0.62)
    ring = ((np.abs(rr - 21) < 1.0) | (np.abs(rr - 17.5) < 0.6)) & (Y > 110)
    ink(img, ring * 0.65 * (0.6 + 0.4 * rng.random(X.shape)), (0.62, 0.12, 0.10))
    texts = [
        ("SALARY", 52, 175, 6.5, (0.62, 0.12, 0.10), 'arialbd.ttf', 'CENTER', 8, 1.2),
        ("DEC 2026", 52, 167, 3.2, (0.62, 0.12, 0.10), 'arialbd.ttf', 'CENTER', 8),
        ("Bilal", 150, 180, 14, (0.10, 0.14, 0.42), 'Inkfree.ttf', 'CENTER', 3),
        ("Rs 37,000/-", 152, 158, 9, (0.10, 0.14, 0.42), 'Inkfree.ttf', 'CENTER', 2),
        (urdu("دسمبر"), 190, 143, 7, (0.10, 0.14, 0.42), 'times.ttf', 'CENTER', 2),
    ]
    render(img, S, S, texts, os.path.join(TEX, "Envelope_Base.png"))

# --------------------------------------------------------------------------- meshes
def mat(name):
    return bpy.data.materials.get(name) or bpy.data.materials.new(name)

def note_mesh(bm, den, w, h, xf, curl, thick=0.00011):
    """Adds one two-sided note to bm. xf maps local (x, y, z) -> world."""
    nx, ny = 24, 10
    def P(i, j, side):
        x = (i / nx - 0.5) * w; y = (j / ny - 0.5) * h
        z = curl * (1 - (2 * i / nx - 1) ** 2) + side * thick * 0.5
        return xf((x, y, z))
    uv = bm.loops.layers.uv.verify()
    for side, mname, flip in ((1, f"Note{den}_Front", False), (-1, f"Note{den}_Back", True)):
        verts = [[bm.verts.new(P(i, j, side)) for j in range(ny + 1)] for i in range(nx + 1)]
        mi = MATS.index(mname)
        for i in range(nx):
            for j in range(ny):
                q = [verts[i][j], verts[i + 1][j], verts[i + 1][j + 1], verts[i][j + 1]]
                ij = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
                if flip: q.reverse(); ij.reverse()
                f = bm.faces.new(q); f.material_index = mi; f.smooth = True
                for loop, (a, b) in zip(f.loops, ij):
                    u = a / nx
                    loop[uv].uv = (1 - u if flip else u, b / ny)

MATS = ["Note5000_Front", "Note5000_Back", "Note1000_Front", "Note1000_Back", "Envelope"]

def new_obj(name, bm):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for m in MATS:
        me.materials.append(mat(m))
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    return o

def rot_z(a):
    c, s = math.cos(a), math.sin(a)
    return lambda p: (c * p[0] - s * p[1], s * p[0] + c * p[1], p[2])

def export(objs, name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True,
                             axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                             bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False)
    print('wrote', name)

def build_meshes():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    singles = []
    for den in (5000, 1000):
        n = NOTES[den]
        bm = bmesh.new(); note_mesh(bm, den, n['w'] / 1000, n['h'] / 1000, lambda p: p, 0.0015)
        o = new_obj(f"Note_{den}", bm); singles.append(o)
        export([o], f"Note_{den}")
    # bundle: seven 5000s and two 1000s, loosely squared up, origin at the bottom centre
    r = random.Random(3)
    bm = bmesh.new()
    order = [5000] * 7 + [1000] * 2
    r.shuffle(order)
    for k, den in enumerate(order):
        n = NOTES[den]
        a = math.radians(r.uniform(-2.2, 2.2)); ox = r.uniform(-0.0025, 0.0025); oy = r.uniform(-0.0015, 0.0015)
        z0 = 0.0004 + k * 0.00028
        R = rot_z(a)
        note_mesh(bm, den, n['w'] / 1000, n['h'] / 1000,
                  lambda p, R=R, ox=ox, oy=oy, z0=z0: tuple(np.add(R(p), (ox, oy, z0))), 0.0006 + k * 0.00005)
    export([new_obj("Note_Bundle", bm)], "Note_Bundle")
    # envelope: puffed body, open flap folded back; bottom centre at origin, opening along +Y
    w, h, t = ENV_W / 1000, ENV_H / 1000, 0.0075
    bm = bmesh.new(); uv = bm.loops.layers.uv.verify(); mi = MATS.index("Envelope")
    nx, ny = 20, 10
    def body(i, j, side):
        x = (i / nx - 0.5) * w; y = j / ny * h
        puff = t * 0.45 * math.sin(math.pi * i / nx) ** 0.5 * math.sin(math.pi * 0.5 * min(1, j / ny * 2.5))  # stays open at the mouth
        return (x, y, t * 0.5 + side * (0.0004 + puff))
    for side, v0, flip in ((1, 0.50, False), (-1, 0.0, True)):
        vs = [[bm.verts.new(body(i, j, side)) for j in range(ny + 1)] for i in range(nx + 1)]
        for i in range(nx):
            for j in range(ny):
                q = [vs[i][j], vs[i + 1][j], vs[i + 1][j + 1], vs[i][j + 1]]
                ij = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
                if flip: q.reverse(); ij.reverse()
                f = bm.faces.new(q); f.material_index = mi; f.smooth = True
                for loop, (a, b) in zip(f.loops, ij):
                    u = a / nx
                    loop[uv].uv = ((1 - u) if flip else u, v0 + b / ny * 0.478)
    # closed side and bottom edges
    edge = [((-w / 2, 0), (w / 2, 0)), ((-w / 2, 0), (-w / 2, h)), ((w / 2, 0), (w / 2, h))]
    for (x0, y0), (x1, y1) in edge:
        q = [bm.verts.new((x0, y0, 0.0001)), bm.verts.new((x1, y1, 0.0001)),
             bm.verts.new((x1, y1, t - 0.0001)), bm.verts.new((x0, y0, t - 0.0001))]
        f = bm.faces.new(q); f.material_index = mi
        for loop, uvv in zip(f.loops, [(0.1, 0.49), (0.9, 0.49), (0.9, 0.495), (0.1, 0.495)]):
            loop[uv].uv = uvv
    # flap: trapezoid hinged on the back top edge, folded open and lying back
    fh = FLAP_H / 1000
    pts = [(-w / 2, 0), (w / 2, 0), (w / 2 - 0.035, fh), (-w / 2 + 0.035, fh)]
    for side, flip in ((1, False), (-1, True)):
        vs = []
        for x, yy in pts:
            c = math.cos(math.radians(15)); s = math.sin(math.radians(15))
            vs.append(bm.verts.new((x, h + yy * c, 0.0007 + yy * s * 0.15 + side * 0.00012)))
        uvs = [((x / w + 0.5), 0.02 + yy / fh * 0.15) for x, yy in pts]
        if flip: vs.reverse(); uvs.reverse()
        f = bm.faces.new(vs); f.material_index = mi
        for loop, uvv in zip(f.loops, uvs): loop[uv].uv = uvv
    export([new_obj("Envelope", bm)], "Envelope")

# --------------------------------------------------------------------------- main
for d in (5000, 1000):
    build_note_textures(d)
build_envelope_texture()
build_meshes()
print("CASH DONE")
