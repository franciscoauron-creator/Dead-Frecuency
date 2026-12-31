# Modelo de la sombra del Coro (31-12-2026, fran: «crea el modelo de la sombra»). Sale del propio Coro (coro_v2.fbx), sin Meshy.
#   blender -b -P sombra_coro.py -- <coro_v2.fbx> <salida.fbx> [carpeta de capturas]
# Silueta de tres cabezas de persona sobre unos hombros anchos, aplastada como algo pegado a la pared, el bajo hecho jirones
# y hebras que le suben de los hombros. Son tres capas (sombra_dentro, _media, _fuera) cada vez más hinchadas y transparentes: así el
# borde se deshace como humo. Tres formas (vaiven, estira, jirones) para que se mueva despacio (SombraCoro.cs).
import bpy, bmesh, sys, os, math, numpy as np
from mathutils import Vector, noise
a = sys.argv[sys.argv.index('--') + 1:]; src, out = a[:2]; shots = a[2] if len(a) > 2 else None
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=src)
body = next(o for o in bpy.data.objects if o.type == 'MESH')
dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(body.evaluated_get(dg)); me.transform(body.matrix_world)
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
ob = bpy.data.objects.new('sombra', me); bpy.context.scene.collection.objects.link(ob); bpy.context.view_layer.objects.active = ob; ob.select_set(True)
me.materials.clear()

def mod(kind, **k):
    m = ob.modifiers.new(kind, kind)
    for n, v in k.items(): setattr(m, n, v)
    bpy.ops.object.modifier_apply(modifier=m.name)

# La malla de Meshy es una piel abierta: con grosor, el volumen queda entero y no sale solo el contorno.
mod('SOLIDIFY', thickness=0.05, offset=0); mod('REMESH', mode='VOXEL', voxel_size=0.018); mod('SMOOTH', factor=0.5, iterations=3)
N = lambda p, s, o=0.: noise.noise(Vector((p[0] * s + o, p[1] * s - o, p[2] * s + 2 * o)))
smooth = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(min(1, max(0, (x - a) / (b - a))))
def deforma(co):
    x, y, z = co
    x *= 0.86; y *= 0.42; z *= 1.06
    b = 1 - smooth(z, 0.0, 1.0)                       # el bajo se abre y se retuerce
    x += 0.12 * b * N((x, 0, z), 3.0, 4) + 0.05 * math.sin(z * 3.1)
    x *= 1 + 0.12 * b
    return Vector((x + 0.02 * N((x, y, z), 7), y + 0.02 * N((x, y, z), 6, 9), z))
# Las tres cabezas del Coro van tan juntas que en negro se leen como una: de los hombros arriba se rehacen, separadas.
bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, 1.24), plane_no=(0, 0, 1), clear_outer=True)
bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0)
for v in bm.verts: v.co = deforma(v.co)
from mathutils import Matrix
def bola(c, r, inc=0.):
    bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=14, radius=1, matrix=Matrix.Translation(c) @ Matrix.Rotation(inc, 4, 'Y') @ Matrix.Diagonal((*r, 1)))
zh = 1.60
# Tres personas apretadas bajo el mismo manto: cada cabeza, redonda y con barbilla, lleva cuello corto y sus propios hombros caídos.
# (Con cuellos largos y finos, en la cámara parecía un conejo o una mano.) La del centro es la más alta; las otras se vencen hacia fuera.
for x1, z1, inc, an in ((-0.31, 1.76, -0.24, 0.25), (0.01, 1.99, 0.05, 0.30), (0.31, 1.82, 0.15, 0.25)):
    d = Vector((math.sin(inc), 0, math.cos(inc))); c = Vector((x1, 0, z1))
    bola(c + d * 0.05, (0.122, 0.095, 0.128), inc)          # cráneo
    bola(c - d * 0.055, (0.092, 0.08, 0.105), inc)          # cara y barbilla
    for i in range(14):                                # cuello y hombros: una caída seguida, como un manto sobre alguien
        t = i / 13; w = 0.066 + (an - 0.066) * smooth(t, 0.12, 0.85) ** 0.8
        bola(c - d * 0.12 * (1 - t) + Vector((-x1 * 0.18 * t, 0, -0.12 * t - 0.38 * t * t - (0.12 * t if t else 0))), (w, 0.07 + 0.05 * t, 0.055))
for i in range(12):                                    # y el pecho, que los une a los tres
    t = i / 11; bola(Vector((0, 0, zh - 0.12 - 0.36 * t)), (0.36 + 0.03 * math.sin(math.pi * t), 0.1 + 0.02 * t, 0.06))
for sx in (-1, 1):                                     # y los brazos recogidos sobre el libro, un poco despegados
    for i in range(12): t = i / 11; bola(Vector((sx * (0.355 + 0.05 * math.sin(math.pi * t) - 0.05 * t), 0, zh - 0.16 - 0.62 * t)), (0.075 - 0.03 * t, 0.05, 0.06))
bm.to_mesh(ob.data); bm.free()
mod('REMESH', mode='VOXEL', voxel_size=0.016); mod('SMOOTH', factor=0.5, iterations=3)
mod('DECIMATE', ratio=min(1, 5200 / max(1, len(ob.data.polygons))))
base = ob.data.copy()

def capa(nombre, hincha, ruido, corte, sem):
    bm = bmesh.new(); bm.from_mesh(base); bm.normal_update()
    for v in bm.verts:
        n = v.normal.copy(); p = v.co.copy(); r = N(p, 4.5, sem)
        v.co = p + Vector((n.x, n.y * 0.5, n.z)) * (hincha + ruido * r)
    # jirones: columnas del bajo que faltan o cuelgan, con el corte a distinta altura
    fuera = [f for f in bm.faces if f.calc_center_median().z < corte + 0.42 * max(0, N((f.calc_center_median().x, 0, 0), 11, sem)) + 0.10 * N(f.calc_center_median(), 9, sem)]
    bmesh.ops.delete(bm, geom=fuera, context='FACES')
    m = bpy.data.meshes.new(nombre); bm.to_mesh(m); bm.free()
    return m

