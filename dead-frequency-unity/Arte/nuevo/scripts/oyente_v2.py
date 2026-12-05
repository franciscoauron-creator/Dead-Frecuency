"""Blockout v2 (radio rota) de El Oyente (Dead Frequency). Ejecutar SOLO en modo -b:
blender.exe -b --factory-startup --python oyente_v2.py
Personaje mirando a -Y (Blender), Z arriba, 2,10 m. Genera .blend, .fbx y 3 renders EEVEE."""
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix, Euler, noise

OUT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
random.seed(13)

# ------------------------------------------------------------------ escena limpia
for o in list(bpy.data.objects):
    bpy.data.objects.remove(o, do_unlink=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1.0
col = scene.collection

# ------------------------------------------------------------------ materiales
def mat(name, base, rough=0.6, metal=0.0, emit=None, estr=0.0, coat=0.0, noise_dark=None):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    p = nt.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value = (*base, 1)
    p.inputs['Roughness'].default_value = rough
    p.inputs['Metallic'].default_value = metal
    if emit:
        p.inputs['Emission Color'].default_value = (*emit, 1)
        p.inputs['Emission Strength'].default_value = estr
    if coat:
        p.inputs['Coat Weight'].default_value = coat
    if noise_dark:  # suciedad procedural (solo render; en FBX queda el color base)
        tex = nt.nodes.new('ShaderNodeTexNoise'); tex.inputs['Scale'].default_value = 9.0
        tex.inputs['Detail'].default_value = 8.0
        ramp = nt.nodes.new('ShaderNodeValToRGB')
        ramp.color_ramp.elements[0].color = (*noise_dark, 1)
        ramp.color_ramp.elements[0].position = 0.35
        ramp.color_ramp.elements[1].color = (*base, 1)
        ramp.color_ramp.elements[1].position = 0.65
        nt.links.new(tex.outputs['Fac'], ramp.inputs['Fac'])
        nt.links.new(ramp.outputs['Color'], p.inputs['Base Color'])
    m.diffuse_color = (*base, 1)
    return m

def srgb(h):
    h = h.lstrip('#')
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)

M = {
    'hueso': mat('MAT_hueso_sucio', srgb('#b9ab8c'), 0.75, noise_dark=srgb('#4a3a26')),
    'baquelita': mat('MAT_radio_baquelita', srgb('#2e1a10'), 0.32, coat=0.4),
    'metal': mat('MAT_radio_metal', srgb('#7a746a'), 0.38, 0.85),
    'tela': mat('MAT_radio_tela_altavoz', srgb('#4b3b2a'), 0.95),
    'dial': mat('MAT_radio_dial', srgb('#d9a04a'), 0.4, emit=srgb('#ffb050'), estr=1.6),
    'valvula': mat('MAT_radio_valvula', srgb('#3a2c22'), 0.08, emit=srgb('#ff6a20'), estr=1.2),
    'cable': mat('MAT_cable_goma', srgb('#141414'), 0.45),
    'cable_rojo': mat('MAT_cable_rojo', srgb('#4a1410'), 0.5),
    'cable_tela': mat('MAT_cable_tela', srgb('#3c3428'), 0.9),
    'sangre': mat('MAT_sangre_oscura', srgb('#3a0606'), 0.18, coat=0.8),
    'carne': mat('MAT_cuenca_carne', srgb('#2a0808'), 0.4, coat=0.5),
    'esclera': mat('MAT_ojo_esclera', srgb('#d6cbb8'), 0.15, coat=1.0),
    'iris': mat('MAT_ojo_iris', srgb('#3b2a1a'), 0.2, coat=1.0),
    'pupila': mat('MAT_ojo_pupila', srgb('#050505'), 0.1, coat=1.0),
    'diente': mat('MAT_dientes', srgb('#cdbf9c'), 0.45),
}

PARTS = []  # (obj, material_key, bones_permitidos)

def new_obj(name, bm):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me)
    col.objects.link(ob)
    return ob

def add(ob, mkey, bones):
    for p in ob.data.polygons:
        p.use_smooth = True
    PARTS.append((ob, mkey, bones))
    return ob

# ------------------------------------------------------------------ geometría base
def catmull(pts, n):
    P = [pts[0] + (pts[0] - pts[1])] + list(pts) + [pts[-1] + (pts[-1] - pts[-2])]
    out = []
    for i in range(1, len(P) - 2):
        p0, p1, p2, p3 = P[i - 1], P[i], P[i + 1], P[i + 2]
        for k in range(n):
            t = k / n
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3))
    out.append(pts[-1].copy())
    return out

def tube(name, pts, radii, sides=12, sub=6, lump=0.0, seed=0, smooth=True):
    pts = [Vector(p) for p in pts]
    path = catmull(pts, sub) if smooth and len(pts) > 2 else [pts[0].lerp(pts[-1], i / (sub * (len(pts) - 1))) for i in range(sub * (len(pts) - 1) + 1)] if len(pts) == 2 else catmull(pts, sub)
    nseg = len(path) - 1
    rr = []
    for i in range(len(path)):
        f = i / nseg * (len(radii) - 1)
        j = min(int(f), len(radii) - 2)
        rr.append(radii[j] + (radii[j + 1] - radii[j]) * (f - j))
    bm = bmesh.new()
    rings = []
    tang = (path[1] - path[0]).normalized()
    nrm = tang.orthogonal().normalized()
    off = Vector((seed * 3.1, seed * 1.7, seed * 0.9))
    for i, c in enumerate(path):
        t = (path[min(i + 1, nseg)] - path[max(i - 1, 0)]).normalized()
        nrm = (nrm - t * nrm.dot(t)).normalized()
        bin_ = t.cross(nrm)
        ring = []
        for s in range(sides):
            a = 2 * math.pi * s / sides
            d = nrm * math.cos(a) + bin_ * math.sin(a)
            r = rr[i]
            if lump:
                r *= 1 + lump * noise.noise((c + d * r) * 9 + off)
            ring.append(bm.verts.new(c + d * r))
        rings.append(ring)
    for i in range(nseg):
        for s in range(sides):
            bm.faces.new((rings[i][s], rings[i][(s + 1) % sides], rings[i + 1][(s + 1) % sides], rings[i + 1][s]))
    for ring, c in ((rings[0], path[0]), (rings[-1], path[-1])):
        cv = bm.verts.new(c)
        for s in range(sides):
            try:
                bm.faces.new((ring[s], ring[(s + 1) % sides], cv))
            except ValueError:
                pass
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return new_obj(name, bm)

