# tomas:   python -I -B voces.py tomas [n] [clip...]   sintetiza tomas secas en ..\tomas (Piper no repite: guardarlas para poder rehacer)
# trata:   python -I -B voces.py trata [clip...]       pasa todas las tomas por la cadena → ..\cand\<clip>_tK.wav
import sys, os, re, glob; AQ = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQ)
from dsp import *; from guion import G
HI = 5000; EXP = .2; DR = .7     # techo de la cinta, puerta de ruido, saturación del micro
def pausa(quien, o): return .16 if o['ef'] > .3 else .26
def tomas(n, cs):
    sys.path.insert(0, os.path.join(RAIZ, r'herramientas\piper\lib')); from piper import PiperVoice, SynthesisConfig
    v = PiperVoice.load(os.path.join(RAIZ, r'herramientas\piper\voz\es_ES-sharvard-medium.onnx'))
    for c in cs:
        q, t, o = G[c]
        for i, f in enumerate(re.split(r'(?<=[.?!])\s+', t)):
            for k in range(n):
                kk = 2 ** (np.mean(o['tono']) / 12); rit = o['ritmo'] * (.96, 1, 1.05)[k // 3 % 3]
                y = np.concatenate([z.audio_float_array for z in v.synthesize(f, SynthesisConfig(speaker_id=0, length_scale=rit * kk, noise_scale=o['viv'][k % 3]))]).astype(float)
                graba(os.path.join(E, 'tomas', f'{c}_f{i}_t{k:02d}.wav'), y / np.abs(y).max() * .9, 22050)
        print(c, flush=True)
def seco(c, k):                                      # frases de una toma, con su tono; antes de rugosidad y cinta
    q, t, o = G[c]; tr = []; fs = sorted(glob.glob(os.path.join(E, 'tomas', f'{c}_f*_t{k:02d}.wav')))
    for i, p in enumerate(fs):
        x, sr = lee(p); x = recorta(sube(x, sr, SR), -44, .02, .05); x = dobla(x, o['tono'] if len(o['tono']) > 1 else o['tono'] * 2, o['form']); x = x / rms_voz(x) * .1
        if i: tr.append(np.zeros(int(pausa(q, o) * SR)))
        tr.append(x)
    return np.concatenate(tr)
def trata(c, k):
    q, t, o = G[c]; r = semilla(c); x = seco(c, k); e = o['ef']; lejos = o.get('lejos', 0)
    x = comprime(x, 2.2 + 5 * e, -18 - 8 * e, exp=EXP)
    if q == 'R':
        g = lambda f: campana(2500, 9 * e, .9)(f) * campana(170, 2.2 * (1 - e) - 7 * e, .9)(f) * campana(3000, -.5 * (1 - e), 1)(f)    # cerca del micro, menos brillo; al gritar, al revés
    else: g = lambda f: campana(3000, 3, .9)(f) * campana(170, -2, .9)(f)                                                          # claro y sonriente
    x = H(x, g); x = rugoso(x, o['rug'], r, o.get('rota', 0)) if o['rug'] and e <= .3 else x; x = x / np.abs(x).max()
    if e > .3: a = 1.2 + 2.6 * e * DR; b = .22 * e; x = np.tanh(a * x + b) - np.tanh(b); x = H(x, paso(110, 9000)); x = rugoso(x, o['rug'] * 2.3, r, o.get('rota', 0))                       # el micro satura, de forma asimétrica
    if lejos: x = H(x, paso(200, 2300, 2)); x = sala(x, .35, .2, r)
    else: x = sala(x, .2, .05, r)
    x = cinta(x, r, 1.3, hi=HI if not lejos else 3300); return nivel(recorta(x, -42, .035, .045), o['db'])
if __name__ == '__main__':
    a = sys.argv[2:]; n = int(a.pop(0)) if a and a[0].isdigit() else 9; cs = a or list(G)
    if sys.argv[1] == 'tomas': tomas(n, cs)
    if sys.argv[1] == 'trata':
        for c in cs:
            for p in sorted(glob.glob(os.path.join(E, 'tomas', c + '_f0_t*.wav'))): k = int(p[-6:-4]); graba(os.path.join(E, 'cand', f'{c}_t{k:02d}.wav'), trata(c, k))
            print(c, flush=True)
