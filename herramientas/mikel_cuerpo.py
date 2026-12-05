# Parte de abajo del cuerpo de Mikel para la primera persona (se ve al mirar hacia abajo), de meshy_modelos/mikel_meshy.glb.
# blender -b -P mikel_cuerpo.py -- [--test]   [blender = herramientas\blender.ps1 -> Blender 5.x]
# Corta de la cintura (algo por debajo del pecho) a los pies, sin los brazos, y le pone un esqueleto sencillo para andar:
# cadera > muslo > espinilla > pie, por pierna. Pies en z=0, frente -Y; marcas «frente» y «arriba» para orientarlo en Unity.
# Salida: Assets/Resources/Props/mikel_piernas.fbx
import bpy, bmesh, sys, os, math
from mathutils import Vector as V

MESHY = r'D:\Juego de cloud\meshy_modelos'
OUT = r'D:\Juego de cloud\dead-frequency-unity\Assets\Resources\Props\mikel_piernas.fbx'
TEST = '--test' in sys.argv
HEIGHT = 1.74
CUT = 0.97           # altura del corte: por la cintura (el pecho cortado se veía fusionado y estirado)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(MESHY, 'mikel_meshy.glb'))
meshes = [o for o in bpy.data.objects if o.type == 'MESH']
bpy.ops.object.select_all(action='DESELECT')
for o in meshes:
    o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
if len(meshes) > 1:
    bpy.ops.object.join()
body = bpy.context.view_layer.objects.active
body.parent = None
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
for o in list(bpy.data.objects):
    if o != body:
        bpy.data.objects.remove(o, do_unlink=True)
