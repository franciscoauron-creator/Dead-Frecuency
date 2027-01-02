# Muchas copias de una pieza en una sola malla (de una en una, cada nueva cuesta más que la anterior)
import numpy as np
def repite(nombre, forma, mats, mat=None):      # forma: función(bm) que hace una pieza; mats: matrices 4x4
    bm = bmesh.new(); forma(bm); bm.verts.ensure_lookup_table(); v = np.array([(*x.co, 1) for x in bm.verts]); c = [[q.index for q in f.verts] for f in bm.faces]; bm.free(); n = len(v); T_ = np.concatenate([(v @ np.array(m).T)[:, :3] for m in mats]); me = bpy.data.meshes.new(nombre); me.from_pydata(T_.tolist(), [], [[i + k * n for i in f] for k in range(len(mats)) for f in c]); me.update(); me.shade_smooth(); o = link(bpy.data.objects.new(nombre, me)); (o.data.materials.append(mat) if mat else None); return o
# Piezas del pueblo: fachadas con huecos de verdad, balcones, tejados de teja árabe, farolas, monte y antena, lluvia y pinos.
def enc(c, tex='plastered_wall_02', esc=.45, v=1.): return pbr('e_enc', tex, scale=esc, tint=c, val=v, bump=.8, ao=False)
piedra = pbr('e_piedra', 'worn_concrete_floor', scale=.7, val=.7, tint=(1, .93, .84), ao=False); teja_m = None
def malla_panos(nombre, w, h, huecos, fondo, mat, parent, caja=True):      # pared de cara a -Y con huecos (x0, x1, z0, z1) y sus mochetas
    bm = bmesh.new(); xs = sorted({0, w, *[x for q in huecos for x in q[:2]]}); zs = sorted({0, h, *[z for q in huecos for z in q[2:]]}); q4 = lambda *p: bm.faces.new([bm.verts.new(x) for x in p])
    for x0, x1 in zip(xs, xs[1:]):
        for z0, z1 in zip(zs, zs[1:]):
            c = ((x0 + x1) / 2, (z0 + z1) / 2)
            if not any(q[0] < c[0] < q[1] and q[2] < c[1] < q[3] for q in huecos): q4((x0, 0, z0), (x1, 0, z0), (x1, 0, z1), (x0, 0, z1))
    for x0, x1, z0, z1 in huecos: q4((x0, 0, z0), (x0, 0, z1), (x0, fondo, z1), (x0, fondo, z0)); q4((x1, 0, z0), (x1, fondo, z0), (x1, fondo, z1), (x1, 0, z1)); q4((x0, 0, z1), (x1, 0, z1), (x1, fondo, z1), (x0, fondo, z1)); q4((x0, 0, z0), (x0, fondo, z0), (x1, fondo, z0), (x1, 0, z0))
    if caja: q4((0, 0, 0), (0, 0, h), (0, 4, h), (0, 4, 0)); q4((w, 0, 0), (w, 4, 0), (w, 4, h), (w, 0, h)); q4((0, 4, 0), (0, 4, h), (w, 4, h), (w, 4, 0)); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0005); o = from_bm(nombre, bm); place(o, (0, 0, 0), parent=parent); o.data.materials.append(mat); return o
LUZ_V = {}
def interior(color, fuerza): 
    k = (color, fuerza)
    if k not in LUZ_V: LUZ_V[k] = material('e_luz', (.02, .015, .01), .9, grime=.6, gscale=2.2, ao=False, emit=color, estr=fuerza)
    return LUZ_V[k]
