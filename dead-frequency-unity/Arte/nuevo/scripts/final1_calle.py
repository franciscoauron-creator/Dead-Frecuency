# Final malo · plano 6 (H): el domingo por la mañana, Mikel vuelve con el pan por la calle mojada; campanas. blender -b --python final1_calle.py -- <papeles> <salida> [fotogramas] [porcentaje]
GUI = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts' + '\\'; x = open(GUI + 'intro2_calle.py', encoding='utf-8').read()
def c(p, q):
    global x
    assert x.count(p) == 1, (x.count(p), p); x = x.replace(p, q)
c("planos([(CUAL, 0, 6 if CUAL == 'H' else 7)])", "planos([(CUAL, 0, 8)])"); c("N_ = CUAL == 'H'", "N_ = False")
i = x.index("else:\n    mundo((.36") if "else:\n    mundo((.36" in x else x.index("else:\r\n    mundo((.36"); k = x.index("if N_:\n") if "if N_:\n" in x else x.index("if N_:\r\n"); x = x[:k]
x += '''
mundo((.44, .46, .50), (.20, .25, .34), .75, .5); light('l_cielo', 'AREA', (0, 4, 13), 620, (.70, .80, 1), size=16)
[velo('nieb%d' % i, 60 + y, 26, (0, y, 11), (.48, .52, .58), .50, d_, escala=(1.6, 1), vel=(.0006, .0001), dur=NF, borde=False, contraste=.18) for i, (y, d_) in enumerate(((37, .14), (60, .30), (200, .45)))]
meshy('buzon_c', 'buzon_correos', (-2.28, 3.15, .11), 0, alto=1.45); mk, ar, vel = mikel_anda((-W2 + .62, 5.2, .11), (-W2 + .62, 20, .11), NF + 5, fase=.3)
# la bolsa de tela del pan, a plomo bajo la mano derecha, con un balanceo que va detrás del paso
TELA = material('k_tela', (.56, .49, .36), .9, grime=.25, ao=False, bump=.35, bscale=420); BOLSA = empty('bolsa', (0, 0, 0)); bm = bmesh.new(); an = []
for j in range(15):
    v = j / 14; z = -.16 - .36 * v; ax = .135 * (1 - .10 * (1 - v)) * (1 if v < .93 else .86); ay = .012 + .052 * mt.sin(pi * min(1, .12 + v * .80)) ** .8; an.append([bm.verts.new((ax * cos(2 * pi * i / 40) * (abs(cos(2 * pi * i / 40)) + .001) ** -.35, ay * mt.sin(2 * pi * i / 40) * (1 + .10 * mt.sin(i * 1.9 + v * 5)), z + .006 * mt.sin(i * .9) * v)) for i in range(40)])
for j in range(14):
    for i in range(40): bm.faces.new((an[j][i], an[j][(i + 1) % 40], an[j + 1][(i + 1) % 40], an[j + 1][i])).smooth = True
bm.faces.new(an[-1]); o = from_bm('bolsa_t', bm); o.parent = BOLSA; o.data.materials.append(TELA); m_ = o.modifiers.new('g', 'SOLIDIFY'); m_.thickness = .003
for d in (-1, 1): cable('bolsa_a', [(-.06, d * .012, -.165), (-.045, d * .010, -.08), (-.012, d * .004, -.008), (.012, d * .004, -.008), (.045, d * .010, -.08), (.06, d * .012, -.165)], .0055, TELA).parent = BOLSA
cor = pbr('k_corteza', 'Cork002', scale=3, tint=(.80, .48, .22), val=.95, sat=.8, coord='object')
for q, (dx, dy, lar, g) in enumerate(((-.045, .004, .47, -7), (.025, -.006, .43, 5))):
    b_ = ell('barra_pan', (.030, .028, lar / 2), (dx, dy, -.25 + (.02 if q else .04)), cor, seg=32); b_.rotation_euler = (radians(3), radians(g), 0); b_.parent = BOLSA
MANO = next(b.name for b in ar.pose.bones if b.name.lower().endswith('righthand')); PH = []
for f in range(1, NF + 6): scene.frame_set(f); bpy.context.view_layer.update(); h = ar.matrix_world @ ar.pose.bones[MANO].head; q = ar.matrix_world @ ar.pose.bones[MANO].parent.head; PH.append(h + (h - q).normalized() * .085)
av = [V(0, 0, 0)] * 2; bal = ba = 0.
for f, h in enumerate(PH, 1):
    ac = (PH[min(len(PH) - 1, f)] - 2 * h + PH[max(0, f - 2)]) * FPS * FPS
    for _ in range(4): ba += (-9.8 / .30 * bal - ac.y / .30 - 2.2 * ba) / (FPS * 4); bal += ba / (FPS * 4)
    clave(BOLSA, 'location', f, h + V(0, 0, -.005)); clave(BOLSA, 'rotation_euler', f, (max(-.35, min(.35, bal)), 0, radians(90)))
print('BOLSA por debajo del suelo', round(min(h.z for h in PH) - .53 - .11, 3), 'vel', vel)
for i, cp in enumerate([o for o in bpy.data.objects if o.name.startswith('campana')]):
    for f in range(1, NF + 9, 2): cp.rotation_euler = (radians(34) * mt.sin(f / FPS * 2 * pi / 1.9 + i * 1.3), 0, 0); cp.keyframe_insert('rotation_euler', frame=f)
camara('H', [(0, (-.75, 1.15, 1.55)), (8, (-1.25, 9.6, 1.62))], [(0, (-1.75, 12, 1.85)), (8, (-1.75, 24, 2.3))], 34, [(0, (-2.4, 5.4, 1.3)), (8, (-2.4, 16.5, 1.3))], f=3.2, vaiven=.004); graba(.75)
'''
exec(compile(x, 'calle', 'exec'))
