# El Oyente v3 (04-12-2026): el modelo de Meshy limpio + la cabeza de radio rota de oyente_v2 + cables y costillas
# con geometría real, con el MISMO rig de 31 huesos y texturas PBR horneadas (base, normal, rugosidad/máscara HDRP).
#   blender -b --factory-startup --python oyente_v3.py [-- --solo-montaje]
# Salida en Arte/nuevo/oyente_v3/: oyente_v3.blend, oyente_v3.fbx, *_base/_normal/_mask.png y renders.
import bpy, bmesh, os, sys, math, random
import numpy as np
from mathutils import Vector as V, Matrix, noise

ROOT = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo'
OUT = os.path.join(ROOT, 'oyente_v3_wip')
os.makedirs(OUT, exist_ok=True)
SOLO_MONTAJE = '--solo-montaje' in sys.argv
random.seed(83)

# ------------------------------------------------------------------ 1 · cuerpo de Meshy con su rig
bpy.ops.wm.open_mainfile(filepath=os.path.join(ROOT, 'oyente_meshy', 'oyente_meshy.blend'))
sc = bpy.context.scene
col = sc.collection
arm = next(o for o in sc.objects if o.type == 'ARMATURE')
body = next(o for o in sc.objects if o.type == 'MESH')
body.name = 'oyente_v3'

def vg_weights(ob, name):
    g = ob.vertex_groups.get(name)
    w = np.zeros(len(ob.data.vertices))
    if g is None: return w
    gi = g.index
    for v in ob.data.vertices:
        for e in v.groups:
            if e.group == gi: w[v.index] = e.weight
    return w

# limpieza: vértices duplicados, islas sueltas pequeñas, normales
bm = bmesh.new(); bm.from_mesh(body.data)
n0 = len(bm.verts)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0006)
seen = set(); small = []
for v in bm.verts:
    if v in seen: continue
    isl = []; stack = [v]; seen.add(v)
    while stack:
        a = stack.pop(); isl.append(a)
        for e in a.link_edges:
            b = e.other_vert(a)
            if b not in seen: seen.add(b); stack.append(b)
    if len(isl) < 30: small.extend(isl)
