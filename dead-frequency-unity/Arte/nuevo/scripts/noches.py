# Vídeos entre noches (30-12-2026). Cada noche tiene su archivo noche<N>.py con los planos; aquí, lo común y el render.
# blender -b --python noches.py -- <N> <salida> [fotogramas sueltos: 60,200 | rango 1-240] [porcentaje] [cpu]
# «cpu» saca pruebas con el procesador (Cycles, pocas muestras) cuando la gráfica está ocupada: agarres y encuadre, no la luz final.
import sys, os
a = sys.argv[sys.argv.index('--') + 1:]; NOCHE, OUT = a[0], a[1]; QUE = a[2] if len(a) > 2 else ''; PCT = int(a[3]) if len(a) > 3 else 100; CPU = 'cpu' in a
WEB = r'D:\Juego de cloud\dead-frequency-web'; PROPS = r'D:\Juego de cloud\dead-frequency-unity\Assets\Resources\Props'; AQUI = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts'; PAP = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\noches'
src = open(WEB + r'\blender\build_art.py', encoding='utf-8').read().split('# ----------------------------------------------------------------------------- main')[0]
sys.argv = ['x', '--', WEB, 'nada', '32']; exec(compile(src, 'build_art', 'exec'))
import math as mt, random
from mathutils import Quaternion
FPS = 24; random.seed(4)
def corre(f): exec(compile(open(AQUI + '\\' + f, encoding='utf-8').read(), f, 'exec'), globals())
fuente = open(AQUI + r'\noche%s.py' % NOCHE, encoding='utf-8').read(); exec(next(l for l in fuente.splitlines() if l.startswith('PLANOS =')))
INI = {k: i for k, i, f in PLANOS}; FIN = {k: f for k, i, f in PLANOS}; TOTAL = int(round(PLANOS[-1][2] * FPS)); EXPO = {}
corre('intro_comun.py')
madera = pbr('n_madera', 'smoked_walnut_veneer', scale=1.2, val=.7); acero = material('n_acero', (.55, .55, .55), .22, 1., grime=.1, ao=False); laton = material('n_laton', (.62, .45, .18), .28, 1., grime=.35, ao=False)
oscuro = material('n_oscuro', (.02, .02, .022), .4, grime=0, ao=False); negro = material('n_negro', (.004, .004, .005), .9, grime=0, ao=False); lana = falda = pelo = piel = oscuro
corre('intro_figuras.py')
def mat_mikel(): p, a_, m = mano('mano_tmp'); mt_ = m.data.materials[0]; [bpy.data.objects.remove(o, do_unlink=True) for o in (m, a_, p)]; return mt_
def RFS(f, s): s = V(*s).normalized(); f = V(*f); f = (f - s * f.dot(s)).normalized(); n = s.cross(f); return Matrix((f, n, s)).transposed()     # dedos hacia f y pulgar hacia s (mano derecha)
def yema(p): r, _ = p; return r, r[np.argmin(_mano_base()['di'])]        # misma postura, centrada en la punta del índice
def limpia_yema(o):      # la textura tiene un punto negro en la yema del índice: ahí ningún color baja del tono de la piel y no hay brillos ni relieve
    m = o.data.materials[0].copy(); o.data.materials.append(m); T = m.node_tree; P = next(n for n in T.nodes if n.type == 'BSDF_PRINCIPLED'); c = P.inputs['Base Color']; x = T.nodes.new('ShaderNodeMixRGB')
    x.blend_type = 'LIGHTEN'; x.inputs[0].default_value = 1; x.inputs[2].default_value = (.46, .25, .17, 1); T.links.new(c.links[0].from_socket, x.inputs[1]); T.links.new(x.outputs[0], c)
    [T.links.remove(l) for k in ('Metallic', 'Roughness', 'Normal') for l in list(P.inputs[k].links)]; P.inputs['Metallic'].default_value = 0; P.inputs['Roughness'].default_value = .6; di = _mano_base()['di']
    for f in o.data.polygons:
        if max(di[v] for v in f.vertices) < .024: f.material_index = 1
def linterna(nombre, k, origen, puntos, energia, ang=34, color=(1, .86, .66)):      # haz que recorre los puntos (segundo, punto) del plano k, con el pulso de una mano
    l = light(nombre, 'SPOT', (0, 0, 0), energia, color, size=.012, spot=ang, blend=.55); ult = None
    for n in range(fr(k, 0), fr(k, FIN[k] - INI[k])):
        t = (n - fr(k, 0)) / FPS; o = V(*origen) + V(mt.sin(t * 1.3), mt.sin(t * .9 + 1), mt.sin(t * 1.7 + 2)) * .006; p = curva(puntos, t) + V(mt.sin(t * 2.1) + .5 * mt.sin(t * 5.3), mt.sin(t * 1.7 + 1) + .5 * mt.sin(t * 4.7), 0) * .004
        q = (p - o).to_track_quat('-Z', 'Y'); q = -q if ult and q.dot(ult) < 0 else q; ult = q.copy(); l.rotation_mode = 'QUATERNION'; l.location = o; l.rotation_quaternion = q; l.keyframe_insert('location', frame=n); l.keyframe_insert('rotation_quaternion', frame=n)
    return l
exec(compile(fuente, 'noche' + NOCHE, 'exec'))

# ------------------------------------------------------------------ saltos entre planos y render
for o in bpy.data.objects:
    if o.animation_data and o.animation_data.action:
        for fc in _curvas(o):
            ks = list(fc.keyframe_points); ini = [fr(k, 0) for k in INI]
            for q, s_ in zip(ks, ks[1:]):
                if fc.data_path == 'hide_render' or any(q.co.x < i <= s_.co.x for i in ini): q.interpolation = 'CONSTANT'
r = scene.render
if CPU: r.engine = 'CYCLES'; scene.cycles.device = 'CPU'; scene.cycles.samples = 24; scene.cycles.max_bounces = 3; r.threads_mode = 'FIXED'; r.threads = 4
else:
    try: r.engine = 'BLENDER_EEVEE'
    except TypeError: r.engine = 'BLENDER_EEVEE_NEXT'
    for k, v in (('taa_render_samples', 48), ('use_shadows', True), ('use_raytracing', True), ('use_shadow_jitter_viewport', False), ('use_fast_gi', True), ('shadow_pool_size', '1024')):
        if hasattr(scene.eevee, k): setattr(scene.eevee, k, v)
BG.inputs[0].default_value = (.002, .0025, .004, 1)
r.resolution_x, r.resolution_y, r.resolution_percentage, r.fps = 1280, 720, PCT, FPS; r.use_motion_blur = PCT == 100; r.motion_blur_shutter = .4; r.motion_blur_position = 'START'
r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGB'; scene.frame_start, scene.frame_end = 1, TOTAL
os.makedirs(OUT, exist_ok=True)
def saca(f):
    p = os.path.join(OUT, 'c_%04d.png' % f)
    if PCT == 100 and os.path.exists(p): return
    scene.frame_set(f); mk = [m for m in sorted(scene.timeline_markers, key=lambda m: m.frame) if m.frame <= f][-1]; scene.camera = mk.camera; scene.view_settings.exposure = EXPO.get(mk.name, .5); r.filepath = p; globals().get('ANTES_DE_SACAR', lambda: None)() if mk.name == 'D' else None; bpy.ops.render.render(write_still=True)
if '-' in QUE: [saca(f) for f in range(*(int(x) + i for i, x in enumerate(QUE.split('-'))))]
elif QUE: [saca(int(x)) for x in QUE.split(',')]
print('noche', NOCHE, 'lista', TOTAL)
