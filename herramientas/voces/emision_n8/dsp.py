# Proceso de audio de la emisión de la noche 8. Solo numpy. Nada de aquí escribe archivos del proyecto.
import sys, os, wave, ctypes, zlib, numpy as np
k32 = ctypes.windll.kernel32; k32.GetCurrentProcess.restype = ctypes.c_void_p
k32.SetProcessAffinityMask(ctypes.c_void_p(k32.GetCurrentProcess()), ctypes.c_size_t(0b11 << 10)); k32.SetPriorityClass(ctypes.c_void_p(k32.GetCurrentProcess()), 0x4000)
SR = 44100; RAIZ = r'D:\Juego de cloud'; E = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
AUD = os.path.join(RAIZ, r'dead-frequency-unity\Assets\Resources\Audio')
db = lambda v: 10 ** (v / 20); dB = lambda v: 20 * np.log10(max(float(v), 1e-9))
def lee(p):
    with wave.open(p) as f: x = np.frombuffer(f.readframes(f.getnframes()), '<i2').astype(float) / 32768; return x.reshape(-1, f.getnchannels()).mean(1), f.getframerate()
def graba(p, x, sr=SR):
    with wave.open(p, 'wb') as f: f.setnchannels(1); f.setsampwidth(2); f.setframerate(sr); f.writeframes((np.clip(x, -1, 1) * 32767).round().astype('<i2').tobytes())
