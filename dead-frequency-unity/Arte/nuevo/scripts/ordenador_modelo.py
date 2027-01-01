# El ordenador de la sala de control (noche 8, 1-1-2027): monitor de tubo, torre, teclado, ratón de bola, alfombrilla, altavoces, disquetes y cables.
# Modelado entero aquí, sin Meshy. blender -b --factory-startup -P ordenador_modelo.py -- <salida.fbx> <texturas> [foto.png]
# Medidas en metros. x a la derecha de quien se sienta, y hacia la pared (fondo), z arriba; el origen es el centro del borde de atrás de la silla sobre la mesa.
import bpy, bmesh, sys, math, random
from mathutils import Vector, Matrix, Euler
a = sys.argv[sys.argv.index('--') + 1:]; r = random.Random(5)
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
COL = dict(PC_plastico=(.72,.66,.5), PC_plastico2=(.56,.52,.42), PC_negro=(.03,.03,.035), PC_rejilla=(.05,.05,.05), PC_teclas=(.75,.7,.58), PC_alfombrilla=(.2,.25,.4), PC_etiquetas=(.9,.88,.8), PC_metal=(.6,.6,.6), PC_cable=(.3,.29,.26), PC_led=(.1,.9,.2), PC_led2=(.9,.5,.05), PC_disco=(.06,.07,.1), PC_pantalla=(.02,.02,.02), PC_bola=(.25,.25,.27))
TEX = dict(PC_plastico='pc_plastico', PC_teclas='pc_teclas', PC_alfombrilla='pc_alfombrilla', PC_etiquetas='pc_etiquetas', PC_pantalla='pc_cristal')
mats = {}
def M(n):
    if n in mats: return mats[n]
    m = bpy.data.materials.new(n); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*COL[n], 1); b.inputs['Roughness'].default_value = .12 if n == 'PC_pantalla' else .55
    if n in TEX: i = m.node_tree.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(a[1] + '/' + TEX[n] + '.png'); m.node_tree.links.new(i.outputs[0], b.inputs['Base Color'])
    mats[n] = m; return m
partes = []
def pon(bm, nombre, mat, bisel=0, seg=2, caja=True, suave=True):
    me = bpy.data.meshes.new(nombre); bm.normal_update(); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(nombre, me); sc.collection.objects.link(o); me.materials.append(M(mat)); bpy.context.view_layer.objects.active = o
    if bisel: d = o.modifiers.new('b', 'BEVEL'); d.width = bisel; d.segments = seg; d.limit_method = 'ANGLE'; d.angle_limit = .6; bpy.ops.object.modifier_apply(modifier='b')
    if suave:
        for p in me.polygons: p.use_smooth = True
        me.set_sharp_from_angle(angle=math.radians(38))
    if caja:   # textura por caras, 1 repetición cada 0,7 m
        uv = me.uv_layers.active or me.uv_layers.new(); k = r.random()
        for p in me.polygons:
            n = p.normal; e = max(range(3), key=lambda i: abs(n[i])); u, v = ((1, 2), (0, 2), (0, 1))[e]
            for li in p.loop_indices: c = me.vertices[me.loops[li].vertex_index].co; uv.data[li].uv = (c[u] / .7 + k, c[v] / .7 + k * .37)
    partes.append(o); return o
def caja(n, c, s, mat, bisel=0, giro=(0, 0, 0), seg=2, **kw):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1, matrix=Matrix.Translation(c) @ Euler(giro).to_matrix().to_4x4() @ Matrix.Diagonal((*s, 1))); return pon(bm, n, mat, bisel, seg, **kw)
def cil(n, c, rad, h, mat, eje='z', seg=24, bisel=0, r2=None):
    bm = bmesh.new(); g = {'z': Matrix(), 'y': Matrix.Rotation(math.pi / 2, 4, 'X'), 'x': Matrix.Rotation(math.pi / 2, 4, 'Y')}[eje]; bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=rad, radius2=rad if r2 is None else r2, depth=h, matrix=Matrix.Translation(c) @ g); return pon(bm, n, mat, bisel)
