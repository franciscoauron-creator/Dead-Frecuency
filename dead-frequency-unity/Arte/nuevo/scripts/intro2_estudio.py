# Lo que comparten los decorados de fuera de la cocina: arranque, materiales y grabación con trazado de rayos.
# blender -b --python intro2_X.py -- <papeles> <salida> [fotogramas] [porcentaje] [plano]
import sys, os
a = sys.argv[sys.argv.index('--') + 1:]; PAP, OUT = a[0], a[1]; QUE = a[2] if len(a) > 2 else ''; PCT = int(a[3]) if len(a) > 3 else 100; CUAL = a[4] if len(a) > 4 else ''
WEB = r'D:\Juego de cloud\dead-frequency-web'; PROPS = r'D:\Juego de cloud\dead-frequency-unity\Assets\Resources\Props'; GUI = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts' + '\\'
src = open(WEB + r'\blender\build_art.py', encoding='utf-8').read().split('# ----------------------------------------------------------------------------- main')[0]
sys.argv = ['x', '--', WEB, 'nada', '32']; exec(compile(src, 'build_art', 'exec'))
import math as mt, random, time
from mathutils import Quaternion
FPS = 24; TEX2 = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\intro2'; MZ = r'D:\Juego de cloud\meshy_modelos\intro2'
def corre(f): exec(compile(open(GUI + f, encoding='utf-8').read(), f, 'exec'), globals())
def planos(l): global PLANOS, INI, FIN; PLANOS = l; INI = {k: i for k, i, f in l}; FIN = {k: f for k, i, f in l}
planos([('A', 0, 1)]); corre('intro2_comun.py'); random.seed(4); corre('intro2_decorado.py')
acero = material('i_acero', (.55, .55, .55), .22, 1., grime=.1, ao=False); oscuro = material('i_oscuro', (.02, .02, .022), .4, grime=0, ao=False); negro = material('i_negro', (.004, .004, .005), .9, grime=0, ao=False)
laton = material('i_laton', (.62, .45, .18), .28, 1., grime=.35, ao=False); vidrio = cristal('i_vidrio', tinte=(.90, .94, .93), fino=True); luna_v = cristal('i_luna', fino=True); loza = material('i_loza', (.83, .81, .74), .16, grime=.05, ao=False, coat=.5)
hierro = material('i_hierro', (.018, .02, .02), .45, .6, grime=.3, ao=False); lana = falda = pelo = piel = oscuro
pino = pbr('i_pino', 'wood_table_worn', scale=1.6, val=1.05, coord='object'); madera = pbr('i_madera', 'smoked_walnut_veneer', scale=2.4, val=.8, coord='object'); madera_v = de_pie(pbr('i_madera_v', 'smoked_walnut_veneer', scale=2.4, val=.7, coord='object'))
def mundo(horizonte, cenit, fuerza=1., alto=.35):      # cielo en degradado, del horizonte hacia arriba
    w = scene.world; w.use_nodes = True; N, L = w.node_tree.nodes, w.node_tree.links; N.clear(); o = N.new('ShaderNodeOutputWorld'); b = N.new('ShaderNodeBackground'); g = N.new('ShaderNodeNewGeometry'); s = N.new('ShaderNodeSeparateXYZ'); L.new(g.outputs['Incoming'], s.inputs[0]); cr = N.new('ShaderNodeValToRGB'); L.new(math(N, L, 'MULTIPLY', s.outputs[2], -1), cr.inputs[0]); e = cr.color_ramp; e.elements[0].position = 0; e.elements[0].color = (*horizonte, 1); e.elements[1].position = alto; e.elements[1].color = (*cenit, 1)
    m = e.elements.new(alto * .4); m.color = (*[(x + y) / 2 for x, y in zip(horizonte, cenit)], 1); L.new(cr.outputs[0], b.inputs[0]); b.inputs[1].default_value = fuerza; L.new(b.outputs[0], o.inputs[0])
