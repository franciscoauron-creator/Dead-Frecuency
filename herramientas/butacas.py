# Butacas del Estudio A (1-1-2027, fran: «mejora las butacas»). Hechas aquí, sin Meshy.
#   blender -b -P butacas.py -- <carpeta> [cerca|variantes|fila|cuenta]   → fotos (fran las aprobó el 1-1-2027, para todas las noches).
#   blender -b -P butacas.py -- <carpeta> juego <sana|rajada|levantada|rota|remate>   → FBX con tres detalles y sus texturas horneadas
#   (base, normal y máscara HDRP: R metal, G oclusión, A suavidad). En Unity las pone DFButacas.cs.
# Cada butaca lleva su montante izquierdo; el de la derecha es el de la siguiente, y el último de cada tramo es «remate» (como en un teatro).
# Medidas de las de antes (st2_seats): 0,56 m entre butacas, 0,87 de alto, brazo a 0,68, asiento a 0,49. Mira hacia +y; origen en el suelo.
import bpy, bmesh, math, os, sys, random
import numpy as np
from mathutils import Vector as V, Matrix
from mathutils.geometry import tessellate_polygon

ARG = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = ARG[0] if ARG else '.'
QUE = ARG[1] if len(ARG) > 1 else 'cuenta'
RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'dead-frequency-unity', 'Assets', 'Textures', 'UV')
PASO, MEDIO = .56, .28
PIVOTE = V((0, -.135, .415))       # el eje del asiento abatible
MATS = ('terciopelo', 'madera', 'hierro', 'laton', 'espuma', 'muelle')
NIV = {0: dict(bu=40, bv=40, ax=30, ap=40, tubo=6, perf=60), 1: dict(bu=14, bv=14, ax=10, ap=20, tubo=4, perf=26), 2: dict(bu=5, bv=5, ax=3, ap=10, tubo=3, perf=12)}


class Malla:
    """Junta piezas en una sola malla, con material y «uso» (0 nuevo, 1 pelado) por vértice y «raja» (distancia al corte, m)."""
    def __init__(s): s.v, s.f, s.m, s.u, s.r, s.liso = [], [], [], [], [], []
    def pon(s, v, f, mat, uso=0., raja=1., liso=True, M=None):
        b = len(s.v); v = [V(p) for p in v]
        if M is not None: v = [M @ p for p in v]
        s.v += v; s.f += [tuple(i + b for i in q) for q in f]; s.m += [MATS.index(mat)] * len(f); s.liso += [liso] * len(f)
        s.u += list(uso) if hasattr(uso, '__len__') else [uso] * len(v); s.r += list(raja) if hasattr(raja, '__len__') else [raja] * len(v)
    def objeto(s, n, mats):
        me = bpy.data.meshes.new(n); me.from_pydata(s.v, [], s.f); [me.materials.append(mats[k]) for k in MATS]
        me.polygons.foreach_set('material_index', s.m); me.polygons.foreach_set('use_smooth', s.liso)
        for k, d in (('uso', s.u), ('raja', s.r)): me.attributes.new(k, 'FLOAT', 'POINT').data.foreach_set('value', d)
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
        me.set_sharp_from_angle(angle=math.radians(50)); return bpy.data.objects.new(n, me)


def rejilla(nu, nv, cierra=False):
    f = []
    for j in range(nv - 1):
        for i in range(nu if cierra else nu - 1): k = (i + 1) % nu; f.append((j * nu + i, j * nu + k, (j + 1) * nu + k, (j + 1) * nu + i))
    return f


def tubo(pts, r, lados, cerrado=False, aplasta=None):
    """Tubo por una línea de puntos; aplasta = (eje, factor) para relieves casi planos."""
    P = [V(p) for p in pts]; n = len(P); v = []; prev = None
    for i, p in enumerate(P):
        t = (P[(i + 1) % n] - P[i - 1]) if cerrado or 0 < i < n - 1 else (P[1] - P[0] if i == 0 else P[-1] - P[-2]); t.normalize()
        a = (prev - t * prev.dot(t)) if prev is not None else t.cross(V((1, 0, 0)) if abs(t.x) < .9 else V((0, 0, 1))); a.normalize(); prev = a; b = t.cross(a); rr = r[i] if hasattr(r, '__len__') else r
        for k in range(lados):
            w = 2 * math.pi * k / lados; d = a * math.cos(w) * rr + b * math.sin(w) * rr
            if aplasta: d[aplasta[0]] *= aplasta[1]
            v.append(p + d)
    f = rejilla(lados, n, True)
    if cerrado: f += [((n - 1) * lados + k, (n - 1) * lados + (k + 1) % lados, (k + 1) % lados, k) for k in range(lados)]
    else: f += [tuple(range(lados))[::-1], tuple((n - 1) * lados + k for k in range(lados))]
    return v, f


def disco(c, eje, r, alto, lados, panza=.35):
    """Cabeza de tornillo, botón o bisagra: cilindro corto con el canto matado."""
    e = V(eje).normalized(); a = e.orthogonal().normalized(); b = e.cross(a); v = []
    for h, k in ((0, 1), (alto * (1 - panza), 1), (alto, .72)): v += [V(c) + e * h + (a * math.cos(2 * math.pi * i / lados) + b * math.sin(2 * math.pi * i / lados)) * r * k for i in range(lados)]
    return v, rejilla(lados, 3, True) + [tuple(range(lados))[::-1], tuple(range(2 * lados, 3 * lados))]


def caja(a, b): return [(x, y, z) for z in (a[2], b[2]) for y in (a[1], b[1]) for x in (a[0], b[0])], [(0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)]


def suave(a, b, x): t = min(1, max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t)


# ------------------------------------------------ respaldo
BOT = [(x, z) for j, z in enumerate((.125, .215, .305, .395)) for x in ((-.15, -.05, .05, .15) if j % 2 == 0 else (-.10, 0, .10))]
LIN = [(a, b) for i, a in enumerate(BOT) for b in BOT[i + 1:] if abs(abs(a[0] - b[0]) - .05) < .001 and abs(abs(a[1] - b[1]) - .09) < .001]
ANCHO, ZB = .492, .375