def rect(w, h, q, n=5):   # rectángulo de esquinas redondas, en el plano xz
    p = []
    for cx, cz, a0 in ((w/2-q, h/2-q, 0), (-w/2+q, h/2-q, 90), (-w/2+q, -h/2+q, 180), (w/2-q, -h/2+q, 270)):
        for i in range(n + 1): t = math.radians(a0 + 90 * i / n); p.append((cx + q * math.cos(t), cz + q * math.sin(t)))
    return p
def tubo(n, pts, rad, mat='PC_cable'):
    cu = bpy.data.curves.new(n, 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = rad; cu.bevel_resolution = 2; cu.resolution_u = 8; s = cu.splines.new('BEZIER'); s.bezier_points.add(len(pts) - 1)
    for b, p in zip(s.bezier_points, pts): b.co = p; b.handle_left_type = b.handle_right_type = 'AUTO'
    o = bpy.data.objects.new(n, cu); sc.collection.objects.link(o); bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.convert(target='MESH'); o = bpy.context.view_layer.objects.active; o.select_set(False); o.data.materials.clear(); o.data.materials.append(M(mat)); partes.append(o)

# ---- monitor: la cara de delante, en y = F; el centro de la pantalla, en z = Z
F, Z, W, H = -.02, .305, .452, .392; SW, SH = .356, .267
def loft(n, secs, mat, bocas=(True, True)):
    bm = bmesh.new(); an = []
    for y, w, h, q, dz in secs: an.append([bm.verts.new((x, y, Z + dz + z)) for x, z in rect(w, h, q)])
    for A, B in zip(an, an[1:]):
        for i in range(len(A)): j = (i + 1) % len(A); bm.faces.new((A[i], A[j], B[j], B[i]))
    if bocas[0]: bm.faces.new(an[0][::-1])
    if bocas[1]: bm.faces.new(an[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return pon(bm, n, mat)
DZ = -.016   # el marco es más ancho por abajo, donde van los botones
def frente():
    bm = bmesh.new(); an = []
    for y, w, h, q, dz in ((F+.034, W, H, .016, DZ), (F+.008, W, H, .016, DZ), (F+.001, W-.010, H-.010, .014, DZ), (F, W-.018, H-.018, .012, DZ), (F, SW+.040, SH+.040, .022, 0), (F+.003, SW+.032, SH+.032, .02, 0), (F+.022, SW+.006, SH+.006, .014, 0), (F+.03, SW-.004, SH-.004, .012, 0)): an.append([bm.verts.new((x, y, Z + dz + z)) for x, z in rect(w, h, q)])
    for A, B in zip(an, an[1:]):
        for i in range(len(A)): j = (i + 1) % len(A); bm.faces.new((A[i], B[i], B[j], A[j]))
    bm.normal_update(); pon(bm, 'Frente', 'PC_plastico')
frente()
loft('Cuerpo', ((F+.030, W-.004, H-.004, .014, DZ), (F+.150, W-.004, H-.004, .014, DZ), (F+.155, W-.014, H-.014, .014, DZ), (F+.165, W-.014, H-.014, .014, DZ), (F+.24, W-.06, H-.06, .03, DZ-.004), (F+.36, W-.17, H-.15, .04, DZ-.012), (F+.395, W-.19, H-.17, .04, DZ-.012)), 'PC_plastico')
for i in range(11):   # rejillas de arriba, siguiendo la caída
    y = F + .052 + i * .0085
    for s in (-1, 1): caja('Rejilla', (s * .095, y, Z + DZ + H/2 - .0018), (.15, .0026, .002), 'PC_rejilla', suave=False)
for s in (-1, 1):
    for i in range(10): caja('Rejilla', (s * (W/2 - .0018), F + .056 + i * .009, Z + .03), (.002, .0028, .16), 'PC_rejilla', suave=False)
# cristal curvo con sus UV de 0 a 1
bm = bmesh.new(); N, K = 28, 21; uvl = bm.loops.layers.uv.new('UVMap'); g = [[bm.verts.new(((i/N-.5)*(SW+.002), F + .012 + .019 * ((2*i/N-1)**2 * .55 + (2*j/K-1)**2 * .45), Z + (j/K-.5)*(SH+.002))) for i in range(N+1)] for j in range(K+1)]
for j in range(K):
    for i in range(N):
        f = bm.faces.new((g[j][i], g[j][i+1], g[j+1][i+1], g[j+1][i]))
        for l, (u, v) in zip(f.loops, ((i, j), (i+1, j), (i+1, j+1), (i, j+1))): l[uvl].uv = (u/N, v/K)
pon(bm, 'CA_pc_pantalla', 'PC_pantalla', caja=False)
zb = Z + DZ - H/2 + .0215
for i in range(5): caja('BotonMon', (-.005 + i * .030, F - .003, zb), (.018, .010, .008), 'PC_plastico2', .0018)
cil('BotonOn', (.183, F - .003, zb), .0105, .012, 'PC_plastico2', 'y', 28, .002); cil('CA_pc_led', (.160, F - .001, zb), .0030, .004, 'PC_led', 'y', 14)
caja('Placa', (-.145, F - .0008, zb), (.108, .003, .021), 'PC_negro', .001)
# pie giratorio
cil('Peana', (0, .125, .016), .135, .032, 'PC_plastico', 'z', 48, .008); cil('PeanaCuello', (0, .125, .052), .08, .06, 'PC_plastico2', 'z', 36, 0, .11); cil('PeanaRanura', (0, .125, .0325), .1365, .0022, 'PC_rejilla', 'z', 48)

# ---- torre
TX, TY, TW, TD, TH = .375, .045, .188, .41, .415; fx = TY - .0
caja('Torre', (TX, TY + TD/2, .012 + TH/2), (TW, TD - .03, TH), 'PC_plastico', .004); caja('TorreJunta', (TX, TY + .013, .012 + TH/2), (TW - .006, .008, TH - .006), 'PC_rejilla'); caja('TorreFrente', (TX, TY, .012 + TH/2), (TW, .024, TH), 'PC_plastico', .006, seg=3)
ty = TY - .012
for s in (-1, 1):
    for y in (.07, TD - .03): caja('TorrePata', (TX + s * .07, TY + y, .006), (.026, .05, .012), 'PC_negro', .003)
for i in range(2):   # dos bahías anchas: una tapa y un lector de disco
    z = .012 + TH - .047 - i * .047; caja('Bahia', (TX, ty - .0005, z), (.152, .004, .0425), 'PC_plastico2' if i else 'PC_plastico', .0014)
z = .012 + TH - .094; caja('LectorBandeja', (TX, ty - .003, z + .006), (.138, .003, .014), 'PC_plastico', .001); caja('LectorRanura', (TX, ty - .0045, z - .0005), (.138, .001, .0012), 'PC_rejilla'); caja('LectorBoton', (TX + .058, ty - .004, z - .0125), (.014, .005, .006), 'PC_plastico', .001); cil('LectorLed', (TX - .005, ty - .003, z - .0125), .0018, .003, 'PC_led2', 'y', 10)
for i in range(2):   # dos disqueteras
    z = .012 + TH - .146 - i * .034; caja('Disquetera', (TX, ty - .0005, z), (.104, .004, .029), 'PC_plastico', .0014); caja('DisqRanura', (TX, ty - .003, z + .004), (.094, .002, .0045), 'PC_rejilla'); caja('DisqBoton', (TX + .037, ty - .0045, z - .007), (.013, .006, .006), 'PC_plastico2', .001); cil('DisqLed', (TX - .036, ty - .003, z - .007), .0018, .003, 'PC_led' if i == 0 else 'PC_led2', 'y', 10)
caja('DisqueteMetido', (TX, ty - .010, .012 + TH - .146 + .004), (.088, .018, .0032), 'PC_disco', .0005)
z = .012 + TH - .232; cil('Arranque', (TX - .048, ty - .004, z), .0135, .012, 'PC_plastico2', 'y', 30, .002); cil('ArranqueAro', (TX - .048, ty - .0005, z), .0175, .003, 'PC_rejilla', 'y', 30); cil('Reinicio', (TX - .012, ty - .003, z), .006, .008, 'PC_plastico2', 'y', 18, .001)
for i, m in enumerate(('PC_led', 'PC_led2')): caja('TorreLed', (TX + .030 + i * .02, ty - .001, z), (.009, .004, .0035), m)
for i in range(13): caja('TorreRejilla', (TX, ty - .0005, .035 + i * .0085), (.128, .0025, .0034), 'PC_rejilla', suave=False)
for i in range(9): caja('TorreRejillaL', (TX - TW/2 - .0002, TY + .23 + i * .012, .11), (.0012, .005, .11), 'PC_rejilla', suave=False)

# ---- teclado: caja en cuña, teclas con letras; una suelta y otra torcida
KX, KY = -.045, -.265; ka = math.radians(6); km = Matrix.Translation((KX, KY, .022)) @ Matrix.Rotation(ka, 4, 'X')
bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1, matrix=km @ Matrix.Diagonal((.470, .176, .022, 1))); pon(bm, 'Teclado', 'PC_plastico', .006, 3)
bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1, matrix=km @ Matrix.Translation((0, -.004, .0105)) @ Matrix.Diagonal((.446, .134, .003, 1))); pon(bm, 'TecladoFondo', 'PC_rejilla')
def tecla(i, j, x, w, suelta=None):
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new('UVMap'); h, d, q = .0105, .0235, .0032; y = .0505 - j * .0262 + (.004 if j == 0 else 0); m = km @ Matrix.Translation((x, y - .004, .0125))
    if suelta: m = suelta
    elif r.random() < .07: m = m @ Euler((r.uniform(-.1, .1), r.uniform(-.13, .13), r.uniform(-.09, .09))).to_matrix().to_4x4()
    an = [[bm.verts.new(m @ Vector((px, pz, z))) for px, pz in rect(w - k, d - k, q, 2)] for z, k in ((0, 0), (h * .55, .0025), (h * .92, .0055), (h, .0075))]
    for A, B in zip(an, an[1:]):
        for s in range(len(A)): t = (s + 1) % len(A); bm.faces.new((A[s], A[t], B[t], B[s]))
    top = bm.faces.new(an[-1]); inv = m.inverted()
    for f in bm.faces:
        for l in f.loops:
            c = inv @ l.vert.co; u, v = (c.x / .0235 * .8 + .5, c.y / d * .8 + .5) if f == top else (.9, .1); u = min(.97, max(.03, .5 + (u - .5) if w < .03 else .5 + (c.x + w/2 - .0118) / .0235 * .8)); l[uvl].uv = ((i + u) / 15, 1 - (j + 1 - min(.97, max(.03, v))) / 6)
    pon(bm, 'Tecla', 'PC_teclas', caja=False)
paso = .0295
for j in range(6):
    i = 0
    while i < 15:
        x = -.2065 + i * paso
        if j == 5 and i == 2: tecla(5, 5, x + 4 * paso, paso * 9 - .004); i = 11; continue
        if (j, i) == (3, 13): i += 1; continue
        if (j, i) == (4, 14): i += 1; continue
        if (j, i) == (2, 7): i += 1; continue       # la que falta
        tecla(i, j, x, paso - .004); i += 1
tecla(7, 2, 0, paso - .004, Matrix.Translation((.222, -.335, .0035)) @ Euler((0, 0, .9)).to_matrix().to_4x4())
for i in range(3): bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1, matrix=km @ Matrix.Translation((.15 + i * .02, .079, .0112)) @ Matrix.Diagonal((.007, .003, .001, 1))); pon(bm, 'TecladoLed', 'PC_led' if i == 0 else 'PC_plastico2')
tubo('CableTeclado', [(KX + .16, KY + .08, .018), (.12, -.1, .006), (.215, .02, .006), (.24, .2, .006), (.3, .44, .05)], .0028)

