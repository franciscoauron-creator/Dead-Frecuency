# uso: stt_venv\Scripts\python.exe transcribir.py <wav> [<wav> ...]  → texto de cada audio (español)
# Lee el WAV con la librería estándar (la versión de PyAV instalada no casa con faster-whisper).
import sys, wave
import numpy as np
from faster_whisper import WhisperModel


def load16k(path):
    with wave.open(path, "rb") as w:
        ch, sr, n = w.getnchannels(), w.getframerate(), w.getnframes()
        x = np.frombuffer(w.readframes(n), dtype=np.int16).astype(np.float32) / 32768.0
    x = x.reshape(-1, ch).mean(axis=1)
    t = np.arange(0, len(x) / sr, 1 / 16000)
    return np.interp(t, np.arange(len(x)) / sr, x).astype(np.float32)


model = WhisperModel("medium", device="cpu", compute_type="int8")
for path in sys.argv[1:]:
    segs, _ = model.transcribe(load16k(path), language="es", beam_size=5, vad_filter=True)
    print(path.rsplit("_", 2)[-2], "|", " ".join(s.text.strip() for s in segs), flush=True)
