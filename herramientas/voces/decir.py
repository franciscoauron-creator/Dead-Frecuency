# Voces en español hechas en este PC con Piper (es_ES sharvard, CC BY 3.0). Ver LEEME.md.
# uso: python decir.py <lista.tsv> <carpeta_salida> [--voz M|F] [--ritmo 1.0] [--tono 0] [--radio 0..1] [--pausa 0.1]
# La lista lleva una frase por línea:  nombre<TAB>texto  y, si hace falta, <TAB>opciones propias (p. ej. --tono -2 --ritmo 1.2)
import sys, os, argparse, shlex, re
AQUI = os.path.dirname(os.path.abspath(__file__)); PIPER = os.path.join(AQUI, '..', 'piper')
sys.path.insert(0, os.path.join(PIPER, 'lib'))
import numpy as np, wave
from piper import PiperVoice, SynthesisConfig
SR = 44100

def opciones(args, base=None):
    p = argparse.ArgumentParser(); p.add_argument('--voz', default='M'); p.add_argument('--ritmo', type=float, default=1.0)
    p.add_argument('--tono', type=float, default=0); p.add_argument('--radio', type=float, default=0); p.add_argument('--pausa', type=float, default=.1)
    p.add_argument('--viveza', type=float, default=.667)
    p.add_argument('--frase', type=float, default=0)   # silencio entre frases, en segundos (0 = todo seguido, como lo da Piper)
    p.add_argument('--cinta', type=float, default=0); p.add_argument('--boton', default='')   # sonido de casete de 0 a 1; golpe de tecla: ini o fin
    return p.parse_args(args, argparse.Namespace(**vars(base)) if base else None)

def remuestrea(x, n):
    return np.interp(np.linspace(0, len(x) - 1, n), np.arange(len(x)), x)

def banda(x, lo, hi):
    S = np.fft.rfft(x, len(x) + SR // 4); f = np.fft.rfftfreq(len(x) + SR // 4, 1 / SR)
    S *= 1 / np.sqrt(1 + (lo / np.maximum(f, 1)) ** 8) / np.sqrt(1 + (f / hi) ** 8)
    return np.fft.irfft(S)[:len(x)]

def tecla(fuerte):                                # golpe de una tecla del casete
    r = np.random.default_rng(7); t = np.arange(int(.16 * SR)) / SR
    y = r.normal(0, 1, len(t)) * np.exp(-t * 90) + .9 * np.sin(2 * np.pi * 140 * t) * np.exp(-t * 45); m = int(.045 * SR)
    y[m:] += .7 * r.normal(0, 1, len(t) - m) * np.exp(-t[:len(t) - m] * 130)
    return fuerte * banda(y, 90, 4200) / np.abs(y).max()

def casete(x, q):                                 # saturación, agudos perdidos, velocidad que oscila y pequeños desvanecimientos
    r = np.random.default_rng(len(x)); g = 1 + 2.5 * q; x = np.tanh(g * banda(x, 150, 6500 - 2300 * q)) / np.tanh(g); n = np.arange(len(x)); w = 0
    for f, d in ((.55, .007), (1.3, .003), (7.5, .0014)): w = w + q * d * SR / (2 * np.pi * f) * np.sin(2 * np.pi * f * n / SR + r.uniform(0, 6))
    x = np.interp(n + w - w[0], n, x)
    for c in r.uniform(0, len(x), int(len(x) / SR * .5 * q) + 1): x = x * (1 - .5 * q * np.exp(-((n - c) / (.045 * SR)) ** 2))
    return x / np.abs(x).max()

def fondo(seg=8):                                 # soplido y motor del casete, en bucle sin corte
    n = int(seg * SR); r = np.random.default_rng(3); f = np.fft.rfftfreq(n, 1 / SR); t = np.arange(n) / SR
    s = np.fft.irfft(np.fft.rfft(r.normal(0, 1, n)) * (f > 200) / np.sqrt(1 + (f / 5500) ** 6) / np.maximum(f, 400) ** .25, n); s /= np.abs(s).max()
    return .16 * s * (1 + .12 * np.sin(2 * np.pi * t * 5 / seg)) + .02 * np.sin(2 * np.pi * 100 * t) + .012 * np.sin(2 * np.pi * 50 * t)

def di(v, texto, o):
    k = 2 ** (o.tono / 12)                       # bajar el tono alarga: se compensa pidiendo a Piper que hable más deprisa
    c = SynthesisConfig(speaker_id={'M': 0, 'F': 1}[o.voz], length_scale=o.ritmo * k, noise_scale=o.viveza)
    sr = v.config.sample_rate; trozos = []
    for i, f in enumerate(re.split(r'(?<=[.?!…])\s+', texto) if o.frase > 0 else [texto]):
        y = np.concatenate([t.audio_float_array for t in v.synthesize(f, c)]).astype(float)
        if o.frase > 0:                          # cada frase, recortada y con su silencio detrás
            b = np.where(np.abs(y) > .015 * np.abs(y).max())[0]; y = y[max(0, b[0] - 400):b[-1] + 1200] / np.abs(y).max()
            y[-600:] *= np.linspace(1, 0, 600)
            if i: trozos.append(np.zeros(int(o.frase * k * sr * (1, .75, 1.25)[i % 3])))
        trozos.append(y)
    x = np.concatenate(trozos)
    x = remuestrea(x, int(len(x) * SR / sr / k))
    a = np.where(np.abs(x) > .01 * np.abs(x).max())[0]; x = x[max(0, a[0] - 600):a[-1] + 2500]
    x /= np.abs(x).max()
    if o.radio > 0:
        g = 1 + 4 * o.radio; x = np.tanh(g * banda(x, 280, 3600)) / np.tanh(g); x = banda(x, 280, 3600); x /= np.abs(x).max()
        x += np.random.default_rng(len(x)).normal(0, .012 * o.radio, len(x))
    if o.cinta > 0: x = casete(x, o.cinta)
    n = 200; x[:n] *= np.linspace(0, 1, n); x[-n * 4:] *= np.linspace(1, 0, n * 4); s = np.zeros(int(o.pausa * SR))
    p = [s, x * .85, s]
    if o.boton == 'ini': p = [tecla(.55), np.zeros(int(.8 * SR))] + p
    if o.boton == 'fin': p = p + [np.zeros(int(.7 * SR)), tecla(.6)]
    return np.concatenate(p)

if __name__ == '__main__':
    base = opciones(sys.argv[3:]); v = PiperVoice.load(os.path.join(PIPER, 'voz', 'es_ES-sharvard-medium.onnx')); os.makedirs(sys.argv[2], exist_ok=True)
    for l in open(sys.argv[1], encoding='utf-8'):
        if not l.strip() or l.startswith('#'): continue
        c = l.rstrip('\n').split('\t'); y = di(v, c[1], opciones(shlex.split(c[2]), base) if len(c) > 2 else base)
        with wave.open(os.path.join(sys.argv[2], c[0] + '.wav'), 'wb') as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(y, -1, 1) * 32767).astype('<i2').tobytes())
        print(f'{c[0]}  {len(y)/SR:.2f} s')
