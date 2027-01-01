# La foto de Irene para el marco (noche 6): el modelo de Meshy, de medio cuerpo, con la cajita de música al cuello. Procesador.
# blender -b -t 4 --python noches_foto.py -- <foto.png>
import sys, os, numpy as np
OUT = sys.argv[-1]; WEB = r'D:\Juego de cloud\dead-frequency-web'
src = open(WEB + r'\blender\build_art.py', encoding='utf-8').read().split('# ----------------------------------------------------------------------------- main')[0]
sys.argv = ['x', '--', WEB, 'nada', '32']; exec(compile(src, 'build_art', 'exec'))
antes = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=r'D:\Juego de cloud\meshy_modelos\intro\irene_esqueleto.glb'); bpy.context.view_layer.update()
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); m = next(o for o in bpy.data.objects if o.type == 'MESH' and o.vertex_groups); print('INFO', [(b.name, tuple(round(x, 2) for x in arm.matrix_world @ b.head_local)) for b in arm.data.bones])
for n, g in (('LeftArm', (0, 0, -.9)), ('RightArm', (0, 0, .9))): pass
co = np.array([m.matrix_world @ v.co for v in m.data.vertices]); pecho = lambda z: co[(abs(co[:, 0]) < .02) & (abs(co[:, 2] - z) < .012)][:, 1].min()
laton = material('laton', (.62, .45, .18), .28, 1., grime=.25, ao=False); zc = 1.22; y = pecho(zc) - .014; box('cajita', (.034, .022, .026), (0, y, zc), laton, bevel=.003); torus('asa', .006, .0012, (0, y, zc + .018), laton, rot=(radians(90), 0, 0)); rod('manivela', (.017, y, zc), (.027, y, zc), .0014, laton)
for d in (-1, 1): 
    pts = [(0, y, zc + .022)] + [(d * x_, pecho(z_) - .004 + .02 * (x_ / .06) ** 2, z_) for x_, z_ in ((.018, 1.28), (.036, 1.34), (.052, 1.385))]; [rod('cad', a_, b_, .0011, laton) for a_, b_ in zip(pts, pts[1:])]
box('fondo', (3, .05, 3), (0, 1.0, 1.4), material('cort', (.20, .24, .25), .9, grime=.3, ao=False))
cd = bpy.data.cameras.new('c'); cam = link(bpy.data.objects.new('c', cd)); cam.location = (.10, -1.75, 1.42); cd.lens = 112; aim(cam, (0, 0, 1.405)); cd.sensor_fit = 'VERTICAL'; cd.sensor_height = 36
k = light('k', 'AREA', (-.9, -1.4, 2.1), 60, (1, .9, .75), size=.7); aim(k, (0, 0, 1.4)); r2 = light('r', 'AREA', (1.2, -.8, 1.5), 16, (.8, .9, 1), size=1); aim(r2, (0, 0, 1.4))
scene.cycles.device = 'CPU'; scene.cycles.samples = 48; scene.render.threads_mode = 'FIXED'; scene.render.threads = 4; scene.camera = cam; r = scene.render; r.resolution_x, r.resolution_y = 600, 800; scene.view_settings.exposure = .6; r.image_settings.file_format = 'PNG'; r.filepath = OUT; bpy.ops.render.render(write_still=True)
im = bpy.data.images.load(OUT); px = np.array(im.pixels[:], 'f').reshape(800, 600, 4); g = px[..., :3] @ np.array([.3, .59, .11], 'f'); c = px[..., :3] * .55 + g[..., None] * .45; c = c * .86 + .09; c *= np.array([1.06, .97, .80], 'f'); rng = np.random.default_rng(3); c += rng.normal(0, .012, c.shape[:2])[..., None]      # copia en papel de 1981: gastada y amarilla
b = 26; px[..., :3] = np.clip(c, 0, 1); px[:b] = px[-b:] = (.86, .82, .70, 1); px[:, :b] = px[:, -b:] = (.86, .82, .70, 1); im.pixels = px.ravel(); im.filepath_raw = OUT; im.file_format = 'PNG'; im.save(); print('foto lista')
