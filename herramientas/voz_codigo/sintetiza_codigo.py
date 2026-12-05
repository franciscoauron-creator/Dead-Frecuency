# Voz propia del «código de audiencia» (04-12-2026): sustituye a las voces de Windows (licencia dudosa para repartir).
# Sintetizador de formantes en cascada (estilo chip de voz de los 80, monótono y robótico), sin grabaciones de terceros.
# Uso (con el Python de Blender, que trae numpy):
#   blender.ps1 -b --factory-startup --python sintetiza_codigo.py -- <carpeta_salida>
# Escribe code_0..code_9, code_intro y code_repeat en WAV mono de 22050 Hz.
import sys, os, math, wave, struct
import numpy as np

SR = 22050
rng = np.random.default_rng(1983)

# Vocales (F1, F2, F3, ancho de banda base) — español peninsular, voz masculina.
V = {
    'a': (730, 1250, 2550), 'e': (460, 1850, 2550), 'i': (290, 2250, 2950),
    'o': (470, 880, 2450), 'u': (310, 760, 2350),
}
# Segmentos: (tipo, datos, duración en s)
#  V: vocal · N: nasal · R: vibrante simple · L: lateral · G: semivocal (hacia vocal) · B: aproximante sonora
#  F: fricativa sorda (banda, ganancia) · S: oclusiva sorda (frecuencia de explosión) · D: oclusiva sonora · P: pausa
def seg(kind, data=None, dur=0.08):
    return (kind, data, dur)

TH = ('F', (2800, 7500, 0.05))   # θ (z/c castellana): ruido ancho y suave
S_ = ('F', (4200, 8500, 0.12))   # s: sibilante
CH = ('F', (2300, 6000, 0.12))   # parte fricativa de ch

WORDS = {
    'cero':   [seg(*TH, 0.11), seg('V', 'e', 0.13), seg('R', None, 0.03), seg('V', 'o', 0.22)],
    'uno':    [seg('V', 'u', 0.13), seg('N', 'n', 0.07), seg('V', 'o', 0.22)],
    'dos':    [seg('D', 'd', 0.04), seg('V', 'o', 0.20), seg(*S_, 0.14)],
    'tres':   [seg('S', 4000, 0.05), seg('R', None, 0.03), seg('V', 'e', 0.18), seg(*S_, 0.14)],
    'cuatro': [seg('S', 1800, 0.06), seg('G', 'u', 0.05), seg('V', 'a', 0.15), seg('S', 4000, 0.06), seg('R', None, 0.03), seg('V', 'o', 0.20)],
    'cinco':  [seg(*TH, 0.11), seg('V', 'i', 0.11), seg('N', 'n', 0.06), seg('S', 1800, 0.06), seg('V', 'o', 0.20)],
    'seis':   [seg(*S_, 0.12), seg('V', 'e', 0.13), seg('G', 'i', 0.08), seg(*S_, 0.14)],
    'siete':  [seg(*S_, 0.12), seg('G', 'i', 0.05), seg('V', 'e', 0.14), seg('S', 4000, 0.06), seg('V', 'e', 0.18)],
    'ocho':   [seg('V', 'o', 0.15), seg('S', 2800, 0.05), seg(*CH, 0.09), seg('V', 'o', 0.20)],
    'nueve':  [seg('N', 'n', 0.06), seg('G', 'u', 0.05), seg('V', 'e', 0.14), seg('B', 'b', 0.05), seg('V', 'e', 0.18)],
    'codigo': [seg('S', 1800, 0.06), seg('V', 'o', 0.14), seg('B', 'd', 0.04), seg('V', 'i', 0.08), seg('B', 'g', 0.04), seg('V', 'o', 0.14)],
    'de':     [seg('D', 'd', 0.03), seg('V', 'e', 0.10)],
    'audiencia': [seg('V', 'a', 0.10), seg('G', 'u', 0.05), seg('B', 'd', 0.04), seg('G', 'i', 0.04), seg('V', 'e', 0.11), seg('N', 'n', 0.05),
                  seg(*TH, 0.09), seg('G', 'i', 0.04), seg('V', 'a', 0.18)],
    'repito': [seg('R', None, 0.05), seg('V', 'e', 0.10), seg('S', 900, 0.06), seg('V', 'i', 0.10), seg('S', 4000, 0.05), seg('V', 'o', 0.18)],
    '_':      [seg('P', None, 0.16)],
}
# Acento: palabra → índice del segmento tónico (sube el tono y la duración).
STRESS = {'cero': 1, 'uno': 0, 'dos': 1, 'tres': 2, 'cuatro': 2, 'cinco': 1, 'seis': 1, 'siete': 2, 'ocho': 0, 'nueve': 2,
          'codigo': 1, 'audiencia': 4, 'repito': 3}

