# Noche 8, primera parte: la radio de la oficina (el mismo modelo del juego), con la aguja pasada del 1600: en el 1610.
PLANOS = [('A', 0, 7.5)]
box('mesa', (1.8, 1.0, .04), (0, 0, -.02), pbr('n_mesa', 'green_metal_rust', scale=1.1, val=.45, tint=(.75, .8, .75), metal=.3), bevel=.004); box('pared', (3, .06, 1.6), (0, .55, .7), pbr('n_pared', 'painted_plaster_wall', scale=.7, val=.35))
raiz, _ = import_model('hero_radio', (0, 0, 0), rot_z=0, scale=1.0, origin=True); R = {o.name.split('.')[0]: o for o in hijos(raiz)}; bpy.context.view_layer.update()
ag, pil = R['radio_needle'], R['radio_pilot']; am = lambda f: .010 + (14 + 100 * mt.log(f / 530) / mt.log(1600 / 530) - 64) / 1000      # misma escala con la que se dibujó el dial
P0 = ag.matrix_world.translation.copy(); print('INFO aguja', tuple(round(v, 4) for v in P0), 'centro .010; 1610 en', round(am(1610), 4))
def aguja(n, f): m = ag.matrix_world.copy(); m.translation = V(am(f), P0.y, P0.z); ag.matrix_world = m; ag.keyframe_insert('location', frame=n)
for n in range(1, TOTAL + 1): t = (n - 1) / FPS; aguja(n, 1610 + 1.6 * mt.sin(t * 7.3) * max(0, mt.sin(t * 1.9)) + .7 * mt.sin(t * 19))      # tiembla apenas, sobre la señal
DZ = P0.z
camara('A', [(0, (-.16, -.62, .27)), (7.5, (am(1610) - .010, -.255, .125))], [(0, (.0, -.10, .085)), (3, (.03, -.10, .092)), (7.5, (am(1610) - .012, -.10, DZ - .006))], 50, [(0, (.02, P0.y, DZ)), (7.5, (am(1610), P0.y, DZ))], f=4)
linterna('li', 'A', (-.35, -.55, .62), [(0, (-.25, -.1, .02)), (1.6, (.0, -.1, .09)), (7.5, (.04, -.1, .09))], 9, 30); light('fria', 'AREA', (-.9, .3, 1.1), 4, (.42, .55, 1), rot=(radians(0), radians(-45), 0), size=.8); light('dial', 'AREA', (.01, -.20, DZ), .10, (1, .72, .40), rot=(radians(-90), 0, 0), size=.10)
EXPO = {'A': .5}