# ---- ratón de bola y alfombrilla
AX, AY, ag = .335, -.25, math.radians(-6); am = Matrix.Translation((AX, AY, 0)) @ Matrix.Rotation(ag, 4, 'Z')
bm = bmesh.new(); uvl = bm.loops.layers.uv.new('UVMap'); v = [(x, y) for x, y in rect(.235, .2, .012)]; A = [bm.verts.new(am @ Vector((x, y, .0008))) for x, y in v]; B = [bm.verts.new(am @ Vector((x, y, .0048 + (.006 * max(0, (x + y * .6) / .14 - .55)**2)))) for x, y in v]
for i in range(len(v)): j = (i + 1) % len(v); bm.faces.new((A[i], A[j], B[j], B[i]))
t = bm.faces.new(B)
for f in bm.faces:
    for l in f.loops: c = am.inverted() @ l.vert.co; l[uvl].uv = (c.x / .235 + .5, c.y / .2 + .5)
pon(bm, 'Alfombrilla', 'PC_alfombrilla', caja=False)
rm = am @ Matrix.Translation((.01, .01, .005)) @ Matrix.Rotation(math.radians(14), 4, 'Z')
def perfil(t): return math.sin(math.pi * min(1, .06 + t * .9)) ** .55    # alto según el largo, más bajo delante
bm = bmesh.new(); L, WW, HH = .108, .062, .034; fil = []
for i in range(13):
    t = i / 12; y = L * (t - .5); w = WW * (1 - .22 * abs(2 * t - 1) ** 3); h = HH * (.55 + .45 * math.sin(math.pi * (.15 + .62 * (1 - t)))) * (1 if 0 < i < 12 else .72)
    fil.append([bm.verts.new(rm @ Vector((w / 2 * math.copysign(abs(math.cos(u)) ** .55, math.cos(u)), y, max(0, h * math.sin(u) ** .6 if 0 < k < 12 else 0)))) for k, u in ((k, math.pi * k / 12) for k in range(13))])
