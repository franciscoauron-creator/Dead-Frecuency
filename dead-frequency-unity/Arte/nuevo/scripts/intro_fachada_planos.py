# Planos de fuera (lo ejecuta intro_fachada.py). Siguen al segundo 65 de la cocina.
import math as mt
OUT, QUE, PCT = a[2], a[3], int(a[4]) if len(a) > 4 else 100; PAP = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\intro'; PROPS = r'D:\Juego de cloud\dead-frequency-unity\Assets\Resources\Props'
FPS = 24; PLANOS = [('H', 65, 73), ('I', 73, 78), ('J', 78, 90)]; INI = {k: i for k, i, f in PLANOS}; FIN = {k: f for k, i, f in PLANOS}
exec(compile(open(AQUI + r'\intro_comun.py', encoding='utf-8').read(), 'comun', 'exec'))
[scene.timeline_markers.remove(m) for m in list(scene.timeline_markers)]
H1 = next(o for o in bpy.data.objects if o.name.startswith('hoja_') and o.matrix_world.translation.y > vy); H2 = next(o for o in bpy.data.objects if o.name.startswith('hoja_') and o.matrix_world.translation.y < vy)
for o in (H1, H2): o.animation_data_clear(); o.rotation_euler = (0, 0, 0)
bpy.context.view_layer.update()
for n in ('x_escudo', 'x_bombin', 'x_ranura'): o = bpy.data.objects[n]; m = o.matrix_world.copy(); o.parent = H1; o.matrix_world = m
for h, s in ((H1, 1), (H2, -1)):
    for t, g in ((0, 0), (.5, 0), (2.9, 1)): clave(h, 'rotation_euler', fr('J', t), (0, 0, radians(-s * 84 * g)))
    clave(h, 'rotation_euler', fr('H', 0), (0, 0, 0))
# lluvia: rayas finas que caen en bucle, y salpicaduras en el suelo
import random; random.seed(3); gota = material('x_lluvia', (.5, .55, .6), .2, grime=0, ao=False, emit=(.55, .62, .75), estr=.10)
nt = gota.node_tree; N, L = nt.nodes, nt.links; out = N['Material Output']; mx = N.new('ShaderNodeMixShader'); mx.inputs[0].default_value = .30; L.new(N.new('ShaderNodeBsdfTransparent').outputs[0], mx.inputs[1]); L.new(out.inputs[0].links[0].from_socket, mx.inputs[2]); L.new(mx.outputs[0], out.inputs[0]); gota.surface_render_method = 'BLENDED'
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
laton = bpy.data.materials['x_laton']; llave = empty('llave', (0, 0, 0)); torus('ll_a', .0125, .0026, (0, 0, 0), laton, parent=llave, seg=28); rod('ll_t', (.012, 0, 0), (.062, 0, 0), .0028, laton, parent=llave)
for dx, w in ((.046, .009), (.053, .012), (.060, .008)): box('ll_d', (.004, w, .0025), (dx, w / 2, 0), laton, parent=llave)
mk, mka, mkm = mano('mano_mikel'); CIE = {'indice': .5, 'corazon': .6, 'anular': .8, 'menique': .9}; dedos(mka, CIE, .4); HF, PF = (-.86, -.30, .22), (-.25, -.9, -.35); PZ = pinza(mk, mka, HF, PF)
K = V(lx + .072, vy + .075, 1.05)
for t, d, g in ((0, .20, 0), (1.5, .062, 0), (1.9, .06, 0), (2.5, .0, 0), (2.8, 0, 0), (3.4, 0, 80), (5, 0, 80)):
    f = fr('I', t); p = K + V(d, 0, -.2 * d); clave(llave, 'location', f, p); clave(llave, 'rotation_euler', f, (radians(90 - g), 0, pi)); q = V(*PF).normalized(); G = Matrix.Rotation(radians(-g * .38), 3, V(-1, 0, 0)); poner(mk, p + V(.006, 0, 0) - G @ PZ, G @ V(*HF), G @ q, f)
