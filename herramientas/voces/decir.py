# Voces en español hechas en este PC con Piper (es_ES sharvard, CC BY 3.0). Ver LEEME.md.
# uso: python decir.py <lista.tsv> <carpeta_salida> [--voz M|F] [--ritmo 1.0] [--tono 0] [--radio 0..1] [--pausa 0.1]
# La lista lleva una frase por línea:  nombre<TAB>texto  y, si hace falta, <TAB>opciones propias (p. ej. --tono -2 --ritmo 1.2)
import sys, os, argparse, shlex
AQUI = os.path.dirname(os.path.abspath(__file__)); PIPER = os.path.join(AQUI, '..', 'piper')
sys.path.insert(0, os.path.join(PIPER, 'lib'))
import numpy as np, wave
from piper import PiperVoice, SynthesisConfig
SR = 44100

def opciones(args, base=None):
    p = argparse.ArgumentParser(); p.add_argument('--voz', default='M'); p.add_argument('--ritmo', type=float, default=1.0)
    p.add_argument('--tono', type=float, default=0); p.add_argument('--radio', type=float, default=0); p.add_argument('--pausa', type=float, default=.1)
    p.add_argument('--viveza', type=float, default=.667)
    return p.parse_args(args, argparse.Namespace(**vars(base)) if base else None)

def remuestrea(x, n):
    return np.interp(np.linspace(0, len(x) - 1, n), np.arange(len(x)), x)

def banda(x, lo, hi):
    S = np.fft.rfft(x, len(x) + SR // 4); f = np.fft.rfftfreq(len(x) + SR // 4, 1 / SR)
    S *= 1 / np.sqrt(1 + (lo / np.maximum(f, 1)) ** 8) / np.sqrt(1 + (f / hi) ** 8)
    return np.fft.irfft(S)[:len(x)]

def di(v, texto, o):
    k = 2 ** (o.tono / 12)                       # bajar el tono alarga: se compensa pidiendo a Piper que hable más deprisa
    c = SynthesisConfig(speaker_id={'M': 0, 'F': 1}[o.voz], length_scale=o.ritmo * k, noise_scale=o.viveza)
    x = np.concatenate([t.audio_float_array for t in v.synthesize(texto, c)]).astype(float); sr = v.config.sample_rate
    x = remuestrea(x, int(len(x) * SR / sr / k))
    a = np.where(np.abs(x) > .01 * np.abs(x).max())[0]; x = x[max(0, a[0] - 600):a[-1] + 2500]
    x /= np.abs(x).max()
    if o.radio > 0:
        g = 1 + 4 * o.radio; x = np.tanh(g * banda(x, 280, 3600)) / np.tanh(g); x = banda(x, 280, 3600); x /= np.abs(x).max()
        x += np.random.default_rng(len(x)).normal(0, .012 * o.radio, len(x))
    n = 200; x[:n] *= np.linspace(0, 1, n); x[-n * 4:] *= np.linspace(1, 0, n * 4); s = np.zeros(int(o.pausa * SR))
    return np.concatenate([s, x * .85, s])

if __name__ == '__main__':
    base = opciones(sys.argv[3:]); v = PiperVoice.load(os.path.join(PIPER, 'voz', 'es_ES-sharvard-medium.onnx')); os.makedirs(sys.argv[2], exist_ok=True)
    for l in open(sys.argv[1], encoding='utf-8'):
        if not l.strip() or l.startswith('#'): continue
        c = l.rstrip('\n').split('\t'); y = di(v, c[1], opciones(shlex.split(c[2]), base) if len(c) > 2 else base)
        with wave.open(os.path.join(sys.argv[2], c[0] + '.wav'), 'wb') as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(y, -1, 1) * 32767).astype('<i2').tobytes())
        print(f'{c[0]}  {len(y)/SR:.2f} s')
