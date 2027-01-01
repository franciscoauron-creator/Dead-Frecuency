# Medidas y comprobaciones de los clips finales
import sys, os, json, wave, glob; AQ = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQ)
from dsp import *; from guion import G; from voces import seco
EL = json.load(open(os.path.join(AQ, 'elegidas.json')))
for p in sorted(glob.glob(os.path.join(E, 'clips', '*.wav'))) + [os.path.join(E, 'noche8_emision_completa.wav')]:
    c = os.path.basename(p)[:-4]
    with wave.open(p) as w: ok = (w.getnchannels(), w.getsampwidth(), w.getframerate()) == (1, 2, 44100)
    x, _ = lee(p); s = f'{c:26s} {len(x)/SR:6.2f}s fmt {"ok" if ok else "MAL"} pico {dB(np.abs(x).max()):5.1f} rms_total {dB(x.std()):6.1f}'
    if c in G:
        n = 220; e = np.sqrt(np.convolve(x ** 2, np.ones(n) / n, 'same')); a = np.where(e > e.max() * db(-38))[0]; f = tonos(seco(c, EL[c])); f = f[np.isfinite(f)]
        s += f' | {G[c][0]} toma {EL[c]:02d} rms_voz {dB(rms_voz(x)):5.1f} centroide {centroide(x):5.0f} F0 med {np.median(f):4.0f} p90 {np.percentile(f, 90):4.0f} Hz | silencios {a[0]/SR*1000:3.0f}/{(len(x)-a[-1])/SR*1000:3.0f} ms extremos {abs(x[0]):.4f}/{abs(x[-1]):.4f}'
    elif c.startswith('n8_em') and 'golpe' not in c:
        d = np.abs(np.diff(x)); s += f' | junta: salto {abs(x[0]-x[-1]):.5f}, p99 de salto interno {np.percentile(d, 99):.5f}'
    if 'iguales' in c: q = x.reshape(6, -1); s += f' diferencia máx entre palmadas {np.abs(q - q[0]).max():.5f}'
    print(s)
print('\nR., de menos a más (F0 en seco, antes de la aspereza; lo demás, en el clip final)')
for c in ('n8_em_01', 'n8_em_03', 'n8_em_05', 'n8_em_09', 'n8_em_11', 'n8_em_13', 'n8_em_14'):
    x, _ = lee(os.path.join(E, 'clips', c + '.wav')); f = tonos(seco(c, EL[c])); S = np.abs(np.fft.rfft(x)) ** 2; q = np.fft.rfftfreq(len(x), 1 / SR); b = lambda a, z: S[(q >= a) & (q < z)].sum()
    h = np.abs(H(x, paso(700, 5000))); en = H(h, lambda f: 1 / np.sqrt(1 + (f / 200) ** 8))[::100]; n = 44; u = en > .25 * np.percentile(en, 95); m = en - np.convolve(en, np.ones(n) / n, 'same'); X = np.fft.rfft(m * u); w = np.fft.rfftfreq(len(m), 100 / SR)
    rug = np.sqrt((np.abs(X[(w > 30) & (w < 95)]) ** 2).sum() * 2) / len(m) / en[u].mean()
    print(f'{c}  RMS {dB(rms_voz(x)):5.1f}  sonoridad {dB(sonoridad(x)):5.1f}  centroide {centroide(x):4.0f}  1,5-4k/100-600 {10*np.log10(b(1500,4000)/b(100,600)):5.1f} dB  F0 med {np.nanmedian(f):3.0f} p90 {np.nanpercentile(f,90):3.0f}  modulación 30-95 Hz {rug:.2f}  cresta {dB(np.abs(x).max())-dB(rms_voz(x)):.1f}')
F = {w: np.concatenate([(lambda v: v[np.isfinite(v)])(tonos(seco(c, EL[c]))) for c in G if G[c][0] == w and G[c][2]['ef'] == 0]) for w in 'LR'}
print('F0 mediana hablando normal: Locutor %.0f Hz, R. %.0f Hz → %.1f semitonos' % (np.median(F['L']), np.median(F['R']), 12 * np.log2(np.median(F['L']) / np.median(F['R']))))
