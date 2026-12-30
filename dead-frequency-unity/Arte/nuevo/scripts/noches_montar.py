# Une los fotogramas de una noche (c_0001… de una sola carpeta, vengan de Blender o de Unity) en su mp4: H.264, 24 fps, sin sonido.
# blender -b --python noches_montar.py -- <noche> <carpeta de fotogramas> <salida.mp4>
import bpy, sys, os
NOCHE, D, OUT = sys.argv[sys.argv.index('--') + 1:][:3]
# segundo en que acaba el vídeo y segundos en que cambia de lugar (con un fundido corto a negro); los mismos tiempos que NightVideo.cs
CORTES = {'1': (10, []), '2': (19, [6, 12.5]), '4': (11, [5.5]), '5': (17.5, [5, 12]), '6': (11.5, [6]), '7': (11.5, []), '8': (13.5, [7.5]), '9': (10.5, [4]), '10': (13, [])}
FIN, CAMBIOS = CORTES[NOCHE]; N = int(round(FIN * 24)); F = lambda t: int(round(t * 24)) + 1
falta = [i for i in range(1, N + 1) if not os.path.exists(os.path.join(D, 'c_%04d.png' % i))]
if falta: raise SystemExit('ERROR faltan %d fotogramas: %s' % (len(falta), falta[:8]))
s = bpy.context.scene; s.sequence_editor_create(); im = s.sequence_editor.strips.new_image('peli', os.path.join(D, 'c_0001.png'), 1, 1)
for i in range(2, N + 1): im.elements.append('c_%04d.png' % i)
im.blend_type = 'ALPHA_OVER'
def ne(f0, f1, a, b):
    for f, v in ((f0, a), (f1, b)): im.blend_alpha = v; im.keyframe_insert('blend_alpha', frame=f)
ne(1, F(.8), 0, 1)
for t in CAMBIOS: ne(F(t - .25), F(t) - 1, 1, 0); ne(F(t), F(t + .25), 0, 1)
ne(F(FIN - .9), N, 1, 0)
r = s.render; r.resolution_x, r.resolution_y, r.resolution_percentage, r.fps = 1280, 720, 100, 24; s.frame_start, s.frame_end = 1, N; s.view_settings.view_transform = 'Standard'; s.view_settings.look = 'None'
if hasattr(r.image_settings, 'media_type'): r.image_settings.media_type = 'VIDEO'
r.image_settings.file_format = 'FFMPEG'; f = r.ffmpeg; f.format = 'MPEG4'; f.codec = 'H264'; f.constant_rate_factor = 'HIGH'; f.ffmpeg_preset = 'GOOD'; f.gopsize = 12; f.audio_codec = 'NONE'; r.filepath = OUT; r.use_file_extension = False
bpy.ops.render.render(animation=True); print('montada', NOCHE, N, os.path.getsize(OUT) // 1024, 'KB')
