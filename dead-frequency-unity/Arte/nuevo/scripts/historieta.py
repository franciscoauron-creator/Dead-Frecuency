"""Viñetas de prueba de la historieta de fin de noche (pixel art 320x180 -> x4).
Paleta cerrada: cada píxel es un color de la paleta (sin mezclas)."""
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from dfraster import write_png, nearest_upscale

OUT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
W, H = 320, 180

PAL = {
    'negro': '#060606', 'contorno': '#2a1206',
    'piel_luz': '#f6ba42', 'piel': '#ea8a2a', 'piel_sombra': '#ae5417', 'piel_honda': '#5a1e12',
    'pelo_brillo': '#d2961e', 'pelo': '#9e6613', 'pelo_med': '#7e4e12', 'pelo_sombra': '#4e2a06',
    'sudadera': '#12122a', 'sudadera_luz': '#1e1e2a', 'sudadera_marron': '#522f19',
    'morado': '#72365a', 'morado_sombra': '#361e36', 'cremallera': '#c68534',
    'noche': '#12122a', 'ciruela': '#2a1e2a', 'ladrillo': '#2a1e1e', 'madera': '#4e2a06',
    'madera_luz': '#7e4e12', 'madera_brillo': '#8a5a12', 'suelo': '#120606',
    'metal_luz': '#8c8b86', 'metal': '#4a4a48', 'metal_osc': '#2a2a2a', 'metal_negro': '#1e1e1e',
    'rojo': '#8a1a1a', 'rojo_osc': '#5a0f0f', 'hueso': '#ecebe6', 'papel': '#c68534',
}
C = {k: np.array([int(v[1:3], 16), int(v[3:5], 16), int(v[5:7], 16)], np.uint8) for k, v in PAL.items()}
BAYER = (np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) + 0.5) / 16
YY, XX = np.mgrid[0:H, 0:W]
BAY = BAYER[YY % 4, XX % 4]

# ---------- fuente 5x7 propia (mayúsculas + tildes españolas) ----------
G = {
 'A': ".###.|#...#|#...#|#####|#...#|#...#|#...#", 'B': "####.|#...#|#...#|####.|#...#|#...#|####.",
 'C': ".###.|#...#|#....|#....|#....|#...#|.###.", 'D': "####.|#...#|#...#|#...#|#...#|#...#|####.",
 'E': "#####|#....|#....|####.|#....|#....|#####", 'F': "#####|#....|#....|####.|#....|#....|#....",
 'G': ".###.|#...#|#....|#.###|#...#|#...#|.####", 'H': "#...#|#...#|#...#|#####|#...#|#...#|#...#",
 'I': ".###.|..#..|..#..|..#..|..#..|..#..|.###.", 'J': "..###|...#.|...#.|...#.|...#.|#..#.|.##..",
 'K': "#...#|#..#.|#.#..|##...|#.#..|#..#.|#...#", 'L': "#....|#....|#....|#....|#....|#....|#####",
 'M': "#...#|##.##|#.#.#|#.#.#|#...#|#...#|#...#", 'N': "#...#|##..#|#.#.#|#..##|#...#|#...#|#...#",
 'O': ".###.|#...#|#...#|#...#|#...#|#...#|.###.", 'P': "####.|#...#|#...#|####.|#....|#....|#....",
 'Q': ".###.|#...#|#...#|#...#|#.#.#|#..#.|.##.#", 'R': "####.|#...#|#...#|####.|#.#..|#..#.|#...#",
 'S': ".####|#....|#....|.###.|....#|....#|####.", 'T': "#####|..#..|..#..|..#..|..#..|..#..|..#..",
 'U': "#...#|#...#|#...#|#...#|#...#|#...#|.###.", 'V': "#...#|#...#|#...#|#...#|#...#|.#.#.|..#..",
 'W': "#...#|#...#|#...#|#.#.#|#.#.#|##.##|#...#", 'X': "#...#|#...#|.#.#.|..#..|.#.#.|#...#|#...#",
 'Y': "#...#|#...#|.#.#.|..#..|..#..|..#..|..#..", 'Z': "#####|....#|...#.|..#..|.#...|#....|#####",
 '0': ".###.|#...#|#..##|#.#.#|##..#|#...#|.###.", '1': "..#..|.##..|..#..|..#..|..#..|..#..|.###.",
 '2': ".###.|#...#|....#|...#.|..#..|.#...|#####", '3': "####.|....#|....#|.###.|....#|....#|####.",
 '4': "...#.|..##.|.#.#.|#..#.|#####|...#.|...#.", '5': "#####|#....|####.|....#|....#|#...#|.###.",
 '6': ".###.|#....|#....|####.|#...#|#...#|.###.", '7': "#####|....#|...#.|..#..|.#...|.#...|.#...",
 '8': ".###.|#...#|#...#|.###.|#...#|#...#|.###.", '9': ".###.|#...#|#...#|.####|....#|....#|.###.",
 '.': ".|.|.|.|.|.|#", ',': "..|..|..|..|..|.#|.#|#.", ':': ".|.|#|.|.|#|.", ';': "..|..|.#|..|..|.#|.#|#.",
 '!': "#|#|#|#|#|.|#", '¡': "#|.|#|#|#|#|#", '?': ".###.|#...#|....#|...#.|..#..|.....|..#..",
 '¿': "..#..|.....|..#..|.#...|#....|#...#|.###.", '-': "...|...|...|###|...|...|...",
 '«': "......|..#..#|.#..#.|#..#..|.#..#.|..#..#|......", '»': "......|#..#..|.#..#.|..#..#|.#..#.|#..#..|......",
 "'": "#|#|.|.|.|.|.", ' ': "...|...|...|...|...|...|...",
}
ACC = {'Á': ('A', "...#.|..#.."), 'É': ('E', "...#.|..#.."), 'Í': ('I', "...#.|..#.."),
       'Ó': ('O', "...#.|..#.."), 'Ú': ('U', "...#.|..#.."), 'Ñ': ('N', ".##.#|#..#."), 'Ü': ('U', ".#.#.|.....")}