def ventana(e, q, mat, luz=None, persiana=0., visillo=True):
    x0, x1, z0, z1 = q; cx_, cz_, w, h = (x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0; y = .15
    for d in (-1, 1): box('v_marco', (.055, .05, h), (cx_ + d * (w / 2 - .027), y, cz_), mat, bevel=.004, parent=e); box('v_marco', (w, .05, .055), (cx_, y, cz_ + d * (h / 2 - .027)), mat, bevel=.004, parent=e); box('v_hoja', (.035, .035, h), (cx_ + d * .02, y - .008, cz_), mat, bevel=.003, parent=e)
    if h > 1.6: box('v_marco', (w, .04, .30), (cx_, y, z0 + .15), mat, bevel=.004, parent=e)
    box('v_vidrio', (w, .004, h), (cx_, y + .012, cz_), luna_v, parent=e); box('v_int', (w + .3, .02, h + .3), (cx_, y + .55, cz_), interior(*luz) if luz else negro, parent=e); [box('v_int', (.02, .5, h + .2), (cx_ + d * (w / 2 + .1), y + .3, cz_), negro, parent=e) for d in (-1, 1)]; box('v_int', (w + .3, .5, .02), (cx_, y + .3, z1 + .1), negro, parent=e)
    if visillo:
        bm = bmesh.new(); n = 60; f = [[bm.verts.new((x0 + .04 + (w - .08) * i / n, y + .09 + .018 * mt.sin(i * .9 + x0) + .008 * mt.sin(i * .31), z0 + .05 if j == 0 else z1 - .04)) for i in range(n + 1)] for j in (0, 1)]; [setattr(bm.faces.new((f[0][i], f[0][i + 1], f[1][i + 1], f[1][i])), 'smooth', True) for i in range(n)]; o = from_bm('v_visillo', bm); place(o, (0, 0, 0), parent=e)
        if 'e_vis' not in MATS:
            m = bpy.data.materials.new('e_vis'); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; N.clear(); t = N.new('ShaderNodeBsdfTranslucent'); d_ = N.new('ShaderNodeBsdfDiffuse'); t.inputs[0].default_value = d_.inputs[0].default_value = (.66, .60, .48, 1); mx = N.new('ShaderNodeMixShader'); L.new(d_.outputs[0], mx.inputs[1]); L.new(t.outputs[0], mx.inputs[2]); u = N.new('ShaderNodeOutputMaterial'); L.new(mx.outputs[0], u.inputs[0]); MATS['e_vis'] = m
        o.data.materials.append(MATS['e_vis'])
    if persiana > 0:
        bm = bmesh.new(); zf = z1 - h * persiana; ns = max(2, int((z1 - zf) / .045)); f = []
        for i in range(ns * 4 + 1): z = z1 - (z1 - zf) * i / (ns * 4); yy = .085 - .010 * abs(mt.sin(i / 4 * pi)) ** .6; f.append([bm.verts.new((x, yy, z)) for x in (x0 + .015, x1 - .015)])
        [setattr(bm.faces.new((p[0], r_[0], r_[1], p[1])), 'smooth', True) for p, r_ in zip(f, f[1:])]; o = from_bm('v_persiana', bm); place(o, (0, 0, 0), parent=e); o.data.materials.append(PERS)
PERS = pbr('e_pers', 'wood_table_worn', scale=1.1, val=.55, tint=(.75, .85, .62), coord='object')
def alfeizar(e, q): box('v_alf', (q[1] - q[0] + .16, .24, .05), ((q[0] + q[1]) / 2, -.03, q[2] - .025), piedra, bevel=.008, parent=e)
def balcon(e, cx_, z, w, vuelo=.55, macetas=0, semilla=1):
    rn = random.Random(semilla); box('b_losa', (w, vuelo, .09), (cx_, -vuelo / 2, z - .045), piedra, bevel=.012, parent=e); box('b_losa', (w - .08, vuelo - .05, .05), (cx_, -vuelo / 2 + .02, z - .11), piedra, bevel=.01, parent=e); yb = -vuelo + .035; x0, x1 = cx_ - w / 2 + .035, cx_ + w / 2 - .035
    for zz, r_ in ((z + .07, .008), (z + .95, .008), (z + 1.02, .017)): rod('b_h', (x0, yb, zz), (x1, yb, zz), r_, hierro, parent=e, seg=10); [rod('b_h', (x, yb, zz), (x, 0, zz), r_, hierro, parent=e, seg=10) for x in (x0, x1)]
    bm = bmesh.new(); pts = [(x0 + (x1 - x0) * i / round((x1 - x0) / .115), yb) for i in range(round((x1 - x0) / .115) + 1)] + [(x, yb + (0 - yb) * i / 5) for x in (x0, x1) for i in range(1, 5)]
    for i, (x, y) in enumerate(pts):
        bmesh.ops.create_cone(bm, cap_ends=True, segments=8, radius1=.0065, radius2=.0065, depth=.95, matrix=Matrix.Translation((x, y, z + .545)))
        if i % 2 == 0: bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=8, radius=.018, matrix=Matrix.Translation((x, y, z + .52)) @ Matrix.Diagonal((1, 1, 1.7, 1)))
    o = from_bm('b_barr', bm); place(o, (0, 0, 0), parent=e); o.data.materials.append(hierro)
    for d in (-1, 1): rod('b_mens', (cx_ + d * (w / 2 - .18), -.01, z - .42), (cx_ + d * (w / 2 - .18), -vuelo * .75, z - .12), .012, hierro, parent=e)
    for i in range(macetas): maceta(e, x0 + .14 + (x1 - x0 - .28) * (i + rn.uniform(.1, .6)) / macetas, yb + .13, z, rn)
