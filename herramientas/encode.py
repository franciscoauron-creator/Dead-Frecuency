import bpy, sys, os
# uso: blender -b -P encode.py -- <carpeta frames> <salida.mp4> [sonidos.txt]   [blender = herramientas\blender.ps1 -> Blender 5.x]
args = sys.argv[sys.argv.index('--') + 1:]
frames_dir, out = args[0], args[1]
sounds = args[2] if len(args) > 2 else None
AUDIO = r'D:\Juego de cloud\dead-frequency-unity\Assets\Resources\Audio'
files = sorted(f for f in os.listdir(frames_dir) if f.endswith('.jpg'))
sc = bpy.context.scene
sc.sequence_editor_create()
se = sc.sequence_editor
coll = se.strips if hasattr(se, 'strips') else se.sequences
st = coll.new_image('f', os.path.join(frames_dir, files[0]), 1, 1)
for f in files[1:]:
    st.elements.append(f)
n_snd = 0
if sounds and os.path.exists(sounds):
    ch = 2
    for line in open(sounds, encoding='utf-8'):
        parts = line.strip().split(';')
        if len(parts) != 3:
            continue
        frame, path, vol = int(parts[0]), parts[1], float(parts[2])
        base = os.path.join(AUDIO, path.replace('/', os.sep))
        mp3 = next((base + e for e in ('.mp3', '.wav', '.ogg') if os.path.exists(base + e)), base + '.mp3')
        if not os.path.exists(mp3):
            print('falta', mp3)
            continue
        snd = coll.new_sound('s%d' % n_snd, mp3, ch, frame + 1)
        snd.volume = vol
        ch = 2 + (ch - 1) % 30   # cada sonido en su canal para que se puedan solapar
        n_snd += 1
sc.frame_start, sc.frame_end = 1, len(files)
sc.render.fps = 30
sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = 1280, 720, 100
if hasattr(sc.render.image_settings, 'media_type'):   # Blender 5: primero el tipo de salida
    sc.render.image_settings.media_type = 'VIDEO'
sc.render.image_settings.file_format = 'FFMPEG'
sc.render.ffmpeg.format = 'MPEG4'
sc.render.ffmpeg.codec = 'H264'
sc.render.ffmpeg.constant_rate_factor = 'HIGH'
sc.render.ffmpeg.audio_codec = 'AAC'
sc.render.ffmpeg.audio_bitrate = 192
sc.render.filepath = out
bpy.ops.render.render(animation=True)
print('VIDEO', out, len(files), 'fotogramas,', n_snd, 'sonidos')
