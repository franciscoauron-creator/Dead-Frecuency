# Manos y madre de la intro (29-12-2026, segunda corrección de fran: «muchas partes se distorsionan» y «que la madre se mueva mucho más natural»).
# Manos: se parte de la postura de reposo del modelo (los huesos de los dedos rompen la malla) y se dobla cada dedo por distancia sobre la piel.
# Madre: un solo cuerpo con esqueleto; brazos de largo fijo resueltos hasta la muñeca, pasos con balanceo y cabeza que va por delante del cuerpo.
import numpy as np, heapq
# ------------------------------------------------------------------ manos. Ejes: +X dedos, +Y palma, +Z pulgar; origen en la muñeca
_MANO = {}
def _mano_base():
    if _MANO: return _MANO
    p, arm, mesh = mano('mano_molde', manga=True); bpy.context.view_layer.update()
    ev = mesh.evaluated_get(bpy.context.evaluated_depsgraph_get()).data; co = np.array([mesh.matrix_world @ v.co for v in ev.vertices])
    q = (co - np.array(R0)) @ np.array([F0, N0, F0.cross(N0)]).T; key = {}; rep = np.array([key.setdefault(tuple(np.round(c, 5)), i) for i, c in enumerate(q)]); ad = {}
    for e in mesh.data.edges:
        a_, b_ = int(rep[e.vertices[0]]), int(rep[e.vertices[1]])
        if a_ != b_: d_ = float(np.linalg.norm(q[a_] - q[b_])); ad.setdefault(a_, []).append((b_, d_)); ad.setdefault(b_, []).append((a_, d_))
    def geo(c):
        s = int(rep[np.argmin(np.linalg.norm(q - np.array(c), axis=1))]); D = {s: 0.}; h = [(0., s)]
        while h:
            d, u = heapq.heappop(h)
            if d > D[u]: continue
            for v, w in ad.get(u, ()):
                if d + w < D.get(v, 9) and d + w < .16: D[v] = d + w; heapq.heappush(h, (d + w, v))
        return np.array([D.get(int(r), 9.) for r in rep])
    mesh.modifiers.clear(); mesh.parent = None; mesh.matrix_world = Matrix.Identity(4); bpy.data.objects.remove(arm); bpy.data.objects.remove(p)
    if mesh.data.shape_keys: mesh.shape_key_clear()
    mesh.hide_render = True; m2 = bpy.data.materials['i_mano_mano_molde']; m2.name = 'i_piel_madre'
    _MANO.update(q=q, mesh=mesh, di=geo((.1571, -.011, .0326)), dp=geo((.0898, -.0075, .0629)), lana=m2); return _MANO
def postura(idx=(38, 58, 30), sep=.0042, pulgar=True, giro_pulgar=None):      # devuelve los puntos y el centro de la pinza
    b = _mano_base(); q, di, dp = b['q'], b['di'], b['dp']; r = q.copy()
    paso = lambda d, c, w: (lambda x: x * x * (3 - 2 * x))(np.clip((c + w - d) / (2 * w), 0, 1))
    rot = lambda eje, g: np.array(Matrix.Rotation(radians(g), 3, V(*eje)))
    def dobla(r, d, dist, ancho, eje, g, piv):
        k = np.clip((paso(d, dist, ancho) * 40).round().astype(int), 0, 40); out = r.copy()
        for n in range(1, 41):
            s = k == n; out[s] = (r[s] - piv) @ rot(eje, g * n / 40).T + piv
        return out
    for dist, ancho, g in ((.078, .016, idx[0]), (.047, .011, idx[1]), (.026, .008, idx[2])): r = dobla(r, di, dist, ancho, (0, 0, 1), g, r[np.abs(di - dist) < .004].mean(0))
    lado = r[np.abs(di - .036) < .006]; obj = lado.mean(0); obj[2] = lado[:, 2].max()
    if giro_pulgar: r = dobla(r, dp, .070, .022, giro_pulgar[0], giro_pulgar[1], r[np.abs(dp - .072) < .005].mean(0))
    elif pulgar:
        base_p = r[np.abs(dp - .072) < .005].mean(0); yema = r[dp < .020]; c = yema.mean(0); baja = c[2] - yema[:, 2].min(); meta = obj + np.array([-.002, 0, sep + baja])
        u, v = c - base_p, meta - base_p; eje = np.cross(u, v); ang = np.degrees(np.arccos(np.clip(np.dot(u, v) / np.linalg.norm(u) / np.linalg.norm(v), -1, 1))); r = dobla(r, dp, .070, .022, eje / np.linalg.norm(eje), ang, base_p)
    y_ = r[dp < .016].mean(0); org = np.array([y_[0] + .0035, y_[1] * .6 + obj[1] * .4, obj[2] + sep / 2]); return r, org
