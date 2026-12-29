"""Historieta de la historia nueva (29-12-2026): textos en Dialogos.md. Sustituye las viñetas de historieta_intro.py e
historieta_noches.py (que quedan como biblioteca). Cada viñeta devuelve uno o varios fotogramas: el primero se guarda como
<nombre>.png y los demás como <nombre>_b.png, _c.png... El orden y los tiempos van en Resources/Story/Comic/historieta.json.
Uso (Python de Blender, trae numpy):  python historieta_historia.py [carpeta de salida; sin ella, Resources/Story/Comic]
"""
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import historieta_intro as HI
import historieta_noches as HN
from historieta_noches import *  # noqa: F401,F403
from historieta_noches import C, H, W, XX, YY, BAY

_boc, _chis = HI.bocadillo, HI.chispazo


def callada(fn, *a, **k):
    """Dibuja una viñeta antigua sin sus globos (la voz va ahora en la caja de texto)."""
    nada = lambda *x, **y: None
    for m in (HI, HN): m.bocadillo = nada; m.chispazo = nada
    try: return fn(*a, **k)
    finally:
        for m in (HI, HN): m.bocadillo = _boc; m.chispazo = _chis


# ================================================================== la madre
def madre_torso(img, cx, top, bottom=H, ancho=23, s=1.0, sombra=1):
    S = lambda v: int(round(v * s))
    cuello = m_rect(cx - S(5), top - S(8), cx + S(6), top + 3)
    fill(img, cuello, 'piel_sombra', 'negro')
    body = m_poly([(cx - S(8), top), (cx + S(8), top), (cx + S(ancho), top + S(9)), (cx + S(ancho + 4), bottom), (cx - S(ancho + 4), bottom), (cx - S(ancho), top + S(9))])
    fill(img, body, 'morado', 'negro')
    inn = body & ~edge(body)
    img[inn & ((XX - cx) * sombra > S(3)) & (BAY < .6)] = C['morado_sombra']
    img[inn & ((XX + YY) % max(6, S(6)) == 0) & (BAY < .5)] = C['morado_sombra']            # punto de la rebeca
    v = m_poly([(cx - S(7), top - 1), (cx + S(7), top - 1), (cx, top + S(15))])
    fill(img, v, 'metal_luz', 'morado_sombra')
    for y in range(top + S(18), min(bottom, H - 2), max(8, S(8))): fill(img, m_ell(cx, y, max(1, S(1)), max(1, S(1))), 'cremallera')
    return body


def madre_cabeza(img, cx, cy, mira=0, expr='neutro', s=1.0, sombra=1):
    """Cabeza de la madre: pelo gris recogido en un moño bajo, arrugas y ojos cansados."""
    S = lambda v: int(round(v * s)); fx = cx + S(mira * .8)
    fill(img, m_ell(cx - S(11) * (1 if mira >= 0 else -1), cy + S(8), S(7), S(6)), 'metal', 'negro')  # moño
    pelo = m_ell(cx, cy - S(1), S(14), S(15)); fill(img, pelo, 'metal', 'negro'); inn = pelo & ~edge(pelo)
    for k in range(-12, 13, 3): line(img, cx + S(k * .3), cy - S(14), cx + S(k), cy + S(2), 'metal_luz' if k % 2 else 'metal_osc')
    img[inn & ((XX - cx) * sombra > S(4)) & (BAY < .5)] = C['metal_osc']
    cara = m_ell(fx, cy + S(5), S(10), S(12)); fill(img, cara, 'piel', 'negro'); inn = cara & ~edge(cara)
    lado = (XX - fx) * sombra > S(1)
    img[inn & lado] = C['piel_sombra']; img[inn & lado & (np.abs(XX - fx) < S(4)) & (BAY < .5)] = C['piel']
    img[inn & ~lado & (np.abs(XX - fx + S(5) * sombra) < S(3)) & (BAY < .45)] = C['piel_luz']
    raya = m_poly([(fx - S(11), cy - S(3)), (fx, cy - S(9)), (fx + S(11), cy - S(3)), (fx + S(9), cy - S(8)), (fx, cy - S(13)), (fx - S(9), cy - S(8))])
    fill(img, raya, 'metal'); img[raya & (BAY < .35)] = C['metal_luz']
    ey = cy + S(4); ew = S(4); pw = max(1, S(1.6)); off = int(np.sign(mira)) * max(1, S(1)) if mira else 0
    for i, ex in enumerate((fx - S(7), fx + S(3))):
        img[ey - S(3) + (i if expr == 'triste' else 0), ex:ex + ew] = C['metal_osc']
        img[ey - 1, ex:ex + ew] = C['contorno']
        if expr == 'abajo': img[ey, ex + 1:ex + ew] = C['contorno']
        else:
            alto = max(1, S(2.2 if expr == 'miedo' else 1.5)); img[ey:ey + alto, ex:ex + ew] = C['hueso']
            px = ex + (ew - pw) // 2 + off; img[ey:ey + alto, px:px + pw] = C['negro']
        img[ey + S(2.5), ex:ex + ew] = C['piel_honda']; img[ey + S(4), ex + (0 if i == 0 else S(1)):ex + ew - (S(1) if i == 0 else 0)] = C['piel_sombra']
    img[ey + S(1):ey + S(6), fx + (1 if mira >= 0 else -1)] = C['piel_sombra']; img[ey + S(6), fx - S(1):fx + S(2)] = C['piel_honda']
    my = cy + S(12); line(img, fx - S(3), my + (S(1) if expr == 'triste' else 0), fx, my, 'piel_honda'); line(img, fx, my, fx + S(3), my + (S(1) if expr == 'triste' else 0), 'piel_honda')
    line(img, fx - S(5), my - S(3), fx - S(6), my + S(1), 'piel_sombra'); line(img, fx + S(5), my - S(3), fx + S(6), my + S(1), 'piel_honda')


