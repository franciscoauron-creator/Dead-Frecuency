# El Oyente v3 · paso 2: hornea las piezas (cabeza de radio, brazo corto, vértebras, cables) a un atlas PBR
# y exporta el FBX con el rig de 33 huesos para Unity.
#   blender -b --factory-startup --python oyente_v3_export.py
# Entrada: oyente_v3_wip/oyente_v3_montaje.blend (lo crea oyente_v3.py --solo-montaje)
# Salida:  Arte/nuevo/oyente_v3/ oyente_v3.fbx, oyente_v3_tex.png (cuerpo), oyente_v3_piezas_base.png,
#          oyente_v3_piezas_mask.png (HDRP: R metal, G oclusión, B detalle, A suavidad), oyente_v3.blend, render_pose.png
import bpy, os, shutil, math
import numpy as np
from mathutils import Vector as V

WIP = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\oyente_v3_wip'
OUT = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\oyente_v3'
MESHY = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\oyente_meshy'
RES = 2048
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=os.path.join(WIP, 'oyente_v3_montaje.blend'))
sc = bpy.context.scene
rig = bpy.data.objects['oyente_rig']; body = bpy.data.objects['oyente_v3']; pz = bpy.data.objects['oyente_v3_piezas']
bones = {b.name for b in rig.data.bones}
print('[exp] huesos', len(bones), 'grupos piezas sin hueso:', [g.name for g in pz.vertex_groups if g.name not in bones])

def only(ob):
    bpy.ops.object.mode_set(mode='OBJECT') if bpy.context.object and bpy.context.object.mode != 'OBJECT' else None
    for o in sc.objects: o.select_set(False)
    ob.select_set(True); bpy.context.view_layer.objects.active = ob

# ---------------------------------------------------------------- UV de las piezas
only(pz)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.004, area_weight=0.0, scale_to_bounds=False)
bpy.ops.object.mode_set(mode='OBJECT')
print('[exp] UV piezas OK')

# ---------------------------------------------------------------- horneado (Cycles)
sc.render.engine = 'CYCLES'; sc.cycles.samples = 4; sc.cycles.device = 'CPU'
bk = sc.render.bake; bk.margin = 6; bk.use_clear = True; bk.target = 'IMAGE_TEXTURES'
def new_img(n, color=(0, 0, 0, 1), data=False):
    im = bpy.data.images.new(n, RES, RES, alpha=False, float_buffer=False)
    im.generated_color = color
    if data: im.colorspace_settings.name = 'Non-Color'
    return im
def target(im):
    for m in pz.data.materials:
        nt = m.node_tree
        n = nt.nodes.get('BAKE_T') or nt.nodes.new('ShaderNodeTexImage'); n.name = 'BAKE_T'
        n.image = im; nt.nodes.active = n
only(pz)
img_base = new_img('piezas_base'); target(img_base)
bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'}); print('[exp] base OK')
img_rough = new_img('piezas_rough', data=True); target(img_rough)
bpy.ops.object.bake(type='ROUGHNESS'); print('[exp] rugosidad OK')
# metal: se lleva el valor «Metallic» a la emisión y se hornea EMIT
for m in pz.data.materials:
    nt = m.node_tree; p = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    for l in list(p.inputs['Emission Color'].links): nt.links.remove(l)
    met = p.inputs['Metallic']
    if met.is_linked: nt.links.new(met.links[0].from_socket, p.inputs['Emission Color'])
    else: p.inputs['Emission Color'].default_value = (met.default_value,) * 3 + (1,)
    p.inputs['Emission Strength'].default_value = 1.0
img_met = new_img('piezas_metal', data=True); target(img_met)
bpy.ops.object.bake(type='EMIT'); print('[exp] metal OK')

def px(im): return np.array(im.pixels[:], dtype=np.float32).reshape(RES, RES, 4)
B = px(img_base); R = px(img_rough); M = px(img_met)
def save(arr, name, data):
    im = bpy.data.images.new(name, RES, RES, alpha=True)
    if data: im.colorspace_settings.name = 'Non-Color'
    im.pixels[:] = arr.ravel(); im.filepath_raw = os.path.join(OUT, name + '.png'); im.file_format = 'PNG'; im.save()
    return im
