# Decorado de la cocina de la intro nueva: materiales de imagen, muebles, mesa con el hule caído, sillas de enea, sopa de fideos.
# No mueve nada de lo que se toca (mesa, platos, teléfono, puerta): los agarres de la película anterior siguen valiendo.
def _pix(n, color=True):
    im = bpy.data.images.load(os.path.join(TEX2, n + '.png'), check_existing=True); im.colorspace_settings.name = 'sRGB' if color else 'Non-Color'; return im
def _img_mat(nombre, tex, vec, caja, relieve, capa, metros=1.):
    m = bpy.data.materials.new(nombre); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; mp = N.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (1 / metros,) * 3
    L.new(N.new('ShaderNodeNewGeometry').outputs['Position'] if vec == 'mundo' else N.new('ShaderNodeTexCoord').outputs['UV'], mp.inputs[0])
    def t(suf, col):
        if not os.path.exists(os.path.join(TEX2, tex + suf + '.png')): return None
        n = N.new('ShaderNodeTexImage'); n.image = _pix(tex + suf, col); L.new(mp.outputs[0], n.inputs[0])
        if caja: n.projection = 'BOX'; n.projection_blend = .05
        return n
    L.new(t('', True).outputs[0], b.inputs['Base Color']); r_ = t('_r', False); h_ = t('_h', False)
    if r_: L.new(r_.outputs[0], b.inputs['Roughness'])
    if h_: bn = N.new('ShaderNodeBump'); bn.inputs['Strength'].default_value = .8; bn.inputs['Distance'].default_value = relieve; L.new(h_.outputs[0], bn.inputs['Height']); L.new(bn.outputs[0], b.inputs['Normal'])
    b.inputs['Coat Weight'].default_value = capa; b.inputs['Coat Roughness'].default_value = .18; return m
def imagen_caja(nombre, tex, metros, relieve=.003, capa=0.): return _img_mat(nombre, tex, 'mundo', True, relieve, capa, metros)
def imagen_uv(nombre, tex, relieve=.003, capa=0., metros=1.): return _img_mat(nombre, tex, 'uv', False, relieve, capa, metros)
def de_pie(m):      # la veta, en vertical
    n = next(x for x in m.node_tree.nodes if x.type == 'MAPPING'); n.inputs['Rotation'].default_value = (0, radians(90), 0); return m
def cristal(nombre, ior=1.45, tinte=(.96, .98, .97), fino=False):      # la luz lo cruza sin dejar sombra negra
    m = bpy.data.materials.new(nombre); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; N.clear(); o = N.new('ShaderNodeOutputMaterial'); mx = N.new('ShaderNodeMixShader'); tr = N.new('ShaderNodeBsdfTransparent'); tr.inputs[0].default_value = (*tinte, 1); lp = N.new('ShaderNodeLightPath')
    if fino:      # solo refleja la cara de fuera: por dentro daba reflexión total y salía negro
        g = N.new('ShaderNodeBsdfGlossy'); g.inputs['Roughness'].default_value = .02; fr_ = N.new('ShaderNodeFresnel'); fr_.inputs[0].default_value = 1.45; ge = N.new('ShaderNodeNewGeometry'); cara_ = math(N, L, 'MULTIPLY', math(N, L, 'SUBTRACT', 1, ge.outputs['Backfacing']), math(N, L, 'SUBTRACT', 1, lp.outputs['Is Shadow Ray'])); L.new(math(N, L, 'MULTIPLY', fr_.outputs[0], cara_), mx.inputs[0]); L.new(tr.outputs[0], mx.inputs[1]); L.new(g.outputs[0], mx.inputs[2])
    else:
        g = N.new('ShaderNodeBsdfGlass'); g.inputs['Color'].default_value = (*tinte, 1); g.inputs['Roughness'].default_value = .0; g.inputs['IOR'].default_value = ior; L.new(math(N, L, 'MAXIMUM', lp.outputs['Is Shadow Ray'], lp.outputs['Is Diffuse Ray']), mx.inputs[0]); L.new(g.outputs[0], mx.inputs[1]); L.new(tr.outputs[0], mx.inputs[2])
    L.new(mx.outputs[0], o.inputs[0]); return m