def alto_resp(x): return .497 - .062 * abs(2 * x / ANCHO) ** 2.6            # copete arqueado


def eje_resp(x, h):
    """Punto del respaldo (detrás del acolchado): curvo hacia quien se sienta y echado para atrás."""
    return V((x, -.205 - h * .20 + .045 * (2 * x / ANCHO) ** 2, ZB + h * .98))


def bulto(x, h, H, roto=False):
    a = abs(2 * x / ANCHO); b = abs(2 * h / H - 1); p = .052 * (max(0, 1 - a ** 7) ** .5) * (max(0, 1 - b ** 7) ** .5); q = V((x, h)); borde = min(1, p / .045)
    for c in BOT:
        d = (q - V(c)).length; p -= .027 * math.exp(-(d / .023) ** 2) * borde
    for c, d in LIN:
        c, d = V(c), V(d); t = max(0, min(1, (q - c).dot(d - c) / (d - c).length_squared)); p -= .012 * math.exp(-((q - c.lerp(d, t)).length / .0095) ** 2) * borde
    for x0, z0, s in ((-.15, .125, -1), (-.05, .125, -1), (.05, .125, -1), (.15, .125, -1), (-.10, .395, 1), (0, .395, 1), (.10, .395, 1)):   # pliegues al borde
        if s * (h - z0) > 0: p -= .006 * math.exp(-((x - x0) / .008) ** 2) * borde
    return p


def raja_d(x, y, tray, ancho):
    """Distancia con signo a un corte en forma de ojal (negativa dentro)."""
    best = 1
    for a, b in zip(tray, tray[1:]):
        a, b = V(a), V(b); t = max(0, min(1, (V((x, y)) - a).dot(b - a) / (b - a).length_squared)); i = (tray.index(tuple(a[:])) if False else 0)
        best = min(best, (V((x, y)) - a.lerp(b, t)).length)
    L = V(tray[0]) - V(tray[-1]); m = (V(tray[0]) + V(tray[-1])) / 2; u = abs((V((x, y)) - m).dot(L.normalized())) / (L.length / 2)
    return best - ancho * max(0, 1 - u * u) ** .6


