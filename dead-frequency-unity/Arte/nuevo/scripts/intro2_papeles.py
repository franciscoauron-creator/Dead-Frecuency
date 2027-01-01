# Papeles de la intro (29-12-2026): portada, contraportada, anuncio recortado y carta, con los textos de Dialogos.md.
# blender -b --python intro_papeles.py -- <carpeta de salida>      (usa el maquetador de build_art.py)
import sys, os
OUT = sys.argv[-1]; WEB = r'D:\Juego de cloud\dead-frequency-web'
src = open(WEB + r'\blender\build_art.py', encoding='utf-8').read().split('# ----------------------------------------------------------------------------- main')[0]
sys.argv = ['x', '--', WEB, 'nada', '32']; exec(compile(src, 'build_art', 'exec'))
os.makedirs(OUT, exist_ok=True)

P = _Page('portada')
P.text('AÑO XLII · NÚMERO 13.204', 15, 5, 7.5); P.text('SAN MARTÍN DEL VALLE (LEÓN)', 585, 5, 7.5, align='RIGHT'); P.rect(15, 14, 570, .5)
P.text('EL DIARIO DEL VALLE', 300, 18, 30, 'book_b', align='CENTER', fit=430)
P.rect(15, 57, 570, 1.4); P.text('Martes, 12 de noviembre de 1991 · 100 pesetas', 300, 62, 10.5, align='CENTER'); P.rect(15, 75, 570, 1.4)
h = P.text('KILOHERCIO SE DERRIBA\nEL DÍA 22', 300, 83, 40, 'bold', align='CENTER', line=.8, fit=560); y = P.bottom(h) + 9; P.rect(15, y, 570, .5); y += 7
P.photo(15, y, 236, 150, os.path.join(OUT, 'foto_fachada.png')); P.frame(15, y, 236, 150, .5)
P.text('La emisora, cerrada desde noviembre de 1983.', 15, y + 153, 9.5, 'italic', w=236)
cuerpo = ('Mañana se cumplen ocho años del accidente que costó la vida a 63 personas durante un directo de «La Hora Kilohercio». El humo del generador llenó el auditorio '
          'con las puertas cerradas. El fundador, conocido como R., sigue en busca y captura. Los vecinos piden el derribo desde hace años. Algunos dicen que de madrugada todavía se oye música.')
P.text(cuerpo, 264, y, 17.5, w=321, align='LEFT', line=1.04)
yb = y + 169; P.rect(15, yb, 570, 1.2)
for i, (t, c) in enumerate((('La feria del ganado se queda sin sitio', 'El Ayuntamiento no encuentra solar para los puestos del domingo. Los tratantes amenazan con marcharse a la comarca vecina. «Llevamos aquí toda la vida», dicen. El alcalde pide paciencia y recuerda que el recinto viejo sigue cerrado por las goteras del tejado.'),
        ('Corte de agua el jueves en la parte alta', 'Será de nueve a una, por obras en el depósito. Se recomienda guardar agua la noche antes. Los trabajos seguirán la semana que viene en la calle de la Fuente y en el camino de la estación, donde se cambiarán las tuberías de plomo.'),
        ('Un incendio quema dos pajares', 'No hubo heridos. Los vecinos hicieron una cadena de cubos hasta que llegaron los bomberos. Se cree que empezó en un cable pelado. Uno de los dueños asegura que esa noche oyó una radio encendida dentro del pajar.'))):
    x_ = 15 + i * 193; h_ = P.text(t, x_, yb + 6, 14.5, 'bold', w=182, line=.92); P.text(c, x_, P.bottom(h_) + 5, 9.6, w=182, line=1.08)
    if i: P.rect(x_ - 6, yb + 6, .4, 140)
P.render(os.path.join(OUT, 'portada.png'), 2400)

P = _Page('dorso')
P.text('40', 15, 5, 9, 'bold'); P.text('EL DIARIO DEL VALLE · Martes, 12 de noviembre de 1991', 300, 5.5, 7.5, align='CENTER'); P.rect(15, 15, 570, .5)
P.rect(15, 19, 280, 26); P.text('PASATIEMPOS', 155, 24, 20, 'bold', align='CENTER', mat=P.white)
P.rect(305, 19, 280, 26); P.text('EL TIEMPO', 445, 24, 20, 'bold', align='CENTER', mat=P.white)
neg = {(0, 3), (0, 8), (1, 5), (2, 1), (2, 9), (3, 6), (4, 3), (5, 0), (5, 7), (6, 4), (7, 9), (7, 2), (8, 5), (9, 1), (9, 8), (4, 10), (10, 3), (10, 6)}
for r_ in range(11):
    for c in range(11):
        (P.rect if (r_, c) in neg else P.frame)(*((30 + c * 22, 58 + r_ * 22, 22, 22) + (() if (r_, c) in neg else (.6,))))
P.text('HORIZONTALES: 1. Onda sonora. Río leonés. 2. Al revés, silencio. Pone fin. 3. Hora del rezo. Eco lejano. 4. Aparato que recibe. 5. Voz de mando. Nota.', 30, 308, 10.5, w=250)
P.text('Nieblas en la comarca hasta mediodía. Lluvia por la noche, débil al principio y más intensa de madrugada. Heladas en los altos.\n\nMínima, 3 grados. Máxima, 11.\n\nPuertos: cadenas en Pajares.', 312, 56, 15, w=265, line=1.05)
P.rect(305, 205, 280, .6); P.text('FARMACIA DE GUARDIA', 312, 213, 13, 'bold'); P.text('Calle del Carmen, 12. Toda la noche.', 312, 230, 12, w=265)
P.rect(305, 252, 280, .6); P.text('HOY EN LA RADIO', 312, 260, 13, 'bold'); P.text('20.00  Informativo comarcal\n21.30  Música para cenar\n23.00  El consultorio\n00.00  Fin de la emisión', 312, 278, 13, line=1.15)
P.render(os.path.join(OUT, 'dorso.png'), 2400)

P = _Page('anuncio')
P.frame(14, 14, 572, 392, 3); P.frame(21, 21, 558, 378, .8)
P.text('VIGILANTE NOCTURNO', 300, 42, 46, 'bold', align='CENTER', fit=500)
P.text('para finca en San Martín del Valle, hasta su derribo. Diez noches, de 00:00 a 06:00.', 300 - 250, 112, 33, w=500, align='CENTER')
P.text('5.000 pesetas por noche, en mano.', 50, 232, 34, 'bold', w=500, align='CENTER', line=.95)
P.text('Escribir al Apartado de Correos 1030.', 50, 322, 31, 'serif', w=500, align='CENTER')
P.render(os.path.join(OUT, 'anuncio.png'), 1500)

for k, t in (('carta', 'Apartado de Correos 1030\nSan Martín del Valle\n\nBuenas tardes:\nMe interesa el puesto de vigilante.\nPuedo empezar cuando quieran.\n\nMikel\nCalle del Molino, 7, bajo\nTeléfono: 987 00 41 27'), ('sobre', 'Apartado de Correos 1030\nSan Martín del Valle\n(León)')):
    P = _Page(k); P.text(t, 45 if k == 'carta' else 190, 35 if k == 'carta' else 190, 29 if k == 'carta' else 32, 'hand2', line=1.05); P.render(os.path.join(OUT, k + '.png'), 1500)
print('papeles listos')
