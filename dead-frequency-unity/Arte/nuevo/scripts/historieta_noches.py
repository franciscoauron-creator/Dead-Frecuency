"""Historieta de fin de noche (noches 1 a 9) de Dead Frequency + hoja de contactos.

Usa la biblioteca de historieta_intro.py (misma paleta, trama Bayer, contorno de 1 px).
Cada viñeta: 320x180 en Arte/nuevo/historieta/ y x4 (1280x720) en Assets/Resources/Story/Comic/noche{N}_{k}.png.
Sin cartelas: la franja inferior (~40 px) queda libre para el subtítulo de Unity.
Rojo solo para la radio, los autómatas y El Oyente (de este último solo hay pistas: nunca se le ve).
Ejecutar con el Python de Blender:
  & 'D:\\Juego de cloud\\herramientas\\blender.ps1' -b --factory-startup --python historieta_noches.py
"""
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from historieta_intro import *  # noqa: F401,F403  (biblioteca común)
from historieta_intro import INTRO, ARTE, COMIC
import historieta as HB


# ================================================================== decorados comunes
def oficina_fondo(img, hora=None, persianas=(0.45, 0.3), crts=True, crt_fn=None):
    """Puesto de vigilancia: pared, dos puertas con persiana, monitores y reloj."""
    pared = m_rect(0, 0, W, 112)
    gradient(img, pared, ['ciruela', 'metal_negro', 'noche', 'negro'], np.clip(np.abs(XX - 160) / 240.0 + YY / 300.0, 0, 1))
    for x in range(8, W, 24):
        img[0:112, x] = C['negro']
        img[pared & (XX == x + 1) & (BAY < .4)] = C['metal_osc']
    # puertas laterales con persiana metálica
    for k, (x0, x1) in enumerate(((0, 44), (276, 320))):
        fill(img, m_rect(x0, 14, x1, 112), 'negro', 'metal_osc')
        baja = int(14 + (112 - 14) * persianas[k])
        per = m_rect(x0 + 2, 15, x1 - 2, baja)
        fill(img, per, 'metal_osc')
        for y in range(16, baja, 3):
            img[y, x0 + 2:x1 - 2] = C['metal_negro']
        img[baja - 1, x0 + 2:x1 - 2] = C['metal']
        gradient(img, m_rect(x0 + 2, baja, x1 - 2, 112), ['suelo', 'negro'], (YY - baja) / 40.0)
    if crts:
        fill(img, m_rect(92, 54, 232, 58), 'metal_osc', 'negro')
        for k in range(3):
            crt(img, 96 + k * 44, 22, 40, 32, pantalla=(crt_fn[k] if crt_fn else None), seed=10 + k)
            tiny(img, 98 + k * 44, 49, 'CAM' + str([1, 2, 6][k]), 'metal')
    if hora:
        fill(img, m_rect(132, 4, 192, 18), 'negro', 'metal_osc')
        draw_text(img, 147, 5, hora, 'cremallera')
        glow(img, 162, 11, 20, 'madera', .25, under=~m_rect(132, 4, 192, 18) & pared)


def oficina_mesa(img, y0=112):
    mesa = m_rect(0, y0, W, 140)
    fill(img, mesa, 'metal_osc', 'negro')
    gradient(img, m_rect(0, y0 + 1, W, 139), ['metal', 'metal_osc', 'metal_negro'], (YY - y0) / 28.0 + np.abs(XX - 160) / 600.0)
    img[y0 + 1, :] = C['metal_luz']
    fill(img, m_rect(0, 140, W, 145), 'metal_negro', 'negro')
    gradient(img, m_rect(0, 145, W, H), ['suelo', 'negro'], (YY - 145) / 30.0)
    # botones de puertas y luces en los extremos
    for x, lab in ((6, 'Q'), (22, 'A'), (290, 'D'), (306, 'E')):
        fill(img, m_ell(x + 4, y0 + 10, 5, 4), 'metal', 'negro')
        img[y0 + 8, x + 2:x + 5] = C['metal_luz']


def onda(img, x, y, n=3, s=1, col='rojo'):
    """Arcos de sonido saliendo de un altavoz (s=1 hacia la derecha)."""
    for k in range(n):
        r = 4 + k * 4
        for a in np.linspace(-0.8, 0.8, 9 + k * 3):
            xx = int(round(x + s * r * np.cos(a))); yy = int(round(y + r * np.sin(a)))
            if 0 <= xx < W and 0 <= yy < H:
                img[yy, xx] = C[col]


def cinta_casete(img, x, y, etiqueta=None, col='metal_negro', seed=1):
    c = m_rect(x, y, x + 44, y + 28)
    fill(img, c, col, 'negro')
    lab = m_rect(x + 4, y + 3, x + 40, y + 17)
    fill(img, lab, 'hueso', 'contorno')
    img[y + 5, x + 5:x + 39] = C['madera_luz']
    win = m_rect(x + 12, y + 9, x + 32, y + 15)
    fill(img, win, 'metal_osc', 'negro')
    fill(img, m_ell(x + 16, y + 12, 2.5, 2.5), 'madera', 'negro'); fill(img, m_ell(x + 28, y + 12, 2.5, 2.5), 'madera', 'negro')
    fill(img, m_poly([(x + 10, y + 28), (x + 13, y + 21), (x + 31, y + 21), (x + 34, y + 28)]), 'metal_osc', 'negro')
    if etiqueta:
        tiny(img, x + 7, y + 7, etiqueta, 'sudadera')


def libreta(img, x, y, w, h, lineas=(), seed=3):
    p = papel(img, [(x, y), (x + w, y), (x + w, y + h), (x, y + h)], sombra=(2, 2))
    for yy in range(y + 8, y + h - 2, 7):
        img[yy, x + 2:x + w - 1] = C['metal_luz']
    img[y + 1:y + h, x + 10] = C['madera_luz']
    for k in range(4, h - 4, 8):
        fill(img, m_ell(x + 4, y + k, 1.5, 1.5), 'negro')
    for i, s in enumerate(lineas):
        texto_mano(img, x + 14, y + 1 + i * 14 + 0, s, 'sudadera', seed=seed + i)
    return p


def linterna_haz(img, x0, y0, pts, fuerza=.55):
    """Haz de linterna: aclara los píxeles oscuros dentro del polígono."""
    m = m_poly([(x0, y0)] + list(pts))
    d = np.sqrt((XX - x0) ** 2 + (YY - y0) ** 2)
    t = np.clip(1 - d / 260.0, 0, 1) * fuerza
    oscuro = img.max(-1) < 60
    img[m & oscuro & (BAY < t)] = C['madera']
    img[m & oscuro & (BAY < t * .4)] = C['madera_luz']
    return m