for A, B in zip(fil, fil[1:]):
    for k in range(12): bm.faces.new((A[k], A[k+1], B[k+1], B[k]))
bm.faces.new(fil[0][::-1]); bm.faces.new(fil[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); pon(bm, 'Raton', 'PC_plastico')
for c, s in (((0, .030, .0262), (.0014, .046, .014)), ((0, .006, .030), (.056, .0014, .010))): bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1, matrix=rm @ Matrix.Translation(c) @ Matrix.Diagonal((*s, 1))); pon(bm, 'RatonRanura', 'PC_rejilla')
p = rm @ Vector((0, .054, .012)); tubo('CableRaton', [p, (p.x + .01, p.y + .07, .006), (.30, -.04, .006), (.262, .1, .006), (.27, .3, .006), (.32, .45, .06)], .0022)

# ---- altavoces
for s, x, g in ((-1, -.345, .22), (1, .565, -.2)):
    m = Matrix.Translation((x, .09, 0)) @ Matrix.Rotation(g, 4, 'Z')
    def b(n, c, t, mat, bis=0): bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1, matrix=m @ Matrix.Translation(c) @ Matrix.Diagonal((*t, 1))); pon(bm, n, mat, bis, 3)
    b('Altavoz', (0, 0, .1), (.092, .1, .2), 'PC_plastico', .007); b('AltavozMarco', (0, -.05, .118), (.08, .006, .14), 'PC_plastico2', .003); b('AltavozTela', (0, -.053, .118), (.072, .004, .132), 'PC_rejilla', .002)
    for i in range(15): b('AltavozLama', (0, -.0556, .058 + i * .0086), (.070, .0016, .0032), 'PC_negro')
    if s > 0:
        for dx in (-.02, .012):
            bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=24, radius1=.0085, radius2=.0075, depth=.012, matrix=m @ Matrix.Translation((dx, -.055, .027)) @ Matrix.Rotation(math.pi/2, 4, 'X')); pon(bm, 'AltavozMando', 'PC_plastico2', .001)
        b('AltavozLed', (.034, -.0505, .027), (.004, .003, .004), 'PC_led')
