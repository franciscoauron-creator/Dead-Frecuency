# Lo que pasa en cada plano (lo ejecuta intro_cocina.py, con sus mismas funciones). Manos y madre: intro_figuras.py.
def RFS(f, s): s = V(*s).normalized(); f = V(*f); f = (f - s * f.dot(s)).normalized(); n = s.cross(f); return Matrix((f, n, s)).transposed()     # dedos hacia f y pulgar hacia s (mano derecha)
def mat_mikel(): p, a_, m = mano('mano_tmp'); mt_ = m.data.materials[0]; [bpy.data.objects.remove(o, do_unlink=True) for o in (m, a_, p)]; return mt_
ESC = .93; MA = MadreMeshy(); MA.mat_puno = material('i_puno', (.040, .011, .013), .92, grime=.1, ao=False); P_PLATO, P_PAPEL, P_SUELTA, P_PUNO, P_BOLI, P_ANILLA = PINZA(.006), PINZA(.0035), SUELTA_(), PUNO(), PINZA(.0086), PINZA(.027)
MA.manos['R'] = hacer_mano('mm_der', {'plato': P_PLATO, 'suelta': P_SUELTA, 'puno': P_PUNO, 'pomo': PINZA(.056)}, corte=-.014, mat=_mano_base()['lana'], escala=ESC); MA.manos['L'] = hacer_mano('mm_izq', {'suelta': P_SUELTA, 'puno': P_PUNO}, izquierda=True, corte=-.014, mat=_mano_base()['lana'], escala=ESC)
MD, MI = MA.manos['R'], MA.manos['L']; CEN = lambda o, k: V(*o['centros'][k]); mun = lambda o, k, punto, R: (V(*punto) - R @ CEN(o, k), R); T3 = lambda g: Matrix.Rotation(radians(g), 3, 'Z')
cierra(MI, 1, puno=0); PUNOS = [MA.puno(MD), MA.puno(MI)]
def en_cuerpo(p, R=None, off=None): return lambda s: ((s.M @ V(*p)), s.M.to_3x3() @ R)

# ---- A · la mesa: la madre trae el tercer plato, se inclina, lo deja, mira el sitio vacío y se va
camara('A', [(0, (-.34, -1.18, 1.46)), (8, (-.10, -.98, 1.30))], [(0, (.10, .12, .80)), (8, (.02, .26, .79))], 34, [(0, (.3, .0, .78)), (3.6, (0, .3, .78))], f=3.2)
grupo = empty('g_vacio', (0, 0, 0)); [setattr(o, 'parent', grupo) for o in de('p_vacio', 'p_vacio_f')]
A_POS = [(0, (1.62, .98)), (2.15, (.425, .668, 0)), (2.75, (.425, .660, -.045)), (3.15, (.425, .660, -.045)), (4.0, (.425, .668, 0)), (4.2, (.425, .668, 0)), (7.2, (2.3, 1.05, 0))]; A_GIRO = [(0, -80), (1.2, -66), (2.3, -14), (3.9, -12), (4.9, 55), (5.6, 84), (8, 86)]
A_INCL = [(1.5, 0), (2.7, 32), (3.15, 32), (4.2, 0)]; A_ENC = [(0, 6), (1.6, 6), (2.7, 13), (3.2, 13), (4.4, 6)]; A_CAB = [(0, (4, 0, 0)), (1.2, (12, 10, 0)), (2.6, (16, -6, 3)), (3.4, (14, -10, 5)), (3.9, (8, 14, 0)), (4.9, (3, 12, 0)), (6, (2, 0, 0))]
PF = V(0, .32, Z); U_F = V(.50, .86, 0).normalized(); ARR = .128
def plato_en(s, t):
    k = sm((t - 1.35) / 1.40); w = s.M @ V(-.13, -.37, 1.02 + .006 * mt.sin(2 * s.fase)); p = w.lerp(PF, k) + V(0, 0, .05 * mt.sin(pi * k)); u = (s.M.to_3x3() @ V(-.28, .96, 0)).lerp(U_F, k).normalized(); return p, u
INFORME = []
def plano_a(k, t0, t1, tiempo):      # tiempo(t) -> segundo del gesto; al revés, el plato vacío se retira
    MA.corta()
    for n in range(fr(k, t0), fr(k, t1) + 1):
        t = tiempo((n - fr(k, 0)) / FPS); box_ = {}
        def coge(s):
            p, u = plato_en(s, t); box_['p'] = p; g = p + u * ARR + V(0, 0, .0268); s_ = V(0, 0, 1) * .93 + u * .20 - u * .55 * .35; tg = V(0, 0, 1).cross(u); kk = sm((t - 1.0) / 1.3); R_ = RFS(-u * .9 - V(0, 0, .42), s_).to_quaternion().slerp(RFS(-u * .10 - tg * .36 - V(0, 0, .93), -u * .91 + tg * .41 - V(0, 0, .06)).to_quaternion(), kk).to_matrix(); return mun(MD, 'plato', g + (u * .006 + V(0, 0, .0032)) * kk, R_)      # en el aire, los dedos por debajo; al posarlo, la mano baja desde arriba
        def aparta(s): g = PF + U_F * (ARR + .05) + V(.02, .0, .12); tg = V(0, 0, 1).cross(U_F); return mun(MD, 'suelta', g, RFS(-U_F * .10 - tg * .36 - V(0, 0, .93), -U_F * .91 + tg * .41 - V(0, 0, .06)))
        def recoge(s): return s.M @ V(-.17, -.17, .985), s.M.to_3x3() @ base_mano((.45, -.75, -.30), (.75, .45, -.2))      # la mano vuelve por encima de la mesa, no a través
        def apoya(s): R_ = base_mano((-.25, -.95, -.10), (0, .12, -1)); return alza(MI, 'suelta', V(.70, .575, Z + .02), R_), R_
        def lado(s): return s.M @ V(.37, -.24, .93), s.M.to_3x3() @ base_mano((.10, -.75, -.62), (-.45, .2, -.85))      # por fuera de la cadera
        def sobre(s): R_ = base_mano((-.25, -.95, -.25), (0, .25, -1)); W_, _ = mun(MI, 'suelta', V(.73, .66, Z + .085), R_); return W_, R_      # sube por encima del canto de la mesa antes de apoyarse
        MA.cuadro(n, t, curva(A_POS, t), curva(A_GIRO, t).x, curva(A_INCL, t).x, curva(A_ENC, t).x, tuple(curva(A_CAB, t)), {'R': 3 * sm((t - 1.6) / 1) * (1 - sm((t - 3.2) / .8))},
            {'R': lambda s: mezcla([(3.15, coge), (3.75, aparta), (4.6, recoge), (5.7, recoge), (6.6, COLG)], t, s), 'L': lambda s: mezcla([(.55, COLG), (1.35, lado), (2.05, sobre), (2.7, apoya), (3.35, apoya), (3.95, sobre), (4.6, lado), (5.7, COLG)], t, s)}, {'R': (.95, .20, .55), 'L': (.95, .30, .55)}, tope={'R': 75, 'L': 75}, mesa={'R': 'plato', 'L': 'suelta'})
        clave(grupo, 'location', n, box_['p'] - PF if t <= 3.15 else (0, 0, 0)); cierra(MD, n, suelta=sm((t - 3.0) / .3), puno=0)
