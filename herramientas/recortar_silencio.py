# uso: stt_venv\Scripts\python.exe recortar_silencio.py <wav> [...]  → recorta el silencio del principio y del final (deja 0,15 s)
import sys, wave
import numpy as np

for path in sys.argv[1:]:
    with wave.open(path, "rb") as w:
        p = w.getparams()
        x = np.frombuffer(w.readframes(p.nframes), dtype=np.int16).reshape(-1, p.nchannels)
    env = np.abs(x.astype(np.float32)).max(axis=1)
    win = int(p.framerate * 0.02)
    lvl = np.convolve(env, np.ones(win) / win, mode="same")
    thr = max(lvl.max() * 0.04, 150)          # 4 % del pico: por debajo es silencio/ruido de fondo
    on = np.nonzero(lvl > thr)[0]
    pad = int(p.framerate * 0.15)
    a, b = max(0, on[0] - pad), min(len(x), on[-1] + pad)
    with wave.open(path, "wb") as w:
        w.setparams(p)
        w.writeframes(x[a:b].tobytes())
    print(f"{path.rsplit(chr(92), 1)[-1]}: {len(x) / p.framerate:.1f} s -> {(b - a) / p.framerate:.1f} s")
