"""
Dead Frequency - importa voces grabadas a mano (R narrado por el autor) con el mismo procesado que las de IA.

  blender -b --python audio/import_recorded.py -- <raiz_web> <carpeta_grabaciones> <unity_assets>   [blender = herramientas\blender.ps1 -> Blender 5.x]

Cada grabación se llama como su archivo del guion (tutorial_n1_3.mp3, i_after1_0_2.mp3...).
- tutorial_* / briefing_*: cinta casera por radio (tape_on_radio) + clic de PLAY/STOP en la primera/última.
- i_after1_*: contestador automático (pitido solo en la primera frase).
- r_n*, i_after4/7/9, i_ending_*: radio AM en 1590 (como la voz 'raul').
Escribe en Resources/Audio/voice (radio) o Resources/Story/Voice (interludios), con copia de las anteriores en
Resources/../AudioPrevio/.
"""
import os, sys, shutil, re

argv = sys.argv[sys.argv.index('--') + 1:]
WEB, REC, UNITY = argv[0], argv[1], argv[2]
# Reutiliza las funciones de build_audio.py sin ejecutar su parte principal.
src = open(os.path.join(WEB, 'audio', 'build_audio.py'), encoding='utf-8').read()
src = src[:src.index('\nvoices = build_voices()')]
sys.argv = ['x', '--', WEB]
g = {'__name__': 'build_audio'}
exec(compile(src, 'build_audio.py', 'exec'), g)
np, VSR = g['np'], g['VSR']
load, trim, norm, silence = g['load'], g['trim'], g['norm'], g['silence']

# Últimos índices de cada cinta (para el clic de STOP).
LAST = {'tutorial_n1': 9, 'briefing_n2': 7, 'briefing_n3': 6, 'briefing_n4': 3, 'briefing_n5': 3, 'briefing_n6': 3,
        'briefing_n7': 2, 'briefing_n8': 2, 'briefing_n9': 2, 'briefing_n10': 4}

def cut_speech(x, sr, pre=0.12, post=0.3):
    """Recorta el silencio/ruido de sala de antes y después de la frase (grabaciones caseras con fondo de -40 dB)."""
    hop = int(0.02 * sr)
    m = len(x) // hop
    env = np.sqrt(np.mean(x[:m * hop].reshape(m, hop) ** 2, axis=1))
    on = np.where(env > np.percentile(env, 95) * 0.08)[0]
    if len(on) == 0:
        return x
    a = max(0, on[0] * hop - int(pre * sr))
    b = min(len(x), (on[-1] + 1) * hop + int(post * sr))
    y = x[a:b].copy()
    f = int(0.02 * sr)
    y[:f] *= np.linspace(0, 1, f)
    y[-int(0.08 * sr):] *= np.linspace(1, 0, int(0.08 * sr))
    return y


def am_radio(x, sr):
    x = g['band'](g['drive'](x, 1.8), sr, 320, 3100)
    return x + g['static_bed'](len(x), sr, 0.045)

backup = os.path.join(os.path.dirname(os.path.abspath(UNITY)), 'AudioPrevio')  # fuera de Assets
for f in sorted(os.listdir(REC)):
    if not f.lower().endswith(('.mp3', '.wav', '.m4a', '.ogg')):
        continue
    lid = os.path.splitext(f)[0]
    x = norm(cut_speech(load(os.path.join(REC, f), VSR), VSR))
    m = re.match(r'(tutorial_n1|briefing_n\d+)_(\d+)$', lid)
    if m:
        y = g['tape_on_radio'](x, VSR)
        parts = []
        if int(m.group(2)) == 0:
            parts += [g['tape_click'](VSR), silence(0.35, VSR)]
        parts.append(norm(y))
        if int(m.group(2)) == LAST[m.group(1)]:
            parts += [silence(0.6, VSR), g['tape_click'](VSR)]
        y = np.concatenate(parts)
        rel = os.path.join('Resources', 'Audio', 'voice', lid + '.mp3')
    elif lid.startswith('i_after1_'):
        y = g['answering_machine'](x, VSR)
        if not lid.endswith('_0_0'):
            y = y[int(0.6 * VSR):]  # sin el pitido: solo suena al empezar el mensaje
        rel = os.path.join('Resources', 'Story', 'Voice', lid + '.mp3')
    elif lid.startswith('i_'):
        y = am_radio(x, VSR)
        rel = os.path.join('Resources', 'Story', 'Voice', lid + '.mp3')
    else:
        y = am_radio(x, VSR)
        rel = os.path.join('Resources', 'Audio', 'voice', lid + '.mp3')
    dst = os.path.join(UNITY, rel)
    if os.path.exists(dst):
        b = os.path.join(backup, rel)
        os.makedirs(os.path.dirname(b), exist_ok=True)
        if not os.path.exists(b):
            shutil.copy2(dst, b)
    g['OUT'] = os.path.dirname(dst)
    d = g['save'](os.path.basename(dst), y, VSR, bitrate=64000)
    print('[grabada]', lid, '->', rel, round(d, 2), 's')
print('[grabada] FIN')