plano_a('A', 0, 8, lambda t: t)

# ---- B · el periódico: se lee y ella le da la vuelta, cogido por el canto
per = hoja('periodico', .46, .322, imagen('i_per', 'portada.png', dorso='dorso.png'), 40, 28, .0003); per.shape_key_add(name='b'); kc = per.shape_key_add(name='curva')
for v in kc.data: v.co.z += .040 * (1 - (v.co.y / .161) ** 2)
B_PAG = [(7.6, (0, .005, 0)), (8.2, (.045, .085, 48)), (8.65, (.055, .150, 92)), (9.15, (.030, .100, 140)), (9.45, (.008, .040, 165)), (9.8, (0, .009, 180))]; B_C = [(7.2, 0), (7.6, .80), (8.2, .9), (8.65, 1), (9.2, .7), (9.8, 0)]
camara('B', [(0, (-.05, -.50, 1.44)), (5, (-.045, -.40, 1.36)), (11.5, (-.02, -.50, 1.46))], [(0, (-.04, .0, Z)), (11.5, (-.03, .02, Z))], 50, f=5)
MA.corta(); cierra(MD, fr('B', 0), suelta=0)
P0 = MD.data.shape_keys.key_blocks
for n in range(fr('B', 0), fr('B', 11.5) + 1):
    t = (n - fr('B', 0)) / FPS; pg = curva(B_PAG, t); c = curva(B_C, t).x; pg.y = .161 * abs(mt.sin(radians(pg.z))) + .005 + .004 * sm(pg.z / 170);      # el canto de abajo se queda en la mesa y la hoja gira sobre él
    clave(per, 'location', n, (-.04, pg.x, Z + pg.y)); clave(per, 'rotation_euler', n, (radians(pg.z), 0, 0)); kc.value = c; kc.keyframe_insert('value', frame=n)
    Rp = Matrix.Rotation(radians(pg.z), 3, 'X'); canto = V(-.04, pg.x, Z + pg.y) + Rp @ V(.220, 0, .040 * c)
    def hoja_(s): R0_ = RFS((-.72, -.03, -.69), (.29, -.92, -.27)); R1_ = RFS((-.94, 0, -.34), Matrix.Rotation(radians(min(pg.z, 115)), 3, 'X') @ V(0, 0, 1)); R_ = R0_.to_quaternion().slerp(R1_.to_quaternion(), sm(pg.z / 60)).to_matrix(); W_, _ = mun(MD, 'plato', canto, R_); return alza(MD, 'plato', W_, R_), R_
    def espera(s): R_ = RFS((-.72, -.03, -.69), (.29, -.92, -.27)); W_, _ = mun(MD, 'suelta', V(.36, .05, Z + .06), R_); return W_, R_
    def roza(s): R_ = RFS((-.72, -.03, -.69), (.29, -.92, -.27)); W_, _ = mun(MD, 'suelta', V(.235, .015, Z + .055), R_); return alza(MD, 'suelta', W_, R_), R_
    def alisa(s): R_ = RFS((-.9, -.1, -.30), (0, -.95, .3)); W_, _ = mun(MD, 'suelta', V(.24, -.04, Z + .02), R_); return alza(MD, 'suelta', W_, R_, zt=.764), R_
    MA.cuadro(n, t, (.60, .11, -.35), -88, 24 + 8 * sm((t - 6.4) / 1), 12, (10, 0, 0), {'R': 4}, {'R': lambda s: mezcla([(6.3, espera), (7.1, roza), (7.55, hoja_), (9.02, hoja_), (9.8, alisa), (10.35, alisa), (11.2, espera)], t, s)}, {'R': (.90, -.10, .35)}, tope={'R': 75}, mesa={'R': 'suelta' if t < 7.4 or t > 9.1 else 'plato'})
    cierra(MD, n, suelta=max(.4 * (1 - sm((t - 7.2) / .35)), sm((t - 8.95) / .25)), puno=0)

