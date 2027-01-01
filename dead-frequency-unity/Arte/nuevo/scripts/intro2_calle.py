# Planos 1 (H, la calle al anochecer) y 4 (O, el buzón de correos con niebla). El mismo pueblo, con otra luz.
exec(compile(open(r'D:\Juego de cloud\dead-frequency-unity\Arte\nuevo\scripts\intro2_estudio.py', encoding='utf-8').read(), 'estudio', 'exec'))
CUAL = CUAL or 'H'; planos([(CUAL, 0, 6 if CUAL == 'H' else 7)]); NF = int(FIN[CUAL] * FPS); corre('intro2_exterior.py'); N_ = CUAL == 'H'
# las casas van giradas: la pared se proyecta con los ejes de cada casa; con los del mundo salía estirada a rayas
def enc(c, tex='plastered_wall_02', esc=.45, v=1.): return pbr('e_enc', tex, scale=esc, tint=c, val=v, bump=.8, ao=False, coord='object')
CAL = (1, .47, .16); W2 = 3.1; cr, oc, bl, ro = enc((.86, .80, .66)), enc((.86, .62, .34), 'plastered_wall_02', .5), enc((.92, .90, .84), 'painted_plaster_wall', .6), enc((.62, .32, .22), 'plastered_wall_02'); zg = enc((.30, .33, .34), 'worn_plaster_wall', .6); zm = enc((.36, .20, .12), 'worn_plaster_wall', .6)
verde = pbr('e_verde', 'wood_table_worn', scale=1.4, tint=(.35, .62, .42), val=.6, sat=.7, coord='object'); luzc = lambda f=1.2: ((1, .50, .18), f * (1 if N_ else .25)); v, b, p, c = 'v', 'balcon', 'p', 'c'
v1 = lambda x, z, **k: (x, x + .95, z, z + 1.25, k); vb = lambda x, z, m=2, **k: (x, x + 1.0, z, z + 2.15, dict(balcon=m, **k))
# acera izquierda (la fachada mira a +X); el eje x local corre calle arriba al revés
IZ = lambda y: ((-W2, y, 0), radians(90)); DE = lambda y: ((W2, y, 0), radians(-90))
casa(*IZ(-4.0), 6.2, 6.1, cr, [(.7, 1.75, .1, 2.45, dict(t='p')), v1(3.2, 1.0, pers=.55), v1(4.7, 1.0, luz=luzc(1.5)), vb(.9, 3.35, 3, pers=.35), vb(3.6, 3.35, 2, luz=luzc(1.1))], zg, semilla=2)
casa(*IZ(2.2), 5.4, 5.3, oc, [(.6, 3.1, .1, 2.5, dict(t='c')), (3.7, 4.65, .1, 2.4, dict(t='p', m=verde)), v1(.9, 3.45, pers=.8, m=verde), v1(3.2, 3.45, luz=luzc(.8), m=verde)], zm, semilla=3)
casa(*IZ(7.6), 5.8, 6.6, bl, [v1(.8, 1.0, pers=1), (2.4, 3.4, .1, 2.45, dict(t='p')), v1(4.2, 1.0, luz=luzc()), vb(.8, 3.5, 2), vb(3.5, 3.5, 3, luz=luzc(1.3), pers=.3)], zg, semilla=4)
casa(*IZ(13.4), 6.5, 5.6, ro, [v1(1, 1.0), (3, 4, .1, 2.4, dict(t='p')), v1(4.8, 1.0), vb(1, 3.3, 1, luz=luzc(1)), vb(4, 3.3, 2)], zg, semilla=5)
casa(*IZ(19.9), 7, 6.2, cr, [v1(1, 1.0, luz=luzc()), v1(4, 1.0), vb(1, 3.4, 2), vb(4, 3.4, 1, luz=luzc())], zg, semilla=6)
casa(*DE(1.4), 5.9, 5.6, bl, [v1(.6, 1.0, luz=luzc(1.4)), (2.2, 3.2, .1, 2.4, dict(t='p')), v1(4.2, 1.0, pers=.7), vb(.7, 3.35, 3, pers=.5), vb(3.6, 3.35, 2)], zm, semilla=7)
casa(*DE(6.9), 5.5, 6.4, ro, [v1(.7, 1.0, pers=.4), (2.3, 3.25, .1, 2.45, dict(t='p', m=verde)), v1(4, 1.0, luz=luzc(1)), vb(.8, 3.5, 2, luz=luzc(1.4)), vb(3.4, 3.5, 3)], zg, semilla=8)
casa(*DE(12.6), 5.7, 5.4, cr, [v1(.7, 1.0), v1(3.8, 1.0, pers=.9), vb(.8, 3.3, 1), vb(3.5, 3.3, 2, luz=luzc(.9))], zg, semilla=9)
casa(*DE(18.6), 6.0, 6.1, oc, [v1(.9, 1.0, luz=luzc(1)), v1(3.8, 1.0), vb(.8, 3.4, 2), vb(3.6, 3.4, 1)], zm, semilla=10); casa(*DE(26), 7.4, 5.4, bl, [v1(1, 1), v1(4, 1), v1(1, 3.4, luz=luzc()), v1(4, 3.4)], zg, semilla=11)
# rótulo de la panadería, pintado sobre tabla, y toldo recogido
pa = empty('panaderia', (-W2, 2.2, 0), (0, 0, radians(90))); box('rot', (2.7, .05, .42), (1.85, -.035, 2.80), verde, bevel=.012, parent=pa); text('rot_t', 'PANADERÍA', (1.85, -.062, 2.71), .25, material('e_letra', (.80, .70, .48), .6, grime=.3, ao=False), parent=pa, extrude=.003)
[farola(empty('f', (d * -W2, y, 0), (0, 0, radians(90 * d))), 0, z, True, en * (1 if N_ else .3)) for d, y, z, en in ((1, 1.9, 3.3, 70), (-1, 7.1, 3.4, 70), (1, 13.2, 3.4, 60), (-1, 18.8, 3.3, 50))]
# suelo: calzada mojada, bordillos y aceras
asf = suelo_mojado('e_asf', 'worn_concrete_floor', .5, .28, .52); ace = suelo_mojado('e_ace', 'checkered_pavement_tiles', .9, .55, .60, (1, .95, .88)); box('calzada', (4.4, 46, .1), (0, 15, -.05), asf); [box('acera', (.98, 46, .22), (d * (W2 - .40), 15, 0), ace, parent=None) for d in (-1, 1)]; [box('bordillo', (.14, .98, .235), (d * (W2 - .95), -7.5 + i, .0), piedra, bevel=.012) for d in (-1, 1) for i in range(46)]
torus('alc', .30, .02, (.35, 5.2, .001), hierro, seg=48); cyl('alc', .30, .006, (.35, 5.2, .002), pbr('e_alc', 'metal_plate', scale=2, val=.5, metal=.8), seg=48)
# cables de fachada a fachada y ropa tendida
[cable('cab', [(-W2, y, z), (0, y + .3, z - .28), (W2, y + .6, z + .1)], .008, negro) for y, z in ((3.2, 5.0), (9.5, 5.2), (16, 4.9))]; [cable('cab', [(d * (W2 - .03), -3, 3.05), (d * (W2 - .05), 8, 3.02), (d * (W2 - .03), 24, 3.08)], .011, negro) for d in (-1, 1)]
# tejados de fondo, monte y antena
bosque = monte(520, 1700, 60, 7, (.050, .065, .075) if N_ else (.12, .14, .15), base=-6, detalle=2.2, pico=(-30, 78)); antena((-34, 560, 66), 42, brillo=0, bola=.3); monte(260, 900, 24, 11, (.030, .040, .042), base=-4, detalle=1.6)
box('campo', (900, 560, .1), (0, 318, -.2), material('e_campo', (.03, .035, .03), .95, grime=.5, gscale=.2, ao=False))
# la calle acaba en la iglesia: muro de piedra, puerta de arco y espadaña con la campana
ig = empty('iglesia', (-4.6, 39, 0)); pg = imagen_caja('e_sillar', 'sillar', 2.4, relieve=.02); malla_panos('muro', 9.5, 6.4, [(3.7, 5.7, 0, 2.9), (4.25, 5.15, 4.2, 5.2)], .4, pg, ig); puerta_calle(ig, (3.7, 5.7, 0, 2.9), madera_v); tejado(ig, 9.5, 6.4, semilla=21); esp = empty('esp', (2.6, 0, 6.4), parent=ig); malla_panos('muro', 4.2, 3.6, [(.7, 1.6, .7, 2.5), (2.6, 3.5, .7, 2.5)], .9, pg, esp); box('esp', (4.6, 1.0, .18), (2.1, .45, 3.65), piedra, bevel=.03, parent=esp); [torno('campana', [(.001, .62), (.10, .60), (.17, .42), (.20, .18), (.29, 0), (.26, 0), (.001, .3)], laton, (x, .4, 1.15), parent=esp) for x in (1.15, 3.05)]
box('plaza', (30, 14, .1), (0, 38, -.06), asf); farola(ig, 6.6, 3.4, True, 90)
ch = empty('chim', (W2 + 1.2, 9.6, 6.9)); box('chim', (.5, .5, 1.1), (0, 0, .3), ro, parent=ch); box('chim', (.62, .62, .07), (0, 0, .87), piedra, parent=ch, bevel=.01); velo('humo', 1.6, 3.4, (W2 + .8, 9.6, 9.3), (.42, .40, .46) if N_ else (.55, .58, .62), .5, .55, escala=(1.6, .8), vel=(.0004, .006), dur=NF)
[(rod('tv', (x, y, z), (x, y, z + 1.6), .014, hierro), rod('tv', (x - .5, y, z + 1.5), (x + .5, y, z + 1.5), .009, hierro), [rod('tv', (x - .45 + i * .15, y - .22, z + 1.5), (x - .45 + i * .15, y + .22, z + 1.5), .005, hierro) for i in range(7)]) for x, y, z in ((-W2 - .9, 5.5, 5.9), (W2 + 1, 4.2, 6.1), (-W2 - 1.2, 11, 7.1))]
meshy('coche', 'coche', (W2 - 1.62, 11.2, 0), radians(-90), alto=1.36)
if N_:
    mundo((.42, .20, .11), (.012, .026, .072), 1.0, .42); light('l_cielo', 'AREA', (0, 6, 14), 420, (.36, .48, .95), size=14)
    # la ropa se mueve un poco
    tela = [enc(c_, 'rough_linen', 3) for c_ in ((.8, .8, .78), (.35, .45, .62), (.70, .30, .26), (.8, .76, .62))]; rod('cuerda', (W2 - .58, 1.7 - 4.6, 4.05), (W2 - .58, 1.7 - 1.9, 4.05), .004, loza)
    for i in range(4):
        w_, h_ = (.55, .42, .60, .38)[i], (.75, .50, .62, .45)[i]; y0 = -2.75 + i * .68; o = hoja('ropa', w_, h_, tela[i], 14, 18, 0); o.rotation_euler = (radians(90), 0, radians(90)); o.location = (W2 - .58, y0 + w_ / 2, 4.05 - h_ / 2); co = [x.co.copy() for x in o.data.vertices]; o.shape_key_add(name='b')
        for j, ph in enumerate((0, 1.6)):
            k = o.shape_key_add(name='s%d' % j)
            for q, x in enumerate(co): f_ = max(0, (h_ / 2 - x.y) / h_); k.data[q].co = x + V(0, 0, .05 * f_ * mt.sin(x.x * 9 + ph + 2 * f_))
            for f in range(1, NF + 8, 6): k.value = .5 + .5 * mt.sin(f / 13 + j * 1.6 + i); k.keyframe_insert('value', frame=f)
        m_ = o.modifiers.new('g', 'SOLIDIFY'); m_.thickness = .004
    meshy('buzon_c', 'buzon_correos', (-2.28, 3.15, .11), 0, alto=1.45)      # el mismo buzón del plano de correos; Mikel sale ya pasado
    mk, ar, vel = mikel_anda((-W2 + .58, 4.8, .11), (-W2 + .58, 20, .11), NF + 5)
    camara('H', [(0, (.80, -3.6, 3.3)), (6, (.45, -2.2, 1.95))], [(0, (-.45, 12, 3.3)), (6, (-.65, 12, 2.35))], 32, [(0, (0, 7, 2)), (6, (0, 7, 2))], f=5.6, vaiven=.0015); [velo('nieb%d' % i, 60 + y, 26, (0, y, 11), (.30, .25, .30), .30, d_, escala=(1.6, 1), vel=(.0006, .0001), dur=NF, borde=False, contraste=.18) for i, (y, d_) in enumerate(((37, .10), (60, .22), (200, .30)))]; graba(1.75)
else:
    mundo((.36, .42, .50), (.16, .22, .33), .55, .5); light('l_cielo', 'AREA', (0, 4, 13), 420, (.62, .75, 1), size=16)
    niebla((-40, 40, 6.5, 57, -1, 30), (.50, .57, .66), .55, .072); [velo('nieb%d' % i, w_, h_, (x_, y, h_ / 2 + .05), (.50, .57, .66), .55, d_, escala=(1.6, 1), vel=(.0012 * (1 if i % 2 else -1), .0002), dur=NF, contraste=.30) for i, (w_, h_, x_, y, d_) in enumerate(((9, 3.4, .6, 15, .16), (10, 4.5, -.4, 24, .22)))]; velo('nieb9', 120, 40, (0, 58, 12), (.50, .57, .66), .55, 1.1, escala=(1.6, 1), vel=(.0006, .0001), dur=NF, borde=False, contraste=.12); corre('intro2_correos.py'); aim(light('l_mk', 'AREA', (1.2, -.4, 3.4), 42, (.66, .78, 1), size=1.8), V(-2.3, 2.6, 1.3)); graba(.6)
