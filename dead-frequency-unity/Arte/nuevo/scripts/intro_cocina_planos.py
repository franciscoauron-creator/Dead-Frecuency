# Lo que pasa en cada plano (lo ejecuta intro_cocina.py, con sus mismas funciones).
# ---- A · la mesa: la madre pone el tercer plato
camara('A', [(0, (-.34, -1.18, 1.46)), (8, (-.10, -.98, 1.30))], [(0, (.10, .12, .80)), (8, (.02, .26, .79))], 34, [(0, (.3, .0, .78)), (3.6, (0, .3, .78))], f=3.2)
grupo = empty('g_vacio', (0, 0, 0)); [setattr(o, 'parent', grupo) for o in de('p_vacio', 'p_vacio_f')]
mm, mma, mmm = mano('mano_madre', manga=True); dedos(mma, .35, .1)
# 29-12 (fran: «al principio se ve una mano volando»): ella está de pie tras la mesa y el brazo va del hombro a la mano.
BRAZO = [rod('bm_sup', (0, 0, 0), (0, 0, 1), .058, lana, r2=.060), ell('bm_codo', (.066, .066, .066), (0, 0, 0), lana), ell('bm_hombro', (.072, .072, .072), (0, 0, 0), lana)]
ELB = V(-.345, -.217, -.165); A0 = (V(-.207, -.412, -.195) - ELB).normalized()      # codo y antebrazo del modelo del brazo, medidos
HM, PM = V(-.42, -.82, -.30).normalized(), V(-.2, .1, -1); RM = base(HM, PM) @ base(A0, N0).transposed()
def pon_brazo(W, frame=None):       # la muñeca en W; devuelve dónde queda el codo
    mm.rotation_mode = 'QUATERNION'; mm.rotation_quaternion = RM.to_quaternion(); mm.location = W - RM @ R0
    if frame: mm.keyframe_insert('location', frame=frame); mm.keyframe_insert('rotation_quaternion', frame=frame)
    return W + RM @ (ELB - R0)
pon_brazo(V(0, 0, 0)); bpy.context.view_layer.update(); PZM = (mma.matrix_world @ mma.pose.bones['indice3.R'].tail + mma.matrix_world @ mma.pose.bones['pulgar3.R'].tail) / 2
AGARRE = V(.082, .102, .030)                                        # borde del plato, por el lado de ella
def tramo(l, t):
    if t <= l[0][0]: return V(*l[0][1])
    for (a, p), (b, q) in zip(l, l[1:]):
        if t <= b: return V(*p).lerp(V(*q), sm((t - a) / (b - a)))
    return V(*l[-1][1])
def estira(o, a, b, n):
    o.location = (a + b) / 2; o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = (b - a).to_track_quat('Z', 'Y'); o.scale = (1, 1, (b - a).length)
    for k in ('location', 'rotation_quaternion', 'scale'): o.keyframe_insert(k, frame=n)
CUERPO = [(0, (1.16, 1.16, 0)), (2.3, (.46, .93, 0)), (3.5, (.46, .92, 0)), (5.6, (1.75, 1.18, 0))]; INCL = [(0, (0, 0, 0)), (1.3, (2, 0, 0)), (2.7, (11, 0, 0)), (3.4, (11, 0, 0)), (4.4, (0, 0, 0))]
GIRO = [(0, (-30, 0, 0)), (2.2, (-12, 0, 0)), (3.5, (-12, 0, 0)), (4.6, (40, 0, 0))]
PLATO = [(0, (.80, .52, .20)), (2.2, (.05, .05, .09)), (2.8, (0, 0, 0))]; SUELTA = [(3.2, (0, 0, 0)), (3.6, (.03, .05, .06)), (5.6, (1.42, .52, .16))]
for n in range(fr('A', 0), fr('A', 8) + 1):
    t = (n - fr('A', 0)) / FPS; paso = abs(mt.sin(t * 4.6)) * .012 * (1 if t < 2 or t > 3.7 else 0)
    clave(mad_mesa, 'location', n, tramo(CUERPO, t) + V(0, 0, paso)); clave(mad_mesa, 'rotation_euler', n, (radians(tramo(INCL, t).x), 0, radians(tramo(GIRO, t).x))); pl = tramo(PLATO, t) + V(0, 0, paso * .5)
    grupo.location = pl; grupo.keyframe_insert('location', frame=n)
    W = V(0, .32, Z) + pl + AGARRE + tramo(SUELTA, t) - PZM; CO = pon_brazo(W, n); bpy.context.view_layer.update()
    HO = mad_mesa.matrix_world @ V(-.19, 0, 1.31)
    estira(BRAZO[0], HO, CO, n); clave(BRAZO[1], 'location', n, CO); clave(BRAZO[2], 'location', n, HO)
    if n % 24 == 1: print('BRAZO t=%.1f hombro-codo %.2f' % (t, (HO - CO).length))