def blob(name, center, radius, scale=(1, 1, 1), lump=0.25, seed=0, subdiv=3, rot=(0, 0, 0)):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=radius)
    R = Euler(rot).to_matrix()
    off = Vector((seed * 5.3, seed * 2.1, seed * 7.7))
    for v in bm.verts:
        n = v.co.normalized()
        v.co = v.co * (1 + lump * noise.noise(n * 2.2 + off))
        v.co = Vector((v.co.x * scale[0], v.co.y * scale[1], v.co.z * scale[2]))
        v.co = R @ v.co + Vector(center)
    return new_obj(name, bm)

def box(name, size, center=(0, 0, 0)):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2])) + Vector(center)
    return new_obj(name, bm)

def cyl(name, r, depth, center=(0, 0, 0), segs=16, axis='Z', r2=None):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r, radius2=r if r2 is None else r2, depth=depth)
    rot = {'Z': Matrix.Identity(3), 'Y': Matrix.Rotation(math.radians(90), 3, 'X'), 'X': Matrix.Rotation(math.radians(90), 3, 'Y')}[axis]
    for v in bm.verts:
        v.co = rot @ v.co + Vector(center)
    return new_obj(name, bm)

def bake(ob):
    """Aplica modificadores y transformaciones -> malla con matriz identidad."""
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
    me.transform(ob.matrix_world)
    name = ob.name
    bpy.data.objects.remove(ob, do_unlink=True)
    nob = bpy.data.objects.new(name, me)
    col.objects.link(nob)
    return nob

def knuckles(name, end, direction, r=0.04, n=4, seed=0):
    """Racimo de nudillos (sin mano) al final de una extremidad."""
    d = Vector(direction).normalized()
    side = d.orthogonal().normalized()
    obs = []
    for i in range(n):
        a = 2 * math.pi * i / n + seed
        off = (side * math.cos(a) + d.cross(side) * math.sin(a)) * r * 0.9
        c = Vector(end) + off + d * (r * 0.3 * ((i % 2) - 0.5))
        obs.append(blob('%s_%d' % (name, i), c, r * random.uniform(.85, 1.15), lump=0.3, seed=seed * 10 + i, subdiv=2))
    obs.append(blob(name + '_base', Vector(end) - d * r * 0.6, r * 1.25, lump=0.25, seed=seed + 99, subdiv=2))
    return obs

# ------------------------------------------------------------------ esqueleto (posiciones clave)
V = Vector
B = {}  # nombre -> (cabeza, cola, padre, deforma)
def bone(n, h, t, parent=None, deform=True):
    B[n] = (V(h), V(t), parent, deform)

bone('root', (0, 0, 0), (0, 0.25, 0), None, False)
bone('pelvis', (0, 0.06, 0.98), (0, 0.05, 1.12), 'root')
bone('spine_01', (0, 0.05, 1.12), (0, 0.03, 1.26), 'pelvis')
bone('spine_02', (0, 0.03, 1.26), (0, -0.03, 1.39), 'spine_01')
bone('spine_03', (0, -0.03, 1.39), (0, -0.12, 1.51), 'spine_02')
bone('spine_04', (0, -0.12, 1.51), (0, -0.24, 1.60), 'spine_03')
bone('neck', (0, -0.24, 1.60), (0, -0.34, 1.73), 'spine_04')
bone('head', (0, -0.34, 1.73), (0, -0.40, 1.98), 'neck')
LA = [V((-0.04, -0.22, 1.60)), V((-0.24, -0.19, 1.63)), V((-0.55, -0.26, 1.86)), V((-0.95, -0.36, 1.92)),
      V((-1.26, -0.46, 1.62)), V((-1.39, -0.56, 1.07)), V((-1.41, -0.62, 0.74))]
for i in range(6):
    bone('arm_long_%02d' % (i + 1), LA[i], LA[i + 1], 'spine_04' if i == 0 else 'arm_long_%02d' % i)
SA = [V((0.04, -0.22, 1.59)), V((0.22, -0.19, 1.57)), V((0.33, -0.26, 1.37)), V((0.36, -0.39, 1.21))]
for i in range(3):
    bone('arm_short_L_%02d' % (i + 1), SA[i], SA[i + 1], 'spine_04' if i == 0 else 'arm_short_L_%02d' % i)
LL = [V((0.14, 0.06, 0.99)), V((0.23, -0.13, 0.55)), V((0.22, 0.08, 0.12)), V((0.22, 0.03, 0.045))]
LR = [V((-0.13, 0.06, 0.99)), V((-0.19, -0.21, 0.63)), V((-0.17, 0.13, 0.13)), V((-0.17, 0.09, 0.035))]
for side, P in (('L', LL), ('R', LR)):
    bone('leg_%s_thigh' % side, P[0], P[1], 'pelvis')
    bone('leg_%s_shin' % side, P[1], P[2], 'leg_%s_thigh' % side)
    bone('leg_%s_knuckle' % side, P[2], P[3], 'leg_%s_shin' % side)
# objetivos (no deforman), hijos de root para poder moverlos libremente desde Unity
bone('ik_target_foot_L', LL[2], LL[2] + V((0, 0.1, 0)), 'root', False)
bone('ik_target_foot_R', LR[2], LR[2] + V((0, 0.1, 0)), 'root', False)
bone('ik_pole_knee_L', V((0.25, -0.75, 0.55)), V((0.25, -0.85, 0.55)), 'root', False)
bone('ik_pole_knee_R', V((-0.21, -0.75, 0.63)), V((-0.21, -0.85, 0.63)), 'root', False)
bone('ik_target_arm_long', LA[6], LA[6] + V((0, -0.1, 0)), 'root', False)
bone('ik_pole_arm_long', V((-0.95, -0.36, 2.60)), V((-0.95, -0.36, 2.70)), 'root', False)
bone('ik_target_head', B['head'][1], B['head'][1] + V((0, -0.1, 0)), 'root', False)
bone('ik_target_look', V((0, -1.6, 1.85)), V((0, -1.7, 1.85)), 'root', False)

SPINE = ['pelvis', 'spine_01', 'spine_02', 'spine_03', 'spine_04', 'neck']
ARM = ['arm_long_%02d' % i for i in range(1, 7)]

# ------------------------------------------------------------------ cuerpo
# pelvis deforme
add(blob('pelvis_hueso', (0, 0.07, 0.99), 0.12, (1.45, 0.8, 0.75), lump=0.35, seed=1), 'hueso', ['pelvis'])
add(blob('pelvis_cresta', (0.12, 0.09, 1.05), 0.06, (1.2, 0.7, 1.0), lump=0.4, seed=2), 'hueso', ['pelvis'])

# columna de cables
spine_pts = [V((0, 0.08, 1.00)), V((0, 0.05, 1.12)), V((0, 0.03, 1.26)), V((0, -0.03, 1.39)), V((0, -0.12, 1.51)),
             V((0, -0.24, 1.60)), V((0, -0.33, 1.71)), V((0, -0.32, 1.80))]
