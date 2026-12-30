# Cuadro de cámaras de la oficina (30-12-2026, fran: «que mejores visualmente el panel de las cámaras y que esté en la pared»).
# Modela el armario metálico, hornea sus texturas y lo exporta para Unity. Uso:
#   blender -b -P herramientas/cuadro_camaras.py -- <carpeta de salida> [tamaño de textura]
# Salen cuadro.fbx, cuadro_base.png, cuadro_mask.png (R metal, G sombra, A brillo), cuadro_normal.png y vistas de comprobación.
# Las medidas (casillas, palanca) son las de CamPanel.cs: si cambian allí, hay que cambiarlas aquí.
# Aquí se trabaja en (x derecha, y arriba, z hacia la pared); P() lo pasa a los ejes de Blender.
import bpy, bmesh, sys, os, math, numpy as np
from mathutils import Vector, Matrix
arg = sys.argv[sys.argv.index('--') + 1:]
OUT = arg[0]; TAM = int(arg[1]) if len(arg) > 1 else 2048
os.makedirs(OUT, exist_ok=True)
W, H, DX, DY, LX, PARED = 1.24, 0.62, 0.175, 0.255, 0.465, 0.09
IDS = ['1A', '1B', '1C', '2', '3A', '3B', '4A', '4B', '5', '6']
slot = lambda i: (-0.495 + (i % 5) * DX, 0.115 - (i // 5) * DY)
P = lambda x, y, z: Vector((x, z, y))
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene

# ------------------------------------------------------------------ Materiales (solo para hornear)
MATS = {}; LETRAS = []
def material(n, color, metal=0.0, rough=0.5, color2=None, desgaste=0.0, bajo=(0.32, 0.31, 0.29), bulto=0.0, grano=90.0, sucio=0.5, rayas=False, oxido=False, pica=0.60, mancha=None, letras=0.0):
    # oxido: lo que asoma bajo la pintura es herrumbre (mate, sin metal), con cerco y churretes. mancha: tono al que amarillea o se apaga
    m = bpy.data.materials.new(n); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); L = t.links.new
    def N(k, **v):
        o = t.nodes.new(k)
        for a, b in v.items(): setattr(o, a, b)
        return o
    def mate(op, a, b=0.5, clamp=True):
        o = N('ShaderNodeMath', operation=op, use_clamp=clamp)
        for i, s in enumerate((a, b)):
            if isinstance(s, (int, float)): o.inputs[i].default_value = s
            else: L(s, o.inputs[i])
        return o.outputs[0]
    def mezcla(f, a, b):
        o = N('ShaderNodeMix', data_type='RGBA'); s = [x for x in o.inputs if x.enabled]
        for i, x in zip(s, (f, a, b)):
            if isinstance(x, (int, float)): i.default_value = x
            elif isinstance(x, tuple): i.default_value = (*x, 1)
            else: L(x, i)
        return [x for x in o.outputs if x.enabled][0]
    def ruido(esc, det=4.0, dist=0.0, estira=None):
        n = N('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = esc; n.inputs['Detail'].default_value = det; n.inputs['Distortion'].default_value = dist
        g = N('ShaderNodeNewGeometry').outputs['Position']
        if estira:
            mp = N('ShaderNodeMapping'); mp.inputs['Scale'].default_value = estira; L(g, mp.inputs[0]); g = mp.outputs[0]
        L(g, n.inputs['Vector']); return n.outputs['Fac']
    def tramo(f, a, b):
        r = N('ShaderNodeMapRange'); L(f, r.inputs[0]); r.inputs[1].default_value = a; r.inputs[2].default_value = b; return r.outputs[0]
    base = color
    if rayas:                                              # franjas amarillas y negras en diagonal
        s = N('ShaderNodeSeparateXYZ'); L(N('ShaderNodeNewGeometry').outputs['Position'], s.inputs[0])
        d = mate('ADD', s.outputs[0], s.outputs[2], False); d = mate('FRACT', mate('MULTIPLY', d, 24.0, False)); base = mezcla(mate('GREATER_THAN', d, 0.5), color, color2)
        c = base
    else: c = mezcla(tramo(ruido(7, 5), 0.35, 0.7), color, color2 or tuple(v * 0.8 for v in color))
    if mancha: c = mezcla(mate('MULTIPLY', tramo(ruido(5.5, 6, 0.8), 0.36, 0.62), 0.85), c, mancha)
    # filos gastados: donde el canto redondeado se aparta de la cara, roto con ruido
    bev = N('ShaderNodeBevel', samples=8); bev.inputs[0].default_value = 0.004
    dot = N('ShaderNodeVectorMath', operation='DOT_PRODUCT'); L(bev.outputs[0], dot.inputs[0]); L(N('ShaderNodeNewGeometry').outputs['True Normal'], dot.inputs[1])
    filo = tramo(mate('SUBTRACT', 1.0, dot.outputs['Value']), 0.015, 0.1)
    pelado = mate('GREATER_THAN', mate('MULTIPLY', filo, tramo(ruido(38, 6), 0.34, 0.56)), 0.25)
    zona = mate('MULTIPLY', mate('SUBTRACT', ruido(3.2, 3), 0.5, False), 0.42, False)      # unas zonas están mucho peor que otras
    campo = mate('ADD', ruido(21, 12, 0.35), zona, False); picado = mate('GREATER_THAN', campo, pica)
    des = mate('MULTIPLY', mate('MAXIMUM', pelado, picado), desgaste)
    if letras:      # tinta impresa: sale de una foto de frente de los textos (LETRAS), y así se ve bien de lejos
        s = N('ShaderNodeSeparateXYZ'); L(N('ShaderNodeNewGeometry').outputs['Position'], s.inputs[0]); u = N('ShaderNodeCombineXYZ')
        L(mate('ADD', mate('DIVIDE', s.outputs[0], 1.4, False), 0.5, False), u.inputs[0]); L(mate('ADD', mate('DIVIDE', s.outputs[2], 0.7, False), 0.5, False), u.inputs[1])
        LETRAS.append(N('ShaderNodeTexImage')); L(u.outputs[0], LETRAS[-1].inputs[0]); tin = mate('MULTIPLY', LETRAS[-1].outputs[0], letras)
        if n == 'laton': tin = mate('MULTIPLY', tin, mate('SUBTRACT', 1.0, picado))
    if oxido:
        cerco = mate('MULTIPLY', tramo(campo, pica - 0.10, pica), 0.75); c = mezcla(cerco, c, (0.17, 0.085, 0.04))
        oxi = mezcla(tramo(ruido(60, 6), 0.35, 0.65), bajo, (0.24, 0.095, 0.032)); c = mezcla(des, c, oxi)
        cae = mate('MULTIPLY', tramo(ruido(30, 4, 0, (1, 1, 0.045)), 0.52, 0.72), tramo(ruido(4, 2), 0.4, 0.6)); c = mezcla(mate('MULTIPLY', cae, 0.7), c, (0.13, 0.055, 0.022))
    else: c = mezcla(des, c, bajo)
    if letras: c = mezcla(tin, c, (0.012, 0.010, 0.008))
    # mugre: en los rincones y en churretes hacia abajo
    ao = N('ShaderNodeAmbientOcclusion', samples=8); ao.inputs['Distance'].default_value = 0.035
    rincon = mate('SUBTRACT', 1.0, ao.outputs['AO'])
    churre = mate('MULTIPLY', tramo(ruido(26, 3, 0, (1, 1, 0.06)), 0.55, 0.8), 0.45)
    mug = mate('MULTIPLY', mate('MAXIMUM', mate('MULTIPLY', rincon, tramo(ruido(20, 5), 0.2, 0.6)), churre), sucio)
    c = mezcla(mug, c, (0.045, 0.034, 0.022))
    me = mate('MULTIPLY', mezcla(des, (metal,) * 3, (0.0 if oxido or metal == 0 and bulto == 0 else 0.75,) * 3), mate('SUBTRACT', 1.0, mug))
    ro = mezcla(mug, mezcla(des, (rough,) * 3, (0.92 if oxido else 0.6,) * 3), (0.85,) * 3)
    ro = mate('ADD', ro, mate('MULTIPLY', mate('SUBTRACT', ruido(45, 5), 0.5, False), 0.18, False))
    bu = N('ShaderNodeBump'); bu.inputs['Distance'].default_value = 0.0012; bu.inputs['Strength'].default_value = 1.0
    if bulto > 0: h = mate('SUBTRACT', mate('MULTIPLY', ruido(grano, 2), bulto), mate('MULTIPLY', des, 0.7), False)
    else: h = mate('MULTIPLY', des, -0.45, False)
    L(h, bu.inputs['Height']); L(bev.outputs[0], bu.inputs['Normal'])
    pr = N('ShaderNodeBsdfPrincipled'); em = N('ShaderNodeEmission'); o = N('ShaderNodeOutputMaterial')
    L(c, pr.inputs['Base Color']); L(me, pr.inputs['Metallic']); L(ro, pr.inputs['Roughness']); L(bu.outputs[0], pr.inputs['Normal']); L(pr.outputs[0], o.inputs[0])
    im = N('ShaderNodeTexImage'); t.nodes.active = im
    MATS[n] = dict(m=m, im=im, em=em, pr=pr, out=o, sal=dict(base=c, metal=me, rough=ro), t=t)
    return m
OX = (0.085, 0.036, 0.018)
material('chapa', (0.20, 0.25, 0.205), 0.0, 0.62, (0.15, 0.195, 0.16), 1.0, OX, bulto=0.9, grano=170, sucio=1.0, oxido=True, pica=0.605, mancha=(0.255, 0.255, 0.18))
material('caja', (0.145, 0.185, 0.155), 0.0, 0.68, (0.11, 0.145, 0.12), 1.0, OX, bulto=0.9, grano=170, sucio=1.0, oxido=True, pica=0.58, mancha=(0.19, 0.19, 0.135))
material('baquelita', (0.030, 0.027, 0.023), 0.0, 0.55, (0.055, 0.047, 0.037), 0.6, (0.085, 0.07, 0.05), sucio=0.8, pica=0.66)
material('acero', (0.30, 0.28, 0.25), 0.85, 0.5, (0.20, 0.18, 0.155), 1.0, OX, sucio=1.0, oxido=True, pica=0.55)
material('cromo', (0.45, 0.43, 0.38), 0.95, 0.36, (0.32, 0.29, 0.24), 1.0, OX, sucio=0.9, oxido=True, pica=0.59)
material('crema', (0.47, 0.37, 0.20), 0.0, 0.5, (0.38, 0.28, 0.135), 0.7, (0.20, 0.135, 0.06), sucio=1.0, pica=0.66, mancha=(0.29, 0.185, 0.075))
material('placa', (0.47, 0.40, 0.26), 0.0, 0.6, (0.38, 0.31, 0.18), 0.8, (0.19, 0.12, 0.055), sucio=0.6, pica=0.70, mancha=(0.36, 0.27, 0.15), letras=0.97)
material('laton', (0.29, 0.20, 0.085), 0.8, 0.55, (0.16, 0.115, 0.055), 1.0, (0.085, 0.125, 0.095), sucio=1.0, pica=0.60, mancha=(0.12, 0.095, 0.05), letras=0.85)
material('tinta', (0.018, 0.016, 0.013), 0.0, 0.7, (0.05, 0.043, 0.032), sucio=0.0)      # los números no se borran: hacen falta para jugar
material('negro', (0.010, 0.009, 0.008), 0.0, 0.8, sucio=0.0)
material('rojo', (0.25, 0.026, 0.018), 0.0, 0.48, (0.17, 0.018, 0.013), 1.0, (0.06, 0.035, 0.025), sucio=0.9, pica=0.57, mancha=(0.20, 0.05, 0.03))
material('peligro', (0.40, 0.255, 0.035), 0.0, 0.7, (0.035, 0.031, 0.026), 1.0, OX, sucio=1.0, rayas=True, oxido=True, pica=0.60)

# ------------------------------------------------------------------ Piezas
GRUPOS = {}
def mete(g, me, mat):
    o = bpy.data.objects.new(g, me); sc.collection.objects.link(o); me.materials.clear(); me.materials.append(MATS[mat]['m'])
    GRUPOS.setdefault(g, []).append(o); return o
def liso(me, ang=35):
    for p in me.polygons: p.use_smooth = True
    me.set_sharp_from_angle(angle=math.radians(ang))
def caja(g, mat, x, y, w, h, z0, z1, r=0.002, seg=2, giro=0.0):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    bm.transform(Matrix.Diagonal((w, z1 - z0, h, 1)))
    if r > 0: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=r, segments=seg, affect='EDGES', profile=0.5)
    bm.transform(Matrix.Translation(P(x, y, (z0 + z1) / 2)) @ Matrix.Rotation(giro, 4, 'Y'))
    me = bpy.data.meshes.new(g); bm.to_mesh(me); bm.free(); liso(me); return mete(g, me, mat)
def torno(g, mat, x, y, perfil, n=32, eje='z', base=0.0, ang=35):
    """Pieza de revolución: perfil = [(radio, a lo largo del eje)]. eje z = hacia la pared; y = vertical; x = horizontal."""
    bm = bmesh.new(); an = []
    for r, a in perfil:
        if r < 1e-6: an.append([bm.verts.new((0, 0, a))]); continue
        an.append([bm.verts.new((r * math.cos(2 * math.pi * k / n), r * math.sin(2 * math.pi * k / n), a)) for k in range(n)])
    for A, B in zip(an, an[1:]):
        for k in range(n):
            q = [A[k % len(A)], A[(k + 1) % len(A)], B[(k + 1) % len(B)], B[k % len(B)]]; u = []
            for v in q:
                if v not in u: u.append(v)
            if len(u) > 2: bm.faces.new(u)
    R = {'z': Matrix.Rotation(math.radians(-90), 4, 'X'), 'y': Matrix.Identity(4), 'x': Matrix.Rotation(math.radians(90), 4, 'Y')}[eje]
    bm.transform(Matrix.Translation(P(x, y, base)) @ R); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(g); bm.to_mesh(me); bm.free(); liso(me, ang); return mete(g, me, mat)
def marco(g, mat, x, y, w, h, ancho, z0, z1, r=0.0015):
    for s in (-1, 1):
        caja(g, mat, x, y + s * (h - ancho) / 2, w, ancho, z0, z1, r); caja(g, mat, x + s * (w - ancho) / 2, y, ancho, h - 2 * ancho + 0.0005, z0, z1, r)
FUENTE = next((bpy.data.fonts.load(f) for f in (r'C:\Windows\Fonts\ARIALNB.TTF', r'C:\Windows\Fonts\arialbd.ttf') if os.path.exists(f)), None)
def texto(g, mat, s, x, y, alto, z, ancho=None):
    c = bpy.data.curves.new('t', 'FONT'); c.body = s; c.size = 1; c.align_x = 'CENTER'; c.resolution_u = 4; c.offset = 0.01
    if FUENTE: c.font = FUENTE
    o = bpy.data.objects.new('t', c); sc.collection.objects.link(o); bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o)
    v = np.array([p.co[:] for p in me.vertices]); a, b = v.min(0), v.max(0); caps = 0.7   # altura de una mayúscula
    e = alto / caps; ex = min(e, ancho / (b[0] - a[0])) if ancho else e
    for p in me.vertices: p.co = P(x + (p.co.x - (a[0] + b[0]) / 2) * ex, y + (p.co.y - caps / 2) * e, z)
    me.update(); o = mete(g, me, mat)
    if me.polygons[0].normal.y > 0: me.flip_normals()
