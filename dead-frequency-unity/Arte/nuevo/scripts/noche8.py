# Noche 8, segunda parte: la tarjeta del cajón, «IRENE · 18-9-81 · PRESTADA · R.», entre los dedos de Mikel. La radio en el 1610 se graba en Unity.
PLANOS = [('B', 7.5, 13.5)]
box('mesa', (1.8, 1.0, .04), (0, 0, -.02), pbr('n_mesa', 'green_metal_rust', scale=1.1, val=.45, tint=(.75, .8, .75), metal=.3), bevel=.004); box('pared', (3, .06, 1.6), (0, .62, .7), pbr('n_pared', 'painted_plaster_wall', scale=.7, val=.3))
def bobina(x, y, z, giro):
    e = empty('bob', (x, y, z), (0, 0, giro)); plast = bpy.data.materials.get('n_bob') or material('n_bob', (.10, .10, .11), .35, grime=.15, ao=False); cyl('cin', .068, .0065, (0, 0, .006), material('n_cin', (.055, .022, .012), .25, grime=.05, ao=False), seg=64, parent=e); cyl('nuc', .022, .010, (0, 0, .006), acero, seg=40, parent=e)
    for z_ in (.0015, .0115): torus('aro', .086, .0022, (0, 0, z_), plast, seg=72, parent=e); [box('rad', (.066, .020, .0018), (.052 * cos(k * 2 * pi / 3), .052 * sin(k * 2 * pi / 3), z_), plast, rot=(0, 0, k * 2 * pi / 3), parent=e) for k in range(3)]
bobina(-.16, .13, 0, .4); bobina(-.15, .14, .015, 1.1); bobina(.21, .20, 0, 2)
antes = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=PROPS + r'\walkie.fbx'); w = next(o for o in bpy.data.objects if o not in antes and o.type == 'MESH'); w.location = (.17, .02, .028); w.rotation_mode = 'XYZ'; w.rotation_euler = (radians(-90) + w.rotation_euler.x, 0, radians(-32))
mw_ = bpy.data.materials.new('n_walkie'); mw_.use_nodes = True; tx = mw_.node_tree.nodes.new('ShaderNodeTexImage'); tx.image = bpy.data.images.load(PROPS + r'\walkie_tex.png'); mw_.node_tree.links.new(tx.outputs[0], mw_.node_tree.nodes['Principled BSDF'].inputs['Base Color']); mw_.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .5; w.data.materials.clear(); w.data.materials.append(mw_)
mk = hacer_mano('mano_mikel', {'papel': PINZA(.003)}, mat=mat_mikel()); C_ = mk['centros']['papel']
ta = hoja('tarjeta', .135, .0945, imagen('n_tar', 'etiqueta.png', (.80, .74, .58)), 20, 14, .0002); ta.rotation_mode = 'QUATERNION'
for v in ta.data.vertices: v.co.z += .004 * (v.co.x / .067) ** 2
R_C = Matrix.Rotation(radians(38), 3, 'X')            # inclinada hacia los ojos
for n in range(fr('B', 0), TOTAL + 1):
    t = (n - fr('B', 0)) / FPS; k = sm(t / 1.5); g = Matrix.Rotation(radians(2.2 * mt.sin(t * 1.1)), 3, 'Z') @ Matrix.Rotation(radians(-25 * (1 - k)), 3, 'X') @ R_C; c = V(-.03, -.10, .17) + V(.06, -.10, -.13) * (1 - k) + V(.0012 * mt.sin(t * 1.3), .001 * mt.sin(t * .9), .0016 * mt.sin(t * 1.75))
    clave(ta, 'location', n, c); clave(ta, 'rotation_quaternion', n, g.to_quaternion()); pon_mano(mk, n, c + g @ V(.060, -.024, -.0005), g @ RFS((-.92, .40, -.10), (0, 0, 1)), C_)
camara('B', [(0, (-.03, -.42, .40)), (6, (-.035, -.32, .335))], [(0, (-.01, -.02, .10)), (1.5, (-.02, -.09, .16)), (6, (-.035, -.10, .172))], 45, [(0, (-.03, -.10, .17)), (6, (-.03, -.10, .172))], f=3.2)
linterna('li', 'B', (-.14, -.40, .62), [(0, (-.03, .02, .06)), (1.4, (-.03, -.10, .17)), (6, (-.03, -.10, .17))], 11, 34); light('fria', 'AREA', (-.9, .3, 1.1), 4, (.42, .55, 1), rot=(radians(0), radians(-45), 0), size=.8); light('ambar', 'POINT', (.5, .4, .35), 1.2, (1, .6, .25), size=.1)
