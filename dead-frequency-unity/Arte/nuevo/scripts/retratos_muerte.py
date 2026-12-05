# Retratos para la pantalla de muerte (04-12-2026, fran: «se verá a quien te mató posando»).
# Abre cada personaje con su rig, lo pone en una pose amenazante, lo ilumina como un cartel de terror (luz dura de
# abajo y contraluces rojos) y lo renderiza con fondo transparente en Assets/Resources/Muerte/<id>.png.
#   blender -b --factory-startup --python retratos_muerte.py
import bpy, os, math
from mathutils import Vector as V, Matrix

OUT = r'D:\Juego de cloud\dead-frequency-unity\Assets\Resources\Muerte'
os.makedirs(OUT, exist_ok=True)
MESHY = r'D:\Juego de cloud\meshy_modelos\fbx'
OYENTE = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\oyente_v3\oyente_v3.blend'

def rotw(rig, name, axis, deg):
    """Gira un hueso alrededor de un eje del mundo que pasa por su cabeza (la pose se escribe en espacio de armadura)."""
    pb = rig.pose.bones.get(name)
    if pb is None: print('[ret] falta hueso', name); return
    bpy.context.view_layer.update()
    h = pb.head.copy()
    R = Matrix.Rotation(math.radians(deg), 4, V(axis))
    pb.matrix = Matrix.Translation(h) @ R @ Matrix.Translation(-h) @ pb.matrix
    bpy.context.view_layer.update()

def side_sign(rig, name):
    pb = rig.pose.bones.get(name)
    return 1.0 if pb is not None and pb.head.x > 0 else -1.0