def tornillo(g, x, y, r, z, mat='acero', giro=0.6):
    torno(g, mat, x, y, [(0, -r * 0.55), (r * 0.6, -r * 0.5), (r * 0.95, -r * 0.22), (r, 0)], 20, base=z)
    caja(g, 'negro', x, y, r * 1.5, r * 0.24, z - r * 0.6, z - r * 0.3, 0, giro=giro)

F = 'fijo'
# armario, con pletinas atornilladas a la pared: se ve que está sujeto
caja(F, 'caja', 0, 0, W + 0.05, H + 0.05, 0.004, PARED, 0.007, 3)
caja(F, 'negro', 0, 0, W + 0.008, H + 0.008, 0.0, 0.006, 0)                 # rendija de la puerta
caja(F, 'chapa', 0, 0, W, H, -0.010, 0.004, 0.0035, 3)
for sx in (-1, 1):
    for sy in (-1, 1):
        x, y = sx * (W / 2 - 0.07), sy * (H / 2 + 0.045)
        caja(F, 'caja', x, y, 0.07, 0.06, PARED - 0.007, PARED, 0.002)
        torno(F, 'acero', x, y + sy * 0.006, [(0, -0.013), (0.0105, -0.013), (0.0125, -0.011), (0.0125, -0.003), (0.019, -0.003), (0.019, 0)], 6 if sx * sy > 0 else 24, base=PARED - 0.007)
        if (sx, sy) == (-1, -1): torno(F, 'negro', sx * (W / 2 - 0.02), sy * (H / 2 - 0.02), [(0, -0.0004), (0.005, -0.0004), (0.005, 0)], 20, base=-0.010)   # este se perdió
        else: tornillo(F, sx * (W / 2 - 0.02), sy * (H / 2 - 0.02), 0.0085, -0.010, giro=0.5 + sx * 0.9 + sy * 0.4)