BARRO = material('e_barro', (.36, .13, .055), .75, grime=.5, ao=False); HOJA = material('e_hoja', (.045, .10, .028), .55, grime=.3, ao=False); FLOR = material('e_flor', (.48, .035, .03), .6, grime=.1, ao=False)
def maceta(e, x, y, z, rn):
    s_ = rn.uniform(.85, 1.15); torno('mac', [(.055, 0), (.075, .13), (.085, .13), (.085, .155), (.070, .155), (.066, .13), (.001, .13)], BARRO, (x, y, z), seg=24, parent=e); bm = bmesh.new()
    for i in range(70):
        a_, k = rn.uniform(0, 6.28), rn.random() ** .5; h_ = .15 + rn.uniform(.02, .24) * s_; r_ = k * .14 * s_; c = V(r_ * cos(a_), r_ * mt.sin(a_), h_ - k * .05); R_ = Euler((rn.uniform(-.9, .9), rn.uniform(-.9, .9), a_)).to_matrix(); t_ = rn.uniform(.018, .034); bm.faces.new([bm.verts.new(c + R_ @ V(*p) * t_) for p in ((-1, 0, .1), (-.5, -.8, 0), (.6, -.7, -.05), (1, 0, .08), (.6, .7, -.05), (-.5, .8, 0))])
    o = from_bm('mac_h', bm); place(o, (x, y, z), parent=e); o.data.materials.append(HOJA)
    for i in range(rn.randint(3, 9)): a_ = rn.uniform(0, 6.28); r_ = rn.uniform(.03, .13) * s_; ell('mac_f', (.017, .017, .014), (x + r_ * cos(a_), y + r_ * mt.sin(a_), z + rn.uniform(.27, .40) * s_), FLOR, seg=10, parent=e)
def teja():      # barro distinto en cada teja, con liquen
    global teja_m
    if teja_m: return teja_m
    m = pbr('e_teja', 'worn_plaster_wall', scale=1.2, tint=(1, 1, 1), val=.9, sat=.5, ao=False); N, L = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; at = N.new('ShaderNodeVertexColor'); at.layer_name = 'Col'; mx = N.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1; en = b.inputs['Base Color'].links[0].from_socket; L.new(en, mx.inputs[6]); L.new(at.outputs[0], mx.inputs[7]); L.new(mx.outputs[2], b.inputs['Base Color']); teja_m = m; return m
def tejado(e, w, z, fondo=2.3, cae=.42, vuelo=.38, semilla=1, x0=-.15):      # agua que cae hacia -Y: canales y cobijas, en hiladas solapadas
    rn = random.Random(semilla); P = .19; nc = int((w + .3) / P); lar = mt.hypot(fondo + vuelo, (fondo + vuelo) * cae); nh = int(lar / .33); bm = bmesh.new(); col = bm.loops.layers.color.new('Col'); d_ = V(0, 1, cae).normalized(); nrm = V(0, -cae, 1).normalized(); o0 = V(x0, -vuelo, z - vuelo * cae)
    for i in range(nc):
        for j in range(nh):
            for capa in (0, 1):
                c = rn.choice(((.62, .27, .13), (.55, .22, .11), (.70, .34, .18), (.46, .20, .12), (.58, .33, .20), (.38, .22, .15))); k = rn.uniform(.75, 1.15); c = tuple(q * k for q in c); xx = (i + (.5 if capa else 0)) * P + rn.uniform(-.006, .006); g = rn.uniform(-.02, .02); ani = []
                for q, r_, lev in ((0, .088, .020), (.42, .074, 0)):
                    fila = []
                    for s_ in range(7): a_ = pi * s_ / 6; h_ = r_ * mt.sin(a_) * .75; fila.append(bm.verts.new(o0 + V(xx + r_ * cos(a_) + g * q, 0, 0) + d_ * (j * .33 + q) + nrm * ((h_ + .035 if capa else -h_ + .062) + lev)))
                    ani.append(fila)
                for s_ in range(6):
                    f = bm.faces.new((ani[0][s_], ani[0][s_ + 1], ani[1][s_ + 1], ani[1][s_])); f.smooth = True
                    for l in f.loops: l[col] = (*c, 1)
    o = from_bm('tejado', bm); place(o, (0, 0, 0), parent=e); o.data.materials.append(teja()); m = o.modifiers.new('g', 'SOLIDIFY'); m.thickness = .012
    q = box('t_forro', (w + .3, lar, .04), (x0 + w / 2 + .15, -vuelo + (fondo + vuelo) / 2, z - vuelo * cae + (fondo + vuelo) * cae / 2 - .035), pino, rot=(mt.atan(cae), 0, 0), parent=e); [box('t_can', (.07, .42, .08), (x0 + .2 + i * .55, -.17, z - .17 * cae - .10), madera, rot=(mt.atan(cae), 0, 0), bevel=.006, parent=e) for i in range(int((w + .2) / .55) + 1)]; return o
