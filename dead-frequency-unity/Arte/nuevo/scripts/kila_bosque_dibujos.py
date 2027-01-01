# Dibujos del minijuego «Kila y la miel» (1-1-2027, fran: «un juego pixelar 2d en el que jugaremos como kila», «16 bits»).
# Todo se dibuja aquí, píxel a píxel, con rampas cortas de color y contorno oscuro, y en color de 15 bits (32 niveles por canal), como las
# consolas de 16 bits. Sale Assets/Resources/UI/KilaBosque/dibujos.bytes, que lee KilaBosqueJuego.cs, y una hoja PNG para mirarla.
#   python3 kila_bosque_dibujos.py [hoja.png]
import math, os, random, struct, sys
from PIL import Image

AQUI = os.path.dirname(os.path.abspath(__file__))
SALIDA = os.path.join(AQUI, '..', '..', '..', 'Assets', 'Resources', 'UI', 'KilaBosque', 'dibujos.bytes')

def hx(s): s = s.lstrip('#'); return tuple(int(s[i:i+2], 16) for i in (0, 2, 4))
def ramp(*c): return [hx(x) for x in c]          # de oscuro a claro
PELO = ramp('4a2616', '7a4420', 'a8682f', 'cf9148', 'ecb968')
CARA = ramp('6a7890', 'a9b7cc', 'dbe4ee', 'f6f8fa', 'ffffff')
ENCAJE = ramp('8f8266', 'c9bd98', 'efe6c8', 'fffbe8')
LAZO = ramp('4e0c18', '8c1826', 'c42c36', 'ea5a54')
RADIO = ramp('2c160e', '522c1a', '7c4828', 'a66a3c')
LATON = ramp('6a4410', 'b0802a', 'ecc65a')
NEGRO = ramp('08060c', '14101c', '2a2436', '4a4460')
TINTA = hx('1c0e12')
HOJA = ramp('0c2420', '143c2c', '1e5a34', '34803c', '62a848', '9ccc5c')
PINO = ramp('081e24', '0e3030', '164840', '24664c', '3e8a58', '6cae68')
OTONO = ramp('3a1414', '642418', '98401c', 'c86a24', 'e89c3c', 'f8cc64')
TRONCO = ramp('24141a', '402620', '64402c', '8c6040', 'b4885a')
PIEDRA = ramp('242432', '40465a', '666e82', '929cac', 'c0c8d0')
AGUA = ramp('10244c', '183c70', '225a94', '3a82b4', '74b8d4', 'c0e8ec')
TIERRA = ramp('3e2818', '5c4026', '7c5a34', '9c7846', 'b8965c')
HIERBA = ramp('143424', '1e4a2c', '2c6434', '40803e', '5e9c48', '8cbc58')
SECO = ramp('2a1c22', '4a3436', '6e5450', '947a6c', 'baa48e')
MIEL = ramp('7a3408', 'b85c0c', 'e88c18', 'fcbc38', 'fff09c')
TRAJE = ramp('3a2a22', '6a5038', '9c7e58', 'c4a67a', 'e2cba0')
TELA = ramp('1e2434', '343e54', '525f78', '76849a')
TELON = ramp('2c060e', '560c18', '881824', 'b42c30', 'd8524a')
METAL = ramp('1e222c', '3c4450', '68727e', '9aa4ac', 'd4dadc')

class L:
    """Un lienzo pequeño."""
    def __init__(s, w, h): s.w, s.h, s.p = w, h, [None] * (w * h)
    def g(s, x, y): return s.p[y * s.w + x] if 0 <= x < s.w and 0 <= y < s.h else None
    def s(s, x, y, c):
        x, y = int(x), int(y)
        if 0 <= x < s.w and 0 <= y < s.h: s.p[y * s.w + x] = c
    def r(s, x, y, w, h, c):
        for j in range(h):
            for i in range(w): s.s(x + i, y + j, c)
    def ov(s, cx, cy, rx, ry, R, luz=(-0.5, -0.65), dur=1.0, base=0.0, dentro=None, trama=True):
        """Bola sombreada con una rampa; la luz viene de arriba a la izquierda. Entre tonos, trama de tablero."""
        for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
            for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
                u, v = (x + .5 - cx) / rx, (y + .5 - cy) / ry; d = u * u + v * v
                if d > 1: continue
                if dentro and s.g(x, y) is None: continue
                z = math.sqrt(1 - d); k = (u * luz[0] + v * luz[1]) * .62 * dur + z * .42 + .22 + base
                f = max(0, min(.999, k)) * len(R); i = int(f)
                if trama and f - i > .74 and (x + y) & 1 and i + 1 < len(R): i += 1
                s.s(x, y, R[i])
    def li(s, x0, y0, x1, y1, c, g=1):
        n = int(max(abs(x1 - x0), abs(y1 - y0), 1))
        for i in range(n + 1): s.r(round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n), g, g, c)
    def borde(s, c=TINTA, abajo=True):
        """Contorno por fuera."""
        q = list(s.p)
        for y in range(s.h):
            for x in range(s.w):
                if s.g(x, y) is None and any(s.g(x + a, y + b) is not None for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))): q[y * s.w + x] = c
        s.p = q; return s
    def pon(s, o, x, y):
        for j in range(o.h):
            for i in range(o.w):
                c = o.g(i, j)
                if c is not None: s.s(x + i, y + j, c)
        return s
    def espejo(s):
        o = L(s.w, s.h); o.p = [s.g(s.w - 1 - x, y) for y in range(s.h) for x in range(s.w)]; return o
    def img(s, k=1, fondo=None):
        im = Image.new('RGBA', (s.w, s.h)); im.putdata([(c + (255,)) if c else ((fondo + (255,)) if fondo else (0, 0, 0, 0)) for c in s.p]); return im.resize((s.w * k, s.h * k), 0)