sp = catmull(spine_pts, 6)
cmats = ['cable', 'cable', 'cable_rojo', 'cable_tela', 'cable', 'cable_rojo', 'cable']
for c in range(7):
    ph = c * 2 * math.pi / 7
    rad = 0.032 + 0.01 * (c % 2)
    pts = []
    for i, p in enumerate(sp):
        t = i / (len(sp) - 1)
        tg = (sp[min(i + 1, len(sp) - 1)] - sp[max(i - 1, 0)]).normalized()
        n1 = tg.cross(V((1, 0, 0))).normalized(); n2 = tg.cross(n1)
        a = ph + t * 2.6 * math.pi
        pts.append(p + (n1 * math.cos(a) + n2 * math.sin(a)) * rad)
    r = 0.011 + 0.004 * ((c * 7) % 3)
    add(tube('cable_columna_%d' % c, pts, [r, r], sides=8, sub=2), cmats[c], SPINE)
# vértebras/abrazaderas de hueso deformado ensartadas en los cables
for i, t in enumerate([0.1, 0.25, 0.4, 0.55, 0.7, 0.84]):
    p = sp[int(t * (len(sp) - 1))]
    add(blob('vertebra_%d' % i, p + V((0, 0.03, 0)), 0.045 - 0.003 * i, (1.3, 1.0, 0.6), lump=0.45, seed=20 + i, subdiv=2), 'hueso', SPINE)

# costillas rotas y asimétricas
for i, (z, rx, ry, a0, a1, side) in enumerate([
        (1.36, 0.16, 0.13, -80, 160, 1), (1.43, 0.18, 0.14, -100, 200, 1), (1.49, 0.19, 0.15, 20, 250, 1),
        (1.55, 0.17, 0.14, -60, 120, 1), (1.40, 0.15, 0.12, 200, 300, 1)]):
    sc = [p for p in sp if abs(p.z - z) < 0.05][0]
    cen = V((0, sc.y - ry * 0.75, z))
    pts = []
    for k in range(13):
        a = math.radians(a0 + (a1 - a0) * k / 12)
        pts.append(cen + V((rx * math.cos(a) * (1.15 if math.cos(a) < 0 else 0.9), ry * math.sin(a) * 0.95 + 0.0, 0.03 * math.sin(a * 2))))
    add(tube('costilla_%d' % i, pts, [0.014, 0.02, 0.012], sides=8, sub=3, lump=0.3, seed=30 + i), 'hueso', ['spine_02', 'spine_03', 'spine_04'])
add(blob('esternon', (0.02, -0.33, 1.47), 0.05, (0.7, 0.5, 1.6), lump=0.4, seed=40, rot=(0.4, 0, 0.1)), 'hueso', ['spine_03', 'spine_04'])
# cintura escapular
add(tube('clavicula', [V((0.24, -0.19, 1.58)), V((0.1, -0.25, 1.62)), V((-0.08, -0.24, 1.63)), V((-0.26, -0.19, 1.64))],
         [0.03, 0.04, 0.035, 0.05], sides=10, sub=5, lump=0.35, seed=41), 'hueso', ['spine_04', 'arm_long_01', 'arm_short_L_01'])
add(blob('escapula_R', (-0.2, -0.08, 1.56), 0.09, (1.0, 0.4, 1.2), lump=0.4, seed=42, rot=(0, 0.3, 0.2)), 'hueso', ['spine_04', 'arm_long_01'])

# brazo largo arqueado
arm_pts = [LA[1], LA[1].lerp(LA[2], .5), LA[2], LA[2].lerp(LA[3], .5), LA[3], LA[3].lerp(LA[4], .5), LA[4], LA[4].lerp(LA[5], .5), LA[5], LA[6]]
arm_r = [0.055, 0.035, 0.06, 0.03, 0.058, 0.032, 0.055, 0.03, 0.045, 0.035]
add(tube('brazo_largo', arm_pts, arm_r, sides=12, sub=6, lump=0.35, seed=50), 'hueso', ARM)
for i, j in enumerate([2, 3, 4, 5]):
    add(blob('brazo_largo_nudo_%d' % i, LA[j], 0.07 - 0.005 * i, (1, 1, 1), lump=0.45, seed=51 + i, subdiv=2), 'hueso', [ARM[j - 1], ARM[min(j, 5)]])
dirA = (LA[6] - LA[5])
for o in knuckles('brazo_largo_nudillos', LA[6] + dirA.normalized() * 0.02, dirA, r=0.042, n=4, seed=3):
    add(o, 'hueso', ['arm_long_06'])
# cables enrollados al brazo
ap = catmull(arm_pts[:7], 5)
for c in range(2):
    pts = []
    for i, p in enumerate(ap):
        tg = (ap[min(i + 1, len(ap) - 1)] - ap[max(i - 1, 0)]).normalized()
        n1 = tg.orthogonal().normalized(); n2 = tg.cross(n1)
        a = c * math.pi + i * 0.45
        pts.append(p + (n1 * math.cos(a) + n2 * math.sin(a)) * 0.07)
    add(tube('cable_brazo_%d' % c, pts, [0.009, 0.009], sides=6, sub=1), 'cable' if c == 0 else 'cable_rojo', ARM)

# brazo corto atrofiado
add(tube('brazo_corto', [SA[1], SA[1].lerp(SA[2], .5), SA[2], SA[3]], [0.04, 0.03, 0.05, 0.035], sides=10, sub=5, lump=0.4, seed=60),
    'hueso', ['arm_short_L_01', 'arm_short_L_02', 'arm_short_L_03'])
dS = SA[3] - SA[2]
for o in knuckles('brazo_corto_nudillos', SA[3] + dS.normalized() * 0.015, dS, r=0.03, n=3, seed=4):
    add(o, 'hueso', ['arm_short_L_03'])

# piernas: izquierda grande, derecha pequeña; terminan en nudillos (sin pies)
for side, P, rs, seed in (('L', LL, [0.11, 0.075, 0.1, 0.06, 0.07, 0.05], 70), ('R', LR, [0.06, 0.04, 0.055, 0.035, 0.04, 0.03], 80)):
    pts = [P[0], P[0].lerp(P[1], .5), P[1], P[1].lerp(P[2], .5), P[2], P[3]]
    bones = ['leg_%s_thigh' % side, 'leg_%s_shin' % side, 'leg_%s_knuckle' % side, 'pelvis']
    add(tube('pierna_%s' % side, pts, rs, sides=12, sub=6, lump=0.4 if side == 'L' else 0.3, seed=seed), 'hueso', bones)
    add(blob('rodilla_%s' % side, P[1] + V((0, -0.02, 0)), rs[2] * 1.15, lump=0.5, seed=seed + 1, subdiv=2), 'hueso', bones[:2])
    dL = P[3] - P[2]
    for o in knuckles('pie_nudillos_%s' % side, P[3], dL, r=0.05 if side == 'L' else 0.035, n=4, seed=seed % 7):
        add(o, 'hueso', ['leg_%s_knuckle' % side])
