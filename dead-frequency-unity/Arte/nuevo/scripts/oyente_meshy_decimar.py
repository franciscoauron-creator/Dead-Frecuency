# Aligera El Oyente de Meshy para el juego (04-12-2026): abre oyente_meshy.blend, cuenta triángulos, aplica un
# Decimate (colapso) a ~60 mil triángulos conservando los grupos de vértices del rig, y exporta oyente_meshy.fbx
# con los mismos ajustes que oyente_meshy_rig.py. No guarda el .blend (el original queda intacto).
import bpy, os
D = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\oyente_meshy'
bpy.ops.wm.open_mainfile(filepath=os.path.join(D, 'oyente_meshy.blend'))
TARGET = 60000
arm = None; bodies = []
for o in bpy.data.objects:
    if o.type == 'ARMATURE': arm = o
    if o.type != 'MESH' or not any(m.type == 'ARMATURE' for m in o.modifiers): continue
    bodies.append(o)
    me = o.data
    me.calc_loop_triangles()
    tris = len(me.loop_triangles)
    print(f'[decimar] {o.name}: {tris} triangulos, {len(me.vertices)} vertices')
    if tris <= TARGET: continue
    bpy.context.view_layer.objects.active = o
    mod = o.modifiers.new('decimar', 'DECIMATE')
    mod.ratio = TARGET / tris
    mod.use_collapse_triangulate = True
    with bpy.context.temp_override(object=o, active_object=o):
        bpy.ops.object.modifier_move_to_index(modifier=mod.name, index=0)
        bpy.ops.object.modifier_apply(modifier=mod.name)
    me.calc_loop_triangles()
    nw = sum(1 for v in me.vertices if not any(g.weight > 0.001 for g in v.groups))
    print(f'[decimar] {o.name}: ahora {len(me.loop_triangles)} triangulos, {nw} vertices sin peso')

for o in bpy.context.scene.objects: o.select_set(o == arm or o in bodies)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=os.path.join(D, 'oyente_meshy.fbx'), use_selection=True,
                         object_types={'ARMATURE', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', bake_space_transform=True, use_mesh_modifiers=False,
                         add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',
                         use_armature_deform_only=False, bake_anim=False, mesh_smooth_type='FACE',
                         path_mode='COPY', embed_textures=False)
print('[decimar] FBX OK')