def torno_cerrado(nombre, perfil, mat, loc, seg=56, parent=None):      # perfil que da la vuelta entera, para el vidrio
    bm = bmesh.new(); an = [[bm.verts.new((r_ * cos(2 * pi * i / seg), r_ * sin(2 * pi * i / seg), z)) for i in range(seg)] for r_, z in perfil]; n = len(an)
    for k in range(n - 1):
        for i in range(seg): bm.faces.new((an[k][i], an[k][(i + 1) % seg], an[k + 1][(i + 1) % seg], an[k + 1][i])).smooth = True
    bm.faces.new(an[0][::-1]); bm.faces.new(an[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); o = from_bm(nombre, bm); place(o, loc, parent=parent); o.data.materials.append(mat); return o
def meshy(nombre, archivo, loc, rz=0., alto=None, ancho=None, rug=None, px=2048):      # modelo de Meshy apoyado en loc; alto en metros
    antes = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=os.path.join(MZ, archivo + '.glb')); nu = [o for o in bpy.data.objects if o not in antes]; bpy.context.view_layer.update(); ma = [o for o in nu if o.type == 'MESH']
    c = [o.matrix_world @ v.co for o in ma for v in o.data.vertices]; lo = V(*[min(p[i] for p in c) for i in range(3)]); hi = V(*[max(p[i] for p in c) for i in range(3)]); s_ = alto / (hi.z - lo.z) if alto else ancho / (hi.x - lo.x)
    for o in ma:
        o.data.transform(Matrix.Scale(s_, 4) @ Matrix.Translation(-V((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z)) @ o.matrix_world); o.parent = None; o.matrix_world = Matrix.Translation(V(*loc)) @ Matrix.Rotation(rz, 4, 'Z'); o.name = nombre
        for cc in list(o.users_collection): cc.objects.unlink(o)
        CUR[0].objects.link(o)
        for mt_ in o.data.materials:
            b = next((x for x in mt_.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'), None)
            if rug is not None and b: [mt_.node_tree.links.remove(l) for l in list(b.inputs['Roughness'].links)]; b.inputs['Roughness'].default_value = rug
    [bpy.data.objects.remove(o, do_unlink=True) for o in nu if o.type != 'MESH']; print('MESHY', nombre, [round(x * s_, 3) for x in hi - lo]); return ma[0]

# ---- mesa con hule que cae y hace ondas en el borde
def mesa_puesta():
    box('mesa', (1.7, 1.0, .035), (0, 0, .7325), pino, bevel=.008); [box('faldon', sz, lc, pino, bevel=.003) for sz, lc in (((1.5, .02, .09), (0, .42, .67)), ((1.5, .02, .09), (0, -.42, .67)), ((.02, .84, .09), (.76, 0, .67)), ((.02, .84, .09), (-.76, 0, .67)))]
    for sx in (-1, 1):
        for sy in (-1, 1): cyl('pata', .034, .69, (sx * .77, sy * .43, .345), pino, r2=.026, rot=(pi, 0, 0), seg=24)
    HX, HY, RC_ = .862, .512, .035; per = []; paso = .0125
    for (cx, cy, a0) in ((HX - RC_, HY - RC_, 0), (-HX + RC_, HY - RC_, pi / 2), (-HX + RC_, -HY + RC_, pi), (HX - RC_, -HY + RC_, 1.5 * pi)):
        for k in range(9): a_ = a0 + pi / 2 * k / 8; per.append((V(cx + RC_ * cos(a_), cy + RC_ * mt.sin(a_), 0), V(cos(a_), mt.sin(a_), 0)))
    fino = []
    for (p, n), (q, m_) in zip(per, per[1:] + per[:1]):
        k = max(1, int((q - p).length / paso)); fino += [(p.lerp(q, i / k), n.lerp(m_, i / k).normalized()) for i in range(k)]
    lar = [0.]
    for (p, _), (q, _) in zip(fino, fino[1:]): lar.append(lar[-1] + (q - p).length)
    onda = lambda s_, d: (.5 + .5 * mt.sin(s_ * 21 + 1.3 * mt.sin(s_ * 5.1))) * .016 * min(1, d / .10) + .004 * mt.sin(s_ * 47) * min(1, d / .14)
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new('UV'); caida = [(0, 0), (.004, .0007), (.0075, .003), (.0095, .007), (.0105, .015), (.012, .035), (.0125, .06), (.0125, .09), (.012, .12), (.011, .150)]; filas = []
    for (e, z) in caida: filas.append([(bm.verts.new(p + n * (e + onda(s_, z)) + V(0, 0, .756 - z)), (p.x + n.x * (e + z), p.y + n.y * (e + z))) for (p, n), s_ in zip(fino, lar)])
    M_ = len(fino); cara = bm.faces.new([v for v, _ in filas[0]]); cara.smooth = True
    for l, (_, u) in zip(cara.loops, filas[0]): l[uvl].uv = u
    for a_, b_ in zip(filas, filas[1:]):
        for i in range(M_):
            j = (i + 1) % M_; f = bm.faces.new((b_[i][0], b_[j][0], a_[j][0], a_[i][0])); f.smooth = True
            for l, u in zip(f.loops, (b_[i][1], b_[j][1], a_[j][1], a_[i][1])): l[uvl].uv = u
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); o = from_bm('hule', bm); o.data.materials.append(hule); return o

# ---- silla de cocina torneada con asiento de enea (asiento a 45 cm)
_SILLA = []
def silla(xy, rz):
    e = empty('silla', (xy[0], xy[1], 0), (0, 0, rz)); m = pino
    if not _SILLA:
        def mat_enea(): x = imagen_uv('i_enea', 'enea', relieve=.003); x.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .7; return x
        _SILLA.append(mat_enea())
    def palo(p, q, r_, r1=None): return rod('silla_p', p, q, r_, m, parent=e, r2=r1, seg=20)
    for sx in (-1, 1):       # el respaldo queda en +Y
        palo((sx * .185, -.18, 0), (sx * .185, -.18, .455), .014, .019); ell('silla_p', (.020, .020, .012), (sx * .185, -.18, .458), m, seg=16, parent=e); palo((sx * .165, .185, 0), (sx * .170, .165, .46), .014, .018); palo((sx * .170, .165, .46), (sx * .178, .215, .90), .018, .013); ell('silla_p', (.015, .015, .022), (sx * .178, .216, .912), m, seg=16, parent=e)
        for z in (.16, .29): palo((sx * .183, -.17, z), (sx * .169, .165, z), .0095)
    for z in (.20, .32): palo((-.18, -.18, z), (.18, -.18, z), .0095)
    palo((-.167, .17, .24), (.167, .17, .24), .0095)
    for z, w in ((.60, .028), (.71, .030), (.83, .036)):      # travesaños curvados
        bm = bmesh.new(); f_ = []
        for i in range(17):
            u = i / 16 * 2 - 1; y = .165 + (z - .46) * .113 + .016 * (1 - u * u); h = w * (1 + .25 * (1 - u * u)); f_.append([bm.verts.new((u * .170, y + dy, z + dz * h)) for dy, dz in ((-.006, -1), (.006, -1), (.006, 1), (-.006, 1))])
        for a_, b_ in zip(f_, f_[1:]): [bm.faces.new((a_[k], a_[(k + 1) % 4], b_[(k + 1) % 4], b_[k])) for k in range(4)]
        bm.faces.new(f_[0]); bm.faces.new(f_[-1][::-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); o = from_bm('silla_t', bm); place(o, (0, 0, 0), parent=e); finish(o, m, bevel=.003)
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new('UV'); n = 20; g = {}
    for lado in (1, -1):
        for i in range(n + 1):
            for j in range(n + 1): u, v = i / n * 2 - 1, j / n * 2 - 1; bo = (1 - max(abs(u), abs(v)) ** 6) ** .5; g[lado, i, j] = bm.verts.new((u * (.198 - .013 * (v + 1) / 2), v * .187 - .004, .447 + lado * .016 * bo - (.010 * (1 - u * u) * (1 - v * v) if lado == 1 else 0)))
        for i in range(n):
            for j in range(n):
                ij = ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)); f = bm.faces.new([g[lado, a_, b_] for a_, b_ in (ij if lado == 1 else ij[::-1])]); f.smooth = True
                for l, (a_, b_) in zip(f.loops, ij if lado == 1 else ij[::-1]): l[uvl].uv = (a_ / n, b_ / n)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0004); o = from_bm('silla_a', bm); place(o, (0, 0, 0), parent=e); o.data.materials.append(_SILLA[0]); return e