def respaldo(M, N, var, rnd):
    nu, nv = N['bu'] + 1, N['bv'] + 1; v, uso, raja = [], [], []; falta = {'rota': (1, 5, 9), 'rajada': (8,), 'levantada': ()}.get(var, ())
    for j in range(nv):
        for i in range(nu):
            x = (i / (nu - 1) - .5); x = math.copysign(abs(2 * x) ** .8, x) * ANCHO / 2; H = alto_resp(x); h = (j / (nv - 1)); h = (.5 + math.copysign(abs(2 * h - 1) ** .8, h - .5) / 2) * H
            p = bulto(x, h, H); p = p if nu > 20 else max(p, .014 * (0 < i < nu - 1 and 0 < j < nv - 1)); n = V((-.0 - .36 * x / ANCHO, 1, .2)).normalized(); r = 1.
            if var == 'rota':
                r = raja_d(x, h, ((-.06, .33), (.02, .27), (.05, .19), (.12, .13)), .016); p -= .020 * suave(.004, -.008, r) - .006 * math.exp(-((r - .006) / .006) ** 2)
            v.append(eje_resp(x, h) + n * p); raja.append(r)
            uso.append(.75 * suave(.10, .0, abs(h - H + .03)) + .45 * math.exp(-(x / .13) ** 2 - ((h - .27) / .13) ** 2) + .25 * suave(.2, .25, abs(x)))
    M.pon(v, rejilla(nu, nv), 'terciopelo', uso, raja)
    for k, (x, h) in enumerate(BOT):      # botones forrados (falta alguno)
        if k in falta or N['bu'] < 20: continue
        H = alto_resp(x); c = eje_resp(x, h) + V((-.36 * x / ANCHO, 1, .2)).normalized() * (bulto(x, h, H) + .001); M.pon(*disco(c, (-.36 * x / ANCHO, 1, .2), .0095, .006, 10, .6), 'terciopelo', .55)
    # marco de madera moldurada alrededor, y tablero de atrás
    n = N['perf']; cont = []
    for k in range(n):
        t = k / n * 4; s, q = int(t), t % 1; A = ANCHO / 2 + .006
        x, f = ((-A, q), (-A + 2 * A * q, 1), (A, 1 - q), (A - 2 * A * q, 0))[s]; H = alto_resp(max(-ANCHO / 2, min(ANCHO / 2, x))) + .008; cont.append(eje_resp(x, -.006 + f * (H + .006)) + V((0, .004, 0)))
    M.pon(*tubo(cont, .0135, N['tubo'] + 2, True), 'madera', .55)
    mu = max(3, N['bu'] // 4 + 1); mv = 3 if N['bu'] > 6 else 2; w = []
    for lado in (0, 1):
        for j in range(mv):
            for i in range(mu): x = (i / (mu - 1) - .5) * ANCHO; w.append(eje_resp(x, j / (mv - 1) * alto_resp(x)) + V((0, -.006 - .012 * lado, 0)))
    k = mu * mv; fs = rejilla(mu, mv); M.pon(w, [tuple(i + k for i in q)[::-1] for q in fs], 'madera', .3)
    if N['bu'] > 10:    # travesaño de atrás
        M.pon(*tubo([eje_resp(x, .09) + V((0, -.020, 0)) for x in np.linspace(-.25, .25, 7)], .010, N['tubo'], aplasta=(1, .7)), 'hierro', .4)


# ------------------------------------------------ asiento
def asiento(M, N, var, rnd):
    """En la posición de sentarse; «T» lo abate alrededor del eje."""
    n = N['ap']; prof = []; cy, cz = .052, .437; A, B = .214, .055        # perfil (y, z): canto de delante bien redondo, atrás más fino
    for k in range(n):
        w = 2 * math.pi * k / n; c, s = math.cos(w), math.sin(w); e = .42 if c > 0 else .30
        y = math.copysign(abs(c) ** e, c) * A; z = math.copysign(abs(s) ** (.55 if s > 0 else .28), s) * B; prof.append((cy + y, cz + z * (1 if s > 0 else .62) + .014 * suave(-.1, .2, y) - (.02 * suave(.1, .214, y) if s > 0 else 0)))
    nx = N['ax'] + 1; W = .242; v, uso, raja = [], [], []; cort = ((-.13, .02), (-.05, .045), (.03, .03), (.11, .075))
    for i in range(nx):
        t = i / (nx - 1) * 2 - 1; t = math.copysign(abs(t) ** .75, t); x = t * W; g = (1 - abs(t) ** 9) ** .5; enc = .030 * (1 - g)
        for y, z in prof:
            dy, dz = y - cy, z - cz; L = math.hypot(dy, dz) or 1; yy, zz = y - dy / L * enc, z - dz / L * enc; r = 1.; arriba = suave(.0, .035, dz)
            hund = .016 * math.exp(-(x / .13) ** 2 - ((y - .03) / .11) ** 2) * (1.5 if var in ('rajada', 'rota') else 1)
            cos = sum(math.exp(-((x - q) / .0065) ** 2) for q in (-.145, -.05, .05, .145)) * .0055 * g
            if var == 'rajada' and dz > 0: r = raja_d(x, y, cort, .024); hund += .026 * suave(.004, -.014, r) - .008 * math.exp(-((r - .007) / .006) ** 2)
            zz -= hund * arriba + cos * arriba; yy -= cos * suave(.17, .205, dy) * .9
            v.append(V((x, yy, zz))); raja.append(r); uso.append(min(1, .85 * suave(.13, .21, dy) * suave(-.03, .02, dz) + .6 * math.exp(-(x / .14) ** 2 - ((y - .04) / .12) ** 2) * arriba + .25 * suave(.8, 1, abs(t))))
    P = Malla(); P.pon(v, rejilla(n, nx, True) + [tuple(range(n))[::-1], tuple((nx - 1) * n + k for k in range(n))], 'terciopelo', uso, raja)
    if N['ax'] > 6:
        for s in (-1, 1):       # vivo cosido en los costados
            P.pon(*tubo([(s * (W - .004), cy + (y - cy) * .965, cz + (z - cz) * .93) for y, z in prof[::2 if N['ax'] < 20 else 1]], .0042, N['tubo'], True), 'terciopelo', .7)
    a, b = (-.222, -.12, .385), (.222, .235, .404); P.pon(*caja(a, b), 'madera', .5, liso=False)      # bandeja de debajo
    if N['ax'] > 6:
        for s in (-1, 1): P.pon(*caja((s * .246 - .005, -.16, .392), (s * .246 + .005, .07, .428)), 'hierro', .4, liso=False); P.pon(*disco((s * .251, PIVOTE.y, PIVOTE.z), (s, 0, 0), .021, .010, 14 if N['ax'] > 20 else 8), 'hierro', .7)
        P.pon(*tubo([(-.262, PIVOTE.y, PIVOTE.z), (.262, PIVOTE.y, PIVOTE.z)], .008, N['tubo']), 'hierro', .3)
    if var == 'rajada' and N['ax'] > 20:      # espuma que asoma por el corte, a trozos
        for k in range(26):
            t = rnd.random() * 3; i = int(t); p = V(cort[i]).lerp(V(cort[i + 1]), t - i); u = abs(t / 1.5 - 1); q = V((p.x + rnd.gauss(0, .006), p.y + rnd.gauss(0, .006), .4585 + .009 * (1 - u) + rnd.random() * .004)); miga(P, q, .006 + .008 * rnd.random() * (1.2 - u), rnd)
    T = Matrix.Identity(4); rad = math.radians
    if var == 'levantada': T = Matrix.Translation(PIVOTE) @ Matrix.Rotation(rad(74), 4, 'X') @ Matrix.Translation(-PIVOTE)
    if var == 'rota':           # se soltó del eje por la derecha y cuelga
        e = V((-.25, PIVOTE.y, PIVOTE.z)); T = Matrix.Translation(e) @ Matrix.Rotation(rad(17), 4, 'Y') @ Matrix.Rotation(rad(-15), 4, 'X') @ Matrix.Rotation(rad(-5), 4, 'Z') @ Matrix.Translation(-e)
    b0 = len(M.v); M.v += [T @ p for p in P.v]; M.f += [tuple(i + b0 for i in q) for q in P.f]; M.m += P.m; M.u += P.u; M.r += P.r; M.liso += P.liso


def miga(P, c, r, rnd):
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=1, radius=r)
    for q in bm.verts: q.co = V((q.co.x * 1.3, q.co.y, q.co.z * .8)) * (1 + rnd.uniform(-.35, .35))
    P.pon([V(c) + q.co for q in bm.verts], [tuple(q.index for q in f.verts) for f in bm.faces], 'espuma', rnd.random()); bm.free()


# ------------------------------------------------ montante de hierro fundido, con brazo de madera
SIL = [(-.255, 0), (.215, 0), (.222, .012), (.205, .026), (.135, .045), (.085, .085), (.062, .15), (.070, .22), (.115, .30), (.165, .37), (.200, .45), (.212, .53), (.222, .60), (.240, .640),
       (-.155, .640), (-.235, .745), (-.262, .760), (-.282, .745), (-.262, .66), (-.232, .56), (-.196, .46), (-.160, .36), (-.120, .27), (-.100, .19), (-.108, .12), (-.140, .07), (-.190, .042), (-.245, .026), (-.262, .012)]


def dentro(P, k):
    """La silueta metida k hacia dentro."""
    n = len(P); r = []
    for i in range(n):
        a, b, c = V(P[i - 1]), V(P[i]), V(P[(i + 1) % n]); d1, d2 = (b - a).normalized(), (c - b).normalized(); m = V((-d1.y - d2.y, d1.x + d2.x)); m = m / max(.35, m.length_squared / 2) if m.length > 1e-4 else V((0, 0)); r.append(b + m * k * min(1, .35 + b.y / .06))      # el pie es fino: se mete menos para no cruzarse
    return r