def graba(expo, muestras=96):
    r = scene.render; r.engine = 'CYCLES'; cy = scene.cycles; p_ = bpy.context.preferences.addons['cycles'].preferences; p_.compute_device_type = 'OPTIX'; p_.get_devices()
    for d in p_.devices: d.use = d.type == 'OPTIX'
    cy.device = 'GPU'; cy.samples = muestras if PCT == 100 else 24; cy.use_adaptive_sampling = True; cy.adaptive_threshold = .02; cy.use_denoising = True; cy.denoiser = 'OPTIX'; cy.denoising_input_passes = 'RGB_ALBEDO_NORMAL'
    cy.max_bounces = 10; cy.diffuse_bounces = 2; cy.glossy_bounces = 4; cy.transmission_bounces = 8; cy.transparent_max_bounces = 32; cy.sample_clamp_indirect = 3; cy.caustics_reflective = cy.caustics_refractive = False; cy.blur_glossy = 1; r.use_persistent_data = True
    r.resolution_x, r.resolution_y, r.resolution_percentage, r.fps = 1280, 720, PCT, FPS; r.use_motion_blur = PCT == 100; r.motion_blur_shutter = .4; r.motion_blur_position = 'START'; r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGB'; scene.frame_start, scene.frame_end = 1, int(max(FIN.values()) * FPS); os.makedirs(OUT, exist_ok=True); scene.view_settings.exposure = expo
    def saca(f):
        p = os.path.join(OUT, 'c_%04d.png' % f)
        if PCT == 100 and os.path.exists(p): return
        scene.frame_set(f); scene.camera = [m.camera for m in sorted(scene.timeline_markers, key=lambda m: m.frame) if m.frame <= f][-1]; r.filepath = p; t0 = time.time(); bpy.ops.render.render(write_still=True); print('SEG', f, round(time.time() - t0, 1), flush=True)
    if QUE.startswith(('rev', 'mira')): corre('intro2_comprueba.py'); return
    if '-' in QUE: [saca(f) for f in range(*(int(x) + i for i, x in enumerate(QUE.split('-'))))]
    elif QUE: [saca(int(x)) for x in QUE.split(',')]
def niebla(caja, color, fuerza, sigma):      # niebla de verdad, que espesa con la distancia: absorbe y repone su color; no corta el suelo como las láminas
    x0, x1, y0, y1, z0, z1 = caja; m = bpy.data.materials.new('niebla'); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; N.clear(); o = N.new('ShaderNodeOutputMaterial'); ab = N.new('ShaderNodeVolumeAbsorption'); ab.inputs['Color'].default_value = (0, 0, 0, 1); ab.inputs['Density'].default_value = sigma; em = N.new('ShaderNodeEmission'); em.inputs[0].default_value = (*color, 1); em.inputs[1].default_value = fuerza * sigma; s = N.new('ShaderNodeAddShader'); L.new(ab.outputs[0], s.inputs[0]); L.new(em.outputs[0], s.inputs[1]); L.new(s.outputs[0], o.inputs['Volume'])
    c = box('niebla', (x1 - x0, y1 - y0, z1 - z0), ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), m); c.visible_shadow = False; return c
def velo(nombre, w, h, loc, color, fuerza, densidad, rot=(radians(90), 0, 0), escala=(1.5, 1), vel=(.01, .002), dur=200, borde=True, contraste=.35):      # lámina de niebla o de humo que se deshace en los bordes
    m = bpy.data.materials.new(nombre); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; N.clear(); o = N.new('ShaderNodeOutputMaterial'); mx = N.new('ShaderNodeMixShader'); tr = N.new('ShaderNodeBsdfTransparent'); em = N.new('ShaderNodeEmission'); em.inputs[0].default_value = (*color, 1); em.inputs[1].default_value = fuerza
    tc = N.new('ShaderNodeTexCoord'); mp = N.new('ShaderNodeMapping'); L.new(tc.outputs['UV'], mp.inputs[0]); mp.inputs['Scale'].default_value = (*escala, 1); nz = N.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = 3; nz.inputs['Detail'].default_value = 5; L.new(mp.outputs[0], nz.inputs[0])
    for f in (1, dur): mp.inputs['Location'].default_value = (-vel[0] * f, -vel[1] * f, f / 600); mp.inputs['Location'].keyframe_insert('default_value', frame=f)
    for fc in _curvas(m.node_tree): [setattr(k, 'interpolation', 'LINEAR') for k in fc.keyframe_points]
    s = N.new('ShaderNodeSeparateXYZ'); L.new(tc.outputs['UV'], s.inputs[0]); u, v = s.outputs[0], s.outputs[1]; c4 = lambda x: math(N, L, 'MULTIPLY', math(N, L, 'MULTIPLY', x, math(N, L, 'SUBTRACT', 1, x)), 4); k = math(N, L, 'SUBTRACT', nz.outputs[0], contraste, clamp=True); k = math(N, L, 'MULTIPLY', k, densidad * 3)
    if borde: k = math(N, L, 'MULTIPLY', k, math(N, L, 'MULTIPLY', c4(u), c4(v)))
    else: k = math(N, L, 'MULTIPLY', k, math(N, L, 'SUBTRACT', 1, math(N, L, 'POWER', v, 2)))
    L.new(math(N, L, 'MINIMUM', k, .97), mx.inputs[0]); L.new(tr.outputs[0], mx.inputs[1]); L.new(em.outputs[0], mx.inputs[2]); L.new(mx.outputs[0], o.inputs[0]); q = hoja(nombre, w, h, m, 1, 1, 0); q.location = loc; q.rotation_euler = rot; q.visible_shadow = q.visible_diffuse = q.visible_glossy = False; return q