# ---- C · el anuncio y la carta: firma y pone la dirección mientras lo cuenta
an = hoja('anuncio', .15, .105, imagen('i_an', 'anuncio.png'), 14, 10, .0003); an.location = (-.13, .05, Z + .004); an.rotation_euler = (0, 0, .09)
ca = hoja('carta', .26, .182, imagen('i_ca', 'carta.png', (.86, .85, .8)), 20, 14, .0002); ca.location = (.09, -.12, Z + .004); ca.rotation_euler = (0, 0, -.06)
so = hoja('sobre', .20, .11, imagen('i_so', 'sobre.png', (.8, .74, .62)), 8, 6, .0002); so.location = (.2, .1, Z + .003); so.rotation_euler = (0, 0, -.2)
def tinta(mat):        # lo que aún no ha escrito no se ve
    nt = mat.node_tree; N, L = nt.nodes, nt.links; tx = next(x for x in N if x.type == 'TEX_IMAGE'); sal = [l.to_socket for l in tx.outputs[0].links]; sp = N.new('ShaderNodeSeparateXYZ'); L.new(N.new('ShaderNodeTexCoord').outputs['UV'], sp.inputs[0]); u, v = sp.outputs[0], sp.outputs[1]
    val = [N.new('ShaderNodeValue') for _ in (0, 1, 2)]; ab = math(N, L, 'LESS_THAN', v, .425); b2 = math(N, L, 'LESS_THAN', v, .345); l3 = math(N, L, 'LESS_THAN', v, .272); l1 = math(N, L, 'SUBTRACT', ab, b2); l2 = math(N, L, 'SUBTRACT', b2, l3)
    oc = math(N, L, 'ADD', math(N, L, 'ADD', math(N, L, 'MULTIPLY', l1, math(N, L, 'GREATER_THAN', u, val[0].outputs[0])), math(N, L, 'MULTIPLY', l2, math(N, L, 'GREATER_THAN', u, val[1].outputs[0]))), math(N, L, 'MULTIPLY', l3, math(N, L, 'GREATER_THAN', u, val[2].outputs[0]))); m_ = mix(N, L, 'MIX', oc, tx.outputs[0], rgb(N, (1, 1, 1)))
    for s_ in sal: L.new(m_, s_)
    return val
VT = tinta(ca.data.materials[0]); MK = mat_mikel(); mk = hacer_mano('mano_mikel', {'boli': P_BOLI}, mat=MK)
boli = empty('boli', (0, 0, 0)); rod('b_c', (0, 0, .012), (0, 0, .138), .0042, material('i_boli', (.02, .06, .3), .25, grime=0, ao=False, coat=.5), parent=boli); rod('b_p', (0, 0, 0), (0, 0, .014), .0008, laton, parent=boli, r2=.004)
RC = Matrix.Rotation(-.06, 3, 'Z'); en_carta = lambda u, v: V(.09, -.12, Z + .0045) + RC @ V((u - .5) * .26, (v - .5) * .182, 0)
EJE = V(.092, -.522, .848).normalized(); dl = V(.76, .65, 0).normalized(); Ls = Matrix((dl, V(0, 0, 1).cross(dl), V(0, 0, 1))).transposed(); sw = V(-.80, -.45, .35); sw = (sw + EJE * -sw.dot(EJE)).normalized(); Ws = Matrix((-EJE, sw.cross(-EJE), sw)).transposed(); R_BOLI = RFS((-.56, .74, -.38), (-.66, -.67, -.34))      # hallada por cálculo: el canto de la mano se apoya en la mesa sin entrar
T1, T2, T3, T4, T5, T6 = 4.65, 5.65, 6.05, 8.30, 8.70, 12.10      # firma, calle y teléfono entero; luego la mano se aparta y se lee
C_U = [(T1, (.076, .372)), (T2, (.150, .372)), (T3, (.076, .299)), (T4, (.418, .299)), (T5, (.076, .226)), (T6, (.430, .226))]
for n in range(fr('C', 0), fr('C', 14) + 1):
    t = (n - fr('C', 0)) / FPS; uv = curva(C_U, t) if t > T1 else V(.076, .372, 0)
    esc = sm((t - T1) / .3) * (1 - sm((t - T2 + .3) / .3)) + sm((t - T3) / .3) * (1 - sm((t - T4 + .3) / .3)) + sm((t - T5) / .3) * (1 - sm((t - T6 + .3) / .3)); pt = en_carta(uv.x, uv.y); tr = V(.0009 * mt.sin(t * 34), .0016 * mt.sin(t * 27 + 1) + .0008 * mt.sin(t * 49), 0) * esc      # el temblor de escribir entra y sale poco a poco: de golpe, la manga daba un tirón
    alto = .009 * mt.sin(pi * min(1, max(0, (t - T2) / (T3 - T2)))) ** 2 + .009 * mt.sin(pi * min(1, max(0, (t - T4) / (T5 - T4)))) ** 2 + .035 * (1 - sm((t - 4.1) / .5)) + .035 * sm((t - T6 - .1) / .6); lejos = 1 - sm((t - 2.6) / 2.0) + .88 * sm((t - T6 - .25) / 1.25); pt = pt + tr + V(.17 * lejos, -.09 * lejos, alto)
    inc = Matrix.Rotation(.05 * mt.sin(t * 13) * esc, 3, 'Z') @ Matrix.Rotation(-.10 * lejos, 3, 'Z'); e_ = inc @ EJE
    boli.rotation_mode = 'QUATERNION'; clave(boli, 'location', n, pt); clave(boli, 'rotation_quaternion', n, e_.to_track_quat('Z', 'Y')); pon_mano(mk, n, pt + e_ * .0325, inc @ R_BOLI, mk['centros']['boli'])
    for vl, x in zip(VT, ((0 if t < T1 else uv.x if t < T2 else 1), (0 if t < T3 else uv.x if t < T4 else 1), (0 if t < T5 else uv.x if t < T6 else 1))): vl.outputs[0].default_value = x; vl.outputs[0].keyframe_insert('default_value', frame=n)
