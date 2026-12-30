# Lo que pasa en cada plano (lo ejecuta intro_cocina.py, con sus mismas funciones). Manos y madre: intro_figuras.py.
def RFS(f, s): s = V(*s).normalized(); f = V(*f); f = (f - s * f.dot(s)).normalized(); n = s.cross(f); return Matrix((f, n, s)).transposed()     # dedos hacia f y pulgar hacia s (mano derecha)
def mat_mikel(): p, a_, m = mano('mano_tmp'); mt_ = m.data.materials[0]; [bpy.data.objects.remove(o, do_unlink=True) for o in (m, a_, p)]; return mt_
ESC = .93; MA = MadreMeshy(); MA.mat_puno = material('i_puno', (.040, .011, .013), .92, grime=.1, ao=False); P_PLATO, P_PAPEL, P_SUELTA, P_PUNO, P_BOLI, P_ANILLA = PINZA(.006), PINZA(.0035), SUELTA_(), PUNO(), PINZA(.0086), PINZA(.027)
MA.manos['R'] = hacer_mano('mm_der', {'plato': P_PLATO, 'suelta': P_SUELTA, 'puno': P_PUNO}, corte=-.014, mat=_mano_base()['lana'], escala=ESC); MA.manos['L'] = hacer_mano('mm_izq', {'suelta': P_SUELTA, 'puno': P_PUNO}, izquierda=True, corte=-.014, mat=_mano_base()['lana'], escala=ESC)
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
MA.corta(); INFORME = []
for n in range(fr('A', 0), fr('A', 8) + 1):
    t = (n - fr('A', 0)) / FPS; box_ = {}
    def coge(s):
        p, u = plato_en(s, t); grupo.location = p - PF + PF * 0; box_['p'] = p; g = p + u * ARR + V(0, 0, .0268); s_ = V(0, 0, 1) * .93 + u * .20 - u * .55 * .35; return mun(MD, 'plato', g, RFS(-u * .9 - V(0, 0, .42), s_))
    def aparta(s): g = PF + U_F * (ARR + .05) + V(.02, .0, .12); return mun(MD, 'suelta', g, RFS(-U_F * .6 - V(0, 0, .8), V(-.3, .1, .9)))
    def recoge(s): return s.M @ V(-.17, -.17, .985), s.M.to_3x3() @ base_mano((.45, -.75, -.30), (.75, .45, -.2))      # la mano vuelve por encima de la mesa, no a través
    def apoya(s): return V(.70, .575, Z + .060), base_mano((-.25, -.95, -.30), (0, .25, -1))
    MA.cuadro(n, t, curva(A_POS, t), curva(A_GIRO, t).x, curva(A_INCL, t).x, curva(A_ENC, t).x, tuple(curva(A_CAB, t)), {'R': 3 * sm((t - 1.6) / 1) * (1 - sm((t - 3.2) / .8))},
        {'R': lambda s: mezcla([(3.15, coge), (3.75, aparta), (4.6, recoge), (5.7, recoge), (6.6, COLG)], t, s), 'L': lambda s: mezcla([(1.7, COLG), (2.5, apoya), (3.35, apoya), (4.3, COLG)], t, s)}, tope={'R': 180 - 130 * sm((t - 3.12) / .45), 'L': 75})
    if t <= 3.15: clave(grupo, 'location', n, box_['p'] - PF)
    x = sm((t - 3.0) / .3); cierra(MD, n, suelta=x, puno=0)
clave(grupo, 'location', fr('A', 3.2), (0, 0, 0))