# tumor óseo en el muslo grande
add(blob('muslo_L_bulto', LL[0].lerp(LL[1], .4) + V((0.07, -0.02, 0)), 0.07, (1, 0.8, 1.3), lump=0.5, seed=77), 'hueso', ['leg_L_thigh'])

# ------------------------------------------------------------------ cabeza v2: radio de válvulas ROTA
M.update({
    'baquelita_q': mat('MAT_radio_baquelita_quemada', srgb('#2e1a10'), 0.45, coat=0.25, noise_dark=srgb('#070504')),
    'metal_ox': mat('MAT_radio_metal_oxidado', srgb('#7a746a'), 0.55, 0.6, noise_dark=srgb('#6a2a0e')),
    'quemado': mat('MAT_quemado_hollin', srgb('#0a0706'), 0.95),
    'cobre': mat('MAT_cobre_pelado', srgb('#b4643a'), 0.3, 1.0),
    'cristal': mat('MAT_cristal_roto', srgb('#9aa4a2'), 0.04, coat=1.0),
    'cristal_sucio': mat('MAT_cristal_ahumado', srgb('#1c1816'), 0.1, coat=1.0),
    'dial_roto': mat('MAT_radio_dial_roto', srgb('#8a6030'), 0.5, emit=srgb('#ff9040'), estr=0.35),
})
HM = Matrix.Translation(V((0, -0.43, 1.94))) @ Euler((math.radians(8), math.radians(-9), math.radians(4))).to_matrix().to_4x4()
HW, HD, HH = 0.42, 0.28, 0.32  # ancho (x), fondo (y), alto (z)
FRONT = -HD / 2
HEADB = ['head']
rnd = random.Random(2024)

def head_part(ob, mkey, bones=HEADB):
    ob.matrix_world = HM @ ob.matrix_world
    return add(bake(ob), mkey, bones)

def with_mat(ob, key):
    ob.data.materials.clear(); ob.data.materials.append(M[key]); return ob

def zigzag(p0, p1, n, amp, axis_a, axis_b=None):
    """Polilínea de grieta entre p0 y p1 con quiebros aleatorios en el plano de la superficie."""
    p0, p1 = V(p0), V(p1)
    pts = [p0]
    for i in range(1, n):
        q = p0.lerp(p1, i / n)
        q += V(axis_a) * rnd.uniform(-amp, amp)
        if axis_b:
            q += V(axis_b) * rnd.uniform(-amp, amp) * 0.5
        pts.append(q)
    return pts + [p1]

# trayectoria de la sonrisa (es también la rotura principal del frontal)
smile = []
for k in range(15):
    t = -1 + 2 * k / 14
    smile.append(V((-0.035 + t * 0.15 + rnd.uniform(-0.006, 0.006), FRONT, -0.1 - 0.045 * (1 - t * t) + 0.02 * t + rnd.uniform(-0.008, 0.008))))

cab = with_mat(box('radio_caja', (HW, HD, HH)), 'baquelita_q')
bv = cab.modifiers.new('bevel', 'BEVEL'); bv.width = 0.02; bv.segments = 3; bv.limit_method = 'NONE'
cab.matrix_world = HM
cab = bake(cab)
cutters = []
def cut(ob, key):
    '''Aplica cada corte por separado y descarta el que deje la malla rota.'''
    global cab
    with_mat(ob, key)
    ob.matrix_world = HM @ ob.matrix_world
    bpy.context.view_layer.update()
    n0 = len(cab.data.vertices)
    for solver in ('EXACT', 'FLOAT'):
        m = cab.modifiers.new('cut', 'BOOLEAN'); m.object = ob; m.operation = 'DIFFERENCE'
        m.solver = solver
        try:
            m.material_mode = 'TRANSFER'
        except Exception:
            pass
        dg = bpy.context.evaluated_depsgraph_get()
        ev = cab.evaluated_get(dg)
        me = bpy.data.meshes.new_from_object(ev)
        ok = len(me.vertices) >= n0 * 0.8 and len(me.polygons) > 50
        cab.modifiers.remove(m)
        if ok:
            old = cab.data; cab.data = me; bpy.data.meshes.remove(old)
            print('CORTE OK', ob.name, solver, n0, '->', len(me.vertices))
            break
        bpy.data.meshes.remove(me)
        print('CORTE FALLA', ob.name, solver)
    cutters.append(ob)
SOCK = V((-0.095, FRONT, 0.045))
cut(blob('cuenca_cortador', SOCK, 0.085, (1.0, 1.0, 0.9), lump=0.25, seed=90, subdiv=3), 'carne')
# esquina superior derecha arrancada (facetada y dentada)
cut(blob('esquina_cortador', (0.215, -0.01, 0.17), 0.12, (1.0, 1.7, 1.0), lump=0.75, seed=7, subdiv=1), 'quemado')
# boca = rotura dentada de la carcasa
cut(tube('boca_cortador', smile, [0.014, 0.03, 0.036, 0.03, 0.016], sides=8, sub=2, lump=0.65, seed=96), 'carne')
# hueco hundido del altavoz
cut(box('altavoz_hueco', (0.15, 0.09, 0.15), (0.1, FRONT, 0.045)), 'quemado')
# grietas
CRACKS = [
    (zigzag((0.13, FRONT, 0.14), (0.03, FRONT, 0.14), 6, 0.012, (0, 0, 1)), 0.004),        # de la esquina hacia la izquierda
    (zigzag((0.2, FRONT, 0.08), (0.19, FRONT, -0.06), 6, 0.012, (1, 0, 0)), 0.0045),       # bajando por el borde derecho
    (zigzag(smile[0], (-0.2, FRONT, 0.0), 5, 0.012, (0, 0, 1)), 0.004),                    # comisura izquierda
    (zigzag(smile[-1], (0.2, FRONT, -0.14), 4, 0.01, (0, 0, 1)), 0.004),                   # comisura derecha
    (zigzag(smile[7], (0.0, FRONT, 0.06), 5, 0.014, (1, 0, 0)), 0.0035),                   # de la boca hacia la cuenca
    (zigzag((HW / 2, 0.0, 0.08), (HW / 2, 0.1, -0.15), 6, 0.015, (0, 1, 0)), 0.005),       # costado derecho
    (zigzag((0.1, 0.06, HH / 2), (-0.12, 0.1, HH / 2), 6, 0.015, (0, 1, 0)), 0.004),       # tapa
]
for i, (pts, r) in enumerate(CRACKS):
    cut(tube('grieta_%d' % i, pts, [r * 1.7, r * 2.4, r * 1.0], sides=4, sub=2, lump=0.3, seed=200 + i), 'quemado')
