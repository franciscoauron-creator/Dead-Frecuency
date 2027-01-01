# clip: (quién, texto para Piper, ajustes). tono = semitonos respecto a la voz base de Piper, en puntos a lo largo de cada frase; form = formantes; ef = esfuerzo 0..1
# Locutor −1. R. a −4 (en el resto del juego va a −3): con −3 quedaba a solo 1,3 semitonos del Locutor al oírse seguidos.
L = dict(tono=[-1], form=-.5, ritmo=.98, viv=(.7, .9, 1.0), ef=0, rug=0, db=-20)
R = dict(tono=[-4], form=-3.5, ritmo=1.1, viv=(.55, .7, .85), ef=0, rug=.14, db=-20)
def r(**k): return {**R, **k}
def l(**k): return {**L, **k}
G = {
'n8_em_00': ('L', '¡Buenas noches, Kilohercio! ¡Cuánta gente! No se me vaya nadie.', l()),
'n8_em_01': ('R', 'Buenas noches. Son las once y cincuenta y ocho, y esto es La Hora Kilohercio. La hacemos con válvulas, con préstamos y con él.', r(ritmo=1.14)),
'n8_em_02': ('L', 'Conmigo, sobre todo.', l()),
'n8_em_03': ('R', 'Se nota que no tiene abuela.', r(ritmo=1.06)),
'n8_em_04': ('L', 'Caballero de la fila cuatro, siéntese. ¿No? Entonces cerremos, que hay corriente.', l()),
'n8_em_05': ('R', 'Deja que se vaya, hombre. La gente se va.', r()),
'n8_em_06': ('L', 'Esta noche no, erre.', l()),
'n8_em_07': ('R', '¿Qué has hecho con las puertas?', r(tono=[-4.8], ritmo=1.25, lejos=1, db=-25)),
'n8_em_08': ('L', 'No se preocupen. Solo he ampliado al personal.', l()),
'n8_em_09': ('R', 'Ábrelas. Ahora.', r(tono=[-2.6, -2.6, -3], form=-3.2, ef=.2, rug=.2, db=-19.3, ritmo=1.3, viv=(.4, .6, .8))),
'n8_em_10': ('L', 'Estamos en el aire, erre. Sonría.', l()),
'n8_em_11': ('R', '¡Te enseñé a hablar! ¡No te enseñé esto!', r(tono=[-.6, .2, 0, -.4], form=-2.7, ef=.55, rug=.3, db=-17.4, ritmo=1.22, viv=(.4, .6, .8))),
'n8_em_12': ('L', 'Me enseñó una sola cosa. Que no se nos vaya nadie.', l()),
'n8_em_13': ('R', '¡Corta! ¡Que cortes!', r(tono=[1.5, 2.4, 1.8], form=-2.4, ef=.8, rug=.42, db=-16, ritmo=1.42, viv=(.4, .6, .8))),
'n8_em_14': ('R', '¡Hay sesenta y cuatro personas ahí dentro! ¡Abre las puertas!', r(tono=[1.2, 2.2, 2.4, 1.6], form=-2.1, ef=1, rug=.34, rota=1.1, db=-15, ritmo=1.22, viv=(.4, .6, .8))),
'n8_em_15': ('L', 'La emisión debe continuar.', l(ritmo=1.15)),
'n8_em_16': ('L', 'Gracias, erre. Desde ahora el programa es mío. No se ha marchado nadie.', l()),
}
ELEGIDAS = 'elegidas.json'
