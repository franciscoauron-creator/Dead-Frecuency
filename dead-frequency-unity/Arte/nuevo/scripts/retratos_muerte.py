# Retratos para la pantalla de muerte (04-12-2026, fran: «se verá a quien te mató posando»).
# v2 (05-12-2026, fran: «el texto y el modelo se ven mal»): poses suaves que no rompen la malla (los rigs de Meshy
# se deforman mal con giros grandes), cuerpo entero sin cortes, luz de estudio blanca y dura con contraluces,
# y recortado al contorno del personaje
# (así el juego lo encaja siempre igual, sin márgenes vacíos).
# v3 (08-12-2026, fran: «los modelos de muerte siguen mal»): vuelven a color, con sus texturas y más luz.
#   blender -b --factory-startup --python retratos_muerte.py [-- <carpeta de salida> [personaje ...]]
import bpy, os, sys, math
import numpy as np
from mathutils import Vector as V, Matrix

ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = ARGS[0] if ARGS else r'D:\Juego de cloud\dead-frequency-unity\Assets\Resources\Muerte'
ONLY = set(a.split("@")[0] for a in ARGS[1:])
YAW = {a.split("@")[0]: float(a.split("@")[1]) for a in ARGS[1:] if "@" in a}   # p. ej. oyente@40 (para probar ángulos)
os.makedirs(OUT, exist_ok=True)
MESHY = r'D:\Juego de cloud\meshy_modelos\fbx'
OYENTE = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\oyente_v3\oyente_v3.blend'
UP = V((0, 0, 1))


def rotw(rig, name, axis, deg):
    """Gira un hueso alrededor de un eje del mundo que pasa por su cabeza (la pose se escribe en espacio de armadura)."""
    pb = rig.pose.bones.get(name)
    if pb is None: print('[ret] falta hueso', name); return
    bpy.context.view_layer.update()
    h = pb.head.copy()
    R = Matrix.Rotation(math.radians(deg), 4, V(axis))
    pb.matrix = Matrix.Translation(h) @ R @ Matrix.Translation(-h) @ pb.matrix
    bpy.context.view_layer.update()


def eval_bbox(objs):
    """Caja del personaje ya posado (malla evaluada con la armadura)."""
    dg = bpy.context.evaluated_depsgraph_get()
    lo, hi = [], []
    for o in objs:
        oe = o.evaluated_get(dg)
        me = oe.to_mesh()
        co = np.empty(len(me.vertices) * 3, dtype=np.float32); me.vertices.foreach_get('co', co)
        co = co.reshape(-1, 3)
        mw = np.array(o.matrix_world, dtype=np.float32)
        w = co @ mw[:3, :3].T + mw[:3, 3]
        lo.append(w.min(0)); hi.append(w.max(0))
        oe.to_mesh_clear()
    mn = np.min(lo, 0); mx = np.max(hi, 0)
    return V(mn.tolist()), V(mx.tolist())