camara('C', [(0, (-.11, -.24, 1.12)), (3.8, (-.10, -.20, 1.08)), (6.2, (.0, -.40, 1.07)), (14, (.015, -.41, 1.02))], [(0, (-.12, .04, Z)), (3.8, (-.11, .035, Z)), (6, (.035, -.12, Z)), (14, (.03, -.155, Z))], 50, f=5)

# ---- D · suena el teléfono: entra, lo descuelga, escucha y se lo tiende
camara('D', [(0, (-.30, -1.0, 1.24)), (11, (-.02, -.62, 1.28))], [(0, (.62, 1.9, 1.16)), (11, (.84, 1.9, 1.28))], 38, [(0, (.9, 1.95, 1.4)), (11, (.93, 1.6, 1.4))], f=2.2)
aur_m = auricular('aur_madre'); aur_m.rotation_mode = 'QUATERNION'; T_COGE = 4.55
b_ = V(.7071, .7071, 0); zh = V(0, 0, -1); R_G = Matrix((b_.cross(zh), b_, zh)).transposed(); G = Matrix.Translation(V(.088, .012, 0) * ESC - R_G @ V(0, -.017, 0)) @ R_G.to_4x4(); GI = G.inverted()
M_PARED = Matrix.Translation(V(.98 - .02 - .055, Y1 - .02 - .078, TZ + .005))
def mano_de(M_): H_ = M_ @ GI; return H_.to_translation(), H_.to_3x3()
def oreja(s):
    zz = V(.10, .68, .80).normalized(); yy = V(-1, .08, 0); yy = (yy - zz * yy.dot(zz)).normalized(); R_ = Matrix((yy.cross(zz), yy, zz)).transposed(); c_ = V(.087, .014, 1.530) - yy * .021 - zz * .083; return mano_de(s.M @ s.D['hd'] @ Matrix.Translation(c_) @ R_.to_4x4())
def tiende(s): p, R = oreja(s); return p + s.M.to_3x3() @ V(.02, -.34, -.20), R      # lo aparta y lo ofrece sin girar la muñeca
def separa(s): p, R = oreja(s); return p + s.M.to_3x3() @ V(.05, -.13, .01), R      # primero lo aparta de la cara y luego lo tiende
def pared_(s): return mano_de(M_PARED)
def cerca(s): p, R = mano_de(M_PARED); return p + V(.02, -.10, -.02), R
D_POS = [(2.15, (2.15, .15)), (4.35, (1.17, 1.44)), (4.9, (1.17, 1.44)), (6.0, (1.22, 1.41)), (9.2, (1.22, 1.41)), (10.3, (1.14, 1.33))]; D_GIRO = [(2.15, 219), (3.5, 214), (4.4, 181), (5.2, 181), (6.2, 188), (8.9, 188), (10.2, 207)]
D_CAB = [(2.2, (6, 0, 0)), (3.6, (2, -10, 0)), (4.5, (0, 14, 0)), (5.5, (8, 6, 7)), (7.2, (12, 2, 9)), (8.0, (10, 2, 9)), (8.35, (-3, -4, 4)), (9.2, (-2, -4, 2)), (10.0, (12, -8, 0)), (11, (15, -10, 0))]; D_ENC = [(3.5, 8), (4.5, 10), (5.6, 8), (8.0, 9), (8.4, 4), (9.4, 5), (10.4, 9)]
MA.corta(); cierra(MD, fr('D', 0), suelta=1, puno=0); MA.ant = None
for n in range(fr('D', 0), fr('D', 11) + 1):
    t = (n - fr('D', 0)) / FPS; cierra(MI, n, puno=sm((t - 4.25) / .3)); cierra(MD, n, suelta=1, puno=0)
    MA.cuadro(n, t, curva(D_POS, t), curva(D_GIRO, t).x, 4 * sm((t - 3.9) / .5) * (1 - sm((t - 4.8) / .6)), curva(D_ENC, t).x, tuple(curva(D_CAB, t)), {'L': 8 * sm((t - 3.9) / .5) - 3 * sm((t - 5) / .6)},
        {'L': lambda s: mezcla([(3.0, COLG), (4.2, cerca), (4.5, pared_), (4.68, pared_), (5.6, oreja), (9.1, oreja), (9.5, separa), (10.45, tiende)], t, s), 'R': COLG}, {'L': tuple(V(.45, .75, -.55).lerp(V(.40, -.05, -.92), sm((t - 3.4) / .7)).lerp(V(.72, -.42, -.55), sm((t - 4.7) / .7)).lerp(V(.60, .10, -.80), sm((t - 9.1) / 1.3)))}, {'L': 100 - 30 * sm((t - 9.1) / .5)})
    if t >= T_COGE - .01: H_ = Matrix.Translation(MI.location) @ MI.rotation_quaternion.to_matrix().to_4x4() @ G; clave(aur_m, 'location', n, H_.to_translation()); clave(aur_m, 'rotation_quaternion', n, H_.to_quaternion()); (INFORME.append(('auricular al descolgar', (H_.to_translation() - M_PARED.to_translation()).length)) if t < T_COGE + .05 else None)
cable2 = muelle('cable_madre', (.90, Y1 - .08, TZ - .11), (1.0, 1.5, 1.42), .34)
def ata_cable():      # el cable acaba siempre en la punta de abajo del auricular
    fin = aur_m.evaluated_get(bpy.context.evaluated_depsgraph_get()).matrix_world @ V(0, -.012, -.112); ini = V(.90, Y1 - .08, TZ - .11)
    for p, q in zip(cable2.data.splines[0].points, rizo(ini, fin, max(.06, .40 - .22 * (fin - ini).length))): p.co = (*q, 1)
    bpy.context.view_layer.update()