def voluta(c, r0, r1, a0, vueltas, n): return [(c[0] + (r0 + (r1 - r0) * t) * math.cos(a0 + vueltas * 2 * math.pi * t), c[1] + (r0 + (r1 - r0) * t) * math.sin(a0 + vueltas * 2 * math.pi * t)) for t in np.linspace(0, 1, n)]


def montante(M, N, x, var, rnd):
    fino = N['perf'] > 40; S = SIL if N['perf'] > 20 else SIL[::3]; e = .014; n = len(S); I = dentro(S, .010) if fino else None
    for s in (-1, 1):
        if fino:            # cerco alto y fondo hundido
            v = [(x + s * e, *p) for p in S] + [(x + s * e, *p) for p in I] + [(x + s * (e - .0055), *p) for p in dentro(S, .013)]; M.pon(v, rejilla(n, 3, True), 'hierro', [.8] * (2 * n) + [.15] * n, liso=False)
            q3 = dentro(S, .013); M.pon([(x + s * (e - .0055), *p) for p in q3], tessellate_polygon([[V((*p, 0)) for p in q3]]), 'hierro', .12, liso=False)
            X = x + s * (e - .004); R = []      # relieve: volutas, tallo y roseta
            R += [(voluta((.105, .545), .046, .007, -2.0, 1.6, 34), .0062), (voluta((-.085, .545), .046, .007, math.pi + 2.0, -1.6, 34), .0062), (voluta((.010, .375), .040, .007, .9, 1.5, 30), .0056), (voluta((-.018, .290), .030, .006, math.pi + .6, 1.4, 26), .005)]
            R += [([(-.020, .05 + .2 * t) for t in np.linspace(0, 1, 8)], .0058), ([(.015 + .05 * math.sin(t * 3.1), .60 - .17 * t) for t in np.linspace(0, 1, 10)], .005), ([(-.055 - .02 * math.sin(t * 3.1), .10 + .16 * t) for t in np.linspace(0, 1, 9)], .004)]
            for L, r in R: M.pon(*tubo([(X, *p) for p in L], [r * (1 - .45 * (i / (len(L) - 1))) for i in range(len(L))], 6, aplasta=(0, .9)), 'hierro', .75)
            M.pon(*disco((X, .012, .470), (s, 0, 0), .017, .007, 16), 'hierro', .8)
            for k in range(8): a = k * math.pi / 4; M.pon(*disco((X, .012 + .027 * math.cos(a), .470 + .027 * math.sin(a)), (s, 0, 0), .0095, .0055, 8, .8), 'hierro', .75)
        else: M.pon([(x + s * e, *p) for p in S], tessellate_polygon([[V((*p, 0)) for p in S]]), 'hierro', .35, liso=False)
    M.pon([(x + s * e, *p) for s in (-1, 1) for p in S], rejilla(n, 2, True), 'hierro', .6, liso=False)
    if N['perf'] > 20:      # pletina atornillada al suelo
        for y0, y1 in ((-.262, -.150), (.110, .222)):
            M.pon(*caja((x - .030, y0, 0), (x + .030, y1, .009)), 'hierro', .5, liso=False)
            for s in (-1, 1): M.pon(*disco((x + s * .0215, (y0 + y1) / 2, .009), (0, 0, 1), .0085, .007, 6, .25), 'hierro', .9, liso=False)
    # brazo: madera gastada, caída redonda delante
    L = []; nl = 12 if N['perf'] > 20 else 8; m = 15 if fino else 7 if N['perf'] > 20 else 4; us = []
    for i in range(m):
        t = i / (m - 1); y = -.150 + .435 * t; k = (1 - max(0, (t - .90) / .10) ** 2.4 * .62) * (1 - max(0, (.05 - t) / .05) ** 2 * .35); an = .0235 * (1 + .18 * suave(.55, .85, t) ) * k; al = .0185 * k
        for q in range(nl):
            w = 2 * math.pi * (q + .5) / nl; c, d = math.cos(w), math.sin(w); L.append((x + math.copysign(abs(c) ** .55, c) * an, y, .661 - .010 * suave(.8, 1, t) + math.copysign(abs(d) ** .6, d) * al)); us.append(.25 + .75 * suave(.2, .9, d) * suave(.15, .6, t))
    f = rejilla(nl, m, True) + [tuple(range(nl))[::-1], tuple((m - 1) * nl + q for q in range(nl))]
    if var == 'rota': # al brazo le falta el trozo de delante: canto astillado
        cut = 9 if fino else 4 if m == 7 else 3; L = L[:cut * nl]; us = us[:cut * nl]; L = [(a, b + (rnd.uniform(-.018, .03) if i >= (cut - 1) * nl else 0), c) for i, (a, b, c) in enumerate(L)]; f = rejilla(nl, cut, True) + [tuple(range(nl))[::-1], tuple((cut - 1) * nl + q for q in range(nl))]
    M.pon(L, f, 'madera', us)


def chapa(M, N):
    """Chapita ovalada del número, atornillada en el copete; el número va aparte (uno por butaca)."""
    if N['perf'] <= 20: return
    c = eje_resp(0, .497 + .008) + V((0, .018, .0)); k = 20 if N['perf'] > 40 else 10; v = [c + V((.026 * math.cos(2 * math.pi * i / k), h, .0135 * math.sin(2 * math.pi * i / k))) for h in (-.010, .0015) for i in range(k)]
    M.pon(v, rejilla(k, 2, True) + [tuple(range(k, 2 * k))], 'laton', .5, liso=False)
    for s in (-1, 1): M.pon(*disco(c + V((s * .0205, .0015, 0)), (0, 1, 0), .0022, .0015, 6), 'laton', 1)


def muelles(M, rnd):
    """Muelle que asoma por el asiento roto y espuma del respaldo."""
    for cx, cy, inc in ((.09, -.155, .5),): M.pon(*tubo([(cx + .016 * math.cos(t), cy + .016 * math.sin(t) - .05 * t / 31 * inc, .405 + .060 * t / 31) for t in np.linspace(0, 31, 70)], .0016, 5), 'muelle', .6)
    for k in range(22):
        t = rnd.random() * 3; i = int(t); C = ((-.06, .33), (.02, .27), (.05, .19), (.12, .13)); p = V(C[i]).lerp(V(C[i + 1]), t - i); u = abs(t / 1.5 - 1); miga(M, eje_resp(p.x + rnd.gauss(0, .004), p.y + rnd.gauss(0, .004)) + V((0, .030 + .010 * (1 - u), 0)), .005 + .006 * rnd.random(), rnd)


