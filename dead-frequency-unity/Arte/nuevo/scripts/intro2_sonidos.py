# Sonidos nuevos de la intro larga, hechos con cálculo en este PC (sin servicios de fuera): calle, bar, ficha de dominó y carta en el buzón.
# python -I intro2_sonidos.py <carpeta con voces .wav para el murmullo> <carpeta de salida>
import sys, os, wave, numpy as np
SR = 44100; r = np.random.default_rng(12); VO, OUT = sys.argv[1:3]
def lee(p):
    w = wave.open(p); x = np.frombuffer(w.readframes(w.getnframes()), '<i2') / 32768; k = SR / w.getframerate(); return np.interp(np.arange(int(len(x) * k)) / k, np.arange(len(x)), x)
def banda(x, lo, hi, o=4):
    S = np.fft.rfft(x); f = np.maximum(np.fft.rfftfreq(len(x), 1 / SR), 1); return np.fft.irfft(S / np.sqrt(1 + (lo / f) ** (2 * o)) / np.sqrt(1 + (f / hi) ** (2 * o)), len(x))
def suave(n, puntos, a, b): return np.interp(np.linspace(0, puntos, n), np.arange(puntos + 1), np.append(q := r.uniform(a, b, puntos), q[0]))      # vuelve al principio: el bucle no salta
def guarda(n, x, pico): x = x / np.abs(x).max() * pico; w = wave.open(os.path.join(OUT, n + '.wav'), 'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype('<i2').tobytes()); print(n, round(len(x) / SR, 2), 's  medio', round(float(np.sqrt((x ** 2).mean())), 3))
def bucle(x, c): n = len(x) - c; y = x[:n].copy(); f = np.linspace(0, 1, c); y[:c] = y[:c] * np.sqrt(f) + x[n:] * np.sqrt(1 - f); return y
def golpe(f, d, n): t = np.arange(n) / SR; return sum(a * np.sin(2 * np.pi * q * t + p) * np.exp(-t * k) for q, a, k, p in zip(f, (1, .7, .5, .35), d, (0, 1, 2, .5)))
N = SR * 12
# calle: viento bajo que sube y baja, y un silbido leve en los cables
v = banda(r.normal(0, 1, N), 90, 420, 2) * suave(N, 7, .5, 1.) + .10 * banda(r.normal(0, 1, N), 620, 760, 3) * suave(N, 9, .0, 1.); guarda('intro_calle', bucle(v, SR), .5)
# bar: muchas voces lejanas mezcladas (no se entiende ninguna), tazas y el zumbido de la nevera
m = np.zeros(N); fs = [lee(os.path.join(VO, f)) for f in sorted(os.listdir(VO)) if f.endswith('.wav')]
for i in range(26): x = fs[r.integers(len(fs))][::-1]; k = r.uniform(.80, 1.12); x = np.interp(np.arange(int(len(x) / k)) * k, np.arange(len(x)), x); a = r.integers(0, N); np.add.at(m, (a + np.arange(len(x))) % N, x * r.uniform(.3, 1))
m = banda(m, 180, 780, 3); m /= np.abs(m).max(); e = np.zeros(N)
for a in r.uniform(.5, 11, 6): g = golpe((2300 * r.uniform(.85, 1.2), 3900, 5200, 6900), (38, 50, 70, 90), 9000); i = int(a * SR); q = min(len(g), N - i); e[i:i + q] += g[:q] * r.uniform(.02, .05)
t = np.arange(N) / SR; guarda('intro_bar', bucle(m * .6 + e + .035 * np.sin(2 * np.pi * 100 * t) + .02 * banda(r.normal(0, 1, N), 100, 900, 2), SR), .5)
# ficha sobre mármol: golpe seco y un rebote pequeño
n = int(.35 * SR); g = golpe((1450, 2780, 4300, 6100), (95, 120, 160, 200), n) + .5 * golpe((310, 520, 760, 990), (70, 80, 90, 100), n) + .5 * banda(r.normal(0, 1, n), 1500, 7000, 2) * np.exp(-np.arange(n) / SR * 260); y = g.copy(); d = int(.055 * SR); y[d:] += .28 * g[:-d]; guarda('intro_ficha', y, .8)
# carta: roce del papel por la ranura, caída y la tapa de chapa
n = int(1.1 * SR); t = np.arange(n) / SR; y = banda(r.normal(0, 1, n), 1800, 7500, 2) * np.interp(t, (0, .08, .3, .36, 1.1), (0, .5, .8, 0, 0)) * .30; i = int(.52 * SR); q = banda(r.normal(0, 1, n), 160, 900, 2) * np.exp(-t * 42); y[i:] += .9 * q[:n - i]; i = int(.68 * SR); y[i:] += .35 * golpe((410, 890, 1530, 2470), (16, 22, 30, 45), n)[:n - i]; guarda('intro_carta', y, .8)
