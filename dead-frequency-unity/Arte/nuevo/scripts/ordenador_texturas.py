# Texturas del ordenador de la sala de control, propias: plástico amarilleado, letras de las teclas, alfombrilla, etiquetas y polvo del cristal.
import sys, os, subprocess, tempfile, random
tmp, out = map(os.path.abspath, sys.argv[1:3]); EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
def saca(n, w, h, svg):
    p = os.path.join(tmp, n + '.html'); q = os.path.join(out, n + '.png'); open(p, 'w', encoding='utf-8').write(f'<!doctype html><meta charset=utf-8><style>html,body{{margin:0}}svg{{display:block}}</style><svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">{svg}</svg>')
    subprocess.run([EDGE, '--headless=new', '--disable-gpu', '--hide-scrollbars', '--user-data-dir=' + os.path.join(tempfile.gettempdir(), 'kilos_edge'), f'--window-size={w},{h}', '--screenshot=' + q, 'file:///' + p.replace('\\', '/')], capture_output=True, timeout=90); print(n, os.path.exists(q))
def ruido(i, f, m, o=3, s=1): return f'<filter id="{i}" x="0" y="0" width="1" height="1"><feTurbulence type="fractalNoise" baseFrequency="{f}" numOctaves="{o}" seed="{s}" stitchTiles="stitch"/><feColorMatrix values="{m}"/></filter>'
r = random.Random(8)
s = ruido('a', .006, '0 0 0 0 .50  0 0 0 0 .36  0 0 0 0 .14  1.9 0 0 0 -.80', 4, 3) + ruido('b', .011, '0 0 0 0 .22  0 0 0 0 .17  0 0 0 0 .09  0 1.3 0 0 -.62', 6, 9) + ruido('c', .8, '0 0 0 0 0  0 0 0 0 0  0 0 0 0 0  0 0 .5 0 -.16', 2, 2)
s += '<rect width="1024" height="1024" fill="#cfc4a0"/><rect width="1024" height="1024" filter="url(#a)" opacity=".75"/><rect width="1024" height="1024" filter="url(#b)" opacity=".6"/><rect width="1024" height="1024" filter="url(#c)" opacity=".35"/>'
for _ in range(46): x, y = r.uniform(0, 1024), r.uniform(0, 1024); s += f'<path d="M{x:.0f},{y:.0f} l{r.uniform(-60,60):.0f},{r.uniform(-14,14):.0f}" stroke="{r.choice(["#8d8058","#efe8cf"])}" stroke-width="{r.uniform(.5,1.5):.1f}" opacity="{r.uniform(.2,.6):.2f}"/>'
saca('pc_plastico', 1024, 1024, s)
filas = [['Esc','F1','F2','F3','F4','F5','F6','F7','F8','F9','F10','F11','F12','Impr','Pausa'], ['º','1','2','3','4','5','6','7','8','9','0',"'",'¡','←','Ins'], ['Tab','Q','W','E','R','T','Y','U','I','O','P','`','+','Intro','Supr'], ['Bloq','A','S','D','F','G','H','J','K','L','Ñ','´','ç','','Fin'], ['Mayús','<','Z','X','C','V','B','N','M',',','.','-','Mayús','↑',''], ['Ctrl','Alt','','','','','','','','','','Alt','Ctrl','←','→']]
s = '<rect width="960" height="384" fill="#d6ccae"/>'
for j, f in enumerate(filas):
    for i, t in enumerate(f):
        g = i in (0, 13, 14) or j == 0 and i not in (5, 6, 7, 8) or j == 5; x, y = i * 64, j * 64; s += f'<rect x="{x}" y="{y}" width="64" height="64" fill="{"#a9a08a" if g else "#d6ccae"}"/>'
        if t: s += f'<text x="{x+13}" y="{y+(33 if len(t)<3 else 30)}" font-family="Arial" font-size="{27 if len(t)<3 else 15}" fill="#2a2620" opacity="{r.uniform(.45,.95):.2f}">{t.replace("<","&lt;")}</text>'
        s += f'<ellipse cx="{x+34}" cy="{y+38}" rx="22" ry="17" fill="#6e6242" opacity="{r.uniform(.03,.2):.2f}"/>'
saca('pc_teclas', 960, 384, s)
s = ruido('b', .03, '0 0 0 0 .05  0 0 0 0 .05  0 0 0 0 .05  0 2 0 0 -1', 5, 4) + '<rect width="512" height="440" fill="#26324f"/><rect x="14" y="14" width="484" height="412" rx="10" fill="none" stroke="#7f8cab" stroke-width="3"/>'
for k in range(4): s += f'<path d="M{256-60-k*34},{214} a{60+k*34},{60+k*34} 0 0 1 {120+k*68},0" fill="none" stroke="#c8633e" stroke-width="9" opacity="{.9-k*.17}"/>'
s += '<path d="M256,214 L236,300 H276Z" fill="#d9d2bd"/><text x="256" y="362" text-anchor="middle" font-family="Arial" font-weight="bold" font-size="44" fill="#d9d2bd" letter-spacing="3">KILOHERCIO</text><text x="256" y="395" text-anchor="middle" font-family="Arial" font-size="20" fill="#9fa8bd">1030 de onda media</text><rect width="512" height="440" filter="url(#b)" opacity=".8"/>'
saca('pc_alfombrilla', 512, 440, s)
s = ruido('b', .04, '0 0 0 0 .45  0 0 0 0 .36  0 0 0 0 .2  0 1.6 0 0 -.9', 4, 6)
for i, (c, t) in enumerate((('#b23a2a', 'MÚSICA'), ('#2f5fa8', 'PROGRAMAS'), ('#3c7a3a', 'NÓMINAS'), ('#b98a22', 'NO BORRAR'))):
    y = i * 128; s += f'<rect y="{y}" width="512" height="128" fill="#efe9d6"/><rect y="{y}" width="512" height="28" fill="{c}"/>' + ''.join(f'<path d="M20,{y+56+k*28} H492" stroke="#9aa0a8" stroke-width="2"/>' for k in range(3)) + f'<text x="30" y="{y+78}" font-family="Segoe Print, Comic Sans MS, cursive" font-size="36" fill="#25335e" transform="rotate(-1.5 30 {y+78})">{t}</text>'
saca('pc_etiquetas', 512, 512, s + '<rect width="512" height="512" filter="url(#b)" opacity=".7"/>')
s = ruido('d', .9, '0 0 0 0 1  0 0 0 0 1  0 0 0 0 1  0 0 1.6 0 -.86', 2, 5) + ruido('e', .008, '0 0 0 0 1  0 0 0 0 1  0 0 0 0 1  1.4 0 0 0 -.6', 4, 8) + '<rect width="1024" height="768" fill="#0b0c0e"/><rect width="1024" height="768" filter="url(#e)" opacity=".10"/><rect width="1024" height="768" filter="url(#d)" opacity=".20"/><path d="M640,560 q60,-90 150,-120 q40,10 -20,70 q-60,70 -130,90Z" fill="#fff" opacity=".035"/>'
saca('pc_cristal', 1024, 768, s)
