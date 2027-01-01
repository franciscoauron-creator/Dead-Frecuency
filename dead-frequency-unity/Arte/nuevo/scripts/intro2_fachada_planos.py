from mathutils import Quaternion
# Planos de fuera (lo ejecuta intro_fachada.py). Siguen al segundo 65 de la cocina.
import math as mt
OUT, QUE, PCT = a[2], a[3], int(a[4]) if len(a) > 4 else 100; PAP = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\intro2'; PROPS = r'D:\Juego de cloud\dead-frequency-unity\Assets\Resources\Props'
FPS = 24; PLANOS = [('H', 0, 8), ('I', 8, 13), ('J', 13, 25)]; INI = {k: i for k, i, f in PLANOS}; FIN = {k: f for k, i, f in PLANOS}
exec(compile(open(AQUI + r'\intro2_comun.py', encoding='utf-8').read(), 'comun', 'exec')); exec(compile(open(AQUI + r'\intro2_figuras.py', encoding='utf-8').read(), 'figuras', 'exec')); exec(compile(open(AQUI + r'\intro2_mano_llave.py', encoding='utf-8').read(), 'mano_llave', 'exec'))
[scene.timeline_markers.remove(m) for m in list(scene.timeline_markers)]
H1 = next(o for o in bpy.data.objects if o.name.startswith('hoja_') and o.matrix_world.translation.y > vy); H2 = next(o for o in bpy.data.objects if o.name.startswith('hoja_') and o.matrix_world.translation.y < vy)
for o in (H1, H2): o.animation_data_clear(); o.rotation_euler = (0, 0, 0)
bpy.context.view_layer.update()
# la puerta que lleva ahora el juego (DFStationFixes.CinemaDoor): dos hojas acolchadas rojas con botones de latón y ojo de buey
for o in list(bpy.data.objects):
    if o.name.startswith(('entry_leaf', 'entry_rail', 'entry_stile', 'entry_pull')): bpy.data.objects.remove(o, do_unlink=True)
laton = bpy.data.materials['x_laton']; terc = material('x_terciopelo', (.075, .005, .010), .78, grime=.35, ao=False, bump=.25, bscale=140); vid = material('x_ojo', (.004, .005, .008), .08, grime=.1, ao=False)
def acolcha(m):      # rombos hundidos en las costuras, entre botón y botón (los botones van cada .2705 de ancho y .2467 de alto)
    nt = m.node_tree; N, L = nt.nodes, nt.links; sp = N.new('ShaderNodeSeparateXYZ'); L.new(N.new('ShaderNodeNewGeometry').outputs['Position'], sp.inputs[0]); M_ = lambda op, x, y=0.: math(N, L, op, x, y)
    y = M_('DIVIDE', M_('SUBTRACT', M_('ABSOLUTE', M_('SUBTRACT', sp.outputs[1], vy)), .6), .2705); z = M_('DIVIDE', M_('SUBTRACT', sp.outputs[2], .45), .4933)
    h = [M_('ABSOLUTE', M_('SINE', M_('MULTIPLY', M_('SUBTRACT', M_(op, y, z), .5), 3.14159265))) for op in ('ADD', 'SUBTRACT')]; h = M_('POWER', M_('MULTIPLY', h[0], h[1]), .38)
    b = next(n for n in N if n.type == 'BSDF_PRINCIPLED'); bu_ = N.new('ShaderNodeBump'); bu_.inputs['Strength'].default_value = 1; bu_.inputs['Distance'].default_value = .030; L.new(h, bu_.inputs['Height']); l = b.inputs['Normal'].links
    if l: L.new(l[0].from_socket, bu_.inputs['Normal'])
    L.new(bu_.outputs[0], b.inputs['Normal'])
acolcha(terc); neon = material('x_neon', (.6, .1, .06), .4, grime=0, ao=False, emit=(1., .30, .16), estr=7.)
for o in bpy.data.objects:
    if o.name.startswith('entry_sign_txt'): o.data.materials.clear(); o.data.materials.append(neon)