for o, on in ((colgado, 0), (cable1, 0)):
    for h in hijos(o): h.hide_render = False; h.keyframe_insert('hide_render', frame=1); h.hide_render = True; h.keyframe_insert('hide_render', frame=fr('D', T_COGE))
for o in (aur_m, cable2):
    for h in hijos(o): h.hide_render = True; h.keyframe_insert('hide_render', frame=1); h.hide_render = False; h.keyframe_insert('hide_render', frame=fr('D', T_COGE))

for o in hijos(colgado) + [cable1]:
    o.hide_render = False; o.keyframe_insert('hide_render', frame=fr('C', 0))
# ---- E · la llamada: se lo tiende ella; el auricular llena el plano y se entra en él
aur = auricular('aur_mikel'); aur.rotation_mode = 'QUATERNION'; Q_E = Euler((radians(8), radians(-24), radians(180 + 14))).to_matrix(); AE = V(.0, -.44, 1.33)
aur.location = AE; aur.rotation_quaternion = Q_E.to_quaternion(); bpy.context.view_layer.update(); M_E = Matrix.Translation(AE) @ Q_E.to_4x4(); boca = M_E @ V(0, .02, .083)
camara('E', [(0, (.10, -.98, 1.40)), (6.6, tuple(boca + V(.012, -.13, .012))), (8, tuple(boca + V(.0, -.016, .0)))], [(0, tuple(M_E @ V(0, 0, .02))), (5, tuple(boca)), (8, tuple(boca))], 45, f=2.4, vaiven=.0015)
zd = V(0, 0, 1); bd = V(.7071, .7071, 0); R_GD = Matrix((bd.cross(zd), bd, zd)).transposed(); GDI = (Matrix.Translation(V(.088, .012, -.012) * ESC - R_GD @ V(0, -.017, 0)) @ R_GD.to_4x4()).inverted()
MA.corta()
for n in range(fr('E', 0), fr('E', 8) + 1):
    t = (n - fr('E', 0)) / FPS; tmb = (1 - sm((t - 4.5) / 2)); M_ = Matrix.Translation(V(.0022 * mt.sin(t * 1.3), .0015 * mt.sin(t * .9), .0028 * mt.sin(t * 1.75)) * tmb) @ M_E; clave(aur, 'location', n, M_.to_translation()); H_ = M_ @ GDI
    if t == 0:      # el cuerpo se coloca para que el antebrazo salga recto de la muñeca y el codo cuelgue
        F_ = (H_.to_3x3() @ V(1, 0, 0)); print('MANO E', H_.to_translation(), F_); El_ = H_.to_translation() - F_ * MA.L[-1][1]; Gz = Matrix.Rotation(radians(8), 3, 'Z'); S_ = El_ + V(.03, .05, .98).normalized() * MA.L[-1][0]; P_E = S_ - Gz @ MA.S0[-1]; po_ = Gz.transposed() @ (El_ - (S_ + H_.to_translation()) / 2); COD_E = (-po_.x, po_.y, po_.z); print('CUERPO E', P_E)
    MA.cuadro(n, t, tuple(P_E), 8, 0, 0, (6, 0, 0), {}, {'R': lambda s: (H_.to_translation(), H_.to_3x3())}, {'R': COD_E}, {'R': 180}); cierra(MD, n, suelta=0, puno=1)
cable3 = muelle('cable_mikel', tuple(M_E @ V(0, -.01, -.1)), (.93, 1.9, 1.3), .5, .009, 70)