VARIANTES = ('sana', 'rajada', 'levantada', 'rota')


def butaca(var, niv, mats):
    rnd = random.Random(7 + VARIANTES.index(var)); M = Malla(); N = NIV[niv]; respaldo(M, N, var, rnd); asiento(M, N, var, rnd); montante(M, N, -MEDIO, var, rnd); chapa(M, N)
    if var == 'rota' and niv == 0: muelles(M, rnd)
    return M.objeto(f'butaca_{var}_L{niv}', mats)


def remate(niv, mats): M = Malla(); montante(M, NIV[niv], MEDIO, '', random.Random(3)); return M.objeto(f'butaca_remate_L{niv}', mats)


def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)


# ------------------------------------------------ materiales (luego se hornean a una sola textura por butaca)
def materiales():
    def nuevo(n):
        m = bpy.data.materials.new(n); m.use_nodes = True; t = m.node_tree; return m, t, t.nodes['Principled BSDF']
    def nodo(t, tipo, **k):
        n = t.nodes.new(tipo)
        for a, b in k.items():
            if a.startswith('_'): n.inputs[a[1:].replace('_', ' ')].default_value = b
            else: setattr(n, a, b)
        return n
    def img(t, f, esc, color, N=None):
        c = nodo(t, 'ShaderNodeTexCoord'); mp = nodo(t, 'ShaderNodeMapping'); mp.inputs['Scale'].default_value = (esc,) * 3; i = nodo(t, 'ShaderNodeTexImage', projection='BOX', projection_blend=.2); i.image = bpy.data.images.load(os.path.join(RAIZ, f), check_existing=True)
        if not color: i.image.colorspace_settings.name = 'Non-Color'
        t.links.new(c.outputs['Object'], mp.inputs[0]); t.links.new(mp.outputs[0], i.inputs[0]); return i.outputs[0]
    def atr(t, n): a = nodo(t, 'ShaderNodeAttribute', attribute_name=n); return a.outputs['Fac']
    def ruido(t, esc, det=6, dist=0.): c = nodo(t, 'ShaderNodeTexCoord'); n = nodo(t, 'ShaderNodeTexNoise', _Scale=esc, _Detail=det, _Distortion=dist); t.links.new(c.outputs['Object'], n.inputs['Vector']); return n.outputs['Fac'] if 'Fac' in n.outputs else n.outputs[0]
    def mat2(t, op, a, b, clamp=False):
        m = nodo(t, 'ShaderNodeMath', operation=op, use_clamp=clamp)
        for i, q in enumerate((a, b)):
            if isinstance(q, (int, float)): m.inputs[i].default_value = q
            else: t.links.new(q, m.inputs[i])
        return m.outputs[0]
    def rampa(t, f, a, b): r = nodo(t, 'ShaderNodeMapRange', interpolation_type='SMOOTHSTEP'); t.links.new(f, r.inputs[0]); r.inputs[1].default_value = a; r.inputs[2].default_value = b; return r.outputs[0]
    def mezcla(t, f, a, b, modo='MIX'):
        m = nodo(t, 'ShaderNodeMix', data_type='RGBA', blend_type=modo); ins = [i for i in m.inputs if i.type == 'RGBA']
        if isinstance(f, (int, float)): m.inputs[0].default_value = f
        else: t.links.new(f, m.inputs[0])
        for i, q in zip(ins, (a, b)):
            if isinstance(q, tuple): i.default_value = (*q, 1)
            else: t.links.new(q, i)
        return [o for o in m.outputs if o.type == 'RGBA'][0]
    def relieve(t, p, h, fuerza, dist): b = nodo(t, 'ShaderNodeBump', _Strength=fuerza, _Distance=dist); t.links.new(h, b.inputs['Height']); t.links.new(b.outputs[0], p.inputs['Normal'])
    R = {}
    m, t, p = nuevo('terciopelo'); R['terciopelo'] = m
    tela = img(t, 'velour_velvet/Diffuse.jpg', 2.2, True); u = atr(t, 'uso'); g = ruido(t, 9, 8, .6); f = ruido(t, 70, 5); pel = rampa(t, mat2(t, 'ADD', mat2(t, 'MULTIPLY', u, .75), mat2(t, 'MULTIPLY', g, .62)), .56, 1.02)
    base = mezcla(t, .72, tela, (.095, .006, .009)); base = mezcla(t, rampa(t, g, .45, .80), base, (.040, .003, .005)); base = mezcla(t, mat2(t, 'MULTIPLY', pel, mat2(t, 'ADD', .45, mat2(t, 'MULTIPLY', f, .7))), base, (.160, .068, .050))
    man = rampa(t, ruido(t, 4.3, 4, 1.2), .60, .70); base = mezcla(t, mat2(t, 'MULTIPLY', man, .35), base, (.030, .012, .010))
    rj = mat2(t, 'ADD', atr(t, 'raja'), mat2(t, 'MULTIPLY', mat2(t, 'SUBTRACT', ruido(t, 160, 3), .5), .012)); esp = rampa(t, rj, .0015, -.0015); hilo = rampa(t, rj, .0055, .001)
    base = mezcla(t, mat2(t, 'MULTIPLY', hilo, .6), base, (.30, .16, .12)); base = mezcla(t, esp, base, mezcla(t, rampa(t, f, .35, .7), (.20, .125, .045), (.47, .34, .15)))
    t.links.new(base, p.inputs['Base Color']); p.inputs['Roughness'].default_value = .92; p.inputs['Specular IOR Level'].default_value = .2; t.links.new(mat2(t, 'MULTIPLY', mat2(t, 'SUBTRACT', 1, mat2(t, 'MAXIMUM', pel, esp)), .30), p.inputs['Sheen Weight']); p.inputs['Sheen Tint'].default_value = (.75, .18, .16, 1); p.inputs['Sheen Roughness'].default_value = .38
    relieve(t, p, mat2(t, 'ADD', mat2(t, 'MULTIPLY', f, .5), mat2(t, 'MULTIPLY', ruido(t, 620, 2), .35)), .35, .0022)
    m, t, p = nuevo('madera'); R['madera'] = m
    v = img(t, 'dark_paneled_wood/Diffuse.jpg', 1.3, True); u = atr(t, 'uso'); c = nodo(t, 'ShaderNodeTexCoord'); mp = nodo(t, 'ShaderNodeMapping'); mp.inputs['Scale'].default_value = (60, 3.5, 60); t.links.new(c.outputs['Object'], mp.inputs[0]); ve = nodo(t, 'ShaderNodeTexNoise', _Scale=2.2, _Detail=7, _Distortion=.5); t.links.new(mp.outputs[0], ve.inputs['Vector']); ve = ve.outputs[0]
    g = ruido(t, 14, 7, .4); pel = rampa(t, mat2(t, 'ADD', mat2(t, 'MULTIPLY', u, .8), mat2(t, 'MULTIPLY', g, .55)), .68, .98); b = mezcla(t, .6, v, mezcla(t, ve, (.030, .012, .006), (.105, .045, .020))); b = mezcla(t, mat2(t, 'MULTIPLY', pel, .85), b, mezcla(t, ve, (.130, .078, .042), (.300, .195, .110)))
    t.links.new(b, p.inputs['Base Color']); t.links.new(mat2(t, 'ADD', .34, mat2(t, 'MULTIPLY', pel, .36)), p.inputs['Roughness']); relieve(t, p, mat2(t, 'ADD', mat2(t, 'MULTIPLY', ve, .6), mat2(t, 'MULTIPLY', pel, -.5)), .35, .0015)
    m, t, p = nuevo('hierro'); R['hierro'] = m
    u = atr(t, 'uso'); g = ruido(t, 22, 8, .3); f = ruido(t, 140, 5); can = rampa(t, mat2(t, 'ADD', mat2(t, 'MULTIPLY', u, .6), mat2(t, 'MULTIPLY', g, .7)), .74, .96); ox = rampa(t, ruido(t, 7, 9, .8), .52, .66)
    b = mezcla(t, rampa(t, g, .3, .7), (.012, .013, .013), (.030, .031, .029)); b = mezcla(t, mat2(t, 'MULTIPLY', ox, .75), b, mezcla(t, f, (.055, .020, .008), (.150, .058, .020))); b = mezcla(t, mat2(t, 'MULTIPLY', can, .7), b, (.20, .185, .165))
    t.links.new(b, p.inputs['Base Color']); t.links.new(mat2(t, 'MULTIPLY', can, .8), p.inputs['Metallic']); t.links.new(mat2(t, 'SUBTRACT', mat2(t, 'ADD', .50, mat2(t, 'MULTIPLY', ox, .35)), mat2(t, 'MULTIPLY', can, .15)), p.inputs['Roughness']); relieve(t, p, f, .30, .0025)
    m, t, p = nuevo('laton'); R['laton'] = m; g = ruido(t, 60, 6); t.links.new(mezcla(t, rampa(t, g, .35, .7), (.10, .065, .022), (.42, .30, .12)), p.inputs['Base Color']); p.inputs['Metallic'].default_value = .9; p.inputs['Roughness'].default_value = .42
    m, t, p = nuevo('espuma'); R['espuma'] = m; g = ruido(t, 180, 4); t.links.new(mezcla(t, g, (.24, .15, .055), (.58, .43, .20)), p.inputs['Base Color']); p.inputs['Roughness'].default_value = 1; relieve(t, p, g, .8, .003)
    m, t, p = nuevo('muelle'); R['muelle'] = m; p.inputs['Base Color'].default_value = (.20, .13, .09, 1); p.inputs['Metallic'].default_value = .8; p.inputs['Roughness'].default_value = .5
    m, t, p = nuevo('numero'); R['numero'] = m; p.inputs['Base Color'].default_value = (.010, .008, .006, 1); p.inputs['Roughness'].default_value = .7
    return R