# ---- B · el periódico: se lee y ella le da la vuelta, cogido por el canto
per = hoja('periodico', .46, .322, imagen('i_per', 'portada.png', dorso='dorso.png'), 40, 28, .0003); per.shape_key_add(name='b'); kc = per.shape_key_add(name='curva')
for v in kc.data: v.co.z += .030 * (1 - (v.co.y / .161) ** 2)
B_PAG = [(7.6, (0, .005, 0)), (8.2, (.045, .085, 48)), (8.65, (.055, .150, 92)), (9.15, (.030, .100, 140)), (9.45, (.008, .040, 165)), (9.8, (0, .009, 180))]; B_C = [(7.6, 0), (8.2, .75), (8.65, 1), (9.2, .7), (9.8, 0)]
camara('B', [(0, (-.05, -.50, 1.44)), (5, (-.045, -.40, 1.36)), (11.5, (-.02, -.50, 1.46))], [(0, (-.04, .0, Z)), (11.5, (-.03, .02, Z))], 50, f=5)
MA.corta(); cierra(MD, fr('B', 0), suelta=0)
P0 = MD.data.shape_keys.key_blocks
for n in range(fr('B', 0), fr('B', 11.5) + 1):
    t = (n - fr('B', 0)) / FPS; pg = curva(B_PAG, t); c = curva(B_C, t).x; clave(per, 'location', n, (-.04, pg.x, Z + pg.y)); clave(per, 'rotation_euler', n, (radians(pg.z), 0, 0)); kc.value = c; kc.keyframe_insert('value', frame=n)
    Rp = Matrix.Rotation(radians(pg.z), 3, 'X'); canto = V(-.04, pg.x, Z + pg.y) + Rp @ V(.220, 0, .030 * c)
    def hoja_(s): return mun(MD, 'plato', canto + V(.024, 0, .017) * (1 - sm((t - 7.6) / .4)), RFS(V(-.94, 0, 0) + V(0, 0, -.34), Matrix.Rotation(radians(min(pg.z, 125)), 3, 'X') @ V(0, 0, 1)))
    def espera(s): return V(.62, .10, Z + .16), RFS((-.9, 0, -.3), (0, -.2, 1))
    def roza(s): return mun(MD, 'plato', V(.25, .02, Z + .05), RFS((-.9, 0, -.42), (0, -.25, 1)))
    def alisa(s): return mun(MD, 'suelta', V(.24, -.04, Z + .055), RFS((-.9, -.1, -.35), (0, -.95, .3)))
    MA.cuadro(n, t, (.60, .11, -.35), -88, 24 + 8 * sm((t - 6.4) / 1), 12, (10, 0, 0), {'R': 4}, {'R': lambda s: mezcla([(6.3, espera), (7.1, roza), (7.55, hoja_), (9.7, hoja_), (10.2, alisa), (11.1, espera)], t, s)}, tope={'R': 90})
    cierra(MD, n, suelta=max(.4 * (1 - sm((t - 7.2) / .35)), sm((t - 9.65) / .25)), puno=0)

# ---- C · el anuncio y la carta: firma y pone la dirección mientras lo cuenta
an = hoja('anuncio', .15, .105, imagen('i_an', 'anuncio.png'), 14, 10, .0003); an.location = (-.13, .05, Z + .004); an.rotation_euler = (0, 0, .09)
ca = hoja('carta', .26, .182, imagen('i_ca', 'carta.png', (.86, .85, .8)), 20, 14, .0002); ca.location = (.09, -.12, Z + .004); ca.rotation_euler = (0, 0, -.06)
so = hoja('sobre', .20, .11, imagen('i_so', 'sobre.png', (.8, .74, .62)), 8, 6, .0002); so.location = (.2, .1, Z + .003); so.rotation_euler = (0, 0, -.2)
def tinta(mat):        # lo que aún no ha escrito no se ve
    nt = mat.node_tree; N, L = nt.nodes, nt.links; tx = next(x for x in N if x.type == 'TEX_IMAGE'); sal = [l.to_socket for l in tx.outputs[0].links]; sp = N.new('ShaderNodeSeparateXYZ'); L.new(N.new('ShaderNodeTexCoord').outputs['UV'], sp.inputs[0]); u, v = sp.outputs[0], sp.outputs[1]
    val = [N.new('ShaderNodeValue') for _ in (0, 1)]; ab = math(N, L, 'LESS_THAN', v, .425); l2 = math(N, L, 'LESS_THAN', v, .345); l1 = math(N, L, 'SUBTRACT', ab, l2)
    oc = math(N, L, 'ADD', math(N, L, 'MULTIPLY', l1, math(N, L, 'GREATER_THAN', u, val[0].outputs[0])), math(N, L, 'MULTIPLY', l2, math(N, L, 'GREATER_THAN', u, val[1].outputs[0]))); m_ = mix(N, L, 'MIX', oc, tx.outputs[0], rgb(N, (1, 1, 1)))
    for s_ in sal: L.new(m_, s_)
    return val
