# Los días de espera: tres cenas vistas desde arriba (K), el teléfono callado con la madre al fondo (T) y el buzón vacío (V).
def tramo(objs, k, t0, t1):      # solo en ese trozo del plano k
    for o in objs:
        for f, h in ((1, True), (fr(k, t0), False), (fr(k, t1), True)): o.hide_render = h; o.keyframe_insert('hide_render', frame=f)
NOCHES = [(0, 3.2), (3.2, 6.4), (6.4, 10)]
def instancia(o, loc, rot, esc=1.): q = o.copy(); link(q); q.location = loc; q.rotation_euler = rot; q.scale = [x * esc for x in o.scale]; return q
def lentejas(n, x, y, nivel):
    rn = random.Random(n); m = material('i_guiso', (.13, .050, .018), .16, grime=.3, gscale=60, ao=False, coat=.5); ml = [material('i_lent%d' % i, c, .38, grime=.2, ao=False, coat=.25) for i, c in enumerate(((.20, .095, .035), (.27, .135, .05), (.15, .065, .025)))]; ch = material('i_chorizo', (.36, .045, .015), .35, grime=.4, gscale=90, ao=False, coat=.4)
    h = .0172 * nivel; R0_ = .0835 * nivel + .004; P = [torno(n, [(.001, 0), (R0_, h), (R0_ + .0012, h + .0014), (R0_, h + .0012), (.001, h + .001)], m, (x, y, Z + .0008))]; z = Z + .0022 + h; sem = [ell(n, (.0030, .0030, .0013), (0, 0, -9), q, seg=14) for q in ml]
    for i in range(420): a_, r_ = rn.uniform(0, 2 * pi), (R0_ - .004) * mt.sqrt(rn.random()); P.append(instancia(sem[i % 3], (x + r_ * cos(a_), y + r_ * mt.sin(a_), z + rn.uniform(-.0006, .0010)), (rn.uniform(-.5, .5), rn.uniform(-.5, .5), 0), rn.uniform(.85, 1.15)))
    for i in range(4): a_, r_ = rn.uniform(0, 2 * pi), .045 * rn.uniform(.3, 1); P.append(cyl(n, .013, .006, (x + r_ * cos(a_), y + r_ * mt.sin(a_), z + .001), ch, rot=(rn.uniform(-.25, .25), rn.uniform(-.25, .25), 0), seg=30, bevel=.001))
    for i in range(5): a_, r_ = rn.uniform(0, 2 * pi), .06 * rn.uniform(.2, 1); P.append(cyl(n, .0075, .005, (x + r_ * cos(a_), y + r_ * mt.sin(a_), z + .0008), MATS['i_zana'], rot=(rn.uniform(-.25, .25), rn.uniform(-.25, .25), 0), seg=26, bevel=.001))
    return P
def tortilla(n, x, y, giro, ang):
    rn = random.Random(n); m = material('i_tortilla', (.50, .22, .025), .45, grime=.55, gscale=38, ao=False, coat=.15, bump=.35, bscale=70); mi = material('i_tort_in', (.62, .40, .09), .55, grime=.25, gscale=50, ao=False, bump=.6, bscale=60); pim = material('i_pimiento', (.06, .15, .02), .25, grime=.3, gscale=40, ao=False, coat=.6, bump=.2, bscale=50); P = []
    bm = bmesh.new(); k = 18; r_ = .085; h = .026; zz = .0095; cap = []
    for z, q in ((0, .93), (.004, .98), (.011, 1), (h - .010, 1), (h - .003, .975), (h, .92)): cap.append([bm.verts.new((r_ * q * cos(ang * i / k), r_ * q * mt.sin(ang * i / k), z)) for i in range(k + 1)])
    ej = [bm.verts.new((.002 * cos(ang / 2), .002 * mt.sin(ang / 2), z)) for z in (0, h)]
    for a_, b_ in zip(cap, cap[1:]):
        for i in range(k): bm.faces.new((a_[i], a_[i + 1], b_[i + 1], b_[i])).smooth = True
    for i in range(k): bm.faces.new((ej[1], cap[-1][i], cap[-1][i + 1])).smooth = True; bm.faces.new((ej[0], cap[0][i + 1], cap[0][i]))
    for i, s_ in ((0, 1), (k, -1)):
        f = bm.faces.new(([ej[0]] + [c_[i] for c_ in cap] + [ej[1]])[::s_]); f.material_index = 1
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); o = from_bm(n, bm); o.data.materials.append(m); o.data.materials.append(mi); place(o, (x - .030 * cos(giro + ang / 2), y - .030 * mt.sin(giro + ang / 2), Z + zz), (0, 0, giro)); P.append(o)
    for i in range(3):
        a_ = giro + pi + ang / 2 + (i - 1) * .55; c_ = V(x + .046 * cos(a_), y + .046 * mt.sin(a_), Z + .0135); d_ = V(-mt.sin(a_), cos(a_), 0); P.append(cable(n, [tuple(c_ + d_ * q * .030 + V(cos(a_), mt.sin(a_), 0) * .006 * (1 - q * q)) for q in (-1, -.3, .4, 1)], .0062, pim))
    mg = MATS['i_corteza'] = MATS.get('i_corteza') or pbr('i_corteza', 'Cork002', scale=9, tint=(.95, .70, .38), val=.95, coord='object')
    for i in range(14): a_, q = rn.uniform(0, 6.28), rn.uniform(.02, .08); P.append(ell(n, (.0014, .0011, .0009), (x + q * cos(a_), y + q * mt.sin(a_), Z + .0095 + max(0, q - .07) * .2), mg, seg=8))
    return P
