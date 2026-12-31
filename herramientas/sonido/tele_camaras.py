# Monitor de cámaras (31-12-2026): estática de fondo en bucle y cinco cambios de canal, sacados de «Old TV with bad signal,
# static, changing channels» (ArtificiallyInspired, Pixabay). Uso: python tele_camaras.py tele.mp3 carpeta_Audio [muestra.wav]  (necesita ffmpeg)
import subprocess, sys, wave
import numpy as np
SR = 44100
x = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', sys.argv[1], '-ac', '2', '-ar', str(SR), '-f', 'f32le', '-'], capture_output=True, check=True).stdout, '<f4').reshape(-1, 2).astype(float)
out = sys.argv[2]
def guarda(p, x):
    with wave.open(p, 'wb') as w: w.setparams((x.shape[1], 2, SR, len(x), 'NONE', '')); w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())
    print(p, '%.2f s  rms %.1f dB  pico %.2f' % (len(x) / SR, 20 * np.log10(np.sqrt((x ** 2).mean())), np.abs(x).max()))
nivel = lambda y, db: y * 10 ** (db / 20) / np.sqrt((y ** 2).mean())
# Estática: los tres tramos limpios entre cambios, dos vueltas (la segunda con los canales cruzados y otro orden), fundidos en círculo
c = int(.25 * SR); tr = [x[int(a * SR):int(b * SR)] for a, b in ((3.45, 5.08), (5.62, 8.05), (8.85, 9.90))]
ps = [tr[1], tr[0], tr[2], tr[1][:, ::-1], tr[2][:, ::-1], tr[0][:, ::-1]]
n = sum(len(p) - c for p in ps); y = np.zeros((n, 2)); k = 0
for p in ps:
    e = np.ones(len(p)); e[:c] = np.sin(np.linspace(0, np.pi / 2, c)); e[-c:] = np.cos(np.linspace(0, np.pi / 2, c))
    np.add.at(y, (np.arange(len(p)) + k) % n, p * e[:, None]); k += len(p) - c
F = np.fft.rfftfreq(n, 1 / SR); h = 1 / np.sqrt(1 + (70 / np.maximum(F, 1e-6)) ** 4)     # fuera el retumbe
est = nivel(np.fft.irfft(np.fft.rfft(y, axis=0) * h[:, None], n, axis=0), -21); guarda(out + '/loop/estatica_camaras.wav', est)
ca = []
for i, (a, b) in enumerate(((5.185, 5.50), (8.235, 8.70), (9.995, 10.31), (10.46, 10.66), (10.855, 11.21))):
    z = x[int(a * SR):int(b * SR)].mean(1, keepdims=True).copy(); f, g = int(.004 * SR), int(.03 * SR)
    z[:f] *= np.linspace(0, 1, f)[:, None]; z[-g:] *= np.linspace(1, 0, g)[:, None]; ca.append(nivel(z, -22)); guarda(out + f'/sfx/canal_{i}.wav', ca[-1])
if len(sys.argv) > 3:                            # muestra: 15 s mirando cámaras, a los volúmenes del juego
    m = np.tile(est, (3, 1))[:15 * SR] * .16
    for s, i in ((2, 0), (4.5, 1), (6.5, 2), (9, 3), (11.5, 4)): j = int(s * SR); m[j:j + len(ca[i])] += ca[i] * .7
    guarda(sys.argv[3], m)