for y in (-0.2, 0.2): torno(F, 'acero', -(W / 2 + 0.017), y, [(0, -0.04), (0.0075, -0.04), (0.0075, -0.0135), (0.0065, -0.013), (0.0065, -0.0125), (0.0075, -0.012), (0.0075, 0.012), (0.0065, 0.0125), (0.0065, 0.013), (0.0075, 0.0135), (0.0075, 0.04), (0, 0.04)], 20, 'y', 0.001)
# cabecera: placa de la emisora, rejilla y cerradura
caja(F, 'laton', -0.375, 0.274, 0.40, 0.036, -0.0125, -0.009, 0.001); texto('letras', 'tinta', 'RADIO KILOHERCIO · CIRCUITO CERRADO', -0.375, 0.274, 0.0185, -0.0127, 0.355)
for s in (-1, 1): tornillo(F, -0.375 + s * 0.19, 0.274, 0.004, -0.0125, 'laton', 1.1 * s)
for k in range(9): caja(F, 'negro', -0.06 + k * 0.026, 0.274, 0.012, 0.032, -0.0106, -0.008, 0); k == 5 or caja(F, 'chapa', -0.053 + k * 0.026, 0.274, 0.004, 0.034, -0.0145, -0.009, 0.0012, giro={3: 0.13, 6: -0.2}.get(k, 0))
torno(F, 'cromo', 0.27, 0.274, [(0, -0.004), (0.010, -0.004), (0.0125, -0.0025), (0.0125, 0)], 28, base=-0.010); caja(F, 'tinta', 0.27, 0.274, 0.0025, 0.012, -0.0145, -0.0138, 0)