def farola(e, x, z, encendida=True, energia=55, real=True):
    cable('far', [(x, 0, z), (x, -.25, z + .14), (x, -.62, z + .10)], .016, hierro).parent = e; box('far', (.10, .02, .26), (x, -.01, z), hierro, bevel=.004, parent=e); torno('far', [(.02, .06), (.05, .05), (.15, -.06), (.152, -.075), (.135, -.07), (.03, .03)], hierro, (x, -.62, z + .06), parent=e); torno_cerrado('far_v', [(.0005, -.23), (.055, -.225), (.082, -.20), (.125, -.07), (.123, -.07), (.08, -.198), (.0005, -.226)], luna_v, (x, -.62, z + .06), parent=e)
    ell('far_b', (.035, .035, .055), (x, -.62, z - .04), material('e_bomb', (1, .8, .5), .5, grime=0, ao=False, emit=(1, .55, .22), estr=60 if encendida else 0), seg=16, parent=e)
    if encendida and real: l = light('l_far', 'POINT', (x, -.62, z - .20), energia, (1, .58, .26), size=.07); l.parent = e
def cierra_casa(e, w, h, mat, fondo=2.3, cae=.42):      # la otra agua del tejado, el caballete, los dos hastiales y la pared de atrás: sin esto se veía que el tejado era una lámina (fran, 02-01-2027)
    zc = h + fondo * cae; bm = bmesh.new()
    for x in (.015, w - .015):
        for lado in (0, 1): bm.faces.new([bm.verts.new((x + lado * (.18 if x < 1 else -.18), y, z)) for y, z in ((.02, 0), (2 * fondo, 0), (2 * fondo, h), (fondo, zc - .05), (.02, h - .01))])
    bm.faces.new([bm.verts.new(p) for p in ((0, 2 * fondo, 0), (w, 2 * fondo, 0), (w, 2 * fondo, h), (0, 2 * fondo, h))]); o = from_bm('hastial', bm); place(o, (0, 0, 0), parent=e); o.data.materials.append(mat)
    for t in [x for x in e.children if x.name.split('.')[0] in ('tejado', 't_forro', 't_can')]:
        q = t.copy(); link(q); q.parent = e; q.matrix_parent_inverse = t.matrix_parent_inverse.copy(); bpy.context.view_layer.update(); q.matrix_basis = Matrix.Translation((0, 2 * fondo, 0)) @ Matrix.Diagonal((1, -1, 1, 1)) @ t.matrix_basis
    rn = random.Random(int(w * 100)); bm = bmesh.new(); col = bm.loops.layers.color.new('Col'); n = int((w + .3) / .36); paso = (w + .24) / n
    for i in range(n):
        c = rn.choice(((.62, .27, .13), (.55, .22, .11), (.46, .20, .12), (.58, .33, .20))); k = rn.uniform(.75, 1.1); ani = [[bm.verts.new((-.17 + i * paso + q * paso / .36, fondo + r_ * 1.15 * cos(pi * s_ / 8), zc + .030 + lev + r_ * mt.sin(pi * s_ / 8))) for s_ in range(9)] for q, r_, lev in ((0, .125, .012), (.42, .108, 0))]
        for s_ in range(8):
            f = bm.faces.new((ani[0][s_], ani[0][s_ + 1], ani[1][s_ + 1], ani[1][s_])); f.smooth = True
            for lp in f.loops: lp[col] = (*[q * k for q in c], 1)
    o = from_bm('cumbrera', bm); place(o, (0, 0, 0), parent=e); o.data.materials.append(teja()); m = o.modifiers.new('g', 'SOLIDIFY'); m.thickness = .014
