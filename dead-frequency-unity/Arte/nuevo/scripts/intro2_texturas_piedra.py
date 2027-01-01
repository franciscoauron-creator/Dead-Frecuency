# Muro de piedra de la iglesia (1-1-2027): hiladas desiguales con juntas de cal, hecho con numpy. Casa por los cuatro bordes; 2,4 m de lado.
# blender -b --python intro2_texturas_piedra.py -- <carpeta de salida>
import os, sys
_s = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'intro2_texturas.py'), encoding='utf-8').read().split('# ---- azulejo')[0]; exec(compile(_s, 'base', 'exec'))
N = 2048; M = 2.4; y, x = np.mgrid[0:N, 0:N] / N * M; wx, wy = (ruido(N, 10, 4) - .5) * .035, (ruido(N, 10, 4) - .5) * .035
hs = []; 
while sum(hs) < M - .2: hs.append(rng.uniform(.17, .31))
hs = np.array(hs) * M / sum(hs); ys = np.r_[0, np.cumsum(hs)]; yy = (y + wy) % M; fila = np.clip(np.searchsorted(ys, yy, 'right') - 1, 0, len(hs) - 1)
col = np.zeros((N, N, 3)); dist = np.zeros((N, N)); alt = np.zeros((N, N)); grano, gr2, man = ruido(N, 90, 3), ruido(N, 24, 5), ruido(N, 5, 6)
for k in range(len(hs)):
    ws = []
    while sum(ws) < M - .25: ws.append(rng.uniform(.24, .62))
    ws = np.array(ws) * M / sum(ws); xs = np.r_[0, np.cumsum(ws)]; off = rng.uniform(0, M); xx = (x + wx + off) % M; c = np.clip(np.searchsorted(xs, xx, 'right') - 1, 0, len(ws) - 1); s = fila == k
    dx = np.minimum(xx - xs[c], xs[c + 1] - xx); dy = np.minimum(yy - ys[k], ys[k + 1] - yy); r_ = .035; q = np.maximum(r_ - dx, 0), np.maximum(r_ - dy, 0); d = np.minimum(np.minimum(dx, dy), r_ - np.hypot(*q)); dist[s] = d[s]
    tonos = np.array([(C(168, 150, 122), C(150, 136, 114), C(182, 160, 126), C(138, 128, 112), C(160, 138, 108))[rng.integers(5)] * rng.uniform(.93, 1.05) for _ in ws]); col[s] = tonos[c][s]; alt[s] = rng.uniform(.75, 1, len(ws))[c][s]
col *= (.78 + .30 * gr2 + .16 * grano)[..., None]; ju = sm(.006, .017, dist + (gr2 - .5) * .012); cal = np.ones((N, N, 3)) * C(150, 140, 122) * (.72 + .36 * grano)[..., None]
col = cal * (1 - ju[..., None]) + col * ju[..., None]; col *= (1 - .34 * sm(.50, .78, man))[..., None]; col = mez(col, C(104, 104, 74), .30 * sm(.58, .78, ruido(N, 8, 6)))
guarda('sillar', col); guarda('sillar_h', ju * (.45 + .35 * alt + .20 * sm(.0, .06, dist)) * (.80 + .35 * gr2), False); guarda('sillar_r', .80 + .15 * grano, False)
