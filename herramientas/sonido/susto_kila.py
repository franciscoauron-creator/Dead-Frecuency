# Susto de Kila (31-12): el grito que dio fran, como si lo diera un juguete roto (agudo, infantil, con la cinta patinando).
# python susto_kila.py <grito.mp3> <salida.wav>      (necesita ffmpeg y numpy)
import subprocess as s, sys, numpy as np
from fuerte import fuerte
R = 44100
def lee(f):
    return np.frombuffer(s.run(['ffmpeg', '-v', 'error', '-i', f, '-ar', '44100', '-ac', '1', '-f', 'f32le', '-'], capture_output=True, check=True).stdout, '<f4').astype(float)
def banda(x, lo, hi):
    F = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / R)
    return np.fft.irfft(F / (1 + (lo / np.maximum(f, 1)) ** 6) ** .5 / (1 + (f / hi) ** 6) ** .5, len(x))
def rms(x): return np.sqrt(np.mean(x ** 2))
m = lee(sys.argv[1]); a = int(np.argmax(abs(m) > .2)); m = m[a:int(3.15 * R)]            # desde el grito ya abierto
N = int(3.0 * R); t = np.arange(N) / R
def voz(tono, prof, hz, fase):
    """El grito a otro tono, con la velocidad bailando como una cinta que patina."""
    v = tono * (1 + prof * np.sin(2 * np.pi * hz * t + fase)); p = np.cumsum(v) - v[0]
    return np.interp(p, np.arange(len(m)), m, right=0)
v = voz(1.18, .035, 7.3, 0) + .55 * voz(1.27, .05, 5.1, 1.7)                              # dos voces agudas que no afinan entre sí
v += .3 * voz(.62, .03, 6, .6)                                                             # algo grave detrás que no es de niña
fin = int(1.75 * R); v /= rms(v[:fin])
y = np.tanh(2.2 * banda(v, 450, 4500) + .25) - np.tanh(.25)                               # altavocito de muñeco
y = .6 * y + .4 * y * np.sin(2 * np.pi * 71 * t)                                          # timbre metálico, de juguete
g = np.ones(N)
for i in range(7): g[int((.88 + i * .075) * R):int((.88 + i * .075 + .028) * R)] = .15    # se engancha a mitad, a golpes regulares
k = np.hanning(177); y *= np.convolve(g, k / k.sum(), 'same')
y = banda(y, 250, 4300); y /= rms(y[:fin])
y *= np.interp(t, [0, 1.25, 1.75, 2.0], [1, .85, .35, 0])
golpe = np.sin(2 * np.pi * (70 * t + 4 * (1 - np.exp(-t * 18)))) * np.exp(-t * 7)
caja = np.zeros(N)                                                                          # la caja de música, desafinada y parándose
for c, f in ((1.45, 1318), (1.62, 1109), (1.84, 1244), (2.12, 932), (2.48, 880)):
    i = int(c * R); u = t[:N - i]; caja[i:] += (np.sin(2 * np.pi * f * u) + .4 * np.sin(2 * np.pi * f * 2.76 * u)) * np.exp(-u * 7)
ronco = np.tanh(3 * banda(voz(.31, .03, 6, .6), 180, 900) / .1); ronco /= rms(ronco[:fin]); ronco *= np.interp(t, [0, 1.25, 1.75, 2.0], [1, .85, .35, 0])   # cuerpo por debajo
z = .85 * y + .45 * ronco + 1.4 * golpe + .35 * caja
z[:44] *= np.linspace(0, 1, 44); z[-6615:] *= np.linspace(1, 0, 6615) ** 2
z = fuerte(z)
s.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', '44100', '-ac', '1', '-i', '-', '-c:a', 'pcm_s16le', sys.argv[2]], input=z.astype('<f4').tobytes(), check=True)
