# El Oyente · modelo de Meshy (enviado por fran el 04-12-2026) con el rig de 31 huesos de oyente_v2.
# - Escala a 2,10 m con los pies en z=0 y la pelvis en x=0 (como el boceto v2: mira a -Y, Z arriba).
# - Mismos nombres de hueso que oyente_v2 (root, pelvis, spine_01..04, neck, head, arm_long_01..06,
#   arm_short_L_01..03, leg_L/R_thigh/shin/knuckle y los ik_* que no deforman), colocados sobre este modelo.
# - Pesos: calor automático de Blender; si falla, pesos propios por distancia a cada hueso.
# - Exporta oyente_meshy.fbx (mismos ejes que v2) + textura, y renders frente/perfil/3/4 y uno de control con los huesos.
import bpy, bmesh, os, math, sys
import numpy as np
from mathutils import Vector, Matrix
D = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\oyente_meshy'
SRC = os.path.join(D, 'original', 'Meshy_AI_horror_creature_mesh_20261203_texture.fbx')
TEX = os.path.join(D, 'original', 'Meshy_AI_horror_creature_mesh_20261203_texture.png')
SOLO_RIG = '--solo-rig' in sys.argv
V = Vector

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SRC)
sc = bpy.context.scene
body = [o for o in sc.objects if o.type == 'MESH'][0]
for o in list(sc.objects):
    if o != body: bpy.data.objects.remove(o)
body.name = 'oyente_meshy'
# aplicar transformaciones, escalar y recolocar
bpy.context.view_layer.objects.active = body; body.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
P = np.array([tuple(v.co) for v in body.data.vertices])
zmin, zmax = P[:, 2].min(), P[:, 2].max()
s = 2.10 / (zmax - zmin)
# en unidades ya escaladas la pelvis quedaba en x=+0,50, y=+0,02
shift = V((-0.50, -0.02, 0.0))
body.data.transform(Matrix.Translation(shift) @ Matrix.Scale(s, 4) @ Matrix.Translation(V((0, 0, -zmin))))
body.data.update()
print('ESCALA', round(s, 4))

# ------------------------------------------------------------------ esqueleto (posiciones sobre el modelo de Meshy)
B = {}
def bone(n, h, t, parent=None, deform=True):
    B[n] = (V(h), V(t), parent, deform)
bone('root', (0, 0, 0), (0, 0.25, 0), None, False)
bone('pelvis', (0.04, 0.09, 0.92), (0.03, 0.09, 1.06), 'root')
SP = [V((0.03, 0.09, 1.06)), V((-0.02, 0.08, 1.20)), V((-0.07, 0.07, 1.34)), V((-0.14, 0.03, 1.48)), V((-0.20, -0.03, 1.62))]
for i in range(4):
    bone('spine_%02d' % (i + 1), SP[i], SP[i + 1], 'pelvis' if i == 0 else 'spine_%02d' % i)
bone('neck', SP[4], (-0.18, -0.08, 1.74), 'spine_04')
bone('head', (-0.18, -0.08, 1.74), (-0.17, -0.12, 1.98), 'neck')
LA = [V((-0.12, -0.05, 1.62)), V((-0.35, -0.07, 1.76)), V((-0.75, -0.08, 1.84)), V((-1.02, -0.10, 1.60)),
      V((-1.11, -0.17, 1.15)), V((-1.16, -0.28, 0.55)), V((-1.21, -0.42, 0.05))]
for i in range(6):
    bone('arm_long_%02d' % (i + 1), LA[i], LA[i + 1], 'spine_04' if i == 0 else 'arm_long_%02d' % i)
SA = [V((-0.02, -0.12, 1.55)), V((-0.12, -0.20, 1.45)), V((-0.22, -0.15, 1.25)), V((-0.27, -0.08, 1.10))]
for i in range(3):
    bone('arm_short_L_%02d' % (i + 1), SA[i], SA[i + 1], 'spine_04' if i == 0 else 'arm_short_L_%02d' % i)
LL = [V((0.16, 0.07, 0.92)), V((0.21, -0.09, 0.55)), V((0.22, 0.08, 0.12)), V((0.22, 0.03, 0.03))]
LR = [V((-0.18, 0.09, 0.88)), V((-0.29, 0.05, 0.62)), V((-0.28, 0.40, 0.12)), V((-0.30, 0.36, 0.03))]
for side, Pp in (('L', LL), ('R', LR)):
    bone('leg_%s_thigh' % side, Pp[0], Pp[1], 'pelvis')
    bone('leg_%s_shin' % side, Pp[1], Pp[2], 'leg_%s_thigh' % side)
    bone('leg_%s_knuckle' % side, Pp[2], Pp[3], 'leg_%s_shin' % side)