def sube(x, sr, a):                                  # remuestreo limpio por FFT
    p = np.pad(x, 512); n = int(round(len(p) * a / sr)); X = np.fft.rfft(p); Y = np.zeros(n // 2 + 1, complex); k = min(len(X), len(Y)); Y[:k] = X[:k]
    m = int(round(512 * a / sr)); return (np.fft.irfft(Y, n) * n / len(p))[m:n - m]
def H(x, g, circ=False):                             # filtro de fase cero: g(f) = ganancia
    n = len(x) if circ else len(x) + SR // 4; f = np.fft.rfftfreq(n, 1 / SR); return np.fft.irfft(np.fft.rfft(x, n) * g(np.maximum(f, 1)), n)[:len(x)]
def paso(lo, hi, o=2): return lambda f: 1 / np.sqrt(1 + (lo / f) ** (2 * o)) / np.sqrt(1 + (f / hi) ** (2 * o))
def campana(fc, d, oct=1.0): return lambda f: db(d * np.exp(-(np.log2(f / fc) / oct) ** 2))
def tonos(x, sr=SR, lo=65, hi=420):                  # F0 por autocorrelación, cada 10 ms (nan si no hay voz)
    N = int(.046 * sr); h = int(.01 * sr); a = int(sr / hi); b = int(sr / lo); y = np.pad(x, N); w = np.hanning(N); W = np.fft.irfft(np.abs(np.fft.rfft(w, 2 * N)) ** 2)
    r = []; e = np.array([y[i:i + N].std() for i in range(0, len(y) - N, h)]); um = e.max() * .1
    for j, i in enumerate(range(0, len(y) - N, h)):
        if e[j] < um: r.append(np.nan); continue
        s = H_lp(y[i:i + N], sr) * w; c = np.fft.irfft(np.abs(np.fft.rfft(s, 2 * N)) ** 2); c = c / (c[0] + 1e-12) / np.maximum(W / W[0], .1); q = c[a:b]; m = q.max()
        pk = np.where((q[1:-1] > q[:-2]) & (q[1:-1] >= q[2:]) & (q[1:-1] > .88 * m))[0]
        r.append(sr / (a + 1 + pk[0]) if m > .55 and len(pk) else np.nan)
    return np.array(r)
def H_lp(s, sr): f = np.fft.rfftfreq(len(s), 1 / sr); return np.fft.irfft(np.fft.rfft(s - s.mean()) / np.sqrt(1 + (f / 900) ** 6), len(s))
def rms_voz(x):                                      # RMS solo de los tramos con voz
    n = int(.02 * SR); p = (x[:len(x) // n * n].reshape(-1, n) ** 2).mean(1); return np.sqrt(p[p > p.max() * db(-25) ** 2].mean())
def centroide(x): S = np.abs(np.fft.rfft(x)) ** 2; f = np.fft.rfftfreq(len(x), 1 / SR); return (S * f).sum() / S.sum()
def ruido(n, r, lo, hi): x = H(r.normal(0, 1, n), paso(lo, hi, 3), True); return x / x.std()
def recorta(x, u=-38, ini=.012, f=.05):
    n = 220; e = np.sqrt(np.convolve(x ** 2, np.ones(n) / n, 'same')); a = np.where(e > e.max() * db(u))[0]; x = x[max(0, a[0] - int(ini * SR)):a[-1] + int(f * SR)].copy()
    i, j = int(ini * SR), int(f * SR); x[:i] *= np.sin(np.linspace(0, np.pi / 2, i)) ** 2; x[-j:] *= np.cos(np.linspace(0, np.pi / 2, j)) ** 2; return x

def dobla(x, curva, formante):
    """Cambia el tono según curva (semitonos en puntos repartidos por la frase) y deja los formantes en `formante` semitonos respecto a la voz original."""
    s = np.interp(np.linspace(0, 1, len(x)), np.linspace(0, 1, len(curva)), curva); k = 2 ** (s / 12); T = np.concatenate([[0], np.cumsum(1 / k)[:-1]]); m = int(T[-1])
    pos = np.interp(np.arange(m), T, np.arange(len(x))); z = np.interp(pos * 4, np.arange(len(x) * 4), sube(np.pad(x, (0, 1)), SR, SR * 4)[:len(x) * 4]); sk = np.interp(pos, np.arange(len(x)), s)
    N, h = 1024, 256; w = np.sqrt(np.hanning(N + 1)[:-1]); y = np.pad(z, N); sal = np.zeros(len(y) + N); nor = np.zeros(len(y) + N); L = int(.0021 * SR); b = np.arange(N // 2 + 1)
    for i in range(0, len(y) - N, h):
        F = np.fft.rfft(y[i:i + N] * w); c = np.fft.irfft(np.log(np.abs(F) + 1e-7)); c[L:-L + 1] = 0; e = np.fft.rfft(c).real
        r = 2 ** ((sk[min(max(i - N // 2, 0), m - 1)] - formante) / 12)       # la envolvente ya se movió sk semitonos: se lleva a `formante`
        sal[i:i + N] += np.fft.irfft(F * np.exp(np.clip(np.interp(np.minimum(b * r, N // 2), b, e) - e, -3, 3))) * w; nor[i:i + N] += w * w
    return (sal / np.maximum(nor, .1))[N:N + m]
def comprime(x, ratio, um=-18, at=.004, re=.09, exp=.5):
    x = x / np.abs(x).max(); n = 64; p = np.abs(np.pad(x, (0, -len(x) % n))).reshape(-1, n).max(1); e = np.zeros(len(p)); v = 0; ka, kr = np.exp(-n / SR / at), np.exp(-n / SR / re)
    for i, q in enumerate(p): k = ka if q > v else kr; v = k * v + (1 - k) * q; e[i] = v
    d = 20 * np.log10(e + 1e-6); g = -np.maximum(d - um, 0) * (1 - 1 / ratio) - np.maximum(-46 - d, 0) * exp; return x * db(np.interp(np.arange(len(x)), np.arange(len(g)) * n, g))
def rugoso(x, q, r, rota=0):                         # aspereza: modulación irregular de 35 a 90 Hz + soplo; `rota` concentra más al final
    n = len(x); f = 58 + 16 * np.interp(np.arange(n), np.arange(0, n + 2000, 2000), r.normal(0, 1, n // 2000 + 2)); fase = 2 * np.pi * np.cumsum(np.clip(f, 32, 95)) / SR; perf = q * (1 + rota * np.linspace(0, 1, n) ** 2)
    am = 1 - np.clip(perf, 0, .85) * (.5 + .5 * np.sin(fase + .7 * np.sin(fase * .5))) ; hi = H(x, paso(420, 9000)); lo = x - hi; env = np.sqrt(np.maximum(H(x ** 2, lambda f: 1 / (1 + (f / 25) ** 2)), 0))
    return lo * (1 - .35 * perf) + hi * am + ruido(n, r, 1400, 5200) * env * am * .22 * q
def sala(x, s, mez, r, lo=180, hi=3200, circ=False, pre=.012):
    n = int(s * SR); ir = H(r.normal(0, 1, n), paso(lo, hi)) * np.exp(-6.9 * np.arange(n) / n); ir = np.concatenate([np.zeros(int(pre * SR)), ir]); ir /= np.sqrt((ir ** 2).sum())
    if circ:
        ir = np.pad(ir, (0, -len(ir) % len(x))).reshape(-1, len(x)).sum(0); return x + mez * np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(ir), len(x))
    L = len(x) + len(ir); return np.pad(x, (0, len(ir))) + mez * np.fft.irfft(np.fft.rfft(x, L) * np.fft.rfft(ir, L), L)
def cinta(x, r, g=1.4, fluct=1.0, hi=5000):          # cinta vieja por la megafonía: banda, saturación, fluctuación, bocina
    x = x / np.abs(x).max(); x = np.tanh(g * H(x, paso(150, hi, 3))) / np.tanh(g); n = np.arange(len(x)); w = 0
    for f, d in ((.55, .0045), (1.3, .002), (7.5, .0009)): w = w + fluct * d * SR / (2 * np.pi * f) * np.sin(2 * np.pi * f * n / SR + r.uniform(0, 6))
    x = np.interp(n + w - w[0], n, x); c = campana(1150, 2.5, .7); return H(x, lambda f: paso(150, hi, 3)(f) * c(f))
def nivel(x, rms, techo=-1.2):                       # nivel final por RMS de voz ponderado al oído; techo blando sin recorte
    t = db(techo)
    for _ in range(6): x = x * db(rms) / sonoridad(x); a = np.abs(x); u = .62 * t; x = np.where(a > u, np.sign(x) * (u + (t - u) * np.tanh((a - u) / (t - u))), x)
    return x
semilla = lambda s: np.random.default_rng(zlib.crc32(s.encode()))
PES = lambda f: (1 + .58 * f ** 4 / (f ** 4 + 1500 ** 4)) / np.sqrt(1 + (60 / f) ** 4)   # peso aproximado al oído (tipo K de BS.1770): +4 dB por encima de 1,5 kHz
def sonoridad(x): return rms_voz(H(x, PES))