# ---- sopa de fideos
def fideos(n, x, y):
    rn = random.Random(n); caldo = MATS.get('i_caldo')
    if not caldo:
        caldo = material('i_caldo', (.36, .17, .04), .06, grime=.12, gscale=50, ao=False, coat=.6); b = caldo.node_tree.nodes['Principled BSDF']; b.inputs['Subsurface Weight'].default_value = .25; b.inputs['Subsurface Radius'].default_value = (.01, .004, .001); MATS['i_caldo'] = caldo
        MATS['i_fideo'] = material('i_fideo', (.72, .50, .20), .28, grime=.05, ao=False, coat=.4); MATS['i_grasa'] = material('i_grasa', (.62, .27, .05), .03, grime=0, ao=False, coat=1.); MATS['i_perejil'] = material('i_perejil', (.05, .14, .025), .6, grime=.1, ao=False); MATS['i_zana'] = material('i_zana', (.72, .22, .03), .35, grime=.1, ao=False, coat=.3)
    P = [torno(n, [(.001, .0), (.0835, .017), (.0848, .0186), (.0835, .0184), (.001, .0181)], caldo, (x, y, Z))]; z = Z + .0182
    def dentro(k=.076): a_, r_ = rn.uniform(0, 2 * pi), k * mt.sqrt(rn.random()); return x + r_ * cos(a_), y + r_ * mt.sin(a_)
    cu = bpy.data.curves.new(n, 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = .00095; cu.bevel_resolution = 2
    for i in range(95):
        px, py = dentro(.066); a_ = rn.uniform(0, 6.28); cv = rn.uniform(-90, 90); ph = rn.uniform(0, 6); s_ = cu.splines.new('POLY'); s_.points.add(9); hz = rn.uniform(-.0008, .0006)
        for k in range(10): s_.points[k].co = (px, py, z + hz + .0009 * mt.sin(k * .5 + ph), 1); a_ += cv * .0022; px += .0022 * cos(a_); py += .0022 * mt.sin(a_)
    cu.materials.append(MATS['i_fideo']); P.append(link(bpy.data.objects.new(n, cu)))
    for i in range(16): px, py = dentro(); r_ = rn.uniform(.0012, .0045); P.append(ell(n, (r_, r_ * rn.uniform(.8, 1), .0004), (px, py, z + .0001), MATS['i_grasa'], seg=20))
    for i in range(7): px, py = dentro(.06); P.append(cyl(n, .0062, .004, (px, py, z - .0004), MATS['i_zana'], rot=(rn.uniform(-.2, .2), rn.uniform(-.2, .2), 0), seg=22, bevel=.0008))
    for i in range(26): px, py = dentro(); P.append(ell(n, (.0011, .0006, .0003), (px, py, z + .0006), MATS['i_perejil'], rot=(0, 0, rn.uniform(0, 6)), seg=8))
    return P
def servilleta(x, y):      # doblada en cuatro, con los cantos redondos
    h = hoja('servilleta', .12, .12, pbr('i_servi', 'rough_linen', scale=5, tint=(.95, .93, .86), val=1.2), 24, 24, .0006); h.location = (x, y, Z + .008); h.rotation_euler = (0, 0, .1); m = h.modifiers.new('g', 'SOLIDIFY'); m.thickness = .0065; m.offset = -1; b = h.modifiers.new('b', 'BEVEL'); b.width = .0028; b.segments = 3; return h

# ---- visillos con pliegues
def visillos():
    m = bpy.data.materials.new('i_visillo'); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; t = N.new('ShaderNodeTexImage'); t.image = _pix('visillo'); L.new(t.outputs[0], b.inputs['Base Color']); L.new(t.outputs[1], b.inputs['Alpha']); b.inputs['Roughness'].default_value = .85; b.inputs['Transmission Weight'].default_value = 0
    for d in (-1, 1):
        bm = bmesh.new(); uvl = bm.loops.layers.uv.new('UV'); nx, nz_ = 150, 24; g = {}
        for j in range(nz_ + 1):
            v = j / nz_; ab = .72 + .10 * mt.sin(pi * min(1, v * 1.15)) + .10 * v
            for i in range(nx + 1): u = i / nx; g[i, j] = bm.verts.new((d * (.635 - .50 * ab * u), .024 * mt.sin(u * 62 + .8 * mt.sin(v * 3 + d)) * (.55 + .5 * v) + .006 * mt.sin(u * 17 + v * 5), .615 - 1.20 * v))
        for j in range(nz_):
            for i in range(nx):
                f = bm.faces.new((g[i, j], g[i + 1, j], g[i + 1, j + 1], g[i, j + 1])); f.smooth = True
                for l, (a_, c_) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))): l[uvl].uv = (1.7 * a_ / nx, 1 - c_ / nz_)
        o = from_bm('cortina', bm); place(o, (VX, Y1 - .085, VZ)); o.data.materials.append(m)