def auricular(img, x, y, s=1.0, vuelta=1):
    S = lambda v: int(round(v * s))
    a = m_poly([(x - S(3) * vuelta, y), (x + S(3) * vuelta, y - S(2)), (x + S(5) * vuelta, y + S(5)), (x + S(1) * vuelta, y + S(9)), (x + S(1) * vuelta, y + S(16)),
                (x + S(5) * vuelta, y + S(21)), (x, y + S(25)), (x - S(5) * vuelta, y + S(18)), (x - S(5) * vuelta, y + S(6))])
    fill(img, a, 'metal_luz', 'negro'); img[a & ~edge(a) & (BAY < .3)] = C['metal']


# ================================================================== decorados
def cocina(img, hora=(21, 5), luz=(160, 20), telefono=True, colgado=True):
    pared = m_rect(0, 0, W, 112)
    gradient(img, pared, ['madera', 'contorno', 'ciruela', 'noche'], np.clip(np.abs(XX - luz[0]) / 210.0 + YY / 420.0, 0, 1))
    azulejos(img, m_rect(0, 76, W, 112), 'ciruela', 'noche'); img[75, :] = C['madera']
    glow(img, luz[0], luz[1], 130, 'piel_honda', .7, under=pared); glow(img, luz[0], luz[1], 70, 'madera_luz', .5, under=pared)
    ventana_noche(img, 16, 14, 66, 58, luna=(54, 24), seed=5); reloj_pared(img, 92, 26, 9, *hora); 
    if telefono: calendario(img, 214, 16, marca=(1, 1))
    if telefono: telefono_pared(img, 276, 36, colgado=colgado)


def mesa(img, y0=112):
    fill(img, m_rect(0, y0, W, y0 + 30), 'madera', 'negro')
    gradient(img, m_rect(0, y0 + 1, W, y0 + 29), ['madera_brillo', 'madera_luz', 'madera', 'contorno'], np.clip(np.sqrt(((XX - 160) / 180.0) ** 2 + ((YY - y0) / 42.0) ** 2), 0, 1))
    for y in (y0 + 8, y0 + 17, y0 + 25): line(img, 0, y, W, y, 'madera')
    fill(img, m_rect(0, y0 + 30, W, y0 + 35), 'contorno', 'negro'); gradient(img, m_rect(0, y0 + 35, W, H), ['contorno', 'suelo', 'negro'], (YY - y0 - 35) / 34.0)


def plato(img, x, y, lleno=True, vapor=None, r=20):
    fill(img, m_ell(x + 1, y + 2, r + 1, r * .34 + 1), 'contorno'); fill(img, m_ell(x, y, r, r * .34), 'hueso', 'negro')
    aro = m_ell(x, y, r * .72, r * .22); fill(img, aro, 'metal_luz')
    if lleno: fill(img, m_ell(x, y, r * .62, r * .19), 'piel_sombra'); img[m_ell(x, y, r * .5, r * .13) & (BAY < .5)] = C['piel']
    else: fill(img, m_ell(x, y, r * .66, r * .2), 'hueso')
    fill(img, m_rect(int(x + r + 4), y - 4, int(x + r + 6), y + 5), 'metal_luz', 'negro')
    if vapor is not None:
        for k in range(16):
            for j in (-5, 4):
                xx = int(x + j + 2.4 * np.sin((k + vapor * 3) * .7 + j)); yy = y - 5 - k
                if (k + vapor) % 4: img[yy, xx] = C['metal_luz'] if k < 8 else C['metal']


def cierre(img, f=.35, cx=160, cy=80, v=.45):
    franja_sub(img, f); vineteado(img, v, cx, cy); return img


# ================================================================== INTRO
def tres_platos():
    out = []
    for f in range(4):
        img = nuevo(); cocina(img); lampara_techo(img, 160, 20, r=0)
        fill(img, m_rect(222, 70, 262, 118), 'madera', 'negro')                       # la silla vacía
        for x in range(228, 262, 8): fill(img, m_rect(x, 76, x + 3, 112), 'contorno')
        mikel_torso(img, 72, 88, H, ancho=22, luz='der'); mikel_cabeza(img, 72, 64, mira=2 if f else 1, luz='der', expr='neutro' if f == 1 else 'cansado')
        madre_torso(img, 160, 82, H, sombra=-1); madre_cabeza(img, 160, 58, mira=0 if f == 0 else 2, expr='abajo', sombra=-1)
        mesa(img); plato(img, 74, 124, True, f % 2); plato(img, 158, 128, True, (f + 1) % 2)
        if f == 1:
            plato(img, 224, 122, False); manga_m = m_poly([(180, 92), (186, 100), (212, 112), (206, 120), (176, 112)]); fill(img, manga_m, 'morado', 'negro'); mano_abierta(img, 200, 112, 1)
        if f >= 2: plato(img, 240, 124, False)
        out.append(cierre(img))
    return out


