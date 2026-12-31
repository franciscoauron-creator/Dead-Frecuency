# Susto del Locutor (31-12): el grito que dio fran, como si saliera por un altavoz reventado.
# python susto_locutor.py <grito.mp3> <salida.wav>      (necesita ffmpeg y numpy)
import subprocess as s, sys, numpy as np
R = 44100; rng = np.random.default_rng(23)
def lee(f):
    return np.frombuffer(s.run(['ffmpeg', '-v', 'error', '-i', f, '-ar', '44100', '-ac', '1', '-f', 'f32le', '-'], capture_output=True, check=True).stdout, '<f4').astype(float)
def banda(x, lo, hi):
    F = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / R)
    return np.fft.irfft(F / (1 + (lo / np.maximum(f, 1)) ** 6) ** .5 / (1 + (f / hi) ** 6) ** .5, len(x))
def rms(x): return np.sqrt(np.mean(x ** 2))
m = lee(sys.argv[1])
a = int(5.2 * R); a += int(np.argmax(abs(m[a:]) > .25)); v = m[a:a + int(2.0 * R)]     # segundo grito, ya en pleno grito
v = np.interp(np.arange(0, len(v) - 1, .9), np.arange(len(v)), v)                       # algo más grave
N = int(3.0 * R); x = np.zeros(N); x[:len(v)] = v / rms(v); n = len(v); t = np.arange(N) / R
y = np.tanh(2.6 * banda(x, 280, 3800) + .35) - np.tanh(.35)                             # altavoz pequeño, saturado
p = 4; h = np.repeat(y[::p], p)[:N]; h = np.round(h * 14) / 14                           # rasgado digital
y = .65 * y + .35 * h
y *= 1 + .35 * np.sign(np.sin(2 * np.pi * 47 * t + 3 * np.sin(2 * np.pi * 3 * t)))      # membrana rota que traquetea
g = np.ones(N)
for c, d in ((.62, .035), (.98, .05), (1.09, .03), (1.45, .07), (1.62, .04), (1.83, .06)): g[int(c * R):int((c + d) * R)] = .06   # cortes del cable
k = np.hanning(133); y *= np.convolve(g, k / k.sum(), 'same')
y = banda(y, 160, 4200); y /= rms(y[:n])
cuerpo = banda(x, 90, 500); cuerpo /= rms(cuerpo[:n])                                     # el grito de verdad por debajo
golpe = np.sin(2 * np.pi * (48 * t + 5 * (1 - np.exp(-t * 14)))) * np.exp(-t * 5)         # empujón grave al abalanzarse
est = banda(rng.standard_normal(N), 500, 3500); est *= np.clip(np.convolve(rng.random(N) > .9985, np.exp(-np.arange(900) / 180), 'full')[:N], .12, 1)
est /= rms(est); e = np.where(t < n / R, .12, .5 * np.exp(-(t - n / R) * 5))              # al acabar queda el altavoz chisporroteando
apaga = np.interp(t, [0, 1.25, 2.1], [1, .85, .25])                                       # en pantalla dura 1,2 s: luego se va muriendo
z = (.8 * y + .35 * cuerpo) * apaga + 2.2 * golpe + est * e
z[:44] *= np.linspace(0, 1, 44); z[-8820:] *= np.linspace(1, 0, 8820) ** 2
z = np.tanh(z * .55); z *= .62 / abs(z).max()                                            # con margen: fuerte sin hacer daño
s.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', '44100', '-ac', '1', '-i', '-', '-c:a', 'pcm_s16le', sys.argv[2]], input=z.astype('<f4').tobytes(), check=True)
