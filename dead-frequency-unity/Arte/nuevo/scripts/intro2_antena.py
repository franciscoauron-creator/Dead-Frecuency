# Plano 8 (N): desde el cuarto de Mikel, lluvia en el cristal; en el monte se enciende la luz roja de la antena.
exec(compile(open(r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts\intro2_estudio.py', encoding='utf-8').read(), 'estudio', 'exec'))
planos([('N', 0, 7)]); NF = 7 * FPS; corre('intro2_exterior.py'); rn = random.Random(11); WZ = 1.55; w, h = 1.26, 1.30
par = pbr('n_pared', 'decrepit_wallpaper', scale=.7, val=.55, tint=(.7, .78, .9)); mu = malla_panos('muro', 5, 2.7, [(2.5 - w / 2, 2.5 + w / 2, WZ - h / 2, WZ + h / 2)], .16, par, empty('m', (-2.5, 0, 0)), caja=False)
for d in (-1, 1):
    box('mar', (.07, .06, h), (d * (w / 2 - .035), .10, WZ), madera_v, bevel=.008); box('mar', (w, .06, .07), (0, .10, WZ + d * (h / 2 - .035)), madera, bevel=.008); box('mar', (.045, .045, h - .1), (d * .024, .085, WZ), madera_v, bevel=.006); box('tapa', (.10, .02, h + .22), (d * (w / 2 + .05), -.01, WZ), madera_v, bevel=.005); box('tapa', (w + .2, .02, .10), (0, -.01, WZ + d * (h / 2 + .05)), madera, bevel=.005)
box('repisa', (w + .3, .24, .035), (0, -.09, WZ - h / 2 - .02), madera, bevel=.008); torno('mani', [(.0, 0), (.012, 0), (.012, .02), (.006, .03), (0, .03)], laton, (.0, .055, WZ - .05)); rod('mani', (0, .045, WZ - .05), (0, .040, WZ - .14), .007, laton)
gl = box('vid', (w - .1, .004, h - .1), (0, .105, WZ), luna_v)
# gotas: vidrio de verdad, aplastadas; unas quietas y otras que resbalan a tirones
gota_m = cristal('n_gota', ior=1.33, tinte=(1, 1, 1)); G_ = []
for _ in range(900): r = .0008 + .0034 * rn.random() ** 3; x, z = rn.uniform(-.57, .57), rn.uniform(-.58, .58); G_.append(Matrix.Translation((x, .1085, WZ + z)) @ Matrix.Diagonal((r * rn.uniform(.8, 1.1), r * .5, r * rn.uniform(.9, 1.5), 1)))
repite('gotas', lambda b: bmesh.ops.create_uvsphere(b, u_segments=12, v_segments=8, radius=1), G_, gota_m)
for i in range(16):
    r = rn.uniform(.0030, .0046); x = rn.uniform(-.55, .55); z = rn.uniform(-.1, .75); g = ell('gota_r', (r * .8, r * .55, r * 1.7), (x, .1085, WZ + z), gota_m, seg=16); para = 0
    for f in range(1, NF + 9, 2):
        if para <= 0 and rn.random() < .06: para = rn.randint(4, 20)
        if para > 0: para -= 1; v_ = .0004
        else: v_ = rn.uniform(.006, .013)
        z -= v_; x += rn.uniform(-.0007, .0007); g.location = (x, .1085, WZ + z); g.hide_render = abs(z) > .585; g.keyframe_insert('location', frame=f); g.keyframe_insert('hide_render', frame=f)
vis = pbr('n_cort', 'rough_linen', scale=2.2, val=.42, tint=(.55, .6, .8))
for d in (-1, 1):
    bm = bmesh.new(); f = [[bm.verts.new((d * (.50 + .42 * i / 70) + .012 * mt.sin(j * .3), -.09 + .026 * mt.sin(i * .75 + d) + .010 * mt.sin(i * .23 + j * .2), WZ + .80 - 1.75 * j / 12)) for i in range(71)] for j in range(13)]; [setattr(bm.faces.new((f[j][i], f[j][i + 1], f[j + 1][i + 1], f[j + 1][i])), 'smooth', True) for j in range(12) for i in range(70)]; o = from_bm('cort', bm); o.data.materials.append(vis)
rod('barra', (-1.05, -.09, WZ + .80), (1.05, -.09, WZ + .80), .012, laton)
# patio, casas bajas y monte
ct = enc((.55, .52, .46), 'peeling_painted_wall', .5); mu2 = enc((.60, .58, .55), 'worn_plaster_wall', .5)
box('patio', (60, 60, .1), (0, 30, -.4), suelo_mojado('n_pat', 'worn_concrete_floor', .5, .25, .5)); box('tapia', (30, .22, 1.7), (0, 7.4, .5), mu2); [box('tapia', (.6, .30, .05), (-14.7 + i * .62, 7.4, 1.37), piedra, bevel=.01) for i in range(48)]
casa((-9.5, 12, -.4), 0, 7.4, 2.9, ct, [(1.2, 2.1, 1.0, 2.1, dict()), (4.6, 5.5, 1.0, 2.1, dict(luz=((1, .50, .18), 1.5)))], semilla=3, cae=.55); casa((-1.9, 13.5, -.4), 0, 6.4, 2.6, mu2, [(1.0, 1.9, .9, 2.0, dict()), (3.6, 4.5, .9, 2.0, dict())], semilla=4, cae=.55); casa((4.7, 11.5, -.4), 0, 7.5, 3.1, ct, [(1.6, 2.5, 1.1, 2.2, dict(luz=((1, .46, .15), 1.0)))], semilla=5, cae=.55)
[(rod('tv', (x, y, z), (x, y, z + 1.7), .014, hierro), rod('tv', (x - .6, y, z + 1.6), (x + .6, y, z + 1.6), .009, hierro), [rod('tv', (x - .5 + i * .16, y - .25, z + 1.6), (x - .5 + i * .16, y + .25, z + 1.6), .005, hierro) for i in range(7)]) for x, y, z in ((-4.6, 13.4, 3.1), (3.3, 14.8, 2.8))]
for x, y, z in ((-7.4, 13.6, 3.2), (6.6, 13.2, 3.4)): box('chim', (.5, .5, 1.1), (x, y, z), mu2, bevel=.01); box('chim', (.64, .64, .07), (x, y, z + .58), piedra, bevel=.01)
[cable('cab', [(-14, y, z), (0, y + .5, z - .5), (14, y + 1, z + .1)], .010, negro) for y, z in ((10, 5.4), (10.2, 5.6))]
monte(420, 1500, 52, 7, (.022, .032, .050), base=-4, detalle=2.0, pico=(36, 70)); monte(170, 600, 15, 13, (.012, .018, .026), base=-3, detalle=1.5)
lat = []; f = 1
while f < NF + 20:      # apagada; a los 2,9 s se enciende y late despacio
    t = (f - 1) / FPS; v = 0 if t < 2.9 else (.15 + .85 * max(0, mt.sin((t - 2.9) * 2 * pi / 2.6 + .35)) ** .7) * (1 if t > 3.12 else (.9 if int(f) % 3 else .1)); lat.append((f, v)); f += 1
an, roja = antena((41, 470, 58), 58, parpadeo=lat, brillo=520, bola=.75); hz, mz = velo('halo', 34, 34, (41, 462, 58 + 58 * 1.13), (1, .05, .03), 1.0, 0, dur=NF), None
N, L = hz.data.materials[0].node_tree.nodes, hz.data.materials[0].node_tree.links; tc = N.new('ShaderNodeTexCoord'); gr = N.new('ShaderNodeTexGradient'); gr.gradient_type = 'SPHERICAL'; mp = N.new('ShaderNodeMapping'); mp.inputs['Location'].default_value = (-1, -1, 0); mp.inputs['Scale'].default_value = (2, 2, 1); L.new(tc.outputs['UV'], mp.inputs[0]); L.new(mp.outputs[0], gr.inputs[0]); k = N.new('ShaderNodeValue'); mxs = next(n for n in N if n.type == 'MIX_SHADER'); L.new(math(N, L, 'MULTIPLY', math(N, L, 'POWER', gr.outputs[1], 4), k.outputs[0]), mxs.inputs[0])
for f, v in lat: k.outputs[0].default_value = .55 * v; k.outputs[0].keyframe_insert('default_value', frame=f)
[velo('nieb%d' % i, 3 * y, 40 if y < 100 else 90, (0, y, 14 if y < 100 else 30), (.10, .14, .22), .22, d_, escala=(1.6, 1), vel=(.0008, .0001), dur=NF, borde=False, contraste=.2) for i, (y, d_) in enumerate(((22, .10), (60, .22), (220, .30)))]
lluvia((0, 5, 3), (9, 7, 7), 1500, dur=NF + 9); mundo((.070, .095, .15), (.016, .024, .045), 1.0, .5); aim(light('l_luna', 'AREA', (-9, 2, 13), 900, (.45, .60, 1), size=6), V(0, 12, 2)); aim(light('l_cuarto', 'AREA', (1.2, -1.9, 2.3), 1.6, (1, .62, .36), size=.8), V(0, 0, 1.5)); bpy.data.objects['l_cuarto'].visible_glossy = bpy.data.objects['l_cuarto'].visible_transmission = False
camara('N', [(0, (-.30, -1.05, 1.50)), (7, (-.16, -.66, 1.53))], [(0, (.10, .1, 1.60)), (7, (.055, .1, 1.625))], 34, [(0, (0, .105, 1.55)), (1.6, (0, .105, 1.55)), (3.0, (1, 14, 2)), (7, (1, 14, 2))], f=2.4, vaiven=.0018); graba(1.6)
