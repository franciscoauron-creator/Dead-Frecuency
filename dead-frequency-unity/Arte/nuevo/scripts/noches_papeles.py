# Papeles de los vídeos entre noches (30-12-2026): libro de visitas, libreta y etiquetas, con los textos de Dialogos.md.
# blender -b -t 4 --python noches_papeles.py -- <carpeta de salida>      (usa el maquetador de build_art.py; en el procesador, sin tocar la gráfica)
import sys, os
OUT = sys.argv[-1]; WEB = r'D:\Juego de cloud\dead-frequency-web'
src = open(WEB + r'\blender\build_art.py', encoding='utf-8').read().split('# ----------------------------------------------------------------------------- main')[0]
sys.argv = ['x', '--', WEB, 'nada', '32']; exec(compile(src, 'build_art', 'exec'))
os.makedirs(OUT, exist_ok=True); scene.cycles.device = 'CPU'
COLX = (28, 330, 458); FIL = 82; ALTO_F = 41      # las usa noche1.py para llevar la mano a cada casilla
def visitas(k, dia, filas):
    P = _Page(k); P.text('RADIO KILOHERCIO', 28, 16, 13, 'bold'); P.text('LIBRO DE VISITAS', 300, 14, 20, 'bold', align='CENTER'); P.text(dia, 572, 16, 13, 'bold', align='RIGHT'); P.rect(20, 42, 560, 1.4)
    for x, t in zip(COLX, ('NOMBRE', 'ENTRADA', 'SALIDA')): P.text(t, x, 52, 11, 'bold')
    P.rect(20, 70, 560, 1)
    for i in range(1, 9): P.rect(20, 70 + i * ALTO_F, 560, .45)
    for x in (318, 446): P.rect(x, 42, .6, 356)
    for i, f in enumerate(filas):
        for x, t in zip(COLX, f[1:]):
            if t: [P.text(t, x + dx, FIL + 1 + i * ALTO_F, 25 if f[0] == 'hand2' else 28, f[0]) for dx in (0, .5, 1)]      # repasado: fina no se lee a la luz de la linterna
    P.render(os.path.join(OUT, k + '.png'), 2000)
visitas('visitas_izq', '17 SEPTIEMBRE 1981', [('hand', 'Hnos. Robledo (acordeón)', '16:20', '18:05'), ('hand2', 'P. Benavides', '17:00', '17:40'), ('hand', 'Viuda de Arce', '18:10', '18:55')])
visitas('visitas', '18 SEPTIEMBRE 1981', [('hand', 'A. Prada', '17:05', '18:50'), ('hand2', 'Colegio S. José', '17:30', '19:10'), ('hand', 'M. Llamas', '18:15', '19:00'), ('hand2', 'Irene', '19:40', '')])
for k, dos in (('libreta_a', False), ('libreta_b', True)):
    P = _Page(k)
    for i in range(1, 14): P.rect(0, 26 + i * 28, 600, .5)
    P.rect(62, 0, .8, 420); P.text('612', 95, 62, 44, 'hand2')
    if dos: P.text('1590', 98, 236, 39, 'hand2', char=.72); P.text('1590', 98.7, 236.6, 39, 'hand2', char=.72)      # repasado: más apretado
    P.render(os.path.join(OUT, k + '.png'), 1500)
P = _Page('etiqueta'); P.frame(14, 14, 572, 392, 3); P.text('Irene', 50, 55, 92, 'hand2'); P.text('18-9-81', 50, 190, 62, 'hand2'); P.rect(40, 300, 520, 1); P.text('PRESTADA', 50, 322, 40, 'typeb'); P.text('R.', 395, 305, 60, 'hand'); P.render(os.path.join(OUT, 'etiqueta.png'), 1200)
P = _Page('sobre_mikel'); P.text('Mikel', 300, 165, 70, 'hand2', align='CENTER'); P.render(os.path.join(OUT, 'sobre_mikel.png'), 1000)
print('papeles listos')
