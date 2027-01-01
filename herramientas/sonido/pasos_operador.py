# Pasos del Operador, lejanos (31-12, fran: «quiero que suene a lejano»): pisadas de su archivo oídas desde el fondo de un pasillo.
# python pasos_operador.py <creepy-distant-footsteps.mp3> <carpeta Audio/operador>      (necesita ffmpeg y numpy)
import subprocess as s, sys, numpy as np
r = 44100; rg = np.random.default_rng(34)
x = np.frombuffer(s.run(['ffmpeg', '-v', 'error', '-i', sys.argv[1], '-ar', '44100', '-ac', '1', '-f', 'f32le', '-'], capture_output=True, check=True).stdout, '<f4').astype(float)
def bp(x, lo, hi, n=4):
    F = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / r); return np.fft.irfft(F / (1 + (lo / np.maximum(f, 1)) ** n) ** .5 / (1 + (f / hi) ** n) ** .5, len(x))
L = 2 ** 17; t = np.arange(int(1.7 * r)) / r
ir = bp(rg.standard_normal(len(t)) * np.exp(-t * 3.6), 140, 1100); ir[:int(.018 * r)] = 0      # cola de pasillo largo...
for d, g in ((.021, .9), (.043, .7), (.067, .55), (.098, .4), (.151, .3)): ir[int(d * r)] += g * abs(ir).max() * 5   # ...y sus rebotes
ir /= np.sqrt((ir ** 2).sum())
for k, (c, d) in enumerate([(15.28, .55), (9.22, .45), (5.66, .55), (2.49, .55), (3.40, .55), (1.82, .5)]):
    w = x[int((c - .08) * r):int((c + .06) * r)]; e = np.convolve(abs(w), np.ones(88) / 88, 'same'); a = int((c - .08) * r) + int((e > e.max() * .12).argmax()) - int(.012 * r)
    y = x[a:a + int(d * r)].copy(); y /= abs(y).max(); h = bp(np.tanh(6 * y), 350, 2000); y += .45 * h / abs(h).max()
    y[:200] *= np.linspace(0, 1, 200); q = int(.2 * r); y[-q:] *= np.linspace(1, 0, q)
    y = bp(y, 90, 750); y = np.r_[y, np.zeros(int(1.5 * r))]; m = np.fft.irfft(np.fft.rfft(y, L) * np.fft.rfft(ir, L), L)[:len(y)]
    z = .35 * y / y.std() + .85 * m / m.std(); z[-int(.6 * r):] *= np.linspace(1, 0, int(.6 * r)) ** 2; z *= .5 / abs(z).max()
    s.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', '44100', '-ac', '1', '-i', '-', '-c:a', 'pcm_s16le', f'{sys.argv[2]}/paso_d_{k}.wav'], input=z.astype('<f4').tobytes(), check=True)
    n = int(.4 * r); print(k, len(z) / r, 'rms 0,4 s', round(20 * np.log10(z[:n].std()), 1), 'cola a 1 s', round(20 * np.log10(z[r:r + 4410].std()), 1))
