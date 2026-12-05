# Primeros planos del montaje de El Oyente v3 (pecho, cara, cóccix, brazo mini). No guarda el .blend.
#   blender -b --factory-startup --python render_detalle.py -- [sufijo]
import bpy, os, sys
from mathutils import Vector as V
D = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\oyente_v3_wip'
TAG = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv and len(sys.argv) > sys.argv.index('--') + 1 else ''
bpy.ops.wm.open_mainfile(filepath=os.path.join(D, 'oyente_v3_montaje.blend'))
sc = bpy.context.scene; col = sc.collection
if 'solo_cuerpo' in TAG: bpy.data.objects['oyente_v3_piezas'].hide_render = True
for o in [o for o in sc.objects if o.type in ('CAMERA', 'LIGHT')]: bpy.data.objects.remove(o, do_unlink=True)
eng = [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in eng else 'BLENDER_EEVEE_NEXT'
sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = -0.2
w = sc.world or bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs['Color'].default_value = (0.21, 0.21, 0.22, 1)
def light(name, loc, energy, size, target, color=(1, 1, 1)):
    ld = bpy.data.lights.new(name, 'AREA'); ld.energy = energy; ld.size = size; ld.color = color
    lo = bpy.data.objects.new(name, ld); col.objects.link(lo); lo.location = loc
    lo.rotation_euler = (V(target) - V(loc)).to_track_quat('-Z', 'Y').to_euler()
T = V((-0.2, 0, 1.2))
light('clave', (-2.5, -3.5, 3.2), 1500, 3.0, T, (1, 0.97, 0.92))
light('relleno', (3.0, -3.0, 1.6), 800, 3.0, T, (0.92, 0.95, 1))
light('contra', (1.0, 3.5, 3.0), 900, 2.5, T)
cd = bpy.data.cameras.new('cam'); cam = bpy.data.objects.new('cam', cd); col.objects.link(cam); sc.camera = cam
sc.render.resolution_x = 1000; sc.render.resolution_y = 1000
hc = V((-0.17, -0.085, 1.73))
shots = (('cara', 85, hc + V((0.0, -1.35, 0.05)), hc),
         ('pecho', 60, V((-0.05, -1.9, 1.25)), V((-0.02, 0, 1.17))),
         ('pecho34', 60, V((1.2, -1.5, 1.35)), V((0.0, 0, 1.15))),
         ('cadera', 60, V((0.6, -1.6, 0.95)), V((0.0, 0.05, 0.85))),
         ('cadera_detras', 60, V((0.9, 1.7, 1.0)), V((0.0, 0.05, 0.85))),
         ('frente', 50, V((-0.35, -5.8, 1.15)), V((-0.35, 0, 1.05))))
for nm, lens, loc, tgt in shots:
    cd.lens = lens; cam.location = loc
    cam.rotation_euler = (tgt - loc).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(D, 'det_%s%s.png' % (nm, TAG))
    bpy.ops.render.render(write_still=True)
print('[detalle] OK')