# ---- B · el periódico: se lee y ella le da la vuelta
per = hoja('periodico', .46, .322, imagen('i_per', 'portada.png', dorso='dorso.png'), 40, 28, .0012); per.shape_key_add(name='b'); 
kc = per.shape_key_add(name='curva')
for v in kc.data: v.co.z += .035 * (1 - (v.co.y / .16) ** 2) + .012 * mt.sin(v.co.x * 14)
for t, y, z, rx, c in ((0, 0, .006, 0, 0), (7.7, 0, .006, 0, 0), (8.3, .06, .09, 50, .8), (8.75, .07, .16, 95, 1), (9.25, .03, .09, 145, .7), (9.8, 0, .009, 180, 0)):
    f = fr('B', t); clave(per, 'location', f, (-.04, y, Z + z)); clave(per, 'rotation_euler', f, (radians(rx), 0, 0)); kc.value = c; kc.keyframe_insert('value', frame=f)
camara('B', [(0, (-.05, -.50, 1.44)), (5, (-.045, -.40, 1.36)), (11.5, (-.02, -.50, 1.46))], [(0, (-.04, .0, Z)), (11.5, (-.03, .02, Z))], 50, f=5)
for t, x, y, z in ((6.7, .75, .30, .20), (7.4, .20, .20, .06), (7.7, .15, .17, .035), (8.3, .16, .16, .15), (8.8, .17, .05, .21), (9.3, .18, -.08, .14), (9.8, .2, -.12, .05), (10.2, .24, -.1, .07), (11, .9, .1, .2)):
    poner(mm, (x + .1, y + .03, Z + z), (-1, -.15, -.25), (0, -.1, -1), fr('B', t))

# ---- C · el anuncio y la carta
an = hoja('anuncio', .15, .105, imagen('i_an', 'anuncio.png'), 14, 10, .0012); an.location = (-.13, .05, Z + .005); an.rotation_euler = (0, 0, .09)
ca = hoja('carta', .26, .182, imagen('i_ca', 'carta.png', (.86, .85, .8)), 20, 14, .0008); ca.location = (.09, -.12, Z + .004); ca.rotation_euler = (0, 0, -.06)
so = hoja('sobre', .20, .11, imagen('i_so', 'sobre.png', (.8, .74, .62)), 8, 6, .0004); so.location = (.2, .1, Z + .003); so.rotation_euler = (0, 0, -.2)
mk, mka, mkm = mano('mano_mikel'); boli = empty('boli', (0, 0, 0)); rod('b_c', (0, 0, .012), (0, 0, .135), .0042, material('i_boli', (.02, .06, .3), .25, grime=0, ao=False, coat=.5), parent=boli); rod('b_p', (0, 0, 0), (0, 0, .014), .0008, laton, parent=boli, r2=.004)
dedos(mka, {'indice': .45, 'corazon': .62, 'anular': .85, 'menique': .95}, .35); HB, PB = (-.72, .60, -.42), (-.62, -.35, -.7); PZ = pinza(mk, mka, HB, PB)
for n in range(fr('C', 0), fr('C', 10.5) + 1, 2):
    t = (n - fr('C', 0)) / FPS; s = min(1, max(0, (t - 1) / 7.5)); ren = s * 2; x = .03 + .11 * (ren % 1); y = -.115 - .022 * int(ren); up = .012 if ren % 1 > .93 or t < 1 else 0; pt = V(x + .0025 * mt.sin(t * 21), y + .003 * mt.sin(t * 27), Z + .006 + up); mira = V(.32, -.42, .85).normalized()
    boli.location = pt; boli.rotation_mode = 'QUATERNION'; boli.rotation_quaternion = mira.to_track_quat('Z', 'Y'); boli.keyframe_insert('location', frame=n); boli.keyframe_insert('rotation_quaternion', frame=n)
    poner(mk, pt + mira * .030 - PZ, HB, PB, n)