bmesh.ops.delete(bm, geom=small, context='VERTS')
bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=0.0005)
nh = len(bm.faces)
bmesh.ops.holes_fill(bm, edges=bm.edges, sides=8)                    # agujeros pequeños
print('[v3] agujeros tapados', len(bm.faces) - nh)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
# pecho (04-12, fran): suaviza los picos y pliegues del torso sin perder la forma: suavizado laplaciano solo en la
# zona del pecho y más fuerte en los vértices que sobresalen mucho de sus vecinos
chest = [v for v in bm.verts if 1.05 < v.co.z < 1.62 and -0.30 < v.co.x < 0.30 and -0.30 < v.co.y < 0.32]
for it in range(4):
    spikes = []
    for v in chest:
        if not v.link_edges: continue
        avg = sum((e.other_vert(v).co for e in v.link_edges), V()) / len(v.link_edges)
        L = sum((e.calc_length() for e in v.link_edges)) / len(v.link_edges)
        if (v.co - avg).length > 0.6 * L: spikes.append(v)
    bmesh.ops.smooth_vert(bm, verts=spikes, factor=0.8, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bmesh.ops.smooth_vert(bm, verts=chest, factor=0.25, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    print('[v3] pecho: pasada', it, 'picos', len(spikes))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
bm.to_mesh(body.data); bm.free()
print('[v3] limpieza: vertices', n0, '->', len(body.data.vertices), '(islas pequeñas fuera:', len(small), ')')

# cabeza de Meshy: fuera (la sustituye la radio rota de la v2)
wh = vg_weights(body, 'head')
P = np.array([tuple(v.co) for v in body.data.vertices])
headv = wh >= 0.5
HP = P[headv]
hmin = np.percentile(HP, 3, axis=0); hmax = np.percentile(HP, 97, axis=0)
print('[v3] cabeza Meshy', headv.sum(), 'vertices, caja', np.round(hmin, 2), np.round(hmax, 2))
# 04-12 (fran: «tiene 2 cabezas, quita la de arriba» y luego «la cara de la de abajo se ve rara: rehazla»): UNA sola
# cabeza con la forma y el sitio de la caja de Meshy, pero con la cara de radio rota de la v2 (cuenca con ojo, rejilla
# hundida, sonrisa ensangrentada en la rotura, grietas, válvulas con una reventada, antena doblada). La radio de la v2
# se ajusta (escala por ejes) a la caja de Meshy y la envuelve; las válvulas y la antena de Meshy de encima se quitan.
CABEZA_V2 = True
CAJA_MIN = np.array([-0.39, -0.235, 1.585]); CAJA_MAX = np.array([0.05, 0.065, 1.875])   # caja de la cabeza de Meshy
if CABEZA_V2:
    bm = bmesh.new(); bm.from_mesh(body.data); bm.verts.ensure_lookup_table()
    # válvulas y antena de Meshy, y todo lo de Meshy que queda dentro de la caja de la radio nueva (su cara vieja se
    # veía por el agujero del altavoz)
    _warm = sum(vg_weights(body, 'arm_long_%02d' % i) for i in range(1, 7))
    def _in_box(v):
        c = v.co
        return (CAJA_MIN[0] - 0.01 < c.x < CAJA_MAX[0] + 0.01 and CAJA_MIN[1] - 0.03 < c.y < CAJA_MAX[1] + 0.01
                and CAJA_MIN[2] + 0.01 < c.z < CAJA_MAX[2] + 0.02 and _warm[v.index] < 0.3)
    kill = [f for f in bm.faces if all(headv[v.index] or v.co.z > 1.86 or _in_box(v) for v in f.verts)]
    bmesh.ops.delete(bm, geom=kill, context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bm.to_mesh(body.data); bm.free()

# pecho limpio (04-12, fran sobre el render de frente: «el pecho tiene unas deformaciones, arréglalas»): en el pecho
# de Meshy había «costillas» planas como aletas, un hueso en forma de C que bajaba a la cadera y hebras sueltas. Se
# quita todo lo del pecho que no sea el tronco (cerca de la columna) ni el brazo largo; las costillas, las vértebras y
# los tendones de las piezas (más abajo) ocupan su sitio.
PECHO_LIMPIO = True
if PECHO_LIMPIO:
    _bn = {b.name: (arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local) for b in arm.data.bones}
    _sp = [np.array(_bn[n][0]) for n in ('pelvis', 'spine_01', 'spine_02', 'spine_03', 'spine_04', 'neck', 'head')]
    def _dseg(p):
        best = 9.0
        for a, b in zip(_sp[:-1], _sp[1:]):
            d = b - a; u = np.clip(((p - a) @ d) / max(d @ d, 1e-9), 0, 1)
            best = min(best, float(np.linalg.norm(p - (a + u * d))))
        return best
    warm = sum(vg_weights(body, 'arm_long_%02d' % i) for i in range(1, 7))
    P = np.array([tuple(v.co) for v in body.data.vertices])
    flag = np.zeros(len(P), bool)
    for i, p in enumerate(P):
        if 1.04 < p[2] < 1.60 and abs(p[0]) < 0.27 and warm[i] < 0.3 and _dseg(p) > 0.085: flag[i] = True
    bm = bmesh.new(); bm.from_mesh(body.data); bm.verts.ensure_lookup_table()
    kill = [f for f in bm.faces if all(flag[v.index] for v in f.verts)]
    bmesh.ops.delete(bm, geom=kill, context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    # restos: islas que se quedan sueltas tras el corte
    seen = set(); small = []
    for v in bm.verts:
        if v in seen: continue
        isl = []; stack = [v]; seen.add(v)
        while stack:
            a = stack.pop(); isl.append(a)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b not in seen: seen.add(b); stack.append(b)
        if len(isl) < 60: small.extend(isl)
    bmesh.ops.delete(bm, geom=small, context='VERTS')
    bm.to_mesh(body.data); bm.free()
    print('[v3] pecho limpio: caras quitadas', len(kill), 'restos', len(small))

# ------------------------------------------------------------------ 2 · cabeza de radio rota de oyente_v2
with bpy.data.libraries.load(os.path.join(ROOT, 'oyente_v2.blend'), link=False) as (src, dst):
    dst.objects = ['Oyente_Mesh']
v2 = dst.objects[0]
col.objects.link(v2)
v2.parent = None
for m in list(v2.modifiers): v2.modifiers.remove(m)
v2.data.transform(v2.matrix_world); v2.matrix_world = Matrix.Identity(4)
w2 = vg_weights(v2, 'head')
mats2 = [m.name if m else '' for m in v2.data.materials]
bm = bmesh.new(); bm.from_mesh(v2.data); bm.verts.ensure_lookup_table()
CABLE_MATS = {'MAT_cable_goma', 'MAT_cable_rojo', 'MAT_cable_tela', 'MAT_hueso_sucio'}
# cara nueva (04-12, fran otra vez: «la cara de abajo se ve rara, cámbiala»): fuera el ojo de dibujo con su cuenca,
# la sonrisa de dientes y los chorretones de sangre. En su sitio, un altavoz reventado con una boca redonda de dientes
# hacia dentro (como una lamprea) en el centro del cono: la radio «escucha» por ahí. Se construye más abajo (cara_*).
CARA_FUERA = {'MAT_cuenca_carne', 'MAT_sangre_oscura', 'MAT_ojo_esclera', 'MAT_ojo_iris', 'MAT_ojo_pupila', 'MAT_dientes'}
EYE_V2 = None
_eye = [bm.verts[k].co.copy() for f in bm.faces if mats2[f.material_index] == 'MAT_ojo_esclera' for k in [v.index for v in f.verts]]
if _eye:
    _a = np.array([tuple(p) for p in _eye]); EYE_V2 = ((_a.min(0) + _a.max(0)) / 2, (_a.max(0) - _a.min(0)) / 2)
def _is_head(f, nold):
    return all(w2[v.index] >= 0.5 for v in f.verts if v.index < nold) and mats2[f.material_index] not in ('MAT_hueso_sucio',) \
        and mats2[f.material_index] not in CARA_FUERA
nold = len(bm.verts)
keep = {f for f in bm.faces if _is_head(f, nold)}
# (la pared de la caja se queda: el altavoz va delante de ella, sin fondo; ver cara_*)
bmesh.ops.delete(bm, geom=[f for f in bm.faces if f not in keep], context='FACES')
bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
bm.to_mesh(v2.data); bm.free()
v2.name = 'cabeza_radio'
# referencia de alineación: la caja de baquelita
box_i = [i for i, n in enumerate(mats2) if n.startswith('MAT_radio_baquelita')]
BP = np.array([tuple(v.co) for p in v2.data.polygons if p.material_index in box_i for v in (v2.data.vertices[k] for k in p.vertices)])
bmin, bmax = BP.min(axis=0), BP.max(axis=0)
sx, sy, sz = ((CAJA_MAX - CAJA_MIN) / (bmax - bmin)) * 1.05          # escala por ejes: envuelve la caja de Meshy
s = (sx * sy * sz) ** (1 / 3)
c_src = (bmin + bmax) / 2; c_dst = (CAJA_MIN + CAJA_MAX) / 2
S = Matrix.Diagonal((sx, sy, sz, 1.0))
M = Matrix.Translation(V(c_dst)) @ S @ Matrix.Translation(-V(c_src))
v2.data.transform(M)
v2.data.update()
# dónde va el altavoz nuevo: donde estaba el ojo, en el plano de la caja
SPK = None
if EYE_V2 is not None:
    _c = EYE_V2[0]
    SPK = (M @ V((_c[0], bmin[1] - 0.004, _c[2])), 0.088 * min(sx, sz))   # centro (en la cara delantera), radio
v2.data.calc_loop_triangles()
print('[v3] cabeza v2: escala', round(sx, 3), round(sy, 3), round(sz, 3), 'triangulos', len(v2.data.loop_triangles))
c_dst = V(c_dst); c_dst.z = CAJA_MIN[2]   # los cables de la columna acaban bajo la radio
if not CABEZA_V2:
    # solo se usan sus materiales (cables, hueso); los cables acaban bajo la cabeza de Meshy
    c_dst = (hmin + hmax) / 2; c_dst[2] = hmin[2]
    bpy.data.objects.remove(v2, do_unlink=True); v2 = None
    print('[v3] cabeza: la de Meshy (sin la radio de la v2)')

# ------------------------------------------------------------------ 3 · cables y costillas con geometría real
def catmull(pts, n):
    P_ = [pts[0] + (pts[0] - pts[1])] + list(pts) + [pts[-1] + (pts[-1] - pts[-2])]
    out = []
    for i in range(1, len(P_) - 2):
        p0, p1, p2, p3 = P_[i - 1], P_[i], P_[i + 1], P_[i + 2]
        for k in range(n):
            t = k / n
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3))
    out.append(pts[-1].copy())
    return out

def tube(name, pts, radii, sides=8, sub=5, lump=0.0, seed=0):
    pts = [V(p) for p in pts]
    path = catmull(pts, sub)
    nseg = len(path) - 1
    rr = []
    for i in range(len(path)):
        f = i / nseg * (len(radii) - 1); j = min(int(f), len(radii) - 2)
        rr.append(radii[j] + (radii[j + 1] - radii[j]) * (f - j))
    bm = bmesh.new(); rings = []
    nrm = (path[1] - path[0]).normalized().orthogonal().normalized()
    off = V((seed * 3.1, seed * 1.7, seed * 0.9))
    for i, c in enumerate(path):
        t = (path[min(i + 1, nseg)] - path[max(i - 1, 0)]).normalized()
        nrm = (nrm - t * nrm.dot(t)).normalized(); bi = t.cross(nrm)
        ring = []
        for k in range(sides):
            a = 2 * math.pi * k / sides
            d = nrm * math.cos(a) + bi * math.sin(a)
            r = rr[i] * (1 + lump * noise.noise((c + d * rr[i]) * 9 + off)) if lump else rr[i]
            ring.append(bm.verts.new(c + d * r))
        rings.append(ring)
    for i in range(nseg):
        for k in range(sides):
            bm.faces.new((rings[i][k], rings[i][(k + 1) % sides], rings[i + 1][(k + 1) % sides], rings[i + 1][k]))
    for ring, c in ((rings[0], path[0]), (rings[-1], path[-1])):
        cv = bm.verts.new(c)
        for k in range(sides):
            try: bm.faces.new((ring[k], ring[(k + 1) % sides], cv))
            except ValueError: pass
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new(name, me); col.objects.link(ob)
    return ob

def mat_named(n):
    return bpy.data.materials.get(n)

def set_mat(ob, mname):
    ob.data.materials.clear(); ob.data.materials.append(mat_named(mname))

# huesos (en reposo) para colocar cosas
bones = {b.name: (arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local) for b in arm.data.bones}
SPN = [bones['pelvis'][0], bones['spine_01'][0], bones['spine_02'][0], bones['spine_03'][0], bones['spine_04'][0], bones['neck'][0], bones['head'][0]]
BACK = V((0, 1, 0))   # mira a -Y: la espalda es +Y
parts = []
# cables por la columna: salen de la pelvis, suben pegados a la espalda y se meten en la radio
for k, (dx, dy, r, mn) in enumerate(((-0.05, 0.085, 0.013, 'MAT_cable_goma'), (0.0, 0.105, 0.016, 'MAT_cable_rojo'),
                                     (0.05, 0.08, 0.011, 'MAT_cable_tela'), (0.025, 0.12, 0.009, 'MAT_cable_goma'))):
    pts = []
    for i, p in enumerate(SPN):
        wob = math.sin(i * 1.7 + k) * 0.018
        pts.append(p + V((dx + wob, dy + 0.01 * math.cos(i + k), 0)))
    pts[-1] = V(c_dst) + V((dx * 0.6, 0.05, -0.05))
    ob = tube('cable_columna_%d' % k, pts, [r * 1.2, r, r, r * 0.9], sides=8, sub=5, lump=0.06, seed=k)
    set_mat(ob, mn); parts.append(ob)
# cable enrollado al brazo largo (espiral)
LA = [bones['arm_long_%02d' % i][0] for i in range(1, 7)] + [bones['arm_long_06'][1]]
spiral = []
for i in range(1, 5):
    a, b = LA[i], LA[i + 1]
    ax = (b - a).normalized(); n1 = ax.orthogonal().normalized(); n2 = ax.cross(n1)
    for j in range(5):
        t = j / 5; ang = (i * 5 + j) * 1.25
        spiral.append(a.lerp(b, t) + (n1 * math.cos(ang) + n2 * math.sin(ang)) * 0.045)
ob = tube('cable_brazo', spiral, [0.008, 0.009, 0.008], sides=6, sub=3); set_mat(ob, 'MAT_cable_rojo'); parts.append(ob)
# brazo corto (04-12, fran: «un segundo brazo en el lado derecho, a la altura del hombro»): en el lado contrario
# al brazo largo (+X, el que se ve a la derecha de frente). Los huesos arm_short_L_01..03 se mueven aquí.
SA3 = [V((0.03, -0.03, 1.57)), V((0.17, -0.11, 1.46)), V((0.25, -0.17, 1.27)), V((0.27, -0.16, 1.13))]
bpy.context.view_layer.objects.active = arm
for o in sc.objects: o.select_set(o == arm)
bpy.ops.object.mode_set(mode='EDIT')
inv = arm.matrix_world.inverted()
for i in range(3):
    eb = arm.data.edit_bones['arm_short_L_%02d' % (i + 1)]
    eb.head = inv @ SA3[i]; eb.tail = inv @ SA3[i + 1]
bpy.ops.object.mode_set(mode='OBJECT')
bones = {b.name: (arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local) for b in arm.data.bones}

# columna lumbar (04-12, fran): 2 huesos nuevos entre la pelvis y spine_01 para que la cintura se doble y gire.
# pelvis se acorta (0,92 -> 0,97) y lumbar_01 (0,97 -> 1,015) y lumbar_02 (1,015 -> 1,06) llegan a spine_01.
for o in sc.objects: o.select_set(o == arm)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='EDIT')
E = arm.data.edit_bones
pel = E['pelvis']; top = pel.tail.copy(); base = pel.head.copy()
k1 = base.lerp(top, 0.36); k2 = base.lerp(top, 0.68)
pel.tail = k1
l1 = E.new('lumbar_01'); l1.head = k1; l1.tail = k2; l1.parent = pel; l1.use_connect = True
l2 = E.new('lumbar_02'); l2.head = k2; l2.tail = top; l2.parent = l1; l2.use_connect = True
E['spine_01'].parent = l2; E['spine_01'].use_connect = True
for side in ('L', 'R'):
    E['leg_%s_thigh' % side].parent = pel   # las piernas siguen colgando de la pelvis
bpy.ops.object.mode_set(mode='OBJECT')
bones = {b.name: (arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local) for b in arm.data.bones}
print('[v3] huesos del rig:', len(arm.data.bones), '(+ lumbar_01, lumbar_02)')
# pesos del cuerpo en la cintura: se reparten entre pelvis, lumbar_01, lumbar_02 y spine_01
for n in ('lumbar_01', 'lumbar_02'):
    if body.vertex_groups.get(n) is None: body.vertex_groups.new(name=n)
WAIST = ['pelvis', 'lumbar_01', 'lumbar_02', 'spine_01']
gidx = {n: body.vertex_groups[n].index for n in WAIST}
for v in body.data.vertices:
    if not (0.90 < v.co.z < 1.14 and abs(v.co.x) < 0.24): continue
    tot = sum(e.weight for e in v.groups if e.group in gidx.values())
    if tot < 0.3: continue
    p = np.array(tuple(v.co)); D2 = []
    for n in WAIST:
        h = np.array(bones[n][0]); t = np.array(bones[n][1]); d = t - h
        u = np.clip(((p - h) @ d) / max(d @ d, 1e-9), 0, 1); D2.append(float(np.sum((p - (h + u * d)) ** 2)))
    W = 1.0 / (np.array(D2) ** 2 + 1e-7); W = W / W.sum() * tot
    for n, w in zip(WAIST, W):
        body.vertex_groups[n].add([v.index], float(w), 'REPLACE')

def blob(name, center, radius, scale=(1, 1, 1), lump=0.25, seed=0, subdiv=2):
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=radius)
    off = V((seed * 5.3, seed * 2.1, seed * 7.7))
    for v in bm.verts:
        n = v.co.normalized()
        v.co = v.co * (1 + lump * noise.noise(n * 2.2 + off))
        v.co = V((v.co.x * scale[0], v.co.y * scale[1], v.co.z * scale[2])) + V(center)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new(name, me); col.objects.link(ob)
    return ob