def periodico_vuelto():
    out = []
    for f in range(3):
        img = nuevo(); m = np.ones((H, W), bool)
        gradient(img, m, ['madera_brillo', 'madera_luz', 'madera', 'contorno', 'suelo'], np.clip(np.sqrt(((XX - 160) / 190.0) ** 2 + ((YY - 70) / 120.0) ** 2), 0, 1))
        for y in range(10, H, 23): line(img, 0, y, W, y + 3, 'madera')
        if f == 0:
            papel(img, [(74, 12), (238, 6), (250, 130), (82, 136)], sombra=(4, 4), gris=.12)
            draw_text(img, 100, 13, 'EL DIARIO DEL VALLE', 'negro'); img[25:27, 84:240] = C['negro']
            draw_text(img, 96, 30, 'KILOHERCIO SE DERRIBA', 'contorno'); draw_text(img, 126, 42, 'EL DIA 22', 'contorno')
            foto = m_rect(90, 60, 164, 112); fill(img, foto, 'metal_osc', 'negro'); fill(img, m_rect(98, 86, 156, 110), 'negro'); fuera = img.copy(); mastil(img, 128, 88, 66, ancho=6, piloto=False); img[~foto] = fuera[~foto]
            garabatos(img, 172, 62, 236, 11, 'metal_osc', seed=4, paso=5); garabatos(img, 92, 120, 160, 2, 'metal', seed=5, paso=5)
        elif f == 1:                                                                       # a medio volver
            papel(img, [(150, 0), (176, 4), (190, 140), (140, 134)], sombra=(10, 6), gris=.4); line(img, 164, 2, 166, 137, 'metal')
        else:
            papel(img, [(70, 8), (236, 12), (246, 134), (78, 130)], sombra=(4, 4), gris=.12); draw_text(img, 90, 16, 'PASATIEMPOS', 'negro')
            draw_text(img, 176, 16, 'EL TIEMPO', 'negro'); garabatos(img, 176, 34, 232, 6, 'metal', seed=8, paso=6)
            fill(img, m_ell(204, 92, 16, 10), 'metal_luz', 'metal_osc'); [line(img, 196 + k * 7, 104, 192 + k * 7, 114, 'metal_osc') for k in range(3)]
            rng = np.random.default_rng(3)
            for r in range(8):
                for c in range(8): fill(img, m_rect(88 + c * 9, 34 + r * 9, 98 + c * 9, 44 + r * 9), 'negro' if rng.random() < .25 else 'hueso', 'negro')
        x = (236, 186, 244)[f]; fill(img, m_poly([(W, 78), (W, 122), (x + 30, 112), (x + 24, 90)]), 'morado', 'negro'); mano_abierta(img, x + 30, 92, -1)
        plato(img, 20, 118, True, f, r=24)
        out.append(cierre(img, .4))
    return out


def carta_anuncio():
    return [callada(HI.intro_1)]


def suena_telefono():
    out = []
    for f in range(4):
        img = nuevo(); cocina(img, hora=(21, 20), luz=(120, 20), telefono=False); lampara_techo(img, 120, 20, r=0)
        tx, ty = 236, 34 + (f == 1)
        if f < 2:
            telefono_pared(img, tx + (1 if f else 0), ty); chispazo(img, 184 + f * 3, 24 + f * 2, 'RRRING!')
            for a, b in ((-5, -2), (-8, 5), (-5, 12)): line(img, tx + 27 - a, ty + b, tx + 33 - a, ty + b - 2, 'hueso')
            madre_torso(img, 172, 92, H, sombra=-1); madre_cabeza(img, 172, 68, mira=3, expr='miedo', sombra=-1)
        else:
            telefono_pared(img, tx, 34, colgado=False); madre_torso(img, 204, 92, H, sombra=-1); madre_cabeza(img, 204, 68, mira=-2 if f == 3 else 1, expr='miedo' if f == 2 else 'triste', sombra=-1)
            auricular(img, 222, 62); cordon_espiral(img, [(222, 88), (238, 104), (246, 70)], 'metal_luz')
            fill(img, m_poly([(224, 104), (214, 112), (214, 90), (224, 86)]), 'morado', 'negro'); mano(img, [(214, 72), (226, 70), (228, 84), (222, 90), (213, 86)], luz='der')
            if f == 3:                                                                       # se lo pasa sin decir nada
                pass
        mikel_torso(img, 62, 90, H, ancho=22, luz='der'); mikel_cabeza(img, 62, 66, mira=3, luz='der', expr='sorpresa' if f < 2 else 'preocupado')
        mesa(img); plato(img, 66, 124, True, f % 2); plato(img, 150, 128, True); plato(img, 250, 124, False)
        out.append(cierre(img))
    return out


def voz_telefono():
    out = []
    for f in range(3):
        img = callada(HI.intro_4); glow(img, 176, 60, 34 + f * 12, 'rojo_osc', .5, under=img.max(-1) < 60); onda(img, 164, 62, 1 + f, s=-1)
        out.append(img)
    return out


def por_el_dinero():
    img = nuevo(); cocina(img, hora=(23, 15), luz=(110, 20), telefono=True); lampara_techo(img, 110, 20, r=0)
    fill(img, m_rect(208, 8, 262, 150), 'negro', 'madera'); gradient(img, m_rect(211, 11, 259, 150), ['noche', 'suelo', 'negro'], YY / 150.0)          # el pasillo a oscuras
    fill(img, m_rect(0, 112, W, 116), 'madera', 'negro'); suelo_tarima(img, 116, cx=110)
    fill(img, m_rect(8, 92, 150, 138), 'madera', 'negro'); img[m_rect(9, 93, 149, 97)] = C['madera_brillo']                                           # encimera con los platos sin recoger
    for k, x in enumerate((30, 76, 122)): plato(img, x, 91, k < 2, None, r=15)
    madre_torso(img, 78, 78, 140, sombra=1); madre_cabeza(img, 78, 54, mira=2, expr='triste')
    mikel_espalda(img, 236, 66, luz='izq', bottom=H, ancho=24)
    fill(img, m_ell(196, 118, 4, 5) & ~m_ell(196, 118, 2, 3), 'metal_luz', 'negro'); line(img, 196, 123, 196, 136, 'metal_luz'); line(img, 196, 133, 200, 133, 'metal_luz')  # la llave en la mano
    mano(img, [(192, 106), (206, 102), (212, 112), (202, 120), (192, 116)]); manga(img, [(214, 90), (220, 100), (210, 114), (202, 104)])
    return [cierre(img, cx=130)]


def madre_escucha():
    out = []
    for f in range(3):
        img = nuevo(); gradient(img, np.ones((H, W), bool), ['madera', 'contorno', 'ciruela', 'negro'], np.clip(np.abs(XX - 120) / 220.0 + YY / 300.0, 0, 1))
        azulejos(img, m_rect(0, 100, W, H), 'ciruela', 'noche'); telefono_pared(img, 262, 30, colgado=True); glow(img, 273, 44, 24 + 14 * f, 'rojo_osc', .55, under=img.max(-1) < 80)
        onda(img, 256, 46, 1 + f, s=-1)
        madre_torso(img, 132, 108, H, s=2.0); madre_cabeza(img, 132, 60, mira=2 if f else 0, expr='triste' if f < 2 else 'miedo', s=2.0)
        out.append(cierre(img, .45, 140))
    return out


