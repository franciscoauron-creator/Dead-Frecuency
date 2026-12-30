# El Operador (29-12-2026): prepara para el juego el modelo que hizo fran con Meshy (Arte/nuevo/operador/meshy/operador_fran.fbx).
# blender -b -P operador_meshy.py -- <fbx de fran> <carpeta de salida>
#  · origen entre los pies · el piloto rojo, que flotaba, se apoya en la cámara y lleva su propio material («piloto»)
#  · huesos nuevos para lo que se mueve solo: carrete_a, carrete_b, manivela, ojo, piloto (piezas rígidas)
#  · texturas fuera del fbx y máscara de HDRP (R metal, G oclusión, A suavidad)
import bpy, sys, os, math, numpy as np
from mathutils import Vector as V, Matrix
SRC, OUT = sys.argv[sys.argv.index('--') + 1:][:2]; os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=SRC); sc = bpy.context.scene
rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); o = next(o for o in bpy.data.objects if o.type == 'MESH')
for a in list(bpy.data.actions): bpy.data.actions.remove(a)
for ob in (rig, o):
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
me = o.data; C = V((-0.075, -0.09, 0))
key, ids = {}, []
for v in me.vertices: ids.append(key.setdefault(tuple(round(x, 4) for x in v.co), len(key)))
par = list(range(len(key)))
def raiz(a):
    while par[a] != a: par[a] = par[par[a]]; a = par[a]
    return a
for e in me.edges: par[raiz(ids[e.vertices[0]])] = raiz(ids[e.vertices[1]])
islas = {}
for v in me.vertices: islas.setdefault(raiz(ids[v.index]), []).append(v)
def caja(vs): return V([min(v.co[i] for v in vs) for i in range(3)]), V([max(v.co[i] for v in vs) for i in range(3)])
def busca(lo, hi, n):
    r = [vs for vs in islas.values() if all(abs(a - b) < 0.004 for a, b in zip((*caja(vs)[0], *caja(vs)[1]), (*lo, *hi)))]
    assert len(r) == 1, (lo, hi, len(r)); assert len(r[0]) == n; return r[0]
P = {
    'carrete_a': busca((.057, -.292, 1.653), (.061, -.05, 1.9), 78) + busca((.1, -.292, 1.653), (.105, -.05, 1.9), 78),
    'carrete_b': busca((.057, -.032, 1.673), (.061, .169, 1.872), 76) + busca((.101, -.032, 1.673), (.105, .169, 1.872), 76),
    'ojo': busca((.019, -.418, 1.435), (.149, -.333, 1.557), 57), 'piloto': busca((.057, -.293, 1.605), (.098, -.252, 1.646), 42),
}
caja_man = busca((-.588, -.072, .698), (-.339, .126, .883), 188)
puno = [v.co for v in caja_man if v.co.x < -0.525]                        # el puño da la dirección del eje
c = sum(puno, V()) / len(puno); A = np.array([p - c for p in puno]); eje = V(np.linalg.svd(A)[2][0]); eje = eje if eje.x < 0 else -eje
CUBO = V((-.437, .049, .805))
P['manivela'] = [v for v in caja_man if (v.co - CUBO).dot(eje) > 0.004 and ((v.co - CUBO) - eje * (v.co - CUBO).dot(eje)).length < 0.018 or v.co.x < -0.475]
print('[OP] eje de la manivela', tuple(round(x, 3) for x in eje), len(P['manivela']), 'vértices')
IDX = {k: [v.index for v in vs] for k, vs in P.items()}; IDX_CAJA = {v.index for v in caja_man}   # las referencias a vértices caducan al tocar los pesos
sitio = V((.012, -.186, 1.612)); m0 = sum(caja(P['piloto']), V()) / 2
for v in P['piloto']: v.co += sitio - m0
piv = {k: sum(caja(vs), V()) / 2 for k, vs in P.items()}; piv['manivela'] = CUBO; piv['piloto'] = sitio
dire = {'manivela': eje, 'ojo': V((0, -1, 0)), 'piloto': V((0, -1, 0))}
bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode='EDIT'); eb = rig.data.edit_bones
for k in P:
    b = eb.new(k); b.head = piv[k]; b.tail = piv[k] + dire.get(k, V((0, 0, 1))) * 0.06; b.parent = eb['RightHand' if k == 'manivela' else 'Head']
bpy.ops.object.mode_set(mode='OBJECT')
for k, vs in P.items():
    i = IDX[k]
    for g in o.vertex_groups: g.remove(i)
    o.vertex_groups.new(name=k).add(i, 1.0, 'REPLACE')
