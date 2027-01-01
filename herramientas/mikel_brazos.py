# Brazos de Mikel en primera persona, sacados de su modelo de Meshy (meshy_modelos/mikel_meshy.glb).
# blender -b -P mikel_brazos.py -- [--test]   [blender = herramientas\blender.ps1 -> Blender 5.x]
# Corta de cada brazo el antebrazo y la mano, los gira para que apunten hacia delante (como los ve el jugador) y los
# coloca en el espacio de la cámara: cámara en el origen mirando a -Y de Blender, arriba +Z (frente -Y, export -Z/Y,
# como el resto de modelos). Añade un vacío «agarre» en la palma derecha, orientado hacia donde apunta la linterna.
# Salida: Assets/Resources/Props/mikel_brazos.fbx (+ --test: un render desde la cámara para revisarlo).
import bpy, bmesh, sys, os, math
from mathutils import Vector as V, Matrix

MESHY = r'D:\Juego de cloud\meshy_modelos'
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'dead-frequency-unity', 'Assets', 'Resources', 'Props', 'mikel_brazos.fbx')
TEST = '--test' in sys.argv
TEST_CURL = [float(x) for x in sys.argv[sys.argv.index('--curl') + 1].split(',')] if '--curl' in sys.argv else [0.9, 1.1, 0.8]
HEIGHT = 1.74
FOREARM = 0.52        # antebrazo + mano, desde la punta de los dedos
HAND = 0.18           # muñeca → punta de los dedos
ATRAS = -0.018         # el puño, hacia la mitad del mango (fran, 01-01-2027: «que lo coja de un punto medio»)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(MESHY, 'mikel_meshy.glb'))
meshes = [o for o in bpy.data.objects if o.type == 'MESH']
bpy.ops.object.select_all(action='DESELECT')
for o in meshes:
    o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
if len(meshes) > 1:
    bpy.ops.object.join()
body = bpy.context.view_layer.objects.active
body.parent = None
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
for o in list(bpy.data.objects):
    if o != body:
        bpy.data.objects.remove(o, do_unlink=True)
