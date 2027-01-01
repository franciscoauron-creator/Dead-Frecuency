"""Pitido de sacar el walkie (sfx/walkie_saca.mp3), hecho por nosotros: dos tonos fijos que suben, 1500 y 1800 Hz.
El segundo está a la altura del pitido de guardarlo. Uso: python pitido_walkie.py salida.mp3 [otra.mp3 ...]"""
import subprocess, sys
import numpy as np

R = 44100
ARMONICOS = [(1, 1.0), (2, 0.05), (3, 0.14)]


def tono(hz, dur):
    t = np.arange(int(dur * R)) / R
    y = sum(a * np.sin(2 * np.pi * hz * k * t) for k, a in ARMONICOS)
    for n, sl in ((90, slice(None, 90)), (130, slice(-1, -131, -1))):   # bordes redondeados: sin chasquidos
        y[sl] *= 0.5 - 0.5 * np.cos(np.linspace(0, np.pi, n))
    return y


y = np.concatenate([tono(1500, 0.036), np.zeros(int(0.016 * R)), tono(1800, 0.042), np.zeros(int(0.06 * R))])
y *= 0.45 / abs(y).max()
for f in sys.argv[1:]:
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(R), "-ac", "1", "-i", "-", "-b:a", "192k", f],
                   input=y.astype("<f4").tobytes(), check=True)