# ------------------------------------------------ fotos
def numero(n, M, mats):
    cu = bpy.data.curves.new(f'n{n}', 'FONT'); cu.body = str(n); cu.size = .020; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'; cu.extrude = .0002; o = bpy.data.objects.new(f'n{n}', cu); cu.materials.append(mats['numero'])
    o.matrix_world = M @ Matrix.Translation(eje_resp(0, .505) + V((0, .0198, 0))) @ Matrix.Rotation(math.pi, 4, 'Z') @ Matrix.Rotation(math.pi / 2, 4, 'X'); bpy.context.scene.collection.objects.link(o)


def escena(w, h, muestras):
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = muestras; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.render.threads_mode = 'FIXED'; sc.render.threads = max(2, (os.cpu_count() or 8) // 5)
    sc.render.resolution_x, sc.render.resolution_y = w, h; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 92; sc.view_settings.view_transform = 'AgX'
    sc.world = bpy.data.worlds.new('w'); sc.world.use_nodes = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (.35, .42, .55, 1); sc.world.node_tree.nodes['Background'].inputs[1].default_value = .012
    return sc


def luz(sc, tipo, pos, hacia, fuerza, color, **k):
    l = bpy.data.lights.new('l', tipo); l.energy = fuerza; l.color = color; [setattr(l, a, b) for a, b in k.items()]; o = bpy.data.objects.new('l', l); o.location = pos; o.rotation_euler = (V(hacia) - V(pos)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)


def foto(sc, pos, hacia, campo, n):
    c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera = c; c.data.angle = math.radians(campo); c.location = pos; c.rotation_euler = (V(hacia) - V(pos)).to_track_quat('-Z', 'Y').to_euler(); c.data.clip_start = .02
    sc.render.filepath = os.path.join(OUT, n + '.jpg'); bpy.ops.render.render(write_still=True); print('[BUTACA] foto', n)


def suelo(sc, pared=None):
    def plano(n, a, b, c, d, col, r):
        me = bpy.data.meshes.new(n); me.from_pydata([a, b, c, d], [], [(0, 1, 2, 3)]); m = bpy.data.materials.new(n); m.use_nodes = True; t = m.node_tree; p = t.nodes['Principled BSDF']; p.inputs['Roughness'].default_value = r
        no = t.nodes.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = 60; no.inputs['Detail'].default_value = 8; ra = t.nodes.new('ShaderNodeValToRGB'); ra.color_ramp.elements[0].color = (*[q * .55 for q in col], 1); ra.color_ramp.elements[1].color = (*[q * 1.5 for q in col], 1); g = t.nodes.new('ShaderNodeTexCoord'); t.links.new(g.outputs['Object'], no.inputs['Vector']); t.links.new(no.outputs[0], ra.inputs[0]); t.links.new(ra.outputs[0], p.inputs['Base Color'])
        b_ = t.nodes.new('ShaderNodeBump'); b_.inputs['Strength'].default_value = .4; b_.inputs['Distance'].default_value = .004; t.links.new(no.outputs[0], b_.inputs['Height']); t.links.new(b_.outputs[0], p.inputs['Normal']); me.materials.append(m); sc.collection.objects.link(bpy.data.objects.new(n, me))
    plano('suelo', (-30, -30, 0), (30, -30, 0), (30, 30, 0), (-30, 30, 0), (.050, .030, .026), .95)
    if pared is not None: plano('pared', (-30, pared, 0), (30, pared, 0), (30, pared, 9), (-30, pared, 9), (.060, .052, .045), .9)



# ------------------------------------------------ para el juego
def png(f, a):
    import zlib, struct
    a = (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)[::-1]; h, w, c = a.shape; cru = np.concatenate([np.zeros((h, 1), np.uint8), a.reshape(h, -1)], 1).tobytes()
    def tr(k, d): return struct.pack('>I', len(d)) + k + d + struct.pack('>I', zlib.crc32(k + d))
    open(f, 'wb').write(b'\x89PNG\r\n\x1a\n' + tr(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, {3: 2, 4: 6}[c], 0, 0, 0)) + tr(b'IDAT', zlib.compress(cru, 6)) + tr(b'IEND', b''))