# ---- muebles y cacharros de la pared del fondo
def muebles():
    cel = material('i_celeste', (.30, .52, .60), .32, grime=.22, ao=False, coat=.35, bump=.05, bscale=300); cre = material('i_crema', (.74, .68, .54), .38, grime=.18, ao=False, coat=.25); marmol = pbr('i_encimera', 'terrazzo_tiles', scale=2.6, val=.95, rough_add=-.2)
    # tramo bajo la ventana: fregadero y encimera
    x0, x1 = X0 + .02, -.525; box('mueble', (x1 - x0, .52, .76), ((x0 + x1) / 2, Y1 - .27, .47), cre, bevel=.003); box('rodapie', (x1 - x0, .46, .09), ((x0 + x1) / 2, Y1 - .25, .045), oscuro); en = box('encimera', (x1 - x0 + .02, .57, .035), ((x0 + x1) / 2, Y1 - .285, .8675), marmol, bevel=.006)
    pil = box('h_pila', (.46, .34, .30), (VX - .05, Y1 - .29, .90)); cut(en, pil); cut(bpy.data.objects['mueble'], pil); loz = material('i_pila', (.80, .79, .74), .15, grime=.12, ao=False, coat=.5)
    for sz, lc in (((.47, .012, .17), (VX - .05, Y1 - .125, .80)), ((.47, .012, .17), (VX - .05, Y1 - .455, .80)), ((.012, .34, .17), (VX - .277, Y1 - .29, .80)), ((.012, .34, .17), (VX + .177, Y1 - .29, .80)), ((.47, .34, .012), (VX - .05, Y1 - .29, .718))): box('pila', sz, lc, loz, bevel=.003)
    gx, gy = VX - .05, Y1 - .075; cable('grifo', [(gx, gy, .885), (gx, gy, 1.02), (gx, gy - .05, 1.085), (gx, gy - .13, 1.07), (gx, gy - .15, 1.02)], .009, acero); [(rod('grifo', (gx + d * .07, gy, .885), (gx + d * .07, gy, .925), .010, acero), torus('grifo', .017, .0045, (gx + d * .07, gy, .933), loza, seg=20)) for d in (-1, 1)]; rod('grifo', (gx - .07, gy, .905), (gx + .07, gy, .905), .008, acero)
    n = 4; w = (x1 - x0) / n
    for i in range(n):
        cx = x0 + w * (i + .5); box('puertecilla', (w - .008, .018, .53), (cx, Y1 - .538, .365), cel, bevel=.005); box('cajon', (w - .008, .018, .19), (cx, Y1 - .538, .735), cel, bevel=.005)
        for z, lar in ((.735, .05), (.56, .05)): xx = cx if z > .7 else cx + (w / 2 - .06) * (1 if i % 2 == 0 else -1); rod('tirador', (xx - lar, Y1 - .566, z), (xx + lar, Y1 - .566, z), .0055, acero); [rod('tirador', (xx + q * lar * .8, Y1 - .547, z), (xx + q * lar * .8, Y1 - .566, z), .004, acero) for q in (-1, 1)]
    meshy('cocina', 'cocina_gas', (-.210, Y1 - .355, 0), 0, alto=1.18); meshy('bombona', 'bombona', (.302, Y1 - .215, 0), .4, alto=.58)      # separada de la pared para no meterse en el marco ni en el listel
    PARR = .802; meshy('olla', 'olla', (-.345, Y1 - .265, PARR), .3, alto=.19); meshy('cafetera', 'cafetera', (-.065, Y1 - .465, PARR), 2.4, alto=.17)      # altura medida de las parrillas: antes flotaban 8 cm (fran, 01-01-2027)
    # estante con botes, colgador con cucharones, paño y ristra de ajos
    box('estante', (.62, .16, .022), (-.19, Y1 - .085, 1.62), pino, bevel=.004); [box('escuadra', (.018, .13, .12), (-.19 + d * .24, Y1 - .07, 1.55), pino, bevel=.004) for d in (-1, 1)]
    for i, (c, h) in enumerate((((.62, .56, .42), .13), ((.62, .56, .42), .12), ((.62, .56, .42), .105), ((.62, .56, .42), .092))):
        r_ = .040 - i * .003; m = MATS.get('i_bote') or material('i_bote', c, .22, grime=.12, ao=False, coat=.5); MATS['i_bote'] = m; bx = -.42 + i * .105; torno_cerrado('bote', [(.0005, 0), (r_ * .92, 0), (r_, .008), (r_, h * .82), (r_ * .93, h * .86), (r_ * .5, h * .9), (.0005, h * .9)], m, (bx, Y1 - .085, 1.631)); torno_cerrado('bote', [(.0005, h * .86), (r_ * .97, h * .86), (r_ * .97, h * .92), (r_ * .6, h * .97), (.010, h), (.012, h + .014), (.0005, h + .018)], pino, (bx, Y1 - .085, 1.631)); torus('bote', r_ + .0002, .0016, (bx, Y1 - .085, 1.631 + h * .62), filo, seg=48)
    antes = set(bpy.data.objects); import_model('tea_set_01', (X0 + 1.42, Y1 - .30, .885), .3); bpy.context.view_layer.update()
    for o in [o for o in bpy.data.objects if o not in antes and o.type == 'MESH']:      # fuera la taza y el plato que se metían en la olla y en la cocina, y los platos que quedaban en el aire sobre la pila; el azucarero y la tetera, a sitio firme
        if any(k in o.name for k in ('cup_small_02', 'saucer_circular_03', 'plate_large')): bpy.data.objects.remove(o, do_unlink=True)
        else: o.matrix_world = Matrix.Translation((.06, 0, -.003) if 'sugar' in o.name else (-.52, .20, 0) if 'teapot' in o.name else (0, 0, -.003 if 'cup' in o.name else 0)) @ o.matrix_world
    rod('colgador', (-.50, Y1 - .035, 1.42), (.03, Y1 - .035, 1.42), .006, acero)
    for i, (xx, r_, tipo) in enumerate(((-.44, .040, 'c'), (-.33, .046, 'e'), (-.22, .030, 't'), (-.12, .036, 'c'))):
        rod('utensilio', (xx, Y1 - .038, 1.412), (xx, Y1 - .042, 1.27), .0035, acero); torus('utensilio', .009, .002, (xx, Y1 - .036, 1.418), acero, rot=(radians(90), 0, 0), seg=16)
        if tipo == 'c': o = ell('utensilio', (r_, r_, r_ * .75), (xx, Y1 - .055, 1.245), acero, seg=28); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z > .2 * r_], context='VERTS'); bm.to_mesh(o.data); bm.free(); q = o.modifiers.new('g', 'SOLIDIFY'); q.thickness = .0015
        else: cyl('utensilio', r_, .003, (xx, Y1 - .042, 1.235), acero, rot=(radians(90), 0, 0), seg=36, sy=1 if tipo == 'e' else 1.4, bevel=.001)
    bm = bmesh.new(); g = {}; nx, nz_ = 40, 30
    for i in range(nx + 1):
        for j in range(nz_ + 1): u, v = i / nx - .5, j / nz_; ap = .25 + .75 * min(1, v * 1.6); g[i, j] = bm.verts.new((u * .24 * ap, -.018 - .016 * mt.sin(u * 26 + v) * (1 - .4 * v) - .010 * (1 - ap), -.40 * v - .02 * abs(u) * (1 - v)))
    for i in range(nx):
        for j in range(nz_): bm.faces.new((g[i, j], g[i, j + 1], g[i + 1, j + 1], g[i + 1, j])).smooth = True
    uvl = bm.loops.layers.uv.new('UV')
    for f in bm.faces:
        for l in f.loops: l[uvl].uv = (l.vert.co.x * 1.6 + .5, l.vert.co.z * 1.2)
    pa = from_bm('pano', bm); place(pa, (.22, Y1 - .036, 1.40)); pa.data.materials.append(hule_tela()); q = pa.modifiers.new('g', 'SOLIDIFY'); q.thickness = .002; ell('gancho', (.008, .03, .008), (.22, Y1 - .03, 1.402), acero, seg=14)
    ajo = material('i_ajo', (.72, .66, .56), .5, grime=.25, ao=False, bump=.2, bscale=60); rn = random.Random(5)
    for k in range(9): z = 1.91 - k * .034; cabeza(ajo, (.385 + (.017 if k % 2 else -.017), Y1 - .034, z), (rn.uniform(-.3, .3), (.9 if k % 2 else -.9) + rn.uniform(-.2, .2), rn.uniform(0, 6)))
    rod('ajo_c', (.385, Y1 - .014, 1.95), (.385, Y1 - .024, 1.63), .007, pbr('i_soga', 'rough_linen', scale=6, tint=(.8, .65, .4)))
    # nevera y alacena en la pared de la izquierda, enchufe y llave de la luz
    meshy('nevera', 'nevera', (X0 + .34, Y1 - .95, 0), pi / 2, alto=.98); meshy('alacena', 'alacena', (X0 + .25, -.55, 0), pi / 2, alto=1.92)
    for zz, bot in ((1.18, True), (.32, False)):
        cyl('llave_luz', .038, .012, (.50, Y1 - .026, zz), loz, rot=(radians(90), 0, 0), bevel=.003, seg=40)
        if bot: box('llave_luz', (.012, .016, .026), (.50, Y1 - .036, zz), oscuro, bevel=.003, rot=(.3, 0, 0))
        else: [cyl('llave_luz', .003, .004, (.50 + d * .0095, Y1 - .0325, .32), negro, rot=(radians(90), 0, 0), seg=12) for d in (-1, 1)]
    cable('tubo', [(.50, Y1 - .012, 1.22), (.50, Y1 - .012, 1.9), (.50, Y1 - .012, 2.58)], .006, pared)