PINZA = lambda sep: postura(sep=sep); SUELTA_ = lambda: postura((10, 18, 12), pulgar=False, giro_pulgar=((0, 1, 0), 14))
PUNO = lambda: postura((42, 62, 48), pulgar=False, giro_pulgar=((.55, .75, -.2), 34))
def hacer_mano(nombre, posturas, izquierda=False, corte=None, mat=None, escala=1.):   # posturas: dict nombre -> (puntos, centro); la primera es la base
    b = _mano_base(); me = b['mesh'].data.copy(); o = link(bpy.data.objects.new(nombre, me)); ks = list(posturas); S = np.array([1, 1, -1 if izquierda else 1]) * escala
    me.vertices.foreach_set('co', (posturas[ks[0]][0] * S).astype('f').ravel()); me.update()
    if mat: me.materials.clear(); me.materials.append(mat)
    bpy.context.view_layer.objects.active = o; [x.select_set(False) for x in bpy.context.selected_objects]; o.select_set(True)
    try: bpy.ops.mesh.customdata_custom_splitnormals_clear()
    except RuntimeError: pass
    if izquierda: me.flip_normals()
    me.shade_smooth(); o.shape_key_add(name='base')
    for k in ks[1:]: sk = o.shape_key_add(name=k); sk.data.foreach_set('co', (posturas[k][0] * S).astype('f').ravel()); sk.value = 0
    if corte is not None:
        bm = bmesh.new(); bm.from_mesh(me); PA = V(PM.x, PM.y, PM.z * S[2] / escala) * escala; AA = V(AM.x, AM.y, AM.z * S[2] / escala); bmesh.ops.delete(bm, geom=[v for v in bm.verts if (v.co - PA).dot(AA) < -LM_ * escala], context='VERTS'); bm.to_mesh(me); bm.free()
    if corte is not None: bisagra(o, escala, izquierda)
    o.rotation_mode = 'QUATERNION'; o['centros'] = {k: [float(x) for x in posturas[k][1] * S] for k in ks}; return o