brazo = []
# húmero y antebrazo deformados (algo curvados y con bultos), dos huesos finos en el antebrazo
up = [SA3[0], SA3[0].lerp(SA3[1], 0.5) + V((0.01, 0.0, 0.025)), SA3[1]]
brazo.append(tube('brazo_corto_humero', up, [0.032, 0.022, 0.028], sides=9, sub=4, lump=0.3, seed=51))
for k, side in enumerate((-1, 1)):
    off = V((0.012 * side, 0.01 * side, 0))
    fo = [SA3[1] + off, SA3[1].lerp(SA3[2], 0.5) + off * 1.6 + V((0.012, 0, 0)), SA3[2] + off * 0.6]
    brazo.append(tube('brazo_corto_antebrazo_%d' % k, fo, [0.017, 0.012, 0.015], sides=7, sub=4, lump=0.35, seed=60 + k))
brazo.append(blob('brazo_corto_hombro', SA3[0] + V((0.0, 0.0, 0.01)), 0.045, (1.1, 1, 0.9), 0.3, 70))
brazo.append(blob('brazo_corto_codo', SA3[1], 0.034, (1, 1, 1.1), 0.35, 71))
brazo.append(blob('brazo_corto_muneca', SA3[2], 0.028, (1, 1, 1), 0.3, 72))
# nudillos sin mano
d = (SA3[3] - SA3[2]).normalized(); s1 = d.orthogonal().normalized(); s2 = d.cross(s1)
for k in range(4):
    a = 2 * math.pi * k / 4 + 0.4
    c = SA3[3] + (s1 * math.cos(a) + s2 * math.sin(a)) * 0.022 + d * (0.006 * ((k % 2) - 0.5))
    brazo.append(blob('brazo_corto_nudillo_%d' % k, c, 0.016 * random.uniform(0.85, 1.15), lump=0.3, seed=80 + k, subdiv=2))