def glyph_rows(ch):
    if ch in ACC:
        base, acc = ACC[ch]
        return acc.split('|') + G[base].split('|')
    return ['.....', '.....'] + G.get(ch, G['?']).split('|')


def text_width(s):
    return sum(len(glyph_rows(c)[2]) + 1 for c in s) - 1


def draw_text(img, x, y, s, col):
    """y = parte alta de la caja de 9 filas (2 de tilde + 7 de letra)."""
    for ch in s.upper():
        rows = glyph_rows(ch)
        for j, r in enumerate(rows):
            for i, v in enumerate(r):
                if v == '#' and 0 <= y + j < H and 0 <= x + i < W:
                    img[y + j, x + i] = C[col]
        x += len(rows[2]) + 1


def wrap(s, maxw):
    lines, cur = [], ''
    for w in s.split():
        t = (cur + ' ' + w).strip()
        if text_width(t) <= maxw:
            cur = t
        else:
            lines.append(cur); cur = w
    return lines + [cur]


# ---------- primitivas pixel ----------
def m_poly(pts):
    pts = np.array(pts, float)
    X = XX + .5; Y = YY + .5
    inside = np.zeros((H, W), bool)
    for (x0, y0), (x1, y1) in zip(pts, np.roll(pts, -1, 0)):
        if y0 == y1:
            continue
        cond = (Y >= min(y0, y1)) & (Y < max(y0, y1))
        xi = x0 + (Y - y0) * (x1 - x0) / (y1 - y0)
        inside ^= cond & (X < xi)
    return inside


def m_ell(cx, cy, rx, ry):
    return ((XX + .5 - cx) / rx) ** 2 + ((YY + .5 - cy) / ry) ** 2 <= 1


def m_rect(x0, y0, x1, y1):
    return (XX >= x0) & (XX < x1) & (YY >= y0) & (YY < y1)