for i, n in enumerate(IDS):
    x, y = slot(i)
    caja(F, 'baquelita', x, y, DX - 0.022, DY - 0.022, -0.0125, -0.009, 0.0012)
    marco(F, 'acero', x, y, DX - 0.012, DY - 0.012, 0.0055, -0.0155, -0.009)
    marco('hueco_' + n, 'crema', x, y, DX - 0.025, DY - 0.025, 0.0045, -0.0142, -0.012, 0.0008)          # se enciende al marcar la cámara
    torno(F, 'cromo', x, y + 0.075, [(0.0155, -0.004), (0.0165, -0.009), (0.0195, -0.009), (0.0225, -0.005), (0.0225, 0)], 32, base=-0.0125)
    torno('piloto_' + n, 'crema', x, y + 0.075, [(0, -0.0145), (0.005, -0.0140), (0.0095, -0.0122), (0.013, -0.0092), (0.0155, -0.005), (0.0157, 0)], 28, base=-0.0125, ang=60)
    marco(F, 'acero', x, y - 0.005, 0.086, 0.086, 0.006, -0.0215, -0.012, 0.0018)
    caja(F, 'negro', x, y - 0.005, 0.076, 0.076, -0.0135, -0.012, 0)
    b = 'pulsador_' + n
    caja(b, 'crema', x, y - 0.005, 0.070, 0.070, -0.042, -0.0135, 0.0055, 4)
    marco(b, 'crema', x, y - 0.005, 0.056, 0.056, 0.0038, -0.0432, -0.040, 0.0009)
    g = {'1C': 0.035, '4B': -0.10, '5': 0.02}.get(n, 0.0); n0, l0 = len(GRUPOS[F]), len(GRUPOS['letras'])                             # algún rótulo, torcido
    caja(F, 'placa', x, y - 0.0835, 0.094, 0.047, -0.0148, -0.012, 0.0012); texto('letras', 'tinta', n, x, y - 0.0835, 0.0345, -0.0151)
    for s in (-1, 1):
        if n == '4B' and s > 0: torno(F, 'negro', x + s * 0.0385, y - 0.0835, [(0, -0.0003), (0.0022, -0.0003), (0.0022, 0)], 14, base=-0.0148)   # le falta un tornillo y cuelga del otro
        else: tornillo(F, x + s * 0.0385, y - 0.0835, 0.0032, -0.0148, 'acero', x * 7 + s)
    q = P(x - 0.0385, y - 0.0835, 0); giro = Matrix.Translation(q) @ Matrix.Rotation(-g, 4, 'Y') @ Matrix.Translation(-q)
    for o in GRUPOS[F][n0:] + GRUPOS['letras'][l0:]: o.data.transform(giro)