camara('C', [(0, (-.11, -.24, 1.12)), (3.8, (-.10, -.20, 1.08)), (10.5, (.06, -.46, 1.16))], [(0, (-.12, .04, Z)), (3.8, (-.11, .035, Z)), (7, (.06, -.05, Z)), (10.5, (.07, -.07, Z))], 50, f=4)

# ---- D · suena el teléfono y lo coge ella
camara('D', [(0, (-.30, -1.0, 1.24)), (11, (-.02, -.62, 1.28))], [(0, (.62, 1.9, 1.16)), (11, (.84, 1.9, 1.28))], 38, [(0, (.9, 1.95, 1.4)), (11, (.93, 1.6, 1.4))], f=2.2)
for t, x, y, rz in ((0, 2.9, .5, 90), (2.4, 2.9, .5, 90), (4.3, .79, 1.42, 172), (4.9, .80, 1.46, 180), (5.7, 1.16, 1.42, 184), (8.7, 1.16, 1.42, 184), (10.4, 1.15, 1.40, 196)):
    f = fr('D', t); clave(mad_tel, 'location', f, (x, y, 0)); clave(mad_tel, 'rotation_euler', f, (0, 0, radians(rz)))
for i in range(5): clave(mad_tel, 'delta_location', fr('D', 2.4 + i * .5), (0, 0, .02 * (i % 2)))
aur_m = auricular('aur_madre'); aur_m.parent = mad_tel; aur_m.location = (.108, -.075, 1.505); aur_m.rotation_euler = (radians(-10), 0, radians(98))
cable2 = muelle('cable_madre', (.90, Y1 - .08, TZ - .11), (1.0, 1.5, 1.42), .34)
def ata_cable():      # el cable acaba siempre en la punta de abajo del auricular, también cuando ella se gira
    fin = aur_m.evaluated_get(bpy.context.evaluated_depsgraph_get()).matrix_world @ V(0, -.012, -.112); ini = V(.90, Y1 - .08, TZ - .11)
    for p, q in zip(cable2.data.splines[0].points, rizo(ini, fin, max(.06, .40 - .22 * (fin - ini).length))): p.co = (*q, 1)
    bpy.context.view_layer.update()
for o, on in ((colgado, 0), (cable1, 0)):
    for h in hijos(o): h.hide_render = False; h.keyframe_insert('hide_render', frame=1); h.hide_render = True; h.keyframe_insert('hide_render', frame=fr('D', 4.6))
for o in (aur_m, cable2):
    for h in hijos(o): h.hide_render = True; h.keyframe_insert('hide_render', frame=1); h.hide_render = False; h.keyframe_insert('hide_render', frame=fr('D', 4.6))