def edge(m):
    e = np.zeros_like(m)
    e[1:] |= m[1:] & ~m[:-1]; e[:-1] |= m[:-1] & ~m[1:]
    e[:, 1:] |= m[:, 1:] & ~m[:, :-1]; e[:, :-1] |= m[:, :-1] & ~m[:, 1:]
    return e


def fill(img, m, col, out=None):
    img[m] = C[col]
    if out:
        img[edge(m)] = C[out]


def dith(img, m, c1, c2, t):
    """t (escalar o array 0..1): proporción de c2, con trama Bayer 4x4."""
    t = np.broadcast_to(t, (H, W))
    img[m & (BAY >= t)] = C[c1]
    img[m & (BAY < t)] = C[c2]


def gradient(img, m, cols, t):
    t = np.clip(t, 0, 1) * (len(cols) - 1)
    i = np.minimum(t.astype(int), len(cols) - 2)
    f = t - i
    for k in range(len(cols) - 1):
        mk = m & (i == k)
        dith(img, mk, cols[k], cols[k + 1], f)


def glow(img, cx, cy, r, col, strength=1.0, under=None):
    d = np.sqrt((XX + .5 - cx) ** 2 + (YY + .5 - cy) ** 2) / r
    t = np.clip(1 - d, 0, 1) ** 1.5 * strength
    m = (BAY < t) & (under if under is not None else True)
    img[m] = C[col]


def line(img, x0, y0, x1, y1, col):
    n = int(max(abs(x1 - x0), abs(y1 - y0))) + 1
    for k in range(n + 1):
        x = int(round(x0 + (x1 - x0) * k / n)); y = int(round(y0 + (y1 - y0) * k / n))
        if 0 <= x < W and 0 <= y < H:
            img[y, x] = C[col]


def cartela(img, x, y, w, s, col='hueso'):
    lines = wrap(s, w - 10)
    h = len(lines) * 11 + 7
    fill(img, m_rect(x, y, x + w, y + h), 'negro')
    fill(img, edge(m_rect(x + 1, y + 1, x + w - 1, y + h - 1)), 'rojo_osc')
    for i, l in enumerate(lines):
        draw_text(img, x + 5, y + 2 + i * 11, l, col)
    return h


def bocadillo(img, x, y, s, tail, borde='hueso', fondo='negro', col='hueso', maxw=110):
    lines = wrap(s, maxw)
    w = max(text_width(l) for l in lines) + 10; h = len(lines) * 11 + 6
    body = m_rect(x + 2, y, x + w - 2, y + h) | m_rect(x, y + 2, x + w, y + h - 2) | m_rect(x + 1, y + 1, x + w - 1, y + h - 1)
    tx, ty = tail
    mx = min(max(tx, x + 8), x + w - 14)
    t = m_poly([(mx, y + h - 1), (mx + 8, y + h - 1), (tx, ty)])
    m = body | t
    fill(img, m, fondo, borde)
    for i, l in enumerate(lines):
        draw_text(img, x + 5, y + 1 + i * 11, l, col)


def chispazo(img, cx, cy, s, col='hueso'):
    """Globo de ruido dentado (onomatopeya)."""
    tw = text_width(s); rx = tw / 2 + 16; ry = 15
    ang = np.linspace(0, 2 * np.pi, 22, endpoint=False)
    pts = [(cx + (rx if k % 2 == 0 else rx - 6) * np.cos(a), cy + (ry if k % 2 == 0 else ry - 5) * np.sin(a))
           for k, a in enumerate(ang)]
    fill(img, m_poly(pts), 'negro', col)
    draw_text(img, int(cx - tw / 2), int(cy - 6), s, col)


