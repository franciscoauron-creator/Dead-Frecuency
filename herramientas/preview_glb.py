# Vista previa de un GLB: tres ángulos (frente, 3/4, lado) en una sola imagen.
# blender -b -P preview_glb.py -- <modelo.glb> <salida.png>   [blender = herramientas\blender.ps1 -> Blender 5.x]
import bpy, sys, math
from mathutils import Vector

glb, out = sys.argv[sys.argv.index('--') + 1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
pts = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
ctr, h = (lo + hi) / 2, hi.z - lo.z

sc = bpy.context.scene
for eng in ('BLENDER_EEVEE_NEXT', 'BLENDER_EEVEE'):
    try:
        sc.render.engine = eng
        break
    except TypeError:
        pass
sc.render.resolution_x, sc.render.resolution_y = 600, 900
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (0.18, 0.18, 0.2, 1)
for name, rot, e in (('key', (55, 0, 35), 4.0), ('fill', (60, 0, -60), 1.5), ('rim', (40, 0, 180), 3.0)):
    l = bpy.data.lights.new(name, 'SUN'); l.energy = e
    o = bpy.data.objects.new(name, l); sc.collection.objects.link(o)
    o.rotation_euler = [math.radians(a) for a in rot]
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.lens = 50
dist = h * 2.1
shots = []
for k, ang in enumerate((0, 35, 90)):
    a = math.radians(ang)
    # glTF importa con el frente hacia -Y de Blender.
    cam.location = ctr + Vector((math.sin(a) * dist, -math.cos(a) * dist, h * 0.05))
    cam.rotation_euler = (ctr - cam.location).to_track_quat('-Z', 'Y').to_euler()
    p = out.replace('.png', f'_{k}.png'); sc.render.filepath = p
    bpy.ops.render.render(write_still=True); shots.append(p)

# Une las tres en una tira.
imgs = [bpy.data.images.load(p) for p in shots]
W, H = imgs[0].size
strip = bpy.data.images.new('strip', W * 3, H)
import array
buf = array.array('f', [0.0]) * (W * 3 * H * 4)
for i, im in enumerate(imgs):
    px = im.pixels[:]
    for y in range(H):
        s = y * W * 4
        d = (y * W * 3 + i * W) * 4
        buf[d:d + W * 4] = array.array('f', px[s:s + W * 4])
strip.pixels = buf
strip.filepath_raw = out; strip.file_format = 'PNG'; strip.save()
print('PREVIEW', out)