PM, AM = V(.0248, -.0168, -.0420), V(.715, -.210, .666).normalized()      # la manga de esa mano no sale recta: por dónde pasa la muñeca y hacia dónde va el brazo (medido en la malla)
def ejes_mano(o): z = -1 if o['izq'] else 1; return V(PM.x, PM.y, PM.z * z) * o['esc'], V(AM.x, AM.y, AM.z * z)
LM_ = .036       # manga que se queda la mano
def bisagra(o, escala, izquierda):      # la manga gira con el antebrazo (hueso «manga») y la piel con la mano; se corta a escuadra y se ciñe
    o['izq'], o['esc'] = int(izquierda), escala; P, A = ejes_mano(o); me = o.data; b = _mano_base(); n = len(me.vertices)
    q = np.empty(n * 3, 'f'); me.shape_keys.key_blocks[0].data.foreach_get('co', q); q = q.reshape(-1, 3); s = (q - np.array(P)) @ np.array(A); r = q - np.array(P) - np.outer(s, A); d = np.linalg.norm(r, axis=1)
    tela = np.ones(n, bool); im = next(x.image for x in b['lana'].node_tree.nodes if x.type == 'TEX_IMAGE' and 'base_color' in x.image.name); I = np.array(im.pixels[:], 'f').reshape(im.size[1], im.size[0], -1); uv = me.uv_layers.active.data
    for l in me.loops:
        u = uv[l.index].uv; c = I[min(im.size[1] - 1, int(u[1] % 1 * im.size[1])), min(im.size[0] - 1, int(u[0] % 1 * im.size[0]))]
        if c[0] - c[2] > .035 and c[0] > .25: tela[l.vertex_index] = False
    k = np.where(tela & (s < .03), np.minimum(1, (.031 + np.maximum(0, d - .029) * .3) / np.maximum(d, 1e-6)), 1)[:, None]; dif = r * (k - 1)
    for kb in me.shape_keys.key_blocks:
        c = np.empty(n * 3, 'f'); kb.data.foreach_get('co', c); kb.data.foreach_set('co', (c.reshape(-1, 3) + dif).astype('f').ravel())
    ad = bpy.data.armatures.new(o.name + '_b'); a_ = link(bpy.data.objects.new(o.name + '_b', ad)); bpy.context.view_layer.objects.active = a_; bpy.ops.object.mode_set(mode='EDIT')
    for h in ('manga', 'mano'): e = ad.edit_bones.new(h); e.head = P; e.tail = P + V(0, 0, .05)
    bpy.ops.object.mode_set(mode='OBJECT'); a_.parent = o; a_.pose.bones['manga'].rotation_mode = 'QUATERNION'; g1, g2 = o.vertex_groups.new(name='manga'), o.vertex_groups.new(name='mano')
    for i in range(n):
        x = 0 if tela[i] and s[i] < .03 else min(1, max(0, (s[i] + .012) / .034)); x = x * x * (3 - 2 * x)
        if x < 1: g1.add([i], 1 - x, 'REPLACE')
        if x > 0: g2.add([i], x, 'REPLACE')
    m = o.modifiers.new('Muneca', 'ARMATURE'); m.object = a_; m.use_deform_preserve_volume = True; o['bisagra'] = a_.name
def topa(o, R, ua, g):      # la mano no se aparta del antebrazo más de g grados
    v = R @ ejes_mano(o)[1]; a_ = v.angle(ua) - radians(g); return R if a_ <= 0 else Matrix.Rotation(a_, 3, v.cross(ua).normalized()) @ R
def dobla_manga(o, f, R, u):  # u: hacia dónde va el antebrazo
    a_ = bpy.data.objects[o['bisagra']]; b = a_.pose.bones['manga']; r = b.bone.matrix_local.to_3x3(); G = ejes_mano(o)[1].rotation_difference(R.transposed() @ u).to_matrix()
    b.rotation_quaternion = (r.transposed() @ G @ r).to_quaternion(); b.keyframe_insert('rotation_quaternion', frame=f)
def base_mano(f, n): return base(V(*f), V(*n))
_PIEL = {}
def alza(o, postura_, p, R, zt=.758, mx=.875, my=.525):      # sube la mano lo justo para que la piel se apoye en la mesa y no entre
    k = (o.name, postura_)
    if k not in _PIEL:
        n = len(o.data.vertices); kb = o.data.shape_keys.key_blocks; c = np.empty(n * 3, 'f'); (kb[postura_] if postura_ in kb else kb[0]).data.foreach_get('co', c); g = o.vertex_groups['mano'].index; m = np.zeros(n, bool)
        for v in o.data.vertices:
            for q in v.groups:
                if q.group == g and q.weight > .9: m[v.index] = True
        _PIEL[k] = c.reshape(-1, 3)[m]
    w = _PIEL[k] @ np.array(R).T + np.array(p); den = np.minimum(mx - np.abs(w[:, 0]), my - np.abs(w[:, 1])); x = np.clip(den / .03, 0, 1); return V(*p) + V(0, 0, max(0., float(((zt - w[:, 2]) * x).max())))
def cierra(o, frame, **v):                 # valores de las posturas en ese fotograma
    for k, x in v.items(): kb = o.data.shape_keys.key_blocks[k]; kb.value = x; kb.keyframe_insert('value', frame=frame)
def pon_mano(o, frame, punto, R, centro):  # la pinza (centro) en el punto, con la mano girada R
    q = R.to_quaternion(); a_ = o.get('_q')
    if a_ is not None and q.dot(Quaternion(a_)) < 0: q.negate()
    o['_q'] = list(q); W = V(*punto) - R @ V(*centro); o.location = W; o.rotation_quaternion = q; o.keyframe_insert('location', frame=frame); o.keyframe_insert('rotation_quaternion', frame=frame); return W

