# blender -b -P exr_a_png.py -- <carpeta>   → convierte cada .exr (recursivo) en .png de 8 bits al lado, sin gestión de color.   [blender = herramientas\blender.ps1 -> Blender 5.x]
import bpy, sys, os

root = sys.argv[sys.argv.index('--') + 1]
sc = bpy.context.scene
try:
    sc.view_settings.view_transform = 'Raw'          # datos: sin curva de visualización
except TypeError:
    sc.view_settings.view_transform = 'Standard'
sc.render.image_settings.file_format = 'PNG'
sc.render.image_settings.color_depth = '8'
for dp, _, fs in os.walk(root):
    for f in fs:
        if not f.lower().endswith('.exr'):
            continue
        src = os.path.join(dp, f)
        img = bpy.data.images.load(src)
        img.colorspace_settings.name = 'Non-Color'
        _ = img.pixels[0]                                  # fuerza la carga
        out = src[:-4] + '.png'
        img.save_render(out, scene=sc)
        bpy.data.images.remove(img)
        print('[EXR]', out, flush=True)
