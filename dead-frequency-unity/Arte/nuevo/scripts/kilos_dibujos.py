# Dibujos del sistema KILOS (noche 8): fondo de la loma con la antena, iconos y logotipo. Todo propio, en SVG, pasado a PNG con Edge sin ventana.
# Uso: python kilos_dibujos.py <carpeta de los .html> <carpeta de los .png>
import sys, os, subprocess, tempfile
html, out = map(os.path.abspath, sys.argv[1:3]); EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
def saca(n, w, h, svg, claro=True, k=2):
    p = os.path.join(html, n + '.html'); q = os.path.join(out, n + '.png')
    open(p, 'w', encoding='utf-8').write(f'<!doctype html><meta charset=utf-8><style>html,body{{margin:0;background:transparent}}svg{{display:block}}</style><svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">{svg}</svg>')
    subprocess.run([EDGE, '--headless=new', '--disable-gpu', '--hide-scrollbars', f'--force-device-scale-factor={k}', '--default-background-color=00000000', '--user-data-dir=' + os.path.join(tempfile.gettempdir(), 'kilos_edge'), f'--window-size={max(w,520)},{max(h,400)}' if w >= 500 else f'--window-size={w},{h}', '--screenshot=' + q, 'file:///' + p.replace('\\', '/')], capture_output=True, timeout=60)
    print(n, os.path.exists(q))

# ---- fondo: tres versiones de la misma loma
def torre(x, y, h, c, luz, dobla=0):
    s = f'<g transform="translate({x},{y}) rotate({dobla})" stroke="{c}" fill="none" stroke-width="2.2">'
    b, a = 17, 3.2; n = 13
    s += f'<path d="M{-b},0 L{-a},{-h} M{b},0 L{a},{-h}"/>'
    for i in range(n):
        t0, t1 = i / n, (i + 1) / n; w0, w1 = b + (a - b) * t0, b + (a - b) * t1
        s += f'<path stroke-width="1.3" d="M{-w0},{-h*t0} L{w1},{-h*t1} M{w0},{-h*t0} L{-w1},{-h*t1} M{-w1},{-h*t1} L{w1},{-h*t1}"/>'
    s += f'<path stroke-width="3" d="M0,{-h} V{-h-46}"/><path stroke-width="1.6" d="M-13,{-h-14} H13 M-9,{-h-27} H9"/>'
    for d, k in ((-1, .96), (1, .96), (-1, .6), (1, .6)): s += f'<path stroke-width="0.8" opacity=".7" d="M0,{-h*k} L{d*(150 if k > .8 else 96)},{10 if d<0 else 16}"/>'
    if luz: s += f'<circle cx="0" cy="{-h-49}" r="15" fill="#ff3a22" opacity=".25" stroke="none"/><circle cx="0" cy="{-h-49}" r="4.6" fill="#ff5a3c" stroke="none"/>'
    return s + '</g>'