def casa(loc, rz, w, h, mat, huecos, zocalo=None, techo=True, semilla=1, cae=.42):      # huecos: (x0, x1, z0, z1, opciones)
    e = empty('casa', loc, (0, 0, rz)); malla_panos('muro', w, h, [q[:4] for q in huecos], .22, mat, e); rn = random.Random(semilla)
    if zocalo: [box('zoc', (b_ - a_, .025, .75), ((a_ + b_) / 2, -.0125, .375), zocalo, parent=e, bevel=.004) for a_, b_ in zip([0] + [q[1] for q in sorted(huecos) if q[2] < .7], [q[0] for q in sorted(huecos) if q[2] < .7] + [w]) if b_ - a_ > .02]
    if techo: tejado(e, w, h, semilla=semilla, cae=cae); cierra_casa(e, w, h, mat, cae=cae)
    for q in huecos:
        o = q[4] if len(q) > 4 else {}; t = o.get('t', 'v')
        if t == 'v': ventana(e, q[:4], o.get('m', madera), o.get('luz'), o.get('pers', 0)); (alfeizar(e, q) if q[2] > .3 and q[3] - q[2] < 1.7 else None)
        if t == 'p': puerta_calle(e, q[:4], o.get('m', madera_v))
        if t == 'c': cierre(e, q[:4])
        if 'balcon' in o: balcon(e, (q[0] + q[1]) / 2, q[2], q[1] - q[0] + .6, macetas=o['balcon'], semilla=semilla + int(q[0] * 7))
    xx = w - .12; rod('bajante', (xx, -.06, .1), (xx, -.06, h - .15), .04, hierro, parent=e, seg=18); [torus('bajante', .043, .006, (xx, -.06, z_), hierro, parent=e, seg=20) for z_ in (.8, 2.2, 3.6) if z_ < h]; return e
def puerta_calle(e, q, mat):
    x0, x1, z0, z1 = q; cx_, w, h = (x0 + x1) / 2, x1 - x0, z1 - z0; box('pu', (w, .05, h), (cx_, .14, z0 + h / 2), mat, parent=e)
    for d in (-1, 1): [box('pu', (w * .40, .03, hh), (cx_ + d * w * .24, .105, z0 + zz * h), mat, bevel=.012, parent=e) for hh, zz in ((h * .25, .18), (h * .42, .60))]
    box('pu', (w + .02, .12, .06), (cx_, .10, z0 + h * .87), mat, bevel=.006, parent=e); torus('pu_a', .045, .009, (cx_ + .10, .075, z0 + h * .55), laton, rot=(radians(90), 0, 0), parent=e, seg=24); box('pu_e', (w + .1, .34, .10), (cx_, -.02, .05), piedra, bevel=.012, parent=e)
def cierre(e, q):      # cierre metálico de tienda, bajado
    x0, x1, z0, z1 = q; bm = bmesh.new(); n = int((z1 - z0) / .02); f = [[bm.verts.new((x, .12 + .014 * mt.sin(i * 1.05), z0 + (z1 - z0) * i / n)) for x in (x0, x1)] for i in range(n + 1)]; [setattr(bm.faces.new((p[0], p[1], r_[1], r_[0])), 'smooth', True) for p, r_ in zip(f, f[1:])]; o = from_bm('cierre', bm); place(o, (0, 0, 0), parent=e); o.data.materials.append(pbr('e_cierre', 'green_metal_rust', scale=1.1, tint=(.75, .78, .80), sat=.35, val=1.1, metal=.4)); box('cierre', (x1 - x0, .05, .07), ((x0 + x1) / 2, .11, z0 + .035), hierro, bevel=.006, parent=e); [box('cierre', (.03, .04, .03), ((x0 + x1) / 2 + d * .5, .075, z0 + .06), hierro, parent=e) for d in (-1, 1)]
def suelo_mojado(nombre, tex, esc, val, charcos=.5, tinte=(1, 1, 1)):      # el agua se queda en las partes bajas
    m = pbr(nombre, tex, scale=esc, val=val, tint=tinte, ao=False, bump=.6); N, L = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; g = N.new('ShaderNodeNewGeometry'); nz = N.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = .55; nz.inputs['Detail'].default_value = 4; L.new(g.outputs['Position'], nz.inputs[0]); cr = N.new('ShaderNodeMapRange'); L.new(nz.outputs[0], cr.inputs[0]); cr.inputs[1].default_value = charcos; cr.inputs[2].default_value = charcos + .05; ch = cr.outputs[0]
    for ent, valor in (('Roughness', .03),):
        mx = N.new('ShaderNodeMix'); mx.data_type = 'FLOAT'; L.new(ch, mx.inputs[0]); s_ = b.inputs[ent].links[0].from_socket if b.inputs[ent].links else None; (L.new(math(N, L, 'MULTIPLY', s_, .75), mx.inputs[2]) if s_ else None); mx.inputs[3].default_value = valor; L.new(mx.outputs[0], b.inputs[ent])
    for n in N:
        if n.type == 'BUMP': s0 = n.inputs['Strength'].default_value; L.new(math(N, L, 'MULTIPLY', math(N, L, 'SUBTRACT', 1, ch), s0), n.inputs['Strength'])
    mc = N.new('ShaderNodeMix'); mc.data_type = 'RGBA'; mc.blend_type = 'MULTIPLY'; L.new(ch, mc.inputs[0]); L.new(b.inputs['Base Color'].links[0].from_socket, mc.inputs[6]); mc.inputs[7].default_value = (.35, .35, .38, 1); L.new(mc.outputs[2], b.inputs['Base Color']); return m
