# Noche 4, primera parte: la llave que no existía, entre los dedos de Mikel, a la luz de la linterna. La segunda (la fachada de noche) sale de intro_fachada.py.
PLANOS = [('A', 0, 5.5)]
box('pared', (4, .06, 2.6), (0, 1.5, 1.3), pbr('n_pared', 'peeling_painted_wall', scale=.7, val=.5)); box('suelo', (4, 4, .1), (0, 0, -.05), oscuro)
for i in range(7): box('taq', (.36, .05, 1.8), (-1.2 + i * .375, 1.44, .95), pbr('n_chapa', 'green_metal_rust', scale=1.4, val=.8, tint=(.7, .75, .7), metal=.2) if i == 0 else bpy.data.materials['n_chapa'], bevel=.006); [box('ran', (.2, .01, .012), (-1.2 + i * .375, 1.413, 1.55 + j * .05), negro) for j in range(4)]
mk = hacer_mano('mano_mikel', {'pinza': PINZA(.0055)}, mat=mat_mikel()); C_ = mk['centros']['pinza']
llave = empty('llave', (0, 0, 0)); llave.rotation_mode = 'QUATERNION'      # el ojo en el origen y el vástago hacia -X; los dedos la cogen por el borde del ojo
torus('ll_a', .0150, .0027, (0, 0, 0), laton, parent=llave, seg=56); rod('ll_t', (-.0145, 0, 0), (-.074, 0, 0), .0030, laton, parent=llave); torus('ll_c', .0032, .0014, (-.018, 0, 0), laton, rot=(0, radians(90), 0), parent=llave, seg=30); ell('ll_p', (.0032, .0032, .0032), (-.074, 0, 0), laton, seg=20, parent=llave)
for dx, w in ((-.056, .010), (-.063, .014), (-.070, .009)): box('ll_d', (.0045, w, .0026), (dx, w / 2, 0), laton, parent=llave, bevel=.0004)
R0 = Matrix.Rotation(radians(72), 3, 'X') @ Matrix.Rotation(radians(-38), 3, 'Z')      # de cara a los ojos, con los dientes hacia arriba a la izquierda
for n in range(1, TOTAL + 1):
    t = (n - 1) / FPS; k = sm(t / 1.5); g = Matrix.Rotation(radians(-26 * (1 - k) + 3 * mt.sin(t * .9) + 24 * sm((t - 2.2) / 2.4)), 3, 'Z') @ Matrix.Rotation(radians(2.5 * mt.sin(t * 1.2)), 3, 'Y') @ R0; c = V(-.012, .0, 1.22) + V(.05, -.05, -.20) * (1 - k) + V(.0010 * mt.sin(t * 1.3), .001 * mt.sin(t * .9), .0015 * mt.sin(t * 1.75))
    clave(llave, 'location', n, c); clave(llave, 'rotation_quaternion', n, g.to_quaternion()); pon_mano(mk, n, c + g @ V(.0155, -.003, 0), g @ RFS((-.80, .58, -.10), (0, 0, 1)), C_)
camara('A', [(0, (-.03, -.36, 1.31)), (5.5, (-.03, -.275, 1.262))], [(0, (.0, .0, 1.17)), (1.6, (-.01, .0, 1.215)), (5.5, (-.022, .0, 1.222))], 45, [(0, (0, 0, 1.22)), (5.5, (-.02, 0, 1.225))], f=3.2)
linterna('li', 'A', (-.12, -.32, 1.52), [(0, (.0, .10, 1.10)), (1.4, (.0, .0, 1.215)), (5.5, (.0, .0, 1.215))], 9, 30)
light('fria', 'AREA', (-1.2, .3, 1.9), 14, (.42, .55, 1), rot=(radians(20), radians(-50), 0), size=.8); _f = light('fondo', 'SPOT', (.7, .2, 2.4), 160, (1, .75, .5), size=.1, spot=60); aim(_f, (-.1, 1.45, 1.1))
