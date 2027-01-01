# Monta el vídeo de referencia de la noche 8 (CabinaVideo.cs): fotogramas + sonido.wav (el del juego), recortando la 2.ª parte.
# uso: blender -b -P noche8_cinta_video.py -- <carpeta de CabinaVideo> <salida.mp4> [segundos antes de la parada]
import bpy, sys, os
a = sys.argv[sys.argv.index('--') + 1:]
d, out, antes = a[0], a[1], float(a[2]) if len(a) > 2 else 1.5
e = dict(l.strip().split('=') for l in open(os.path.join(d, 'estado.txt'), encoding='utf-8') if '=' in l)
n, corte, parada = int(e['fotogramas']), int(e['corte']), int(e['parada'])
ini = max(corte, parada - int(antes * 30))
fr = os.path.join(d, 'frames')
trozos = [(0, corte), (ini, n)]
sc = bpy.context.scene
se = sc.sequence_editor_create()
coll = se.strips if hasattr(se, 'strips') else se.sequences
sc.render.fps = 30
pos = 1
for k, (x, y) in enumerate(trozos):
    st = coll.new_image('v%d' % k, os.path.join(fr, 'f%04d.jpg' % x), 1, pos)
    for i in range(x + 1, y): st.elements.append('f%04d.jpg' % i)
    s = coll.new_sound('s%d' % k, os.path.join(d, 'sonido.wav'), 2 + k, pos - x)
    s.frame_offset_start = x
    s.frame_final_duration = y - x
    pos += y - x
sc.frame_start, sc.frame_end = 1, pos - 1
r = sc.render
r.resolution_x, r.resolution_y, r.resolution_percentage = 1280, 720, 100
if hasattr(r.image_settings, 'media_type'): r.image_settings.media_type = 'VIDEO'
r.image_settings.file_format = 'FFMPEG'
r.ffmpeg.format, r.ffmpeg.codec, r.ffmpeg.constant_rate_factor = 'MPEG4', 'H264', 'HIGH'
r.ffmpeg.audio_codec, r.ffmpeg.audio_bitrate = 'AAC', 192
sc.view_settings.view_transform = 'Standard'
r.filepath = out
bpy.ops.render.render(animation=True)
print('VIDEO %s: %.1f s; clic en %.1f s; corte en %.1f s; parada en %.1f s' % (out, (pos - 1) / 30, int(e['clic']) / 30, corte / 30, (corte + parada - ini) / 30))
