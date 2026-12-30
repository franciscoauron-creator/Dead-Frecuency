# Noche 5, segunda parte: la caja que alguien ha dejado en la oficina. La puerta se graba en Unity y la cocina a las tres, con intro_cocina.
PLANOS = [('B', 5, 12)]
suelo_ = pbr('n_suelo', 'old_linoleum_flooring_01', scale=.8, val=.45); box('suelo', (4, 4, .04), (0, 0, -.02), suelo_); box('pared', (4, .06, 1.6), (0, .75, .8), pbr('n_pared', 'peeling_painted_wall', scale=.7, val=.4))
carton = pbr('n_carton', 'Cardboard004', scale=1.4, val=.8, coord='object') if tex_path('Cardboard004', 'Diffuse') else material('n_carton', (.42, .27, .14), .88, grime=.22, gscale=9, ao=False, bump=.25, bscale=160)
W_, D_, H_ = .46, .34, .25
for d in (-1, 1): box('c_l', (.005, D_, H_), (d * W_ / 2, 0, H_ / 2), carton); box('c_f', (W_, .005, H_), (0, d * D_ / 2, H_ / 2), carton)
box('c_s', (W_, D_, .005), (0, 0, .003), carton)
def solapa(n, loc, giro_z, ancho, largo, ang):      # bisagra en el borde; ang 0 = cerrada hacia dentro, 180+ = abierta
    e = empty(n, loc, (0, 0, giro_z)); h_ = empty(n + '_h', (0, 0, 0), (radians(ang), 0, 0), parent=e); box(n + '_c', (ancho, largo, .004), (0, largo / 2, .002), carton, parent=h_, bevel=.0005); return h_
solapa('s_i', (-W_ / 2, 0, H_), -pi / 2, D_, .17, 205); solapa('s_a', (0, D_ / 2, H_), pi, W_, .17, 218); s_f = solapa('s_f', (0, -D_ / 2, H_), 0, W_, .17, 230); s_d = solapa('s_d', (W_ / 2, 0, H_), pi / 2, D_, .17, 200)
# manta doblada, agua, latas y pilas
lana_ = pbr('n_manta', 'poly_wool_herringbone', scale=5, tint=(.80, .42, .30), val=1.1, coord='object')
def manta(cx, cy, an, fo, capas, z0, g=.017):      # una sola tela doblada en zigzag, con los cantos redondos y algo de caída
    per = []
    for c in range(capas):
        z = z0 + g * (c + .5); xs = [an / 2 - g * .5 - (an - g) * k / 14 for k in range(15)]; xs = xs if c % 2 == 0 else xs[::-1]; per += [(x, z + .0012 * mt.sin(x * 60 + c * 2)) for x in xs]
        if c < capas - 1: d = -1 if c % 2 == 0 else 1; per += [(xs[-1] + d * g * .5 * mt.sin(pi * k / 7), z + g * k / 7) for k in range(1, 7)]
    bm = bmesh.new(); ny = 26; vs = [[bm.verts.new((cx + x + .004 * mt.sin(j * .5 + z * 40), cy + (j / ny - .5) * fo * (1 + .012 * mt.sin(z * 90)), z + .0022 * mt.sin(j * .9 + x * 30) * ((z - z0) / .1))) for x, z in per] for j in range(ny + 1)]
    for j in range(ny):
        for k in range(len(per) - 1): bm.faces.new((vs[j][k], vs[j][k + 1], vs[j + 1][k + 1], vs[j + 1][k])).smooth = True
    o = from_bm('manta', bm); o.data.materials.append(lana_); m = o.modifiers.new('g', 'SOLIDIFY'); m.thickness = .0125; m.offset = 0; m2 = o.modifiers.new('s', 'SUBSURF'); m2.levels = m2.render_levels = 1; return o
manta(-.115, .0, .20, .28, 8, .008)
agua = bpy.data.materials.new('n_agua'); agua.use_nodes = True; b_ = agua.node_tree.nodes['Principled BSDF']; b_.inputs['Base Color'].default_value = (.72, .84, .88, 1); b_.inputs['Roughness'].default_value = .06; b_.inputs['Alpha'].default_value = .5; agua.surface_render_method = 'BLENDED'
tapon = material('n_tapon', (.05, .16, .45), .4, grime=0, ao=False); et_a = material('n_eta', (.70, .76, .80), .6, grime=.15, ao=False)
for x, y in ((.03, .11), (.115, .115)):
    torno('bot', [(.030, 0), (.036, .006), (.036, .15), (.034, .165), (.037, .175), (.036, .20), (.014, .245), (.0135, .262)], agua, (x, y, .006)); cyl('tap', .0155, .018, (x, y, .277), tapon, seg=30, bevel=.002); cyl('ban', .0366, .05, (x, y, .115), et_a, seg=40); text('b_t', 'AGUA', (x, y - .0372, .108), .016, tapon, extrude=.0002)
for i, (x, y, z, c, t) in enumerate(((.045, .00, .006, (.45, .06, .04), 'TOMATE'), (.130, .015, .006, (.55, .38, .08), 'MAÍZ'), (.045, .00, .092, (.10, .25, .12), 'JUDÍAS'), (.130, .015, .092, (.45, .06, .04), 'TOMATE'))):
    cyl('lata', .036, .083, (x, y, z + .0415), acero, seg=44, bevel=.002); cyl('l_e', .0364, .066, (x, y, z + .0415), material('n_l%d' % i, c, .5, grime=.12, ao=False), seg=44); torus('l_a', .033, .0014, (x, y, z + .083), acero, seg=44); torus('l_a', .026, .0007, (x, y, z + .0832), acero, seg=44); text('l_t', t, (x, y - .0368, z + .036), .013, material('n_bl', (.8, .76, .66), .6, grime=0, ao=False), extrude=.0002)
ZM = .152
azul_ = material('n_pila', (.05, .16, .42), .35, grime=.05, ao=False, coat=.4); crema_ = material('n_pila2', (.80, .74, .56), .4, grime=.05, ao=False)
for i in range(4):      # pilas del 14: funda azul con una banda clara, culote y borne de acero
    e = empty('pila', (-.150 + i * .023, -.045, ZM + .017), (0, 0, .12))
    for y0, y1, r, m in ((-.0245, .018, .0075, azul_), (-.004, .004, .0077, crema_), (.018, .0225, .0072, acero), (-.0262, -.0245, .0072, acero), (.0225, .0255, .003, acero)): cyl('p_n', r, y1 - y0, (0, (y0 + y1) / 2, 0), m, rot=(radians(90), 0, 0), seg=28, parent=e)
box('p_caja', (.105, .072, .008), (-.116, -.045, ZM + .004), material('n_blis', (.62, .54, .36), .7, grime=.2, ao=False), rot=(0, 0, .12), bevel=.002)
camara('B', [(0, (-.05, -.56, .82)), (3.4, (.0, -.38, .74)), (7, (-.05, -.30, .64))], [(0, (0, .0, .14)), (3.4, (.02, .03, .12)), (7, (-.05, -.0, .13))], 38, [(0, (0, 0, .2)), (3.4, (.06, .0, .16)), (7, (-.10, -.04, .17))], f=4)
linterna('li', 'B', (-.08, -.46, 1.05), [(0, (.45, .4, .1)), (1.0, (.03, .02, .15)), (2.6, (.08, .06, .15)), (4.0, (.0, .0, .12)), (5.2, (-.10, -.03, .15)), (7, (-.09, -.03, .15))], 42, 32)
light('fria', 'AREA', (-1.0, .4, 1.6), 7, (.42, .55, 1), rot=(radians(0), radians(-35), 0), size=.9)