for ob in brazo: set_mat(ob, 'MAT_hueso_sucio')
# un cable que baja por el brazo y otro suelto que cuelga del codo
cab = []
for i in range(3):
    a, b = SA3[i], SA3[i + 1]
    ax = (b - a).normalized(); n1 = ax.orthogonal().normalized(); n2 = ax.cross(n1)
    for j in range(4):
        ang = (i * 4 + j) * 1.4
        cab.append(a.lerp(b, j / 4) + (n1 * math.cos(ang) + n2 * math.sin(ang)) * 0.034)
cab.append(SA3[3])
ob = tube('brazo_corto_cable', cab, [0.006, 0.007, 0.006], sides=6, sub=3); set_mat(ob, 'MAT_cable_goma'); brazo.append(ob)
parts.extend(brazo)   # el cable suelto del codo ahora es cable_D (con huesos, más abajo)

# tercer brazo, muy corto (04-12, fran sobre el render de frente: «que tenga otro brazo aunque sea mucho más corto»):
# sale de entre las costillas, delante del pecho y algo a la derecha (más al centro que el brazo corto); de hueso con
# tendones rojos enrollados y una mano pequeña de tres dedos en garra. Huesos arm_mini_01..03 (hijos de spine_03)
# para que en Unity se mueva (OyenteBody).
MA3 = [V((0.0, -0.11, 1.30)), V((0.06, -0.20, 1.22)), V((0.085, -0.25, 1.11)), V((0.08, -0.27, 1.04))]
for o in sc.objects: o.select_set(o == arm)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='EDIT')
E = arm.data.edit_bones; inv = arm.matrix_world.inverted()
prev = E['spine_03']
for i in range(3):
    b = E.new('arm_mini_%02d' % (i + 1))
    b.head = inv @ MA3[i]; b.tail = inv @ MA3[i + 1]
    b.parent = prev; b.use_connect = i > 0; prev = b
