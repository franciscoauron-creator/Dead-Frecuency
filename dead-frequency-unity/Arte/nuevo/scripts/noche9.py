# Noche 9: el walkie se queda mudo sobre la mesa. Después, la rejilla del suelo: algo respira debajo.
PLANOS = [('A', 0, 4), ('B', 4, 10.5)]
box('mesa', (1.8, 1.0, .04), (0, 0, -.02), pbr('n_mesa', 'green_metal_rust', scale=1.1, val=.45, tint=(.75, .8, .75), metal=.3), bevel=.004); box('pared', (3, .06, 1.6), (0, .62, .7), pbr('n_pared', 'painted_plaster_wall', scale=.7, val=.3))
antes = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=PROPS + r'\walkie.fbx'); w = next(o for o in bpy.data.objects if o not in antes and o.type == 'MESH'); bpy.context.view_layer.update(); w.data.transform(w.matrix_world); w.parent = None; w.matrix_world = Matrix.Identity(4)
mw_ = bpy.data.materials.new('n_walkie'); mw_.use_nodes = True; tx = mw_.node_tree.nodes.new('ShaderNodeTexImage'); tx.image = bpy.data.images.load(PROPS + r'\walkie_tex.png'); mw_.node_tree.links.new(tx.outputs[0], mw_.node_tree.nodes['Principled BSDF'].inputs['Base Color']); mw_.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .5; w.data.materials.clear(); w.data.materials.append(mw_)
w.rotation_mode = 'XYZ'; w.location = (.0, -.10, .028); w.rotation_euler = (radians(-90), 0, radians(-24))
piloto = material('n_piloto', (.05, 0, 0), .3, grime=0, ao=False, emit=(1, .05, .02), estr=12); bpy.context.view_layer.update(); _h = w.ray_cast(V(.018, -1, .108), V(0, 1, 0)); PL = _h[1] if _h[0] else V(.018, -.026, .108); print('INFO piloto', _h[:2]); pl = ell('piloto', (.0032, .0032, .0032), tuple(w.matrix_world @ PL), piloto, seg=20); lp = light('l_pil', 'POINT', tuple(w.matrix_world @ (PL + V(0, -.012, 0))), .05, (1, .06, .02), size=.004)
em = next(x for x in piloto.node_tree.nodes if x.type == 'BSDF_PRINCIPLED').inputs['Emission Strength']
for n in range(1, fr('A', 4)): t = n / FPS; k = 1. if t < 1.9 else (.25 if t < 2.0 else .9 if t < 2.35 else .2 if t < 2.45 else .6 * (1 - sm((t - 2.45) / .5))); lp.data.energy = .05 * k; lp.data.keyframe_insert('energy', frame=n); em.default_value = 12 * k; em.keyframe_insert('default_value', frame=n)
camara('A', [(0, (-.02, -.36, .27)), (4, (.0, -.29, .21))], [(0, (.02, -.0, .02)), (4, (.03, -.0, .03))], 45, f=3)
_l = light('l_a', 'SPOT', (-.35, -.35, .65), 38, (1, .84, .62), rot=(radians(22), radians(-24), 0), size=.03, spot=36, blend=.9); aim(_l, (.02, -.02, .02))
# ---- B · la rejilla
BX = 20.; losa = pbr('n_losa', 'old_linoleum_flooring_01', scale=.7, val=.5); GW, GH = .56, .40
for sz, lc in (((3, 1.3, .06), (BX, GH / 2 + .65, -.03)), ((3, 1.3, .06), (BX, -GH / 2 - .65, -.03)), ((1.3, GH, .06), (BX - GW / 2 - .65, 0, -.03)), ((1.3, GH, .06), (BX + GW / 2 + .65, 0, -.03))): box('losa', sz, lc, losa)
hierro = pbr('n_hierro', 'green_metal_rust', scale=2.2, val=.95, tint=(.62, .42, .34), metal=.15, sat=.4); foso = pbr('n_foso', 'peeling_painted_wall', scale=1.2, val=.18)
for d in (-1, 1): box('m_x', (GW + .04, .03, .012), (BX, d * (GH / 2 + .003), .004), hierro, bevel=.003); box('m_y', (.03, GH + .04, .012), (BX + d * (GW / 2 + .003), 0, .004), hierro, bevel=.003); box('f_x', (GW, .03, 1.2), (BX, d * (GH / 2 + .02), -.66), foso); box('f_y', (.03, GH, 1.2), (BX + d * (GW / 2 + .02), 0, -.66), foso)
for i in range(17): box('barra', (.009, GH, .022), (BX - GW / 2 + (i + 1) * GW / 18, 0, -.006), hierro, bevel=.002)
for y in (-.11, .11): box('trav', (GW, .008, .014), (BX, y, -.012), hierro)
for x in (-1, 1):
    for y in (-1, 1): cyl('torn', .006, .004, (BX + x * (GW / 2 + .003), y * (GH / 2 + .003), .0115), hierro, seg=18)
