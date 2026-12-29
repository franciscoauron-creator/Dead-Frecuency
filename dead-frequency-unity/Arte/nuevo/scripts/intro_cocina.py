# Intro, primera parte: la cocina y el portal, en 3D (29-12-2026). Mismos hechos y frases que Dialogos.md.
# blender -b --python intro_cocina.py -- <carpeta de papeles> <salida> [fotogramas sueltos: 60,200 | rango 1-240] [porcentaje]
# Planos (24 fps): A mesa · B periódico · C anuncio · D teléfono · E llamada · F buzón · G madre. Tabla PLANOS, en segundos.
import sys, os
a = sys.argv[sys.argv.index('--') + 1:]; PAP, OUT = a[0], a[1]; QUE = a[2] if len(a) > 2 else ''; PCT = int(a[3]) if len(a) > 3 else 100
WEB = r'D:\Juego de cloud\dead-frequency-web'; PROPS = r'D:\Juego de cloud\dead-frequency-unity\Assets\Resources\Props'
src = open(WEB + r'\blender\build_art.py', encoding='utf-8').read().split('# ----------------------------------------------------------------------------- main')[0]
sys.argv = ['x', '--', WEB, 'nada', '32']; exec(compile(src, 'build_art', 'exec'))
import math as mt, random
FPS = 24
PLANOS = [('A', 0, 8), ('B', 8, 19.5), ('C', 19.5, 30), ('D', 30, 41), ('E', 41, 49), ('F', 49, 56), ('G', 56, 65)]
INI = {k: i for k, i, f in PLANOS}; FIN = {k: f for k, i, f in PLANOS}
exec(compile(open(r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts\intro_comun.py', encoding='utf-8').read(), 'comun', 'exec'))
random.seed(4)

# ------------------------------------------------------------------ materiales
azulejo = pbr('i_azulejo', 'long_white_tiles', scale=1.1, tint=(.78, .84, .74), sat=.8, val=.8, rough_add=-.1)
pared = pbr('i_pared', 'painted_plaster_wall', scale=.6, tint=(.92, .74, .5), val=.75)
suelo = pbr('i_suelo', 'old_linoleum_flooring_01', scale=.7, val=.7)
madera = pbr('i_madera', 'smoked_walnut_veneer', scale=1.2, val=.8, coord='object')
techo = pbr('i_techo', 'plastered_wall_02', scale=.5, val=.6)
hule = pbr('i_hule', 'checkered_pavement_tiles', scale=2, val=.8) if False else material('i_hule', (.42, .1, .08), .42, pattern=p_checker(16), color2=(.62, .55, .42), grime=.12, ao=False)
loza = material('i_loza', (.83, .81, .74), .16, grime=.05, ao=False, coat=.5)
filo = material('i_filo', (.12, .2, .42), .2, grime=0, ao=False)
sopa = material('i_sopa', (.52, .2, .045), .13, grime=.25, gscale=60, ao=False, bump=.3, bscale=70)
acero = material('i_acero', (.55, .55, .55), .22, 1., grime=.1, ao=False)
vidrio = bpy.data.materials.new('i_vidrio'); vidrio.use_nodes = True; _b = vidrio.node_tree.nodes['Principled BSDF']
_n = vidrio.node_tree.nodes; _l = vidrio.node_tree.links; _t = _n.new('ShaderNodeBsdfTransparent'); _t.inputs[0].default_value = (.86, .9, .9, 1); _g = _n.new('ShaderNodeBsdfGlossy'); _g.inputs['Roughness'].default_value = .05
_w = _n.new('ShaderNodeLayerWeight'); _w.inputs[0].default_value = .18; _f = _n.new('ShaderNodeMath'); _f.operation = 'MULTIPLY_ADD'; _l.new(_w.outputs['Facing'], _f.inputs[0]); _f.inputs[1].default_value = .55; _f.inputs[2].default_value = .03; _x = _n.new('ShaderNodeMixShader'); _l.new(_f.outputs[0], _x.inputs[0]); _l.new(_t.outputs[0], _x.inputs[1]); _l.new(_g.outputs[0], _x.inputs[2]); _l.new(_x.outputs[0], _n['Material Output'].inputs[0]); vidrio.surface_render_method = 'BLENDED'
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
for d in (-1, 1): box('marco_v', (.06, .1, VH_ + .1), (VX + d * VW_ / 2, Y1, VZ), madera, bevel=.006); box('jamba', (.07, .2, 2.12), (PX + d * .455, Y1 + .02, 1.06), madera, bevel=.006)
for z in (VZ - VH_ / 2, VZ + VH_ / 2): box('marco_h', (VW_ + .12, .12, .06), (VX, Y1, z), madera, bevel=.006)
box('mont', (.04, .06, VH_), (VX, Y1, VZ), madera); box('dintel', (.98, .2, .07), (PX, Y1 + .02, 2.12), madera, bevel=.006)
box('cristal', (VW_, .008, VH_), (VX, Y1 + .02, VZ), vidrio); box('cielo', (6, .02, 4), (VX, Y1 + 5, 1.5), noche)
for i in range(26): ell('luz_pueblo', (.02, .02, .02), (VX + random.uniform(-2.4, 2.4), Y1 + 4.6, .7 + random.uniform(0, .9)), punto, seg=8)
for i in range(70):  # gotas en el cristal
    r = random.uniform(.002, .006); ell('gota', (r, r * .5, r * random.uniform(1, 2.4)), (VX + random.uniform(-.52, .52), Y1 + .014, VZ + random.uniform(-.46, .46)), vidrio, seg=8)
for d in (-1, 1):
    bm = bmesh.new(); n = 40; col = [[bm.verts.new((d * (.30 + .36 * i / n), .02 * mt.sin(i * 1.1), z)) for i in range(n + 1)] for z in (.62, -.6)]
    for i in range(n): bm.faces.new((col[0][i], col[0][i + 1], col[1][i + 1], col[1][i])).smooth = True
    o = from_bm('cortina', bm); place(o, (VX, Y1 - .07, VZ)); o.data.materials.append(pbr('i_cortina%d' % d, 'rough_linen', scale=2, tint=(.75, .6, .4), val=.6))
rod('barra', (VX - .75, Y1 - .07, VZ + .63), (VX + .75, Y1 - .07, VZ + .63), .011, laton)
# encimera con lo de siempre
box('mueble', (1.9, .5, .84), (X0 + .95, Y1 - .27, .42), pbr('i_mueble', 'painted_plaster_wall', scale=.7, tint=(.45, .55, .45), val=.6)); box('encimera', (1.94, .56, .04), (X0 + .96, Y1 - .28, .86), pbr('i_terr', 'terrazzo_tiles', scale=1.6, val=.7), bevel=.006)
for i in range(4): box('puertecilla', (.44, .02, .7), (X0 + .26 + i * .47, Y1 - .53, .44), MATS.get('x') or bpy.data.materials['i_mueble'], bevel=.008); ell('tirador', (.012, .015, .012), (X0 + .42 + i * .47, Y1 - .55, .62), laton, seg=12)
for nm, lc, rz, hh in (('vintage_electric_kettle', (X0 + .42, Y1 - .3, .88), .6, .24), ('tea_set_01', (X0 + 1.5, Y1 - .28, .88), .3, None), ('cassette_player', (X0 + 1.02, Y1 - .3, .88), .1, None)):
    try: import_model(nm, lc, rz, **({'height': hh} if hh else {}))
    except Exception as e: print('sin', nm, e)
reloj, _ = import_model('wall_clock', (.22, Y1 - .04, 1.86), 0, height=.27)
# calendario con el 22 rodeado
box('calend', (.26, .006, .36), (.72, Y1 - .006, 1.74), material('i_cal', (.75, .72, .62), .8, grime=.15, ao=False)); box('calend_t', (.26, .008, .08), (.72, Y1 - .007, 1.88), material('i_calr', (.4, .05, .04), .6, grime=.1, ao=False))
text('c_mes', 'NOVIEMBRE 1991', (.72, Y1 - .013, 1.88), .026, material('i_blanco', (.8, .78, .7), .8, grime=0, ao=False), extrude=.0004)
for d in range(1, 31): i = d + 3; text('c_d', str(d), (.612 + (i % 7) * .036, Y1 - .0105, 1.80 - (i // 7) * .042), .021, oscuro, extrude=.0003)
i = 22 + 3; torus('c_22', .018, .0016, (.612 + (i % 7) * .036, Y1 - .0115, 1.80 - (i // 7) * .042), bpy.data.materials['i_calr'], rot=(radians(90), 0, 0))
# mesa, hule, sillas y lámpara
mesa = box('mesa', (1.7, 1.0, .035), (0, 0, .7325), madera, bevel=.008); box('hule', (1.74, 1.04, .006), (0, 0, .753), hule, bevel=.002)
for sx in (-1, 1): box('hule_c', (.006, 1.04, .13), (sx * .87, 0, .69), hule); [box('pata', (.06, .06, .72), (sx * .76, sy * .42, .36), madera, bevel=.006) for sy in (-1, 1)]
for sy in (-1, 1): box('hule_f', (1.74, .006, .13), (0, sy * .52, .69), hule)
for lc, rz in (((0, .82, 0), 0), ((1.12, .05, 0), -pi / 2)): import_model('WoodenChair_01', lc, rz, height=.92)
lamp = empty('lampara', (0, .05, H)); rod('cable', (0, 0, 0), (0, 0, -.72), .004, oscuro, parent=lamp)
torno('pantalla', [(.03, -.70), (.05, -.72), (.12, -.78), (.21, -.87), (.215, -.88), (.205, -.875), (.115, -.785), (.02, -.72)], material('i_pant', (.32, .08, .05), .35, grime=.15, ao=False, coat=.4), (0, 0, 0), parent=lamp)
bomb = material('i_bomb', (1, .9, .7), .5, grime=0, ao=False, emit=(1, .62, .27), estr=22); ell('bombilla', (.036, .036, .046), (0, 0, -.83), bomb, parent=lamp)
lz = light('l_mesa', 'SPOT', (0, 0, -.86), 52, (1, .66, .34), size=.09, spot=138, blend=.7); lz.parent = lamp
lz2 = light('l_reb', 'POINT', (0, .1, 1.62), 26, (1, .6, .33), size=.35); light('l_techo', 'AREA', (0, 0, 2.5), 16, (1, .66, .42), size=2.4)
lv = light('l_vent', 'AREA', (VX, Y1 + .3, VZ), 26, (.42, .58, 1), rot=(radians(-90), 0, 0), size=1.1, size_y=1)
for f in range(1, 65 * FPS, 6): lamp.rotation_euler = (.018 * mt.sin(f / 31), .024 * mt.sin(f / 23 + 1), 0); lamp.keyframe_insert('rotation_euler', frame=f)

# platos: dos con sopa y el tercero vacío
Z = .756
def plato(n, x, y, lleno, vaso=True):
    torno(n, [(.07, 0), (.075, .003), (.085, .016), (.135, .026), (.137, .029), (.082, .021), (.07, .008), (.001, .007)], loza, (x, y, Z)); torus(n + '_f', .1345, .0018, (x, y, Z + .0288), filo)
    if lleno: torno(n + '_s', [(.001, .0), (.0835, .017), (.0835, .0185), (.001, .0185)], sopa, (x, y, Z))
def cubiertos(x, y, giro):
    e = empty('cub', (x, y, Z), (0, 0, giro)); rod('cuchara_m', (.185, -.09, .004), (.185, .04, .006), .0034, acero, parent=e); ell('cuchara', (.021, .031, .006), (.185, .066, .006), acero, seg=20, parent=e)
def vaso(x, y, agua=True):
    torno('vaso', [(.028, 0), (.034, .10), (.0325, .10), (.0265, .006), (.001, .006)], vidrio, (x, y, Z))
plato('p_mikel', -.02, -.33, True); cubiertos(-.02, -.33, 0); vaso(.24, -.14)
plato('p_madre', .58, .03, True); cubiertos(.58, .03, pi / 2); vaso(.42, .24)
plato('p_vacio', 0, .32, False); cubiertos(0, .32, pi); vaso(-.24, .2)
box('servilleta', (.11, .11, .004), (-.2, .36, Z + .002), loza, rot=(0, 0, .1), bevel=.001); ell('pan', (.13, .055, .045), (-.42, .02, Z + .04), pbr('i_pan', 'Cork002', scale=3, tint=(.8, .5, .25), val=.8, coord='object'), rot=(0, 0, .5))
box('tabla', (.34, .2, .015), (-.42, .02, Z + .008), madera, rot=(0, 0, .5), bevel=.004)
# vaho de la sopa
def vaho(x, y, n):
    m = bpy.data.materials.new('i_vaho' + n); m.use_nodes = True; N = m.node_tree.nodes; L = m.node_tree.links; N.clear(); o = N.new('ShaderNodeOutputMaterial'); mx = N.new('ShaderNodeMixShader'); tr = N.new('ShaderNodeBsdfTransparent'); em = N.new('ShaderNodeEmission')
    em.inputs[0].default_value = (1, .75, .5, 1); em.inputs[1].default_value = .35; tc = N.new('ShaderNodeTexCoord'); mp = N.new('ShaderNodeMapping'); L.new(tc.outputs['UV'], mp.inputs[0]); mp.inputs['Scale'].default_value = (2.2, 1.5, 1); nz = N.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = 2; nz.inputs['Detail'].default_value = 3; nz.inputs['Distortion'].default_value = 1.2; L.new(mp.outputs[0], nz.inputs[0])
    for f in (1, 65 * FPS): mp.inputs['Location'].default_value = (0, -f / 60, f / 400); mp.inputs['Location'].keyframe_insert('default_value', frame=f)
    for fc in _curvas(m.node_tree): [setattr(k, 'interpolation', 'LINEAR') for k in fc.keyframe_points]
    s = N.new('ShaderNodeSeparateXYZ'); L.new(tc.outputs['UV'], s.inputs[0]); u, v = s.outputs[0], s.outputs[1]
    borde = math(N, L, 'MULTIPLY', math(N, L, 'MULTIPLY', u, math(N, L, 'SUBTRACT', 1, u)), 4); alto = math(N, L, 'MULTIPLY', math(N, L, 'MULTIPLY', v, math(N, L, 'SUBTRACT', 1, v)), 4)
    k = math(N, L, 'MULTIPLY', math(N, L, 'MULTIPLY', math(N, L, 'POWER', borde, 2), alto), math(N, L, 'MULTIPLY', math(N, L, 'SUBTRACT', nz.outputs[0], .45, clamp=True), 1.5)); L.new(k, mx.inputs[0]); L.new(tr.outputs[0], mx.inputs[1]); L.new(em.outputs[0], mx.inputs[2]); L.new(mx.outputs[0], o.inputs[0]); m.surface_render_method = 'BLENDED'
    h = hoja('vaho' + n, .16, .3, m, 1, 1, 0); h.location = (x, y, Z + .17); h.rotation_euler = (radians(90), 0, 0); h.visible_shadow = False; return h
VAHO = [vaho(-.02, -.33, '1'), vaho(.58, .03, '2')]

# ------------------------------------------------------------------ el teléfono de pared (modelo de la época)
TX, TZ = 1.0 - .02, 1.42
tel = empty('tel', (.98 - .02, Y1 - .02, TZ)); visor = .0
box('t_base', (.19, .05, .235), (0, -.03, 0), baquelita, bevel=.018, parent=tel); box('t_frente', (.105, .02, .2), (.035, -.06, 0), baquelita, bevel=.008, parent=tel)
for i in range(12): box('t_tecla', (.021, .012, .016), (.008 + (i % 3) * .028, -.074, .045 - (i // 3) * .026), loza if i not in (9, 11) else oscuro, bevel=.003, parent=tel); text('t_n', '123456789*0#'[i], (.008 + (i % 3) * .028, -.0805, .045 - (i // 3) * .026), .0105, oscuro, extrude=.0002, parent=tel)
box('t_placa', (.08, .004, .022), (.035, -.071, .08), acero, parent=tel)
rejilla = material('i_rejilla', (.1, .098, .09), .5, grime=.1, ao=False)
def auricular(nombre, mat=baquelita):     # el eje largo es Z; las bocinas miran a +Y
    e = empty(nombre, (0, 0, 0)); cyl(nombre + '_m', .0155, .17, (0, -.017, 0), mat, sx=1.12, sy=.8, seg=40, parent=e)
    for d in (-1, 1):
        cyl(nombre + '_c', .031, .034, (0, 0, d * .083), mat, rot=(radians(90), 0, 0), bevel=.007, parent=e, seg=40); cyl(nombre + '_t', .0255, .004, (0, .0175, d * .083), rejilla, rot=(radians(90), 0, 0), parent=e, seg=40)
        for r, n in ((0, 1), (.007, 6), (.014, 12), (.0205, 18)):
            for i in range(n): cyl('a_h', .0017, .003, (r * cos(2 * pi * i / n), .0183, d * .083 + r * sin(2 * pi * i / n)), negro, rot=(radians(90), 0, 0), seg=10, parent=e)
    return e
colgado = auricular('aur_colgado'); colgado.parent = tel; colgado.location = (-.055, -.078, .005)
def rizo(a, b, caida, r=.0085, vueltas=46):  # puntos del cable rizado
    a, b = V(*a), V(*b); pts = []
    for i in range(vueltas * 10 + 1):
        s = i / (vueltas * 10); c = a.lerp(b, s) + V(0, 0, -caida * 4 * s * (1 - s)); w = 2 * pi * vueltas * s; t = (b - a + V(0, 0, -caida * 4 * (1 - 2 * s))).normalized(); u = t.cross(V(0, 1, .01)).normalized(); v = t.cross(u); pts.append(c + (u * cos(w) + v * sin(w)) * r)
    return pts
def muelle(nombre, a, b, caida, r=.0085, vueltas=46): return tubo(nombre, rizo(a, b, caida, r, vueltas), .0017, baquelita)
cable1 = muelle('cable_colgado', (.90, Y1 - .08, TZ - .11), (.905, Y1 - .10, TZ - .1), .3)
# timbre: el auricular vibra en dos tandas
for f in range(fr('D', .4), fr('D', 3.6)):
    t = (f - fr('D', .4)) / FPS; on = t % 1.7 < 1.0; colgado.location = (-.055 + (random.uniform(-.0012, .0012) if on else 0), -.078, .005 + (random.uniform(-.001, .001) if on else 0)); colgado.keyframe_insert('location', frame=f)

# ------------------------------------------------------------------ la madre: de espaldas o a contraluz, nunca la cara de cerca
def madre(nombre, brazo_tel=False, sin_brazo=0):   # sin_brazo: ese lado (-1/1) lo lleva aparte brazo_movil
    c = new_coll(nombre); CUR[0] = c; r = empty(nombre, (0, 0, 0))
    q = lambda n, s, l, m, rot=(0, 0, 0): ell(n, s, l, m, rot=rot, parent=r)
    q('rb', (.2, .125, .23), (0, 0, 1.12), lana); q('rb', (.215, .12, .13), (0, .012, 1.29), lana); q('rb', (.2, .15, .2), (0, 0, .92), lana); [q('rb', (.07, .075, .09), (d * .17, .01, 1.30), lana, (0, d * .5, 0)) for d in (-1, 1)]; q('rb', (.13, .1, .085), (0, .012, 1.385), lana)
    for d in (-1, 1):
        if d == sin_brazo: continue
        if sin_brazo: rod('rb', (d * .205, 0, 1.32), (d * .285, .07, 1.08), .052, lana, parent=r); rod('rb', (d * .285, .07, 1.08), (d * .06, .17, .99), .044, lana, parent=r, r2=.036); continue   # la otra mano, a la espalda
        if brazo_tel and d == 1: rod('rb', (d * .2, 0, 1.32), (d * .3, -.1, 1.12), .052, lana, parent=r); rod('rb', (d * .3, -.1, 1.12), (d * .13, -.13, 1.42), .043, lana, parent=r, r2=.034); (q('rm', (.024, .032, .042), (.142, -.108, 1.492), piel), rod('rm', (.132, -.128, 1.44), (.14, -.112, 1.48), .021, piel, parent=r), rod('rm', (.13, -.12, 1.51), (.098, -.108, 1.535), .0085, piel, parent=r),
            [rod('rm', (.153, -.108, z), (.136, -.05, z - .002), .0088, piel, parent=r) for z in (1.465, 1.482, 1.499, 1.516)], [rod('rm', (.136, -.05, z - .002), (.104, -.046, z - .003), .0082, piel, parent=r, r2=.0068) for z in (1.465, 1.482, 1.499, 1.516)])
        else: rod('rb', (d * .205, 0, 1.32), (d * .25, .01, 1.05), .052, lana, parent=r); rod('rb', (d * .25, .01, 1.06), (d * .2, -.09, .84), .044, lana, parent=r, r2=.036); q('rm', (.032, .035, .055), (d * .19, -.11, .79), piel)
    torno(nombre + '_falda', [(.17, .95), (.2, .82), (.215, .6), (.235, .4), (.2, .39)], falda, (0, 0, 0), parent=r).scale = (1, .74, 1); [rod('pierna', (d * .08, 0, .42), (d * .08, 0, .05), .042, falda, parent=r, r2=.032) for d in (-1, 1)]; [box('zapatilla', (.085, .23, .06), (d * .08, -.03, .03), oscuro, bevel=.02, parent=r) for d in (-1, 1)]
    q('rc', (.05, .05, .07), (0, .005, 1.42), piel); q('rc', (.073, .088, .105), (0, -.012, 1.54), piel); q('rc', (.012, .02, .02), (0, -.1, 1.53), piel); [q('rc', (.01, .02, .028), (d * .074, .0, 1.535), piel) for d in (-1, 1)]
    q('rp', (.092, .098, .1), (0, .016, 1.575), pelo); q('rp', (.058, .055, .05), (.012, .095, 1.648), pelo); torus('rp_g', .034, .008, (.01, .08, 1.63), pelo, rot=(radians(30), 0, 0), parent=r)
    bpy.context.view_layer.update(); _fuse(c, 'rb', ['rb'], .012, .006); _fuse(c, 'rc', ['rc'], .008, 0); _fuse(c, 'rm', ['rm'], .0028, .0012); CUR[0] = scene.collection
    return r
mad_tel = madre('MADRE_TEL', True); mad_pie = madre('MADRE_PIE'); mad_mesa = madre('MADRE_MESA', sin_brazo=-1)
# D: junto al teléfono, de espaldas; G: en el hueco de la puerta, con la cocina detrás
mad_tel.location = (.93, Y1 - .42, 0); mad_tel.rotation_euler = (0, 0, radians(175))

# ------------------------------------------------------------------ manos (la de Mikel; la de la madre es la misma con la manga de lana)

exec(compile(open(r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts\intro_cocina_planos.py', encoding='utf-8').read(), 'planos', 'exec'))