def cabeza_mikel(img, cx, cy, s=1.0, luz='izq', ojos=True):
    """Cabeza pequeña de Mikel (pelo largo rubio-oliva, flequillo)."""
    pelo = m_ell(cx, cy - 1 * s, 9 * s, 10 * s) | m_poly([(cx - 9 * s, cy - 2 * s), (cx - 11 * s, cy + 9 * s), (cx - 5 * s, cy + 6 * s)]) \
        | m_poly([(cx + 9 * s, cy - 2 * s), (cx + 11 * s, cy + 9 * s), (cx + 5 * s, cy + 6 * s)])
    fill(img, pelo, 'pelo', 'negro')
    cara = m_ell(cx, cy + 3 * s, 6 * s, 7.5 * s)
    lado = (XX < cx) if luz == 'izq' else (XX >= cx)
    fill(img, cara & lado, 'piel')
    fill(img, cara & ~lado, 'piel_honda')
    fill(img, cara & lado & (BAY < .25) & (np.abs(XX - cx) < 3 * s), 'piel_luz')
    img[edge(cara) & (YY > cy + 3 * s)] = C['negro']
    flequillo = m_poly([(cx - 7 * s, cy - 3 * s), (cx + 7 * s, cy - 3 * s), (cx + 6 * s, cy + 1 * s), (cx + 3 * s, cy - 1 * s),
                        (cx + 1 * s, cy + 2 * s), (cx - 1 * s, cy - 1 * s), (cx - 4 * s, cy + 2 * s), (cx - 6 * s, cy)])
    fill(img, flequillo, 'pelo')
    fill(img, flequillo & (BAY < .3), 'pelo_brillo' if luz == 'izq' else 'pelo_med')
    if ojos:
        for ex in (-3, 2):
            x = int(cx + ex * s); y = int(cy + 3 * s)
            img[y, x] = C['hueso']; img[y, x + 1] = C['negro']
            img[y - 1, x:x + 2] = C['piel_honda']
        img[int(cy + 7 * s), int(cx - 1):int(cx + 2)] = C['piel_honda']


