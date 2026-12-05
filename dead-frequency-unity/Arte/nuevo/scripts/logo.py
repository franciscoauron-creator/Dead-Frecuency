"""Logo + icono de Dead Frequency. Tipografía de trazo condensada propia."""
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from dfraster import Canvas, arc, hexc, downsample, write_png, write_ico

OUT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
WHITE = hexc('#ecebe6')
GREY = hexc('#8c8b86')
RED = hexc('#8a1a1a')
RED_D = hexc('#5a0f0f')
BLACK = hexc('#000000')

W = 0.42  # ancho de glifo relativo a la altura (condensada)


def glyph(ch):
    w = W; r = w / 2; rc = w * 0.5
    if ch == 'D':
        return [[(0, 0), (w - rc, 0)] + arc(w - rc, rc, rc, -90, 0)[1:] + [(w, 1 - rc)]
                + arc(w - rc, 1 - rc, rc, 0, 90)[1:] + [(0, 1), (0, 0)]]
    if ch == 'E':
        return [[(w, 0), (0, 0), (0, 1), (w, 1)], [(0, .48), (w * .78, .48)]]
    if ch == 'F':
        return [[(w, 0), (0, 0), (0, 1)], [(0, .48), (w * .78, .48)]]
    if ch == 'A':
        return [[(0, 1), (0, r)] + arc(r, r, r, 180, 360)[1:] + [(w, 1)], [(0, .56), (w, .56)]]
    if ch == 'R':
        q = .25
        return [[(0, 1), (0, 0), (w - q, 0)] + arc(w - q, q, q, -90, 90)[1:] + [(0, 2 * q)],
                [(w * .45, 2 * q), (w, 1)]]
    if ch in 'OQ0':
        s = [arc(r, r, r, 180, 360) + [(w, 1 - r)] + arc(r, 1 - r, r, 0, 180)[1:] + [(0, r)]]
        if ch == 'Q':
            s.append([(w * .55, .82), (w * 1.08, 1.1)])
        return s
    if ch == 'U':
        return [[(0, 0), (0, 1 - r)] + arc(r, 1 - r, r, 180, 0)[1:] + [(w, 0)]]
    if ch == 'N':
        return [[(0, 1), (0, 0), (w, 1), (w, 0)]]
    if ch == 'M':
        return [[(0, 1), (0, 0), (w / 2, .55), (w, 0), (w, 1)]]
    if ch == 'C':
        return [arc(r, r, r, 335, 180) + [(0, 1 - r)] + arc(r, 1 - r, r, 180, 25)[1:]]
    if ch == 'Y':
        return [[(0, 0), (w / 2, .5), (w, 0)], [(w / 2, .5), (w / 2, 1)]]
    if ch == 'K':
        return [[(0, 0), (0, 1)], [(w, 0), (0, .6)], [(w * .3, .42), (w, 1)]]
    if ch == 'H':
        return [[(0, 0), (0, 1)], [(w, 0), (w, 1)], [(0, .48), (w, .48)]]
    if ch in 'I1':
        return [[(w / 2, 0), (w / 2, 1)]] + ([[(w * .15, .18), (w / 2, 0)]] if ch == '1' else [])
    if ch == 'L':
        return [[(0, 0), (0, 1), (w, 1)]]
    if ch == 'Z':
        return [[(0, 0), (w, 0), (0, 1), (w, 1)]]
    # dígitos rectos (dial de época)
    seg = {
        '2': [[(0, 0), (w, 0), (w, .5), (0, .5), (0, 1), (w, 1)]],
        '3': [[(0, 0), (w, 0), (w, 1), (0, 1)], [(w * .2, .5), (w, .5)]],
        '4': [[(0, 0), (0, .55), (w, .55)], [(w * .8, 0), (w * .8, 1)]],
        '5': [[(w, 0), (0, 0), (0, .48), (w, .48), (w, 1), (0, 1)]],
        '6': [[(w, 0), (0, 0), (0, 1), (w, 1), (w, .5), (0, .5)]],
        '7': [[(0, 0), (w, 0), (w * .35, 1)]],
        '8': [[(0, 0), (w, 0), (w, 1), (0, 1), (0, 0)], [(0, .5), (w, .5)]],
        '9': [[(w, .5), (0, .5), (0, 0), (w, 0), (w, 1), (0, 1)]],
    }
    return seg.get(ch, [])


def text(cv, s, x, y, h, stroke, color, track=0.18, center=False):
    adv = lambda c: h * (W + track) if c != ' ' else h * 0.42
    total = sum(adv(c) for c in s) - h * track
    if center:
        x = x - total / 2
    for c in s:
        for st in glyph(c):
            cv.polyline([(x + px * h, y + py * h) for px, py in st], stroke, color)
        x += adv(c)
    return total


