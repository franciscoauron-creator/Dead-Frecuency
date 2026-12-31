# Sonidos de Dead Frequency (29-12-2026). Dos cosas:
#  1) síntesis propia, sin material de terceros: ambientes, estática, zumbido, glitches y todo El Oyente / sótano;
#  2) arreglos de los que ya había: juntas de bucle que chasqueaban, finales cortados en seco, volúmenes descompensados.
# Uso: python hacer_sonidos.py <carpeta con los originales (Assets/Resources)> <carpeta de salida>
import os, sys, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import sf
SR = 44100; src, out = sys.argv[1], sys.argv[2]
R = np.random.default_rng(1983)
db = lambda v: 10 ** (v / 20)
T = lambda s: np.arange(int(s * SR)) / SR
def norm(x, pico=-1.5): return x / (np.abs(x).max() + 1e-9) * db(pico)
def nivel(x, rms=-22, pico=-1.5):
    x = x * db(rms) / (np.sqrt((x ** 2).mean()) + 1e-9); p = np.abs(x).max(); return x if p <= db(pico) else np.tanh(x / db(pico)) * db(pico)
def guarda(n, x):
    f = os.path.join(out, n + '.wav'); os.makedirs(os.path.dirname(f), exist_ok=True); sf.escribir(f, x, SR)
def lee(n):
    a, sr = sf.leer(os.path.join(src, n)); m = a.mean(1).astype(float)
    return m if sr == SR else remuestra(m, sr)