# ---------- viñeta 1: salida de la emisora al amanecer ----------
def v1():
    img = np.zeros((H, W, 3), np.uint8)
    sky = m_rect(0, 0, W, 140)
    gradient(img, sky, ['noche', 'ciruela', 'piel_honda', 'piel_sombra', 'piel'], (YY / 128.0) ** 1.4)
    rng = np.random.default_rng(7)
    for _ in range(25):
        x, y = rng.integers(0, W), rng.integers(0, 40)
        img[y, x] = C['metal_luz']
    fill(img, m_ell(262, 132, 15, 15), 'piel_luz')
    fill(img, m_ell(262, 132, 9, 9), 'hueso')
    # ciudad lejana (genérica) con dos agujas
    sil = [(150, 140), (150, 126), (162, 126), (162, 121), (178, 121), (178, 128), (196, 128), (196, 116), (200, 104), (204, 116),
           (210, 116), (210, 108), (214, 96), (218, 108), (218, 124), (236, 124), (236, 130), (284, 130), (284, 122), (300, 122),
           (300, 127), (320, 127), (320, 140)]
    fill(img, m_poly(sil), 'ciruela')
    # suelo
    fill(img, m_rect(0, 140, W, H), 'suelo')
    fill(img, m_rect(0, 140, W, 143), 'ladrillo')
    gradient(img, m_rect(0, 143, W, H), ['ladrillo', 'suelo', 'negro'], (YY - 143) / 37.0)
    # mástil de celosía
    for y in range(8, 72, 2):
        pass
    lx = lambda y: 60 + (y - 72) * (60 - 68) / (72 - 6)
    rx = lambda y: 80 + (y - 72) * (80 - 72) / (72 - 6)
    line(img, 60, 72, 68, 6, 'negro'); line(img, 80, 72, 72, 6, 'negro')
    for y in range(70, 10, -8):
        line(img, lx(y), y, rx(y - 8), y - 8, 'negro'); line(img, rx(y), y, lx(y - 8), y - 8, 'negro')
        line(img, lx(y), y, rx(y), y, 'negro')
    line(img, 70, 6, 70, 1, 'negro')
    glow(img, 70, 3, 6, 'rojo_osc'); img[2:4, 69:71] = C['rojo']
    # edificio de la emisora
    b = m_rect(16, 70, 150, 141)
    fill(img, b, 'ladrillo', 'negro')
    gradient(img, m_rect(17, 71, 149, 140), ['ladrillo', 'ciruela'], (XX - 17) / 132.0 * .6)
    fill(img, m_rect(12, 66, 154, 71), 'metal_negro', 'negro')
    for wx in range(26, 116, 22):
        for wy in (90,):
            fill(img, m_rect(wx, wy, wx + 12, wy + 14), 'noche', 'negro')
    fill(img, m_rect(92, 90, 104, 104), 'cremallera', 'negro')  # ventana con luz encendida
    img[91:103, 98] = C['negro']
    fill(img, m_rect(30, 74, 98, 85), 'negro')
    draw_text(img, 34, 74, 'KILOHERCIO', 'rojo')
    # puerta abierta con luz
    fill(img, m_rect(118, 108, 136, 141), 'negro')
    gradient(img, m_rect(119, 109, 135, 141), ['piel_luz', 'piel', 'piel_sombra'], (YY - 109) / 32.0)
    dith(img, m_poly([(119, 141), (135, 141), (146, 152), (112, 152)]) & (YY > 141), 'suelo', 'piel_honda', .35)
    # Mikel de espaldas/3-4, caminando a la derecha
    sombra = m_poly([(150, 141), (162, 141), (112, 150), (96, 150)])
    img[sombra & (BAY < .7)] = C['negro']
    legs = m_poly([(150, 128), (156, 128), (154, 141), (149, 141)]) | m_poly([(157, 128), (163, 128), (166, 140), (160, 141)])
    fill(img, legs, 'sudadera_luz', 'negro')
    img[140, 148:155] = C['negro']; img[140, 160:168] = C['negro']
    body = m_poly([(147, 112), (165, 112), (167, 130), (146, 130)])
    fill(img, body, 'sudadera', 'negro')
    img[body & ~edge(body) & (XX > 160)] = C['sudadera_luz']
    fill(img, m_poly([(145, 113), (149, 113), (149, 127), (145, 125)]), 'sudadera', 'negro')
    # cabeza de espaldas: melena, oreja y mejilla iluminadas por el sol de la derecha
    pelo = m_ell(157, 101, 8, 9) | m_poly([(149, 101), (147, 113), (167, 113), (165, 101)])
    fill(img, pelo, 'pelo', 'negro')
    img[pelo & ~edge(pelo) & (XX > 160) & (BAY < .45)] = C['pelo_brillo']
    img[pelo & ~edge(pelo) & (XX < 153) & (BAY < .5)] = C['pelo_sombra']
    fill(img, m_rect(165, 103, 167, 109), 'piel_sombra', None); img[104:108, 165] = C['piel']
    cartela(img, 178, 6, 136, 'AMANECÍA SOBRE LEÓN. SALÍ DE LA EMISORA CON LA ESTÁTICA TODAVÍA METIDA EN LOS OÍDOS.')
    return img


# ---------- viñeta 2: la caja con 5.000 pesetas ----------
def billete(img, cx, cy, ang, texto=True):
    a = np.radians(ang); w, h = 34, 15
    ca, sa = np.cos(a), np.sin(a)
    P = lambda x, y: (cx + x * ca - y * sa, cy + x * sa + y * ca)
    m = m_poly([P(-w, -h), P(w, -h), P(w, h), P(-w, h)])
    fill(img, m, 'papel', 'pelo_sombra')
    inner = m_poly([P(-w + 3, -h + 3), P(w - 3, -h + 3), P(w - 3, h - 3), P(-w + 3, h - 3)])
    img[edge(inner) & (BAY < .6)] = C['madera_brillo']
    ov = m_ell(*P(16, 0), 7, 8)
    fill(img, ov, 'madera_brillo', 'pelo_sombra')
    if texto:
        x0, y0 = P(-28, -10)
        draw_text(img, int(x0), int(y0), '5000', 'pelo_sombra')
        x1, y1 = P(-28, 1)
        draw_text(img, int(x1), int(y1), 'PTAS', 'piel_honda')