# sobretensión: voltímetro, piloto, palanca de cuchilla entre dos guías y franjas de peligro
caja(F, 'baquelita', LX, -0.012, 0.232, H - 0.075, -0.013, -0.009, 0.0015); marco(F, 'acero', LX, -0.012, 0.240, H - 0.067, 0.0055, -0.0155, -0.009)
VX, VY, VR = LX - 0.033, 0.192, 0.050
torno(F, 'cromo', VX, VY, [(VR - 0.004, -0.006), (VR - 0.003, -0.013), (VR + 0.002, -0.013), (VR + 0.007, -0.007), (VR + 0.007, 0)], 48, base=-0.013)
torno(F, 'placa', VX, VY, [(0, -0.006), (VR - 0.002, -0.006), (VR - 0.002, 0)], 48, base=-0.013)
for k in range(11):
    a = math.radians(60 - 12 * k); r = VR - (0.012 if k % 5 == 0 else 0.0095); l = 0.0095 if k % 5 == 0 else 0.006
    caja(F if k > 7 else 'letras', 'rojo' if k > 7 else 'tinta', VX - math.sin(a) * r, VY - 0.012 + math.cos(a) * r, 0.0030 if k % 5 == 0 else 0.0022, l, -0.0196, -0.0188, 0, giro=-a)