cut(cyl('mando_falta', 0.02, 0.03, (-0.17, FRONT, -0.1), axis='Y'), 'quemado')
add(cab, None, HEADB)
for p in cab.data.polygons:
    p.use_smooth = False
for c in cutters:
    bpy.data.objects.remove(c, do_unlink=True)

# cuenca y ojo
head_part(blob('cuenca_interior', SOCK + V((0, 0.012, 0)), 0.078, (1, 1, 0.9), lump=0.2, seed=91), 'carne')
head_part(tube('cuenca_borde', [SOCK + V((0.084 * math.cos(a), -0.002, 0.075 * math.sin(a))) for a in [2 * math.pi * k / 16 for k in range(17)]],
               [0.012, 0.016, 0.01], sides=6, sub=2, lump=0.6, seed=92), 'sangre')
EYE = SOCK + V((0.005, -0.012, 0))
head_part(blob('ojo_globo', EYE, 0.058, lump=0.0, subdiv=3), 'esclera')
head_part(blob('ojo_iris', EYE + V((0.012, -0.05, -0.008)), 0.024, (1, 0.35, 1), lump=0.0, subdiv=3), 'iris')
head_part(blob('ojo_pupila', EYE + V((0.012, -0.057, -0.008)), 0.008, (1, 0.3, 1), lump=0.0, subdiv=2), 'pupila')
for k in range(7):
    a = rnd.uniform(0, 2 * math.pi)
    p0 = EYE + V((0.058 * math.cos(a), -0.02, 0.058 * math.sin(a))) * 0.95
    p1 = EYE + V((0.03 * math.cos(a + .3), -0.05, 0.03 * math.sin(a + .3)))
    head_part(tube('ojo_vena_%d' % k, [p0, p1], [0.0025, 0.0012], sides=4, sub=3, smooth=False), 'sangre')

# interior de la esquina arrancada: chasis chamuscado y una placa doblada
head_part(blob('esquina_interior', (0.16, 0.0, 0.11), 0.05, (1.2, 1.6, 0.6), lump=0.6, seed=8, subdiv=2), 'quemado')
head_part(box('chasis_placa', (0.1, 0.004, 0.06), (0.15, 0.03, 0.12)), 'metal_ox')
head_part(tube('chasis_placa_doblada', [V((0.12, -0.02, 0.13)), V((0.17, -0.05, 0.17)), V((0.2, -0.04, 0.22))], [0.004, 0.003, 0.002], sides=4, sub=3), 'metal_ox')

# altavoz: marco torcido, tela rasgada al fondo y lamas hundidas/dobladas
head_part(tube('altavoz_marco', [V((0.025, FRONT - 0.004, 0.12)), V((0.175, FRONT - 0.004, 0.12)), V((0.175, FRONT - 0.006, -0.03)),
                                 V((0.025, FRONT + 0.004, -0.03)), V((0.028, FRONT - 0.002, 0.118))], [0.006, 0.006], sides=4, sub=1, smooth=False), 'metal_ox')
head_part(blob('altavoz_tela', (0.1, FRONT + 0.042, 0.045), 0.075, (1, 0.05, 1), lump=0.5, seed=300, subdiv=2), 'tela')
head_part(blob('altavoz_agujero', (0.12, FRONT + 0.04, 0.07), 0.03, (1, 0.12, 1), lump=0.6, seed=301, subdiv=2), 'quemado')
dent = lambda x, z: 0.034 * math.exp(-((x - 0.12) ** 2 + (z - 0.07) ** 2) / 0.0035)
for k in range(7):
    z = 0.045 - 0.063 + k * 0.021
    if k in (4, 5):  # lamas partidas: una mitad hundida, la otra doblada hacia fuera
        pts_a = [V((0.025 + 0.012 * i, FRONT - 0.016 + dent(0.025 + 0.012 * i, z), z)) for i in range(7)]
        tip = pts_a[-1]
        pts_a += [tip + V((0.01, -0.01, -0.004)), tip + V((0.02, -0.035 - 0.01 * k, -0.02 + 0.01 * (k - 4)))]
        head_part(tube('altavoz_lama_%d_a' % k, pts_a, [0.004, 0.004], sides=4, sub=2), 'metal_ox')
        pts_b = [V((0.175, FRONT - 0.016, z)), V((0.16, FRONT - 0.012 + dent(0.16, z), z)), V((0.15, FRONT + 0.02, z - 0.012))]
        head_part(tube('altavoz_lama_%d_b' % k, pts_b, [0.004, 0.004], sides=4, sub=3), 'metal_ox')
    else:
        pts = [V((0.025 + 0.0125 * i, FRONT - 0.016 + dent(0.025 + 0.0125 * i, z) + rnd.uniform(-0.002, 0.002), z + 0.003 * math.sin(i))) for i in range(13)]
        head_part(tube('altavoz_lama_%d' % k, pts, [0.004, 0.004], sides=4, sub=2), 'metal_ox')

# dial con el cristal roto
head_part(box('dial_ventana', (0.12, 0.01, 0.035), (0.1, FRONT - 0.002, -0.085)), 'dial_roto')
head_part(box('dial_aguja', (0.003, 0.004, 0.03), (0.125, FRONT - 0.009, -0.085)), 'sangre')
IMP = V((0.07, FRONT - 0.012, -0.08))
for k in range(9):  # fisuras radiales del cristal
    a = 2 * math.pi * k / 9 + rnd.uniform(-.2, .2)
    L = rnd.uniform(0.02, 0.06)
    e = IMP + V((math.cos(a) * L, 0, math.sin(a) * L * 0.4))
    head_part(tube('dial_fisura_%d' % k, [IMP, IMP.lerp(e, .5) + V((0, 0, rnd.uniform(-.003, .003))), e], [0.0012, 0.0008], sides=3, sub=2), 'quemado')
for k in range(7):  # trozos de cristal que quedan clavados / salidos
    sh = box('dial_esquirla_%d' % k, (rnd.uniform(.012, .03), 0.0025, rnd.uniform(.008, .02)), (0, 0, 0))
    sh.matrix_world = Matrix.Translation(IMP + V((rnd.uniform(-0.05, 0.05), -0.004 - rnd.uniform(0, 0.012), rnd.uniform(-0.014, 0.014)))) @ \
        Euler((rnd.uniform(-.6, .6), rnd.uniform(-.8, .8), rnd.uniform(-.5, .5))).to_matrix().to_4x4()
    head_part(sh, 'cristal')