def v2():
    img = np.zeros((H, W, 3), np.uint8)
    d = np.sqrt(((XX - 160) / 170.0) ** 2 + ((YY - 100) / 110.0) ** 2)
    gradient(img, np.ones((H, W), bool), ['madera_brillo', 'madera_luz', 'madera', 'contorno', 'suelo', 'negro'], d)
    for y in range(4, H, 9):
        line(img, 0, y, W, y + 6, 'contorno') if (y // 9) % 2 else None
    # tapa abierta
    fill(img, m_poly([(84, 66), (236, 66), (226, 24), (94, 24)]), 'metal_osc', 'negro')
    fill(img, edge(m_poly([(90, 62), (230, 62), (222, 28), (98, 28)])) , 'metal')
    # interior
    fill(img, m_poly([(84, 66), (236, 66), (244, 104), (76, 104)]), 'metal_negro', 'negro')
    gradient(img, m_poly([(86, 68), (234, 68), (241, 103), (79, 103)]), ['negro', 'metal_negro'], (YY - 68) / 35.0)
    billete(img, 132, 88, -6, texto=False)
    billete(img, 186, 86, 9, texto=False)
    billete(img, 158, 92, -2)
    # frontal de la caja
    front = m_poly([(76, 104), (244, 104), (244, 150), (76, 150)])
    fill(img, front, 'metal', 'negro')
    gradient(img, m_rect(77, 105, 243, 149), ['metal_luz', 'metal', 'metal_osc'], (YY - 105) / 44.0)
    fill(img, m_rect(150, 112, 170, 124), 'metal_osc', 'negro')
    img[117:120, 159:161] = C['negro']
    fill(img, m_rect(76, 104, 244, 106), 'metal_luz')
    # mano de Mikel entrando desde abajo a la derecha
    manga = m_poly([(320, 150), (320, 180), (262, 180), (250, 150), (280, 132)])
    fill(img, manga, 'sudadera', 'negro')
    img[manga & ~edge(manga) & (BAY < .35) & (XX < 290)] = C['sudadera_luz']
    mano = m_poly([(252, 150), (232, 128), (214, 118), (210, 112), (218, 112), (232, 118), (228, 106), (234, 104), (244, 120),
                   (262, 128), (282, 134)])
    fill(img, mano, 'piel', 'negro')
    img[mano & ~edge(mano) & (YY > 128)] = C['piel_sombra']
    img[mano & ~edge(mano) & (XX < 228) & (BAY < .4)] = C['piel_luz']
    line(img, 220, 115, 232, 121, 'piel_honda'); line(img, 236, 112, 242, 122, 'piel_honda')
    cartela(img, 6, 6, 150, 'CINCO MIL PESETAS EN UNA CAJA. NADIE SUPO DECIRME QUIÉN LA HABÍA DEJADO.')
    return img


# ---------- viñeta 3: la radio del dormitorio se enciende sola ----------
def v3():
    img = np.zeros((H, W, 3), np.uint8)
    gradient(img, np.ones((H, W), bool), ['ciruela', 'noche', 'suelo', 'negro'], (YY / 180.0) * .7 + np.abs(XX - 160) / 600.0)
    # ventana con persiana: luz gris del alba
    fill(img, m_rect(232, 16, 302, 84), 'negro')
    for y in range(18, 83, 4):
        fill(img, m_rect(234, y, 300, y + 2), 'ciruela')
        fill(img, m_rect(234, y + 2, 300, y + 3), 'noche')
        img[y, 234:300][::3] = C['metal_osc']
    # luz de la radio sobre la pared
    glow(img, 76, 104, 90, 'rojo_osc', 0.9)
    glow(img, 76, 104, 45, 'rojo', 0.6)
    # cama
    fill(img, m_poly([(130, 120), (320, 112), (320, 180), (122, 180)]), 'morado_sombra', 'negro')
    gradient(img, m_poly([(132, 122), (320, 114), (320, 180), (124, 180)]), ['morado', 'morado_sombra', 'ciruela'], (XX - 124) / 200.0)
    for x in range(150, 320, 26):
        line(img, x, 120, x - 14, 180, 'ciruela')
    fill(img, m_ell(272, 110, 34, 9), 'metal_osc', 'negro')
    # Mikel incorporado en la cama
    torso = m_poly([(196, 94), (236, 94), (244, 130), (190, 132)])
    fill(img, torso, 'morado', 'negro')
    img[torso & ~edge(torso) & (XX > 222)] = C['morado_sombra']
    img[torso & ~edge(torso) & (XX < 204) & (BAY < .5)] = C['piel_honda']
    brazo = m_poly([(194, 100), (186, 124), (176, 128), (180, 132), (194, 128), (202, 104)])
    fill(img, brazo, 'piel', 'negro')
    img[brazo & ~edge(brazo) & (XX > 192)] = C['piel_sombra']
    fill(img, m_rect(211, 86, 222, 96), 'piel_sombra', 'negro')
    cabeza_mikel(img, 216, 70, 1.7, luz='izq')
    # mesilla
    mes = m_rect(36, 122, 116, 180)
    fill(img, mes, 'contorno', 'negro')
    fill(img, m_rect(40, 132, 112, 150), 'madera', 'negro'); img[140, 72:80] = C['madera_brillo']
    fill(img, m_rect(36, 120, 116, 124), 'madera', 'negro')
    # radio de baquelita
    fill(img, m_poly([(50, 92), (102, 92), (106, 120), (46, 120)]), 'ladrillo', 'negro')
    fill(img, m_poly([(60, 92), (64, 84), (88, 84), (92, 92)]) & ~m_poly([(64, 92), (67, 87), (85, 87), (88, 92)]), 'metal_negro', 'negro')
    for y in range(97, 116, 3):
        line(img, 53, y, 72, y, 'negro')
    dial = m_rect(78, 97, 101, 114)
    fill(img, dial, 'piel_luz', 'negro')
    for x in range(81, 100, 3):
        img[98:100, x] = C['piel_sombra']
    line(img, 93, 98, 90, 112, 'rojo')
    fill(img, m_ell(58, 117, 3, 3), 'metal', 'negro'); fill(img, m_ell(97, 117, 3, 3), 'metal', 'negro')
    glow(img, 89, 105, 16, 'piel', .5, under=~m_poly([(50, 92), (102, 92), (106, 120), (46, 120)]))
    # sonido
    chispazo(img, 70, 66, 'KSSSHHH...')
    bocadillo(img, 104, 28, '¿SIGUES AHÍ, MIKEL?', (96, 92), borde='rojo', col='rojo', maxw=110)
    cartela(img, 6, 140, 150 - 6 - 4 + 30, 'A LAS SEIS Y DIEZ, LA RADIO DEL DORMITORIO SE ENCENDIÓ SOLA.')
    return img


if __name__ == '__main__':
    for name, fn in (('vineta_01_amanecer', v1), ('vineta_02_caja', v2), ('vineta_03_radio', v3)):
        im = fn()
        write_png(os.path.join(OUT, name + '_320x180.png'), im)
        write_png(os.path.join(OUT, name + '_x4.png'), nearest_upscale(im, 4))
    # muestra de paleta y fuente
    sw = np.zeros((H, W, 3), np.uint8)
    for i, k in enumerate(PAL):
        x, y = 4 + (i % 8) * 39, 4 + (i // 8) * 22
        sw[y:y + 12, x:x + 36] = C[k]
    draw_text(sw, 4, 100, 'ABCDEFGHIJKLMNÑOPQRSTUVWXYZ', 'hueso')
    draw_text(sw, 4, 113, 'ÁÉÍÓÚÜ 0123456789 .,:;¡!¿?-«»', 'hueso')
    draw_text(sw, 4, 130, '¿SIGUES AHÍ, MIKEL?', 'rojo')
    write_png(os.path.join(OUT, 'historieta_paleta_fuente_x4.png'), nearest_upscale(sw, 4))
    print('OK')
