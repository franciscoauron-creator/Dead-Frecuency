# Rehace los clips finales y la mezcla a partir de ..\tomas y elegidas.json (no llama a Piper).  python -I -B construye.py
import sys, os, json; AQ = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQ)
from dsp import *; from guion import G; from voces import trata; import efectos as ef
sys.path.insert(0, os.path.join(RAIZ, r'herramientas\sonido')); import sf
EL = json.load(open(os.path.join(AQ, 'elegidas.json'))); C = {c: trata(c, EL[c]) for c in G}
C.update(n8_em_golpe=ef.golpe(), **{k: lee(os.path.join(AUD, 'voice', k + '.wav'))[0] for k in ('n8_em_aplausos', 'n8_em_aplausos_iguales')}, n8_em_ruido=ef.ruido_cinta())
for c, x in C.items(): graba(os.path.join(E, 'clips', c + '.wav'), x)
# ---- mezcla: niveles tal cual salen de los clips, una sola ganancia al final
def ext(p): a, sr = sf.leer(os.path.join(AUD, p)); x = a.mean(1).astype(float); return x if sr == SR else sube(x, sr, SR)
def bucle(x, s, fe=.4): n = int(s * SR); y = np.resize(x, n).copy(); k = int(fe * SR); y[-k:] *= np.cos(np.linspace(0, np.pi / 2, k)); return y
M = np.zeros(125 * SR); marcas = []
def pon(x, t, g=1, n=''): i = int(t * SR); M[i:i + len(x)] += g * x; marcas.append((round(t, 2), round(t + len(x) / SR, 2), n)); return t + len(x) / SR
def voz(k, t): return pon(C[f'n8_em_{k:02d}'], t, 1, f'n8_em_{k:02d}')
t = voz(0, 1.0); t = voz(1, t + .7); t = voz(2, t + .45); t = voz(3, t + .8)
pon(bucle(C['n8_em_aplausos'], 4.6, 1.8), t + .15, .8, 'aplausos'); t += 5.2
t = voz(4, t); t = voz(5, t + .6); t = voz(6, t + .6); t = voz(7, t + .9); t = voz(8, t + .9)
t = voz(9, t + .8); t = voz(10, t + .35); t = voz(11, t + .12); t = voz(12, t + .3); t = voz(13, t + .05); t = voz(14, t + .15); t = voz(15, t + .3)
tg = t + .15; t = pon(C['n8_em_golpe'], tg, 1, 'golpe'); t = tg + 1.9
a = t; pon(bucle(C['n8_em_aplausos_iguales'], 11.5, 1.2), a, .6, 'aplausos iguales')
for i, (d, g) in enumerate(((.9, .35), (1.9, .45), (4.9, .5), (5.35, .4), (7.1, .5), (8.0, .45), (9.6, .4))):
    b = H(ext(rf'sfx\bang_{i % 3}.mp3'), paso(45, 420)); b = b / np.abs(b).max(); b = b[:int(1.6 * SR)] * np.cos(np.linspace(0, np.pi / 2, int(1.6 * SR))); pon(b, a + d, g, f'puerta {i % 3}')
m = ext(r'voice\n8_cinta_5.wav'); pon(m * db(-16.5) / rms_voz(m), a + 3.0, 1, 'Mikel (seco)')
t = voz(16, a + 12.0); fin = t; q = ext(r'voice\n8_respiracion.wav'); t = pon(q * db(-30) / rms_voz(q), t + .9, 1, 'respiración')
n = int((t + .3) * SR); M = M[:n]; f = bucle(C['n8_em_ruido'], (fin + .8), .5); f[:SR // 2] *= np.linspace(0, 1, SR // 2); M[:len(f)] += f
p = np.abs(M).max(); M *= min(1, db(-1.2) / p); graba(os.path.join(E, 'noche8_emision_completa.wav'), M)
print('mezcla %.1f s, pico previo %.1f dB' % (n / SR, dB(p))); [print('  %6.2f - %6.2f  %s' % z) for z in marcas]
