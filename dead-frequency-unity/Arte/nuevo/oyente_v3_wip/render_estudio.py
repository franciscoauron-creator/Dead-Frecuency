# Renders de estudio del montaje de El Oyente v3 (a medias): luz clara, fondo gris medio. No guarda el .blend.
import bpy, os, math
import numpy as np
from mathutils import Vector as V
D = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\oyente_v3_wip'
bpy.ops.wm.open_mainfile(filepath=os.path.join(D, 'oyente_v3_montaje.blend'))
sc = bpy.context.scene; col = sc.collection
for o in [o for o in sc.objects if o.type in ('CAMERA', 'LIGHT')]: bpy.data.objects.remove(o, do_unlink=True)
eng = [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in eng else 'BLENDER_EEVEE_NEXT'
sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = -0.2
w = sc.world or bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs['Color'].default_value = (0.21, 0.21, 0.22, 1)
w.node_tree.nodes['Background'].inputs['Strength'].default_value = 1.0
# suelo gris
bpy.ops.mesh.primitive_plane_add(size=20, location=(0, 0, 0))
fl = bpy.context.object; m = bpy.data.materials.new('suelo_gris'); m.use_nodes = True
m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.25, 0.25, 0.26, 1)
fl.data.materials.append(m)
def light(name, loc, energy, size, color=(1, 1, 1), target=(-0.3, 0, 1.1)):
    ld = bpy.data.lights.new(name, 'AREA'); ld.energy = energy; ld.size = size; ld.color = color
    lo = bpy.data.objects.new(name, ld); col.objects.link(lo); lo.location = loc
    lo.rotation_euler = (V(target) - V(loc)).to_track_quat('-Z', 'Y').to_euler()
light('clave', (-2.5, -3.5, 3.2), 1500, 3.0, (1, 0.97, 0.92))
light('relleno', (3.0, -3.0, 1.6), 800, 3.0, (0.92, 0.95, 1))
light('contra', (1.0, 3.5, 3.0), 900, 2.5)
light('arriba', (-0.3, -0.5, 4.5), 500, 4.0)
cd = bpy.data.cameras.new('cam'); cam = bpy.data.objects.new('cam', cd); col.objects.link(cam); sc.camera = cam
sc.render.resolution_x = 1280; sc.render.resolution_y = 1280
# cabeza: centro de las piezas por encima de 1,8 m
pz = bpy.data.objects.get('oyente_v3_piezas')
hc = V((-0.17, -0.085, 1.73))   # centro de la caja de la cabeza
print('[estudio] cabeza en', tuple(round(x, 2) for x in hc))
shots = (('frente', 50, V((-0.35, -5.8, 1.15)), V((-0.35, 0, 1.05))),
         ('34', 50, V((-3.6, -4.4, 1.5)), V((-0.35, 0, 1.05))),
         ('cabeza', 85, hc + V((-0.55, -1.25, 0.12)), hc),
         ('cara', 85, hc + V((0.0, -1.35, 0.05)), hc))
for nm, lens, loc, tgt in shots:
    cd.lens = lens; cam.location = loc
    cam.rotation_euler = (tgt - loc).to_track_quat('-Z', 'Y').to_euler()
    if nm == 'cabeza': light('cabeza_clave', hc + V((-0.9, -1.2, 0.8)), 120, 0.8, target=tuple(hc))
    sc.render.filepath = os.path.join(D, 'render_%s.png' % nm)
    bpy.ops.render.render(write_still=True)
print('[estudio] OK')