def fondo(cielo, sol, lomas, hierba, casa, ventana, luz, dobla, estrellas, figura):
    g = ''.join(f'<stop offset="{o}" stop-color="{c}"/>' for o, c in cielo)
    s = f'<defs><linearGradient id="c" x1="0" y1="0" x2="0" y2="1">{g}</linearGradient><radialGradient id="s"><stop offset="0" stop-color="{sol}" stop-opacity=".95"/><stop offset=".18" stop-color="{sol}" stop-opacity=".5"/><stop offset="1" stop-color="{sol}" stop-opacity="0"/></radialGradient>'
    s += f'<linearGradient id="h" x1="0" y1="0" x2=".25" y2="1"><stop offset="0" stop-color="{hierba[0]}"/><stop offset=".5" stop-color="{hierba[1]}"/><stop offset="1" stop-color="{hierba[2]}"/></linearGradient><filter id="b"><feGaussianBlur stdDeviation="9"/></filter><filter id="r" x="0" y="0" width="1" height="1"><feTurbulence type="fractalNoise" baseFrequency=".012 .22" numOctaves="4" seed="7"/><feColorMatrix values="0 0 0 0 0  0 0 0 0 0  0 0 0 0 0  .9 .5 0 0 -.62"/><feComposite in2="SourceGraphic" operator="in"/></filter></defs>'
    s += '<rect width="1024" height="768" fill="url(#c)"/>'
    import random; r = random.Random(4)
    if estrellas:
        for _ in range(130): s += f'<circle cx="{r.uniform(0,1024):.0f}" cy="{r.uniform(0,380):.0f}" r="{r.uniform(.4,1.3):.1f}" fill="#fff" opacity="{r.uniform(.2,.8):.2f}"/>'
    s += f'<circle cx="250" cy="452" r="330" fill="url(#s)"/>'
    for i in range(9):
        x, y, w = r.uniform(-60, 900), 90 + i * 34 + r.uniform(-10, 10), r.uniform(160, 420)
        s += f'<g filter="url(#b)" opacity="{.5 if not estrellas else .22}"><ellipse cx="{x+w/2:.0f}" cy="{y:.0f}" rx="{w/2:.0f}" ry="{r.uniform(5,13):.0f}" fill="{lomas[3]}"/><ellipse cx="{x+w*.42:.0f}" cy="{y-7:.0f}" rx="{w/3.4:.0f}" ry="8" fill="{lomas[3]}"/></g>'
    s += f'<path fill="{lomas[0]}" d="M0,470 C120,430 210,455 330,440 S560,405 700,436 S920,420 1024,448 V768 H0Z"/><path fill="{lomas[1]}" d="M0,520 C150,476 300,512 470,486 S800,470 1024,505 V768 H0Z"/>'
    loma = 'M0,640 C170,600 330,560 520,500 C640,462 730,462 830,498 C910,527 970,560 1024,574 V768 H0Z'
    s += torre(716, 474, 262, casa, luz, dobla)
    s += f'<g fill="{casa}"><path d="M604,484 V452 L636,436 L668,452 V478Z"/><rect x="650" y="430" width="7" height="18"/></g><rect x="616" y="457" width="12" height="11" fill="{ventana}"/><rect x="640" y="456" width="12" height="11" fill="{ventana}"/>'
    s += f'<path d="{loma}" fill="url(#h)"/><path d="{loma}" fill="#000" filter="url(#r)" opacity=".5"/>'
    s += f'<path fill="none" stroke="{casa}" opacity=".45" stroke-width="5" d="M636,482 C600,540 480,560 420,640 S300,740 270,768"/>'
    for i in range(6):
        x, y = 60 + i * 150, 634 - i * 25 + (0 if i < 5 else 12); s += f'<path stroke="{casa}" stroke-width="3" opacity=".8" d="M{x},{y} V{y-34}"/>'
        if i: s += f'<path stroke="{casa}" stroke-width="1" fill="none" opacity=".7" d="M{x-150},{y-6} Q{x-75},{y+10} {x},{y-31}"/>'
    if figura: s += f'<g fill="#050409"><path d="M764,486 l3,-26 q0,-4 4,-4 h6 q4,0 4,4 l3,28 z"/><rect x="766" y="440" width="16" height="14" rx="2"/></g><rect x="769" y="444" width="10" height="6" fill="{ventana}" opacity=".8"/>'
    return s
A = dict(cielo=[(0,'#2c4a86'),(.32,'#7d6ea6'),(.52,'#e08a72'),(.64,'#ffc77e'),(1,'#ffe2a8')], sol='#fff0bd', lomas=['#8d6f8f','#6a5576','','#ffd9b8'], hierba=['#8f9a4a','#59702f','#2c421f'], casa='#33283c', ventana='#ffd884', luz=True, dobla=0, estrellas=False, figura=False)
B = dict(cielo=[(0,'#141d44'),(.35,'#43366c'),(.55,'#9b4b52'),(.66,'#d98350'),(1,'#d99a62')], sol='#ffb36b', lomas=['#4d3b5c','#372b48','','#a86a6c'], hierba=['#5c6433','#374620','#182313'], casa='#1c1526', ventana='#ffc45e', luz=True, dobla=0, estrellas=False, figura=False)
C = dict(cielo=[(0,'#04060f'),(.4,'#10122b'),(.6,'#2a1b35'),(.7,'#45242f'),(1,'#45242f')], sol='#8a3630', lomas=['#171326','#100d1c','','#3b2838'], hierba=['#20281a','#131a10','#080b07'], casa='#07060c', ventana='#ff5a3c', luz=False, dobla=4, estrellas=True, figura=True)
if '--iconos' not in sys.argv:
  for i, f in enumerate((A, B, C)): saca(f'fondo_{i}', 1024, 768, fondo(**f), k=1.5)

