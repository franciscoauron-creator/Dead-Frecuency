# Dedos de Mikel: dónde está cada articulación y cómo se dobla, medido sobre la piel de su mano de Meshy (la recta, sin cerrar).
# Lo usan mikel_brazos.py (la mano de la linterna del juego) e intro2_figuras.py (las manos de la intro).
# Antes los dedos se separaban por su posición a lo ancho y se confundían (los huesos del meñique y del anular iban al mismo dedo y los del
# pulgar acababan en el índice): al cerrar la mano los dedos se aplastaban y salía un pico. Ahora se buscan las cinco yemas sobre la piel.
import numpy as np, heapq, math
ORDEN = ('indice', 'corazon', 'anular', 'menique', 'pulgar')
# distancia desde la yema a cada articulación: nudillo, media y última (m)
ART = {'indice': (.080, .046, .0235), 'corazon': (.086, .050, .0250), 'anular': (.081, .0465, .0240), 'menique': (.066, .0365, .0200), 'pulgar': (.088, .054, .0270)}
def suave(x): x = np.clip(x, 0, 1); return x * x * (3 - 2 * x)
def rot(eje, a):
    x, y, z = eje / np.linalg.norm(eje); K = np.array([[0, -z, y], [z, 0, -x], [-y, x, 0]]); a = np.asarray(a, float)[..., None, None]
    return np.eye(3) + np.sin(a) * K + (1 - np.cos(a)) * (K @ K)
