# Golpe, aplausos y ruido de cinta: síntesis propia. Los bucles se hacen con todo circular (filtros, sala, fluctuación): no llevan fundidos.
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from dsp import *
def palmada(r, fc, dur=.011, hueca=.5):               # chasquido de manos: ataque de 1 ms, cuerpo resonante y una segunda llegada mínima
    n = int(.09 * SR); t = np.arange(n) / SR; b = r.normal(0, 1, n); y = np.zeros(n)
    for d, g in ((0, 1), (r.uniform(.0015, .004), .5)): i = int(d * SR); y[i:] += g * b[:n - i] * np.minimum(t[:n - i] / .0008, 1) * np.exp(-t[:n - i] / dur)
    y = H(y, lambda f: (campana(fc, 14, .55)(f) + hueca * campana(fc * .45, 9, .5)(f)) * paso(250, 7000)(f)); return y / np.abs(y).max()
def pon(x, y, i, g): np.add.at(x, (i + np.arange(len(y))) % len(x), g * y)
def cinta_circ(x, g=1.3, hi=5000, fluct=1.0):         # misma cinta, con la fluctuación en ciclos enteros del bucle
    x = x / np.abs(x).max(); x = np.tanh(g * H(x, paso(150, hi, 3), True)) / np.tanh(g); n = len(x); i = np.arange(n); w = 0; s = n / SR
    for f, d in ((.55, .0045), (1.3, .002), (7.5, .0009)): c = max(1, round(f * s)); w = w + fluct * d * n / (2 * np.pi * c) * np.sin(2 * np.pi * c * i / n + c)
    x = np.interp((i + w) % n, np.arange(n + 1), np.append(x, x[0])) if fluct else x; b = campana(1150, 2.5, .7); return H(x, lambda f: paso(150, hi, 3)(f) * b(f), True)
def fija(x, rms, techo=-1.5):
    t = db(techo); u = .6 * t
    for _ in range(8): x = x * db(rms) / x.std(); a = np.abs(x); x = np.where(a > u, np.sign(x) * (u + (t - u) * np.tanh((a - u) / (t - u))), x)
    return x
def aplausos(s=3.0, gente=46):
    r = semilla('aplausos'); n = int(s * SR); x = np.zeros(n)
    for _ in range(gente):                             # cada persona: manos, ritmo, pulso irregular, fuerza y distancia propios
        fc = r.uniform(750, 2300); per = r.uniform(.2, .34); g = np.exp(r.normal(0, .55)); hue = r.uniform(.1, 1); k = round(s / per); base = np.arange(k) * s / k + r.uniform(0, s); lej = r.uniform(0, 1)
        for t in base: pon(x, H(palmada(r, fc * r.uniform(.94, 1.06), r.uniform(.007, .014), hue), lambda f: 1 / np.sqrt(1 + (f / (7000 - 4000 * lej)) ** 2)), int((t + r.normal(0, .017)) % s * SR), g * r.uniform(.6, 1.1) * (1 - .5 * lej))
    return fija(cinta_circ(sala(x, .7, .5, r, circ=True)), -23)
def iguales():                                         # UNA palmada, copiada en intervalos exactos: 6 × 22050 muestras = 3 s. Sin fluctuación, para que sean idénticas de verdad
    r = semilla('iguales'); n = 6 * 22050; x = np.zeros(n); p = palmada(r, 1150, .012, .8)
    for d, g in ((0, 1), (.003, .7), (.0065, .5)): p[int(d * SR):] += g * np.roll(p, 0)[:len(p) - int(d * SR)] * .5
    for k in range(6): pon(x, p, k * 22050 + 400, 1)
    return fija(cinta_circ(sala(x, .9, .5, r, circ=True), fluct=0), -23)
def ruido_cinta(s=6.0):
    r = semilla('ruido'); n = int(s * SR); t = np.arange(n) / SR; so = ruido(n, r, 250, 5000) * (1 + .1 * np.sin(2 * np.pi * 4 * t / s)); sa = ruido(n, r, 60, 380)
    x = so + .8 * sa + .35 * np.sin(2 * np.pi * 100 * t) + .2 * np.sin(2 * np.pi * 50 * t); return x * db(-42) / x.std()
def golpe():
    r = semilla('golpe'); n = int(1.12 * SR); t = np.arange(n) / SR; f = 48 + 75 * np.exp(-t * 28)
    y = 1.6 * np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 13) + 1.5 * r.normal(0, 1, n) * np.exp(-t * 160) + .8 * H(r.normal(0, 1, n), paso(200, 1400)) * np.exp(-t * 38) * 3
    y = np.clip(H(np.tanh(3.2 * y + .25) - np.tanh(.25), paso(70, 6500)), -.8, .8)                                                   # el micro se pasa de vueltas
    e = np.clip((t - .07) / .05, 0, 1); ac = e * np.exp(-np.maximum(t - .12, 0) * 5.2); g = 2 * np.pi * np.cumsum(1240 + 25 * np.sin(2 * np.pi * 5 * t)) / SR
    y += .17 * ac * (np.sin(g) + .3 * np.sin(2 * g)) + .17 * ac * np.tanh(2 * np.sin(2 * np.pi * 100 * t) + np.sin(2 * np.pi * 50 * t))
    y = H(y, paso(60, 5500, 3)); k = int(.12 * SR); y[-k:] *= np.cos(np.linspace(0, np.pi / 2, k)) ** 2; y[:40] *= np.linspace(0, 1, 40); return y / np.abs(y).max() * db(-1.2)
