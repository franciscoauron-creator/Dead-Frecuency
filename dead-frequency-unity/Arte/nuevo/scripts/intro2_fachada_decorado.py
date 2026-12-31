# Lo de fuera: calle mojada, valla, pinos, torre de antena y cartel de derribo. Lo llama intro_fachada.py al montar.
import random; random.seed(9)
for o in list(bpy.data.objects):
    if o.name.split('.')[0] in ('street_walk', 'street_road', 'lamp_post', 'lamp', 'moon', 'entry_sign_glow'): bpy.data.objects.remove(o, do_unlink=True)
NF0 = lambda n, c, r=.6, m=0., **k: material(n, c, r, m, grime=k.pop('grime', .3), ao=False, **k)
asf = NF0('x_asfalto', (.022, .023, .025), .55, bump=.5, bscale=60); nt = asf.node_tree; N, L = nt.nodes, nt.links   # charcos: manchas lisas
nz = N.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = .45; nz.inputs['Detail'].default_value = 4; L.new(N.new('ShaderNodeNewGeometry').outputs['Position'], nz.inputs[0]); rp = N.new('ShaderNodeValToRGB'); rp.color_ramp.elements[0].position = .44; rp.color_ramp.elements[1].position = .56; rp.color_ramp.elements[0].color = (.03, .03, .03, 1); rp.color_ramp.elements[1].color = (.5, .5, .5, 1); L.new(nz.outputs[0], rp.inputs[0]); L.new(rp.outputs[0], N['Principled BSDF'].inputs['Roughness'])
box('x_suelo', (60, 70, .1), (ex + 30.2, vy, -.05), asf); box('x_acera', (2.6, 24, .12), (ex + 1.6, vy, -.03), M['concrete_floor'], bevel=.01)
horm = M['concrete']; box('x_ala_n', (.3, 14, 6), (ex + .05, vy + VD / 2 + 7.1, 3), horm); box('x_ala_s', (.3, 14, 6), (ex + .05, vy - VD / 2 - 7.1, 3), horm); box('x_alero', (1.3, VD + 28, .22), (ex + .5, vy, 6.1), horm, bevel=.02); box('x_sobre', (.3, VD + .4, 1.6), (ex + .1, vy, 5.6), horm)
box('x_marq', (1.9, 3.6, .14), (ex + 1.05, vy, 3.62), M['metal_dark'], bevel=.01); [rod('x_tir', (ex + .15, vy + s * 1.6, 4.9), (ex + 1.9, vy + s * 1.6, 3.7), .012, M['metal_dark']) for s in (-1, 1)]
ven = NF0('x_ventana', (.006, .008, .012), .06, grime=.1)
for s in (-1, 1):
    for i in range(3): box('x_vent', (.05, 1.5, 1.2), (ex + .22, vy + s * (VD / 2 + 2 + i * 3.6), 3.9), ven); [box('x_tabla', (.03, 1.9, .16), (ex + .26, vy + s * (VD / 2 + 2 + i * 3.6), 3.6 + j * .34), M['wood'], rot=(radians(random.uniform(-9, 9)), 0, 0)) for j in range(3)]
    rod('x_bajante', (ex + .28, vy + s * (VD / 2 + .3), 0), (ex + .28, vy + s * (VD / 2 + .3), 6), .05, M['metal_dark'])
[rod('x_pie', (ex + 5.2 + s * .22, vy + 3.3 + s * .85, 0), (ex + 5.2 + s * .22, vy + 3.3 + s * .85, 2.0), .03, M['metal_dark']) for s in (-1, 1)]
# torre de antena, detrás del edificio
acero = NF0('x_torre', (.10, .03, .025), .5, .6); tx, ty, th = ex - 17, vy + 9, 34
for sx in (-1, 1):
    for sy in (-1, 1): rod('x_mont', (tx + sx * 1.1, ty + sy * 1.1, 0), (tx + sx * .16, ty + sy * .16, th), .05, acero, seg=6)
for i in range(18):
    z0, z1 = th * i / 18, th * (i + 1) / 18; w0, w1 = 1.1 - .94 * i / 18, 1.1 - .94 * (i + 1) / 18
    for (x0, y0), (x1, y1) in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))): rod('x_cel', (tx + x0 * w0, ty + y0 * w0, z0), (tx + x1 * w1, ty + y1 * w1, z1), .025, acero, seg=5)