def remuestra(x, sr):
    n = int(round(len(x) * SR / sr)); X = np.fft.rfft(x); Y = np.zeros(n // 2 + 1, complex); k = min(len(X), len(Y)); Y[:k] = X[:k]
    return np.fft.irfft(Y, n) * n / len(x)
def filtro(x, lo=0, hi=SR / 2, orden=2):       # periódico: un bucle filtrado sigue siendo bucle
    f = np.fft.rfftfreq(len(x), 1 / SR) + 1e-6; H = 1 / np.sqrt(1 + (f / hi) ** (2 * orden))
    if lo: H = H / np.sqrt(1 + (lo / f) ** (2 * orden))
    return np.fft.irfft(np.fft.rfft(x) * H, len(x))
def ruido(n, b=0.0, lo=20, hi=SR / 2):         # ruido 1/f^b, periódico
    f = np.fft.rfftfreq(n, 1 / SR) + 1e-6
    X = (R.standard_normal(len(f)) + 1j * R.standard_normal(len(f))) * f ** (-b / 2) * ((f > lo) & (f < hi))
    x = np.fft.irfft(X, n); return x / x.std()
def lento(n, por_seg, b=1.0):                  # envolvente lenta y periódica, de 0 a 1
    x = ruido(n, b, 1.0 / (n / SR) * 0.9, por_seg); return (x - x.min()) / (x.max() - x.min())
def pon(x, y, t, g=1.0):                       # suma y en el instante t, dando la vuelta al bucle
    i = (int(t * SR) + np.arange(len(y))) % len(x); np.add.at(x, i, y * g)
def fin(x, ini=0.002, f=0.05):
    a, b = int(ini * SR), int(f * SR); x = x.copy(); x[:a] *= np.linspace(0, 1, a); x[-b:] *= np.cos(np.linspace(0, np.pi / 2, b)) ** 2; return x
def cola(x, s=0.5, mezcla=0.25, hi=3500, lo=120):   # sala: ruido que decae, convolución
    n = int(s * SR); ir = ruido(n, 0.3, lo, hi) * np.exp(-6.9 * np.arange(n) / n); ir[:int(.004 * SR)] *= 0.2; ir /= np.sqrt((ir ** 2).sum())
    L = len(x) + n; w = np.fft.irfft(np.fft.rfft(x, L) * np.fft.rfft(ir, L), L); y = np.zeros(L); y[:len(x)] = x; return y + w * mezcla
def modos(t, fs, dec, am): return sum(a * np.sin(2 * np.pi * f * t + R.uniform(0, 6.28)) * np.exp(-t * d) for f, d, a in zip(fs, dec, am))
def golpe(t, f0=70, f1=42, d=14): return np.sin(2 * np.pi * (f1 * t + (f0 - f1) * (1 - np.exp(-t * 30)) / 30)) * np.exp(-t * d)
def crujido(s, dens, lo=900, hi=6000):         # madera, hueso o metal que cede: golpecitos agrupados
    n = int(s * SR); x = np.zeros(n); t = 0.0
    while t < s:
        k = int(R.uniform(.002, .009) * SR); i = int(t * SR); y = R.standard_normal(k) * np.exp(-np.linspace(0, 7, k)) * R.uniform(.25, 1)
        x[i:i + k] += y[:max(0, min(k, n - i))]; t += R.exponential(1 / dens) + .001
    return filtro(np.pad(x, 2000), lo, hi)[2000:-2000]
def bucle(x, s):                               # funde el final con el principio: sin chasquido ni bajón
    k = int(s * SR); a = np.linspace(0, np.pi / 2, k); y = x[:-k].copy(); y[:k] = x[:k] * np.sin(a) + x[-k:] * np.cos(a); return y

# ---------------------------------------------------------------- 1 · ambientes y radio
def estatica(s=12):
    n = int(s * SR); x = ruido(n, 0.7, 120, 7500) * (.65 + .5 * lento(n, 3)) * .5
    x += filtro(ruido(n, 0, 300, 9000), 700, 2600) * .25 * lento(n, 8, .5)
    for _ in range(int(s * 9)):                # chispazos de la onda media
        k = int(R.uniform(.001, .012) * SR); pon(x, R.standard_normal(k) * np.exp(-np.linspace(0, 6, k)), R.uniform(0, s), R.uniform(.5, 2.4))
    f = 900 + 500 * (lento(n, .5) - .5); x += np.sin(2 * np.pi * np.cumsum(f) / SR) * lento(n, .8) ** 4 * .10   # silbido de batido
    return x
# guarda('Audio/loop/static', nivel(estatica(), -21))   # 31-12: la hace estatica_radio.py; esto la pisaría

def ambiente(s=48):
    n = int(s * SR); t = np.arange(n) / SR
    x = ruido(n, 2, 28, 180) * .30 * (.6 + .6 * lento(n, .25))
    x += ruido(n, 1.1, 150, 1800) * .42 * (.5 + .8 * lento(n, .2))          # aire en los conductos
    x += sum(np.sin(2 * np.pi * h * 50 * t + h) * a for h, a in ((1, .16), (2, .22), (4, .07), (6, .04))) * (.7 + .3 * lento(n, .4))
    for k in range(7):                          # el edificio se asienta, lejos
        d = cola(crujido(R.uniform(.25, .9), 38, 250, 1500) * .5 + 0, 1.8, 1.6, 1200, 90); pon(x, d, (k + R.uniform(.1, .8)) * s / 7, R.uniform(.5, 1.2))
    for k in range(3):
        u = T(3.5); pon(x, cola(modos(u, [93, 187, 311, 452], [1.4, 1.9, 2.6, 3.4], [.5, .4, .25, .15]) * np.minimum(1, u * 5), 2, .8, 900), (k + R.uniform(.2, .7)) * s / 3, .45)
    return x
guarda('Story/Sfx/fondo_electrico', nivel(ambiente(), -20))   # 31-12: loop/ambience es ahora lluvia (lluvia_oficina.py)

n = SR * 4; t = np.arange(n) / SR              # fluorescente: armónicos de 100 Hz (número entero de ciclos) y chisporroteo
z = sum(np.sin(2 * np.pi * 100 * h * t + h * h) * a for h, a in ((1, .5), (2, .32), (3, .26), (5, .14), (7, .1), (9, .07), (13, .05), (19, .03)))
z = np.tanh(z * 1.4) * (.9 + .1 * lento(n, 9)) + ruido(n, .2, 2500, 8000) * .035 * (np.sin(2 * np.pi * 100 * t) > .4)
# guarda('Audio/loop/buzz', nivel(z, -16))   # 31-12: lo hace zumbido_luz.py; esto lo pisaría

for i in range(4):                             # glitch: eran chasquidos de 10-30 ms, casi inaudibles
    s = R.uniform(.12, .26); u = T(s); q = np.floor(u * R.uniform(60, 130)); g = R.standard_normal(200)[q.astype(int) % 200]
    x = np.sign(np.sin(2 * np.pi * (300 + 900 * np.abs(g)) * u)) * (np.abs(g) > .5) * .35 + ruido(len(u), .2, 400, 9000) * .3 * (g > 0)
    # 31-12: ahora son recortes de un archivo que dio fran: guarda(f'Audio/sfx/glitch_{i}', norm(fin(filtro(np.round(x * 10) / 10, 150, 8000), .001, .02), -3.5))

# ---------------------------------------------------------------- 2 · arreglos de los que ya había
guarda('Audio/loop/coro_gregoriano', nivel(bucle(lee('Audio/loop/coro_gregoriano.wav'), .6), -14))
# 31-12: musicbox es ahora «Scary Music Box (Untuned)» de Pixabay; no regenerarlo
# guarda('Audio/loop/musicbox', norm(fin(lee('Audio/loop/musicbox.wav'), .004, .03), -2))
guarda('Audio/intro/street_rain', norm(bucle(lee('Audio/intro/street_rain.mp3'), 1.2), -4))
# 31-12: feedback.wav es ahora «Microphone feedback» de Pixabay (ver Obsidian «Cambio de sonidos»); no regenerarlo
# guarda('Audio/sfx/feedback', nivel(fin(lee('Audio/sfx/feedback.mp3'), .01, .15), -13))
# 31-12: ahora sale de susto_kila.py
# guarda('Audio/sfx/stinger_mascota', norm(fin(lee('Audio/sfx/stinger_mascota.wav'), .001, .5), -1))
for i in range(0):   # 31-12: los pasos los hace pasos_mikel.py; antes eran 9
    b = fin(lee(f'Audio/sfx/pasos/tile_{i}.ogg'), .001, .045)          # venían cortados y recortados por arriba
    b = np.pad(b, (0, int(.12 * SR))); guarda(f'Audio/sfx/pasos/tile_{i}', norm(fin(cola(b, .35, .22, 4500, 200), .001, .1), -2))
    m = lee(f'Audio/sfx/pasos/wood_{i}.ogg'); m = np.pad(fin(m, .001, .08), (0, int(.1 * SR)))
    alto = filtro(m, 220, 6000); alto = alto / (np.abs(alto).max() + 1e-9)  # casi todo era un grave de 50 Hz que un portátil no da
    m = filtro(m, 55, 9000); m = m / np.abs(m).max() * .55 + alto * .6 + np.pad(crujido(.12, 45, 500, 2600), (0, len(m)))[:len(m)] * .10
    m = fin(m, .001, .12)                       # el filtro da la vuelta al final: sin esto quedaba un chasquido a los 0,4 s
    guarda(f'Audio/sfx/pasos/wood_{i}', norm(fin(cola(m, .3, .18, 2800, 120), .001, .1), -2))

# ---------------------------------------------------------------- 3 · El Oyente y el sótano
def hueso(s=.05): return crujido(s, 160, 1200, 5200)
def mete(n, *ps):
    x = np.zeros(int(n * SR))
    for y, t0, g in ps:
        i = int(t0 * SR); k = min(len(y), len(x) - i); x[i:i + k] += y[:k] * g
    return x
S = 'Audio/sotano/'
for i in range(5):                             # pisada: carne y hueso sobre cemento mojado
    u = T(.32); a = golpe(u, R.uniform(80, 100), R.uniform(46, 56), 15); w = ruido(len(u), .8, 180, 1700) * np.exp(-u * 26) * .30
    x = mete(.45, (a, 0, .8), (w, .002, 1), (hueso(.06), R.uniform(.015, .035), .55), (ruido(int(.12 * SR), .3, 1500, 6000) * np.exp(-T(.12)[:int(.12 * SR)] * 45), .03, .07))
    guarda(f'{S}paso_{i}', norm(fin(cola(x, .7, .30, 2400), .001, .2), -2))
for i in range(4):                             # nudillos: más secos y agudos, con arrastre
    L = R.uniform(.22, .34); k = int(L * SR); roce = ruido(k, .5, 500, 4200) * np.hanning(k) ** .7 * (.5 + .5 * np.interp(np.arange(k), np.linspace(0, k, 40), R.uniform(0, 1, 40)))
    x = mete(.6, (roce, 0, .16), (modos(T(.12), [410, 890, 1630, 2700], [60, 75, 90, 120], [.6, .45, .3, .2]), L, .6), (golpe(T(.2), 95, 70, 26), L, .5), (hueso(.05), L + .01, .5))
    guarda(f'{S}nudillos_{i}', norm(fin(cola(x, .6, .28, 3200), .002, .2), -3))
for i in range(2):                             # tropiezo: cuerpo que cae, chapa de la radio y huesos
    x = mete(1.5, (golpe(T(.5), 90, 40, 9), .05, 1), (golpe(T(.4), 80, 46, 12), .34 + .05 * i, .7), (crujido(.5, 70), .08, .7), (modos(T(.8), [212, 367, 598, 1043, 1720], [6, 8, 9, 13, 18], [.35, .3, .28, .2, .12]), .16, .5),
             (ruido(int(.5 * SR), .7, 200, 3000) * np.exp(-T(.5) * 7), .06, .16), (hueso(.1), .5, .6))
    guarda(f'{S}tropiezo_{i}', norm(fin(cola(x, 1.0, .35, 2600), .001, .4), -1.5))
def radio_oyente(s=16):                        # su radio: estática con un dial que busca, restos de voz que no llegan a palabra
    n = int(s * SR); x = estatica(s) * .55; t = np.arange(n) / SR
    voz = np.zeros(n); f0 = 105 * (1 + .12 * (lento(n, 2) - .5)); fase = np.cumsum(f0) / SR; tren = np.maximum(0, np.sin(2 * np.pi * fase)) ** 6
    for lo, hi, g in ((350, 750, 1), (900, 1500, .7), (2200, 2900, .3)): voz += filtro(tren, lo, hi, 3) * lento(n, 5, .4) ** 2 * g
    puerta = np.clip((lento(n, .7) - .58) * 6, 0, 1); x += np.tanh(voz / voz.std() * 1.3) * puerta * .5
    x += np.sin(2 * np.pi * 50 * t) * .10 + np.sin(2 * np.pi * 150 * t) * .05
    return filtro(np.tanh(x), 160, 5200)       # altavoz pequeño
guarda(S + 'radio', nivel(radio_oyente(), -20))
u = T(1.9); f = 210 * (1 + 2.4 * np.minimum(1, u / .35) ** 1.5) * (1 + .05 * np.sin(2 * np.pi * 27 * u)) * (1 - .25 * np.clip((u - 1.1) / .8, 0, 1))
ph = 2 * np.pi * np.cumsum(f) / SR; g = sum(np.sin(ph * h + R.uniform(0, 6)) / h ** .7 for h in range(1, 16)); sub = sum(np.sin(ph * h / 2) / h for h in (1, 3, 5))
b = np.tanh((g * .6 + sub * .5) * (1 + .6 * np.sin(2 * np.pi * 63 * u)) + ruido(len(u), .3, 500, 7000) * (.4 + .8 * u / 1.9)) # grito pasado por un altavoz roto
b = filtro(b, 260, 6500) + filtro(b, 900, 2300) * 1.1; b *= np.minimum(1, u / .015) * np.clip((1.9 - u) / .45, 0, 1)
guarda(S + 'grito', norm(fin(cola(np.tanh(b * 1.5) + np.pad(golpe(T(.5), 120, 38, 7), (0, len(b) - int(.5 * SR))) * 1.2, .9, .3, 4000), .001, .5), -1))
for i in range(3):
    x = mete(.7, *[(modos(T(.25), R.uniform(2300, 9000, 4), R.uniform(18, 60, 4), R.uniform(.2, .6, 4)), R.exponential(.05), R.uniform(.2, 1)) for _ in range(16)], (ruido(int(.09 * SR), 0, 2500, 11000) * np.exp(-T(.09)[:int(.09 * SR)] * 50), 0, .5))
    guarda(f'{S}cristales_{i}', norm(fin(cola(x, .4, .15, 8000, 800), .001, .15), -3))
for i in range(4):                             # gota en un charco: burbuja que sube de tono, con eco de sótano
    f = R.uniform(700, 1500); u = T(.09); y = np.sin(2 * np.pi * (f * u + f * 4.5 * u * u)) * np.exp(-u * 48) * np.minimum(1, u * 900)
    guarda(f'{S}gota_{i}', norm(fin(cola(mete(.2, (y, .012, 1), (ruido(int(.006 * SR), 0, 3000, 9000), 0, .06)), 1.4, .5, 3500, 300), .001, .5), -6))
def sotano(s=40):
    n = int(s * SR); t = np.arange(n) / SR; x = ruido(n, 2, 26, 160) * .32 * (.6 + .5 * lento(n, .3)) + ruido(n, 1.1, 180, 1500) * .34 * (.35 + .8 * lento(n, .25))
    x += (np.sin(2 * np.pi * 47 * t) + .5 * np.sin(2 * np.pi * 94 * t) + .22 * np.sin(2 * np.pi * 141 * t)) * .26 * (.55 + .45 * lento(n, .3))   # caldera
    for k in range(6):                          # tuberías que se dilatan
        q = T(1.6); y = modos(q, R.uniform(160, 1100, 5), R.uniform(3, 9, 5), R.uniform(.1, .5, 5)); pon(x, cola(y, 2.2, .9, 1800), (k + R.uniform(0, .9)) * s / 6, R.uniform(.12, .4))
    return x
guarda(S + 'ambiente', nivel(sotano(), -21))
print('ok')