dibujos = {}
def guarda(nombre, l, ax=None, ay=None): dibujos[nombre] = (l, l.w // 2 if ax is None else ax, l.h if ay is None else ay)

# ------------------------------------------------------------------ Kila: osa marrón con cara blanca de porcelana, encaje, lazo, radio y sombrerito
def kila(dir, paso, cara='normal'):
    """dir: abajo, arriba, lado (mira a la derecha). paso 0..3 (0 y 2, apoyo). 32 x 40, pies en y=38."""
    l = L(32, 42); sube = 1 if paso in (1, 3) else 0; y = 2 - sube; pie = {0: (0, 0), 1: (2, 0), 2: (0, 0), 3: (0, 2)}[paso]
    balan = {0: 0, 1: 1, 2: 0, 3: -1}[paso]
    if dir == 'lado':
        z = {0: (0, 0), 1: (3, -3), 2: (0, 0), 3: (-3, 3)}[paso]
        # pierna del fondo
        l.ov(15 + z[1], 35 - (1 if z[1] > 0 else 0), 4, 4, PELO[:3]); l.ov(16.5 + z[1], 37.3 - (1 if z[1] > 0 else 0), 4.2, 2.2, PELO[:3])
        l.ov(5.5, 31 + y - 1, 2.3, 2.3, PELO)                                   # rabito
        l.ov(14, 28 + y - 1, 8.6, 8.2, PELO)                                   # cuerpo
        l.ov(17 + z[0], 35 - (1 if z[0] > 0 else 0), 4.2, 4.2, PELO); l.ov(18.5 + z[0], 37.5 - (1 if z[0] > 0 else 0), 4.4, 2.3, PELO)
        l.borde(); c = L(32, 42)
        c.r(20, 25 + y - 1, 6, 9, RADIO[2]); c.r(20, 25 + y - 1, 6, 1, RADIO[3]); c.r(20, 33 + y - 1, 6, 1, RADIO[1]); c.r(25, 27 + y - 1, 1, 5, LATON[1]); c.r(26, 31 + y - 1, 1, 1, LATON[2]); c.borde(); l.pon(c, 0, 0)
        b = L(32, 42); b.ov(14 + balan * 1.6, 25 + y - 1, 3.3, 3.6, PELO); b.ov(16.5 + balan * 2.2, 28.5 + y - 1, 3.1, 3.1, PELO); b.borde(PELO[0]); l.pon(b, 0, 0)
        e = L(32, 42); e.ov(15, 20.5 + y - 1, 8, 2.9, ENCAJE)
        for x in range(8, 23, 3): e.s(x, 23 + y - 1, ENCAJE[1])
        e.borde(ENCAJE[0]); l.pon(e, 0, 0)
        o = L(32, 42); o.ov(9, 5.5 + y, 3.6, 3.6, PELO); o.ov(9.4, 6 + y, 1.8, 1.8, PELO[:2]); o.borde(); l.pon(o, 0, 0)
        h = L(32, 42); h.ov(14.5, 12 + y, 9.6, 8.6, PELO); h.borde(); l.pon(h, 0, 0)
        f = L(32, 42); f.ov(18.6, 12.6 + y, 6.1, 6.9, CARA, base=.1); f.ov(23, 14.8 + y, 3.1, 2.5, CARA, base=.12); f.borde(CARA[0]); l.pon(f, 0, 0)
        l.r(25, 13 + y, 2, 2, NEGRO[1]); l.s(25, 13 + y, NEGRO[3])
        if cara == 'llora': l.r(19, 13 + y, 4, 1, NEGRO[0])
        else: l.ov(20.5, 11.8 + y, 1.9, 2.3, NEGRO[:2]); l.s(20, 11 + y, CARA[3])
        l.s(20, 15 + y, NEGRO[3]); l.s(20, 16 + y, NEGRO[3]); l.r(23, 17 + y, 2, 1, CARA[0])
        z2 = L(32, 42); z2.r(18, 20 + y - 1, 3, 3, LAZO[2]); z2.r(21, 19 + y - 1, 3, 4, LAZO[2]); z2.s(21, 20 + y - 1, LAZO[3]); z2.r(19, 23 + y - 1, 2, 2, LAZO[1]); z2.borde(LAZO[0]); l.pon(z2, 0, 0)
        s = L(32, 42); s.r(9, 3 + y, 9, 1, NEGRO[1]); s.r(11, -1 + y, 5, 4, NEGRO[1]); s.r(11, 2 + y, 5, 1, LAZO[2]); s.s(12, y, NEGRO[3]); l.pon(s, 0, 0)
        return l
    atras = dir == 'arriba'
    for i, x in enumerate((11.5, 20.5)):                                       # piernas
        q = pie[i]; l.ov(x, 34.5 - q, 4.2, 4.4, PELO); l.ov(x, 37 - q, 4.5, 2.6, PELO)
    l.ov(16, 28 + y - 1, 9.6, 8.4, PELO)
    l.borde(); m = L(32, 42)
    if atras:
        m.ov(16, 33 + y - 1, 2.6, 2.5, PELO, base=.15); m.borde(PELO[1]); l.pon(m, 0, 0)
        for j in range(24, 36, 2): l.s(16, j + y - 1, PELO[1])                # costura
    else:
        l.ov(16, 28 + y - 1, 6.5, 6.5, PELO[1:], base=.2)
        m.r(8, 26 + y - 1, 16, 9, RADIO[1]); m.r(8, 26 + y - 1, 16, 1, RADIO[3]); m.r(8, 34 + y - 1, 16, 1, RADIO[0])
        for j in (28, 30, 32): m.r(10, j + y - 1, 6, 1, TRAJE[3])
        m.ov(20, 30.5 + y - 1, 3, 3, LATON, base=.1); m.r(19, 30 + y - 1, 2, 1, NEGRO[0]); m.borde(); l.pon(m, 0, 0)
    for k, x in ((-1, 6.3), (1, 25.7)):                                        # brazos
        b = L(32, 42); d = balan * k; b.ov(x, 25.5 + y - 1 + d * .6, 3.4, 4.2, PELO); b.ov(x + (-k * 1.2 if not atras else 0), 29.5 + y - 1 + d, 3.1, 3.1, PELO); b.borde(PELO[0]); l.pon(b, 0, 0)
    e = L(32, 42); e.ov(16, 20.6 + y - 1, 9.6, 3.1, ENCAJE)
    for x in range(8, 25, 3): e.s(x, 23 + y - 1, ENCAJE[1]); e.s(x + 1, 23 + y - 1, ENCAJE[2])
    e.borde(ENCAJE[0]); l.pon(e, 0, 0)
    for x in (6.6, 25.4):
        o = L(32, 42); o.ov(x, 6 + y, 3.9, 3.9, PELO)
        if not atras: o.ov(x, 6.5 + y, 2, 2, PELO[:2])
        o.borde(); l.pon(o, 0, 0)
    h = L(32, 42); h.ov(16, 12 + y, 11, 9, PELO); h.borde(); l.pon(h, 0, 0)
    if atras:
        for j in range(5, 20, 2): l.s(16, j + y, PELO[1])
    else:
        f = L(32, 42); f.ov(10.3, 6.8 + y, 2.1, 2, CARA); f.ov(21.7, 6.8 + y, 2.1, 2, CARA); f.ov(16, 12.6 + y, 8.2, 7, CARA, base=.12); f.borde(CARA[0]); l.pon(f, 0, 0)
        for x in (11.9, 20.1):
            if cara == 'llora': l.r(int(x) - 2, 12 + y, 4, 1, NEGRO[0]); l.r(int(x), 13 + y, 1, 5, NEGRO[3])
            else: l.ov(x, 11.9 + y, 2.1, 2.4, NEGRO[:2]); l.s(int(x) - 1, 11 + y, CARA[3])
        l.s(12, 15 + y, NEGRO[3]); l.s(12, 16 + y, NEGRO[3]); l.s(20, 15 + y, NEGRO[3])   # lágrimas negras
        l.ov(16, 15.6 + y, 3.1, 2.3, CARA, base=.3); l.r(15, 14 + y, 2, 1, NEGRO[0]); l.r(15, 15 + y, 2, 1, NEGRO[2]); l.r(15, 17 + y, 2, 1, CARA[0])
        l.s(17, 7 + y, CARA[0]); l.s(18, 8 + y, CARA[0]); l.s(18, 9 + y, CARA[1])          # grieta
        z = L(32, 42); z.r(11, 20 + y - 1, 3, 4, LAZO[2]); z.r(18, 20 + y - 1, 3, 4, LAZO[2]); z.r(11, 20 + y - 1, 2, 1, LAZO[3]); z.r(19, 20 + y - 1, 2, 1, LAZO[3]); z.r(14, 21 + y - 1, 4, 3, LAZO[1]); z.s(15, 21 + y - 1, LAZO[3]); z.borde(LAZO[0]); l.pon(z, 0, 0)
    s = L(32, 42); s.r(11, 3 + y, 10, 1, NEGRO[1]); s.r(13, -1 + y, 6, 4, NEGRO[1]); s.r(13, 2 + y, 6, 1, LAZO[2]); s.s(14, y, NEGRO[3]); s.s(12, 3 + y, NEGRO[2]); l.pon(s, 0, 0)
    return l

for p in range(4):
    guarda(f'kila_abajo_{p}', kila('abajo', p), 16, 39); guarda(f'kila_arriba_{p}', kila('arriba', p), 16, 39)
    a = kila('lado', p); guarda(f'kila_der_{p}', a, 16, 39); guarda(f'kila_izq_{p}', a.espejo(), 16, 39)
guarda('kila_llora', kila('abajo', 0, 'llora'), 16, 39)

# ------------------------------------------------------------------ El Locutor: cabeza de radio, traje manchado y micrófono
def locutor(dir, paso):
    l = L(32, 54); z = {0: 0, 1: 1, 2: 0, 3: -1}[paso]; at = dir == 'arriba'
    for k, x in ((-1, 12), (1, 17)):
        q = 2 if z == k else 0; l.r(x, 36 - 1, 4, 14 - q, TELA[2]); l.r(x, 35, 1, 14 - q, TELA[1]); l.r(x + 3, 35, 1, 14 - q, TELA[1]); l.r(x - 1, 49 - q, 5, 3, NEGRO[1])
    l.r(9, 21, 15, 16, TRAJE[2]); l.r(9, 21, 2, 16, TRAJE[3]); l.r(21, 21, 3, 16, TRAJE[1]); l.r(10, 36, 13, 2, TRAJE[1])
    for a, b in ((12, 26), (19, 30), (14, 33), (20, 24), (11, 31)): l.r(a, b, 2, 1, TRAJE[0]); l.s(a + 1, b + 1, TRAJE[0])
    if not at: l.r(15, 21, 3, 9, ENCAJE[1]); l.r(16, 22, 1, 7, LAZO[1]); l.li(14, 21, 15, 30, TRAJE[1]); l.li(18, 21, 17, 30, TRAJE[1])
    l.r(6, 22, 4, 13, TRAJE[2]); l.r(6, 22, 1, 13, TRAJE[3]); l.r(6, 34, 4, 3, CARA[1])
    if at: l.r(23, 22, 4, 13, TRAJE[1]); l.r(23, 34, 4, 3, CARA[1])
    else: l.r(23, 22, 4, 8, TRAJE[1]); l.r(19, 27, 7, 4, TRAJE[1]); l.r(18, 26, 3, 4, CARA[1]); l.r(18, 21, 2, 6, NEGRO[2]); l.r(17, 18, 4, 4, METAL[3]); l.s(18, 19, METAL[4])
    l.borde(); h = L(32, 54)
    h.r(6, 4, 21, 16, TRAJE[2]); h.r(6, 4, 21, 2, TRAJE[4]); h.r(6, 4, 2, 16, TRAJE[3]); h.r(25, 6, 2, 14, TRAJE[1]); h.r(6, 18, 21, 2, TRAJE[1])
    if at: [h.r(x, 8, 2, 9, TRAJE[1]) for x in (10, 15, 20)]
    else:
        h.r(9, 7, 15, 5, RADIO[0]); h.ov(12.5, 9.6, 2, 2, LATON); h.ov(20.5, 9.6, 2, 2, LATON); h.s(12, 9, NEGRO[0]); h.s(20, 9, NEGRO[0])
        h.r(9, 14, 15, 3, NEGRO[0]); [h.r(x, 14, 1, 3, ENCAJE[2]) for x in range(10, 24, 2)]
    h.li(9, 3, 7, 0, METAL[2]); h.r(6, 0, 2, 1, LAZO[2]); h.r(17, 1, 4, 3, METAL[3]); h.borde(); l.pon(h, 0, 0); return l
for p in range(4): guarda(f'loc_abajo_{p}', locutor('abajo', p), 16, 52); guarda(f'loc_arriba_{p}', locutor('arriba', p), 16, 52)

# ------------------------------------------------------------------ Bosque
def copa(l, bolas, R, rnd, hojas):
    for x, y, r in bolas: l.ov(x, y, r, r * .86, R, base=-.04)
    for _ in range(hojas):                                                     # pellizcos de hojas: una clara y su sombra debajo
        x, y = rnd.randrange(l.w), rnd.randrange(l.h); c = l.g(x, y)
        if c in R:
            i = R.index(c); alto = R[min(len(R) - 1, i + 1)]; bajo = R[max(0, i - 1)]
            l.s(x, y, alto); l.g(x + 1, y) in R and l.s(x + 1, y, alto); l.g(x - 1, y + 1) in R and l.s(x - 1, y + 1, alto)
            if l.g(x, y + 1) in R: l.s(x, y + 1, bajo); l.g(x + 1, y + 1) in R and l.s(x + 1, y + 1, bajo)
def tronco(l, cx, y0, y1, w, R=TRONCO):
    for y in range(y0, y1):
        ab = max(0, 3 - (y1 - y)); a = w // 2 + ab
        for x in range(cx - a, cx + a): t = (x - cx + a) / (2 * a); l.s(x, y, R[3 if t < .25 else 2 if t < .6 else 1 if t < .85 else 0])
        if (y * 7) % 5 == 0: l.s(cx - 1, y, R[0]); l.s(cx, y, R[1])
def roble(sem, R=HOJA):
    rnd = random.Random(sem); l = L(54, 64); tronco(l, 27, 42, 62, 9); l.li(24, 46, 16, 38, TRONCO[1], 2); l.li(30, 46, 37, 38, TRONCO[1], 2); l.borde(); c = L(54, 64)
    copa(c, [(15, 32, 12), (39, 32, 12), (27, 36, 12), (17, 20, 13), (37, 20, 13), (27, 13, 12), (27, 24, 14)], R, rnd, 190); c.borde(R[0] if R is not HOJA else hx('081a1a')); l.pon(c, 0, 0); return l
def pino(sem, R=PINO, nieve=False):
    rnd = random.Random(sem); l = L(44, 74); tronco(l, 22, 60, 72, 7); l.borde(); c = L(44, 74)
    for k, (y0, y1, an) in enumerate(((42, 64, 20), (28, 50, 17), (15, 36, 13), (3, 22, 9))):
        for y in range(y0, y1):
            t = (y - y0) / (y1 - y0); a = an * (.12 + .88 * t)
            for x in range(int(22 - a), int(22 + a) + 1):
                pico = (x * 5 + k * 3) % 7; 
                if y > y1 - 1 - pico * .8: continue
                u = (x - 22) / max(1, a); f = .62 - u * .36 - t * .34 + (.18 if (x * 3 + y * 5) % 11 == 0 else 0); c.s(x, y, R[max(0, min(5, int(f * 6)))])
        for x in range(int(22 - an) + 2, int(22 + an) - 1, 4):
            y = y1 - 5 + rnd.randrange(3); c.g(x, y) and (c.s(x, y, R[4]), c.s(x + 1, y + 1, R[1]))
    c.borde(hx('06141a')); l.pon(c, 0, 0); return l
def seco(sem):
    rnd = random.Random(sem); l = L(48, 64); tronco(l, 24, 26, 62, 8, SECO)
    def rama(x, y, a, n, g):
        if n < 2: return
        x1, y1 = x + math.cos(a) * n, y + math.sin(a) * n; l.li(x, y, x1, y1, SECO[2 if g > 1 else 1], g); g > 1 and l.li(x, y, x1, y1, SECO[3], 1)
        for d in (-.55, .5): rama(x1, y1, a + d + rnd.uniform(-.2, .2), n * .66, max(1, g - 1))
    for a, n in ((-2.5, 14), (-.7, 13), (-1.6, 15)): rama(23, 30, a, n, 3)
    l.ov(24, 42, 2.6, 4, NEGRO[:2]); return l.borde()
for i in range(3): guarda(f'roble_{i}', roble(i + 1), 27, 61)
for i in range(3): guarda(f'pino_{i}', pino(i + 1), 22, 71)
for i in range(2): guarda(f'otono_{i}', roble(i + 11, OTONO), 27, 61)
for i in range(3): guarda(f'seco_{i}', seco(i + 3), 24, 61)
def gigante():
    rnd = random.Random(5); l = L(112, 118); tronco(l, 56, 66, 114, 30); [l.li(56 + a, 108, 56 + a * 1.9, 115, TRONCO[1], 3) for a in (-16, 14, -8, 8)]; l.li(44, 74, 24, 58, TRONCO[2], 5); l.li(64, 74, 86, 58, TRONCO[1], 5)
    l.ov(56, 99, 9, 13, NEGRO[:3]); l.ov(56, 101, 6.5, 11, NEGRO[:1]); l.borde(); c = L(112, 118)
    copa(c, [(26, 52, 22), (86, 52, 22), (56, 56, 24), (30, 32, 23), (82, 32, 23), (56, 20, 20), (56, 38, 26)], HOJA, rnd, 700); c.borde(hx('081a1a')); l.pon(c, 0, 0); return l
guarda('gigante', gigante(), 56, 114)
def mata(sem, R):
    l = L(26, 20); copa(l, [(8, 12, 7), (18, 12, 7), (13, 8, 8)], R, random.Random(sem), 40)
    if sem == 2: [l.r(x, y, 2, 2, LAZO[3]) for x, y in ((6, 9), (14, 5), (19, 11), (11, 13))]
    return l.borde(hx('081a1a'))
guarda('mata_0', mata(1, HOJA), 13, 19); guarda('mata_1', mata(2, HOJA), 13, 19)
def roca(a, b):
    l = L(a, b); l.ov(a / 2, b * .58, a / 2 - 1.5, b * .42 - 1, PIEDRA); l.ov(a * .36, b * .42, a * .24, b * .24, PIEDRA, base=.12); l.s(a // 2 + 2, b // 2, PIEDRA[1]); l.s(a // 2 + 3, b // 2 + 1, PIEDRA[1]); return l.borde()
guarda('roca_0', roca(20, 16), 10, 15); guarda('roca_1', roca(28, 22), 14, 21)
def tocon():
    l = L(22, 18); tronco(l, 11, 6, 17, 14); l.ov(11, 6, 8, 3.6, TRONCO[2:], dur=.2); [l.s(x, y, TRONCO[1]) for x, y in ((8, 6), (9, 5), (11, 5), (13, 6), (11, 7), (9, 7))]; return l.borde()
guarda('tocon', tocon(), 11, 16)
def setas(n):
    l = L(16, 14)
    for x, y, r in ((5, 6, 4), (11, 8, 3))[:n]: l.r(x - 1, y, 2, 6, ENCAJE[2]); l.ov(x, y, r, r * .75, LAZO); l.s(x - 1, y - 2, ENCAJE[3]); l.s(x + 1, y - 1, ENCAJE[3])
    return l.borde()
guarda('setas', setas(2), 8, 13)
def flor(R):
    l = L(8, 9); l.r(3, 4, 1, 5, HIERBA[4]); l.s(2, 6, HIERBA[4]); [l.s(3 + a, 2 + b, R[2]) for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))]; l.s(3, 2, MIEL[4]); return l
