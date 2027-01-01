# Sonidos del Operador (29-12-2026): síntesis propia con numpy, sin material de terceros ni ElevenLabs.
# Uso: python operador.py <carpeta de salida>   (python = el de herramientas\blender5\...\python\bin)
#   rollo.wav   bucle: el arrastre de la película (18 garras por segundo), el motor y la cinta rozando
#   enfoque.wav el objetivo que gira y busca, con sus topes de diente
#   corte.wav   la película se parte y el rollo se queda dando coletazos: la cámara cae
#   paso_z / paso_d: el pie con zapato y el descalzo, que se arrastra
import os, sys, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import sf
SR = 44100; out = sys.argv[1]; os.makedirs(out, exist_ok=True); R = np.random.default_rng(1983)
def filtro(x, lo=0, hi=SR / 2, o=2):
    f = np.fft.rfftfreq(len(x), 1 / SR) + 1e-6; H = 1 / np.sqrt(1 + (f / hi) ** (2 * o))
    if lo: H = H / np.sqrt(1 + (lo / f) ** (2 * o))
    return np.fft.irfft(np.fft.rfft(x) * H, len(x))
def guarda(n, x, rms, pico=-1.5):
    if n in ('rollo', 'enfoque', 'corte') or n.startswith('paso_d'): return   # 31-12: ahora son grabaciones que dio fran (ver Obsidian «Cambio de sonidos»)
    x = x * 10 ** (rms / 20) / np.sqrt((x ** 2).mean()); p = 10 ** (pico / 20)
    if np.abs(x).max() > p: x = np.tanh(x / p) * p
    sf.escribir(os.path.join(out, n + '.wav'), x, SR); print(n, round(len(x) / SR, 2), 's')
def golpe(n, f, dec, ruido, lo, hi):      # clic mecánico: resonancias que se apagan + chasquido
    t = np.arange(n) / SR; y = sum(a * np.sin(2 * np.pi * fr * t + R.uniform(0, 6)) * np.exp(-t / d) for fr, a, d in zip(f, (1, .6, .4), (dec, dec * .7, dec * .4)))
    return y + ruido * filtro(R.standard_normal(n), lo, hi) * np.exp(-t / (dec * .35))
def suma(x, y, i, bucle=False):
    if bucle: np.add.at(x, (i + np.arange(len(y))) % len(x), y)
    else: y = y[:max(0, len(x) - i)]; x[i:i + len(y)] += y

# rollo: 6 s justos, 108 fotogramas; dos golpes por fotograma (garra y obturador) y un «toc» por vuelta del carrete
N = 6 * SR; x = np.zeros(N); T = np.arange(N) / SR
for k in range(108):
    i = int((k + R.normal(0, .018)) * N / 108) % N; a = 1 + .22 * np.sin(2 * np.pi * k / 27) + R.normal(0, .08)
    suma(x, a * golpe(2200, (1850 + R.normal(0, 50), 3300, 740), .0065, 1.3, 1200, 7000), i, True)
    suma(x, .55 * a * golpe(1800, (980, 2450 + R.normal(0, 60), 410), .0050, .8, 700, 5000), (i + int(.47 * N / 108)) % N, True)
for k in range(8): suma(x, 1.1 * golpe(5000, (190, 420, 1150), .022, .6, 200, 2500), int((k + .3) * N / 8), True)
motor = sum(a * np.sin(2 * np.pi * f * T + .5 * np.sin(2 * np.pi * T / 3)) for f, a in ((54, .16), (108, .12), (216, .07), (324, .05)))
roce = filtro(R.standard_normal(N), 2500, 9000) * (.10 + .07 * np.sin(2 * np.pi * 8 * T / 6) ** 2 * np.abs(np.sin(np.pi * 18 * T)))
guarda('rollo', filtro(x + motor + roce, 60, 9000), -23)

# enfoque: 1,1 s; zumbido que sube, baja y se clava, con dientes
n = int(1.1 * SR); t = np.arange(n) / SR; v = np.where(t < .5, np.sin(np.pi * t / .5), np.where(t < .85, -.6 * np.sin(np.pi * (t - .5) / .35), 0))
fr = 260 + 420 * np.abs(v); y = np.sign(np.sin(2 * np.pi * np.cumsum(fr) / SR)) * .25 * np.abs(v) + filtro(R.standard_normal(n), 1500, 6000) * .12 * np.abs(v)
fase = np.floor(np.cumsum(np.abs(v)) / SR * 60)
for i in np.nonzero(np.diff(fase))[0]: suma(y, .5 * golpe(900, (2600, 4100, 1300), .003, .7, 1500, 8000), i)
suma(y, 1.4 * golpe(6000, (620, 1500, 260), .02, .8, 300, 5000), int(.86 * SR)); guarda('enfoque', filtro(y, 180, 7000), -24)

# corte: chasquido, película que se rasga, coletazos cada vez más lentos y motor que cae
n = int(1.9 * SR); t = np.arange(n) / SR; y = np.zeros(n)
suma(y, 3.0 * golpe(7000, (1200, 2700, 300), .015, 2.2, 400, 9000), 0)
y += 1.3 * filtro(R.standard_normal(n), 1800, 9500) * np.exp(-((t - .07) / .05) ** 2) * (R.random(n) > .4)
q, d = .16, .060
while q < 1.6: suma(y, 1.5 * np.exp(-(q - .16) * 1.5) * golpe(2600, (760, 1900, 330), .010, 1.5, 600, 6000), int(q * SR)); q += d; d *= 1.13
y += .5 * np.sin(2 * np.pi * np.cumsum(170 * np.exp(-t * 1.7) + 24) / SR) * np.exp(-t * 1.9); y *= np.clip((1.9 - t) / .25, 0, 1)
guarda('corte', y, -20)

for k in range(3):     # pasos: cojea; el zapato golpea, el pie descalzo se arrastra
    n = int(.42 * SR); t = np.arange(n) / SR
    z = 2.2 * golpe(n, (88 + 6 * k, 170, 430), .035, 1.0, 120, 2200); suma(z, .8 * golpe(5000, (140, 520, 1100), .015, 1.0, 400, 3500), int((.07 + .01 * k) * SR)); guarda(f'paso_z_{k}', z * np.clip((.42 - t) / .1, 0, 1), -25)
    e = np.exp(-((t - .17) / .085) ** 2) * (1 + .5 * filtro(R.standard_normal(n), 5, 40) * 4)
    p = filtro(R.standard_normal(n), 350, 2600) * e + 1.2 * golpe(n, (74, 130, 260), .03, .5, 100, 900); guarda(f'paso_d_{k}', p * np.clip((.42 - t) / .1, 0, 1), -28)