C1 = lentejas('k_len_a', -.02, -.33, .82) + lentejas('k_len_b', .58, .03, .62); C2 = tortilla('k_tor_a', -.02, -.33, .4, 1.15) + tortilla('k_tor_b', .58, .03, 2.6, .80)
# el pan va menguando de una noche a otra
def mat_miga():      # miga clara y húmeda, con alvéolos de varios tamaños
    m = bpy.data.materials.new('i_miga'); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; b.inputs['Roughness'].default_value = .85; b.inputs['Subsurface Weight'].default_value = .25; b.inputs['Subsurface Radius'].default_value = (.006, .004, .002); tc = N.new('ShaderNodeTexCoord'); al = None
    for esc, lo, hi in ((95, .10, .34), (230, .12, .40)):
        nz = N.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = esc * .6; L.new(tc.outputs['Object'], nz.inputs[0]); mz = N.new('ShaderNodeMix'); mz.data_type = 'RGBA'; mz.inputs[0].default_value = .012; L.new(tc.outputs['Object'], mz.inputs[6]); L.new(nz.outputs[1], mz.inputs[7]); vo = N.new('ShaderNodeTexVoronoi'); vo.inputs['Scale'].default_value = esc; L.new(mz.outputs[2], vo.inputs['Vector']); mr = N.new('ShaderNodeMapRange'); mr.interpolation_type = 'SMOOTHSTEP'; mr.inputs[1].default_value = lo; mr.inputs[2].default_value = hi; L.new(vo.outputs['Distance'], mr.inputs[0]); al = mr.outputs[0] if al is None else math(N, L, 'MULTIPLY', al, math(N, L, 'ADD', math(N, L, 'MULTIPLY', mr.outputs[0], .5), .5))
    cr = N.new('ShaderNodeMix'); cr.data_type = 'RGBA'; cr.inputs[6].default_value = (.50, .34, .17, 1); cr.inputs[7].default_value = (.86, .74, .52, 1); L.new(al, cr.inputs[0]); L.new(cr.outputs[2], b.inputs['Base Color']); bu_ = N.new('ShaderNodeBump'); bu_.inputs['Strength'].default_value = .9; bu_.inputs['Distance'].default_value = .0025; L.new(al, bu_.inputs['Height']); L.new(bu_.outputs[0], b.inputs['Normal']); return m
MIGA = mat_miga()
def pan_cortado(q):
    o = de('pan')[0].copy(); o.data = o.data.copy(); link(o); o.name = 'k_pan'; o.data.materials.append(MIGA); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=.00002); xs = [v.co.x for v in bm.verts]; c = min(xs) + (max(xs) - min(xs)) * q      # sin soldar las costuras, la tapa no cerraba y se veía el pan hueco (fran, 02-01-2027)
    r_ = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(c, 0, 0), plane_no=(1, 0, .05), clear_outer=True); ed = [e for e in r_['geom_cut'] if isinstance(e, bmesh.types.BMEdge)]; fi = bmesh.ops.triangle_fill(bm, use_beauty=True, use_dissolve=False, edges=ed, normal=(1, 0, .05)); i_ = len(o.data.materials) - 1; ar = 0
    for f in fi['geom']:
        if isinstance(f, bmesh.types.BMFace): f.material_index = i_; f.smooth = False; ar += f.calc_area()
    ab = sum(1 for e in bm.edges if e.is_boundary and abs(e.verts[0].co.x - c) < .01); print('PAN corte', q, 'tapa cm2', round(ar * 1e4, 1), 'bordes abiertos', ab); bm.to_mesh(o.data); bm.free(); return o
