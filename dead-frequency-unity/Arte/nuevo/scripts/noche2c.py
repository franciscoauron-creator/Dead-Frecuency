# Noche 2, último plano: el tubo de los planos en la mesa de la cocina, bajo la mano de Mikel, y su madre mirándolo.
PLANOS = [('C', 12.5, 19)]
corre('noches_cocina.py'); pon_madre()
fuera('p_mikel', 'p_mikel_f', 'p_mikel_s', 'p_madre', 'p_madre_f', 'p_madre_s', 'p_vacio', 'p_vacio_f', 'cuchara', 'cuchara_m', 'vaso', 'servilleta', 'pan', 'tabla'); [bpy.data.objects.remove(v_, do_unlink=True) for v_ in VAHO]; vaso(-.34, .16)
car = material('n_tubo', (.40, .25, .12), .85, grime=.3, gscale=12, ao=False, bump=.2, bscale=120); RT = .034; e = empty('tubo', (.02, -.38, Z + RT), (0, 0, radians(9))); cyl('tb', RT, .74, (0, 0, 0), car, rot=(0, radians(90), 0), seg=56, parent=e); [cyl('tb_t', RT + .0015, .022, (d * .365, 0, 0), material('n_tapa', (.62, .58, .48), .6, grime=.2, ao=False), rot=(0, radians(90), 0), seg=56, bevel=.002, parent=e) for d in (-1, 1)]
hoja('tb_e', .10, .045, material('n_te', (.74, .70, .58), .8, grime=.25, ao=False), 8, 4, 0).parent = e; et = de('tb_e')[0]
for v in et.data.vertices: a_ = v.co.y / RT; v.co = (v.co.x - .17, -(RT + .0008) * mt.sin(-a_), (RT + .0008) * mt.cos(a_))
P_IDX, P_PUL = (4, 0, 0), 0
mk = hacer_mano('mano_mikel', {'posa': postura(P_IDX, pulgar=False, giro_pulgar=((0, 1, 0), P_PUL))}, mat=mat_mikel()); r_ = np.array(postura(P_IDX, pulgar=False, giro_pulgar=((0, 1, 0), P_PUL))[0]); palma = r_[(r_[:, 0] > .05) & (r_[:, 0] < .10) & (abs(r_[:, 2]) < .02)][:, 1].max(); R_M = base_mano((-.10, .98, -.06), (.0, -.10, -1))
limpia_yema(mk); MA.corta()
for n in range(fr('C', 0), TOTAL + 1):
    t = (n - fr('C', 0)) / FPS; x = sm((t - .5) / .9); pon_mano(mk, n, V(.11, -.385, Z + 2 * RT + .003) + V(.16, -.20, .06) * (1 - x) + V(0, 0, .0006 * mt.sin(t * 1.7)), Matrix.Rotation(.02 * mt.sin(t * 1.1), 3, 'Z') @ R_M, (.135, palma, 0))
    cierra(MD, n, suelta=1, puno=0); cierra(MI, n, puno=0); MA.cuadro(n, t, (-.12, .84), curva([(0, -4), (3.6, -4), (5.0, -40), (6.5, -44)], t).x, 0, 8, tuple(curva([(0, (22, 0, 0)), (1.6, (22, 2, 0)), (2.6, (2, 3, 2)), (3.7, (2, 3, 2)), (4.7, (10, -20, 0)), (6.5, (13, -24, 0))], t)), {}, {'R': junta(-1), 'L': junta(1)})
camara('C', [(0, (.04, -1.02, 1.46)), (6.5, (.0, -1.04, 1.42))], [(0, (.03, -.10, .84)), (1.6, (.03, -.08, .85)), (3.2, (-.03, .4, 1.10)), (6.5, (-.05, .45, 1.13))], 30, [(0, (.05, -.35, .82)), (1.7, (.05, -.35, .82)), (2.8, (-.12, .75, 1.45)), (6.5, (-.12, .75, 1.45))], f=2.8)
EXPO = {'C': .5}