head_part(box('dial_marco_bajo', (0.124, 0.006, 0.006), (0.1, FRONT - 0.006, -0.104)), 'metal_ox')

# mandos: uno falta (muñón de eje), otro cuelga de un cable
head_part(cyl('mando_eje_roto', 0.004, 0.02, (-0.17, FRONT + 0.004, -0.1), axis='Y', r2=0.003), 'metal_ox')
KN = V((0.185, FRONT - 0.004, -0.1))
hang = [KN, KN + V((0.006, -0.02, -0.03)), KN + V((0.012, -0.03, -0.08)), KN + V((0.02, -0.03, -0.12))]
head_part(tube('mando_cable', hang, [0.003, 0.003], sides=5, sub=4), 'cable_rojo')
kn = cyl('mando_colgante', 0.022, 0.025, (0, 0, 0), axis='Y')
kn.matrix_world = Matrix.Translation(hang[-1] + V((0.004, 0, -0.018))) @ Euler((math.radians(70), math.radians(25), 0)).to_matrix().to_4x4()
head_part(kn, 'metal_ox')
head_part(cyl('mando_hueco_der', 0.01, 0.006, (0.185, FRONT - 0.001, -0.1), axis='Y'), 'quemado')

# sonrisa que sale de la rotura: carne al fondo, dientes clavados en los bordes, sangre en la fractura
head_part(tube('boca_fondo', [p + V((0, 0.03, 0)) for p in smile], [0.012, 0.026, 0.03, 0.026, 0.012], sides=10, sub=3, lump=0.3, seed=97), 'carne')
for k in range(1, 14):
    p = smile[k]
    up = 1 if k % 2 else -1
    h = 0.016 + 0.012 * rnd.random()
    th = box('diente_%d' % k, (0.011, 0.012, h), (0, 0, 0))
    th.matrix_world = Matrix.Translation(p + V((0, 0.006, up * (0.012 + 0.004 * rnd.random())))) @ Euler((0, rnd.uniform(-.35, .35), 0)).to_matrix().to_4x4()
    head_part(th, 'diente')
head_part(tube('boca_labio_sangre', [p + V((0, -0.004, 0.0)) for p in smile], [0.004, 0.008, 0.009, 0.008, 0.004], sides=8, sub=3, lump=0.7, seed=95), 'sangre')
for k, (x, ln) in enumerate([(-0.17, 0.08), (-0.11, 0.05), (-0.02, 0.12), (0.06, 0.06), (0.1, 0.1), (-0.06, 0.04), (0.02, 0.07)]):
    top = V((x, FRONT - 0.006, -0.12 - 0.02 * (k % 2)))
    head_part(tube('goteo_%d' % k, [top, top + V((0, -0.002, -ln * .5)), top + V((0, 0, -ln))], [0.007, 0.005, 0.008], sides=6, sub=3), 'sangre')
    head_part(blob('gota_%d' % k, top + V((0, -0.002, -ln - 0.004)), 0.01, (1, 1, 1.3), lump=0.1, subdiv=2), 'sangre')
for i, (pts, r) in enumerate(CRACKS[2:5]):  # sangre que se cuela por las grietas que salen de la boca
    head_part(tube('grieta_sangre_%d' % i, [p + V((0, -0.002, 0)) for p in pts[:3]], [0.004, 0.002], sides=4, sub=2), 'sangre')
head_part(tube('lagrima', [SOCK + V((0.02, -0.01, -0.075)), SOCK + V((0.025, -0.012, -0.11)), SOCK + V((0.02, -0.01, -0.14))],
               [0.007, 0.006, 0.009], sides=6, sub=3), 'sangre')

# válvulas: tres enteras, una reventada junto a la esquina rota
for k, (x, y, tilt) in enumerate([(-0.15, 0.04, -0.2), (-0.08, -0.03, 0.05), (-0.01, 0.05, 0.15)]):
    h = 0.08 + 0.03 * (k % 2)
    R = Matrix.Rotation(tilt, 4, 'Y') @ Matrix.Rotation(-tilt * 0.6, 4, 'X')
    base = V((x, y, HH / 2))
    for nm, ob, mk in (('valvula_%d' % k, cyl('v', 0.022, h, (0, 0, h / 2), 14), 'valvula'),
                       ('valvula_punta_%d' % k, blob('vp', (0, 0, h), 0.022, (1, 1, 1.2), 0, subdiv=2), 'valvula'),
                       ('valvula_zocalo_%d' % k, cyl('vz', 0.028, 0.02, (0, 0, 0.008), 14), 'metal_ox')):
        ob.name = nm
        ob.matrix_world = Matrix.Translation(base) @ R
        head_part(ob, mk)
VB = V((0.06, -0.035, HH / 2))
RB = Matrix.Translation(VB) @ Matrix.Rotation(0.35, 4, 'Y')
for nm, ob, mk in (('valvula_rota_zocalo', cyl('vz', 0.028, 0.02, (0, 0, 0.008), 14), 'metal_ox'),
                   ('valvula_rota_base', cyl('vb', 0.022, 0.03, (0, 0, 0.03), 14), 'cristal_sucio')):
    ob.name = nm; ob.matrix_world = RB; head_part(ob, mk)
for k in range(6):  # esquirlas de cristal en el borde reventado
    a = 2 * math.pi * k / 6 + rnd.uniform(-.3, .3)
    hgt = rnd.uniform(0.015, 0.045)
    sp = cyl('esq', 0.006, hgt, (0, 0, hgt / 2), 4, r2=0.0005)
    sp.name = 'valvula_rota_esquirla_%d' % k
    sp.matrix_world = RB @ Matrix.Translation(V((0.02 * math.cos(a), 0.02 * math.sin(a), 0.045))) @ Euler((0.5 * math.sin(a), -0.5 * math.cos(a), 0)).to_matrix().to_4x4()
    head_part(sp, 'cristal_sucio')
fil = [RB @ V((0, 0, 0.03)), RB @ V((0.004, 0.002, 0.05)), RB @ V((-0.006, 0.003, 0.065)), RB @ V((0.01, -0.004, 0.08)), RB @ V((0.004, 0.006, 0.09))]
head_part(tube('valvula_rota_filamento', fil, [0.0015, 0.001], sides=4, sub=3), 'cobre')
head_part(blob('valvula_rota_hollin', VB + V((0, 0, 0.002)), 0.07, (1.2, 1.0, 0.06), lump=0.5, seed=400, subdiv=2), 'quemado')
# manchas de quemado y hollín sobre la carcasa
for k, (c, sc) in enumerate([((-0.17, FRONT - 0.001, -0.1), (0.6, 0.04, 0.6)), ((0.05, 0.08, HH / 2 + 0.001), (1.2, 0.9, 0.04))]):
    head_part(blob('quemadura_%d' % k, c, 0.06, sc, lump=0.6, seed=410 + k, subdiv=2), 'quemado')