# ------------------------------------------------------------------ curvas de movimiento
def curva(l, t):        # pasa por las claves sin pararse en cada una; se para donde la clave se repite
    l = [(a_, V(*(tuple(p) + (0,) * (3 - len(p)))) if hasattr(p, '__len__') else V(p, 0, 0)) for a_, p in l]
    if t <= l[0][0]: return l[0][1].copy()
    if t >= l[-1][0]: return l[-1][1].copy()
    i = max(k for k in range(len(l)) if l[k][0] <= t); (t0, p0), (t1, p1) = l[i], l[i + 1]; h = t1 - t0
    def tan(k):
        if k in (0, len(l) - 1) or (l[k][1] - l[k - 1][1]).length < 1e-6 or (l[k + 1][1] - l[k][1]).length < 1e-6: return V(0, 0, 0)
        a_, b_ = (l[k][1] - l[k - 1][1]) / (l[k][0] - l[k - 1][0]), (l[k + 1][1] - l[k][1]) / (l[k + 1][0] - l[k][0]); return V(*[0 if x * y <= 0 else 2 * x * y / (x + y) for x, y in zip(a_, b_)])
    s = (t - t0) / h; m0, m1 = tan(i) * h, tan(i + 1) * h
    return p0 * (2 * s ** 3 - 3 * s ** 2 + 1) + m0 * (s ** 3 - 2 * s ** 2 + s) + p1 * (-2 * s ** 3 + 3 * s ** 2) + m1 * (s ** 3 - s ** 2)