baliza = NF0('x_baliza', (.1, 0, 0), .4, emit=(1, .03, .01), estr=60); [ell('x_bal', (.17, .17, .17), (tx, ty, z), baliza, seg=12) for z in (th, th * .55)]
# valla, cartel de derribo, farola, pinos y monte
val = M['metal_dark']
for s in (-1, 1):
    for i in range(7): y = vy + s * (2.6 + i * 2); rod('x_poste', (ex + 11, y, 0), (ex + 11, y, 2.1), .03, val); [rod('x_hilo', (ex + 11, y, z), (ex + 11, y + s * 2, z), .006, val, seg=5) for z in (.3, .8, 1.3, 1.8, 2.05)]
cart = NF0('x_cartel', (.62, .58, .42), .6, grime=.5); letra = NF0('x_letra', (.28, .02, .015), .6); ct = empty('x_cart', (ex + 5.2, vy + 3.3, 1.45), (0, 0, radians(-14))); box('x_ct', (.03, 2.2, 1.25), (0, 0, 0), cart, parent=ct)
for t, z, h in (('DERRIBO', .34, .34), ('22 DE NOVIEMBRE', .0, .19), ('PROHIBIDO EL PASO', -.33, .16)): text('x_tx', t, (.022, 0, z), h, letra, rot=(radians(90), 0, radians(90)), parent=ct, bold=True)
fx, fy = ex + 7.5, vy - 5.6; rod('x_farola', (fx, fy, 0), (fx, fy, 5.4), .07, val); rod('x_brazo', (fx, fy, 5.35), (fx, fy + 1.5, 5.6), .04, val); foco = NF0('x_foco', (.1, .1, .1), .4, emit=(1, .62, .26), estr=30); box('x_fo', (.2, .5, .06), (fx, fy + 1.55, 5.56), foco, bevel=.02)
fl = light('x_luz', 'SPOT', (fx, fy + 1.55, 5.5), 4200, (1, .6, .27), size=.16, spot=128, blend=.8)
FPS = 24; INI = {'H': 0}; exec(compile(open(AQUI + r'\intro2_comun.py', encoding='utf-8').read(), 'comun', 'exec')); PAP = TEX2 = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\intro2'
_src = open(AQUI + r'\intro2_exterior.py', encoding='utf-8').read(); _i = _src.index('def pinos('); _j = _src.find('\ndef ', _i + 5); exec(compile(_src[_i:_j if _j > 0 else None], 'pinos', 'exec'))
sit = []
for i in range(34): s = random.choice((-1, 1)); sit.append((ex + random.uniform(-14, 9), vy + s * random.uniform(17, 34), 0, random.uniform(.9, 1.5)))
for i in range(16): sit.append((ex - random.uniform(24, 34), vy + random.uniform(-26, 26), 0, random.uniform(1.2, 1.8)))
pinos(sit)
luna = light('x_luna', 'SUN', (0, 0, 20), .32, (.42, .56, 1), rot=(radians(38), radians(24), 0)); luna.data.angle = .1
light('x_marq_l', 'POINT', (ex + 1.0, vy, 3.3), 0, (1, .3, .3), size=.1)
fl2 = light('x_luz2', 'SPOT', (fx + 1.5, fy + 1.0, 5.2), 2600, (1, .62, .3), size=.3, spot=75, blend=1); aim(fl2, Vector((ex, vy + 1.5, 2.6)))
rot = light('x_rotulo', 'AREA', (ex + .9, vy, 3.15), 70, (1, .24, .3), rot=(0, radians(60), 0), size=.3, size_y=3)
# candado de la puerta y luces de dentro
lat = NF0('x_laton', (.55, .38, .14), .3, 1.); lx = ex + .075
box('x_escudo', (.02, .07, .22), (lx, vy + .075, 1.08), M['metal'], bevel=.004); cyl('x_bombin', .017, .03, (lx + .012, vy + .075, 1.05), lat, rot=(0, radians(90), 0), bevel=.002); box('x_ranura', (.004, .0035, .017), (lx + .0275, vy + .075, 1.05), NF0('x_negro', (0, 0, 0), 1))
w = scene.world.node_tree; w.nodes['Background'].inputs[0].default_value = (.0035, .0055, .011, 1); w.nodes['Background'].inputs[1].default_value = 1