tubo('CableAltavoz', [(-.345, .14, .05), (-.3, .25, .006), (-.1, .36, .006), (.2, .4, .006), (.36, .46, .05)], .0022); tubo('CableAltavoz2', [(.565, .14, .05), (.55, .28, .006), (.48, .42, .006), (.4, .47, .05)], .0022)

# ---- disquetes con su etiqueta y su corredera; una caja
def disquete(c, g, e, z=0):
    m = Matrix.Translation(c) @ Euler((0, z, g)).to_matrix().to_4x4()
    def b(n, c, t, mat, uv=None):
        bm = bmesh.new(); uvl = bm.loops.layers.uv.new('UVMap') if uv is not None else None; bmesh.ops.create_cube(bm, size=1, matrix=m @ Matrix.Translation(c) @ Matrix.Diagonal((*t, 1)))
        if uv is not None:
            inv = m.inverted()
            for f in bm.faces:
                for l in f.loops: q = inv @ l.vert.co; l[uvl].uv = ((q.x - c[0]) / t[0] * .96 + .5, 1 - (uv + .5 - (q.y - c[1]) / t[1] * .96) / 4)
        pon(bm, n, mat, .0006 if uv is None else 0, 1, caja=uv is None)
    b('Disquete', (0, 0, .0017), (.090, .094, .0033), 'PC_disco' if e != 1 else 'PC_negro'); b('DisqueteEtiqueta', (0, .016, .0035), (.070, .052, .0003), 'PC_etiquetas', e); b('DisqueteMetal', (-.006, -.033, .0017), (.036, .026, .0037), 'PC_metal')