# ------------------------------------------------------------------ la madre. De pie mira a -Y; su derecha es -X
LB, LA = .269, .250
J = {'hip': (0, 0, .95), 'sp': (0, .005, 1.08), 'ch': (0, .01, 1.22), 'nk': (0, .015, 1.40), 'hd': (0, .005, 1.47)}
def _T(p, R): return Matrix.Translation(V(*p)) @ R.to_4x4() @ Matrix.Translation(-V(*p))
def _E(x, y, z): return Euler((radians(x), radians(y), radians(z)), 'XYZ').to_matrix()
class Madre:
    def __init__(s):
        s.r = empty('MADRE', (0, 0, 0)); c = new_coll('MADRE_C'); CUR[0] = c; q = lambda n, sz, l, m, rot=(0, 0, 0): ell(n, sz, l, m, rot=rot)
        s.S0 = {d: V(d * .180, .005, 1.325) for d in (-1, 1)}; s.U = {d: V(d * .50, 0, -.866).normalized() for d in (-1, 1)}
        s.E0 = {d: s.S0[d] + s.U[d] * LB for d in (-1, 1)}; s.W0 = {d: s.E0[d] + s.U[d] * LA for d in (-1, 1)}
        q('rb', (.185, .125, .20), (0, .0, 1.13), lana); q('rb', (.185, .118, .13), (0, .010, 1.27), lana); q('rb', (.192, .145, .16), (0, .0, .96), lana); q('rb', (.150, .085, .07), (0, .015, 1.345), lana); q('rb', (.075, .070, .055), (0, .015, 1.395), lana)
        q('rb', (.15, .07, .10), (0, -.085, 1.21), lana)
        for d in (-1, 1):
            q('rb', (.066, .068, .070), tuple(s.S0[d] + V(-d * .012, 0, -.005)), lana); rod('rb', tuple(s.S0[d]), tuple(s.E0[d]), .060, lana, r2=.050); q('rb', (.050,) * 3, tuple(s.E0[d]), lana); rod('rb', tuple(s.E0[d]), tuple(s.W0[d] - s.U[d] * .004), .050, lana, r2=.038); q('rb', (.038,) * 3, tuple(s.W0[d] - s.U[d] * .014), lana)
        fal = torno('rf', [(.150, 1.0), (.186, .93), (.205, .80), (.222, .60), (.245, .40), (.215, .39)], falda, (0, 0, 0)); fal.scale = (1, .74, 1)
        [rod('rz', (d * .08, 0, .45), (d * .08, 0, .05), .042, falda, r2=.032) for d in (-1, 1)]; [box('rz', (.085, .23, .06), (d * .08, -.03, .03), oscuro, bevel=.02) for d in (-1, 1)]
        q('rc', (.048, .05, .08), (0, .012, 1.42), piel); q('rc', (.070, .084, .102), (0, -.012, 1.545), piel); q('rc', (.050, .050, .045), (0, -.040, 1.485), piel); q('rc', (.011, .020, .020), (0, -.098, 1.535), piel); [q('rc', (.010, .019, .027), (d * .071, .0, 1.540), piel) for d in (-1, 1)]
        q('rp', (.082, .090, .092), (0, .018, 1.580), pelo); q('rp', (.050, .044, .044), (0, .105, 1.625), pelo); torus('rp', .036, .008, (0, .078, 1.615), pelo, rot=(radians(70), 0, 0))
        bpy.context.view_layer.update(); _fuse(c, 'rb', ['rb'], .010, .004); _fuse(c, 'rc', ['rc'], .006, 0); CUR[0] = scene.collection
        ad = bpy.data.armatures.new('madre_arm'); s.arm = link(bpy.data.objects.new('madre_arm', ad)); bpy.context.view_layer.objects.active = s.arm; bpy.ops.object.mode_set(mode='EDIT')
        B = {'fal': ((0, 0, .95), (0, 0, .6)), 'hip': (J['hip'], J['sp']), 'sp': (J['sp'], J['ch']), 'ch': (J['ch'], J['nk']), 'nk': (J['nk'], J['hd']), 'hd': (J['hd'], (0, 0, 1.66))}
        for d, k in ((-1, 'R'), (1, 'L')): B['cl' + k] = ((d * .04, .01, 1.335), tuple(s.S0[d])); B['up' + k] = (tuple(s.S0[d]), tuple(s.E0[d])); B['fo' + k] = (tuple(s.E0[d]), tuple(s.W0[d]))
        for n, (h, t) in B.items(): e = ad.edit_bones.new(n); e.head, e.tail = h, t
        bpy.ops.object.mode_set(mode='OBJECT'); s.rest = {b.name: b.matrix_local.copy() for b in ad.bones}; s.quat = {}
        bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); s.partes = [o for o in c.objects if o.type == 'MESH' and not o.hide_render]
        for o in s.partes: me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); o.modifiers.clear(); o.data = me; me.shade_smooth()
        cuerpo = [o for o in s.partes if o.name.split('.')[0] == 'rb'][0]
        for o in s.partes:
            bpy.context.view_layer.update(); o.data.transform(o.matrix_world); o.parent = None; o.matrix_world = Matrix.Identity(4); o.data.update()
        s._pesos(cuerpo, B)
        for o in s.partes:
            n = o.name.split('.')[0]
            if o is cuerpo: pass
            elif n == 'rc':
                g1, g2 = o.vertex_groups.new(name='nk'), o.vertex_groups.new(name='hd')
                for v in o.data.vertices: w = sm((v.co.z - 1.415) / .07); g1.add([v.index], 1 - w, 'REPLACE'); g2.add([v.index], w, 'REPLACE')
            else: o.vertex_groups.new(name='hd' if n == 'rp' else 'fal').add(range(len(o.data.vertices)), 1, 'REPLACE')
            m = o.modifiers.new('Esq', 'ARMATURE'); m.object = s.arm; m.use_deform_preserve_volume = True; o.parent = s.r
        s.arm.parent = s.r; s.manos = {}; s.largos = []
    def _pesos(s, o, B):        # pesos por cercanía a cada hueso, suavizados sobre la malla
        co = np.array([v.co for v in o.data.vertices]); n = len(co); N = [k for k in B if k not in ('nk', 'hd', 'fal')] + ['nk']; D = []
        for k in N:
            a_, b_ = map(np.array, B[k]); ab = b_ - a_; t = np.clip(((co - a_) @ ab) / (ab @ ab), 0, 1); D.append(np.linalg.norm(co - (a_ + t[:, None] * ab), axis=1))
        D = np.array(D).T; rad = np.array([.16 if k in ('hip', 'sp', 'ch') else .09 if k[:2] == 'cl' else .06 for k in N]); W = np.zeros((n, len(N)))
        eje = {}
        for i, k in enumerate(N):       # el tronco se reparte por altura; el brazo, por su propio eje
            if k in ('hip', 'sp', 'ch'): lo, hi = {'hip': (-9, 1.08), 'sp': (1.08, 1.22), 'ch': (1.22, 9)}[k]; W[:, i] = np.clip((co[:, 2] - lo) / .10 + .5, 0, 1) * np.clip((hi - co[:, 2]) / .10 + .5, 0, 1)
        tr = W / np.maximum(W.sum(1, keepdims=True), 1e-9); W = tr.copy()
        for d, k in ((-1, 'R'), (1, 'L')):
            S, u = np.array(s.S0[d]), np.array(s.U[d]); a_ = (co - S) @ u; rad_ = np.linalg.norm(co - S - a_[:, None] * u, axis=1); lat = np.clip((co[:, 0] * d - .105) / .10, 0, 1); sm_ = lambda x: x * x * (3 - 2 * x)
            br = sm_(np.clip((a_ + .035) / .095, 0, 1)) * (rad_ < .085) * (co[:, 0] * d > .1); cl = sm_(lat) * sm_(np.clip((co[:, 2] - 1.20) / .10, 0, 1)) * .8; fo = sm_(np.clip((a_ - LB + .035) / .07, 0, 1))
            W *= (1 - cl)[:, None]; W[:, N.index('cl' + k)] += cl; W *= (1 - br)[:, None]; W[:, N.index('up' + k)] += br * (1 - fo); W[:, N.index('fo' + k)] += br * fo
        ed = np.array([e.vertices[:] for e in o.data.edges]); gr = np.maximum(np.bincount(ed.ravel(), minlength=n), 1)
        for _ in range(10):
            A = np.zeros_like(W); np.add.at(A, ed[:, 0], W[ed[:, 1]]); np.add.at(A, ed[:, 1], W[ed[:, 0]]); W = .5 * W + .5 * A / gr[:, None]
        W /= W.sum(1, keepdims=True)
        for i, k in enumerate(N):
            g = o.vertex_groups.new(name=k)
            for v in np.where(W[:, i] > .003)[0]: g.add([int(v)], float(W[v, i]), 'REPLACE')
    def _hueso(s, n, D, f):
        L_ = s.rest[n].inverted() @ D @ s.rest[n]; pb = s.arm.pose.bones[n]; q = L_.to_quaternion(); a_ = s.quat.get(n)
        if a_ and a_.dot(q) < 0: q.negate()
        s.quat[n] = q; pb.rotation_mode = 'QUATERNION'; pb.location = L_.to_translation(); pb.rotation_quaternion = q; pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
    def corta(s): s.quat = {}; s.fase = 0; s.ant = None
    def cuadro(s, f, t, pos, giro, incl=0, enc=0, cab=(0, 0, 0), hombro={}, manos={}, codo={}):
        # pos (x, y), giro en grados, incl: desde la cadera, enc: encorvar la espalda, cab: (baja, mira a los lados, ladea), manos: {lado: función(cuerpo) -> (punto, R, centro)}
        p = V(pos[0], pos[1], 0); a_ = getattr(s, 'ant', None); v = 0 if a_ is None else (p - a_).length * FPS; s.ant = p; s.vel = getattr(s, 'vel', 0) * .75 + .25 * v if a_ is not None else v
        s.fase = getattr(s, 'fase', 0) + v / FPS / .40 * pi; am = min(1, s.vel / .55); ph = s.fase; resp = mt.sin(t * 1.75)
        M = Matrix.Translation(p + V(0, 0, 0)) @ Matrix.Rotation(radians(giro), 4, 'Z'); s.r.rotation_mode = 'XYZ'; clave(s.r, 'location', f, p); clave(s.r, 'rotation_euler', f, (0, 0, radians(giro)))
        lado = .016 * mt.sin(ph) * am + .006 * mt.sin(t * .8) * (1 - am); D = {}
        D['hip'] = Matrix.Translation(V(lado, 0, -.010 * am + .011 * mt.cos(2 * ph) * am)) @ _T(J['hip'], _E(incl + 2.5 * am, 2.2 * mt.sin(ph) * am, 6 * mt.cos(ph) * am))
        D['fal'] = Matrix.Translation(D['hip'].to_translation() * 0 + V(lado, 0, 0)) @ _T(J['hip'], _E(-incl * .12 + 1.5 * mt.sin(ph + .6) * am, 1.5 * mt.sin(ph) * am, 7 * mt.cos(ph) * am))
        D['sp'] = D['hip'] @ _T(J['sp'], _E(enc * .45, -1.8 * mt.sin(ph) * am, -5 * mt.cos(ph) * am)); D['ch'] = D['sp'] @ _T(J['ch'], _E(enc * .55 - .7 * resp, -1.6 * mt.sin(ph) * am, -5 * mt.cos(ph) * am))
        D['nk'] = D['ch'] @ _T(J['nk'], _E(cab[0] * .4 - (incl + enc) * .25, cab[2] * .4, cab[1] * .4 + 2 * mt.cos(ph) * am)); D['hd'] = D['nk'] @ _T(J['hd'], _E(cab[0] * .6 - (incl + enc) * .2 + .5 * resp, cab[2] * .6, cab[1] * .6 + 2 * mt.cos(ph) * am)); s.D = D; s.M = M
        for d, k in ((-1, 'R'), (1, 'L')):
            sube = hombro.get(k, 0); D['cl' + k] = D['ch'] @ _T((d * .04, .01, 1.335), _E(0, -d * (sube + .8 * resp), 0)); S = M @ (D['cl' + k] @ s.S0[d]); Ry = M.to_3x3(); osc = -d * mt.cos(ph) * am
            colg = S + Ry @ V(d * .055, -.035 + .085 * osc, -.478 + .012 * abs(osc)); s.colg = (colg, Ry @ base_mano((d * .05, -.12 + .25 * osc, -1), (-d * 1, .25, 0))); W, R = manos[k](s) if k in manos else s.colg
            u = W - S; L_ = u.length; mx = LB + LA - .004
            if L_ > mx: s.largos.append((f, k, round(L_ - mx, 3))); u = u * (mx / L_); L_ = mx
            u.normalize(); c = (LB ** 2 + L_ ** 2 - LA ** 2) / (2 * LB * L_); cd_ = codo.get(k, (.45, .75, -.55)); po = Ry @ V(d * cd_[0], cd_[1], cd_[2]); po = (po - u * po.dot(u)).normalized(); El = S + u * (LB * c) + po * (LB * mt.sqrt(max(0, 1 - c * c))); W = S + u * L_
            Mi = M.inverted(); S_, E_, W_ = Mi @ S, Mi @ El, Mi @ W
            r0 = D['cl' + k].to_3x3(); r1 = (r0 @ s.U[d]).rotation_difference(E_ - S_).to_matrix() @ r0; r2 = (r1 @ s.U[d]).rotation_difference(W_ - E_).to_matrix() @ r1
            D['up' + k] = Matrix.Translation(S_) @ r1.to_4x4() @ Matrix.Translation(-s.S0[d]); D['fo' + k] = Matrix.Translation(E_) @ r2.to_4x4() @ Matrix.Translation(-s.E0[d])
            if k in s.manos: pon_mano(s.manos[k], f, W, R, (0, 0, 0))
        for n, m in D.items(): s._hueso(n, m, f)
        return D
def mezcla(claves, t, s):       # claves: (t, función(s) -> (muñeca, R)); entre dos claves va de una a otra sin tirones
    if t <= claves[0][0]: return claves[0][1](s)
    for (a_, fa), (b_, fb) in zip(claves, claves[1:]):
        if t <= b_:
            if fa is fb: return fa(s)
            x = sm((t - a_) / (b_ - a_)); (p, R), (q, T) = fa(s), fb(s); arco = V(0, 0, .035 * mt.sin(pi * x) * min(1, (q - p).length / .3)); return p.lerp(q, x) + arco, R.to_quaternion().slerp(T.to_quaternion(), x).to_matrix()
    return claves[-1][1](s)
COLG = lambda s: s.colg
