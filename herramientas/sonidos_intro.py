# Sonidos de la intro nueva, hechos por síntesis (sin servicios de fuera). python -I sonidos_intro.py  ->  Resources/Story/Sfx/intro_*.wav
import numpy as np, wave
SR = 44100; R = np.random.default_rng(5); D = r'D:\Juego de cloud\dead-frequency-unity\Assets\Resources\Story\Sfx' + '\\'
T = lambda s: np.arange(int(s * SR)) / SR
def banda(x, a, b, circ=True):
    n = len(x) if circ else len(x) * 2; X = np.fft.rfft(x, n); f = np.fft.rfftfreq(n, 1 / SR); X *= 1 / (1 + (a / np.maximum(f, 1)) ** 4) * 1 / (1 + (f / b) ** 4); return np.fft.irfft(X, n)[:len(x)]
def ruido(s, a, b): y = banda(R.standard_normal(int(s * SR)), a, b); return y / np.abs(y).max()
def modos(s, fs, ds, gs): t = T(s); return sum(g * np.sin(2 * np.pi * f * t + R.uniform(0, 6)) * np.exp(-t / d) for f, d, g in zip(fs, ds, gs))
def pon(y, x, en, g=1.): i = int(en * SR); n = min(len(x), len(y) - i); y[i:i + n] += g * x[:n]
def eco(y, g=.18, s=.35): n = int(s * SR); ir = R.standard_normal(n) * np.exp(-np.arange(n) / SR / (s / 5)); ir = banda(ir, 200, 5000); ir /= np.sqrt((ir ** 2).sum()); m = len(y) + n; return y + g * np.fft.irfft(np.fft.rfft(y, m) * np.fft.rfft(ir, m), m)[:len(y)]
def golpe(s, a, b, d): t = T(s); return ruido(s, a, b) * np.exp(-t / d)
def guarda(n, y, pico=.8, fin=.03):
    if n in ('plato', 'boli', 'timbre', 'descolgar', 'linea', 'buzon', 'llavero', 'cocina', 'portazo', 'llave'): return   # 31-12: ahora son grabaciones que dio fran (Obsidian «Cambio de sonidos»)
    if fin: k = int(fin * SR); y[-k:] *= np.linspace(1, 0, k); y[:60] *= np.linspace(0, 1, 60)
    y = y / np.abs(y).max() * pico; w = wave.open(D + 'intro_' + n + '.wav', 'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((y * 32767).astype('<i2').tobytes()); w.close(); print(n, round(len(y) / SR, 2), 's')
y = np.zeros(int(1.1 * SR)); loza = lambda g=1: modos(.7, [1730, 2890, 4210, 5630, 7400], [.09, .06, .045, .03, .02], [1, .7, .5, .35, .2]) * g; pon(y, golpe(.1, 120, 900, .015), 0, .9); pon(y, loza(), .003, .5); pon(y, loza(), .075, .22); pon(y, golpe(.05, 120, 900, .01), .075, .3); guarda('plato', eco(y))
y = np.zeros(int(7.6 * SR)); t = 0.                                         # bolígrafo: trazos cortos por palabras
while t < 7.2:
    for _ in range(R.integers(4, 9)):
        d = R.uniform(.06, .13); n = int(d * SR); y_ = ruido(d, 1500, 6500) * np.sin(np.pi * np.arange(n) / n) ** 1.5; pon(y, y_, min(t, 7.4), R.uniform(.4, 1)); pon(y, golpe(.02, 200, 1200, .004), min(t, 7.4), .3); t += d + R.uniform(.0, .03)
    t += R.uniform(.12, .3)
guarda('boli', eco(y, .1), .6)
s = 1.55; t = T(s); on = np.clip(np.minimum(t / .01, 1), 0, 1) * np.where(t < 1.0, 1, np.exp(-(t - 1) / .11)); mart = np.maximum(0, np.sin(2 * np.pi * 21 * t)) ** 6; camp = sum(g * np.sin(2 * np.pi * f * t + p) for f, g, p in ((1510, 1, 0), (1790, .85, 1), (3120, .4, 2), (4470, .25, 3), (5210, .15, 4)))
guarda('timbre', eco(camp * on * (.55 + .45 * np.convolve(mart, np.exp(-np.arange(2000) / 500.), 'full')[:len(t)] / 500) + .1 * ruido(s, 2000, 7000) * mart * on, .22), .7)
y = np.zeros(int(.9 * SR)); pon(y, golpe(.08, 300, 3500, .012), .02, 1); pon(y, modos(.2, [420, 960, 1850], [.03, .02, .015], [1, .6, .4]), .02, .5); pon(y, golpe(.06, 500, 4500, .008), .14, .7); pon(y, ruido(.3, 900, 5000) * np.hanning(int(.3 * SR)), .22, .12); guarda('descolgar', eco(y))
y = np.zeros(int(1.6 * SR)); pon(y, golpe(.06, 700, 5000, .008), .0, .7); t = T(.9); ch = np.sin(2 * np.pi * np.cumsum(620 + 240 * np.sin(2 * np.pi * .9 * t) + 25 * banda(R.standard_normal(len(t)), 5, 60) / .05) / SR); pon(y, np.sign(ch) * np.hanning(len(t)) * .10 + ruido(.9, 800, 4000) * np.hanning(len(t)) * .06, .15); pon(y, modos(.5, [310, 745, 1290, 2110], [.12, .08, .05, .03], [1, .7, .5, .3]), 1.02, .45); guarda('buzon', eco(y, .4, .9), .6)
y = np.zeros(int(1.2 * SR))
for q in (0, .06, .15, .21, .34, .5): pon(y, modos(.5, np.array([3350, 4920, 6480, 8900]) * R.uniform(.94, 1.06), [.09, .07, .05, .03], [1, .8, .5, .3]), q, R.uniform(.3, 1) * (1 - q)); pon(y, golpe(.03, 1500, 8000, .004), q, .4)
guarda('llavero', eco(y, .3, .7), .55)
y = np.zeros(int(1.7 * SR)); [pon(y, golpe(.03, 1200, 7000, .004), q, g) for q, g in ((0, .5), (.05, .4), (.10, .5), (.16, .4), (.24, .8))]; pon(y, ruido(.45, 700, 3500) * np.hanning(int(.45 * SR)), .5, .14); pon(y, golpe(.12, 90, 1500, .025), .95, 1.); pon(y, modos(.4, [190, 520, 1140, 2300], [.07, .05, .04, .02], [1, .8, .5, .3]), .95, .7); pon(y, golpe(.08, 200, 3000, .012), 1.12, .7); guarda('llave', eco(y, .25, .6))
y = np.zeros(int(1.4 * SR)); pon(y, golpe(.4, 40, 500, .05), 0, 1); pon(y, modos(.4, [84, 137, 246], [.09, .07, .05], [1, .7, .4]), 0, .9); pon(y, golpe(.05, 900, 5000, .007), .03, .4); guarda('portazo', eco(y, .4, 1.1))
s = 8.; t = T(s); c = ruido(s, 40, 260) * .10 + sum(g * np.sin(2 * np.pi * f * t) for f, g in ((50, .05), (100, .06), (150, .025), (200, .018)))        # nevera y reloj de pared (bucle de 8 s)
for k in range(8): pon(c, golpe(.04, 1400, 6000, .004), k + .02, .34 if k % 2 else .26); pon(c, modos(.08, [2300, 3900], [.01, .008], [1, .5]), k + .02, .12)
guarda('cocina', c, .5, 0)
# el ruido de detrás de la voz: línea telefónica (300-3400 Hz), zumbido grave de generador y una portadora que entra y sale (bucle de 8 s)
g = sum(a * np.sin(2 * np.pi * f * t + p) for f, a, p in ((50, .5, 0), (100, 1, 1), (150, .8, 2), (300, .7, .5), (450, .45, 3), (600, .3, 1), (750, .2, 2))) * (1 + .25 * np.sin(2 * np.pi * 6.25 * t)); por = np.sin(2 * np.pi * 1030 * t) * np.clip(np.sin(2 * np.pi * t / 8), 0, 1) ** 3 * .22
guarda('linea', banda(np.tanh(g * .5) + por, 260, 3400) + ruido(s, 300, 3400) * .22, .6, 0)
