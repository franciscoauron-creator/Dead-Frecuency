# uso: stt_venv\Scripts\python.exe fondo_negro.py <entrada.png> <salida.png>
# Cambia a negro el fondo blanco que toca los bordes (relleno desde fuera; el blanco de dentro del dibujo se queda).
import sys
import numpy as np
import soundfile  # noqa: F401  (solo para comprobar el entorno)
from scipy import ndimage
import zlib, struct


def read_png(path):
    import imageio.v3 as iio
    return iio.imread(path)


try:
    img = read_png(sys.argv[1])[..., :3]
except ImportError:
    import librosa  # noqa
    raise SystemExit("falta imageio")

light = img.astype(np.int32).min(axis=2) > 200
lab, _ = ndimage.label(light)
border = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
bg = np.isin(lab, list(border))
bg = ndimage.binary_dilation(bg, iterations=5) & (img.astype(np.int32).min(axis=2) > 120)   # el halo claro del borde
out = img.copy()
out[bg] = 0
N, M = out.shape[:2]
raw = b"".join(b"\x00" + out[r].tobytes() for r in range(N))
def chunk(t, d): return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xFFFFFFFF)
open(sys.argv[2], "wb").write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", M, N, 8, 2, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))
print("ok", int(bg.sum()), "px de fondo")