fuelle = lambda t: .5 - .5 * mt.cos(2 * pi * max(0, t - .3) / 3.1) if t > .3 else 0.       # una respiración cada 3,1 s, como el sonido
tela = pbr('n_tela', 'rough_linen', scale=4, tint=(.62, .40, .26), val=.9, coord='object')       # algo de tela, abajo, que se hincha y se vacía
bm = bmesh.new(); nx, ny = 60, 44; vs = [[bm.verts.new(((i / nx - .5) * GW, (j / ny - .5) * GH, 0)) for i in range(nx + 1)] for j in range(ny + 1)]
for j in range(ny):
    for i in range(nx): bm.faces.new((vs[j][i], vs[j][i + 1], vs[j + 1][i + 1], vs[j + 1][i])).smooth = True
te = from_bm('fuelle', bm); te.data.materials.append(tela); te.location = (BX, 0, -.27); te.shape_key_add(name='b'); kv = te.shape_key_add(name='aire')
for v, b0 in zip(kv.data, te.data.shape_keys.key_blocks['b'].data):
    x, y = v.co.x / GW, v.co.y / GH; pl_ = .030 * abs(mt.sin(x * 21 + mt.sin(y * 5))) * (1 - .5 * abs(y)); dom = max(0, 1 - 4 * x * x) * max(0, 1 - 4 * y * y); b0.co.z = -.05 * dom - pl_; v.co.z = .20 * dom ** .7 - pl_ * .25
# hilos de polvo enganchados a las barras: el aire los levanta al salir
pelusa = material('n_pelusa', (.26, .25, .22), .95, grime=0, ao=False); PEL = []
for i in range(15):
    x = BX - GW / 2 + (random.randrange(17) + 1) * GW / 18; y = random.uniform(-.17, .17); l_ = random.uniform(.016, .034); a_ = random.uniform(-.5, .5); e = empty('pel_e', (x, y, .006), (0, 0, random.uniform(0, 6.28)))
    tubo('pelusa', [(0, 0, 0)] + [(l_ * k / 6, a_ * .02 * mt.sin(k), .004 * mt.sin(k * 1.3)) for k in range(1, 7)], .00016, pelusa, parent=e); PEL.append((e, random.uniform(.6, 1.3), random.uniform(0, 6)))
for n in range(fr('B', 0), TOTAL + 1):
    t = (n - fr('B', 0)) / FPS; f = fuelle(t); kv.value = f; kv.keyframe_insert('value', frame=n); sop = max(0, fuelle(t + .06) - fuelle(t - .06)) * 5      # sopla cuando se vacía hacia arriba
    for e, k, s0 in PEL: e.rotation_mode = 'XYZ'; e.rotation_euler.y = -radians(8 + 58 * k * min(1, sop) + 7 * mt.sin(t * 23 + s0) * min(1, sop)); e.keyframe_insert('rotation_euler', frame=n)
camara('B', [(0, (BX - .06, -.78, .80)), (6.5, (BX + .0, -.30, .50))], [(0, (BX, .02, -.02)), (6.5, (BX, .01, -.14))], 40, [(0, (BX, 0, 0)), (6.5, (BX, 0, -.02))], f=5)
linterna('li', 'B', (BX - .16, -.42, .92), [(0, (BX + .30, .30, 0)), (1.3, (BX, .0, -.1)), (6.5, (BX, .0, -.2))], 120, 34); light('fria', 'AREA', (BX - 1.0, .4, 1.5), 5, (.42, .55, 1), rot=(radians(0), radians(-35), 0), size=.9)
visible(de('l_a', 'l_pil'), 'A'); visible(de('li', 'fria'), 'B')
