# uso: stt_venv\Scripts\python.exe voz_radio.py <semitonos> <distorsion 0-1> <entrada> <salida.wav> [<entrada> <salida.wav> ...]
# Voz de R por radio: algo más grave (sin cambiar la duración) y distorsionada (banda de radio, saturación, degradación).
# Desde el 21-11-2026 se usa con -0.75 semitonos y distorsión 0.5 en todas las voces de R (originales en backup_voces).
import sys
import numpy as np
import librosa, soundfile as sf
from scipy.signal import butter, sosfilt

SR = 44100
BAND = butter(4, [250, 3200], btype="bandpass", fs=SR, output="sos")
LOW = butter(2, 3600, btype="lowpass", fs=SR, output="sos")


def process(src, dst, semis, amount=1.0):
    y, _ = librosa.load(src, sr=SR, mono=True)
    if semis:
        y = librosa.effects.pitch_shift(y, sr=SR, n_steps=semis)
    y = sosfilt(BAND, y)                                   # banda de radio AM
    y /= max(1e-6, np.abs(y).max())
    drive = 1 + 5 * amount
    y = np.tanh(drive * y) / np.tanh(drive)                # saturación
    hold = int(SR / 8000)                                  # ~8 kHz y 7 bits, mezclado
    crushed = np.round(np.repeat(y[::hold], hold)[: len(y)] * 64) / 64
    y = (1 - 0.45 * amount) * y + 0.45 * amount * crushed
    t = np.arange(len(y)) / SR                             # la emisora va y viene, zumbido de red bajo
    y *= 1 - 0.18 * amount * (0.5 + 0.5 * np.sin(2 * np.pi * 0.7 * t + np.sin(2 * np.pi * 0.13 * t) * 3))
    y += 0.012 * amount * np.sin(2 * np.pi * 50 * t)
    y = sosfilt(LOW, y)
    y *= 0.9 / max(1e-6, np.abs(y).max())
    sf.write(dst, y.astype(np.float32), SR, subtype="PCM_16")


semis, amount = float(sys.argv[1]), float(sys.argv[2])
pairs = sys.argv[3:]
for i in range(0, len(pairs), 2):
    process(pairs[i], pairs[i + 1], semis, amount)
    print("ok", pairs[i + 1].rsplit("\\", 1)[-1], flush=True)