bpy.ops.object.mode_set(mode='OBJECT')
bones = {b.name: (arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local) for b in arm.data.bones}
mini = []
ob = tube('brazo_mini_humero', [MA3[0], MA3[0].lerp(MA3[1], 0.5) + V((0.0, -0.008, 0.012)), MA3[1]], [0.02, 0.014, 0.018],
          sides=8, sub=4, lump=0.25, seed=302); set_mat(ob, 'MAT_hueso_sucio'); mini.append(ob)
for k, sd in enumerate((-1, 1)):
    off = V((0.008 * sd, 0.006 * sd, 0))
    ob = tube('brazo_mini_antebrazo_%d' % k, [MA3[1] + off, MA3[1].lerp(MA3[2], 0.5) + off * 1.5, MA3[2] + off * 0.5],
              [0.011, 0.008, 0.01], sides=7, sub=4, lump=0.3, seed=303 + k); set_mat(ob, 'MAT_hueso_sucio'); mini.append(ob)
ob = blob('brazo_mini_raiz', MA3[0] + V((0.0, 0.01, 0.0)), 0.032, (1.2, 0.9, 1.0), 0.35, 304); set_mat(ob, 'MAT_hueso_sucio'); mini.append(ob)
ob = blob('brazo_mini_codo', MA3[1], 0.022, (1, 1, 1.1), 0.35, 305); set_mat(ob, 'MAT_hueso_sucio'); mini.append(ob)
ob = blob('brazo_mini_palma', MA3[2].lerp(MA3[3], 0.35), 0.019, (1.2, 0.7, 1.0), 0.3, 306); set_mat(ob, 'MAT_hueso_sucio'); mini.append(ob)
# tres dedos largos y finos, curvados hacia dentro (garra)
d = (MA3[3] - MA3[2]).normalized(); s1 = d.cross(V((0, 0, 1))).normalized(); s2 = d.cross(s1)
for k, fx in enumerate((-1.0, 0.0, 1.0)):
    base = MA3[2].lerp(MA3[3], 0.55) + s1 * (0.014 * fx)
    f = [base, base + d * 0.035 + s1 * (0.007 * fx), base + d * 0.06 + s2 * 0.016 + s1 * (0.009 * fx), base + d * 0.068 + s2 * 0.034]
    ob = tube('brazo_mini_dedo_%d' % k, f, [0.006, 0.005, 0.004, 0.002], sides=6, sub=3, lump=0.15, seed=310 + k)
    set_mat(ob, 'MAT_hueso_sucio'); mini.append(ob)
# tendones rojos enrollados (como el cable del brazo largo) y uno que entra entre las costillas
for k in range(2):
    sp_ = []
    for i in range(2):
        a, b = MA3[i], MA3[i + 1]
        ax = (b - a).normalized(); n1 = ax.orthogonal().normalized(); n2 = ax.cross(n1)
        for j in range(5):
            ang = (i * 5 + j) * 1.3 + k * math.pi
            sp_.append(a.lerp(b, j / 5) + (n1 * math.cos(ang) + n2 * math.sin(ang)) * 0.02)
    sp_.append(MA3[2])
    ob = tube('brazo_mini_tendon_%d' % k, sp_, [0.006, 0.005, 0.004], sides=6, sub=3, lump=0.1, seed=320 + k); set_mat(ob, 'MAT_cable_rojo'); mini.append(ob)
ob = tube('brazo_mini_cable', [MA3[0] + V((-0.03, 0.04, 0.04)), MA3[0] + V((0.0, -0.01, 0.01)), MA3[0].lerp(MA3[1], 0.6)],
          [0.005, 0.005, 0.004], sides=6, sub=3); set_mat(ob, 'MAT_cable_goma'); mini.append(ob)
parts.extend(mini)
print('[v3] tercer brazo (mini):', len(mini), 'piezas, huesos arm_mini_01..03')

# cables que cuelgan (04-12): 3 bajo la radio y el suelto del codo, cada uno con su cadena de huesos cable_*
# para que en Unity se balanceen con física (muelle por eslabón, OyenteBody).
CUELGA = [('cable_A', V((-0.30, -0.20, 1.59)), 0.38, 'head', 'MAT_cable_rojo', 0.007),
          ('cable_B', V((-0.02, -0.21, 1.59)), 0.30, 'head', 'MAT_cable_goma', 0.006),
          ('cable_C', V((-0.30, 0.04, 1.59)), 0.42, 'head', 'MAT_cable_tela', 0.007),
          ('cable_D', SA3[1] + V((0.0, 0.0, -0.01)), 0.22, 'arm_short_L_02', 'MAT_cable_rojo', 0.005)]
for o in sc.objects: o.select_set(o == arm)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='EDIT')
E = arm.data.edit_bones; inv = arm.matrix_world.inverted()
CHAINS = {}
for nm, top, ln, par, mt, r in CUELGA:
    n = 3 if ln > 0.25 else 2
    end = top + V((0.012, -0.01, -ln))
    prev = E[par]; names = []
    for i in range(n):
        b = E.new('%s_%02d' % (nm, i + 1))
        b.head = inv @ top.lerp(end, i / n); b.tail = inv @ top.lerp(end, (i + 1) / n)
        b.parent = prev; b.use_connect = i > 0; prev = b; names.append(b.name)
    CHAINS[nm] = (names, top, end, mt, r)
bpy.ops.object.mode_set(mode='OBJECT')
bones = {b.name: (arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local) for b in arm.data.bones}
cables_colg = []
for k, (nm, (names, top, end, mt, r)) in enumerate(CHAINS.items()):
    pts = [top.lerp(end, j / 4) + V((0.006 * math.sin(j * 1.7 + k), 0.005 * math.cos(j * 2.1 + k), 0)) for j in range(5)]
    ob = tube(nm, pts, [r, r * 0.95, r * 0.9, r * 0.85], sides=6, sub=3, lump=0.05, seed=200 + k); set_mat(ob, mt)
    cables_colg.append(ob)
    tip = blob(nm + '_punta', end + V((0, 0, -0.004)), r * 1.15, (1, 1, 1.6), 0.4, 210 + k, subdiv=1); set_mat(tip, 'MAT_cobre_pelado')
    tip.name = nm + '_punta'; cables_colg.append(tip)