def rellena(a, falta):
    """Los huecos (donde el modelo sencillo no encontró nada del detallado) toman el color de alrededor, de lo más fino a lo más grueso."""
    niv = [(np.where(falta[..., None], 0, a), (~falta).astype(np.float32)[..., None])]
    while niv[-1][0].shape[0] > 1: c, w = niv[-1]; s = c.shape[0] // 2; f = lambda q: q.reshape(s, 2, s, 2, -1).sum((1, 3)); W = f(w); niv.append((f(c * w) / np.maximum(W, 1e-6), np.minimum(W, 1)))
    c = niv[-1][0]
    for a_, w in niv[-2::-1]: c = np.repeat(np.repeat(c, 2, 0), 2, 1); c = np.where(w > 0, a_, c)
    return c


def juego(var):      # unos 3 min cada una, con 4 hilos
    mats = materiales(); sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.render.threads_mode = 'FIXED'; sc.render.threads = max(2, (os.cpu_count() or 8) // 3); sc.cycles.use_denoising = False
    sc.world = bpy.data.worlds.new('w'); N = [remate(n, mats) if var == 'remate' else butaca(var, n, mats) for n in NIV]; otros = [remate(0, mats)] if var != 'remate' else []
    for o in N + otros:
        sc.collection.objects.link(o); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    sale = {}       # por material: nudo de salida, el de siempre, el del color y el de (metal, 0, suavidad)
    for k in MATS:
        t = mats[k].node_tree; p = t.nodes['Principled BSDF']; out = next(n for n in t.nodes if n.type == 'OUTPUT_MATERIAL'); c = {}
        for q, ent in (('base', 'Base Color'), ('metal', 'Metallic'), ('rug', 'Roughness')): c[q] = (p.inputs[ent].links[0].from_socket if p.inputs[ent].links else None, p.inputs[ent].default_value)
        e1, e2 = t.nodes.new('ShaderNodeEmission'), t.nodes.new('ShaderNodeEmission'); co = t.nodes.new('ShaderNodeCombineColor'); su = t.nodes.new('ShaderNodeMath'); su.operation = 'SUBTRACT'; su.inputs[0].default_value = 1
        for (s, v), dst in ((c['base'], e1.inputs[0]), (c['metal'], co.inputs[0]), (c['rug'], su.inputs[1])):
            if s: t.links.new(s, dst)
            else: dst.default_value = v
        t.links.new(su.outputs[0], co.inputs[2]); t.links.new(co.outputs[0], e2.inputs[0]); sale[k] = (t, out, p.outputs[0], e1.outputs[0], e2.outputs[0])
    def pon(i): [t.links.new((a, b, c)[i], out.inputs['Surface']) for t, out, a, b, c in sale.values()]
    vl = bpy.context.view_layer
    for n, o in enumerate(N):
        tam = (2048, 1024, 256)[n]; vl.objects.active = o; [q.select_set(q is o) for q in sc.objects]
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=(.0015, .003, .008)[n], area_weight=.3); bpy.ops.object.mode_set(mode='OBJECT')
        im = bpy.data.images.new(f'h{n}', tam, tam, alpha=False, float_buffer=True, is_data=True)
        if n: # los sencillos reciben lo del detallado
            hoj = bpy.data.materials.new('h'); hoj.use_nodes = True; o.data.materials.clear(); o.data.materials.append(hoj); o.data.polygons.foreach_set('material_index', [0] * len(o.data.polygons)); dest = [hoj]; N[0].select_set(True); o.select_set(True)
        else: dest = list(mats[k] for k in MATS)
        for m in dest: q = m.node_tree.nodes.new('ShaderNodeTexImage'); q.image = im; m.node_tree.nodes.active = q
        for q in N + otros: q.hide_render = not (q is o or q is N[0] or q in otros)
        def hornea(tipo, i, mu):
            pon(i); sc.cycles.samples = mu; bpy.ops.object.bake(type=tipo, margin=max(2, tam // 200), use_clear=True, use_selected_to_active=n > 0, cage_extrusion=(0, .022, .035)[n], max_ray_distance=(0, .06, .10)[n]); a = np.empty(tam * tam * 4, np.float32); im.pixels.foreach_get(a); return a.reshape(tam, tam, 4)[:, :, :3].copy()
        if n == 0 and os.path.exists(f'{OUT}/butaca_{var}_L0_mask.png'): continue      # ya hecho
        b = hornea('EMIT', 1, 4); falta = b.sum(2) < 1e-5; b = rellena(b, falta); b = np.where(b <= .0031308, b * 12.92, 1.055 * np.clip(b, 0, 1) ** (1 / 2.4) - .055); png(f'{OUT}/butaca_{var}_L{n}_base.png', b)
        e = hornea('EMIT', 2, 4); nn = hornea('NORMAL', 0, 4); ao = rellena(hornea('AO', 0, 24), falta); e = rellena(e, falta); nn = rellena(nn, falta); png(f'{OUT}/butaca_{var}_L{n}_normal.png', nn); png(f'{OUT}/butaca_{var}_L{n}_mask.png', np.dstack([e[:, :, 0], ao[:, :, 0], np.zeros((tam, tam)), e[:, :, 2]])); print('[BUTACA]', var, n, tris(o), 'color', b.mean((0, 1)).round(3), 'ao', ao.mean().round(3), flush=True)
    for n, o in enumerate(N):
        m = bpy.data.materials.new(f'butaca_{var}_L{n}'); o.data.materials.clear(); o.data.materials.append(m); o.data.polygons.foreach_set('material_index', [0] * len(o.data.polygons)); [o.data.attributes.remove(o.data.attributes[k]) for k in ('uso', 'raja')]
    [q.select_set(q in N) for q in sc.objects]
    for o in N: o.hide_render = False
    bpy.ops.export_scene.fbx(filepath=f'{OUT}/butaca_{var}.fbx', use_selection=True, object_types={'MESH'}, use_tspace=False, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True, mesh_smooth_type='OFF', path_mode='STRIP')


if __name__ == '__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True); mats = materiales() if QUE != 'juego' else None
    if QUE == 'juego': juego(ARG[2])
    elif QUE == 'cuenta':
        T = {(v, n): tris(butaca(v, n, mats)) for v in VARIANTES for n in NIV}; R = {n: tris(remate(n, mats)) for n in NIV}
        for v in VARIANTES: print('[BUTACA]', v, [T[v, n] for n in NIV])
        print('[BUTACA] remate', [R[n] for n in NIV]); o = butaca('sana', 0, mats); q = np.array([p.co for p in o.data.vertices]); print('[BUTACA] medidas', q.min(0).round(3), q.max(0).round(3))
    elif QUE == 'cerca':
        sc = escena(1280, 960, 48); sc.collection.objects.link(butaca('sana', 0, mats)); sc.collection.objects.link(remate(0, mats)); numero(23, Matrix.Identity(4), mats); suelo(sc, -1.6)
        luz(sc, 'SPOT', (.55, 1.75, 1.45), (0, 0, .48), 190, (1, .86, .68), spot_size=math.radians(50), spot_blend=.9, shadow_soft_size=.05); luz(sc, 'AREA', (-1.6, .6, 1.5), (0, 0, .5), 30, (.55, .68, 1), size=.5); luz(sc, 'AREA', (1.5, -.9, 1.3), (0, 0, .5), 26, (1, .75, .5), size=.4)
        foto(sc, (1.08, 1.34, 1.16), (.0, -.03, .44), 43, 'noche8_butacas_cerca')
    elif QUE == 'variantes':
        sc = escena(1600, 720, 40)
        for i, v in enumerate(VARIANTES):
            M = Matrix.Translation((1.35 - i * .9, 0, 0)) @ Matrix.Rotation(math.radians(-24), 4, 'Z')
            for o in (butaca(v, 0, mats), remate(0, mats)): o.matrix_world = M; sc.collection.objects.link(o)
            numero((23, 41, 58, 66)[i], M, mats)
        suelo(sc, -1.5); luz(sc, 'AREA', (1.0, 2.2, 2.3), (0, 0, .4), 190, (1, .88, .72), size=.7); luz(sc, 'AREA', (-2.6, .8, 1.6), (0, 0, .4), 60, (.55, .68, 1), size=.8)
        foto(sc, (0, 3.05, 1.45), (0, 0, .42), 60, 'noche8_butacas_variantes')
    elif QUE == 'fila':
        sc = escena(1600, 900, 40); rnd = random.Random(5); mal = {t: butaca(t, 0, mats).data for t in VARIANTES}; fin = remate(0, mats).data; X = [-3.4, -2.84, -2.28, -1.72, -1.16, 1.04, 1.6, 2.16, 2.72, 3.28]; k = 30
        quien = {(1, 2): 'levantada', (1, 4): 'rajada', (0, 3): 'rota', (0, 0): 'levantada', (2, 1): 'levantada', (2, 3): 'rajada', (0, 7): 'levantada', (1, 6): 'rota', (1, 8): 'levantada', (2, 6): 'rajada'}
        for f in range(4):
            for i, x in enumerate(X):
                k += 1; M = Matrix.Translation((x, -f * 1.15, 0)); o = bpy.data.objects.new('b', mal[quien.get((f, i), 'levantada' if rnd.random() < .22 else 'sana')]); o.matrix_world = M; sc.collection.objects.link(o)
                if f < 2: numero(k, M, mats)
                if i in (4, 9): o = bpy.data.objects.new('r', fin); o.matrix_world = M; sc.collection.objects.link(o)
        suelo(sc, -5.2); ojo = V((.05, 2.15, 1.62)); luz(sc, 'SPOT', ojo + V((.22, -.1, -.28)), (-1.25, -.5, .48), 420, (1, .87, .70), spot_size=math.radians(58), spot_blend=.85, shadow_soft_size=.02)
        foto(sc, ojo, (-1.15, -.55, .62), 72, 'noche8_butacas_linterna')
