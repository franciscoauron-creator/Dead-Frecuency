# Final malo (02-01-2027): cocina, pasillo y cuerpos. Carga el decorado de la intro (intro2_*.py) sin modificarlo y quita lo que aquí no va.
# blender -b --python final1_X.py -- <papeles> <salida> [fotogramas] [porcentaje]
import sys, os
GUI = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts' + '\\'
def lee(f): return open(GUI + f, encoding='utf-8').read()
def corre_txt(x, n): exec(compile(x, n, 'exec'), globals())
def trozo(x, a, b): i = x.index(a); return x[i:x.index(b, i)]
_c = lee('intro2_cocina.py'); _c = _c[:_c.index('from mathutils import Quaternion')]
_l = next(l for l in _c.splitlines() if l.startswith('PLANOS = ')); _c = _c.replace(_l, 'PLANOS = ' + repr(PLANOS_)).replace('101 * FPS', 'int(PLANOS[-1][2] + 1) * FPS').replace("fr('D', .4), fr('D', 3.6)", '0, 0')
corre_txt(_c, 'cocina')
from mathutils import Quaternion, Euler
corre_txt(lee('intro2_figuras.py'), 'figuras')
_p = lee('intro2_cocina_planos.py'); corre_txt(trozo(_p, 'def RFS', 'ESC = .93'), 'rfs')
corre_txt(trozo(_p, "for d in (-1, 1): box('g_muro'", 'exec(compile'), 'pasillo'); corre_txt(trozo(_p, 'HJ = V(PX', 'def G_PUERTA'), 'hoja')
# ------------------------------------------------------------------ cuerpos: los de la intro, que además se sientan, se caen y llevan cada uno su escala
_m = lee('intro2_madre.py'); _a = "M = Matrix.Translation(p) @ Matrix.Rotation(radians(giro), 4, 'Z'); s.r.rotation_mode = 'XYZ'; clave(s.r, 'location', f, p); clave(s.r, 'rotation_euler', f, (0, 0, radians(giro))); s.M = M"
assert _a in _m; _m = _m.replace(_a, "M = Matrix.Translation(p) @ Matrix.Rotation(radians(giro), 4, 'Z') @ s.raiz; s.r.rotation_mode = 'QUATERNION'; q_ = M.to_quaternion(); q_ = -q_ if s.qr and s.qr.dot(q_) < 0 else q_; s.qr = q_.copy(); clave(s.r, 'location', f, M.to_translation()); clave(s.r, 'rotation_quaternion', f, q_); s.M = M")
_b = "            LB_, LA_ = s.L[d]; D[K + 'Shoulder']"; assert _b in _m; _m = _m.replace(_b, "            if s.piernas: s.piernas(s, D, d, K, incl)\n" + _b).replace('ESC', 's.ESC').replace('class MadreMeshy(Madre):', 'class Cuerpo(Madre):\n    raiz = Matrix.Identity(4); piernas = None; qr = None; ESC = .93').replace('ejes_mano(o); e = ell', 'ejes_mano(o); e = ell')
corre_txt(_m, 'cuerpo')
ESC = .93
def rod_pie(s, D, K, mus, rod_, pie=0): D[K + 'UpLeg'] = D['Hips'] @ _T(s.P[K + 'UpLeg'], _E(*mus)); D[K + 'Leg'] = D[K + 'UpLeg'] @ _T(s.P[K + 'Leg'], _E(*rod_)); D[K + 'Foot'] = D[K + 'ToeBase'] = D[K + 'Leg'] @ _T(s.P[K + 'Foot'], _E(pie, 0, 0))
def sentado(s, D, d, K, incl): rod_pie(s, D, K, (-84 - incl * .45, d * 5, 0), (86, 0, 0), -2)
ALTO_SILLA = .475
def baja_sentado(c): return -(c.J['hip'].z - ALTO_SILLA - .085)
COD = lambda o, k: V(*o['centros'][k]); CEN = COD; mun = lambda o, k, punto, R: (V(*punto) - R @ CEN(o, k), R)
P_SUELTA, P_PUNO = SUELTA_(), PUNO()
def crea_madre():
    global GLB_MADRE, SC_M, KB
    GLB_MADRE = r'D:\Juego de cloud\meshy_modelos\intro\madre_esqueleto.glb'; SC_M, KB = 1.03, 1.25; c = Cuerpo(); c.ESC = .93; c.mat_puno = material('i_puno', (.040, .011, .013), .92, grime=.1, ao=False); lm = _mano_base()['lana']
    c.manos['R'] = hacer_mano('mm_der', {'suelta': P_SUELTA, 'puno': P_PUNO, 'plato': PINZA(.006), 'pomo': PINZA(.056)}, corte=-.014, mat=lm, escala=.93); c.manos['L'] = hacer_mano('mm_izq', {'suelta': P_SUELTA, 'puno': P_PUNO}, izquierda=True, corte=-.014, mat=lm, escala=.93); c.todo = c.partes + list(c.manos.values()) + [c.puno(o) for o in c.manos.values()]; return c
