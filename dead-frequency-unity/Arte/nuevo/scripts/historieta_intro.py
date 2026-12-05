"""Historieta de Dead Frequency: viñetas de la INTRO (entre el periódico y la llegada a la emisora)
y biblioteca común de dibujo (Mikel, manos, radio, papeles...) que usa también historieta_noches.py.

Pixel art 320x180 con la paleta cerrada de historieta.py, trama Bayer 4x4 y contorno de 1 px.
Sin cartelas de narración: la franja inferior (~40 px) queda libre para el subtítulo de Unity.
Ejecutar con el Python de Blender (trae numpy):
  & 'D:\\Juego de cloud\\herramientas\\blender.ps1' -b --factory-startup --python historieta_intro.py
"""
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import historieta as HB
from historieta import (C, H, W, XX, YY, BAY, G, m_poly, m_ell, m_rect, edge, fill, dith, gradient, glow, line,
                        draw_text, text_width, wrap, bocadillo, chispazo)
from historieta_v2 import tiny, noise_px
from dfraster import write_png, nearest_upscale

ARTE = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
COMIC = os.path.abspath(os.path.join(ARTE, '..', '..', 'Assets', 'Resources', 'Story', 'Comic'))
SUB_Y = 140  # a partir de aquí, franja del subtítulo (solo fondo)

# glifos que faltaban en la fuente 5x7
G.setdefault('_', ".....|.....|.....|.....|.....|.....|#####")
G.setdefault('/', "....#|...#.|...#.|..#..|.#...|.#...|#....")
G.setdefault('(', "..#|.#.|#..|#..|#..|.#.|..#")
G.setdefault(')', "#..|.#.|..#|..#|..#|.#.|#..")
G.setdefault('>', "#....|.#...|..#..|...#.|..#..|.#...|#....")
G.setdefault('#',".#.#.|#####|.#.#.|.#.#.|#####|.#.#.|.....")
# letras que faltaban en la fuente 3x5 (tiny)
from historieta_v2 import D35
for _k, _v in {'B': "##.|#.#|##.|#.#|##.", 'G': "###|#..|#.#|#.#|###", 'H': "#.#|#.#|###|#.#|#.#", 'J': "..#|..#|..#|#.#|###",
               'Q': "###|#.#|#.#|###|..#", 'W': "#.#|#.#|###|###|#.#", 'X': "#.#|#.#|.#.|#.#|#.#", 'Y': "#.#|#.#|.#.|.#.|.#.",
               'Z': "###|..#|.#.|#..|###", '.': ".|.|.|.|#", '/': "..#|..#|.#.|#..|#..", '_': "...|...|...|...|###",
               'Ñ': "###|##.|#.#|#.#|#.#", '?': "###|..#|.##|...|.#.", ',': ".|.|.|#|#", "'": "#|#|.|.|.",
               'Á': "###|#.#|###|#.#|#.#", 'É': "###|#..|##.|#..|###", 'Í': "###|.#.|.#.|.#.|###", 'Ó': "###|#.#|#.#|#.#|###",
               'Ú': "#.#|#.#|#.#|#.#|###"}.items():
    D35.setdefault(_k, _v)


def nuevo():
    return np.zeros((H, W, 3), np.uint8)


def guardar(img, nombre_320, nombre_x4):
    os.makedirs(os.path.join(ARTE, 'historieta'), exist_ok=True)
    os.makedirs(COMIC, exist_ok=True)
    img[(img == 0).all(-1)] = C['negro']  # ningún píxel sin pintar: todo dentro de la paleta
    write_png(os.path.join(ARTE, 'historieta', nombre_320 + '_320x180.png'), img)
    write_png(os.path.join(COMIC, nombre_x4 + '.png'), nearest_upscale(img, 4))


# ---------------------------------------------------------------- utilidades
def oscurecer(img, m, t, col='negro'):
    """Pasa a 'col' una proporción t (escalar o array) de los píxeles de m, con trama Bayer."""
    t = np.broadcast_to(t, (H, W))
    img[m & (BAY < t)] = C[col]


def vineteado(img, fuerza=0.55, cx=160, cy=80):
    """Oscurece las esquinas (solo los píxeles ya oscuros, para no ensuciar papeles ni rótulos)."""
    d = np.sqrt(((XX - cx) / 210.0) ** 2 + ((YY - cy) / 125.0) ** 2)
    oscuro = img.max(-1) < 80
    oscurecer(img, oscuro, np.clip((d - 0.6) * 2.2, 0, 1) * fuerza)


def franja_sub(img, fuerza=0.45):
    """Oscurece suavemente la franja inferior para que el subtítulo se lea encima."""
    oscurecer(img, YY >= SUB_Y - 2, np.clip((YY - (SUB_Y - 6)) / 40.0, 0, 1) * fuerza)


def texto_mano(img, x, y, s, col, seed=1, jit=1):
    """Letra irregular: cada glifo sube o baja un píxel al azar."""
    rng = np.random.default_rng(seed)
    for ch in s.upper():
        draw_text(img, x, y + int(rng.integers(-jit, jit + 1)), ch, col)
        x += text_width(ch) + 1 + (1 if rng.random() < .25 else 0)


def garabatos(img, x0, y0, x1, filas, col, seed=0, paso=5):
    """Renglones de letra pequeña ilegible."""
    rng = np.random.default_rng(seed)
    for r in range(filas):
        y = y0 + r * paso
        x = x0
        fin = x1 - int(rng.integers(0, 14)) if r == filas - 1 else x1
        while x < fin:
            n = int(rng.integers(2, 7))
            for k in range(min(n, fin - x)):
                img[y + (1 if rng.random() < .3 else 0), x + k] = C[col]
                if rng.random() < .25:
                    img[y - 1, x + k] = C[col]
            x += n + 2


def cuadro_texto(img, x, y, lineas, col, paso=6):
    for i, s in enumerate(lineas):
        tiny(img, x, y + i * paso, s, col)


def mano(img, pts, luz='izq', dedos=()):
    m = m_poly(pts)
    fill(img, m, 'piel', 'negro')
    inner = m & ~edge(m)
    if luz == 'izq':
        img[inner & (XX > np.mean([p[0] for p in pts]) + 2) & (BAY < .6)] = C['piel_sombra']
    else:
        img[inner & (XX < np.mean([p[0] for p in pts]) - 2) & (BAY < .6)] = C['piel_sombra']
    img[inner & (YY < np.mean([p[1] for p in pts]) - 2) & (BAY < .3)] = C['piel_luz']
    for (a, b, c, d) in dedos:
        line(img, a, b, c, d, 'piel_honda')
    return m


def mano_abierta(img, x, y, d=1, luz='izq'):
    """Mano abierta de perfil, palma hacia abajo, que se alarga en la dirección d (1: derecha, -1: izquierda).
    (x, y) = muñeca (borde superior). Unos 26 px de largo."""
    pts = lambda P: [(x + d * a, y + b) for a, b in P]
    palma = m_poly(pts([(0, 0), (12, -2), (14, 10), (0, 12)]))
    dedos = m_poly(pts([(12, -2), (25, 0), (26, 3), (25, 9), (14, 10)]))
    pulgar = m_poly(pts([(6, 0), (13, -6), (17, -5), (12, 2)]))
    m = palma | dedos | pulgar
    fill(img, m, 'piel', 'negro')
    inner = m & ~edge(m)
    img[inner & (YY > y + 6) & (BAY < .7)] = C['piel_sombra']
    img[inner & (YY < y + 2) & (BAY < .4)] = C['piel_luz']
    for k, yy in enumerate((2, 4, 6)):
        line(img, x + d * 15, y + yy + (k == 2), x + d * 24, y + yy + 1, 'piel_honda')
    return m


