# Plano 4: Mikel, de espaldas, llega al buzón de correos y echa la carta. La ranura del modelo es un hueco de verdad (z 1,075 a 1,115 sobre la acera).
import numpy as np
corre('intro2_figuras.py'); corre('intro2_madre.py')
def RFS(f, s): s = V(*s).normalized(); f = V(*f); f = (f - s * f.dot(s)).normalized(); n = s.cross(f); return Matrix((f, n, s)).transposed()
def mat_mikel(): p, a_, m = mano('mano_tmp'); mt_ = m.data.materials[0]; [bpy.data.objects.remove(o, do_unlink=True) for o in (m, a_, p)]; return mt_
MK = mat_mikel(); GLB_MADRE = r'D:\Juego de cloud\meshy_modelos\mikel_rig\mikel_esqueleto.glb'; SC_M, KB, ESC = 1.0, 1.04, .95; MI_ = MadreMeshy(); MI_.partes[0].name = 'mikel_c'; MI_.mat_puno = material('i_punom', (.012, .016, .030), .92, grime=.1, ao=False)
P_PA, P_SU, P_PU = PINZA(.0035), SUELTA_(), PUNO(); MI_.manos['R'] = hacer_mano('mk_der', {'papel': P_PA, 'suelta': P_SU}, corte=-.014, mat=MK, escala=ESC); MI_.manos['L'] = hacer_mano('mk_izq', {'suelta': P_SU, 'puno': P_PU}, izquierda=True, corte=-.014, mat=MK, escala=ESC); [MI_.puno(o) for o in MI_.manos.values()]
MR, ML = MI_.manos['R'], MI_.manos['L']; ZA = .11; BXC, BYC = -2.28, 3.15; meshy('buzon_c', 'buzon_correos', (BXC, BYC, ZA), 0, alto=1.45); BOCA = V(BXC, BYC - .262, ZA + 1.096)
carta = hoja('carta', .11, .20, imagen('i_so', 'sobre.png', (.8, .74, .62)), 6, 10, .0002); carta.rotation_mode = 'QUATERNION'; g_ = carta.modifiers.new('g', 'SOLIDIFY'); g_.thickness = .0016; g_.offset = 0
R1 = RFS((0, 1, -.04), (-.66, 0, .75)); Cp, Cs = V(*MR['centros']['papel']), V(*MR['centros']['suelta'])
def PASO(t): return curva([(0, (-2.36, 1.30, ZA)), (1.75, (-2.36, 2.36, ZA)), (7, (-2.36, 2.36, ZA))], t)
def lleva(t):      # del costado al frente, la carta entra derecha y la mano se retira por el mismo camino
    ante = BOCA + V(0, -.235, .004); den = BOCA + V(0, -.028, .001); return curva([(0, (-2.13, 1.30 + .42, ZA + 1.02)), (1.75, (-2.13, 2.36 + .30, ZA + 1.00)), (2.0, (-2.13, 2.36 + .30, ZA + 1.00)), (2.85, ante), (3.05, ante), (3.85, den), (4.12, den), (4.75, den + V(.03, -.20, -.03)), (5.3, den + V(.06, -.26, -.16))], t)
RL = RFS((-.25, 1, .15), (-.75, -.2, .70)); suelta_t = 4.02; MI_.corta()
for n in range(1, NF + 9):
    t = (n - 1) / FPS; p = lleva(t); gi = sm((t - 1.9) / .95); Rm = RL.to_quaternion().slerp(R1.to_quaternion(), gi).to_matrix(); ab = sm((t - suelta_t) / .28); cen = Cp.lerp(Cs, ab)
    def der(s): return p - Rm @ cen, Rm
    baja = sm((t - 4.75) / .95)
    def der2(s): return mezcla([(4.75, der), (5.75, lambda q: q.colg)], t, s) if t > 4.75 else der(s)
    cab = curva([(0, (7, 0, 0)), (1.8, (16, 3, 0)), (4.3, (17, 3, 0)), (5.2, (6, 4, 0)), (6.0, (2, 20, 1)), (7, (2, 24, 1))], t); MI_.cuadro(n, t, tuple(PASO(t)), 180 + 2 * mt.sin(t * .7), 2 * sm((t - 2) / 1) * (1 - sm((t - 4.4) / 1)), 3, tuple(cab), {'R': 3 * gi * (1 - baja)}, {'R': der2}, {'R': (.35, .5, -.8)}, {'R': 70}); cierra(MR, n, suelta=ab); cierra(ML, n, puno=.55)
    Rc = Rm @ R1.transposed(); f_ = Rc @ V(0, 1, 0); cae = sm((t - suelta_t - .10) / .42); pc = (p if t < suelta_t else lleva(suelta_t)) + f_ * .084 + V(0, .235, -.012) * cae; clave(carta, 'location', n, pc); q_ = Rc.to_quaternion(); clave(carta, 'rotation_quaternion', n, q_); carta.hide_render = cae >= 1; carta.keyframe_insert('hide_render', frame=n)
print('INFO largos', MI_.largos[:5], len(MI_.largos), 'giros', [(k, v) for k, v in MI_.ang.items() if v > 60][:6])
camara('O', [(0, (-1.02, .30, 1.86)), (7, (-1.20, .72, 1.74))], [(0, (-2.02, 3.1, 1.42)), (7, (-2.10, 3.1, 1.30))], 36, [(0, (-2.2, 2.6, 1.3)), (7, (-2.2, 3, 1.3))], f=2.8, vaiven=.002)
