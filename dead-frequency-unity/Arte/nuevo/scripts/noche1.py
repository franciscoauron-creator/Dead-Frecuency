# Noche 1, sin voz: el libro de visitas del 18-9-1981 bajo la linterna. Irene entra a las 19:40 y no sale.
PLANOS = [('A', 0, 6), ('B', 6, 10)]
box('mesa', (1.6, 1.0, .04), (0, 0, -.02), madera, bevel=.004)
Zp = .022; tapa = material('n_tapa', (.05, .018, .015), .6, grime=.3, ao=False, bump=.3, bscale=300); canto = material('n_canto', (.62, .55, .40), .9, grime=.3, ao=False)
box('tapas', (.628, .226, .004), (0, 0, .002), tapa, bevel=.001)
LOMO = lambda x: .007 * mt.sin(max(0., min(1., x)) * pi) ** .6      # la página sube junto al lomo
for d, nm in ((-1, 'visitas_izq'), (1, 'visitas')):
    box('taco', (.298, .208, .015), (d * .151, 0, .0115), canto, bevel=.001)
    h = hoja('pagina', .30, .21, imagen('n_' + nm, nm + '.png', (.80, .73, .57)), 40, 12, .0002); h.location = (d * .150, 0, Zp)
    for v in h.data.vertices: v.co.z += LOMO((v.co.x * d + .15) / .30)
P_ = lambda x, y: V(x * .0005, .105 - y * .0005, Zp + LOMO(x / 600) + .0015)       # milímetros del papel de la derecha -> mesa
FILA = lambda i: 82 + 4 + i * 41 + 33                          # bajo el nombre
so = hoja('sobre', .20, .14, imagen('n_so', 'sobre_mikel.png', (.80, .74, .60)), 8, 6, .0003); so.location = (.40, -.20, .003); so.rotation_euler = (0, 0, -.35)
mk = hacer_mano('mano_mikel', {'toca': yema(postura((-16, -27, -19), pulgar=False, giro_pulgar=((0, 1, 0), 14)))}, mat=mat_mikel()); C_ = mk['centros']['toca']
# la textura tiene un punto negro en la yema: en la punta del dedo ningún color baja del tono de la piel
pt_ = mk.data.materials[0].copy(); mk.data.materials.append(pt_); T_ = pt_.node_tree; b_ = next(n for n in T_.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color']; ln_ = b_.links[0].from_socket
mx_ = T_.nodes.new('ShaderNodeMixRGB'); mx_.blend_type = 'LIGHTEN'; mx_.inputs[0].default_value = 1; mx_.inputs[2].default_value = (.46, .25, .17, 1); T_.links.new(ln_, mx_.inputs[1]); T_.links.new(mx_.outputs[0], b_)
P_T = b_.node; [T_.links.remove(l_) for k_ in ('Metallic', 'Roughness', 'Normal') for l_ in list(P_T.inputs[k_].links)]; P_T.inputs['Metallic'].default_value = 0; P_T.inputs['Roughness'].default_value = .6; di_ = _mano_base()['di']
for f_ in mk.data.polygons:
    if max(di_[v_] for v_ in f_.vertices) < .024: f_.material_index = 1
R_T = base_mano((-.14, .93, -.36), (-.05, -.36, -.93))
A_M = [(1.7, (.34, -.36, .13)), (2.9, tuple(P_(178, FILA(2)) + V(0, 0, .010))), (3.15, tuple(P_(176, FILA(2)))), (3.5, tuple(P_(172, FILA(2)))), (4.2, tuple(P_(136, FILA(3)))), (6, tuple(P_(133, FILA(3))))]
B_M = [(0, tuple(P_(133, FILA(3)))), (.7, tuple(P_(133, FILA(3)))), (1.7, tuple(P_(412, FILA(3)))), (2.1, tuple(P_(414, FILA(3)))), (2.8, tuple(P_(566, FILA(3)))), (4, tuple(P_(569, FILA(3))))]
for k, l in (('A', A_M), ('B', B_M)):
    for n in range(fr(k, 0), fr(k, FIN[k] - INI[k])):
        t = (n - fr(k, 0)) / FPS; pon_mano(mk, n, curva(l, t) + V(.0004 * mt.sin(t * 5), .0004 * mt.sin(t * 4.1), 0), Matrix.Rotation(.02 * mt.sin(t * 1.4), 3, 'Z') @ R_T, C_)
camara('A', [(0, (-.03, -.30, .47)), (6, (.10, -.21, .36))], [(0, (-.02, .0, .02)), (3, (.13, .0, .02)), (6, (.125, -.015, .02))], 38, f=5)
camara('B', [(0, (.10, -.19, .19)), (.6, (.10, -.19, .19)), (2.6, (.205, -.19, .185)), (4, (.21, -.185, .175))], [(0, tuple(P_(100, 215))), (.6, tuple(P_(110, 215))), (2.6, tuple(P_(420, 215))), (4, tuple(P_(430, 215)))], 40, f=6)
linterna('li_a', 'A', (.02, -.34, .62), [(0, (-.17, .06, .02)), (1.0, (-.15, .0, .02)), (2.1, (.12, .07, .02)), (3.2, (.09, .0, .02)), (4.2, tuple(P_(110, 215))), (6, tuple(P_(110, 215)))], 26, 24)
linterna('li_b', 'B', (.12, -.34, .55), [(0, tuple(P_(110, 215))), (.6, tuple(P_(110, 215))), (2.6, tuple(P_(430, 215))), (4, tuple(P_(430, 215)))], 17, 20)
light('luz_of', 'AREA', (-.9, .5, 1.2), 2.2, (.45, .55, 1), rot=(radians(-25), radians(-40), 0), size=.8)
visible(de('li_a'), 'A'); visible(de('li_b'), 'B')
