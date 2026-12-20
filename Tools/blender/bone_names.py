# Maps Meshy/Mixamo-style bone names to the project's (Hips, Left_UpperArm, Left_IndexProximal ...).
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

