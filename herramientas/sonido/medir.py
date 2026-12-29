# Medidas y espectrogramas (PNG) de una carpeta de sonidos. Uso: python medir.py <carpeta> <salida.png>
import sys, os, glob, zlib, struct, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import sf
fs = sorted(f for e in ('wav', 'ogg', 'mp3') for f in glob.glob(sys.argv[1] + '/**/*.' + e, recursive=True)); tiles = []
for f in fs:
    x, sr = sf.leer(f); m = x.mean(1); S = np.abs(np.fft.rfft(m)) ** 2; fr = np.fft.rfftfreq(len(m), 1 / sr); c = np.cumsum(S) / S.sum()
    loop = 'loop' in f or f.endswith(('ambiente.wav', 'radio.wav', 'street_rain.wav')); d = np.abs(np.diff(m)); salto = abs(m[0] - m[-1]) / (np.percentile(d, 99.9) + 1e-9)
    print(f"{os.path.relpath(f, sys.argv[1]):36s} {len(m)/sr:5.2f}s pico {20*np.log10(np.abs(m).max()):5.1f} rms {20*np.log10(m.std()):6.1f} f50 {fr[np.searchsorted(c,.5)]:5.0f} f95 {fr[np.searchsorted(c,.95)]:6.0f}" + (f" junta x{salto:.2f}" if loop else f" final {np.abs(m[-200:]).max():.3f}"))
    N = 1024; W = 220; h = max(1, (len(m) - N) // W); m = np.pad(m, (0, N))
    g = np.array([np.abs(np.fft.rfft(m[i * h:i * h + N] * np.hanning(N))) for i in range(W)]).T
    k = np.geomspace(1, N / 2, 100).astype(int); t = np.clip((20 * np.log10(g[k][::-1] + 1e-6) + 40) / 80, 0, 1); tiles.append(np.pad(t, ((0, 4), (0, 4)), constant_values=1))
C = 8; tiles += [np.zeros_like(tiles[0])] * (-len(tiles) % C); im = (np.vstack([np.hstack(tiles[i:i + C]) for i in range(0, len(tiles), C)]) * 255).astype(np.uint8)
raw = b''.join(b'\0' + r.tobytes() for r in im); ch = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
open(sys.argv[2], 'wb').write(b'\x89PNG\r\n\x1a\n' + ch(b'IHDR', struct.pack('>IIBBBBB', im.shape[1], im.shape[0], 8, 0, 0, 0, 0)) + ch(b'IDAT', zlib.compress(raw)) + ch(b'IEND', b''))