for i, (x, y, g) in enumerate(((.70, -.16, .35), (.71, -.155, .1), (.695, -.165, .75), (.80, -.28, -.5), (-.36, -.19, .5))): disquete((x, y, .0035 * i if i < 3 else 0), g, (3, 0, 1, 2, 3)[i])
caja('CajaDisquetes', (.80, .06, .004), (.12, .17, .006), 'PC_plastico2', .002)
for c, s in (((.741, .06, .04), (.003, .17, .075)), ((.859, .06, .04), (.003, .17, .075)), ((.8, .1435, .05), (.12, .003, .095)), ((.8, -.0235, .03), (.12, .003, .055))): caja('CajaLado', c, s, 'PC_plastico2', .001)
for i in range(9): caja('DisqueteDePie', (.8, .005 + i * .0145, .052), (.090, .0033, .09), 'PC_disco' if i % 3 else 'PC_negro', .0005, (r.uniform(-.13, -.05), 0, 0), 1)
# cables de atrás
tubo('CableMonitor', [(0, .36, .26), (.02, .425, .18), (.14, .44, .03), (.28, .45, .05), (.35, .46, .16)], .0042); tubo('CableLuz', [(.05, .36, .25), (-.02, .43, .12), (-.12, .43, .01), (-.2, .44, -.12)], .0036, 'PC_negro'); tubo('CableTorre', [(.42, .46, .1), (.36, .47, .01), (.1, .455, .006), (-.17, .445, -.1)], .0036, 'PC_negro')

# se juntan por material; la pantalla y el piloto, aparte
ids = {}
for o in partes: ids.setdefault(o.name.split('.')[0] if o.name.startswith('CA_') else 'PC_' + o.data.materials[0].name[3:], []).append(o)
bpy.ops.object.select_all(action='DESELECT'); tris = 0
for n, l in ids.items():
    for o in l: o.select_set(True)
    bpy.context.view_layer.objects.active = l[0]
    if len(l) > 1: bpy.ops.object.join()
    l[0].name = n; l[0].select_set(False); l[0].data.calc_loop_triangles(); tris += len(l[0].data.loop_triangles)
print('ORDENADOR', len(ids), 'piezas', tris, 'triángulos')
bpy.ops.export_scene.fbx(filepath=a[0], axis_forward='-Z', axis_up='Y', bake_space_transform=True, object_types={'MESH'}, use_mesh_modifiers=True, add_leaf_bones=False, path_mode='STRIP')
if len(a) > 2:
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 24; sc.cycles.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = 1200, 800
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.35, .4, .5, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .5
    bpy.ops.mesh.primitive_plane_add(size=3, location=(0, 0, 0)); p = bpy.context.object; mm = bpy.data.materials.new('mesa'); mm.use_nodes = True; mm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.16, .1, .06, 1); p.data.materials.append(mm)
    l = bpy.data.lights.new('l', 'AREA'); l.energy = 26; l.size = .8; lo = bpy.data.objects.new('l', l); lo.location = (-1, -1, 1.4); lo.rotation_euler = Vector((1, 1, -1.2)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(lo)
    c = bpy.data.cameras.new('c'); c.lens = 38; co = bpy.data.objects.new('c', c); co.location = (-.35, -1.25, .75); co.rotation_euler = (Vector((.13, 0, .17)) - co.location).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(co); sc.camera = co; sc.render.filepath = a[2]; bpy.ops.render.render(write_still=True)
