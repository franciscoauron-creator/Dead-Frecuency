# Lámpara de pie vieja de la oficina (31-12-2026, fran: la lámpara de la mesa, «más vieja» y «de pata»).
# Usa los materiales gastados, las piezas y el horneado de cuadro_camaras.py. Uso:
#   blender -b -P herramientas/lampara_pie.py -- <carpeta de salida> [tamaño de textura]
# Salen lampara.fbx, lampara_base.png, lampara_mask.png, lampara_normal.png y vistas de comprobación.
# Origen en el suelo, en el centro del pie; el brazo sale hacia +X. DeskLampFix.cs la coloca junto a la mesa.
import os
_src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'cuadro_camaras.py'), encoding='utf-8').read()
_corte = lambda a, b: _src[_src.index(a):_src.index(b)]
exec(_corte('import bpy, bmesh', "F = 'fijo'"))

material('hierro', (0.050, 0.043, 0.036), 0.0, 0.6, (0.032, 0.027, 0.022), 1.0, OX, bulto=0.8, grano=140, sucio=1.0, oxido=True, pica=0.56)
material('tubo', (0.25, 0.175, 0.075), 0.85, 0.5, (0.14, 0.098, 0.045), 1.0, (0.07, 0.10, 0.075), sucio=1.0, pica=0.58, mancha=(0.10, 0.075, 0.04))
material('esmalte', (0.30, 0.040, 0.022), 0.0, 0.42, (0.21, 0.028, 0.016), 1.0, OX, sucio=1.0, oxido=True, pica=0.56, mancha=(0.24, 0.075, 0.04))
material('dentro', (0.55, 0.47, 0.31), 0.0, 0.5, (0.45, 0.35, 0.20), 0.9, OX, sucio=0.7, oxido=True, pica=0.63, mancha=(0.36, 0.24, 0.11))
material('cable', (0.075, 0.052, 0.034), 0.0, 0.95, (0.045, 0.032, 0.022), 0.4, (0.11, 0.085, 0.06), bulto=0.6, grano=400, sucio=0.6)

