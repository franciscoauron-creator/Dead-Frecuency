# Sonda (04-12-2026): importa el FBX de Meshy de El Oyente, mide y hace 3 vistas rápidas sin tocar nada más.
import bpy, os, sys, math
from mathutils import Vector
D = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\oyente_meshy'
SRC = os.path.join(D, 'original', 'Meshy_AI_horror_creature_mesh_20261203_texture.fbx')
OUT = os.path.join(D, 'sonda'); os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SRC)
sc = bpy.context.scene
for o in sc.objects:
    print('OBJ', o.type, o.name, tuple(round(v, 3) for v in o.dimensions), 'rot', tuple(round(v, 2) for v in o.rotation_euler), 'scale', tuple(round(v, 3) for v in o.scale))
    if o.type == 'MESH':
        print('  verts', len(o.data.vertices), 'polys', len(o.data.polygons), 'mats', [m.name for m in o.data.materials if m], 'uv', len(o.data.uv_layers))
meshes = [o for o in sc.objects if o.type == 'MESH']
bpy.context.view_layer.update()
pts = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
print('BBOX min', tuple(round(v, 3) for v in mn), 'max', tuple(round(v, 3) for v in mx))
cen = (mn + mx) / 2; size = max(mx - mn)
# render
sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
sc.render.resolution_x = sc.render.resolution_y = 640
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs['Color'].default_value = (0.35, 0.35, 0.38, 1)
cd = bpy.data.cameras.new('c'); cd.type = 'ORTHO'; cd.ortho_scale = size * 1.15
cam = bpy.data.objects.new('c', cd); sc.collection.objects.link(cam); sc.camera = cam
for name, d in (('frente_menosY', Vector((0, -1, 0))), ('lado_X', Vector((1, 0, 0))), ('arriba', Vector((0, -0.01, 1))), ('detras_Y', Vector((0, 1, 0)))):
    cam.location = cen + d * size * 3
    cam.rotation_euler = (cen - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(OUT, name + '.png')
    bpy.ops.render.render(write_still=True)
print('FIN')