vs = [v.co for v in body.data.vertices]
lo = V((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
hi = V((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
s = HEIGHT / (hi.z - lo.z)
off = V(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
for v in body.data.vertices:
    v.co = (v.co - off) * s
body.data.update()

# Fuera lo de arriba del corte y los brazos (en la pose A cuelgan por fuera de la cadera).
bm = bmesh.new()
bm.from_mesh(body.data)
def arm(p):
    return abs(p.x) > 0.22 and p.z > 0.68
gone = [f for f in bm.faces if any(v.co.z > CUT or arm(v.co) for v in f.verts)]
bmesh.ops.delete(bm, geom=gone, context='FACES')
bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
# Tapar los huecos del corte (pecho y hombros): al mirar abajo no se ve el cuerpo por dentro.
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)   # el GLB trae los vértices partidos en cada costura de UV
cut_edges = [e for e in bm.edges if e.is_boundary]           # tras unir costuras solo quedan los bordes del corte
cap = bmesh.ops.triangle_fill(bm, edges=cut_edges, use_beauty=True, use_dissolve=False)['geom']
cap = [g for g in cap if isinstance(g, bmesh.types.BMFace)]
# La tapa, del color de la sudadera (UV de una cara del costado del torso): desde arriba se ve como tu propio pecho.
uvl = bm.loops.layers.uv.active
print('[CUERPO] tapa:', len(cap), 'caras; bordes abiertos que quedan:', sum(1 for e in bm.edges if e.is_boundary), 'uv', uvl)
if uvl is not None:
    side_f = min((f for f in bm.faces if f not in cap), key=lambda f: abs(f.calc_center_median().z - 1.05) + abs(abs(f.calc_center_median().x) - 0.19) * 2)
    hood_uv = side_f.loops[0][uvl].uv.copy()
    for f in cap:
        for l in f.loops:
            l[uvl].uv = hood_uv
bm.to_mesh(body.data)
bm.free()
body.name = body.data.name = 'mikel_piernas'
P = [v.co.copy() for v in body.data.vertices]

# Articulaciones medidas en la malla: rodilla y tobillo a alturas típicas; centro de cada pierna en x.
def leg_x(sign, z0, z1):
    xs = [p.x for p in P if z0 < p.z < z1 and p.x * sign > 0.02]
    return sum(xs) / max(1, len(xs))
J = {}
for side, sign in (('R', -1), ('L', 1)):
    hx, kx, ax = leg_x(sign, 0.80, 0.90), leg_x(sign, 0.45, 0.55), leg_x(sign, 0.08, 0.14)
    ys = [p.y for p in P if 0.45 < p.z < 0.55 and p.x * sign > 0.02]
    ky = sum(ys) / max(1, len(ys))
    J[side] = {'hip': V((hx, ky, 0.90)), 'knee': V((kx, ky, 0.50)), 'ankle': V((ax, ky + 0.02, 0.09)),
               'toe': V((ax, ky - 0.13, 0.03))}

arm_d = bpy.data.armatures.new('rig_piernas')
rig = bpy.data.objects.new('rig_piernas', arm_d)
bpy.context.scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='EDIT')
hips = arm_d.edit_bones.new('cadera')
hips.head, hips.tail = V((0, J['R']['hip'].y, 0.95)), V((0, J['R']['hip'].y, CUT))
for side in ('R', 'L'):
    j = J[side]
    th = arm_d.edit_bones.new('muslo.' + side); th.head, th.tail = j['hip'], j['knee']; th.parent = hips
    sh = arm_d.edit_bones.new('espinilla.' + side); sh.head, sh.tail = j['knee'], j['ankle']; sh.parent = th
    ft = arm_d.edit_bones.new('pie.' + side); ft.head, ft.tail = j['ankle'], j['toe']; ft.parent = sh
    for b in (th, sh, ft):
        b.align_roll(V((1, 0, 0)))
bpy.ops.object.mode_set(mode='OBJECT')

# Pesos por altura y lado, con pasos suaves en cadera, rodilla y tobillo.
def sm(e0, e1, x):
    t = max(0.0, min(1.0, (x - e0) / (e1 - e0)))
    return t * t * (3 - 2 * t)
groups = {n: body.vertex_groups.new(name=n) for n in ['cadera'] + [f'{b}.{s}' for b in ('muslo', 'espinilla', 'pie') for s in ('R', 'L')]}
for i, p in enumerate(P):
    side = 'R' if p.x < 0 else 'L'
    w_hip = sm(0.80, 0.95, p.z)                       # arriba de la cadera: con la cadera
    w_shin = 1 - sm(0.44, 0.56, p.z)                  # por debajo de la rodilla
    w_foot = 1 - sm(0.06, 0.14, p.z)                  # por debajo del tobillo
    w = {'cadera': w_hip}
    rest = 1 - w_hip
    w['pie.' + side] = rest * w_foot
    w['espinilla.' + side] = rest * (1 - w_foot) * w_shin
    w['muslo.' + side] = rest * (1 - w_foot) * (1 - w_shin)
    for n, x in w.items():
        if x > 1e-4:
            groups[n].add([i], x, 'REPLACE')
body.parent = rig
md = body.modifiers.new('Armature', 'ARMATURE')
md.object = rig

marks = []
for name, p in (('frente', V((0, -0.2, 0))), ('arriba', V((0, 0, 0.2)))):
    e = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(e)
    e.location = p
    marks.append(e)
print('[CUERPO]', len(P), 'vértices; rodilla R', J['R']['knee'], 'tobillo R', J['R']['ankle'])

if TEST:
    pb = rig.pose.bones
    for b in pb:
        b.rotation_mode = 'XYZ'
    pb['muslo.R'].rotation_euler = (math.radians(-30), 0, 0)
    pb['espinilla.R'].rotation_euler = (math.radians(45), 0, 0)
    pb['muslo.L'].rotation_euler = (math.radians(20), 0, 0)
    sc = bpy.context.scene
    for eng in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT'):
        try:
            sc.render.engine = eng
            break
        except TypeError:
            pass
    sc.render.resolution_x, sc.render.resolution_y = 900, 900
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.location = V((1.6, -1.8, 0.8))
    cam.rotation_euler = (V((0, 0, 0.55)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); sc.collection.objects.link(l); l.data.energy = 4
    l.rotation_euler = (math.radians(50), 0, math.radians(30))
    sc.render.filepath = os.path.join(MESHY, 'mikel_piernas_test.png')
    bpy.ops.render.render(write_still=True)
    for b in pb:
        b.rotation_euler = (0, 0, 0)
    bpy.context.view_layer.update()

bpy.ops.object.select_all(action='DESELECT')
for o in [body, rig] + marks:
    o.select_set(True)
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, object_types={'MESH', 'EMPTY', 'ARMATURE'}, apply_unit_scale=True,
                         add_leaf_bones=False, bake_anim=False, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                         mesh_smooth_type='FACE')
print('[CUERPO] exportado', OUT)
