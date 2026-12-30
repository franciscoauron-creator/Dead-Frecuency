# Noche 7: la libreta. La mano tapa lo de abajo; al apartarse aparece un 1590 que no recuerda haber escrito. Y el bolígrafo lo tiene él.
PLANOS = [('A', 0, 8), ('B', 8, 11.5)]
box('mesa', (1.6, 1.0, .04), (0, 0, -.02), madera, bevel=.004)
Zp = .0105; canto = material('n_canto', (.62, .58, .48), .9, grime=.2, ao=False); LW, LH = .20, .14
box('tapas', (LW + .006, LH + .006, .002), (0, 0, .001), oscuro, bevel=.0008); box('taco', (LW, LH, .008), (0, 0, .006), canto, bevel=.0006)
h = hoja('pagina', LW, LH, imagen('n_lib', 'libreta_b.png', (.80, .77, .68)), 30, 20, .0002); h.location = (0, 0, Zp)
for i in range(19): torus('esp', .0052, .0007, (-LW / 2 + .004, -LH / 2 + .009 + i * .0068, .007), acero, rot=(radians(90), 0, 0), seg=20)
P_ = lambda x, y: V((x / 600 - .5) * LW, (.5 - y / 420) * LH, Zp + .001)
P_IDX, P_PUL = (4, 0, 0), 0
MK = mat_mikel(); mk = hacer_mano('mano_mikel', {'toca': yema(postura(P_IDX, pulgar=False, giro_pulgar=((0, 1, 0), P_PUL)))}, mat=MK); limpia_yema(mk); C_ = mk['centros']['toca']; R_T = base_mano((-.30, .88, -.22), (-.05, -.20, -.97))
A_M = [(0, tuple(P_(78, 236) + V(0, 0, .002))), (3.0, tuple(P_(82, 238) + V(0, 0, .002))), (4.6, tuple(P_(340, 290) + V(0, 0, .006))), (6.4, tuple(P_(560, 480) + V(.05, -.10, .03))), (8, tuple(P_(560, 480) + V(.10, -.20, .03)))]
for n in range(fr('A', 0), fr('A', 8)):
    t = (n - 1) / FPS; pon_mano(mk, n, curva(A_M, t) + V(.0004 * mt.sin(t * 5), .0004 * mt.sin(t * 4.1), 0), Matrix.Rotation(.02 * mt.sin(t * 1.4), 3, 'Z') @ R_T, C_)
mb = hacer_mano('mano_boli', {'boli': PINZA(.0086)}, mat=MK); boli = empty('boli', (0, 0, 0)); rod('b_c', (0, 0, .012), (0, 0, .138), .0042, material('i_boli', (.02, .06, .3), .25, grime=0, ao=False, coat=.5), parent=boli); rod('b_p', (0, 0, 0), (0, 0, .014), .0008, laton, parent=boli, r2=.004)
EJE = V(.34, -.46, .82).normalized(); dl = V(.76, .65, 0).normalized(); Ls = Matrix((dl, V(0, 0, 1).cross(dl), V(0, 0, 1))).transposed(); sw = V(-.80, -.45, .35); sw = (sw + EJE * -sw.dot(EJE)).normalized(); Ws = Matrix((-EJE, sw.cross(-EJE), sw)).transposed(); R_BOLI = Ws @ Ls.transposed()
for n in range(fr('B', 0), fr('B', 3.5) + 1):
    t = (n - fr('B', 0)) / FPS; pt = P_(258, 280) + V(.0005 * mt.sin(t * 7) + .0003 * mt.sin(t * 23), .0005 * mt.sin(t * 6), .004 + .010 * sm((t - 1.6) / 1.2)); inc = Matrix.Rotation(.03 * mt.sin(t * 2.1), 3, 'Z'); e_ = inc @ EJE
    boli.rotation_mode = 'QUATERNION'; clave(boli, 'location', n, pt); clave(boli, 'rotation_quaternion', n, e_.to_track_quat('Z', 'Y')); pon_mano(mb, n, pt + e_ * .034, inc @ R_BOLI, mb['centros']['boli'])
camara('A', [(0, (-.03, -.21, .27)), (3, (-.035, -.19, .25)), (8, (-.045, -.15, .175))], [(0, (-.01, .012, .01)), (3, (-.03, .008, .01)), (8, (-.045, .000, .01))], 42, f=5)
camara('B', [(0, (-.045, -.16, .13)), (3.5, (-.03, -.18, .125))], [(0, tuple(P_(175, 225))), (1.2, tuple(P_(190, 235))), (3.5, tuple(P_(245, 250) + V(0, 0, .015)))], 42, f=6)
linterna('li_a', 'A', (-.06, -.30, .46), [(0, tuple(P_(180, 160))), (3, tuple(P_(180, 170))), (5, tuple(P_(180, 200))), (8, tuple(P_(180, 200)))], 14, 24)
linterna('li_b', 'B', (-.10, -.26, .40), [(0, tuple(P_(190, 230))), (3.5, tuple(P_(230, 240)))], 10, 24)
light('luz_of', 'AREA', (-.9, .5, 1.2), 2.2, (.45, .55, 1), rot=(radians(-25), radians(-40), 0), size=.8)
visible(de('li_a', 'mano_mikel'), 'A'); visible(de('li_b', 'mano_boli', 'b_c', 'b_p'), 'B')