# ---- E · la llamada: el auricular llena el plano y se entra en él
aur = auricular('aur_mikel'); aur.location = (.0, -.44, 1.33); aur.rotation_euler = (radians(8), radians(-24), radians(180 + 14))
bpy.context.view_layer.update(); boca = aur.matrix_world @ V(0, .02, .083)
camara('E', [(0, (.10, -.98, 1.40)), (6.6, tuple(boca + V(.012, -.13, .012))), (8, tuple(boca + V(.0, -.016, .0)))], [(0, tuple(aur.matrix_world @ V(0, 0, .02))), (5, tuple(boca)), (8, tuple(boca))], 45, f=2.4, vaiven=.0015)
cable3 = muelle('cable_mikel', tuple(aur.matrix_world @ V(0, -.01, -.1)), (.93, 1.9, 1.3), .5, .009, 70)
mad_e = (.86, 1.15, 0)
clave(mad_tel, 'location', fr('E', 0), mad_e, 'CONSTANT'); clave(mad_tel, 'rotation_euler', fr('E', 0), (0, 0, radians(-25)), 'CONSTANT')

# ---- F · el buzón (decorado aparte, en x = 20)
BX = 20.
box('f_pared', (3, .1, 2.6), (BX, .05, 1.3), pbr('i_portal', 'peeling_painted_wall', scale=.7, val=.7)); box('f_suelo', (3, 3, .1), (BX, -1.5, -.05), bpy.data.materials['i_terr'])
for i in range(6):
    cx, cz = BX - .30 + (i % 3) * .30, 1.44 - (i // 3) * .25
    for sz, lc in (((.28, .012, .23), (cx, -.006, cz)), ((.28, .2, .008), (cx, -.1, cz + .112)), ((.28, .2, .008), (cx, -.1, cz - .112)), ((.008, .2, .23), (cx - .137, -.1, cz)), ((.008, .2, .23), (cx + .137, -.1, cz))): box('f_caja', sz, lc, chapa)
    pv = empty('f_puerta%d' % i, (cx - .135, -.202, cz)); box('f_p', (.268, .006, .218), (.135, 0, 0), chapa, bevel=.002, parent=pv); box('f_ran', (.15, .004, .012), (.135, -.004, .062), negro, parent=pv); box('f_et', (.11, .003, .034), (.135, -.004, .012), material('i_et', (.75, .7, .55), .8, grime=.3, ao=False), parent=pv); cyl('f_cer', .011, .008, (.235, -.005, -.03), laton, rot=(radians(90), 0, 0), parent=pv)
    text('f_tx', ('5º IZDA.', '6º DCHA.', '4º IZDA.', '3º DCHA.', '7 BAJO', '2º IZDA.')[i], (.135, -.0062, .012), .019, oscuro, extrude=.0002, parent=pv)
bu = bpy.data.objects['f_puerta4']; cx, cz = BX, 1.19
for t, g in ((0, 0), (.9, 0), (2.0, -104), (7, -108)): clave(bu, 'rotation_euler', fr('F', t), (0, 0, radians(g)))
llave = empty('llave', (cx + .01, -.105, cz - .1055), (0, 0, radians(-14))); torus('ll_a', .0125, .0026, (0, 0, .003), laton, parent=llave, seg=28); rod('ll_t', (.012, 0, .003), (.062, 0, .003), .0028, laton, parent=llave)
for dx, w in ((.046, .009), (.053, .012), (.060, .008)): box('ll_d', (.004, w, .0025), (dx, w / 2, .003), laton, parent=llave)
et = hoja('ll_et', .058, .034, material('i_ett', (.72, .58, .36), .8, grime=.3, ao=False), 6, 4, .0006); et.parent = llave; et.location = (-.05, .004, .003); text('ll_tx', 'KILOHERCIO', (-.05, .004, .0052), .0078, oscuro, rot=(0, 0, 0), extrude=.0001, parent=llave); torus('ll_ar', .009, .0007, (-.018, 0, .0032), acero, parent=llave, seg=20)
camara('F', [(0, (BX + .22, -.86, 1.42)), (3.2, (BX + .05, -.43, 1.31)), (7, (BX + .04, -.40, 1.30))], [(0, (BX, -.1, 1.22)), (3.2, (BX + .01, -.1, 1.12)), (7, (BX + .01, -.1, 1.115))], 45, [(0, (BX, -.2, 1.19)), (3, (BX + .01, -.11, 1.09))], f=3.4)
light('f_luz', 'SPOT', (BX + .25, -1.3, 1.95), 210, (1, .78, .5), rot=(radians(58), 0, radians(11)), size=.05, spot=80); light('f_fria', 'AREA', (BX - 1.0, -1.5, 1.7), 30, (.4, .58, 1), rot=(radians(75), 0, radians(-50)), size=.8)
HF, PF = (-.30, .88, -.42), (-.45, -.25, -.85); CIE = {'indice': .5, 'corazon': .6, 'anular': .75, 'menique': .85}; dedos(mka, CIE, .4); PZ = pinza(mk, mka, HF, PF); K0 = V(cx + .01, -.105, cz - .1055)
for t, dy, dz in ((3.4, -.45, .10), (4.7, -.02, .025), (5.2, 0, .003), (5.6, 0, .004), (6.5, -.20, .075), (7, -.36, .09)):
    f = fr('F', t); poner(mk, K0 + V(-.018, dy, dz) - PZ, HF, PF, f); dedos(mka, {k: v * (1 if t >= 5 else .55) for k, v in CIE.items()}, .4 if t >= 5 else .1, f)
    if t >= 5.2: clave(llave, 'location', f, K0 + V(0, dy, dz - .003))
clave(llave, 'location', fr('F', 0), (cx + .01, -.105, cz - .1055))

# ---- G · la madre en la puerta; la puerta se cierra
for d in (-1, 1): box('g_muro', (.1, 4.2, 2.6), (PX + d * .72, Y1 + .14 + 2.1, 1.3), pared)
box('g_suelo', (1.5, 4.2, .1), (PX, Y1 + 2.2, -.051), suelo); box('g_techo', (1.5, 4.2, .1), (PX, Y1 + 2.2, 2.65), techo)
mad_pie.location = (PX - .02, Y1 - .12, 0); mad_pie.rotation_euler = (0, 0, pi)
hojap = empty('g_puerta', (PX + .42, Y1 + .13, 0)); box('g_h', (.84, .04, 2.07), (-.42, 0, 1.035), madera, bevel=.005, parent=hojap); [box('g_cu', (.6, .012, .8), (-.42, sy * .022, z), madera, bevel=.01, parent=hojap) for z in (.52, 1.5) for sy in (-1, 1)]; ell('g_po', (.028, .028, .028), (-.78, .06, 1.02), laton, parent=hojap)
for t, g in ((0, -100), (5.6, -98), (7.9, -8), (9, -5)): clave(hojap, 'rotation_euler', fr('G', t), (0, 0, radians(g)))
camara('G', [(0, (PX + .02, Y1 + 1.75, 1.50)), (9, (PX + .0, Y1 + 2.65, 1.52))], [(0, (PX - .02, Y1, 1.40)), (9, (PX - .02, Y1, 1.36))], 35, f=2.6)
contra = light('g_contra', 'AREA', (PX - .1, Y1 - 1.1, 1.75), 0, (1, .64, .34), rot=(radians(78), 0, 0), size=.9)
cara = light('g_cara', 'AREA', (PX - .3, Y1 + 1.5, 1.9), 0, (.45, .55, .8), rot=(radians(-65), 0, 0), size=.4)
for l, e in ((contra, 42), (cara, 1.6)):
    for k, v in (('A', 0), ('G', e)): l.data.energy = v; l.data.keyframe_insert('energy', frame=fr(k, 0))
    for fc in _curvas(l.data): [setattr(q, 'interpolation', 'CONSTANT') for q in fc.keyframe_points]
cen = [light('l_aur', 'AREA', (-.42, -.82, 1.62), 0, (1, .7, .42), size=.35), 3.2]; aim(cen[0], boca)
for k, v in (('A', 0), ('E', cen[1]), ('F', 0)): cen[0].data.energy = v; cen[0].data.keyframe_insert('energy', frame=fr(k, 0))
for fc in _curvas(cen[0].data): [setattr(q, 'interpolation', 'CONSTANT') for q in fc.keyframe_points]

# ---- qué se ve en cada plano (también las luces: las que no tocan llenaban la memoria de sombras)
visible(de('f_luz', 'f_fria'), 'F'); visible([contra, cara], 'G'); visible([lz, lz2, lv] + de('l_techo'), 'ABCDEG'); visible([cen[0]], 'E'); bpy.data.objects['l_techo'].data.use_shadow = False
visible([mmm], 'AB'); visible(hijos(mad_mesa) + BRAZO, 'A'); visible([mkm], 'CF'); visible(hijos(boli) + [an, ca, so], 'C'); visible([per], 'B')
visible(de('p_mikel', 'p_mikel_f', 'p_mikel_s', 'p_madre', 'p_madre_f', 'p_madre_s') + hijos(grupo) + de('cuchara_m', 'cuchara', 'vaso', 'servilleta'), 'ABDEG'); visible(VAHO, 'AB'); visible(de('pan', 'tabla'), 'ADEG')
visible(hijos(aur) + [cable3], 'E'); visible([o for o in hijos(mad_pie)], 'G')
for o in hijos(mad_tel):
    if o not in hijos(aur_m): visible([o], 'DE')
for o in hijos(aur_m) + [cable2]:
    o.hide_render = True; o.keyframe_insert('hide_render', frame=fr('E', 0))
for o in bpy.data.objects:     # las visibilidades y los objetos que cambian de sitio entre planos, a saltos
    if o.animation_data and o.animation_data.action:
        for fc in _curvas(o):
            if fc.data_path == 'hide_render': [setattr(q, 'interpolation', 'CONSTANT') for q in fc.keyframe_points]
            elif o in (mm, mk, mad_tel, mad_mesa):
                ks = list(fc.keyframe_points); ini = [fr(k, 0) for k in INI]
                for q, r in zip(ks, ks[1:]):
                    if any(q.co.x < i <= r.co.x for i in ini): q.interpolation = 'CONSTANT'

# ------------------------------------------------------------------ render
r = scene.render
try: r.engine = 'BLENDER_EEVEE'
except TypeError: r.engine = 'BLENDER_EEVEE_NEXT'
ee = scene.eevee
for k, v in (('taa_render_samples', 48), ('use_shadows', True), ('use_raytracing', True), ('use_shadow_jitter_viewport', False), ('use_fast_gi', True), ('shadow_pool_size', '1024')):
    if hasattr(ee, k): setattr(ee, k, v)
scene.view_settings.exposure = .5; BG.inputs[0].default_value = (.002, .0025, .004, 1)
r.resolution_x, r.resolution_y, r.resolution_percentage, r.fps = 1280, 720, PCT, FPS; r.use_motion_blur = PCT == 100; r.motion_blur_shutter = .4
r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGB'; r.use_overwrite = False; scene.frame_start, scene.frame_end = 1, 65 * FPS
os.makedirs(OUT, exist_ok=True)
def saca(f):
    p = os.path.join(OUT, 'c_%04d.png' % f)
    if PCT == 100 and os.path.exists(p): return
    scene.frame_set(f); scene.camera = [m.camera for m in sorted(scene.timeline_markers, key=lambda m: m.frame) if m.frame <= f][-1]; scene.view_settings.exposure = 1.0 if INI['D'] * FPS < f <= FIN['D'] * FPS else .5; r.filepath = p
    if INI['D'] * FPS < f <= FIN['D'] * FPS: ata_cable()
    bpy.ops.render.render(write_still=True)
if '-' in QUE: [saca(f) for f in range(*(int(x) + i for i, x in enumerate(QUE.split('-'))))]
elif QUE: [saca(int(x)) for x in QUE.split(',')]
print('intro cocina lista')