def antena(loc, alto=46, parpadeo=None, color=(1, .035, .02), brillo=900, bola=.7):      # torre de celosía con vientos y luz roja
    e = empty('antena', loc); m = material('e_ant', (.10, .095, .10), .6, .5, grime=.4, ao=False); b0, b1 = alto * .055, alto * .010; k = lambda z: b0 + (b1 - b0) * z / alto; n = 16; esq = [(-1, -1), (1, -1), (1, 1), (-1, 1)]; bm = bmesh.new()
    def palo(p, q, r_): p, q = V(*p), V(*q); d = q - p; bmesh.ops.create_cone(bm, cap_ends=True, segments=6, radius1=r_, radius2=r_, depth=d.length, matrix=Matrix.Translation((p + q) / 2) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4())
    for i in range(n):
        z0, z1 = alto * i / n, alto * (i + 1) / n
        for a_, b_ in zip(esq, esq[1:] + esq[:1]): palo((a_[0] * k(z0), a_[1] * k(z0), z0), (a_[0] * k(z1), a_[1] * k(z1), z1), alto * .0022); palo((a_[0] * k(z0), a_[1] * k(z0), z0), (b_[0] * k(z1), b_[1] * k(z1), z1), alto * .0013); palo((b_[0] * k(z0), b_[1] * k(z0), z0), (a_[0] * k(z1), a_[1] * k(z1), z1), alto * .0013); palo((a_[0] * k(z1), a_[1] * k(z1), z1), (b_[0] * k(z1), b_[1] * k(z1), z1), alto * .0013)
    palo((0, 0, alto), (0, 0, alto * 1.12), alto * .003); [palo((0, 0, alto * h_), (alto * .5 * cos(a_), alto * .5 * mt.sin(a_), 0), alto * .0006) for h_ in (.62, .97) for a_ in (.6, 2.7, 4.8)]; o = from_bm('ant', bm); place(o, (0, 0, 0), parent=e); o.data.materials.append(m)
    box('ant_caseta', (alto * .28, alto * .16, alto * .085), (alto * .14, alto * .02, alto * .042), material('e_caseta', (.12, .11, .10), .8, grime=.4, ao=False), parent=e); lm = material('e_roja', (0, 0, 0), .5, grime=0, ao=False, emit=color, estr=1); B = ell('ant_luz', (bola, bola, bola), (0, 0, alto * 1.13), lm, seg=16, parent=e); em = lm.node_tree.nodes['Principled BSDF'].inputs['Emission Strength']
    for f, v in parpadeo or [(1, 1)]: em.default_value = v * brillo; em.keyframe_insert('default_value', frame=f)
    return e, lm
def monte(y, ancho, alto, semilla, col, base=0., detalle=1., x0=0, pico=None):      # perfil de monte con copas de árboles
    rn = random.Random(semilla); bm = bmesh.new(); n = 700; fa = [(rn.uniform(.6, 1.4), rn.uniform(0, 6)) for _ in range(6)]; f0, f1, f2 = [], [], []
    for i in range(n + 1):
        u = i / n; x = x0 + (u - .5) * ancho; z = sum(alto * .5 / (k + 1) ** 1.3 * mt.sin(u * (k + 1) * 3.1 * q + p) for k, (q, p) in enumerate(fa)) * .5 + alto * .55
        if pico: z = z * .5 + pico[1] * mt.exp(-((x - pico[0]) / (ancho * .13)) ** 2)
        z += rn.uniform(0, 1) ** 2 * detalle * (3 if i % 2 else .6); f0.append(bm.verts.new((x, y, base - 5))); f1.append(bm.verts.new((x, y + alto * .5, base + max(0, z) * .6))); f2.append(bm.verts.new((x, y + alto, base + max(0, z))))
    for i in range(n): bm.faces.new((f0[i], f0[i + 1], f1[i + 1], f1[i])); bm.faces.new((f1[i], f1[i + 1], f2[i + 1], f2[i]))
    o = from_bm('monte', bm); o.data.materials.append(material('e_monte', col, .95, grime=.5, gscale=.05, ao=False)); return o