def manga(img, pts):
    m = m_poly(pts)
    fill(img, m, 'sudadera', 'negro')
    img[m & ~edge(m) & (BAY < .3)] = C['sudadera_luz']
    return m


# ---------------------------------------------------------------- Mikel
def mikel_torso(img, cx, top, bottom=H, ancho=24, luz='izq', capucha=True, s=1.0):
    """Hombros y pecho con la sudadera azul marino, capucha, cordones y camiseta morada.
    top = línea de los hombros (unos 24*s px bajo el centro de la cabeza)."""
    sd = -1 if luz == 'izq' else 1  # lado en sombra
    S = lambda v: int(round(v * s))
    cuello = m_rect(cx - S(5), top - S(8), cx + S(6), top + 3)
    fill(img, cuello, 'piel_sombra', 'negro')
    img[cuello & ~edge(cuello) & (YY >= top - S(3))] = C['piel_honda']
    img[cuello & ~edge(cuello) & ((XX - cx) * sd < -S(2)) & (YY < top - S(3)) & (BAY < .4)] = C['piel']
    a = S(ancho)
    body = m_poly([(cx - S(9), top), (cx + S(9), top), (cx + a, top + S(7)), (cx + a + S(5), bottom), (cx - a - S(5), bottom),
                   (cx - a, top + S(7))])
    fill(img, body, 'sudadera', 'negro')
    inner = body & ~edge(body)
    lado_sombra = (XX - cx) * sd > S(4)
    img[inner & lado_sombra & (YY > top + S(14)) & (BAY < .35)] = C['sudadera_marron']
    img[inner & ~lado_sombra & (YY < top + S(12)) & (np.abs(XX - cx) > S(10)) & (BAY < .45)] = C['sudadera_luz']
    v = m_poly([(cx - S(7), top - 1), (cx + S(7), top - 1), (cx, top + S(13))])
    fill(img, v, 'morado')
    img[v & ((XX - cx) * sd > 0)] = C['morado_sombra']
    img[v & (YY < top + S(2))] = C['morado_sombra']
    if capucha:
        hood = (m_ell(cx - S(9), top + S(3), S(7), S(5)) | m_ell(cx + S(9), top + S(3), S(7), S(5))) & ~v
        fill(img, hood, 'sudadera_luz', 'negro')
        img[hood & ~edge(hood) & ((XX - cx) * sd > 0) & (BAY < .6)] = C['sudadera']
    for y in range(top + S(13), min(bottom, H)):
        img[y, cx] = C['cremallera'] if y % 2 else C['madera_luz']
    img[top + S(13):bottom, cx + 1] = C['negro']
    for dx in (-S(6), S(6)):
        e = 1 if dx > 0 else -1
        line(img, cx + dx, top + S(5), cx + dx + e, top + S(20), 'cremallera')
        if top + S(21) < H:
            img[top + S(21), cx + dx + e] = C['madera_luz']
    line(img, cx - a + 2, top + S(14), cx - S(12), top + S(22), 'negro')
    line(img, cx + a - 2, top + S(14), cx + S(12), top + S(22), 'negro')
    return body