# ---- F · el buzón (decorado aparte, en x = 20)
BX = 20.
box('f_pared', (3, .1, 2.6), (BX, .05, 1.3), pbr('i_portal', 'peeling_painted_wall', scale=.7, val=.7)); box('f_suelo', (3, 3, .1), (BX, -1.5, -.05), suelo)
for i in range(6):
    cx, cz = BX - .30 + (i % 3) * .30, 1.44 - (i // 3) * .25
    for sz, lc in (((.28, .012, .23), (cx, -.006, cz)), ((.28, .2, .008), (cx, -.1, cz + .112)), ((.28, .2, .008), (cx, -.1, cz - .112)), ((.008, .2, .23), (cx - .137, -.1, cz)), ((.008, .2, .23), (cx + .137, -.1, cz))): box('f_caja', sz, lc, chapa)
    pv = empty('f_puerta%d' % i, (cx - .135, -.202, cz)); box('f_p', (.268, .006, .218), (.135, 0, 0), chapa, bevel=.002, parent=pv); box('f_ran', (.15, .004, .012), (.135, -.004, .062), negro, parent=pv); box('f_et', (.11, .003, .034), (.135, -.004, .012), material('i_et', (.75, .7, .55), .8, grime=.3, ao=False), parent=pv); cyl('f_cer', .011, .008, (.235, -.005, -.03), laton, rot=(radians(90), 0, 0), parent=pv)
    text('f_tx', ('5º IZDA.', '6º DCHA.', '4º IZDA.', '3º DCHA.', '7 BAJO', '2º IZDA.')[i], (.135, -.0062, .012), .019, oscuro, extrude=.0002, parent=pv)
bu = bpy.data.objects['f_puerta4']; cx, cz = BX, 1.19
torus('ll_c', .0065, .0014, (.235, -.030, -.03), laton, rot=(0, radians(90), 0), parent=bu, seg=22); rod('ll_c', (.235, -.024, -.03), (.235, -.007, -.03), .0018, laton, parent=bu)      # la llavecita del buzón, puesta
BU_G = [(0, 0), (1.0, 0), (1.9, -62), (2.7, -101), (7, -104)]
for k_ in 'FV':
    for n in range(fr(k_, 0), fr(k_, FIN[k_] - INI[k_]) + 1): clave(bu, 'rotation_euler', n, (0, 0, radians(curva(BU_G, (n - fr(k_, 0)) / FPS).x)))
llave = empty('llave', (cx + .01, -.105, cz - .1055), (0, 0, radians(-14))); torus('ll_a', .0125, .0026, (0, 0, .003), laton, parent=llave, seg=28); rod('ll_t', (.012, 0, .003), (.062, 0, .003), .0028, laton, parent=llave)
for dx, w in ((.046, .009), (.053, .012), (.060, .008)): box('ll_d', (.004, w, .0025), (dx, w / 2, .003), laton, parent=llave)
exec(compile(open(r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts\intro2_etiqueta.py', encoding='utf-8').read(), 'etiqueta', 'exec'))
camara('F', [(0, (BX + .22, -.86, 1.42)), (1.3, (BX + .20, -.82, 1.41)), (3.6, (BX + .05, -.43, 1.31)), (7, (BX + .04, -.40, 1.30))], [(0, (BX, -.1, 1.22)), (3.2, (BX + .01, -.1, 1.12)), (7, (BX + .01, -.1, 1.115))], 45, [(0, (BX, -.2, 1.19)), (3, (BX + .01, -.11, 1.09)), (5.0, (BX + .01, -.11, 1.09)), (5.6, (BX - .01, -.185, 1.15))], f=3.4)
light('f_luz', 'SPOT', (BX + .25, -1.3, 1.95), 210, (1, .78, .5), rot=(radians(58), 0, radians(11)), size=.05, spot=80); light('f_fria', 'AREA', (BX - 1.0, -1.5, 1.7), 30, (.4, .58, 1), rot=(radians(75), 0, radians(-50)), size=.8)
mf = hacer_mano('mano_buzon', {'coge': P_ANILLA, 'abre': P_SUELTA, 'tira': P_PAPEL}, mat=MK); K0 = V(cx + .01, -.105, cz - .1055); R_F = Matrix.Rotation(radians(50), 3, 'Z') @ Matrix.Rotation(radians(-30), 3, 'Y') @ RFS((.10, .80, -.62), (-1, 0, 0)); ZG = .0155;   # más baja, los dedos se hunden en el fondo
clave(llave, 'location', fr('F', 0), K0); clave(llave, 'rotation_euler', fr('F', 0), (0, 0, radians(-14)))
F_MANO = [(3.3, (.12, -.30, .06)), (4.35, (.012, -.03, .045)), (4.7, (0, 0, ZG)), (4.95, (0, 0, ZG)), (5.6, (-.012, -.07, .100)), (6.5, (-.008, -.082, .104)), (7, (.14, -.27, .05))]
abre_buzon('F', 3.25)
def _giro_f(t): return Matrix.Rotation(radians(18 * sm((t - 5.0) / .8)), 3, 'Z') @ Matrix.Rotation(radians(-26 * sm((t - 6.3) / .7)), 3, 'X')      # la muñeca gira un poco al levantar la llave
def _pos_f(t): return K0 + (curva(F_MANO, t) - V(0, 0, ZG) if t >= 4.9 else V(0, 0, 0))
for n in range(fr('F', 3.3), fr('F', 7) + 1):
    t = (n - fr('F', 0)) / FPS; d_ = curva(F_MANO, t); R_ = _giro_f(t) @ R_F; x = 1 - sm((t - 4.35) / .35); c_ = V(*mf['centros']['coge']).lerp(V(*mf['centros']['abre']), x); pon_mano(mf, n, K0 + d_, R_, c_); cierra(mf, n, abre=x, tira=0)
    if t >= 4.9: clave(llave, 'location', n, _pos_f(t)); clave(llave, 'rotation_euler', n, (_giro_f(t) @ Matrix.Rotation(radians(-14), 3, 'Z')).to_euler('XYZ', llave.rotation_euler))
def _ancla_f(n): t = (n - fr('F', 0)) / FPS; return _pos_f(t) + _giro_f(t) @ (Matrix.Rotation(radians(38), 3, 'Z') @ V(-.0088, 0, 0) + V(0, 0, .003))      # el punto de la anilla por donde pasa la arandela
AR_E, ET_E = etiqueta(_ancla_f, fr('F', 0), fr('F', 7), _ancla_f(fr('F', 0)), Matrix.Rotation(radians(42), 3, 'Z') @ V(-1, 0, 0), acero, oscuro, cara=lambda n: _giro_f((n - fr('F', 0)) / FPS) @ (Matrix.Rotation(radians(42), 3, 'Z') @ V(-1, 0, 0)), cajas=[((cx - .14, -.2, cz - .116), (cx + .14, 0, cz - .108)), ((cx + .133, -.2, cz - .115), (cx + .141, 0, cz + .115)), ((cx - .14, -.012, cz - .115), (cx + .14, .02, cz + .115))])

# ---- G · la madre en la puerta; la puerta se cierra
for d in (-1, 1): box('g_muro', (.1, 4.2, 2.6), (PX + d * .72, Y1 + .14 + 2.1, 1.3), pared)
box('g_suelo', (1.5, 4.2, .1), (PX, Y1 + 2.2, -.051), suelo); box('g_techo', (1.5, 4.2, .1), (PX, Y1 + 2.2, 2.65), techo)
exec(compile(open(r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts\intro2_puerta.py', encoding='utf-8').read(), 'puerta', 'exec'))
HJ = V(PX + .45, Y1 - .105, 0); hojap = empty('g_puerta', HJ); box('g_h', (.90, .04, 2.09), (-.45, 0, 1.045), madera_v, bevel=.005, parent=hojap); [box('g_cu', (.6, .012, .8), (-.45, sy * .022, z), madera_v, bevel=.01, parent=hojap) for z in (.52, 1.5) for sy in (-1, 1)]
for sy in (-1, 1): ell('g_po', (.027, .027, .027), (-.81, sy * .062, 1.02), laton, parent=hojap); rod('g_pv', (-.81, sy * .02, 1.02), (-.81, sy * .05, 1.02), .010, laton, parent=hojap)
def G_PUERTA(t):      # mientras tira del pomo (6,05-6,5) la puerta coge velocidad; suelta, va sola y el roce la frena un poco: nadie la empuja, no puede acelerar
    w = 54.23; u, v = min(.45, max(0, t - 6.05)), min(1.75, max(0, t - 6.5)); return max(0, 100 - w * (u * u / .9 + v - .15 * v * v / 3.5))
G_POS = [(0, (PX - .04, Y1 - .40)), (4.2, (PX - .04, Y1 - .40)), (5.2, (PX - .05, Y1 - .98)), (5.95, (PX + .12, Y1 - 1.13)), (6.85, (PX - .10, Y1 - 1.18)), (7.7, (PX - .12, Y1 - 1.42)), (9, (PX - .12, Y1 - 1.42))]; G_CAB = [(0, (4, 0, 0)), (.7, (9, 6, 2)), (1.5, (2, 0, 0)), (3.0, (1, 2, 4)), (3.6, (3, 0, 3)), (4.5, (13, -4, 2)), (5.4, (8, -12, 0)), (6.2, (4, -10, 0)), (8, (4, 0, 0))]
def junta(d): return lambda s: (s.M @ (V(-.085, -.214, .985) if d < 0 else V(.060, -.287, .993)), s.M.to_3x3() @ base_mano((-d * .80, -.30, -.42), (0, 1, .15 if d < 0 else -.30)))
R_PO = Matrix(((.826, -.386, -.411), (-.510, -.203, -.836), (.239, .900, -.365))).to_quaternion().to_matrix(); O_PO = V(-.0008, .0145, -.0272)      # hallado por cálculo: los dedos rodean el pomo sin entrar en él ni en la puerta
def pomo(s):
    tt = t if t < 6.5 else 6.5 + .3 * (1 - mt.exp(-(t - 6.5) / .3)); R_ = Matrix.Rotation(radians(G_PUERTA(tt)), 3, 'Z'); sale = sm((t - 6.5) / .40); return mun(MD, 'pomo', HJ + R_ @ (V(-.81, .062, 1.02) + O_PO + V(-.03, .10, 0) * sale), R_ @ R_PO)
media = lambda q: (q.M @ V(-.24, -.24, 1.0), q.M.to_3x3() @ base_mano((-.1, -.7, -.7), (.9, .1, -.2)))
MA.corta()
for n in range(fr('G', 0), fr('G', 9) + 1):
    t = (n - fr('G', 0)) / FPS; clave(hojap, 'rotation_euler', n, (0, 0, radians(G_PUERTA(t)))); x_ = sm((t - 5.3) / .5) * (1 - sm((t - 6.45) / .25)); cierra(MD, n, suelta=1 - x_, puno=0, pomo=x_); cierra(MI, n, puno=0)
    MA.cuadro(n, t, curva(G_POS, t), 180 + 28 * sm((t - 4.9) / .95) - 14 * sm((t - 7.0) / .8), 0, 7 + 2 * sm((t - 3.8) / .8) - 2 * sm((t - 4.8) / .6), tuple(curva(G_CAB, t)), {'R': 5 * sm((t - 5.2) / .6)}, {'R': lambda s: mezcla([(4.2, junta(-1)), (4.75, media), (5.95, pomo), (6.5, pomo), (7.35, media), (8.2, COLG)], t, s), 'L': lambda s: mezcla([(4.2, junta(1)), (4.85, lambda q: (q.M @ V(.215, -.235, .885), q.M.to_3x3() @ base_mano((.05, -.5, -.85), (-.9, .1, -.2)))), (5.6, COLG)], t, s)}, {'R': tuple(V(.45, .75, -.55).lerp(V(.20, .80, -.60), sm((t - 4.2) / .7))), 'L': tuple(V(.45, .75, -.55).lerp(V(.30, .80, -.55), sm((t - 4.2) / .7)))}, tope={'R': 75, 'L': 75})
    if t < 7.4 and MA.largos and MA.largos[-1][0] == n: print('CORTO G', round(t, 2), MA.largos[-1])
camara('G', [(0, (PX + .02, Y1 + 1.75, 1.50)), (9, (PX + .0, Y1 + 2.65, 1.52))], [(0, (PX - .02, Y1, 1.40)), (9, (PX - .02, Y1, 1.36))], 35, f=2.6)
contra = light('g_contra', 'AREA', (PX - .1, Y1 - 1.75, 1.80), 0, (1, .64, .34), rot=(radians(78), 0, 0), size=.9)
cara = light('g_cara', 'AREA', (PX - .3, Y1 + 1.5, 1.9), 0, (.60, .62, .78), rot=(radians(-65), 0, 0), size=.4)
for l, e in ((contra, 74), (cara, 11)):
    for k, v in (('A', 0), ('G', e), ('C', 0)): l.data.energy = v; l.data.keyframe_insert('energy', frame=fr(k, 0))
    for fc in _curvas(l.data): [setattr(q, 'interpolation', 'CONSTANT') for q in fc.keyframe_points]
clave(hojap, 'rotation_euler', fr('C', 0), (0, 0, radians(100)))
exec(compile(open(r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts\intro2_espera.py', encoding='utf-8').read(), 'espera', 'exec'))
cen = [light('l_aur', 'AREA', (-.42, -.82, 1.62), 0, (1, .7, .42), size=.35), 3.2]; aim(cen[0], boca)
for k, v in (('A', 0), ('E', cen[1]), ('F', 0), ('C', 0)): cen[0].data.energy = v; cen[0].data.keyframe_insert('energy', frame=fr(k, 0))
for fc in _curvas(cen[0].data): [setattr(q, 'interpolation', 'CONSTANT') for q in fc.keyframe_points]

# ---- qué se ve en cada plano (también las luces: las que no tocan llenaban la memoria de sombras)
visible(de('f_luz', 'f_fria'), 'FV'); visible([contra, cara] + PUERTA_, 'G'); visible([lz, lz2] + de('l_techo'), 'ABCDEGK'); visible([lv], 'ABCDEGKT'); visible([cen[0]], 'E'); bpy.data.objects['l_techo'].data.use_shadow = False
visible(MA.partes + [MD, MI] + PUNOS, 'ABDEGKT'); visible([mk], 'C'); visible([mf], 'FV'); visible(hijos(boli) + [an, ca, so], 'C'); visible([per], 'B')
visible(de('p_mikel', 'p_mikel_f', 'p_madre', 'p_madre_f') + hijos(grupo) + de('cuchara_m', 'cuchara', 'vaso', 'servilleta'), 'ABDEGK'); visible(de('p_mikel_s', 'p_madre_s'), 'ABDEG'); visible(VAHO, 'AB'); visible(de('pan', 'tabla'), 'ADEGK'); visible(hijos(llave) + hijos(AR_E) + hijos(ET_E), 'F'); espera_visibles()
visible(hijos(aur) + [cable3], 'E')
for o in hijos(aur_m) + [cable2]:
    o.hide_render = True; o.keyframe_insert('hide_render', frame=fr('E', 0))
for o in bpy.data.objects:     # las visibilidades y los objetos que cambian de sitio entre planos, a saltos
    if o.animation_data and o.animation_data.action:
        for fc in _curvas(o):
            if fc.data_path == 'hide_render': [setattr(q, 'interpolation', 'CONSTANT') for q in fc.keyframe_points]
            elif o in (MA.r, MA.arm, MD, MI, llave, hojap, grupo, mf, bu) or o.name.startswith('vaso'):
                ks = list(fc.keyframe_points); ini = [fr(k, 0) for k in INI] + [fr('K', 3.2), fr('K', 6.4)]
                for q, r in zip(ks, ks[1:]):
                    if any(q.co.x < i <= r.co.x for i in ini): q.interpolation = 'CONSTANT'
AGARRES = [(36, 76), (fr('B', 7.55), fr('B', 9.4)), (fr('D', 4.5), fr('D', 9.1)), (fr('D', 10.3), fr('D', 11)), (fr('E', 0), fr('E', 8) - 1), (fr('G', 5.95), fr('G', 7.2))]; print('LARGOS', len(MA.largos), 'en agarres:', [x for x in MA.largos if any(a_ <= x[0] <= b_ for a_, b_ in AGARRES)][::4]); print('INFORME', INFORME, 'ANGULOS', [(k_, v_) for k_, v_ in MA.ang.items() if k_[0] % 12 == 0 and v_ > 45 and any(a_ <= k_[0] <= b_ for a_, b_ in AGARRES)])

# ------------------------------------------------------------------ render
r = scene.render; r.engine = 'CYCLES'; cy = scene.cycles; _p = bpy.context.preferences.addons['cycles'].preferences; _p.compute_device_type = 'OPTIX'; _p.get_devices()
for _d in _p.devices: _d.use = _d.type == 'OPTIX'
cy.device = 'GPU'; cy.samples = 96 if PCT == 100 else 24; cy.use_adaptive_sampling = True; cy.adaptive_threshold = .02; cy.use_denoising = True; cy.denoiser = 'OPTIX'; cy.denoising_input_passes = 'RGB_ALBEDO_NORMAL'
cy.max_bounces = 12; cy.diffuse_bounces = 3; cy.glossy_bounces = 4; cy.transmission_bounces = 12; cy.transparent_max_bounces = 32; cy.sample_clamp_indirect = 3; cy.caustics_reflective = cy.caustics_refractive = False; cy.blur_glossy = 1; r.use_persistent_data = True
scene.view_settings.exposure = .5;  BG.inputs[0].default_value = (.002, .0025, .004, 1)
r.resolution_x, r.resolution_y, r.resolution_percentage, r.fps = 1280, 720, PCT, FPS; r.use_motion_blur = PCT == 100; r.motion_blur_shutter = .4; r.motion_blur_position = 'START'
r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGB'; r.use_overwrite = False; scene.frame_start, scene.frame_end = 1, 101 * FPS
os.makedirs(OUT, exist_ok=True)
EXPO = {'A': .35, 'B': .25, 'C': .05, 'D': .8, 'E': .5, 'F': .3, 'G': .35, 'K': -.15, 'T': .9, 'V': .4}
def saca(f):
    p = os.path.join(OUT, 'c_%04d.png' % f)
    if PCT == 100 and os.path.exists(p): return
    scene.frame_set(f); scene.camera = [m.camera for m in sorted(scene.timeline_markers, key=lambda m: m.frame) if m.frame <= f][-1]; k_ = [q for q, i, _ in PLANOS if i * FPS < f][-1]; scene.view_settings.exposure = EXPO.get(k_, .4); r.filepath = p
    if INI['D'] * FPS < f <= FIN['D'] * FPS: ata_cable()
    import time; t0_ = time.time(); bpy.ops.render.render(write_still=True); print('SEG', f, round(time.time() - t0_, 1), flush=True)
if QUE.startswith(('rev', 'mira')): exec(compile(open(r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts\intro2_comprueba.py', encoding='utf-8').read(), 'comprueba', 'exec'), globals())
elif '-' in QUE: [saca(f) for f in range(*(int(x) + i for i, x in enumerate(QUE.split('-'))))]
elif QUE: [saca(int(x)) for x in QUE.split(',')]
print('intro cocina lista')
