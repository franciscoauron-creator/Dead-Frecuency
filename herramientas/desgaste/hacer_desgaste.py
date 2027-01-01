# Textura del desgaste de la estación y del sótano (29-12-2026). Ruido propio, sin material de terceros.
# R manchas grandes · G grano fino · B desconchones · A chorretones (alargados en vertical). Cada canal va repartido
# por igual de 0 a 1: en el shader, «canal > 0,8» cubre siempre el 20 %. Se repite sin costuras.
# Uso: python hacer_desgaste.py <salida.png>
import sys, zlib, struct
import numpy as np
N = 1024
fx = np.fft.fftfreq(N)[None, :] * N; fy = np.fft.fftfreq(N)[:, None] * N
def ruido(sem, b, ax=1.0, ay=1.0, lo=1.0, hi=400.0):
    r = np.random.default_rng(sem)
    f = np.sqrt((fx * ax) ** 2 + (fy * ay) ** 2); f[0, 0] = 1e9
    amp = f ** (-b / 1.0) * (f >= lo) * np.exp(-(f / hi) ** 2)
    return np.real(np.fft.ifft2(np.fft.fft2(r.standard_normal((N, N))) * amp))
def reparto(a):
    o = np.empty(N * N); o[np.argsort(a, axis=None)] = np.linspace(0, 1, N * N); return o.reshape(N, N)
n = lambda a: (a - a.mean()) / a.std()
R = reparto(n(ruido(1, 1.9)) + 0.12 * n(ruido(2, 0.8, lo=20)))
G = reparto(ruido(3, 0.9, lo=6))
# desconchón: isla de borde irregular, con escamas pequeñas alrededor
B = reparto(n(ruido(4, 1.5, lo=2)) + 0.55 * n(np.abs(ruido(5, 1.3, lo=8))) + 0.18 * n(ruido(6, 0.7, lo=40)))
# chorretón: fino en X, largo en Y; con algo de mancha para que no salgan rayas de código de barras
A = reparto(n(ruido(7, 0.85, ax=1.0, ay=22.0, lo=5)) + 0.6 * n(ruido(8, 1.7)))
img = (np.stack([R, G, B, A], -1) * 255 + 0.5).astype(np.uint8)
raw = b''.join(b'\0' + img[y].tobytes() for y in range(N))
ch = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
open(sys.argv[1], 'wb').write(b'\x89PNG\r\n\x1a\n' + ch(b'IHDR', struct.pack('>IIBBBBB', N, N, 8, 6, 0, 0, 0)) + ch(b'IDAT', zlib.compress(raw, 6)) + ch(b'IEND', b''))