def dial(cv, cx, cy, R, m, detail, labels=True):
    k = m * R / 300.0
    """k = escala de grosor (1 a 1024 px). detail: 'full' | 'mid' | 'min'."""
    ang = 300.0  # aguja, un poco a la derecha de las 12
    if detail == 'full':
        cv.ring(cx, cy, R, 5 * k, WHITE)
        cv.ring(cx, cy, R * .873, 2 * k, GREY)
        n = 48
        names = ['53', '60', '70', '80', '90', '100', '120', '140', '160']
        for i in range(n + 1):
            a = math.radians(150 + 240 * i / n)
            major = i % 6 == 0
            r0 = R * (.873 if major else .89); r1 = R * (.987 if major else .945)
            cv.polyline([(cx + r0 * math.cos(a), cy + r0 * math.sin(a)),
                         (cx + r1 * math.cos(a), cy + r1 * math.sin(a))],
                        (3.2 if major else 1.8) * k, WHITE if major else GREY)
            if major and labels:
                lr = R * .75
                text(cv, names[i // 6], cx + lr * math.cos(a), cy + lr * math.sin(a) - 11 * R / 300,
                     22 * R / 300, 2.4 * k, GREY, center=True)
        if labels:
            text(cv, 'OM', cx, cy - R * .45, 26 * R / 300, 2.6 * k, WHITE, center=True)
        # traza de onda que se apaga: frecuencia muerta
        y0 = cy + R * .53; x0 = cx - R * .58; x1 = cx + R * .63
        pts = []
        for i in range(161):
            t = i / 160
            x = x0 + (x1 - x0) * t
            env = max(0.0, 1 - t / .55) ** 1.6
            pts.append((x, y0 - R * .12 * env * math.sin(t * 2 * math.pi * 7.5)))
        cv.polyline(pts, 2.6 * k, WHITE)
        cv.disc(x0 + (x1 - x0) * .62, y0, 5 * k, RED)
        needle_w, hub = 4.5 * k, 15 * k
    elif detail == 'mid':
        cv.ring(cx, cy, R, R * .07, WHITE)
        for i in range(9):
            a = math.radians(150 + 240 * i / 8)
            r0, r1 = R * .72, R * .86
            cv.polyline([(cx + r0 * math.cos(a), cy + r0 * math.sin(a)),
                         (cx + r1 * math.cos(a), cy + r1 * math.sin(a))], R * .055, WHITE)
        cv.polyline([(cx - R * .45, cy + R * .52), (cx + R * .45, cy + R * .52)], R * .05, GREY)
        needle_w, hub = R * .085, R * .13
    else:  # min: lectura a 16-32 px
        cv.ring(cx, cy, R, R * .14, WHITE)
        needle_w, hub = R * .17, R * .2
    a = math.radians(ang)
    tip = R * (.95 if detail == 'full' else .82)
    cv.polyline([(cx - R * .12 * math.cos(a), cy - R * .12 * math.sin(a)),
                 (cx + tip * math.cos(a), cy + tip * math.sin(a))], needle_w, RED)
    cv.disc(cx, cy, hub, RED_D if detail == 'full' else WHITE)
    if detail == 'full':
        cv.ring(cx, cy, hub, 1.6 * k, WHITE)


def logo(bg):
    S = 2  # supermuestreo
    cv = Canvas(1024 * S, 1024 * S, BLACK if bg else None)
    dial(cv, 512 * S, 400 * S, 300 * S, 1, 'full')
    text(cv, 'DEAD FREQUENCY', 512 * S, 790 * S, 110 * S, 7 * S, WHITE, center=True)
    cv.polyline([(330 * S, 948 * S), (450 * S, 948 * S)], 2 * S, RED)
    cv.polyline([(574 * S, 948 * S), (694 * S, 948 * S)], 2 * S, RED)
    text(cv, '1991', 512 * S, 934 * S, 28 * S, 3 * S, RED, track=.35, center=True)
    return downsample(cv.to_u8(), S)


def icon(size):
    S = 8
    n = size * S
    cv = Canvas(n, n)
    detail = 'full' if size >= 128 else ('mid' if size >= 48 else 'min')
    cv.disc(n / 2, n / 2, n / 2 - S * .5, BLACK)
    R = n * (.40 if detail != 'mid' else .38)
    dial(cv, n / 2, n / 2, R, 2.6 if size == 128 else 1.8, detail, labels=False)
    return downsample(cv.to_u8(), S)


if __name__ == '__main__':
    write_png(os.path.join(OUT, 'logo_1024.png'), logo(True))
    write_png(os.path.join(OUT, 'logo_transparente_1024.png'), logo(False))
    sizes = [16, 24, 32, 48, 64, 128, 256]
    ims = [icon(s) for s in sizes]
    write_ico(os.path.join(OUT, 'icono.ico'), ims)
    for s, im in zip(sizes, ims):
        write_png(os.path.join(OUT, 'icono_%d.png' % s), im)
    # hoja de previsualización: cada tamaño ampliado x4 sin suavizado sobre gris
    import numpy as np
    from dfraster import nearest_upscale
    sheet = np.full((256 * 2 + 40, sum(min(s * 4, 512) for s in sizes) + 20 * 8, 4), 60, np.uint8)
    sheet[..., 3] = 255
    x = 20
    for s, im in zip(sizes, ims):
        f = 4 if s <= 128 else 2
        up = nearest_upscale(im, f)
        h = up.shape[0]
        al = up[..., 3:4] / 255.0
        reg = sheet[20:20 + h, x:x + h]
        reg[..., :3] = (up[..., :3] * al + reg[..., :3] * (1 - al)).astype(np.uint8)
        x += h + 20
    write_png(os.path.join(OUT, 'icono_preview.png'), sheet)
    print('OK')