B[..., 3] = 1.0
mask = np.zeros_like(B); mask[..., 0] = M[..., 0]; mask[..., 1] = 1.0; mask[..., 2] = 0.0; mask[..., 3] = 1.0 - R[..., 0]
im_b = save(B, 'oyente_v3_piezas_base', False); im_m = save(mask, 'oyente_v3_piezas_mask', True)
print('[exp] atlas guardado; metal medio %.3f suavidad media %.3f' % (M[..., 0].mean(), mask[..., 3].mean()))

# ---------------------------------------------------------------- un solo material para las piezas
mat = bpy.data.materials.new('MAT_oyente_v3_piezas'); mat.use_nodes = True
nt = mat.node_tree; p = nt.nodes['Principled BSDF']
tb = nt.nodes.new('ShaderNodeTexImage'); tb.image = im_b; nt.links.new(tb.outputs['Color'], p.inputs['Base Color'])
tr = nt.nodes.new('ShaderNodeTexImage'); tr.image = bpy.data.images.load(os.path.join(OUT, 'oyente_v3_piezas_mask.png')); tr.image.colorspace_settings.name = 'Non-Color'
sep = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(tr.outputs['Color'], sep.inputs['Color'])
nt.links.new(sep.outputs['Red'], p.inputs['Metallic'])
inv = nt.nodes.new('ShaderNodeMath'); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1.0
nt.links.new(tr.outputs['Alpha'], inv.inputs[1]); nt.links.new(inv.outputs['Value'], p.inputs['Roughness'])
pz.data.materials.clear(); pz.data.materials.append(mat)
for f in pz.data.polygons: f.material_index = 0

# ---------------------------------------------------------------- piezas al rig
only(pz)
pz.parent = rig; pz.matrix_parent_inverse = rig.matrix_world.inverted()
if not any(m.type == 'ARMATURE' for m in pz.modifiers):
    am = pz.modifiers.new('Armature', 'ARMATURE'); am.object = rig
body.data.materials[0].name = 'MAT_oyente_v3_cuerpo'
shutil.copyfile(os.path.join(MESHY, 'oyente_meshy_tex.png'), os.path.join(OUT, 'oyente_v3_tex.png'))

# ---------------------------------------------------------------- FBX
for o in sc.objects: o.select_set(o in (rig, body, pz))
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'oyente_v3.fbx'), use_selection=True,
                         object_types={'ARMATURE', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', bake_space_transform=True, use_mesh_modifiers=False,
                         add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',
                         use_armature_deform_only=False, bake_anim=False, mesh_smooth_type='FACE',
                         path_mode='COPY', embed_textures=False)
print('[exp] FBX OK')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, 'oyente_v3.blend'))

# ---------------------------------------------------------------- prueba de pose (revisa los pesos)
only(rig); bpy.ops.object.mode_set(mode='POSE')
def rot(n, axis, deg):
    pb = rig.pose.bones.get(n)
    if pb: pb.rotation_mode = 'XYZ'; setattr(pb.rotation_euler, axis, math.radians(deg))
rot('lumbar_01', 'x', 14); rot('lumbar_02', 'x', 14); rot('spine_02', 'z', 12)
rot('arm_short_L_01', 'x', -35); rot('arm_short_L_02', 'x', -40); rot('head', 'z', 20)
rot('leg_L_shin', 'x', 25); rot('arm_long_03', 'x', 15)
for c in 'ABCD': rot('cable_%s_01' % c, 'z', 35); rot('cable_%s_02' % c, 'z', 25)
bpy.ops.object.mode_set(mode='OBJECT')
sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
cam = sc.camera
if cam is None:
    cd = bpy.data.cameras.new('cam'); cam = bpy.data.objects.new('cam', cd); sc.collection.objects.link(cam); sc.camera = cam
cam.data.lens = 50; cam.location = V((-3.6, -4.4, 1.5))
cam.rotation_euler = (V((-0.35, 0, 1.05)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
sc.render.resolution_x = sc.render.resolution_y = 1024
sc.render.filepath = os.path.join(OUT, 'render_pose.png'); bpy.ops.render.render(write_still=True)
print('[exp] FIN')
