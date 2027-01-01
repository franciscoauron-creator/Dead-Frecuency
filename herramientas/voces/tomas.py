# Hace muchas tomas de cada número (code_0..9) para elegir la que mejor se entiende con elige.ps1. uso: python tomas.py <salida> [M|F]
import sys, os, wave, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import decir as d
v = d.PiperVoice.load(os.path.join(d.PIPER, 'voz', 'es_ES-sharvard-medium.onnx')); P = 'cero uno dos tres cuatro cinco seis siete ocho nueve'.split(); os.makedirs(sys.argv[1], exist_ok=True)
for i, p in enumerate(P):
    k = 0
    for t in (p.capitalize() + '.', p + '!', p + ', ' + p + '.'):
        for r in (1.1, 1.3, 1.5):
            for z in (.3, .6, .9):
                o = d.opciones(['--voz', (sys.argv + ['M'])[2], '--ritmo', str(r), '--viveza', str(z), '--radio', '0.25', '--pausa', '0.3', '--tono', '-0.5']); y = d.di(v, t, o)
                if ',' in t:   # la palabra dicha dos veces: se corta por el silencio más largo y se usa la segunda
                    e = np.convolve(np.abs(y), np.ones(1500) / 1500, 'same'); a, b = int(len(y) * .35), int(len(y) * .65); c = a + int(np.argmin(e[a:b])); y = np.concatenate([np.zeros(13000), y[c:]])
                with wave.open(os.path.join(sys.argv[1], f'{i}_{k:02d}.wav'), 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(d.SR); w.writeframes((np.clip(y, -1, 1) * 32767).astype('<i2').tobytes())
                k += 1