def crea_mikel():
    global GLB_MADRE, SC_M, KB
    GLB_MADRE = r'D:\Juego de cloud\meshy_modelos\mikel_rig\mikel_esqueleto.glb'; SC_M, KB = 1.0, 1.04; mk = mat_mikel(); c = Cuerpo(); c.ESC = .95; c.partes[0].name = 'mikel_c'; c.mat_puno = material('i_punom', (.012, .016, .030), .92, grime=.1, ao=False)
    c.manos['R'] = hacer_mano('mk_der', {'suelta': P_SUELTA, 'puno': P_PUNO, 'plato': PINZA(.006)}, corte=-.014, mat=mk, escala=.95); c.manos['L'] = hacer_mano('mk_izq', {'suelta': P_SUELTA, 'puno': P_PUNO}, izquierda=True, corte=-.014, mat=mk, escala=.95); c.todo = c.partes + list(c.manos.values()) + [c.puno(o) for o in c.manos.values()]; return c
# ------------------------------------------------------------------ grabación
def prepara(expo, muestras=96):
    global EXPO
    EXPO = expo; r = scene.render; r.engine = 'CYCLES'; cy = scene.cycles; p_ = bpy.context.preferences.addons['cycles'].preferences; p_.compute_device_type = 'OPTIX'; p_.get_devices()
    for d in p_.devices: d.use = d.type == 'OPTIX'
    cy.device = 'GPU'; cy.samples = muestras if PCT == 100 else 24; cy.use_adaptive_sampling = True; cy.adaptive_threshold = .02; cy.use_denoising = True; cy.denoiser = 'OPTIX'; cy.denoising_input_passes = 'RGB_ALBEDO_NORMAL'
    cy.max_bounces = 12; cy.diffuse_bounces = 3; cy.glossy_bounces = 4; cy.transmission_bounces = 12; cy.transparent_max_bounces = 32; cy.sample_clamp_indirect = 3; cy.caustics_reflective = cy.caustics_refractive = False; cy.blur_glossy = 1; r.use_persistent_data = True
    BG.inputs[0].default_value = (.002, .0025, .004, 1); r.resolution_x, r.resolution_y, r.resolution_percentage, r.fps = 1280, 720, PCT, FPS; r.use_motion_blur = PCT == 100; r.motion_blur_shutter = .4; r.motion_blur_position = 'START'; r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGB'; scene.frame_start, scene.frame_end = 1, int(PLANOS[-1][2] * FPS); os.makedirs(OUT, exist_ok=True)
ANTES = []      # lo que hay que recalcular en cada fotograma (el cable del teléfono)
def saca(f):
    import time; p = os.path.join(OUT, 'c_%04d.png' % f)
    if PCT == 100 and os.path.exists(p): return
    scene.frame_set(f); scene.camera = [m.camera for m in sorted(scene.timeline_markers, key=lambda m: m.frame) if m.frame <= f][-1]; k_ = [q for q, i, _ in PLANOS if i * FPS < f][-1]; scene.view_settings.exposure = EXPO.get(k_, .4); [g(f, k_) for g in ANTES]; scene.render.filepath = p; t0 = time.time(); bpy.ops.render.render(write_still=True); print('SEG', f, round(time.time() - t0, 1), flush=True)
def saltos(objs):      # al cambiar de plano nada se desliza
    ini = [fr(k, 0) for k in INI]
    for o in bpy.data.objects:
        if not (o.animation_data and o.animation_data.action): continue
        for fc in _curvas(o):
            if fc.data_path == 'hide_render': [setattr(q, 'interpolation', 'CONSTANT') for q in fc.keyframe_points]; continue
            if o in objs:
                ks = list(fc.keyframe_points)
                for q, r in zip(ks, ks[1:]):
                    if any(q.co.x < i <= r.co.x for i in ini): q.interpolation = 'CONSTANT'
def energia(l, **v):      # energía de una luz en cada plano
    for k in INI: l.data.energy = v.get(k, 0); l.data.keyframe_insert('energy', frame=fr(k, 0))
    for fc in _curvas(l.data): [setattr(q, 'interpolation', 'CONSTANT') for q in fc.keyframe_points]
def graba_ya():
    if '-' in QUE: [saca(f) for f in range(*(int(x) + i for i, x in enumerate(QUE.split('-'))))]
    elif QUE: [saca(int(x)) for x in QUE.split(',')]