VT = tinta(ca.data.materials[0]); MK = mat_mikel(); mk = hacer_mano('mano_mikel', {'boli': P_BOLI}, mat=MK)
boli = empty('boli', (0, 0, 0)); rod('b_c', (0, 0, .012), (0, 0, .138), .0042, material('i_boli', (.02, .06, .3), .25, grime=0, ao=False, coat=.5), parent=boli); rod('b_p', (0, 0, 0), (0, 0, .014), .0008, laton, parent=boli, r2=.004)
RC = Matrix.Rotation(-.06, 3, 'Z'); en_carta = lambda u, v: V(.09, -.12, Z + .0045) + RC @ V((u - .5) * .26, (v - .5) * .182, 0)
EJE = V(.34, -.46, .82).normalized(); dl = V(.76, .65, 0).normalized(); Ls = Matrix((dl, V(0, 0, 1).cross(dl), V(0, 0, 1))).transposed(); sw = V(-.80, -.45, .35); sw = (sw + EJE * -sw.dot(EJE)).normalized(); Ws = Matrix((-EJE, sw.cross(-EJE), sw)).transposed(); R_BOLI = Ws @ Ls.transposed()
C_U = [(4.75, (.076, .372)), (6.15, (.150, .372)), (6.65, (.076, .299)), (9.55, (.418, .299))]
for n in range(fr('C', 0), fr('C', 10.5) + 1):
    t = (n - fr('C', 0)) / FPS; uv = curva(C_U, t) if t > 4.75 else V(.076, .372, 0)
    if t <= 4.75: uv = V(.076, .372, 0)
    esc = sm((t - 4.75) / .35) * (1 - sm((t - 5.8) / .35)) + sm((t - 6.65) / .35) * (1 - sm((t - 9.2) / .35)); pt = en_carta(uv.x, uv.y); tr = V(.0009 * mt.sin(t * 34), .0016 * mt.sin(t * 27 + 1) + .0008 * mt.sin(t * 49), 0) * esc      # el temblor de escribir entra y sale poco a poco: de golpe, la manga daba un tirón
    alto = .009 * mt.sin(pi * min(1, max(0, (t - 6.15) / .5))) ** 2 + .035 * (1 - sm((t - 4.2) / .5)) + .02 * sm((t - 9.6) / .6); lejos = 1 - sm((t - 2.6) / 2.0); pt = pt + tr + V(.17 * lejos + .05 * sm((t - 9.6) / .9), -.09 * lejos - .02 * sm((t - 9.6) / .9), alto)
    inc = Matrix.Rotation(.05 * mt.sin(t * 13) * esc, 3, 'Z') @ Matrix.Rotation(-.10 * lejos, 3, 'Z'); e_ = inc @ EJE
    boli.rotation_mode = 'QUATERNION'; clave(boli, 'location', n, pt); clave(boli, 'rotation_quaternion', n, e_.to_track_quat('Z', 'Y')); pon_mano(mk, n, pt + e_ * .034, inc @ R_BOLI, mk['centros']['boli'])
    for vl, x in zip(VT, ((0 if t < 4.75 else uv.x if t < 6.2 else 1), (0 if t < 6.65 else uv.x if t < 9.55 else 1))): vl.outputs[0].default_value = x; vl.outputs[0].keyframe_insert('default_value', frame=n)
camara('C', [(0, (-.11, -.24, 1.12)), (3.8, (-.10, -.20, 1.08)), (6.2, (.02, -.42, 1.10)), (10.5, (.05, -.47, 1.13))], [(0, (-.12, .04, Z)), (3.8, (-.11, .035, Z)), (6, (.04, -.10, Z)), (10.5, (.055, -.11, Z))], 50, f=5)

# ---- D · suena el teléfono: entra, lo descuelga, escucha y se lo tiende
camara('D', [(0, (-.30, -1.0, 1.24)), (11, (-.02, -.62, 1.28))], [(0, (.62, 1.9, 1.16)), (11, (.84, 1.9, 1.28))], 38, [(0, (.9, 1.95, 1.4)), (11, (.93, 1.6, 1.4))], f=2.2)
aur_m = auricular('aur_madre'); aur_m.rotation_mode = 'QUATERNION'; T_COGE = 4.55
b_ = V(.7071, .7071, 0); zh = V(0, 0, -1); R_G = Matrix((b_.cross(zh), b_, zh)).transposed(); G = Matrix.Translation(V(.088, .012, 0) * ESC - R_G @ V(0, -.017, 0)) @ R_G.to_4x4(); GI = G.inverted()
M_PARED = Matrix.Translation(V(.98 - .02 - .055, Y1 - .02 - .078, TZ + .005))
def mano_de(M_): H_ = M_ @ GI; return H_.to_translation(), H_.to_3x3()
def oreja(s):
    zz = V(.10, .40, .90).normalized(); yy = V(-1, .08, 0); yy = (yy - zz * yy.dot(zz)).normalized(); R_ = Matrix((yy.cross(zz), yy, zz)).transposed(); c_ = V(.087, .014, 1.530) - yy * .021 - zz * .083; return mano_de(s.M @ s.D['hd'] @ Matrix.Translation(c_) @ R_.to_4x4())
