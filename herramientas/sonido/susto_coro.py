# Susto del Coro (31-12): la multitud gritando que dio fran, en tres capas (son tres), afinada a la fuerza en un acorde que chirría.
# python susto_coro.py <multitud.mp3> <salida.wav>      (necesita ffmpeg y numpy)
import subprocess as s, sys, numpy as np
from fuerte import fuerte
R = 44100; rng = np.random.default_rng(25)
def lee(f):
    return np.frombuffer(s.run(['ffmpeg', '-v', 'error', '-i', f, '-ar', '44100', '-ac', '1', '-f', 'f32le', '-'], capture_output=True, check=True).stdout, '<f4').astype(float)
def banda(x, lo, hi):
    F = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / R)
    return np.fft.irfft(F / (1 + (lo / np.maximum(f, 1)) ** 6) ** .5 / (1 + (f / hi) ** 6) ** .5, len(x))
def rms(x): return np.sqrt(np.mean(x ** 2))
m = lee(sys.argv[1]); N = int(3.0 * R); t = np.arange(N) / R; fin = int(1.7 * R)
def capa(seg, tono):
    p = np.arange(N) * tono + seg * R; y = np.interp(p, np.arange(len(m)), m); return y / rms(y[:fin])
def acorde(x, notas):
    """Deja pasar sobre todo los armónicos de esas notas: la gente que grita pasa a cantar el acorde."""
    F = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / R); g = np.full(len(f), .12)
    for n in notas:
        for k in range(1, 28): g += np.exp(-((f - n * k) / (4 + .9 * k)) ** 2)
    y = np.fft.irfft(F * g, len(x)); return y / rms(y[:fin])
a, b, c = capa(29.7, .68), capa(14.5, .86), capa(20.7, 1.06)                               # tres trozos distintos, del más grave al más agudo
gente = a + b + .8 * c; gente /= rms(gente[:fin])
canto = acorde(a, [98]) + acorde(b, [103.8]) + acorde(c, [146.8, 207.7]); canto /= rms(canto[:fin])
y = .75 * gente + .95 * canto
y = np.tanh(1.7 * banda(y, 110, 4600) + .2) - np.tanh(.2)
y *= 1 + .3 * np.sin(2 * np.pi * 11 * t)                                                    # todos tiemblan a la vez
y /= rms(y[:fin]); y *= np.interp(t, [0, 1.25, 1.7, 1.8], [1, .9, .75, 0])                  # y se callan todos de golpe
ir = rng.standard_normal(int(1.3 * R)) * np.exp(-np.arange(int(1.3 * R)) / R * 4.2); ir = banda(ir, 120, 2200); ir /= np.sqrt((ir ** 2).sum())
n = 2 ** 18; eco = np.fft.irfft(np.fft.rfft(y, n) * np.fft.rfft(ir, n), n)[:N]              # queda la nave de la iglesia
golpe = np.sin(2 * np.pi * (41 * t + 4 * (1 - np.exp(-t * 12)))) * np.exp(-t * 4)
z = y + .3 * eco + 1.3 * golpe
z = fuerte(z)
s.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', '44100', '-ac', '1', '-i', '-', '-c:a', 'pcm_s16le', sys.argv[2]], input=z.astype('<f4').tobytes(), check=True)
