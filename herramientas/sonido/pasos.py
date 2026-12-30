# Pisadas del jugador (30-12-2026, fran: «que el sonido de las pisadas sea más natural»). Antes cada paso era un solo golpe seco:
# ahora lleva talón, el pie que rueda y la punta, con el suelo de cada sala (baldosa, madera, moqueta) y otro juego para correr.
# Base: las grabaciones originales CC-BY (Assets/AudioSinUso/originales_29-12) y ruido propio. Uso: python pasos.py <originales> <salida>
import os, sys, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import sf
SR = 44100; src, out = sys.argv[1], sys.argv[2]; R = np.random.default_rng(3012); os.makedirs(out, exist_ok=True)
U = lambda a, b: R.uniform(a, b)
def filtro(x, lo=0, hi=SR / 2, orden=2):
    n = len(x); x = np.pad(x, (2000, 6000)); f = np.fft.rfftfreq(len(x), 1 / SR) + 1e-6; H = 1 / np.sqrt(1 + (f / hi) ** (2 * orden))
    if lo: H = H / np.sqrt(1 + (lo / f) ** (2 * orden))
    return np.fft.irfft(np.fft.rfft(x) * H, len(x))[2000:2000 + n]
def tono(x, k): return np.interp(np.arange(0, len(x) - 1, k), np.arange(len(x)), x)      # más agudo (k > 1) o más grave
def lee(tipo, i):
    a, _ = sf.leer(os.path.join(src, f'Audio_sfx_pasos_{tipo}_{i}.ogg')); x = a.mean(1).astype(float); x = np.concatenate([x[:1] * 0, x]); n = int(.03 * SR); x[-n:] *= np.linspace(1, 0, n)
    a = int(.0025 * SR); x[:a] *= np.sin(np.linspace(0, np.pi / 2, a)) ** 2; return x / np.abs(x).max()      # sin el chasquido del corte
def campana(s, sube): u = np.linspace(0, 1, int(s * SR)); return np.minimum(1, u / sube) * np.cos(np.clip((u - sube) / (1 - sube), 0, 1) * np.pi / 2) ** 2
def roce(s, lo, hi, sube=.35):                       # la suela que arrastra: ruido con grano
    n = int(s * SR); g = np.interp(np.arange(n), np.arange(0, n + 300, 300), R.uniform(.35, 1, len(np.arange(0, n + 300, 300)))); x = filtro(R.standard_normal(n), lo, hi); return x / x.std() * .3 * g * campana(s, sube)
def peso(f0, f1, d, s=.16): t = np.arange(int(s * SR)) / SR; return np.sin(2 * np.pi * (f1 * t + (f0 - f1) * (1 - np.exp(-t * 35)) / 35)) * np.exp(-t * d) * np.minimum(1, t / .004)
def arena(s, dens):                                   # polvo y cascotes bajo la suela: muy poco
    x = np.zeros(int(s * SR)); t = U(0, 1 / dens)
    while t < s:
        k = int(U(.001, .004) * SR); i = int(t * SR); y = R.standard_normal(k) * np.exp(-np.linspace(0, 6, k)) * U(.2, 1); m = min(k, len(x) - i); x[i:i + m] += y[:m]; t += R.exponential(1 / dens)
    return filtro(x, 1200, 5200)
def sala(x, s, mez, hi):                              # pasillo: primeras reflexiones y una cola corta
    n = int(s * SR); ir = filtro(R.standard_normal(n), 180, hi) * np.exp(-6.9 * np.arange(n) / n); ir[:int(.007 * SR)] = 0; ir /= np.sqrt((ir ** 2).sum()); L = len(x) + n
    y = np.fft.irfft(np.fft.rfft(x, L) * np.fft.rfft(ir, L), L) * mez; y[:len(x)] += x; return y
def suma(s, *p):
    x = np.zeros(int(s * SR))
    for y, t, g in p: i = int(t * SR); m = min(len(y), len(x) - i); x[i:i + m] += y[:m] * g
    return x
def paso(tipo, corre):
    punta = U(.050, .066) if corre else U(.105, .150); a, b = R.choice(9, 2, replace=False); base = 'wood' if tipo == 'wood' else 'tile'
    lo, hi = {'tile': (90, U(2000, 3000)), 'wood': (120, U(1900, 2800)), 'carpet': (60, U(480, 760))}[tipo]
    tal = filtro(tono(lee(base, a), U(.86, 1.02)), lo, hi); pun = filtro(tono(lee(base, b), U(1.12, 1.34)), lo * 1.6, hi * 1.15)
    tal /= np.abs(tal).max(); pun /= np.abs(pun).max(); p = [(tal, 0, 1), (pun, punta, U(.42, .60) if corre else U(.24, .42))]
    r0 = {'tile': (400, 2600, .20), 'wood': (260, 1700, .20), 'carpet': (220, 1500, .62)}[tipo]
    p.append((roce(punta + U(.05, .09), r0[0], r0[1]), .012, r0[2] * U(.7, 1.2) * (1.25 if corre else 1)))
    p.append((peso(U(92, 112), U(58, 70), 34 if tipo != 'wood' else 26), 0, {'tile': .22, 'wood': .20, 'carpet': .40}[tipo] * (1.3 if corre else 1)))
    if tipo == 'tile': p.append((arena(punta + .05, 55), .02, U(.03, .16)))
    if tipo == 'wood' and U(0, 1) < .3:               # alguna tabla cede
        n = int(U(.10, .16) * SR); f = np.cumsum(np.linspace(U(330, 420), U(240, 300), n) * (1 + .03 * R.standard_normal(n).cumsum() / np.sqrt(n))) / SR
        p.append((filtro(np.sign(np.sin(2 * np.pi * f)) * np.resize(campana(n / SR, .4), n) * R.uniform(.5, 1, n), 350, 2200), .05, .07))
    x = suma(.34, *p); s, m = {'tile': (.42, .26), 'wood': (.30, .20), 'carpet': (.18, .10)}[tipo]; x = filtro(sala(x, s, m, 2600), 45, 7000)
    n = int(.12 * SR); x[-n:] *= np.cos(np.linspace(0, np.pi / 2, n)) ** 2; return x
def fuerza(x):                                        # sonoridad aproximada: energía de 200 Hz para arriba, en los primeros 200 ms
    return np.sqrt((filtro(x, 200, 5000)[:int(.2 * SR)] ** 2).mean())
for tipo, meta in (('tile', .070), ('wood', .072), ('carpet', .036)):
    for corre, n in ((0, 9), (1, 6)):
        for i in range(n):
            x = paso(tipo, corre); x *= meta / fuerza(x); x = np.tanh(x / .85) * .85
            sf.escribir(os.path.join(out, f"{tipo}_{'r' if corre else ''}{i}.wav"), x, SR)
