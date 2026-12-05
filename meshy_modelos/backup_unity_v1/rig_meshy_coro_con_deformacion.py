# Esqueleto y pesos para los modelos de Meshy y exportación a FBX para Unity.
# blender -b -P rig_meshy.py -- <coro|locutor|mascota> [--test]
#   coro:    usa el esqueleto del Coro v2 (dead-frequency-web/blender/assets/char_coro_v2/coro_v2.blend): mismos nombres
#            y jerarquía (el código de Unity los usa); cuellos y cabezas se recolocan sobre las cabezas de la malla nueva.
#   locutor / mascota: esqueleto humanoide sencillo (root > spine > chest > neck > head, brazos y piernas).
# Pesos: distancia a los huesos (inverso de d^4 entre los dos más cercanos) con reglas por zonas.
# --test: además renderiza una pose de prueba (cuellos, cabezas y brazos girados) para revisar los pesos.
# Convención de salida igual que coro_v2.py: metros, origen entre los pies, frente -Y de Blender, export -Z/Y.
import bpy, sys, os, math
from mathutils import Vector as V, kdtree

args = sys.argv[sys.argv.index('--') + 1:]
WHO = args[0]
TEST = '--test' in args
MESHY = r'D:\Juego de cloud\meshy_modelos'
UNITY = r'D:\Juego de cloud\dead-frequency-unity\Assets\Characters'
CORO_BLEND = r'D:\Juego de cloud\dead-frequency-web\blender\assets\char_coro_v2\coro_v2.blend'
OUTNAME = {'coro': 'coro_v2', 'locutor': 'locutor', 'mascota': 'mascota'}[WHO]
HEIGHT = {'coro': None, 'locutor': 1.88, 'mascota': 1.66}[WHO]


def seg_dist(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-9)))
    return (p - (a + ab * t)).length


