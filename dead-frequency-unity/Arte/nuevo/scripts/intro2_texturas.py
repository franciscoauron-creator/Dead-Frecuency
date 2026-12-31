# Texturas propias de la intro nueva (31-12-2026), hechas con numpy: azulejo pintado, hule de cuadros vichy, visillo de encaje y enea.
# blender -b --python intro2_texturas.py -- <carpeta de salida>
import bpy, sys, os, numpy as np
OUT = sys.argv[-1]; os.makedirs(OUT, exist_ok=True); rng = np.random.default_rng(7)
def guarda(n, a, color=True):
    a = np.clip(a, 0, 1); a = np.dstack([a] * 3) if a.ndim == 2 else a; h, w = a.shape[:2]
    if a.shape[2] == 3: a = np.dstack([a, np.ones((h, w))])
    im = bpy.data.images.new(n, w, h, alpha=True, float_buffer=False); im.colorspace_settings.name = 'sRGB' if color else 'Non-Color'; im.pixels.foreach_set(a[::-1].astype('f').ravel()); im.filepath_raw = os.path.join(OUT, n + '.png'); im.file_format = 'PNG'; im.save(); print(n, w, h)
def ruido(n, c, oct=5, g=.55):       # ruido suave que casa por los bordes
    s = np.zeros((n, n)); amp = tot = 0; amp = 1.
    for k in range(oct):
        m = min(n, c * 2 ** k); r = rng.random((m, m)); x = np.arange(n) * m / n; i = x.astype(int); f = x - i; f = f * f * (3 - 2 * f); j = (i + 1) % m
        a = r[np.ix_(i, i)] * (1 - f)[None] + r[np.ix_(i, j)] * f[None]; b = r[np.ix_(j, i)] * (1 - f)[None] + r[np.ix_(j, j)] * f[None]; s += amp * (a * (1 - f)[:, None] + b * f[:, None]); tot += amp; amp *= g
    return s / tot
sm = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1)); mez = lambda a, b, k: a * (1 - k[..., None]) + np.array(b) * k[..., None]
C = lambda *c: np.array(c) / 255.

# ---- azulejo: 8 x 8 piezas de 15 cm (1,2 m); dibujo pintado a mano en azul y ocre sobre crema
N, K = 2048, 8; P = N // K; y, x = np.mgrid[0:P, 0:P] / P; u, v = x - .5, y - .5; r = np.hypot(u, v); th = np.arctan2(v, u)
color = np.zeros((N, N, 3)); alto = np.zeros((N, N)); rug = np.zeros((N, N)); tr = ruido(P, 6, 4)
borde = np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y))
for j in range(K):
    for i in range(K):
        w = .010 * (ruido(P, 3, 3) - .5); rr = r + w; e = .008
        c = np.ones((P, P, 3)) * C(226, 214, 186) * (1 + rng.normal(0, .018)); az, oc = C(62, 88, 122), C(168, 112, 58); tinta = .72 + .5 * (tr - .5)
        flor = sm(.0, e * 1.6, .165 + .055 * np.cos(4 * th) - rr); cen = sm(0, e, .045 - rr); hoja = sm(0, e * 1.5, .085 * np.abs(np.cos(2 * th + np.pi / 2)) ** 3 - np.abs(rr - .27) * 1.1)
        esq = np.hypot(np.minimum(x, 1 - x), np.minimum(y, 1 - y)) + w; arc = sm(0, e, .020 - np.abs(esq - .30)); arc2 = sm(0, e * .7, .006 - np.abs(esq - .245)); pto = sm(0, e, .10 - esq); aro = sm(0, e * .8, .009 - np.abs(rr - .115 - .035 * np.cos(4 * th)))
        c = mez(c, az, flor * tinta * .9); c = mez(c, C(232, 222, 196), aro * .9); c = mez(c, oc, cen * .9); c = mez(c, oc, hoja * tinta * .85); c = mez(c, az, arc * tinta * .85); c = mez(c, oc, arc2 * tinta * .8); c = mez(c, az, pto * tinta * .8)
        cra = np.abs(ruido(P, 14, 2) - .5); c = mez(c, C(120, 98, 70), sm(.010, .0, cra) * .10 * (rng.random() < .5))
        bi = sm(.012, .030, borde); lech = sm(.010, .016, borde); g = mez(np.ones((P, P, 3)) * C(150, 136, 112) * (.75 + .5 * ruido(P, 10, 3))[..., None], (0, 0, 0), np.zeros((P, P))); c = g * (1 - lech[..., None]) + c * lech[..., None]
        s = np.s_[j * P:(j + 1) * P, i * P:(i + 1) * P]; color[s] = c; ix, iy = rng.normal(0, .06, 2); alto[s] = lech * (.55 + .35 * bi + ix * u + iy * v + .05 * (ruido(P, 4, 3) - .5)); rug[s] = .85 - .68 * lech + .10 * ruido(P, 8, 3)
