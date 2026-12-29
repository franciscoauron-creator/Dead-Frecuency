# Une los fotogramas c_0001..c_2160 en intro.mp4 (H.264, 24 fps, sin sonido), con fundidos a negro entre algunos planos.
# blender -b --python intro_montar.py -- <carpeta de fotogramas> <salida.mp4> [último fotograma]
import bpy, sys, os
D, OUT = sys.argv[sys.argv.index('--') + 1:][:2]; N = int(sys.argv[-1]) if sys.argv[-1].isdigit() else 2160
falta = [i for i in range(1, N + 1) if not os.path.exists(os.path.join(D, 'c_%04d.png' % i))]
if falta: raise SystemExit('faltan %d fotogramas: %s' % (len(falta), falta[:8]))
s = bpy.context.scene; s.sequence_editor_create(); se = s.sequence_editor; st = se.strips
im = st.new_image('peli', os.path.join(D, 'c_0001.png'), 1, 1)
for i in range(2, N + 1): im.elements.append('c_%04d.png' % i)
im.blend_type = 'ALPHA_OVER'
def ne(f0, f1, a, b):   # de opacidad a a opacidad b
    for f, v in ((f0, a), (f1, b)): im.blend_alpha = v; im.keyframe_insert('blend_alpha', frame=f)
F = lambda t: int(t * 24) + 1
ne(1, F(1.2), 0, 1)
for t, d in ((8, .25), (19.5, .25), (30, .25), (49, .35), (56, .4), (65, .7), (73, .15), (78, .15)): ne(F(t - d), F(t) - 1, 1, 0); ne(F(t), F(t + d), 0, 1)
r = s.render; r.resolution_x, r.resolution_y, r.resolution_percentage, r.fps = 1280, 720, 100, 24; s.frame_start, s.frame_end = 1, N; s.view_settings.view_transform = 'Standard'; s.view_settings.look = 'None'
if hasattr(r.image_settings, 'media_type'): r.image_settings.media_type = 'VIDEO'
r.image_settings.file_format = 'FFMPEG'; f = r.ffmpeg; f.format = 'MPEG4'; f.codec = 'H264'; f.constant_rate_factor = 'HIGH'; f.ffmpeg_preset = 'GOOD'; f.gopsize = 12; f.audio_codec = 'NONE'; r.filepath = OUT; r.use_file_extension = False
bpy.ops.render.render(animation=True); print('montada', os.path.getsize(OUT) // 1024, 'KB')