def import_meshy(height):
    """Importa el GLB, lo une en una malla y la deja de pie: pies en z=0, centrada en x/y, frente -Y, con esa altura."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(MESHY, f'{"kila4" if WHO == "mascota" else WHO}_meshy.glb'))
    new = [o for o in bpy.data.objects if o not in before]
    meshes = [o for o in new if o.type == 'MESH']
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    body = bpy.context.view_layer.objects.active
    body.parent = None
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for o in new:
        if o != body and o.name in bpy.data.objects:
            bpy.data.objects.remove(o, do_unlink=True)
    vs = [v.co for v in body.data.vertices]
    lo = V((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    hi = V((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    s = height / (hi.z - lo.z)
    off = V(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
    for v in body.data.vertices:
        v.co = (v.co - off) * s
    body.data.update()
    body.name = body.data.name = OUTNAME
    print(f'[RIG] {WHO}: {len(body.data.vertices)} vértices, {len(body.data.polygons)} caras, '
          f'tamaño {(hi - lo) * s}, materiales {[m.name for m in body.data.materials]}')
    return body


def add_weights(body, fn):
    groups = {}
    for v in body.data.vertices:
        for n, w in fn(v.co).items():
            if w <= 1e-4:
                continue
            g = groups.get(n) or body.vertex_groups.get(n) or body.vertex_groups.new(name=n)
            groups[n] = g
            g.add([v.index], w, 'REPLACE')


def nearest2(p, segs):
    """segs: {nombre: (a, b)} → pesos suaves entre los dos huesos más cercanos."""
    ds = sorted((seg_dist(p, a, b), n) for n, (a, b) in segs.items())
    if len(ds) == 1:
        return {ds[0][1]: 1.0}
    (d0, n0), (d1, n1) = ds[0], ds[1]
    w0, w1 = 1 / (d0 + 1e-3) ** 4, 1 / (d1 + 1e-3) ** 4
    return {n0: w0 / (w0 + w1), n1: w1 / (w0 + w1)}


# ------------------------------------------------------------------ Coro
def rig_coro():
    # El esqueleto actual (58 huesos con la ropa) sale de ejecutar coro_v2.py hasta su exportaci�n (el .blend guardado es viejo).
    src = os.path.join(os.path.dirname(CORO_BLEND), '..', '..', 'coro_v2.py')
    argv = sys.argv
    sys.argv = [argv[0], '--', '--export-only']
    try:
        exec(compile(open(src, encoding='utf-8').read(), src, 'exec'), {'__file__': os.path.abspath(src), '__name__': '__main__'})
    except SystemExit:
        pass
    sys.argv = argv
    rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    old = [o for o in bpy.data.objects if o.type == 'MESH']
    height = max((o.matrix_world @ v.co).z for o in old for v in o.data.vertices)
    for o in list(bpy.data.objects):
        if o.type != 'ARMATURE':
            bpy.data.objects.remove(o, do_unlink=True)
    body = import_meshy(height)
    arm = rig.data
    B = {b.name: (b.head_local.copy(), b.tail_local.copy()) for b in arm.bones}

    # Cabezas: centro de los vértices cercanos a cada cabeza vieja (son densas; el halo, fino, apenas cuenta).
    pts = [v.co.copy() for v in body.data.vertices]
    kd = kdtree.KDTree(len(pts))
    for i, p in enumerate(pts):
        kd.insert(p, i)
    kd.balance()
    heads = []
    for i in range(3):
        c = B[f'head{i}'][0] + V((0, 0, 0.1))
        for _ in range(6):   # centrar iterando (media de lo que hay a 16 cm)
            near = [pts[j] for (_, j, _) in kd.find_range(c, 0.16)]
            if not near:
                break
            c = sum(near, V()) / len(near)
        heads.append(c)
        print(f'[RIG] cabeza {i}: vieja {B[f"head{i}"][0] + V((0, 0, 0.1))} -> nueva {c}')

    def fit_bones(heads, drop):
        # Recolocar cada cuello (base fija en el pecho) y su cabeza sobre el centro nuevo.
        bpy.context.view_layer.objects.active = rig
        bpy.ops.object.mode_set(mode='EDIT')
        eb = arm.edit_bones
        for i in range(3):
            base = eb[f'neck{i}_1'].head.copy()
            end = heads[i] - V((0, 0, drop[i] * 0.85))   # el giro de la cabeza, a la altura de la barbilla
            old_end = eb[f'neck{i}_3'].tail.copy()
            delta = end - old_end
            for k, name in enumerate((f'neck{i}_1', f'neck{i}_2', f'neck{i}_3')):
                b = eb[name]
                t0 = k / 3, (k + 1) / 3
                if k > 0:
                    b.head = b.head + delta * t0[0]
                b.tail = b.tail + delta * t0[1]
            h = eb[f'head{i}']
            h.head = end
            h.tail = end + V((0, 0, 0.22))
            for c in h.children:   # velo
                c.head += delta; c.tail += delta
        bpy.ops.object.mode_set(mode='OBJECT')
        return {b.name: (b.head_local.copy(), b.tail_local.copy()) for b in arm.bones}

    # Metal de cada vértice (textura metallic de Meshy en su UV): separa el halo dorado de las cabezas.
    global METAL
    METAL = {}
    img = bpy.data.images.load(os.path.join(MESHY, 'coro_meshy_textures', 'metallic.png'))
    W_, H_ = img.size
    px = [0.0] * (W_ * H_ * 4)
    img.pixels.foreach_get(px)
    uvl = body.data.uv_layers.active.data
    for poly in body.data.polygons:
        for li, vi in zip(poly.loop_indices, poly.vertices):
            u, v = uvl[li].uv
            x = min(W_ - 1, max(0, int((u % 1.0) * W_))); y = min(H_ - 1, max(0, int((v % 1.0) * H_)))
            METAL[body.data.vertices[vi].co.to_tuple(4)] = px[(y * W_ + x) * 4]
    # Cara de porcelana (blanca en el color): da el centro y el tamaño real de cada cabeza.
    cimg = bpy.data.images.load(os.path.join(MESHY, 'coro_meshy_textures', 'base_color.png'))
    cpx = [0.0] * (W_ * H_ * 4)
    cimg.pixels.foreach_get(cpx)
    LUM = {}
    for poly in body.data.polygons:
        for li, vi in zip(poly.loop_indices, poly.vertices):
            u, v = uvl[li].uv
            x = min(W_ - 1, max(0, int((u % 1.0) * W_))); y = min(H_ - 1, max(0, int((v % 1.0) * H_)))
            k = (y * W_ + x) * 4
            LUM[vi] = 0.3 * cpx[k] + 0.59 * cpx[k + 1] + 0.11 * cpx[k + 2]
    global HEADBOX
    HEADBOX = []
    for i in range(3):
        seeds = [v.co.copy() for v in body.data.vertices
                 if LUM.get(v.index, 0) > 0.55 and (v.co - heads[i]).length < 0.25 and METAL.get(v.co.to_tuple(4), 0) < 0.35
                 and min(range(3), key=lambda j: (v.co - heads[j]).length) == i]
        if len(seeds) > 20:
            lo = V((min(p.x for p in seeds), min(p.y for p in seeds), min(p.z for p in seeds)))
            hi_ = V((max(p.x for p in seeds), max(p.y for p in seeds), max(p.z for p in seeds)))
            heads[i] = (lo + hi_) / 2
            HEADBOX.append(((hi_ - lo) / 2))
        else:
            HEADBOX.append(V((0.12, 0.12, 0.16)))
        print(f'[RIG] cara {i}: {len(seeds)} vértices blancos, centro {heads[i]}, semiejes {HEADBOX[i]}')
    B = fit_bones(heads, [HEADBOX[i].z for i in range(3)])
    collar = min(B[f'neck{i}_1'][0].z for i in range(3))
    necks = {i: {n: B[n] for n in (f'neck{i}_1', f'neck{i}_2', f'neck{i}_3')} for i in range(3)}
    arms_ = {n: B[n] for n in B if n.split('.')[0] in ('arm', 'forearm', 'hand')}
    body_bones = {n: B[n] for n in B if n in ('root', 'spine', 'chest') or n.startswith(('cape', 'surp', 'hem', 'stole'))}
    bk = B.get('book', (V((0, -0.36, 0.97)), V((0, -0.36, 1.15))))   # el .blend guardado puede no tenerlo
    book_bone = 'book' if 'book' in B else 'chest'
    book_lo = bk[0] - V((0.13, 0.06, 0.16))
    book_hi = bk[1] + V((0.13, 0.06, 0.04))

    def sm(e0, e1, x):
        t = max(0.0, min(1.0, (x - e0) / (e1 - e0)))
        return t * t * (3 - 2 * t)

    def mix(a, b, t):
        out = {k: v * (1 - t) for k, v in a.items()}
        for k, v in b.items():
            out[k] = out.get(k, 0.0) + v * t
        return out

    # Transiciones suaves entre zonas (un corte seco rompe la malla en pedazos al girar un hueso).
    def w(p):
        # Distancia "elíptica" a cada cabeza (1 = borde de la cara de porcelana; la capucha llega a ~1,5 por detrás).
        def de(i):
            q = p - heads[i]; e = HEADBOX[i]
            return math.sqrt((q.x / (e.x + 0.03)) ** 2 + (q.y / (e.y + 0.08)) ** 2 + (q.z / (e.z + 0.04)) ** 2)
        hi = min(range(3), key=de)
        dh = de(hi)
        # El halo (dorado, metálico) pasa pegado a las cabezas; porcelana y capucha no son metálicas.
        if dh < 1.35 and METAL.get(p.to_tuple(4), 0.0) < 0.35:
            return mix(nearest2(p, necks[hi]), {f'head{hi}': 1.0}, sm(1.35, 1.1, dh))
        if p.z > collar - 0.02:
            best = min(range(3), key=lambda i: min(seg_dist(p, a, b) for a, b in necks[i].values()))
            dn = min(seg_dist(p, a, b) for a, b in necks[best].values())
            back = min(abs(p.y - (a.y + b.y) / 2) for a, b in necks[best].values())
            # halo, velas y cuello de oro van con el pecho; el cuello, con su cadena
            return mix({'chest': 1.0}, nearest2(p, necks[best]), sm(0.06, 0.03, dn) * sm(0.06, 0.035, back))
        if all(book_lo[k] <= p[k] <= book_hi[k] for k in range(3)) and p.y < -0.2:
            return nearest2(p, {n: B[n] for n in ('hand.L', 'hand.R')}) if book_bone == 'chest' else mix({book_bone: 1.0}, nearest2(p, {n: B[n] for n in ('hand.L', 'hand.R')}), 0.5)
        da = min(seg_dist(p, a, b) for a, b in arms_.values())
        ta = sm(0.13, 0.05, da) * sm(0.8, 0.95, p.z)
        if ta <= 0.0:
            return nearest2(p, body_bones)
        return mix(nearest2(p, body_bones), nearest2(p, arms_), ta)

    add_weights(body, w)
    return rig, body


# ------------------------------------------------------------------ Locutor / Kila
def rig_humanoid():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    body = import_meshy(HEIGHT)
    H = HEIGHT
    vs = [v.co for v in body.data.vertices]
    half = max(abs(v.x) for v in vs)
    if WHO == 'locutor':   # cabeza de radio grande, cuerpo de hombre
        hip, chest_, neck, head_top, sh_w, hand_z, foot = 0.50 * H, 0.70 * H, 0.79 * H, H, 0.12, 0.42 * H, 0.04
        leg_x = 0.07
    else:                  # Kila: oso rechoncho, piernas cortas, cabeza grande
        # Kila (21-11-2026): oso de peluche rechoncho, patas muy cortas, cabeza grande; halo y antena van con la cabeza.
        hip, chest_, neck, head_top, sh_w, hand_z, foot = 0.21 * H, 0.40 * H, 0.60 * H, H, 0.17, 0.35 * H, 0.04
        leg_x = 0.10
    bones = {
        'root': (V((0, 0, 0)), V((0, 0, hip * 0.5)), None),
        'spine': (V((0, 0, hip)), V((0, 0, chest_)), 'root'),
        'chest': (V((0, 0, chest_)), V((0, 0, neck)), 'spine'),
        'neck': (V((0, 0, neck)), V((0, 0, neck + 0.05 * H)), 'chest'),
        'head': (V((0, 0, neck + 0.05 * H)), V((0, 0, head_top)), 'neck'),
    }
    sh_z = neck - 0.03 * H
    for side, s in (('L', 1), ('R', -1)):
        sx = s * min(sh_w * H / 1.0, half * 0.8)
        bones[f'shoulder.{side}'] = (V((s * 0.03, 0, sh_z)), V((sx * 0.6, 0, sh_z)), 'chest')
        bones[f'arm.{side}'] = (V((sx * 0.6, 0, sh_z)), V((sx * 0.85, -0.03, (sh_z + hand_z) / 2 + 0.03)), f'shoulder.{side}')
        bones[f'forearm.{side}'] = (bones[f'arm.{side}'][1], V((sx * 0.7, -0.08, hand_z)), f'arm.{side}')
        bones[f'hand.{side}'] = (bones[f'forearm.{side}'][1], V((sx * 0.62, -0.12, hand_z - 0.06)), f'forearm.{side}')
        bones[f'thigh.{side}'] = (V((s * leg_x * H / 1.6, 0, hip)), V((s * leg_x * H / 1.6, 0, hip * 0.5)), 'root')
        bones[f'shin.{side}'] = (bones[f'thigh.{side}'][1], V((s * leg_x * H / 1.6, 0, foot + 0.03)), f'thigh.{side}')
        bones[f'foot.{side}'] = (bones[f'shin.{side}'][1], V((s * leg_x * H / 1.6, -0.12, foot)), f'shin.{side}')
    arm = bpy.data.armatures.new(OUTNAME + '_rig')
    rig = bpy.data.objects.new(OUTNAME + '_rig', arm)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    for n, (h, t, p) in bones.items():
        e = arm.edit_bones.new(n)
        e.head, e.tail = h, t
        if p:
            e.parent = arm.edit_bones[p]
    bpy.ops.object.mode_set(mode='OBJECT')
    S = {n: (h, t) for n, (h, t, _) in bones.items()}
    trunk = {n: S[n] for n in ('root', 'spine', 'chest')}
    limbs = {n: S[n] for n in S if n.split('.')[0] in ('arm', 'forearm', 'hand')}
    legs = {n: S[n] for n in S if n.split('.')[0] in ('thigh', 'shin', 'foot')}

    def w(p):
        if p.z > neck + 0.04 * H:
            return {'head': 1.0}
        if p.z > neck:
            return nearest2(p, {'neck': S['neck'], 'head': S['head'], 'chest': S['chest']})
        if p.z < hip * 0.95:
            if abs(p.x) < 0.02 and p.z > hip * 0.7:
                return nearest2(p, trunk)
            return nearest2(p, {**legs, 'root': S['root']})
        da = min(seg_dist(p, a, b) for a, b in limbs.values())
        dt = min(seg_dist(p, a, b) for a, b in trunk.values())
        r = da / max(dt, 1e-4)
        t = max(0.0, min(1.0, (1.1 - r) / 0.5))
        t = t * t * (3 - 2 * t)                     # transici�n suave brazo ? tronco
        if WHO == 'mascota' and p.y < -0.1 and abs(p.x) < 0.23 and 0.25 * H < p.z < 0.48 * H:
            t = 0.0                               # la caja de m�sica va con el pecho, no con los brazos
        a_, b_ = nearest2(p, trunk), nearest2(p, limbs)
        out = {k: v * (1 - t) for k, v in a_.items()}
        for k, v in b_.items():
            out[k] = out.get(k, 0.0) + v * t
        return out

    add_weights(body, w)
    return rig, body


rig, body = rig_coro() if WHO == 'coro' else rig_humanoid()
body.parent = rig
for m in list(body.modifiers):
    if m.type == 'ARMATURE':
        body.modifiers.remove(m)
md = body.modifiers.new('Armature', 'ARMATURE')
md.object = rig
print(f'[RIG] {WHO}: {len(rig.data.bones)} huesos, grupos {len(body.vertex_groups)}')

if TEST:
    pb = rig.pose.bones
    for b in pb:
        b.rotation_mode = 'XYZ'
    POSE = {'coro': {'neck0_2': (0.35, 0, 0.3), 'head0': (0.5, 0.9, 0.3), 'neck1_2': (-0.3, 0.2, 0), 'head1': (0.6, -1.0, 0),
                     'neck2_2': (0.4, 0, -0.3), 'head2': (0.7, 0.8, -0.5), 'arm.L': (0, 0, 0.35), 'forearm.R': (-0.4, 0, 0), 'chest': (0.1, 0, 0.08)},
            'locutor': {'head': (0.3, 0.3, 0.2), 'arm.L': (0, 0, 0.9), 'forearm.R': (-0.8, 0, 0), 'chest': (0.15, 0, 0.1), 'thigh.L': (-0.4, 0, 0)},
            'mascota': {'head': (0.3, 0.3, 0.2), 'arm.L': (0, 0, 0.7), 'forearm.R': (-0.6, 0, 0), 'chest': (0.15, 0, 0.1), 'thigh.L': (-0.4, 0, 0)}}[WHO]
    for n, r in POSE.items():
        if n in pb:
            pb[n].rotation_euler = r
    bpy.context.view_layer.update()
    sc = bpy.context.scene
    for eng in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT'):
        try:
            sc.render.engine = eng
            break
        except TypeError:
            pass
    sc.render.resolution_x, sc.render.resolution_y = 700, 900
    wd = bpy.data.worlds.new('w'); sc.world = wd
    try:
        wd.use_nodes = True
        next(n for n in wd.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (0.2, 0.2, 0.22, 1)
    except Exception:
        pass
    for name, rot, e in (('k', (55, 0, 35), 4.0), ('f', (60, 0, -60), 1.5), ('r', (40, 0, 180), 3.0)):
        l = bpy.data.lights.new(name, 'SUN'); l.energy = e
        o = bpy.data.objects.new(name, l); sc.collection.objects.link(o)
        o.rotation_euler = [math.radians(a) for a in rot]
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    h = max(v.co.z for v in body.data.vertices)
    cam.location = V((1.2, -2.6 * h / 1.8 - 0.4, h * 0.6))
    cam.rotation_euler = (V((0, 0, h * 0.5)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(MESHY, f'{OUTNAME}_rig_test.png')
    bpy.ops.render.render(write_still=True)
    for b in pb:
        b.rotation_euler = (0, 0, 0)
    bpy.context.view_layer.update()

bpy.ops.object.select_all(action='DESELECT')
body.select_set(True)
rig.select_set(True)
os.makedirs(os.path.join(MESHY, 'fbx'), exist_ok=True)
out = os.path.join(MESHY, 'fbx', OUTNAME + '.fbx')
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'ARMATURE', 'MESH'},
                         apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                         add_leaf_bones=True, use_armature_deform_only=False, bake_anim=False, mesh_smooth_type='FACE',
                         primary_bone_axis='Y', secondary_bone_axis='X', path_mode='COPY', embed_textures=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(MESHY, 'fbx', OUTNAME + '.blend'))
print('[RIG] exportado', out)