def pega(o, h): bpy.context.view_layer.update(); m = o.matrix_world.copy(); o.parent = h; o.matrix_world = m; return o
XF, HD, LW = ex + .0, 2.6, 1.19          # cara de fuera de la hoja, alto y ancho
for h, s in ((H1, 1), (H2, -1)):
    cy = vy + s * (LW / 2 + .005); pega(box('x_hoja', (.05, LW, HD - .02), (XF - .025, cy, HD / 2), terc, bevel=.006), h); pega(box('x_zocalo', (.006, LW - .02, .24), (XF + .002, cy, .13), laton), h)
    for i in range(8):
        for j in range(4 if i % 2 == 0 else 3):
            y, z = cy + (j - (1.5 if i % 2 == 0 else 1)) * LW / 4.4, .45 + i * (HD - .75) / 7.5
            if (abs(z - 1.65) < .26 and abs(y - cy) < .24) or (abs(z - 1.08) < .16 and abs(y - vy) < .3): continue
            pega(ell('x_boton', (.013, .013, .013), (XF, y, z), laton, seg=14), h)
    for k in range(39):
        z = .035 + (.03 + k * .025) * (HD - .09)
        for q in (-1, 1):
            y = cy + q * (LW / 2 - .035)
            if s == 1 and abs(y - vy) < .1 and abs(z - 1.08) < .14: continue
            pega(ell('x_clavo', (.007, .007, .007), (XF, y, z), laton, seg=10), h)
    pega(cyl('x_aro', .2, .024, (XF + .004, cy, 1.65), laton, rot=(0, radians(90), 0), bevel=.004), h); pega(cyl('x_cristal', .16, .02, (XF + .011, cy, 1.65), vid, rot=(0, radians(90), 0)), h)
    yt = vy + s * .24; pega(rod('x_tirador', (XF + .055, yt, .85), (XF + .055, yt, 1.35), .013, laton), h); [pega(rod('x_tir_s', (XF, yt, z), (XF + .055, yt, z), .009, laton), h) for z in (.9, 1.3)]
box('x_tapa', (.02, 2.6, 2.7), (ex - .09, vy, 1.35), material('x_negro2', (.001, .001, .001), 1, grime=0, ao=False)); dl = ex + .010 - lx; lx += dl
for n in ('x_escudo', 'x_bombin', 'x_ranura'): o = bpy.data.objects[n]; o.location.x += dl; pega(o, H1)
bpy.data.objects['x_escudo'].data.materials[0] = laton; bpy.data.objects['x_bombin'].data.materials[0] = bpy.data.materials[M['metal_dark'].name]
for h, s in ((H1, 1), (H2, -1)):
    for t, g in ((0, 0), (.5, 0), (2.9, 1)): clave(h, 'rotation_euler', fr('J', t), (0, 0, radians(-s * 84 * g)))
    clave(h, 'rotation_euler', fr('H', 0), (0, 0, 0))
# lluvia: rayas finas que caen en bucle, y salpicaduras en el suelo
import random; random.seed(3); gota = material('x_lluvia', (.5, .55, .6), .2, grime=0, ao=False, emit=(.55, .62, .75), estr=.10)
nt = gota.node_tree; N, L = nt.nodes, nt.links; out = N['Material Output']; mx = N.new('ShaderNodeMixShader'); cd_ = N.new('ShaderNodeCameraData'); mr = N.new('ShaderNodeMapRange'); [setattr(mr.inputs[i_], 'default_value', v_) for i_, v_ in ((1, 1.6), (2, 3.6), (3, 0.), (4, .30))]; L.new(cd_.outputs['View Distance'], mr.inputs[0]); L.new(mr.outputs[0], mx.inputs[0]); L.new(N.new('ShaderNodeBsdfTransparent').outputs[0], mx.inputs[1]); L.new(out.inputs[0].links[0].from_socket, mx.inputs[2]); L.new(mx.outputs[0], out.inputs[0])
AL, DUR = 8., 24     # altura del bloque y fotogramas por vuelta
bm = bmesh.new()
for i in range(5200):
    x, y, z = ex + random.uniform(2.2, 13), vy + random.uniform(-9, 9), random.uniform(0, AL); w, l = .0016, random.uniform(.12, .3)
    for dz in (0, AL): v = [bm.verts.new((x + q * .012, y + p * w, z + dz + q * l)) for p, q in ((-1, 0), (1, 0), (1, 1), (-1, 1))]; bm.faces.new(v)