def targets(kind, data):
    """Formantes y amplitud de voz objetivo de un segmento."""
    if kind == 'V': return V[data], 1.0
    if kind == 'G': return V[data], 0.75
    if kind == 'N': return (260, 1150, 2500), 0.33
    if kind == 'R': return (380, 1350, 2400), 0.30
    if kind == 'B': return ((300, 1000, 2400) if data == 'b' else (330, 1500, 2500) if data == 'd' else (320, 1250, 2350)), 0.42
    if kind == 'D': return (250, 1400, 2500), 0.25
    return None, 0.0

def build(words, f0=104.0):
    # 1) Lista de tramos con parámetros a 5 ms.
    frames = []  # (F1,F2,F3, voz, ruido, banda_ruido(lo,hi), f0)
    last_f = V['e']
    for w in words:
        segs = WORDS[w]
        st = STRESS.get(w, -1)
        for si, (kind, data, dur) in enumerate(segs):
            stressed = si == st
            d = dur * (1.25 if stressed else 1.0)
            n = max(1, int(d / 0.005))
            tf, va = targets(kind, data)
            for k in range(n):
                u = (k + 0.5) / n
                pitch = f0 * (1.12 if stressed else 1.0) * (1.0 - 0.06 * u)   # leve caída dentro de la sílaba
                if kind == 'P':
                    frames.append((last_f, 0.0, 0.0, None, f0)); continue
                if kind == 'F':
                    lo, hi, g = data if isinstance(data, tuple) else (3000, 7000, 0.3)
                    frames.append((last_f, 0.0, g, (lo, hi), pitch)); continue
                if kind == 'S':
                    burst = k >= (n * 2) // 3   # cierre en silencio y explosión al final
                    frames.append((last_f, 0.0, 0.14 if burst else 0.0, (data * 0.7, data * 1.6), pitch)); continue
                if kind == 'D':
                    frames.append((tf, 0.22 if k < n - 1 else 0.6, 0.15 if k == n - 1 else 0.0, (1500, 4000), pitch)); continue
                # sonoras: transición suave desde la anterior (primer 40 %)
                mix = min(1.0, u / 0.4) if kind in ('V', 'G') else 1.0
                f = tuple(last_f[j] + (tf[j] - last_f[j]) * mix for j in range(3))
                amp = va
                if kind == 'R': amp = 0.25 + 0.2 * abs(math.sin(math.pi * u))
                frames.append((f, amp, 0.0, None, pitch))
            if tf is not None: last_f = tf
    # 2) Síntesis muestra a muestra.
    hop = int(SR * 0.005)
    N = len(frames) * hop
    out = np.zeros(N, np.float64)
    # estado de 4 resonadores (F1..F3 + F4 fijo) y de dos filtros de ruido
    y1 = [0.0] * 4; y2 = [0.0] * 4
    phase = 0.0
    nz1 = nz2 = 0.0; nlp = 0.0; xprev = 0.0
    prev = frames[0]
    for fi, fr in enumerate(frames):
        F, va, na, band, pitch = fr
        Fp, vap, nap, _, pp = prev
        for s in range(hop):
            t = s / hop
            ff = [Fp[j] + (F[j] - Fp[j]) * t for j in range(3)] + [3500.0]
            vamp = vap + (va - vap) * t
            namp = nap + (na - nap) * t
            p = pp + (pitch - pp) * t
            # fuente glotal (Rosenberg simplificado) + un poco de aspiración
            phase += p / SR
            if phase >= 1.0: phase -= 1.0
            # KLGLOTT88: derivada del pulso glotal (abierta 60 % del periodo), cierre brusco = rica en armónicos
            oq = 0.6
            if phase < oq:
                tt = phase / oq
                dg = (2 * tt - 3 * tt * tt)   # derivada de t^2 - t^3
            else:
                dg = 0.0
            src = dg * vamp * 2.0 + rng.normal() * 0.015 * vamp
            x = src
            for j in range(4):
                fj = ff[j]; bw = (90.0, 110.0, 170.0, 250.0)[j]
                r = math.exp(-math.pi * bw / SR)
                c1 = 2 * r * math.cos(2 * math.pi * fj / SR); c2 = -r * r
                gain = 1 - c1 - c2
                yv = gain * x + c1 * y1[j] + c2 * y2[j]
                y2[j] = y1[j]; y1[j] = yv
                x = yv
            v = x   # la fuente ya es la derivada (radiación incluida)
            xprev = x
            # ruido de fricativas/explosiones: paso banda simple (dos polos) entre lo y hi
            nzv = 0.0
            if namp > 0.001 and band is not None:
                lo, hi = band
                w0 = rng.normal()
                a = math.exp(-2 * math.pi * lo / SR)
                nlp = a * nlp + (1 - a) * w0      # paso bajo a lo
                hp = w0 - nlp                    # paso alto a lo
                b = math.exp(-2 * math.pi * hi / SR)
                nz1 = b * nz1 + (1 - b) * hp     # paso bajo a hi
                nzv = nz1 * namp * 1.6
            out[fi * hop + s] = v * 0.9 + nzv
        prev = fr
    return out

