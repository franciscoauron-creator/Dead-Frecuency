# Vista previa de varios modelos (FBX/GLB): un render 512x512 por modelo, con su nombre en el archivo.
# blender -b -P preview_lote.py -- <carpeta con subcarpetas de modelos> <carpeta salida>   [blender = herramientas\blender.ps1 -> Blender 5.x]
import bpy, sys, os, math, glob
from mathutils import Vector

src, out = sys.argv[sys.argv.index('--') + 1:][:2]
os.makedirs(out, exist_ok=True)
for sub in sorted(os.listdir(src)):
    files = glob.glob(os.path.join(src, sub, '*.fbx')) + glob.glob(os.path.join(src, sub, '*.glb'))
    if not files:
        continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if files[0].endswith('.fbx'):
        bpy.ops.import_scene.fbx(filepath=files[0])
    else:
        bpy.ops.import_scene.gltf(filepath=files[0])
    obs = [o for o in bpy.data.objects if o.type == 'MESH']
    pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    c, size = (lo + hi) / 2, max((hi - lo).length, 0.01)
    sc = bpy.context.scene
    for eng in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT'):
        try:
            sc.render.engine = eng
            break
        except TypeError:
            pass
    sc.render.resolution_x = sc.render.resolution_y = 512
    sc.render.image_settings.file_format = 'JPEG'
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.location = c + Vector((0.9, -1.2, 0.7)).normalized() * size * 1.25
    cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
    for rot, e in (((55, 0, 35), 4.0), ((60, 0, -120), 1.5)):
        l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); sc.collection.objects.link(l)
        l.data.energy = e; l.rotation_euler = [math.radians(a) for a in rot]
    w = bpy.data.worlds.new('w'); sc.world = w
    try:
        w.use_nodes = True
        next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (0.18, 0.18, 0.2, 1)
    except Exception:
        pass
    sc.render.filepath = os.path.join(out, f'{sub}.jpg')
    bpy.ops.render.render(write_still=True)
    print('[PREVIA]', sub, f'{(hi - lo).x:.2f} x {(hi - lo).y:.2f} x {(hi - lo).z:.2f} m', flush=True)