class Dedos:
    def __init__(s, co, aristas, muneca, dedos, palma):      # muneca: un punto de ella; dedos y palma: hacia dónde van y hacia dónde mira
        s.co = np.array(co, float); s.n = len(s.co); palma = np.array(palma, float); palma /= np.linalg.norm(palma); s.palma = palma; ad = [[] for _ in range(s.n)]
        for a, b in aristas: d = float(np.linalg.norm(s.co[a] - s.co[b])); ad[a].append((b, d)); ad[b].append((a, d))
        s.ad = ad; s.g = {}; s.J = {}; s.eje = {}; s.dir = {}
        M = np.array(muneca, float); ade = np.array(dedos, float); ade /= np.linalg.norm(ade); g0 = s.geo(int(np.argmin(np.linalg.norm(s.co - M, axis=1))), .40); ok = (g0 < 9) & ((s.co - M) @ ade > .05); top = []
        for i in np.argsort(-np.where(ok, g0, 0)):      # las yemas: los máximos de distancia a la muñeca por la piel (la manga no cuenta)
            if not ok[i] or len(top) == 4: break
            if any(g0[v] > g0[i] for v, _ in s.ad[i]) or any(np.linalg.norm(s.co[i] - s.co[j]) <= .016 for j in top): continue
            if g0[s.geo(int(i), .014) < 9].max() <= g0[i] + 1e-9: top.append(int(i))
        if len(top) != 4: raise RuntimeError('yemas encontradas: %d' % len(top))
        lado = np.cross(palma, ade); lado /= np.linalg.norm(lado); x = (s.co - M) @ lado; ix = sorted(top, key=lambda i: x[i])
        al = (s.co - M) @ ade; zona = (g0 < 9) & (al > .05) & (al < .12); a_, b_ = [x[zona].min(), x[zona].max()]      # el pulgar sobresale por un lado
        sg = 1 if b_ - x[ix[-1]] > x[ix[0]] - a_ else -1; ix = ix if sg > 0 else ix[::-1]; pul = int(np.argmax(np.where(zona, x * sg + .6 * al, -9)))
        for k, i in zip(('menique', 'anular', 'corazon', 'indice', 'pulgar'), ix + [pul]): s.g[k] = s.geo(int(i))
        s.yema = dict(zip(('menique', 'anular', 'corazon', 'indice', 'pulgar'), ix + [pul]))
        L = {k: ART[k][0] for k in ORDEN}; rel = np.stack([s.g[k] / L[k] for k in ORDEN]); s.due = rel.argmin(0); s.rel = rel; s.parte = {}
        for i, k in enumerate(ORDEN):
            otro = np.delete(rel, i, 0).min(0); mio = suave((otro - rel[i]) / .30 + .5); s.parte[k] = mio      # entre dedo y dedo, reparto suave
            cen = lambda d, a=.005: s.co[(np.abs(s.g[k] - d) < a) & (s.due == i)].mean(0); j = [cen(d) for d in ART[k]]; pun = s.co[s.g[k] < .004].mean(0)
            s.J[k] = [*j, pun]; s.dir[k] = [(b - a) / np.linalg.norm(b - a) for a, b in zip(s.J[k], s.J[k][1:])]; e = np.cross(s.dir[k][0], palma); s.eje[k] = e / np.linalg.norm(e)
    def geo(s, o, tope=.14):
        D = {o: 0.}; h = [(0., o)]
        while h:
            d, u = heapq.heappop(h)
            if d > D[u]: continue
            for v, w in s.ad[u]:
                if d + w < D.get(v, 9) and d + w < tope: D[v] = d + w; heapq.heappush(h, (d + w, v))
        return np.array([D.get(i, 9.) for i in range(s.n)])
    def media(s, f, n, m=None):      # suaviza un valor (o puntos) por la piel
        if not hasattr(s, 'ar'): ar = np.array([(i, v) for i in range(s.n) for v, _ in s.ad[i]]); s.ar = ar; s.gr = np.bincount(ar[:, 0], minlength=s.n).astype(float)
        f = f.copy()
        for _ in range(n):
            ac = np.zeros_like(f); np.add.at(ac, s.ar[:, 0], f[s.ar[:, 1]]); md = ac / (s.gr if f.ndim == 1 else s.gr[:, None]); f = (f + md) / 2 if m is None else f + (md - f) * (m if f.ndim == 1 else m[:, None])
        return f
    def frac(s, k):      # cuánto sigue cada vértice a cada una de las tres articulaciones (0-1, nunca más que la anterior)
        if not hasattr(s, '_f'): s._f = {}
        if k in s._f: return s._f[k]
        out = []; an = (.0135, .0078, .0065) if k != 'pulgar' else (.030, .0095, .0080); J, D = s.J[k], s.dir[k]; cerca = s.media((s.g[k] < ART[k][0] + (.045 if k == 'pulgar' else .030)).astype(float), 12)
        for q in range(3):
            t = D[q] if q == 0 else D[q - 1] + D[q]; t = t / np.linalg.norm(t); f = s.media(suave(((s.co - J[q]) @ t + an[q]) / (2 * an[q])) * s.parte[k] * cerca, 4); out.append(np.minimum(f, out[-1]) if out else f)
        s._f[k] = out; return out
    def dobla(s, ang, ejes=None, alisar=True):      # ang: dedo -> tres ángulos en grados; gira cada vértice su parte alrededor de la articulación (no aplasta)
        P = s.co.copy(); s.Jp = {k: [j.copy() for j in s.J[k]] for k in ORDEN}
        for k, a in ang.items():
            F = s.frac(k); E = [np.array(e, float) for e in (ejes or {}).get(k, (s.eje[k],) * 3)]
            for q in (2, 1, 0):      # de la punta a la base: así cada giro es alrededor del hueso todavía recto
                R = rot(E[q], np.radians(a[q]) * F[q]); P = np.einsum('nij,nj->ni', R, P - s.J[k][q]) + s.J[k][q]; R1 = rot(E[q], np.radians(a[q]))
                for m in range(q + 1, 4): s.Jp[k][m] = R1 @ (s.Jp[k][m] - s.J[k][q]) + s.J[k][q]
        return s.alisa(P, ang) if alisar else P
    def alisa(s, P, ang):      # alisa los pliegues sin encoger (un paso adelante y otro atrás)
        w = np.zeros(s.n)
        for k in ang: w = np.maximum(w, sum(4 * f * (1 - f) for f in s.frac(k)))
        w = s.media(np.clip(w * 1.5, 0, 1), 3)
        for _ in range(14 if s.n < 50000 else 40): P = s.media(P, 1, .50 * w); P = s.media(P, 1, -.52 * w)
        return P
    def pesos(s):      # hueso -> peso por vértice (para el esqueleto del juego)
        W = {}; mano = np.ones(s.n)
        for k in ORDEN:
            a, b, c = s.frac(k); W[k + '1'] = a - b; W[k + '2'] = b - c; W[k + '3'] = c; mano -= a
        return W, np.clip(mano, 0, 1)
def afina(ob, n=1):      # un nivel más de subdivisión en la mano recta: con los anillos tan separados, al doblar un dedo salían picos; la forma no cambia
    import bpy
    bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    m = ob.modifiers.new('fino', 'SUBSURF'); m.levels = m.render_levels = n; bpy.ops.object.modifier_move_to_index(modifier='fino', index=0); bpy.ops.object.modifier_apply(modifier='fino'); ob.data.shade_smooth()
