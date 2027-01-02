# Final malo · los planos de casa (02-01-2027). blender -b --python final1_cocina.py -- <papeles> <salida> [fotogramas] [porcentaje]
# G la puerta (3) · Q el periódico (4) · F el buzón (7) · I la cena (8) · J el teléfono (9) · L la voz del pasillo (10) · M el apagón (11) · N entra (12) · O, R y S el dial, el silencio y «¿Irene?» (13) · P el giro (14) · Z el dial en la cara (15)
PLANOS_ = [('G', 0, 15), ('Q', 15, 29), ('F', 29, 44), ('I', 44, 54), ('J', 54, 66), ('L', 66, 74), ('M', 74, 83), ('N', 83, 103), ('O', 103, 108.5), ('R', 108.5, 112.5), ('S', 112.5, 117), ('P', 117, 126), ('Z', 126, 133)]
exec(compile(open(r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts\final1_base.py', encoding='utf-8').read(), 'base', 'exec')); corre_txt(lee('final1_oyente.py'), 'oyente')
TODOS = ''.join(INI); COCINA = 'GQIJLMNORSPZ'; seg = lambda k, n: (n - fr(k, 0)) / FPS; cuadros = lambda k: range(fr(k, 0), fr(k, FIN[k] - INI[k]) + 1)
MA = crea_madre(); MK = crea_mikel(); MD, MI = MA.manos['R'], MA.manos['L']; KD, KI = MK.manos['R'], MK.manos['L']
for o in (MD, MI, KD, KI): o['sk'] = 1
def pose(o, n, **v): cierra(o, n, **{k.name: v.get(k.name, 0) for k in o.data.shape_keys.key_blocks[1:]})
def sienta(c, s, incl=0):      # 0 de pie, 1 sentado: postura de las piernas y cuánto baja la cadera
    a = 84 * s
    c.piernas = None if s <= 0 else (lambda q, D, d, K, inc: rod_pie(q, D, K, (-a - inc * .45, d * 4 * s, 0), (a + 2 * s, 0, 0), -2 * s)); return -(c.J['hip'].z - ALTO_SILLA - .085) * (1 - cos(radians(a))) / (1 - cos(radians(84)))
def nariz(c): q = np.array([v.co for v in c.partes[0].data.vertices]); m = (np.abs(q[:, 0]) < .02) & (q[:, 2] > c.J['hd'].z); q = q[m]; return V(*q[np.argmin(q[:, 1])])
for c in (MA, MK): nz_ = nariz(c); c.boca = V(0, nz_.y + .018, nz_.z - .036); print('BOCA', c.partes[0].name, c.boca, 'cabeza', c.J['hd'])
def piel(o, postura_):
    if 'mano' in o.vertex_groups: alza(o, postura_, (0, 0, 9), Matrix.Identity(3))
    elif (o.name, postura_) not in _PIEL: kb = o.data.shape_keys.key_blocks; c = np.empty(len(o.data.vertices) * 3, 'f'); (kb[postura_] if postura_ in kb else kb[0]).data.foreach_get('co', c); c = c.reshape(-1, 3); _PIEL[(o.name, postura_)] = c[c[:, 0] > .01]      # mano suelta, sin cortar
    return _PIEL[(o.name, postura_)]
def toca(o, postura_, R, punto, normal):      # la mano apoyada en un plano: su piel llega justo a él (normal: hacia la mano)
    q = piel(o, postura_) @ np.array(R).T; nn = V(*normal).normalized(); c_ = R @ COD(o, postura_ if postura_ in o['centros'] else 'suelta'); W = V(*punto) - c_; fondo = float((q @ np.array(nn)).min()); return W + nn * (V(*punto).dot(nn) - (W.dot(nn) + fondo) + .0008), R
# ------------------------------------------------------------------ cuchara en la mano
T_H = V(.76, .65, 0); LC = .118
def cuchara_de(nombre): e = empty(nombre, (0, 0, 0)); rod('fc_m', (-.045, 0, .001), (.10, 0, .002), .0032, acero, parent=e); ell('fc_p', (.031, .021, .006), (.128, 0, .001), acero, seg=24, parent=e); e.rotation_mode = 'QUATERNION'; return e
def mano_cuchara(o, grip, b, rodar=45, sube=V(0, 0, 1)):      # grip: dónde se coge; b: hacia dónde apunta la pala
    b = b.normalized(); u = (sube - b * sube.dot(b)).normalized(); uh = Matrix.Rotation(radians(rodar), 3, b) @ u; A = Matrix((b, uh.cross(b), uh)).transposed(); B = Matrix((T_H, V(0, 0, 1).cross(T_H), V(0, 0, 1))).transposed(); R = A @ B.transposed(); return (grip - R @ COD(o, 'plato'), R), Matrix.Translation(grip) @ Matrix((b, u.cross(b), u)).transposed().to_4x4()
def come(c, o, cu, n, t, plato_, T0, periodo=4.4, hondo=1.):      # del plato a la boca y vuelta; devuelve la función de la mano y cuánto baja la cabeza
    x = ((t + T0) % periodo) / periodo; k = curva([(0, 0), (.16, 0), (.40, 1), (.50, 1), (.72, 0), (1, 0)], x).x; rem = mt.sin(x * 2 * pi * 3) * (1 - k) * .012 if x < .16 or x > .8 else 0
    def f(s):
        R3 = s.M.to_3x3(); ba = (R3 @ V(.50, -.30, -.62)).normalized(); bb = (R3 @ V(.72, .62, .10)).normalized(); b = ba.lerp(bb, k).normalized(); pa = V(*plato_) + V(rem, rem * .6, .016); pb = s.M @ s.D['hd'] @ (c.boca + V(-.004, -.020, -.004)); p = pa.lerp(pb, k) + V(0, 0, .05 * mt.sin(pi * k)) + (R3 @ V(0, -.03, 0)) * mt.sin(pi * k); m, H = mano_cuchara(o, p - b * (LC + .006), b); cu['H'] = H; return m
    return f, k
def pon_cuchara(cu, n, H): clave(cu, 'location', n, H.to_translation()); q = H.to_quaternion(); q = -q if cu.get('_q') is not None and q.dot(Quaternion(cu['_q'])) < 0 else q; cu['_q'] = list(q); clave(cu, 'rotation_quaternion', n, q)
CUM, CUK = cuchara_de('cu_madre'), cuchara_de('cu_mikel'); HM, HK = {}, {}
# ------------------------------------------------------------------ sillas: la vacía, arrimada; la de la madre se mueve; la de Mikel, nueva
sil = [o for o in bpy.data.objects if o.name.split('.')[0] == 'silla' and o.type == 'EMPTY']; S_V = min(sil, key=lambda o: abs(o.location.x)); S_M = max(sil, key=lambda o: o.location.x); S_V.location.y = .67; silla((0, -.90), pi); S_K = [o for o in bpy.data.objects if o.name.split('.')[0] == 'silla' and o.type == 'EMPTY' and o not in sil][0]
MK_POS = (0, -.845); MA_X, MA_Y = 1.105, .05
def mikel(n, t, incl=10, cab=(8, 0, 0), manos=None, enc=12, tope={'R': 75, 'L': 75}, pos=MK_POS, giro=180, codo=None):
    z = sienta(MK, 1); quieta = lambda s: toca(KI, 'suelta', base_mano((.35, .90, -.10), (0, .10, -1)), (-.245, -.40, Z + .001), (0, 0, 1))
    m = {'L': quieta}; m.update(manos or {}); MK.cuadro(n, t, (pos[0], pos[1], z), giro, incl, enc, cab, {}, m, codo or {'R': (.75, .45, -.45), 'L': (.75, .45, -.45)}, tope, {'R': 'plato'} if 'R' in m else {})
mes_der = lambda s: toca(KD, 'suelta', base_mano((-.35, .90, -.10), (0, .10, -1)), (.245, -.40, Z + .001), (0, 0, 1))

# ---- calendario: un día más tachado en cada escena
for d in range(12, 24): i = d + 3; cx_, cz_ = .612 + (i % 7) * .036, 1.808 - (i // 7) * .042; CRUZ[d] = [rod('cruz', (cx_ - .012, Y1 - .0122, cz_ + q * .011), (cx_ + .012 + .001 * (d % 3), Y1 - .0122, cz_ - q * .011 + .001 * (d % 2)), .0010, _rj, seg=6) for q in (-1, 1)]

# ---- G · 3 · vuelve a casa: abre la madre, lo mira y se aparta
def G_P(t): u, v = min(.9, max(0, t - 1.9)), max(0, t - 2.8); return 62 * sm(u / .9) * 1. + 34 * (1 - mt.exp(-v / .35)) * (v > 0)
G_POS = [(0, (PX - .47, Y1 - .60)), (1.9, (PX - .47, Y1 - .60)), (2.8, (PX - .50, Y1 - .90)), (3.1, (PX - .50, Y1 - .90)), (4.3, (PX - .05, Y1 - .46)), (10.4, (PX - .05, Y1 - .46)), (12.4, (PX - .74, Y1 - .86)), (15, (PX - .74, Y1 - .86))]
G_GIR = [(0, 168), (2.0, 168), (2.8, 176), (4.2, 181), (10.4, 181), (11.6, 158), (12.6, 138), (15, 138)]; G_CAB = [(0, (6, 0, 0)), (2.2, (4, 4, 0)), (3.2, (0, 2, 0)), (4.4, (-2, 0, 0)), (5.2, (4, 0, 4)), (6.0, (-1, 0, 3)), (7.2, (3, -3, 2)), (8.6, (1, 0, 4)), (9.6, (14, 4, 2)), (10.6, (16, 0, 0)), (12.4, (10, 26, 0)), (15, (8, 30, 0))]
MX = Matrix(((-1, 0, 0), (0, 1, 0), (0, 0, 1))); R180 = Matrix.Rotation(pi, 3, 'Z')
R_PO = Matrix(((.826, -.386, -.411), (-.510, -.203, -.836), (.239, .900, -.365))).to_quaternion().to_matrix(); O_PO = V(-.0008, .0145, -.0272); R_PI = MX @ R180 @ R_PO @ Matrix(((1, 0, 0), (0, 1, 0), (0, 0, -1))); O_PI = MX @ R180 @ O_PO
me_ = hacer_mano('mm_pomo', {'suelta': P_SUELTA, 'puno': P_PUNO, 'pomo': PINZA(.056)}, izquierda=True, corte=-.014, mat=_mano_base()['lana'], escala=.93)
def cambia_izq(o): MA.manos['L'] = o
pu_i = MA.puno(me_); MA.corta(); cambia_izq(me_)
def junta(d): return lambda s: (s.M @ (V(-.085, -.214, .985) if d < 0 else V(.060, -.287, .993)), s.M.to_3x3() @ base_mano((-d * .80, -.30, -.42), (0, 1, .15 if d < 0 else -.30)))
for n in cuadros('G'):
    t = seg('G', n); g = G_P(t); clave(hojap, 'rotation_euler', n, (0, 0, radians(g))); MA.piernas = None
    def pomo(s): tt = min(t, 2.8); R_ = Matrix.Rotation(radians(G_P(tt)), 3, 'Z'); return mun(me_, 'pomo', HJ + R_ @ (V(-.81, -.062, 1.02) + O_PI), R_ @ R_PI)
    ag = sm((t - .9) / .5) * (1 - sm((t - 2.15) / .25)); pose(me_, n, pomo=ag); pose(MD, n, suelta=1)
    va = lambda s: (s.M @ V(.20, -.30, 1.02), s.M.to_3x3() @ base_mano((-.2, -.8, .1), (-.7, .2, -.5)))
    MA.cuadro(n, t, curva(G_POS, t), curva(G_GIR, t).x, 0, 8, tuple(curva(G_CAB, t)), {}, {'L': lambda s: mezcla([(.7, va), (1.4, pomo), (2.15, pomo), (2.8, va), (4.5, junta(1)), (10.2, junta(1)), (11.6, COLG)], t, s), 'R': lambda s: mezcla([(3.3, COLG), (4.4, junta(-1)), (10.2, junta(-1)), (11.6, COLG)], t, s)}, {}, {'R': 75, 'L': 85})
cambia_izq(MI)
camara('G', [(0, (PX + .02, Y1 + 2.15, 1.55)), (3.2, (PX + .02, Y1 + 1.95, 1.55)), (10.5, (PX + .02, Y1 + 1.55, 1.54)), (15, (PX + .05, Y1 + .55, 1.53))], [(0, (PX - .04, Y1, 1.36)), (10.5, (PX - .03, Y1 - .3, 1.42)), (15, (PX - .20, Y1 - 2.0, 1.15))], 33, [(0, (PX, Y1, 1.3)), (3, (PX, Y1, 1.3)), (4.4, (PX - .05, Y1 - .46, 1.5)), (11, (PX - .05, Y1 - .46, 1.5)), (13.5, (PX, Y1 - 2.2, 1.2))], f=2.8)
contra = light('g_contra', 'AREA', (PX - .1, Y1 - 1.75, 1.80), 0, (1, .64, .34), rot=(radians(78), 0, 0), size=.9); cara = light('g_cara', 'AREA', (PX - .3, Y1 + 1.5, 1.9), 0, (.62, .68, .82), rot=(radians(-65), 0, 0), size=.5)

# ---- Q · 4 · el periódico: le da la vuelta y sigue comiendo
per = hoja('periodico', .46, .322, imagen('f_per', r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\final1\final1_portada.png', dorso=r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\final1\final1_dorso.png'), 40, 28, .0003); per.shape_key_add(name='b'); kc = per.shape_key_add(name='curva')
for v in kc.data: v.co.z += .040 * (1 - (v.co.y / .161) ** 2)
TQ = 1.35; Q_PAG = [(7.6, (0, .005, 0)), (8.2, (.015, .085, 48)), (8.65, (.015, .150, 92)), (9.15, (.005, .100, 140)), (9.45, (.008, .040, 165)), (9.8, (0, .009, 180))]; Q_C = [(7.2, 0), (7.6, .80), (8.2, .9), (8.65, 1), (9.2, .7), (9.8, 0)]
RZQ = Matrix.Rotation(radians(-38), 3, 'Z'); H_RES = Matrix.Translation(V(.165, -.415, Z + .0125)) @ Matrix((V(0, 1, 0), V(-1, 0, 0), V(0, 0, 1))).transposed().to_4x4()
MK.corta(); MA.corta()
for n in cuadros('Q'):
    t0_ = seg('Q', n); t = t0_ - TQ + .3; pg = curva(Q_PAG, t); c = curva(Q_C, t).x; pg.y = .161 * abs(mt.sin(radians(pg.z))) + .005 + .004 * sm(pg.z / 170)
    clave(per, 'location', n, (-.04, pg.x, Z + pg.y)); clave(per, 'rotation_euler', n, (radians(pg.z), 0, 0)); kc.value = c; kc.keyframe_insert('value', frame=n); Rp = Matrix.Rotation(radians(pg.z), 3, 'X'); canto = V(-.04, pg.x, Z + pg.y) + Rp @ V(.220, -.085, .029 * c)
    def hoja_(s): R0_ = RZQ @ RFS((-.72, -.03, -.69), (.29, -.92, -.27)); R1_ = RFS(RZQ @ V(-.94, 0, -.34), Matrix.Rotation(radians(min(pg.z, 115)), 3, 'X') @ V(0, 0, 1)); R_ = R0_.to_quaternion().slerp(R1_.to_quaternion(), sm(pg.z / 60)).to_matrix(); W_, _ = mun(KD, 'plato', canto, R_); return alza(KD, 'plato', W_, R_), R_
    def roza(s): R_ = RZQ @ RFS((-.72, -.03, -.69), (.29, -.92, -.27)); W_, _ = mun(KD, 'suelta', V(.235, -.085, Z + .055), R_); return alza(KD, 'suelta', W_, R_), R_
    def alisa(s): R_ = RZQ @ RFS((-.9, -.1, -.30), (0, -.95, .3)); W_, _ = mun(KD, 'suelta', V(.235, -.115, Z + .02), R_); return alza(KD, 'suelta', W_, R_, zt=.764), R_
    def coge_c(s): return mano_cuchara(KD, H_RES.to_translation() + V(0, 0, .004), V(0, 1, 0), 68)[0]
    def sobre_c(s): w, R_ = coge_c(s); return w + V(.02, -.02, .07), R_
    T1_ = 11.2; pl = (-.02, -.33, Z + .010); fc, kk = come(MK, KD, HK, n, t - T1_ - .55, pl, 0, 4.4)
    MK_m = lambda s: mezcla([(6.1, mes_der), (7.1, roza), (7.55, hoja_), (8.58, hoja_), (9.45, alisa), (10.0, alisa), (10.75, sobre_c), (11.0, coge_c), (11.2, coge_c), (11.75, fc)], t, s) if t < 11.75 else fc(s)
    HK.pop('H', None); mikel(n, t, 12 + 17 * sm((t - 6.4) / .8) * (1 - sm((t - 9.9) / .8)), (14, 0, 0), {'R': MK_m}, pos=(.07, -.75), codo={'R': (.95, .25, .10), 'L': (.75, .45, -.45)}); pose(KD, n, suelta=max(1 - sm((t - 7.2) / .35), sm((t - 8.50) / .22) * (1 - sm((t - 10.75) / .25)))); pose(KI, n)
    if t < 11.15: pon_cuchara(CUK, n, H_RES)
    elif t >= 11.75: pon_cuchara(CUK, n, HK['H'])
    else: x = sm((t - 11.2) / .55); H2 = HK.get('H', H_RES); H_ = Matrix.Translation(H_RES.to_translation().lerp(H2.to_translation(), x)) @ H_RES.to_quaternion().slerp(H2.to_quaternion(), x).to_matrix().to_4x4(); pon_cuchara(CUK, n, H_)
camara('Q', [(0, (-.05, -.30, 1.42)), (5.5, (-.045, -.20, 1.35)), (9, (-.02, -.19, 1.44)), (14, (.02, -.30, 1.55))], [(0, (-.04, .0, Z)), (5.5, (-.04, .01, Z)), (10.5, (-.03, -.06, Z)), (14, (.02, -.24, Z))], 46, f=5)

# ---- F · 7 · el buzón entreabierto, con el walkie dentro
_f = trozo(_p, 'BX = 20.', 'BU_G = '); corre_txt(_f, 'buzon'); BUZON = [o for o in bpy.data.objects if o.name.startswith(('f_', 'll_c'))]
antes = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=PROPS + r'\walkie.fbx'); wk = next(o for o in bpy.data.objects if o not in antes and o.type == 'MESH'); bpy.context.view_layer.update(); wk.data.transform(wk.matrix_world); wk.parent = None; wk.matrix_world = Matrix.Identity(4); [bpy.data.objects.remove(o) for o in list(bpy.data.objects) if o not in antes and o is not wk]
mw_ = bpy.data.materials.new('f_walkie'); mw_.use_nodes = True; tx_ = mw_.node_tree.nodes.new('ShaderNodeTexImage'); tx_.image = bpy.data.images.load(PROPS + r'\walkie_tex.png'); b_w = mw_.node_tree.nodes['Principled BSDF']; mw_.node_tree.links.new(tx_.outputs[0], b_w.inputs['Base Color']); b_w.inputs['Roughness'].default_value = .45; wk.data.materials.clear(); wk.data.materials.append(mw_); wk.data.shade_smooth()
walk = empty('walkie', (0, 0, 0)); wk.parent = walk; yw = min(v.co.y for v in wk.data.vertices if abs(v.co.x) < .02 and .02 < v.co.z < .05); esf = material('f_esfera', (.75, .68, .48), .5, grime=.05, ao=False, emit=(1, .62, .28), estr=1.6)
box('f_wm', (.040, .004, .026), (0, yw - .001, .034), oscuro, bevel=.002, parent=walk); box('f_wm', (.034, .002, .020), (0, yw - .0035, .034), esf, parent=walk); [box('f_wm', (.0006, .0008, .004), (.013 * mt.sin(radians(a_)), yw - .0049, .027 + .014 * cos(radians(a_))), oscuro, rot=(0, radians(a_), 0), parent=walk) for a_ in range(-50, 51, 20)]; agw = empty('f_wag', (0, yw - .0052, .026), parent=walk); box('f_wm', (.0009, .0008, .0145), (0, 0, .0072), material('f_wr', (.5, .02, .01), .4, grime=0, ao=False), parent=agw)
walk.rotation_mode = 'QUATERNION'; ej = V(.97, .22, .10).normalized(); fr_ = V(.20, -.93, .32); fr_ = (fr_ - ej * fr_.dot(ej)).normalized(); walk.rotation_quaternion = Matrix((ej.cross(-fr_) * -1, -fr_, ej)).transposed().to_quaternion() if Matrix((ej.cross(-fr_) * -1, -fr_, ej)).determinant() > 0 else Matrix((ej.cross(-fr_), -fr_, ej)).transposed().to_quaternion(); bpy.context.view_layer.update(); pw = [walk.matrix_world @ v.co for v in wk.data.vertices]; lo = [min(p[i] for p in pw) for i in range(3)]; hi = [max(p[i] for p in pw) for i in range(3)]; walk.location = (cx - (lo[0] + hi[0]) / 2, -.095 - (lo[1] + hi[1]) / 2, cz - .1075 - lo[2]); print('WALKIE', [round(b - a, 3) for a, b in zip(lo, hi)])
walk_ = hijos(walk); mf = hacer_mano('mano_buzon', {'suelta': P_SUELTA}, mat=mat_mikel()); rv = random.Random(5)
def BU(t): return -66 + 1.2 * mt.sin(t * 1.4) * (1 - sm((t - 8.2) / .4)) + 66 * sm((t - 9.35) / .85) ** 1.0
for n in cuadros('F'):
    t = seg('F', n); g = BU(t); clave(bu, 'rotation_euler', n, (0, 0, radians(g))); x = mt.sin(t * 2.3) * .5 + mt.sin(t * 5.7 + 1) * .3 + mt.sin(t * 11.3) * .15; clave(agw, 'rotation_euler', n, (0, radians(46 * x), 0))
    H_ = V(cx - .135, -.202, cz); Rz = Matrix.Rotation(radians(g), 3, 'Z'); R_ = Rz @ base_mano((-.42, .22, .88), (0, 1, 0)); nn = Rz @ V(0, -1, 0); W, _ = toca(mf, 'suelta', R_, H_ + Rz @ V(.205, -.003, .035), nn); lejos = 1 - sm((t - 7.9) / 1.35); va_ = sm((t - 10.5) / 1.3); W = W + V(.16, -.34, -.24) * lejos + V(.13, -.40, -.26) * va_; pon_mano(mf, n, W, R_, (0, 0, 0))
camara('F', [(0, (BX + .33, -.98, 1.40)), (3.5, (BX + .27, -.66, 1.325)), (8.4, (BX + .25, -.60, 1.315)), (10.5, (BX + .16, -.74, 1.33)), (15, (BX + .08, -.62, 1.285))], [(0, (BX + .02, -.15, 1.21)), (3.5, (BX + .02, -.12, 1.175)), (8.4, (BX + .02, -.12, 1.175)), (10.5, (BX + .0, -.2, 1.20)), (15, (BX + .0, -.2, 1.21))], 42, [(0, (BX + .1, -.25, 1.2)), (2.2, (BX + .1, -.25, 1.2)), (4.0, (BX + .03, -.12, 1.15)), (8.0, (BX + .03, -.12, 1.15)), (9.2, (BX + .05, -.22, 1.19)), (15, (BX + .0, -.2, 1.2))], f=3.2)
fl = light('f_luz', 'SPOT', (BX + .25, -1.3, 1.95), 0, (1, .78, .5), rot=(radians(58), 0, radians(11)), size=.05, spot=80); ff = light('f_fria', 'AREA', (BX - 1.0, -1.5, 1.7), 0, (.4, .58, 1), rot=(radians(75), 0, radians(-50)), size=.8)

# ---- I · 8 · la última cena
MA.corta(); MK.corta()
def sonrie(c):      # comisuras hacia arriba, muy poco: la cara del modelo no tiene huesos
    o = c.partes[0]; me = o.data; o.shape_key_add(name='base') if not me.shape_keys else None; k = o.shape_key_add(name='sonrisa'); b = c.boca
    for v in k.data:
        p = v.co
        if (p - b).length < .05 and p.y < b.y + .03:
            for d in (-1, 1): w = mt.exp(-((p.x - b.x - d * .021) ** 2 + (p.z - b.z) ** 2) / (2 * .0085 ** 2)); v.co = v.co + V(d * .0022 * w, .0006 * w, .0046 * w)
    return k
SON = sonrie(MA)
for n in cuadros('I'):
    t = seg('I', n); z = sienta(MA, 1); par = sm((t - 4.7) / .9) * (1 - sm((t - 9.6) / .6)); fm, km = come(MA, MD, HM, n, min(t, 5.05) + max(0, t - 9.9), (.58, .03, Z + .010), .6, 4.4); fk, kk = come(MK, KD, HK, n, t, (-.02, -.33, Z + .010), 2.4, 4.9)
    izq = lambda s: toca(MI, 'suelta', base_mano((-.90, .30, -.10), (0, .10, -1)), (.70, -.235, Z + .001), (0, 0, 1)); MA.cuadro(n, t, (MA_X, MA_Y, z), -90, 9 + 3 * km, 12, tuple(V(12 - 6 * km, 0, 0).lerp(V(7, 24, 3), par)), {}, {'R': fm, 'L': izq}, {'R': (.75, .45, -.45), 'L': (.75, .45, -.45)}, {'R': 75, 'L': 75}, {'R': 'plato'}); pose(MD, n, plato=1); pose(MI, n); pon_cuchara(CUM, n, HM['H']); mikel(n, t, 9 + 3 * kk, (13 - 6 * kk, -10 * sm((t - 6.6) / .8), 0), {'R': fk}); pose(KD, n); pose(KI, n); pon_cuchara(CUK, n, HK['H']); SON.value = sm((t - 7.4) / 1.3); SON.keyframe_insert('value', frame=n)
SON.value = 0; SON.keyframe_insert('value', frame=fr('J', 0)); SON.keyframe_insert('value', frame=1)
camara('I', [(0, (.62, -1.72, 1.50)), (10, (.50, -1.42, 1.38))], [(0, (.34, .45, .86)), (10, (.36, .40, .90))], 31, [(0, (1.05, .05, 1.1)), (4.8, (1.05, .05, 1.1)), (5.8, (0, .30, .80)), (7.2, (0, .30, .80)), (8.2, (1.05, .05, 1.15))], f=2.0)

# ---- J · 9 · suena el teléfono y lo coge ella · L · 10 · la misma voz, desde el pasillo
aur_m = auricular('aur_madre'); aur_m.rotation_mode = 'QUATERNION'; corre_txt(trozo(_p, 'b_ = V(.7071, .7071, 0); zh', 'D_POS = '), 'telefono'); T_COGE = 5.2
J_S = [(0, 1), (1.25, 1), (2.25, 0)]; J_POS = [(0, (MA_X, MA_Y)), (.75, (MA_X, MA_Y)), (1.3, (1.34, .06)), (1.55, (1.33, .07)), (2.3, (1.10, .20)), (2.7, (1.10, .32)), (4.8, (1.17, 1.44)), (5.5, (1.17, 1.44)), (6.6, (1.22, 1.41)), (20, (1.22, 1.41))]
J_GIR = [(0, -90), (1.6, -90), (2.3, -110), (3.2, -172), (4.7, -179), (5.8, -179), (6.8, -172), (20, -172)]; J_INC = [(.8, 9), (1.4, 30), (1.8, 30), (2.4, 4), (4.5, 0)]; J_CAB = [(0, (12, 0, 0)), (.45, (12, 0, 0)), (.8, (0, -28, 0)), (1.5, (-6, -14, 0)), (2.6, (4, 0, 0)), (4.6, (2, -8, 0)), (5.1, (0, 14, 0)), (6.1, (8, 6, 7)), (8.2, (12, 2, 9)), (9.2, (10, 2, 9)), (9.7, (-2, -4, 4)), (12, (-1, -4, 3))]
S_X = [(.75, 1.16), (1.3, 1.41), (99, 1.41)]; MA.corta(); MK.corta(); pa_ = lambda s: toca(MD, 'suelta', base_mano((-.85, -.25, -.10), (0, .10, -1)), (.72, .20, Z + .001), (0, 0, 1)); pi_ = lambda s: toca(MI, 'suelta', base_mano((-.85, .25, -.10), (0, .10, -1)), (.72, -.17, Z + .001), (0, 0, 1))
H_DEJA = Matrix.Translation(V(.70, .115, Z + .0125)) @ Matrix((V(-1, .12, 0).normalized(), V(0, 0, 1).cross(V(-1, .12, 0).normalized()), V(0, 0, 1))).transposed().to_4x4()
def telefono(k, n, t, pos, gi, cab, enc=8, incl=0., extra=None, sen=0):
    z = sienta(MA, sen); m = {'L': lambda s: mezcla([(.7, pi_), (2.0, pi_), (2.9, COLG), (3.7, COLG), (4.85, cerca), (5.15, pared_), (5.33, pared_), (6.25, oreja)], t, s), 'R': lambda s: mezcla([(1.0, pa_), (2.0, pa_), (2.9, COLG)], t, s)}; m.update(extra or {})
    MA.cuadro(n, t, (pos[0], pos[1], z), gi, incl, enc, tuple(cab), {'L': 8 * sm((t - 4.55) / .5) - 3 * sm((t - 5.65) / .6)}, m, {'L': tuple(V(.45, .75, -.55).lerp(V(.40, -.05, -.92), sm((t - 4.05) / .7)).lerp(V(.72, -.42, -.55), sm((t - 5.35) / .7)))}, {'L': 100, 'R': 75}); pose(MI, n, puno=sm((t - 4.9) / .3)); pose(MD, n, suelta=sm((t - 2) / .5))
    if t >= T_COGE - .01: H_ = Matrix.Translation(MI.location) @ MI.rotation_quaternion.to_matrix().to_4x4() @ G; clave(aur_m, 'location', n, H_.to_translation()); q = H_.to_quaternion(); clave(aur_m, 'rotation_quaternion', n, q)
for n in cuadros('J'):
    t = seg('J', n); clave(S_M, 'location', n, (curva(S_X, t).x, .05, 0)); telefono('J', n, t, curva(J_POS, t), curva(J_GIR, t).x, curva(J_CAB, t), 9 - sm((t - 1) / 1), curva(J_INC, t).x, sen=curva(J_S, t).x); pon_cuchara(CUM, n, H_DEJA)
    fk, kk = come(MK, KD, HK, n, min(t, .9), (-.02, -.33, Z + .010), .1, 4.9); mikel(n, t, 9, (12 - 10 * sm((t - .5) / .5), 24 * sm((t - .8) / .8) + 6 * sm((t - 7) / 1), 0), {'R': fk}); pose(KD, n); pose(KI, n); pon_cuchara(CUK, n, HK['H'])
    on = (.3 < t < 1.3) or (2.1 < t < 3.1) or (3.9 < t < 4.9); clave(colgado, 'location', n, CUNA + V(random.uniform(-.0012, .0012) if on else 0, 0, random.uniform(-.001, .001) if on else 0))
camara('J', [(0, (.30, -1.72, 1.50)), (4.5, (.34, -1.55, 1.48)), (12, (.44, -1.18, 1.46))], [(0, (.52, .6, .98)), (4.5, (.62, 1.5, 1.16)), (12, (.78, 1.6, 1.26))], 31, [(0, (1.05, .05, 1.1)), (1.5, (1.2, .05, 1.1)), (4.6, (1.1, 1.5, 1.4)), (12, (1.2, 1.4, 1.5))], f=2.2)
L_GIR = [(0, -172), (.5, -172), (2.2, -128), (20, -128)]; L_CAB = [(0, (-1, -4, 3)), (.5, (2, 20, 2)), (1.5, (4, 46, 0)), (3.3, (3, 44, 5)), (4.1, (0, 40, 5)), (4.7, (-3, -30, 0)), (6.0, (-4, -46, 0)), (8, (-4, -48, 0))]
MA.corta()
for n in cuadros('L'):
    t = seg('L', n); telefono('L', n, t + 20, (1.22 - .03 * sm(t / 2), 1.41), curva(L_GIR, t).x, curva(L_CAB, t), 8); pon_cuchara(CUM, n, H_DEJA); pon_cuchara(CUK, n, HK['H'])
camara('L', [(0, (.18, .20, 1.50)), (8, (.34, .44, 1.50))], [(0, (1.28, 1.56, 1.44)), (8, (1.34, 1.62, 1.44))], 42, [(0, (1.18, 1.38, 1.5)), (4.6, (1.18, 1.38, 1.5)), (5.8, (1.5, 2.3, 1.5)), (8, (1.5, 2.3, 1.5))], f=2.0)
cable2 = muelle('cable_madre', HILO, (1.0, 1.5, 1.42), .34)
def ata(f, k):
    if k not in 'JLMN': return
    fin = aur_m.evaluated_get(bpy.context.evaluated_depsgraph_get()).matrix_world @ V(0, -.012, -.112); ini = HILO
    for p, q in zip(cable2.data.splines[0].points, rizo(ini, fin, max(.02 if k == 'N' else .06, .40 - .22 * (fin - ini).length) if k != 'N' else .0)): p.co = (*q, 1)
    bpy.context.view_layer.update()
ANTES.append(ata)

box('fondo_m', (1.6, .06, 2.7), (PX, 6.30, 1.30), bpy.data.objects['g_muro'].data.materials[0]); box('fondo_p', (.84, .045, 2.04), (PX, 6.255, 1.02), madera, bevel=.006); [box('fondo_j', sz, lc, madera_v, bevel=.006) for sz, lc in (((.09, .05, 2.12), (PX - .465, 6.25, 1.06)), ((.09, .05, 2.12), (PX + .465, 6.25, 1.06)), ((1.02, .05, .09), (PX, 6.25, 2.095)))]; [box('fondo_q', (.56, .012, h_), (PX, 6.230, z_), madera_v, bevel=.006) for h_, z_ in ((.72, .50), (.78, 1.42))]; ell('fondo_t', (.022, .022, .022), (PX + .33, 6.205, 1.02), laton, seg=18)
# ---- M · 11 · se va la luz; al fondo del pasillo se enciende un dial rojo · N · 12 · entra
OY = Oyente(1.2); T_LUZ = 1.7; MA.corta(); OY.corta()
for n in cuadros('M'):
    t = seg('M', n); telefono('M', n, t + 20, (1.02, 1.36), -150, (-2, -28 - 8 * sm(t / 2), 0), 8, extra={'L': lambda s: mezcla([(0, oreja), (2.2, oreja), (4.2, lambda q: (q.M @ V(.20, -.27, 1.16), oreja(q)[1]))], t, s)}); lz_ = 0 if t < 3.3 else (.5 if int(t * 24) % 3 else .1) if t < 3.75 else min(1, .55 + .45 * sm((t - 3.75) / 1.5)); OY.cuadro(n, t, (PX + .02, 5.15 - .35 * sm((t - 6) / 3)), 0, 0, (4, 6 * mt.sin(t * .5), 7), lz_, .7 * mt.sin(t * .9), rep=(-.14, -.95))
camara('M', [(0, (1.16, .30, 1.42)), (9, (1.20, .62, 1.40))], [(0, (1.52, 2.6, 1.45)), (9, (1.53, 3.4, 1.55))], 38, [(0, (1.1, 1.4, 1.5)), (1.8, (1.1, 1.4, 1.5)), (3.6, (1.55, 4.7, 1.8)), (9, (1.55, 4.7, 1.8))], f=2.0)
N_POS = [(0, (1.00, 1.36)), (.8, (1.00, 1.36)), (4.0, (.62, 1.16)), (11.2, (.60, 1.15)), (12.3, (.46, 1.13)), (12.75, (.40, 1.12)), (13.3, (.20, 1.09)), (20, (.20, 1.09))]; N_CAE = [(12.55, 0), (13.25, 1), (20, 1)]
def suelo_(c, x):      # caerse sentada: 0 de pie, 1 en el suelo con las rodillas dobladas
    if x <= 0: c.piernas = None; return 0
    c.piernas = lambda q, D, d, K, inc: rod_pie(q, D, K, (-(128 + 6 * d) * x - inc * .45, d * 7 * x, 0), (98 * x + 14 * mt.sin(pi * x), 0, 0), 32 * x); return -(c.J['hip'].z - .115) * (x ** 1.6)
ATRAS = lambda o, d: lambda s: toca(o, 'suelta', s.M.to_3x3() @ base_mano((d * .5, .85, -.08), (0, .05, -1)), tuple((lambda q: (q.x, q.y, .001))(s.M @ V(d * .25, .27, 0))), (0, 0, 1))
def asustada(d): return lambda s: (s.M @ V(d * .10, -.25, 1.25 + .006 * mt.sin(tt * 23)), s.M.to_3x3() @ base_mano((-d * .35, -.15, .9), (d * .1, .95, .2)))
def manotea(d): return lambda s: (s.M @ V(d * .46, -.10, 1.12), s.M.to_3x3() @ base_mano((d * .8, -.3, .3), (0, -.4, -.9)))
def cae(n, t, cab, incl_f=-22):
    global tt
    tt = t; x = curva(N_CAE, t).x; z = suelo_(MA, x); p = curva(N_POS, t); temb = .7 * mt.sin(t * 21) * sm((t - 7) / 2)
    f = lambda o, d: lambda s: mezcla([(0, COLG), (.9, COLG), (2.2, asustada(d)), (12.45, asustada(d)), (12.85, manotea(d)), (13.3, ATRAS(o, d))], t, s); MA.cuadro(n, t, (p.x, p.y, z), 107, incl_f * x - 8 * mt.sin(pi * x), 6 + temb, cab, {'R': 5 * (1 - x), 'L': 5 * (1 - x)}, {'R': f(MD, -1), 'L': f(MI, 1)}, {'R': (.75, .55, -.2), 'L': (.75, .55, -.2)}, {'R': 80, 'L': 80}); pose(MD, n, suelta=1); pose(MI, n, suelta=1)
O_POS = [(0, (PX, 4.45)), (.5, (PX, 4.45)), (8.2, (PX - .03, 1.84)), (9, (PX - .03, 1.78)), (20, (PX - .03, 1.78))]; O_AG = [(3.4, 0), (5.6, .78), (8.4, .78), (10.2, .12), (15, .12), (18.5, .42)]; O_CAB = [(0, (2, 0, 6)), (8.8, (2, 0, 6)), (9.9, (0, 30, 12)), (11.0, (0, 32, 14)), (11.9, (2, -6, -6)), (13.35, (2, -4, -8)), (13.62, (6, -50, 10)), (15.2, (8, -52, 16)), (18.5, (20, -54, 8)), (20, (21, -54, 9))]
MA.corta(); MK.corta(); OY.corta()
MIK_N = [(0, (0, 10, 0)), (1.5, (-3, 36, 0)), (12.5, (-3, 34, 0)), (13.2, (-2, 14, 0)), (14.5, (-3, 24, 0)), (20, (-3, 24, 0))]
for n in cuadros('N'):
    t = seg('N', n); cae(n, t, tuple(curva([(0, (-2, 0, 0)), (4, (-3, 0, 0)), (12, (-5, 0, 0)), (13.3, (10, 0, 0)), (14.2, (-10, 4, 0)), (20, (-14, 4, 0))], t))); a = curva(O_AG, t).x; oye = sm((t - 13.35) / .3)
    OY.cuadro(n, t, curva(O_POS, t), -10 * sm((t - 13.8) / 2), a, tuple(curva(O_CAB, t)), .8 + .2 * mt.sin(t * 3.1) * (1 - oye) + .3 * oye, .8 * mt.sin(t * .7) * (1 - oye) + oye * .15, rep=(-.12, -1.02))
    mikel(n, t, 4, tuple(curva(MIK_N, t)), {'R': mes_der}, enc=5); pose(KD, n, suelta=1); pose(KI, n, suelta=1); osc = .10 * mt.exp(-t / 7) * mt.cos(t * 3.9); clave(aur_m, 'location', n, (.915 + osc * .6, Y1 - .115 - abs(osc) * .15, .62)); q = Euler((.15, osc * .9, .5 + .3 * mt.sin(t * .9))).to_quaternion(); clave(aur_m, 'rotation_quaternion', n, q)
    pon_cuchara(CUM, n, H_DEJA); pon_cuchara(CUK, n, Matrix.Translation(V(.05, -.42, Z + .0125)) @ Matrix.Rotation(1.9, 4, 'Z'))
camara('N', [(0, (-.98, -1.62, 1.40)), (12, (-.86, -1.40, 1.37)), (20, (-.72, -1.15, 1.38))], [(0, (1.02, 1.7, 1.20)), (12, (.92, 1.5, 1.26)), (20, (.90, 1.4, 1.28))], 29, [(0, (1.0, 1.4, 1.3)), (4, (1.2, 1.8, 1.3)), (20, (1.3, 1.6, 1.5))], f=2.4)

# ---- O, R, S · 13 · la aguja busca; «Mamá…»; «¿Irene?»
def oye_fijo(n, t, agu, cab=(21, -54, 9), luz=1., ag=.42, giro=-10): return OY.cuadro(n, t, (PX - .03, 1.78), giro, ag, cab, luz, agu, rep=(-.12, -1.02))
OY.corta(); A_O = [(0, -.9), (1.0, .5), (1.35, .30), (1.9, .85), (2.5, -.2), (2.8, -.35), (3.35, -.12), (3.6, -.17), (9, -.17)]
for n in cuadros('O'): t = seg('O', n); dial_O = oye_fijo(n, t, curva(A_O, t).x + .012 * mt.sin(t * 31) * (1 - sm((t - 3.4) / .4)), (21, -54 + 1.5 * mt.sin(t * .8), 9 + 2 * mt.sin(t * .6)), .85 + .15 * sm((t - 3.4) / .5)); cae(n, 20 + t, (-14, 4, 0))
bpy.context.view_layer.update(); R_O = (OY.M @ OY.D['head'] @ OY.cero).to_3x3(); nO = (R_O @ V(0, -1, 0)).normalized(); xO = (R_O @ V(1, 0, 0)).normalized(); print('DIAL O', dial_O, nO)
camara('O', [(0, tuple(dial_O + nO * .62 - xO * .10 + V(0, 0, -.04))), (5.5, tuple(dial_O + nO * .40 - xO * .03 + V(0, 0, -.01)))], [(0, tuple(dial_O + V(0, 0, .02))), (5.5, tuple(dial_O + V(0, 0, .005)))], 45, f=2.4, vaiven=.0015)
CHIS = postura((4, 6, 4), pulgar=False, giro_pulgar=((.55, .75, -.2), 34), otros='puno'); kh = hacer_mano('mk_chis', {'suelta': P_SUELTA, 'chis': CHIS}, corte=-.014, mat=KD.data.materials[0], escala=.95); pu_h = MK.puno(kh); MK.corta()
MK.manos['R'] = kh; OY.corta()
for n in cuadros('R'):
    t = seg('R', n); oye_fijo(n, t + 5.5, -.17)
    def chist(s): R3 = s.M.to_3x3() @ s.D['hd'].to_3x3(); R_ = R3 @ base_mano((.22, -.10, .97), (.93, .30, -.18)); yema = V(*piel(kh, 'chis')[np.argmax(piel(kh, 'chis')[:, 0])]); return s.M @ s.D['hd'] @ (MK.boca + V(-.004, -.016, .020)) - R_ @ yema, R_
    mikel(n, t, 4, (4, 24 - 3 * mt.sin(t), 0), {'R': lambda s: mezcla([(.5, lambda q: toca(kh, 'suelta', base_mano((-.35, .90, -.10), (0, .10, -1)), (.245, -.40, Z + .001), (0, 0, 1))), (1.7, chist), (9, chist)], t, s)}, enc=5, codo={'R': (.55, .2, -.8), 'L': (.75, .45, -.45)}); pose(kh, n, chis=sm((t - .5) / .6)); pose(KI, n, suelta=1)
MK.manos['R'] = KD; camara('R', [(0, (.34, .22, 1.30)), (4, (.30, .12, 1.31))], [(0, (.01, -.74, 1.22)), (4, (.01, -.74, 1.24))], 48, f=2.0)
OY.corta(); MK.corta()
for n in cuadros('S'): t = seg('S', n); oye_fijo(n, t + 9.5, -.17); cae(n, 24 + t, (-14 - 4 * sm((t - .8) / 1), 4 + 3 * mt.sin(t * .8), 5 * sm((t - 1) / 1.2)), -22 + 5 * sm((t - .8) / 1.4)); mikel(n, t, 6, (-2, 14, 0), {'R': mes_der}, enc=5); pose(KD, n, suelta=1); pose(KI, n, suelta=1)
camara('S', [(0, (.98, 1.36, .72)), (4.5, (.88, 1.32, .74))], [(0, (.16, 1.08, .66)), (4.5, (.15, 1.08, .69))], 36, f=2.0)
# ---- P · 14 · el dial se vuelve de golpe; a oscuras · Z · 15 · muy cerca, mirando a cámara
OY.corta()
for n in cuadros('P'): t = seg('P', n); g = sm((t - .45) / .22); oye_fijo(n, t, -.17 - .5 * g, tuple(V(6, -18, -10).lerp(V(24, -56, 4), g)), (1 + .8 * g) * (0 if t > 1.55 or (1.35 < t < 1.43) else 1)); cae(n, 30 + t, (-16, 4, 0))
camara('P', [(0, (.16, 1.10, .74)), (9, (.16, 1.10, .74))], [(0, (1.28, 1.52, 1.50)), (9, (1.28, 1.52, 1.50))], 27, f=3.5)
OY.corta()
for n in cuadros('Z'): t = seg('Z', n); on = 0 if t < 1.1 or t > 2.9 else (.25 if t < 1.18 or 1.26 < t < 1.34 else 1); dial_Z = OY.cuadro(n, t, (.12, 1.15), 0, .30, (-26, 0, 8 + 4 * sm((t - 1.6) / .8)), on, .9 - 1.0 * sm((t - 1.4) / .8), rep=(-.5, -.5))
bpy.context.view_layer.update(); nZ = ((OY.M @ OY.D['head'] @ OY.cero).to_3x3() @ V(0, -1, 0)).normalized(); camara('Z', [(0, tuple(dial_Z + nZ * .46 + V(.05, 0, .03))), (7, tuple(dial_Z + nZ * .34 + V(.04, 0, .03)))], [(0, tuple(dial_Z + V(.0, 0, .05))), (7, tuple(dial_Z + V(0, 0, .05)))], 28, f=2.8)

# ------------------------------------------------------------------ luces
aim(contra, V(PX, Y1 - .3, 1.4)); energia(contra, G=70); energia(cara, G=13); energia(fl, F=170); energia(ff, F=34)
casa_ = {k: 1. for k in 'QIJL'}; casa_['G'] = .35; casa_['Q'] = .62
luna = light('m_luna', 'AREA', (VX, Y1 + .25, VZ), 0, (.42, .58, 1), rot=(radians(-90), 0, 0), size=1.1, size_y=1); aim(luna, V(.3, -.3, .6)); energia(luna, N=30, R=30, S=38, M=26, O=14, P=20, Z=0); energia(lv, **{k: 26 for k in 'QIJL'}); pas = light('m_pas', 'AREA', (PX, 6.0, 2.3), 0, (.35, .48, .9), size=.9); energia(pas, M=2.2, N=1.6)
pasl = light('g_pas', 'AREA', (PX, Y1 + 1.2, 2.45), 0, (1, .72, .46), size=.5); energia(pasl, I=6, J=6, L=9)
eb_ = bomb.node_tree.nodes['Principled BSDF'].inputs['Emission Strength']
for l, e in ((lz, 52), (lz2, 26), (bpy.data.objects['l_techo'], 16)):
    energia(l, **{k: e * v for k, v in casa_.items()}); base_ = None
    for n in range(fr('M', 0), fr('M', 2.3)): t = seg('M', n); v = 1 if t < 1.25 else 0 if t < 1.32 else .8 if t < 1.45 else .15 if t < 1.55 else .55 if t < T_LUZ else 0; l.data.energy = e * v; l.data.keyframe_insert('energy', frame=n); l.data.energy = 0
    for fc in _curvas(l.data): [setattr(q, 'interpolation', 'CONSTANT') for q in fc.keyframe_points]
for k in INI: eb_.default_value = 22 * casa_.get(k, 0); eb_.keyframe_insert('default_value', frame=fr(k, 0))
for n in range(fr('M', 0), fr('M', 2.3)): t = seg('M', n); eb_.default_value = 22 * (1 if t < 1.25 else 0 if t < 1.32 else .8 if t < 1.45 else .15 if t < 1.55 else .55 if t < T_LUZ else 0); eb_.keyframe_insert('default_value', frame=n)
bpy.data.objects['l_techo'].data.use_shadow = False
# ------------------------------------------------------------------ qué se ve en cada plano
visible(MA.partes + [MD] + [p for p in MA.todo if p.type == 'MESH' and p.parent is MD], 'GIJLMNSPO'); visible([MI] + [p for p in MA.todo if p.parent is MI], 'IJLMNSPO'); visible([me_, pu_i], 'G'); visible(MK.partes + [KI] + [p for p in MK.todo if p.parent is KI], 'QIJNRS'); visible([KD] + [p for p in MK.todo if p.parent is KD], 'QIJNS'); visible([kh, pu_h], 'R')
visible([per], 'Q'); visible(BUZON + walk_ + [mf], 'F'); visible([o for o in hijos(CUK)], 'QIJLMNRS'); visible([o for o in hijos(CUM)], 'IJLMNRS'); visible(OY.partes, 'MNORSPZ'); visible(hijos(aur_m) + [cable2], 'JLMN'); visible(hijos(colgado) + [cable1], 'GQIJ')
for o in hijos(colgado) + [cable1]: o.hide_render = True; o.keyframe_insert('hide_render', frame=fr('J', T_COGE))
for o in hijos(aur_m) + [cable2]: o.hide_render = True; o.keyframe_insert('hide_render', frame=fr('J', 0)); o.hide_render = False; o.keyframe_insert('hide_render', frame=fr('J', T_COGE))
visible(VAHO, 'QI'); cub = [o for e in bpy.data.objects if e.name.split('.')[0] == 'cub' and not (abs(e.location.y - .32) < .01) for o in e.children]; visible([o for o in cub if o.parent.location.x < .3], ''); visible([o for o in cub if o.parent.location.x > .3], 'Q')
visible(de('pan', 'tabla', 'servilleta'), 'GIJLMNRSPOZ'); [visible(os_, ('G' if d <= 21 else '') + ('Q' if d <= 22 else '') + 'IJLMNORSPZ') for d, os_ in CRUZ.items()]
for o in OY.partes: o.hide_render = True; o.keyframe_insert('hide_render', frame=fr('M', 0)); o.hide_render = False; o.keyframe_insert('hide_render', frame=fr('M', T_LUZ + .3))
saltos([MA.r, MA.arm, MK.r, MK.arm, MD, MI, KD, KI, me_, kh, OY.r, OY.arm, OY.cara, OY.ag, S_M, CUK, CUM, aur_m, hojap, per, bu, agw, colgado, MD, mf] + [bpy.data.objects[o['bisagra']] for o in (MD, MI, KD, KI, me_, kh)])
for nm, c in (('madre', MA), ('mikel', MK)): print('CORTOS', nm, [(next(k for k in INI if fr(k, 0) <= x[0] <= fr(k, FIN[k] - INI[k])), round((x[0] - fr(next(k for k in INI if fr(k, 0) <= x[0] <= fr(k, FIN[k] - INI[k])), 0)) / 24, 1), x[1], x[2]) for x in c.largos][::9])
print('OYENTE', OY.avisos[:5])
prepara({'G': .35, 'Q': .25, 'F': .3, 'I': .3, 'J': .5, 'L': .5, 'M': .9, 'N': 1.3, 'O': .5, 'R': 1.3, 'S': 1.2, 'P': .8, 'Z': .4}); graba_ya(); print('cocina del final lista')
