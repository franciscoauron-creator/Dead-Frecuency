# Motor de la cámara de cine del Operador (31-12): la grabación de una Super 8 que dio fran, limpia, más lenta y con cuerpo.
# python rollo_operador.py <super8.mp3> <salida.wav>      (necesita ffmpeg y numpy)
import subprocess as s, sys, numpy as np
R = 44100; rng = np.random.default_rng(31)
def banda(x, lo, hi, n=8):
    F = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / R)
    return np.fft.irfft(F / (1 + (lo / np.maximum(f, 1)) ** n) ** .5 / (1 + (f / hi) ** n) ** .5, len(x))
def rms(x): return np.sqrt(np.mean(x ** 2))
x = np.frombuffer(s.run(['ffmpeg', '-v', 'error', '-i', sys.argv[1], '-ar', '44100', '-ac', '2', '-f', 'f32le', '-'], capture_output=True, check=True).stdout, '<f4').reshape(-1, 2)[:, 0].astype(float)
x = banda(x[int(.35 * R):int(9.7 * R)], 250, 11000)       # solo suena el canal izquierdo; fuera el retumbe y el arranque y la parada
# limpieza: el siseo es lo que queda en los huecos entre golpe y golpe (cuantil bajo de cada frecuencia)
n, h = 512, 128; w = np.hanning(n + 1)[:n]; I = np.arange(0, len(x) - n, h)
X = np.fft.rfft(np.stack([x[i:i + n] * w for i in I]), axis=1); M = abs(X); piso = np.quantile(M, .2, axis=0) * 1.5
G = np.maximum(1 - (piso / np.maximum(M, 1e-9)) ** 2, .02) ** .5
y = np.zeros(len(x)); W = np.zeros(len(x))
for i, z in zip(I, np.fft.irfft(X * G, n, axis=1)): y[i:i + n] += z * w; W[i:i + n] += w * w
y /= np.maximum(W, .1)
# más lenta (y por eso más grave), con la velocidad un poco inestable: motor viejo
T = 10.0; t = np.arange(int(13 * R)) / R
v = .71 * (1 + .012 * np.sin(2 * np.pi * 3 * t / T) + .006 * np.sin(2 * np.pi * 11 * t / T + 1)); y = np.interp(np.cumsum(v), np.arange(len(y)), y); y /= rms(y)
e = np.sqrt(np.convolve(y ** 2, np.ones(132) / 132, 'same')); e /= np.quantile(e, .95)
y *= np.clip(e, .1, 1.5) ** .6                             # golpes más marcados, huecos más limpios
# cuerpo: cada golpe de la grabación hace sonar la caja metálica de la cámara
g = np.maximum(np.diff(e, prepend=e[0]), 0); g[g < np.quantile(g, .9)] = 0
u = np.arange(int(.08 * R)) / R
ir = sum(a * np.sin(2 * np.pi * f * u) * np.exp(-u * d) for f, a, d in ((92, 1, 45), (187, .9, 60), (410, .7, 90), (860, .4, 130)))
L = 2 ** 21; c = np.fft.irfft(np.fft.rfft(g, L) * np.fft.rfft(ir, L), L)[:len(y)]; c /= rms(c)
motor = np.sin(2 * np.pi * np.cumsum(47 * v / .71) / R) + .5 * np.sin(2 * np.pi * np.cumsum(94 * v / .71) / R + .4)
z = banda(y, 300, 6500) / rms(banda(y, 300, 6500)) + .75 * c + .10 * motor
k = int(1.2 * R); z /= np.sqrt(np.convolve(z ** 2, np.ones(k) / k, 'same')) + 1e-6      # mismo volumen de principio a fin
z = np.tanh(z / np.quantile(abs(z), .997))                # solo redondea los picos
# bucle: se busca la vuelta que cae en el mismo golpe y se cruza 60 ms
a = int(.5 * R); k = int(.35 * R); env = np.convolve(abs(z), np.ones(200) / 200, 'same')
q = max(range(int(9.6 * R), int(10.4 * R), 20), key=lambda p: np.dot(env[a:a + k] - env[a:a + k].mean(), env[a + p:a + p + k] - env[a + p:a + p + k].mean()))
o = z[a:a + q].copy(); m = int(.06 * R); r = np.linspace(0, 1, m); o[:m] = o[:m] * r + z[a + q:a + q + m] * (1 - r)
o *= 10 ** (-22.5 / 20) / rms(o); p = abs(o); o = np.where(p > .45, np.sign(o) * (.45 + .35 * np.tanh((p - .45) / .35)), o)
s.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', '44100', '-ac', '1', '-i', '-', '-c:a', 'pcm_s16le', sys.argv[2]], input=o.astype('<f4').tobytes(), check=True)
