# La cocina de la intro para los vídeos entre noches: se toma tal cual de intro_cocina.py (decorado y teléfono) y de intro_cocina_planos.py (madre y planos A y D).
def corre_txt(t, n): exec(compile(t, n, 'exec'), globals())
_c = open(AQUI + r'\intro_cocina.py', encoding='utf-8').read(); corre_txt(_c[_c.index('# ------------------------------------------------------------------ materiales'):_c.index('# timbre: el auricular vibra')], 'cocina')
_p = open(AQUI + r'\intro_cocina_planos.py', encoding='utf-8').read(); corre('intro_madre.py')
def trozo(k, *cambios):      # el plano k de la película, con cambios de texto
    i = _p.index('# ---- %s ·' % k); t = _p[i:_p.index('\n# ---- ', i + 5)]
    for x, y in cambios: assert x in t, x; t = t.replace(x, y)
    corre_txt(t, 'plano ' + k)
def pon_madre(): corre_txt('\n'.join(_p.split('\n# ---- A ·')[0].splitlines()[3:]), 'madre')      # MA, MD, MI, posturas y ayudas
def junta(d): return lambda s: (s.M @ V(d * .055, -.175 - .012 * (d > 0), .985 + .012 * d), s.M.to_3x3() @ base_mano((-d * .80, -.30, -.42), (0, 1, .15)))      # manos juntas delante
def fuera(*n): [bpy.data.objects.remove(o, do_unlink=True) for o in de(*n)]
def de_dia(color, cielo, e_vent, e_lamp, e_reb):      # luz de la ventana en lugar de la lámpara
    fuera('luz_pueblo', 'gota'); m = noche.node_tree.nodes['Principled BSDF']; m.inputs['Emission Color'].default_value = (*cielo, 1); m.inputs['Emission Strength'].default_value = 3
    lv.data.energy = e_vent; lv.data.color = color; lz.data.energy = e_lamp; lz2.data.energy = e_reb; lz2.data.color = color; de('l_techo')[0].data.energy = e_reb * .6; de('l_techo')[0].data.color = color
    if not e_lamp: bomb.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value = 0
de('l_techo')[0].data.use_shadow = False
def hora(h, m):      # pone el reloj de pared en hora: gira cada aguja en el plano de la esfera
    bpy.context.view_layer.update(); objs = {o.name.split('.')[0]: o for o in hijos(reloj)}; c = objs['wall_clock_hours_hand'].matrix_world.translation.copy()
    for n, g in (('hours', (h % 12 + m / 60) * 30), ('minute', m * 6), ('second', 90)):
        o = objs['wall_clock_%s_hand' % n]; p = max(((o.matrix_world @ v.co) - c for v in o.data.vertices), key=lambda v: v.x ** 2 + v.z ** 2); a_ = mt.atan2(p.x, p.z)
        o.matrix_world = Matrix.Translation(c) @ Matrix.Rotation(radians(g) - a_, 4, 'Y') @ Matrix.Translation(-c) @ o.matrix_world