parts.extend(cables_colg)
print('[v3] cables colgantes con huesos:', {k: v[0] for k, v in CHAINS.items()})

# vértebras lumbares visibles (separadas, con apófisis y un disco de carne entre cada una)
lum = []
p0, p1 = bones['pelvis'][1], bones['lumbar_02'][1]
p0 = bones['pelvis'][0].lerp(p0, 0.6)
p1 = p1 + (bones['spine_01'][1] - p1) * 0.25
for k in range(5):
    c = p0.lerp(p1, (k + 0.5) / 5)
    lum.append(blob('vertebra_%d' % k, c, 0.034, (1.25, 1.0, 0.55), 0.18, 120 + k))                      # cuerpo
    lum.append(blob('vertebra_apofisis_%d' % k, c + V((0, 0.045, -0.008)), 0.017, (0.7, 1.6, 0.8), 0.25, 130 + k))  # espinosa
    for sd in (-1, 1):
        lum.append(blob('vertebra_transversa_%d_%d' % (k, sd > 0), c + V((0.045 * sd, 0.012, 0)), 0.012, (1.8, 0.8, 0.7), 0.25, 140 + k + (sd > 0)))
    for ob in lum[-4:]: set_mat(ob, 'MAT_hueso_sucio')
    if k < 4:
        dsk = blob('disco_%d' % k, p0.lerp(p1, (k + 1) / 5), 0.028, (1.15, 0.95, 0.3), 0.15, 150 + k)
        set_mat(dsk, 'MAT_cuenca_carne'); lum.append(dsk)
parts.extend(lum)

# costillas: 4 pares rotos y desiguales alrededor del pecho
for k in range(4):
    z = 1.18 + k * 0.085
    sp = SPN[1].lerp(SPN[4], (z - SPN[1].z) / max(SPN[4].z - SPN[1].z, 1e-3))
    for side in (-1, 1):
        if k == 3 and side == 1: continue                 # una que falta
        rx = 0.15 + 0.02 * random.random() - 0.012 * k
        ry = 0.13 - 0.01 * k
        span = (0.62 if (k + (side > 0)) % 2 else 0.85) * math.pi   # unas llegan más lejos que otras (rotas)
        pts = []
        for j in range(7):
            a = j / 6 * span
            pts.append(sp + V((side * rx * math.sin(a), ry * math.cos(a) - 0.02, -0.035 * math.sin(a) - 0.01 * j * (k % 2))))
        ob = tube('costilla_%d_%s' % (k, 'L' if side > 0 else 'R'), pts, [0.016, 0.013, 0.011, 0.008], sides=7, sub=3, lump=0.12, seed=10 + k * 2 + (side > 0))
        set_mat(ob, 'MAT_hueso_sucio'); parts.append(ob)

# cóccix móvil (04-12, fran sobre el render de frente: «añade una parte móvil aquí, como si fuera un cóccix humano»):
# una cola corta de vértebras cada vez más pequeñas que sale de debajo de la pelvis, por detrás, y se curva hacia
# delante como un cóccix. Huesos tail_01..03 (hijos de la pelvis): en Unity se balancea y se encoge (OyenteBody).
pb0 = bones['pelvis'][0]
TL = [pb0 + V((0.0, 0.06, -0.03)), pb0 + V((0.005, 0.10, -0.12)), pb0 + V((0.012, 0.10, -0.22)), pb0 + V((0.01, 0.05, -0.29))]
for o in sc.objects: o.select_set(o == arm)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='EDIT')
E = arm.data.edit_bones; inv = arm.matrix_world.inverted()
prev = E['pelvis']
for i in range(3):
    b = E.new('tail_%02d' % (i + 1))
    b.head = inv @ TL[i]; b.tail = inv @ TL[i + 1]
    b.parent = prev; b.use_connect = i > 0; prev = b
bpy.ops.object.mode_set(mode='OBJECT')
bones = {b.name: (arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local) for b in arm.data.bones}
cola = []
path = catmull(TL, 4)
NV = 9
for k in range(NV):
    t = k / (NV - 1); p = path[min(int(t * (len(path) - 1)), len(path) - 1)]
    r = 0.026 * (1 - 0.65 * t)
    dn = (path[min(int(t * (len(path) - 1)) + 1, len(path) - 1)] - path[max(int(t * (len(path) - 1)) - 1, 0)]).normalized()
    ob = blob('cola_vertebra_%d' % k, p, r, (1.2, 1.0, 0.7), 0.15, 400 + k); set_mat(ob, 'MAT_hueso_sucio'); cola.append(ob)
    if k < NV - 2:   # apófisis hacia atrás y disco de carne entre vértebras
        ob = blob('cola_apofisis_%d' % k, p + V((0, r * 1.1, 0)) + dn * 0.004, r * 0.45, (0.7, 1.5, 0.8), 0.2, 420 + k); set_mat(ob, 'MAT_hueso_sucio'); cola.append(ob)
        q = path[min(int((t + 0.5 / (NV - 1)) * (len(path) - 1)), len(path) - 1)]
        ob = blob('cola_disco_%d' % k, q, r * 0.8, (1.1, 1.0, 0.45), 0.15, 440 + k); set_mat(ob, 'MAT_cuenca_carne'); cola.append(ob)
# un tendón rojo por debajo y un cable fino enrollado
ob = tube('cola_tendon', [p_ + V((0.0, -0.022 * (1 - i / 4), 0.0)) for i, p_ in enumerate(TL)] + [TL[3] + V((0, -0.01, -0.02))],
          [0.008, 0.007, 0.005, 0.003], sides=6, sub=4, lump=0.1, seed=460); set_mat(ob, 'MAT_cable_rojo'); cola.append(ob)
