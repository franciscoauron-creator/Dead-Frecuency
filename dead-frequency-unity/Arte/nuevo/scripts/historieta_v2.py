"""Versiones _v2 (más detalle) de las viñetas de prueba. Misma paleta, rejilla y fuente."""
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from historieta import (C, H, W, XX, YY, BAY, m_poly, m_ell, m_rect, edge, fill, dith, gradient, glow, line,
                        draw_text, text_width, cartela, bocadillo, chispazo, OUT)
from dfraster import write_png, nearest_upscale

# dígitos 3x5 para relojes y etiquetas pequeñas
D35 = {'0': "###|#.#|#.#|#.#|###", '1': ".#.|##.|.#.|.#.|###", '2': "###|..#|###|#..|###", '3': "###|..#|.##|..#|###",
       '4': "#.#|#.#|###|..#|..#", '5': "###|#..|###|..#|###", '6': "###|#..|###|#.#|###", '7': "###|..#|.#.|.#.|.#.",
       '8': "###|#.#|###|#.#|###", '9': "###|#.#|###|..#|###", ':': ".|#|.|#|.", 'A': "###|#.#|###|#.#|#.#",
       'M': "#.#|###|###|#.#|#.#", 'F': "###|#..|##.|#..|#..", 'C': "###|#..|#..|#..|###", 'O': "###|#.#|#.#|#.#|###",
       'N': "##.|#.#|#.#|#.#|#.#", 'V': "#.#|#.#|#.#|#.#|.#.", 'I': "###|.#.|.#.|.#.|###", 'E': "###|#..|##.|#..|###",
       'R': "##.|#.#|##.|#.#|#.#", 'D': "##.|#.#|#.#|#.#|##.", 'L': "#..|#..|#..|#..|###", 'S': "###|#..|###|..#|###",
       'T': "###|.#.|.#.|.#.|.#.", 'U': "#.#|#.#|#.#|#.#|###", 'P': "###|#.#|###|#..|#..", 'K': "#.#|##.|#..|##.|#.#",
       ' ': "..|..|..|..|..", '-': "...|...|###|...|..."}


def tiny(img, x, y, s, col):
    for ch in s:
        rows = D35.get(ch, D35[' ']).split('|')
        for j, r in enumerate(rows):
            for i, v in enumerate(r):
                if v == '#' and 0 <= y + j < H and 0 <= x + i < W:
                    img[y + j, x + i] = C[col]
        x += len(rows[0]) + 1


def noise_px(img, m, col, density, seed):
    rng = np.random.default_rng(seed)
    img[m & (rng.random((H, W)) < density)] = C[col]


