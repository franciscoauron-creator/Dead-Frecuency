# Volumen de los sustos (31-12, fran: «que suenen mucho más fuerte»): compresor, saturación y limitador hasta casi el máximo, sin recortar.
import numpy as np
R = 44100
def fuerte(z, empuje=1.9, techo=.97):
    n = 1323; k = np.ones(n) / n
    e = np.sqrt(np.convolve(z ** 2, k, 'same')) + 1e-6; top = e.max()
    z = z / e * top * (e / top) ** .45                                    # compresor: lo flojo se acerca a lo fuerte
    z = np.tanh(z / top * .8 * empuje)                                    # saturación: más densidad
    m = 220; p = np.lib.stride_tricks.sliding_window_view(np.pad(abs(z), m), 2 * m + 1).max(1)
    g = np.minimum(1, .8 / np.maximum(p, 1e-6)); h = np.hanning(m); g = np.convolve(np.pad(g, m, 'edge'), h / h.sum(), 'same')[m:-m]
    z = z * g; z[-4410:] *= np.linspace(1, 0, 4410); z[:44] *= np.linspace(0, 1, 44)
    return z * techo / abs(z).max()