sp_ = []
for i in range(3):
    a, b = TL[i], TL[i + 1]; ax = (b - a).normalized(); n1 = ax.orthogonal().normalized(); n2 = ax.cross(n1)
    for j in range(4):
        ang = (i * 4 + j) * 1.5
        sp_.append(a.lerp(b, j / 4) + (n1 * math.cos(ang) + n2 * math.sin(ang)) * 0.026 * (1 - 0.5 * i / 3))
ob = tube('cola_cable', sp_, [0.004, 0.004, 0.003], sides=6, sub=3); set_mat(ob, 'MAT_cable_goma'); cola.append(ob)
parts.extend(cola)
print('[v3] cóccix:', len(cola), 'piezas, huesos tail_01..03')

# cara nueva: altavoz reventado con boca de lamprea (ver CARA_FUERA)
def ring_mesh(name, C, rings, sectors, skip=(), mat=None):
    """rings: lista de (radio, profundidad) de fuera a dentro; +profundidad = hacia dentro de la caja (+Y)."""
    bm = bmesh.new(); grid = []
    for (r, dep) in rings:
        row = []
        for s in range(sectors):
            a = 2 * math.pi * s / sectors
            row.append(bm.verts.new(C + V((r * math.cos(a), dep, r * math.sin(a)))))
        grid.append(row)
    for i in range(len(rings) - 1):
        for s in range(sectors):
            if s in skip: continue
            q = (grid[i][s], grid[i][(s + 1) % sectors], grid[i + 1][(s + 1) % sectors], grid[i + 1][s])
            try: bm.faces.new(q)
            except ValueError: pass
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:   # que miren hacia delante (-Y)
        if f.normal.y > 0: f.normal_flip()
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new(name, me); col.objects.link(ob)
    if mat: set_mat(ob, mat)
    return ob

cara = []
if SPK is not None:
    C, R = SPK
    def at(r, a, dep): return C + V((r * math.cos(a), dep, r * math.sin(a)))
    # aro de metal oxidado
    ob = tube('cara_aro', [at(R, 2 * math.pi * k / 28, 0.0) for k in range(29)], [0.008] * 3, sides=7, sub=2, lump=0.08, seed=500)
    set_mat(ob, 'MAT_radio_metal_oxidado'); cara.append(ob)
    # cono de tela rasgado (faltan trozos) con fondo de hollín detrás
    rnd = random.Random(7)
    torn = set(rnd.sample(range(24), 5))
    cara.append(ring_mesh('cara_cono', C, [(R * 0.97, 0.002), (R * 0.8, 0.007), (R * 0.6, 0.012), (R * 0.42, 0.016)], 24, torn, 'MAT_radio_tela_altavoz'))
    cara.append(ring_mesh('cara_fondo', C, [(R * 0.98, 0.019), (R * 0.7, 0.02), (R * 0.4, 0.019)], 24, (), 'MAT_quemado_hollin'))   # anillo: el centro queda libre para la garganta
    # jirones de tela colgando de dos de los rotos
    for k, s in enumerate(sorted(torn)[:2]):
        a = 2 * math.pi * (s + 0.5) / 24
        ob = tube('cara_jiron_%d' % k, [at(R * 0.85, a, 0.01), at(R * 0.7, a + 0.15, 0.0) + V((0, -0.008, -0.012)), at(R * 0.62, a + 0.1, -0.006) + V((0, 0, -0.03))],
                  [0.006, 0.004, 0.002], sides=4, sub=3, lump=0.2, seed=510 + k); set_mat(ob, 'MAT_radio_tela_altavoz'); cara.append(ob)
    # labio de carne húmeda alrededor del agujero central y garganta oscura
    ob = tube('cara_labio', [at(R * 0.4 * (1 + 0.06 * math.sin(k * 2.3)), 2 * math.pi * k / 24, 0.013) for k in range(25)],
              [0.011] * 3, sides=8, sub=2, lump=0.3, seed=520); set_mat(ob, 'MAT_cuenca_carne'); cara.append(ob)
    cara.append(ring_mesh('cara_garganta', C, [(R * 0.38, 0.016), (R * 0.26, 0.019), (R * 0.12, 0.0205), (R * 0.02, 0.021)], 20, (), 'MAT_sangre_oscura'))
    # dientes hacia dentro, en dos coronas (la de fuera más grande); alguno roto
    for ring_i, (nt, rr, dep, ln, rad) in enumerate(((14, 0.36, 0.014, 0.013, 0.0042), (10, 0.25, 0.017, 0.01, 0.0034))):
        for k in range(nt):
            a = 2 * math.pi * (k + 0.5 * ring_i) / nt + rnd.uniform(-0.08, 0.08)
            L = ln * rnd.uniform(0.75, 1.15) * (0.45 if rnd.random() < 0.12 else 1.0)
            b0 = at(R * rr, a, dep)
            tip = b0 + (C + V((0, dep + 0.006, 0)) - b0).normalized() * L
            ob = tube('cara_diente_%d_%d' % (ring_i, k), [b0, b0.lerp(tip, 0.55), tip], [rad, rad * 0.7, rad * 0.12], sides=6, sub=2, lump=0.05, seed=530 + k)
            set_mat(ob, 'MAT_dientes'); cara.append(ob)
    # placa de baquelita atornillada bajo el dial (tapa el roto donde estaba la sonrisa)
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = V((v.co.x * 0.15, v.co.y * 0.006, v.co.z * 0.058)) + V((-0.105, -0.246, 1.622))
    me = bpy.data.meshes.new('cara_placa'); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new('cara_placa', me); col.objects.link(ob); ob.rotation_euler = (0, math.radians(3), 0)
    ob.data.transform(Matrix.Translation(V((-0.105, -0.246, 1.622))) @ ob.rotation_euler.to_matrix().to_4x4() @ Matrix.Translation(-V((-0.105, -0.246, 1.622))))
    ob.rotation_euler = (0, 0, 0); set_mat(ob, 'MAT_radio_baquelita_quemada'); cara.append(ob)
    for k, (dx, dz) in enumerate(((-0.068, 0.023), (0.068, 0.025), (-0.066, -0.024), (0.07, -0.022))):
        ob = blob('cara_tornillo_%d' % k, V((-0.105 + dx, -0.25, 1.622 + dz)), 0.0055, (1, 0.5, 1), 0.05, 550 + k, subdiv=1)
        set_mat(ob, 'MAT_radio_metal_oxidado'); cara.append(ob)
    parts.extend(cara)
    print('[v3] cara nueva (altavoz con boca):', len(cara), 'piezas, centro', tuple(round(x, 3) for x in C), 'radio', round(R, 3))

