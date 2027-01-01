# Une los planos de planos.json en intro.mp4 (H.264, 24 fps, sin sonido), con fundidos a negro entre ellos.
# blender -b --python intro2_montar.py -- <carpeta con las tomas: c, h, o, p, n, r, f> <fotogramas de la entrada (30dic)> <carpeta de la película> <salida.mp4> [porcentaje]
import bpy, sys, os, json, shutil
T, ENT, D, OUT = sys.argv[sys.argv.index('--') + 1:][:4]; PCT = int(sys.argv[-1]) if sys.argv[-1].isdigit() else 100; FPS = 24; os.makedirs(D, exist_ok=True)
P = json.load(open(r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\intro2\planos.json', encoding='utf-8')); falta = []; n = 0
for p in P:
    a = round(p['desde'] * FPS); p['f0'] = n + 1
    for i in range(1, round(p['dura'] * FPS) + 1):
        n += 1; o = os.path.join(ENT if p['carpeta'] == '30dic' else os.path.join(T, p['carpeta']), 'c_%04d.png' % (a + i)); d = os.path.join(D, 'c_%04d.png' % n)
        if not os.path.exists(o): falta.append(o); continue
        if os.path.exists(d): os.remove(d)
        os.link(o, d) if os.path.splitdrive(o)[0].lower() == os.path.splitdrive(d)[0].lower() else shutil.copy(o, d)
if falta: raise SystemExit('faltan %d fotogramas: %s' % (len(falta), falta[:8]))
s = bpy.context.scene; s.sequence_editor_create(); im = s.sequence_editor.strips.new_image('peli', os.path.join(D, 'c_0001.png'), 1, 1)
for i in range(2, n + 1): im.elements.append('c_%04d.png' % i)
im.blend_type = 'ALPHA_OVER'; r = s.render; r.resolution_x, r.resolution_y, r.resolution_percentage, r.fps = 1280 * PCT // 100, 720 * PCT // 100, 100, FPS
def ne(f0, f1, a, b):   # de opacidad a a opacidad b
    for f, v in ((f0, a), (f1, b)): im.blend_alpha = v; im.keyframe_insert('blend_alpha', frame=f)
FUN = dict(A=.25, C=.3, O=.35, K=.3, P=.3, T=.3, N=.3, V=.25, B=.6, D=.25, F=.35, G=.4, R=.7, X=.35, I=.15, J=.15)      # de E no hay: la llamada entra al corte
ne(1, 29, 0, 1)
for p in P[1:]:
    d = round(FUN.get(p['plano'], 0) * FPS); f = p['f0']
    if d: ne(f - d, f - 1, 1, 0); ne(f, f + d, 0, 1)
s.frame_start, s.frame_end = 1, n; s.view_settings.view_transform = 'Standard'; s.view_settings.look = 'None'
if hasattr(r.image_settings, 'media_type'): r.image_settings.media_type = 'VIDEO'
r.image_settings.file_format = 'FFMPEG'; f = r.ffmpeg; f.format = 'MPEG4'; f.codec = 'H264'; f.constant_rate_factor = 'HIGH'; f.ffmpeg_preset = 'GOOD'; f.gopsize = 12; f.audio_codec = 'NONE'; r.filepath = OUT; r.use_file_extension = False
bpy.ops.render.render(animation=True); print('montada', n, 'fotogramas', os.path.getsize(OUT) // 1024, 'KB')