def studio(sc, center, height, front, tag, look_frac=0.62, dist=3.4, lens=50):
    for o in [o for o in sc.objects if o.type in ('CAMERA', 'LIGHT')]: bpy.data.objects.remove(o, do_unlink=True)
    eng = [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
    sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in eng else 'BLENDER_EEVEE_NEXT'
    sc.render.film_transparent = True
    sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = -0.7
    w = sc.world or bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
    w.node_tree.nodes['Background'].inputs['Color'].default_value = (0.0, 0.0, 0.0, 1)
    w.node_tree.nodes['Background'].inputs['Strength'].default_value = 0.0
    up = V((0, 0, 1)); side = front.cross(up).normalized()
    target = center + up * (height * (look_frac - 0.5))
    def light(n, loc, energy, size, color):
        ld = bpy.data.lights.new(n, 'AREA'); ld.energy = energy; ld.size = size; ld.color = color
        lo = bpy.data.objects.new(n, ld); sc.collection.objects.link(lo); lo.location = loc
        lo.rotation_euler = (target - loc).to_track_quat('-Z', 'Y').to_euler()
    base = center - up * (height * 0.5)
    light('clave_abajo', base + front * 1.6 + side * 0.9 + up * 0.35, 420, 0.9, (1.0, 0.86, 0.72))   # de abajo: cara de terror
    light('contra_roja_1', center + -front * 1.6 + side * 1.4 + up * height * 0.45, 1800, 1.2, (1.0, 0.12, 0.06))
    light('contra_roja_2', center + -front * 1.6 - side * 1.4 + up * height * 0.3, 1400, 1.2, (0.9, 0.08, 0.05))
    light('relleno', center + front * 2.5 - side * 1.8 + up * height * 0.6, 120, 2.5, (0.55, 0.6, 0.8))
    cd = bpy.data.cameras.new('cam'); cam = bpy.data.objects.new('cam', cd); sc.collection.objects.link(cam); sc.camera = cam
    cd.lens = lens
    cam.location = target + front * dist + side * dist * 0.32 - up * height * 0.12   # algo de abajo: impone
    cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.resolution_x = 900; sc.render.resolution_y = 1200
    sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'
    sc.render.filepath = os.path.join(OUT, tag + '.png')
    bpy.ops.render.render(write_still=True)
    print('[ret] OK', tag)

def bbox(objs):
    pts = [o.matrix_world @ V(c) for o in objs for c in o.bound_box]
    mn = V((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = V((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return (mn + mx) / 2, mx.z - mn.z

def front_of(sc, center):
    cam = next((o for o in sc.objects if o.type == 'CAMERA'), None)
    if cam is not None:
        f = cam.location - center; f.z = 0
        if f.length > 0.1: return f.normalized()
    return V((0, -1, 0))

def pose_mode(rig):
    for o in bpy.context.scene.objects: o.select_set(False)
    rig.select_set(True); bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='POSE')

X, Y, Z = (1, 0, 0), (0, 1, 0), (0, 0, 1)

def do_humanoid(tag, blend, kind):
    bpy.ops.wm.open_mainfile(filepath=blend)
    sc = bpy.context.scene
    rig = next(o for o in sc.objects if o.type == 'ARMATURE')
    meshes = [o for o in sc.objects if o.type == 'MESH']
    c, h = bbox(meshes)
    F = front_of(sc, c)
    # eje «hacia delante» del mundo para inclinar: giro alrededor de la perpendicular a F
    fwd_axis = tuple(F.cross(V((0, 0, 1))).normalized() * -1)   # positivo = la parte de arriba va hacia F
    pose_mode(rig)
    sL = side_sign(rig, 'arm.L'); sR = side_sign(rig, 'arm.R')
    def arm_forward(n, deg): rotw(rig, n, fwd_axis, -deg)            # sube el brazo hacia delante
    def arm_out(n, s, deg): rotw(rig, n, tuple(F), -s * deg)          # lo abre hacia su lado
    if kind == 'locutor':
        # presentador: un brazo abierto saludando al público, el otro señalándote; se inclina hacia ti
        rotw(rig, 'chest', fwd_axis, 10); rotw(rig, 'head', fwd_axis, -8); rotw(rig, 'head', tuple(F), 14)
        arm_out('arm.L', sL, 75); rotw(rig, 'forearm.L', fwd_axis, -40)
        arm_forward('arm.R', 80); arm_out('arm.R', sR, 10); rotw(rig, 'forearm.R', fwd_axis, -10)
    elif kind == 'kila':
        # se abalanza: agachada, brazos hacia ti, cabeza ladeada
        rotw(rig, 'spine', fwd_axis, 18); rotw(rig, 'chest', fwd_axis, 12); rotw(rig, 'head', tuple(F), -24)
        arm_forward('arm.L', 70); arm_out('arm.L', sL, 18); rotw(rig, 'forearm.L', fwd_axis, -25)
        arm_forward('arm.R', 55); arm_out('arm.R', sR, 25); rotw(rig, 'forearm.R', fwd_axis, -40)
        rotw(rig, 'thigh.L', fwd_axis, -25); rotw(rig, 'shin.L', fwd_axis, 30)
    elif kind == 'coro':
        # director de su propio coro: brazos abiertos, las tres cabezas giradas cada una a un lado
        rotw(rig, 'chest', fwd_axis, 6)
        arm_out('arm.L', sL, 60); arm_forward('arm.L', 25)
        arm_out('arm.R', sR, 60); arm_forward('arm.R', 25)
        for i, (a, b) in enumerate(((-22, 10), (6, -14), (24, 12))):
            rotw(rig, 'head%d' % i, tuple(F), a); rotw(rig, 'head%d' % i, fwd_axis, b * 0.6)
    bpy.ops.object.mode_set(mode='OBJECT')
    studio(sc, c, h, F, tag)

def do_oyente():
    bpy.ops.wm.open_mainfile(filepath=OYENTE)
    sc = bpy.context.scene
    rig = bpy.data.objects['oyente_rig']
    meshes = [o for o in sc.objects if o.type == 'MESH']
    c, h = bbox(meshes)
    F = V((0, -1, 0))
    fwd_axis = tuple(F.cross(V((0, 0, 1))).normalized() * -1)
    pose_mode(rig)
    for pb in rig.pose.bones: pb.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    rotw(rig, 'lumbar_01', fwd_axis, 12); rotw(rig, 'lumbar_02', fwd_axis, 12); rotw(rig, 'spine_02', fwd_axis, 8)
    rotw(rig, 'head', tuple(F), 22); rotw(rig, 'head', fwd_axis, 10)
    rotw(rig, 'arm_long_02', fwd_axis, 25); rotw(rig, 'arm_long_04', fwd_axis, -20)
    rotw(rig, 'arm_short_L_01', fwd_axis, -55); rotw(rig, 'arm_short_L_02', fwd_axis, -35)
    for cn in 'ABCD': rotw(rig, 'cable_%s_01' % cn, tuple(F), 18)
    bpy.ops.object.mode_set(mode='OBJECT')
    studio(sc, c, h, F, 'oyente', look_frac=0.66, dist=4.6, lens=45)

do_humanoid('locutor', os.path.join(MESHY, 'locutor.blend'), 'locutor')
do_humanoid('kila', os.path.join(MESHY, 'mascota.blend'), 'kila')
do_humanoid('coro', os.path.join(MESHY, 'coro_v2.blend'), 'coro')
do_oyente()
print('[ret] FIN')