P2, P3 = pan_cortado(.66), pan_cortado(.42)
for i, (dx, dy) in enumerate(((0, 0), (.035, .02), (-.02, .03))):      # los vasos no están siempre en el mismo sitio
    for j, o in enumerate(de('vaso')):
        if i == 0: o['l0'] = list(o.location); clave(o, 'location', 1, o.location)
        s_ = (1, -1, .6)[j // 2 % 3]; dd = V(-.055, .025, 0) if i == 2 and j // 2 % 3 == 1 else V(dx * s_, dy * s_, 0); clave(o, 'location', fr('K', NOCHES[i][0]), V(*o['l0']) + dd)      # la tercera noche, el vaso de la madre lejos de su cuchara
for o in de('vaso'): clave(o, 'location', fr('T', 0), V(*o['l0']))
plano_a('K', 0, 6.39, lambda t: 6.6 + .0001 * t); plano_a('K', 6.4, 10, lambda t: 4.75 - (t - 6.4) * 1.02)
for n in range(fr('K', 0), fr('K', 6.4)): clave(grupo, 'location', n, (0, 0, 0))
camara('K', [(0, (.03, -.075, 1.655)), (10, (.02, .035, 1.60))], [(0, (.03, -.055, Z)), (10, (.02, .055, Z))], 17.5, f=8, vaiven=0)
# T: el teléfono delante y ella detrás, en el pasillo a oscuras
T_CAB = [(0, (5, -6, 2)), (3.6, (6, -6, 2)), (4.6, (13, -2, 3)), (5.6, (15, 0, 3)), (7, (15, 0, 3))]
MA.corta()
for n in range(fr('T', 0), fr('T', 7) + 1):
    t = (n - fr('T', 0)) / FPS; cierra(MD, n, suelta=1, puno=0); cierra(MI, n, puno=0)
    MA.cuadro(n, t, (PX + .10, Y1 + .72), -30, 0, 8 + 3 * sm((t - 3.8) / 1.4), tuple(curva(T_CAB, t)), {}, {'R': junta(-1), 'L': junta(1)}, tope={'R': 75, 'L': 75})
camara('T', [(0, (.80, .86, 1.47)), (7, (.84, .94, 1.465))], [(0, (1.23, 2.12, 1.42)), (7, (1.27, 2.12, 1.43))], 38, [(0, (.96, 1.92, 1.42)), (2.3, (.96, 1.92, 1.42)), (3.5, (1.62, 2.66, 1.5)), (7, (1.62, 2.66, 1.5))], f=1.6)
lt = [light('t_pasillo', 'AREA', (PX - .42, Y1 + .25, 2.15), 0, (1, .66, .40), size=.35), light('t_luna', 'AREA', (-.3, .3, 2.1), 0, (.42, .56, 1), size=.8)]; aim(lt[1], V(1.2, 2.1, 1.4)); aim(lt[0], V(PX + .1, Y1 + .75, 1.35))
for l, e in zip(lt, (7, 6)):
    for k, v in (('A', 0), ('T', e), ('V', 0)): l.data.energy = v; l.data.keyframe_insert('energy', frame=fr(k, 0))
    for fc in _curvas(l.data): [setattr(q, 'interpolation', 'CONSTANT') for q in fc.keyframe_points]
# V: el mismo buzón, vacío
abre_buzon('V', 4)
camara('V', [(0, (BX + .22, -.86, 1.42)), (1.3, (BX + .20, -.82, 1.41)), (4, (BX + .09, -.66, 1.31))], [(0, (BX + .02, -.15, 1.21)), (1.3, (BX + .02, -.15, 1.20)), (4, (BX + .005, -.05, 1.175))], 42, [(0, (BX + .1, -.21, 1.17)), (1.8, (BX + .1, -.21, 1.17)), (3.4, (BX, -.08, 1.15))], f=3.4)
def espera_visibles():
    for d, os_ in CRUZ.items(): visible(os_, 'BDEG' + ('AC' if d <= 4 else '') + ('T' if d <= 8 else ''))
    visible(lt, 'T'); tramo(C1, 'K', *NOCHES[0]); tramo(C2, 'K', *NOCHES[1]); tramo([P2], 'K', *NOCHES[1]); tramo([P3], 'K', *NOCHES[2])
    for o in de('p_mikel_s', 'p_madre_s'): o.hide_render = False; o.keyframe_insert('hide_render', frame=fr('K', 6.4))
    for o in de('pan'): o.hide_render = True; o.keyframe_insert('hide_render', frame=fr('K', 3.2))