bone('ik_target_foot_L', LL[2], LL[2] + V((0, 0.1, 0)), 'root', False)
bone('ik_target_foot_R', LR[2], LR[2] + V((0, 0.1, 0)), 'root', False)
bone('ik_pole_knee_L', V((0.25, -0.75, 0.55)), V((0.25, -0.85, 0.55)), 'root', False)
bone('ik_pole_knee_R', V((-0.30, -0.70, 0.62)), V((-0.30, -0.80, 0.62)), 'root', False)
bone('ik_target_arm_long', LA[6], LA[6] + V((0, -0.1, 0)), 'root', False)
bone('ik_pole_arm_long', V((-0.95, -0.10, 2.40)), V((-0.95, -0.10, 2.50)), 'root', False)
bone('ik_target_head', V((-0.17, -0.12, 1.98)), V((-0.17, -0.22, 1.98)), 'root', False)
bone('ik_target_look', V((-0.17, -1.6, 1.85)), V((-0.17, -1.7, 1.85)), 'root', False)
print('HUESOS', len(B))

ad = bpy.data.armatures.new('oyente_rig')
arm = bpy.data.objects.new('oyente_rig', ad)
sc.collection.objects.link(arm)
bpy.context.view_layer.objects.active = arm
for o in sc.objects: o.select_set(o == arm)
bpy.ops.object.mode_set(mode='EDIT')
eb = {}
for n, (h, t, par, de) in B.items():
    b = ad.edit_bones.new(n); b.head = h; b.tail = t; b.use_deform = de; eb[n] = b
for n, (h, t, par, de) in B.items():
    if par:
        eb[n].parent = eb[par]
        eb[n].use_connect = (eb[par].tail - eb[n].head).length < 1e-4 and not n.startswith('ik_')
bpy.ops.object.mode_set(mode='OBJECT')

# ------------------------------------------------------------------ pesos
def custom_weights():
    deform = [n for n, b in B.items() if b[3]]
    Pv = np.array([tuple(v.co) for v in body.data.vertices])
    D2 = np.zeros((len(Pv), len(deform)))
    for j, n in enumerate(deform):
        h = np.array(B[n][0]); t = np.array(B[n][1]); d = t - h; L2 = max(d @ d, 1e-9)
        u = np.clip(((Pv - h) @ d) / L2, 0, 1)
        q = h + u[:, None] * d
        D2[:, j] = np.sum((Pv - q) ** 2, axis=1)
    W = 1.0 / (D2 ** 2 + 1e-7)
    # solo los 3 más cercanos
    idx = np.argsort(D2, axis=1)[:, 3:]
    np.put_along_axis(W, idx, 0.0, axis=1)
    W /= W.sum(axis=1, keepdims=True)
    for g in list(body.vertex_groups): body.vertex_groups.remove(g)
    groups = [body.vertex_groups.new(name=n) for n in deform]
    for vi in range(len(Pv)):
        for j in np.nonzero(W[vi] > 0.01)[0]:
            groups[j].add([vi], float(W[vi, j]), 'REPLACE')
    print('PESOS propios', len(deform), 'huesos')

for o in sc.objects: o.select_set(False)
body.select_set(True); arm.select_set(True); bpy.context.view_layer.objects.active = arm
ok = True
try:
    bpy.ops.object.parent_set(type='ARMATURE_AUTO')
except Exception as e:
    print('CALOR falló', e); ok = False
# comprobar vértices sin peso
unw = sum(1 for v in body.data.vertices if not any(g.weight > 0.001 for g in v.groups))
print('SIN PESO tras calor', unw, 'de', len(body.data.vertices))
if not ok or unw > len(body.data.vertices) * 0.01:
    custom_weights()
    if not body.parent:
        body.parent = arm
    mod = body.modifiers.get('Armature') or body.modifiers.new('Armature', 'ARMATURE')
    mod.object = arm
    unw = sum(1 for v in body.data.vertices if not any(g.weight > 0.001 for g in v.groups))
    print('SIN PESO tras pesos propios', unw)

# material: la textura de Meshy
mat = body.data.materials[0] if body.data.materials else bpy.data.materials.new('MAT_oyente')
mat.name = 'MAT_oyente_meshy'
mat.use_nodes = True
nt = mat.node_tree
bsdf = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None)
img = next((n for n in nt.nodes if n.type == 'TEX_IMAGE'), None)
if img is None or img.image is None:
    img = nt.nodes.new('ShaderNodeTexImage'); img.image = bpy.data.images.load(TEX)
    nt.links.new(img.outputs['Color'], bsdf.inputs['Base Color'])
