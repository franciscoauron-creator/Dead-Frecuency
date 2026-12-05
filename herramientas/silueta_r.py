# uso: stt_venv\Scripts\python.exe silueta_r.py <salida.png>
# Retrato de R para la llamada por radio: una figura de busto totalmente negra, recortada contra un contraluz tenue.
import sys, zlib, struct
import numpy as np

N = 512
y, x = np.mgrid[0:N, 0:N].astype(np.float32)

# Contraluz: un halo frío y apagado detrás de la cabeza, con grano.
d = np.hypot((x - 256) / 300, (y - 210) / 260)
bg = np.clip(1.0 - d, 0, 1) ** 1.6
rng = np.random.default_rng(7)
bg = bg * (0.85 + 0.15 * rng.random((N, N)))
img = np.stack([bg * 70, bg * 78, bg * 74], axis=-1)

# Silueta: distancias con signo aproximadas (en px, < 0 dentro), unidas con un mínimo suave.
def smin(a, b, k):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1)
    return b * (1 - h) + a * h - k * h * (1 - h)

head = (np.hypot((x - 252) / 68, (y - 200) / 84) - 1) * 72
jaw = (np.hypot((x - 256) / 50, (y - 255) / 45) - 1) * 48          # mandíbula, algo más estrecha
neck = np.maximum(np.abs(x - 256) - 34 - (y - 280) * 0.15, np.abs(y - 305) - 40)
shoulders = (np.hypot((x - 256) / 240, (y - 480) / 150) - 1) * 170
inside = smin(smin(smin(head, jaw, 18), neck, 14), shoulders, 30)

body = np.clip(-inside / 2.0, 0, 1)                 # borde suave de ~2 px
side = np.clip((x - 230) / 180, 0, 1) * np.clip((470 - y) / 200, 0, 1)   # contraluz desde arriba a la derecha
rim = np.exp(-((inside + 2.5) / 2.8) ** 2) * side * 0.8
img = img * (1 - body[..., None])
img += rim[..., None] * np.array([90, 28, 18], np.float32)

img = np.clip(img, 0, 255).astype(np.uint8)
raw = b"".join(b"\x00" + img[r].tobytes() for r in range(N))
def chunk(t, data): return struct.pack(">I", len(data)) + t + data + struct.pack(">I", zlib.crc32(t + data) & 0xFFFFFFFF)
png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", N, N, 8, 2, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")
open(sys.argv[1], "wb").write(png)
print("ok", sys.argv[1])