def radio(y):
    """Chip de voz por la radio: paso banda 300-3400, saturación suave y un zumbido leve."""
    a = math.exp(-2 * math.pi * 300 / SR); lp = 0.0; o = np.zeros_like(y)
    b = math.exp(-2 * math.pi * 3400 / SR); l2 = 0.0
    for i, v in enumerate(y):
        lp = a * lp + (1 - a) * v; hp = v - lp
        l2 = b * l2 + (1 - b) * hp
        o[i] = l2
    o = o / (np.max(np.abs(o)) + 1e-9)
    o = np.tanh(o * 1.8) / np.tanh(1.8)
    t = np.arange(len(o)) / SR
    o = o * (0.92 + 0.08 * np.sin(2 * math.pi * 50 * t))
    # bit crush a 6 bits: sonido de chip de los 80
    o = np.round(o * 32) / 32
    fade = int(SR * 0.01)
    o[:fade] *= np.linspace(0, 1, fade); o[-fade:] *= np.linspace(1, 0, fade)
    return o * 0.89

def write(path, y):
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(b''.join(struct.pack('<h', int(max(-1, min(1, v)) * 32767)) for v in y))

def main():
    out = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else '.'
    os.makedirs(out, exist_ok=True)
    pad = np.zeros(int(SR * float(os.environ.get("DF_PAD", "0.06"))))
    jobs = {f'code_{i}': [w] for i, w in enumerate(['cero', 'uno', 'dos', 'tres', 'cuatro', 'cinco', 'seis', 'siete', 'ocho', 'nueve'])}
    jobs['code_intro'] = ['codigo', '_', 'de', 'audiencia']
    jobs['code_repeat'] = ['repito']
    for name, words in jobs.items():
        raw = np.concatenate([pad, build(words), pad])
        y = radio(raw) if os.environ.get("DF_CRUDO") != "1" else raw / (np.max(np.abs(raw)) + 1e-9) * 0.9
        write(os.path.join(out, name + '.wav'), y)
        print('OK', name, round(len(y) / SR, 2), 's')

main()
