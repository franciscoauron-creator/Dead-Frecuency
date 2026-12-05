# Monta el vídeo del sótano (04-12-2026) con el secuenciador de Blender: fotogramas f_0000.png... de
# Pruebas_integracion\sotano_video a 30 fps, con la exposición subida (solo en el vídeo) y H.264 de ~0,8 Mbit/s
# para que quede por debajo de 4 MB. Uso: blender -b --factory-startup --python sotano_video.py
import bpy, os, glob
SRC = r'D:\Juego de cloud\dead-frequency-unity\Pruebas_integracion\sotano_video'
OUT = r'D:\Juego de cloud\dead-frequency-unity\Capturas\sotano_video.mp4'
os.makedirs(os.path.dirname(OUT), exist_ok=True)
frames = sorted(glob.glob(os.path.join(SRC, 'f_*.png')))
print('[video] fotogramas', len(frames))
sc = bpy.context.scene
sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = 1280, 720, 100
sc.render.fps = 30
se = sc.sequence_editor_create()
strips = se.strips if hasattr(se, 'strips') else se.sequences
st = strips.new_image('sotano', frames[0], 1, 1)
for f in frames[1:]: st.elements.append(os.path.basename(f))
st.frame_final_duration = len(frames)
st.color_multiply = 2.8
mod = st.modifiers.new('brillo', 'BRIGHT_CONTRAST'); mod.bright = 3.0; mod.contrast = 6.0
sc.frame_start, sc.frame_end = 1, len(frames)
r = sc.render
if hasattr(r.image_settings, 'media_type'): r.image_settings.media_type = 'VIDEO'   # Blender 5
r.image_settings.file_format = 'FFMPEG'
r.ffmpeg.format = 'MPEG4'; r.ffmpeg.codec = 'H264'
r.ffmpeg.constant_rate_factor = 'NONE'
r.ffmpeg.video_bitrate = 780; r.ffmpeg.minrate = 0; r.ffmpeg.maxrate = 1200; r.ffmpeg.buffersize = 1792
r.ffmpeg.gopsize = 30; r.ffmpeg.audio_codec = 'NONE'
r.filepath = OUT
sc.view_settings.view_transform = 'Standard'
bpy.ops.render.render(animation=True)
print('[video] OK', OUT, os.path.getsize(OUT))