guarda('flor_0', flor(LAZO), 4, 8); guarda('flor_1', flor(CARA), 4, 8); guarda('flor_2', flor(MIEL), 4, 8)
def juncos(f):
    l = L(16, 20); rnd = random.Random(3)
    for i in range(9): x = 1 + i * 1.7; a = rnd.randrange(9, 17); d = rnd.randrange(-2, 3) + f; l.li(x, 19, x + d, 19 - a, HIERBA[2 + i % 4])
    return l
guarda('juncos_0', juncos(0), 8, 19); guarda('juncos_1', juncos(1), 8, 19)

# ------------------------------------------------------------------ Lo que hay en los claros
def tarro():
    l = L(16, 18); l.ov(8, 11, 6.5, 6.2, MIEL); l.r(3, 3, 10, 3, TIERRA[3]); l.r(3, 3, 10, 1, TIERRA[4]); l.r(5, 9, 6, 5, ENCAJE[2]); l.r(6, 10, 4, 1, MIEL[1]); l.r(6, 12, 3, 1, MIEL[1]); l.r(12, 5, 2, 4, MIEL[3]); l.s(5, 7, MIEL[4]); return l.borde(hx('3c1606'))
guarda('tarro', tarro(), 8, 17)
t = tarro(); m = L(16, 18); m.p = [None if c is None else (40, 32, 44) if c == hx('3c1606') else (74, 64, 78) for c in t.p]; guarda('tarro_hueco', m, 0, 0); guarda('tarro_hud', t, 0, 0)
def colmena():
    l = L(28, 34); l.r(5, 27, 3, 6, TRONCO[2]); l.r(20, 27, 3, 6, TRONCO[1])
    for i, y in enumerate((8, 16, 24)): l.r(3, y - 1, 22, 7, [LATON[1], TRAJE[2]][i % 2]); l.r(3, y - 1, 22, 1, TRAJE[4]); l.r(22, y - 1, 3, 7, TRONCO[2]); l.r(3, y + 5, 22, 1, TRONCO[1])
    l.r(1, 3, 26, 4, METAL[2]); l.r(1, 3, 26, 1, METAL[4]); l.r(10, 26, 8, 2, NEGRO[0]); return l.borde()