# ---- iconos de 64
D = '<defs><linearGradient id="am" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#ffe9a6"/><stop offset="1" stop-color="#e9a93a"/></linearGradient><linearGradient id="am2" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#ffd772"/><stop offset="1" stop-color="#cf8a1e"/></linearGradient><linearGradient id="az" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#9cc8ff"/><stop offset="1" stop-color="#2a62c4"/></linearGradient><linearGradient id="pa" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#ffffff"/><stop offset="1" stop-color="#d3dced"/></linearGradient><linearGradient id="be" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#f4eedb"/><stop offset="1" stop-color="#b9ae90"/></linearGradient><linearGradient id="ro" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#ff9a80"/><stop offset="1" stop-color="#c22a18"/></linearGradient><linearGradient id="ve" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#a6e57a"/><stop offset="1" stop-color="#3a8f2a"/></linearGradient><filter id="so" x="-.2" y="-.2" width="1.5" height="1.5"><feDropShadow dx="1.2" dy="2" stdDeviation="1.4" flood-opacity=".4"/></filter></defs>'
hoja = '<path d="M14,5 H40 L52,17 V59 H14Z" fill="url(#pa)" stroke="#5f7196" stroke-width="1.5"/><path d="M40,5 V17 H52Z" fill="#b8c8e4" stroke="#5f7196" stroke-width="1.5"/>'
def onda(c, w=3.4): return f'<path d="M9,33 Q14,12 20,33 T31,33 T42,33 T55,33" fill="none" stroke="{c}" stroke-width="{w}" stroke-linecap="round"/>'
logo = f'<rect x="5" y="5" width="54" height="54" rx="15" fill="url(#ro)" stroke="#7d1a10" stroke-width="1.5"/><path d="M8,24 Q8,8 24,8 H40 Q56,8 56,24 Q32,32 8,24Z" fill="#fff" opacity=".28"/><path d="M20,15 V49 M44,15 L22,33 L45,49" fill="none" stroke="#fff3dc" stroke-width="6.5" stroke-linecap="round" stroke-linejoin="round"/><circle cx="20" cy="13" r="3.2" fill="#ffe08a"/>'
I = {
 'carpeta': '<path d="M5,15 q0,-4 4,-4 H24 l6,6 H54 q4,0 4,4 V50 q0,4 -4,4 H9 q-4,0 -4,-4Z" fill="url(#am2)" stroke="#8f5f12" stroke-width="1.5"/><path d="M5,25 H58 V50 q0,4 -4,4 H9 q-4,0 -4,-4Z" fill="url(#am)" stroke="#8f5f12" stroke-width="1.5"/><path d="M9,28.500 H55" stroke="#fff" stroke-width="2" opacity=".7"/>',
 'texto': hoja + ''.join(f'<path d="M20,{24+i*6} H{46 if i%3 else 40}" stroke="#5b79b5" stroke-width="2"/>' for i in range(5)),
 'sonido': hoja + '<path d="M26,46 V24 L44,20 V41" fill="none" stroke="#c23a1e" stroke-width="3.5"/><ellipse cx="22" cy="46.500" rx="5.500" ry="4" fill="#c23a1e"/><ellipse cx="40" cy="42" rx="5.500" ry="4" fill="#c23a1e"/>',
 'plano': '<path d="M8,11 H52 q5,0 5,5 V53 H8Z" fill="#2f63b8" stroke="#173a77" stroke-width="1.5"/><path d="M8,11 q-5,2 -4,7 t4,6Z" fill="#7fa6e2" stroke="#173a77" stroke-width="1.5"/><path d="M15,20 H31 V34 H15Z M31,24 H49 V46 H25 V34 M38,24 V33 M38,38 V46" fill="none" stroke="#e8f1ff" stroke-width="2.200"/>',
 'luz': '<circle cx="32" cy="32" r="26" fill="url(#az)" stroke="#173a77" stroke-width="1.5"/><path d="M36,8 L18,36 H30 L26,56 L47,26 H34Z" fill="#ffe27a" stroke="#9a6a10" stroke-width="1.5" stroke-linejoin="round"/>',
 'panel': '<rect x="6" y="10" width="52" height="44" rx="4" fill="url(#be)" stroke="#6d6347" stroke-width="1.5"/><g stroke="#6d6347" stroke-width="3"><path d="M18,18 V46 M32,18 V46 M46,18 V46"/></g><rect x="12" y="34" width="12" height="7" rx="2" fill="#d8482e"/><rect x="26" y="22" width="12" height="7" rx="2" fill="#3f7fdc"/><rect x="40" y="29" width="12" height="7" rx="2" fill="#4fae38"/>',
 'equipo': '<path d="M20,46 H44 L48,56 H16Z" fill="url(#be)" stroke="#6d6347" stroke-width="1.5"/><rect x="7" y="6" width="50" height="40" rx="5" fill="url(#be)" stroke="#6d6347" stroke-width="1.5"/><rect x="13" y="12" width="38" height="27" rx="3" fill="url(#az)" stroke="#39445e" stroke-width="1.5"/><path d="M15,30 Q20,17 26,30 T37,30 T49,28" fill="none" stroke="#fff" stroke-width="2.400"/><circle cx="50" cy="42.500" r="1.600" fill="#4fae38"/>',
 'papelera': '<path d="M14,18 H50 L45,58 H19Z" fill="#c9d6e6" opacity=".9" stroke="#50617d" stroke-width="1.600"/><path d="M22,22 L24,54 M32,22 V54 M42,22 L40,54" stroke="#7f92b0" stroke-width="2.200"/><ellipse cx="32" cy="18" rx="19" ry="5.500" fill="#93a6c2" stroke="#50617d" stroke-width="1.600"/><ellipse cx="32" cy="18" rx="14" ry="3.200" fill="#4a5870"/>',
 'papelera_llena': '<path d="M20,17 L17,6 L30,10 L36,3 L42,11 L49,9 L45,18Z" fill="#fff" stroke="#7f8ba3" stroke-width="1.500"/><path d="M14,18 H50 L45,58 H19Z" fill="#c9d6e6" opacity=".95" stroke="#50617d" stroke-width="1.600"/><path d="M22,22 L24,54 M32,22 V54 M42,22 L40,54" stroke="#7f92b0" stroke-width="2.200"/><path d="M13,18 q19,9 38,0" fill="none" stroke="#50617d" stroke-width="3"/>',
 'impresora': '<path d="M17,26 V6 H47 V26" fill="url(#pa)" stroke="#5f7196" stroke-width="1.500"/><rect x="5" y="25" width="54" height="22" rx="4" fill="url(#be)" stroke="#6d6347" stroke-width="1.500"/><path d="M14,40 H50 L54,58 H10Z" fill="url(#pa)" stroke="#5f7196" stroke-width="1.500"/><path d="M19,46 H45 M18,51 H46" stroke="#5b79b5" stroke-width="1.800"/><circle cx="51" cy="32" r="2.200" fill="#4fae38"/>',
 'aviso': '<path d="M32,6 L60,55 H4Z" fill="url(#am)" stroke="#8f5f12" stroke-width="2" stroke-linejoin="round"/><path d="M32,22 V40" stroke="#3a2708" stroke-width="5.500" stroke-linecap="round"/><circle cx="32" cy="48" r="3.200" fill="#3a2708"/>',
 'info': '<circle cx="32" cy="32" r="26" fill="url(#az)" stroke="#173a77" stroke-width="1.500"/><circle cx="32" cy="19" r="3.800" fill="#fff"/><path d="M32,29 V47" stroke="#fff" stroke-width="6.500" stroke-linecap="round"/>',
 'error': '<circle cx="32" cy="32" r="26" fill="url(#ro)" stroke="#7d1a10" stroke-width="1.500"/><path d="M22,22 L42,42 M42,22 L22,42" stroke="#fff" stroke-width="6.500" stroke-linecap="round"/>',
 'bateria': '<rect x="6" y="20" width="46" height="26" rx="4" fill="#e6ecf6" stroke="#33415e" stroke-width="3"/><rect x="53" y="27" width="6" height="12" rx="2" fill="#33415e"/><rect x="11" y="25" width="25" height="16" fill="url(#ve)"/>',
 'enchufe': '<path d="M22,6 V20 M42,6 V20" stroke="#33415e" stroke-width="5" stroke-linecap="round"/><path d="M14,20 H50 V30 q0,14 -14,14 H28 q-14,0 -14,-14Z" fill="#e6ecf6" stroke="#33415e" stroke-width="3"/><path d="M32,44 V58" stroke="#33415e" stroke-width="5"/>',
 'atras': '<circle cx="32" cy="32" r="27" fill="url(#ve)" stroke="#22601a" stroke-width="2"/><path d="M8,28 Q12,8 32,8 T56,28 Q32,36 8,28Z" fill="#fff" opacity=".3"/><path d="M34,17 L19,32 L34,47 M20,32 H47" fill="none" stroke="#fff" stroke-width="6.500" stroke-linecap="round" stroke-linejoin="round"/>',
 'subir': '<path d="M5,17 q0,-4 4,-4 H24 l6,6 H54 q4,0 4,4 V50 q0,4 -4,4 H9 q-4,0 -4,-4Z" fill="url(#am)" stroke="#8f5f12" stroke-width="1.500"/><path d="M32,49 V29 M22,37 L32,27 L42,37" fill="none" stroke="#2c7d20" stroke-width="6" stroke-linecap="round" stroke-linejoin="round"/>',
 'apagar': '<rect x="6" y="6" width="52" height="52" rx="11" fill="url(#ro)" stroke="#7d1a10" stroke-width="2"/><path d="M22,22 a15,15 0 1 0 20,0" fill="none" stroke="#fff" stroke-width="5.500" stroke-linecap="round"/><path d="M32,15 V31" stroke="#fff" stroke-width="5.500" stroke-linecap="round"/>',
 'flecha': '<path d="M4,2 L4,47 L15,37 L23,56 L31,52.500 L23,34 L38,33Z" fill="#fff" stroke="#000" stroke-width="3" stroke-linejoin="round"/>',
 'reloj_arena': '<path d="M12,6 H52 V12 H12Z M12,52 H52 V58 H12Z" fill="#c98a2a" stroke="#4a2f08" stroke-width="2"/><path d="M17,12 H47 Q47,25 35,32 Q47,39 47,52 H17 Q17,39 29,32 Q17,25 17,12Z" fill="#eaf4ff" stroke="#4a2f08" stroke-width="2"/><path d="M22,20 H42 Q39,27 32,30 Q25,27 22,20Z M20,51 Q24,42 32,41 Q40,42 44,51Z" fill="#e6b34a"/>',
 'logo': logo,
}
# Todos en una lámina de 8 × 4 casillas (Edge no hace capturas tan pequeñas como un icono). El orden es el de Kilos.Ico.
cada = 72; t = D
for k, (n, s) in enumerate(I.items()):
    t += f'<g transform="translate({(k % 8) * cada + 4},{(k // 8) * cada + 4})">' + ('<g filter="url(#so)">' + s + '</g>' if n not in ('flecha', 'reloj_arena') else s) + '</g>'
print(' '.join(I)); saca('iconos', 576, 432, t, k=2)
