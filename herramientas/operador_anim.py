# Pinta en Blender, solo con el procesador, la animación del Operador grabada en el juego (run_tests.ps1 -Solo operador_huesos).
# Uso: blender -b -P operador_anim.py -- <huesos.txt> <operador.fbx> <base.png> <carpeta> [fotogramas por hoja=24] [desde] [hasta]
import bpy, sys, os, numpy as np
from mathutils import Vector as V
a = sys.argv[sys.argv.index('--') + 1:]; N = int(a[4]) if len(a) > 4 else 24
L = open(a[0], encoding='utf-8').read().splitlines(); B = L[0].split('|'); cam = np.array(L[1].split(), float); F = [l.split() for l in L[2:] if l]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=a[1])
o = [x for x in bpy.data.objects if x.type == 'MESH'][0]; me = o.data; n = len(me.vertices)
co = np.array([v.co for v in me.vertices]); U = np.c_[-co[:, 0], co[:, 1], co[:, 2], np.ones(n)]            # como guarda Unity la malla (sin el giro del nodo)
W = np.zeros((n, len(B)))
for v in me.vertices:
    for g in v.groups:
        k = o.vertex_groups[g.group].name
        if k in B: W[v.index, B.index(k)] = g.weight
W /= W.sum(1, keepdims=True)
o.parent = None; o.modifiers.clear(); o.matrix_world.identity(); [bpy.data.objects.remove(x) for x in list(bpy.data.objects) if x.type == 'ARMATURE']
m = bpy.data.materials.new('t'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(a[2]); nt.links.new(t.outputs[0], b.inputs['Base Color'])
for i in range(len(me.materials)): me.materials[i] = m
if 'custom_normal' in me.attributes: me.attributes.remove(me.attributes['custom_normal'])
sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 6; sc.cycles.use_denoising = False; sc.render.threads_mode = 'FIXED'; sc.render.threads = 6
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.4, .42, .45, 1)
s = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); s.data.energy = 3; s.rotation_euler = (.8, 0, .6); sc.collection.objects.link(s)
bpy.ops.mesh.primitive_plane_add(size=40); su = bpy.context.object; g = bpy.data.materials.new('g'); g.use_nodes = True; ch = g.node_tree.nodes.new('ShaderNodeTexChecker'); ch.inputs['Scale'].default_value = 80; ch.inputs[1].default_value = (.3, .3, .3, 1); ch.inputs[2].default_value = (.5, .5, .5, 1)
g.node_tree.links.new(ch.outputs[0], g.node_tree.nodes['Principled BSDF'].inputs['Base Color']); su.data.materials.append(g)
C = bpy.data.objects.new('c', bpy.data.cameras.new('c')); C.data.lens = 40; sc.collection.objects.link(C); sc.camera = C
sc.render.resolution_x, sc.render.resolution_y = 240, 300; sc.render.image_settings.file_format = 'PNG'
f0, f1 = int(a[5]) if len(a) > 5 else 0, int(a[6]) if len(a) > 6 else len(F); ii = np.linspace(f0, f1 - 1, N).astype(int); cols = 8; filas = (N + cols - 1) // cols; hoja = np.zeros((filas * 300, cols * 240, 4), np.float32)
bl = lambda p: np.c_[-p[:, 0], -p[:, 2], p[:, 1]]
for k, i in enumerate(ii):
    f = F[i]; M = np.array(f[5:], float).reshape(len(B), 3, 4); p = bl(np.einsum('nb,bij,nj->ni', W, M, U)); me.vertices.foreach_set('co', p.astype(np.float32).ravel()); me.update()
    c = bl(np.array([f[1:4]], float))[0]; e = bl(cam[None])[0]; d = V((e[0] - c[0], e[1] - c[1], 0)).normalized(); d.rotate(__import__('mathutils').Euler((0, 0, .45)))
    C.location = V(c) + d * 4.0 + V((0, 0, 1.5)); C.rotation_euler = (V(c) + V((0, 0, .95)) - C.location).to_track_quat('-Z', 'Y').to_euler(); su.location = (0, 0, c[2])
    sc.render.filepath = os.path.join(a[3], '_f.png'); bpy.ops.render.render(write_still=True); im = bpy.data.images.load(sc.render.filepath); q = np.empty(240 * 300 * 4, np.float32); im.pixels.foreach_get(q); bpy.data.images.remove(im)
    r = filas - 1 - k // cols; hoja[r * 300:(r + 1) * 300, (k % cols) * 240:(k % cols + 1) * 240] = q.reshape(300, 240, 4); print('[ANIM]', k, i, f[0], f[1:5])
im = bpy.data.images.new('h', cols * 240, filas * 300); im.pixels.foreach_set(hoja.ravel()); im.filepath_raw = os.path.join(a[3], f'hoja_{f0}.png'); im.file_format = 'PNG'; im.save(); os.remove(os.path.join(a[3], '_f.png'))