bsdf.inputs['Roughness'].default_value = 0.62
if not body.data.materials: body.data.materials.append(mat)
print('TEXTURA', img.image.filepath if img.image else None)

# pose de prueba: si el rig deforma bien, agachar la columna y doblar una rodilla no rompe la malla (solo render de control)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(D, 'oyente_meshy.blend'))
for o in sc.objects: o.select_set(o in (arm, body))
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=os.path.join(D, 'oyente_meshy.fbx'), use_selection=True,
                         object_types={'ARMATURE', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', bake_space_transform=True, use_mesh_modifiers=False,
                         add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',
                         use_armature_deform_only=False, bake_anim=False, mesh_smooth_type='FACE',
                         path_mode='COPY', embed_textures=False)
print('FBX OK')
if SOLO_RIG:
    print('FIN'); raise SystemExit

# ------------------------------------------------------------------ renders (mismo estudio oscuro que oyente_v2)
fm = bpy.data.meshes.new('suelo'); bmf = bmesh.new(); bmesh.ops.create_grid(bmf, x_segments=1, y_segments=1, size=12); bmf.to_mesh(fm); bmf.free()
floor = bpy.data.objects.new('suelo_render', fm); sc.collection.objects.link(floor)
fmat = bpy.data.materials.new('MAT_suelo'); fmat.use_nodes = True
fmat.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.012, 0.011, 0.011, 1)
floor.data.materials.append(fmat)
world = bpy.data.worlds.new('mundo'); sc.world = world; world.use_nodes = True
world.node_tree.nodes['Background'].inputs['Color'].default_value = (0.004, 0.004, 0.005, 1)
def light(name, kind, loc, energy, color, size=1.0, target=V((-0.5, -0.3, 1.2))):
    ld = bpy.data.lights.new(name, kind); ld.energy = energy; ld.color = color
    if kind == 'AREA': ld.size = size
    lo = bpy.data.objects.new(name, ld); sc.collection.objects.link(lo); lo.location = loc
    lo.rotation_euler = (target - V(loc)).to_track_quat('-Z', 'Y').to_euler()
light('clave', 'AREA', (-2.5, -3.5, 3.5), 900, (1.0, 0.82, 0.62), 2.0)
light('contra_roja', 'AREA', (1.2, 3.0, 3.2), 700, (0.9, 0.12, 0.08), 1.5, V((-0.3, -0.3, 1.6)))
light('relleno_frio', 'AREA', (3.5, -2.5, 1.2), 220, (0.5, 0.6, 1.0), 3.0)
light('radio_glow', 'POINT', (-0.17, -0.7, 1.9), 25, (1.0, 0.45, 0.15))
for eng in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT'):
    try: sc.render.engine = eng; break
    except TypeError: pass
sc.render.resolution_x = sc.render.resolution_y = 1024
try: sc.eevee.taa_render_samples = 32
except Exception: pass
sc.view_settings.view_transform = 'AgX'
try: sc.view_settings.look = 'AgX - Punchy'
except Exception: pass
cd = bpy.data.cameras.new('cam'); cd.lens = 70
cam = bpy.data.objects.new('cam', cd); sc.collection.objects.link(cam); sc.camera = cam
CEN = V((-0.50, -0.05, 1.04))
def shot(fname, dirv, dist=7.4):
    cam.location = CEN + dirv.normalized() * dist
    cam.rotation_euler = (CEN - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(D, fname)
    bpy.ops.render.render(write_still=True)
    print('RENDER', fname)
arm.hide_render = True
shot('oyente_meshy_frente.png', V((0, -1, 0.08)))
shot('oyente_meshy_perfil.png', V((1, 0, 0.08)))
shot('oyente_meshy_34.png', V((0.75, -0.9, 0.12)))
# pose de prueba del rig (agachado, rodilla doblada, brazo adelantado) para ver que deforma
pb = arm.pose.bones
for n, ang in (('spine_02', 14), ('spine_03', 14), ('spine_04', 12), ('neck', -10)):
    pb[n].rotation_mode = 'XYZ'; pb[n].rotation_euler = (math.radians(ang), 0, 0)
pb['leg_L_thigh'].rotation_mode = 'XYZ'; pb['leg_L_thigh'].rotation_euler = (math.radians(-25), 0, 0)
pb['leg_L_shin'].rotation_mode = 'XYZ'; pb['leg_L_shin'].rotation_euler = (math.radians(35), 0, 0)
pb['arm_long_03'].rotation_mode = 'XYZ'; pb['arm_long_03'].rotation_euler = (0, 0, math.radians(-20))
bpy.context.view_layer.update()
shot('oyente_meshy_pose_prueba.png', V((0.75, -0.9, 0.12)))
print('FIN')
