# Silueta de El Oyente para el fondo del menú (04-12-2026): abre oyente_meshy.blend (sin guardarlo), pone una pose
# un poco encorvada y renderiza con fondo transparente en Workbench (plano, blanco) a Assets/Resources/Menu/oyente_silueta.png.
# En el juego se tiñe de negro/rojo y aparece un instante (subliminal).
import bpy, os, math
from mathutils import Vector
D = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\oyente_meshy'
OUT = r'D:\Juego de cloud\dead-frequency-unity\Assets\Resources\Menu\oyente_silueta.png'
bpy.ops.wm.open_mainfile(filepath=os.path.join(D, 'oyente_meshy.blend'))
sc = bpy.context.scene
for o in list(sc.objects):
    if o.type not in ('MESH', 'ARMATURE'): bpy.data.objects.remove(o, do_unlink=True)
arm = next(o for o in sc.objects if o.type == 'ARMATURE')
body = next(o for o in sc.objects if o.type == 'MESH' and any(m.type == 'ARMATURE' for m in o.modifiers))
for o in list(sc.objects):
    if o not in (arm, body): bpy.data.objects.remove(o, do_unlink=True)
# pose: cabeza ladeada y columna algo doblada
pb = arm.pose.bones
for n, ang in (('spine_02', 8), ('spine_03', 10), ('neck', 14)):
    if n in pb: pb[n].rotation_mode = 'XYZ'; pb[n].rotation_euler = (math.radians(ang), 0, 0)
if 'head' in pb: pb['head'].rotation_mode = 'XYZ'; pb['head'].rotation_euler = (0, math.radians(22), 0)
bpy.context.view_layer.update()
cam_d = bpy.data.cameras.new('cam'); cam_d.type = 'ORTHO'; cam_d.ortho_scale = 2.7
cam = bpy.data.objects.new('cam', cam_d); sc.collection.objects.link(cam)
cam.location = (-0.38, -6, 1.08); cam.rotation_euler = (math.radians(90), 0, 0)
sc.camera = cam
sc.render.engine = 'BLENDER_WORKBENCH'
sc.display.shading.light = 'FLAT'; sc.display.shading.color_type = 'SINGLE'; sc.display.shading.single_color = (1, 1, 1)
sc.render.film_transparent = True
sc.render.resolution_x = 512; sc.render.resolution_y = 512; sc.render.resolution_percentage = 100
sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'
sc.view_settings.view_transform = 'Standard'
sc.render.filepath = OUT
bpy.ops.render.render(write_still=True)
print('[silueta] OK', OUT)

