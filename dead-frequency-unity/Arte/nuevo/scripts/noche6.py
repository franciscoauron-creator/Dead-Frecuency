# Noche 6: el auricular descolgado sobre la mesa de la oficina y la foto de Irene en casa.
PLANOS = [('A', 0, 6), ('B', 6, 11.5)]
M_INT = r'D:\Juego de cloud\meshy_modelos\intro'
def meshy(nombre, archivo, alto, loc, rot):      # de pie y centrado; alto en metros
    antes = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=M_INT + '\\' + archivo); nu = [o for o in bpy.data.objects if o not in antes]; o = next(x for x in nu if x.type == 'MESH'); bpy.context.view_layer.update()
    o.data.transform(Matrix.Scale(alto / 1.904, 4) @ o.matrix_world); o.parent = None; o.matrix_world = Matrix.Identity(4); [bpy.data.objects.remove(x) for x in nu if x is not o]; o.name = nombre
    for x in o.data.materials[0].node_tree.nodes:
        if x.type == 'TEX_IMAGE' and x.image and x.image.size[0] > 2048: x.image.scale(2048, 2048)
    o.rotation_mode = 'XYZ'; o.location = loc; o.rotation_euler = rot; return o
box('mesa', (1.8, 1.0, .04), (0, 0, -.02), pbr('n_mesa', 'green_metal_rust', scale=1.1, val=.45, tint=(.75, .8, .75), metal=.3), bevel=.004); box('pared', (3, .06, 1.6), (0, .62, .7), pbr('n_pared', 'painted_plaster_wall', scale=.7, val=.35))
base_t = meshy('tel_base', 'telefono_base.glb', .23, (-.17, .10, .041), (radians(-90), 0, radians(14))); aur = meshy('tel_aur', 'telefono_auricular.glb', .215, (.05, -.05, .026), (radians(-90), 0, radians(-58)))
bpy.context.view_layer.update(); baquelita = material('n_baq', (.62, .57, .45), .32, grime=.12, ao=False, coat=.2)
def rizo(pts, r=.0055, por_m=170):       # cable rizado que sigue una línea sobre la mesa
    P = [V(*p) for p in pts]; L_ = [0]; [L_.append(L_[-1] + (b - a_).length) for a_, b in zip(P, P[1:])]; T = list(zip(L_, pts)); out = []; n = int(L_[-1] * por_m * 12)
    for i in range(n + 1):
        s = L_[-1] * i / n; c = curva(T, s); d = (curva(T, min(L_[-1], s + .002)) - curva(T, max(0, s - .002))).normalized(); u = d.cross(V(0, 0, 1)).normalized(); v = u.cross(d); w = 2 * pi * por_m * s; out.append(c + (u * cos(w) + v * sin(w)) * r)
    return out
SU = lambda o, z: min((o.matrix_world @ Vector(c) for c in o.bound_box), key=lambda p: (p - V(*z)).length)
EXT = aur.matrix_world @ V(0, 0, .104); print('INFO auricular', [tuple(round(x, 3) for x in aur.matrix_world @ V(0, 0, z)) for z in (-.1, .1)])
tubo('cable', rizo([(EXT.x, EXT.y, .012), (EXT.x + .06, EXT.y + .07, .008), (.16, .13, .008), (.05, .19, .008), (-.06, .17, .008), (-.13, .13, .012)]), .0013, baquelita)
camara('A', [(0, (.02, -.42, .31)), (6, (-.005, -.285, .165))], [(0, (-.02, .0, .02)), (6, (-.012, -.080, .038))], 45, [(0, (-.02, -.09, .045)), (6, (-.030, -.10, .048))], f=4)
linterna('li', 'A', (-.12, -.36, .5), [(0, (-.12, .08, .03)), (2.2, (.02, -.03, .03)), (6, (.02, -.03, .03))], 11, 32); light('fria', 'AREA', (-.9, .3, 1.1), 3, (.42, .55, 1), rot=(radians(0), radians(-45), 0), size=.8)
# ---- B · el aparador de casa: la foto enmarcada (foto_irene.png, sacada del modelo con noches_foto.py)
BX = 20.; box('ap', (1.6, .45, .05), (BX, 0, .875), pbr('n_ap', 'smoked_walnut_veneer', scale=1.1, val=.65), bevel=.006); box('ap_pared', (4, .06, 2.4), (BX, .27, 1.2), pbr('n_pc', 'painted_plaster_wall', scale=.6, tint=(.92, .74, .5), val=.6))
marco = empty('marco', (BX - .02, .06, .9), (radians(-9), 0, radians(7))); W_, H_ = .15, .20; m_ = pbr('n_marco', 'smoked_walnut_veneer', scale=3, val=.5, coord='object')
for d in (-1, 1): box('m_v', (.018, .02, H_ + .036), (d * (W_ / 2 + .009), 0, H_ / 2 + .018), m_, bevel=.004, parent=marco); box('m_h', (W_, .02, .018), (0, 0, .009 + (H_ + .018) * (d > 0)), m_, bevel=.004, parent=marco)
box('m_t', (W_ + .02, .006, H_ + .02), (0, .008, H_ / 2 + .018), oscuro, parent=marco); fo = hoja('foto', W_, H_, imagen('n_foto', 'foto_irene.png', (1, 1, 1), .35), 2, 2, 0); fo.parent = marco; fo.location = (0, .002, H_ / 2 + .018); fo.rotation_euler = (radians(90), 0, 0)
torno('vela', [(.026, 0), (.029, .055), (.027, .055), (.025, .045), (.001, .045)], material('n_vela', (.55, .08, .05), .2, grime=0, ao=False, coat=.5), (BX + .15, -.02, .9)); llama = ell('llama', (.004, .004, .011), (BX + .15, -.02, .963), material('n_llama', (1, .6, .2), .5, grime=0, ao=False, emit=(1, .55, .18), estr=30)); lv = light('l_vela', 'POINT', (BX + .15, -.035, .985), 1.6, (1, .55, .24), size=.012)
hoja('tapete', .5, .24, material('n_tapete', (.72, .68, .58), .95, grime=.1, ao=False, bump=.6, bscale=260), 20, 10, .0006).location = (BX, -.02, .9015)
light('l_amb', 'AREA', (BX - .7, -1.0, 1.9), 9, (1, .66, .4), rot=(radians(50), 0, radians(-32)), size=.7)
for n in range(fr('B', 0), TOTAL + 1): t = n / FPS; lv.data.energy = 1.6 * (1 + .12 * mt.sin(t * 11) + .10 * mt.sin(t * 17.3 + 1)); lv.data.keyframe_insert('energy', frame=n); llama.scale = (1, 1, 1 + .12 * mt.sin(t * 11)); llama.keyframe_insert('scale', frame=n)
camara('B', [(0, (BX + .10, -.62, 1.10)), (5.5, (BX + .02, -.36, 1.045))], [(0, (BX + .03, .05, 1.0)), (5.5, (BX - .015, .05, 1.015))], 45, [(0, (BX, .06, 1.02)), (5.5, (BX - .02, .06, 1.02))], f=2.8)
visible(de('li', 'fria'), 'A'); visible(de('l_vela', 'l_amb'), 'B')