def tubo(g, mat, pts, r, n=16, vueltas=2):
    """Tubo por una lista de puntos (x, y, z), suavizada."""
    pts = [P(*p) for p in pts]
    for _ in range(vueltas):
        q = [pts[0]]
        for a, b in zip(pts, pts[1:]): q += [a.lerp(b, 0.25), a.lerp(b, 0.75)]
        pts = q + [pts[-1]]
    bm = bmesh.new(); an = []; nor = None
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        nor = (nor - t * nor.dot(t)).normalized() if nor else t.orthogonal().normalized()
        bi = t.cross(nor)
        an.append([bm.verts.new(p + (nor * math.cos(2 * math.pi * k / n) + bi * math.sin(2 * math.pi * k / n)) * r) for k in range(n)])
    for A, B in zip(an, an[1:]):
        for k in range(n): bm.faces.new((A[k], A[(k + 1) % n], B[(k + 1) % n], B[k]))
    bm.faces.new(an[0][::-1]); bm.faces.new(an[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(g); bm.to_mesh(me); bm.free(); liso(me, 50); return mete(g, me, mat)

F, BOMBILLA = 'desk_lamp_pie', 'desk_lamp_pie_bombilla'
# pie de fundición, con escalón y tres tacos
torno(F, 'hierro', 0, 0, [(0, 0.004), (0.130, 0.004), (0.140, 0.009), (0.142, 0.024), (0.136, 0.031), (0.112, 0.037), (0.104, 0.044), (0.060, 0.056), (0.034, 0.070), (0.026, 0.092), (0.024, 0.104), (0, 0.104)], 56, 'y')
for k in range(3):
    a = 2.1 * k + 0.4; torno(F, 'negro', 0.108 * math.cos(a), 0, [(0, 0), (0.014, 0), (0.014, 0.012)], 16, 'y', 0.108 * math.sin(a))
# caña en dos tramos, con anillas y la palomilla de la altura
torno(F, 'tubo', 0, 0, [(0.0135, 0.098), (0.0135, 0.80)], 24, 'y')
torno(F, 'tubo', 0, 0, [(0.0135, 0.098), (0.021, 0.100), (0.021, 0.112), (0.0165, 0.120), (0.0135, 0.121)], 28, 'y')
torno(F, 'hierro', 0, 0, [(0.0135, 0.775), (0.0185, 0.779), (0.0195, 0.790), (0.0195, 0.822), (0.0165, 0.832), (0.0100, 0.836)], 28, 'y')
torno(F, 'hierro', -0.030, 0.806, [(0.0045, -0.014), (0.0045, 0.012)], 14, 'x')
torno(F, 'hierro', -0.047, 0.806, [(0, -0.008), (0.0125, -0.007), (0.0145, -0.002), (0.0145, 0.003), (0.0110, 0.007), (0, 0.008)], 9, 'x')
# el tramo de arriba sube, da la vuelta en cayado y baja hacia la pantalla; con los años se ha vencido un poco
R = 0.150; cay = [(0, 0.82, 0), (0.001, 1.10, 0), (0.005, 1.40, 0)] + [(0.005 + R - R * math.cos(a), 1.40 + R * math.sin(a) * 1.02, 0) for a in (math.radians(v) for v in range(15, 151, 15))]
tubo(F, 'tubo', cay, 0.0095, 20, 2)
FIN = Vector((cay[-1][0], cay[-1][1])); D = Vector((0.40, -0.917)).normalized()      # hacia dónde mira la pantalla
GIRO = Matrix.Translation(P(FIN.x, FIN.y, 0)) @ Matrix.Rotation(-math.atan2(D.x, -D.y), 4, 'Y')
n0 = {g: len(l) for g, l in GRUPOS.items()}
# pantalla de esmalte: casquillo con ranuras, cono abollado por fuera y blanco viejo por dentro
torno(F, 'hierro', 0, 0, [(0, 0.012), (0.013, 0.012), (0.0165, 0.006), (0.0165, -0.008), (0.024, -0.014), (0.026, -0.030), (0.026, -0.062)], 32, 'y')
for k in range(3): torno(F, 'hierro', 0, 0, [(0.026, -0.030 - 0.010 * k), (0.0285, -0.0320 - 0.010 * k), (0.0285, -0.0350 - 0.010 * k), (0.026, -0.037 - 0.010 * k)], 32, 'y')
FUERA = [(0.026, -0.055), (0.036, -0.060), (0.046, -0.070), (0.068, -0.105), (0.094, -0.148), (0.116, -0.184), (0.126, -0.198), (0.1315, -0.201), (0.1325, -0.205), (0.1300, -0.2075)]
fu = torno(F, 'esmalte', 0, 0, FUERA, 72, 'y'); de = torno(F, 'dentro', 0, 0, [(0.1300, -0.2075), (0.1255, -0.203), (0.114, -0.186), (0.092, -0.150), (0.066, -0.107), (0.044, -0.073), (0.024, -0.062)], 72, 'y')
for o in (fu, de):
    for v in o.data.vertices:
        ang = math.atan2(v.co.y, v.co.x); f = max(0, -v.co.z - 0.07) / 0.13
        for a0, an, pr in ((-1.9, 0.30, 0.014), (0.7, 0.22, 0.007), (2.6, 0.45, 0.006)):       # golpes
            d = (ang - a0 + math.pi) % (2 * math.pi) - math.pi; k = 1 - pr * f * math.exp(-(d / an) ** 2) / 0.13; v.co.x *= k; v.co.y *= k
torno(F, 'baquelita', 0, 0, [(0.017, -0.058), (0.017, -0.092), (0.0150, -0.094), (0, -0.094)], 24, 'y')
torno(BOMBILLA, 'crema', 0, 0, [(0.0125, -0.092), (0.0135, -0.104), (0.020, -0.118), (0.0275, -0.136), (0.0295, -0.150), (0.0265, -0.165), (0.0170, -0.176), (0, -0.180)], 32, 'y')
# llave de latón en el casquillo
torno(F, 'tubo', 0.036, -0.044, [(0.0035, -0.012), (0.0035, 0.010)], 10, 'x'); caja(F, 'tubo', 0.049, -0.044, 0.004, 0.017, -0.006, 0.006, 0.0015)
for g, l in GRUPOS.items():
    for o in l[n0.get(g, 0):]: o.data.transform(GIRO)
# cable de tela: baja enroscado a la caña y se va por el suelo hacia la pared
esp = [(0.0165 * math.cos(a), 1.36 - 0.034 * a, 0.0165 * math.sin(a)) for a in [0.55 * k for k in range(22)]]
esp = [(x + 0.004, y, z) for x, y, z in esp]
tubo(F, 'cable', [(0.004, 1.392, 0.0)] + esp + [(-0.020, 0.86, 0.022), (-0.034, 0.74, 0.030), (-0.022, 0.50, 0.024), (-0.027, 0.25, 0.034), (-0.034, 0.12, 0.060), (-0.070, 0.045, 0.128), (-0.10, 0.006, 0.185), (-0.17, 0.004, 0.27), (-0.13, 0.004, 0.42), (-0.21, 0.004, 0.58), (-0.17, 0.004, 0.78), (-0.20, 0.004, 0.98)], 0.0036, 8, 2)
for y, z in ((0.62, 0.0), (0.30, 0.0)): torno(F, 'negro', -0.006, y, [(0.021, -0.007), (0.0235, -0.006), (0.0235, 0.006), (0.021, 0.007)], 16, 'y')   # cinta aislante

exec(_corte('def junta', 'sc.render.engine = '))
OBJ = {g: junta(g, l) for g, l in GRUPOS.items()}; todos = list(OBJ.values())
sc.world = bpy.data.worlds.new('negro')
bpy.ops.object.select_all(action='SELECT'); bpy.context.view_layer.objects.active = OBJ[F]
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.003, area_weight=0.2); bpy.ops.uv.average_islands_scale()
bm = bmesh.from_edit_mesh(OBJ[F].data); uv = bm.loops.layers.uv.active
for f in bm.faces:
    k = {'esmalte': 2.0, 'dentro': 1.4, 'cable': 0.6}.get(OBJ[F].data.materials[f.material_index].name, 1.0)
    for l in f.loops: l[uv].uv *= k
bmesh.update_edit_mesh(OBJ[F].data); bpy.ops.uv.pack_islands(margin=0.003, rotate=True); bpy.ops.object.mode_set(mode='OBJECT')
print('TRIANGULOS', sum(len(p.vertices) - 2 for o in todos for p in o.data.polygons))
boca = GIRO @ P(0, -0.150, 0); mira = GIRO.to_3x3() @ P(0, -1, 0); print('BOMBILLA', [round(v, 4) for v in boca], 'MIRA', [round(v, 4) for v in mira])
exec(_corte("sc.render.engine = 'CYCLES'", '# ------------------------------------------------------------------ Vistas').replace("'cuadro_' +", "'lampara_' +").replace("'cuadro.fbx'", "'lampara.fbx'").replace("new('cuadro')", "new('lampara')"))

# ------------------------------------------------------------------ Vistas: en un rincón, encendida
q = bpy.data.materials.new('luz'); q.use_nodes = True; b = q.node_tree.nodes['Principled BSDF']; b.inputs['Emission Color'].default_value = (1, 0.62, 0.28, 1); b.inputs['Emission Strength'].default_value = 25; OBJ[BOMBILLA].data.materials[0] = q
for loc, rot, c in (((0, 0, 0), (0, 0, 0), (0.10, 0.085, 0.07, 1)), ((0, 0.85, 0), (math.radians(90), 0, 0), (0.30, 0.27, 0.19, 1))):
    bpy.ops.mesh.primitive_plane_add(size=8, location=loc, rotation=rot); w = bpy.context.object; wm = bpy.data.materials.new('p'); wm.use_nodes = True
    wm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = c; wm.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = 0.85; w.data.materials.append(wm)
def luz(tipo, pos, a, e, tam, c):
    l = bpy.data.lights.new('l', tipo); l.energy = e; l.color = c; o = bpy.data.objects.new('l', l); sc.collection.objects.link(o); o.location = pos; o.rotation_euler = (Vector(a) - Vector(pos)).to_track_quat('-Z', 'Y').to_euler()
    if tipo == 'AREA': l.size = tam
    return o
luz('AREA', (-1.6, -1.8, 2.2), (0, 0, 0.8), 45, 0.8, (1, 0.86, 0.68)); luz('AREA', (1.8, -1.0, 1.2), (0, 0, 0.9), 10, 0.8, (0.7, 0.8, 1))
sc.world = bpy.data.worlds.new('w'); sc.world.use_nodes = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0.02, 0.02, 0.02, 1)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cy.samples = 48; cy.use_denoising = True
for n, p, d, f, rx, ry in (('vista_entera', (0.25, -2.6, 1.15), (0.10, 0, 0.78), 42, 900, 1200), ('vista_pantalla', (0.55, -0.85, 1.42), (0.22, 0, 1.40), 36, 1200, 900), ('vista_pie', (0.40, -0.75, 0.55), (0, 0, 0.12), 34, 1200, 900)):
    sc.render.resolution_x, sc.render.resolution_y = rx, ry; cam.location = p; cam.rotation_euler = (Vector(d) - cam.location).to_track_quat('-Z', 'Y').to_euler(); cam.data.angle = math.radians(f)
    sc.render.filepath = os.path.join(OUT, n + '.png'); bpy.ops.render.render(write_still=True)
print('LISTO')