# ------------------------------------------------------------------ 4 · pesos de las piezas nuevas
deform = [b.name for b in arm.data.bones if b.use_deform]
def dist_weights(ob, only=None):
    Pv = np.array([tuple(v.co) for v in ob.data.vertices])
    names = only or deform
    D2 = np.zeros((len(Pv), len(names)))
    for j, n in enumerate(names):
        h = np.array(bones[n][0]); t = np.array(bones[n][1]); d = t - h; L2 = max(d @ d, 1e-9)
        u = np.clip(((Pv - h) @ d) / L2, 0, 1)
        D2[:, j] = np.sum((Pv - (h + u[:, None] * d)) ** 2, axis=1)
    W = 1.0 / (D2 ** 2 + 1e-7)
    if len(names) > 3:
        idx = np.argsort(D2, axis=1)[:, 3:]; np.put_along_axis(W, idx, 0.0, axis=1)
    W /= W.sum(axis=1, keepdims=True)
    for g in list(ob.vertex_groups): ob.vertex_groups.remove(g)
    G = {n: ob.vertex_groups.new(name=n) for n in deform}
    for vi in range(len(Pv)):
        for j in np.nonzero(W[vi] > 0.01)[0]:
            G[names[j]].add([vi], float(W[vi, j]), 'REPLACE')

if v2 is not None:
    for g in list(v2.vertex_groups): v2.vertex_groups.remove(g)
    G = {n: v2.vertex_groups.new(name=n) for n in deform}
    G['head'].add(list(range(len(v2.data.vertices))), 1.0, 'REPLACE')
for ob in parts:
    cn = next((k for k in CHAINS if ob.name.startswith(k)), None)
    if cn: dist_weights(ob, CHAINS[cn][0]); continue
    if ob.name.startswith('costilla'): dist_weights(ob, ['spine_02', 'spine_03', 'spine_04'])
    elif ob.name == 'cable_brazo': dist_weights(ob, ['arm_long_02', 'arm_long_03', 'arm_long_04', 'arm_long_05', 'arm_long_06'])
    elif ob.name.startswith('vertebra') or ob.name.startswith('disco'): dist_weights(ob, ['pelvis', 'lumbar_01', 'lumbar_02', 'spine_01'])
    elif ob.name.startswith('brazo_corto'): dist_weights(ob, ['spine_04', 'arm_short_L_01', 'arm_short_L_02', 'arm_short_L_03'])
    elif ob.name.startswith('brazo_mini'): dist_weights(ob, ['spine_03', 'arm_mini_01', 'arm_mini_02', 'arm_mini_03'])
    elif ob.name.startswith('cola_'): dist_weights(ob, ['pelvis', 'tail_01', 'tail_02', 'tail_03'])
    elif ob.name.startswith('cara_'): dist_weights(ob, ['head'])
    else: dist_weights(ob, ['pelvis', 'spine_01', 'spine_02', 'spine_03', 'spine_04', 'neck', 'head'])

# ------------------------------------------------------------------ 5 · horneado PBR de las piezas (radio, cables, costillas)
pieces = ([v2] if v2 is not None else []) + parts
for o in sc.objects: o.select_set(o in pieces)
bpy.context.view_layer.objects.active = pieces[0]
bpy.ops.object.join()
pz = pieces[0]; pz.name = 'oyente_v3_piezas'
pz.data.calc_loop_triangles()
print('[v3] piezas: triangulos', len(pz.data.loop_triangles))

def render_preview(tag):
    # renders de control EEVEE (frente, perfil, 3/4)
    for o in [o for o in sc.objects if o.type in ('CAMERA', 'LIGHT')]: bpy.data.objects.remove(o, do_unlink=True)
    sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items.keys() else 'BLENDER_EEVEE_NEXT'
    sc.render.resolution_x = 900; sc.render.resolution_y = 1100
    sc.view_settings.view_transform = 'AgX' if 'AgX' in [i.identifier for i in sc.view_settings.bl_rna.properties['view_transform'].enum_items] else 'Filmic'
    w = sc.world or bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
    w.node_tree.nodes['Background'].inputs['Color'].default_value = (0.012, 0.010, 0.012, 1)
    def light(name, typ, loc, energy, color):
        ld = bpy.data.lights.new(name, typ); ld.energy = energy; ld.color = color
        lo = bpy.data.objects.new(name, ld); col.objects.link(lo); lo.location = loc
        lo.rotation_euler = (V((0, 0, 1.2)) - V(loc)).to_track_quat('-Z', 'Y').to_euler()
        if typ == 'AREA': ld.size = 2.0
        return lo
    light('clave', 'AREA', (-2.2, -3.0, 3.0), 900, (1, 0.9, 0.82))
    light('contra', 'AREA', (2.4, 2.6, 2.4), 700, (1, 0.25, 0.2))
    light('relleno', 'AREA', (3.0, -2.0, 1.2), 250, (0.6, 0.7, 1.0))
    cd = bpy.data.cameras.new('cam'); cd.lens = 50
    cam = bpy.data.objects.new('cam', cd); col.objects.link(cam); sc.camera = cam
    for nm, ang in (('frente', 0), ('perfil', 90), ('34', 35)):
        a = math.radians(ang)
        cam.location = (math.sin(a) * -5.6 - 0.35, -math.cos(a) * 5.6, 1.15)
        cam.rotation_euler = (V((-0.35, 0, 1.05)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(OUT, 'oyente_v3_%s%s.png' % (nm, tag))
        bpy.ops.render.render(write_still=True)
    print('[v3] renders', tag)

if SOLO_MONTAJE:
    render_preview('_montaje')
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, 'oyente_v3_montaje.blend'))
    print('[v3] FIN montaje'); raise SystemExit