suc = ruido(N, 5, 6); color *= (1 - .16 * sm(.5, .8, suc))[..., None]; rug += .18 * sm(.5, .75, suc)
guarda('azulejo', color); guarda('azulejo_h', alto, False); guarda('azulejo_r', rug, False)

# ---- hule: cuadro vichy rojo de 2,5 cm con el brillo gastado y las marcas de haber estado doblado (1 m)
N = 2048; y, x = np.mgrid[0:N, 0:N] / N; f = lambda t: sm(-.10, .10, np.sin(2 * np.pi * 20 * t)); a, b = f(x), f(y); tr = .5 + .5 * np.sin(2 * np.pi * 400 * (x + y))
k = (a + b) / 2; medio = (np.abs(a - b)); base = np.ones((N, N, 3)) * C(233, 224, 204); c = mez(base, C(176, 38, 34), np.clip(a * b + medio * (.42 + .16 * tr), 0, 1)); m = ruido(N, 4, 7); c *= (1 - .10 * sm(.45, .75, m))[..., None]; c = mez(c, C(214, 176, 140), .10 * sm(.55, .8, ruido(N, 7, 6)))
pl = np.zeros((N, N))
for q in (.18, .52, .86): pl += np.exp(-((x - q - .002 * np.sin(9 * y)) / .0035) ** 2) + np.exp(-((y - q - .002 * np.sin(7 * x)) / .0035) ** 2)
c = mez(c, C(240, 228, 208), np.clip(pl, 0, 1) * .16); guarda('hule', c); guarda('hule_h', .45 + .22 * pl * .5 + .25 * ruido(N, 6, 4) + .018 * tr, False); guarda('hule_r', .24 + .30 * sm(.4, .75, ruido(N, 5, 6)) + .1 * np.clip(pl, 0, 1), False)

# ---- visillo de encaje (con alfa): malla fina, ramitos y cenefa abajo (0,6 x 1 m)
W, H = 1024, 1536; y, x = np.mgrid[0:H, 0:W]; X, Y = x / W * .6, y / H; hil = np.maximum(np.abs(np.sin(np.pi * X / .0024)), np.abs(np.sin(np.pi * Y / .0024))); al = .30 + .34 * sm(.75, 1, hil)
def ramo(cx, cy, e):
    r = np.hypot(X - cx, Y - cy) / e; t = np.arctan2(Y - cy, X - cx); return sm(0, .15, .62 + .30 * np.cos(5 * t) - r)
for j in range(9):
    for i in range(6): al = np.maximum(al, .92 * ramo(.05 + i * .1 + .05 * (j % 2), .06 + j * .1, .017))
ce = np.zeros((H, W))
for i in range(13): ce = np.maximum(ce, ramo(.024 + i * .048, .945, .026))
al = np.maximum(al, .95 * ce); al = np.where(Y > .905, np.maximum(al, .55 + .3 * (np.sin(2 * np.pi * X / .048) * .5 + .5) * sm(.90, .93, Y)), al); al *= 1 - sm(0, .004, Y - (.978 + .012 * np.abs(np.sin(np.pi * X / .048))))
guarda('visillo', np.dstack([np.ones((H, W, 3)) * C(238, 230, 210), al]))

# ---- enea (asiento trenzado en cuatro triángulos)
N = 1024; y, x = np.mgrid[0:N, 0:N] / N; u, v = x - .5, y - .5; q = np.abs(u) > np.abs(v); t = np.where(q, v, u); d = np.where(q, np.abs(u), np.abs(v)); n_ = 34; fi = np.floor(d * 2 * n_); ce = np.abs((d * 2 * n_) % 1 - .5) * 2; tor = .5 + .5 * np.sin(2 * np.pi * (t * 46 + fi * .37)); pr = rng.random(400)[fi.astype(int) + 60 * q]
c = np.ones((N, N, 3)) * C(176, 138, 82) * (.72 + .45 * pr + .12 * tor)[..., None] * (1 - .55 * sm(.55, 1, ce))[..., None]; guarda('enea', c); guarda('enea_h', (1 - ce ** 2) * .8 + .15 * tor, False)