ll = from_bm('lluvia', bm); ll.data.materials.append(gota); ll.visible_shadow = False
for n in range(fr('H', 0) - 1, fr('J', 12) + 1): ll.location = (0, 0, -AL * ((n % DUR) / DUR)); ll.keyframe_insert('location', frame=n)
bm = bmesh.new()
for i in range(420):
    x, y, r = ex + random.uniform(3.2, 12), vy + random.uniform(-6, 6), random.uniform(.012, .03); c = [bm.verts.new((x + r * cos(k * pi / 5), y + r * sin(k * pi / 5), .004)) for k in range(10)]; d = [bm.verts.new((x + r * .8 * cos(k * pi / 5), y + r * .8 * sin(k * pi / 5), .012)) for k in range(10)]
    for k in range(10): bm.faces.new((c[k], c[(k + 1) % 10], d[(k + 1) % 10], d[k]))
sal = from_bm('salpica', bm); sal.data.materials.append(gota); sal.visible_shadow = False
for n in range(fr('H', 0) - 1, fr('J', 6), 2): sal.location = (random.uniform(-.5, .5), random.uniform(-.5, .5), 0); sal.rotation_euler = (0, 0, 0); sal.keyframe_insert('location', frame=n)
for o in (ll, sal):
    for fc in _curvas(o): [setattr(q, 'interpolation', 'LINEAR' if o is ll else 'CONSTANT') for q in fc.keyframe_points]
    if o is ll:     # al dar la vuelta, salto
        for fc in _curvas(o):
            ks = list(fc.keyframe_points)
            for q, r in zip(ks, ks[1:]):
                if r.co.y > q.co.y + 1: q.interpolation = 'CONSTANT'
# niebla fina en la calle para que se vea el haz de la farola
nb = bpy.data.materials.new('x_niebla'); nb.use_nodes = True; nn = nb.node_tree.nodes; nn.clear(); vo = nn.new('ShaderNodeVolumeScatter'); vo.inputs['Density'].default_value = .009; vo.inputs['Color'].default_value = (.8, .88, 1, 1); nb.node_tree.links.new(vo.outputs[0], nn.new('ShaderNodeOutputMaterial').inputs['Volume']); nbo = box('x_nb', (26, 60, 16), (ex + 13.4, vy, 7.9), nb)
# llave en la mano
llave = llave_vieja(material('x_niquel', (.62, .52, .34), .42, .75, grime=.15, ao=False)); mk = mano_llave('mano_mikel'); mk.parent = llave
K = V(lx + .028, vy + .075, 1.05); LL = .072      # boca del bombín y largo de la llave; la mano y la llave se mueven como una sola pieza
R0L = Matrix(((-1, 0, 0), (0, 0, -1), (0, -1, 0)))    # la llave apunta a la puerta, la palma abajo y el pulgar a la izquierda
for t, d, lado, g in ((0, .17, .05, -8), (1.35, .012, .0, 0), (1.7, .010, 0, 0), (2.35, -.030, 0, 0), (2.6, -.030, 0, 0), (3.7, -.030, 0, 56), (5, -.030, 0, 56)):
    f = fr('I', t); clave(llave, 'location', f, K + V(d + LL, lado, -.35 * lado)); llave.rotation_mode = 'QUATERNION'; q_ = (Matrix.Rotation(radians(-g), 3, 'X') @ R0L).to_quaternion(); q0_ = llave.get('_q'); q_ = -q_ if q0_ is not None and q_.dot(Quaternion(q0_)) < 0 else q_; llave['_q'] = list(q_); clave(llave, 'rotation_quaternion', f, q_)      # mismo signo que la clave anterior: si no, la mano da una vuelta entera en un fotograma
# la etiqueta cuelga de la anilla también aquí: es la misma llave que la del buzón
exec(compile(open(AQUI + r'\intro2_etiqueta.py', encoding='utf-8').read(), 'etiqueta', 'exec')); _AI, _MI = {}, {}; _co = np.array([v.co for v in mk.data.vertices]); _ml = llave.matrix_world.inverted() @ mk.matrix_world; _co = (_co @ np.array(_ml.to_3x3()).T + np.array(_ml.to_translation())); _co = _co[np.random.default_rng(1).permutation(len(_co))[:14000]]
for n in range(fr('I', 0), fr('I', 5) + 1):
    scene.frame_set(n); M_ = llave.matrix_world.copy(); _MI[n] = np.array(M_); u_ = M_.to_3x3().transposed() @ V(0, 0, -1); u_.z = 0; u_.normalize(); _AI[n] = M_ @ V(u_.x * .0112, u_.y * .0087, 0)