def studio(sc, meshes, front, tag, yaw=18.0, eye=0.42, lens=50):
    """Luz de estudio de terror en blanco y negro y cámara que encuadra el cuerpo entero (algo de abajo: impone)."""
    for o in [o for o in sc.objects if o.type in ('CAMERA', 'LIGHT')]: bpy.data.objects.remove(o, do_unlink=True)
    eng = [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
    sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in eng else 'BLENDER_EEVEE_NEXT'
    sc.render.film_transparent = True
    vts = [i.identifier for i in bpy.types.ColorManagedViewSettings.bl_rna.properties['view_transform'].enum_items]
    sc.view_settings.view_transform = 'AgX' if 'AgX' in vts else 'Filmic'   # sin quemar blancos
    try: sc.view_settings.look = 'AgX - Punchy'   # AgX solo apaga los colores; Punchy los devuelve
    except Exception: sc.view_settings.look = 'None'
    sc.view_settings.exposure = 0.3
    w = sc.world or bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
    w.node_tree.nodes['Background'].inputs['Color'].default_value = (0.0, 0.0, 0.0, 1)
    w.node_tree.nodes['Background'].inputs['Strength'].default_value = 0.0
    mn, mx = eval_bbox(meshes)
    c = (mn + mx) / 2; h = mx.z - mn.z; wd = max(mx.x - mn.x, mx.y - mn.y)
    # cámara girada «yaw» grados hacia su izquierda (tres cuartos) y a la altura eye*h, mirando al centro
    yaw = YAW.get(tag, yaw)
    f = Matrix.Rotation(math.radians(yaw), 3, 'Z') @ front
    side = f.cross(UP).normalized()
    target = V((c.x, c.y, mn.z + h * 0.5))
    size = max(h, wd * 1.25)
    dist = size * 0.5 / math.tan(math.atan(18.0 / lens)) * 1.15     # cabe entero (sensor 36 mm, eje vertical)
    def light(n, loc, energy, sz, color=(1, 1, 1)):
        ld = bpy.data.lights.new(n, 'AREA'); ld.energy = energy * h * h; ld.size = sz * h; ld.color = color
        lo = bpy.data.objects.new(n, ld); sc.collection.objects.link(lo); lo.location = loc
        lo.rotation_euler = (target - loc).to_track_quat('-Z', 'Y').to_euler()
    # v3 (08-12, fran: «siguen mal», el gris sin color no gusta): a color con sus texturas. Clave cálida y amplia
    # arriba-delante-izquierda, relleno frío suave por el otro lado (que no quede nada negro), contraluz blanco que
    # recorta la silueta contra el fondo negro y un contraluz rojo bajo (el rojo del juego, sin quemar el modelo)
    light('clave', target + f * h * 1.4 - side * h * 0.8 + UP * h * 0.7, 170, 0.7, (1.0, 0.93, 0.84))
    light('relleno', target + f * h * 1.6 + side * h * 1.0 + UP * h * 0.1, 55, 1.2, (0.80, 0.86, 1.0))
    light('contra_blanco', target - f * h * 1.1 + side * h * 0.9 + UP * h * 0.6, 260, 0.4, (1.0, 1.0, 1.0))
    light('contra_rojo', target - f * h * 1.1 - side * h * 0.9 + UP * h * 0.05, 160, 0.4, (1.0, 0.25, 0.18))
    cd = bpy.data.cameras.new('cam'); cam = bpy.data.objects.new('cam', cd); sc.collection.objects.link(cam); sc.camera = cam
    cd.lens = lens; cd.sensor_fit = 'VERTICAL'; cd.sensor_height = 36
    cam.location = V((target.x, target.y, mn.z + h * eye)) + f * dist
    cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.resolution_x = 1100; sc.render.resolution_y = 1400; sc.render.resolution_percentage = 100
    sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'
    raw = os.path.join(bpy.app.tempdir or OUT, tag + '_raw.png')
    sc.render.filepath = raw
    for intento in range(4):   # si el personaje toca un borde, se aleja la cámara y se repite
        bpy.ops.render.render(write_still=True)
        if finish(raw, os.path.join(OUT, tag + '.png')): break
        cam.location = target + (cam.location - target) * 1.15
    print('[ret] OK', tag)


def finish(raw, out, pad=12):
    """Recorte al contorno (con un margen) y algo de contraste, conservando el color."""
    img = bpy.data.images.load(raw)
    W, H = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
    a = px[:, :, 3]
    ys, xs = np.where(a > 0.02)
    y0, y1 = max(0, ys.min() - pad), min(H, ys.max() + 1 + pad)
    x0, x1 = max(0, xs.min() - pad), min(W, xs.max() + 1 + pad)
    px = px[y0:y1, x0:x1].copy()
    if ys.min() == 0 or ys.max() == H - 1 or xs.min() == 0 or xs.max() == W - 1:
        print('[ret] toca el borde, alejo la cámara', out); bpy.data.images.remove(img); return False
    # curva en S suave sobre el brillo, aplicada por igual a los tres canales (el PNG se carga con alfa recto)
    rgb = np.clip(px[:, :, :3], 0, 1)
    l = rgb.max(2, keepdims=True)
    l2 = l * l * (3 - 2 * l) * 0.35 + l * 0.65
    px[:, :, :3] = np.clip(rgb * (l2 / np.maximum(l, 1e-4)), 0, 1)
    h2, w2 = px.shape[:2]
    o = bpy.data.images.new('ret_out', w2, h2, alpha=True)
    o.pixels[:] = px.ravel()
    o.filepath_raw = out; o.file_format = 'PNG'; o.save()
    bpy.data.images.remove(o); bpy.data.images.remove(img)
    return True


def pose_mode(rig):
    for o in bpy.context.scene.objects: o.select_set(False)
    rig.select_set(True); bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='POSE')
    for pb in rig.pose.bones: pb.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()


