# La cinta de Irene llorando (noche 8, TOMA_47): Piper da la voz limpia y aquí se le añade el llanto: temblor de tono y de volumen,
# finales de frase que se quiebran, aire en la voz, inspiraciones a golpes y algún sorbido. Todo hecho en este PC.
# uso: python irene.py <salida> [tomas]        (después se elige con historia_elige.ps1 o de oído)
import sys, os, wave, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import decir as d
v = d.PiperVoice.load(os.path.join(d.PIPER, 'voz', 'es_ES-sharvard-medium.onnx')); d.SR = SR = v.config.sample_rate
# (texto, ritmo, tono, llanto 0..1) o un ruido: 'aire' = inspiración temblorosa, 'sorbo', o segundos de silencio
G = {
 'n8_irene_0': ['aire', ('Mamá.', 1.35, 1.2, .8), .55, ('Mamá, perdóname.', 1.2, .8, .9), 'aire', ('Papá, perdóname tú también.', 1.15, .3, .8), 'sorbo'],
 'n8_irene_1': [('No.', 1.3, .2, .5), .25, ('No estoy bien.', 1.2, .4, .75), 'aire', ('¿Cómo voy a estar bien, si me marcho sin decíroslo a la cara?', 1.12, .9, .9)],
 'n8_irene_2': ['sorbo', ('No me busquéis excusas, que no las tengo.', 1.18, -.2, .6)],
 'n8_irene_3': ['aire', ('Y a Mikel.', 1.35, .5, .9), .7, ('Decidle que lo siento.', 1.2, .3, .85), 'aire', ('Que no me espere despierto.', 1.25, -.4, .7), .3, 'sorbo'],
}
def suave(r, n, hz): k = max(4, int(n / SR * hz) + 3); return np.interp(np.linspace(0, k - 1, n), np.arange(k), r.normal(0, 1, k))
def aire(r):                                       # se coge aire a golpes, con la garganta cerrada
    n = int(SR * r.uniform(.55, .75)); t = np.arange(n) / SR; g = np.clip(np.sin(2 * np.pi * (5.2 * t + .9 * t * t)) * .5 + .6, .08, 1) * np.clip(np.sin(np.pi * t / t[-1]), 0, 1) ** .7
    x = d.banda(r.normal(0, 1, n), 700, 4200) + .5 * d.banda(r.normal(0, 1, n), 1500, 2600); return .16 * x / np.abs(x).max() * g
def sorbo(r):
    n = int(SR * .28); t = np.arange(n) / SR; x = d.banda(r.normal(0, 1, n), 1200, 5200); return .15 * x / np.abs(x).max() * np.exp(-((t - .13) / .07) ** 2)
def llora(x, q, r):
    n = len(x); t = np.arange(n) / SR; fin = np.clip((t / t[-1] - .55) / .45, 0, 1)
    f = 5.6 + .7 * suave(r, n, 1.5); fase = 2 * np.pi * np.cumsum(f) / SR; fuerza = q * (.45 + .55 * fin) * np.clip(.8 + .4 * suave(r, n, 2.2), .2, 1.4)
    semis = fuerza * (.38 * np.sin(fase) + .35 * suave(r, n, 9)) + q * (.9 * fin * suave(r, n, 2) - .8 * fin ** 2)   # el tono tiembla y al final se rompe
    pos = np.cumsum(2 ** (semis / 12)); y = np.interp(pos * (n - 1) / pos[-1], np.arange(n), x)
    env = np.abs(y); k = int(.02 * SR); env = np.convolve(env, np.ones(k) / k, 'same')
    y *= 1 - .3 * fuerza * (.5 + .5 * np.sin(fase + 1.1)); soplo = d.banda(r.normal(0, 1, n), 1400, 6000); y = y * (1 - .2 * q * fin) + soplo / np.abs(soplo).max() * env * .24 * q * (.4 + fin)
    return y
os.makedirs(os.path.join(sys.argv[1], 'voice'), exist_ok=True)
for n, partes in G.items():
    for k in range(int(sys.argv[2]) if len(sys.argv) > 2 else 6):
        r = np.random.default_rng(100 * k + len(n) + ord(n[-1])); tr = []
        for p in partes:
            if p == 'aire': tr += [np.zeros(int(.12 * SR)), aire(r), np.zeros(int(.07 * SR))]
            elif p == 'sorbo': tr += [np.zeros(int(.2 * SR)), sorbo(r), np.zeros(int(.12 * SR))]
            elif isinstance(p, float): tr.append(np.zeros(int(p * SR)))
            else:
                o = d.opciones(['--voz', 'F', '--ritmo', str(p[1]), '--tono', str(p[2]), '--pausa', '0.03', '--viveza', '0.8']); y = d.di(v, p[0], o); tr.append(llora(y, p[3], r) * (.95 - .2 * p[3] * r.uniform(0, 1)))
        x = np.concatenate(tr); s = int(.055 * SR); h = x.copy(); h[s:] += .07 * x[:-s]; h[2 * s:] += .03 * x[:-2 * s]          # micro abierto, lejos, en una sala vacía
        x = d.casete(d.banda(h, 130, 7000), .1); x = np.concatenate([x * .8, np.zeros(int(.25 * SR))]); 
        with wave.open(os.path.join(sys.argv[1], 'voice', f'{n}_t{k}.wav'), 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())
    print(n, f'{len(x)/SR:.1f} s', flush=True)