def _ancla_i(n): a_ = int(n); return _AI[a_].lerp(_AI[min(a_ + 1, fr('I', 5))], n - a_)
def _mano_i(n): a_ = int(n); k_ = n - a_; m_ = _MI[a_] * (1 - k_) + _MI[min(a_ + 1, fr('I', 5))] * k_; return _co @ m_[:3, :3].T + m_[:3, 3]
AR_E, ET_E = etiqueta(_ancla_i, fr('I', 0), fr('I', 5), _ancla_i(fr('I', 0)), V(.25, -.2, -1), material('x_acero', (.6, .6, .6), .3, 1, ao=False), material('x_tinta', (.02, .02, .022), .6, grime=.2, ao=False), cara=lambda n: V(1, -.75, 0), mano_=_mano_i, cajas=[((lx - .2, vy - .6, .4), (lx + .012, vy + .7, 1.6))])
visible(hijos(llave) + hijos(AR_E) + hijos(ET_E), 'I')
# cámaras
def paso(t, amp=.009): return V(0, .006 * mt.sin(t * 5.4), amp * abs(mt.sin(t * 5.4)))
tgt = V(vx, vy + VD / 2, 1.45)
ch = camara('H', [(0, (ex + 12.6, vy - .5, 1.62)), (8, (ex + 6.2, vy + .1, 1.62))], [(0, (ex - 2, vy + 1.4, 4.6)), (3, (ex - 1, vy + .8, 3.3)), (8, (ex, vy, 2.3))], 22, f=8)
ci = camara('I', [(0, (ex + .46, vy - .13, 1.29)), (5, (ex + .39, vy - .09, 1.245))], [(0, (lx + .02, vy + .095, 1.045))], 34, f=4, vaiven=.0015)
cj = camara('J', [(0, (ex + 1.7, vy + .05, 1.62)), (1.6, (ex + 1.5, vy + .03, 1.62)), (7.5, (vx + .6, vy, 1.62)), (12, (vx, vy, 1.62))], [(0, (ex - 4, vy, 1.6)), (5, (vx - 4, vy + .3, 1.65)), (9.5, tuple(tgt)), (12, tuple(tgt))], 24, f=8, vaiven=.004)
for c, k, t0, t1 in ((ch, 'H', 0, 8), (cj, 'J', 1.6, 7)):
    for fc in _curvas(c):
        if fc.data_path != 'location': continue
        for q in fc.keyframe_points:
            t = (q.co.x - fr(k, 0)) / FPS
            if t0 <= t <= t1: q.co.y += paso(t)[fc.array_index] * min(1, (t - t0) * 2, (t1 - t) * 2)
pf = light('x_pasillo', 'AREA', (vx, vy + VD / 2 + 1.6, 2.6), 110, (.75, .88, 1), size=.15, size_y=1.2); vf = light('x_vest', 'AREA', (vx, vy, 3.1), 190, (.62, .78, 1), size=2.2); lin = light('x_linea', 'SPOT', (ex + 1.4, vy, 1.7), 0, (1, .92, .8), rot=(0, radians(90), 0), size=.03, spot=50, blend=.6)
il = light('x_mano', 'AREA', (ex + .7, vy + .75, 1.75), 5, (1, .80, .68), size=.35); aim(il, K); ib = light('x_mano2', 'AREA', (ex + .8, vy - .8, 1.7), 3, (.5, .65, 1), size=.4); aim(ib, K)
for l in (il, ib):
    v = l.data.energy
    for k, e in (('H', 0), ('I', v), ('J', 0)): l.data.energy = e; l.data.keyframe_insert('energy', frame=fr(k, 0))
    for fc in _curvas(l.data): [setattr(q, 'interpolation', 'CONSTANT') for q in fc.keyframe_points]
EXPO = {'H': 1.25, 'I': .6, 'J': 1.75}
_e = open(AQUI + r'\intro2_estudio.py', encoding='utf-8').read(); _i = _e.index('def graba('); _j = _e.index('def velo('); import time; GUI = AQUI + '\\'
def corre(f): exec(compile(open(GUI + f, encoding='utf-8').read(), f, 'exec'), globals())
exec(compile(_e[_i:_j].replace("scene.camera = [m.camera for m in sorted(scene.timeline_markers, key=lambda m: m.frame) if m.frame <= f][-1]", "mk_ = [m for m in sorted(scene.timeline_markers, key=lambda m: m.frame) if m.frame <= f][-1]; scene.camera = mk_.camera; scene.view_settings.exposure = EXPO[mk_.name]"), 'graba', 'exec')); graba(1.)