def lluvia(centro, tam, n, vel=8.5, dur=200, inclina=.10, largo=.16, semilla=3, r=.00075):      # hilos de agua que caen; al salir por abajo vuelven arriba
    m = bpy.data.materials.new('e_lluvia'); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; N.clear(); u = N.new('ShaderNodeOutputMaterial'); mx = N.new('ShaderNodeMixShader'); mx.inputs[0].default_value = .30; tr = N.new('ShaderNodeBsdfTransparent'); g = N.new('ShaderNodeBsdfGlossy'); g.inputs['Roughness'].default_value = .25; L.new(tr.outputs[0], mx.inputs[1]); L.new(g.outputs[0], mx.inputs[2]); L.new(mx.outputs[0], u.inputs[0]); rn = random.Random(semilla); P = []
    for t in range(3):      # tres mallas iguales en vertical, con el salto fuera de cuadro
        bm = bmesh.new()
        for _ in range(n // 3):
            x, y, z = [rn.uniform(-.5, .5) * q for q in tam]; l_ = largo * rn.uniform(.6, 1.2)
            for zz in (0, tam[2]): v = [bm.verts.new((x + dx + dz * inclina, y + dy, z + zz + dz)) for dz in (0, l_) for dx, dy in ((-r, -r), (r, -r), (0, r))]; [bm.faces.new((v[i], v[(i + 1) % 3], v[3 + (i + 1) % 3], v[3 + i])) for i in range(3)]
        o = from_bm('lluvia', bm); o.data.materials.append(m); o.visible_shadow = False; v_ = vel * (.85 + .15 * t); f = 1; T_ = tam[2] / v_ * FPS; f0 = -T_ * t / 3
        while f0 < dur:
            for q, k in ((f0, 0), (f0 + T_ - .01, 1)): o.location = (centro[0] - inclina * tam[2] * (k - .5), centro[1], centro[2] - tam[2] * k); o.keyframe_insert('location', frame=q)
            f0 += T_
        for fc in _curvas(o): [setattr(k, 'interpolation', 'LINEAR') for k in fc.keyframe_points]
        P.append(o)
    return P
# ---- Mikel andando: se mide lo que avanza el pie apoyado y se mueve el cuerpo a ese paso, para que no patine
def mikel_anda(desde, hacia, dur, fase=0., semilla=1):
    antes = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=r'D:\Juego de cloud\meshy_modelos\mikel_rig\mikel_andar.glb'); nu = [o for o in bpy.data.objects if o not in antes]; ar = next(o for o in nu if o.type == 'ARMATURE'); e = empty('mikel', desde); ac = ar.animation_data.action; f0, f1 = ac.frame_range; print('ANDAR clip', f0, f1); raiz = ar
    while raiz.parent: raiz = raiz.parent
    def mira(f): scene.frame_set(int(f // 1), subframe=f % 1); bpy.context.view_layer.update(); return {k: ar.matrix_world @ ar.pose.bones[k].head for k in ('LeftToeBase', 'RightToeBase', 'Hips', 'LeftFoot', 'RightFoot')}
    n = 48; M_ = [mira(f0 + (f1 - f0) * i / n) for i in range(n + 1)]; dt = (f1 - f0) / n / FPS; der = [(M_[-1]['Hips'] - M_[0]['Hips']).x, (M_[-1]['Hips'] - M_[0]['Hips']).y]; vs = []
    for k in ('LeftToeBase', 'RightToeBase'):
        zm = min(q[k].z for q in M_)
        for a_, b_ in zip(M_, M_[1:]):
            if max(a_[k].z, b_[k].z) < zm + .012: vs.append((b_[k] - a_[k]).to_2d() / dt)
    v = sum(vs, Vector((0, 0))) / len(vs); suelo_ = min(min(q['LeftToeBase'].z, q['RightToeBase'].z) for q in M_); print('ANDAR paso', [round(x, 3) for x in v], 'apoyos', len(vs), 'dispersión', round(max((q - v).length for q in vs), 3), 'deriva', der, 'z', round(suelo_, 3)); s_ = v.length
    d_ = (V(*hacia) - V(*desde)); d_.normalize(); ang = mt.atan2(d_.y, d_.x) - mt.atan2(-v.y, -v.x); raiz.parent = e; e.rotation_euler = (0, 0, ang); T_ = f1 - f0
    for fc in _curvas(ar): fc.modifiers.new('CYCLES'); [(setattr(k, 'co', (k.co.x - f0 + 1 - fase * T_, k.co.y)), setattr(k, 'handle_left', (k.handle_left.x - f0 + 1 - fase * T_, k.handle_left.y)), setattr(k, 'handle_right', (k.handle_right.x - f0 + 1 - fase * T_, k.handle_right.y))) for k in fc.keyframe_points]
    for f in (1, dur): e.location = V(*desde) + d_ * s_ * (f - 1) / FPS; e.keyframe_insert('location', frame=f)
    for fc in _curvas(e): [setattr(k, 'interpolation', 'LINEAR') for k in fc.keyframe_points]
    for o in nu:
        if o.type == 'MESH': 
            for mt_ in o.data.materials:
                for x in mt_.node_tree.nodes:
                    if x.type == 'TEX_IMAGE' and x.image and x.image.size[0] > 2048: x.image.scale(2048, 2048)
    return e, ar, s_
# ---- pinos: una rama con agujas de verdad, repetida
def pinos(sitios, semilla=5):
    rn = random.Random(semilla); cor = pbr('e_cort', 'Cork002', scale=1.2, val=.45, tint=(.8, .7, .6), ao=False); agu = material('e_aguja', (.018, .040, .018), .6, grime=.4, gscale=2, ao=False); ram = []
    for q in range(3):
        bm = bmesh.new()
        def palo(p, d, l, r_): bmesh.ops.create_cone(bm, cap_ends=False, segments=5, radius1=r_, radius2=r_ * .3, depth=l, matrix=Matrix.Translation(p + d * l / 2) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4())
        def pelos(p, d, l, m_):
            for i in range(m_): u = rn.random(); c = p + d * l * u; g = (d * rn.uniform(.4, 1) + V(rn.uniform(-1, 1), rn.uniform(-1, 1), rn.uniform(-.6, .8))).normalized() * rn.uniform(.05, .09); s_ = g.cross(V(rn.random(), rn.random(), rn.random())).normalized() * .0028; bm.faces.new([bm.verts.new(x) for x in (c - s_, c + s_, c + g)]).material_index = 1
        D0 = V(1, 0, -.12).normalized(); palo(V(0, 0, 0), D0, 1., .016); pelos(V(0, 0, 0) + D0 * .15, D0, .85, 260)
        for i in range(16): u = .15 + .8 * i / 16; d_ = V(.75, (1 if i % 2 else -1) * rn.uniform(.6, 1), rn.uniform(-.25, .1)).normalized(); l_ = (1 - u) * .62 + .12; palo(D0 * u, d_, l_, .006); pelos(D0 * u, d_, l_, int(330 * l_))
        o = from_bm('rama', bm); o.data.materials.append(cor); o.data.materials.append(agu); o.location = (0, 0, -50); ram.append(o)
    arb = []
    for q in range(3):      # tres pinos distintos, como colecciones que se repiten
        c = bpy.data.collections.new('pino%d' % q); h = rn.uniform(8.5, 11); tr = cyl('tronco', .15, h, (0, 0, h / 2), cor, r2=.02, seg=14); [x.objects.unlink(tr) for x in list(tr.users_collection)]; c.objects.link(tr); z = 1.3
        while z < h - .1:
            L_ = (1 - z / h) ** .8 * 2.5 + .25; nr = rn.randint(5, 7); a0 = rn.uniform(0, 6)
            for i in range(nr): o = bpy.data.objects.new('r', rn.choice(ram).data); o.location = (0, 0, z + rn.uniform(-.1, .1)); o.rotation_euler = (rn.uniform(-.2, .2), rn.uniform(-.05, .28) - .1 * z / h, a0 + 6.283 * i / nr + rn.uniform(-.2, .2)); o.scale = (L_ * rn.uniform(.8, 1.15),) * 3; c.objects.link(o)
            z += .20 + .22 * (1 - z / h)
        arb.append(c)
    for (x, y, z, s_) in sitios: o = bpy.data.objects.new('pino', None); o.instance_type = 'COLLECTION'; o.instance_collection = rn.choice(arb); o.location = (x, y, z); o.rotation_euler = (rn.uniform(-.03, .03), rn.uniform(-.03, .03), rn.uniform(0, 6)); o.scale = (s_,) * 3; link(o)