# Los personajes de Meshy miran a -Y. tilt = eje para inclinar hacia delante (positivo: la parte de arriba va hacia
# la cámara); roll = eje frontal (ladea en el plano de la imagen); yawz = girar sobre sí mismo.
F = V((0, -1, 0))
TILT = tuple(F.cross(UP).normalized() * -1)
ROLL = tuple(F)
YAWZ = (0, 0, 1)


def do_humanoid(tag, blend, kind):
    bpy.ops.wm.open_mainfile(filepath=blend)
    sc = bpy.context.scene
    rig = next(o for o in sc.objects if o.type == 'ARMATURE')
    meshes = [o for o in sc.objects if o.type == 'MESH']
    pose_mode(rig)
    if kind == 'locutor':
        # el presentador te mira desde arriba, algo echado hacia ti, cabeza ladeada; un brazo algo abierto (saluda al público)
        rotw(rig, 'spine', TILT, 5); rotw(rig, 'chest', TILT, 6)
        rotw(rig, 'head', TILT, 12); rotw(rig, 'head', ROLL, 15)
        rotw(rig, 'forearm.L', TILT, 30)   # (abrir el brazo estira la chaqueta en pico)
        rotw(rig, 'arm.R', ROLL, 10); rotw(rig, 'forearm.R', TILT, 18)
    elif kind == 'kila':
        # la mascota: cabeza ladeada y algo bajada (te mira «con cariño»), abrazando la radio (el pelo se rompe si se mueven los brazos o el pecho)
        rotw(rig, 'head', ROLL, -18); rotw(rig, 'head', TILT, 8)
    elif kind == 'coro':
        # las tres cabezas giradas cada una a un lado, el cuerpo quieto (sostiene el libro)
        rotw(rig, 'chest', TILT, 4)
        for i, (a, b) in enumerate(((-16, 6), (5, 10), (18, 4))):
            rotw(rig, 'head%d' % i, ROLL, a); rotw(rig, 'head%d' % i, TILT, b)
    bpy.ops.object.mode_set(mode='OBJECT')
    studio(sc, meshes, F, tag, yaw=14 if kind != 'coro' else 8, eye=0.38)


def do_oyente():
    bpy.ops.wm.open_mainfile(filepath=OYENTE)
    sc = bpy.context.scene
    rig = bpy.data.objects['oyente_rig']
    meshes = [o for o in sc.objects if o.type == 'MESH']
    pose_mode(rig)
    # agazapado escuchando: columna algo más doblada, la cabeza-radio ladeada hacia ti, el brazo corto encogido
    rotw(rig, 'lumbar_01', TILT, 6); rotw(rig, 'lumbar_02', TILT, 6)
    rotw(rig, 'head', ROLL, 16); rotw(rig, 'head', TILT, 6)
    rotw(rig, 'arm_short_L_01', TILT, -20); rotw(rig, 'arm_short_L_02', TILT, -25)
    bpy.ops.object.mode_set(mode='OBJECT')
    # de tres cuartos: se le ve la cara-radio y el brazo largo queda detrás, apoyado
    studio(sc, meshes, F, 'oyente', yaw=35, eye=0.30, lens=45)


JOBS = {
    'locutor': lambda: do_humanoid('locutor', os.path.join(MESHY, 'locutor.blend'), 'locutor'),
    'kila': lambda: do_humanoid('kila', os.path.join(MESHY, 'mascota.blend'), 'kila'),
    'coro': lambda: do_humanoid('coro', os.path.join(MESHY, 'coro_v2.blend'), 'coro'),
    'oyente': do_oyente,
}
for k, job in JOBS.items():
    if not ONLY or k in ONLY: job()
print('[ret] FIN')
