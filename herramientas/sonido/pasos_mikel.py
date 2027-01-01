# Pisadas de Mikel (31-12-2026, fran: «usa este para los pasos de Mikel, ajústalo tú»). Salen de las 7 pisadas de «Pasos (steps)»,
# freesound_community, Pixabay. Sustituye a pasos.py, que NO hay que volver a ejecutar sobre sfx/pasos.
# Baldosa: tal cual. Madera: más cálida y con cuerpo. Moqueta: apagada y corta. Corriendo (_r): más cortas y vivas.
# Mismo nivel que las pisadas anteriores (bajas: lo pidió fran). Uso: python pasos_mikel.py <mp3 original> <Assets/Resources>
import os, subprocess, sys, numpy as np
SR = 44100; src, res = sys.argv[1], sys.argv[2]
x = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', src, '-ac', '1', '-ar', str(SR), '-f', 'f32le', '-'], capture_output=True, check=True).stdout, '<f4').astype(float)


def filtro(y, lo, hi, graves=0.):
    n = len(y); f = np.fft.rfftfreq(n + 8000, 1 / SR) + 1e-6
    H = 1 / np.sqrt(1 + (f / hi) ** 4) / np.sqrt(1 + (lo / f) ** 4) * (1 + graves / (1 + (f / 220) ** 4))
    return np.fft.irfft(np.fft.rfft(y, n + 8000) * H, n + 8000)[:n]


def fuerza(y): return np.sqrt((filtro(y, 200, 5000)[:int(.2 * SR)] ** 2).mean())   # la misma medida que en pasos.py


def guarda(y, ruta):
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(SR), '-ac', '1', '-i', '-'] + (['-b:a', '192k'] if ruta.endswith('.mp3') else ['-c:a', 'pcm_s16le']) + [ruta],
                   input=y.astype('<f4').tobytes(), check=True)


# comienzo de cada pisada: primer punto que pasa de -38 dB después de un hueco
e = np.array([x[i:i + 88].std() for i in range(0, len(x) - 88, 88)]); golpes = []; i = 0
while i < len(e):
    if e[i] > 10 ** (-32 / 20) and (not golpes or i * 88 - golpes[-1] > .35 * SR): golpes.append(i * 88)
    i += 1
print(len(golpes), 'pisadas en', [round(g / SR, 2) for g in golpes])
R = np.random.default_rng(3112)


def pisada(k, tono, largo):
    g = golpes[k % len(golpes)]; y = x[max(0, g - int(.008 * SR)):g + int((largo * tono + .02) * SR)]
    y = np.interp(np.arange(0, len(y) - 1, tono), np.arange(len(y)), y)[:int(largo * SR)].copy()
    y[:130] *= np.linspace(0, 1, 130); n = int(largo * .45 * SR); y[-n:] *= np.cos(np.linspace(0, np.pi / 2, n)) ** 2
    return y


def nivel(y, meta): y = y * meta / fuerza(y); return np.tanh(y / .85) * .85


SUELO = {'tile': (45, 8000, 0., .070, .46), 'wood': (50, 3200, .8, .072, .40), 'carpet': (55, 850, .5, .036, .30)}
for tipo, (lo, hi, gr, meta, largo) in SUELO.items():
    for corre, n in ((0, 9), (1, 6)):
        for i in range(n):
            t = (1.12 if corre else 1.) * (1. if i < len(golpes) else R.uniform(.93, .96)) * {'tile': 1., 'wood': .94, 'carpet': .9}[tipo]
            guarda(nivel(filtro(pisada(i, t, largo * (.72 if corre else 1)), lo, hi, gr), meta), os.path.join(res, 'Audio/sfx/pasos', f"{tipo}_{'r' if corre else ''}{i}.wav"))
for i, k in enumerate((0, 2, 4)):   # la intro: los mismos zapatos, un poco más presentes
    guarda(nivel(filtro(pisada(k, 1., .46), 45, 8000), .11), os.path.join(res, 'Story/Sfx', f'step_A_{i}.mp3'))
