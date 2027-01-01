# Estática de la radio (loop/static y sus copias del menú y de los vídeos), 31-12-2026: 24 s de «AM radio static»
# (freesound_community, Pixabay) fundidos en círculo. Uso: python estatica_radio.py original.mp3 salida.wav   (necesita ffmpeg)
import subprocess, sys, wave
import numpy as np
SR, INI, DUR, C = 44100, 436, 24, 1.0
x = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-ss', str(INI), '-t', str(DUR + C), '-i', sys.argv[1], '-ac', '1', '-ar', str(SR), '-f', 'f32le', '-'], capture_output=True, check=True).stdout, '<f4').astype(float)
n, c = DUR * SR, int(C * SR); y = x[:n].copy(); e = np.linspace(0, np.pi / 2, c); m = min(c, len(x) - n)
assert m == c, 'el tramo se queda corto'
y[:c] = y[:c] * np.sin(e) + x[n:n + c] * np.cos(e)
F = np.fft.rfftfreq(n, 1 / SR); y = np.fft.irfft(np.fft.rfft(y) / np.sqrt(1 + (60 / np.maximum(F, 1e-6)) ** 4), n)
y *= 10 ** (-20 / 20) / np.sqrt((y ** 2).mean()); a = np.abs(y); y = np.where(a > .5, np.sign(y) * (.5 + .4 * np.tanh((a - .5) / .4)), y)
with wave.open(sys.argv[2], 'wb') as w: w.setparams((1, 2, SR, n, 'NONE', '')); w.writeframes((y * 32767).astype('<i2').tobytes())
h = SR // 2; print('pico %.2f' % np.abs(y).max(), 'por medio segundo:', ' '.join('%.0f' % (20 * np.log10(np.sqrt((y[i:i + h] ** 2).mean()))) for i in range(0, n, h)))
