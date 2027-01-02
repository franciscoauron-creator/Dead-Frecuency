# Intro nueva (31-12-2026): la cocina y el portal, con trazado de rayos, modelos de Meshy y texturas propias. Mismos hechos y frases que Dialogos.md.
# blender -b --python intro_cocina.py -- <carpeta de papeles> <salida> [fotogramas sueltos: 60,200 | rango 1-240] [porcentaje]
# Planos (24 fps): A mesa · B periódico · C anuncio · D teléfono · E llamada · F buzón · G madre. Tabla PLANOS, en segundos.
import sys, os
a = sys.argv[sys.argv.index('--') + 1:]; PAP, OUT = a[0], a[1]; QUE = a[2] if len(a) > 2 else ''; PCT = int(a[3]) if len(a) > 3 else 100
WEB = r'D:\Juego de cloud\dead-frequency-web'; PROPS = r'D:\Juego de cloud\dead-frequency-unity\Assets\Resources\Props'
src = open(WEB + r'\blender\build_art.py', encoding='utf-8').read().split('# ----------------------------------------------------------------------------- main')[0]
sys.argv = ['x', '--', WEB, 'nada', '32']; exec(compile(src, 'build_art', 'exec'))
import math as mt, random
FPS = 24
PLANOS = [('A', 0, 8), ('B', 8, 19.5), ('D', 30, 41), ('E', 41, 49), ('F', 49, 56), ('G', 56, 65), ('C', 66, 80), ('K', 80, 90), ('T', 90, 97), ('V', 97, 101)]      # C, K, T y V: carta, cenas, teléfono callado y buzón vacío; su sitio en la película lo pone planos.json
INI = {k: i for k, i, f in PLANOS}; FIN = {k: f for k, i, f in PLANOS}
exec(compile(open(r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts\intro2_comun.py', encoding='utf-8').read(), 'comun', 'exec'))
random.seed(4)
TEX2 = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\intro2'; MZ = r'D:\Juego de cloud\meshy_modelos\intro2'
exec(compile(open(r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts\intro2_decorado.py', encoding='utf-8').read(), 'decorado', 'exec'))

# ------------------------------------------------------------------ materiales
azulejo = imagen_caja('i_azulejo', 'azulejo', 1.2, relieve=.004)
pared = pbr('i_pared', 'painted_plaster_wall', scale=.6, tint=(.95, .86, .66), val=.95, bump=.6)
suelo = pbr('i_suelo', 'terrazzo_tiles', scale=.85, val=.62, tint=(1, .93, .84), rough_add=-.12)
madera = pbr('i_madera', 'smoked_walnut_veneer', scale=2.4, val=.8, coord='object'); madera_v = de_pie(pbr('i_madera_v', 'smoked_walnut_veneer', scale=2.4, val=.75, coord='object')); pino = pbr('i_pino', 'wood_table_worn', scale=1.6, val=1.05, coord='object')
techo = pbr('i_techo', 'plastered_wall_02', scale=.5, val=.6)
hule = imagen_uv('i_hule', 'hule', relieve=.0012, capa=.12)
loza = material('i_loza', (.83, .81, .74), .16, grime=.05, ao=False, coat=.5)
filo = material('i_filo', (.12, .2, .42), .2, grime=0, ao=False)
sopa = material('i_sopa', (.52, .2, .045), .13, grime=.25, gscale=60, ao=False, bump=.3, bscale=70)
acero = material('i_acero', (.55, .55, .55), .22, 1., grime=.1, ao=False)
vidrio = cristal('i_vidrio', tinte=(.90, .94, .93), fino=True); agua = cristal('i_agua', tinte=(.95, .98, .99), fino=True); luna_v = cristal('i_luna', fino=True)
baquelita = material('i_tel', (.62, .57, .45), .32, grime=.12, ao=False, coat=.2)
oscuro = material('i_oscuro', (.02, .02, .022), .4, grime=0, ao=False)
negro = material('i_negro', (.004, .004, .005), .9, grime=0, ao=False)
noche = material('i_noche', (.01, .012, .02), .9, grime=0, ao=False, emit=(.03, .05, .1), estr=.5)
punto = material('i_farola', (0, 0, 0), .5, grime=0, ao=False, emit=(1, .55, .2), estr=14)
lana = pbr('i_lana', 'poly_wool_herringbone', scale=5, tint=(.6, .3, .42), val=.55, coord='object')
falda = material('i_falda', (.05, .052, .07), .85, grime=.2, ao=False, bump=.3, bscale=200)
pelo = material('i_pelo', (.33, .32, .31), .55, grime=.5, gscale=30, ao=False, bump=.9, bscale=45)
piel = material('i_piel', (.52, .32, .23), .5, grime=.05, ao=False, bump=.15, bscale=120)
laton = material('i_laton', (.62, .45, .18), .28, 1., grime=.35, ao=False)
chapa = pbr('i_chapa', 'green_metal_rust', scale=1.4, val=.7, tint=(.7, .75, .7), metal=.3)

# ------------------------------------------------------------------ la cocina (mesa en el origen; Mikel se sienta en -Y)
X0, X1, Y0, Y1, H = -2.3, 2.3, -2.2, 2.0, 2.6
box('suelo', (4.6, 4.2, .1), (0, -.1, -.05), suelo); box('techo', (4.6, 4.2, .1), (0, -.1, H + .05), techo)
VX, VZ, VW_, VH_ = -1.15, 1.62, 1.1, 1.0
muro = box('muro_n', (4.6, .14, H), (0, Y1 + .07, H / 2), pared); hueco = box('h1', (VW_, .6, VH_), (VX, Y1, VZ)); cut(muro, hueco)
PX = 1.55     # puerta al pasillo, a la derecha de la pared del fondo
h2 = box('h2', (.86, .6, 2.08), (PX, Y1, 1.04)); m2 = muro.modifiers.new('Cut2', 'BOOLEAN'); m2.object = h2; m2.solver = 'EXACT'; h2.hide_render = True
for nm, sz, lc in (('muro_o', (.14, 4.2, H), (X0 - .07, -.1, H / 2)), ('muro_e', (.14, 4.2, H), (X1 + .07, -.1, H / 2)), ('muro_s', (4.6, .14, H), (0, Y0 - .07, H / 2))): box(nm, sz, lc, pared)
zoc = box('zocalo_n', (3.42, .02, 1.1), (X0 + 1.71, Y1 - .01, .55), azulejo); box('listel', (3.42, .03, .035), (X0 + 1.71, Y1 - .015, 1.115), madera)
for x in (X0 + .01, X1 - .01): box('zocalo_l', (.02, 4.2, 1.1), (x, -.1, .55), azulejo); box('listel_l', (.03, 4.2, .035), (x, -.1, 1.115), madera)
for d in (-1, 1): box('marco_v', (.06, .1, VH_ + .1), (VX + d * VW_ / 2, Y1, VZ), madera_v, bevel=.006); box('jamba', (.07, .2, 2.12), (PX + d * .455, Y1 + .02, 1.06), madera_v, bevel=.006)
for z in (VZ - VH_ / 2, VZ + VH_ / 2): box('marco_h', (VW_ + .12, .12, .06), (VX, Y1, z), madera, bevel=.006)
box('mont', (.04, .06, VH_), (VX, Y1, VZ), madera_v); box('dintel', (.98, .2, .07), (PX, Y1 + .02, 2.12), madera, bevel=.006)
box('cristal', (VW_, .004, VH_), (VX, Y1 + .02, VZ), luna_v); box('cielo', (6, .02, 4), (VX, Y1 + 5, 1.5), noche)
for i in range(26): ell('luz_pueblo', (.02, .02, .02), (VX + random.uniform(-2.4, 2.4), Y1 + 4.6, .7 + random.uniform(0, .9)), punto, seg=8)
for i in range(70):  # gotas en el cristal
    r = random.uniform(.002, .006); ell('gota', (r, r * .5, r * random.uniform(1, 2.4)), (VX + random.uniform(-.52, .52), Y1 + .014, VZ + random.uniform(-.46, .46)), vidrio, seg=8)
visillos()
rod('barra', (VX - .75, Y1 - .07, VZ + .63), (VX + .75, Y1 - .07, VZ + .63), .011, laton)
muebles()
reloj, _ = import_model('wall_clock', (.22, Y1 - .04, 1.86), 0, height=.27)
# calendario con el 22 rodeado
box('calend', (.26, .006, .36), (.72, Y1 - .006, 1.74), material('i_cal', (.75, .72, .62), .8, grime=.15, ao=False)); box('calend_t', (.26, .008, .08), (.72, Y1 - .007, 1.88), material('i_calr', (.4, .05, .04), .6, grime=.1, ao=False))
text('c_mes', 'NOVIEMBRE 1991', (.72, Y1 - .013, 1.88), .026, material('i_blanco', (.8, .78, .7), .8, grime=0, ao=False), extrude=.0004)
for d in range(1, 31): i = d + 3; text('c_d', str(d), (.612 + (i % 7) * .036, Y1 - .0105, 1.80 - (i // 7) * .042), .021, oscuro, extrude=.0003)
CRUZ = {}       # los días que pasan se van tachando a boli
_rj = bpy.data.materials['i_calr']
for d in range(1, 12):
    i = d + 3; cx_, cz_ = .612 + (i % 7) * .036, 1.808 - (i // 7) * .042; CRUZ[d] = [rod('cruz', (cx_ - .012, Y1 - .0122, cz_ + q * .011), (cx_ + .012 + .001 * (d % 3), Y1 - .0122, cz_ - q * .011 + .001 * (d % 2)), .0010, _rj, seg=6) for q in (-1, 1)]
# mesa, hule, sillas y lámpara
mesa_puesta(); silla((0, .86), 0); silla((1.16, .05), -pi / 2)
lamp = empty('lampara', (0, .05, H)); rod('cable', (0, 0, 0), (0, 0, -.72), .004, oscuro, parent=lamp)
torno('pantalla', [(.03, -.70), (.05, -.72), (.12, -.78), (.21, -.87), (.215, -.88), (.205, -.875), (.115, -.785), (.02, -.72)], material('i_pant', (.32, .08, .05), .35, grime=.15, ao=False, coat=.4), (0, 0, 0), parent=lamp)
bomb = material('i_bomb', (1, .9, .7), .5, grime=0, ao=False, emit=(1, .62, .27), estr=22); ell('bombilla', (.036, .036, .046), (0, 0, -.83), bomb, parent=lamp)
lz = light('l_mesa', 'SPOT', (0, 0, -.86), 52, (1, .66, .34), size=.09, spot=138, blend=.7); lz.parent = lamp
lz2 = light('l_reb', 'POINT', (0, .1, 1.62), 26, (1, .6, .33), size=.35); light('l_techo', 'AREA', (0, 0, 2.5), 16, (1, .66, .42), size=2.4)
lv = light('l_vent', 'AREA', (VX, Y1 + .3, VZ), 26, (.42, .58, 1), rot=(radians(-90), 0, 0), size=1.1, size_y=1)
for f in range(1, 101 * FPS, 6): lamp.rotation_euler = (.018 * mt.sin(f / 31), .024 * mt.sin(f / 23 + 1), 0); lamp.keyframe_insert('rotation_euler', frame=f)

# platos: dos con sopa y el tercero vacío
Z = .756
def plato(n, x, y, lleno, vaso=True):
    torno(n, [(.07, 0), (.075, .003), (.085, .016), (.135, .026), (.137, .029), (.082, .021), (.07, .008), (.001, .007)], loza, (x, y, Z)); torus(n + '_f', .1345, .0018, (x, y, Z + .0288), filo)
    if lleno: fideos(n + '_s', x, y)
def cubiertos(x, y, giro):
    e = empty('cub', (x, y, Z), (0, 0, giro)); rod('cuchara_m', (.185, -.09, .004), (.185, .04, .006), .0034, acero, parent=e); ell('cuchara', (.021, .031, .006), (.185, .066, .006), acero, seg=20, parent=e)
def vaso(x, y, agua_=True):
    torno_cerrado('vaso', [(.0005, 0), (.027, 0), (.0285, .002), (.034, .10), (.0333, .1012), (.0325, .10), (.0268, .008), (.0005, .007)], vidrio, (x, y, Z + .0007)); torno_cerrado('vaso', [(.0005, .0068), (.0264, .0076), (.0304, .066), (.0300, .0657), (.0005, .0655)], agua, (x, y, Z + .0007)) if agua_ else None
plato('p_mikel', -.02, -.33, True); cubiertos(-.02, -.33, 0); vaso(.24, -.14)
plato('p_madre', .58, .03, True); cubiertos(.58, .03, pi / 2); vaso(.42, .24)
plato('p_vacio', 0, .32, False); cubiertos(0, .32, pi); vaso(-.24, .2)
meshy('pan', 'pan', (-.42, .02, Z + .0165), .5, alto=.105); servilleta(-.30, .36)
box('tabla', (.36, .22, .016), (-.42, .02, Z + .008), pino, rot=(0, 0, .5), bevel=.004)
# vaho de la sopa
def vaho(x, y, n):
    m = bpy.data.materials.new('i_vaho' + n); m.use_nodes = True; N = m.node_tree.nodes; L = m.node_tree.links; N.clear(); o = N.new('ShaderNodeOutputMaterial'); mx = N.new('ShaderNodeMixShader'); tr = N.new('ShaderNodeBsdfTransparent'); em = N.new('ShaderNodeEmission')
    em.inputs[0].default_value = (1, .75, .5, 1); em.inputs[1].default_value = .35; tc = N.new('ShaderNodeTexCoord'); mp = N.new('ShaderNodeMapping'); L.new(tc.outputs['UV'], mp.inputs[0]); mp.inputs['Scale'].default_value = (2.2, 1.5, 1); nz = N.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = 2; nz.inputs['Detail'].default_value = 3; nz.inputs['Distortion'].default_value = 1.2; L.new(mp.outputs[0], nz.inputs[0])
    for f in (1, 101 * FPS): mp.inputs['Location'].default_value = (0, -f / 60, f / 400); mp.inputs['Location'].keyframe_insert('default_value', frame=f)
    for fc in _curvas(m.node_tree): [setattr(k, 'interpolation', 'LINEAR') for k in fc.keyframe_points]
    s = N.new('ShaderNodeSeparateXYZ'); L.new(tc.outputs['UV'], s.inputs[0]); u, v = s.outputs[0], s.outputs[1]
    borde = math(N, L, 'MULTIPLY', math(N, L, 'MULTIPLY', u, math(N, L, 'SUBTRACT', 1, u)), 4); alto = math(N, L, 'MULTIPLY', math(N, L, 'MULTIPLY', v, math(N, L, 'SUBTRACT', 1, v)), 4)
    k = math(N, L, 'MULTIPLY', math(N, L, 'MULTIPLY', math(N, L, 'POWER', borde, 2), alto), math(N, L, 'MULTIPLY', math(N, L, 'SUBTRACT', nz.outputs[0], .45, clamp=True), 1.5)); L.new(k, mx.inputs[0]); L.new(tr.outputs[0], mx.inputs[1]); L.new(em.outputs[0], mx.inputs[2]); L.new(mx.outputs[0], o.inputs[0]); m.surface_render_method = 'BLENDED'
    h = hoja('vaho' + n, .16, .3, m, 1, 1, 0); h.location = (x, y, Z + .17); h.rotation_euler = (radians(90), 0, 0); h.visible_shadow = False; return h
VAHO = [vaho(-.02, -.33, '1'), vaho(.58, .03, '2')]

# ------------------------------------------------------------------ el teléfono de pared (modelo de la época)
TX, TZ = .96, 1.42; CUNA = V(0, -.0778, .010); HILO = V(.96, Y1 - .055, TZ - .140)      # dónde cuelga el auricular y de dónde sale el cable
tel = empty('tel', (.98 - .02, Y1 - .02, TZ)); visor = .0
rejilla = material('i_rejilla', (.1, .098, .09), .5, grime=.1, ao=False)
def malla_tel(archivo, alto, giro=0):      # malla de Meshy a su tamaño, centrada, para el teléfono
    antes = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=r'D:\Juego de cloud\meshy_modelos\intro' + '\\' + archivo + '.glb'); nu = [o for o in bpy.data.objects if o not in antes]; bpy.context.view_layer.update(); o = next(x for x in nu if x.type == 'MESH'); c = [o.matrix_world @ v.co for v in o.data.vertices]; lo, hi = V(*[min(p[i] for p in c) for i in range(3)]), V(*[max(p[i] for p in c) for i in range(3)]); k_ = alto / (hi.z - lo.z)
    me = o.data.copy(); me.transform(Matrix.Rotation(giro, 4, 'Z') @ Matrix.Scale(k_, 4) @ Matrix.Translation(-(lo + hi) / 2) @ o.matrix_world); [bpy.data.objects.remove(x) for x in nu]; me.shade_smooth(); return me
TEL_B = malla_tel('telefono_base', .285); TEL_A = malla_tel('telefono_auricular', .228, pi); TEL_A.transform(Matrix.Translation((0, .0190 - max(v.co.y for v in TEL_A.vertices), 0))); TEL_A.materials.clear(); TEL_A.materials.append(baquelita)
t_b = bpy.data.objects.new('t_base', TEL_B); link(t_b); t_b.parent = tel; t_b.location = (0, .018 - max(v.co.y for v in TEL_B.vertices), 0)
for i in range(12): text('t_n', '123456789*0#'[i], (-.0312 + (i % 3) * .02555, -.0603, .0148 - (i // 3) * .0263), .0105, oscuro, extrude=.0002, parent=tel)
def auricular(nombre, mat=baquelita):     # el eje largo es Z; las bocinas miran a +Y. Modelo de Meshy; los agujeros, de verdad
    e = empty(nombre, (0, 0, 0)); o_ = bpy.data.objects.new(nombre + '_m', TEL_A); link(o_); o_.parent = e
    for d in (-1, 1):
        cyl(nombre + '_t', .0225, .004, (0, .0175, d * .083), rejilla, rot=(radians(90), 0, 0), parent=e, seg=40)
        for r, n in ((0, 1), (.007, 6), (.014, 12), (.0205, 18)):
            for i in range(n): cyl('a_h', .0017, .003, (r * cos(2 * pi * i / n), .0183, d * .083 + r * sin(2 * pi * i / n)), negro, rot=(radians(90), 0, 0), seg=10, parent=e)
    return e
colgado = auricular('aur_colgado'); colgado.parent = tel; colgado.location = CUNA
def rizo(a, b, caida, r=.0085, vueltas=46):  # puntos del cable rizado
    a, b = V(*a), V(*b); pts = []
    for i in range(vueltas * 10 + 1):
        s = i / (vueltas * 10); c = a.lerp(b, s) + V(0, 0, -caida * 4 * s * (1 - s)); w = 2 * pi * vueltas * s; t = (b - a + V(0, 0, -caida * 4 * (1 - 2 * s))).normalized(); u = t.cross(V(0, 1, .01)).normalized(); v = t.cross(u); pts.append(c + (u * cos(w) + v * sin(w)) * r)
    return pts
def muelle(nombre, a, b, caida, r=.0085, vueltas=46): return tubo(nombre, rizo(a, b, caida, r, vueltas), .0017, baquelita)
cable1 = muelle('cable_colgado', HILO, V(.96, Y1 - .02, TZ) + CUNA + V(0, -.012, -.112), .3)
# timbre: el auricular vibra en dos tandas
for f in range(fr('D', .4), fr('D', 3.6)):
    t = (f - fr('D', .4)) / FPS; on = t % 1.7 < 1.0; colgado.location = CUNA + V(random.uniform(-.0012, .0012) if on else 0, 0, random.uniform(-.001, .001) if on else 0); colgado.keyframe_insert('location', frame=f)

from mathutils import Quaternion
exec(compile(open(r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts\intro2_figuras.py', encoding='utf-8').read(), 'figuras', 'exec'))
exec(compile(open(r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts\intro2_madre.py', encoding='utf-8').read(), 'madre', 'exec'))
exec(compile(open(r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts\intro2_cocina_planos.py', encoding='utf-8').read(), 'planos', 'exec'))