def hebras(bm, n, sem, radio):
    import random; rnd = random.Random(sem); arriba = [v.co.copy() for v in base.vertices if v.co.z > 1.3]; abajo = [v.co.copy() for v in base.vertices if 0.1 < v.co.z < 0.45]
    for i in range(n):
        up = i % 3 != 0; p = rnd.choice(arriba if up else abajo).copy(); L = rnd.uniform(0.25, 0.6) if up else rnd.uniform(0.12, 0.3); lado = math.copysign(1, p.x or 1)
        ring0 = None; seg = 9
        for s in range(seg + 1):
            t = s / seg; q = p + Vector((lado * 0.16 * t * t + 0.05 * math.sin(5 * t + i), 0.02 * math.sin(4 * t + i), (L if up else -L * 0.4) * t)); q.z = max(q.z, 0.01)
            rr = radio * (1 - t) ** 0.8 * (0.8 + 0.4 * rnd.random()) + 0.0015
            ring = [bm.verts.new(q + Vector((math.cos(k * math.tau / 5) * rr, math.sin(k * math.tau / 5) * rr * 0.6, 0))) for k in range(5)]
            if ring0:
                for k in range(5): bm.faces.new((ring0[k], ring0[(k + 1) % 5], ring[(k + 1) % 5], ring[k]))
            ring0 = ring

final = bmesh.new()
for i, (n, hi, ru, co, sem, he, rad) in enumerate((('sombra_dentro', -0.012, 0.012, 0.16, 1, 0, 0), ('sombra_media', 0.014, 0.03, 0.07, 2, 14, 0.026), ('sombra_fuera', 0.045, 0.06, 0.0, 3, 26, 0.04))):
    b = bmesh.new(); b.from_mesh(capa(n, hi, ru, co, sem))
    if he: hebras(b, he, sem, rad)
    for f in b.faces: f.material_index = i; f.smooth = True
    m = bpy.data.meshes.new('t'); b.to_mesh(m); b.free(); final.from_mesh(m); ob.data.materials.append(None) if False else None
me = bpy.data.meshes.new('sombra_coro'); final.to_mesh(me); final.free()
for n, c in (('sombra_dentro', 0.0), ('sombra_media', 0.02), ('sombra_fuera', 0.05)):
    mt = bpy.data.materials.new(n); mt.diffuse_color = (c, c, c, 1); me.materials.append(mt)
ob.data = me; ob.name = 'sombra_coro'
zmin = min(v.co.z for v in me.vertices)
for v in me.vertices: v.co.z -= zmin
ob.shape_key_add(name='Basis')
def forma(nombre, f):
    k = ob.shape_key_add(name=nombre)
    for i, v in enumerate(me.vertices): k.data[i].co = v.co + Vector(f(v.co))
forma('vaiven', lambda p: (0.16 * (p.z / 2.4) ** 2 + 0.03 * math.sin(p.z * 5), 0, 0))
forma('estira', lambda p: (-0.10 * p.x * smooth(p.z, 0.8, 2.0), 0, 0.08 * smooth(p.z, 1.2, 2.2)))
forma('jirones', lambda p: ((0.10 * (1 - smooth(p.z, 0, 1.1)) + 0.05 * smooth(p.z, 1.3, 2.4)) * math.sin(p.z * 9 + p.x * 14), 0, 0.05 * N(p, 5, 7)))
print('SOMBRA', len(me.vertices), 'vértices', len(me.polygons), 'caras', [round(x, 2) for x in ob.dimensions])
bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True)
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True, mesh_smooth_type='OFF', path_mode='STRIP', use_mesh_modifiers=False)

if shots:                                             # cómo se lee: negra con sus transparencias delante de una pared gris
    sc = bpy.context.scene; sc.render.engine = 'BLENDER_EEVEE'; sc.render.resolution_x, sc.render.resolution_y = 520, 760; sc.view_settings.view_transform = 'Standard'
    for mt, al in zip(me.materials, (0.92, 0.5, 0.26)):
        mt.use_nodes = True; nt = mt.node_tree; nt.nodes.clear(); mt.surface_render_method = 'BLENDED'
        o_ = nt.nodes.new('ShaderNodeOutputMaterial'); mix = nt.nodes.new('ShaderNodeMixShader'); tr = nt.nodes.new('ShaderNodeBsdfTransparent'); em = nt.nodes.new('ShaderNodeEmission')
        em.inputs[0].default_value = (0, 0, 0, 1); mix.inputs[0].default_value = al
        nt.links.new(tr.outputs[0], mix.inputs[1]); nt.links.new(em.outputs[0], mix.inputs[2]); nt.links.new(mix.outputs[0], o_.inputs[0])
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (0.16, 0.19, 0.19, 1)
    c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera = c
    for i, (ang, pesos) in enumerate(((0, (0, 0, 0)), (0, (1, 0.6, 1)), (35, (-0.8, 1, 0.5)))):
        for kb, p in zip(ob.data.shape_keys.key_blocks[1:], pesos): kb.slider_min = -1; kb.value = p
        r = math.radians(ang); c.location = (math.sin(r) * 5.2, -math.cos(r) * 5.2, 1.3); c.rotation_euler = (math.radians(90), 0, r)
        sc.render.filepath = os.path.join(shots, f'sombra_{i}.png'); bpy.ops.render.render(write_still=True)
