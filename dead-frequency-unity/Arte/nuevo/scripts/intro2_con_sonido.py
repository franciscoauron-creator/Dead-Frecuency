# Copia de la intro para ver fuera del juego: el vídeo con las voces, sonidos, rótulos y subtítulos de IntroDirector.cs.
# blender -b --python intro2_con_sonido.py -- <carpeta dead-frequency-unity> <salida.mp4>
# Las dos paradas con clic no se paran; los subtítulos salen enteros (en el juego, palabra a palabra).
import bpy, re, sys, os, glob
raiz, sal = sys.argv[-2:]; FPS = 24
cs = open(raiz + '/Assets/Scripts/Story/IntroDirector.cs', encoding='utf-8-sig').read()
cs = '\n'.join(l.split('//')[0] for l in cs.split('\n'))
def clip(n): return glob.glob(raiz + '/Assets/Resources/Story/' + n + '.[wm][ap][v3]')[0]
F = lambda s: float(s)
def campo(b, c): return F(re.search(r'\b' + c + r' = ([\d.]+)f', b).group(1))
def texto(b, c):
    m = re.search(r'\b' + c + r' = "([^"]*)"', b); return m.group(1) if m else None
s = bpy.context.scene; r = s.render; r.fps = FPS
r.resolution_x, r.resolution_y, r.resolution_percentage = 1280, 720, 100
s.view_settings.view_transform = 'Standard'
ed = s.sequence_editor_create(); S = ed.strips
v = S.new_movie('v', raiz + '/Assets/StreamingAssets/Intro/intro.mp4', 1, 1); N = v.frame_final_duration
s.frame_start, s.frame_end = 1, N
fr = lambda t: 1 + int(round(t * FPS)); canal = [10]
def suena(n, t, g):
    canal[0] = 10 + (canal[0] - 9) % 40
    x = S.new_sound(n, clip(n), canal[0], fr(t)); x.volume = g; return x
voces = re.findall(r'new Line \{(.*?)\}', cs); cues = re.findall(r'new Cue\(([\d.]+)f, "([^"]+)", ([\d.]+)f\)', cs); camas = re.findall(r'new Bed \{(.*?)\}', cs)
def rotulo(txt, t, d, x, y, px, col, al):
    k = S.new_effect('t', 'TEXT', 60 + int(y * 50), fr(t), length=int(d * FPS))
    k.text, k.font_size, k.color, k.use_shadow, k.use_outline = txt, px, col, True, True
    k.outline_color = (0, 0, 0, 1); k.outline_width = .16; k.location = (x, y); k.anchor_x = al; k.alignment_x = al; k.wrap_width = .8
    k.blend_type = 'ALPHA_OVER'
    for f, a in ((0, 0), (8, 1), (int(d * FPS) - 9, 1), (int(d * FPS) - 1, 0)):
        k.blend_alpha = a; k.keyframe_insert('blend_alpha', frame=fr(t) + f)
CL = (.95, .92, .82, 1)
for b in voces:
    t, d = campo(b, 't'), campo(b, 'len'); suena('Comic/Voz/' + texto(b, 'voice'), t, 1)
    rotulo(texto(b, 'text'), t, d, .5, .1, 30, CL, 'CENTER')
    if texto(b, 'who'): rotulo(texto(b, 'who'), t, d, .5, .19, 18, (.85, .69, .25, 1), 'CENTER')
som = bpy.data.images.new('sombra', 16, 720, alpha=True); px = []
for y in range(720): k = max(0, min(1, (1 - y / 260) * 1.5)); px += [0, 0, 0, .88 * k * k * (3 - 2 * k)] * 16
som.pixels = px; som.filepath_raw = os.path.splitext(sal)[0] + '_sombra.png'; som.file_format = 'PNG'; som.save()
def sombra(t, d):
    k = S.new_image('s', som.filepath_raw, 55, fr(t)); k.frame_final_duration = int(d * FPS); k.transform.scale_x = 80; k.transform.scale_y = 1; k.blend_type = 'ALPHA_OVER'
    for f, a in ((0, 0), (20, 1), (int(d * FPS) - 17, 1), (int(d * FPS) - 1, 0)): k.blend_alpha = a; k.keyframe_insert('blend_alpha', frame=fr(t) + f)
for b in re.findall(r'new Rotulo \{(.*?)\}', cs):
    sombra(campo(b, 't'), campo(b, 'len'))
    rotulo(texto(b, 'a'), campo(b, 't'), campo(b, 'len'), .055, .15, 34, CL, 'LEFT'); rotulo(texto(b, 'b'), campo(b, 't'), campo(b, 'len'), .055, .1, 22, CL, 'LEFT')
rotulo('ESTACIÓN KILOHERCIO', F(re.search(r'TitleAt = ([\d.]+)f', cs).group(1)), 5.8, .5, .25, 58, (.9, .87, .77, 1), 'CENTER')
for t, n, g in cues: suena(n, F(t), F(g))
for b in camas:
    a, z, g, fi, fo = (campo(b, c) for c in ('from', 'to', 'gain', 'fadeIn', 'fadeOut')); z = min(z, N / FPS); n = texto(b, 'sfx'); t = a
    while t < z - .05:
        x = suena(n, t, g); d = x.frame_final_duration / FPS
        if t + d > z: x.frame_final_duration = max(1, int((z - t) * FPS))
        for i in range(0, x.frame_final_duration + 6, 6):
            T = t + i / FPS; x.volume = g * max(0, min(1, (T - a) / fi, (z - T) / fo)); x.keyframe_insert('volume', frame=fr(t) + i)
        t += d
W = re.search(r'Walks = \{(.*?)\};', cs).group(1); k = 0
for a, z in re.findall(r'Vector2\(([\d.]+)f, ([\d.]+)f\)', W):
    t = F(a)
    while t < F(z): suena('Sfx/step_A_%d' % (k % 3), t, 0.3); k += 1; t += 0.582
im = r.image_settings
if hasattr(im, 'media_type'): im.media_type = 'VIDEO'
im.file_format = 'FFMPEG'; f = r.ffmpeg; f.format = 'MPEG4'; f.codec = 'H264'; f.constant_rate_factor = 'HIGH'; f.ffmpeg_preset = 'GOOD'; f.gopsize = 24
f.audio_codec = 'AAC'; f.audio_bitrate = 192; f.audio_mixrate = 48000
r.filepath = sal; r.use_file_extension = False
bpy.ops.render.render(animation=True); print('LISTO', N, len(voces), len(cues), len(camas), os.path.getsize(sal))