# cables pelados saliendo de las grietas
def cable_pelado(name, pts, col_key, r=0.006, seed=0):
    head_part(tube(name, pts, [r, r], sides=6, sub=4), col_key)
    tip = pts[-1]; d = (pts[-1] - pts[-2]).normalized()
    side = d.orthogonal().normalized()
    for s in range(3):  # hilos de cobre abiertos
        off = (side * math.cos(s * 2.1 + seed) + d.cross(side) * math.sin(s * 2.1 + seed)) * 0.012
        head_part(tube('%s_hilo_%d' % (name, s), [tip, tip + d * 0.012 + off * 0.5, tip + d * 0.025 + off], [0.0013, 0.0008], sides=3, sub=2), 'cobre')
cable_pelado('cable_pelado_0', [V((0.14, 0.0, 0.1)), V((0.18, -0.03, 0.16)), V((0.22, -0.05, 0.2)), V((0.27, -0.04, 0.22))], 'cable_rojo', seed=0)
cable_pelado('cable_pelado_1', [V((0.16, 0.03, 0.09)), V((0.22, 0.0, 0.13)), V((0.28, -0.02, 0.11)), V((0.31, -0.05, 0.06))], 'cable', seed=1)
cable_pelado('cable_pelado_2', [V((0.12, -0.02, 0.12)), V((0.13, -0.08, 0.17)), V((0.1, -0.13, 0.2)), V((0.08, -0.16, 0.17))], 'cable_tela', seed=2)
cable_pelado('cable_pelado_3', [V((HW / 2 - 0.02, 0.06, -0.05)), V((HW / 2 + 0.03, 0.07, -0.08)), V((HW / 2 + 0.05, 0.05, -0.14))], 'cable', r=0.005, seed=3)
cable_pelado('cable_pelado_4', [V((0.12, FRONT + 0.03, 0.07)), V((0.12, FRONT - 0.02, 0.06)), V((0.15, FRONT - 0.05, 0.03))], 'cable_rojo', r=0.004, seed=4)
cable_pelado('cable_pelado_5', [smile[3] + V((0, 0.02, 0)), smile[3] + V((-0.01, -0.03, -0.02)), smile[3] + V((-0.03, -0.05, -0.06))], 'cable', r=0.004, seed=5)

# antena doblada con varios quiebros y la punta partida
head_part(tube('antena', [V((-0.17, 0.09, HH / 2 - 0.02)), V((-0.18, 0.1, 0.25)), V((-0.19, 0.11, 0.29)), V((-0.12, 0.13, 0.27)),
                          V((-0.06, 0.15, 0.3)), V((-0.03, 0.2, 0.24))], [0.007, 0.005, 0.004, 0.003], sides=6, sub=3), 'metal_ox')
head_part(cyl('antena_base', 0.014, 0.02, (-0.17, 0.09, HH / 2 + 0.002)), 'metal_ox')

# cables que salen de la radio y cuelgan sobre el pecho
for k in range(3):
    a = V((-0.1 + 0.1 * k, 0.05, -HH / 2 + 0.01))
    pts_l = [a, a + V((0.02, -0.08, -0.18 - 0.05 * k)), a + V((0.05 * (k - 1), -0.05, -0.32 - 0.04 * k)), a + V((0.03 * (k - 1), 0.12, -0.36))]
    ob = tube('cable_colgante_%d' % k, [HM @ p for p in pts_l], [0.01, 0.01], sides=6, sub=4)
    add(ob, ['cable', 'cable_tela', 'cable_rojo'][k], ['head', 'neck', 'spine_04'])

# ------------------------------------------------------------------ escala: MISMA que la v1 (rig idéntico)
ZMAX, ZMIN = 2.3277199268341064, -0.027745410799980164
SC = 2.10 / (ZMAX - ZMIN)
XF = Matrix.Scale(SC, 4) @ Matrix.Translation(V((0, 0, -ZMIN)))
print('ESCALA', SC)
for o, _, _ in PARTS:
    o.data.transform(XF)
for n in list(B):
    h, t, p, d = B[n]; B[n] = (XF @ h, XF @ t, p, d) if n != 'root' else (h, t, p, d)

# ------------------------------------------------------------------ armadura
arm_data = bpy.data.armatures.new('Oyente_Rig')
arm = bpy.data.objects.new('Oyente_Rig', arm_data)
col.objects.link(arm)
bpy.context.view_layer.objects.active = arm
arm.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
eb = arm_data.edit_bones
for n, (h, t, par, dfm) in B.items():
    b = eb.new(n); b.head = h; b.tail = t; b.use_deform = dfm; b.roll = 0
for n, (h, t, par, dfm) in B.items():
    if par:
        eb[n].parent = eb[par]
        eb[n].use_connect = (eb[par].tail - eb[n].head).length < 1e-4 and dfm
bpy.ops.object.mode_set(mode='OBJECT')
arm_data.display_type = 'STICK'

pb = arm.pose.bones
def ik(bn, target, chain, pole=None, pole_angle=0.0, use_tail=True):
    c = pb[bn].constraints.new('IK')
    c.name = 'IK_' + target
    c.target = arm; c.subtarget = target; c.chain_count = chain; c.use_tail = use_tail
    if pole:
        c.pole_target = arm; c.pole_subtarget = pole; c.pole_angle = pole_angle
    return c
IKS = [ik('leg_L_shin', 'ik_target_foot_L', 2, 'ik_pole_knee_L'),
       ik('leg_R_shin', 'ik_target_foot_R', 2, 'ik_pole_knee_R'),
       ik('arm_long_06', 'ik_target_arm_long', 5, 'ik_pole_arm_long'),
       ik('head', 'ik_target_head', 3)]
look = pb['head'].constraints.new('DAMPED_TRACK'); look.target = arm; look.subtarget = 'ik_target_look'
look.track_axis = 'TRACK_NEGATIVE_Z'; look.influence = 0.0; look.name = 'LOOK_ik_target_look'

# ajustar pole_angle para que la pose de reposo no gire
def chain_err():
    bpy.context.view_layer.update()
    e = 0
    for n in B:
        e += (arm.matrix_world @ pb[n].tail - (B[n][1])).length
    return e
for c in IKS[:3]:
    best = None
    for ang in range(-180, 180, 5):
        c.pole_angle = math.radians(ang)
        e = chain_err()
        if best is None or e < best[0]:
            best = (e, ang)
    c.pole_angle = math.radians(best[1])
print('ERROR_REPOSO', chain_err())

# ------------------------------------------------------------------ pesos y unión
def seg_dist(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-9)))
    return (p - (a + ab * t)).length