def cabeza(m, loc, rot):      # cabeza de ajo: gajos marcados y tallo
    bm = bmesh.new(); an = []
    for r_, z in ((.004, -.018), (.014, -.017), (.021, -.010), (.0235, .0), (.021, .009), (.013, .017), (.006, .023), (.0035, .034), (.002, .046)): an.append([bm.verts.new((r_ * (1 + .07 * abs(cos(i * pi / 28 * 7))) * cos(2 * pi * i / 56), r_ * (1 + .07 * abs(cos(i * pi / 28 * 7))) * mt.sin(2 * pi * i / 56), z)) for i in range(56)])
    for a_, b_ in zip(an, an[1:]): [setattr(bm.faces.new((a_[i], a_[(i + 1) % 56], b_[(i + 1) % 56], b_[i])), 'smooth', True) for i in range(56)]
    bm.faces.new(an[0][::-1]); bm.faces.new(an[-1]); o = from_bm('ajo', bm); place(o, loc, rot); o.data.materials.append(m)
def hule_tela():
    m = imagen_uv('i_pano', 'hule', relieve=.0006); [m.node_tree.links.remove(l) for l in list(m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].links)]; m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .9; return m

# ---- el buzón del portal: la mano tira de la llavecita de la cerradura y suelta la puerta a medio abrir
def abre_buzon(k, hasta, fuera_=(.12, -.30, .06)):
    H_ = V(cx - .135, -.202, cz); R1 = RFS((-.18, .86, .30), (-.95, -.10, .30)); Cc = {q: V(*mf['centros'][q]) for q in ('tira', 'abre')}; K0_ = V(cx + .01, -.105, cz - .1055); R2 = R_F
    for n in range(fr(k, 0), fr(k, hasta) + 1):
        t = (n - fr(k, 0)) / FPS; g = curva(BU_G, min(t, 1.72)).x; Rz = Matrix.Rotation(radians(g), 3, 'Z'); P = H_ + Rz @ V(.235, -.034, -.03); Rm = Matrix.Rotation(radians(g * .55), 3, 'Z') @ R1
        ent = 1 - sm(t / .62); sale = sm((t - 1.62) / .95); vuelve = sm((t - 2.45) / (hasta - 2.45)) if k == 'F' else 0; p = P + V(.12, -.26, -.16) * ent; p = p.lerp(P + V(.17, -.10, -.22), sale) + V(.02, -.045, 0) * (sm((t - 1.40) / .18) * (1 - sm((t - 1.75) / .6))); p = p.lerp(K0_ + V(*fuera_), vuelve)
        R_ = Rm.to_quaternion().slerp(R2.to_quaternion(), vuelve).to_matrix(); x = max(sm((t - 1.42) / .20), 1 - sm((t - .30) / .28)); pon_mano(mf, n, p, R_, Cc['tira'].lerp(Cc['abre'], x)); cierra(mf, n, abre=x, tira=1 - x)