vs = [v.co for v in body.data.vertices]
lo = V((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
hi = V((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
s = HEIGHT / (hi.z - lo.z)
off = V(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
for v in body.data.vertices:
    v.co = (v.co - off) * s
body.data.update()

def finger_chains(me, side, sign, T, D, W):
    """Huesos de la mano en la pose A (dedos hacia abajo, palma hacia dentro): antebrazo, mano y 3 falanges por dedo.
    Los cuatro dedos se separan por su posición a lo ancho de la mano (k-medias en 1D) y el pulgar es lo que queda
    hacia delante (-Y) cerca de la base. Pone además los pesos (grupos de vértices) de cada vértice.
    Devuelve {hueso: [cabeza, cola]} en el espacio original."""
    n = V((-sign, 0, 0)); n = (n - D * n.dot(D)).normalized()      # normal de la palma (hacia el cuerpo)
    c = D.cross(n).normalized()                                    # a lo ancho de la mano
    if c.y > 0:
        c = -c                                                     # que el pulgar (delante, -Y) quede en s > 0
    P = [v.co.copy() for v in me.vertices]
    t = [(p - W).dot(D) for p in P]                                # desde la muñeca hacia los dedos
    s = [(p - W).dot(c) for p in P]
    hand = [i for i in range(len(P)) if t[i] > -0.01]
    # Pulgar: lado de delante (s alto) y no muy lejos de la muñeca.
    s_hand = sorted(s[i] for i in hand)
    s_hi = s_hand[int(len(s_hand) * 0.97)]
    thumb = [i for i in hand if s[i] > s_hi - 0.028 and t[i] < 0.13]
    tset = set(thumb)
    fing = [i for i in hand if t[i] > 0.10 and i not in tset]
    # k-medias 1D (4 grupos) sobre la posición a lo ancho.
    lo_, hi_ = min(s[i] for i in fing), max(s[i] for i in fing)
    cent = [lo_ + (hi_ - lo_) * (k + 0.5) / 4 for k in range(4)]
    for _ in range(20):
        groups = [[] for _ in range(4)]
        for i in fing:
            groups[min(range(4), key=lambda k: abs(s[i] - cent[k]))].append(i)
        cent = [sum(s[i] for i in g) / len(g) if g else cent[k] for k, g in enumerate(groups)]
    order = sorted(range(4), key=lambda k: -cent[k])               # del índice (junto al pulgar) al meñique
    names = ['indice', 'corazon', 'anular', 'menique']
    out = {}
    elbow = W - D * 0.27
    out['fore.' + side] = [elbow, W]
    knuckle = W + D * 0.095
    out['hand.' + side] = [W, knuckle]
    chains_v = {}
    for nm, k in zip(names, order):
        g = groups[k]
        base = sum((P[i] for i in g if t[i] < 0.115), V()) / max(1, sum(1 for i in g if t[i] < 0.115))
        far = sorted(g, key=lambda i: -(P[i] - base).length)[:max(3, len(g) // 30)]
        tip = sum((P[i] for i in far), V()) / len(far)
        j = [base + (tip - base) * f for f in (0.0, 0.45, 0.75, 1.0)]
        for q in range(3):
            out[f'{nm}{q + 1}.{side}'] = [j[q], j[q + 1]]
        chains_v[nm] = g
    if thumb:
        tb = sorted(thumb, key=lambda i: t[i])[:max(3, len(thumb) // 10)]
        base = sum((P[i] for i in tb), V()) / len(tb)
        tip = max((P[i] for i in thumb), key=lambda p: (p - base).length)
        j = [base + (tip - base) * f for f in (0.0, 0.4, 0.72, 1.0)]
        for q in range(3):
            out[f'pulgar{q + 1}.{side}'] = [j[q], j[q + 1]]
        chains_v['pulgar'] = thumb

    # Pesos: cada vértice de un dedo, entre sus dos falanges más cercanas (y la mano junto al nudillo); el resto, mano o
    # antebrazo con un paso suave en la muñeca.
    groups_o = {}
    def add(name, i, w):
        if name not in groups_o:
            groups_o[name] = []
        groups_o[name].append((i, w))
    def sd(p, a, b):
        ab = b - a
        u = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-9)))
        return (p - (a + ab * u)).length
    owner = {}
    for nm, g in chains_v.items():
        for i in g:
            owner[i] = nm
    for i, p in enumerate(P):
        if i in owner:
            nm = owner[i]
            segs = [(f'{nm}{q}.{side}', out[f'{nm}{q}.{side}']) for q in (1, 2, 3)]
            ds = sorted((sd(p, a, b), bn) for bn, (a, b) in segs)
            (d0, b0), (d1, b1) = ds[0], ds[1]
            w0, w1 = 1 / (d0 + 1e-3) ** 3, 1 / (d1 + 1e-3) ** 3
            base_t = (out[f'{nm}1.{side}'][0] - W).dot(D)
            k = max(0.0, min(1.0, (t[i] - (base_t - 0.012)) / 0.02))   # junto al nudillo, parte con la mano
            add(b0, i, k * w0 / (w0 + w1)); add(b1, i, k * w1 / (w0 + w1))
            if k < 1:
                add('hand.' + side, i, 1 - k)
        else:
            k = max(0.0, min(1.0, (t[i] + 0.02) / 0.04))              # muñeca: del antebrazo a la mano
            add('hand.' + side, i, k)
            if k < 1:
                add('fore.' + side, i, 1 - k)
    return out, groups_o


bones, palm_n, weights = {}, {}, {}
pieces = []
grip = None
for side, sign in (('R', -1),):   # solo la mano de la linterna (lo pidió el usuario). El brazo derecho de Mikel está en -X (frente -Y) = derecha de la pantalla
    cl = [v.co.copy() for v in body.data.vertices if v.co.x * sign > 0.21 and 0.55 < v.co.z < 1.5]
    T = min(cl, key=lambda p: p.z)                                 # punta de los dedos
    S = V((sign * 0.19, sum(p.y for p in cl) / len(cl), 1.40))      # hombro, aproximado
    D = (T - S).normalized()                                       # hombro → dedos
    # El brazo se sigue por dentro, rodaja a rodaja desde la mano (está algo doblado): con un tubo recto la manga salía mordida por un lado.
    Q = [(v.index, v.co.copy(), (v.co - T).dot(-D)) for v in body.data.vertices if v.co.x * sign > 0.1]; keep = set(); cen = None; paso = .01; k = 0
    while k * paso < FOREARM:
        rod = [(i, p) for i, p, u in Q if k * paso <= u < (k + 1) * paso]; eje = T - D * (k + .5) * paso; c0 = cen if cen is not None else eje
        cerca = [(i, p) for i, p in rod if (p - (c0 - D * paso)).length < .095]; keep.update(i for i, p in cerca)
        if cerca and k * paso > .15:
            lo_, hi_ = [V(f(p[a] for _, p in cerca) for a in range(3)) for f in (min, max)]; m = (lo_ + hi_) / 2; cen = m if cen is None else cen - D * paso + (m - cen + D * paso) * .5
        k += 1
    bm = bmesh.new()
    bm.from_mesh(body.data)
    bm.verts.ensure_lookup_table()
    gone = [f for f in bm.faces if not all(v.index in keep for v in f.verts)]
    bmesh.ops.delete(bm, geom=gone, context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    # El GLB trae los vértices partidos en cada costura de UV: al doblar un dedo se abrían grietas. Se unen.
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    # Solo el brazo: lo que está unido a la punta de los dedos sin pasar por el tronco. Antes se recortaba con un tubo de 11 cm y la manga salía mordida.
    sem = min(bm.verts, key=lambda v: (v.co - T).length); vis = {sem}; pila = [sem]
    while pila:
        for e in pila.pop().link_edges:
            for v in e.verts:
                if v not in vis: vis.add(v); pila.append(v)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v not in vis], context='VERTS')
    dd = [(v.co - T - D * (v.co - T).dot(D)) for v in bm.verts]; print('[BRAZOS] manga:', len(bm.verts), 'vértices; lo más lejos del eje', round(max(d.length for d in dd), 3), 'x', round(min(v.co.x * sign for v in bm.verts), 3))
    # Tapar el corte de la manga (se veía abierto, sin textura, junto al borde de la pantalla) con la tela de la manga.
    bnd = [e for e in bm.edges if e.is_boundary]
    if bnd:
        capf = [g for g in bmesh.ops.triangle_fill(bm, edges=bnd, use_beauty=True)['geom'] if isinstance(g, bmesh.types.BMFace)]
        uvl = bm.loops.layers.uv.active
        if uvl is not None and capf:
            ring = [f for f in bm.faces if f not in capf and any(e.is_boundary or any(lf in capf for lf in e.link_faces) for e in f.edges)]
            if ring:
                suv = ring[0].loops[0][uvl].uv.copy()
                for f in capf:
                    for l in f.loops:
                        l[uvl].uv = suv
    me = bpy.data.meshes.new('brazo.' + side)
    bm.to_mesh(me)
    bm.free()
    for m in body.data.materials:
        me.materials.append(m)
    ob = bpy.data.objects.new('brazo.' + side, me)
    bpy.context.scene.collection.objects.link(ob)
    # Más suave: una subdivisión (Catmull-Clark) y sombreado suave, antes de poner huesos y pesos.
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    sub = ob.modifiers.new('Sub', 'SUBSURF'); sub.levels = 1; sub.render_levels = 1
    bpy.ops.object.modifier_apply(modifier='Sub')
    me = ob.data
    for p in me.polygons:
        p.use_smooth = True
    W0 = T - D * HAND
    chains, weights[side] = finger_chains(me, side, sign, T, D, W0)

    # Girar: el brazo (D) pasa a apuntar hacia delante, algo hacia el centro y hacia arriba, con la palma hacia abajo:
    # los dedos de Meshy no se cierran, así que la linterna va bajo la palma, como apoyada en la mano.
    W = T - D * HAND                                               # muñeca
    palm = V((-sign, 0, 0))
    b = (palm - D * palm.dot(D)).normalized()
    src = Matrix((D, b, D.cross(b))).transposed()
    # Agarre de las referencias: la linterna (F, hacia delante) va paralela a la línea de los nudillos y cruza la palma;
    # los dedos (a2) quedan perpendiculares a ella para poder rodearla y la palma (b2) mira hacia arriba, bajo la linterna.
    # Con a2 x b2 = F, el lado del índice queda delante (por ahí sale el cabezal).
    # Agarre lateral (segunda referencia): la palma mira hacia dentro, se ve el dorso de la mano, y la linterna (F, hacia
    # delante) cruza la palma en diagonal (60° de los dedos) saliendo por el lado del índice; el antebrazo entra por abajo.
    F = V((0.12, -1.0, 0.12)).normalized()
    th = math.radians(76)      # 01-01-2027: la linterna cruza la palma casi de través (antes 60°: el índice no podía cerrarse)
    a2 = None
    for px in (1.0,):                                              # «pon el brazo al inverso»: palma hacia dentro (se ven los dedos)
        bb = V((px, 0.0, 0.6)); bb = (bb - F * bb.dot(F)).normalized()   # la sostiene desde abajo (versión que eligió el usuario)
        for sg in (1, -1):
            a = Matrix.Rotation(sg * th, 3, bb) @ F
            c = a.cross(bb)
            if a2 is None and max((a * math.cos(th) + c * math.sin(th)).dot(F), (a * math.cos(th) - c * math.sin(th)).dot(F)) > 0.98:
                a2, b2 = a.normalized(), bb
                print('[BRAZOS] palma', 'hacia dentro' if px > 0 else 'hacia fuera (se ve el dorso)')
    assert a2 is not None, 'sin orientación válida'
    dst = Matrix((a2, b2, a2.cross(b2))).transposed()
    R = dst @ src.inverted()
    place = V((-0.20, -0.42, -0.15)) if side == 'R' else V((0.25, -0.36, -0.30))   # muñeca en el espacio de la cámara
    for v in me.vertices:
        v.co = R @ (v.co - W) + place
    me.update()
    # Bajar el brazo: el antebrazo gira alrededor de la muñeca (según su peso de antebrazo) para que el codo caiga 35°
    # y el brazo entre desde abajo, no a la altura de la cabeza. La mano y la linterna no se mueven.
    # 01-01-2027 (fran: «baja el hombro, que esté a la altura de antes»): el antebrazo queda exactamente como cuando la linterna iba a 60°
    # de los dedos; lo que la mano ha girado de más lo pone la muñeca, repartido a lo largo de 8 cm para que la manga no se quiebre.
    a0 = max((Matrix.Rotation(g * math.radians(60), 3, b2) @ F for g in (1, -1)), key=lambda v: v.dot(a2)).normalized()
    kx = a0.cross(V((0, 0, 1))).normalized(); bend = math.radians(35)
    if (Matrix.Rotation(bend, 3, kx) @ -a0).z > -a0.z:
        bend = -bend
    marco = lambda a: Matrix((a, b2, a.cross(b2))).transposed()
    giro = (Matrix.Rotation(bend, 3, kx) @ marco(a0) @ marco(a2).inverted()).to_quaternion()
    def codo(q):
        u = max(0.0, min(1.0, (.005 - (q - place).dot(a2)) / .08)); u = u * u * (3 - 2 * u)
        return Matrix.Identity(3).to_quaternion().slerp(giro, u) @ (q - place) + place
    for v in me.vertices:
        v.co = codo(v.co)
    me.update()
    to_cam = lambda p: codo(R @ (p - W) + place)
    bones[side] = {n: [to_cam(p) for p in pts] for n, pts in chains.items()}
    palm_n[side] = (to_cam(W + palm * 0.1) - to_cam(W)).normalized()
    pieces.append(ob)
    if side == 'R':
        # Palma: un poco más allá de la muñeca, hacia la palma; la linterna sale hacia delante desde ahí.
        grip = bpy.data.objects.new('agarre', None)
        bpy.context.scene.collection.objects.link(grip)
        # Como en las referencias del usuario: la linterna va casi paralela al antebrazo, atravesando el puño; el cabezal sale
        # por delante del índice y el pulgar, la cola asoma junto a la muñeca y los dedos la rodean.
        c2 = a2.cross(b2).normalized()                                   # hacia el lado del índice
        axis_t = F
        grip.location = place + a2 * 0.075 + b2 * 0.035
        tip = bpy.data.objects.new('agarre_punta', None)            # agarre → punta = hacia donde apunta la linterna
        bpy.context.scene.collection.objects.link(tip)
        tip.location = grip.location + axis_t * 0.15
    print(f'[BRAZOS] {side}: {len(me.vertices)} vértices, punta {T}, hombro {S}')

bpy.data.objects.remove(body, do_unlink=True)

# Esqueleto de las dos manos: antebrazo > mano > 3 falanges por dedo (pulgar incluido), ya en el espacio de la cámara.
arm = bpy.data.armatures.new('rig_brazos')
rig = bpy.data.objects.new('rig_brazos', arm)
bpy.context.scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='EDIT')
for side, bs in bones.items():
    eb = {}
    for name in ['fore', 'hand'] + [f'{f}{q}' for f in ('indice', 'corazon', 'anular', 'menique', 'pulgar') for q in (1, 2, 3)]:
        key = f'{name}.{side}'
        if key not in bs:
            continue
        b = arm.edit_bones.new(key)
        b.head, b.tail = bs[key]
        b.align_roll(palm_n[side])
        eb[name] = b
    eb['hand'].parent = eb['fore']
    for f in ('indice', 'corazon', 'anular', 'menique', 'pulgar'):
        if f + '1' in eb:
            eb[f + '1'].parent = eb['hand']
            eb[f + '2'].parent = eb[f + '1']
            eb[f + '3'].parent = eb[f + '2']
bpy.ops.object.mode_set(mode='OBJECT')
for ob in pieces:
    side = ob.name[-1]
    for gname, lst in weights[side].items():
        g = ob.vertex_groups.get(gname) or ob.vertex_groups.new(name=gname)
        for i, w in lst:
            if w > 1e-4:
                g.add([i], w, 'ADD')
    ob.parent = rig
    md = ob.modifiers.new('Armature', 'ARMATURE')
    md.object = rig
# Normal de la palma de cada mano (en Unity: hacia dónde se cierran los dedos).
for side in bones:
    h0, h1 = bones[side][f'hand.{side}']
    e = bpy.data.objects.new(f'palma_n.{side}', None)
    bpy.context.scene.collection.objects.link(e)
    e.location = (h0 + h1) / 2 + palm_n[side] * 0.05
    e2 = bpy.data.objects.new(f'palma.{side}', None)
    bpy.context.scene.collection.objects.link(e2)
    e2.location = (h0 + h1) / 2
    pieces.append(e); pieces.append(e2)
print('[BRAZOS] huesos:', len(arm.bones))

# ---- Agarre por contacto: la linterna (mismo grosor que en el juego) se apoya en la palma y cada dedo se cierra,
# falange a falange, hasta tocarla sin atravesarla. La pose resultante pasa a ser la de reposo (el juego ya la recibe
# cerrada; los huesos siguen ahí para animar los dedos).
R_T = 0.018                      # radio del cuerpo de la linterna (en Unity: escala 0,036)
A0, A1 = -0.07, 0.15             # tramo del cuerpo a lo largo del eje, desde el agarre
obR = next(o for o in pieces if o.name == 'brazo.R')
dg = bpy.context.evaluated_depsgraph_get()

def posed_verts():
    dg.update()
    ev = obR.evaluated_get(dg)
    m = ev.to_mesh()
    out = [v.co.copy() for v in m.vertices]
    ev.to_mesh_clear()
    return out

def axis_dist(p, g, ax):
    q = p - g
    t = q.dot(ax)
    return (q - ax * t).length, t

ax = (tip.location - grip.location).normalized()
nR = palm_n['R']

# 01-01-2027: dedos nuevos (mikel_dedos.py). Los huesos de antes confundían los dedos y al cerrar la mano la rompían.
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from mikel_dedos import Dedos, ORDEN, afina
obR.modifiers.remove(obR.modifiers['Armature'])
afina(obR)
WR, FD = bones['R']['hand.R'][0], (bones['R']['hand.R'][1] - bones['R']['hand.R'][0]).normalized()
# La palma de verdad: el plano de los dedos y la linterna (la de «palm_n» salía girada 46° porque el antebrazo la arrastraba).
_c = (ax - FD * ax.dot(FD)).normalized(); _n = _c.cross(FD); nR = palm_n['R'] = _n; bpy.data.objects['palma_n.R'].location = bpy.data.objects['palma.R'].location + _n * .05
DD = Dedos([v.co for v in obR.data.vertices], [tuple(e.vertices) for e in obR.data.edges], WR, FD, nR)
# Dónde cruza la linterna la palma, medido desde la muñeca: junto al arranque de los dedos, apoyada en la piel (01-01-2027).
_z = .5 * (V(DD.J['corazon'][0]) + V(DD.J['anular'][0]) - 2 * WR).dot(_c)
print('[AGARRE] linterna a', round(math.degrees(ax.angle(FD))), 'grados de los dedos; lado del pulgar', round(ax.dot(_c), 2))
grip.location = WR + FD * .084 + _c * _z - ax * ATRAS; tip.location = grip.location + ax * 0.15
G_, AX = np.array(grip.location), np.array(ax)
def libre(P, ids):      # distancia de la piel a la linterna (negativa: la atraviesa)
    q = P[ids] - G_; t = q @ AX; d = np.linalg.norm(q - np.outer(t, AX), axis=1) - R_T; z = (t > A0) & (t < A1); return d[z].min() if z.any() else 1.
ids = {k: np.nonzero(sum(DD.frac(k)) > .15)[0] for k in ORDEN}
fal = {k: [np.nonzero(DD.frac(k)[q] * (1 - (DD.frac(k)[q + 1] if q < 2 else 0)) > .75)[0] for q in range(3)] for k in ORDEN}      # la piel de cada falange
# Nudillo, doblez y punta de cada dedo: los que mejor rodean la linterna sin atravesarla (búsqueda del 01-01-2027, paso de 4-6°).
ang = {'indice': (6, 66, 20), 'corazon': (58, 36, 40), 'anular': (54, 24, 26), 'menique': (58, 6, 10)}
# El pulgar, por el otro lado: se busca el giro de la base (en dos ejes) y el doblez con los que la yema apoya en la linterna.
d1 = DD.dir['pulgar'][0]; mejor = None; yema = np.nonzero(DD.g['pulgar'] < .016)[0]; ej0 = DD.eje['pulgar']; otros = DD.dobla(ang, alisar=False); ind = ids['indice']
from mathutils.kdtree import KDTree
pu2 = np.nonzero(DD.frac('pulgar')[1] > .5)[0]; kd = KDTree(len(ind)); [kd.insert(otros[i], n) for n, i in enumerate(ind)]; kd.balance()
for gi in range(0, 360, 20):
    e1 = V(ej0) ; e1.rotate(Matrix.Rotation(math.radians(gi), 3, V(d1))); e1 = np.array(e1)
    for g1 in range(0, 64, 9):
        for g2 in (0, 15, 30, 45):
            P = DD.dobla({'pulgar': (g1, g2, g2 * .8)}, ejes={'pulgar': (e1, ej0, ej0)}, alisar=False); l = libre(P, pu2)
            if l < -.0010: continue
            y = P[yema]; t = (y.mean(0) - G_) @ AX; r = y.mean(0) - G_ - t * AX; choca = min(kd.find(y_)[2] for y_ in y[::6])
            lado = -float(r / np.linalg.norm(r) @ np.array(nR))      # la yema, enfrente de los dedos o encima, no en la palma
            c = libre(P, yema) * 260 + g1 * .012 + g2 * .008 + max(0, .010 - choca) * 400 + max(0, abs(t - ATRAS - .03) - .05) * 30 + lado * .5
            if mejor is None or c < mejor[0]: mejor = (c, e1, (g1, g2, g2 * .8), l, libre(P, yema), choca)
ang['pulgar'] = mejor[2]; EJ = {'pulgar': (mejor[1], ej0, ej0)}
print('[AGARRE]', {k: [round(x) for x in a] for k, a in ang.items()}, 'pulgar', [round(x * 1000, 1) for x in mejor[3:]])
P = DD.dobla(ang, ejes=EJ); print('[AGARRE] holgura mm', {k: round(float(libre(P, ids[k])) * 1000, 1) for k in ORDEN})
obR.data.vertices.foreach_set('co', P.astype('f').ravel()); obR.data.update()
# Huesos y pesos nuevos, ya en la mano cerrada (mismos nombres de siempre).
for g in list(obR.vertex_groups): 
    if g.name not in ('fore.R', 'hand.R'): obR.vertex_groups.remove(g)
WD, mano_ = DD.pesos(); gf, gh = obR.vertex_groups['fore.R'], obR.vertex_groups['hand.R']; nom = {k + str(q): obR.vertex_groups.new(name=f'{k}{q}.R') for k in ORDEN for q in (1, 2, 3)}
ante = [next((x.weight for x in v.groups if x.group == gf.index), 0.) for v in obR.data.vertices]
for i in range(len(P)):
    f = ante[i]; gh.add([i], float(max(0, mano_[i] * (1 - f))), 'REPLACE'); gf.add([i], f, 'REPLACE')
    for k, w in WD.items():
        if w[i] > 1e-3: nom[k].add([i], float(w[i] * (1 - f)), 'REPLACE')
bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active = rig; rig.select_set(True); bpy.ops.object.mode_set(mode='EDIT')
for k in ORDEN:
    for q in (1, 2, 3): b = arm.edit_bones[f'{k}{q}.R']; b.use_connect = False; b.head, b.tail = V(DD.Jp[k][q - 1]), V(DD.Jp[k][q]); b.align_roll(nR)
bpy.ops.object.mode_set(mode='OBJECT')
md = obR.modifiers.new('Armature', 'ARMATURE')
md.object = rig
# Marcas del espacio de la cámara: en Unity se gira el modelo para que «frente» y «arriba» coincidan con los de la cámara.
marks = []
for name, p in (('cam_frente', V((0, -0.1, 0))), ('cam_arriba', V((0, 0, 0.1)))):
    e = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(e)
    e.location = p
    marks.append(e)

if TEST:
    sc = bpy.context.scene
    for eng in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT'):
        try:
            sc.render.engine = eng
            break
        except TypeError:
            pass
    sc.render.resolution_x, sc.render.resolution_y = 1280, 720
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    sc.collection.objects.link(cam)
    sc.camera = cam
    cam.data.sensor_fit = 'VERTICAL'
    cam.data.angle = math.radians(70)
    cam.data.clip_start = 0.02
    cam.rotation_euler = V((0, -1, 0)).to_track_quat('-Z', 'Y').to_euler()
    l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN'))
    sc.collection.objects.link(l)
    l.data.energy = 3
    l.rotation_euler = (math.radians(60), 0, math.radians(20))
    wd = bpy.data.worlds.new('w'); sc.world = wd
    try:
        wd.use_nodes = True
        next(n for n in wd.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (0.05, 0.05, 0.06, 1)
    except Exception:
        pass
    # La linterna tal como la monta el juego: cuerpo (radio R_T, de A0 a A1) y cabezal.
    bpy.ops.mesh.primitive_cylinder_add(radius=R_T, depth=A1 - A0, location=grip.location + ax * ((A0 + A1) / 2))
    cyl = bpy.context.active_object
    cyl.rotation_euler = ax.to_track_quat('Z', 'Y').to_euler()
    bpy.ops.mesh.primitive_cylinder_add(radius=0.025, depth=0.025, location=grip.location + ax * 0.165)
    head = bpy.context.active_object
    head.rotation_euler = cyl.rotation_euler
    sc.render.filepath = os.path.join(MESHY, 'mikel_brazos_test.png')
    bpy.ops.render.render(write_still=True)
    # Primer plano de la mano (para revisar dedo a dedo) desde dos lados.
    for k, off in enumerate((V((0.10, 0.14, 0.10)), V((0.16, -0.06, -0.08)), V((-0.02, 0.10, -0.30)))):   # la 3.ª, desde abajo
        cam.location = grip.location + off
        cam.rotation_euler = (grip.location - cam.location).to_track_quat('-Z', 'Y').to_euler()
        cam.data.angle = math.radians(45)
        sc.render.filepath = os.path.join(MESHY, f'mikel_mano_cerca_{k}.png')
        bpy.ops.render.render(write_still=True)

if TEST:
    bpy.data.objects.remove(cyl, do_unlink=True)
    bpy.data.objects.remove(head, do_unlink=True)
bpy.ops.object.select_all(action='DESELECT')
for o in pieces + [grip, tip, rig] + marks:
    o.select_set(True)
os.makedirs(os.path.dirname(OUT), exist_ok=True)
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, object_types={'MESH', 'EMPTY', 'ARMATURE'}, apply_unit_scale=True, add_leaf_bones=False, bake_anim=False,
                         apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE')
print('[BRAZOS] exportado', OUT)