def mikel_cabeza(img, cx, cy, mira=0, luz='izq', expr='neutro', sudor=False, dura=False, luz_col=None, s=1.0):
    """Cabeza de Mikel (~34*s px de alto): pelo castaño en mechones, flequillo, ojeras.
    mira: -3..3 desplaza los rasgos hacia ese lado (3/4). luz: 'izq', 'der' o 'frente'.
    dura=True: la mitad en sombra va en piel_honda (luz lateral fuerte).
    expr: neutro, abajo, cansado, cerrados, sorpresa, miedo, extrañado, preocupado."""
    S = lambda v: int(round(v * s))
    fx = cx + S(mira * 0.7)
    lado_l = 1 if luz != 'der' else -1  # +1: luz por la izquierda
    # --- pelo: masa con puntas de mechones
    pelo = m_ell(cx, cy - S(2), S(15), S(15)) | m_poly([
        (cx - S(15), cy - S(3)), (cx - S(17), cy + S(9)), (cx - S(17), cy + S(17)), (cx - S(14), cy + S(13)), (cx - S(13), cy + S(18)),
        (cx - S(10), cy + S(12)), (cx + S(10), cy + S(12)), (cx + S(13), cy + S(18)), (cx + S(14), cy + S(13)), (cx + S(17), cy + S(17)),
        (cx + S(17), cy + S(9)), (cx + S(15), cy - S(3))])
    fill(img, pelo, 'pelo_med')
    lit = ((XX - cx) * lado_l < S(2)) if luz != 'frente' else (np.abs(XX - cx) < S(9))
    for k in range(-15, 16):
        x0 = cx + S(k); x1 = cx + S(k * 1.15)
        y0 = cy - S(14) + S(abs(k) / 3); y1 = cy + S(16) - S(abs(k) / 5)
        if k % 2 == 0:
            col = 'pelo' if (k // 2) % 2 else 'pelo_sombra'
            if (k * lado_l) < 0 and luz != 'frente':
                col = 'pelo_brillo' if (k // 2) % 2 else 'pelo'
            line(img, x0, y0, x1, y1, col)
    img[pelo & ~lit & (BAY < .4)] = C['pelo_sombra']
    img[pelo & lit & m_ell(cx - S(4) * lado_l, cy - S(11), S(9), S(4)) & (BAY < .5)] = C['pelo_brillo']
    img[edge(pelo)] = C['negro']
    # --- cara
    cara = m_ell(fx, cy + S(6), S(10), S(12))
    if luz == 'frente':
        fill(img, cara, 'piel')
        img[cara & (np.abs(XX - fx) > S(6)) & (BAY < .6)] = C['piel_sombra']
        img[cara & (np.abs(XX - fx) < S(4)) & (YY < cy + S(12)) & (BAY < .4)] = C['piel_luz']
    else:
        lado = ((XX - fx) * lado_l <= 0)
        fill(img, cara & lado, 'piel')
        fill(img, cara & ~lado, 'piel_honda' if dura else 'piel_sombra')
        img[cara & ~lado & (np.abs(XX - fx) < S(3)) & (BAY < .5)] = C['piel_sombra'] if dura else C['piel']
        img[cara & lado & (np.abs(XX - (fx - S(5) * lado_l)) < S(3)) & (BAY < .45)] = C['piel_luz']
    if luz_col:
        sl = ((XX - fx) * lado_l > S(3))
        img[cara & sl & (BAY < .3)] = C[luz_col]
    img[cara & (YY > cy + S(15)) & (BAY < .5)] = C['piel_sombra']
    img[edge(cara) & (YY > cy + S(4))] = C['negro']
    # mechones laterales que caen sobre la cara
    for side in (-1, 1):
        m = m_poly([(fx + side * S(10), cy - S(2)), (fx + side * S(11), cy + S(10)), (fx + side * S(8), cy + S(6))])
        fill(img, m, 'pelo_sombra' if side == lado_l else 'pelo')
    # --- flequillo de mechones
    fl = m_poly([(cx - S(12), cy - S(7)), (cx + S(12), cy - S(7)), (cx + S(11), cy + S(3)), (cx + S(8), cy), (cx + S(6), cy + S(4)),
                 (cx + S(3), cy), (cx + S(1), cy + S(3)), (cx - S(2), cy - S(1)), (cx - S(4), cy + S(4)), (cx - S(7), cy),
                 (cx - S(9), cy + S(3)), (cx - S(11), cy + S(1))])
    fill(img, fl, 'pelo')
    img[fl & lit & (BAY < .4)] = C['pelo_brillo']
    img[fl & ~lit & (BAY < .5)] = C['pelo_sombra']
    for k in (-9, -6, -3, 0, 3, 6, 9):
        line(img, cx + S(k), cy - S(6), cx + S(k + .7), cy + S(1), 'pelo_med' if k % 2 else 'pelo_sombra')
    img[edge(fl) & (YY > cy - S(2))] = C['pelo_sombra']
    # --- ojos
    ey = cy + S(5)
    ew = S(4)
    off = int(np.sign(mira)) * max(1, S(1)) if mira else 0
    for i, ex in enumerate((fx - S(7), fx + S(3))):
        sombra = (i == 1 and lado_l == 1) or (i == 0 and lado_l == -1)
        blanco = 'metal_luz' if (sombra and dura) else 'hueso'
        pw = max(2, S(2))
        if expr == 'cerrados':
            img[ey, ex:ex + ew] = C['contorno']
            img[ey + 1, ex:ex + ew] = C['piel_sombra']
        elif expr == 'abajo':
            img[ey, ex:ex + ew] = C['contorno']
            img[ey + 1, ex + 1:ex + ew - 1] = C['negro']
        elif expr == 'arriba':
            img[ey - 1, ex:ex + ew] = C['contorno']
            img[ey:ey + max(2, S(2)), ex:ex + ew] = C[blanco]
            img[ey, ex + (ew - pw) // 2 + off:ex + (ew - pw) // 2 + pw + off] = C['negro']
        elif expr == 'cansado':
            img[ey - 1:ey + max(1, S(1)), ex:ex + ew] = C['contorno']
            img[ey + max(1, S(1)), ex:ex + ew] = C[blanco]
            img[ey + max(1, S(1)), ex + (ew - pw) // 2 + off:ex + (ew - pw) // 2 + pw + off] = C['negro']
        else:
            alto = max(1, S(2)) if expr in ('sorpresa', 'miedo') else max(1, S(1.5))
            img[ey - 1, ex:ex + ew] = C['contorno']
            img[ey:ey + alto, ex:ex + ew] = C[blanco]
            px = ex + (ew - pw) // 2 + off
            if expr == 'miedo':
                img[ey:ey + alto, px + (pw - max(1, pw // 2)) // 2:px + (pw - max(1, pw // 2)) // 2 + max(1, pw // 2)] = C['negro']
            else:
                img[ey:ey + alto, px:px + pw] = C['negro']
            if s >= 1.5:
                img[ey, px] = C['hueso'] if not sombra else C['metal_luz']  # brillo
        # ojeras (marcadas, como en el retrato)
        img[ey + S(2), ex:ex + ew] = C['piel_honda']
        img[ey + S(3), ex + 1:ex + ew] = C['piel_sombra'] if not sombra else C['piel_honda']
        # cejas
        by = ey - S(3)
        if expr in ('sorpresa', 'miedo', 'arriba'):
            by -= max(1, S(1))
        if expr == 'extrañado':
            by = ey - S(4) if i == 0 else ey - S(2)
        if expr == 'preocupado':
            img[by + (0 if i == 0 else 1), ex:ex + ew // 2] = C['contorno']
            img[by + (1 if i == 0 else 0), ex + ew // 2:ex + ew] = C['contorno']
            img[by + (0 if i == 0 else 1) - 1 if s >= 1.5 else by, ex:ex] = C['contorno']
        else:
            img[by, ex:ex + ew] = C['contorno']
            if s >= 1.5:
                img[by - 1, ex + 1:ex + ew - 1] = C['contorno']
    # nariz
    nx = fx + (1 if mira >= 0 else -1) * max(1, S(.6))
    img[ey + 1:ey + S(5), nx] = C['piel_sombra']
    img[ey + S(5), nx - max(1, S(1)):nx + max(2, S(2))] = C['piel_honda']
    if s >= 1.5:
        img[ey + S(5) - 1, nx - lado_l * S(2)] = C['piel_honda']
    # boca
    my = cy + S(13)
    mx = fx
    if expr in ('sorpresa', 'miedo'):
        r = max(1, S(1.3))
        img[m_ell(mx + .5, my + .5, r + .6, r + 1)] = C['negro']
        img[my - r - 1, mx - r:mx + r + 1] = C['piel_honda']
    elif expr == 'extrañado':
        line(img, mx - S(3), my + max(1, S(1)), mx + S(3), my - max(1, S(1)), 'piel_honda')
        img[my, mx - 1:mx + 1] = C['contorno']
    elif expr in ('abajo', 'cerrados', 'cansado'):
        img[my, mx - S(2):mx + S(3)] = C['piel_honda']
    else:
        img[my, mx - S(3):mx + S(4)] = C['piel_honda']
        img[my, mx - S(1):mx + S(2)] = C['contorno']
    img[my + S(2), mx - S(1):mx + S(2)] = C['piel_luz'] if luz != 'der' else C['piel']
    if sudor:
        sx = fx - S(9) * lado_l
        img[cy + S(1), sx] = C['hueso']; img[cy + S(2), sx] = C['metal_luz']
        if s >= 1.5:
            img[cy + S(1) + 2, sx] = C['metal_luz']; img[cy + S(1) - 1, sx] = C['hueso']


def mikel_espalda(img, cx, cy, luz='der', bottom=None, ancho=22):
    """Mikel de espaldas (cabeza y hombros)."""
    bottom = bottom or cy + 60
    s = 1 if luz == 'der' else -1
    body = m_poly([(cx - 9, cy + 14), (cx + 9, cy + 14), (cx + ancho, cy + 22), (cx + ancho + 4, bottom), (cx - ancho - 4, bottom),
                   (cx - ancho, cy + 22)])
    fill(img, body, 'sudadera', 'negro')
    inner = body & ~edge(body)
    img[inner & ((XX - cx) * s > 6) & (BAY < .4)] = C['sudadera_luz']
    img[inner & ((XX - cx) * s < -6) & (YY > cy + 30) & (BAY < .3)] = C['sudadera_marron']
    hood = m_poly([(cx - 12, cy + 12), (cx + 12, cy + 12), (cx + 10, cy + 30), (cx, cy + 34), (cx - 10, cy + 30)])
    fill(img, hood, 'sudadera_luz', 'negro')
    img[hood & ~edge(hood) & ((XX - cx) * s < 0) & (BAY < .6)] = C['sudadera']
    line(img, cx - 6, cy + 16, cx, cy + 30, 'sudadera'); line(img, cx + 6, cy + 16, cx, cy + 30, 'sudadera')
    puntas = [(cx - 14, cy)]
    for k in range(-15, 16, 5):
        puntas += [(cx + k, cy + 16 + (2 if (k // 5) % 2 else 0)), (cx + k + 2.5, cy + 13)]
    puntas += [(cx + 15, cy + 16), (cx + 14, cy)]
    pelo = m_ell(cx, cy, 14, 15) | m_poly(puntas)
    fill(img, pelo, 'pelo')
    for k in range(-13, 15, 2):
        col = 'pelo_brillo' if (k * s > 0 and (k // 2) % 2) else 'pelo_med' if (k // 2) % 2 else 'pelo_sombra'
        line(img, cx + k, cy - 13 + abs(k) // 3, cx + k * 1.1, cy + 16, col)
    img[pelo & ((XX - cx) * s < 0) & (BAY < .5)] = C['pelo_sombra']
    img[edge(pelo)] = C['negro']
    # oreja asomando
    ox = cx + 14 * s
    fill(img, m_rect(min(ox, ox + s * 2), cy + 2, max(ox, ox + s * 2) + 1, cy + 8), 'piel_sombra', 'negro')


def mikel_pequeno(img, x, yb, luz='der', de_espaldas=True):
    """Mikel de cuerpo entero (~44 px), de espaldas o de 3/4."""
    s = 1 if luz == 'der' else -1
    legs = m_poly([(x - 6, yb - 18), (x - 1, yb - 18), (x - 2, yb - 1), (x - 7, yb - 1)]) | \
        m_poly([(x + 1, yb - 18), (x + 6, yb - 18), (x + 8, yb - 1), (x + 3, yb - 1)])
    fill(img, legs, 'metal_osc', 'negro')
    img[legs & ~edge(legs) & ((XX - x) * s > 2) & (BAY < .4)] = C['metal']
    fill(img, m_rect(x - 8, yb - 2, x - 1, yb + 1), 'hueso', 'negro')
    fill(img, m_rect(x + 2, yb - 2, x + 9, yb + 1), 'hueso', 'negro')
    body = m_poly([(x - 8, yb - 36), (x + 8, yb - 36), (x + 10, yb - 16), (x - 10, yb - 16)])
    fill(img, body, 'sudadera', 'negro')
    img[body & ~edge(body) & ((XX - x) * s > 3) & (BAY < .45)] = C['sudadera_luz']
    for side in (-1, 1):
        arm = m_poly([(x + side * 8, yb - 35), (x + side * 11, yb - 34), (x + side * 12, yb - 20), (x + side * 9, yb - 20)])
        fill(img, arm, 'sudadera', 'negro')
        fill(img, m_rect(min(x + side * 9, x + side * 12), yb - 20, max(x + side * 9, x + side * 12) + 1, yb - 17), 'piel_sombra', 'negro')
    hood = m_poly([(x - 6, yb - 37), (x + 6, yb - 37), (x + 4, yb - 31), (x - 4, yb - 31)])
    fill(img, hood, 'sudadera_luz', 'negro')
    pelo = m_ell(x, yb - 42, 6, 6) | m_rect(x - 6, yb - 42, x + 7, yb - 36)
    fill(img, pelo, 'pelo', 'negro')
    img[pelo & ~edge(pelo) & ((XX - x) * s < 0) & (BAY < .5)] = C['pelo_sombra']
    img[pelo & ~edge(pelo) & ((XX - x) * s > 1) & (BAY < .4)] = C['pelo_brillo']
    for k in (-4, -1, 2, 5):
        img[yb - 40:yb - 36, x + k] = C['pelo_med']
    if not de_espaldas:
        fill(img, m_rect(x - 3 + s, yb - 42, x + 4 + s, yb - 36), 'piel', None)
        img[yb - 42, x - 3 + s:x + 4 + s] = C['pelo']
        img[yb - 40, x - 2 + s] = C['negro']; img[yb - 40, x + 2 + s] = C['negro']


# ---------------------------------------------------------------- objetos comunes
def lampara_techo(img, x, y, r=80, col1='madera', col2='piel_honda', under=None, cable_top=0):
    line(img, x, cable_top, x, y - 6, 'negro')
    if r > 0:
        glow(img, x, y + 4, r, col2, .7, under=under)
        glow(img, x, y + 4, r * .55, col1, .6, under=under)
    pant = m_poly([(x - 5, y - 7), (x + 5, y - 7), (x + 13, y + 2), (x - 13, y + 2)])
    fill(img, pant, 'metal_osc', 'negro')
    img[pant & ~edge(pant) & (XX < x - 3) & (BAY < .4)] = C['metal']
    fill(img, m_ell(x, y + 3, 4, 2), 'hueso')
    img[y + 2, x - 12:x + 13] = C['piel_luz']


def ventana_noche(img, x0, y0, x1, y1, luna=None, edificios=True, seed=3, persiana=False):
    fill(img, m_rect(x0 - 3, y0 - 3, x1 + 3, y1 + 3), 'madera', 'negro')
    v = m_rect(x0, y0, x1, y1)
    gradient(img, v, ['noche', 'ciruela'], (YY - y0) / max(1, (y1 - y0)) * .8)
    rng = np.random.default_rng(seed)
    for _ in range((x1 - x0) * (y1 - y0) // 120):
        img[rng.integers(y0, y0 + (y1 - y0) // 2), rng.integers(x0, x1)] = C['metal_luz']
    if luna:
        fill(img, m_ell(luna[0], luna[1], 5, 5) & v, 'hueso')
        img[m_ell(luna[0] + 2, luna[1] - 1, 4, 4) & v] = C['noche']
    if edificios:
        x = x0
        while x < x1:
            w = int(rng.integers(8, 16)); h = int(rng.integers(8, (y1 - y0) // 2 + 6))
            b = m_rect(x, y1 - h, x + w, y1) & v
            fill(img, b, 'ladrillo')
            img[b & ((XX - x) % 4 == 1) & ((YY - (y1 - h)) % 5 == 2) & (rng.random((H, W)) < .25)] = C['cremallera']
            x += w + 1
    mx, my = (x0 + x1) // 2, (y0 + y1) // 2
    img[y0:y1, mx] = C['madera']; img[my, x0:x1] = C['madera']
    if persiana:
        for y in range(y0, y0 + (y1 - y0) // 3, 3):
            fill(img, m_rect(x0, y, x1, y + 2), 'ciruela'); img[y, x0:x1] = C['metal_osc']
    fill(img, m_rect(x0 - 5, y1 + 2, x1 + 5, y1 + 5), 'madera_luz', 'negro')


def reloj_pared(img, x, y, r=8, h=0, mnt=40):
    fill(img, m_ell(x, y, r, r), 'hueso', 'negro')
    img[m_ell(x, y, r - 1, r - 1) & ~m_ell(x, y, r - 2, r - 2)] = C['metal']
    for k in range(12):
        a = np.radians(k * 30)
        img[int(round(y - np.cos(a) * (r - 2.5))), int(round(x + np.sin(a) * (r - 2.5)))] = C['metal_osc']
    a = np.radians(mnt * 6); line(img, x, y, x + np.sin(a) * (r - 2), y - np.cos(a) * (r - 2), 'negro')
    a = np.radians((h % 12) * 30 + mnt * .5); line(img, x, y, x + np.sin(a) * (r - 4), y - np.cos(a) * (r - 4), 'negro')


def calendario(img, x, y, mes='NOV', anio='1991', marca=None):
    fill(img, m_rect(x, y, x + 28, y + 36), 'hueso', 'contorno')
    fill(img, m_rect(x + 1, y + 1, x + 27, y + 9), 'madera_luz')
    tiny(img, x + 4, y + 3, mes, 'hueso')
    tiny(img, x + 2, y + 11, anio, 'negro')
    for r in range(3):
        for cc in range(6):
            img[y + 21 + r * 4, x + 3 + cc * 4:x + 5 + cc * 4] = C['metal']
    if marca:
        r, cc = marca
        img[m_ell(x + 4 + cc * 4, y + 21 + r * 4, 3, 2.5) & ~m_ell(x + 4 + cc * 4, y + 21 + r * 4, 2, 1.5)] = C['contorno']
    img[y - 2:y + 1, x + 13:x + 15] = C['metal_osc']


def telefono_pared(img, x, y, colgado=True, cordon_a=None):
    """Teléfono de pared de los 80 (cuerpo hueso-gris, dial de teclas). (x,y)=esquina sup. izq. del cuerpo."""
    body = m_rect(x, y, x + 22, y + 36)
    fill(img, body, 'metal_luz', 'negro')
    img[body & ~edge(body) & (XX > x + 16) & (BAY < .6)] = C['metal']
    img[y + 1, x + 1:x + 21] = C['hueso']
    # teclas
    for r in range(4):
        for cc in range(3):
            img[y + 14 + r * 4:y + 16 + r * 4, x + 6 + cc * 4:x + 8 + cc * 4] = C['metal_osc']
    if colgado:
        aur = m_poly([(x + 3, y - 3), (x + 19, y - 3), (x + 20, y + 11), (x + 2, y + 11)])
        fill(img, aur, 'metal_luz', 'negro')
        img[aur & ~edge(aur) & (XX > x + 15) & (BAY < .6)] = C['metal']
        img[y + 3:y + 9, x + 4] = C['hueso']
        fill(img, m_rect(x + 7, y - 1, x + 15, y + 1), 'metal')
        cordon_a = cordon_a or (x + 2, y + 9)
        # cordón en espiral colgando
        for k in range(22):
            yy = y + 30 + k
            xx = x - 2 + int(2 * np.sin(k * 1.4))
            if yy < H:
                img[yy, xx] = C['metal']; img[yy, xx - 1] = C['negro'] if k % 2 else C['metal_osc']
        line(img, x + 1, y + 30, x - 2, y + 31, 'metal')
    return body


def cordon_espiral(img, pts, col='metal'):
    """Cordón rizado a lo largo de una polilínea."""
    for (x0, y0), (x1, y1) in zip(pts[:-1], pts[1:]):
        n = int(max(abs(x1 - x0), abs(y1 - y0))) + 1
        for k in range(n):
            t = k / n
            x = x0 + (x1 - x0) * t; y = y0 + (y1 - y0) * t
            dx, dy = (y1 - y0) / n, -(x1 - x0) / n
            ln = max(1e-6, np.hypot(dx, dy))
            o = 1.5 * np.sin(k * 1.6)
            xx, yy = int(round(x + dx / ln * o)), int(round(y + dy / ln * o))
            if 0 <= xx < W and 0 <= yy < H:
                img[yy, xx] = C[col] if k % 3 else C['negro']


def sobre(img, x, y, w, h, texto=None, sello=True, col='hueso'):
    m = m_rect(x, y, x + w, y + h)
    fill(img, m, col, 'contorno')
    img[m & ~edge(m) & (YY > y + h - 4) & (BAY < .5)] = C['metal_luz']
    if sello:
        fill(img, m_rect(x + w - 12, y + 3, x + w - 3, y + 13), 'madera_luz', 'contorno')
        img[m_rect(x + w - 11, y + 4, x + w - 4, y + 12) & ((XX + YY) % 2 == 0)] = C['madera_brillo']
        for k in range(3):
            line(img, x + w - 22, y + 6 + k * 3, x + w - 14, y + 6 + k * 3, 'metal')
    return m


def papel(img, pts, col='hueso', borde='contorno', sombra=None, gris=0.0):
    m = m_poly(pts)
    if sombra:
        sm = m_poly([(p[0] + sombra[0], p[1] + sombra[1]) for p in pts])
        oscurecer(img, sm & ~m, .7)
    fill(img, m, col, borde)
    if col == 'hueso' and gris:
        img[m & ~edge(m) & (BAY < gris)] = C['metal_luz']
    return m


def radio_oficina(img, x, y, freq='1590', encendida=True, aguja=None, w=96, h=44):
    """Receptor de onda media del puesto de vigilancia: baquelita, rejilla, dial y visor de LED rojo."""
    body = m_poly([(x, y), (x + w, y), (x + w + 3, y + h), (x - 3, y + h)])
    fill(img, body, 'ladrillo', 'negro')
    img[body & ~edge(body) & (YY < y + 3)] = C['madera']
    img[body & ~edge(body) & (XX > x + w - 2)] = C['suelo']
    # asa
    fill(img, m_poly([(x + 14, y), (x + 18, y - 8), (x + w - 18, y - 8), (x + w - 14, y)]) &
         ~m_poly([(x + 18, y), (x + 21, y - 5), (x + w - 21, y - 5), (x + w - 18, y)]), 'metal_negro', 'negro')
    # rejilla del altavoz
    gr = m_rect(x + 4, y + 6, x + 34, y + h - 4)
    fill(img, gr, 'madera_luz', 'negro')
    img[gr & ~edge(gr) & ((XX + YY) % 3 == 0)] = C['contorno']
    # dial
    dial = m_rect(x + 38, y + 6, x + w - 4, y + 22)
    fill(img, dial, 'piel_luz' if encendida else 'madera_luz', 'negro')
    for xx in range(x + 40, x + w - 5, 2):
        img[y + 7:y + (9 if xx % 4 else 10), xx] = C['piel_sombra']
    tiny(img, x + 40, y + 15, '53', 'piel_sombra'); tiny(img, x + w - 15, y + 15, '16', 'piel_sombra')
    f = int(freq) if freq.isdigit() else 1030
    ax = aguja if aguja is not None else int(x + 40 + (f - 530) / (1610 - 530) * (w - 46))
    line(img, ax, y + 7, ax - 1, y + 21, 'rojo')
    # visor LED con la frecuencia
    vis = m_rect(x + 38, y + 25, x + 72, y + h - 4)
    fill(img, vis, 'negro', 'metal_negro')
    if encendida:
        draw_text(img, x + 41, y + 24, freq, 'rojo')
    tiny(img, x + 74, y + 30, 'KHZ', 'metal')
    # mandos
    for kx in (x + 84, x + w - 2):
        pass
    fill(img, m_ell(x + w - 7, y + h - 9, 4, 4), 'metal', 'negro'); img[y + h - 12, x + w - 8] = C['metal_luz']
    if encendida:
        img[y + 4, x + w - 6:x + w - 4] = C['rojo']
    return body


def crt(img, x, y, w, h, pantalla=None, col_marco='metal_osc', ruido=True, seed=0):
    """Monitor CRT. pantalla(img, mask) dibuja dentro si se da."""
    caja = m_rect(x, y, x + w, y + h)
    fill(img, caja, col_marco, 'negro')
    img[caja & ~edge(caja) & (YY < y + 2)] = C['metal']
    scr = m_rect(x + 4, y + 4, x + w - 4, y + h - 7) & ~m_rect(x + 4, y + 4, x + 5, y + 5) & ~m_rect(x + w - 5, y + 4, x + w - 4, y + 5)
    fill(img, scr, 'metal_negro')
    if ruido:
        rng = np.random.default_rng(seed)
        img[scr & (rng.random((H, W)) < .18)] = C['metal_osc']
        img[scr & (rng.random((H, W)) < .04)] = C['metal']
        img[scr & (YY % 2 == 0) & (BAY < .2)] = C['negro']
    if pantalla:  # lo que se dibuja en pantalla no se sale del cristal
        tmp = img.copy()
        pantalla(tmp, scr)
        img[scr] = tmp[scr]
    img[edge(scr)] = C['negro']
    img[y + h - 4, x + w - 8:x + w - 6] = C['metal_luz']
    return scr


def altavoz_bocina(img, x, y, s=1, encendido=False, k=1.0):
    """Altavoz de bocina de megafonía en la pared: motor cilíndrico + bocina. s = hacia dónde mira la boca."""
    K = lambda v: v * k
    if encendido:
        glow(img, x + K(22) * s, y + 1, K(26), 'rojo_osc', .5)
    motor = m_rect(min(x - K(6) * s, x), y - K(3), max(x - K(6) * s, x) + 1, y + K(4) + 1)
    fill(img, motor, 'metal_osc', 'negro')
    b = m_poly([(x, y - K(1)), (x + K(6) * s, y - K(2)), (x + K(18) * s, y - K(8)), (x + K(18) * s, y + K(10)), (x + K(6) * s, y + K(4)),
                (x, y + K(3))])
    fill(img, b, 'metal', 'negro')
    img[b & ~edge(b) & (YY > y + K(2)) & (BAY < .5)] = C['metal_osc']
    img[b & ~edge(b) & (YY < y - K(1)) & (BAY < .4)] = C['metal_luz']
    boca = m_ell(x + K(18) * s, y + 1, max(2, K(2)), K(9))
    fill(img, boca, 'metal_negro', 'negro')
    if encendido:
        img[boca & ~edge(boca) & (BAY < .3)] = C['rojo_osc']
    line(img, x - K(6) * s, y, x - K(10) * s, y, 'metal_osc')


def suelo_tarima(img, y0, cx=160, seed=3):
    floor = m_rect(0, y0, W, H)
    gradient(img, floor, ['madera', 'contorno', 'suelo'], (YY - y0) / (H - y0) * .7 + np.abs(XX - cx) / 400.0)
    for k, y in enumerate(range(y0 + 4, H, 7)):
        img[y, :] = C['suelo']
        for x in range((k * 37) % 50, W, 50):
            img[y:min(y + 7, H), x] = C['suelo']
    noise_px(img, floor, 'madera_luz', .015, seed)


def azulejos(img, m, c1='ciruela', c2='noche', paso=10):
    img[m] = C[c1]
    img[m & ((XX % paso == 0) | (YY % paso == 0))] = C[c2]
    img[m & (XX % paso == 1) & (YY % paso == 1)] = C['metal_osc']


# ================================================================== INTRO
def intro_1():
    """Cocina del piso, de noche: Mikel escribe la carta con el periódico abierto al lado."""
    img = nuevo()
    pared = m_rect(0, 0, W, 112)
    gradient(img, pared, ['ciruela', 'noche'], np.clip(np.abs(XX - 150) / 220.0 + YY / 400.0, 0, 1))
    azulejos(img, m_rect(0, 70, W, 112), 'ciruela', 'noche')
    img[69, :] = C['madera']; img[70, :] = C['negro']
    # luz de la lámpara colgante (primero, para que no ensucie lo que va encima)
    glow(img, 150, 22, 130, 'piel_honda', .75, under=pared)
    glow(img, 150, 22, 70, 'madera', .6, under=pared)
    ventana_noche(img, 14, 14, 70, 60, luna=(56, 22), seed=5)
    reloj_pared(img, 98, 24, 9, 23, 40)            # las once y cuarenta
    calendario(img, 196, 14, marca=(1, 1))        # martes 12 rodeado
    telefono_pared(img, 270, 40)                   # el teléfono que sonará días después
    fill(img, m_rect(222, 56, 262, 70), 'madera', 'negro')
    for k in range(5):
        fill(img, m_rect(225 + k * 7, 46, 230 + k * 7, 56), ['metal', 'hueso', 'madera_luz', 'metal_osc', 'hueso'][k], 'negro')
    lampara_techo(img, 150, 18, r=0)
    # --- Mikel sentado, inclinado sobre la carta
    mikel_torso(img, 132, 82, H, ancho=24, luz='izq')
    mikel_cabeza(img, 132, 58, mira=1, luz='izq', expr='abajo')
    # --- mesa
    mesa = m_rect(0, 112, W, 140)
    fill(img, mesa, 'madera', 'negro')
    gradient(img, m_rect(0, 113, W, 139), ['madera_brillo', 'madera_luz', 'madera', 'contorno'],
             np.clip(np.sqrt(((XX - 150) / 170.0) ** 2 + ((YY - 112) / 40.0) ** 2), 0, 1))
    for y in (118, 126, 133):
        line(img, 0, y, W, y + 1, 'madera')
    fill(img, m_rect(0, 140, W, 146), 'contorno', 'negro')
    gradient(img, m_rect(0, 146, W, H), ['contorno', 'suelo', 'negro'], (YY - 146) / 34.0)
    # periódico abierto a la derecha
    pts = [(176, 110), (286, 106), (302, 139), (184, 141)]
    papel(img, pts, sombra=(2, 2), gris=.3)
    line(img, 232, 108, 241, 140, 'metal')
    draw_text(img, 184, 107, 'ANUNCIOS', 'negro')
    garabatos(img, 186, 122, 230, 4, 'metal_osc', seed=2, paso=4)
    caja = m_rect(242, 111, 298, 138)
    fill(img, caja & ~edge(caja), 'hueso'); img[edge(caja)] = C['negro']
    tiny(img, 246, 114, 'SE BUSCA', 'negro')
    tiny(img, 246, 120, 'VIGILANTE', 'negro')
    garabatos(img, 246, 127, 268, 2, 'metal', seed=4, paso=3)
    tiny(img, 272, 128, '1030', 'negro')
    img[m_ell(279, 130.5, 10, 5) & ~m_ell(279, 130.5, 9, 4)] = C['sudadera']  # rodeado a boli
    # taza de café
    taza = m_rect(298, 112, 310, 126)
    fill(img, taza, 'metal_luz', 'negro'); img[taza & ~edge(taza) & (XX > 305)] = C['metal']
    fill(img, m_ell(304, 113, 5, 1.5), 'contorno')
    img[116:123, 311] = C['negro']; img[116, 310:312] = C['negro']; img[122, 310:312] = C['negro']
    # carta y sobre
    papel(img, [(108, 118), (162, 116), (166, 139), (110, 140)], sombra=(1, 1))
    garabatos(img, 114, 122, 158, 4, 'sudadera', seed=7, paso=4)
    sobre(img, 40, 118, 48, 20, sello=False)
    line(img, 40, 118, 63, 129, 'metal'); line(img, 87, 118, 64, 129, 'metal')
    # brazos sobre la mesa
    manga(img, [(110, 92), (116, 90), (124, 124), (106, 130), (98, 122)])
    mano(img, [(110, 122), (126, 120), (130, 130), (114, 133)])
    manga(img, [(156, 92), (150, 90), (148, 118), (162, 122), (168, 112)])
    mano(img, [(144, 116), (158, 116), (160, 127), (148, 129)], dedos=[(150, 122, 156, 122)])
    line(img, 149, 124, 140, 131, 'negro'); line(img, 150, 123, 141, 130, 'metal_luz')  # bolígrafo
    franja_sub(img, .35)
    vineteado(img, .5, 150, 80)
    return img


def buzon(img, x, y, w=58, h=70):
    """Buzón amarillo de columna (genérico)."""
    cuerpo = m_rect(x, y, x + w, y + h)
    fill(img, cuerpo, 'cremallera', 'negro')
    inner = cuerpo & ~edge(cuerpo)
    img[inner & (XX > x + w - 16) & (BAY < .7)] = C['madera_luz']
    img[inner & (XX > x + w - 6)] = C['madera']
    img[inner & (XX < x + 10) & (BAY < .45)] = C['piel_luz']
    tapa = (m_ell(x + w / 2, y + 1, w / 2 + 3, 10) & (YY <= y + 1)) | m_rect(x - 3, y - 2, x + w + 3, y + 4)
    fill(img, tapa, 'cremallera', 'negro')
    img[tapa & ~edge(tapa) & (XX > x + w - 12) & (BAY < .6)] = C['madera_luz']
    img[m_ell(x + w / 2 - 8, y - 4, 12, 2) & tapa] = C['piel_luz']
    return cuerpo


def intro_2():
    """Calle de noche, lloviendo: el sobre «APARTADO 1030» entra en el buzón amarillo."""
    img = nuevo()
    fondo = m_rect(0, 0, W, 132)
    gradient(img, fondo, ['ladrillo', 'ciruela', 'noche'], np.clip(np.abs(XX - 250) / 260.0 + YY / 600.0, 0, 1))
    for y in range(4, 132, 6):
        img[y, :] = C['suelo']
        for x in range((y // 6 % 2) * 7, W, 14):
            img[y:y + 6, x] = C['suelo']
    # escaparate cerrado con persiana metálica
    fill(img, m_rect(10, 20, 100, 120), 'metal_osc', 'negro')
    for y in range(22, 118, 3):
        img[y, 11:99] = C['metal_negro']
    fill(img, m_rect(6, 12, 104, 22), 'metal_negro', 'negro')
    tiny(img, 24, 15, 'ULTRAMARINOS', 'metal')
    glow(img, 300, -10, 200, 'piel_honda', .7, under=fondo)
    glow(img, 300, -10, 110, 'madera', .55, under=fondo)
    acera = m_rect(0, 132, W, H)
    gradient(img, acera, ['metal', 'metal_osc', 'metal_negro', 'negro'], (YY - 132) / 48.0 + np.abs(XX - 240) / 500.0)
    for x in range(0, W + 40, 24):
        line(img, x, 133, x - 16, H, 'metal_negro')
    img[132, :] = C['metal_luz']
    charco = m_ell(236, 156, 46, 6)
    img[charco & (BAY < .5)] = C['madera']
    img[charco & (BAY < .2)] = C['cremallera']
    # buzón
    bx, by, bw = 182, 58, 124
    buzon(img, bx, by, bw, 76)
    fill(img, m_rect(bx + 2, 130, bx + bw - 2, 136), 'metal_negro', 'negro')
    tiny(img, bx + 46, by + 46, 'CORREOS', 'madera')
    fill(img, m_rect(bx + 38, by + 54, bx + 86, by + 70), 'madera_luz', 'madera')  # placa de horarios
    for k in range(3):
        img[by + 58 + k * 4, bx + 41:bx + 83] = C['madera']
    # boca del buzón: ranura oscura bajo una visera; el sobre se mete por debajo de la visera
    boca = m_rect(bx + 8, by + 26, bx + bw - 8, by + 36)
    fill(img, boca, 'negro', 'madera')
    img[by + 36, bx + 8:bx + bw - 8] = C['madera_brillo']
    sx, sy, sw, sh = bx + 4, by - 12, 114, 44
    sobre(img, sx, sy, sw, sh, sello=True)
    draw_text(img, sx + 12, sy + 4, 'APARTADO 1030', 'sudadera')
    tiny(img, sx + 12, sy + 16, 'SAN MARTIN DEL VALLE', 'metal_osc')
    tiny(img, sx + 12, sy + 23, '(LEON)', 'metal_osc')
    img[by + 30:by + 36, sx:sx + sw + 1] = C['negro']
    visera = m_rect(bx + 4, by + 22, bx + bw - 4, by + 30)
    fill(img, visera, 'cremallera', 'negro')
    img[visera & ~edge(visera) & (YY == by + 23)] = C['piel_luz']
    img[visera & ~edge(visera) & (XX > bx + bw - 18) & (BAY < .7)] = C['madera_luz']
    img[by + 30, bx + 5:bx + bw - 5] = C['madera']
    # Mikel (3/4, mirando el sobre) a la izquierda
    mikel_torso(img, 104, 92, H, ancho=26, luz='der')
    mikel_cabeza(img, 104, 68, mira=3, luz='der', expr='neutro')
    # brazo extendido hacia el buzón; la mano sujeta el sobre por su borde izquierdo
    manga(img, [(118, 98), (128, 94), (178, 66), (184, 78), (136, 112), (122, 116)])
    mano(img, [(174, 60), (190, 56), (194, 64), (192, 76), (180, 78), (172, 70)], luz='der',
         dedos=[(182, 62, 192, 62), (182, 66, 192, 66), (182, 70, 191, 70)])
    rng = np.random.default_rng(9)
    for _ in range(90):
        x, y = int(rng.integers(0, W)), int(rng.integers(0, 132))
        if not (sx <= x <= sx + sw and sy <= y <= sy + sh):
            line(img, x, y, x - 1, y + 3, 'metal')
    franja_sub(img, .35)
    vineteado(img, .5, 190, 80)
    return img


def intro_3():
    """Días después, en casa: suena el teléfono de pared («RRRING»). Mikel lo mira extrañado."""
    img = nuevo()
    pared = m_rect(0, 0, W, 136)
    gradient(img, pared, ['madera', 'contorno', 'ciruela', 'noche'], np.clip((300 - XX) / 300.0 + YY / 500.0, 0, 1))
    img[pared & ((XX + YY) % 16 == 0) & (BAY < .5)] = C['ciruela']
    img[pared & ((XX - YY) % 16 == 0) & (BAY < .5)] = C['ciruela']
    ventana = m_rect(272, 16, 316, 100)
    fill(img, m_rect(268, 12, 320, 104), 'madera', 'negro')
    gradient(img, ventana, ['piel_luz', 'piel', 'piel_sombra', 'piel_honda'], (YY - 16) / 84.0)
    fill(img, m_ell(292, 82, 9, 9) & ventana, 'hueso')
    fill(img, m_poly([(272, 88), (284, 80), (296, 86), (316, 76), (316, 100), (272, 100)]), 'ciruela')
    img[16:100, 294] = C['madera']
    rayo = m_poly([(272, 20), (272, 100), (150, 132), (176, 30)])
    img[rayo & ~ventana & (BAY < .22)] = C['madera_luz']
    fill(img, m_rect(0, 136, W, 140), 'madera', 'negro')
    suelo_tarima(img, 140, cx=220)
    # cuadro y cómoda
    fill(img, m_rect(20, 20, 64, 54), 'madera', 'negro')
    gradient(img, m_rect(23, 23, 61, 51), ['ciruela', 'noche'], (YY - 23) / 28.0)
    fill(img, m_poly([(23, 51), (36, 34), (46, 44), (52, 38), (61, 51)]), 'metal_osc')
    fill(img, m_rect(10, 96, 90, 136), 'madera', 'negro')
    for k in range(2):
        fill(img, m_rect(14 + k * 38, 100, 48 + k * 38, 132), 'madera_luz', 'negro')
        fill(img, m_rect(28 + k * 38, 114, 34 + k * 38, 117), 'metal', 'negro')
    fill(img, m_rect(6, 92, 94, 96), 'madera_brillo', 'negro')
    papel(img, [(18, 84), (50, 82), (52, 92), (20, 92)], gris=.3)
    garabatos(img, 22, 86, 48, 2, 'metal_osc', seed=3, paso=3)
    fill(img, m_ell(66, 90, 3, 2), 'metal_luz', 'negro'); line(img, 68, 90, 74, 91, 'metal')
    # teléfono sonando (el auricular tiembla en la horquilla)
    tx, ty = 134, 52
    telefono_pared(img, tx, ty)
    for (a, b) in [(-5, -2), (-8, 4), (-5, 10)]:
        line(img, tx + a, ty + b, tx + a - 5, ty + b - 2, 'hueso')
        line(img, tx + 27 - a, ty + b, tx + 32 - a, ty + b - 2, 'hueso')
    img[ty - 5, tx + 2:tx + 20] = C['metal_luz']
    chispazo(img, 116, 22, 'RRRING!')
    line(img, 132, 36, 138, 46, 'hueso')
    # Mikel a la derecha, girándose hacia el teléfono, extrañado
    mikel_torso(img, 226, 94, H, ancho=26, luz='der')
    mikel_cabeza(img, 226, 70, mira=-3, luz='der', expr='extrañado')
    draw_text(img, 248, 40, '?', 'hueso')
    franja_sub(img, .4)
    vineteado(img, .45, 190, 80)
    return img


def intro_4():
    """Primer plano: Mikel con el auricular en la oreja; la voz envejecida, en rojo."""
    img = nuevo()
    fondo = np.ones((H, W), bool)
    gradient(img, fondo, ['ciruela', 'noche', 'negro'], np.clip(np.abs(XX - 210) / 260.0 + YY / 360.0, 0, 1))
    img[((XX + YY) % 16 == 0) & (BAY < .35) & (YY < 140)] = C['ciruela']
    img[((XX - YY) % 16 == 0) & (BAY < .35) & (YY < 140)] = C['ciruela']
    glow(img, 340, 30, 130, 'contorno', .8)
    cx, cy, s = 214, 62, 2.0
    mikel_torso(img, cx, cy + 46, H, ancho=27, luz='der', s=2.0)
    mikel_cabeza(img, cx, cy, mira=-2, luz='der', expr='miedo', sudor=True, dura=True, luz_col='rojo_osc', s=s)
    # auricular contra la oreja (lado izquierdo del cuadro)
    ex = cx - 34
    aur = m_poly([(ex - 6, cy - 2), (ex + 6, cy - 6), (ex + 10, cy + 8), (ex + 6, cy + 14), (ex + 2, cy + 30), (ex + 8, cy + 44),
                  (ex - 2, cy + 50), (ex - 10, cy + 34), (ex - 8, cy + 14)])
    fill(img, aur, 'metal_luz', 'negro')
    img[aur & ~edge(aur) & (XX > ex + 2) & (BAY < .6)] = C['metal']
    img[aur & ~edge(aur) & (XX < ex - 5)] = C['hueso']
    glow(img, ex - 4, cy + 2, 30, 'rojo_osc', .55, under=(img == C['ciruela']).all(-1) | (img == C['noche']).all(-1))
    mano(img, [(ex - 14, cy + 14), (ex + 2, cy + 10), (ex + 6, cy + 24), (ex + 4, cy + 38), (ex - 12, cy + 40), (ex - 18, cy + 28)],
         luz='der', dedos=[(ex - 12, cy + 19, ex + 3, cy + 16), (ex - 12, cy + 25, ex + 4, cy + 23), (ex - 12, cy + 31, ex + 4, cy + 30)])
    manga(img, [(ex - 18, cy + 34), (ex + 2, cy + 38), (ex + 8, H), (ex - 24, H), (ex - 26, cy + 60)])
    cordon_espiral(img, [(ex - 2, cy + 50), (ex - 30, cy + 70), (ex - 40, 140), (ex - 70, 175)], 'metal_luz')
    bocadillo(img, 10, 8, 'ESTÁS CONTRATADO. EMPIEZAS ESTA NOCHE.', (ex - 6, cy - 6), borde='rojo', col='rojo', maxw=118)
    franja_sub(img, .45)
    vineteado(img, .45, 200, 80)
    return img


def mastil(img, base_x, base_y, top_y, ancho=10, piloto=True, col='negro'):
    lx = lambda y: base_x - ancho + (base_y - y) * (ancho - 2) / (base_y - top_y)
    rx = lambda y: base_x + ancho - (base_y - y) * (ancho - 2) / (base_y - top_y)
    line(img, base_x + 30, top_y + 24, base_x + 90, base_y, 'metal_negro')
    line(img, base_x - 30, top_y + 24, base_x - 90, base_y, 'metal_negro')
    line(img, base_x - ancho, base_y, base_x - 2, top_y, col)
    line(img, base_x + ancho, base_y, base_x + 2, top_y, col)
    y = base_y
    while y - 8 > top_y:
        line(img, lx(y), y, rx(y - 8), y - 8, col); line(img, rx(y), y, lx(y - 8), y - 8, col)
        line(img, lx(y), y, rx(y), y, col)
        y -= 8
    line(img, base_x, top_y, base_x, top_y - 6, col)
    line(img, base_x, top_y + 24, base_x + 30, top_y + 24, 'metal_negro')
    line(img, base_x, top_y + 24, base_x - 30, top_y + 24, 'metal_negro')
    if piloto:
        glow(img, base_x, top_y - 7, 16, 'rojo_osc', .9)
        img[top_y - 8:top_y - 6, base_x - 1:base_x + 1] = C['rojo']


def intro_5():
    """De noche, delante de la fachada de la Estación Kilohercio, con el mástil y su piloto rojo."""
    img = nuevo()
    cielo = m_rect(0, 0, W, 120)
    gradient(img, cielo, ['negro', 'noche', 'ciruela', 'morado_sombra'], (YY / 118.0) ** 1.2)
    rng = np.random.default_rng(21)
    for _ in range(60):
        x, y = rng.integers(0, W), rng.integers(0, 70)
        img[y, x] = C['metal_luz'] if rng.random() < .3 else C['metal']
    fill(img, m_ell(52, 30, 7, 7), 'hueso'); img[m_ell(55, 28, 6, 6)] = C['noche']
    fill(img, m_poly([(0, 100), (40, 84), (90, 92), (150, 74), (210, 90), (260, 80), (320, 94), (320, 122), (0, 122)]), 'ciruela')
    fill(img, m_poly([(0, 108), (60, 98), (130, 104), (200, 96), (320, 106), (320, 122), (0, 122)]), 'morado_sombra')
    mastil(img, 238, 62, 12, ancho=11, col='metal_negro')
    ed = m_rect(104, 60, 304, 128)
    fill(img, ed, 'ladrillo', 'negro')
    gradient(img, m_rect(105, 61, 303, 127), ['ciruela', 'ladrillo', 'suelo'], np.clip((XX - 105) / 300.0 + (YY - 61) / 160.0, 0, 1))
    for y in range(64, 127, 4):
        img[y, 105:303][(np.arange(198) + (y // 4 % 2) * 4) % 8 == 0] = C['suelo']
    fill(img, m_rect(98, 54, 310, 61), 'metal_negro', 'negro')
    fill(img, m_rect(150, 65, 262, 80), 'negro', 'metal_osc')
    draw_text(img, 158, 67, 'RADIO KILOHERCIO', 'metal')
    for wx in (116, 134, 274, 288):
        fill(img, m_rect(wx, 88, wx + 11, 104), 'noche', 'negro')
        img[88:104, wx + 5] = C['negro']
        img[m_rect(wx + 1, 89, wx + 5, 95) & (BAY < .25)] = C['metal_osc']
    puerta = m_rect(192, 90, 222, 128)
    fill(img, puerta, 'metal_negro', 'negro')
    img[90:128, 207] = C['negro']
    img[110, 203:206] = C['metal_luz']; img[110, 209:212] = C['metal_luz']
    # restos del precinto judicial (papel blanco, ya gris)
    line(img, 190, 100, 224, 112, 'metal_luz'); line(img, 190, 101, 224, 113, 'metal')
    fill(img, m_rect(186, 86, 228, 90), 'metal_osc', 'negro')
    # cartel de la carretera
    fill(img, m_rect(30, 96, 33, 128), 'metal_osc', 'negro')
    fill(img, m_rect(10, 86, 70, 98), 'hueso', 'negro')
    tiny(img, 14, 89, 'SAN MARTIN', 'negro')
    suelo = m_rect(0, 128, W, H)
    gradient(img, suelo, ['ciruela', 'suelo', 'negro'], (YY - 128) / 52.0)
    camino = m_poly([(192, 128), (222, 128), (190, 180), (100, 180)])
    gradient(img, camino, ['metal_osc', 'metal_negro', 'suelo'], (YY - 128) / 52.0)
    mikel_pequeno(img, 176, 138, luz='izq')
    img[m_poly([(170, 138), (184, 138), (204, 130), (194, 130)]) & (BAY < .6)] = C['negro']
    franja_sub(img, .4)
    vineteado(img, .35, 200, 70)
    return img


INTRO = [('intro_1', intro_1), ('intro_2', intro_2), ('intro_3', intro_3), ('intro_4', intro_4), ('intro_5', intro_5)]

if __name__ == '__main__':
    for name, fn in INTRO:
        guardar(fn(), name, name)
    print('OK intro')
