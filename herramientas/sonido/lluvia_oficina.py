# Ambiente de la oficina (31-12-2026): lluvia oída desde dentro, en bucle, y truenos sueltos que el juego lanza al azar.
# Parte de «Relaxing Rain 3» (DRAGON-STUDIO) y «Thunder 01» (freesound_community), Pixabay.
# Uso: python lluvia_oficina.py lluvia.mp3 trueno.mp3 carpeta_Audio [muestra.wav]     (necesita ffmpeg)
import subprocess, sys, wave
import numpy as np
SR = 44100
def lee(p): return np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', p, '-ac', '2', '-ar', str(SR), '-f', 'f32le', '-'], capture_output=True, check=True).stdout, '<f4').reshape(-1, 2).astype(float)
def guarda(p, x):
    with wave.open(p, 'wb') as w: w.setparams((x.shape[1], 2, SR, len(x), 'NONE', '')); w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())
    print(p, '%.1f s  rms %.1f dB  pico %.2f' % (len(x) / SR, 20 * np.log10(np.sqrt((x ** 2).mean())), np.abs(x).max()))
def filtro(x, bajo, alto, p=1):                  # paredes: se come los agudos; el bajo quita retumbe inútil. Circular
    F = np.fft.rfftfreq(len(x), 1 / SR); h = 1 / np.sqrt(1 + (bajo / np.maximum(F, 1e-6)) ** 4) / (1 + (F / alto) ** 2) ** p
    return np.fft.irfft(np.fft.rfft(x, axis=0) * h[:, None], len(x), axis=0)
nivel = lambda x, db: x * 10 ** (db / 20) / np.sqrt((x ** 2).mean())
def fin(x, a, b):
    x = x.copy(); a, b = int(a * SR), int(b * SR); x[:a] *= np.linspace(0, 1, a)[:, None]; x[-b:] *= np.cos(np.linspace(0, np.pi / 2, b))[:, None] ** 2; return x
ll, tr = lee(sys.argv[1]), lee(sys.argv[2]); out = sys.argv[3]

# Lluvia: dos pasadas de la grabación (la segunda con los canales cambiados) fundidas en círculo: 39 s sin principio ni fin
c = int(1.5 * SR); a = ll[int(.7 * SR):int(21.7 * SR)]; L = len(a) - c; x = np.zeros((2 * L, 2))
e = np.ones(len(a)); e[:c] = np.sin(np.linspace(0, np.pi / 2, c)); e[-c:] = np.cos(np.linspace(0, np.pi / 2, c))
for k, s in enumerate((a, a[:, ::-1])): np.add.at(x, (np.arange(len(a)) + k * L) % (2 * L), s * e[:, None])
lluvia = nivel(filtro(x, 70, 520) + .035 * filtro(x, 900, 3500), -31); guarda(out + '/loop/ambience.wav', lluvia)

# Truenos: el cercano (golpe y cola), el rumor largo de antes del golpe y la cola sola, como si cayera más lejos
def corta(i, f, alto, a, b, pico): y = fin(filtro(tr[int(i * SR):int(f * SR)], 35, alto), a, b).mean(1, keepdims=True); return y * pico / np.abs(y).max()
T = [corta(14.6, 33, 900, .5, 5, .80), corta(2.5, 15.6, 500, 2.5, 3, .45), corta(18.6, 32, 380, 1.2, 5, .50)]
for i, y in enumerate(T): guarda(out + f'/sfx/trueno_{i}.wav', y)
if len(sys.argv) > 4:                            # muestra de 100 s a los volúmenes del juego
    m = np.tile(lluvia, (3, 1))[:100 * SR] * .55
    for s, k, v, pan in ((12, 1, .3, -.4), (42, 0, .3, .3), (76, 2, .3, -.2)):
        n = int(s * SR); y = T[k] * v; m[n:n + len(y)] += y * np.array([[1 - max(pan, 0), 1 + min(pan, 0)]])
    guarda(sys.argv[4], fin(m, 1, 2) * 1.5)