# ================================================================== NOCHES
def libro_visitas():
    """El libro de visitas de 1981: la linterna recorre la página y se queda en la salida de Irene, en blanco."""
    out = []; filas = [('A. PRADA', '17:05', '18:30'), ('COLEGIO S. JOSE', '17:30', '19:10'), ('M. LLAMAS', '18:15', '19:00'), ('IRENE', '19:40', ''), ]
    for cx, cy, r, ry in ((100, 50, 70, 50), (180, 64, 70, 46), (130, 92, 80, 34), (165, 104, 150, 22), (262, 104, 40, 16)):
        img = nuevo(); gradient(img, np.ones((H, W), bool), ['madera', 'contorno', 'suelo', 'negro'], np.clip(np.sqrt(((XX - 160) / 200.0) ** 2 + ((YY - 70) / 120.0) ** 2), 0, 1))
        papel(img, [(22, 12), (298, 12), (304, 138), (16, 138)], sombra=(3, 3), gris=.1)
        draw_text(img, 34, 16, 'VISITAS', 'contorno'); draw_text(img, 178, 16, '18 SEPTIEMBRE 1981', 'contorno'); img[29, 30:290] = C['contorno']
        tiny(img, 34, 33, 'NOMBRE', 'metal'); tiny(img, 184, 33, 'ENTRADA', 'metal'); tiny(img, 242, 33, 'SALIDA', 'metal')
        for k, (n, e, s) in enumerate(filas):
            y = 42 + k * 18; img[y + 13, 30:290] = C['metal_luz']; col = 'sudadera' if n != 'IRENE' else 'contorno'
            texto_mano(img, 34, y, n, col, seed=k + 3); texto_mano(img, 184, y, e, col, seed=k + 20); texto_mano(img, 242, y, s, col, seed=k + 40)
        img[127, 30:290] = C['metal_luz']; img[12:138, 176] = C['piel_sombra']; img[12:138, 234] = C['piel_sombra']; antes = img.copy()
        d = np.sqrt(((XX - cx) / r) ** 2 + ((YY - cy) / ry) ** 2); fuera = d > .85 + BAY * .3      # fuera del haz, el papel en penumbra
        for a, b in (('hueso', 'pelo_sombra'), ('metal_luz', 'contorno'), ('metal', 'contorno'), ('piel_sombra', 'contorno'), ('contorno', 'negro'), ('sudadera', 'negro')): img[fuera & (antes == C[a]).all(-1)] = C[b]
        oscurecer(img, d > 1.4, np.clip((d - 1.4) * .5, 0, .5))
        out.append(cierre(img, .3, v=.2))
    return out