texto('letras', 'tinta', 'kV', VX, VY - 0.026, 0.0085, -0.0193)
caja('aguja', 'negro', VX, VY + 0.004, 0.0026, 0.034, -0.0212, -0.0204, 0); torno('aguja', 'negro', VX, VY - 0.012, [(0, -0.0105), (0.0045, -0.0095), (0.005, -0.006)], 18, base=-0.013)
torno(F, 'cromo', LX + 0.071, VY, [(0.0175, -0.004), (0.0185, -0.010), (0.022, -0.010), (0.025, -0.005), (0.025, 0)], 32, base=-0.013)
torno('piloto_palanca', 'crema', LX + 0.071, VY, [(0, -0.017), (0.006, -0.0163), (0.011, -0.0140), (0.015, -0.0105), (0.0175, -0.005), (0.0177, 0)], 28, base=-0.013, ang=60)
marco(F, 'peligro', LX, -0.035, 0.196, 0.318, 0.022, -0.0148, -0.012, 0.0008)
caja(F, 'acero', LX, -0.035, 0.066, 0.262, -0.0165, -0.012, 0.0015); caja(F, 'negro', LX, -0.035, 0.026, 0.240, -0.0172, -0.0163, 0)
for s in (-1, 1):
    caja(F, 'acero', LX + s * 0.0185, -0.010, 0.006, 0.060, -0.044, -0.014, 0.0015); torno(F, 'acero', LX + s * 0.021, -0.010, [(0, -0.004), (0.006, -0.004), (0.0075, -0.002), (0.0075, 0.002), (0, 0.002)], 6, 'x', -0.030)
    for y in (0.082, -0.152): tornillo(F, LX + s * 0.025, y, 0.0045, -0.0165, 'acero', y * 9 + s)
caja('palanca', 'acero', LX, -0.010, 0.017, 0.024, -0.150, -0.022, 0.0025); caja('palanca', 'acero', LX, -0.010, 0.030, 0.030, -0.158, -0.140, 0.003)
torno('palanca', 'rojo', LX, -0.010, [(0, -0.068), (0.010, -0.0675), (0.0165, -0.064), (0.019, -0.057), (0.0185, -0.030), (0.0165, 0), (0.0185, 0.030), (0.019, 0.057), (0.0165, 0.064), (0.010, 0.0675), (0, 0.068)], 28, 'x', -0.170, 50)
caja(F, 'placa', LX, -0.238, 0.206, 0.047, -0.0155, -0.012, 0.0012); texto('letras', 'tinta', 'SOBRETENSIÓN', LX, -0.241, 0.0245, -0.0158, 0.174)
for s in (-1, 1): tornillo(F, LX + s * 0.0955, -0.238, 0.0032, -0.0155, 'acero', s * 0.8)
# tubos: del techo al armario y del armario al suelo. Miden 1 m y Unity los estira hasta donde haga falta
ZT = PARED - 0.022
for x, s in ((-0.44, 1), (-0.36, 1), (0.40, -1)):
    y = s * (H / 2 + 0.025); t = lambda pr: [(r, s * a) for r, a in pr]
    torno(F, 'acero', x, y, t([(0.026, -0.002), (0.026, 0.012), (0.0215, 0.014), (0.0215, 0.028), (0.016, 0.030)]), 6, 'y', ZT); torno(F, 'acero', x, y, t([(0.0215, 0.026), (0.0185, 0.036), (0.014, 0.036)]), 28, 'y', ZT)
    torno('tubo_arriba' if s > 0 else 'tubo_abajo', 'caja', x, y, t([(0.0145, 0.02), (0.0145, 1.0)]), 24, 'y', ZT)
for x, y in ((-0.40, 0.60), (0.40, -0.56)):
    n = 0.08 if y > 0 else 0.0
    caja(F, 'acero', x, y, n + 0.074, 0.018, PARED - 0.003, PARED, 0.0008); caja(F, 'acero', x, y, n + 0.036, 0.018, ZT - 0.0185, PARED - 0.002, 0.007, 3)
    for s in (-1, 1): tornillo(F, x + s * (n / 2 + 0.028), y, 0.0055, PARED - 0.003, 'acero', s)

# ------------------------------------------------------------------ Unir por grupos, coordenadas de textura y pivotes
def junta(g, l):
    for o in bpy.context.selected_objects: o.select_set(False)
    for o in l: o.select_set(True)
    bpy.context.view_layer.objects.active = l[0]
    if len(l) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = o.data.name = g; return o
sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.light = 'FLAT'; sh.color_type = 'SINGLE'; sh.single_color = (1, 1, 1); sc.view_settings.view_transform = 'Raw'
sc.world = bpy.data.worlds.new('negro'); sc.world.color = (0, 0, 0); sh.background_type = 'WORLD'; sc.display.render_aa = '16'
co = bpy.data.objects.new('foto', bpy.data.cameras.new('foto')); sc.collection.objects.link(co); sc.camera = co; co.data.type = 'ORTHO'; co.data.ortho_scale = 1.4; co.location = P(0, 0, -2)
co.rotation_euler = (P(0, 0, 0) - co.location).to_track_quat('-Z', 'Y').to_euler(); sc.render.resolution_x, sc.render.resolution_y = 8192, 4096; sc.render.filepath = os.path.join(OUT, 'letras.png')
for g, l in GRUPOS.items():
    for o in l: o.hide_render = g != 'letras'