objs = []
for ob, mk, bones in PARTS:
    if mk is not None:
        ob.data.materials.clear(); ob.data.materials.append(M[mk])
    groups = {bn: ob.vertex_groups.new(name=bn) for bn in bones}
    for v in ob.data.vertices:
        p = ob.matrix_world @ v.co
        ds = sorted(((seg_dist(p, B[bn][0], B[bn][1]), bn) for bn in bones))[:2]
        if len(ds) == 1 or ds[0][0] < 1e-6:
            groups[ds[0][1]].add([v.index], 1.0, 'REPLACE'); continue
        w = [1 / (d ** 4 + 1e-12) for d, _ in ds]
        s = sum(w)
        for (d, bn), wi in zip(ds, w):
            if wi / s > 0.02:
                groups[bn].add([v.index], wi / s, 'REPLACE')
    objs.append(ob)

with bpy.context.temp_override(active_object=objs[0], selected_editable_objects=objs, selected_objects=objs):
    bpy.ops.object.join()
body = objs[0]
body.name = 'Oyente_Mesh'; body.data.name = 'Oyente_Mesh'
body.parent = arm
mod = body.modifiers.new('Armature', 'ARMATURE'); mod.object = arm
bb = [body.matrix_world @ V(c) for c in body.bound_box]
print('ALTURA', max(v.z for v in bb) - min(v.z for v in bb), 'MINZ', min(v.z for v in bb), 'TRIS', sum(len(p.vertices) - 2 for p in body.data.polygons))

txt = bpy.data.texts.new('LEEME_rig')
txt.write("""El Oyente - rig para movimiento procedural (sin clips).
Columna: pelvis > spine_01..04 > neck > head (flexible, para agacharse: rotar spine_* repartiendo el ángulo).
Cabeza: IK 'ik_target_head' (cadena spine_04-neck-head) + Damped Track a 'ik_target_look' (influencia 0 por defecto) para asomarse.
Brazo largo: arm_long_01 (clavícula) + arm_long_02..06, IK 5 huesos a 'ik_target_arm_long', polo 'ik_pole_arm_long' (agarrarse a esquinas).
Piernas: leg_L/R_thigh > _shin > _knuckle (muñón sin pie). IK 2 huesos a ik_target_foot_L/R, polos ik_pole_knee_L/R.
En Unity: los IK de Blender NO se exportan. Usar Animation Rigging (TwoBoneIK / ChainIK) con los huesos ik_* como objetivos;
colocar ik_target_foot_* con Physics.Raycast hacia abajo desde la cadera.
Pierna izquierda más grande y larga que la derecha. Brazo izquierdo corto atrofiado (arm_short_L_*). Sin pies ni manos: nudillos.""")

# ------------------------------------------------------------------ guardar + FBX
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, 'oyente_v2.blend'))
for o in bpy.data.objects:
    o.select_set(o in (arm, body))
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'oyente_v2.fbx'), use_selection=True,
                         object_types={'ARMATURE', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', bake_space_transform=True, use_mesh_modifiers=False,
                         add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',
                         use_armature_deform_only=False, bake_anim=False, mesh_smooth_type='FACE')

# ------------------------------------------------------------------ render EEVEE
arm.hide_render = True
fm = bpy.data.meshes.new('suelo'); bmf = bmesh.new(); bmesh.ops.create_grid(bmf, x_segments=1, y_segments=1, size=12); bmf.to_mesh(fm); bmf.free()
floor = bpy.data.objects.new('suelo_render', fm); col.objects.link(floor)
floor.data.materials.append(mat('MAT_suelo_render', srgb('#060505'), 0.85))
world = bpy.data.worlds.new('mundo'); scene.world = world; world.use_nodes = True
world.node_tree.nodes['Background'].inputs['Color'].default_value = (0.004, 0.004, 0.005, 1)
world.node_tree.nodes['Background'].inputs['Strength'].default_value = 1.0
def light(name, kind, loc, energy, color, size=1.0, target=V((-0.5, -0.3, 1.2))):
    ld = bpy.data.lights.new(name, kind); ld.energy = energy; ld.color = color
    if kind == 'AREA':
        ld.size = size
    lo = bpy.data.objects.new(name, ld); col.objects.link(lo); lo.location = loc
    lo.rotation_euler = (target - V(loc)).to_track_quat('-Z', 'Y').to_euler()
    return lo
light('clave', 'AREA', (-2.5, -3.5, 3.5), 900, (1.0, 0.82, 0.62), 2.0)
light('contra_roja', 'AREA', (1.2, 3.0, 3.2), 700, (0.9, 0.12, 0.08), 1.5, V((-0.3, -0.3, 1.6)))
light('relleno_frio', 'AREA', (3.5, -2.5, 1.2), 160, (0.5, 0.6, 1.0), 3.0)
light('radio_glow', 'POINT', (0.0, -0.9, 1.9), 25, (1.0, 0.45, 0.15))

for eng in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT'):
    try:
        scene.render.engine = eng; break
    except TypeError:
        pass
print('ENGINE', scene.render.engine)
scene.render.resolution_x = scene.render.resolution_y = 1280
scene.render.resolution_percentage = 100
try:
    scene.eevee.taa_render_samples = 64
except Exception:
    pass
scene.view_settings.view_transform = 'AgX'
try:
    scene.view_settings.look = 'AgX - Punchy'
except Exception:
    pass
cam_d = bpy.data.cameras.new('cam'); cam_d.lens = 70
cam = bpy.data.objects.new('cam', cam_d); col.objects.link(cam); scene.camera = cam
CEN = V((-0.58, -0.25, 1.04))
HC = XF @ (HM @ V((0.03, 0.0, 0.03)))
for fname, dirv, lens, cen, dist in (('oyente_v2_frente.png', V((0, -1, 0.08)), 70, CEN, 7.4),
                                     ('oyente_v2_perfil.png', V((1, 0, 0.08)), 70, CEN, 7.4),
                                     ('oyente_v2_34.png', V((0.75, -0.9, 0.12)), 70, CEN, 7.4),
                                     ('oyente_v2_cabeza.png', V((0.38, -1, 0.15)), 70, HC, 1.45)):
    CEN = cen
    if fname == 'oyente_v2_cabeza.png':
        light('clave_cabeza', 'AREA', tuple(HC + V((-0.8, -1.2, 0.6))), 60, (1.0, 0.85, 0.7), 0.8, HC)
    cam_d.lens = lens
    cam.location = CEN + dirv.normalized() * dist
    cam.rotation_euler = (CEN - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = os.path.join(OUT, fname)
    bpy.ops.render.render(write_still=True)
    print('RENDER', fname)
# guardar también la escena de render (con luces y cámara) en el .blend
arm.hide_render = False
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, 'oyente_v2.blend'))
print('FIN')