i = IDX_CAJA - set(IDX['manivela'])         # la caja de la manivela, rígida con la mano
for g in o.vertex_groups: g.remove(list(i))
o.vertex_groups['RightHand'].add(list(i), 1.0, 'REPLACE')
cab = [v.index for v in me.vertices if sum(q.weight for q in v.groups if o.vertex_groups[q.group].name in ('Head', 'headfront')) > .8]   # y la cámara con la cabeza
for g in o.vertex_groups: g.remove(cab)
o.vertex_groups['Head'].add(cab, 1.0, 'REPLACE')
pil = bpy.data.materials.new('piloto'); me.materials[0].name = 'operador'; me.materials.append(pil); s = set(IDX['piloto'])
# Meshy lo exporta con normales planas (se le ven las facetas): suaves, con arista viva a partir de 60 grados
if 'custom_normal' in me.attributes: me.attributes.remove(me.attributes['custom_normal'])
import bmesh
bm = bmesh.new(); bm.from_mesh(me)
for f in bm.faces: f.smooth = True; f.material_index = 1 if f.verts[0].index in s else 0
for e in bm.edges: e.smooth = not (len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(60))
bm.to_mesh(me); bm.free(); me.update()
print('[OP] caras del piloto', sum(p.material_index == 1 for p in me.polygons), 'de', len(s), 'vértices')
for ob in (rig, o): ob.data.transform(Matrix.Translation(C))
rig.name = 'operador_rig'; o.name = me.name = 'operador'
# texturas
px = {}
for im in bpy.data.images:
    k = {'texture_0.png': 'base', 'texture_0_normal.png': 'normal', 'texture_0_metallic.png': 'metal', 'texture_0_roughness.png': 'rough'}.get(im.name)
    if k in ('base', 'normal'): open(os.path.join(OUT, f'operador_{k}.png'), 'wb').write(im.packed_file.data)
    elif k: a = np.zeros(im.size[0] * im.size[1] * 4, np.float32); im.pixels.foreach_get(a); px[k] = a.reshape(-1, 4)[:, 0]; T = tuple(im.size)
mk = np.ones((T[0] * T[1], 4), np.float32); mk[:, 0] = px['metal']; mk[:, 2] = 0; mk[:, 3] = 1 - px['rough']
im = bpy.data.images.new('mask', *T, alpha=True); im.colorspace_settings.name = 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'; im.pixels.foreach_set(mk.ravel()); im.filepath_raw = os.path.join(OUT, 'operador_mask.png'); im.file_format = 'PNG'; im.save()
print('[OP] metal medio', float(px['metal'].mean()), 'rugosidad media', float(px['rough'].mean()))
bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'operador.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                         add_leaf_bones=False, use_armature_deform_only=False, bake_anim=False, mesh_smooth_type='OFF', primary_bone_axis='Y', secondary_bone_axis='X', path_mode='STRIP', embed_textures=False)
# postura de prueba: todo lo que se mueve, movido
p = pil; p.use_nodes = True; b = next(n for n in p.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Emission Color'].default_value = (1, .03, .02, 1); b.inputs['Emission Strength'].default_value = 8
bpy.context.view_layer.objects.active = rig
def gira(n, eje_, g):
    b = rig.pose.bones[n]; m = b.matrix.copy(); t = m.to_translation(); b.matrix = Matrix.Translation(t) @ Matrix.Rotation(math.radians(g), 4, eje_) @ Matrix.Translation(-t) @ m; bpy.context.view_layer.update()
sc.render.engine = 'CYCLES'; sc.cycles.samples = 16; sc.cycles.use_denoising = True; w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (.35, .36, .38, 1); L = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); L.data.energy = 3; L.rotation_euler = (.9, 0, .9); sc.collection.objects.link(L)
def foto(n, d, z, esc):
    cam = bpy.data.objects.new(n, bpy.data.cameras.new(n)); cam.data.type = 'ORTHO'; cam.data.ortho_scale = esc; sc.collection.objects.link(cam); cam.location = V((0, -.15, z)) + V(d).normalized() * 5; cam.rotation_euler = (-V(d)).to_track_quat('-Z', 'Y').to_euler(); sc.camera = cam
    sc.render.resolution_x, sc.render.resolution_y = 600, 800; sc.render.filepath = os.path.join(OUT, n + '.png'); bpy.ops.render.render(write_still=True)
foto('p_reposo', (.7, -1, .15), 1, 2.3); foto('p_piloto', (.5, -1, .5), 1.6, .8)
for n, e, g in (('Head', 'Z', 55), ('carrete_a', 'X', 40), ('manivela', eje, 180), ('ojo', 'Z', 25), ('LeftUpperArm', 'X', -50), ('LeftUpperLeg', 'X', -25), ('LeftLowerLeg', 'X', 30), ('RightUpperLeg', 'X', 20), ('Chest', 'X', 8)): gira(n, e, g)
foto('p_pose', (.7, -1, .15), 1, 2.3)