def v3_v2():
    img = np.zeros((H, W, 3), np.uint8)
    # --- pared con papel pintado de rayas y motivo (años 70-80)
    wall = m_rect(0, 0, W, 132)
    gradient(img, wall, ['ciruela', 'noche', 'suelo'], (YY / 132.0) * .55 + np.abs(XX - 90) / 520.0)
    stripe = wall & (XX % 12 == 0)
    img[stripe & (BAY < .6)] = C['noche']
    motif = wall & (XX % 12 == 6) & (YY % 10 == 4)
    img[motif] = C['morado_sombra']
    img[wall & (XX % 12 == 6) & (YY % 10 == 5)] = C['morado_sombra']
    # zócalo y suelo de tarima
    fill(img, m_rect(0, 132, W, 136), 'contorno')
    floor = m_rect(0, 136, W, H)
    gradient(img, floor, ['madera', 'contorno', 'suelo'], (YY - 136) / 44.0 * .6 + np.abs(XX - 80) / 400.0)
    for k, y in enumerate([140, 146, 153, 161, 170]):
        img[y, :] = C['suelo']
        for x in range((k * 37) % 50, W, 50):
            img[y:min(y + 7, H), x] = C['suelo']
    noise_px(img, floor, 'madera_luz', .02, 3)
    # --- ventana con persiana y luz del alba cayendo en franjas
    fill(img, m_rect(228, 12, 306, 88), 'contorno', 'negro')
    fill(img, m_rect(232, 16, 302, 84), 'negro')
    for y in range(17, 83, 4):
        fill(img, m_rect(233, y, 301, y + 2), 'ciruela')
        img[y, 233:301] = C['metal_osc']
        fill(img, m_rect(233, y + 2, 301, y + 3), 'noche')
    line(img, 267, 16, 267, 84, 'metal_osc')
    fill(img, m_rect(226, 86, 308, 90), 'madera', 'negro')  # alféizar
    fill(img, m_rect(286, 80, 294, 86), 'metal', 'negro')   # bote en el alféizar
    for k in range(6):  # franjas de luz fría proyectadas sobre la pared y la cama
        y0 = 92 + k * 6
        band = m_poly([(236 - k * 2, y0), (300 - k * 2, y0 - 6), (300 - k * 2, y0 - 4), (236 - k * 2, y0 + 2)])
        img[band & (BAY < .5)] = C['ciruela']
    # --- póster (genérico, sin marcas) y calendario
    fill(img, m_rect(132, 18, 176, 76), 'negro', 'contorno')
    fill(img, m_rect(135, 21, 173, 73), 'rojo_osc')
    fill(img, m_ell(154, 40, 12, 12), 'negro')
    fill(img, m_ell(154, 40, 7, 7), 'rojo')
    fill(img, m_ell(154, 40, 2, 2), 'negro')
    for k in range(5):
        img[58 + k * 3, 138:170] = C['negro'] if k % 2 else C['metal_osc']
    tiny(img, 139, 66, 'ROCK', 'hueso')
    fill(img, m_rect(186, 30, 214, 66), 'hueso', 'contorno')
    fill(img, m_rect(187, 31, 213, 39), 'rojo')
    tiny(img, 190, 33, 'NOV', 'hueso')
    tiny(img, 188, 41, '1991', 'negro')
    for r in range(3):
        for cc in range(6):
            img[51 + r * 4, 189 + cc * 4:191 + cc * 4] = C['metal']
    img[55, 205:207] = C['rojo']  # día marcado
    img[26, 199:201] = C['metal_osc']
    # sombra del resplandor rojo en la pared
    glow(img, 78, 100, 96, 'rojo_osc', 0.85, under=wall)
    glow(img, 78, 100, 46, 'rojo', 0.5, under=wall)
    # --- estantería con cintas de casete
    fill(img, m_rect(10, 30, 112, 34), 'madera', 'negro')
    tapes = ['negro', 'metal_osc', 'rojo_osc', 'negro', 'metal', 'morado_sombra', 'negro', 'metal_osc', 'hueso', 'rojo_osc', 'negro', 'metal_osc']
    for k, cl in enumerate(tapes):
        x = 14 + k * 6
        fill(img, m_rect(x, 14, x + 5, 30), cl, 'negro')
        img[18:26, x + 2] = C['hueso'] if cl != 'hueso' else C['negro']
    fill(img, m_poly([(88, 30), (100, 14), (106, 14), (94, 30)]), 'metal_osc', 'negro')  # cinta inclinada
    # walkman con auriculares en la estantería
    fill(img, m_rect(66, 54, 86, 66), 'metal', 'negro')
    fill(img, m_rect(69, 57, 83, 63), 'metal_osc')
    fill(img, m_ell(72, 60, 2, 2), 'metal_negro'); fill(img, m_ell(80, 60, 2, 2), 'metal_negro')
    fill(img, m_rect(10, 66, 112, 70), 'madera', 'negro')
    for k in range(4):
        fill(img, m_rect(16 + k * 9, 48, 24 + k * 9, 66), ['sudadera', 'rojo_osc', 'madera_luz', 'morado'][k], 'negro')
    line(img, 86, 58, 96, 52, 'negro'); fill(img, m_ell(98, 52, 3, 3), 'metal_negro', 'negro')
    # --- silla con la sudadera de Mikel colgada
    fill(img, m_rect(120, 96, 124, 150), 'madera', 'negro')
    fill(img, m_rect(150, 96, 154, 150), 'madera', 'negro')
    fill(img, m_rect(118, 92, 156, 98), 'madera_luz', 'negro')
    hood = m_poly([(122, 92), (152, 92), (156, 126), (148, 132), (140, 120), (126, 130), (118, 120)])
    fill(img, hood, 'sudadera', 'negro')
    img[hood & ~edge(hood) & (BAY < .25)] = C['sudadera_luz']
    line(img, 136, 94, 136, 122, 'cremallera')
    fill(img, m_rect(116, 124, 158, 128), 'madera_luz', 'negro')
    # --- cama con cabecero de madera
    fill(img, m_rect(176, 84, 320, 120), 'madera', 'negro')
    for x in range(184, 320, 16):
        img[88:118, x] = C['contorno']
    img[86, 177:320] = C['madera_luz']
    bed = m_poly([(168, 118), (320, 112), (320, 180), (160, 180)])
    fill(img, bed, 'morado_sombra', 'negro')
    gradient(img, m_poly([(170, 120), (320, 114), (320, 180), (162, 180)]), ['morado', 'morado_sombra', 'ciruela'], (XX - 160) / 190.0)
    for k, x in enumerate(range(186, 320, 22)):  # pliegues
        line(img, x, 122, x - 18 + (k % 2) * 6, 180, 'morado_sombra')
        line(img, x + 1, 122, x - 17 + (k % 2) * 6, 180, 'ciruela')
    # cuadros de la manta
    for y in range(130, 180, 12):
        img[y, 165:320][::2] = C['morado_sombra']
    fill(img, m_ell(282, 110, 30, 8), 'metal_osc', 'negro')
    img[m_ell(282, 110, 28, 6) & (BAY < .2)] = C['metal']
    # --- Mikel incorporado, iluminado por la radio desde la izquierda
    torso = m_poly([(206, 96), (244, 96), (252, 134), (198, 136)])
    fill(img, torso, 'morado', 'negro')
    img[torso & ~edge(torso) & (XX > 230)] = C['morado_sombra']
    img[torso & ~edge(torso) & (XX < 212) & (BAY < .55)] = C['rojo_osc']
    line(img, 214, 98, 236, 98, 'morado_sombra')
    brazo = m_poly([(206, 100), (196, 122), (184, 128), (186, 133), (202, 130), (214, 106)])
    fill(img, brazo, 'piel', 'negro')
    img[brazo & ~edge(brazo) & (XX > 201)] = C['piel_sombra']
    img[brazo & ~edge(brazo) & (XX < 194) & (BAY < .4)] = C['piel_luz']
    fill(img, m_rect(220, 86, 232, 98), 'piel_sombra', 'negro')
    # cabeza grande con más detalle
    cx, cy = 226, 70
    pelo = m_ell(cx, cy - 2, 15, 16) | m_poly([(cx - 15, cy - 4), (cx - 18, cy + 18), (cx - 9, cy + 13)]) \
        | m_poly([(cx + 15, cy - 4), (cx + 18, cy + 18), (cx + 9, cy + 13)])
    fill(img, pelo, 'pelo', 'negro')
    for k in range(-14, 16, 3):  # mechones
        line(img, cx + k, cy - 14 + abs(k) // 3, cx + k * 1.2, cy + 10, 'pelo_med' if k > 0 else 'pelo_brillo')
    img[pelo & (XX > cx + 6) & (BAY < .5)] = C['pelo_sombra']
    img[edge(pelo)] = C['negro']
    cara = m_ell(cx, cy + 6, 10, 12)
    fill(img, cara & (XX < cx + 1), 'piel')
    fill(img, cara & (XX >= cx + 1), 'piel_honda')
    img[cara & (XX < cx - 3) & (BAY < .45)] = C['piel_luz']
    img[cara & (XX >= cx - 1) & (XX < cx + 2) & (BAY < .5)] = C['piel_sombra']
    img[edge(cara) & (YY > cy + 6)] = C['negro']
    flequillo = m_poly([(cx - 11, cy - 4), (cx + 11, cy - 4), (cx + 10, cy + 2), (cx + 6, cy - 1), (cx + 3, cy + 3), (cx, cy - 1),
                        (cx - 3, cy + 3), (cx - 6, cy - 1), (cx - 9, cy + 2)])
    fill(img, flequillo, 'pelo')
    img[flequillo & (XX < cx) & (BAY < .35)] = C['pelo_brillo']
    img[flequillo & (XX > cx + 2)] = C['pelo_sombra']
    # ojos muy abiertos, ojeras
    for ex in (cx - 6, cx + 3):
        img[cy + 5, ex:ex + 4] = C['hueso'] if ex < cx else C['metal_luz']
        img[cy + 5, ex + 1:ex + 3] = C['negro']
        img[cy + 4, ex:ex + 4] = C['contorno']
        img[cy + 7, ex:ex + 4] = C['piel_honda'] if ex < cx else C['negro']
    img[cy + 7:cy + 10, cx] = C['piel_sombra']; img[cy + 10, cx - 1:cx + 1] = C['piel_honda']
    img[cy + 13, cx - 3:cx + 3] = C['piel_honda']; img[cy + 14, cx - 2:cx + 2] = C['negro']  # boca entreabierta
    img[cy + 2, cx - 9] = C['hueso']; img[cy + 3, cx - 9] = C['metal_luz']  # gota de sudor
    # --- mesilla
    fill(img, m_rect(30, 122, 116, 180), 'contorno', 'negro')
    for k in range(2):
        fill(img, m_rect(36, 130 + k * 22, 110, 148 + k * 22), 'madera', 'negro')
        fill(img, m_rect(68, 137 + k * 22, 78, 140 + k * 22), 'metal', 'negro')
    noise_px(img, m_rect(31, 123, 115, 179), 'madera_luz', .03, 5)
    fill(img, m_rect(28, 118, 118, 123), 'madera_luz', 'negro')
    # despertador digital con 6:10
    fill(img, m_poly([(8, 104), (32, 104), (34, 118), (6, 118)]), 'metal_negro', 'negro')
    fill(img, m_rect(10, 107, 30, 115), 'negro')
    tiny(img, 12, 109, '6:10', 'rojo')
    glow(img, 20, 111, 10, 'rojo_osc', .5, under=~m_rect(10, 107, 30, 115) & ~m_poly([(8, 104), (32, 104), (34, 118), (6, 118)]))
    # vaso de agua
    fill(img, m_rect(108, 104, 116, 118), 'metal_osc', 'negro')
    img[108:117, 109] = C['metal_luz']; img[110, 109:115] = C['metal']
    # radio de baquelita detallada
    body = m_poly([(40, 90), (100, 90), (104, 118), (36, 118)])
    fill(img, body, 'ladrillo', 'negro')
    img[body & ~edge(body) & (YY < 93)] = C['madera']
    img[body & ~edge(body) & (XX > 100) ] = C['suelo']
    fill(img, m_poly([(52, 90), (56, 82), (84, 82), (88, 90)]) & ~m_poly([(56, 90), (59, 85), (81, 85), (84, 90)]), 'metal_negro', 'negro')
    grille = m_rect(43, 95, 66, 114)
    fill(img, grille, 'tela', 'negro') if 'tela' in C else fill(img, grille, 'madera_luz', 'negro')
    img[grille & ~edge(grille) & ((XX + YY) % 3 == 0)] = C['contorno']
    dial = m_rect(70, 95, 99, 108)
    fill(img, dial, 'piel_luz', 'negro')
    for x in range(72, 98, 2):
        img[96:98 if x % 4 else 99, x] = C['piel_sombra']
    tiny(img, 72, 101, '55', 'piel_sombra'); tiny(img, 88, 101, '16', 'piel_sombra')
    line(img, 85, 96, 83, 107, 'rojo')
    fill(img, m_rect(70, 110, 99, 114), 'metal_negro', 'negro')
    tiny(img, 72, 110, 'OM', 'metal_luz') if False else None
    fill(img, m_ell(48, 116, 3, 3), 'metal', 'negro'); fill(img, m_ell(94, 116, 3, 3), 'metal', 'negro')
    img[115, 47] = C['metal_luz']; img[115, 93] = C['metal_luz']
    glow(img, 84, 101, 20, 'piel', .45, under=~body)
    # cable de la radio al enchufe
    line(img, 102, 116, 112, 124, 'negro'); line(img, 112, 124, 114, 134, 'negro')
    # partículas de polvo en la luz
    rng = np.random.default_rng(11)
    for _ in range(18):
        x, y = rng.integers(30, 140), rng.integers(40, 120)
        if (img[y, x] != C['negro']).any():
            img[y, x] = C['piel_sombra']
    # --- textos
    chispazo(img, 62, 64, 'KSSSHHH...')
    bocadillo(img, 104, 3, '¿SIGUES AHÍ, MIKEL?', (92, 90), borde='rojo', col='rojo', maxw=110)
    cartela(img, 6, 144, 174, 'A LAS SEIS Y DIEZ, LA RADIO DEL DORMITORIO SE ENCENDIÓ SOLA.')
    return img


if __name__ == '__main__':
    if 'tela' not in C:
        C['tela'] = C['madera_luz']
    im = v3_v2()
    write_png(os.path.join(OUT, 'vineta_03_radio_v2_320x180.png'), im)
    write_png(os.path.join(OUT, 'vineta_03_radio_v2.png'), nearest_upscale(im, 4))
    print('OK')
