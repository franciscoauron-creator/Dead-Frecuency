# Plano 15 (R): Mikel sube andando por la carretera, de espaldas, con lluvia, hacia la luz roja.
exec(compile(open(r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts\intro2_estudio.py', encoding='utf-8').read(), 'estudio', 'exec'))
planos([('R', 0, 7)]); NF = 7 * FPS; corre('intro2_exterior.py'); rn = random.Random(21); asf = suelo_mojado('r_asf', 'worn_concrete_floor', .55, .22, .50)
def eje(y): return 0 if y < 16 else (y - 16) ** 2 * .0075      # la carretera tuerce a la derecha
def cota(y): return 0 if y < 14 else (y - 14) ** 1.5 * .028
def cinta(nombre, x0, x1, z, mat, y0=-8, y1=95, nx=2, ruido=0, sube=0, paso=.8):
    bm = bmesh.new(); ys = [y0 + i * paso for i in range(int((y1 - y0) / paso) + 1)]; f = []
    for y in ys: f.append([bm.verts.new((eje(y) + x0 + (x1 - x0) * i / nx, y, cota(y) + z + sube * (i / nx) ** 1.5 + (rn.uniform(-ruido, ruido) if 0 < i else 0))) for i in range(nx + 1)])
    for a_, b_ in zip(f, f[1:]): [setattr(bm.faces.new((a_[i], a_[i + 1], b_[i + 1], b_[i])), 'smooth', True) for i in range(nx)]
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); o = from_bm(nombre, bm); o.data.materials.append(mat); return o
cinta('carr', -2.6, 2.6, 0, asf); tie = pbr('r_tierra', 'worn_concrete_floor', scale=.8, val=.10, tint=(.62, .60, .42), ao=False, bump=1.2); li = material('r_linea', (.42, .42, .40), .6, grime=.6, gscale=9, ao=False)
[cinta('linea', d * 2.38 - .05, d * 2.38 + .05, .004, li, nx=1) for d in (-1, 1)]
for d in (-1, 1): cinta('cuneta', d * 2.6, d * 4.2, -.02, tie, nx=8, ruido=.04, sube=-.22); cinta('talud', d * 4.2, d * 26, -.24, tie, nx=30, ruido=.12, sube=5.5 if d < 0 else 3.6)
# hierba en las cunetas
hi = [material('r_hier%d' % i, c, .7, grime=.2, ao=False) for i, c in enumerate(((.045, .060, .020), (.075, .070, .030)))]; bm = bmesh.new()
for _ in range(26000):
    d = rn.choice((-1, 1)); y = rn.uniform(-5, 30) if rn.random() < .75 else rn.uniform(30, 70); ex = 2.62 + abs(rn.gauss(0, 1.1)); x = eje(y) + d * ex; k_ = min(1, (ex - 2.6) / 1.6); z = cota(y) - .02 - .22 * k_ ** 1.5 + (0 if ex < 4.2 else (5.5 if d < 0 else 3.6) * ((ex - 4.2) / 21.8) ** 1.5); h_ = rn.uniform(.10, .38) * (.5 + .5 * k_); a_ = rn.uniform(0, 6.28); lx, ly = rn.uniform(-.12, .12), rn.uniform(-.12, .12); w_ = .005
    f = bm.faces.new([bm.verts.new(q) for q in ((x - w_ * cos(a_), y - w_ * mt.sin(a_), z - .05), (x + w_ * cos(a_), y + w_ * mt.sin(a_), z - .05), (x + lx * .5 + w_ * .6, y + ly * .5, z + h_ * .65), (x + lx, y + ly, z + h_))]); f.material_index = rn.randint(0, 1)
o = from_bm('hierba', bm); [o.data.materials.append(m) for m in hi]
sit = []
for d in (-1, 1):
    for i in range(46): y = rn.uniform(-2, 78); ex = rn.uniform(5.2, 9) if i < 24 else rn.uniform(9, 22); sit.append((eje(y) + d * ex, y, cota(y) - .4 + (5.5 if d < 0 else 3.6) * ((ex - 4.2) / 21.8) ** 1.5, rn.uniform(.75, 1.25)))
pinos(sit)
# quitamiedos de piedra, postes de la luz y señal
[box('hito', (.16, .16, .62), (eje(y) + d * 2.95, y, cota(y) + .2), loza, bevel=.02) for y in range(4, 60, 9) for d in (-1, 1)]; [box('hito_r', (.164, .164, .09), (eje(y) + d * 2.95, y, cota(y) + .40), material('r_rojo', (.4, .03, .02), .5, grime=.3, ao=False)) for y in range(4, 60, 9) for d in (-1, 1)]
for a_, b_ in zip(range(2, 70, 17), range(19, 87, 17)):
    p = [V(eje(y) - 3.7, y, cota(y)) for y in (a_, b_)]; rod('poste', p[0] - V(0, 0, .4), p[0] + V(0, 0, 6.6), .11, pino, r2=.08); box('poste', (1.3, .09, .09), p[0] + V(0, 0, 6.2), pino); [cable('hilo', [p[0] + V(q, 0, 6.3), (p[0] + p[1]) / 2 + V(q, 0, 5.75), p[1] + V(q, 0, 6.3)], .009, negro) for q in (-.55, 0, .55)]
se = empty('senal', (3.35, 8.2, -.1), (0, 0, radians(-9))); [rod('sen', (x, 0, 0), (x, 0, 2.0), .028, acero, parent=se) for x in (-.45, .45)]; box('sen', (1.42, .025, .40), (0, -.035, 1.75), pbr('r_sen', 'PaintedMetal012', scale=1.2, tint=(1, 1, 1), sat=.1, val=1.3, coord='object'), bevel=.006, parent=se); text('sen_t', 'KILOHERCIO  2', (-.08, -.050, 1.70), .155, material('r_letra', (.02, .02, .022), .6, grime=.2, ao=False), parent=se, extrude=.001); box('sen', (.09, .03, .05), (.62, -.05, 1.75), oscuro, parent=se)
MON = monte(330, 1100, 46, 9, (.016, .024, .036), base=0, detalle=2.0, pico=(38, 96)); LZ = [(f, .2 + .8 * max(0, mt.sin((f / FPS) * 2 * pi / 2.6 + .3)) ** .7) for f in range(1, NF + 12)]; antena((40, 372, 90), 58, parpadeo=LZ, brillo=420, bola=.8)
hz = velo('halo', 36, 36, (40, 362, 90 + 58 * 1.13), (1, .05, .03), 1.0, 0, dur=NF); N, L = hz.data.materials[0].node_tree.nodes, hz.data.materials[0].node_tree.links; tc = N.new('ShaderNodeTexCoord'); gr = N.new('ShaderNodeTexGradient'); gr.gradient_type = 'SPHERICAL'; mp = N.new('ShaderNodeMapping'); mp.inputs['Location'].default_value = (-1, -1, 0); mp.inputs['Scale'].default_value = (2, 2, 1); L.new(tc.outputs['UV'], mp.inputs[0]); L.new(mp.outputs[0], gr.inputs[0]); k = N.new('ShaderNodeValue'); L.new(math(N, L, 'MULTIPLY', math(N, L, 'POWER', gr.outputs[1], 4), k.outputs[0]), next(n for n in N if n.type == 'MIX_SHADER').inputs[0])
for f, v in LZ: k.outputs[0].default_value = .6 * v; k.outputs[0].keyframe_insert('default_value', frame=f)
[velo('nieb%d' % i, 2.6 * y + 20, 30 if y < 100 else 90, (0, y, 11 if y < 100 else 30), (.10, .14, .21), .22, d_, escala=(1.6, 1), vel=(.0009, .0001), dur=NF, borde=False, contraste=.2) for i, (y, d_) in enumerate(((18, .10), (34, .16), (70, .30), (200, .36)))]
mk, ar, vel = mikel_anda((-.35, 1.2, 0), (-.35, 30, 0), NF + 5, fase=.3); lluvia((0, 11.5, 3), (14, 11, 7), 2600, dur=NF + 9, inclina=.16)
mundo((.075, .10, .155), (.014, .021, .04), 1.0, .5); aim(light('l_luna', 'AREA', (9, 26, 17), 2600, (.46, .60, 1), size=7), V(0, 6, 0)); aim(light('l_rel', 'AREA', (-4, -4, 6), 60, (.50, .62, 1), size=4), V(-.3, 4, 1))
camara('R', [(0, (.55, -1.9, 1.05)), (7, (.50, 4.6, 1.42))], [(0, (.45, 9, 2.35)), (7, (1.55, 18, 3.4))], 30, [(0, (-.3, 1.2, 1.2)), (7, (-.3, 11.0, 1.2))], f=4, vaiven=.004); graba(1.7)