def estanteria(img, x0, y0, x1, y1, baldas=4, seed=0, cajas=True):
    fill(img, m_rect(x0, y0, x1, y1), 'suelo', 'negro')
    rng = np.random.default_rng(seed)
    alto = (y1 - y0) // baldas
    for b in range(baldas):
        yb = y0 + (b + 1) * alto
        fill(img, m_rect(x0, yb - 3, x1, yb), 'madera', 'negro')
        x = x0 + 3
        while x < x1 - 8:
            w = int(rng.integers(5, 14)) if cajas else int(rng.integers(4, 8))
            h = int(rng.integers(alto // 2, alto - 4))
            col = ['madera_luz', 'metal_osc', 'contorno', 'madera', 'metal', 'ladrillo'][int(rng.integers(0, 6))]
            fill(img, m_rect(x, yb - 3 - h, min(x + w, x1 - 3), yb - 3), col, 'negro')
            if w > 7:
                img[yb - 3 - h + 3, x + 2:min(x + w, x1 - 3) - 2] = C['hueso'] if rng.random() < .5 else C['metal_luz']
            x += w + int(rng.integers(0, 3))
    fill(img, m_rect(x0 - 2, y0, x0 + 1, y1), 'madera', 'negro')
    fill(img, m_rect(x1 - 1, y0, x1 + 2, y1), 'madera', 'negro')


def locutor_silueta(img, cx, cy, s=1.0, col='metal_osc', luz='metal'):
    """El Locutor: radio antigua por cabeza, traje y micrófono. Ojos/dial rojos."""
    S = lambda v: int(round(v * s))
    traje = m_poly([(cx - S(10), cy + S(14)), (cx + S(10), cy + S(14)), (cx + S(22), cy + S(22)), (cx + S(24), cy + S(60)),
                    (cx - S(24), cy + S(60)), (cx - S(22), cy + S(22))])
    fill(img, traje, col, 'negro')
    solapa = m_poly([(cx - S(6), cy + S(14)), (cx, cy + S(30)), (cx + S(6), cy + S(14))])
    fill(img, solapa, 'metal_negro', 'negro')
    img[cy + S(16):cy + S(26), cx] = C['negro']
    cab = m_poly([(cx - S(13), cy - S(10)), (cx + S(13), cy - S(10)), (cx + S(14), cy + S(13)), (cx - S(14), cy + S(13))])
    fill(img, cab, col, 'negro')
    img[cab & ~edge(cab) & (YY < cy - S(7))] = C[luz]
    gr = m_rect(cx - S(10), cy - S(6), cx - S(1), cy + S(10))
    fill(img, gr, 'metal_negro', 'negro')
    img[gr & ~edge(gr) & ((XX + YY) % 2 == 0)] = C['negro']
    dial = m_rect(cx + S(2), cy - S(6), cx + S(11), cy + S(2))
    fill(img, dial, 'rojo_osc', 'negro')
    line(img, cx + S(6), cy - S(5), cx + S(5), cy + S(1), 'rojo')
    for dx in (S(4), S(9)):
        img[cy + S(6):cy + S(6) + max(1, S(2)), cx + dx:cx + dx + max(1, S(2))] = C['rojo']
    line(img, cx - S(6), cy - S(10), cx - S(12), cy - S(18), 'metal')  # antena
    # micrófono de pie
    line(img, cx + S(18), cy + S(18), cx + S(18), cy + S(60), 'metal')
    fill(img, m_ell(cx + S(18), cy + S(16), max(2, S(3)), max(3, S(4))), 'metal', 'negro')


# ================================================================== NOCHE 1
def noche1_1():
    """06:02. La radio del puesto se enciende sola en 1590: la voz de R."""
    img = nuevo()
    oficina_fondo(img, hora='06:02')
    # Mikel derrumbado en la silla, a la derecha, mirando la radio
    fill(img, m_rect(214, 66, 266, 140), 'metal_negro', 'negro')  # respaldo de la silla
    mikel_torso(img, 238, 96, H, ancho=24, luz='izq')
    mikel_cabeza(img, 238, 72, mira=-3, luz='izq', expr='cansado', sudor=True, luz_col='rojo_osc')
    oficina_mesa(img)
    manga(img, [(212, 104), (220, 100), (208, 124), (194, 128), (192, 120)])
    mano(img, [(180, 116), (196, 114), (198, 124), (182, 127)])
    # radio encendida en 1590
    glow(img, 90, 90, 80, 'rojo_osc', .55, under=(img.max(-1) < 60))
    radio_oficina(img, 44, 68, freq='1590', encendida=True)
    cinta_casete(img, 150, 106)
    onda(img, 40, 88, 3, s=-1)
    chispazo(img, 122, 50, 'KSSHH...')
    bocadillo(img, 4, 2, '¿HOLA? ¿SE ME ESCUCHA?', (24, 76), borde='rojo', col='rojo', maxw=120)
    franja_sub(img, .4)
    vineteado(img, .5)
    return img


def noche1_2():
    """El cajón con las 5.000 pesetas y la nota de R."""
    img = nuevo()
    d = np.sqrt(((XX - 160) / 180.0) ** 2 + ((YY - 80) / 110.0) ** 2)
    gradient(img, np.ones((H, W), bool), ['metal', 'metal_osc', 'metal_negro', 'negro'], d)
    # tablero de la mesa (metálico) visto desde arriba, con el cajón abierto hacia nosotros
    cajon = m_poly([(70, 30), (250, 30), (262, 128), (58, 128)])
    fill(img, cajon, 'madera', 'negro')
    interior = m_poly([(78, 36), (242, 36), (250, 120), (70, 120)])
    gradient(img, interior, ['suelo', 'contorno', 'madera'], (YY - 36) / 84.0)
    # billetes (genéricos, de HB) y sobre
    HB.billete(img, 132, 92, -8, texto=False)
    HB.billete(img, 190, 88, 10, texto=False)
    HB.billete(img, 160, 96, -2)
    # nota de R. encima
    papel(img, [(92, 40), (196, 36), (198, 76), (94, 80)], sombra=(1, 2))
    texto_mano(img, 98, 40, 'POR LA PRIMERA', 'sudadera', seed=5)
    texto_mano(img, 98, 52, 'NOCHE.', 'sudadera', seed=6)
    texto_mano(img, 160, 64, '- R.', 'sudadera', seed=7)
    # clips, bolígrafo y pilas en el cajón
    line(img, 214, 48, 236, 44, 'negro'); line(img, 214, 49, 236, 45, 'metal_luz')
    fill(img, m_rect(222, 56, 238, 62), 'madera_luz', 'negro'); img[57:61, 236] = C['metal']
    fill(img, m_rect(222, 64, 238, 70), 'metal_osc', 'negro'); img[65:69, 236] = C['metal']
    # frente del cajón con tirador
    frente = m_poly([(56, 126), (264, 126), (268, 142), (52, 142)])
    fill(img, frente, 'madera_luz', 'negro')
    img[frente & ~edge(frente) & (BAY < .3)] = C['madera_brillo']
    fill(img, m_rect(144, 130, 176, 136), 'metal', 'negro')
    # mano de Mikel entrando por la derecha
    manga(img, [(320, 84), (320, 118), (284, 108), (276, 92)])
    mano_abierta(img, 280, 92, d=-1, luz='der')
    franja_sub(img, .4)
    vineteado(img, .5)
    return img


def guardia(img, cx, cy):
    """Guardia civil genérico a contraluz (sin rostro reconocible)."""
    cuerpo = m_poly([(cx - 10, cy + 14), (cx + 10, cy + 14), (cx + 26, cy + 24), (cx + 30, cy + 70), (cx - 30, cy + 70), (cx - 26, cy + 24)])
    fill(img, cuerpo, 'metal_osc', 'negro')
    img[cuerpo & ~edge(cuerpo) & (XX < cx - 14) & (BAY < .4)] = C['metal']
    for dx in (-14, 14):
        fill(img, m_rect(cx + dx - 4, cy + 22, cx + dx + 4, cy + 25), 'metal', 'negro')  # hombreras
    img[cy + 14:cy + 70, cx] = C['negro']
    for y in range(cy + 30, cy + 70, 8):
        img[y, cx - 2:cx + 1] = C['metal_luz']
    fill(img, m_rect(cx - 5, cy + 8, cx + 6, cy + 16), 'piel_honda', 'negro')
    cara = m_ell(cx, cy + 2, 10, 12)
    fill(img, cara, 'piel_sombra')
    img[cara & (XX > cx + 2)] = C['piel_honda']
    img[edge(cara) & (YY > cy)] = C['negro']
    img[cy + 7, cx - 6:cx + 6] = C['contorno']; img[cy + 8, cx - 5:cx + 5] = C['contorno']  # bigote
    img[cy + 1, cx - 6:cx - 2] = C['contorno']; img[cy + 1, cx + 2:cx + 6] = C['contorno']
    img[cy + 2, cx - 5:cx - 3] = C['metal_luz']; img[cy + 2, cx + 3:cx + 5] = C['metal_osc']
    # tricornio de charol
    tri = m_poly([(cx - 14, cy - 6), (cx + 14, cy - 6), (cx + 12, cy - 12), (cx + 6, cy - 16), (cx + 4, cy - 22), (cx - 12, cy - 18), (cx - 13, cy - 12)])
    fill(img, tri, 'negro', 'negro')
    line(img, cx - 10, cy - 15, cx + 2, cy - 19, 'metal'); line(img, cx - 11, cy - 8, cx + 10, cy - 8, 'metal_osc')
    fill(img, m_ell(cx, cy - 6, 16, 2), 'negro')


def noche1_3():
    """En el cuartel de la Guardia Civil no me creyeron."""
    img = nuevo()
    pared = m_rect(0, 0, W, 112)
    gradient(img, pared, ['metal_osc', 'metal_negro', 'ciruela'], np.clip(YY / 160.0 + np.abs(XX - 220) / 400.0, 0, 1))
    img[pared & (YY > 70) & (YY % 8 == 0)] = C['metal_negro']
    # ventana con luz de mañana tras el guardia
    vent = m_rect(176, 12, 260, 70)
    fill(img, m_rect(172, 8, 264, 74), 'metal', 'negro')
    gradient(img, vent, ['hueso', 'metal_luz', 'piel_luz'], (YY - 12) / 58.0)
    for x in (204, 232):
        img[12:70, x:x + 2] = C['metal']
    img[40, 176:260] = C['metal']
    rayo = m_poly([(176, 12), (260, 12), (300, 112), (150, 112)])
    img[rayo & ~vent & (BAY < .18)] = C['metal']
    # tablón con avisos genéricos y reloj
    fill(img, m_rect(16, 16, 92, 66), 'madera', 'negro')
    for k, (x, y) in enumerate([(20, 20), (46, 22), (70, 18), (24, 44), (54, 42)]):
        papel(img, [(x, y), (x + 20, y), (x + 20, y + 18), (x, y + 18)], gris=.2)
        garabatos(img, x + 3, y + 5, x + 17, 3, 'metal_osc', seed=k, paso=4)
    reloj_pared(img, 120, 26, 9, 8, 15)
    fill(img, m_rect(270, 20, 306, 30), 'metal_luz', 'negro'); tiny(img, 274, 23, 'CUARTEL', 'negro')
    # guardia tras el mostrador, máquina de escribir
    guardia(img, 218, 58)
    mostr = m_rect(150, 108, W, 140)
    fill(img, mostr, 'madera', 'negro')
    gradient(img, m_rect(151, 109, W, 139), ['madera_luz', 'madera', 'contorno'], (YY - 109) / 30.0)
    img[108, 150:W] = C['madera_brillo']
    maq = m_poly([(252, 92), (300, 92), (306, 110), (246, 110)])
    fill(img, maq, 'metal_negro', 'negro')
    papel(img, [(260, 74), (292, 74), (292, 94), (260, 94)], gris=.2)
    garabatos(img, 264, 80, 288, 2, 'negro', seed=9, paso=4)
    for k in range(3):
        img[100 + k * 3, 252:300][::3] = C['metal']
    # brazos del guardia cruzados sobre el mostrador
    manga(img, [(194, 96), (242, 96), (246, 106), (190, 106)])
    img[m_rect(190, 96, 246, 106) & (BAY < .6)] = C['metal_osc']
    img[edge(m_rect(190, 96, 246, 106))] = C['negro']
    # Mikel a la izquierda, de 3/4, explicándose
    gradient(img, m_rect(0, 112, 150, H), ['metal_negro', 'suelo', 'negro'], (YY - 112) / 68.0)
    mikel_torso(img, 104, 96, H, ancho=26, luz='der')
    mikel_cabeza(img, 104, 72, mira=3, luz='der', expr='preocupado')
    manga(img, [(124, 104), (132, 100), (150, 96), (156, 104), (136, 116)])
    mano(img, [(150, 90), (162, 88), (166, 96), (160, 104), (150, 102)], luz='der', dedos=[(154, 94, 164, 92)])
    franja_sub(img, .4)
    vineteado(img, .45)
    return img


# ================================================================== NOCHE 2
def noche2_1():
    """ARCHIVO · ESTANTERÍA C: el tubo de planos, a la luz de la linterna."""
    img = nuevo()
    gradient(img, np.ones((H, W), bool), ['metal_negro', 'suelo', 'negro'], np.clip(YY / 200.0 + np.abs(XX - 120) / 300.0, 0, 1))
    estanteria(img, 8, 8, 64, 136, 4, seed=1)
    estanteria(img, 80, 14, 196, 136, 4, seed=2)
    estanteria(img, 270, 8, 320, 136, 4, seed=3)
    # cartel de la estantería
    fill(img, m_rect(112, 2, 168, 14), 'hueso', 'negro')
    tiny(img, 116, 6, 'ESTANTERIA C', 'negro')
    img[2, 125] = C['negro']  # tilde de la Í
    # tubo de planos asomando
    tubo = m_poly([(120, 64), (200, 50), (203, 58), (123, 72)])
    fill(img, tubo, 'madera_luz', 'negro')
    img[tubo & ~edge(tubo) & (BAY < .35)] = C['madera_brillo']
    fill(img, m_ell(201, 54, 3, 5), 'madera', 'negro')
    line(img, 150, 59, 152, 67, 'madera'); line(img, 176, 55, 178, 63, 'madera')
    # Mikel a la derecha con la linterna
    mikel_torso(img, 238, 96, H, ancho=24, luz='izq')
    mikel_cabeza(img, 238, 72, mira=-3, luz='izq', expr='neutro')
    manga(img, [(214, 104), (222, 98), (206, 70), (198, 72), (204, 104)])
    mano(img, [(196, 62), (208, 60), (212, 70), (202, 76), (194, 72)], dedos=[(198, 66, 208, 64)])
    manga(img, [(256, 108), (262, 104), (250, 132), (232, 130), (234, 124)])
    linterna = m_poly([(224, 124), (240, 116), (244, 122), (228, 130)])
    fill(img, linterna, 'metal', 'negro')
    mano(img, [(226, 120), (238, 116), (242, 126), (230, 132)], dedos=[(232, 122, 238, 120)])
    linterna_haz(img, 226, 122, [(60, 40), (120, 140)], fuerza=.9)
    fill(img, m_ell(224, 124, 2, 2), 'hueso')
    franja_sub(img, .45)
    vineteado(img, .45)
    return img


def plano_locutor(img, x, y):
    """Plano limpio, letra técnica: el Locutor."""
    papel(img, [(x, y), (x + 104, y), (x + 104, y + 92), (x, y + 92)], sombra=(2, 2))
    img[m_rect(x + 2, y + 2, x + 103, y + 91) & ((XX - x) % 8 == 0) & (BAY < .5)] = C['metal_luz']
    img[m_rect(x + 2, y + 2, x + 103, y + 91) & ((YY - y) % 8 == 0) & (BAY < .5)] = C['metal_luz']
    cx, cy = x + 40, y + 34
    cab = m_rect(cx - 14, cy - 14, cx + 14, cy + 8)
    img[edge(cab)] = C['sudadera']
    img[edge(m_rect(cx - 10, cy - 10, cx, cy + 4))] = C['sudadera']
    img[m_rect(cx - 9, cy - 9, cx - 1, cy + 3) & ((XX + YY) % 3 == 0)] = C['sudadera']
    img[edge(m_rect(cx + 3, cy - 10, cx + 11, cy - 2))] = C['sudadera']
    traje = m_poly([(cx - 8, cy + 8), (cx + 8, cy + 8), (cx + 20, cy + 16), (cx + 22, cy + 50), (cx - 22, cy + 50), (cx - 20, cy + 16)])
    img[edge(traje)] = C['sudadera']
    line(img, cx, cy + 8, cx, cy + 50, 'sudadera')
    # cotas
    line(img, x + 80, cy - 14, x + 80, cy + 50, 'sudadera')
    img[cy - 14, x + 78:x + 83] = C['sudadera']; img[cy + 50, x + 78:x + 83] = C['sudadera']
    tiny(img, x + 84, cy + 14, '172', 'sudadera')
    line(img, cx + 14, cy - 4, x + 76, cy - 18, 'sudadera')
    draw_text(img, x + 4, y + 1, 'P.R.E.0.V', 'sudadera')
    tiny(img, x + 4, y + 84, 'LOCUTOR - HOJA 1/3', 'sudadera')


def plano_mano(img, x, y, ang_pts, dibujo, textos, seed):
    papel(img, ang_pts, sombra=(2, 2))
    dibujo(img, x, y)
    for i, (tx, ty, s) in enumerate(textos):
        texto_mano(img, tx, ty, s, 'contorno', seed=seed + i, jit=1)


def dib_kila(img, x, y):
    cab = m_ell(x + 30, y + 20, 12, 10)
    img[edge(cab)] = C['contorno']
    img[edge(m_ell(x + 20, y + 10, 4, 4))] = C['contorno']; img[edge(m_ell(x + 40, y + 10, 4, 4))] = C['contorno']
    cu = m_ell(x + 30, y + 46, 16, 18)
    img[edge(cu)] = C['contorno']
    for k in range(6):  # costillas
        line(img, x + 20, y + 36 + k * 4, x + 40, y + 36 + k * 4, 'pelo_sombra')
    line(img, x + 30, y + 30, x + 30, y + 62, 'contorno')
    line(img, x + 18, y + 62, x + 10, y + 74, 'contorno')
    line(img, x + 42, y + 62, x + 50, y + 74, 'contorno')
    for k in range(5):  # pelo largo
        line(img, x + 20 + k * 5, y + 12, x + 16 + k * 6, y + 34, 'pelo_med')


def dib_coro(img, x, y):
    for k, dx in enumerate((-14, 0, 14)):
        img[edge(m_ell(x + 34 + dx, y + 14 + abs(dx) // 4, 6, 7))] = C['contorno']
        line(img, x + 34 + dx, y + 21 + abs(dx) // 4, x + 34 + dx // 2, y + 32, 'contorno')
    tun = m_poly([(x + 14, y + 32), (x + 54, y + 32), (x + 64, y + 76), (x + 4, y + 76)])
    img[edge(tun)] = C['contorno']
    for k in range(4):
        line(img, x + 16 + k * 12, y + 36, x + 10 + k * 14, y + 74, 'pelo_sombra')
    img[edge(m_rect(x + 24, y + 50, x + 44, y + 62))] = C['contorno']  # fuelle
    for k in range(4):
        img[y + 52 + k * 3, x + 25:x + 43] = C['pelo_sombra']


def noche2_2():
    """Los planos: el Locutor con letra técnica; Kila y el Coro con letra irregular."""
    img = nuevo()
    d = np.sqrt(((XX - 160) / 190.0) ** 2 + ((YY - 70) / 110.0) ** 2)
    gradient(img, np.ones((H, W), bool), ['madera_luz', 'madera', 'contorno', 'suelo', 'negro'], d)
    for y in range(3, H, 9):
        line(img, 0, y, W, y + 4, 'contorno') if (y // 9) % 2 else None
    plano_mano(img, 196, 22, [(196, 18), (300, 26), (294, 126), (190, 118)], lambda im, x, y: dib_coro(im, x + 20, y + 10),
               [(216, 24, 'TRES'), (216, 34, 'CUELLOS'), (262, 104, '3')], seed=30)
    plano_mano(img, 10, 26, [(14, 20), (116, 14), (122, 122), (18, 128)], lambda im, x, y: dib_kila(im, x + 30, y + 8),
               [(20, 22, '24 COSTILLAS'), (20, 108, 'FÉMUR'), (72, 108, '¿?')], seed=10)
    plano_locutor(img, 108, 30)
    # tubo vacío y linterna
    tubo = m_poly([(40, 130), (150, 120), (152, 130), (42, 140)])
    fill(img, tubo, 'madera_luz', 'negro')
    img[tubo & ~edge(tubo) & (BAY < .3)] = C['madera_brillo']
    fill(img, m_ell(151, 125, 3, 5), 'contorno', 'negro')
    # mano sujetando la esquina del plano del Locutor
    manga(img, [(320, 120), (320, 150), (284, 150), (270, 128)])
    mano(img, [(272, 126), (254, 122), (240, 116), (244, 110), (258, 114), (276, 116), (286, 132)], luz='der',
         dedos=[(248, 114, 258, 118)])
    franja_sub(img, .4)
    vineteado(img, .5)
    return img


# ================================================================== NOCHE 3
def recorte(img, x, y, w, h, lineas, seed, foto=True):
    """Recorte de periódico: la 1.ª línea es la fecha (letra pequeña), las demás el titular (5x7, con tildes)."""
    papel(img, [(x, y), (x + w, y), (x + w, y + h), (x, y + h)], sombra=(2, 2), gris=.12)
    tiny(img, x + 4, y + 3, lineas[0], 'metal_osc')
    for i, s in enumerate(lineas[1:]):
        draw_text(img, x + 4, y + 7 + i * 10, s, 'negro')
    yy = y + 9 + (len(lineas) - 1) * 10
    if foto:
        f = m_rect(x + 4, yy, x + 30, yy + 20)
        gradient(img, f, ['metal', 'metal_osc', 'negro'], (YY - yy) / 20.0 + ((XX * 7 + YY * 3) % 5) / 20.0)
        img[edge(f)] = C['negro']
        garabatos(img, x + 34, yy + 2, x + w - 4, max(1, (y + h - yy - 4) // 4), 'metal_osc', seed=seed, paso=4)
    else:
        garabatos(img, x + 4, yy + 2, x + w - 4, max(1, (y + h - yy - 4) // 4), 'metal_osc', seed=seed, paso=4)


def walkie(img, x, y, freq='1610', w=22, h=46):
    b = m_rect(x, y, x + w, y + h)
    fill(img, b, 'metal_negro', 'negro')
    img[b & ~edge(b) & (XX < x + 3)] = C['metal_osc']
    fill(img, m_rect(x + 4, y - 16, x + 8, y), 'metal_negro', 'negro')
    vis = m_rect(x + 3, y + 4, x + w - 3, y + 14)
    fill(img, vis, 'negro', 'metal_osc')
    tiny(img, x + 4, y + 7, freq, 'rojo')
    gr = m_rect(x + 3, y + 18, x + w - 3, y + h - 4)
    img[gr & ((YY - y) % 3 == 0)] = C['negro']
    img[y + 2, x + w - 4] = C['rojo']


def noche3_1():
    """Los recortes de 1981 a 1983, sobre la caja documental."""
    img = nuevo()
    d = np.sqrt(((XX - 150) / 190.0) ** 2 + ((YY - 70) / 110.0) ** 2)
    gradient(img, np.ones((H, W), bool), ['madera', 'contorno', 'suelo', 'negro'], d)
    for y in range(5, H, 9):
        line(img, 0, y, W, y + 3, 'suelo') if (y // 9) % 2 else None
    # caja documental abierta a la izquierda
    caja = m_poly([(0, 20), (54, 14), (60, 132), (0, 136)])
    fill(img, caja, 'madera_luz', 'negro')
    img[caja & ~edge(caja) & (BAY < .3)] = C['madera']
    for k in range(4):
        fill(img, m_rect(2, 30 + k * 6, 50, 34 + k * 6), ['hueso', 'metal_luz', 'madera_brillo', 'hueso'][k], 'contorno')
    fill(img, m_rect(6, 96, 50, 114), 'hueso', 'contorno')
    tiny(img, 9, 99, 'KILOHERCIO', 'contorno'); tiny(img, 9, 106, '81-83', 'contorno')
    recorte(img, 64, 8, 116, 62, ['SEPT. 1981', 'DESAPARECE UNA', 'JOVEN EN LA RADIO'], seed=1)
    recorte(img, 188, 6, 112, 50, ['MAYO 1982', 'DOS TÉCNICOS NO', 'VUELVEN A CASA'], seed=2, foto=False)
    recorte(img, 62, 78, 82, 54, ['ENE. 1983', 'OTRA BAJA EN', 'KILOHERCIO'], seed=4, foto=False)
    recorte(img, 150, 62, 140, 72, ['14 NOV. 1983', 'PRECINTADA LA', 'EMISORA. NI RASTRO', 'DEL PÚBLICO'], seed=3)
    # walkie al lado, encendido
    walkie(img, 292, 80, freq='1610')
    franja_sub(img, .4)
    vineteado(img, .5)
    return img


def noche3_2():
    """En 1610, una voz como la de R.: «Aquí se me oye mejor.»"""
    img = nuevo()
    gradient(img, np.ones((H, W), bool), ['metal_negro', 'suelo', 'negro'], np.clip(YY / 200.0 + np.abs(XX - 200) / 300.0, 0, 1))
    estanteria(img, 0, 0, 90, 140, 4, seed=7)
    oscurecer(img, XX < 92, .55)
    cx, cy = 218, 62
    mikel_torso(img, cx, cy + 46, H, ancho=26, luz='izq', s=2.0)
    mikel_cabeza(img, cx, cy, mira=-2, luz='izq', expr='preocupado', dura=True, luz_col='rojo_osc', s=2.0)
    # walkie en la mano, a la altura de la cara
    wx, wy = 136, 64
    glow(img, wx + 11, wy + 8, 34, 'rojo_osc', .5, under=(img.max(-1) < 50))
    walkie(img, wx, wy, freq='1610', w=24, h=50)
    mano(img, [(wx + 18, wy + 26), (wx + 34, wy + 22), (wx + 40, wy + 36), (wx + 34, wy + 52), (wx + 16, wy + 50)], luz='izq',
         dedos=[(wx + 18, wy + 32, wx + 30, wy + 30), (wx + 18, wy + 38, wx + 30, wy + 37), (wx + 18, wy + 44, wx + 30, wy + 44)])
    manga(img, [(wx + 30, wy + 48), (wx + 40, wy + 40), (wx + 64, wy + 70), (wx + 56, H), (wx + 30, H)])
    onda(img, wx - 2, wy + 30, 3, s=-1)
    bocadillo(img, 8, 6, 'AQUÍ SE ME OYE MEJOR.', (wx + 4, wy - 4), borde='rojo', col='rojo', maxw=118)
    franja_sub(img, .4)
    vineteado(img, .45)
    return img


def noche3_3():
    """El Locutor, en el monitor, emplaza al directo de «pasado mañana»."""
    img = nuevo()
    gradient(img, np.ones((H, W), bool), ['ciruela', 'metal_negro', 'negro'], np.clip(np.abs(XX - 170) / 220.0 + YY / 300.0, 0, 1))

    def pantalla(im, scr):
        gradient(im, scr, ['metal_osc', 'metal_negro', 'negro'], np.clip((YY - 30) / 100.0, 0, 1))
        # pasillo en perspectiva
        line(im, 120, 120, 150, 72, 'metal'); line(im, 236, 120, 206, 72, 'metal')
        im[scr & (YY == 72) & (XX > 150) & (XX < 206)] = C['metal']
        glow(im, 186, 44, 30, 'rojo_osc', .5, under=scr)
        locutor_silueta(im, 178, 50, s=1.5, col='metal', luz='metal_luz')
        im[scr & (YY % 2 == 0) & (BAY < .15)] = C['negro']
        tiny(im, 106, 16, 'CAM 3', 'metal_luz')
    crt(img, 96, 8, 166, 122, pantalla=pantalla, ruido=False)
    # mesa y radio pequeña al lado
    oficina_mesa(img, 132)
    radio_oficina(img, 4, 92, freq='1030', encendida=True, w=84, h=40)
    onda(img, 2, 112, 3, s=-1)
    bocadillo(img, 4, 4, 'NOS VEMOS EN EL DIRECTO DE PASADO MAÑANA.', (40, 96), borde='rojo', col='rojo', maxw=86)
    franja_sub(img, .4)
    vineteado(img, .4)
    return img


# ================================================================== NOCHE 4
def noche4_1():
    """Una cinta sin etiqueta sobre la mesa. Solo una firma: «R.»"""
    img = nuevo()
    d = np.sqrt(((XX - 160) / 180.0) ** 2 + ((YY - 76) / 110.0) ** 2)
    gradient(img, np.ones((H, W), bool), ['metal', 'metal_osc', 'metal_negro', 'negro'], d)
    for y in range(6, H, 12):
        img[y, :][::2] = C['metal_negro']
    # casete grande en el centro (cenital)
    x, y, w, h = 96, 34, 128, 80
    c = m_rect(x, y, x + w, y + h)
    fill(img, c, 'metal_negro', 'negro')
    img[c & ~edge(c) & (YY < y + 4)] = C['metal_osc']
    lab = m_rect(x + 8, y + 6, x + w - 8, y + 44)
    fill(img, lab, 'hueso', 'contorno')
    img[y + 10, x + 9:x + w - 9] = C['metal_luz']
    texto_mano(img, x + 52, y + 13, 'R.', 'sudadera', seed=2)
    win = m_rect(x + 30, y + 26, x + 98, y + 40)
    fill(img, win, 'metal_osc', 'negro')
    for cx_ in (x + 42, x + 86):
        fill(img, m_ell(cx_, y + 33, 7, 7), 'madera', 'negro')
        fill(img, m_ell(cx_, y + 33, 3, 3), 'hueso', 'negro')
        for a in range(0, 360, 60):
            img[int(y + 33 + 2 * np.sin(np.radians(a))), int(cx_ + 2 * np.cos(np.radians(a)))] = C['negro']
    fill(img, m_poly([(x + 26, y + h), (x + 34, y + 56), (x + 94, y + 56), (x + 102, y + h)]), 'metal_osc', 'negro')
    for k in range(4):
        fill(img, m_ell(x + 44 + k * 14, y + 68, 2, 2), 'negro')
    for (a, b) in ((x + 4, y + 4), (x + w - 5, y + 4), (x + 4, y + h - 5), (x + w - 5, y + h - 5)):
        img[b, a] = C['metal']
    # el radiocasete al lado, abierto
    fill(img, m_rect(246, 40, 316, 112), 'metal_osc', 'negro')
    fill(img, m_rect(252, 48, 310, 80), 'negro', 'metal')
    for k in range(5):
        fill(img, m_rect(252 + k * 12, 88, 262 + k * 12, 96), 'metal', 'negro')
    # mano a punto de cogerla
    manga(img, [(0, 74), (0, 112), (50, 106), (52, 90)])
    mano_abierta(img, 48, 92, d=1)
    franja_sub(img, .4)
    vineteado(img, .5)
    return img


def noche4_2():
    """La cinta de R. preparando el directo. Mañana es la noche del directo."""
    img = nuevo()
    oficina_fondo(img, hora='06:07', crts=False)
    # cartel ON AIR apagado en la pared
    fill(img, m_rect(120, 22, 200, 46), 'negro', 'metal_osc')
    fill(img, m_rect(124, 26, 196, 42), 'suelo')
    draw_text(img, 140, 28, 'ON AIR', 'rojo_osc')
    # Mikel escuchando, inclinado hacia el aparato (detrás de la mesa)
    mikel_torso(img, 220, 96, H, ancho=24, luz='izq')
    mikel_cabeza(img, 220, 72, mira=-3, luz='izq', expr='preocupado', luz_col=None)
    oficina_mesa(img)
    # radiocasete sobre la mesa
    rc = m_rect(40, 76, 138, 112)
    fill(img, rc, 'metal_osc', 'negro')
    img[rc & ~edge(rc) & (YY < 79)] = C['metal']
    for gx in (44, 112):
        g = m_ell(gx + 11, 94, 10, 10)
        fill(img, g, 'metal_negro', 'negro')
        img[g & ((XX + YY) % 2 == 0)] = C['negro']
    fill(img, m_rect(68, 82, 110, 104), 'negro', 'metal')
    cinta_casete(img, 67, 80, etiqueta='R.', seed=2)
    img[74:76, 52] = C['rojo']
    line(img, 46, 76, 60, 66, 'metal'); line(img, 60, 66, 120, 66, 'metal'); line(img, 120, 66, 132, 76, 'metal')
    onda(img, 140, 94, 3, s=1)
    manga(img, [(196, 106), (204, 100), (176, 120), (162, 126), (168, 118)])
    mano(img, [(150, 116), (166, 112), (170, 122), (154, 126)])
    bocadillo(img, 4, 4, 'SI ESTÁS OYENDO ESTO, MAÑANA ES LA NOCHE DEL DIRECTO.', (80, 76), borde='rojo', col='rojo', maxw=110)
    franja_sub(img, .4)
    vineteado(img, .45)
    return img


# ================================================================== NOCHE 5
def recepcion_fondo(img):
    pared = m_rect(0, 0, W, 128)
    gradient(img, pared, ['ciruela', 'morado_sombra', 'metal_negro', 'negro'], np.clip(np.abs(XX - 160) / 260.0 + YY / 260.0, 0, 1))
    for y in range(0, 128, 8):
        img[y, :] = C['negro']
        for x in range((y // 8 % 2) * 8, W, 16):
            img[y:y + 8, x] = C['negro']


def noche5_1():
    """06:04: la puerta principal no abre."""
    img = nuevo()
    recepcion_fondo(img)
    # puerta doble con cristales: fuera amanece
    px0, px1 = 96, 230
    fill(img, m_rect(px0 - 6, 10, px1 + 6, 140), 'metal_osc', 'negro')
    for k, (a, b) in enumerate(((px0, 161), (165, px1))):
        hoja = m_rect(a, 14, b, 140)
        fill(img, hoja, 'metal_negro', 'negro')
        cr = m_rect(a + 6, 20, b - 6, 96)
        gradient(img, cr, ['piel', 'piel_sombra', 'ciruela', 'noche'], 1 - (YY - 20) / 76.0)
        fill(img, m_poly([(a + 6, 80), (a + 30, 70), (b - 6, 78), (b - 6, 96), (a + 6, 96)]) & cr, 'ciruela')
        img[cr & ((XX - YY) % 23 == 0)] = C['piel_luz']
        img[edge(cr)] = C['negro']
    # cadena y candado electromagnético
    fill(img, m_rect(150, 98, 176, 112), 'metal', 'negro')
    img[104, 152:174] = C['metal_osc']
    img[100, 172:174] = C['rojo']  # piloto del cierre (lo controla el panel del Estudio A)
    # reloj de pared
    fill(img, m_rect(250, 20, 304, 36), 'negro', 'metal_osc')
    draw_text(img, 262, 22, '06:04', 'cremallera')
    suelo = m_rect(0, 128, W, H)
    gradient(img, suelo, ['metal_osc', 'metal_negro', 'suelo', 'negro'], (YY - 128) / 52.0)
    luz_suelo = m_poly([(96, 140), (230, 140), (270, 180), (60, 180)])
    img[luz_suelo & (BAY < .2)] = C['piel_sombra']
    # tiradores verticales
    for hx in (154, 170):
        fill(img, m_rect(hx, 62, hx + 3, 98), 'metal_luz', 'negro')
    # Mikel de espaldas, a la derecha, tirando del tirador izquierdo con el brazo extendido
    mikel_espalda(img, 214, 70, luz='izq', bottom=H, ancho=24)
    manga(img, [(194, 92), (190, 102), (162, 84), (166, 76)])
    mano(img, [(150, 74), (160, 72), (164, 82), (156, 88), (150, 84)], dedos=[(152, 78, 160, 77)])
    chispazo(img, 52, 54, 'CLAC CLAC')
    chispazo(img, 278, 50, 'CLAC')
    franja_sub(img, .4)
    vineteado(img, .4)
    return img


def noche5_2():
    """La megafonía: «El invitado no se marcha hasta que termine la temporada.»"""
    img = nuevo()
    recepcion_fondo(img)
    # techo y altavoz de bocina
    fill(img, m_rect(0, 0, W, 10), 'metal_negro', 'negro')
    line(img, 200, 10, 200, 22, 'metal_osc')
    altavoz_bocina(img, 200, 24, s=1, encendido=True, k=1.6)
    # rótulo de la recepción, apagado
    fill(img, m_rect(14, 56, 122, 80), 'negro', 'metal_osc')
    draw_text(img, 20, 59, 'RADIO KILOHERCIO', 'metal')
    tiny(img, 22, 69, '1030 AM', 'metal_osc')
    # mostrador
    m = m_rect(0, 112, 140, 140)
    fill(img, m, 'metal_osc', 'negro'); img[112, 0:140] = C['metal']
    gradient(img, m_rect(0, 140, W, H), ['metal_negro', 'suelo', 'negro'], (YY - 140) / 40.0)
    # Mikel mirando hacia arriba, al altavoz
    mikel_torso(img, 242, 104, H, ancho=26, luz='izq')
    mikel_cabeza(img, 242, 80, mira=-2, luz='izq', expr='arriba', sudor=True, luz_col='rojo_osc')
    onda(img, 232, 26, 3, s=1)
    bocadillo(img, 6, 4, 'EL INVITADO NO SE MARCHA HASTA QUE TERMINE LA TEMPORADA.', (190, 22), borde='rojo', col='rojo', maxw=150)
    franja_sub(img, .4)
    vineteado(img, .4)
    return img


def noche5_3():
    """Una caja: agua, conservas, pilas y una manta."""
    img = nuevo()
    d = np.sqrt(((XX - 160) / 180.0) ** 2 + ((YY - 76) / 110.0) ** 2)
    gradient(img, np.ones((H, W), bool), ['metal_osc', 'metal_negro', 'suelo', 'negro'], d)
    for x in range(0, W, 20):
        img[:, x] = C['negro']
    # caja de cartón abierta (cenital)
    caja = m_rect(74, 26, 246, 132)
    fill(img, caja, 'madera_luz', 'negro')
    for pts in ([(74, 26), (246, 26), (232, 6), (88, 6)], [(74, 26), (54, 40), (54, 118), (74, 132)],
                [(246, 26), (266, 40), (266, 118), (246, 132)]):
        f = m_poly(pts)
        fill(img, f, 'madera_brillo', 'negro')
        img[f & ~edge(f) & (BAY < .3)] = C['madera_luz']
    interior = m_rect(80, 30, 240, 128)
    fill(img, interior, 'madera')
    img[interior & (YY < 36) & (BAY < .6)] = C['contorno']
    # manta doblada
    manta = m_rect(84, 80, 160, 124)
    fill(img, manta, 'sudadera_marron', 'negro')
    img[manta & ~edge(manta) & ((XX - 84) % 8 < 2)] = C['madera']
    img[manta & ~edge(manta) & ((YY - 80) % 8 < 2)] = C['madera']
    img[100, 85:160] = C['negro']
    # botellas de agua
    for k in range(3):
        b = m_rect(88 + k * 20, 36, 104 + k * 20, 76)
        fill(img, b, 'metal_luz', 'negro')
        img[b & ~edge(b) & (XX > 98 + k * 20) & (BAY < .6)] = C['metal']
        img[b & ~edge(b) & (YY > 50) & (YY < 58)] = C['hueso']
        fill(img, m_ell(96 + k * 20, 40, 3, 3), 'metal', 'negro')
    # conservas
    for k, (x, y) in enumerate([(168, 40), (196, 40), (168, 66), (196, 66)]):
        lata = m_ell(x + 11, y + 11, 11, 11)
        fill(img, lata, 'metal', 'negro')
        img[m_ell(x + 11, y + 11, 8, 8) & ~m_ell(x + 11, y + 11, 7, 7)] = C['metal_osc']
        img[lata & (XX < x + 7) & (BAY < .4)] = C['metal_luz']
        fill(img, m_rect(x + 6, y + 9, x + 16, y + 13), 'metal_osc')
    # pilas
    for k in range(4):
        p = m_rect(170 + k * 14, 96, 180 + k * 14, 122)
        fill(img, p, 'madera_luz' if k % 2 else 'metal_osc', 'negro')
        img[96:122, 172 + k * 14] = C['metal_luz']
        fill(img, m_rect(173 + k * 14, 93, 177 + k * 14, 96), 'metal_luz', 'negro')
    franja_sub(img, .4)
    vineteado(img, .5)
    return img


# ================================================================== NOCHE 6
TERM = 'cremallera'


def noche6_1():
    """El terminal del control: registro, plantilla, informe del transmisor y PARA_MIKEL.TXT."""
    img = nuevo()
    gradient(img, np.ones((H, W), bool), ['metal_negro', 'suelo', 'negro'], np.clip(np.abs(XX - 120) / 220.0 + YY / 300.0, 0, 1))
    # bastidores de equipos al fondo
    for x0 in (196, 250):
        fill(img, m_rect(x0, 8, x0 + 48, 136), 'metal_negro', 'negro')
        for y in range(14, 130, 10):
            fill(img, m_rect(x0 + 3, y, x0 + 45, y + 8), 'metal_osc', 'negro')
            img[y + 4, x0 + 6] = C['madera_luz'] if (y // 10) % 3 else C['metal']
    # rejilla en el suelo con un resplandor rojo debajo (pista)
    rej = m_rect(182, 124, 214, 134)
    glow(img, 198, 129, 22, 'rojo_osc', .5)
    fill(img, rej, 'negro', 'metal_osc')
    for x in range(184, 214, 3):
        img[125:134, x] = C['metal_osc']
    # terminal
    t = m_poly([(30, 22), (170, 22), (176, 118), (24, 118)])
    fill(img, t, 'metal', 'negro')
    img[t & ~edge(t) & (XX > 160) & (BAY < .6)] = C['metal_osc']
    scr = m_rect(40, 30, 160, 104)
    fill(img, scr, 'contorno', 'negro')
    lines = ['A:>DIR', 'REGISTRO.TXT', 'PLANTILLA.TXT', 'TRANSMISOR.TXT', 'PARA_MIKEL.TXT']
    for i, s in enumerate(lines):
        if i == 4:
            fill(img, m_rect(44, 36 + i * 12, 46 + text_width(s) + 4, 36 + i * 12 + 10), TERM)
            draw_text(img, 46, 36 + i * 12 - 1, s, 'contorno')
        else:
            draw_text(img, 46, 36 + i * 12 - 1, s, TERM)
    img[scr & (YY % 2 == 0) & (BAY < .5) & (img == C['contorno']).all(-1)] = C['negro']
    glow(img, 100, 66, 110, 'madera', .35, under=(img.max(-1) < 40))
    fill(img, m_poly([(20, 118), (180, 118), (190, 132), (10, 132)]), 'metal_osc', 'negro')
    for k in range(12):
        img[122:124, 24 + k * 13:32 + k * 13] = C['metal']
        img[126:128, 20 + k * 13:28 + k * 13] = C['metal']
    # Mikel de perfil a la derecha, iluminado por la pantalla ámbar
    mikel_torso(img, 250, 96, H, ancho=24, luz='izq')
    mikel_cabeza(img, 250, 72, mira=-3, luz='izq', expr='neutro', dura=True)
    franja_sub(img, .35)
    vineteado(img, .45)
    return img


def noche6_2():
    """La plantilla: «Mikel. Alta 12-11-91. Baja ____»."""
    img = nuevo()
    gradient(img, np.ones((H, W), bool), ['metal_osc', 'metal_negro', 'negro'], np.clip(np.sqrt(((XX - 160) / 200.0) ** 2 + ((YY - 70) / 120.0) ** 2), 0, 1))
    marco = m_rect(14, 4, 306, 136)
    fill(img, marco, 'metal', 'negro')
    img[marco & ~edge(marco) & (BAY < .3)] = C['metal_osc']
    scr = m_rect(24, 10, 296, 128)
    fill(img, scr, 'contorno', 'negro')
    filas = [('PLANTILLA 1980-1991', None), ('R.', 'FUNDADOR'), ('T. ALONSO', 'BAJA 05-82'), ('J. PRIETO', 'BAJA 05-82'),
             ('H. CUBERO', 'BAJA 01-83'), ('IRENE', ''), ('MIKEL', 'ALTA 12-11-91  BAJA ____')]
    for i, (a, b) in enumerate(filas):
        y = 14 + i * 15
        if i == 6:
            fill(img, m_rect(28, y + 1, 292, y + 11), TERM)
            draw_text(img, 32, y, a, 'contorno'); draw_text(img, 104, y, b, 'contorno')
        else:
            draw_text(img, 32, y, a, TERM)
            if b:
                draw_text(img, 104 if i else 140, y, b, TERM)
        if i == 0:
            img[y + 10, 32:32 + text_width(a)] = C[TERM]
    img[scr & (YY % 2 == 0) & (BAY < .5) & (img == C['contorno']).all(-1)] = C['negro']
    fill(img, m_rect(32, 14 + 7 * 15 + 1, 38, 14 + 7 * 15 + 10), TERM)  # cursor
    glow(img, 160, 70, 180, 'madera', .2, under=~marco)
    franja_sub(img, .45)
    vineteado(img, .35)
    return img


# ================================================================== NOCHE 7
def noche7_1():
    """R., en 1590: «Anoche alguien habló con mi voz.»"""
    img = nuevo()
    oficina_fondo(img, hora='06:01', persianas=(0.2, 0.5))
    mikel_torso(img, 86, 96, H, ancho=24, luz='der')
    mikel_cabeza(img, 86, 72, mira=3, luz='der', expr='preocupado', luz_col=None)
    oficina_mesa(img)
    glow(img, 196, 92, 80, 'rojo_osc', .5, under=(img.max(-1) < 60))
    radio_oficina(img, 150, 68, freq='1590', encendida=True)
    onda(img, 248, 90, 3, s=1)
    manga(img, [(108, 104), (116, 102), (140, 122), (130, 128)])
    mano(img, [(134, 118), (148, 116), (150, 126), (136, 128)], luz='der')
    bocadillo(img, 198, 4, 'ANOCHE ALGUIEN HABLÓ CON MI VOZ.', (210, 70), borde='rojo', col='rojo', maxw=106)
    franja_sub(img, .4)
    vineteado(img, .45)
    return img


def noche7_2():
    """La libreta: baja, media, alta. Y R.: «No bajes. No me busques.»"""
    img = nuevo()
    gradient(img, np.ones((H, W), bool), ['metal', 'metal_osc', 'metal_negro', 'negro'],
             np.clip(np.sqrt(((XX - 130) / 190.0) ** 2 + ((YY - 76) / 110.0) ** 2), 0, 1))
    libreta(img, 70, 22, 150, 110, lineas=())
    texto_mano(img, 86, 30, 'EN ORDEN:', 'sudadera', seed=40)
    for i, s in enumerate(('BAJA', 'MEDIA', 'ALTA')):
        texto_mano(img, 92, 50 + i * 20, s + ' ', 'sudadera', seed=50 + i)
        img[58 + i * 20, 136:186] = C['sudadera']
    texto_mano(img, 160, 112, '1590', 'contorno', seed=60)
    img[m_ell(172, 115, 18, 7) & ~m_ell(172, 115, 17, 6)] = C['contorno']
    # lápiz en la mano
    manga(img, [(320, 70), (320, 116), (290, 112), (270, 90)])
    mano(img, [(272, 88), (254, 84), (240, 76), (244, 70), (260, 74), (284, 80), (290, 104)], luz='der', dedos=[(250, 76, 262, 80)])
    line(img, 244, 72, 196, 58, 'madera_luz'); line(img, 244, 73, 196, 59, 'madera')
    img[57:59, 194:197] = C['negro']
    # la radio, fuera de cuadro a la izquierda
    bocadillo(img, 4, 4, 'NO BAJES. NO ME BUSQUES.', (2, 78), borde='rojo', col='rojo', maxw=60)
    franja_sub(img, .4)
    vineteado(img, .4)
    return img


# ================================================================== NOCHE 8
def bobina(img, cx, cy, r=26, etiqueta=None):
    fill(img, m_ell(cx, cy, r, r), 'metal', 'negro')
    img[m_ell(cx, cy, r - 3, r - 3) & ~m_ell(cx, cy, r - 4, r - 4)] = C['metal_osc']
    fill(img, m_ell(cx, cy, r - 6, r - 6), 'contorno')
    img[m_ell(cx, cy, r - 6, r - 6) & ((np.sqrt((XX - cx) ** 2 + (YY - cy) ** 2) % 2) < .8)] = C['madera']
    for a in (90, 210, 330):
        h = m_ell(cx + (r * .55) * np.cos(np.radians(a)), cy + (r * .55) * np.sin(np.radians(a)), r * .18, r * .18)
        fill(img, h, 'metal_negro', 'negro')
    fill(img, m_ell(cx, cy, r * .18, r * .18), 'metal_luz', 'negro')
    img[cy, cx] = C['negro']


def noche8_1():
    """La bobina: «13/11/83 — NO EMITIR»."""
    img = nuevo()
    gradient(img, np.ones((H, W), bool), ['metal_negro', 'suelo', 'negro'], np.clip(YY / 200.0 + np.abs(XX - 160) / 300.0, 0, 1))
    estanteria(img, 0, 0, 320, 150, 4, seed=11)
    oscurecer(img, np.ones((H, W), bool), .65)
    # caja de la bobina sostenida en primer plano
    caja = m_rect(92, 18, 214, 128)
    fill(img, caja, 'madera_luz', 'negro')
    img[caja & ~edge(caja) & (XX > 204) & (BAY < .6)] = C['madera']
    img[caja & ~edge(caja) & (YY < 24)] = C['madera_brillo']
    bobina(img, 153, 62, 32)
    lab = m_rect(100, 98, 206, 122)
    fill(img, lab, 'hueso', 'contorno')
    texto_mano(img, 104, 99, '13/11/83', 'sudadera', seed=3)
    texto_mano(img, 104, 110, '- NO EMITIR', 'contorno', seed=4)
    for (x0, s) in ((60, 1), (246, -1)):
        manga(img, [(x0 - 60 * s, 100), (x0 - 60 * s, 140), (x0 + 6 * s, 132), (x0 + 30 * s, 112)])
    mano(img, [(66, 96), (96, 88), (100, 100), (96, 116), (72, 118)], dedos=[(80, 98, 98, 96), (80, 106, 98, 106)])
    mano(img, [(240, 96), (210, 88), (206, 100), (210, 116), (234, 118)], luz='der', dedos=[(226, 98, 208, 96), (226, 106, 208, 106)])
    linterna_haz(img, 300, 0, [(60, 40), (180, 160)], fuerza=.3)
    franja_sub(img, .4)
    vineteado(img, .45)
    return img


def noche8_2():
    """Cara B: «Gracias, R. Desde ahora el programa es mío.»"""
    img = nuevo()
    gradient(img, np.ones((H, W), bool), ['ciruela', 'metal_negro', 'negro'], np.clip(np.abs(XX - 110) / 240.0 + YY / 300.0, 0, 1))
    # magnetófono de bobina abierta
    mg = m_rect(20, 30, 176, 138)
    fill(img, mg, 'metal_osc', 'negro')
    img[mg & ~edge(mg) & (YY < 34)] = C['metal']
    bobina(img, 58, 66, 26)
    bobina(img, 138, 66, 26)
    line(img, 58, 92, 80, 104, 'contorno'); line(img, 138, 92, 116, 104, 'contorno')
    fill(img, m_rect(76, 100, 120, 112), 'metal', 'negro')
    draw_text(img, 81, 101, 'CARA B', 'negro')
    for k in range(5):
        fill(img, m_rect(34 + k * 22, 118, 50 + k * 22, 128), 'metal_luz' if k != 2 else 'metal', 'negro')
    vu = m_rect(150, 112, 170, 130)
    fill(img, vu, 'piel_luz', 'negro'); line(img, 152, 128, 166, 116, 'rojo')
    glow(img, 100, 70, 100, 'rojo_osc', .35, under=(img.max(-1) < 50))
    onda(img, 178, 70, 3, s=1)
    # Mikel horrorizado a la derecha
    mikel_torso(img, 252, 94, H, ancho=26, luz='izq')
    mikel_cabeza(img, 252, 70, mira=-2, luz='izq', expr='miedo', sudor=True, dura=True, luz_col='rojo_osc')
    bocadillo(img, 30, 2, 'GRACIAS, R. DESDE AHORA EL PROGRAMA ES MÍO.', (120, 40), borde='rojo', col='rojo', maxw=180)
    franja_sub(img, .4)
    vineteado(img, .4)
    return img


# ================================================================== NOCHE 9
def noche9_1():
    """Última transmisión de R.: «Esta noche vienen los tres a la vez.»"""
    img = nuevo()
    oficina_fondo(img, hora='06:00', persianas=(0.7, 0.7))
    mikel_torso(img, 244, 98, H, ancho=24, luz='izq')
    mikel_cabeza(img, 244, 74, mira=-2, luz='izq', expr='cansado', sudor=True, dura=True, luz_col='rojo_osc')
    oficina_mesa(img)
    manga(img, [(218, 106), (226, 102), (214, 126), (200, 128), (198, 120)])
    mano(img, [(184, 118), (200, 116), (202, 126), (186, 129)])
    glow(img, 90, 90, 90, 'rojo_osc', .6, under=(img.max(-1) < 60))
    radio_oficina(img, 44, 68, freq='1590', encendida=True)
    onda(img, 40, 88, 3, s=-1)
    libreta(img, 128, 110, 48, 22)
    bocadillo(img, 4, 2, 'ESTA NOCHE VIENEN LOS TRES A LA VEZ.', (60, 72), borde='rojo', col='rojo', maxw=120)
    franja_sub(img, .4)
    vineteado(img, .45)
    return img


def noche9_2():
    """El pasillo: altavoces en todas las paredes. «Como en el 83.»"""
    img = nuevo()
    # pasillo en perspectiva hacia un punto de fuga
    vx, vy = 160, 70
    gradient(img, np.ones((H, W), bool), ['metal_negro', 'suelo', 'negro'], np.clip(np.abs(YY - vy) / 110.0 + np.abs(XX - vx) / 400.0, 0, 1))
    techo = m_poly([(0, 0), (W, 0), (vx + 22, vy - 18), (vx - 22, vy - 18)])
    gradient(img, techo, ['metal_negro', 'negro'], 1 - YY / 52.0)
    suelo = m_poly([(0, H), (W, H), (vx + 22, vy + 20), (vx - 22, vy + 20)])
    gradient(img, suelo, ['metal_osc', 'metal_negro', 'suelo'], 1 - (YY - vy) / 110.0)
    for k in range(-6, 7):
        line(img, vx + k * 4, vy + 20, vx + k * 60, H, 'metal_negro')
    fondo = m_rect(vx - 22, vy - 18, vx + 22, vy + 20)
    fill(img, fondo, 'negro')
    for x in (0, W):
        line(img, x, 0, vx - 22 if x == 0 else vx + 22, vy - 18, 'metal_osc')
        line(img, x, H, vx - 22 if x == 0 else vx + 22, vy + 20, 'metal_osc')
    # fluorescentes apagados
    for t in (.15, .4, .62):
        y = int(vy - 18 - (vy - 18) * (1 - t) * 1.0)
        w = int(22 + (160 - 22) * (1 - t))
        fill(img, m_rect(vx - w // 3, y, vx + w // 3, y + 2), 'metal_osc', 'negro')
    # altavoces de bocina en ambas paredes, encendidos
    for (x, y, s, enc) in ((20, 50, 1, True), (300, 50, -1, True), (78, 60, 1, True), (242, 60, -1, True), (118, 66, 1, True), (202, 66, -1, True)):
        altavoz_bocina(img, x, y, s=s, encendido=enc)
    # al fondo, tres siluetas apenas sugeridas
    sil = m_poly([(vx - 16, vy + 20), (vx - 16, vy + 2), (vx - 12, vy - 6), (vx - 8, vy + 2), (vx - 8, vy + 20)]) | \
        m_ell(vx, vy + 2, 5, 5) | m_poly([(vx - 4, vy + 6), (vx + 4, vy + 6), (vx + 6, vy + 20), (vx - 6, vy + 20)]) | \
        m_ell(vx + 10, vy - 1, 2.5, 2.5) | m_ell(vx + 14, vy - 3, 2.5, 2.5) | m_ell(vx + 18, vy - 1, 2.5, 2.5) | \
        m_poly([(vx + 8, vy + 2), (vx + 20, vy + 2), (vx + 22, vy + 20), (vx + 6, vy + 20)])
    img[sil & (BAY < .7)] = C['ciruela']
    img[vy - 4, vx - 13] = C['rojo']; img[vy - 4, vx - 11] = C['rojo']
    # Mikel pequeño de espaldas en primer término
    mikel_pequeno(img, 160, 138, luz='izq')
    bocadillo(img, 40, 2, 'Y ÉL VA A EMITIR POR TODOS LOS ALTAVOCES, COMO EN EL 83.', (40, 52), borde='rojo', col='rojo', maxw=230)
    franja_sub(img, .4)
    vineteado(img, .35)
    return img


def noche9_3():
    """Bajo la rejilla del suelo, algo parecido a un fuelle. Lo oí. No lo vi."""
    img = nuevo()
    # suelo de la oficina visto desde arriba, la rejilla en el centro
    gradient(img, np.ones((H, W), bool), ['metal_osc', 'metal_negro', 'suelo', 'negro'],
             np.clip(np.sqrt(((XX - 160) / 200.0) ** 2 + ((YY - 70) / 120.0) ** 2), 0, 1))
    for x in range(0, W, 32):
        img[:, x] = C['negro']
    for y in range(0, H, 32):
        img[y, :] = C['negro']
    rej = m_rect(100, 34, 220, 106)
    glow(img, 160, 70, 90, 'rojo_osc', .45)
    fill(img, rej, 'negro', 'metal')
    inner = m_rect(104, 38, 216, 102)
    gradient(img, inner, ['rojo_osc', 'suelo', 'negro'], np.clip(np.sqrt(((XX - 160) / 60.0) ** 2 + ((YY - 72) / 36.0) ** 2), 0, 1))
    for x in range(104, 216, 6):
        fill(img, m_rect(x, 38, x + 2, 102), 'metal_osc')
        img[38:102, x] = C['metal']
    img[m_ell(160, 74, 3, 2) & (BAY < .5)] = C['rojo']  # un piloto, muy abajo
    for (a, b) in ((102, 36), (218, 36), (102, 104), (218, 104)):
        img[b, a] = C['metal_luz']
    # zapatillas de Mikel en el borde
    # pies de Mikel (vistos desde arriba): punteras hacia la rejilla, vaqueros hacia nosotros
    for x in (246, 274):
        z = m_ell(x, 112, 7, 13)
        fill(img, z, 'hueso', 'negro')
        img[z & ~edge(z) & (XX > x + 3) & (BAY < .6)] = C['metal_luz']
        fill(img, m_ell(x, 101, 6, 3) & z, 'metal_luz')
        for k in range(3):
            img[106 + k * 3, x - 3:x + 4] = C['metal']
        pierna = m_poly([(x - 8, 116), (x + 8, 116), (x + 11, H), (x - 11, H)])
        fill(img, pierna, 'metal_osc', 'negro')
        img[pierna & ~edge(pierna) & (XX < x - 3) & (BAY < .5)] = C['metal']
        img[116:H, x] = C['metal_negro']
    chispazo(img, 74, 16, 'FFFHH...')
    franja_sub(img, .45)
    vineteado(img, .4)
    return img


NOCHES = {
    1: [noche1_1, noche1_2, noche1_3],
    2: [noche2_1, noche2_2],
    3: [noche3_1, noche3_2, noche3_3],
    4: [noche4_1, noche4_2],
    5: [noche5_1, noche5_2, noche5_3],
    6: [noche6_1, noche6_2],
    7: [noche7_1, noche7_2],
    8: [noche8_1, noche8_2],
    9: [noche9_1, noche9_2, noche9_3],
}


def hoja_contactos(items, path, cols=6):
    """items: lista de (nombre, img 320x180). Miniaturas a 1/2 (160x90) con su nombre."""
    tw, th = 160, 90
    lab = 12
    rows = (len(items) + cols - 1) // cols
    Wc, Hc = cols * (tw + 8) + 8, rows * (th + lab + 8) + 8 + 16
    sheet = np.zeros((Hc, Wc, 3), np.uint8)
    sheet[:] = C['suelo']
    import historieta as hb
    # dibujar texto en la hoja usando un lienzo auxiliar
    def texto(x, y, s, col):
        aux = np.zeros((H, W, 3), np.uint8)
        hb.draw_text(aux, 0, 0, s, col)
        m = aux.any(-1)[:11, :min(W, Wc - x)]
        reg = sheet[y:y + 11, x:x + m.shape[1]]
        reg[m[:reg.shape[0], :reg.shape[1]]] = C[col]
    texto(8, 4, 'DEAD FREQUENCY - HISTORIETA (INTRO Y NOCHES 1-9)', 'hueso')
    for i, (name, im) in enumerate(items):
        r, c = divmod(i, cols)
        x = 8 + c * (tw + 8); y = 20 + r * (th + lab + 8)
        sheet[y - 1:y + th + 1, x - 1:x + tw + 1] = C['metal_osc']
        sheet[y:y + th, x:x + tw] = im[::2, ::2]
        texto(x, y + th + 2, name.upper(), 'hueso')
    write_png(path, nearest_upscale(sheet, 2))


if __name__ == '__main__':
    items = []
    for name, fn in INTRO:
        im = fn()
        guardar(im, name, name)
        items.append((name, im))
    for n, fns in NOCHES.items():
        for k, fn in enumerate(fns, 1):
            name = 'noche%d_%d' % (n, k)
            im = fn()
            guardar(im, name, name)
            items.append((name, im))
    hoja_contactos(items, os.path.join(ARTE, 'historieta_contactos.png'))
    print('OK', len(items), 'viñetas')