guarda('colmena', colmena(), 14, 33)
def abeja(f):
    l = L(8, 7); l.r(2, 3, 4, 3, MIEL[3]); l.r(3, 3, 1, 3, NEGRO[0]); l.r(5, 3, 1, 3, NEGRO[0]); [l.s(3 + i, (1 if f else 2), CARA[3]) for i in range(2)]; f and l.s(3, 0, CARA[2]); return l
guarda('abeja_0', abeja(0), 4, 4); guarda('abeja_1', abeja(1), 4, 4)
def casa():
    l = L(84, 84); l.r(12, 44, 60, 36, TRONCO[2])
    for y in range(44, 80, 6): l.r(12, y, 60, 1, TRONCO[3]); l.r(12, y + 5, 60, 1, TRONCO[1])
    l.r(34, 54, 16, 26, RADIO[0]); l.r(36, 56, 12, 24, RADIO[2]); [l.r(x, 56, 1, 24, RADIO[1]) for x in (39, 43)]; l.s(46, 68, LATON[2])
    for x in (18, 56): l.r(x, 54, 11, 11, TRONCO[0]); l.r(x + 1, 55, 9, 9, MIEL[3]); l.r(x + 5, 55, 1, 9, TRONCO[0]); l.r(x + 1, 59, 9, 1, TRONCO[0])
    l.r(58, 14, 8, 18, PIEDRA[2]); l.r(58, 14, 8, 2, PIEDRA[3])
    for y in range(12, 50):
        a = 8 + (y - 12) * .9
        for x in range(int(42 - a), int(42 + a)): i = (y // 5 + (x + (y // 5 % 2) * 4) // 8) % 2; l.s(x, y, TELON[3 if y % 5 == 0 else 2 if i else 1])
    l.borde(); return l
guarda('casa', casa(), 42, 80)
def radio_vieja(v):
    l = L(24, 24); l.r(2, 7, 20, 14, RADIO[2]); l.r(2, 7, 20, 1, RADIO[3]); l.r(19, 8, 3, 13, RADIO[1]); l.r(4, 10, 9, 8, TRAJE[1]); [l.r(4, y, 9, 1, RADIO[0]) for y in (11, 13, 15, 17)]; l.ov(16.5, 14, 2.6, 2.6, LATON)
    if v == 1: l.li(6, 7, 2, 0, METAL[3])
    if v == 2: [l.s(x, y, HIERBA[4]) for x, y in ((2, 19), (3, 18), (4, 20), (20, 20), (21, 18), (5, 19))]; l.li(12, 8, 15, 20, RADIO[0])
    l.borde(); [l.s(x, 22 - x % 3, HIERBA[3]) for x in range(1, 23, 2)]; return l
for v in range(3): guarda(f'radio_{v}', radio_vieja(v), 12, 21)
def butaca():
    l = L(18, 22); l.r(3, 2, 12, 12, TELON[2]); l.r(4, 2, 10, 2, TELON[4]); l.r(13, 4, 2, 10, TELON[1]); l.r(3, 13, 12, 4, TELON[3]); l.r(3, 16, 12, 2, TELON[1]); l.r(1, 10, 2, 8, TRONCO[2]); l.r(15, 10, 2, 8, TRONCO[1]); l.r(3, 18, 2, 3, NEGRO[1]); l.r(13, 18, 2, 3, NEGRO[1]); return l.borde()
guarda('butaca', butaca(), 9, 20); 
def butaca_detras():
    l = L(18, 22); l.r(3, 3, 12, 14, TELON[1]); l.r(3, 3, 12, 2, TELON[3]); l.r(5, 7, 8, 7, TELON[0]); l.r(1, 9, 2, 9, TRONCO[2]); l.r(15, 9, 2, 9, TRONCO[1]); l.r(3, 18, 2, 3, NEGRO[1]); l.r(13, 18, 2, 3, NEGRO[1]); return l.borde()
guarda('butaca_det', butaca_detras(), 9, 20)
def publico():                                                                 # alguien sentado, de espaldas: solo la silueta
    l = L(18, 28); l.ov(9, 6, 4, 4.6, NEGRO[:3]); l.ov(9, 14, 6.5, 5, NEGRO[:3]); l.pon(butaca_detras(), 0, 6); return l
guarda('publico', publico(), 9, 26)
def telon():
    l = L(132, 76); l.r(2, 60, 128, 14, TRONCO[2]); l.r(2, 60, 128, 2, TRONCO[4]); [l.r(x, 62, 1, 12, TRONCO[1]) for x in range(10, 130, 12)]
    for x in range(8, 124):
        k = (x * 1.0) % 9 / 9; i = 1 + int((1 - abs(k * 2 - .8)) * 3.2); i = max(0, min(4, i))
        for y in range(6, 60): l.s(x, y, TELON[max(0, i - (1 if y < 14 else 0))])
    for x in range(4, 128):
        for y in range(2, 2 + 9 + int(3 * abs(math.sin(x * .2)))): l.s(x, y, TELON[3 if y < 5 else 2])
        l.s(x, 2 + 9 + int(3 * abs(math.sin(x * .2))), LATON[2])
    l.r(2, 2, 6, 58, RADIO[2]); l.r(124, 2, 6, 58, RADIO[2]); return l.borde()
guarda('telon', telon(), 66, 74)
def antena():
    l = L(56, 120); a = [(26, 6), (30, 6), (6, 112), (48, 112)]
    l.li(26, 6, 6, 114, METAL[2], 3); l.li(29, 6, 48, 114, METAL[1], 3)
    for i in range(7):
        y0, y1 = 14 + i * 15, 29 + i * 15; w0, w1 = 20 * (y0 - 6) / 108, 20 * (y1 - 6) / 108; l.li(27 - w0, y0, 30 + w1, y1, METAL[1]); l.li(30 + w0, y0, 27 - w1, y1, METAL[3]); l.li(27 - w0, y0, 30 + w0, y0, METAL[2])
    l.r(27, 0, 3, 7, METAL[3]); l.borde(hx('10121a')); l.r(27, 1, 3, 3, LAZO[3]); return l
guarda('antena', antena(), 28, 116)
def columpio():
    l = L(60, 46); l.li(4, 44, 12, 4, TRONCO[2], 3); l.li(20, 44, 12, 4, TRONCO[1], 3); l.li(40, 44, 48, 4, TRONCO[2], 3); l.li(56, 44, 48, 4, TRONCO[1], 3); l.r(10, 3, 40, 3, TRONCO[3])
    for x in (24, 34): l.r(x, 6, 1, 24, METAL[2])
    l.r(22, 30, 15, 2, TELON[2]); return l.borde()
guarda('columpio', columpio(), 30, 44)
def cartel():
    l = L(22, 24); l.r(9, 12, 4, 11, TRONCO[2]); l.r(1, 2, 20, 11, TRONCO[3]); l.r(1, 2, 20, 1, TRONCO[4]); l.r(1, 12, 20, 1, TRONCO[1]); [l.r(4, y, w, 1, TRONCO[0]) for y, w in ((5, 13), (7, 10), (9, 12))]; return l.borde()
guarda('cartel', cartel(), 11, 22)
def mesa():
    l = L(44, 30); l.r(4, 12, 4, 16, TRONCO[1]); l.r(36, 12, 4, 16, TRONCO[1]); l.r(1, 7, 42, 8, TELON[3]); l.r(1, 7, 42, 2, TELON[4]); [l.r(x, 7, 4, 8, ENCAJE[2]) for x in range(5, 42, 8)]
    for x in (8, 20, 32): l.r(x, 3, 4, 4, CARA[2]); l.r(x, 3, 4, 1, CARA[4])
    return l.borde()
guarda('mesa', mesa(), 22, 28)
def valla():
    l = L(16, 18); l.r(1, 3, 3, 14, TRONCO[3]); l.r(12, 3, 3, 14, TRONCO[2]); l.r(0, 6, 16, 2, TRONCO[3]); l.r(0, 11, 16, 2, TRONCO[2]); return l.borde()
guarda('valla', valla(), 8, 17)
guarda('sombra_s', (lambda l: (l.ov(8, 3, 8, 3, [(1, 1, 1)], trama=False), l)[1])(L(16, 6)), 8, 3)
guarda('sombra_m', (lambda l: (l.ov(13, 4, 13, 4, [(1, 1, 1)], trama=False), l)[1])(L(26, 8)), 13, 4)
guarda('sombra_l', (lambda l: (l.ov(34, 9, 34, 9, [(1, 1, 1)], trama=False), l)[1])(L(68, 18)), 34, 9)

# ------------------------------------------------------------------ Suelo: losetas de 16 x 16
def loseta(f): l = L(16, 16); [l.s(x, y, f(x, y)) for y in range(16) for x in range(16)]; return l
def hierba(sem, n):
    rnd = random.Random(sem); l = loseta(lambda x, y: HIERBA[2])
    for _ in range(18): x, y = rnd.randrange(16), rnd.randrange(16); l.s(x, y, HIERBA[1 + 2 * rnd.randrange(2)])
    for _ in range(n): x, y = rnd.randrange(1, 14), rnd.randrange(2, 15); l.s(x, y, HIERBA[4]); l.s(x + 1, y - 1, HIERBA[4]); l.s(x, y + 1, HIERBA[1]); l.s(x - 1, y - 1, HIERBA[3])
    return l
for i in range(4): guarda(f's_hierba_{i}', hierba(i, [1, 2, 3, 5][i]), 0, 0)
def maleza(sem):
    rnd = random.Random(sem); l = loseta(lambda x, y: HIERBA[1] if (x * 3 + y * 7) % 5 else HIERBA[0])
    for _ in range(10): x, y = rnd.randrange(16), rnd.randrange(16); l.s(x, y, HIERBA[2]); l.s(x + 1, y - 1, HIERBA[2])
    return l
for i in range(2): guarda(f's_maleza_{i}', maleza(i + 20), 0, 0)
def tierra(sem):
    rnd = random.Random(sem); l = loseta(lambda x, y: TIERRA[2])
    for _ in range(26): l.s(rnd.randrange(16), rnd.randrange(16), TIERRA[1 + 2 * rnd.randrange(2)])
    for _ in range(2): x, y = rnd.randrange(2, 13), rnd.randrange(2, 13); l.r(x, y, 2, 1, TIERRA[4]); l.r(x, y + 1, 2, 1, TIERRA[1])
    return l
for i in range(3): guarda(f's_tierra_{i}', tierra(i + 40), 0, 0)
def agua(f):
    l = loseta(lambda x, y: AGUA[2] if (x + y * 2) % 7 else AGUA[1])
    for i, (x, y) in enumerate(((1, 3), (9, 6), (4, 11), (12, 14))): l.r((x + f * 2) % 16, y, 3, 1, AGUA[4 if (i + f) % 3 == 0 else 3]); l.r((x + f * 2 + 1) % 16, (y + 1) % 16, 3, 1, AGUA[1])
    return l
for i in range(4): guarda(f's_agua_{i}', agua(i), 0, 0)
def cieno(sem):
    rnd = random.Random(sem); C = ramp('1c2418', '2c3620', '3c482a', '56623a'); l = loseta(lambda x, y: C[1])
    for _ in range(34): l.s(rnd.randrange(16), rnd.randrange(16), C[rnd.choice((0, 2, 2))])
    l.r(3 + sem % 5, 8, 4, 1, C[3]); return l
for i in range(2): guarda(f's_cieno_{i}', cieno(i + 60), 0, 0)
guarda('s_puente', loseta(lambda x, y: TRONCO[1] if y % 5 == 4 else TRONCO[4] if y % 5 == 0 else TRONCO[2 + (x // 5 + y // 5) % 2]), 0, 0)
guarda('s_moqueta', loseta(lambda x, y: TELON[1] if (x // 4 + y // 4) % 2 else TELON[2] if (x % 4, y % 4) in ((1, 1), (2, 2)) else hx('6a1420')), 0, 0)
def alta(f):
    l = L(16, 20); rnd = random.Random(9)
    for i in range(22): x = rnd.randrange(16); y = rnd.randrange(8, 20); a = rnd.randrange(5, 9); l.li(x, y, x + rnd.choice((-1, 0, 1)) + f, y - a, HIERBA[rnd.choice((2, 3, 3, 4, 5))])
    return l
guarda('alta_0', alta(0), 8, 18); guarda('alta_1', alta(1), 8, 18)

# ------------------------------------------------------------------ Letra propia: mayúsculas de 5 x 7, con tildes encima
LETRAS = {
'A': '01110 10001 10001 11111 10001 10001 10001', 'B': '11110 10001 10001 11110 10001 10001 11110', 'C': '01110 10001 10000 10000 10000 10001 01110', 'D': '11110 10001 10001 10001 10001 10001 11110',
'E': '11111 10000 10000 11110 10000 10000 11111', 'F': '11111 10000 10000 11110 10000 10000 10000', 'G': '01110 10001 10000 10111 10001 10001 01110', 'H': '10001 10001 10001 11111 10001 10001 10001',
'I': '01110 00100 00100 00100 00100 00100 01110', 'J': '00111 00010 00010 00010 00010 10010 01100', 'K': '10001 10010 10100 11000 10100 10010 10001', 'L': '10000 10000 10000 10000 10000 10000 11111',
'M': '10001 11011 10101 10101 10001 10001 10001', 'N': '10001 11001 10101 10101 10011 10001 10001', 'O': '01110 10001 10001 10001 10001 10001 01110', 'P': '11110 10001 10001 11110 10000 10000 10000',
'Q': '01110 10001 10001 10001 10101 10010 01101', 'R': '11110 10001 10001 11110 10100 10010 10001', 'S': '01111 10000 10000 01110 00001 00001 11110', 'T': '11111 00100 00100 00100 00100 00100 00100',
'U': '10001 10001 10001 10001 10001 10001 01110', 'V': '10001 10001 10001 10001 10001 01010 00100', 'W': '10001 10001 10001 10101 10101 11011 10001', 'X': '10001 10001 01010 00100 01010 10001 10001',
'Y': '10001 10001 01010 00100 00100 00100 00100', 'Z': '11111 00001 00010 00100 01000 10000 11111',
'0': '01110 10001 10001 10001 10001 10001 01110', '1': '00100 01100 00100 00100 00100 00100 01110', '2': '01110 10001 00001 00110 01000 10000 11111', '3': '11110 00001 00001 01110 00001 00001 11110',
'4': '00010 00110 01010 10010 11111 00010 00010', '5': '11111 10000 11110 00001 00001 10001 01110', '6': '01110 10000 10000 11110 10001 10001 01110', '7': '11111 00001 00010 00100 01000 01000 01000',
'8': '01110 10001 10001 01110 10001 10001 01110', '9': '01110 10001 10001 01111 00001 00001 01110',
'.': '00000 00000 00000 00000 00000 01100 01100', ',': '00000 00000 00000 00000 01100 00100 01000', ':': '00000 01100 01100 00000 01100 01100 00000', '-': '00000 00000 00000 01110 00000 00000 00000',
'!': '00100 00100 00100 00100 00100 00000 00100', '\u00a1': '00100 00000 00100 00100 00100 00100 00100', '?': '01110 10001 00001 00110 00100 00000 00100', '\u00bf': '00100 00000 00100 01100 10000 10001 01110',
'\u00ab': '00000 00101 01010 10100 01010 00101 00000', '\u00bb': '00000 10100 01010 00101 01010 10100 00000', '/': '00001 00001 00010 00100 01000 10000 10000', "'": '00100 00100 01000 00000 00000 00000 00000',
'\u2190': '00000 00100 01000 11111 01000 00100 00000', '\u2192': '00000 00100 00010 11111 00010 00100 00000', '\u2191': '00100 01110 10101 00100 00100 00100 00000', '\u2193': '00000 00100 00100 00100 10101 01110 00100',
}
TILDE = {'\u00c1': ('A', 't'), '\u00c9': ('E', 't'), '\u00cd': ('I', 't'), '\u00d3': ('O', 't'), '\u00da': ('U', 't'), '\u00d1': ('N', 'n'), '\u00dc': ('U', 'd')}
def letra(ch):
    base, q = TILDE.get(ch, (ch, None)); l = L(5, 10); B = hx('ffffff')
    for j, f in enumerate(LETRAS[base].split()): [l.s(i, j + 3, B) for i, k in enumerate(f) if k == '1']
    if q == 't': l.s(3, 0, B); l.s(2, 1, B)
    if q == 'n': [l.s(x, y, B) for x, y in ((1, 1), (2, 0), (3, 1), (4, 0))]
    if q == 'd': l.s(1, 1, B); l.s(3, 1, B)
    return l
for ch in list(LETRAS) + list(TILDE): guarda(f'l_{ord(ch)}', letra(ch), 0, 0)

def escribe():
    with open(SALIDA, 'wb') as f:
        f.write(b'KBD1' + struct.pack('<H', len(dibujos)))
        for n, (l, ax, ay) in dibujos.items():
            b = n.encode('ascii'); f.write(struct.pack('<B', len(b)) + b + struct.pack('<HHhh', l.w, l.h, ax, ay))
            f.write(b''.join(struct.pack('<H', 0 if c is None else 0x8000 | (c[0] >> 3) << 10 | (c[1] >> 3) << 5 | c[2] >> 3) for c in l.p))
def hoja(ruta, k=3):
    x = y = 4; alto = 0; an = 620; pos = []
    for n, (l, _, _) in dibujos.items():
        if x + l.w + 4 > an: x = 4; y += alto + 4; alto = 0
        pos.append((l, x, y)); x += l.w + 4; alto = max(alto, l.h)
    im = Image.new('RGB', (an, y + alto + 4), (70, 92, 70))
    for l, a, b in pos: i = l.img(); im.paste(i, (a, b), i)
    im.resize((im.width * k, im.height * k), 0).save(ruta)
if __name__ == '__main__':
    escribe(); print(len(dibujos), 'dibujos,', os.path.getsize(SALIDA) // 1024, 'KB')
    if len(sys.argv) > 1: hoja(sys.argv[1])