def tiende(s): yy = V(-.55, -.82, .1).normalized(); zz = V(.1, .05, 1); zz = (zz - yy * zz.dot(yy)).normalized(); R_ = Matrix((yy.cross(zz), yy, zz)).transposed(); return mano_de(Matrix.Translation(V(.74, 1.00, 1.27)) @ R_.to_4x4())
def pared_(s): return mano_de(M_PARED)
def cerca(s): p, R = mano_de(M_PARED); return p + V(.02, -.10, -.02), R
def regazo(s): return s.M @ V(-.03, -.20, 1.02), s.M.to_3x3() @ base_mano((.85, -.35, .1), (0, 1, .2))
D_POS = [(2.15, (2.15, .15)), (4.35, (1.17, 1.44)), (4.9, (1.17, 1.44)), (6.0, (1.22, 1.41)), (9.2, (1.22, 1.41)), (10.3, (1.14, 1.33))]; D_GIRO = [(2.15, 219), (3.5, 214), (4.4, 181), (5.2, 181), (6.2, 188), (8.9, 188), (10.2, 207)]
D_CAB = [(2.2, (6, 0, 0)), (3.6, (2, -10, 0)), (4.5, (0, 14, 0)), (5.5, (8, 6, 7)), (7.2, (12, 2, 9)), (8.0, (10, 2, 9)), (8.35, (-3, -4, 4)), (9.2, (-2, -4, 2)), (10.0, (12, -8, 0)), (11, (15, -10, 0))]; D_ENC = [(3.5, 8), (4.5, 10), (5.6, 8), (8.0, 9), (8.4, 4), (9.4, 5), (10.4, 9)]
MA.corta(); cierra(MD, fr('D', 0), suelta=1, puno=0); MA.ant = None
for n in range(fr('D', 0), fr('D', 11) + 1):
    t = (n - fr('D', 0)) / FPS; cierra(MI, n, puno=sm((t - 4.25) / .3)); cierra(MD, n, suelta=1, puno=0)
    MA.cuadro(n, t, curva(D_POS, t), curva(D_GIRO, t).x, 4 * sm((t - 3.9) / .5) * (1 - sm((t - 4.8) / .6)), curva(D_ENC, t).x, tuple(curva(D_CAB, t)), {'L': 8 * sm((t - 3.9) / .5) - 3 * sm((t - 5) / .6)},
        {'L': lambda s: mezcla([(3.45, COLG), (4.2, cerca), (4.5, pared_), (4.68, pared_), (5.6, oreja), (9.1, oreja), (10.35, tiende)], t, s), 'R': lambda s: mezcla([(5.4, COLG), (6.6, regazo), (9.2, regazo), (10.3, COLG)], t, s)}, {'L': tuple(V(.45, .75, -.55).lerp(V(.40, -.05, -.92), sm((t - 3.4) / .7)).lerp(V(.72, -.42, -.55), sm((t - 4.7) / .7)).lerp(V(.45, .2, -.85), sm((t - 9.2) / .9)))}, {'L': 100})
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
mf = hacer_mano('mano_buzon', {'coge': P_ANILLA, 'abre': P_SUELTA}, mat=MK); K0 = V(cx + .01, -.105, cz - .1055); R_F = Matrix.Rotation(radians(50), 3, 'Z') @ Matrix.Rotation(radians(-30), 3, 'Y') @ RFS((.10, .80, -.62), (-1, 0, 0)); ZG = .0155;   # más baja, los dedos se hunden en el fondo
clave(llave, 'location', fr('F', 0), K0); clave(llave, 'rotation_euler', fr('F', 0), (0, 0, radians(-14)))
F_MANO = [(3.3, (.12, -.30, .06)), (4.7, (.012, -.03, .045)), (5.1, (0, 0, ZG)), (5.45, (0, 0, ZG)), (6.0, (.01, -.05, .035)), (7, (.14, -.26, -.03))]
for n in range(fr('F', 3), fr('F', 7) + 1):
    t = (n - fr('F', 0)) / FPS; d_ = curva(F_MANO, t); g_ = 26 * sm((t - 5.5) / 1.2); R_ = Matrix.Rotation(radians(-g_), 3, 'X') @ R_F; x = 1 - sm((t - 4.75) / .35); c_ = V(*mf['centros']['coge']).lerp(V(*mf['centros']['abre']), x); pon_mano(mf, n, K0 + d_, R_, c_); cierra(mf, n, abre=x)
    if t >= 5.4: clave(llave, 'location', n, K0 + d_ - V(0, 0, ZG)); clave(llave, 'rotation_euler', n, (radians(-g_), 0, radians(-14)))