bpy.ops.render.render(write_still=True); foto = bpy.data.images.load(sc.render.filepath); foto.colorspace_settings.name = 'Non-Color'
for q in LETRAS: q.image = foto; q.extension = 'CLIP'
for o in GRUPOS.pop('letras'): bpy.data.objects.remove(o)
for l in GRUPOS.values():
    for o in l: o.hide_render = False
bpy.data.objects.remove(co); sc.view_settings.view_transform = 'AgX'
OBJ = {g: junta(g, l) for g, l in GRUPOS.items()}
PIV = {'palanca': (LX, -0.010, -0.020), 'aguja': (VX, VY - 0.012, -0.020), 'tubo_arriba': (0, H / 2 + 0.025, ZT), 'tubo_abajo': (0, -H / 2 - 0.025, ZT)}
for i, n in enumerate(IDS): PIV['pulsador_' + n] = (slot(i)[0], slot(i)[1] - 0.005, -0.028); PIV['piloto_' + n] = (slot(i)[0], slot(i)[1] + 0.075, -0.0125)
PIV['piloto_palanca'] = (LX + 0.071, VY, -0.013)
for g, p in PIV.items():
    o = OBJ[g]; v = P(*p); o.data.transform(Matrix.Translation(-v)); o.location = v
todos = list(OBJ.values())
bpy.ops.object.select_all(action='SELECT'); bpy.context.view_layer.objects.active = OBJ[F]
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.003, area_weight=0.2)
bpy.ops.uv.average_islands_scale()
for o in todos:
    bm = bmesh.from_edit_mesh(o.data); uv = bm.loops.layers.uv.active
    for f in bm.faces:
        k = o.data.materials[f.material_index].name; k = 2.6 if k in ('placa', 'laton') else 0.5 if o.name.startswith('tubo') or f.normal.y > 0.9 else 1.0
        for l in f.loops: l[uv].uv *= k
    bmesh.update_edit_mesh(o.data)
bpy.ops.uv.pack_islands(margin=0.003, rotate=True); bpy.ops.object.mode_set(mode='OBJECT')
print('TRIANGULOS', sum(len(p.vertices) - 2 for o in todos for p in o.data.polygons), 'objetos', len(todos))

# ------------------------------------------------------------------ Hornear
sc.render.engine = 'CYCLES'; cy = sc.cycles; cy.use_denoising = False
try:
    pf = bpy.context.preferences.addons['cycles'].preferences; pf.compute_device_type = 'OPTIX'; pf.get_devices()
    for d in pf.devices: d.use = d.type == 'OPTIX'
    cy.device = 'GPU'
except Exception as e: print('sin GPU', e)
sc.render.bake.margin = 3; sc.render.bake.use_clear = True
# todo junto en una copia: un horneado por textura en vez de uno por pieza (de minutos a segundos)
for o in bpy.context.selected_objects: o.select_set(False)
for o in todos: o.select_set(True)
bpy.context.view_layer.objects.active = OBJ[F]; bpy.ops.object.duplicate(); bpy.ops.object.join(); COPIA = bpy.context.view_layer.objects.active
for o in todos: o.hide_render = True
for o in bpy.context.selected_objects: o.select_set(o == COPIA)
def hornea(n, tipo, muestras, sal=None, color=False):
    im = bpy.data.images.new(n, TAM, TAM, float_buffer=True); im.colorspace_settings.name = 'Non-Color'
    for d in MATS.values():
        d['im'].image = im; t = d['t']
        if sal: t.links.new(d['sal'][sal], d['em'].inputs['Color']); t.links.new(d['em'].outputs[0], d['out'].inputs[0])
        else: t.links.new(d['pr'].outputs[0], d['out'].inputs[0])
        t.nodes.active = d['im']
    cy.samples = muestras; bpy.ops.object.bake(type=tipo)
    a = np.empty(TAM * TAM * 4, np.float32); im.pixels.foreach_get(a); return a.reshape(-1, 4)
def guarda(n, a, srgb):
    if srgb: a = np.concatenate([np.where(a[:, :3] <= 0.0031308, a[:, :3] * 12.92, 1.055 * np.clip(a[:, :3], 1e-6, None) ** (1 / 2.4) - 0.055), a[:, 3:]], 1)
    im = bpy.data.images.new(n, TAM, TAM, alpha=True); im.alpha_mode = 'CHANNEL_PACKED'; im.colorspace_settings.name = 'Non-Color'
    im.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel()); im.filepath_raw = os.path.join(OUT, n + '.png'); im.file_format = 'PNG'; im.save(); return im