visible(hijos(llave) + [mkm], 'I')
# cámaras
def paso(t, amp=.009): return V(0, .006 * mt.sin(t * 5.4), amp * abs(mt.sin(t * 5.4)))
tgt = V(vx, vy + VD / 2, 1.45)
ch = camara('H', [(0, (ex + 12.6, vy - .5, 1.62)), (8, (ex + 6.2, vy + .1, 1.62))], [(0, (ex - 2, vy + 1.4, 4.6)), (3, (ex - 1, vy + .8, 3.3)), (8, (ex, vy, 2.3))], 22, f=8)
ci = camara('I', [(0, (ex + .62, vy - .10, 1.30)), (5, (ex + .50, vy - .06, 1.24))], [(0, (lx, vy + .075, 1.06))], 38, f=4, vaiven=.0015)
cj = camara('J', [(0, (ex + 1.7, vy + .05, 1.62)), (1.6, (ex + 1.5, vy + .03, 1.62)), (7.5, (vx + .6, vy, 1.62)), (12, (vx, vy, 1.62))], [(0, (ex - 4, vy, 1.6)), (5, (vx - 4, vy + .3, 1.65)), (9.5, tuple(tgt)), (12, tuple(tgt))], 24, f=8, vaiven=.004)
for c, k, t0, t1 in ((ch, 'H', 0, 8), (cj, 'J', 1.6, 7)):
    for fc in _curvas(c):
        if fc.data_path != 'location': continue
        for q in fc.keyframe_points:
            t = (q.co.x - fr(k, 0)) / FPS
            if t0 <= t <= t1: q.co.y += paso(t)[fc.array_index] * min(1, (t - t0) * 2, (t1 - t) * 2)
pf = light('x_pasillo', 'AREA', (vx, vy + VD / 2 + 1.6, 2.6), 110, (.75, .88, 1), size=.15, size_y=1.2); vf = light('x_vest', 'AREA', (vx, vy, 3.1), 190, (.62, .78, 1), size=2.2); lin = light('x_linea', 'SPOT', (ex + 1.4, vy, 1.7), 0, (1, .92, .8), rot=(0, radians(90), 0), size=.03, spot=50, blend=.6)
il = light('x_mano', 'AREA', (ex + .7, vy + .75, 1.75), 5, (1, .55, .5), size=.35); aim(il, K); ib = light('x_mano2', 'AREA', (ex + .8, vy - .8, 1.7), 3, (.5, .65, 1), size=.4); aim(ib, K)
for l in (il, ib):
    v = l.data.energy
    for k, e in (('H', 0), ('I', v), ('J', 0)): l.data.energy = e; l.data.keyframe_insert('energy', frame=fr(k, 0))
    for fc in _curvas(l.data): [setattr(q, 'interpolation', 'CONSTANT') for q in fc.keyframe_points]
# render
EXPO = {'H': 1.25, 'I': .6, 'J': 1.75}; r = scene.render
try: r.engine = 'BLENDER_EEVEE'
except TypeError: r.engine = 'BLENDER_EEVEE_NEXT'
ee = scene.eevee
for k, v in (('taa_render_samples', 40), ('use_shadows', True), ('use_raytracing', True), ('volumetric_tile_size', '8'), ('volumetric_end', 40.)):
    if hasattr(ee, k): setattr(ee, k, v)
r.resolution_x, r.resolution_y, r.resolution_percentage, r.fps = 1280, 720, PCT, FPS; r.use_motion_blur = False; r.use_border = False; r.film_transparent = False; r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGB'; os.makedirs(OUT, exist_ok=True)
def saca(f):
    p = os.path.join(OUT, 'c_%04d.png' % f)
    if PCT == 100 and os.path.exists(p): return
    scene.frame_set(f); mk_ = [m for m in sorted(scene.timeline_markers, key=lambda m: m.frame) if m.frame <= f][-1]; scene.camera = mk_.camera; scene.view_settings.exposure = EXPO[mk_.name]; r.filepath = p; bpy.ops.render.render(write_still=True)
if '-' in QUE: i, j = map(int, QUE.split('-')); [saca(f) for f in range(i, j + 1)]
else: [saca(int(x)) for x in QUE.split(',')]
print('intro fachada lista')