# ---- G · la madre en la puerta; la puerta se cierra
for d in (-1, 1): box('g_muro', (.1, 4.2, 2.6), (PX + d * .72, Y1 + .14 + 2.1, 1.3), pared)
box('g_suelo', (1.5, 4.2, .1), (PX, Y1 + 2.2, -.051), suelo); box('g_techo', (1.5, 4.2, .1), (PX, Y1 + 2.2, 2.65), techo)
HJ = V(PX + .45, Y1 - .105, 0); hojap = empty('g_puerta', HJ); box('g_h', (.90, .04, 2.09), (-.45, 0, 1.045), madera, bevel=.005, parent=hojap); [box('g_cu', (.6, .012, .8), (-.45, sy * .022, z), madera, bevel=.01, parent=hojap) for z in (.52, 1.5) for sy in (-1, 1)]
for sy in (-1, 1): ell('g_po', (.027, .027, .027), (-.81, sy * .062, 1.02), laton, parent=hojap); rod('g_pv', (-.81, sy * .02, 1.02), (-.81, sy * .05, 1.02), .010, laton, parent=hojap)
G_PUERTA = lambda t: 100 * (1 - min(1, max(0, (t - 6.05) / 1.80)) ** 1.7)
G_POS = [(0, (PX - .02, Y1 - .16)), (4.75, (PX - .02, Y1 - .16)), (6.05, (PX + .21, Y1 - 1.07)), (9, (PX + .19, Y1 - 1.09))]; G_CAB = [(0, (4, 0, 0)), (.7, (9, 6, 2)), (1.5, (2, 0, 0)), (3.0, (1, 2, 4)), (3.6, (3, 0, 3)), (4.5, (13, -4, 2)), (5.4, (8, -12, 0)), (6.2, (4, -10, 0)), (8, (4, 0, 0))]
def junta(d): return lambda s: (s.M @ V(d * .055, -.175 - .012 * (d > 0), .985 + .012 * d), s.M.to_3x3() @ base_mano((-d * .80, -.30, -.42), (0, 1, .15)))
def pomo(s):
    R_ = Matrix.Rotation(radians(G_PUERTA(t)), 3, 'Z'); g = HJ + R_ @ V(-.875, .0, 1.03); F_ = g - s.M @ V(-.17, .03, 1.25); return mun(MD, 'suelta', g, topa(MD, RFS(F_, V(0, 0, 1)), F_.normalized(), 25))
MA.corta()
for n in range(fr('G', 0), fr('G', 9) + 1):
    t = (n - fr('G', 0)) / FPS; clave(hojap, 'rotation_euler', n, (0, 0, radians(G_PUERTA(t)))); cierra(MD, n, suelta=1, puno=0); cierra(MI, n, puno=0)
    MA.cuadro(n, t, curva(G_POS, t), 180 + 4 * sm((t - 4.8) / .8), 0, 7 + 2 * sm((t - 3.8) / .8) - 2 * sm((t - 4.8) / .6), tuple(curva(G_CAB, t)), {'R': 5 * sm((t - 5.2) / .6)}, {'R': lambda s: mezcla([(4.7, junta(-1)), (5.95, pomo), (7.9, pomo), (8.6, COLG)], t, s), 'L': lambda s: mezcla([(4.7, junta(1)), (5.7, COLG)], t, s)})
camara('G', [(0, (PX + .02, Y1 + 1.75, 1.50)), (9, (PX + .0, Y1 + 2.65, 1.52))], [(0, (PX - .02, Y1, 1.40)), (9, (PX - .02, Y1, 1.36))], 35, f=2.6)
contra = light('g_contra', 'AREA', (PX - .1, Y1 - 1.75, 1.80), 0, (1, .64, .34), rot=(radians(78), 0, 0), size=.9)
cara = light('g_cara', 'AREA', (PX - .3, Y1 + 1.5, 1.9), 0, (.60, .62, .78), rot=(radians(-65), 0, 0), size=.4)
for l, e in ((contra, 74), (cara, 6.5)):
    for k, v in (('A', 0), ('G', e)): l.data.energy = v; l.data.keyframe_insert('energy', frame=fr(k, 0))
    for fc in _curvas(l.data): [setattr(q, 'interpolation', 'CONSTANT') for q in fc.keyframe_points]