base = hornea('b', 'EMIT', 12, 'base'); metal = hornea('m', 'EMIT', 8, 'metal'); rough = hornea('r', 'EMIT', 8, 'rough')
ao = hornea('a', 'AO', 48); nor = hornea('n', 'NORMAL', 16)
bpy.data.objects.remove(COPIA)
for o in todos: o.hide_render = False
base[:, 3] = 1; nor[:, 3] = 1
mask = np.stack([metal[:, 0], 0.25 + 0.75 * ao[:, 0], np.zeros(len(ao)), 1 - rough[:, 0]], 1)
I = {k: guarda('cuadro_' + k, v, k == 'base') for k, v in (('base', base), ('mask', mask), ('normal', nor))}

# ------------------------------------------------------------------ Un solo material y FBX
m = bpy.data.materials.new('cuadro'); m.use_nodes = True; t = m.node_tree; pr = t.nodes['Principled BSDF']
def tex(im, cs):
    n = t.nodes.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(im.filepath_raw); n.image.colorspace_settings.name = cs; return n
b, k, n = tex(I['base'], 'sRGB'), tex(I['mask'], 'Non-Color'), tex(I['normal'], 'Non-Color'); k.image.alpha_mode = 'CHANNEL_PACKED'
s = t.nodes.new('ShaderNodeSeparateColor'); nm = t.nodes.new('ShaderNodeNormalMap'); iv = t.nodes.new('ShaderNodeInvert')
L = t.links.new; L(b.outputs[0], pr.inputs['Base Color']); L(k.outputs[0], s.inputs[0]); L(s.outputs[0], pr.inputs['Metallic']); L(k.outputs[1], iv.inputs['Color']); L(iv.outputs[0], pr.inputs['Roughness']); L(n.outputs[0], nm.inputs['Color']); L(nm.outputs[0], pr.inputs['Normal'])
for o in todos:
    o.data.materials.clear(); o.data.materials.append(m)
    for p in o.data.polygons: p.material_index = 0
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'cuadro.fbx'), object_types={'MESH'}, use_tspace=True, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True, mesh_smooth_type='OFF', path_mode='STRIP')

# ------------------------------------------------------------------ Vistas: en una pared, con luz cálida de lado y los pilotos encendidos
def mat_luz(n, c, f):
    x = bpy.data.materials.new(n); x.use_nodes = True; q = x.node_tree.nodes['Principled BSDF']; q.inputs['Base Color'].default_value = (*[v * 0.3 for v in c], 1); q.inputs['Roughness'].default_value = 0.12
    q.inputs['Emission Color'].default_value = (*c, 1); q.inputs['Emission Strength'].default_value = f; return x
v, r = mat_luz('v', (0.12, 0.8, 0.22), 1.1), mat_luz('r', (1, 0.06, 0.03), 2); hu = mat_luz('h', (0.9, 0.72, 0.4), 0.8)
for o in todos:
    if o.name.startswith('piloto'): o.data.materials[0] = r if o.name in ('piloto_3A', 'piloto_palanca') else v
OBJ['hueco_3A'].data.materials[0] = hu
OBJ['palanca'].rotation_euler.x = math.radians(-32); OBJ['aguja'].rotation_euler.y = math.radians(-55)
bpy.ops.mesh.primitive_plane_add(size=6, location=P(0, 0, PARED), rotation=(math.radians(90), 0, 0)); w = bpy.context.object
wm = bpy.data.materials.new('pared'); wm.use_nodes = True; wm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.33, 0.26, 0.17, 1); w.data.materials.append(wm)
def luz(p, e, tam, c):
    l = bpy.data.lights.new('l', 'AREA'); l.energy = e; l.size = tam; l.color = c; o = bpy.data.objects.new('l', l); sc.collection.objects.link(o); o.location = P(*p); o.rotation_euler = (P(0, 0, 0) - o.location).to_track_quat('-Z', 'Y').to_euler()
luz((-1.2, 1.2, -1.3), 28, 0.4, (1, 0.82, 0.6)); luz((1.6, 0.3, -1.8), 8, 0.8, (0.7, 0.8, 1))
sc.world = bpy.data.worlds.new('w'); sc.world.use_nodes = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0.02, 0.02, 0.02, 1)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cy.samples = 64; cy.use_denoising = True; sc.render.resolution_x = 1600; sc.render.resolution_y = 900
for n, p, d, f in (('vista_frente', (0, 0.05, -1.46), (0, 0.02, 0), 60), ('vista_lado', (-1.05, 0.35, -1.0), (0.02, 0.05, 0), 55), ('vista_cerca', (0.55, 0.1, -0.62), (0.33, 0.02, 0), 55)):
    cam.location = P(*p); cam.rotation_euler = (P(*d) - cam.location).to_track_quat('-Z', 'Y').to_euler(); cam.data.angle = math.radians(f)
    sc.render.filepath = os.path.join(OUT, n + '.png'); bpy.ops.render.render(write_still=True)
print('LISTO')