def hermana_fregando():
    out = []
    for f in range(4):
        img = nuevo(); gradient(img, np.ones((H, W), bool), ['piel_sombra', 'madera', 'contorno', 'ciruela'], np.clip(np.abs(XX - 170) / 230.0 + YY / 420.0, 0, 1))
        fill(img, m_rect(116, 8, 232, 82), 'madera', 'negro'); v = m_rect(120, 12, 228, 78); gradient(img, v, ['piel_luz', 'piel', 'piel_sombra'], (YY - 12) / 66.0)
        fill(img, m_poly([(120, 66), (150, 56), (190, 64), (228, 52), (228, 78), (120, 78)]) & v, 'pelo_med'); img[12:78, 174] = C['madera']; img[42, 120:228] = C['madera']
        for a, b in ((120, 1), (228, -1)): fill(img, m_poly([(a, 12), (a + 24 * b, 12), (a + 8 * b, 60), (a, 74)]), 'hueso', 'metal'); img[m_poly([(a, 12), (a + 24 * b, 12), (a + 8 * b, 60), (a, 74)]) & (XX % 6 < 2)] = C['metal_luz']
        azulejos(img, m_rect(0, 88, W, 116), 'ciruela', 'madera'); mv = (0, 1, 0, -1)[f]
        # Irene, de espaldas, con el pelo castaño y largo; se balancea al tararear
        cx = 174 + mv; body = m_poly([(cx - 11, 66), (cx + 11, 66), (cx + 25, 78), (cx + 24, 116), (cx - 24, 116), (cx - 25, 78)]); fill(img, body, 'cremallera', 'negro')
        img[body & ~edge(body) & (XX < cx - 6) & (BAY < .5)] = C['madera_luz']; fill(img, m_ell(cx, 108, 6, 4), 'hueso', 'metal')
        pelo = m_ell(cx, 46, 15, 16) | m_poly([(cx - 15, 46), (cx + 15, 46), (cx + 18, 92), (cx + 8, 97), (cx, 92), (cx - 9, 97), (cx - 18, 91)]); fill(img, pelo, 'pelo_med', 'negro')
        for k in range(-14, 15, 3): line(img, cx + k, 36 + abs(k) // 2, cx + k * 1.15, 90, 'pelo_sombra' if k % 2 else 'pelo')
        img[edge(pelo) & (YY < 60)] = C['pelo_brillo']
        for d in (-1, 1): fill(img, m_poly([(cx + d * 22, 80), (cx + d * 32, 100), (cx + d * 18, 114), (cx + d * 14, 106), (cx + d * 20, 98)]), 'cremallera', 'negro')
        fill(img, m_rect(0, 114, W, 142), 'metal', 'negro'); img[115, :] = C['metal_luz']; fill(img, m_rect(104, 116, 246, 136), 'metal_osc', 'negro')
        for x in (30, 52, 74): fill(img, m_ell(x, 104, 5, 12), 'hueso', 'negro')
        for k in range(12): fill(img, m_ell(120 + k * 10, 117 + (k + f) % 3, 4, 3), 'hueso', 'metal_luz')
        for k, (x, y) in enumerate(((214, 40), (236, 26), (262, 38), (286, 20))):              # la canción
            if k <= f: yy = y - 2 * ((f + k) % 2); fill(img, m_ell(x, yy + 9, 3, 2.4), 'hueso'); line(img, x + 2, yy + 8, x + 2, yy, 'hueso'); line(img, x + 2, yy, x + 6, yy + 3, 'hueso')
        mikel_cabeza(img, 50, 146, mira=3, luz='der', expr='arriba', s=.9)                         # Mikel de niño, mirándola desde la mesa
        out.append(cierre(img, .4, 170))
    return out


def kila(img, x, yb, h, ojos=True):
    """Kila de frente: osa clara, careta blanca rota, lazo rojo y aro. h = alto en píxeles."""
    k = h / 100.0; e = lambda a, b, rx, ry: m_ell(x + a * k, yb - b * k, max(1, rx * k), max(1, ry * k)); borde = 'negro'
    for a in (-14, 14): fill(img, e(a, 9, 12, 11), 'cremallera', borde)
    fill(img, e(0, 38, 28, 29), 'cremallera', borde); img[e(0, 32, 18, 20) & (BAY < .6)] = C['piel_luz']
    for a in (-29, 29): fill(img, e(a, 42, 9, 17), 'cremallera', borde)
    for a in (-21, 21): fill(img, e(a, 91, 9, 9), 'cremallera', borde); fill(img, e(a, 90, 5, 5), 'madera_luz')
    cab = e(0, 76, 25, 21); fill(img, cab, 'cremallera', borde); cara = e(-1, 75, 19, 17); fill(img, cara, 'hueso', 'metal')
    img[cara & (XX > x + 6 * k) & (BAY < .4)] = C['metal_luz']; img[e(4, 63, 14, 5)] = C['metal_osc']; fill(img, e(-1, 72, 3.4, 2.4), 'negro')
    for a in (-8, 7): fill(img, e(a, 79, 4.5, 4.5), 'negro'); line(img, x + a * k, yb - 74 * k, x + a * k, yb - 67 * k, 'metal')
    if h > 60: line(img, x - 1, yb - 91 * k, x + 4 * k, yb - 82 * k, 'metal'); line(img, x + 4 * k, yb - 82 * k, x + 2 * k, yb - 78 * k, 'metal')
    if ojos:
        for a in (-8, 7): img[int(yb - 80 * k), int(x + a * k)] = C['hueso']
    for d in (-1, 1): fill(img, m_poly([(x, yb - 56 * k), (x + d * 14 * k, yb - 62 * k), (x + d * 14.2 * k, yb - 50 * k)]), 'rojo', borde if h > 40 else None)
    r = m_rect(int(x - 20 * k), int(yb - 44 * k), int(x + 20 * k), int(yb - 22 * k)); fill(img, r, 'madera_luz', borde); fill(img, e(9, 33, 7, 7), 'hueso', 'madera')
    if h > 30: fill(img, e(0, 100, 12, 3) & ~e(0, 100, 9, 1.4), 'cremallera')
    # la luz del pasillo no llega: media figura en sombra
    m = m_rect(int(x - 42 * k), int(yb - 106 * k), int(x + 42 * k), yb + 2); oscurecer(img, m & (img.max(-1) > 40) & (XX > x + 8 * k), .3); oscurecer(img, m & (YY > yb - 26 * k), .45)


def escondite():
    """Al parpadear, Kila está más cerca."""
    out = []
    def fondo():
        img = nuevo(); fill(img, np.ones((H, W), bool), 'metal_negro')
        fuga = (160, 62)
        for pts, c in (([(0, 0), (120, 40), (120, 92), (0, 160)], 'ciruela'), ([(W, 0), (200, 40), (200, 92), (W, 160)], 'ladrillo'), ([(0, 160), (120, 92), (200, 92), (W, 160), (W, H), (0, H)], 'suelo'), ([(0, 0), (W, 0), (200, 40), (120, 40)], 'negro')): fill(img, m_poly(pts), c, 'negro')
        d = np.sqrt(((XX - 160) / 170.0) ** 2 + ((YY - 66) / 90.0) ** 2); oscurecer(img, img.max(-1) < 90, np.clip(d * .9, 0, .85))
        fill(img, m_rect(120, 40, 200, 92), 'negro', 'metal_osc')
        for a, b in ((30, 128), (74, 112)): fill(img, m_poly([(a, 14 + a * .28), (a + 26, 22 + a * .28), (a + 26, b - 12), (a, b + 6)]), 'metal_negro', 'negro'); fill(img, m_poly([(W - a, 14 + a * .28), (W - a - 26, 22 + a * .28), (W - a - 26, b - 12), (W - a, b + 6)]), 'metal_negro', 'negro')
        fill(img, m_rect(146, 8, 176, 12), 'hueso', 'metal'); glow(img, 160, 14, 60, 'madera', .5, under=img.max(-1) < 60)
        return img
    for yb, h in ((92, 30), (112, 60), (150, 118), (232, 214)):
        img = fondo(); kila(img, 160, yb, h); out.append(cierre(img, .3, v=.3))
    ojo = nuevo(); fill(ojo, np.ones((H, W), bool), 'negro'); img = ojo
    return out + [ojo]


def tubo_escondido():
    img = nuevo(); cocina(img, hora=(8, 40), luz=(230, 20)); glow(img, 40, 40, 70, 'piel_sombra', .4, under=img.max(-1) < 90)
    v = m_rect(16, 14, 66, 58); gradient(img, v, ['piel_luz', 'piel', 'piel_sombra'], (YY - 14) / 50.0); img[14:58, 41] = C['madera']; img[36, 16:66] = C['madera']
    madre_torso(img, 92, 88, H); madre_cabeza(img, 92, 64, mira=2, expr='neutro')
    mesa(img, 118); fill(img, m_rect(108, 104, 122, 120), 'hueso', 'negro'); img[m_rect(110, 106, 120, 108)] = C['contorno']
    mikel_torso(img, 212, 86, H, ancho=25, luz='izq'); mikel_cabeza(img, 212, 62, mira=-2, luz='izq', expr='cansado')
    t = m_poly([(252, 58), (264, 62), (246, 152), (234, 148)]); fill(img, t, 'madera_luz', 'negro'); img[t & ~edge(t) & (XX + YY / 5 > 278) & (BAY < .6)] = C['madera']; fill(img, m_ell(258, 60, 7, 4), 'madera_brillo', 'negro'); fill(img, m_ell(258, 60, 4, 2), 'negro')
    manga(img, [(232, 96), (242, 104), (250, 126), (240, 132), (228, 116)]); mano(img, [(236, 122), (252, 118), (256, 130), (244, 136), (236, 132)], dedos=[(240, 126, 252, 124)])
    return [cierre(img)]


def llave():
    out = []
    for f in range(3):
        img = nuevo(); gradient(img, np.ones((H, W), bool), ['metal_luz', 'metal', 'metal_osc', 'metal_negro', 'negro'], np.clip(np.sqrt(((XX - 230) / 260.0) ** 2 + ((YY - 20) / 170.0) ** 2), 0, 1))
        for x in (24, 96, 168, 240, 312): fill(img, m_rect(x, 0, x + 4, H), 'metal_osc', 'negro')                                      # la cabina de teléfono
        telefono_pared(img, 262, 24, colgado=False); auricular(img, 214, 92, 1.3); cordon_espiral(img, [(270, 58), (250, 110), (218, 124)], 'metal_luz')
        p = m_poly([(66, 86), (90, 70), (150, 66), (176, 78), (178, 106), (150, 126), (92, 128), (68, 114)]); fill(img, p, 'piel', 'negro'); inn = p & ~edge(p)
        img[inn & (YY > 104) & (BAY < .6)] = C['piel_sombra']; img[inn & (YY < 82) & (BAY < .5)] = C['piel_luz']
        for k, (x, y) in enumerate(((150, 66), (162, 76), (166, 90), (158, 104))): d = m_poly([(x, y), (x + 40 - k * 3, y - 6 + k * 5), (x + 42 - k * 3, y + 5 + k * 5), (x + 2, y + 13)]); fill(img, d, 'piel', 'negro'); img[d & ~edge(d) & (YY > y + 5 + k * 3) & (BAY < .6)] = C['piel_sombra']
        d = m_poly([(92, 74), (108, 46), (120, 48), (118, 74)]); fill(img, d, 'piel', 'negro'); manga(img, [(0, 88), (72, 80), (76, 122), (0, 150)])
        line(img, 96, 112, 140, 104, 'piel_honda'); line(img, 94, 98, 130, 84, 'piel_honda')
        aro = m_ell(112, 94, 13, 11); fill(img, aro, 'metal_luz', 'negro'); fill(img, m_ell(112, 94, 6, 5), 'piel_sombra', 'negro'); fill(img, m_rect(124, 91, 168, 98), 'metal_luz', 'negro')
        for x in (150, 158, 164): fill(img, m_rect(x, 97, x + 4, 106), 'metal_luz', 'negro')
        img[92, 126:166] = C['hueso']; tiny(img, 104, 86, '1030', 'negro')
        if f: x, y = ((0, 0), (128, 90), (160, 90))[f]; [img.__setitem__((slice(y - k, y + k + 1), x), C['hueso']) or img.__setitem__((y, slice(x - k, x + k + 1)), C['hueso']) for k in (3 + f,)]
        out.append(cierre(img, .4, 130, 90, .35))
    return out


def fachada():
    a = callada(HI.intro_5); b = a.copy(); z = (YY < 24) & (XX > 210) & (XX < 268)
    b[z & ((a == C['rojo']).all(-1) | (a == C['rojo_osc']).all(-1))] = C['negro']                                                   # el piloto del mástil se apaga
    c = a.copy(); v = m_rect(135, 89, 144, 103); fill(c, v, 'cremallera', 'negro'); glow(c, 139, 96, 20, 'madera_luz', .5, under=c.max(-1) < 60)     # y una ventana se enciende
    return [a, b, c]


def puerta_cerrada():
    base = callada(HN.noche5_1); out = [base]
    for k, t in enumerate(('POM', 'POM!', 'POM! POM!')):
        im = base.copy(); p = m_rect(88, 8, 238, 128); d = 1 + (k == 2); r = np.roll(base, (0, -d), (0, 1)); im[p] = r[p]
        chispazo(im, (54, 278, 60)[k], (54, 62, 84)[k], t)
        if k == 2: [line(im, 166, 80, 166 + a, 80 + b, 'hueso') for a, b in ((-14, -18), (16, -14), (12, 16), (-18, 10))]
        out.append(im)
    return out


def caja_compra():
    return [callada(HN.noche5_3)]


def domingo():
    img = nuevo(); cocina(img, hora=(3, 0), luz=(120, 24)); v = m_rect(16, 14, 66, 58); gradient(img, v, ['hueso', 'metal_luz', 'metal'], (YY - 14) / 50.0); img[14:58, 41] = C['madera']; img[36, 16:66] = C['madera']
    for x in (30, 222): fill(img, m_rect(x, 70, x + 40, 118), 'madera', 'negro'); [fill(img, m_rect(x + 6 + k * 8, 76, x + 9 + k * 8, 112), 'contorno') for k in range(4)]
    madre_torso(img, 146, 86, H); madre_cabeza(img, 146, 62, mira=3, expr='triste'); mesa(img)
    plato(img, 54, 124, True); plato(img, 146, 128, False); plato(img, 238, 124, False)
    return [cierre(img)]


def su_propia_voz():
    """El teléfono le devuelve sus palabras: cada pulso trae un trozo."""
    out = []; trozos = ('MAMÁ', 'ESTOY BIEN', 'NO', 'NO ME BUSQUÉIS')
    for f in range(4):
        img = callada(HI.intro_4); onda(img, 164, 62, 1 + f % 3, s=-1)
        for k in range(f + 1):
            y = 10 + k * 30; w = text_width(trozos[k]) + 12; fill(img, m_rect(10 + (k % 2) * 10, y, 10 + (k % 2) * 10 + w, y + 16), 'negro', 'rojo' if k == f else 'rojo_osc'); draw_text(img, 16 + (k % 2) * 10, y + 2, trozos[k], 'rojo')
            for x in range(26 + (k % 2) * 10 + w, 158, 3): h = int(abs(np.sin(x * .5 + k * 2)) * 6 * (1 - (x - 60) / 140)); img[y + 8 - h:y + 9 + h, x] = C['rojo' if k == f else 'rojo_osc']
        out.append(img)
    return out


def ultima_llamada():
    out = []
    for f in range(2):
        img = nuevo(); gradient(img, np.ones((H, W), bool), ['ciruela', 'noche', 'negro'], np.clip(np.sqrt(((XX - 120) / 220.0) ** 2 + ((YY - 60) / 150.0) ** 2), 0, 1))
        fill(img, m_rect(28, 100, 292, 140), 'madera', 'negro'); img[m_rect(29, 101, 291, 104)] = C['madera_luz']
        fill(img, m_rect(48, 22, 118, 100), 'madera_luz', 'negro'); fill(img, m_rect(54, 28, 112, 94), 'metal_luz', 'negro')                      # la foto de Irene
        cx, cy = 83, 56; pelo = m_ell(cx, cy, 15, 17) | m_rect(cx - 15, cy, cx + 15, cy + 28); fill(img, pelo, 'metal_osc', 'negro'); fill(img, m_poly([(cx - 24, 94), (cx - 14, 80), (cx + 14, 80), (cx + 24, 94)]), 'metal', 'negro')
        fill(img, m_ell(cx, cy + 5, 9, 12), 'hueso', 'metal_osc'); img[cy + 3, cx - 5:cx - 2] = C['negro']; img[cy + 3, cx + 2:cx + 5] = C['negro']; line(img, cx - 3, cy + 11, cx, cy + 12, 'negro'); line(img, cx, cy + 12, cx + 3, cy + 11, 'negro')
        fill(img, m_rect(cx - 10, cy - 10, cx + 10, cy - 4), 'metal_osc'); fill(img, m_ell(cx, 88, 3, 3), 'hueso', 'negro')                             # la cajita colgada del cuello
        tb = m_poly([(168, 80), (240, 80), (252, 104), (156, 104)]); fill(img, tb, 'metal_osc', 'negro'); fill(img, m_ell(204, 91, 12, 8), 'metal', 'negro'); fill(img, m_ell(204, 91, 4, 3), 'metal_osc')
        fill(img, m_poly([(160, 116), (166, 110), (226, 112), (232, 120), (226, 124), (166, 122)]), 'metal_luz', 'negro'); cordon_espiral(img, [(164, 104), (146, 116), (162, 120)], 'metal_luz')
        if f: onda(img, 238, 118, 3, s=1, col='rojo'); glow(img, 228, 118, 30, 'rojo_osc', .5, under=img.max(-1) < 50)
        tiny(img, 250, 24, '18-9-81', 'metal_luz'); out.append(cierre(img, .4, 130))
    return out


def libreta_1590():
    out = []
    for f in range(5):
        img = nuevo(); gradient(img, np.ones((H, W), bool), ['metal', 'metal_osc', 'metal_negro', 'negro'], np.clip(np.sqrt(((XX - 130) / 190.0) ** 2 + ((YY - 76) / 110.0) ** 2), 0, 1))
        libreta(img, 70, 16, 150, 118, lineas=()); texto_mano(img, 100, 34, '612', 'sudadera', seed=40)
        for r in range(1 if f else 0):
            for k in range(1): texto_mano(img, 100, 66, '1590'[:f], 'contorno', seed=60, jit=0)
        if f == 4:
            for r in range(3): texto_mano(img, 98 + r * 3, 82 + r * 13, '1590 1590 1590'[:14 - r * 4], 'contorno', seed=70 + r)
        dx = (0, -4, 2, 8, 26)[f]; dy = (0, 8, 8, 8, 40)[f] if f else 0
        manga(img, [(320, 84), (320, 134), (290, 128), (262 + dx // 2, 104)]); mano(img, [(x + dx // 2, y + 14 + dy // 4) for x, y in ((258, 88), (240, 84), (226, 76), (230, 70), (246, 74), (270, 80), (276, 104))], luz='der')
        line(img, 230 + dx // 2, 86 + dy // 4, 126 + dx * 2, 72 + dy, 'madera_luz'); line(img, 230 + dx // 2, 87 + dy // 4, 126 + dx * 2, 73 + dy, 'madera')
        out.append(cierre(img, .4, v=.4))
    return out


def creo():
    img = nuevo(); gradient(img, np.ones((H, W), bool), ['ciruela', 'noche', 'negro'], np.clip(np.abs(XX - 150) / 220.0 + YY / 300.0, 0, 1)); estanteria(img, 230, 0, W, 140, 4, seed=9); oscurecer(img, XX > 228, .6)
    mikel_torso(img, 140, 104, H, ancho=27, luz='izq', s=2.0); mikel_cabeza(img, 140, 58, mira=2, luz='izq', expr='abajo', dura=True, sudor=True, s=2.0)
    libreta(img, 206, 96, 62, 50, lineas=()); texto_mano(img, 220, 104, '612', 'sudadera', seed=40); texto_mano(img, 220, 120, '1590', 'contorno', seed=60)
    mano(img, [(196, 116), (214, 112), (218, 128), (206, 140), (194, 134)]); manga(img, [(170, 130), (196, 124), (204, 146), (190, H), (150, H)])
    return [cierre(img, .4)]


def dial_1610():
    out = []
    for f, fr in enumerate(('1590', '1590', '1610', '1610')):
        img = nuevo(); oficina_fondo(img, hora='05:4' + str(6 + f), persianas=(.2, .5)); fill(img, m_rect(214, 66, 266, 140), 'metal_negro', 'negro')
        mikel_torso(img, 238, 96, H, ancho=24, luz='izq'); mikel_cabeza(img, 238, 72, mira=-3, luz='izq', expr='cerrados' if f == 1 else 'sorpresa' if f == 3 else 'cansado', luz_col='rojo_osc'); oficina_mesa(img)
        glow(img, 90, 90, 60 + 12 * f, 'rojo_osc', .5, under=img.max(-1) < 60); radio_oficina(img, 44, 68, freq=fr, encendida=True)
        if f > 1: onda(img, 40, 88, f, s=-1)
        for k in range(4): line(img, 160 + k * 5, 116, 160 + k * 5, 126, 'hueso')                                                       # cuatro rayas: los días que lleva dentro
        out.append(cierre(img, .4))
    return out


def su_nombre():
    img = nuevo(); gradient(img, np.ones((H, W), bool), ['madera', 'contorno', 'suelo', 'negro'], np.clip(np.sqrt(((XX - 120) / 220.0) ** 2 + ((YY - 60) / 140.0) ** 2), 0, 1))
    for x, y in ((250, 44), (292, 108)): bobina(img, x, y, 30)
    oscurecer(img, XX > 200, .45); mikel_torso(img, 104, 104, H, ancho=27, luz='izq', s=2.0); mikel_cabeza(img, 104, 58, mira=1, luz='izq', expr='abajo', dura=True, s=2.0)
    papel(img, [(158, 92), (262, 86), (266, 128), (162, 134)], sombra=(3, 3), gris=.1); draw_text(img, 178, 95, 'IRENE', 'contorno'); draw_text(img, 178, 107, '18-9-81', 'sudadera'); tiny(img, 178, 121, 'PRESTADA', 'metal'); draw_text(img, 246, 113, 'R', 'contorno')
    mano(img, [(150, 106), (168, 102), (172, 118), (164, 130), (148, 126)], dedos=[(154, 110, 169, 108), (154, 117, 170, 116)]); manga(img, [(130, 122), (152, 112), (158, 136), (146, H), (110, H)])
    return [cierre(img, .4)]


def odiarle():
    w = HN.walkie; HN.walkie = lambda *a, **k: w(*a, **{**k, 'freq': '1590'})      # es el R. de verdad: siempre en 1590
    try: return [callada(HN.noche3_2)]
    finally: HN.walkie = w


def fuelle():
    out = []; base = callada(HN.noche9_3)
    for f in range(4):
        im = base.copy(); r = (26, 40, 56, 40)[f]; inner = m_rect(104, 38, 216, 102); barra = ((XX - 104) % 6 < 2)
        im[inner & ~barra] = C['negro']; glow(im, 160, 72, r, 'rojo_osc', .9, under=inner & ~barra); glow(im, 160, 74, r * .35, 'rojo', .7, under=inner & ~barra)
        for k in range(5): y = 50 + k * (6 + (f % 4 == 2) * 3 + (f % 2)); line(im, 130, y, 190, y, 'negro')                          # los pliegues, que se abren y se cierran
        im[inner & barra] = base[inner & barra]; out.append(im)
    return out


def telefono_femur():
    """Cenan tres platos. Suena el teléfono, lo coge ella y mira a Mikel, sentado delante."""
    out = []
    for f in range(4):
        img = nuevo(); cocina(img, hora=(21, 20), luz=(150, 20), telefono=False); lampara_techo(img, 150, 20, r=0)
        telefono_pared(img, 236 + (f == 1), 34, colgado=f < 2)
        if f < 2: chispazo(img, 184, 24, 'RRRING!'); madre_torso(img, 188, 92, H, sombra=-1); madre_cabeza(img, 188, 68, mira=2 if f else -1, expr='neutro' if f == 0 else 'miedo', sombra=-1)
        else:
            glow(img, 214, 74, 40 + (f - 2) * 24, 'rojo_osc', .5, under=img.max(-1) < 90)
            madre_torso(img, 204, 92, H, sombra=-1); madre_cabeza(img, 204, 68, mira=1 if f == 2 else -3, expr='triste' if f == 2 else 'miedo', sombra=-1); auricular(img, 222, 62); cordon_espiral(img, [(222, 88), (238, 104), (246, 70)], 'metal_luz')
            fill(img, m_poly([(224, 104), (214, 112), (214, 90), (224, 86)]), 'morado', 'negro'); mano(img, [(214, 72), (226, 70), (228, 84), (222, 90), (213, 86)], luz='der'); onda(img, 230, 74, f, s=1)
        mikel_torso(img, 62, 90, H, ancho=22, luz='der'); mikel_cabeza(img, 62, 66, mira=3, luz='der', expr=('abajo', 'neutro', 'preocupado', 'miedo')[f])
        mesa(img); plato(img, 66, 124, True, f % 2); plato(img, 150, 128, True); plato(img, 250, 124, False); out.append(cierre(img))
    return out


VINETAS = [('intro_1', tres_platos), ('intro_2', periodico_vuelto), ('intro_3', carta_anuncio), ('intro_4', suena_telefono), ('intro_5', voz_telefono), ('intro_6', por_el_dinero), ('intro_7', madre_escucha),
           ('noche1_1', libro_visitas), ('noche2_1', hermana_fregando), ('noche2_2', escondite), ('noche2_3', tubo_escondido), ('noche4_1', llave), ('noche4_2', fachada),
           ('noche5_1', puerta_cerrada), ('noche5_2', caja_compra), ('noche5_3', domingo), ('noche6_1', su_propia_voz), ('noche6_2', ultima_llamada), ('noche7_1', libreta_1590), ('noche7_2', creo),
           ('noche8_1', dial_1610), ('noche8_2', su_nombre), ('noche9_1', odiarle), ('noche9_2', fuelle), ('noche10_1', telefono_femur)]

if __name__ == '__main__':
    salida = sys.argv[1] if len(sys.argv) > 1 else HI.COMIC; os.makedirs(salida, exist_ok=True); items = []
    for nombre, fn in VINETAS:
        for k, im in enumerate(fn()):
            im[(im == 0).all(-1)] = C['negro']; n = nombre + ('' if k == 0 else '_' + 'abcdefgh'[k]); write_png(os.path.join(salida, n + '.png'), nearest_upscale(im, 4)); items.append((n, im))
    hoja_contactos(items, os.path.join(salida if len(sys.argv) > 1 else HI.ARTE, 'historieta_contactos.png'), cols=8); print('OK', len(items))
