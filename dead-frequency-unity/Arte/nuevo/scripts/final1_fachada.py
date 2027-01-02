# Final malo · plano 1 (H): desde dentro, la puerta roja de la emisora se abre desde fuera. Amanece, faros de máquinas entre la niebla y el obrero a contraluz.
# blender -b --python final1_fachada.py -- grabar <fachada.blend> <salida> <fotogramas> [porcentaje]
GUI = r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts' + '\\'
def lee(f): return open(GUI + f, encoding='utf-8').read()
x = lee('intro2_fachada.py'); k = "planos = open(AQUI + r'\\intro2_fachada_planos.py', encoding='utf-8').read()"; assert x.count(k) == 1; x = x.replace(k, 'planos = PLANO_1')
p = lee('intro2_fachada_planos.py'); l = next(q for q in p.splitlines() if q.startswith('FPS = 24; PLANOS')); p = p.replace(l, "FPS = 24; PLANOS = [('H', 0, 10)]; INI = {'H': 0}; FIN = {'H': 10}")
i = p.index('for h, s in ((H1, 1), (H2, -1)):\n    for t, g in'); PLANO_1 = p[:i] + r'''
import time; GUI = AQUI + '\\'; NF = 240
def corre(f): exec(compile(open(GUI + f, encoding='utf-8').read(), f, 'exec'), globals())
bpy.data.objects.remove(bpy.data.objects['x_tapa'], do_unlink=True)
_e = open(GUI + 'intro2_estudio.py', encoding='utf-8').read(); _i, _g, _v = _e.index('def mundo('), _e.index('def graba('), _e.index('def velo(')
exec(compile(_e[_i:_v], 'estudio', 'exec'))
# ---- luz: amanece detrás de la niebla; dentro, casi a oscuras
mundo((.62, .40, .30), (.16, .20, .30), .55, .30)
for o in bpy.data.objects:
    if o.type == 'LIGHT': o.data.energy *= .05 if o.name.startswith(('x_luna', 'x_luz')) else 0
nb = bpy.data.materials.new('k_niebla'); nb.use_nodes = True; nn = nb.node_tree.nodes; nn.clear(); vo = nn.new('ShaderNodeVolumeScatter'); vo.inputs['Density'].default_value = .035; vo.inputs['Anisotropy'].default_value = .55; vo.inputs['Color'].default_value = (.92, .90, .90, 1); nb.node_tree.links.new(vo.outputs[0], nn.new('ShaderNodeOutputMaterial').inputs['Volume']); box('k_nb', (30, 50, 12), (ex + 15.4, vy, 5.9), nb)
osc = material('k_maq', (.05, .035, .012), .7, grime=.5, ao=False)
FAROS = []
for q, (mx, my, g) in enumerate(((ex + 13.5, vy - 2.9, 7), (ex + 17, vy + 2.3, -5))):      # dos máquinas: solo bultos con los faros encendidos
    m = empty('k_maquina', (mx, my, 0), (0, 0, radians(g))); box('k_cadena', (3, .5, .8), (0, -1, .4), osc, parent=m, bevel=.1); box('k_cadena', (3, .5, .8), (0, 1, .4), osc, parent=m, bevel=.1); box('k_cuerpo', (2.6, 1.7, 1.1), (.3, 0, 1.3), osc, parent=m, bevel=.08); box('k_cabina', (1.3, 1.3, 1.3), (.5, 0, 2.4), osc, parent=m, bevel=.06); box('k_pala', (.25, 2.9, 1.0), (-2.1, 0, .62), osc, rot=(0, radians(-10), 0), parent=m, bevel=.04)
    for s in (-1, 1):
        cyl('k_faro', .10, .03, (-.72, s * .46, 3.02), material('k_luz', (1, 1, 1), .3, grime=0, ao=False, emit=(1, .80, .52), estr=45), rot=(0, radians(90), 0), parent=m)
        l = light('k_haz', 'SPOT', (-.78, s * .46, 3.02), 1500, (1, .78, .50), size=.09, spot=34, blend=.7); l.parent = m; aim(l, Vector((ex - 2.0, vy + s * .5, .9))) if False else None; l.rotation_euler = (0, radians(81), 0); FAROS.append(l)
    for f in range(1, NF + 8, 2): m.location.z = .004 * mt.sin(f * 2.3 + q); m.keyframe_insert('location', frame=f)
# ---- la puerta: primero un empujón, después sigue sola
def giro(t): return curva([(0, (0, 0, 0)), (2.5, (0, 0, 0)), (2.75, (2.5, 0, 0)), (3.0, (2.5, 0, 0)), (3.9, (36, 0, 0)), (4.9, (72, 0, 0)), (6.0, (80, 0, 0)), (10, (80, 0, 0))], t).x
for n in range(1, NF + 9):
    for h, s in ((H1, 1), (H2, -1)): h.rotation_euler = (0, 0, radians(-s * giro((n - 1) / FPS - (.05 if s < 0 else 0)))); h.keyframe_insert('rotation_euler', frame=n)
# ---- el obrero: el cuerpo de Mikel, siempre a contraluz, con casco
c_ = open(GUI + 'intro2_correos.py', encoding='utf-8').read(); corre('intro2_madre.py'); exec(compile(c_[c_.index('def RFS'):c_.index('P_PA, P_SU')], 'mk', 'exec')); P_SU, P_PU = SUELTA_(), PUNO()
PLANA = postura((6, 10, 6), pulgar=False, otros='igual') if False else P_SU
MI_.manos['R'] = hacer_mano('ob_der', {'suelta': P_SU, 'puno': P_PU}, corte=-.014, mat=MK, escala=ESC); MI_.manos['L'] = hacer_mano('ob_izq', {'suelta': P_SU, 'puno': P_PU}, izquierda=True, corte=-.014, mat=MK, escala=ESC); [MI_.puno(o) for o in MI_.manos.values()]
R_LARGO = .93
def toca(s, t): a_ = radians(giro(t)); return V(XF - .02 - R_LARGO * mt.sin(a_) + .20 * mt.cos(a_), vy + s * (1.195 - R_LARGO * mt.cos(a_) - .10 * mt.sin(a_)), 1.22)
def cuerpo(t): return curva([(0, (ex + 1.9, vy, 0)), (1.2, (ex + 1.9, vy, 0)), (2.4, (ex + .50, vy, 0)), (3.0, (ex + .48, vy, 0)), (4.1, (ex + .02, vy, 0)), (4.7, (ex - .12, vy, 0)), (10, (ex - .12, vy, 0))], t)
casco = empty('k_casco', (0, 0, 0)); cm = material('k_cascom', (.62, .36, .03), .35, grime=.3, ao=False); casco.rotation_mode = 'QUATERNION'
cz = MI_.J['hd']; top = max(v.z for o in MI_.partes for v in (o.matrix_world @ w.co for w in o.data.vertices)) if MI_.partes else 1.75; print('CABEZA', tuple(cz), 'alto', round(top, 3))
CC = V(0, cz.y - .005, top - .095); ell('k_cas', (.118, .142, .125), tuple(CC), cm, parent=casco); cyl('k_ala', .140, .012, tuple(CC + V(0, -.018, -.005)), cm, parent=casco, bevel=.004); box('k_nervio', (.03, .26, .02), tuple(CC + V(0, 0, .122)), cm, parent=casco, bevel=.008)
SIL = material('k_silueta', (.010, .011, .013), .95, grime=0, ao=False); CSIL = material('k_silcasco', (.055, .036, .006), .55, grime=0, ao=False)
for o in bpy.data.objects:      # va a contraluz: ni la cara ni la ropa de Mikel se reconocen
    if o.type == 'MESH' and (o in MI_.partes or o in MI_.manos.values() or o.parent in MI_.manos.values()):
        for q in o.material_slots: q.material = SIL
    if o.parent is casco: o.data.materials.clear(); o.data.materials.append(CSIL)
MI_.corta()
for n in range(1, NF + 9):
    t = (n - 1) / FPS; em = sm((t - 2.0) / .55); su = sm((t - 3.75) / .55); dd = sm((t - 6.15) / .40) * (1 - sm((t - 7.9) / .8))
    def mk(s_):
        k = 'R' if s_ > 0 else 'L'; R = RFS((-.35, 0, 1), (-.90, s_ * .2, -.3)); cen = V(*MI_.manos[k]['centros']['suelta'])
        def en_hoja(s): return toca(s_, min(t, 3.85)) - R @ cen, R
        def fuera(s): a = 1 + .05 * mt.sin(t * 7); Rf = RFS((.35, .9, .25), (-.9, .3, .1)); return s.M @ V(0, 0, 0) + V(-.12, .60 * a, 1.42), Rf
        def f(s):
            l = [(0, lambda q: q.colg), (1, en_hoja)]; a = mezcla([(0., lambda q: q.colg), (1., en_hoja)], em, s) if su <= 0 else mezcla([(0., en_hoja), (1., lambda q: q.colg)], su, s)
            return mezcla([(0., lambda q: a), (1., fuera)], dd, s) if s_ > 0 and dd > 0 else a
        return f
    habla = sm((t - 4.5) / .2) * (1 - sm((t - 7.1) / .3)); cab = (4 + 3 * habla * mt.sin(t * 9), 10 * sm((t - 4.3) / .5) + 10 * dd + 1.5 * habla * mt.sin(t * 6.3), 0)
    MI_.cuadro(n, t, tuple(cuerpo(t)), -90, 7 * em * (1 - su) + 3 * habla, 2, cab, {'R': 4 * em * (1 - su) + 6 * dd, 'L': 4 * em * (1 - su)}, {'R': mk(1), 'L': mk(-1)}); ab = em * (1 - su); [cierra(o, n, puno=.45 * (1 - ab) * (1 - dd)) for o in MI_.manos.values()]
    W = MI_.M @ MI_.D['Head']; clave(casco, 'location', n, W.to_translation()); clave(casco, 'rotation_quaternion', n, W.to_quaternion())
print('INFO cortos', [q for q in MI_.largos if q[2] > .01][:12], len(MI_.largos))
camara('H', [(0, (ex - 3.5, vy - .30, 1.50)), (10, (ex - 3.05, vy - .22, 1.50))], [(0, (ex, vy, 1.42)), (10, (ex, vy, 1.44))], 30, [(0, (ex, vy, 1.4)), (10, (ex, vy, 1.4))], f=3.2, vaiven=.003); il = light('k_dentro', 'AREA', (ex - 3.4, vy + 1.4, 2.7), 38, (.62, .68, 1), size=1.6); aim(il, Vector((ex, vy, 1.2)))
graba(.9)
'''
exec(compile(x, 'fachada', 'exec'))