cen = [light('l_aur', 'AREA', (-.42, -.82, 1.62), 0, (1, .7, .42), size=.35), 3.2]; aim(cen[0], boca)
for k, v in (('A', 0), ('E', cen[1]), ('F', 0)): cen[0].data.energy = v; cen[0].data.keyframe_insert('energy', frame=fr(k, 0))
for fc in _curvas(cen[0].data): [setattr(q, 'interpolation', 'CONSTANT') for q in fc.keyframe_points]

# ---- qué se ve en cada plano (también las luces: las que no tocan llenaban la memoria de sombras)
visible(de('f_luz', 'f_fria'), 'F'); visible([contra, cara], 'G'); visible([lz, lz2, lv] + de('l_techo'), 'ABCDEG'); visible([cen[0]], 'E'); bpy.data.objects['l_techo'].data.use_shadow = False
visible(MA.partes + [MD, MI] + PUNOS, 'ABDEG'); visible([mk], 'C'); visible([mf], 'F'); visible(hijos(boli) + [an, ca, so], 'C'); visible([per], 'B')
mf.hide_render = True; mf.keyframe_insert('hide_render', frame=fr('F', 0)); mf.hide_render = False; mf.keyframe_insert('hide_render', frame=fr('F', 3))      # quieta fuera de cuadro asomaba la manga
visible(de('p_mikel', 'p_mikel_f', 'p_mikel_s', 'p_madre', 'p_madre_f', 'p_madre_s') + hijos(grupo) + de('cuchara_m', 'cuchara', 'vaso', 'servilleta'), 'ABDEG'); visible(VAHO, 'AB'); visible(de('pan', 'tabla'), 'ADEG')
visible(hijos(aur) + [cable3], 'E')
for o in hijos(aur_m) + [cable2]:
    o.hide_render = True; o.keyframe_insert('hide_render', frame=fr('E', 0))
for o in bpy.data.objects:     # las visibilidades y los objetos que cambian de sitio entre planos, a saltos
    if o.animation_data and o.animation_data.action:
        for fc in _curvas(o):
            if fc.data_path == 'hide_render': [setattr(q, 'interpolation', 'CONSTANT') for q in fc.keyframe_points]
            elif o in (MA.r, MA.arm, MD, MI, llave):
                ks = list(fc.keyframe_points); ini = [fr(k, 0) for k in INI]
                for q, r in zip(ks, ks[1:]):
                    if any(q.co.x < i <= r.co.x for i in ini): q.interpolation = 'CONSTANT'
AGARRES = [(36, 76), (fr('B', 7.55), fr('B', 9.4)), (fr('D', 4.5), fr('D', 9.1)), (fr('D', 10.3), fr('D', 11)), (fr('E', 0), fr('E', 8) - 1), (fr('G', 5.95), fr('G', 7.2))]; print('LARGOS', len(MA.largos), 'en agarres:', [x for x in MA.largos if any(a_ <= x[0] <= b_ for a_, b_ in AGARRES)][::4]); print('INFORME', INFORME, 'ANGULOS', [(k_, v_) for k_, v_ in MA.ang.items() if k_[0] % 12 == 0 and v_ > 45 and any(a_ <= k_[0] <= b_ for a_, b_ in AGARRES)])

# ------------------------------------------------------------------ render
r = scene.render
try: r.engine = 'BLENDER_EEVEE'
except TypeError: r.engine = 'BLENDER_EEVEE_NEXT'
ee = scene.eevee
for k, v in (('taa_render_samples', 48), ('use_shadows', True), ('use_raytracing', True), ('use_shadow_jitter_viewport', False), ('use_fast_gi', True), ('shadow_pool_size', '1024')):
    if hasattr(ee, k): setattr(ee, k, v)
scene.view_settings.exposure = .5;  BG.inputs[0].default_value = (.002, .0025, .004, 1)
r.resolution_x, r.resolution_y, r.resolution_percentage, r.fps = 1280, 720, PCT, FPS; r.use_motion_blur = PCT == 100; r.motion_blur_shutter = .4; r.motion_blur_position = 'START'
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
